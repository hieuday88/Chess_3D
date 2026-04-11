using System.Collections.Generic;
using UnityEngine;
public class GameManager : MonoBehaviour
{
    private ChessPiece selectedPiece = null;

    // Thêm list này để lưu trữ các ô được phép đi
    private List<Vector2Int> validMoves = new List<Vector2Int>();

    void Start() { Board.Instance.Init(); }


    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, 100f))
            {
                ChessPiece clickedPiece = hit.collider.GetComponent<ChessPiece>();

                // --- TRƯỜNG HỢP 1: CHỌN QUÂN CỜ ---
                if (clickedPiece != null)
                {
                    selectedPiece = clickedPiece;
                    validMoves = selectedPiece.GetAvailableMoves(Board.Instance.chess, Board.Instance.width, Board.Instance.height);

                    Debug.Log($"[Chọn quân] Bạn đã chọn quân {selectedPiece.pieceType} tại ô [{selectedPiece.pos.x}, {selectedPiece.pos.y}]");
                    Debug.Log($"[Nước đi hợp lệ] Quân {selectedPiece.pieceType} có {validMoves.Count} nước đi hợp lệ.");
                    // GỌI HÀM VẼ HIGHLIGHT Ở ĐÂY
                    Board.Instance.ShowHighlights(validMoves);
                }

                // --- TRƯỜNG HỢP 2: CLICK VÀO BÀN CỜ ĐỂ DI CHUYỂN ---
                else if (hit.collider.gameObject == Board.Instance.gameObject && selectedPiece != null)
                {
                    Vector2Int targetTile = Board.Instance.GetTileIndexFromHit(hit.point);

                    // Nếu click đúng ô hợp lệ -> Đi
                    if (validMoves.Contains(targetTile))
                    {
                        Board.Instance.ExecuteMove(selectedPiece, targetTile);

                        // DI CHUYỂN XONG THÌ DỌN DẸP
                        selectedPiece = null;
                        validMoves.Clear();
                        Board.Instance.ClearHighlights(); // Xóa highlight
                    }
                    else
                    {
                        // Nếu click sai ô (hoặc đổi ý không đi nữa) -> Hủy chọn
                        selectedPiece = null;
                        validMoves.Clear();
                        Board.Instance.ClearHighlights(); // Cũng xóa highlight luôn
                    }
                }
            }
        }
    }
}