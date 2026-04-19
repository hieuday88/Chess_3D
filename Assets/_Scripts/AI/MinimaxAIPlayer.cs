using System.Collections.Generic;
using UnityEngine;

public static class MinimaxAIPlayer
{
    private static TranspositionTable transpositionTable = new TranspositionTable();
    private static KillerHeuristic killerHeuristic = new KillerHeuristic(64);
    private static HistoryHeuristic historyHeuristic = new HistoryHeuristic();
    private const int DefaultTimeBudgetMs = 1500;
    private const int DefaultNodeBudget = 200000;
    private const int MaxQuiescenceDepth = 8;

    private static int searchNodeCount;
    private static int searchNodeBudget;
    private static float searchDeadlineTime;
    private static bool searchAborted;

    private static int telemetryNodesVisited;
    private static int telemetryDepthReached;
    private static float telemetryElapsedSeconds;
    private static float telemetryNps;
    private static int telemetryTranspositionProbes;
    private static int telemetryTranspositionHits;
    private static float telemetryTranspositionHitRate;
    private static int searchMaxPlyVisited;
    private static float searchStartedAtRealtime;

    public static bool TryPickMove(BoardState state, bool isWhiteTurn, int depth, out AIMove bestMove)
    {
        return TryPickMove(state, isWhiteTurn, depth, out bestMove, DefaultTimeBudgetMs, DefaultNodeBudget);
    }

    public static bool TryPickMove(BoardState state, bool isWhiteTurn, int depth, out AIMove bestMove, int timeBudgetMs, int nodeBudget)
    {
        return TryPickMoveIterative(state, isWhiteTurn, depth, out bestMove, timeBudgetMs, nodeBudget);
    }

    public static bool TryPickMoveIterative(BoardState state, bool isWhiteTurn, int maxDepth, out AIMove bestMove, int timeBudgetMs, int nodeBudget)
    {
        Zobrist.Initialize();
        transpositionTable.Clear();
        killerHeuristic.Reset();
        historyHeuristic.OnNewSearch();

        List<AIMove> fallbackMoves = GetAllLegalMoves(state, isWhiteTurn, 0);
        if (fallbackMoves.Count == 0)
        {
            bestMove = default;
            return false;
        }

        bestMove = fallbackMoves[0];

        float hardDeadline = Time.realtimeSinceStartup + Mathf.Max(50, timeBudgetMs) / 1000f;
        int totalNodeBudget = Mathf.Max(1000, nodeBudget);
        int accumulatedNodes = 0;
        bool hasCompletedIteration = false;

        int safeMaxDepth = Mathf.Max(1, maxDepth);
        int lastCompletedDepth = 0;
        int lastDepthReached = 0;
        int lastNodeCount = 0;
        float lastElapsed = 0f;
        float lastNps = 0f;
        float lastHitRate = 0f;
        for (int depth = 1; depth <= safeMaxDepth; depth++)
        {
            float now = Time.realtimeSinceStartup;
            int remainingMs = Mathf.FloorToInt((hardDeadline - now) * 1000f);
            if (remainingMs <= 15)
            {
                break;
            }

            int remainingNodes = Mathf.Max(1000, totalNodeBudget - accumulatedNodes);
            AIMove iterationMove;
            bool foundMove = TryPickMoveInternal(
                state,
                isWhiteTurn,
                depth,
                out iterationMove,
                remainingMs,
                remainingNodes,
                false);

            if (!foundMove)
            {
                break;
            }

            if (searchAborted)
            {
                break;
            }

            hasCompletedIteration = true;
            bestMove = iterationMove;
            accumulatedNodes += searchNodeCount;
            lastCompletedDepth = depth;
            lastDepthReached = telemetryDepthReached;
            lastNodeCount = telemetryNodesVisited;
            lastElapsed = telemetryElapsedSeconds;
            lastNps = telemetryNps;
            lastHitRate = telemetryTranspositionHitRate;
        }

        if (hasCompletedIteration)
        {
            telemetryDepthReached = Mathf.Max(lastCompletedDepth, lastDepthReached);
            telemetryNodesVisited = lastNodeCount;
            telemetryElapsedSeconds = lastElapsed;
            telemetryNps = lastNps;
            telemetryTranspositionHitRate = lastHitRate;
            LogSearchTelemetry("Iterative", safeMaxDepth, telemetryDepthReached);
        }

        return true;
    }

