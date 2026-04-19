using System.Text;
using UnityEngine;
public static class FENUtility
{
    public static string BuildFen(BoardState state, bool isWhiteTurn)
    {
        if (state == null)
        {
            return string.Empty;
        }

        StringBuilder builder = new StringBuilder(96);

        for (int y = 0; y < 8; y++)
        {
            int emptyCount = 0;
            for (int x = 0; x < 8; x++)
            {
                BoardState.PieceSnapshot? piece = state.GetPieceAt(new Vector2Int(x, y));
                if (!piece.HasValue)
                {
                    emptyCount++;
                    continue;
                }

                if (emptyCount > 0)
                {
                    builder.Append(emptyCount);
                    emptyCount = 0;
                }

                char symbol = GetFenSymbol(piece.Value.type);
                builder.Append(piece.Value.isWhite ? char.ToUpperInvariant(symbol) : char.ToLowerInvariant(symbol));
            }

            if (emptyCount > 0)
            {
                builder.Append(emptyCount);
            }

            if (y < 7)
            {
                builder.Append('/');
            }
        }

        builder.Append(isWhiteTurn ? " w " : " b ");

        string castling = BuildCastlingRights(state);
        builder.Append(string.IsNullOrEmpty(castling) ? "-" : castling);
        builder.Append(' ');

        if (HasValidEnPassantTarget(state, isWhiteTurn, state.enPassantTarget))
        {
            builder.Append(ToAlgebraicSquare(state.enPassantTarget));
        }
        else
        {
            builder.Append('-');
        }

        builder.Append(' ');
        builder.Append(Mathf.Max(0, state.halfmoveClock));
        builder.Append(' ');
        builder.Append(Mathf.Max(1, state.fullmoveNumber));

        return builder.ToString();
    }

    private static string BuildCastlingRights(BoardState state)
    {
        if (state.castlingRights == null || state.castlingRights.Length < 4)
        {
            return string.Empty;
        }

        StringBuilder castling = new StringBuilder(4);
        if (HasValidCastlingRight(state, 0, true, true)) castling.Append('K');
        if (HasValidCastlingRight(state, 1, true, false)) castling.Append('Q');
        if (HasValidCastlingRight(state, 2, false, true)) castling.Append('k');
        if (HasValidCastlingRight(state, 3, false, false)) castling.Append('q');
        return castling.ToString();
    }

    private static bool HasValidCastlingRight(BoardState state, int rightIndex, bool isWhite, bool kingSide)
    {
        if (state.castlingRights == null || rightIndex < 0 || rightIndex >= state.castlingRights.Length)
        {
            return false;
        }

        if (!state.castlingRights[rightIndex])
        {
            return false;
        }

        int backRank = isWhite ? state.boardHeight - 1 : 0;
        Vector2Int? kingPos = state.FindKing(isWhite);
        if (!kingPos.HasValue || kingPos.Value.y != backRank)
        {
            return false;
        }

        GetCastlingRookFiles(state, kingPos.Value.x, out int kingSideRookFile, out int queenSideRookFile);
        int rookFile = kingSide ? kingSideRookFile : queenSideRookFile;
        BoardState.PieceSnapshot? rook = state.GetPieceAt(new Vector2Int(rookFile, backRank));
        return rook.HasValue && rook.Value.type == ChessPiece.PieceType.Rook && rook.Value.isWhite == isWhite;
    }

    private static void GetCastlingRookFiles(BoardState state, int kingFile, out int kingSideRookFile, out int queenSideRookFile)
    {
        int leftDistance = kingFile;
        int rightDistance = (state.boardWidth - 1) - kingFile;
        bool kingSideIsRight = rightDistance <= leftDistance;

        kingSideRookFile = kingSideIsRight ? state.boardWidth - 1 : 0;
        queenSideRookFile = kingSideIsRight ? 0 : state.boardWidth - 1;
    }

    private static bool HasValidEnPassantTarget(BoardState state, bool isWhiteTurn, Vector2Int target)
    {
        if (target.x < 0 || target.x >= state.boardWidth || target.y < 0 || target.y >= state.boardHeight)
        {
            return false;
        }

        if (state.IsOccupied(target))
        {
            return false;
        }

        int capturingPawnY = isWhiteTurn ? target.y + 1 : target.y - 1;
        if (capturingPawnY < 0 || capturingPawnY >= state.boardHeight)
        {
            return false;
        }

        bool capturingWhite = isWhiteTurn;
        int leftFile = target.x - 1;
        int rightFile = target.x + 1;

        if (leftFile >= 0)
        {
            BoardState.PieceSnapshot? leftPawn = state.GetPieceAt(new Vector2Int(leftFile, capturingPawnY));
            if (leftPawn.HasValue && leftPawn.Value.type == ChessPiece.PieceType.Pawn && leftPawn.Value.isWhite == capturingWhite)
            {
                return true;
            }
        }

        if (rightFile < state.boardWidth)
        {
            BoardState.PieceSnapshot? rightPawn = state.GetPieceAt(new Vector2Int(rightFile, capturingPawnY));
            if (rightPawn.HasValue && rightPawn.Value.type == ChessPiece.PieceType.Pawn && rightPawn.Value.isWhite == capturingWhite)
            {
                return true;
            }
        }

        return false;
    }

    private static string ToAlgebraicSquare(Vector2Int pos)
    {
        char file = (char)('a' + pos.x);
        int rank = 8 - pos.y;
        return $"{file}{rank}";
    }

    private static char GetFenSymbol(ChessPiece.PieceType type)
    {
        return type switch
        {
            ChessPiece.PieceType.Pawn => 'p',
            ChessPiece.PieceType.Knight => 'n',
            ChessPiece.PieceType.Bishop => 'b',
            ChessPiece.PieceType.Rook => 'r',
            ChessPiece.PieceType.Queen => 'q',
            ChessPiece.PieceType.King => 'k',
            _ => 'p'
        };
    }
}