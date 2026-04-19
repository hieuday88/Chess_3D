using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
public class AIGauntlet : MonoBehaviour
{
    [Header("Gauntlet")]
    [SerializeField] private int totalGames = 12;
    [SerializeField] private int maxPliesPerGame = 120;
    [SerializeField] private int baselineOldElo = 1000;
    [SerializeField] private bool autoRunOnStart = true;
    [SerializeField] private bool writeReportToFile = false;
    [SerializeField] private string reportFilePrefix = "AIGauntlet";
    [SerializeField] private int progressLogInterval = 5;
    [SerializeField] private int stockfishParseFailureSampleLogLimit = 5;

    [Header("Elo Calibration Sweep")]
    [SerializeField] private int calibrationMinElo = 800;
    [SerializeField] private int calibrationMaxElo = 3000;
    [SerializeField] private int calibrationSampleCount = 6;
    [SerializeField] private int calibrationGamesPerSample = 16;
    [SerializeField] private bool calibrationAutoApplyToGameManager = true;
    [SerializeField] private bool calibrationWriteReportToFile = true;

    [Header("Calibration Stockfish Mapping")]
    [SerializeField] private int calibrationStockfishMinDepth = 6;
    [SerializeField] private int calibrationStockfishMaxDepth = 18;
    [SerializeField] private int calibrationStockfishMinMovetimeMs = 350;
    [SerializeField] private int calibrationStockfishMaxMovetimeMs = 3000;
    [SerializeField] private int calibrationStockfishMinTimeoutMs = 700;
    [SerializeField] private int calibrationStockfishMaxTimeoutMs = 4000;

    [Header("Hybrid AI Profile")]
    [SerializeField] private bool hybridUseOpeningBook = true;
    [SerializeField] private int hybridBookMaxPlies = 14;
    [SerializeField] private string hybridBookResourcePath = "AI/opening_book";
    [SerializeField] private bool hybridUseTablebase = true;
    [SerializeField] private int hybridTablebasePieceThreshold = 7;
    [SerializeField] private int hybridTablebaseTimeoutMs = 500;
    [SerializeField] private string hybridTablebaseEndpoint = "https://tablebase.lichess.ovh/standard";
    [SerializeField] private bool hybridUseStockfish = true;
    [SerializeField] private string hybridStockfishEndpoint = "https://chess-api.com/v1";
    [SerializeField] private string hybridStockfishBackupEndpoint = "https://stockfish.online/api/s/v2.php";
    [SerializeField] private int hybridStockfishDepth = 10;
    [SerializeField] private int hybridStockfishMovetimeMs = 500;
    [SerializeField] private int hybridStockfishTimeoutMs = 1500;
    [SerializeField] private int hybridEndpointFailureCooldownMs = 10000;
    [SerializeField] private int hybridEndpointRateLimitCooldownMs = 120000;

    [Header("Legacy AI Profile")]
    [SerializeField] private int oldDepth = 2;
    [SerializeField] private int oldThinkTimeMs = 600;
    [SerializeField] private int oldNodeBudget = 90000;

    private bool isRunning;
    private int stockfishParseFailureSampleLogsEmitted;
    private bool preferBackupStockfishEndpoint;
    private float primaryEndpointBlockedUntilRealtime;
    private float backupEndpointBlockedUntilRealtime;
    private string primaryEndpointLastError = string.Empty;
    private string backupEndpointLastError = string.Empty;

    private enum GameResult
    {
        HybridWin,
        LegacyWin,
        Draw
    }

    private enum MoveSource
    {
        OpeningBook,
        Tablebase,
        Stockfish,
        Minimax,
        None
    }

    private sealed class ProfileStats
    {
        public int movesSelected;
        public float totalThinkTimeMs;
        public int tablebaseAttempts;
        public int tablebaseSuccesses;
        public int stockfishAttempts;
        public int stockfishSuccesses;
        public int stockfishFailures;
        public int stockfishNetworkOrTimeoutFailures;
        public int stockfishParseOrFormatFailures;
        public int stockfishIllegalMoveFailures;
        public int stockfishEmptyResponseFailures;
        public int stockfishApiErrorFailures;
        public int stockfishOtherFailures;
        public int minimaxFallbacks;
        public int networkTimeoutFallbacks;

        public float AverageThinkTimeMs => movesSelected <= 0 ? 0f : totalThinkTimeMs / movesSelected;
        public float NetworkTimeoutFallbackRate => movesSelected <= 0 ? 0f : (float)networkTimeoutFallbacks / movesSelected;
    }

    private sealed class MoveSelectionResult
    {
        public bool hasMove;
        public AIMove move;
        public MoveSource source = MoveSource.None;
        public float thinkTimeMs;
    }

    private void Start()
    {
        if (autoRunOnStart)
        {
            StartGauntlet();
        }
    }

    [ContextMenu("Run AI Gauntlet (50 games)")]
    public void StartGauntlet()
    {
        if (isRunning)
        {
            Debug.LogWarning("[AIGauntlet] Already running.");
            return;
        }

        StartCoroutine(RunGauntletCoroutine());
    }

    [ContextMenu("Run Elo Calibration Sweep")]
    public void StartEloCalibrationSweep()
    {
        if (isRunning)
        {
            Debug.LogWarning("[AIGauntlet] Already running.");
            return;
        }

        StartCoroutine(RunEloCalibrationSweepCoroutine());
    }

