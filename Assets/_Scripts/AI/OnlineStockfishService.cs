using System;
using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;
public static class OnlineStockfishService
{
    private const int ErrorResponseSnippetLength = 360;

    private enum RequestStyle
    {
        JsonPost,
        QueryGetFenDepthMovetime,
        QueryGetFenDepthTime,
        QueryGetFenDepth,
        QueryGetFenTime
    }

    [Serializable]
    private sealed class StockfishRequest
    {
        public string fen;
        public int depth;
        public int movetime;
    }

    private sealed class StockfishAttemptResult
    {
        public bool success;
        public bool isTransportError;
        public long responseCode;
        public string responseText;
        public string transportError;
    }

    public static IEnumerator TryGetBestMoveCoroutine(
        BoardState state,
        bool isWhiteTurn,
        int depth,
        int movetimeMs,
        int timeoutMs,
        Action<bool, AIMove, string> onCompleted,
        string endpoint)
    {
        if (state == null)
        {
            onCompleted?.Invoke(false, default, "Board state is null.");
            yield break;
        }

        string fen = FENUtility.BuildFen(state, isWhiteTurn);
        if (string.IsNullOrWhiteSpace(fen))
        {
            onCompleted?.Invoke(false, default, "Could not build FEN.");
            yield break;
        }

        if (string.IsNullOrWhiteSpace(endpoint))
        {
            onCompleted?.Invoke(false, default, "Stockfish endpoint is empty.");
            yield break;
        }

        int clampedDepth = Mathf.Max(1, depth);
        int endpointDepth = ClampDepthForEndpoint(endpoint, clampedDepth);
        int clampedMovetime = Mathf.Max(1, movetimeMs);
        StockfishRequest body = new StockfishRequest
        {
            fen = fen,
            depth = endpointDepth,
            movetime = clampedMovetime
        };

        string payload = JsonUtility.ToJson(body);
        RequestStyle[] styles = BuildRequestStyles(endpoint);
        string lastError = string.Empty;
        string bestError = string.Empty;

        for (int i = 0; i < styles.Length; i++)
        {
            RequestStyle style = styles[i];
            StockfishAttemptResult attempt = null;
            yield return SendRequestAttemptCoroutine(endpoint, fen, endpointDepth, clampedMovetime, payload, timeoutMs, style, result => attempt = result);

            if (attempt == null)
            {
                lastError = "Online Stockfish internal error: empty attempt result.";
                if (string.IsNullOrWhiteSpace(bestError))
                {
                    bestError = lastError;
                }
                continue;
            }

            if (attempt.isTransportError)
            {
                lastError = $"Online Stockfish network error (style={style}): {attempt.transportError} (HTTP {attempt.responseCode}). Raw response: {Truncate(attempt.responseText, ErrorResponseSnippetLength)}";
                if (string.IsNullOrWhiteSpace(bestError) || IsHigherPriorityError(lastError, bestError))
                {
                    bestError = lastError;
                }
                continue;
            }

            string responseText = attempt.responseText ?? string.Empty;
            if (TryExtractBestMoveUci(responseText, out string uci))
            {
                try
                {
                    if (!TryParseUci(uci, out AIMove move))
                    {
                        onCompleted?.Invoke(false, default, "Online Stockfish returned invalid UCI format.");
                        yield break;
                    }

                    if (!RulesEngine.IsMoveLegal(state, move.from, move.to, isWhiteTurn))
                    {
                        onCompleted?.Invoke(false, default, "Online Stockfish move is illegal in local rules.");
                        yield break;
                    }

                    onCompleted?.Invoke(true, move, string.Empty);
                    yield break;
                }
                catch (Exception ex)
                {
                    onCompleted?.Invoke(false, default, $"Online Stockfish parse error: {ex.Message} FEN: {fen}");
                    yield break;
                }
            }

            bool looksLikeMissingParameter = LooksLikeMissingParameterError(responseText);
            if (looksLikeMissingParameter && i < styles.Length - 1)
            {
                lastError = $"Online Stockfish returned missing-parameter error (style={style}). Raw response: {Truncate(responseText, ErrorResponseSnippetLength)}";
                if (string.IsNullOrWhiteSpace(bestError))
                {
                    bestError = lastError;
                }
                continue;
            }

            lastError = $"Online Stockfish parse/format error (style={style}): response missing UCI move (HTTP {attempt.responseCode}). FEN: {fen} Raw response: {Truncate(responseText, ErrorResponseSnippetLength)}";
            if (string.IsNullOrWhiteSpace(bestError) || IsHigherPriorityError(lastError, bestError))
            {
                bestError = lastError;
            }
        }

        onCompleted?.Invoke(false, default, string.IsNullOrWhiteSpace(bestError) ? lastError : bestError);
    }

