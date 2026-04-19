using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;
public static class StockfishService
{
    public static Task<AIMove?> TryGetBestMoveAsync(
        string fen,
        BoardState state,
        bool isWhiteTurn,
        string enginePath,
        int depth,
        int movetimeMs,
        int timeoutMs,
        string engineArguments = "",
        string workingDirectory = null,
        CancellationToken cancellationToken = default)
    {
        return TryGetBestMoveInternalAsync(
            fen,
            state,
            isWhiteTurn,
            enginePath,
            depth,
            movetimeMs,
            timeoutMs,
            engineArguments,
            workingDirectory,
            cancellationToken);
    }

    public static Task<AIMove?> TryGetBestMoveAsync(
        BoardState state,
        bool isWhiteTurn,
        string enginePath,
        int depth,
        int movetimeMs,
        int timeoutMs,
        string engineArguments = "",
        string workingDirectory = null,
        CancellationToken cancellationToken = default)
    {
        string fen = FENUtility.BuildFen(state, isWhiteTurn);
        return TryGetBestMoveAsync(
            fen,
            state,
            isWhiteTurn,
            enginePath,
            depth,
            movetimeMs,
            timeoutMs,
            engineArguments,
            workingDirectory,
            cancellationToken);
    }

    public static IEnumerator TryGetBestMoveCoroutine(
        string fen,
        BoardState state,
        bool isWhiteTurn,
        string enginePath,
        int depth,
        int movetimeMs,
        int timeoutMs,
        Action<AIMove?> onCompleted,
        string engineArguments = "",
        string workingDirectory = null,
        CancellationToken cancellationToken = default)
    {
        Task<AIMove?> task = TryGetBestMoveAsync(
            fen,
            state,
            isWhiteTurn,
            enginePath,
            depth,
            movetimeMs,
            timeoutMs,
            engineArguments,
            workingDirectory,
            cancellationToken);

        while (!task.IsCompleted)
        {
            yield return null;
        }

        AIMove? result = null;
        try
        {
            result = task.Result;
        }
        catch
        {
            result = null;
        }

        onCompleted?.Invoke(result);
    }

    public static IEnumerator TryGetBestMoveCoroutine(
        BoardState state,
        bool isWhiteTurn,
        string enginePath,
        int depth,
        int movetimeMs,
        int timeoutMs,
        Action<AIMove?> onCompleted,
        string engineArguments = "",
        string workingDirectory = null,
        CancellationToken cancellationToken = default)
    {
        string fen = FENUtility.BuildFen(state, isWhiteTurn);
        return TryGetBestMoveCoroutine(
            fen,
            state,
            isWhiteTurn,
            enginePath,
            depth,
            movetimeMs,
            timeoutMs,
            onCompleted,
            engineArguments,
            workingDirectory,
            cancellationToken);
    }

