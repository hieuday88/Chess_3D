using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chess rules engine: implements check/checkmate/stalemate detection, move legality filtering,
/// and special move eligibility.
/// 
/// All methods operate on BoardState (pure data) for efficiency and testability.
/// UI and GameObject synchronization happen in GameManager/Board interaction layer.
/// </summary>
public static class RulesEngine
{
    /// <summary>
    /// Is the square at pos attacked by any piece of the attacking color?
    /// Efficient: only checks pieces that could attack this square.
    /// </summary>
    public static bool IsSquareAttackedBy(BoardState state, Vector2Int pos, bool byWhiteAttacker)
    {
        // Scan all board positions for attacking pieces
        for (int x = 0; x < state.boardWidth; x++)
        {
            for (int y = 0; y < state.boardHeight; y++)
            {
                BoardState.PieceSnapshot? piece = state.GetPieceAt(new Vector2Int(x, y));
                if (!piece.HasValue || piece.Value.isWhite != byWhiteAttacker)
                    continue;

                // Check if this piece can attack pos
                if (CanPieceAttackSquare(state, new Vector2Int(x, y), pos, piece.Value.type))
                    return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Can a piece at `from` attack square `to`?
    /// This is move generation logic but applied to a BoardState instead of GameObject array.
    /// </summary>
    private static bool CanPieceAttackSquare(BoardState state, Vector2Int from, Vector2Int to, ChessPiece.PieceType type)
    {
        if (from == to)
            return false;

        BoardState.PieceSnapshot? fromPiece = state.GetPieceAt(from);
        if (!fromPiece.HasValue)
            return false;

        List<Vector2Int> attackSquares = GetAttackSquares(state, from, type);
        return attackSquares.Contains(to);
    }

    /// <summary>
    /// Get all squares a piece at `from` can attack (includes empty squares and enemy pieces).
    /// Used by IsSquareAttackedBy and move generation filtering.
    /// </summary>
    private static List<Vector2Int> GetAttackSquares(BoardState state, Vector2Int from, ChessPiece.PieceType type)
    {
        List<Vector2Int> squares = new List<Vector2Int>();

        switch (type)
        {
            case ChessPiece.PieceType.Pawn:
                {
                    BoardState.PieceSnapshot? piece = state.GetPieceAt(from);
                    if (!piece.HasValue) break;

                    int direction = piece.Value.isWhite ? -1 : 1;
                    // Pawns attack diagonally
                    int[] attackDirs = { -1, 1 };
                    foreach (int dx in attackDirs)
                    {
                        Vector2Int attackPos = from + new Vector2Int(dx, direction);
                        if (IsWithinBounds(state, attackPos))
                            squares.Add(attackPos);
                    }
                }
                break;

            case ChessPiece.PieceType.Knight:
                {
                    Vector2Int[] knightMoves = {
                        new Vector2Int(1, 2), new Vector2Int(2, 1),
                        new Vector2Int(-1, 2), new Vector2Int(-2, 1),
                        new Vector2Int(1, -2), new Vector2Int(2, -1),
                        new Vector2Int(-1, -2), new Vector2Int(-2, -1)
                    };
                    foreach (Vector2Int move in knightMoves)
                    {
                        Vector2Int target = from + move;
                        if (IsWithinBounds(state, target))
                            squares.Add(target);
                    }
                }
                break;

            case ChessPiece.PieceType.Bishop:
                {
                    Vector2Int[] directions = {
                        new Vector2Int(1, 1), new Vector2Int(1, -1),
                        new Vector2Int(-1, 1), new Vector2Int(-1, -1)
                    };
                    AddSliderAttacks(state, from, directions, squares);
                }
                break;

            case ChessPiece.PieceType.Rook:
                {
                    Vector2Int[] directions = {
                        new Vector2Int(1, 0), new Vector2Int(-1, 0),
                        new Vector2Int(0, 1), new Vector2Int(0, -1)
                    };
                    AddSliderAttacks(state, from, directions, squares);
                }
                break;

            case ChessPiece.PieceType.Queen:
                {
                    Vector2Int[] directions = {
                        new Vector2Int(1, 0), new Vector2Int(-1, 0),
                        new Vector2Int(0, 1), new Vector2Int(0, -1),
                        new Vector2Int(1, 1), new Vector2Int(1, -1),
                        new Vector2Int(-1, 1), new Vector2Int(-1, -1)
                    };
                    AddSliderAttacks(state, from, directions, squares);
                }
                break;

            case ChessPiece.PieceType.King:
                {
                    Vector2Int[] kingMoves = {
                        new Vector2Int(1, 0), new Vector2Int(-1, 0),
                        new Vector2Int(0, 1), new Vector2Int(0, -1),
                        new Vector2Int(1, 1), new Vector2Int(1, -1),
                        new Vector2Int(-1, 1), new Vector2Int(-1, -1)
                    };
                    foreach (Vector2Int move in kingMoves)
                    {
                        Vector2Int target = from + move;
                        if (IsWithinBounds(state, target))
                            squares.Add(target);
                    }
                }
                break;
        }

        return squares;
    }

    /// <summary>
    /// Add all reachable squares in directions (rook, bishop, queen pattern)
    /// </summary>
    private static void AddSliderAttacks(BoardState state, Vector2Int from, Vector2Int[] directions, List<Vector2Int> squares)
    {
        foreach (Vector2Int dir in directions)
        {
            for (int i = 1; i < 8; i++)
            {
                Vector2Int target = from + (dir * i);
                if (!IsWithinBounds(state, target))
                    break;

                squares.Add(target);

                // Stop sliding if blocked
                if (state.GetPieceAt(target).HasValue)
                    break;
            }
        }
    }

    /// <summary>
    /// Is a position within the board bounds?
    /// </summary>
    private static bool IsWithinBounds(BoardState state, Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < state.boardWidth && pos.y >= 0 && pos.y < state.boardHeight;
    }

    /// <summary>
    /// Is the king of the given color currently in check?
    /// </summary>
    public static bool IsKingInCheck(BoardState state, bool isWhiteKing)
    {
        Vector2Int? kingPos = state.FindKing(isWhiteKing);
        if (!kingPos.HasValue)
            return false; // King not found (shouldn't happen)

        bool attackByWhite = !isWhiteKing; // Opposite color attacks
        return IsSquareAttackedBy(state, kingPos.Value, attackByWhite);
    }

    /// <summary>
    /// Can a piece of the given color legally move from `from` to `to`?
    /// This includes checking:
    /// - Piece exists and belongs to the player
    /// - Move is pseudo-legal for that piece type
    /// - Move doesn't leave player's own king in check
    /// </summary>
    public static bool IsMoveLegal(BoardState state, Vector2Int from, Vector2Int to, bool isWhitePlayer)
    {
        BoardState.PieceSnapshot? movingPiece = state.GetPieceAt(from);

        // Validate piece exists and belongs to player
        if (!movingPiece.HasValue || movingPiece.Value.isWhite != isWhitePlayer)
            return false;

        // Check bounds
        if (to.x < 0 || to.x >= state.boardWidth || to.y < 0 || to.y >= state.boardHeight)
            return false;

        BoardState.PieceSnapshot? targetPiece = state.GetPieceAt(to);

        // Can't capture own piece
        if (targetPiece.HasValue && targetPiece.Value.isWhite == isWhitePlayer)
            return false;

        // Check pseudo-legal move for piece type (includes special moves)
        List<Vector2Int> pseudoLegal = GetPseudoLegalMoves(state, from, movingPiece.Value.type);
        if (!pseudoLegal.Contains(to))
            return false;

        // Simulate move and check if own king is in check
        BoardState simulated = state.Clone();
        ApplyMoveToState(simulated, from, to);

        bool kingInCheck = IsKingInCheck(simulated, isWhitePlayer);
        return !kingInCheck;
    }

    public static void ApplyMoveToState(BoardState state, Vector2Int from, Vector2Int to, ChessPiece.PieceType? promotionChoice = null)
    {
        BoardState.PieceSnapshot? movingPiece = state.GetPieceAt(from);
        if (!movingPiece.HasValue)
            return;

        bool isEnPassant = false;
        bool isCastling = false;

        // Detect en passant capture
        if (movingPiece.Value.type == ChessPiece.PieceType.Pawn &&
            from.x != to.x &&
            !state.GetPieceAt(to).HasValue &&
            state.enPassantTarget == to)
        {
            isEnPassant = true;
        }

        // Detect castling
        if (movingPiece.Value.type == ChessPiece.PieceType.King && Mathf.Abs(to.x - from.x) == 2)
        {
            isCastling = true;
        }

        // Clear from square
        state.SetPieceAt(from, null);

        // En passant: remove pawn behind target square
        if (isEnPassant)
        {
            int capturedPawnY = movingPiece.Value.isWhite ? to.y + 1 : to.y - 1;
            state.SetPieceAt(new Vector2Int(to.x, capturedPawnY), null);
        }

        // Move king and rook for castling
        if (isCastling)
        {
            int rookFromX = to.x > from.x ? state.boardWidth - 1 : 0;
            int rookToX = to.x > from.x ? to.x - 1 : to.x + 1;
            Vector2Int rookFrom = new Vector2Int(rookFromX, from.y);
            Vector2Int rookTo = new Vector2Int(rookToX, from.y);

            BoardState.PieceSnapshot? rook = state.GetPieceAt(rookFrom);
            state.SetPieceAt(rookFrom, null);
            if (rook.HasValue)
            {
                state.SetPieceAt(rookTo, rook.Value);
            }
        }

        // Promotion (auto queen in engine layer)
        BoardState.PieceSnapshot finalPiece = movingPiece.Value;
        if (movingPiece.Value.type == ChessPiece.PieceType.Pawn)
        {
            if ((movingPiece.Value.isWhite && to.y == 0) || (!movingPiece.Value.isWhite && to.y == state.boardHeight - 1))
            {
                ChessPiece.PieceType promoteTo = promotionChoice ?? ChessPiece.PieceType.Queen;
                finalPiece = new BoardState.PieceSnapshot(promoteTo, movingPiece.Value.isWhite);
            }
        }

        state.SetPieceAt(to, finalPiece);
    }

    /// <summary>
    /// Get all pseudo-legal moves for a piece (ignoring self-check).
    /// This mirrors the logic in ChessPiece.GetAvailableMoves but operates on BoardState.
    /// </summary>
    public static List<Vector2Int> GetPseudoLegalMoves(BoardState state, Vector2Int from, ChessPiece.PieceType type)
    {
        List<Vector2Int> moves = new List<Vector2Int>();
        BoardState.PieceSnapshot? piece = state.GetPieceAt(from);
        if (!piece.HasValue)
            return moves;

        switch (type)
        {
            case ChessPiece.PieceType.Pawn:
                GetPawnMoves(state, from, piece.Value.isWhite, moves);
                break;
            case ChessPiece.PieceType.Rook:
                GetSliderMoves(state, from, piece.Value.isWhite, new[] {
                    Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down
                }, moves);
                break;
            case ChessPiece.PieceType.Knight:
                GetKnightMoves(state, from, piece.Value.isWhite, moves);
                break;
            case ChessPiece.PieceType.Bishop:
                GetSliderMoves(state, from, piece.Value.isWhite, new[] {
                    new Vector2Int(1, 1), new Vector2Int(1, -1),
                    new Vector2Int(-1, 1), new Vector2Int(-1, -1)
                }, moves);
                break;
            case ChessPiece.PieceType.Queen:
                GetSliderMoves(state, from, piece.Value.isWhite, new[] {
                    Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down,
                    new Vector2Int(1, 1), new Vector2Int(1, -1),
                    new Vector2Int(-1, 1), new Vector2Int(-1, -1)
                }, moves);
                break;
            case ChessPiece.PieceType.King:
                GetKingMoves(state, from, piece.Value.isWhite, moves);
                break;
        }

        return moves;
    }

    private static void GetPawnMoves(BoardState state, Vector2Int from, bool isWhite, List<Vector2Int> moves)
    {
        int direction = isWhite ? -1 : 1;
        int startRow = isWhite ? state.boardHeight - 2 : 1;

        // Forward one
        Vector2Int forward = from + new Vector2Int(0, direction);
        if (IsWithinBounds(state, forward) && !state.GetPieceAt(forward).HasValue)
        {
            moves.Add(forward);

            // Forward two from start
            if (from.y == startRow)
            {
                Vector2Int doubleForward = from + new Vector2Int(0, direction * 2);
                if (IsWithinBounds(state, doubleForward) && !state.GetPieceAt(doubleForward).HasValue)
                    moves.Add(doubleForward);
            }
        }

        // Diagonal capture
        foreach (int dx in new[] { -1, 1 })
        {
            Vector2Int capture = from + new Vector2Int(dx, direction);
            if (IsWithinBounds(state, capture))
            {
                BoardState.PieceSnapshot? target = state.GetPieceAt(capture);
                if (target.HasValue && target.Value.isWhite != isWhite)
                    moves.Add(capture);
                else if (!target.HasValue && state.enPassantTarget == capture)
                    moves.Add(capture);
            }
        }
    }

    private static void GetKnightMoves(BoardState state, Vector2Int from, bool isWhite, List<Vector2Int> moves)
    {
        Vector2Int[] knightMoves = {
            new Vector2Int(1, 2), new Vector2Int(2, 1),
            new Vector2Int(-1, 2), new Vector2Int(-2, 1),
            new Vector2Int(1, -2), new Vector2Int(2, -1),
            new Vector2Int(-1, -2), new Vector2Int(-2, -1)
        };

        foreach (Vector2Int move in knightMoves)
        {
            Vector2Int target = from + move;
            if (IsWithinBounds(state, target))
            {
                BoardState.PieceSnapshot? piece = state.GetPieceAt(target);
                if (!piece.HasValue || piece.Value.isWhite != isWhite)
                    moves.Add(target);
            }
        }
    }

    private static void GetSliderMoves(BoardState state, Vector2Int from, bool isWhite, Vector2Int[] directions, List<Vector2Int> moves)
    {
        foreach (Vector2Int dir in directions)
        {
            for (int i = 1; i < 8; i++)
            {
                Vector2Int target = from + (dir * i);
                if (!IsWithinBounds(state, target))
                    break;

                BoardState.PieceSnapshot? piece = state.GetPieceAt(target);
                if (piece.HasValue)
                {
                    if (piece.Value.isWhite != isWhite)
                        moves.Add(target);
                    break;
                }

                moves.Add(target);
            }
        }
    }

    private static void GetKingMoves(BoardState state, Vector2Int from, bool isWhite, List<Vector2Int> moves)
    {
        Vector2Int[] kingMoves = {
            Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down,
            new Vector2Int(1, 1), new Vector2Int(1, -1),
            new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        foreach (Vector2Int move in kingMoves)
        {
            Vector2Int target = from + move;
            if (IsWithinBounds(state, target))
            {
                BoardState.PieceSnapshot? piece = state.GetPieceAt(target);
                if (!piece.HasValue || piece.Value.isWhite != isWhite)
                    moves.Add(target);
            }
        }

        // Castling checks (basic structural + attack checks)
        bool inCheck = IsKingInCheck(state, isWhite);
        if (!inCheck)
        {
            int row = from.y;

            // Kingside
            int kingsideIdx = isWhite ? 0 : 2;
            if (state.castlingRights[kingsideIdx] &&
                !state.IsOccupied(new Vector2Int(5, row)) &&
                !state.IsOccupied(new Vector2Int(6, row)) &&
                !IsSquareAttackedBy(state, new Vector2Int(5, row), !isWhite) &&
                !IsSquareAttackedBy(state, new Vector2Int(6, row), !isWhite))
            {
                BoardState.PieceSnapshot? rook = state.GetPieceAt(new Vector2Int(7, row));
                if (rook.HasValue && rook.Value.type == ChessPiece.PieceType.Rook && rook.Value.isWhite == isWhite)
                {
                    moves.Add(new Vector2Int(6, row));
                }
            }

            // Queenside
            int queensideIdx = isWhite ? 1 : 3;
            if (state.castlingRights[queensideIdx] &&
                !state.IsOccupied(new Vector2Int(1, row)) &&
                !state.IsOccupied(new Vector2Int(2, row)) &&
                !state.IsOccupied(new Vector2Int(3, row)) &&
                !IsSquareAttackedBy(state, new Vector2Int(3, row), !isWhite) &&
                !IsSquareAttackedBy(state, new Vector2Int(2, row), !isWhite))
            {
                BoardState.PieceSnapshot? rook = state.GetPieceAt(new Vector2Int(0, row));
                if (rook.HasValue && rook.Value.type == ChessPiece.PieceType.Rook && rook.Value.isWhite == isWhite)
                {
                    moves.Add(new Vector2Int(2, row));
                }
            }
        }
    }

    /// <summary>
    /// Does the player of the given color have any legal moves?
    /// Used to detect checkmate and stalemate.
    /// </summary>
    public static bool HasLegalMoves(BoardState state, bool isWhitePlayer)
    {
        for (int x = 0; x < state.boardWidth; x++)
        {
            for (int y = 0; y < state.boardHeight; y++)
            {
                Vector2Int pos = new Vector2Int(x, y);
                BoardState.PieceSnapshot? piece = state.GetPieceAt(pos);

                if (!piece.HasValue || piece.Value.isWhite != isWhitePlayer)
                    continue;

                List<Vector2Int> legalMoves = new List<Vector2Int>();
                List<Vector2Int> pseudoLegal = GetPseudoLegalMoves(state, pos, piece.Value.type);

                foreach (Vector2Int target in pseudoLegal)
                {
                    if (IsMoveLegal(state, pos, target, isWhitePlayer))
                        legalMoves.Add(target);
                }

                if (legalMoves.Count > 0)
                    return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Determine the current game phase after a move
    /// </summary>
    public static GamePhase DetermineGamePhase(BoardState state, bool currentPlayerIsWhite)
    {
        bool kingInCheck = IsKingInCheck(state, currentPlayerIsWhite);
        bool hasLegal = HasLegalMoves(state, currentPlayerIsWhite);

        if (!hasLegal)
        {
            return kingInCheck ? GamePhase.Checkmate : GamePhase.Stalemate;
        }

        if (kingInCheck)
        {
            return GamePhase.Check;
        }

        return GamePhase.Playing;
    }
}
