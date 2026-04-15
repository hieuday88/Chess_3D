using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class Board : Singleton<Board>
{
    [Header("Animation Settings")]
    public float animationDuration = 0.3f;
    public Ease animationEase = Ease.InOutCubic;

    public float chessSize = 0.77f;
    public int width = 8;
    public int height = 8;
    public GameObject[,] chess = new GameObject[8, 8];

    [Header("Bù trừ vị trí (Offsets)")]
    public float yOffset = 0.22f;
    private GameObject highlightPrefab = null;
    private List<GameObject> activeHighlights = new List<GameObject>();
    void Start()
    {
        highlightPrefab = Resources.Load<GameObject>("_Prefabs/Tile_Highlight");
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

    public Vector2Int GetTileIndexFromHit(Vector3 hitPoint)
    {
        // 1. Tìm tọa độ X, Z của mép dưới cùng bên trái bàn cờ (ô 0,0)
        float startX = transform.position.x - ((width / 2f) * chessSize);
        float startZ = transform.position.z - ((height / 2f) * chessSize);

        // 2. Tính khoảng cách từ điểm click chuột đến cái mép đó
        float distanceFromStartX = hitPoint.x - startX;
        float distanceFromStartZ = hitPoint.z - startZ;

        // 3. Chia cho kích thước 1 ô và ép kiểu về số nguyên
        int x = Mathf.FloorToInt(distanceFromStartX / chessSize);
        int y = Mathf.FloorToInt(distanceFromStartZ / chessSize);

        return new Vector2Int(x, y);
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
        // Clear highlights and destroy any existing pieces in scene to avoid duplicates after reset.
        ClearHighlights();
        ChessPiece[] existingPieces = FindObjectsByType<ChessPiece>(FindObjectsSortMode.None);
        foreach (ChessPiece piece in existingPieces)
        {
            Destroy(piece.gameObject);
        }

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
        PlacePiece(ChessPiece.PieceType.Queen, false, new Vector2Int(4, 0));
        PlacePiece(ChessPiece.PieceType.King, false, new Vector2Int(3, 0));
        PlacePiece(ChessPiece.PieceType.Bishop, false, new Vector2Int(5, 0));
        PlacePiece(ChessPiece.PieceType.Knight, false, new Vector2Int(6, 0), 90f);
        PlacePiece(ChessPiece.PieceType.Rook, false, new Vector2Int(7, 0));

        PlacePiece(ChessPiece.PieceType.Rook, true, new Vector2Int(0, 7));
        PlacePiece(ChessPiece.PieceType.Knight, true, new Vector2Int(1, 7), -90f);
        PlacePiece(ChessPiece.PieceType.Bishop, true, new Vector2Int(2, 7));
        PlacePiece(ChessPiece.PieceType.Queen, true, new Vector2Int(4, 7));
        PlacePiece(ChessPiece.PieceType.King, true, new Vector2Int(3, 7));
        PlacePiece(ChessPiece.PieceType.Bishop, true, new Vector2Int(5, 7));
        PlacePiece(ChessPiece.PieceType.Knight, true, new Vector2Int(6, 7), -90f);
        PlacePiece(ChessPiece.PieceType.Rook, true, new Vector2Int(7, 7));
    }

    // Hàm này phải để public để GameManager có thể gọi được
    public void ExecuteMove(ChessPiece piece, Vector2Int targetPos)
    {
        // Note: Game logic now handled by GameState.TryExecuteMove()
        // This method is now just for synchronizing visuals with board state

        // Nếu ô đích có quân thì xử lý ăn quân trước khi ghi đè mảng
        GameObject targetPieceObj = chess[targetPos.x, targetPos.y];
        if (targetPieceObj != null && targetPieceObj != piece.gameObject)
        {
            ChessPiece targetPiece = targetPieceObj.GetComponent<ChessPiece>();

            // Safety guard: không cho tự ăn quân cùng màu
            if (targetPiece != null && targetPiece.isWhite == piece.isWhite)
            {
                Debug.LogWarning("[Cảnh báo] Nước đi không hợp lệ: không thể ăn quân cùng màu.");
                return;
            }

            if (targetPiece != null)
            {
                Debug.Log($"[Ăn quân] {(piece.isWhite ? "White" : "Black")} {piece.pieceType} ăn {(targetPiece.isWhite ? "White" : "Black")} {targetPiece.pieceType} tại ô [{targetPos.x}, {targetPos.y}]");
            }

            Destroy(targetPieceObj);
        }

        // 1. Dọn dẹp ô cũ: Gắn ô cũ trong mảng thành null
        chess[piece.pos.x, piece.pos.y] = null;

        // 2. Cập nhật dữ liệu mới: Gắn quân cờ vào ô mới trong mảng 
        piece.pos = targetPos;
        chess[targetPos.x, targetPos.y] = piece.gameObject;

        // 3. Dịch chuyển mô hình 3D với animation
        AnimateMovePiece(piece, targetPos);

        Debug.Log($"[Thực thi] Quân {piece.pieceType} đã dịch chuyển tới ô [{targetPos.x}, {targetPos.y}]");
    }

    public ChessPiece GetPieceAt(Vector2Int pos)
    {
        if (pos.x < 0 || pos.x >= width || pos.y < 0 || pos.y >= height)
            return null;

        GameObject obj = chess[pos.x, pos.y];
        return obj != null ? obj.GetComponent<ChessPiece>() : null;
    }

    public void RemovePieceAt(Vector2Int pos)
    {
        if (pos.x < 0 || pos.x >= width || pos.y < 0 || pos.y >= height)
            return;

        GameObject obj = chess[pos.x, pos.y];
        if (obj != null)
        {
            chess[pos.x, pos.y] = null;
            Destroy(obj);
        }
    }

    public void MovePieceWithoutCapture(ChessPiece piece, Vector2Int targetPos)
    {
        if (piece == null)
            return;

        chess[piece.pos.x, piece.pos.y] = null;
        piece.pos = targetPos;
        chess[targetPos.x, targetPos.y] = piece.gameObject;

        // Animate the piece movement
        AnimateMovePiece(piece, targetPos);
    }

    /// <summary>Animate piece movement from current position to target tile using DOTween</summary>
    private void AnimateMovePiece(ChessPiece piece, Vector2Int targetPos)
    {
        Vector3 targetWorldPos = GetTileCenter(targetPos.x, targetPos.y);

        // Kill any existing tween on this piece to ensure smooth animation
        piece.transform.DOKill();

        // Animate position with configured duration and easing
        piece.transform.DOMove(targetWorldPos, animationDuration)
            .SetEase(animationEase);
    }

    public void PromotePieceAt(Vector2Int pos, ChessPiece.PieceType newType)
    {
        ChessPiece piece = GetPieceAt(pos);
        if (piece == null)
            return;

        bool isWhite = piece.isWhite;
        float rotateY = piece.transform.eulerAngles.y;

        RemovePieceAt(pos);
        PlacePiece(newType, isWhite, pos, rotateY);
    }

    public void ShowHighlights(List<Vector2Int> moves)
    {
        // Xóa hết highlight cũ trước khi vẽ highlight mới
        ClearHighlights();

        foreach (Vector2Int move in moves)
        {
            // Tận dụng lại hàm GetTileCenter để lấy tọa độ 3D chuẩn xác
            Vector3 spawnPos = GetTileCenter(move.x, move.y);
            // Tạo ra và add vào danh sách quản lý
            GameObject highlight = Instantiate(highlightPrefab, spawnPos, Quaternion.identity);
            activeHighlights.Add(highlight);
        }
    }

    // Hàm 2: Xóa toàn bộ highlight
    public void ClearHighlights()
    {
        foreach (GameObject highlight in activeHighlights)
        {
            Destroy(highlight);
        }
        activeHighlights.Clear(); // Xóa sạch bộ nhớ list
    }
}