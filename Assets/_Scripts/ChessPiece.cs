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

    public List<Vector2Int> GetAvailableMoves(GameObject[,] board, int boardWidth, int boardHeight)
    {
        List<Vector2Int> r = new List<Vector2Int>();

        switch (pieceType)
        {
            case PieceType.Rook:
                Vector2Int[] rookDirections = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

                foreach (Vector2Int dir in rookDirections)
                {
                    for (int i = 1; i < 8; i++)
                    {
                        int nextX = pos.x + (dir.x * i);
                        int nextY = pos.y + (dir.y * i);

                        if (nextX < 0 || nextX >= boardWidth || nextY < 0 || nextY >= boardHeight) break;

                        if (board[nextX, nextY] != null)
                        {
                            ChessPiece otherPiece = board[nextX, nextY].GetComponent<ChessPiece>();
                            if (otherPiece.isWhite != this.isWhite)
                                r.Add(new Vector2Int(nextX, nextY));

                            break;
                        }

                        r.Add(new Vector2Int(nextX, nextY));
                    }
                }
                break;

            case PieceType.Knight:
                Vector2Int[] knightMoves = {
                    new Vector2Int(1, 2), new Vector2Int(2, 1),
                    new Vector2Int(-1, 2), new Vector2Int(-2, 1),
                    new Vector2Int(1, -2), new Vector2Int(2, -1),
                    new Vector2Int(-1, -2), new Vector2Int(-2, -1)
                };

                foreach (Vector2Int move in knightMoves)
                {
                    int nextX = pos.x + move.x;
                    int nextY = pos.y + move.y;

                    if (nextX >= 0 && nextX < boardWidth && nextY >= 0 && nextY < boardHeight)
                    {
                        if (board[nextX, nextY] == null || board[nextX, nextY].GetComponent<ChessPiece>().isWhite != this.isWhite)
                        {
                            r.Add(new Vector2Int(nextX, nextY));
                        }
                    }
                }
                break;

            case PieceType.Bishop:
                Vector2Int[] bishopDirections = {
                    new Vector2Int(1, 1), new Vector2Int(1, -1),
                    new Vector2Int(-1, 1), new Vector2Int(-1, -1)
                };

                foreach (Vector2Int dir in bishopDirections)
                {
                    for (int i = 1; i < 8; i++)
                    {
                        int nextX = pos.x + (dir.x * i);
                        int nextY = pos.y + (dir.y * i);

                        if (nextX < 0 || nextX >= boardWidth || nextY < 0 || nextY >= boardHeight) break;

                        if (board[nextX, nextY] != null)
                        {
                            if (board[nextX, nextY].GetComponent<ChessPiece>().isWhite != this.isWhite)
                                r.Add(new Vector2Int(nextX, nextY));
                            break;
                        }
                        r.Add(new Vector2Int(nextX, nextY));
                    }
                }
                break;

            case PieceType.Queen:
                Vector2Int[] queenDirections = {
                    Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right,
                    new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
                };

                foreach (Vector2Int dir in queenDirections)
                {
                    for (int i = 1; i < 8; i++)
                    {
                        int nextX = pos.x + (dir.x * i);
                        int nextY = pos.y + (dir.y * i);

                        if (nextX < 0 || nextX >= boardWidth || nextY < 0 || nextY >= boardHeight) break;

                        if (board[nextX, nextY] != null)
                        {
                            if (board[nextX, nextY].GetComponent<ChessPiece>().isWhite != this.isWhite)
                                r.Add(new Vector2Int(nextX, nextY));
                            break;
                        }
                        r.Add(new Vector2Int(nextX, nextY));
                    }
                }
                break;

            case PieceType.King:
                Vector2Int[] kingMoves = {
                    Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right,
                    new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
                };

                foreach (Vector2Int move in kingMoves)
                {
                    int nextX = pos.x + move.x;
                    int nextY = pos.y + move.y;

                    if (nextX >= 0 && nextX < boardWidth && nextY >= 0 && nextY < boardHeight)
                    {
                        if (board[nextX, nextY] == null || board[nextX, nextY].GetComponent<ChessPiece>().isWhite != this.isWhite)
                        {
                            r.Add(new Vector2Int(nextX, nextY));
                        }
                    }
                }
                break;

            case PieceType.Pawn:
                int direction = isWhite ? -1 : 1;
                int startRow = isWhite ? boardHeight - 2 : 1;

                int forwardY = pos.y + direction;
                if (forwardY >= 0 && forwardY < boardHeight)
                {
                    if (board[pos.x, forwardY] == null)
                    {
                        r.Add(new Vector2Int(pos.x, forwardY));

                        if (pos.y == startRow)
                        {
                            int doubleForwardY = pos.y + (direction * 2);
                            if (doubleForwardY >= 0 && doubleForwardY < boardHeight && board[pos.x, doubleForwardY] == null)
                            {
                                r.Add(new Vector2Int(pos.x, doubleForwardY));
                            }
                        }
                    }
                }

                int[] eatDirectionsX = { -1, 1 };
                foreach (int eatDirX in eatDirectionsX)
                {
                    int nextX = pos.x + eatDirX;
                    if (nextX >= 0 && nextX < boardWidth && forwardY >= 0 && forwardY < boardHeight)
                    {
                        if (board[nextX, forwardY] != null && board[nextX, forwardY].GetComponent<ChessPiece>().isWhite != this.isWhite)
                        {
                            r.Add(new Vector2Int(nextX, forwardY));
                        }
                    }
                }
                break;
        }

        return r;
    }
}
