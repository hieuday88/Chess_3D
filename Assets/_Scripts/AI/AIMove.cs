using UnityEngine;

[System.Serializable]
public struct AIMove
{
    public Vector2Int from;
    public Vector2Int to;

    public AIMove(Vector2Int from, Vector2Int to)
    {
        this.from = from;
        this.to = to;
    }
}
