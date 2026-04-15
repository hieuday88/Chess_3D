using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Move Ordering: sắp xếp nước đi theo độ tốt để Alpha-Beta pruning hiệu quả hơn.
/// Nước tốt trước = cắt tỉa nhiều nhánh hơn.
/// Thứ tự ưu tiên: Capture > Check > Control Center > Normal moves
/// </summary>
public static class MoveOrdering
{
    public static void SortMoves(List<AIMove> moves, BoardState state, bool isWhiteTurn)
    {
        moves.Sort((move1, move2) =>
        {
            int score1 = GetMoveScore(move1, state, isWhiteTurn);
            int score2 = GetMoveScore(move2, state, isWhiteTurn);
            return score2.CompareTo(score1); // Descending (cao nhất trước)
        });
    }

    private static int GetMoveScore(AIMove move, BoardState state, bool isWhiteTurn)
    {
        int score = 0;

        // 1. Capture (bắt quân)
        var targetPiece = state.GetPieceAt(move.to);
        if (targetPiece.HasValue)
        {
            int capturedValue = GetPieceValue(targetPiece.Value.type);
            var movingPiece = state.GetPieceAt(move.from);
            int movingValue = movingPiece.HasValue ? GetPieceValue(movingPiece.Value.type) : 0;

            // Ưu tiên bắt quân có giá trị cao + bắt bằng quân giá trị thấp
            score += capturedValue * 10 - movingValue;
        }

        // 2. Pawn promotion (tốt lên quân)
        var moving = state.GetPieceAt(move.from);
        if (moving.HasValue && moving.Value.type == ChessPiece.PieceType.Pawn)
        {
            if ((isWhiteTurn && move.to.y == 0) || (!isWhiteTurn && move.to.y == 7))
            {
                score += 800; // Promotion là nước rất tốt
            }
        }

        // 3. Nước kiểm soát tâm bàn (d4, d5, e4, e5)
        if (IsCenterSquare(move.to))
        {
            score += 20;
        }

        return score;
    }

    private static int GetPieceValue(ChessPiece.PieceType type)
    {
        return type switch
        {
            ChessPiece.PieceType.Pawn => 100,
            ChessPiece.PieceType.Knight => 320,
            ChessPiece.PieceType.Bishop => 330,
            ChessPiece.PieceType.Rook => 500,
            ChessPiece.PieceType.Queen => 900,
            ChessPiece.PieceType.King => 20000,
            _ => 0
        };
    }

    private static bool IsCenterSquare(Vector2Int pos)
    {
        return (pos.x >= 3 && pos.x <= 4) && (pos.y >= 3 && pos.y <= 4);
    }
}
