using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
public static class EndgameTablebaseService
{
    private const int MaxSupportedPieces = 7;

    [Serializable]
    private sealed class TablebaseResponse
    {
        public TablebaseMove[] moves;
    }

    [Serializable]
    private sealed class TablebaseMove
    {
        public string uci;
    }

    public static IEnumerator TryGetMoveCoroutine(
        BoardState state,
        bool isWhiteTurn,
        int timeoutMs,
        Action<bool, AIMove, string> onCompleted,
        string endpoint = "https://tablebase.lichess.ovh/standard")
    {
        yield return TryGetMoveCoroutine(
            state,
            isWhiteTurn,
            MaxSupportedPieces,
            timeoutMs,
            move =>
            {
                if (move.HasValue)
                {
                    onCompleted?.Invoke(true, move.Value, string.Empty);
                }
                else
                {
                    onCompleted?.Invoke(false, default, "Tablebase returned null.");
                }
            },
            endpoint);
    }

    public static IEnumerator TryGetMoveCoroutine(
        BoardState state,
        bool isWhiteTurn,
        int pieceThreshold,
        int timeoutMs,
        Action<AIMove?> onCompleted,
        string endpoint = "https://tablebase.lichess.ovh/standard")
    {
        if (state == null)
        {
            onCompleted?.Invoke(null);
            yield break;
        }

        int pieceCount = CountPiecesOnBoard(state);
        int effectiveThreshold = Mathf.Min(MaxSupportedPieces, Mathf.Max(0, pieceThreshold));
        if (pieceCount > effectiveThreshold)
        {
            onCompleted?.Invoke(null);
            yield break;
        }

        string fen = FENUtility.BuildFen(state, isWhiteTurn);
        if (string.IsNullOrWhiteSpace(fen))
        {
            onCompleted?.Invoke(null);
            yield break;
        }

        string url = $"{endpoint}?fen={UnityWebRequest.EscapeURL(fen)}";
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            var operation = request.SendWebRequest();
            float deadline = Time.realtimeSinceStartup + Mathf.Max(50, timeoutMs) / 1000f;

            while (!operation.isDone)
            {
                if (Time.realtimeSinceStartup >= deadline)
                {
                    request.Abort();
                    onCompleted?.Invoke(null);
                    yield break;
                }

                yield return null;
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                onCompleted?.Invoke(null);
                yield break;
            }

            TablebaseResponse response;
            try
            {
                response = JsonUtility.FromJson<TablebaseResponse>(request.downloadHandler.text);
            }
            catch (Exception)
            {
                onCompleted?.Invoke(null);
                yield break;
            }

            if (response?.moves == null || response.moves.Length == 0)
            {
                onCompleted?.Invoke(null);
                yield break;
            }

            for (int i = 0; i < response.moves.Length; i++)
            {
                TablebaseMove candidate = response.moves[i];
                if (candidate == null || string.IsNullOrWhiteSpace(candidate.uci))
                {
                    continue;
                }

                if (!TryParseUci(candidate.uci, out AIMove move))
                {
                    continue;
                }

                if (RulesEngine.IsMoveLegal(state, move.from, move.to, isWhiteTurn))
                {
                    onCompleted?.Invoke(move);
                    yield break;
                }
            }

            onCompleted?.Invoke(null);
        }
    }

    private static int CountPiecesOnBoard(BoardState state)
    {
        if (state == null)
        {
            return 0;
        }

        int count = 0;
        for (int x = 0; x < state.boardWidth; x++)
        {
            for (int y = 0; y < state.boardHeight; y++)
            {
                if (state.GetPieceAt(new Vector2Int(x, y)).HasValue)
                {
                    count++;
                }
            }
        }

        return count;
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
        return pos.x >= 0 && pos.x < 8 && pos.y >= 0 && pos.y < 8;
    }
}