    private IEnumerator RunGauntletCoroutine()
    {
        isRunning = true;
        stockfishParseFailureSampleLogsEmitted = 0;

        int safeGames = Mathf.Max(1, totalGames);
        int hybridWins = 0;
        int legacyWins = 0;
        int draws = 0;

        ProfileStats hybridStats = new ProfileStats();
        ProfileStats legacyStats = new ProfileStats();
        StringBuilder report = new StringBuilder(8192);

        report.AppendLine("AIGauntlet Report");
        report.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        report.AppendLine($"Games: {safeGames}");
        report.AppendLine($"MaxPliesPerGame: {Mathf.Max(1, maxPliesPerGame)}");
        report.AppendLine($"BaselineOldElo: {baselineOldElo}");
        report.AppendLine(string.Empty);

        for (int gameIndex = 0; gameIndex < safeGames; gameIndex++)
        {
            bool hybridPlaysWhite = (gameIndex % 2) == 0;
            GameResult result = GameResult.Draw;

            yield return PlaySingleGameCoroutine(
                hybridPlaysWhite,
                hybridStats,
                legacyStats,
                completedResult => result = completedResult);

            if (result == GameResult.HybridWin)
            {
                hybridWins++;
            }
            else if (result == GameResult.LegacyWin)
            {
                legacyWins++;
            }
            else
            {
                draws++;
            }

            report.AppendLine($"Game {gameIndex + 1:00}: hybridPlaysWhite={hybridPlaysWhite} result={result}");

            if ((gameIndex + 1) % Mathf.Max(1, progressLogInterval) == 0 || gameIndex == safeGames - 1)
            {
                Debug.Log($"[AIGauntlet] Progress {gameIndex + 1}/{safeGames} | Hybrid W:{hybridWins} L:{legacyWins} D:{draws}");
                yield return null;
            }
        }

        float hybridScore = (hybridWins + 0.5f * draws) / safeGames;
        float legacyScore = (legacyWins + 0.5f * draws) / safeGames;
        float eloDelta = ScoreToEloDelta(hybridScore);
        float estimatedHybridElo = baselineOldElo + eloDelta;
        float hybridWinRate = safeGames <= 0 ? 0f : (float)hybridWins / safeGames;
        float legacyWinRate = safeGames <= 0 ? 0f : (float)legacyWins / safeGames;

        report.AppendLine(string.Empty);
        report.AppendLine("Summary");
        report.AppendLine($"HybridWins: {hybridWins}");
        report.AppendLine($"LegacyWins: {legacyWins}");
        report.AppendLine($"Draws: {draws}");
        report.AppendLine($"HybridScore: {hybridScore:0.000}");
        report.AppendLine($"LegacyScore: {legacyScore:0.000}");
        report.AppendLine($"HybridWinRate: {hybridWinRate:P2}");
        report.AppendLine($"LegacyWinRate: {legacyWinRate:P2}");
        report.AppendLine($"HybridAvgThinkTimeMs: {hybridStats.AverageThinkTimeMs:0.00}");
        report.AppendLine($"LegacyAvgThinkTimeMs: {legacyStats.AverageThinkTimeMs:0.00}");
        report.AppendLine($"HybridTablebaseAttempts: {hybridStats.tablebaseAttempts}");
        report.AppendLine($"HybridTablebaseSuccesses: {hybridStats.tablebaseSuccesses}");
        report.AppendLine($"HybridStockfishAttempts: {hybridStats.stockfishAttempts}");
        report.AppendLine($"HybridStockfishSuccesses: {hybridStats.stockfishSuccesses}");
        report.AppendLine($"HybridStockfishFailures: {hybridStats.stockfishFailures}");
        report.AppendLine($"HybridStockfishFail_NetworkOrTimeout: {hybridStats.stockfishNetworkOrTimeoutFailures}");
        report.AppendLine($"HybridStockfishFail_ParseOrFormat: {hybridStats.stockfishParseOrFormatFailures}");
        report.AppendLine($"HybridStockfishFail_IllegalMove: {hybridStats.stockfishIllegalMoveFailures}");
        report.AppendLine($"HybridStockfishFail_EmptyResponse: {hybridStats.stockfishEmptyResponseFailures}");
        report.AppendLine($"HybridStockfishFail_Other: {hybridStats.stockfishOtherFailures}");
        report.AppendLine($"HybridFallbackToMinimax: {hybridStats.minimaxFallbacks}");
        report.AppendLine($"HybridNetworkTimeoutFallbacks: {hybridStats.networkTimeoutFallbacks}");
        report.AppendLine($"HybridNetworkTimeoutFallbackRate: {hybridStats.NetworkTimeoutFallbackRate:P2}");
        report.AppendLine($"ScoreToEloDelta: {eloDelta:0.0}");
        report.AppendLine($"EstimatedHybridElo: {estimatedHybridElo:0.0}");

        Debug.Log(
            $"[AIGauntlet] DONE games={safeGames} hybridWins={hybridWins} legacyWins={legacyWins} draws={draws} " +
            $"hybridScore={hybridScore:0.000} legacyScore={legacyScore:0.000} " +
            $"hybridAvgThink={hybridStats.AverageThinkTimeMs:0.00}ms legacyAvgThink={legacyStats.AverageThinkTimeMs:0.00}ms " +
            $"tablebaseSuccess={hybridStats.tablebaseSuccesses}/{hybridStats.tablebaseAttempts} " +
            $"stockfishSuccess={hybridStats.stockfishSuccesses}/{hybridStats.stockfishAttempts} " +
            $"stockfishFailTotal={hybridStats.stockfishFailures} " +
            $"stockfishFail(net={hybridStats.stockfishNetworkOrTimeoutFailures},parse={hybridStats.stockfishParseOrFormatFailures},illegal={hybridStats.stockfishIllegalMoveFailures},empty={hybridStats.stockfishEmptyResponseFailures},apiError={hybridStats.stockfishApiErrorFailures},other={hybridStats.stockfishOtherFailures}) " +
            $"fallbackToMinimax={hybridStats.minimaxFallbacks} netTimeoutFallbacks={hybridStats.networkTimeoutFallbacks} " +
            $"netTimeoutFallbackRate={hybridStats.NetworkTimeoutFallbackRate:P2} " +
            $"eloDelta={eloDelta:0.0} estimatedHybridElo={estimatedHybridElo:0.0}");

        if (writeReportToFile)
        {
            string reportPath = WriteReportToFile(report.ToString());
            Debug.Log($"[AIGauntlet] Report written to {reportPath}");
            report.AppendLine(string.Empty);
            report.AppendLine($"ReportPath: {reportPath}");
        }

        isRunning = false;
    }

