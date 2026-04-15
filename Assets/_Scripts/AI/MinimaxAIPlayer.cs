using System.Collections.Generic;
using UnityEngine;

public static class MinimaxAIPlayer
{
    private static TranspositionTable transpositionTable = new TranspositionTable();
    private const int DefaultTimeBudgetMs = 1500;
    private const int DefaultNodeBudget = 200000;
    private const int MaxQuiescenceDepth = 8;

    private static int searchNodeCount;
    private static int searchNodeBudget;
    private static float searchDeadlineTime;
    private static bool searchAborted;

    public static bool TryPickMove(BoardState state, bool isWhiteTurn, int depth, out AIMove bestMove)
    {
        return TryPickMove(state, isWhiteTurn, depth, out bestMove, DefaultTimeBudgetMs, DefaultNodeBudget);
    }

    public static bool TryPickMove(BoardState state, bool isWhiteTurn, int depth, out AIMove bestMove, int timeBudgetMs, int nodeBudget)
    {
        // Clear transposition table cho search mới
        transpositionTable.Clear();
        Zobrist.Initialize();

        searchNodeCount = 0;
        searchNodeBudget = Mathf.Max(1000, nodeBudget);
        searchDeadlineTime = Time.realtimeSinceStartup + Mathf.Max(50, timeBudgetMs) / 1000f;
        searchAborted = false;

        List<AIMove> legalMoves = GetAllLegalMoves(state, isWhiteTurn);
        if (legalMoves.Count == 0)
        {
            bestMove = default;
            return false;
        }

        // Move Ordering: sắp xếp nước đi theo độ tốt
        MoveOrdering.SortMoves(legalMoves, state, isWhiteTurn);

        int alpha = int.MinValue + 1;
        int beta = int.MaxValue - 1;
        int bestScore = isWhiteTurn ? int.MinValue + 1 : int.MaxValue - 1;
        bestMove = legalMoves[0];

        foreach (AIMove move in legalMoves)
        {
            if (ShouldStopSearch())
            {
                break;
            }

            BoardState next = SimulateMove(state, move, isWhiteTurn);
            int score = Minimax(next, depth - 1, alpha, beta, !isWhiteTurn);

            if (isWhiteTurn)
            {
                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = move;
                }
                alpha = Mathf.Max(alpha, bestScore);
            }
            else
            {
                if (score < bestScore)
                {
                    bestScore = score;
                    bestMove = move;
                }
                beta = Mathf.Min(beta, bestScore);
            }

            if (beta <= alpha)
            {
                break;
            }
        }

        if (searchAborted)
        {
            Debug.Log($"[AI] Search cutoff reached (nodes={searchNodeCount}, depth={depth}).");
        }

