using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChessPiece : MonoBehaviour
{
    public enum PieceType { Pawn, Rook, Knight, Bishop, Queen, King }
    public PieceType pieceType;
    public bool isWhite;
    public Vector2Int pos;

    public void Init(PieceType type, bool isWhite, Vector2Int pos)
    {
        this.pieceType = type;
        this.isWhite = isWhite;
        this.pos = pos;
    }
}