    private IEnumerator PlaySingleGameCoroutine(
        bool hybridPlaysWhite,
        ProfileStats hybridStats,
        ProfileStats legacyStats,
        Action<GameResult> onCompleted)
    {
        BoardState state = CreateInitialBoardState();

        for (int ply = 0; ply < Mathf.Max(1, maxPliesPerGame); ply++)
        {
            bool sideToMoveIsWhite = state.isWhiteTurn;
            bool sideToMoveIsHybrid = sideToMoveIsWhite ? hybridPlaysWhite : !hybridPlaysWhite;

            MoveSelectionResult selection = null;
            if (sideToMoveIsHybrid)
            {
                yield return TryPickHybridMoveCoroutine(state, sideToMoveIsWhite, hybridStats, result => selection = result);
            }
            else
            {
                selection = TryPickLegacyMove(state, sideToMoveIsWhite);
            }

            if (selection == null || !selection.hasMove)
            {
                onCompleted?.Invoke(EvaluateTerminalResult(state, sideToMoveIsWhite, hybridPlaysWhite));
                yield break;
            }

            if (sideToMoveIsHybrid)
            {
                hybridStats.movesSelected++;
                hybridStats.totalThinkTimeMs += Mathf.Max(0f, selection.thinkTimeMs);
            }
            else
            {
                legacyStats.movesSelected++;
                legacyStats.totalThinkTimeMs += Mathf.Max(0f, selection.thinkTimeMs);
            }

            ApplyMove(state, selection.move, sideToMoveIsWhite);

            GamePhase phase = RulesEngine.DetermineGamePhase(state, state.isWhiteTurn);
            if (phase == GamePhase.Checkmate || phase == GamePhase.Stalemate)
            {
                onCompleted?.Invoke(EvaluateTerminalResult(state, state.isWhiteTurn, hybridPlaysWhite));
                yield break;
            }

            if (state.halfmoveClock >= 100)
            {
                onCompleted?.Invoke(GameResult.Draw);
                yield break;
            }
        }

        onCompleted?.Invoke(GameResult.Draw);
    }

