using System.Collections.Generic;
using UnityEngine;

public static class RulesEngine
{
    public static bool IsSquareAttackedBy(BoardState state, Vector2Int pos, bool byWhiteAttacker)
    {

        for (int x = 0; x < state.boardWidth; x++)
        {
            for (int y = 0; y < state.boardHeight; y++)
            {
                BoardState.PieceSnapshot? piece = state.GetPieceAt(new Vector2Int(x, y));
                if (!piece.HasValue || piece.Value.isWhite != byWhiteAttacker)
                    continue;


                if (CanPieceAttackSquare(state, new Vector2Int(x, y), pos, piece.Value.type))
                    return true;
            }
        }
        return false;
    }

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


                if (state.GetPieceAt(target).HasValue)
                    break;
            }
        }
    }

    private static bool IsWithinBounds(BoardState state, Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < state.boardWidth && pos.y >= 0 && pos.y < state.boardHeight;
    }

    public static bool IsKingInCheck(BoardState state, bool isWhiteKing)
    {
        Vector2Int? kingPos = state.FindKing(isWhiteKing);
        if (!kingPos.HasValue)
            return false;

        bool attackByWhite = !isWhiteKing;
        return IsSquareAttackedBy(state, kingPos.Value, attackByWhite);
    }

    public static bool IsMoveLegal(BoardState state, Vector2Int from, Vector2Int to, bool isWhitePlayer)
    {
        BoardState.PieceSnapshot? movingPiece = state.GetPieceAt(from);


        if (!movingPiece.HasValue || movingPiece.Value.isWhite != isWhitePlayer)
            return false;


        if (to.x < 0 || to.x >= state.boardWidth || to.y < 0 || to.y >= state.boardHeight)
            return false;

        BoardState.PieceSnapshot? targetPiece = state.GetPieceAt(to);


        if (targetPiece.HasValue && targetPiece.Value.isWhite == isWhitePlayer)
            return false;


        List<Vector2Int> pseudoLegal = GetPseudoLegalMoves(state, from, movingPiece.Value.type);
        if (!pseudoLegal.Contains(to))
            return false;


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


        if (movingPiece.Value.type == ChessPiece.PieceType.Pawn &&
            from.x != to.x &&
            !state.GetPieceAt(to).HasValue &&
            state.enPassantTarget == to)
        {
            isEnPassant = true;
        }


        if (movingPiece.Value.type == ChessPiece.PieceType.King && Mathf.Abs(to.x - from.x) == 2)
        {
            isCastling = true;
        }


        state.SetPieceAt(from, null);


        if (isEnPassant)
        {
            int capturedPawnY = movingPiece.Value.isWhite ? to.y + 1 : to.y - 1;
            state.SetPieceAt(new Vector2Int(to.x, capturedPawnY), null);
        }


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


        Vector2Int forward = from + new Vector2Int(0, direction);
        if (IsWithinBounds(state, forward) && !state.GetPieceAt(forward).HasValue)
        {
            moves.Add(forward);


            if (from.y == startRow)
            {
                Vector2Int doubleForward = from + new Vector2Int(0, direction * 2);
                if (IsWithinBounds(state, doubleForward) && !state.GetPieceAt(doubleForward).HasValue)
                    moves.Add(doubleForward);
            }
        }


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


        bool inCheck = IsKingInCheck(state, isWhite);
        if (!inCheck)
        {
            int row = from.y;
            GetCastlingRookFiles(state, from.x, out int kingSideRookX, out int queenSideRookX);


            int kingsideIdx = isWhite ? 0 : 2;
            if (state.castlingRights != null && state.castlingRights.Length > kingsideIdx && state.castlingRights[kingsideIdx])
            {
                int rookX = kingSideRookX;
                int dir = rookX > from.x ? 1 : -1;
                int throughX = from.x + dir;
                int targetX = from.x + (2 * dir);

                if (IsWithinBounds(state, new Vector2Int(targetX, row)))
                {
                    bool clearPath = true;
                    for (int x = from.x + dir; x != rookX; x += dir)
                    {
                        if (state.IsOccupied(new Vector2Int(x, row)))
                        {
                            clearPath = false;
                            break;
                        }
                    }

                    if (clearPath &&
                        IsWithinBounds(state, new Vector2Int(throughX, row)) &&
                        !IsSquareAttackedBy(state, new Vector2Int(throughX, row), !isWhite) &&
                        !IsSquareAttackedBy(state, new Vector2Int(targetX, row), !isWhite))
                    {
                        BoardState.PieceSnapshot? rook = state.GetPieceAt(new Vector2Int(rookX, row));
                        if (rook.HasValue && rook.Value.type == ChessPiece.PieceType.Rook && rook.Value.isWhite == isWhite)
                        {
                            moves.Add(new Vector2Int(targetX, row));
                        }
                    }
                }
            }


            int queensideIdx = isWhite ? 1 : 3;
            if (state.castlingRights != null && state.castlingRights.Length > queensideIdx && state.castlingRights[queensideIdx])
            {
                int rookX = queenSideRookX;
                int dir = rookX > from.x ? 1 : -1;
                int throughX = from.x + dir;
                int targetX = from.x + (2 * dir);

                if (IsWithinBounds(state, new Vector2Int(targetX, row)))
                {
                    bool clearPath = true;
                    for (int x = from.x + dir; x != rookX; x += dir)
                    {
                        if (state.IsOccupied(new Vector2Int(x, row)))
                        {
                            clearPath = false;
                            break;
                        }
                    }

                    if (clearPath &&
                        IsWithinBounds(state, new Vector2Int(throughX, row)) &&
                        !IsSquareAttackedBy(state, new Vector2Int(throughX, row), !isWhite) &&
                        !IsSquareAttackedBy(state, new Vector2Int(targetX, row), !isWhite))
                    {
                        BoardState.PieceSnapshot? rook = state.GetPieceAt(new Vector2Int(rookX, row));
                        if (rook.HasValue && rook.Value.type == ChessPiece.PieceType.Rook && rook.Value.isWhite == isWhite)
                        {
                            moves.Add(new Vector2Int(targetX, row));
                        }
                    }
                }
            }
        }
    }

    private static void GetCastlingRookFiles(BoardState state, int kingFile, out int kingSideRookX, out int queenSideRookX)
    {
        int leftDistance = kingFile;
        int rightDistance = (state.boardWidth - 1) - kingFile;
        bool kingSideIsRight = rightDistance <= leftDistance;

        kingSideRookX = kingSideIsRight ? state.boardWidth - 1 : 0;
        queenSideRookX = kingSideIsRight ? 0 : state.boardWidth - 1;
    }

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
