using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    private enum MatchMode
    {
        HumanVsHuman,
        HumanVsAI,
        AIVsAI
    }

    private enum AIDifficulty
    {
        EasyRandom,
        MediumMinimax,
        HardMinimax
    }

    [Header("Game Mode")]
    [SerializeField] private MatchMode matchMode = MatchMode.HumanVsAI;
    [SerializeField] private bool aiPlaysWhite = false;
    [SerializeField] private float aiMoveDelay = 0.35f;
    [SerializeField] private float aiVsAiTurnInterval = 1f;
    [SerializeField] private AIDifficulty aiDifficulty = AIDifficulty.EasyRandom;
    [SerializeField] private int mediumMinimaxDepth = 2;
    [SerializeField] private int hardMinimaxDepth = 3;
    [SerializeField] private int mediumThinkTimeLimitMs = 800;
    [SerializeField] private int hardThinkTimeLimitMs = 1500;
    [SerializeField] private int mediumNodeLimit = 90000;
    [SerializeField] private int hardNodeLimit = 220000;
    [SerializeField][Range(600, 3000)] private int aiEloRating = 1200;

    [Header("AI Hybrid Config")]
    [SerializeField] private bool useOpeningBook = true;
    [SerializeField] private bool useStockfishMiddlegame = true;
    [SerializeField] private bool useOnlineTablebase = true;

    [Header("Opening Book")]
    [SerializeField] private int openingBookMaxPlies = 14;
    [SerializeField] private string openingBookResourcePath = "AI/opening_book";

    [Header("Online API Configuration")]
    [SerializeField] private int onlineApiFailureCooldownMs = 10000;
    [SerializeField] private int onlineApiRateLimitCooldownMs = 120000;

    [Header("Stockfish Online Middlegame")]
    [SerializeField] private string onlineStockfishEndpoint = "https://stockfish.online/api/s/v2.php";
    [SerializeField] private string onlineStockfishBackupEndpoint = "https://chess-api.com/v1";
    [SerializeField] private int stockfishMinDepth = 6;
    [SerializeField] private int stockfishMaxDepth = 18;
    [SerializeField] private int stockfishMinMovetimeMs = 350;
    [SerializeField] private int stockfishMaxMovetimeMs = 3000;
    [SerializeField] private int stockfishMinTimeoutMs = 700;
    [SerializeField] private int stockfishMaxTimeoutMs = 4000;
    [SerializeField] private int stockfishDepth = 12;
    [SerializeField] private int stockfishMovetimeMs = 1000;
    [SerializeField] private int stockfishTimeoutMs = 1500;

    [Header("Elo Calibration")]
    [SerializeField] private bool useEloCalibration;
    [SerializeField] private float eloCalibrationSlope = 1f;
    [SerializeField] private float eloCalibrationOffset;

    [Header("Endgame Tablebase")]
    [SerializeField] private int tablebasePieceThreshold = 7;
    [SerializeField] private int tablebaseTimeoutMs = 500;

    private ChessPiece selectedPiece = null;
    private List<Vector2Int> validMoves = new List<Vector2Int>();
    private bool aiMoveQueued = false;
    private bool isResettingMatch = false;
    private Coroutine aiMoveCoroutine = null;
    private int nextAiMoveId = 0;
    private int activeAiMoveId = 0;

    private const int MinAIEloRating = 600;
    private const int MaxAIEloRating = 3000;
    private const int TablebaseMaxSupportedPieces = 7;
    private const int MinimalFallbackThinkTimeMs = 250;
    private const int MinimalFallbackNodeLimit = 30000;

    private bool aiIsThinking = false;
    private float aiThinkingElapsed = 0f;
    private float aiThinkingStartedAt = 0f;
    private float aiLastThinkingDuration = 0f;
    private float onlineApiBlockedUntilRealtime = 0f;
    private bool onlineApiUnauthorized;
    private bool preferBackupStockfishEndpoint;
    private float primaryEndpointBlockedUntilRealtime = 0f;
    private float backupEndpointBlockedUntilRealtime = 0f;
    private string primaryEndpointLastError = string.Empty;
    private string backupEndpointLastError = string.Empty;

    void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }

    void Start()
    {
        Board.Instance.Init();

        if (GameState.Instance == null)
        {
            GameObject stateObj = new GameObject("GameState");
            stateObj.AddComponent<GameState>();
        }

        if (GameState.Instance != null)
        {
            GameState.Instance.SyncFromBoard(Board.Instance.chess, Board.Instance.width, Board.Instance.height);
        }

        bool hasLegacyHud = FindFirstObjectByType<GameHUDController>() != null;
        bool hasCanvasHud = FindFirstObjectByType<GameHUDCanvasController>() != null;
        if (!hasLegacyHud && !hasCanvasHud)
        {
            GameObject hudObj = new GameObject("GameHUD");
            hudObj.AddComponent<GameHUDController>();
        }

        if (GameState.Instance != null)
        {
            GameState.Instance.OnMoveExecuted += OnMoveExecuted;
            GameState.Instance.OnPhaseChanged += OnPhaseChanged;
            GameState.Instance.OnTurnChanged += OnTurnChanged;
        }

        ApplyAIEloPreset(aiEloRating);

        TryStartAITurn();
    }

    void OnDestroy()
    {
        if (GameState.Instance != null)
        {
            GameState.Instance.OnMoveExecuted -= OnMoveExecuted;
            GameState.Instance.OnPhaseChanged -= OnPhaseChanged;
            GameState.Instance.OnTurnChanged -= OnTurnChanged;
        }
    }

    void Update()
    {
        if (aiIsThinking)
        {
            aiThinkingElapsed = Time.unscaledTime - aiThinkingStartedAt;
        }

        if (GameState.Instance != null && (GameState.Instance.IsGameOver() || isResettingMatch))
        {
            return;
        }

        if (IsAITurn() || aiMoveQueued)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, 100f))
            {
                ChessPiece clickedPiece = hit.collider.GetComponent<ChessPiece>();


                if (clickedPiece != null)
                {
                    HandlePieceClick(clickedPiece);
                }

                else if (hit.collider.gameObject == Board.Instance.gameObject && selectedPiece != null)
                {
                    Vector2Int targetTile = Board.Instance.GetTileIndexFromHit(hit.point);
                    HandleBoardClick(targetTile);
                }
            }
        }
    }

    private void HandlePieceClick(ChessPiece clickedPiece)
    {

        if (selectedPiece != null &&
            clickedPiece != selectedPiece &&
            clickedPiece.isWhite != selectedPiece.isWhite &&
            validMoves.Contains(clickedPiece.pos))
        {

            if (GameState.Instance.TryExecuteMove(selectedPiece.pos, clickedPiece.pos))
            {
                selectedPiece = null;
                validMoves.Clear();
                Board.Instance.ClearHighlights();
                return;
            }
        }


        if (GameState.Instance != null &&
            clickedPiece.isWhite == GameState.Instance.IsWhiteToMove)
        {
            selectedPiece = clickedPiece;
            validMoves = GameState.Instance.GetLegalMovesForPiece(clickedPiece.pos);

            Debug.Log($"[Input] Selected {(clickedPiece.isWhite ? "White" : "Black")} {clickedPiece.pieceType} at [{clickedPiece.pos.x}, {clickedPiece.pos.y}].");
            Debug.Log($"[Input] Legal moves available: {validMoves.Count}.");
            Board.Instance.ShowHighlights(validMoves);
        }
        else
        {

            if (selectedPiece != null)
            {
                selectedPiece = null;
                validMoves.Clear();
                Board.Instance.ClearHighlights();
            }

            Debug.Log("[Input] Not your turn or invalid piece selection");
        }
    }

    private void HandleBoardClick(Vector2Int targetTile)
    {
        if (validMoves.Contains(targetTile))
        {

            if (GameState.Instance.TryExecuteMove(selectedPiece.pos, targetTile))
            {
                selectedPiece = null;
                validMoves.Clear();
                Board.Instance.ClearHighlights();
            }
        }
        else
        {

            selectedPiece = null;
            validMoves.Clear();
            Board.Instance.ClearHighlights();
        }
    }


    private void OnMoveExecuted(MoveData move)
    {
        ChessPiece movingPiece = Board.Instance.GetPieceAt(move.from);
        if (movingPiece == null)
        {
            Debug.LogWarning($"[Sync] Could not find moving piece at {move.from}");
            return;
        }


        if (move.isEnPassant && move.capturedAt.HasValue)
        {
            Board.Instance.RemovePieceAt(move.capturedAt.Value);
        }

        Board.Instance.ExecuteMove(movingPiece, move.to);


        if (move.isCastling && move.rookFrom.HasValue && move.rookTo.HasValue)
        {
            ChessPiece rook = Board.Instance.GetPieceAt(move.rookFrom.Value);
            if (rook != null)
            {
                Board.Instance.MovePieceWithoutCapture(rook, move.rookTo.Value);
            }
        }


        if (move.promotedTo.HasValue)
        {
            Board.Instance.PromotePieceAt(move.to, move.promotedTo.Value);
        }

        Debug.Log($"[Move] {move.ToAlgebraic()} executed");
    }

    private void OnPhaseChanged(GamePhase newPhase)
    {
        Debug.Log($"[Phase] Game phase changed to: {newPhase}");

    }

    private void OnTurnChanged()
    {
        Debug.Log($"[Turn] Now {(GameState.Instance.IsWhiteToMove ? "White" : "Black")} to move");


        if (IsAITurn())
        {
            selectedPiece = null;
            validMoves.Clear();
            Board.Instance.ClearHighlights();
        }

        TryStartAITurn();
    }

    private bool IsAITurn()
    {
        if (GameState.Instance == null)
        {
            return false;
        }

        return matchMode switch
        {
            MatchMode.HumanVsHuman => false,
            MatchMode.HumanVsAI => GameState.Instance.IsWhiteToMove == aiPlaysWhite,
            MatchMode.AIVsAI => true,
            _ => false
        };
    }

    private void TryStartAITurn()
    {
        if (GameState.Instance == null || GameState.Instance.IsGameOver() || isResettingMatch)
        {
            return;
        }

        if (!IsAITurn() || aiMoveQueued)
        {
            return;
        }

        aiMoveQueued = true;
        activeAiMoveId = ++nextAiMoveId;
        aiMoveCoroutine = StartCoroutine(ExecuteAIMove(activeAiMoveId));
    }

    private void StopAIMoveIfRunning()
    {
        if (aiMoveCoroutine != null)
        {
            StopCoroutine(aiMoveCoroutine);
            aiMoveCoroutine = null;
        }
        activeAiMoveId = ++nextAiMoveId;
        aiMoveQueued = false;
        ClearAIThinkingState(true);
    }

    private void CompleteAIMoveSchedule(int moveId)
    {

        if (moveId != activeAiMoveId)
        {
            return;
        }

        aiMoveQueued = false;
        aiMoveCoroutine = null;
    }

    private void ClearAIThinkingState(bool resetLastDuration)
    {
        aiIsThinking = false;
        aiThinkingElapsed = 0f;
        aiThinkingStartedAt = 0f;

        if (resetLastDuration)
        {
            aiLastThinkingDuration = 0f;
        }
    }

    private IEnumerator ExecuteAIMove(int moveId)
    {
        float delay = matchMode == MatchMode.AIVsAI ? aiVsAiTurnInterval : aiMoveDelay;
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        if (GameState.Instance == null || GameState.Instance.IsGameOver() || !IsAITurn())
        {
            ClearAIThinkingState(false);
            CompleteAIMoveSchedule(moveId);
            yield break;
        }

        aiIsThinking = true;
        aiThinkingStartedAt = Time.unscaledTime;
        aiThinkingElapsed = 0f;

        bool hasMove = false;
        AIMove chosenMove = default;
        string chosenMoveSource = "Unknown";

        BoardState currentState = GameState.Instance.BoardState;
        bool currentTurnIsWhite = GameState.Instance.IsWhiteToMove;
        int currentPly = GetCurrentPly(currentState);
        int pieceCount = CountPiecesOnBoard(currentState);
        int effectiveTablebaseThreshold = Mathf.Min(TablebaseMaxSupportedPieces, Mathf.Max(0, tablebasePieceThreshold));
        bool isTablebasePhase = pieceCount <= effectiveTablebaseThreshold;
        bool onlineApiReady = !onlineApiUnauthorized && Time.realtimeSinceStartup >= onlineApiBlockedUntilRealtime;
        bool openingLayerActive = currentPly < Mathf.Max(1, openingBookMaxPlies);
        string stockfishFen = FENUtility.BuildFen(currentState, currentTurnIsWhite);

        if (!hasMove && openingLayerActive && useOpeningBook)
        {
            hasMove = OpeningBookManager.TryGetBookMove(
                currentState,
                currentTurnIsWhite,
                Mathf.Clamp(openingBookMaxPlies, 1, 30),
                openingBookResourcePath,
                out chosenMove);

            if (hasMove)
            {
                chosenMoveSource = "Opening Book";
                Debug.Log("[AI] Move source: Opening Book");
            }
        }

        if (!hasMove && useOnlineTablebase && isTablebasePhase)
        {
            AIMove? tablebaseMove = null;

            Debug.Log($"[AI] Calling Tablebase API (pieces={pieceCount}, threshold={effectiveTablebaseThreshold}, timeoutMs={Mathf.Max(50, tablebaseTimeoutMs)}).");

            yield return EndgameTablebaseService.TryGetMoveCoroutine(
                currentState,
                currentTurnIsWhite,
                effectiveTablebaseThreshold,
                Mathf.Max(50, tablebaseTimeoutMs),
                move =>
                {
                    tablebaseMove = move;
                });

            if (tablebaseMove.HasValue)
            {
                hasMove = true;
                chosenMove = tablebaseMove.Value;
                chosenMoveSource = "Tablebase";
                Debug.Log("[AI] Move source: Tablebase");
            }
        }

        if (!hasMove && useStockfishMiddlegame && onlineApiReady)
        {
            string[] endpoints = GetStockfishEndpointsByPriority();
            if (endpoints.Length > 0)
            {
                Debug.Log($"[AI] Calling Stockfish (depth={Mathf.Max(1, stockfishDepth)}, movetimeMs={Mathf.Max(1, stockfishMovetimeMs)}, timeoutMs={Mathf.Max(50, stockfishTimeoutMs)}).");
                Debug.Log($"[AI] Stockfish FEN: {stockfishFen}");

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
                        currentState,
                        currentTurnIsWhite,
                        Mathf.Max(1, stockfishDepth),
                        Mathf.Max(1, stockfishMovetimeMs),
                        Mathf.Max(50, stockfishTimeoutMs),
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
                        stockfishError = string.Empty;
                        MarkStockfishEndpointSuccess(endpoint);
                        SetStockfishEndpointPreference(endpoint == onlineStockfishBackupEndpoint);
                        break;
                    }

                    stockfishError = attemptError;
                    int retryAfterMs = MarkStockfishEndpointFailure(endpoint, attemptError);
                    Debug.LogWarning($"[AI] Stockfish endpoint failed ({endpoint}). Reason: {attemptError} | retryAfterMs={retryAfterMs}");
                }

                if (stockfishSuccess)
                {
                    hasMove = true;
                    chosenMove = stockfishMove;
                    chosenMoveSource = "Stockfish";
                    Debug.Log("[AI] Move source: Stockfish");
                }
                else
                {
                    Debug.LogWarning($"[AI] Stockfish online failed on all endpoints. Fallback to Minimax. Reason: {stockfishError} | FEN: {stockfishFen}");
                    BlockOnlineApiTemporarily(stockfishError);
                }
            }
            else
            {
                Debug.LogWarning($"[AI] Stockfish online skipped because no alive endpoint is available. {BuildEndpointHealthSummary()}");
            }
        }

        if (!hasMove)
        {
            int fallbackDepth = aiDifficulty == AIDifficulty.HardMinimax ? hardMinimaxDepth : mediumMinimaxDepth;
            int fallbackThinkTimeLimitMs = Mathf.Min(
                Mathf.Max(50, aiDifficulty == AIDifficulty.HardMinimax ? hardThinkTimeLimitMs : mediumThinkTimeLimitMs),
                MinimalFallbackThinkTimeMs);
            int fallbackNodeLimit = Mathf.Min(
                Mathf.Max(1000, aiDifficulty == AIDifficulty.HardMinimax ? hardNodeLimit : mediumNodeLimit),
                MinimalFallbackNodeLimit);

            hasMove = MinimaxAIPlayer.TryPickMoveIterative(
                currentState,
                currentTurnIsWhite,
                Mathf.Max(1, fallbackDepth),
                out chosenMove,
                fallbackThinkTimeLimitMs,
                fallbackNodeLimit);

            if (hasMove)
            {
                chosenMoveSource = "Minimal Minimax Fallback";
                Debug.Log($"[AI] Move source: Minimal Minimax Fallback (budget={fallbackThinkTimeLimitMs}ms/{fallbackNodeLimit} nodes)");
            }
        }

        if (!hasMove)
        {
            hasMove = RandomAIPlayer.TryPickMove(currentState, currentTurnIsWhite, out chosenMove);
            if (hasMove)
            {
                chosenMoveSource = "Emergency Fallback";
                Debug.Log("[AI] Move source: Emergency Fallback");
            }
        }

        if (hasMove)
        {

            aiMoveQueued = false;
            bool moved = GameState.Instance.TryExecuteMove(chosenMove.from, chosenMove.to);
            if (!moved)
            {
                Debug.LogWarning("[AI] Failed to execute chosen move.");
            }
            else
            {
                Debug.Log($"[AI] Executed {FormatMove(chosenMove)} via {chosenMoveSource}.");
            }
        }
        else
        {
            Debug.Log("[AI] No legal moves available.");
        }

        aiLastThinkingDuration = Time.unscaledTime - aiThinkingStartedAt;
        aiIsThinking = false;



        CompleteAIMoveSchedule(moveId);
    }

    public bool IsPlayingAgainstAI()
    {
        return matchMode != MatchMode.HumanVsHuman;
    }

    public string GetAIDifficultyName()
    {
        return aiDifficulty.ToString();
    }

    public int GetAIEloRating()
    {
        return aiEloRating;
    }

    public int GetMinAIEloRating()
    {
        return MinAIEloRating;
    }

    public int GetMaxAIEloRating()
    {
        return MaxAIEloRating;
    }

    public void SetAIEloRating(int elo)
    {
        ApplyAIEloPreset(elo);
    }

    public string GetMatchModeName()
    {
        return matchMode.ToString();
    }

    public bool IsAIWhiteSide()
    {
        return aiPlaysWhite;
    }

    public bool IsAIVsAIMode()
    {
        return matchMode == MatchMode.AIVsAI;
    }

    public bool IsAIThinking()
    {
        return aiIsThinking;
    }

    public float GetCurrentAIThinkingSeconds()
    {
        return aiThinkingElapsed;
    }

    public float GetLastAIThinkingSeconds()
    {
        return aiLastThinkingDuration;
    }

    public void TogglePlayAgainstAI()
    {
        matchMode = matchMode == MatchMode.HumanVsHuman ? MatchMode.HumanVsAI : MatchMode.HumanVsHuman;
        if (matchMode != MatchMode.HumanVsHuman)
        {
            TryStartAITurn();
        }
    }

    public void SetAIPlaysWhite(bool playsWhite)
    {
        aiPlaysWhite = playsWhite;
        selectedPiece = null;
        validMoves.Clear();
        Board.Instance.ClearHighlights();
        if (matchMode != MatchMode.HumanVsHuman)
        {
            TryStartAITurn();
        }
    }

    public void SetModeHumanVsHuman()
    {
        StopAIMoveIfRunning();
        matchMode = MatchMode.HumanVsHuman;
        selectedPiece = null;
        validMoves.Clear();
        Board.Instance.ClearHighlights();
    }

    public void SetModeHumanVsAI()
    {
        StopAIMoveIfRunning();
        matchMode = MatchMode.HumanVsAI;
        selectedPiece = null;
        validMoves.Clear();
        Board.Instance.ClearHighlights();
        TryStartAITurn();
    }

    public void SetModeAIVsAI()
    {
        StopAIMoveIfRunning();
        matchMode = MatchMode.AIVsAI;
        selectedPiece = null;
        validMoves.Clear();
        Board.Instance.ClearHighlights();
        TryStartAITurn();
    }

    public void SetAIDifficultyEasy()
    {
        ApplyAIEloPreset(800);
    }

    public void SetAIDifficultyMedium()
    {
        ApplyAIEloPreset(1200);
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
                BoardState.PieceSnapshot? piece = state.GetPieceAt(new Vector2Int(x, y));
                if (piece.HasValue)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static int GetCurrentPly(BoardState state)
    {
        if (state == null)
        {
            return 0;
        }

        int plyFromMoves = Mathf.Max(0, (state.fullmoveNumber - 1) * 2);
        return plyFromMoves + (state.isWhiteTurn ? 0 : 1);
    }

    private static string FormatMove(AIMove move)
    {
        return $"{ToSquare(move.from)}->{ToSquare(move.to)}";
    }

    private static string ToSquare(Vector2Int pos)
    {
        char file = (char)('a' + Mathf.Clamp(pos.x, 0, 7));
        int rank = 8 - Mathf.Clamp(pos.y, 0, 7);
        return $"{file}{rank}";
    }

    private void BlockOnlineApiTemporarily(string error)
    {
        if (string.IsNullOrEmpty(error))
        {
            return;
        }

        string normalized = error.ToLowerInvariant();
        if (normalized.Contains("401") || normalized.Contains("unauthorized"))
        {
            onlineApiUnauthorized = true;
            useStockfishMiddlegame = false;
            Debug.LogWarning("[AI] Online APIs disabled for this run due to HTTP 401 Unauthorized. Falling back to local AI.");
            return;
        }

        bool looksLikeRateLimit = normalized.Contains("429") ||
                                  normalized.Contains("too many requests") ||
                                  normalized.Contains("rate limit") ||
                                  normalized.Contains("high_usage") ||
                                  normalized.Contains("access denied") ||
                                  normalized.Contains("cloudflare");

        if (looksLikeRateLimit)
        {
            int rateLimitCooldownMs = Mathf.Max(5000, onlineApiRateLimitCooldownMs);
            onlineApiBlockedUntilRealtime = Time.realtimeSinceStartup + (rateLimitCooldownMs / 1000f);
            Debug.LogWarning($"[AI] Online Stockfish rate-limited (HTTP 429/WAF). Backing off for {rateLimitCooldownMs}ms before retry.");
            return;
        }

        if (!normalized.Contains("timeout") && !normalized.Contains("network"))
        {
            return;
        }

        int cooldownMs = Mathf.Max(500, onlineApiFailureCooldownMs);
        onlineApiBlockedUntilRealtime = Time.realtimeSinceStartup + (cooldownMs / 1000f);
    }

    private string[] GetStockfishEndpointsByPriority()
    {
        string primary = preferBackupStockfishEndpoint ? onlineStockfishBackupEndpoint : onlineStockfishEndpoint;
        string secondary = preferBackupStockfishEndpoint ? onlineStockfishEndpoint : onlineStockfishBackupEndpoint;

        List<string> aliveEndpoints = new List<string>(2);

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

        if (!string.IsNullOrWhiteSpace(secondary) && !string.Equals(primary, secondary, System.StringComparison.OrdinalIgnoreCase))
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
            return Mathf.Max(5000, onlineApiRateLimitCooldownMs);
        }

        if (normalized.Contains("404") ||
            normalized.Contains("cannot get") ||
            normalized.Contains("missing parameter") ||
            normalized.Contains("missing params") ||
            normalized.Contains("required parameter"))
        {
            return Mathf.Max(30000, onlineApiRateLimitCooldownMs);
        }

        if (normalized.Contains("timeout") || normalized.Contains("network"))
        {
            return Mathf.Max(500, onlineApiFailureCooldownMs);
        }

        return Mathf.Max(2000, onlineApiFailureCooldownMs);
    }

    private void LogStockfishEndpointSkipped(string endpoint)
    {
        float remaining = Mathf.Max(0f, GetEndpointBlockedUntil(endpoint) - Time.realtimeSinceStartup);
        int remainingMs = Mathf.CeilToInt(remaining * 1000f);
        string lastError = GetEndpointLastError(endpoint);
        Debug.LogWarning($"[AI] Stockfish endpoint skipped ({endpoint}) because it is marked unhealthy. retryAfterMs={remainingMs} lastError={lastError}");
    }

    private string BuildEndpointHealthSummary()
    {
        return $"primary={BuildEndpointHealthItem(onlineStockfishEndpoint)} | backup={BuildEndpointHealthItem(onlineStockfishBackupEndpoint)}";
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
               !string.IsNullOrWhiteSpace(onlineStockfishBackupEndpoint) &&
               string.Equals(endpoint, onlineStockfishBackupEndpoint, System.StringComparison.OrdinalIgnoreCase);
    }

    public void SetAIDifficultyHard()
    {
        ApplyAIEloPreset(1600);
    }

    public void SetEloCalibration(float slope, float offset, bool enableCalibration = true)
    {
        eloCalibrationSlope = Mathf.Clamp(slope, 0.05f, 20f);
        eloCalibrationOffset = Mathf.Clamp(offset, -5000f, 5000f);
        useEloCalibration = enableCalibration;
        ApplyAIEloPreset(aiEloRating);
    }

    private void ApplyAIEloPreset(int requestedElo)
    {
        aiEloRating = Mathf.Clamp(requestedElo, MinAIEloRating, MaxAIEloRating);
        ApplyStockfishPreset(aiEloRating);

        if (aiEloRating < 900)
        {
            aiDifficulty = AIDifficulty.EasyRandom;
            mediumMinimaxDepth = 1;
            mediumThinkTimeLimitMs = 200;
            mediumNodeLimit = 25000;
            hardMinimaxDepth = 2;
            hardThinkTimeLimitMs = 500;
            hardNodeLimit = 70000;
            return;
        }

        if (aiEloRating < 1300)
        {
            aiDifficulty = AIDifficulty.MediumMinimax;
            mediumMinimaxDepth = 2;
            mediumThinkTimeLimitMs = 650;
            mediumNodeLimit = 70000;
            hardMinimaxDepth = 3;
            hardThinkTimeLimitMs = 1100;
            hardNodeLimit = 150000;
            return;
        }

        if (aiEloRating < 1600)
        {
            aiDifficulty = AIDifficulty.HardMinimax;
            hardMinimaxDepth = 3;
            hardThinkTimeLimitMs = 1400;
            hardNodeLimit = 220000;
            mediumMinimaxDepth = 2;
            mediumThinkTimeLimitMs = 800;
            mediumNodeLimit = 90000;
            return;
        }

        aiDifficulty = AIDifficulty.HardMinimax;
        hardMinimaxDepth = 4;
        hardThinkTimeLimitMs = 2200;
        hardNodeLimit = 320000;
        mediumMinimaxDepth = 3;
        mediumThinkTimeLimitMs = 1200;
        mediumNodeLimit = 160000;
    }

    private void ApplyStockfishPreset(int elo)
    {
        int effectiveElo = GetEffectiveEloForStockfish(elo);
        float t = Mathf.InverseLerp(MinAIEloRating, MaxAIEloRating, effectiveElo);

        int minDepth = Mathf.Max(1, stockfishMinDepth);
        int maxDepth = Mathf.Max(minDepth, stockfishMaxDepth);
        stockfishDepth = Mathf.RoundToInt(Mathf.Lerp(minDepth, maxDepth, t));

        int minMovetime = Mathf.Max(50, stockfishMinMovetimeMs);
        int maxMovetime = Mathf.Max(minMovetime, stockfishMaxMovetimeMs);
        stockfishMovetimeMs = Mathf.RoundToInt(Mathf.Lerp(minMovetime, maxMovetime, t));

        int minTimeout = Mathf.Max(50, stockfishMinTimeoutMs);
        int maxTimeout = Mathf.Max(minTimeout, stockfishMaxTimeoutMs);
        int scaledTimeout = Mathf.RoundToInt(Mathf.Lerp(minTimeout, maxTimeout, t));
        stockfishTimeoutMs = Mathf.Max(stockfishMovetimeMs + 200, scaledTimeout);
    }

    private int GetEffectiveEloForStockfish(int requestedElo)
    {
        float baseElo = Mathf.Clamp(requestedElo, MinAIEloRating, MaxAIEloRating);
        if (!useEloCalibration)
        {
            return Mathf.RoundToInt(baseElo);
        }

        float calibrated = (baseElo * eloCalibrationSlope) + eloCalibrationOffset;
        return Mathf.Clamp(Mathf.RoundToInt(calibrated), MinAIEloRating, MaxAIEloRating);
    }

    public void ResetMatch()
    {
        isResettingMatch = true;

        StopAIMoveIfRunning();
        ClearAIThinkingState(true);
        selectedPiece = null;
        validMoves.Clear();
        Board.Instance.ClearHighlights();

        Board.Instance.Init();

        if (GameState.Instance == null)
        {
            GameObject stateObj = new GameObject("GameState");
            stateObj.AddComponent<GameState>();
        }

        if (GameState.Instance != null)
        {
            GameState.Instance.SyncFromBoard(Board.Instance.chess, Board.Instance.width, Board.Instance.height);
        }

        isResettingMatch = false;
        TryStartAITurn();
    }
}