    private IEnumerator TryPickHybridMoveCoroutine(
        BoardState state,
        bool isWhiteTurn,
        ProfileStats hybridStats,
        Action<MoveSelectionResult> onCompleted)
    {
        float startedAt = Time.realtimeSinceStartup;
        int pieceCount = CountPiecesOnBoard(state);
        bool networkOrTimeoutFailure = false;

        if (hybridUseOpeningBook &&
            OpeningBookManager.TryGetBookMove(
                state,
                isWhiteTurn,
                Mathf.Clamp(hybridBookMaxPlies, 1, 30),
                hybridBookResourcePath,
                out AIMove bookMove))
        {
            onCompleted?.Invoke(new MoveSelectionResult
            {
                hasMove = true,
                move = bookMove,
                source = MoveSource.OpeningBook,
                thinkTimeMs = (Time.realtimeSinceStartup - startedAt) * 1000f
            });
            yield break;
        }

        if (hybridUseTablebase && pieceCount <= hybridTablebasePieceThreshold)
        {
            hybridStats.tablebaseAttempts++;

            bool tablebaseSuccess = false;
            AIMove tablebaseBestMove = default;
            string tablebaseError = string.Empty;

            yield return EndgameTablebaseService.TryGetMoveCoroutine(
                state,
                isWhiteTurn,
                Mathf.Max(50, hybridTablebaseTimeoutMs),
                (success, move, error) =>
                {
                    tablebaseSuccess = success;
                    tablebaseBestMove = move;
                    tablebaseError = error;
                },
                hybridTablebaseEndpoint);

            if (tablebaseSuccess)
            {
                hybridStats.tablebaseSuccesses++;
                onCompleted?.Invoke(new MoveSelectionResult
                {
                    hasMove = true,
                    move = tablebaseBestMove,
                    source = MoveSource.Tablebase,
                    thinkTimeMs = (Time.realtimeSinceStartup - startedAt) * 1000f
                });
                yield break;
            }

            if (IsNetworkOrTimeoutError(tablebaseError))
            {
                networkOrTimeoutFailure = true;
            }
        }

        if (hybridUseStockfish)
        {
            string[] endpoints = GetStockfishEndpointsByPriority();
            if (endpoints.Length > 0)
            {
                hybridStats.stockfishAttempts++;

                bool stockfishSuccess = false;
                AIMove stockfishMove = default;
                string stockfishError = string.Empty;

                for (int endpointIndex = 0; endpointIndex < endpoints.Length; endpointIndex++)
                {
                    string endpoint = endpoints[endpointIndex];
                    bool attemptSuccess = false;
                    AIMove attemptMove = default;
                    string attemptError = string.Empty;

                    yield return OnlineStockfishService.TryGetBestMoveCoroutine(
                        state,
                        isWhiteTurn,
                        Mathf.Max(1, hybridStockfishDepth),
                        Mathf.Max(1, hybridStockfishMovetimeMs),
                        Mathf.Max(50, hybridStockfishTimeoutMs),
                        (success, move, error) =>
                        {
                            attemptSuccess = success;
                            attemptMove = move;
                            attemptError = error;
                        },
                        endpoint);

                    if (attemptSuccess)
                    {
                        stockfishSuccess = true;
                        stockfishMove = attemptMove;
                        MarkStockfishEndpointSuccess(endpoint);
                        SetStockfishEndpointPreference(endpoint == hybridStockfishBackupEndpoint);
                        break;
                    }

                    stockfishError = attemptError;
                    int retryAfterMs = MarkStockfishEndpointFailure(endpoint, attemptError);
                    Debug.LogWarning($"[AIGauntlet] Stockfish endpoint failed ({endpoint}). Reason: {attemptError} | retryAfterMs={retryAfterMs}");
                }

                if (stockfishSuccess)
                {
                    hybridStats.stockfishSuccesses++;
                    onCompleted?.Invoke(new MoveSelectionResult
                    {
                        hasMove = true,
                        move = stockfishMove,
                        source = MoveSource.Stockfish,
                        thinkTimeMs = (Time.realtimeSinceStartup - startedAt) * 1000f
                    });
                    yield break;
                }

                hybridStats.stockfishFailures++;
                CategorizeStockfishFailure(stockfishError, hybridStats);
                TryLogStockfishParseFailureSample(stockfishError);

                if (IsNetworkOrTimeoutError(stockfishError))
                {
                    networkOrTimeoutFailure = true;
                }
            }
            else
            {
                hybridStats.stockfishFailures++;
                hybridStats.stockfishEmptyResponseFailures++;
                Debug.LogWarning($"[AIGauntlet] No alive Stockfish endpoint is available. {BuildEndpointHealthSummary()}");
            }
        }

        hybridStats.minimaxFallbacks++;
        if (networkOrTimeoutFailure)
        {
            hybridStats.networkTimeoutFallbacks++;
        }

        MoveSelectionResult minimaxSelection = TryPickLegacyMove(state, isWhiteTurn);
        if (minimaxSelection != null && minimaxSelection.hasMove)
        {
            minimaxSelection.source = MoveSource.Minimax;
        }

        minimaxSelection ??= new MoveSelectionResult { hasMove = false, source = MoveSource.None, thinkTimeMs = (Time.realtimeSinceStartup - startedAt) * 1000f };
        minimaxSelection.thinkTimeMs = (Time.realtimeSinceStartup - startedAt) * 1000f;
        onCompleted?.Invoke(minimaxSelection);
    }

    private MoveSelectionResult TryPickLegacyMove(BoardState state, bool isWhiteTurn)
    {
        float startedAt = Time.realtimeSinceStartup;
        AIMove move;
        bool hasMove = MinimaxAIPlayer.TryPickMoveIterative(
            state,
            isWhiteTurn,
            Mathf.Max(1, oldDepth),
            out move,
            Mathf.Max(50, oldThinkTimeMs),
            Mathf.Max(1000, oldNodeBudget));

        return new MoveSelectionResult
        {
            hasMove = hasMove,
            move = move,
            source = hasMove ? MoveSource.Minimax : MoveSource.None,
            thinkTimeMs = (Time.realtimeSinceStartup - startedAt) * 1000f
        };
    }

    private GameResult EvaluateTerminalResult(BoardState state, bool sideToMove, bool hybridPlaysWhite)
    {
        GamePhase phase = RulesEngine.DetermineGamePhase(state, sideToMove);
        if (phase == GamePhase.Stalemate)
        {
            return GameResult.Draw;
        }

        if (phase == GamePhase.Checkmate)
        {
            bool winnerIsWhite = !sideToMove;
            bool hybridWon = winnerIsWhite ? hybridPlaysWhite : !hybridPlaysWhite;
            return hybridWon ? GameResult.HybridWin : GameResult.LegacyWin;
        }

        return GameResult.Draw;
    }