    private static RequestStyle[] BuildRequestStyles(string endpoint)
    {
        if (!string.IsNullOrWhiteSpace(endpoint) && endpoint.IndexOf("stockfish.online", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return new[]
            {
                RequestStyle.QueryGetFenDepthMovetime,
                RequestStyle.QueryGetFenDepthTime,
                RequestStyle.QueryGetFenTime,
                RequestStyle.QueryGetFenDepth
            };
        }

        if (!string.IsNullOrWhiteSpace(endpoint) && endpoint.IndexOf("chess-api.com", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return new[]
            {
                RequestStyle.JsonPost
            };
        }

        return new[]
        {
            RequestStyle.JsonPost,
            RequestStyle.QueryGetFenDepthMovetime,
            RequestStyle.QueryGetFenDepthTime,
            RequestStyle.QueryGetFenDepth
        };
    }

    private static IEnumerator SendRequestAttemptCoroutine(
        string endpoint,
        string fen,
        int depth,
        int movetimeMs,
        string jsonPayload,
        int timeoutMs,
        RequestStyle style,
        Action<StockfishAttemptResult> onCompleted)
    {
        string finalUrl = BuildUrl(endpoint, fen, depth, movetimeMs, style);
        string method = style == RequestStyle.JsonPost ? UnityWebRequest.kHttpVerbPOST : UnityWebRequest.kHttpVerbGET;

        using (UnityWebRequest request = new UnityWebRequest(finalUrl, method))
        {
            if (style == RequestStyle.JsonPost)
            {
                byte[] payloadBytes = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
                request.uploadHandler = new UploadHandlerRaw(payloadBytes);
                request.SetRequestHeader("Content-Type", "application/json");
            }

            request.downloadHandler = new DownloadHandlerBuffer();

            var op = request.SendWebRequest();
            float deadline = Time.realtimeSinceStartup + Mathf.Max(50, timeoutMs) / 1000f;

            while (!op.isDone)
            {
                if (Time.realtimeSinceStartup >= deadline)
                {
                    request.Abort();
                    onCompleted?.Invoke(new StockfishAttemptResult
                    {
                        success = false,
                        isTransportError = true,
                        responseCode = request.responseCode,
                        responseText = request.downloadHandler?.text ?? string.Empty,
                        transportError = $"timeout after {timeoutMs}ms"
                    });
                    yield break;
                }

                yield return null;
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                onCompleted?.Invoke(new StockfishAttemptResult
                {
                    success = false,
                    isTransportError = true,
                    responseCode = request.responseCode,
                    responseText = request.downloadHandler?.text ?? string.Empty,
                    transportError = request.error
                });
                yield break;
            }

            onCompleted?.Invoke(new StockfishAttemptResult
            {
                success = true,
                isTransportError = false,
                responseCode = request.responseCode,
                responseText = request.downloadHandler?.text ?? string.Empty,
                transportError = string.Empty
            });
        }
    }

    private static string BuildUrl(string endpoint, string fen, int depth, int movetimeMs, RequestStyle style)
    {
        if (style == RequestStyle.JsonPost)
        {
            return endpoint;
        }

        string separator = endpoint.Contains("?") ? "&" : "?";
        string encodedFen = UnityWebRequest.EscapeURL(fen);
        string encodedDepth = UnityWebRequest.EscapeURL(depth.ToString());
        string encodedMovetime = UnityWebRequest.EscapeURL(movetimeMs.ToString());

        if (style == RequestStyle.QueryGetFenDepthTime)
        {
            return $"{endpoint}{separator}fen={encodedFen}&depth={encodedDepth}&time={encodedMovetime}";
        }

        if (style == RequestStyle.QueryGetFenDepth)
        {
            return $"{endpoint}{separator}fen={encodedFen}&depth={encodedDepth}";
        }

        if (style == RequestStyle.QueryGetFenTime)
        {
            return $"{endpoint}{separator}fen={encodedFen}&time={encodedMovetime}";
        }

        return $"{endpoint}{separator}fen={encodedFen}&depth={encodedDepth}&movetime={encodedMovetime}";
    }

    private static bool IsHigherPriorityError(string candidate, string current)
    {
        int candidateRank = GetErrorPriorityRank(candidate);
        int currentRank = GetErrorPriorityRank(current);
        return candidateRank > currentRank;
    }

    private static int GetErrorPriorityRank(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        string normalized = text.ToLowerInvariant();
        if (normalized.Contains("429") || normalized.Contains("too many requests") || normalized.Contains("high_usage") || normalized.Contains("rate limit"))
        {
            return 5;
        }

        if (normalized.Contains("401") || normalized.Contains("unauthorized") || normalized.Contains("403") || normalized.Contains("access denied"))
        {
            return 4;
        }

        if (normalized.Contains("404") || normalized.Contains("cannot get") || normalized.Contains("missing parameter"))
        {
            return 3;
        }

        if (normalized.Contains("timeout") || normalized.Contains("network"))
        {
            return 2;
        }

        if (normalized.Contains("parse") || normalized.Contains("format"))
        {
            return 1;
        }

        return 1;
    }

    private static bool LooksLikeMissingParameterError(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
        {
            return false;
        }

        string normalized = responseText.ToLowerInvariant();
        return normalized.Contains("missing parameter") ||
               normalized.Contains("missing params") ||
               normalized.Contains("required parameter") ||
               normalized.Contains("\"success\":false");
    }

    private static int ClampDepthForEndpoint(string endpoint, int requestedDepth)
    {
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            return Mathf.Max(1, requestedDepth);
        }

        if (endpoint.IndexOf("stockfish.online", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            // stockfish.online v2.php rejects depth >= 16
            return Mathf.Clamp(requestedDepth, 1, 15);
        }

        return Mathf.Max(1, requestedDepth);
    }

    private static bool TryExtractBestMoveUci(string json, out string uci)
    {
        uci = string.Empty;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        Match m = Regex.Match(
            json,
            "\"(?:bestmove|bestMove|move|uci|lan)\"\\s*:\\s*\"([a-h][1-8][a-h][1-8][qrbn]?)\"",
            RegexOptions.IgnoreCase);

        if (m.Success && m.Groups.Count >= 2)
        {
            uci = m.Groups[1].Value;
            return !string.IsNullOrWhiteSpace(uci);
        }

        Match nestedBestMove = Regex.Match(
            json,
            "\"(?:bestmove|bestMove)\"\\s*:\\s*\\{[^}]*?\"(?:uci|move|lan)\"\\s*:\\s*\"([a-h][1-8][a-h][1-8][qrbn]?)\"",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (nestedBestMove.Success && nestedBestMove.Groups.Count >= 2)
        {
            uci = nestedBestMove.Groups[1].Value;
            return !string.IsNullOrWhiteSpace(uci);
        }

        Match movesArray = Regex.Match(
            json,
            "\"moves\"\\s*:\\s*\\[\\s*\"([a-h][1-8][a-h][1-8][qrbn]?)\"",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (movesArray.Success && movesArray.Groups.Count >= 2)
        {
            uci = movesArray.Groups[1].Value;
            return !string.IsNullOrWhiteSpace(uci);
        }

        Match pvMatch = Regex.Match(
            json,
            "\"(?:pv|line|principalVariation)\"\\s*:\\s*\"([^\"]+)\"",
            RegexOptions.IgnoreCase);
        if (pvMatch.Success && pvMatch.Groups.Count >= 2 && TryExtractFirstUciFromMoveLine(pvMatch.Groups[1].Value, out uci))
        {
            return true;
        }

        Match quotedMoveField = Regex.Match(
            json,
            "\"(?:bestmove|bestMove|best_move|move|uci|lan|pv|line|principalVariation)\"\\s*:\\s*\"([^\"]+)\"",
            RegexOptions.IgnoreCase);
        if (quotedMoveField.Success && quotedMoveField.Groups.Count >= 2 && TryExtractFirstUciFromMoveLine(quotedMoveField.Groups[1].Value, out uci))
        {
            return true;
        }

        Match bestMoveText = Regex.Match(
            json,
            "bestmove\\s+([a-h][1-8][a-h][1-8][qrbn]?)",
            RegexOptions.IgnoreCase);
        if (bestMoveText.Success && bestMoveText.Groups.Count >= 2)
        {
            uci = bestMoveText.Groups[1].Value;
            return !string.IsNullOrWhiteSpace(uci);
        }

        Match lanMatch = Regex.Match(
            json,
            "\"(?:from|fromSquare)\"\\s*:\\s*\"([a-h][1-8])\".*?\"(?:to|toSquare)\"\\s*:\\s*\"([a-h][1-8])\"(?:.*?\"(?:promotion|promo)\"\\s*:\\s*\"([qrbn])\")?",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        if (lanMatch.Success && lanMatch.Groups.Count >= 3)
        {
            string from = lanMatch.Groups[1].Value;
            string to = lanMatch.Groups[2].Value;
            string promotion = lanMatch.Groups.Count >= 4 ? lanMatch.Groups[3].Value : string.Empty;
            uci = string.IsNullOrWhiteSpace(promotion) ? $"{from}{to}" : $"{from}{to}{promotion}";
            return true;
        }

        Match dashedUciMatch = Regex.Match(
            json,
            @"\b([a-h][1-8])\s*[-_]\s*([a-h][1-8])\s*([qrbn])?\b",
            RegexOptions.IgnoreCase);
        if (dashedUciMatch.Success && dashedUciMatch.Groups.Count >= 3)
        {
            string from = dashedUciMatch.Groups[1].Value;
            string to = dashedUciMatch.Groups[2].Value;
            string promotion = dashedUciMatch.Groups.Count >= 4 ? dashedUciMatch.Groups[3].Value : string.Empty;
            uci = string.IsNullOrWhiteSpace(promotion) ? $"{from}{to}" : $"{from}{to}{promotion}";
            return true;
        }

        Match anyUciToken = Regex.Match(
            json,
            @"\b([a-h][1-8][a-h][1-8][qrbn]?)\b",
            RegexOptions.IgnoreCase);
        if (anyUciToken.Success && anyUciToken.Groups.Count >= 2)
        {
            uci = anyUciToken.Groups[1].Value;
            return !string.IsNullOrWhiteSpace(uci);
        }

        return false;
    }

    private static bool TryExtractFirstUciFromMoveLine(string line, out string uci)
    {
        uci = string.Empty;
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        Match token = Regex.Match(line, "([a-h][1-8][a-h][1-8][qrbn]?)", RegexOptions.IgnoreCase);
        if (!token.Success || token.Groups.Count < 2)
        {
            return false;
        }

        uci = token.Groups[1].Value;
        return !string.IsNullOrWhiteSpace(uci);
    }

    private static string Truncate(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
        {
            return text ?? string.Empty;
        }

        return text.Substring(0, Mathf.Max(0, maxLength)) + "...";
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