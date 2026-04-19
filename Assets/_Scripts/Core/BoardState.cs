using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class BoardState
{
    [System.Serializable]
    public struct PieceSnapshot
    {
        public bool isOccupied;
        public ChessPiece.PieceType type;
        public bool isWhite;

        public PieceSnapshot(ChessPiece.PieceType type, bool isWhite)
        {
            this.isOccupied = true;
            this.type = type;
            this.isWhite = isWhite;
        }
    }

    public int boardWidth = 8;
    public int boardHeight = 8;

    public PieceSnapshot[,] pieces;

    public bool isWhiteTurn;

    public List<MoveData> moveHistory;

    public bool[] castlingRights;

    public Vector2Int enPassantTarget;

    public int halfmoveClock;

    public int fullmoveNumber;

    public BoardState()
    {
        boardWidth = 8;
        boardHeight = 8;
        pieces = new PieceSnapshot[boardWidth, boardHeight];
        isWhiteTurn = true;
        moveHistory = new List<MoveData>();
        castlingRights = new bool[4] { true, true, true, true };
        enPassantTarget = new Vector2Int(-1, -1);
        halfmoveClock = 0;
        fullmoveNumber = 1;

        for (int x = 0; x < boardWidth; x++)
            for (int y = 0; y < boardHeight; y++)
                pieces[x, y] = EmptyPiece();
    }

    public static PieceSnapshot EmptyPiece()
    {
        return new PieceSnapshot { isOccupied = false, type = default, isWhite = default };
    }

    public BoardState Clone()
    {
        BoardState clone = new BoardState()
        {
            boardWidth = this.boardWidth,
            boardHeight = this.boardHeight,
            isWhiteTurn = this.isWhiteTurn,
            enPassantTarget = this.enPassantTarget,
            halfmoveClock = this.halfmoveClock,
            fullmoveNumber = this.fullmoveNumber
        };

        clone.pieces = (PieceSnapshot[,])this.pieces.Clone();

        clone.castlingRights = new bool[4];
        System.Array.Copy(this.castlingRights, clone.castlingRights, 4);

        clone.moveHistory = new List<MoveData>(this.moveHistory);

        return clone;
    }

    public PieceSnapshot? GetPieceAt(Vector2Int pos)
    {
        if (pos.x < 0 || pos.x >= boardWidth || pos.y < 0 || pos.y >= boardHeight)
            return null;

        PieceSnapshot piece = pieces[pos.x, pos.y];
        return piece.isOccupied ? piece : null;
    }

    public void SetPieceAt(Vector2Int pos, PieceSnapshot? piece)
    {
        if (pos.x < 0 || pos.x >= boardWidth || pos.y < 0 || pos.y >= boardHeight)
            return;

        if (piece.HasValue)
            pieces[pos.x, pos.y] = piece.Value;
        else
            pieces[pos.x, pos.y] = EmptyPiece();
    }

    public bool IsOccupied(Vector2Int pos)
    {
        if (pos.x < 0 || pos.x >= boardWidth || pos.y < 0 || pos.y >= boardHeight)
            return false;
        return pieces[pos.x, pos.y].isOccupied;
    }

    public Vector2Int? FindKing(bool isWhiteKing)
    {
        for (int x = 0; x < boardWidth; x++)
        {
            for (int y = 0; y < boardHeight; y++)
            {
                PieceSnapshot? piece = GetPieceAt(new Vector2Int(x, y));
                if (piece.HasValue && piece.Value.type == ChessPiece.PieceType.King && piece.Value.isWhite == isWhiteKing)
                    return new Vector2Int(x, y);
            }
        }
        return null;
    }

    public override string ToString()
    {
        string result = "BoardState:\n";
        for (int y = boardHeight - 1; y >= 0; y--)
        {
            for (int x = 0; x < boardWidth; x++)
            {
                PieceSnapshot? piece = GetPieceAt(new Vector2Int(x, y));
                if (piece.HasValue)
                {
                    char symbol = piece.Value.type switch
                    {
                        ChessPiece.PieceType.Pawn => 'P',
                        ChessPiece.PieceType.Rook => 'R',
                        ChessPiece.PieceType.Knight => 'N',
                        ChessPiece.PieceType.Bishop => 'B',
                        ChessPiece.PieceType.Queen => 'Q',
                        ChessPiece.PieceType.King => 'K',
                        _ => '?'
                    };
                    result += (piece.Value.isWhite ? char.ToUpper(symbol) : char.ToLower(symbol)) + " ";
                }
                else
                {
                    result += ". ";
                }
            }
            result += $" {y}\n";
        }
        result += "a b c d e f g h\n";
        return result;
    }
}