    private static void ApplyMove(BoardState state, AIMove move, bool isWhiteTurn)
    {
        BoardState.PieceSnapshot? movingPiece = state.GetPieceAt(move.from);
        BoardState.PieceSnapshot? targetPiece = state.GetPieceAt(move.to);
        if (!movingPiece.HasValue)
        {
            return;
        }

        if (movingPiece.Value.type == ChessPiece.PieceType.King)
        {
            if (movingPiece.Value.isWhite)
            {
                state.castlingRights[0] = false;
                state.castlingRights[1] = false;
            }
            else
            {
                state.castlingRights[2] = false;
                state.castlingRights[3] = false;
            }
        }

        GetCastlingRookFilesForColor(state, true, out int whiteKingSideRookFile, out int whiteQueenSideRookFile);
        GetCastlingRookFilesForColor(state, false, out int blackKingSideRookFile, out int blackQueenSideRookFile);

        if (movingPiece.Value.type == ChessPiece.PieceType.Rook)
        {
            if (movingPiece.Value.isWhite)
            {
                if (move.from == new Vector2Int(whiteKingSideRookFile, 7)) state.castlingRights[0] = false;
                if (move.from == new Vector2Int(whiteQueenSideRookFile, 7)) state.castlingRights[1] = false;
            }
            else
            {
                if (move.from == new Vector2Int(blackKingSideRookFile, 0)) state.castlingRights[2] = false;
                if (move.from == new Vector2Int(blackQueenSideRookFile, 0)) state.castlingRights[3] = false;
            }
        }

        if (targetPiece.HasValue && targetPiece.Value.type == ChessPiece.PieceType.Rook)
        {
            if (move.to == new Vector2Int(whiteKingSideRookFile, 7)) state.castlingRights[0] = false;
            if (move.to == new Vector2Int(whiteQueenSideRookFile, 7)) state.castlingRights[1] = false;
            if (move.to == new Vector2Int(blackKingSideRookFile, 0)) state.castlingRights[2] = false;
            if (move.to == new Vector2Int(blackQueenSideRookFile, 0)) state.castlingRights[3] = false;
        }

        state.enPassantTarget = new Vector2Int(-1, -1);
        if (movingPiece.Value.type == ChessPiece.PieceType.Pawn && Mathf.Abs(move.to.y - move.from.y) == 2)
        {
            state.enPassantTarget = new Vector2Int(move.from.x, (move.from.y + move.to.y) / 2);
        }

        bool pawnMove = movingPiece.Value.type == ChessPiece.PieceType.Pawn;
        bool isEnPassant = pawnMove && move.from.x != move.to.x && !targetPiece.HasValue;
        bool anyCapture = targetPiece.HasValue || isEnPassant;
        state.halfmoveClock = (pawnMove || anyCapture) ? 0 : state.halfmoveClock + 1;

        RulesEngine.ApplyMoveToState(state, move.from, move.to, ChessPiece.PieceType.Queen);

        state.isWhiteTurn = !isWhiteTurn;
        if (state.isWhiteTurn)
        {
            state.fullmoveNumber++;
        }
    }

    private static BoardState CreateInitialBoardState()
    {
        BoardState state = new BoardState();

        state.castlingRights = new bool[4] { true, true, true, true };
        state.enPassantTarget = new Vector2Int(-1, -1);
        state.halfmoveClock = 0;
        state.fullmoveNumber = 1;
        state.isWhiteTurn = true;

        for (int x = 0; x < 8; x++)
        {
            state.SetPieceAt(new Vector2Int(x, 1), new BoardState.PieceSnapshot(ChessPiece.PieceType.Pawn, false));
            state.SetPieceAt(new Vector2Int(x, 6), new BoardState.PieceSnapshot(ChessPiece.PieceType.Pawn, true));
        }

        state.SetPieceAt(new Vector2Int(0, 0), new BoardState.PieceSnapshot(ChessPiece.PieceType.Rook, false));
        state.SetPieceAt(new Vector2Int(7, 0), new BoardState.PieceSnapshot(ChessPiece.PieceType.Rook, false));
        state.SetPieceAt(new Vector2Int(0, 7), new BoardState.PieceSnapshot(ChessPiece.PieceType.Rook, true));
        state.SetPieceAt(new Vector2Int(7, 7), new BoardState.PieceSnapshot(ChessPiece.PieceType.Rook, true));

        state.SetPieceAt(new Vector2Int(1, 0), new BoardState.PieceSnapshot(ChessPiece.PieceType.Knight, false));
        state.SetPieceAt(new Vector2Int(6, 0), new BoardState.PieceSnapshot(ChessPiece.PieceType.Knight, false));
        state.SetPieceAt(new Vector2Int(1, 7), new BoardState.PieceSnapshot(ChessPiece.PieceType.Knight, true));
        state.SetPieceAt(new Vector2Int(6, 7), new BoardState.PieceSnapshot(ChessPiece.PieceType.Knight, true));

        state.SetPieceAt(new Vector2Int(2, 0), new BoardState.PieceSnapshot(ChessPiece.PieceType.Bishop, false));
        state.SetPieceAt(new Vector2Int(5, 0), new BoardState.PieceSnapshot(ChessPiece.PieceType.Bishop, false));
        state.SetPieceAt(new Vector2Int(2, 7), new BoardState.PieceSnapshot(ChessPiece.PieceType.Bishop, true));
        state.SetPieceAt(new Vector2Int(5, 7), new BoardState.PieceSnapshot(ChessPiece.PieceType.Bishop, true));

        state.SetPieceAt(new Vector2Int(3, 0), new BoardState.PieceSnapshot(ChessPiece.PieceType.Queen, false));
        state.SetPieceAt(new Vector2Int(3, 7), new BoardState.PieceSnapshot(ChessPiece.PieceType.Queen, true));

        state.SetPieceAt(new Vector2Int(4, 0), new BoardState.PieceSnapshot(ChessPiece.PieceType.King, false));
        state.SetPieceAt(new Vector2Int(4, 7), new BoardState.PieceSnapshot(ChessPiece.PieceType.King, true));

        return state;
    }

