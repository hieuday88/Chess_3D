using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Board : Singleton<Board>
{
    public float chessSize = 0.77f;
    public int width = 8;
    public int height = 8;
    public GameObject[,] chess = new GameObject[8, 8];

    [Header("Bù trừ vị trí (Offsets)")]
    public float yOffset = 0.22f;

    void Start()
    {

    }

    // Hàm tính toán tọa độ chuẩn để quân cờ nằm chính giữa ô và khớp với bàn cờ hình ảnh
    private Vector3 GetTileCenter(int logicX, int logicY)
    {
        // 1. Tính toán khoảng bù trừ để kéo toàn bộ đội hình 8x8 về tâm
        // Vì bàn cờ 8x8, nên nửa bàn cờ là 4 ô. Ta lùi về 4 ô để lấy tâm.
        float offsetX = (width / 2f) * chessSize;
        float offsetZ = (height / 2f) * chessSize;

        // 2. Tính tọa độ X, Z tương đối
        // (Vị trí ô) + (Một nửa ô để vào chính giữa) - (Bù trừ để về tâm)
        float localX = (logicX * chessSize) + (chessSize / 2f) - offsetX;
        float localZ = (logicY * chessSize) + (chessSize / 2f) - offsetZ;

        // 3. Cộng thêm tọa độ hiện tại của GameObject "Board"
        // Việc này giúp đội hình sinh ra dựa trên vị trí thực tế của bàn cờ trong Unity
        float worldX = transform.position.x + localX;
        float worldY = transform.position.y + yOffset; // Cộng thêm độ cao yOffset
        float worldZ = transform.position.z + localZ;

        return new Vector3(worldX, worldY, worldZ);
    }

    public void PlacePiece(ChessPiece.PieceType type, bool isWhite, Vector2Int pos, float rotateY = 0f)
    {
        string colorPrefix = isWhite ? "White" : "Black";
        string path = $"_Prefabs/{colorPrefix}_{type}";

        GameObject prefab = Resources.Load<GameObject>(path);

        if (prefab == null)
        {
            Debug.LogError($"[LỖI] Không tìm thấy file tên là '{colorPrefix}_{type}' trong thư mục Resources/_Prefabs!");
            return;
        }

        Vector3 finalPosition = GetTileCenter(pos.x, pos.y);

        GameObject pieceObj = Instantiate(prefab, finalPosition, Quaternion.Euler(0f, rotateY, 0f));

        ChessPiece piece = pieceObj.GetComponent<ChessPiece>();
        piece.Init(type, isWhite, pos);
        chess[pos.x, pos.y] = pieceObj;
    }

    public void Init()
    {
        // Initialize chess pieces on the board
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                chess[x, y] = null;
            }
        }

        // Place pawns
        for (int x = 0; x < width; x++)
        {
            PlacePiece(ChessPiece.PieceType.Pawn, false, new Vector2Int(x, 1));
            PlacePiece(ChessPiece.PieceType.Pawn, true, new Vector2Int(x, 6));
        }

        // Place other pieces
        PlacePiece(ChessPiece.PieceType.Rook, false, new Vector2Int(0, 0));
        PlacePiece(ChessPiece.PieceType.Knight, false, new Vector2Int(1, 0), 90f);
        PlacePiece(ChessPiece.PieceType.Bishop, false, new Vector2Int(2, 0));
        PlacePiece(ChessPiece.PieceType.Queen, false, new Vector2Int(3, 0));
        PlacePiece(ChessPiece.PieceType.King, false, new Vector2Int(4, 0));
        PlacePiece(ChessPiece.PieceType.Bishop, false, new Vector2Int(5, 0));
        PlacePiece(ChessPiece.PieceType.Knight, false, new Vector2Int(6, 0), 90f);
        PlacePiece(ChessPiece.PieceType.Rook, false, new Vector2Int(7, 0));

        PlacePiece(ChessPiece.PieceType.Rook, true, new Vector2Int(0, 7));
        PlacePiece(ChessPiece.PieceType.Knight, true, new Vector2Int(1, 7), -90f);
        PlacePiece(ChessPiece.PieceType.Bishop, true, new Vector2Int(2, 7));
        PlacePiece(ChessPiece.PieceType.Queen, true, new Vector2Int(3, 7));
        PlacePiece(ChessPiece.PieceType.King, true, new Vector2Int(4, 7));
        PlacePiece(ChessPiece.PieceType.Bishop, true, new Vector2Int(5, 7));
        PlacePiece(ChessPiece.PieceType.Knight, true, new Vector2Int(6, 7), -90f);
        PlacePiece(ChessPiece.PieceType.Rook, true, new Vector2Int(7, 7));
    }
}