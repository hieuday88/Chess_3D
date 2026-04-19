using UnityEngine;
[System.Serializable]
public class MoveData
{
    public Vector2Int from;
    public Vector2Int to;
    public ChessPiece.PieceType pieceMoved;
    public ChessPiece.PieceType? capturedPiece;
    public Vector2Int? capturedAt;
    public ChessPiece.PieceType? promotedTo;
    public bool isCastling;
    public bool isEnPassant;
    public Vector2Int? rookFrom;
    public Vector2Int? rookTo;
    public float timestamp;
    public int moveNumber;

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
        this.moveNumber = 0;
    }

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
            return to.x > from.x ? "O-O" : "O-O-O";
        }

        return $"{fromFile}{fromRank}{capture}{toFile}{toRank}{promotion}";
    }

    public override string ToString()
    {
        return ToAlgebraic();
    }
}