    private static int CountPiecesOnBoard(BoardState state)
    {
        if (state == null)
        {
            return 0;
        }

        int count = 0;
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                if (state.GetPieceAt(new Vector2Int(x, y)).HasValue)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static void GetCastlingRookFilesForColor(BoardState state, bool isWhite, out int kingSideRookFile, out int queenSideRookFile)
    {
        int backRank = isWhite ? state.boardHeight - 1 : 0;
        Vector2Int? kingPos = state.FindKing(isWhite);

        int kingFile = kingPos.HasValue && kingPos.Value.y == backRank ? kingPos.Value.x : 4;
        int leftDistance = kingFile;
        int rightDistance = (state.boardWidth - 1) - kingFile;
        bool kingSideIsRight = rightDistance <= leftDistance;

        kingSideRookFile = kingSideIsRight ? state.boardWidth - 1 : 0;
        queenSideRookFile = kingSideIsRight ? 0 : state.boardWidth - 1;
    }

    private string WriteReportToFile(string reportText)
    {
        string fileName = $"{reportFilePrefix}_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
        string path = Path.Combine(Application.persistentDataPath, fileName);
        File.WriteAllText(path, reportText, Encoding.UTF8);
        return path;
    }

    private static float ScoreToEloDelta(float score)
    {
        const float epsilon = 0.0001f;
        float s = Mathf.Clamp(score, epsilon, 1f - epsilon);
        return -400f * Mathf.Log10((1f / s) - 1f);
    }

    private IEnumerator RunEloCalibrationSweepCoroutine()
    {
        isRunning = true;
        stockfishParseFailureSampleLogsEmitted = 0;

        int minElo = Mathf.Clamp(calibrationMinElo, 600, 3000);
        int maxElo = Mathf.Clamp(calibrationMaxElo, minElo, 3000);
        int sampleCount = Mathf.Max(2, calibrationSampleCount);
        int gamesPerSample = Mathf.Max(4, calibrationGamesPerSample);

        float[] requestedElos = new float[sampleCount];
        float[] estimatedElos = new float[sampleCount];

        StringBuilder report = new StringBuilder(8192);
        report.AppendLine("AIGauntlet Elo Calibration Sweep");
        report.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        report.AppendLine($"Samples: {sampleCount}");
        report.AppendLine($"GamesPerSample: {gamesPerSample}");
        report.AppendLine($"BaselineOldElo: {baselineOldElo}");
        report.AppendLine(string.Empty);

        for (int i = 0; i < sampleCount; i++)
        {
            float t = sampleCount == 1 ? 0f : (float)i / (sampleCount - 1);
            int targetElo = Mathf.RoundToInt(Mathf.Lerp(minElo, maxElo, t));

            ApplyCalibrationStockfishPreset(targetElo);

            int hybridWins = 0;
            int legacyWins = 0;
            int draws = 0;

            ProfileStats hybridStats = new ProfileStats();
            ProfileStats legacyStats = new ProfileStats();

            for (int gameIndex = 0; gameIndex < gamesPerSample; gameIndex++)
            {
                bool hybridPlaysWhite = (gameIndex % 2) == 0;
                GameResult result = GameResult.Draw;

                yield return PlaySingleGameCoroutine(
                    hybridPlaysWhite,
                    hybridStats,
                    legacyStats,
                    completedResult => result = completedResult);

                if (result == GameResult.HybridWin)
                {
                    hybridWins++;
                }
                else if (result == GameResult.LegacyWin)
                {
                    legacyWins++;
                }
                else
                {
                    draws++;
                }
            }

            float hybridScore = (hybridWins + 0.5f * draws) / gamesPerSample;
            float estimatedHybridElo = baselineOldElo + ScoreToEloDelta(hybridScore);

            requestedElos[i] = targetElo;
            estimatedElos[i] = estimatedHybridElo;

            string sampleLine =
                $"Sample {i + 1}/{sampleCount} | targetElo={targetElo} | estimatedElo={estimatedHybridElo:0.0} | " +
                $"score={hybridScore:0.000} | W/L/D={hybridWins}/{legacyWins}/{draws} | " +
                $"stockfish depth={hybridStockfishDepth} movetime={hybridStockfishMovetimeMs} timeout={hybridStockfishTimeoutMs}";

            Debug.Log($"[AIGauntlet][Calibration] {sampleLine}");
            report.AppendLine(sampleLine);
            yield return null;
        }

        FitLinear(requestedElos, estimatedElos, out float slope, out float intercept);

        float correctionSlope = Mathf.Abs(slope) > 0.0001f ? (1f / slope) : 1f;
        float correctionOffset = Mathf.Abs(slope) > 0.0001f ? (-intercept / slope) : 0f;

        report.AppendLine(string.Empty);
        report.AppendLine("Linear Fit (estimated = slope * target + intercept)");
        report.AppendLine($"slope: {slope:0.000000}");
        report.AppendLine($"intercept: {intercept:0.000000}");
        report.AppendLine("Recommended GameManager correction (effective = correctionSlope * requested + correctionOffset)");
        report.AppendLine($"correctionSlope: {correctionSlope:0.000000}");
        report.AppendLine($"correctionOffset: {correctionOffset:0.000000}");

        Debug.Log(
            $"[AIGauntlet][Calibration] Fit done | estimated = {slope:0.000000} * target + {intercept:0.000000} | " +
            $"recommended correction slope={correctionSlope:0.000000} offset={correctionOffset:0.000000}");

        if (calibrationAutoApplyToGameManager)
        {
            GameManager gm = FindFirstObjectByType<GameManager>();
            if (gm != null)
            {
                gm.SetEloCalibration(correctionSlope, correctionOffset, true);
                Debug.Log("[AIGauntlet][Calibration] Applied correction to GameManager.");
                report.AppendLine("AppliedToGameManager: true");
            }
            else
            {
                Debug.LogWarning("[AIGauntlet][Calibration] Could not find GameManager to apply correction.");
                report.AppendLine("AppliedToGameManager: false (GameManager not found)");
            }
        }

        if (calibrationWriteReportToFile)
        {
            string reportPath = WriteReportToFile(report.ToString());
            Debug.Log($"[AIGauntlet][Calibration] Report written to {reportPath}");
        }

        isRunning = false;
    }

    private void ApplyCalibrationStockfishPreset(int elo)
    {
        int minDepth = Mathf.Max(1, calibrationStockfishMinDepth);
        int maxDepth = Mathf.Max(minDepth, calibrationStockfishMaxDepth);

        int minMovetime = Mathf.Max(50, calibrationStockfishMinMovetimeMs);
        int maxMovetime = Mathf.Max(minMovetime, calibrationStockfishMaxMovetimeMs);

        int minTimeout = Mathf.Max(50, calibrationStockfishMinTimeoutMs);
        int maxTimeout = Mathf.Max(minTimeout, calibrationStockfishMaxTimeoutMs);

        float t = Mathf.InverseLerp(600f, 3000f, Mathf.Clamp(elo, 600, 3000));

        hybridStockfishDepth = Mathf.RoundToInt(Mathf.Lerp(minDepth, maxDepth, t));
        hybridStockfishMovetimeMs = Mathf.RoundToInt(Mathf.Lerp(minMovetime, maxMovetime, t));
        int scaledTimeout = Mathf.RoundToInt(Mathf.Lerp(minTimeout, maxTimeout, t));
        hybridStockfishTimeoutMs = Mathf.Max(hybridStockfishMovetimeMs + 200, scaledTimeout);
    }

    private static void FitLinear(float[] x, float[] y, out float slope, out float intercept)
    {
        int n = Mathf.Min(x?.Length ?? 0, y?.Length ?? 0);
        if (n < 2)
        {
            slope = 1f;
            intercept = 0f;
            return;
        }

        float sumX = 0f;
        float sumY = 0f;
        float sumXY = 0f;
        float sumXX = 0f;

        for (int i = 0; i < n; i++)
        {
            sumX += x[i];
            sumY += y[i];
            sumXY += x[i] * y[i];
            sumXX += x[i] * x[i];
        }

        float denominator = (n * sumXX) - (sumX * sumX);
        if (Mathf.Abs(denominator) < 0.0001f)
        {
            slope = 1f;
            intercept = 0f;
            return;
        }

        slope = ((n * sumXY) - (sumX * sumY)) / denominator;
        intercept = (sumY - (slope * sumX)) / n;
    }

    private static bool IsNetworkOrTimeoutError(string error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            return false;
        }

        string normalized = error.ToLowerInvariant();
        if (normalized.Contains("429") ||
            normalized.Contains("too many requests") ||
            normalized.Contains("rate limit") ||
            normalized.Contains("high_usage") ||
            normalized.Contains("access denied") ||
            normalized.Contains("cloudflare") ||
            normalized.Contains("missing parameter") ||
            normalized.Contains("cannot get") ||
            normalized.Contains("404"))
        {
            return false;
        }

        return normalized.Contains("timeout") || normalized.Contains("network");
    }

