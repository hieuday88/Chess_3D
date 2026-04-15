using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central game state manager: orchestrates turn system, rule enforcement, move history,
/// and game phase transitions.
/// 
/// Separation of concerns:
/// - GameState: pure game logic and state
/// - GameManager: input handling and UI orchestration
/// - Board: board rendering/physics synchronization
/// - RulesEngine: rule checking (imported into GameState)
/// </summary>
public class GameState : MonoBehaviour
{
    public static GameState Instance { get; private set; }

    [Header("Game State")]
    [SerializeField] private GamePhase currentPhase = GamePhase.Playing;
    [SerializeField] private bool isWhiteToMove = true;
    [SerializeField] private BoardState boardState;
    [SerializeField] private ChessPiece.PieceType defaultPromotionPiece = ChessPiece.PieceType.Queen;

    public GamePhase CurrentPhase => currentPhase;
    public bool IsWhiteToMove => isWhiteToMove;
    public BoardState BoardState => boardState;

    // Events for UI/listeners to react to game state changes
    public System.Action<MoveData> OnMoveExecuted;
    public System.Action<GamePhase> OnPhaseChanged;
    public System.Action OnTurnChanged;

    // Position repetition tracking for threefold draw rule
    private Dictionary<string, int> positionCounts = new Dictionary<string, int>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeGameState();
    }

    private void InitializeGameState()
    {
        // Create initial board state
        boardState = new BoardState();
        isWhiteToMove = true;
        currentPhase = GamePhase.Playing;
        positionCounts.Clear();
    }

    public void SyncFromBoard(GameObject[,] boardObjects, int width, int height)
    {
        boardState = new BoardState();
        boardState.boardWidth = width;
        boardState.boardHeight = height;
        boardState.pieces = new BoardState.PieceSnapshot[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                GameObject pieceObj = boardObjects[x, y];
                if (pieceObj == null)
                {
                    boardState.pieces[x, y] = BoardState.EmptyPiece();
                    continue;
                }

                ChessPiece piece = pieceObj.GetComponent<ChessPiece>();
                if (piece == null)
                {
                    boardState.pieces[x, y] = BoardState.EmptyPiece();
                    continue;
                }

                boardState.pieces[x, y] = new BoardState.PieceSnapshot(piece.pieceType, piece.isWhite);
            }
        }

        boardState.castlingRights = new bool[4] { true, true, true, true };
        boardState.enPassantTarget = new Vector2Int(-1, -1);
        boardState.halfmoveClock = 0;
        boardState.fullmoveNumber = 1;
        boardState.moveHistory = new List<MoveData>();

        isWhiteToMove = true;
        currentPhase = GamePhase.Playing;
        positionCounts.Clear();
        RegisterCurrentPosition();
    }

    /// <summary>
    /// Attempt to execute a move. Returns true if successful, false if illegal.
    /// Updates board state, move history, turn, and game phase.
    /// </summary>
    public bool TryExecuteMove(Vector2Int from, Vector2Int to)
    {
        // Validate move legality
        if (!RulesEngine.IsMoveLegal(boardState, from, to, isWhiteToMove))
        {
            Debug.LogWarning($"[GameState] Illegal move attempted: {from} -> {to}");
            return false;
        }

        // Create move data
        BoardState.PieceSnapshot? movingPiece = boardState.GetPieceAt(from);
        BoardState.PieceSnapshot? capturedPiece = boardState.GetPieceAt(to);

        if (!movingPiece.HasValue)
            return false;

        MoveData move = new MoveData(
            from,
            to,
            movingPiece.Value.type,
            capturedPiece.HasValue ? capturedPiece.Value.type : null
        );

        // Special move metadata
        bool isCastling = movingPiece.Value.type == ChessPiece.PieceType.King && Mathf.Abs(to.x - from.x) == 2;
        bool isEnPassant = movingPiece.Value.type == ChessPiece.PieceType.Pawn && from.x != to.x && !capturedPiece.HasValue && boardState.enPassantTarget == to;
        bool isPromotion = movingPiece.Value.type == ChessPiece.PieceType.Pawn && ((movingPiece.Value.isWhite && to.y == 0) || (!movingPiece.Value.isWhite && to.y == boardState.boardHeight - 1));

        move.isCastling = isCastling;
        move.isEnPassant = isEnPassant;

        if (isEnPassant)
        {
            int capturedPawnY = movingPiece.Value.isWhite ? to.y + 1 : to.y - 1;
            Vector2Int capturedAt = new Vector2Int(to.x, capturedPawnY);
            BoardState.PieceSnapshot? epCaptured = boardState.GetPieceAt(capturedAt);
            move.capturedAt = capturedAt;
            move.capturedPiece = epCaptured.HasValue ? epCaptured.Value.type : null;
        }
        else if (capturedPiece.HasValue)
        {
            move.capturedAt = to;
        }

        if (isCastling)
        {
            int rookFromX = to.x > from.x ? boardState.boardWidth - 1 : 0;
            int rookToX = to.x > from.x ? to.x - 1 : to.x + 1;
            move.rookFrom = new Vector2Int(rookFromX, from.y);
            move.rookTo = new Vector2Int(rookToX, from.y);
        }

        if (isPromotion)
        {
            move.promotedTo = defaultPromotionPiece;
        }

        // Update halfmove clock
        bool pawnMove = movingPiece.Value.type == ChessPiece.PieceType.Pawn;
        bool anyCapture = move.capturedPiece.HasValue;
        boardState.halfmoveClock = (pawnMove || anyCapture) ? 0 : boardState.halfmoveClock + 1;

        // Update castling rights
        UpdateCastlingRights(movingPiece.Value, from, to, move);

        // Update en passant target (only valid immediately after 2-square pawn move)
        boardState.enPassantTarget = new Vector2Int(-1, -1);
        if (movingPiece.Value.type == ChessPiece.PieceType.Pawn && Mathf.Abs(to.y - from.y) == 2)
        {
            boardState.enPassantTarget = new Vector2Int(from.x, (from.y + to.y) / 2);
        }

        // Execute move on board state
        RulesEngine.ApplyMoveToState(boardState, from, to, move.promotedTo);

        move.moveNumber = boardState.moveHistory.Count;
        boardState.moveHistory.Add(move);

        // Switch turn
        isWhiteToMove = !isWhiteToMove;
        boardState.isWhiteTurn = isWhiteToMove;
        if (isWhiteToMove)
        {
            boardState.fullmoveNumber++;
        }
        OnTurnChanged?.Invoke();

        // Update game phase
        RegisterCurrentPosition();

        GamePhase newPhase = RulesEngine.DetermineGamePhase(boardState, isWhiteToMove);
        if (boardState.halfmoveClock >= 100)
        {
            newPhase = GamePhase.FiftyMoveRule;
        }
        else if (GetPositionRepetitionCount() >= 3)
        {
            newPhase = GamePhase.ThreefoldRepetition;
        }

        if (newPhase != currentPhase)
        {
            currentPhase = newPhase;
            OnPhaseChanged?.Invoke(currentPhase);
        }

        // Notify listeners
        OnMoveExecuted?.Invoke(move);

        Debug.Log($"[GameState] Move executed: {move.ToAlgebraic()} - Phase: {currentPhase}");
        return true;
    }

    private void UpdateCastlingRights(BoardState.PieceSnapshot movingPiece, Vector2Int from, Vector2Int to, MoveData move)
    {
        // Moving king removes both castling rights for that side
        if (movingPiece.type == ChessPiece.PieceType.King)
        {
            if (movingPiece.isWhite)
            {
                boardState.castlingRights[0] = false;
                boardState.castlingRights[1] = false;
            }
            else
            {
                boardState.castlingRights[2] = false;
                boardState.castlingRights[3] = false;
            }
        }

        // Moving rook removes corresponding side
        if (movingPiece.type == ChessPiece.PieceType.Rook)
        {
            if (movingPiece.isWhite)
            {
                if (from == new Vector2Int(7, 7)) boardState.castlingRights[0] = false;
                if (from == new Vector2Int(0, 7)) boardState.castlingRights[1] = false;
            }
            else
            {
                if (from == new Vector2Int(7, 0)) boardState.castlingRights[2] = false;
                if (from == new Vector2Int(0, 0)) boardState.castlingRights[3] = false;
            }
        }

        // Capturing rook on initial square removes opponent rights
        if (move.capturedPiece.HasValue && move.capturedPiece.Value == ChessPiece.PieceType.Rook && move.capturedAt.HasValue)
        {
            Vector2Int cap = move.capturedAt.Value;
            if (cap == new Vector2Int(7, 7)) boardState.castlingRights[0] = false;
            if (cap == new Vector2Int(0, 7)) boardState.castlingRights[1] = false;
            if (cap == new Vector2Int(7, 0)) boardState.castlingRights[2] = false;
            if (cap == new Vector2Int(0, 0)) boardState.castlingRights[3] = false;
        }
    }

    /// <summary>
    /// Get all legally valid moves for a piece at position
    /// </summary>
    public List<Vector2Int> GetLegalMovesForPiece(Vector2Int pos)
    {
        List<Vector2Int> legalMoves = new List<Vector2Int>();

        BoardState.PieceSnapshot? piece = boardState.GetPieceAt(pos);
        if (!piece.HasValue || piece.Value.isWhite != isWhiteToMove)
            return legalMoves;

        List<Vector2Int> pseudoLegal = RulesEngine.GetPseudoLegalMoves(boardState, pos, piece.Value.type);

        foreach (Vector2Int target in pseudoLegal)
        {
            if (RulesEngine.IsMoveLegal(boardState, pos, target, isWhiteToMove))
                legalMoves.Add(target);
        }

        return legalMoves;
    }

    /// <summary>
    /// Is the current player in check?
    /// </summary>
    public bool IsCurrentPlayerInCheck()
    {
        return RulesEngine.IsKingInCheck(boardState, isWhiteToMove);
    }

    /// <summary>
    /// Is the game over? (Checkmate, stalemate, draw, resignation, etc.)
    /// </summary>
    public bool IsGameOver()
    {
        return currentPhase switch
        {
            GamePhase.Playing => false,
            GamePhase.Check => false,
            _ => true
        };
    }

    /// <summary>
    /// Get move history
    /// </summary>
    public List<MoveData> GetMoveHistory()
    {
        return boardState.moveHistory;
    }

    /// <summary>
    /// Reset game to initial state
    /// </summary>
    public void ResetGame()
    {
        InitializeGameState();
        RegisterCurrentPosition();
        OnPhaseChanged?.Invoke(currentPhase);
        OnTurnChanged?.Invoke();
        Debug.Log("[GameState] Game reset");
    }

    /// <summary>
    /// Get whose turn it is (for UI display)
    /// </summary>
    public string GetCurrentPlayerName()
    {
        return isWhiteToMove ? "White" : "Black";
    }

    public void SetDefaultPromotionPiece(ChessPiece.PieceType pieceType)
    {
        // Only valid promotion targets
        if (pieceType == ChessPiece.PieceType.Queen ||
            pieceType == ChessPiece.PieceType.Rook ||
            pieceType == ChessPiece.PieceType.Bishop ||
            pieceType == ChessPiece.PieceType.Knight)
        {
            defaultPromotionPiece = pieceType;
        }
    }

    private void RegisterCurrentPosition()
    {
        string key = BuildPositionKey();
        if (positionCounts.ContainsKey(key))
        {
            positionCounts[key]++;
        }
        else
        {
            positionCounts[key] = 1;
        }
    }

    private int GetPositionRepetitionCount()
    {
        string key = BuildPositionKey();
        return positionCounts.TryGetValue(key, out int count) ? count : 0;
    }

    private string BuildPositionKey()
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder(256);
        sb.Append(isWhiteToMove ? 'w' : 'b');
        sb.Append('|');
        sb.Append(boardState.castlingRights[0] ? 'K' : '-');
        sb.Append(boardState.castlingRights[1] ? 'Q' : '-');
        sb.Append(boardState.castlingRights[2] ? 'k' : '-');
        sb.Append(boardState.castlingRights[3] ? 'q' : '-');
        sb.Append('|');
        sb.Append(boardState.enPassantTarget.x);
        sb.Append(',');
        sb.Append(boardState.enPassantTarget.y);
        sb.Append('|');

        for (int y = 0; y < boardState.boardHeight; y++)
        {
            for (int x = 0; x < boardState.boardWidth; x++)
            {
                BoardState.PieceSnapshot? piece = boardState.GetPieceAt(new Vector2Int(x, y));
                if (!piece.HasValue)
                {
                    sb.Append('.');
                    continue;
                }

                char p = piece.Value.type switch
                {
                    ChessPiece.PieceType.Pawn => 'p',
                    ChessPiece.PieceType.Rook => 'r',
                    ChessPiece.PieceType.Knight => 'n',
                    ChessPiece.PieceType.Bishop => 'b',
                    ChessPiece.PieceType.Queen => 'q',
                    ChessPiece.PieceType.King => 'k',
                    _ => '?'
                };
                sb.Append(piece.Value.isWhite ? char.ToUpperInvariant(p) : p);
            }
        }

        return sb.ToString();
    }
}
