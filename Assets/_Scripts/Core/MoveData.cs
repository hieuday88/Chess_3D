using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Represents a single move with full metadata for history, undo, move legality checking,
/// and special move handling (en passant, castling, promotion).
/// </summary>
[System.Serializable]
public class MoveData
{
    public Vector2Int from;
    public Vector2Int to;
    public ChessPiece.PieceType pieceMoved;
    public ChessPiece.PieceType? capturedPiece; // null if no capture
    public Vector2Int? capturedAt; // capture square (differs from `to` for en passant)
    public ChessPiece.PieceType? promotedTo; // null unless pawn promotion
    public bool isCastling;
    public bool isEnPassant;
    public Vector2Int? rookFrom;
    public Vector2Int? rookTo;
    public float timestamp;
    public int moveNumber; // Sequential index in game

    public MoveData(
        Vector2Int from,
        Vector2Int to,
        ChessPiece.PieceType pieceMoved,
        ChessPiece.PieceType? capturedPiece = null,
        ChessPiece.PieceType? promotedTo = null,
        bool isCastling = false,
        bool isEnPassant = false)
    {
        this.from = from;
        this.to = to;
        this.pieceMoved = pieceMoved;
        this.capturedPiece = capturedPiece;
        this.capturedAt = null;
        this.promotedTo = promotedTo;
        this.isCastling = isCastling;
        this.isEnPassant = isEnPassant;
        this.rookFrom = null;
        this.rookTo = null;
        this.timestamp = Time.time;
        this.moveNumber = 0; // Will be set by caller
    }

    /// <summary>
    /// Get algebraic notation representation of move (e.g., "e2-e4", "Nxf6")
    /// Simplified version; full chess notation would be more complex.
    /// </summary>
    public string ToAlgebraic()
    {
        char fromFile = (char)('a' + from.x);
        char fromRank = (char)('1' + from.y);
        char toFile = (char)('a' + to.x);
        char toRank = (char)('1' + to.y);

        string capture = capturedPiece.HasValue ? "x" : "-";
        string promotion = promotedTo.HasValue ? $"={promotedTo.Value.ToString()[0]}" : "";

        if (isCastling)
        {
            return to.x > from.x ? "O-O" : "O-O-O"; // Kingside or Queenside
        }

        return $"{fromFile}{fromRank}{capture}{toFile}{toRank}{promotion}";
    }

    public override string ToString()
    {
        return ToAlgebraic();
    }
}
