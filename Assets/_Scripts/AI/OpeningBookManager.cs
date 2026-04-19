using System;
using System.Collections.Generic;
using UnityEngine;
public static class OpeningBookManager
{
    [Serializable]
    private sealed class OpeningBookFile
    {
        public List<OpeningBookEntry> entries;
    }

    [Serializable]
    private sealed class OpeningBookEntry
    {
        public string key;
        public string zobrist;
        public List<OpeningBookMove> moves;
    }

    [Serializable]
    private sealed class OpeningBookMove
    {
        public string uci;
        public int fromX;
        public int fromY;
        public int toX;
        public int toY;
        public int weight = 1;
    }

    private struct WeightedMove
    {
        public AIMove move;
        public int weight;

        public WeightedMove(AIMove move, int weight)
        {
            this.move = move;
            this.weight = Mathf.Max(1, weight);
        }
    }

    private static readonly Dictionary<ulong, List<WeightedMove>> BookByHash = new Dictionary<ulong, List<WeightedMove>>();
    private static string loadedResourcePath;
    private static bool isLoaded;

    public static bool TryGetBookMove(
        BoardState state,
        bool isWhiteTurn,
        int maxBookPlies,
        string resourcePath,
        out AIMove bookMove)
    {
        bookMove = default;
        if (state == null || maxBookPlies <= 0)
        {
            return false;
        }

        int currentPly = GetCurrentPly(state);
        if (currentPly >= maxBookPlies)
        {
            return false;
        }

        EnsureLoaded(resourcePath);
        if (!isLoaded)
        {
            return false;
        }

        ulong hash = Zobrist.GetHash(state);
        if (!BookByHash.TryGetValue(hash, out List<WeightedMove> candidates) || candidates.Count == 0)
        {
            return false;
        }

        List<WeightedMove> legalCandidates = new List<WeightedMove>(candidates.Count);
        foreach (WeightedMove candidate in candidates)
        {
            if (RulesEngine.IsMoveLegal(state, candidate.move.from, candidate.move.to, isWhiteTurn))
            {
                legalCandidates.Add(candidate);
            }
        }

        if (legalCandidates.Count == 0)
        {
            return false;
        }

        int totalWeight = 0;
        foreach (WeightedMove candidate in legalCandidates)
        {
            totalWeight += Mathf.Max(1, candidate.weight);
        }

        int pick = UnityEngine.Random.Range(0, Mathf.Max(1, totalWeight));
        int cumulative = 0;
        foreach (WeightedMove candidate in legalCandidates)
        {
            cumulative += Mathf.Max(1, candidate.weight);
            if (pick < cumulative)
            {
                bookMove = candidate.move;
                return true;
            }
        }

        bookMove = legalCandidates[0].move;
        return true;
    }

    private static int GetCurrentPly(BoardState state)
    {
        int plyFromMoves = Mathf.Max(0, (state.fullmoveNumber - 1) * 2);
        return plyFromMoves + (state.isWhiteTurn ? 0 : 1);
    }

    private static void EnsureLoaded(string resourcePath)
    {
        string normalizedPath = string.IsNullOrWhiteSpace(resourcePath) ? "AI/opening_book" : resourcePath;
        if (isLoaded && string.Equals(loadedResourcePath, normalizedPath, StringComparison.Ordinal))
        {
            return;
        }

        BookByHash.Clear();
        isLoaded = false;
        loadedResourcePath = normalizedPath;

        TextAsset asset = Resources.Load<TextAsset>(normalizedPath);
        if (asset == null)
        {
            Debug.LogWarning($"[OpeningBook] Could not load Resources/{normalizedPath}.json");
            return;
        }

        OpeningBookFile parsed;
        try
        {
            parsed = JsonUtility.FromJson<OpeningBookFile>(asset.text);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[OpeningBook] JSON parse error: {ex.Message}");
            return;
        }

        if (parsed?.entries == null)
        {
            Debug.LogWarning("[OpeningBook] No entries found in opening book JSON.");
            return;
        }

        foreach (OpeningBookEntry entry in parsed.entries)
        {
            if (entry == null || entry.moves == null || entry.moves.Count == 0)
            {
                continue;
            }

            string keyString = !string.IsNullOrWhiteSpace(entry.key) ? entry.key : entry.zobrist;
            if (!ulong.TryParse(keyString, out ulong hash))
            {
                continue;
            }

            if (!BookByHash.TryGetValue(hash, out List<WeightedMove> bucket))
            {
                bucket = new List<WeightedMove>();
                BookByHash[hash] = bucket;
            }

            foreach (OpeningBookMove moveEntry in entry.moves)
            {
                if (TryParseBookMove(moveEntry, out AIMove move))
                {
                    bucket.Add(new WeightedMove(move, Mathf.Max(1, moveEntry.weight)));
                }
            }
        }

        isLoaded = true;
        Debug.Log($"[OpeningBook] Loaded {BookByHash.Count} positions from Resources/{normalizedPath}.json");
    }

    private static bool TryParseBookMove(OpeningBookMove moveEntry, out AIMove move)
    {
        move = default;
        if (moveEntry == null)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(moveEntry.uci) && TryParseUci(moveEntry.uci, out move))
        {
            return true;
        }

        Vector2Int from = new Vector2Int(moveEntry.fromX, moveEntry.fromY);
        Vector2Int to = new Vector2Int(moveEntry.toX, moveEntry.toY);
        if (!IsInBounds(from) || !IsInBounds(to))
        {
            return false;
        }

        move = new AIMove(from, to);
        return true;
    }

    private static bool TryParseUci(string uci, out AIMove move)
    {
        move = default;
        if (string.IsNullOrWhiteSpace(uci) || uci.Length < 4)
        {
            return false;
        }

        if (!TryParseSquare(uci.Substring(0, 2), out Vector2Int from))
        {
            return false;
        }

        if (!TryParseSquare(uci.Substring(2, 2), out Vector2Int to))
        {
            return false;
        }

        move = new AIMove(from, to);
        return true;
    }

    private static bool TryParseSquare(string square, out Vector2Int pos)
    {
        pos = default;
        if (string.IsNullOrWhiteSpace(square) || square.Length != 2)
        {
            return false;
        }

        char file = char.ToLowerInvariant(square[0]);
        char rank = square[1];
        if (file < 'a' || file > 'h' || rank < '1' || rank > '8')
        {
            return false;
        }

        int x = file - 'a';
        int y = 8 - (rank - '0');
        pos = new Vector2Int(x, y);
        return IsInBounds(pos);
    }

    private static bool IsInBounds(Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < 8 && pos.y >= 0 && pos.y < 8;
    }
}