    private static bool TryPickMoveInternal(
        BoardState state,
        bool isWhiteTurn,
        int depth,
        out AIMove bestMove,
        int timeBudgetMs,
        int nodeBudget,
        bool resetHeuristics)
    {
        Zobrist.Initialize();
        if (resetHeuristics)
        {
            transpositionTable.Clear();
            killerHeuristic.Reset();
            historyHeuristic.OnNewSearch();
        }

        searchNodeCount = 0;
        searchNodeBudget = Mathf.Max(1000, nodeBudget);
        searchDeadlineTime = Time.realtimeSinceStartup + Mathf.Max(50, timeBudgetMs) / 1000f;
        searchAborted = false;
        searchMaxPlyVisited = 0;
        searchStartedAtRealtime = Time.realtimeSinceStartup;
        telemetryTranspositionProbes = 0;
        telemetryTranspositionHits = 0;

        List<AIMove> legalMoves = GetAllLegalMoves(state, isWhiteTurn, 0);
        if (legalMoves.Count == 0)
        {
            bestMove = default;
            FinalizeSearchTelemetry(0);
            if (resetHeuristics)
            {
                LogSearchTelemetry("AlphaBeta", depth, telemetryDepthReached);
            }
            return false;
        }

        MoveOrdering.SortMoves(legalMoves, state, isWhiteTurn, 0, killerHeuristic, historyHeuristic);

        int alpha = int.MinValue + 1;
        int beta = int.MaxValue - 1;
        int bestScore = isWhiteTurn ? int.MinValue + 1 : int.MaxValue - 1;
        bestMove = legalMoves[0];

        for (int moveIndex = 0; moveIndex < legalMoves.Count; moveIndex++)
        {
            AIMove move = legalMoves[moveIndex];
            if (ShouldStopSearch())
            {
                break;
            }

            BoardState next = SimulateMove(state, move, isWhiteTurn);
            int score;
            if (moveIndex == 0)
            {
                score = Minimax(next, depth - 1, alpha, beta, !isWhiteTurn, 1);
            }
            else if (isWhiteTurn)
            {
                score = Minimax(next, depth - 1, alpha, alpha + 1, false, 1);
                if (score > alpha && score < beta)
                {
                    score = Minimax(next, depth - 1, alpha, beta, false, 1);
                }
            }
            else
            {
                score = Minimax(next, depth - 1, beta - 1, beta, true, 1);
                if (score < beta && score > alpha)
                {
                    score = Minimax(next, depth - 1, alpha, beta, true, 1);
                }
            }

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

        FinalizeSearchTelemetry(depth);
        if (resetHeuristics)
        {
            LogSearchTelemetry("AlphaBeta", depth, telemetryDepthReached);
        }

        return true;
    }

    private static int Minimax(BoardState state, int depth, int alpha, int beta, bool isWhiteTurn, int ply)
    {
        searchMaxPlyVisited = Mathf.Max(searchMaxPlyVisited, ply);
        searchNodeCount++;
        if (ShouldStopSearch())
        {
            return AdvancedEvaluator.Evaluate(state);
        }

        ulong hash = Zobrist.GetHash(state);
        if (TryGetTranspositionScore(hash, depth, out int cachedScore))
        {
            return cachedScore;
        }

        GamePhase phase = RulesEngine.DetermineGamePhase(state, isWhiteTurn);
        if (phase == GamePhase.Checkmate)
        {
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

        List<AIMove> legalMoves = GetAllLegalMoves(state, isWhiteTurn, ply);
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
            for (int moveIndex = 0; moveIndex < legalMoves.Count; moveIndex++)
            {
                AIMove move = legalMoves[moveIndex];
                if (ShouldStopSearch())
                {
                    break;
                }

                BoardState next = SimulateMove(state, move, true);
                int eval;
                if (moveIndex == 0)
                {
                    eval = Minimax(next, depth - 1, alpha, beta, false, ply + 1);
                }
                else
                {
                    eval = Minimax(next, depth - 1, alpha, alpha + 1, false, ply + 1);
                    if (eval > alpha && eval < beta)
                    {
                        eval = Minimax(next, depth - 1, alpha, beta, false, ply + 1);
                    }
                }

                maxEval = Mathf.Max(maxEval, eval);
                alpha = Mathf.Max(alpha, eval);
                if (beta <= alpha)
                {
                    if (!IsCapturingMove(state, move))
                    {
                        killerHeuristic.Record(ply, move);
                        historyHeuristic.Record(move, depth);
                    }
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
        for (int moveIndex = 0; moveIndex < legalMoves.Count; moveIndex++)
        {
            AIMove move = legalMoves[moveIndex];
            if (ShouldStopSearch())
            {
                break;
            }

            BoardState next = SimulateMove(state, move, false);
            int eval;
            if (moveIndex == 0)
            {
                eval = Minimax(next, depth - 1, alpha, beta, true, ply + 1);
            }
            else
            {
                eval = Minimax(next, depth - 1, beta - 1, beta, true, ply + 1);
                if (eval < beta && eval > alpha)
                {
                    eval = Minimax(next, depth - 1, alpha, beta, true, ply + 1);
                }
            }

            minEval = Mathf.Min(minEval, eval);
            beta = Mathf.Min(beta, eval);
            if (beta <= alpha)
            {
                if (!IsCapturingMove(state, move))
                {
                    killerHeuristic.Record(ply, move);
                    historyHeuristic.Record(move, depth);
                }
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

    private static List<AIMove> GetAllLegalMoves(BoardState state, bool isWhiteTurn, int ply)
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

        MoveOrdering.SortMoves(moves, state, isWhiteTurn, ply, killerHeuristic, historyHeuristic);

        return moves;
    }

    #region Quiescence Search - Helper Methods

    private static bool IsCapturingMove(BoardState state, AIMove move)
    {
        var targetPiece = state.GetPieceAt(move.to);
        if (targetPiece.HasValue && targetPiece.Value.isOccupied)
        {
            return true;
        }

        var movedPiece = state.GetPieceAt(move.from);
        if (movedPiece.HasValue && movedPiece.Value.type == ChessPiece.PieceType.Pawn)
        {
            if (move.from.x != move.to.x && !targetPiece.HasValue)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsPromotionMove(BoardState state, AIMove move, bool isWhiteTurn)
    {
        var piece = state.GetPieceAt(move.from);
        if (!piece.HasValue || piece.Value.type != ChessPiece.PieceType.Pawn)
        {
            return false;
        }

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

                    if (IsCapturingMove(state, move) || IsPromotionMove(state, move, isWhiteTurn))
                    {
                        noisyMoves.Add(move);
                    }
                }
            }
        }

        MoveOrdering.SortMoves(noisyMoves, state, isWhiteTurn, 0, killerHeuristic, historyHeuristic);

        return noisyMoves;
    }

    #endregion

    #region Quiescence Search - Main Algorithm

    private static int QuiescenceSearch(BoardState state, int alpha, int beta, bool isWhiteTurn, int quiescenceDepth)
    {
        searchNodeCount++;
        searchMaxPlyVisited = Mathf.Max(searchMaxPlyVisited, quiescenceDepth);
        if (ShouldStopSearch())
        {
            return AdvancedEvaluator.Evaluate(state);
        }

        ulong hash = Zobrist.GetHash(state);
        if (TryGetTranspositionScore(hash, 0, out int cachedScore))
        {
            return cachedScore;
        }

        int standPat = AdvancedEvaluator.Evaluate(state);

        if (quiescenceDepth >= MaxQuiescenceDepth)
        {
            return standPat;
        }

        if (standPat >= beta)
        {
            transpositionTable.StoreEntry(hash, 0, standPat, TranspositionTable.Flag.LowerBound);
            return standPat;
        }

        if (standPat > alpha)
        {
            alpha = standPat;
        }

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

        List<AIMove> noisyMoves = GenerateNoisyMoves(state, isWhiteTurn);

        if (noisyMoves.Count == 0)
        {
            transpositionTable.StoreEntry(hash, 0, standPat, TranspositionTable.Flag.Exact);
            return standPat;
        }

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
                    break;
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
                    break;
                }
            }
            transpositionTable.StoreEntry(hash, 0, minEval, TranspositionTable.Flag.Exact);
            return minEval;
        }
    }

    #endregion

    private static bool TryGetTranspositionScore(ulong hash, int depth, out int score)
    {
        telemetryTranspositionProbes++;
        if (transpositionTable.TryGetEntry(hash, depth, out score))
        {
            telemetryTranspositionHits++;
            return true;
        }

        return false;
    }

    private static void FinalizeSearchTelemetry(int requestedDepth)
    {
        telemetryNodesVisited = searchNodeCount;
        telemetryDepthReached = Mathf.Min(Mathf.Max(0, requestedDepth), searchMaxPlyVisited);
        telemetryElapsedSeconds = Mathf.Max(0.0001f, Time.realtimeSinceStartup - searchStartedAtRealtime);
        telemetryNps = telemetryNodesVisited / telemetryElapsedSeconds;
        telemetryTranspositionHitRate = telemetryTranspositionProbes > 0
            ? (float)telemetryTranspositionHits / telemetryTranspositionProbes
            : 0f;
    }

    private static void LogSearchTelemetry(string searchMode, int requestedDepth, int actualDepth)
    {
        Debug.Log(
            $"[AI Telemetry] mode={searchMode} requestedDepth={requestedDepth} actualDepth={actualDepth} " +
            $"nodes={telemetryNodesVisited} nps={telemetryNps:0} " +
            $"ttHitRate={(telemetryTranspositionHitRate * 100f):0.0}% " +
            $"ttHits={telemetryTranspositionHits}/{telemetryTranspositionProbes} " +
            $"elapsedMs={(telemetryElapsedSeconds * 1000f):0.0} aborted={searchAborted}");
    }

    private static BoardState SimulateMove(BoardState state, AIMove move, bool isWhiteTurn)
    {
        BoardState next = state.Clone();

        BoardState.PieceSnapshot? movingPiece = next.GetPieceAt(move.from);
        BoardState.PieceSnapshot? targetPiece = next.GetPieceAt(move.to);
        if (!movingPiece.HasValue)
        {
            return next;
        }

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