    private static void CategorizeStockfishFailure(string error, ProfileStats stats)
    {
        if (stats == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(error))
        {
            stats.stockfishEmptyResponseFailures++;
            return;
        }

        string normalized = error.ToLowerInvariant();

        // Detect API errors (rate limit, service errors, etc.)
        if (normalized.Contains("high_usage") ||
            normalized.Contains("high usage") ||
            normalized.Contains("rate limit") ||
            normalized.Contains("quota") ||
            normalized.Contains("too many requests") ||
            normalized.Contains("429") ||
            normalized.Contains("access denied") ||
            normalized.Contains("cloudflare") ||
            normalized.Contains("api key") ||
            normalized.Contains("contact kcwierk"))
        {
            stats.stockfishApiErrorFailures++;
            return;
        }

        if (normalized.Contains("timeout") || normalized.Contains("network"))
        {
            stats.stockfishNetworkOrTimeoutFailures++;
            return;
        }

        if (normalized.Contains("illegal"))
        {
            stats.stockfishIllegalMoveFailures++;
            return;
        }

        if (normalized.Contains("parse") ||
            normalized.Contains("format") ||
            normalized.Contains("schema") ||
            normalized.Contains("missing uci") ||
            normalized.Contains("invalid uci") ||
            normalized.Contains("response missing uci") ||
            normalized.Contains("raw response") ||
            normalized.Contains("invalid"))
        {
            stats.stockfishParseOrFormatFailures++;
            return;
        }

        if (normalized.Contains("empty response") || normalized.Contains("null") || normalized.Contains("no content"))
        {
            stats.stockfishEmptyResponseFailures++;
            return;
        }

        stats.stockfishOtherFailures++;
    }

    private void TryLogStockfishParseFailureSample(string error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            return;
        }

        int maxSamples = Mathf.Max(0, stockfishParseFailureSampleLogLimit);
        if (stockfishParseFailureSampleLogsEmitted >= maxSamples)
        {
            return;
        }

        string normalized = error.ToLowerInvariant();
        bool looksLikeParse = normalized.Contains("parse") ||
                              normalized.Contains("format") ||
                              normalized.Contains("missing uci") ||
                              normalized.Contains("response missing uci") ||
                              normalized.Contains("raw response") ||
                              normalized.Contains("invalid uci") ||
                              normalized.Contains("schema");

        if (!looksLikeParse)
        {
            return;
        }

