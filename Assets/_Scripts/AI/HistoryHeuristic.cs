using UnityEngine;
public sealed class HistoryHeuristic
{
    private const int BoardSize = 8;
    private const int SquareCount = 64;
    private const int MaxHistoryScore = 200000;
    private const int DecayEverySearches = 8;

    private readonly int[,] history = new int[SquareCount, SquareCount];
    private int searchesSinceDecay;

    public void OnNewSearch()
    {
        searchesSinceDecay++;
        if (searchesSinceDecay < DecayEverySearches)
        {
            return;
        }

        Decay();
        searchesSinceDecay = 0;
    }

    public void Record(AIMove move, int depth)
    {
        if (!IsInBounds(move.from) || !IsInBounds(move.to))
        {
            return;
        }

        int fromIndex = ToSquareIndex(move.from);
        int toIndex = ToSquareIndex(move.to);
        int bonus = Mathf.Clamp(depth * depth * 4, 4, 2048);

        int current = history[fromIndex, toIndex];
        history[fromIndex, toIndex] = Mathf.Min(MaxHistoryScore, current + bonus);
    }

    public int GetBonus(AIMove move)
    {
        if (!IsInBounds(move.from) || !IsInBounds(move.to))
        {
            return 0;
        }

        int fromIndex = ToSquareIndex(move.from);
        int toIndex = ToSquareIndex(move.to);
        int raw = history[fromIndex, toIndex];

        return Mathf.Clamp(raw / 32, 0, 600);
    }

    private void Decay()
    {
        for (int from = 0; from < SquareCount; from++)
        {
            for (int to = 0; to < SquareCount; to++)
            {
                history[from, to] /= 2;
            }
        }
    }

    private static int ToSquareIndex(Vector2Int pos)
    {
        return pos.y * BoardSize + pos.x;
    }

    private static bool IsInBounds(Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < BoardSize && pos.y >= 0 && pos.y < BoardSize;
    }
}