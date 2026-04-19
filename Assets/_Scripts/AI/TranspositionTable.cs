using System.Collections.Generic;
public class TranspositionTable
{
    public enum Flag
    {
        Exact,
        LowerBound,
        UpperBound
    }

    public struct Entry
    {
        public int depth;
        public int score;
        public Flag flag;

        public Entry(int depth, int score, Flag flag)
        {
            this.depth = depth;
            this.score = score;
            this.flag = flag;
        }
    }

    private Dictionary<ulong, Entry> table = new Dictionary<ulong, Entry>();

    public void Clear()
    {
        table.Clear();
    }

    public bool TryGetEntry(ulong hash, int depth, out int score)
    {
        if (table.TryGetValue(hash, out var entry))
        {
            if (entry.depth >= depth)
            {
                score = entry.score;
                return true;
            }
        }

        score = 0;
        return false;
    }

    public void StoreEntry(ulong hash, int depth, int score, Flag flag)
    {
        if (!table.ContainsKey(hash) || table[hash].depth <= depth)
        {
            table[hash] = new Entry(depth, score, flag);
        }
    }

    public int GetTableSize()
    {
        return table.Count;
    }
}