        stockfishParseFailureSampleLogsEmitted++;
        Debug.LogWarning($"[AIGauntlet][StockfishParseSample {stockfishParseFailureSampleLogsEmitted}/{maxSamples}] {error}");
    }

    private string[] GetStockfishEndpointsByPriority()
    {
        string primary = preferBackupStockfishEndpoint ? hybridStockfishBackupEndpoint : hybridStockfishEndpoint;
        string secondary = preferBackupStockfishEndpoint ? hybridStockfishEndpoint : hybridStockfishBackupEndpoint;

        System.Collections.Generic.List<string> aliveEndpoints = new System.Collections.Generic.List<string>(2);

        if (!string.IsNullOrWhiteSpace(primary))
        {
            if (IsStockfishEndpointAlive(primary))
            {
                aliveEndpoints.Add(primary);
            }
            else
            {
                LogStockfishEndpointSkipped(primary);
            }
        }

        if (!string.IsNullOrWhiteSpace(secondary) && !string.Equals(primary, secondary, StringComparison.OrdinalIgnoreCase))
        {
            if (IsStockfishEndpointAlive(secondary))
            {
                aliveEndpoints.Add(secondary);
            }
            else
            {
                LogStockfishEndpointSkipped(secondary);
            }
        }

        return aliveEndpoints.ToArray();
    }

    private void SetStockfishEndpointPreference(bool useBackupAsPrimary)
    {
        preferBackupStockfishEndpoint = useBackupAsPrimary;
    }

    private bool IsStockfishEndpointAlive(string endpoint)
    {
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            return false;
        }

        return Time.realtimeSinceStartup >= GetEndpointBlockedUntil(endpoint);
    }

    private int MarkStockfishEndpointFailure(string endpoint, string error)
    {
        int cooldownMs = GetEndpointCooldownMs(error);
        float blockedUntil = Time.realtimeSinceStartup + (cooldownMs / 1000f);
        SetEndpointBlockedUntil(endpoint, blockedUntil);
        SetEndpointLastError(endpoint, error);
        return cooldownMs;
    }

    private void MarkStockfishEndpointSuccess(string endpoint)
    {
        SetEndpointBlockedUntil(endpoint, 0f);
        SetEndpointLastError(endpoint, string.Empty);
    }

    private int GetEndpointCooldownMs(string error)
    {
        string normalized = (error ?? string.Empty).ToLowerInvariant();
        if (normalized.Contains("429") ||
            normalized.Contains("too many requests") ||
            normalized.Contains("rate limit") ||
            normalized.Contains("high_usage") ||
            normalized.Contains("access denied") ||
            normalized.Contains("cloudflare"))
        {
            return Mathf.Max(5000, hybridEndpointRateLimitCooldownMs);
        }

        if (normalized.Contains("404") ||
            normalized.Contains("cannot get") ||
            normalized.Contains("missing parameter") ||
            normalized.Contains("missing params") ||
            normalized.Contains("required parameter"))
        {
            return Mathf.Max(30000, hybridEndpointRateLimitCooldownMs);
        }

        if (normalized.Contains("timeout") || normalized.Contains("network"))
        {
            return Mathf.Max(500, hybridEndpointFailureCooldownMs);
        }

        return Mathf.Max(2000, hybridEndpointFailureCooldownMs);
    }

    private void LogStockfishEndpointSkipped(string endpoint)
    {
        float remaining = Mathf.Max(0f, GetEndpointBlockedUntil(endpoint) - Time.realtimeSinceStartup);
        int remainingMs = Mathf.CeilToInt(remaining * 1000f);
        string lastError = GetEndpointLastError(endpoint);
        Debug.LogWarning($"[AIGauntlet] Stockfish endpoint skipped ({endpoint}) because it is marked unhealthy. retryAfterMs={remainingMs} lastError={lastError}");
    }

    private string BuildEndpointHealthSummary()
    {
        return $"primary={BuildEndpointHealthItem(hybridStockfishEndpoint)} | backup={BuildEndpointHealthItem(hybridStockfishBackupEndpoint)}";
    }

    private string BuildEndpointHealthItem(string endpoint)
    {
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            return "<empty>";
        }

        float remaining = Mathf.Max(0f, GetEndpointBlockedUntil(endpoint) - Time.realtimeSinceStartup);
        int remainingMs = Mathf.CeilToInt(remaining * 1000f);
        string state = remainingMs <= 0 ? "alive" : "blocked";
        return $"{endpoint} [{state}, retryAfterMs={remainingMs}, lastError={GetEndpointLastError(endpoint)}]";
    }

    private float GetEndpointBlockedUntil(string endpoint)
    {
        return IsBackupEndpoint(endpoint) ? backupEndpointBlockedUntilRealtime : primaryEndpointBlockedUntilRealtime;
    }

    private void SetEndpointBlockedUntil(string endpoint, float blockedUntil)
    {
        if (IsBackupEndpoint(endpoint))
        {
            backupEndpointBlockedUntilRealtime = blockedUntil;
        }
        else
        {
            primaryEndpointBlockedUntilRealtime = blockedUntil;
        }
    }

    private string GetEndpointLastError(string endpoint)
    {
        return IsBackupEndpoint(endpoint) ? backupEndpointLastError : primaryEndpointLastError;
    }

    private void SetEndpointLastError(string endpoint, string error)
    {
        if (IsBackupEndpoint(endpoint))
        {
            backupEndpointLastError = error ?? string.Empty;
        }
        else
        {
            primaryEndpointLastError = error ?? string.Empty;
        }
    }

    private bool IsBackupEndpoint(string endpoint)
    {
        return !string.IsNullOrWhiteSpace(endpoint) &&
               !string.IsNullOrWhiteSpace(hybridStockfishBackupEndpoint) &&
               string.Equals(endpoint, hybridStockfishBackupEndpoint, StringComparison.OrdinalIgnoreCase);
    }
}
