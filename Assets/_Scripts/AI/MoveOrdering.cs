using System.Collections.Generic;
using UnityEngine;
public static class MoveOrdering
{
    public static void SortMoves(
        List<AIMove> moves,
        BoardState state,
        bool isWhiteTurn,
        int ply,
        KillerHeuristic killerHeuristic,
        HistoryHeuristic historyHeuristic)
    {
        moves.Sort((move1, move2) =>
        {
            int score1 = GetMoveScore(move1, state, isWhiteTurn, ply, killerHeuristic, historyHeuristic);
            int score2 = GetMoveScore(move2, state, isWhiteTurn, ply, killerHeuristic, historyHeuristic);
            return score2.CompareTo(score1);
        });
    }

    private static int GetMoveScore(
        AIMove move,
        BoardState state,
        bool isWhiteTurn,
        int ply,
        KillerHeuristic killerHeuristic,
        HistoryHeuristic historyHeuristic)
    {
        int score = 0;
        bool isCapture = false;

        var targetPiece = state.GetPieceAt(move.to);
        if (targetPiece.HasValue)
        {
            isCapture = true;
            int capturedValue = GetPieceValue(targetPiece.Value.type);
            var movingPiece = state.GetPieceAt(move.from);
            int movingValue = movingPiece.HasValue ? GetPieceValue(movingPiece.Value.type) : 0;

            score += capturedValue * 10 - movingValue;
        }

        var moving = state.GetPieceAt(move.from);
        if (moving.HasValue && moving.Value.type == ChessPiece.PieceType.Pawn)
        {
            if ((isWhiteTurn && move.to.y == 0) || (!isWhiteTurn && move.to.y == 7))
            {
                score += 800;
            }
        }

        if (IsCenterSquare(move.to))
        {
            score += 20;
        }

        if (!isCapture)
        {
            if (killerHeuristic != null)
            {
                score += killerHeuristic.GetBonus(ply, move);
            }

            if (historyHeuristic != null)
            {
                score += historyHeuristic.GetBonus(move);
            }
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
