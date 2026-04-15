using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Input handler and UI orchestration layer.
/// Translates user input (raycasts, clicks) into game actions via GameState.
/// Listens to GameState events and synchronizes Board visuals.
/// </summary>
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

    private ChessPiece selectedPiece = null;
    private List<Vector2Int> validMoves = new List<Vector2Int>();
    private bool aiMoveQueued = false;
    private bool isResettingMatch = false;
    private Coroutine aiMoveCoroutine = null;
    private int nextAiMoveId = 0;
    private int activeAiMoveId = 0;

    private bool aiIsThinking = false;
    private float aiThinkingElapsed = 0f;
    private float aiThinkingStartedAt = 0f;
    private float aiLastThinkingDuration = 0f;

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

        if (FindFirstObjectByType<GameHUDController>() == null)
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

                // --- CASE 1: PIECE SELECTION / CAPTURE VIA CLICK ---
                if (clickedPiece != null)
                {
                    HandlePieceClick(clickedPiece);
                }
                // --- CASE 2: EMPTY TILE CLICK TO MOVE ---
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
        // Try capture if already have selected piece
        if (selectedPiece != null &&
            clickedPiece != selectedPiece &&
            clickedPiece.isWhite != selectedPiece.isWhite &&
            validMoves.Contains(clickedPiece.pos))
        {
            // Attempt move via GameState (enforces turn and legality)
            if (GameState.Instance.TryExecuteMove(selectedPiece.pos, clickedPiece.pos))
            {
                selectedPiece = null;
                validMoves.Clear();
                Board.Instance.ClearHighlights();
                return;
            }
        }

        // Select this piece if it's the current player's turn
        if (GameState.Instance != null &&
            clickedPiece.isWhite == GameState.Instance.IsWhiteToMove)
        {
            selectedPiece = clickedPiece;
            validMoves = GameState.Instance.GetLegalMovesForPiece(clickedPiece.pos);

            Debug.Log($"[Chọn quân] {(clickedPiece.isWhite ? "White" : "Black")} {clickedPiece.pieceType} tại [{clickedPiece.pos.x}, {clickedPiece.pos.y}]");
            Debug.Log($"[Nước đi] {validMoves.Count} legal moves available");
            Board.Instance.ShowHighlights(validMoves);
        }
        else
        {
            // Not current player's piece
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
            // Attempt move via GameState
            if (GameState.Instance.TryExecuteMove(selectedPiece.pos, targetTile))
            {
                selectedPiece = null;
                validMoves.Clear();
                Board.Instance.ClearHighlights();
            }
        }
        else
        {
            // Invalid move or cancel selection
            selectedPiece = null;
            validMoves.Clear();
            Board.Instance.ClearHighlights();
        }
    }

    // React to game state changes
    private void OnMoveExecuted(MoveData move)
    {
        ChessPiece movingPiece = Board.Instance.GetPieceAt(move.from);
        if (movingPiece == null)
        {
            Debug.LogWarning($"[Sync] Could not find moving piece at {move.from}");
            return;
        }

        // En passant requires removing captured pawn from a different square before move animation.
        if (move.isEnPassant && move.capturedAt.HasValue)
        {
            Board.Instance.RemovePieceAt(move.capturedAt.Value);
        }

        Board.Instance.ExecuteMove(movingPiece, move.to);

        // Castling includes an additional rook move.
        if (move.isCastling && move.rookFrom.HasValue && move.rookTo.HasValue)
        {
            ChessPiece rook = Board.Instance.GetPieceAt(move.rookFrom.Value);
            if (rook != null)
            {
                Board.Instance.MovePieceWithoutCapture(rook, move.rookTo.Value);
            }
        }

        // Promotion visual replacement.
        if (move.promotedTo.HasValue)
        {
            Board.Instance.PromotePieceAt(move.to, move.promotedTo.Value);
        }

        Debug.Log($"[Move] {move.ToAlgebraic()} executed");
    }

    private void OnPhaseChanged(GamePhase newPhase)
    {
        Debug.Log($"[Phase] Game phase changed to: {newPhase}");
        // UI will display game over, check status, etc.
    }

    private void OnTurnChanged()
    {
        Debug.Log($"[Turn] Now {(GameState.Instance.IsWhiteToMove ? "White" : "Black")} to move");

        // Prevent stale highlights/selection when it becomes an AI-controlled turn.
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
        // Ignore cleanup from stale coroutines that were superseded by a newer AI turn.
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

        if (aiDifficulty == AIDifficulty.MediumMinimax)
        {
            hasMove = MinimaxAIPlayer.TryPickMove(
                GameState.Instance.BoardState,
                GameState.Instance.IsWhiteToMove,
                mediumMinimaxDepth,
                out chosenMove,
                mediumThinkTimeLimitMs,
                mediumNodeLimit);
        }
        else if (aiDifficulty == AIDifficulty.HardMinimax)
        {
            hasMove = MinimaxAIPlayer.TryPickMove(
                GameState.Instance.BoardState,
                GameState.Instance.IsWhiteToMove,
                hardMinimaxDepth,
                out chosenMove,
                hardThinkTimeLimitMs,
                hardNodeLimit);
        }
        else
        {
            hasMove = RandomAIPlayer.TryPickMove(GameState.Instance.BoardState, GameState.Instance.IsWhiteToMove, out chosenMove);
        }

        if (hasMove)
        {
            // Release queue before executing move so synchronous OnTurnChanged can schedule next AI turn.
            aiMoveQueued = false;
            bool moved = GameState.Instance.TryExecuteMove(chosenMove.from, chosenMove.to);
            if (!moved)
            {
                Debug.LogWarning("[AI] Failed to execute chosen move.");
            }
        }
        else
        {
            Debug.Log("[AI] No legal moves available.");
        }

        aiLastThinkingDuration = Time.unscaledTime - aiThinkingStartedAt;
        aiIsThinking = false;
        // Note: aiThinkingElapsed and aiThinkingStartedAt will be cleared by ClearAIThinkingState() in next Update or TryStartAITurn
        // Don't reset here so Update() can see the final elapsed time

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
        aiDifficulty = AIDifficulty.EasyRandom;
    }

    public void SetAIDifficultyMedium()
    {
        aiDifficulty = AIDifficulty.MediumMinimax;
    }

    public void SetAIDifficultyHard()
    {
        aiDifficulty = AIDifficulty.HardMinimax;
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