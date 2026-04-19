using UnityEngine;
public sealed class KillerHeuristic
{
    private readonly AIMove[,] killerMoves;
    private readonly bool[,] hasKiller;

    public KillerHeuristic(int maxPly)
    {
        int size = Mathf.Max(8, maxPly);
        killerMoves = new AIMove[size, 2];
        hasKiller = new bool[size, 2];
    }

    public void Reset()
    {
        for (int ply = 0; ply < hasKiller.GetLength(0); ply++)
        {
            hasKiller[ply, 0] = false;
            hasKiller[ply, 1] = false;
        }
    }

    public void Record(int ply, AIMove move)
    {
        if (!IsPlyValid(ply))
        {
            return;
        }

        if (hasKiller[ply, 0] && IsSameMove(killerMoves[ply, 0], move))
        {
            return;
        }

        killerMoves[ply, 1] = killerMoves[ply, 0];
        hasKiller[ply, 1] = hasKiller[ply, 0];

        killerMoves[ply, 0] = move;
        hasKiller[ply, 0] = true;
    }

    public int GetBonus(int ply, AIMove move)
    {
        if (!IsPlyValid(ply))
        {
            return 0;
        }

        if (hasKiller[ply, 0] && IsSameMove(killerMoves[ply, 0], move))
        {
            return 900;
        }

        if (hasKiller[ply, 1] && IsSameMove(killerMoves[ply, 1], move))
        {
            return 700;
        }

        return 0;
    }

    private bool IsPlyValid(int ply)
    {
        return ply >= 0 && ply < hasKiller.GetLength(0);
    }

    private static bool IsSameMove(AIMove a, AIMove b)
    {
        return a.from == b.from && a.to == b.to;
    }
}