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

    // Hàm trả về danh sách các nước đi hợp lệ
    public List<Vector2Int> GetAvailableMoves(GameObject[,] board, int boardWidth, int boardHeight)
    {
        List<Vector2Int> r = new List<Vector2Int>();

        switch (pieceType)
        {
            case PieceType.Rook: // QUÂN XE
                // Quét tia theo 4 hướng: Phải, Trái, Lên, Xuống
                Vector2Int[] rookDirections = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

                foreach (Vector2Int dir in rookDirections)
                {
                    for (int i = 1; i < 8; i++) // Xe có thể đi tối đa 7 ô
                    {
                        int nextX = pos.x + (dir.x * i);
                        int nextY = pos.y + (dir.y * i);

                        // Rơi ra ngoài bàn cờ -> Dừng quét hướng này
                        if (nextX < 0 || nextX >= boardWidth || nextY < 0 || nextY >= boardHeight) break;

                        // Nếu gặp một ô có quân cờ
                        if (board[nextX, nextY] != null)
                        {
                            ChessPiece otherPiece = board[nextX, nextY].GetComponent<ChessPiece>();
                            // Nếu là quân địch -> Cho phép đi vào để ăn, rồi dừng lại
                            if (otherPiece.isWhite != this.isWhite)
                                r.Add(new Vector2Int(nextX, nextY));

                            break; // Dù là địch hay ta thì cũng chặn đường của Xe, phải break vòng lặp
                        }

                        // Nếu là ô trống -> Thêm vào list hợp lệ
                        r.Add(new Vector2Int(nextX, nextY));
                    }
                }
                break;

            case PieceType.Knight: // QUÂN MÃ
                // Mã có 8 vị trí có thể nhảy (hình chữ L)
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

                    // Kiểm tra xem có lọt ra ngoài bàn cờ không
                    if (nextX >= 0 && nextX < boardWidth && nextY >= 0 && nextY < boardHeight)
                    {
                        // Kiểm tra xem ô đó trống, hoặc là quân địch thì mới được đi
                        if (board[nextX, nextY] == null || board[nextX, nextY].GetComponent<ChessPiece>().isWhite != this.isWhite)
                        {
                            r.Add(new Vector2Int(nextX, nextY));
                        }
                    }
                }
                break;

            case PieceType.Bishop: // QUÂN TƯỢNG (Đi chéo)
                // 4 hướng chéo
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
                            break; // Gặp vật cản là dừng hướng này
                        }
                        r.Add(new Vector2Int(nextX, nextY));
                    }
                }
                break;

            case PieceType.Queen: // QUÂN HẬU (Kết hợp Xe + Tượng)
                // 8 hướng di chuyển
                Vector2Int[] queenDirections = {
                    Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right, // Giống Xe
                    new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) // Giống Tượng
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

            case PieceType.King: // QUÂN VUA (Đi 1 ô, 8 hướng)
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

            case PieceType.Pawn: // QUÂN TỐT (Luật phức tạp nhất)
                // Với cách setup ở Board: Trắng ở phía y lớn và đi xuống, Đen ở y nhỏ và đi lên
                int direction = isWhite ? -1 : 1;
                int startRow = isWhite ? boardHeight - 2 : 1;

                // 1. ĐI THẲNG 1 Ô
                int forwardY = pos.y + direction;
                if (forwardY >= 0 && forwardY < boardHeight)
                {
                    // Tốt chỉ được đi thẳng nếu ô phía trước TRỐNG
                    if (board[pos.x, forwardY] == null)
                    {
                        r.Add(new Vector2Int(pos.x, forwardY));

                        // 2. ĐI THẲNG 2 Ô TỪ VỊ TRÍ XUẤT PHÁT
                        // Chỉ cho đi 2 ô ở hàng xuất phát
                        if (pos.y == startRow)
                        {
                            int doubleForwardY = pos.y + (direction * 2);
                            // Ô thứ 2 cũng phải nằm trong bàn và trống mới được đi
                            if (doubleForwardY >= 0 && doubleForwardY < boardHeight && board[pos.x, doubleForwardY] == null)
                            {
                                r.Add(new Vector2Int(pos.x, doubleForwardY));
                            }
                        }
                    }
                }

                // 3. ĂN CHÉO (Phải kiểm tra 2 bên trái/phải)
                int[] eatDirectionsX = { -1, 1 }; // Chéo trái, chéo phải
                foreach (int eatDirX in eatDirectionsX)
                {
                    int nextX = pos.x + eatDirX;
                    if (nextX >= 0 && nextX < boardWidth && forwardY >= 0 && forwardY < boardHeight)
                    {
                        // CHỈ ĐƯỢC ĐI CHÉO NẾU CÓ QUÂN ĐỊCH Ở ĐÓ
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
