using System.Collections.Generic;

/// <summary>
/// Transposition Table: lưu cache kết quả Minimax cho các vị trí đã tính
/// Sử dụng Zobrist hash làm key.
/// Giảm 30-50% lượng tính toán bằng cách tránh tính lại các vị trí trùng lặp.
/// </summary>
public class TranspositionTable
{
    public enum Flag
    {
        Exact,      // Score chính xác
        LowerBound, // Score >= alpha
        UpperBound  // Score <= beta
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
            // Chỉ sử dụng nếu depth lưu >= depth cần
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
        // Chỉ lưu nếu depth mới > depth cũ (hoặc chưa có)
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
