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

    [Header("BÃ¹ trá»« vá»‹ trÃ­ (Offsets)")]
    public float yOffset = 0.22f;
    private GameObject highlightPrefab = null;
    private List<GameObject> activeHighlights = new List<GameObject>();
    void Start()
    {
        highlightPrefab = Resources.Load<GameObject>("_Prefabs/Tile_Highlight");
    }


    private Vector3 GetTileCenter(int logicX, int logicY)
    {


        float offsetX = (width / 2f) * chessSize;
        float offsetZ = (height / 2f) * chessSize;



        float localX = (logicX * chessSize) + (chessSize / 2f) - offsetX;
        float localZ = (logicY * chessSize) + (chessSize / 2f) - offsetZ;



        float worldX = transform.position.x + localX;
        float worldY = transform.position.y + yOffset;
        float worldZ = transform.position.z + localZ;

        return new Vector3(worldX, worldY, worldZ);
    }

    public Vector2Int GetTileIndexFromHit(Vector3 hitPoint)
    {

        float startX = transform.position.x - ((width / 2f) * chessSize);
        float startZ = transform.position.z - ((height / 2f) * chessSize);


        float distanceFromStartX = hitPoint.x - startX;
        float distanceFromStartZ = hitPoint.z - startZ;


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
            Debug.LogError($"[Board] Could not find prefab '{colorPrefix}_{type}' in Resources/_Prefabs.");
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

        ClearHighlights();
        ChessPiece[] existingPieces = FindObjectsByType<ChessPiece>(FindObjectsSortMode.None);
        foreach (ChessPiece piece in existingPieces)
        {
            Destroy(piece.gameObject);
        }


        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                chess[x, y] = null;
            }
        }


        for (int x = 0; x < width; x++)
        {
            PlacePiece(ChessPiece.PieceType.Pawn, false, new Vector2Int(x, 1));
            PlacePiece(ChessPiece.PieceType.Pawn, true, new Vector2Int(x, 6));
        }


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


    public void ExecuteMove(ChessPiece piece, Vector2Int targetPos)
    {




        GameObject targetPieceObj = chess[targetPos.x, targetPos.y];
        if (targetPieceObj != null && targetPieceObj != piece.gameObject)
        {
            ChessPiece targetPiece = targetPieceObj.GetComponent<ChessPiece>();


            if (targetPiece != null && targetPiece.isWhite == piece.isWhite)
            {
                Debug.LogWarning("[Board] Illegal move: cannot capture a piece of the same color.");
                return;
            }

            if (targetPiece != null)
            {
                Debug.Log($"[Board] Capture: {(piece.isWhite ? "White" : "Black")} {piece.pieceType} captured {(targetPiece.isWhite ? "White" : "Black")} {targetPiece.pieceType} at [{targetPos.x}, {targetPos.y}].");
            }

            Destroy(targetPieceObj);
        }

        Vector2Int fromPos = piece.pos;
        bool isCastling = piece.pieceType == ChessPiece.PieceType.King && Mathf.Abs(targetPos.x - fromPos.x) == 2;


        chess[fromPos.x, fromPos.y] = null;


        piece.pos = targetPos;
        chess[targetPos.x, targetPos.y] = piece.gameObject;


        AnimateMovePiece(piece, targetPos);

        if (isCastling)
        {
            MoveCastlingRookVisual(piece.isWhite, fromPos, targetPos);
        }

        Debug.Log($"[Board] Moved {piece.pieceType} to [{targetPos.x}, {targetPos.y}].");
    }

    private void MoveCastlingRookVisual(bool isWhite, Vector2Int kingFrom, Vector2Int kingTo)
    {
        bool kingSide = kingTo.x > kingFrom.x;
        int rookFromX = kingSide ? width - 1 : 0;
        int rookToX = kingSide ? kingTo.x - 1 : kingTo.x + 1;

        Vector2Int rookFrom = new Vector2Int(rookFromX, kingFrom.y);
        Vector2Int rookTo = new Vector2Int(rookToX, kingFrom.y);

        ChessPiece rook = GetPieceAt(rookFrom);
        if (rook == null || rook.pieceType != ChessPiece.PieceType.Rook || rook.isWhite != isWhite)
        {
            return;
        }

        MovePieceWithoutCapture(rook, rookTo);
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


        AnimateMovePiece(piece, targetPos);
    }

    private void AnimateMovePiece(ChessPiece piece, Vector2Int targetPos)
    {
        Vector3 targetWorldPos = GetTileCenter(targetPos.x, targetPos.y);


        piece.transform.DOKill();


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

        ClearHighlights();

        foreach (Vector2Int move in moves)
        {

            Vector3 spawnPos = GetTileCenter(move.x, move.y);

            GameObject highlight = Instantiate(highlightPrefab, spawnPos, Quaternion.identity);
            activeHighlights.Add(highlight);
        }
    }


    public void ClearHighlights()
    {
        foreach (GameObject highlight in activeHighlights)
        {
            Destroy(highlight);
        }
        activeHighlights.Clear();
    }
}