        return true;
    }

    private static int Minimax(BoardState state, int depth, int alpha, int beta, bool isWhiteTurn)
    {
        searchNodeCount++;
        if (ShouldStopSearch())
        {
            return AdvancedEvaluator.Evaluate(state);
        }

        // Kiểm tra Transposition Table
        ulong hash = Zobrist.GetHash(state);
        if (transpositionTable.TryGetEntry(hash, depth, out int cachedScore))
        {
            return cachedScore;
        }

        GamePhase phase = RulesEngine.DetermineGamePhase(state, isWhiteTurn);
        if (phase == GamePhase.Checkmate)
        {
            // Side to move is checkmated.
            int score = isWhiteTurn ? -100000 : 100000;
            if (!searchAborted)
            {
                transpositionTable.StoreEntry(hash, depth, score, TranspositionTable.Flag.Exact);
            }
            return score;
        }

        if (phase == GamePhase.Stalemate)
        {
            if (!searchAborted)
            {
                transpositionTable.StoreEntry(hash, depth, 0, TranspositionTable.Flag.Exact);
            }
            return 0;
        }

        if (depth <= 0)
        {
            int score = QuiescenceSearch(state, alpha, beta, isWhiteTurn, 0);
            if (!searchAborted)
            {
                transpositionTable.StoreEntry(hash, depth, score, TranspositionTable.Flag.Exact);
            }
            return score;
        }

        List<AIMove> legalMoves = GetAllLegalMoves(state, isWhiteTurn);
        if (legalMoves.Count == 0)
        {
            int score = AdvancedEvaluator.Evaluate(state);
            if (!searchAborted)
            {
                transpositionTable.StoreEntry(hash, depth, score, TranspositionTable.Flag.Exact);
            }
            return score;
        }

        if (isWhiteTurn)
        {
            int maxEval = int.MinValue + 1;
            foreach (AIMove move in legalMoves)
            {
                if (ShouldStopSearch())
                {
                    break;
                }

                BoardState next = SimulateMove(state, move, true);
                int eval = Minimax(next, depth - 1, alpha, beta, false);
                maxEval = Mathf.Max(maxEval, eval);
                alpha = Mathf.Max(alpha, eval);
                if (beta <= alpha)
                {
                    break;
                }
            }
            if (!searchAborted)
            {
                transpositionTable.StoreEntry(hash, depth, maxEval, TranspositionTable.Flag.Exact);
            }
            return maxEval;
        }

        int minEval = int.MaxValue - 1;
        foreach (AIMove move in legalMoves)
        {
            if (ShouldStopSearch())
            {
                break;
            }

            BoardState next = SimulateMove(state, move, false);
            int eval = Minimax(next, depth - 1, alpha, beta, true);
            minEval = Mathf.Min(minEval, eval);
            beta = Mathf.Min(beta, eval);
            if (beta <= alpha)
            {
                break;
            }
        }
        if (!searchAborted)
        {
            transpositionTable.StoreEntry(hash, depth, minEval, TranspositionTable.Flag.Exact);
        }
        return minEval;
    }

    private static bool ShouldStopSearch()
    {
        if (searchAborted)
        {
            return true;
        }

        if (searchNodeCount >= searchNodeBudget)
        {
            searchAborted = true;
            return true;
        }

        if (Time.realtimeSinceStartup >= searchDeadlineTime)
        {
            searchAborted = true;
            return true;
        }

        return false;
    }

    private static List<AIMove> GetAllLegalMoves(BoardState state, bool isWhiteTurn)
    {
        List<AIMove> moves = new List<AIMove>();

        for (int x = 0; x < state.boardWidth; x++)
        {
            for (int y = 0; y < state.boardHeight; y++)
            {
                Vector2Int from = new Vector2Int(x, y);
                BoardState.PieceSnapshot? piece = state.GetPieceAt(from);
                if (!piece.HasValue || piece.Value.isWhite != isWhiteTurn)
                {
                    continue;
                }

                List<Vector2Int> pseudo = RulesEngine.GetPseudoLegalMoves(state, from, piece.Value.type);
                foreach (Vector2Int to in pseudo)
                {
                    if (RulesEngine.IsMoveLegal(state, from, to, isWhiteTurn))
                    {
                        moves.Add(new AIMove(from, to));
                    }
                }
            }
        }

        // Move Ordering: sắp xếp nước đi theo độ tốt
        MoveOrdering.SortMoves(moves, state, isWhiteTurn);

        return moves;
    }

    #region Quiescence Search - Helper Methods

    /// <summary>Check if move captures an enemy piece</summary>
    private static bool IsCapturingMove(BoardState state, AIMove move)
    {
        var targetPiece = state.GetPieceAt(move.to);
        if (targetPiece.HasValue && targetPiece.Value.isOccupied)
        {
            return true;
        }

        // En passant also counts as capture
        var movedPiece = state.GetPieceAt(move.from);
        if (movedPiece.HasValue && movedPiece.Value.type == ChessPiece.PieceType.Pawn)
        {
            // En passant: pawn moves diagonally to empty square
            if (move.from.x != move.to.x && !targetPiece.HasValue)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Check if move gives check to opponent king</summary>
    private static bool IsCheckingMove(BoardState state, AIMove move, bool isWhiteTurn)
    {
        // Simulate move and check if opponent is in check
        BoardState simulated = SimulateMove(state, move, isWhiteTurn);
        return RulesEngine.IsKingInCheck(simulated, !isWhiteTurn);
    }

    /// <summary>Check if move is a pawn promotion</summary>
    private static bool IsPromotionMove(BoardState state, AIMove move, bool isWhiteTurn)
    {
        var piece = state.GetPieceAt(move.from);
        if (!piece.HasValue || piece.Value.type != ChessPiece.PieceType.Pawn)
        {
            return false;
        }

        // White pawns promote at rank 0, black at rank 7
        if (isWhiteTurn && move.to.y == 0)
        {
            return true;
        }
        if (!isWhiteTurn && move.to.y == 7)
        {
            return true;
        }

        return false;
    }

    /// <summary>Generate only "noisy" moves: captures, checks, promotions</summary>
    private static List<AIMove> GenerateNoisyMoves(BoardState state, bool isWhiteTurn)
    {
        List<AIMove> noisyMoves = new List<AIMove>();

        for (int x = 0; x < state.boardWidth; x++)
        {
            for (int y = 0; y < state.boardHeight; y++)
            {
                Vector2Int from = new Vector2Int(x, y);
                BoardState.PieceSnapshot? piece = state.GetPieceAt(from);
                if (!piece.HasValue || piece.Value.isWhite != isWhiteTurn)
                {
                    continue;
                }

                List<Vector2Int> pseudo = RulesEngine.GetPseudoLegalMoves(state, from, piece.Value.type);
                foreach (Vector2Int to in pseudo)
                {
                    if (!RulesEngine.IsMoveLegal(state, from, to, isWhiteTurn))
                    {
                        continue;
                    }

                    AIMove move = new AIMove(from, to);

                    // Keep quiescence selective to prevent tactical check loops from exploding tree size.
                    if (IsCapturingMove(state, move) || IsPromotionMove(state, move, isWhiteTurn))
                    {
                        noisyMoves.Add(move);
                    }
                }
            }
        }

        // Sort noisy moves for better pruning
        MoveOrdering.SortMoves(noisyMoves, state, isWhiteTurn);

        return noisyMoves;
    }

    #endregion

    #region Quiescence Search - Main Algorithm

    /// <summary>
    /// Quiescence Search: Continue searching after depth=0 to evaluate quiet positions.
    /// Searches only "noisy" moves (captures, checks, promotions) until position becomes stable.
    /// Prevents horizon effect: AI won't miss defensive captures or tactics.
    /// </summary>
    private static int QuiescenceSearch(BoardState state, int alpha, int beta, bool isWhiteTurn, int quiescenceDepth)
    {
        searchNodeCount++;
        if (ShouldStopSearch())
        {
            return AdvancedEvaluator.Evaluate(state);
        }

        // Check Transposition Table
        ulong hash = Zobrist.GetHash(state);
        if (transpositionTable.TryGetEntry(hash, 0, out int cachedScore))
        {
            return cachedScore;
        }

        // Stand-pat evaluation: if position is already good enough, return
        int standPat = AdvancedEvaluator.Evaluate(state);

        if (quiescenceDepth >= MaxQuiescenceDepth)
        {
            return standPat;
        }

        // If white and already winning, or black and already losing, maybe don't search further
        // This is the "stand-pat" concept: we can always choose to not capture anything
        if (standPat >= beta)
        {
            transpositionTable.StoreEntry(hash, 0, standPat, TranspositionTable.Flag.LowerBound);
            return standPat;
        }

        if (standPat > alpha)
        {
            alpha = standPat;
        }

        // Check for checkmate/stalemate first
        GamePhase phase = RulesEngine.DetermineGamePhase(state, isWhiteTurn);
        if (phase == GamePhase.Checkmate)
        {
            int score = isWhiteTurn ? -100000 : 100000;
            transpositionTable.StoreEntry(hash, 0, score, TranspositionTable.Flag.Exact);
            return score;
        }

        if (phase == GamePhase.Stalemate)
        {
            transpositionTable.StoreEntry(hash, 0, 0, TranspositionTable.Flag.Exact);
            return 0;
        }

        // Generate noisy moves (captures, checks, promotions)
        List<AIMove> noisyMoves = GenerateNoisyMoves(state, isWhiteTurn);

        // No noisy moves = quiet position, return evaluation
        if (noisyMoves.Count == 0)
        {
            transpositionTable.StoreEntry(hash, 0, standPat, TranspositionTable.Flag.Exact);
            return standPat;
        }

        // Search noisy moves
        if (isWhiteTurn)
        {
            int maxEval = standPat;
            foreach (AIMove move in noisyMoves)
            {
                if (ShouldStopSearch())
                {
                    break;
                }

                BoardState next = SimulateMove(state, move, true);
                int eval = QuiescenceSearch(next, alpha, beta, false, quiescenceDepth + 1);
                maxEval = Mathf.Max(maxEval, eval);
                alpha = Mathf.Max(alpha, eval);
                if (beta <= alpha)
                {
                    break; // Beta cutoff
                }
            }
            transpositionTable.StoreEntry(hash, 0, maxEval, TranspositionTable.Flag.Exact);
            return maxEval;
        }
        else
        {
            int minEval = standPat;
            foreach (AIMove move in noisyMoves)
            {
                if (ShouldStopSearch())
                {
                    break;
                }

                BoardState next = SimulateMove(state, move, false);
                int eval = QuiescenceSearch(next, alpha, beta, true, quiescenceDepth + 1);
                minEval = Mathf.Min(minEval, eval);
                beta = Mathf.Min(beta, eval);
                if (beta <= alpha)
                {
                    break; // Alpha cutoff
                }
            }
            transpositionTable.StoreEntry(hash, 0, minEval, TranspositionTable.Flag.Exact);
            return minEval;
        }
    }

    #endregion

    private static BoardState SimulateMove(BoardState state, AIMove move, bool isWhiteTurn)
    {
        BoardState next = state.Clone();

        BoardState.PieceSnapshot? movingPiece = next.GetPieceAt(move.from);
        BoardState.PieceSnapshot? targetPiece = next.GetPieceAt(move.to);
        if (!movingPiece.HasValue)
        {
            return next;
        }

        // Update castling rights based on moved piece.
        if (movingPiece.Value.type == ChessPiece.PieceType.King)
        {
            if (movingPiece.Value.isWhite)
            {
                next.castlingRights[0] = false;
                next.castlingRights[1] = false;
            }
            else
            {
                next.castlingRights[2] = false;
                next.castlingRights[3] = false;
            }
        }

        if (movingPiece.Value.type == ChessPiece.PieceType.Rook)
        {
            if (movingPiece.Value.isWhite)
            {
                if (move.from == new Vector2Int(7, 7)) next.castlingRights[0] = false;
                if (move.from == new Vector2Int(0, 7)) next.castlingRights[1] = false;
            }
            else
            {
                if (move.from == new Vector2Int(7, 0)) next.castlingRights[2] = false;
                if (move.from == new Vector2Int(0, 0)) next.castlingRights[3] = false;
            }
        }

        if (targetPiece.HasValue && targetPiece.Value.type == ChessPiece.PieceType.Rook)
        {
            if (move.to == new Vector2Int(7, 7)) next.castlingRights[0] = false;
            if (move.to == new Vector2Int(0, 7)) next.castlingRights[1] = false;
            if (move.to == new Vector2Int(7, 0)) next.castlingRights[2] = false;
            if (move.to == new Vector2Int(0, 0)) next.castlingRights[3] = false;
        }

        next.enPassantTarget = new Vector2Int(-1, -1);
        if (movingPiece.Value.type == ChessPiece.PieceType.Pawn && Mathf.Abs(move.to.y - move.from.y) == 2)
        {
            next.enPassantTarget = new Vector2Int(move.from.x, (move.from.y + move.to.y) / 2);
        }

        bool pawnMove = movingPiece.Value.type == ChessPiece.PieceType.Pawn;
        bool isEnPassant = pawnMove && move.from.x != move.to.x && !targetPiece.HasValue;
        bool anyCapture = targetPiece.HasValue || isEnPassant;
        next.halfmoveClock = (pawnMove || anyCapture) ? 0 : next.halfmoveClock + 1;

        RulesEngine.ApplyMoveToState(next, move.from, move.to, ChessPiece.PieceType.Queen);

        next.isWhiteTurn = !isWhiteTurn;
        if (next.isWhiteTurn)
        {
            next.fullmoveNumber++;
        }

        return next;
    }
}
