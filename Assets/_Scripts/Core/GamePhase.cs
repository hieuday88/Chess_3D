using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Defines all possible game states in a chess game.
/// Helps orchestrate input gating, UI display, and game-end logic.
/// </summary>
public enum GamePhase
{
    /// <summary>Normal gameplay - moves are allowed</summary>
    Playing,

    /// <summary>Active player's king is attacked - must respond to check</summary>
    Check,

    /// <summary>Active player's king is attacked and no legal moves exist - game over, active player lost</summary>
    Checkmate,

    /// <summary>Active player has no legal moves but king is not attacked - draw by stalemate</summary>
    Stalemate,

    /// <summary>Insufficient material to checkmate (e.g., K+N vs K) - draw</summary>
    InsufficientMaterial,

    /// <summary>Same position repeated 3 times - draw</summary>
    ThreefoldRepetition,

    /// <summary>50 moves without capture or pawn move - draw</summary>
    FiftyMoveRule,

    /// <summary>Player conceded - game over</summary>
    ResignedByWhite,

    /// <summary>Player conceded - game over</summary>
    ResignedByBlack,

    /// <summary>Both players agreed to draw - draw</summary>
    AgreedDraw
}
