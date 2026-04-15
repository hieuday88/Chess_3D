using System;
using UnityEngine;

/// <summary>
/// Zobrist Hashing: mỗi (position, piece, color) có một random 64-bit value.
/// XOR các values của tất cả pieces => hash duy nhất cho mỗi board state.
/// </summary>
public static class Zobrist
{
    private static ulong[,,] piecesHash;  // [x, y, piece_type_and_color]
    private static ulong whiteToMoveHash;
    private static ulong[] castlingRightsHash = new ulong[4];
    private static ulong[] enPassantFileHash = new ulong[8];
    private static bool initialized = false;

    private static System.Random random = new System.Random(12345);

    public static void Initialize()
    {
        if (initialized) return;

        // Pieces hash: 8x8 board * 12 piece types (6 types * 2 colors)
        piecesHash = new ulong[8, 8, 12];
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                for (int piece = 0; piece < 12; piece++)
                {
                    piecesHash[x, y, piece] = RandomUlong();
                }
            }
        }

        whiteToMoveHash = RandomUlong();

        for (int i = 0; i < 4; i++)
        {
            castlingRightsHash[i] = RandomUlong();
        }

        for (int i = 0; i < 8; i++)
        {
            enPassantFileHash[i] = RandomUlong();
        }

        initialized = true;
    }

    private static ulong RandomUlong()
    {
        byte[] buffer = new byte[8];
        random.NextBytes(buffer);
        return BitConverter.ToUInt64(buffer, 0);
    }

    public static ulong GetHash(BoardState state)
    {
        if (!initialized) Initialize();

        ulong hash = 0;

        // Hash pieces
        for (int x = 0; x < state.boardWidth; x++)
        {
            for (int y = 0; y < state.boardHeight; y++)
            {
                var piece = state.GetPieceAt(new Vector2Int(x, y));
                if (piece.HasValue)
                {
                    int pieceIndex = GetPieceIndex(piece.Value.type, piece.Value.isWhite);
                    hash ^= piecesHash[x, y, pieceIndex];
                }
            }
        }

        // Hash white to move
        if (state.isWhiteTurn)
        {
            hash ^= whiteToMoveHash;
        }

        // Hash castling rights
        for (int i = 0; i < 4; i++)
        {
            if (state.castlingRights[i])
            {
                hash ^= castlingRightsHash[i];
            }
        }

        // Hash en passant
        if (state.enPassantTarget != new Vector2Int(-1, -1))
        {
            hash ^= enPassantFileHash[state.enPassantTarget.x];
        }

        return hash;
    }

    private static int GetPieceIndex(ChessPiece.PieceType type, bool isWhite)
    {
        int baseIndex = type switch
        {
            ChessPiece.PieceType.Pawn => 0,
            ChessPiece.PieceType.Knight => 1,
            ChessPiece.PieceType.Bishop => 2,
            ChessPiece.PieceType.Rook => 3,
            ChessPiece.PieceType.Queen => 4,
            ChessPiece.PieceType.King => 5,
            _ => 0
        };
        return baseIndex * 2 + (isWhite ? 0 : 1);
    }
}
