using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Easy-level AI: picks a random legal move from the current position.
/// </summary>
public static class RandomAIPlayer
{
    public static bool TryPickMove(BoardState state, bool isWhiteTurn, out AIMove move)
    {
        List<AIMove> legalMoves = new List<AIMove>();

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

                List<Vector2Int> pseudoLegal = RulesEngine.GetPseudoLegalMoves(state, from, piece.Value.type);
                foreach (Vector2Int to in pseudoLegal)
                {
                    if (RulesEngine.IsMoveLegal(state, from, to, isWhiteTurn))
                    {
                        legalMoves.Add(new AIMove(from, to));
                    }
                }
            }
        }

        if (legalMoves.Count == 0)
        {
            move = default;
            return false;
        }

        int pick = Random.Range(0, legalMoves.Count);
        move = legalMoves[pick];
        return true;
    }
}