    private static async Task<AIMove?> TryGetBestMoveInternalAsync(
        string fen,
        BoardState state,
        bool isWhiteTurn,
        string enginePath,
        int depth,
        int movetimeMs,
        int timeoutMs,
        string engineArguments,
        string workingDirectory,
        CancellationToken cancellationToken)
    {
        if (state == null || string.IsNullOrWhiteSpace(fen) || string.IsNullOrWhiteSpace(enginePath))
        {
            return null;
        }

        if (!File.Exists(enginePath))
        {
            Debug.LogWarning($"[Stockfish] Engine file not found: {enginePath}");
            return null;
        }

        int safeDepth = Mathf.Max(1, depth);
        int safeMovetimeMs = Mathf.Max(1, movetimeMs);
        int safeTimeoutMs = Mathf.Max(50, timeoutMs);
        Stopwatch stopwatch = Stopwatch.StartNew();

        using (Process process = CreateProcess(enginePath, engineArguments, workingDirectory))
        {
            TaskCompletionSource<bool> processExited = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource<bool> uciReady = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource<bool> readyOk = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource<string> bestMoveLine = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            string lastErrorLine = string.Empty;

            process.EnableRaisingEvents = true;
            process.Exited += (_, __) => processExited.TrySetResult(true);
            process.OutputDataReceived += (_, e) =>
            {
                if (string.IsNullOrWhiteSpace(e.Data))
                {
                    return;
                }

                string line = e.Data.Trim();
                if (line.Equals("uciok", StringComparison.OrdinalIgnoreCase))
                {
                    uciReady.TrySetResult(true);
                    return;
                }

                if (line.Equals("readyok", StringComparison.OrdinalIgnoreCase))
                {
                    readyOk.TrySetResult(true);
                    return;
                }

                if (line.StartsWith("bestmove", StringComparison.OrdinalIgnoreCase))
                {
                    bestMoveLine.TrySetResult(line);
                }
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                {
                    lastErrorLine = e.Data.Trim();
                }
            };

            try
            {
                if (!process.Start())
                {
                    return null;
                }

                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.StandardInput.AutoFlush = true;

                if (!await SendCommandAsync(process, "uci", stopwatch, safeTimeoutMs, cancellationToken, processExited))
                {
                    return null;
                }

                if (!await WaitForSignalAsync(uciReady.Task, processExited.Task, stopwatch, safeTimeoutMs, cancellationToken))
                {
                    return null;
                }

                if (!await SendCommandAsync(process, "isready", stopwatch, safeTimeoutMs, cancellationToken, processExited))
                {
                    return null;
                }

                if (!await WaitForSignalAsync(readyOk.Task, processExited.Task, stopwatch, safeTimeoutMs, cancellationToken))
                {
                    return null;
                }

                if (!await SendCommandAsync(process, "ucinewgame", stopwatch, safeTimeoutMs, cancellationToken, processExited))
                {
                    return null;
                }

                if (!await SendCommandAsync(process, $"position fen {fen}", stopwatch, safeTimeoutMs, cancellationToken, processExited))
                {
                    return null;
                }

                string goCommand = BuildGoCommand(safeDepth, safeMovetimeMs);
                if (!await SendCommandAsync(process, goCommand, stopwatch, safeTimeoutMs, cancellationToken, processExited))
                {
                    return null;
                }

                string line = await WaitForStringAsync(bestMoveLine.Task, processExited.Task, stopwatch, safeTimeoutMs, cancellationToken);
                if (string.IsNullOrWhiteSpace(line))
                {
                    return null;
                }

                try
                {
                    if (!TryParseBestMove(line, out AIMove move))
                    {
                        return null;
                    }

                    if (!RulesEngine.IsMoveLegal(state, move.from, move.to, isWhiteTurn))
                    {
                        return null;
                    }

                    return move;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Stockfish] UCI parse error: {ex.Message}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Stockfish] Process error: {ex.Message}");
                return null;
            }
            finally
            {
                if (!process.HasExited)
                {
                    try
                    {
                        process.Kill();
                    }
                    catch
                    {
                    }
                }

                if (!string.IsNullOrWhiteSpace(lastErrorLine))
                {
                    Debug.LogWarning($"[Stockfish] stderr: {lastErrorLine}");
                }
            }
        }
    }

    private static Process CreateProcess(string enginePath, string engineArguments, string workingDirectory)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo
        {
            FileName = enginePath,
            Arguments = engineArguments ?? string.Empty,
            WorkingDirectory = string.IsNullOrWhiteSpace(workingDirectory) ? Path.GetDirectoryName(enginePath) ?? string.Empty : workingDirectory,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };

        return new Process
        {
            StartInfo = startInfo
        };
    }

    private static string BuildGoCommand(int depth, int movetimeMs)
    {
        System.Text.StringBuilder builder = new System.Text.StringBuilder("go");
        if (depth > 0)
        {
            builder.Append(" depth ").Append(Mathf.Max(1, depth));
        }

        if (movetimeMs > 0)
        {
            builder.Append(" movetime ").Append(Mathf.Max(1, movetimeMs));
        }

        return builder.ToString();
    }

    private static async Task<bool> SendCommandAsync(
        Process process,
        string command,
        Stopwatch stopwatch,
        int timeoutMs,
        CancellationToken cancellationToken,
        TaskCompletionSource<bool> processExited)
    {
        if (process == null || process.HasExited)
        {
            return false;
        }

        try
        {
            await process.StandardInput.WriteLineAsync(command).ConfigureAwait(false);
            await process.StandardInput.FlushAsync().ConfigureAwait(false);
        }
        catch
        {
            return false;
        }

        return !process.HasExited && !processExited.Task.IsCompleted;
    }

    private static async Task<bool> WaitForSignalAsync(
        Task signalTask,
        Task exitTask,
        Stopwatch stopwatch,
        int timeoutMs,
        CancellationToken cancellationToken)
    {
        int remainingMs = GetRemainingMs(stopwatch, timeoutMs);
        if (remainingMs <= 0)
        {
            return false;
        }

        Task delayTask = Task.Delay(remainingMs, cancellationToken);
        Task completed = await Task.WhenAny(signalTask, exitTask, delayTask).ConfigureAwait(false);
        return completed == signalTask;
    }

    private static async Task<string> WaitForStringAsync(
        Task<string> signalTask,
        Task exitTask,
        Stopwatch stopwatch,
        int timeoutMs,
        CancellationToken cancellationToken)
    {
        int remainingMs = GetRemainingMs(stopwatch, timeoutMs);
        if (remainingMs <= 0)
        {
            return string.Empty;
        }

        Task delayTask = Task.Delay(remainingMs, cancellationToken);
        Task completed = await Task.WhenAny(signalTask, exitTask, delayTask).ConfigureAwait(false);
        if (completed != signalTask)
        {
            return string.Empty;
        }

        try
        {
            return await signalTask.ConfigureAwait(false);
        }
        catch
        {
            return string.Empty;
        }
    }

    private static int GetRemainingMs(Stopwatch stopwatch, int timeoutMs)
    {
        int elapsed = (int)stopwatch.ElapsedMilliseconds;
        return Mathf.Max(0, timeoutMs - elapsed);
    }

    private static bool TryParseBestMove(string bestMoveLine, out AIMove move)
    {
        move = default;

        if (string.IsNullOrWhiteSpace(bestMoveLine))
        {
            return false;
        }

        string[] tokens = bestMoveLine.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length < 2 || !tokens[0].Equals("bestmove", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string uci = tokens[1];
        if (string.IsNullOrWhiteSpace(uci) || uci.Equals("(none)", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        try
        {
            return TryParseUciMove(uci, out move);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Stockfish] Failed to parse UCI move '{uci}': {ex.Message}");
            move = default;
            return false;
        }
    }

    private static bool TryParseUciMove(string uci, out AIMove move)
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