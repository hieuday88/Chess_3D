using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pure data representation of board state that can be cloned, simulated, and compared.
/// Separates game state from visual representation (GameObject hierarchy).
/// Enables: move simulation for legal-move checking, undo/redo, AI evaluation.
/// </summary>
[System.Serializable]
public class BoardState
{
    /// <summary>Snapshot of pieces: [x, y] = piece info or null if empty</summary>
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

    /// <summary>Board state: [x,y] = piece snapshot or null if empty</summary>
    public PieceSnapshot[,] pieces;

    /// <summary>Whose turn is it?</summary>
    public bool isWhiteTurn;

    /// <summary>Move history for this state</summary>
    public List<MoveData> moveHistory;

    /// <summary>Castling eligibility: [0]=white kingside, [1]=white queenside, [2]=black kingside, [3]=black queenside</summary>
    public bool[] castlingRights;

    /// <summary>If last move was a 2-square pawn advance, store the en passant target square; else (-1,-1)</summary>
    public Vector2Int enPassantTarget;

    /// <summary>Halfmove clock since last capture or pawn advance (for 50-move rule)</summary>
    public int halfmoveClock;

    /// <summary>Fullmove number (increments after black's move)</summary>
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

        // Initialize with empty board
        for (int x = 0; x < boardWidth; x++)
            for (int y = 0; y < boardHeight; y++)
                pieces[x, y] = EmptyPiece();
    }

    public static PieceSnapshot EmptyPiece()
    {
        return new PieceSnapshot { isOccupied = false, type = default, isWhite = default };
    }

    /// <summary>
    /// Deep clone of this board state for simulation (e.g., testing if a move leaves king in check)
    /// </summary>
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

    /// <summary>
    /// Get piece at board position, or null if empty
    /// </summary>
    public PieceSnapshot? GetPieceAt(Vector2Int pos)
    {
        if (pos.x < 0 || pos.x >= boardWidth || pos.y < 0 || pos.y >= boardHeight)
            return null;

        PieceSnapshot piece = pieces[pos.x, pos.y];
        return piece.isOccupied ? piece : null;
    }

    /// <summary>
    /// Set piece at position (used during move simulation)
    /// </summary>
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

    /// <summary>
    /// Find king position for a given color
    /// </summary>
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

    /// <summary>
    /// Create a printable board string for debugging
    /// </summary>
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
