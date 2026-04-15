using UnityEngine;

/// <summary>
/// Piece Square Tables (PST) & Game Phase Detection
/// Provides position-based bonuses for each piece type and game phase info
/// Used by advanced evaluation function for better piece placement assessment
/// </summary>
public static class PieceSquareTable
{
    /// <summary>Game phases for weight adjustment</summary>
    public enum GamePhase { Opening, Midgame, Endgame }

    #region Piece Square Tables (8x8, indexed by [x,y])

    /// <summary>Pawn PST - prefer advanced pawns, center control</summary>
    private static readonly int[,] PawnTable = new int[8, 8]
    {
        //  0   1   2   3   4   5   6   7
        {   0,  0,  0,  0,  0,  0,  0,  0}, // Rank 1 (white side bottom)
        {  50, 50, 50, 50, 50, 50, 50, 50}, // Rank 2
        {  10, 10, 20, 30, 30, 20, 10, 10}, // Rank 3
        {   5,  5, 10, 25, 25, 10,  5,  5}, // Rank 4
        {   0,  0,  0, 20, 20,  0,  0,  0}, // Rank 5
        {   5, -5,-10,  0,  0,-10, -5,  5}, // Rank 6
        {   5, 10, 10,-20,-20, 10, 10,  5}, // Rank 7
        {   0,  0,  0,  0,  0,  0,  0,  0}  // Rank 8
    };

    /// <summary>Knight PST - prefer center, avoid edges</summary>
    private static readonly int[,] KnightTable = new int[8, 8]
    {
        { -50,-40,-30,-30,-30,-30,-40,-50},
        { -40,-20,  0,  0,  0,  0,-20,-40},
        { -30,  0, 10, 15, 15, 10,  0,-30},
        { -30,  5, 15, 20, 20, 15,  5,-30},
        { -30,  0, 15, 20, 20, 15,  0,-30},
        { -30,  5, 10, 15, 15, 10,  5,-30},
        { -40,-20,  0,  5,  5,  0,-20,-40},
        { -50,-40,-30,-30,-30,-30,-40,-50}
    };

    /// <summary>Bishop PST - long diagonals, avoid blockade</summary>
    private static readonly int[,] BishopTable = new int[8, 8]
    {
        { -20,-10,-10,-10,-10,-10,-10,-20},
        { -10,  0,  0,  0,  0,  0,  0,-10},
        { -10,  0,  5, 10, 10,  5,  0,-10},
        { -10,  5,  5, 10, 10,  5,  5,-10},
        { -10,  0, 10, 10, 10, 10,  0,-10},
        { -10, 10, 10, 10, 10, 10, 10,-10},
        { -10,  5,  0,  0,  0,  0,  5,-10},
        { -20,-10,-10,-10,-10,-10,-10,-20}
    };

    /// <summary>Rook PST - central files, 7th rank good in endgame</summary>
    private static readonly int[,] RookTable = new int[8, 8]
    {
        {  0,  0,  0,  0,  0,  0,  0,  0},
        {  5, 10, 10, 10, 10, 10, 10,  5},
        { -5,  0,  0,  0,  0,  0,  0, -5},
        { -5,  0,  0,  0,  0,  0,  0, -5},
        { -5,  0,  0,  0,  0,  0,  0, -5},
        { -5,  0,  0,  0,  0,  0,  0, -5},
        { -5,  0,  0,  0,  0,  0,  0, -5},
        {  0,  0,  0,  5,  5,  0,  0,  0}
    };

    /// <summary>Queen PST - flexible, avoid edges</summary>
    private static readonly int[,] QueenTable = new int[8, 8]
    {
        { -20,-10,-10, -5, -5,-10,-10,-20},
        { -10,  0,  0,  0,  0,  0,  0,-10},
        { -10,  0,  5,  5,  5,  5,  0,-10},
        {  -5,  0,  5,  5,  5,  5,  0, -5},
        {   0,  0,  5,  5,  5,  5,  0, -5},
        { -10,  5,  5,  5,  5,  5,  0,-10},
        { -10,  0,  5,  0,  0,  0,  0,-10},
        { -20,-10,-10, -5, -5,-10,-10,-20}
    };

    /// <summary>King PST - Opening: hide in corner, Endgame: activity in center</summary>
    private static readonly int[,] KingTableOpening = new int[8, 8]
    {
        { -30,-40,-40,-50,-50,-40,-40,-30},
        { -30,-40,-40,-50,-50,-40,-40,-30},
        { -30,-40,-40,-50,-50,-40,-40,-30},
        { -30,-40,-40,-50,-50,-40,-40,-30},
        { -20,-30,-30,-40,-40,-30,-30,-20},
        { -10,-20,-20,-20,-20,-20,-20,-10},
        {  20, 30, 10,  0,  0, 10, 30, 20},
        {  20, 30, 30,  0,  0, 30, 30, 20}
    };

    private static readonly int[,] KingTableEndgame = new int[8, 8]
    {
        { -50,-40,-30,-20,-20,-30,-40,-50},
        { -30,-20,-10,  0,  0,-10,-20,-30},
        { -30,-10, 20, 30, 30, 20,-10,-30},
        { -30,-10, 30, 40, 40, 30,-10,-30},
        { -30,-10, 30, 40, 40, 30,-10,-30},
        { -30,-10, 20, 30, 30, 20,-10,-30},
        { -30,-20,-10,  0,  0,-10,-20,-30},
        { -50,-40,-30,-20,-20,-30,-40,-50}
    };

    #endregion

    #region Evaluation Weights (Different for each game phase)

    /// <summary>Opening phase weights (fullmove <= 10, king safety critical)</summary>
    public struct EvaluationWeights
    {
        public int materialWeight;
        public int kingSafetyWeight;
        public int pawnStructureWeight;
        public int mobilityWeight;
        public int pstWeight;
    }

    private static readonly EvaluationWeights OpeningWeights = new EvaluationWeights
    {
        materialWeight = 100,
        kingSafetyWeight = 200,        // King safety is CRITICAL
        pawnStructureWeight = 50,
        mobilityWeight = 30,
        pstWeight = 50
    };

    private static readonly EvaluationWeights MidgameWeights = new EvaluationWeights
    {
        materialWeight = 100,
        kingSafetyWeight = 100,        // Balanced
        pawnStructureWeight = 75,
        mobilityWeight = 50,
        pstWeight = 75
    };

    private static readonly EvaluationWeights EndgameWeights = new EvaluationWeights
    {
        materialWeight = 100,
        kingSafetyWeight = 50,         // Less critical
        pawnStructureWeight = 200,     // Pawn promotion is KEY
        mobilityWeight = 100,
        pstWeight = 50
    };

    #endregion

    #region Game Phase Detection

    /// <summary>Detect current game phase based on move number and piece count</summary>
    public static GamePhase DetermineGamePhase(BoardState state)
    {
        // Count pieces (not including pawns and kings)
        int pieceCount = 0;
        for (int x = 0; x < state.boardWidth; x++)
        {
            for (int y = 0; y < state.boardHeight; y++)
            {
                var piece = state.GetPieceAt(new Vector2Int(x, y));
                if (piece.HasValue && piece.Value.type != ChessPiece.PieceType.Pawn &&
                    piece.Value.type != ChessPiece.PieceType.King)
                {
                    pieceCount++;
                }
            }
        }

        // Endgame: few pieces or late game
        if (state.fullmoveNumber > 40 || pieceCount <= 6)
            return GamePhase.Endgame;

        // Opening: early game
        if (state.fullmoveNumber <= 10)
            return GamePhase.Opening;

        return GamePhase.Midgame;
    }

    /// <summary>Get evaluation weights for current game phase</summary>
    public static EvaluationWeights GetWeights(GamePhase phase)
    {
        return phase switch
        {
            GamePhase.Opening => OpeningWeights,
            GamePhase.Midgame => MidgameWeights,
            GamePhase.Endgame => EndgameWeights,
            _ => MidgameWeights
        };
    }

    #endregion

    #region PST Lookup

    /// <summary>Get PST value for a piece at given position</summary>
    public static int GetPieceSquareValue(ChessPiece.PieceType type, Vector2Int pos, bool isWhite, GamePhase phase)
    {
        // Convert to board coordinates (flip for black)
        int x = pos.x;
        int y = isWhite ? pos.y : 7 - pos.y;

        int value = type switch
        {
            ChessPiece.PieceType.Pawn => PawnTable[x, y],
            ChessPiece.PieceType.Knight => KnightTable[x, y],
            ChessPiece.PieceType.Bishop => BishopTable[x, y],
            ChessPiece.PieceType.Rook => RookTable[x, y],
            ChessPiece.PieceType.Queen => QueenTable[x, y],
            ChessPiece.PieceType.King => phase == GamePhase.Endgame ?
                KingTableEndgame[x, y] : KingTableOpening[x, y],
            _ => 0
        };

        return isWhite ? value : -value;
    }

    #endregion

    #region Piece Values (for material calculation)

    /// <summary>Base material value of each piece type</summary>
    public static int GetPieceBaseValue(ChessPiece.PieceType type)
    {
        return type switch
        {
            ChessPiece.PieceType.Pawn => 100,
            ChessPiece.PieceType.Knight => 320,
            ChessPiece.PieceType.Bishop => 330,
            ChessPiece.PieceType.Rook => 500,
            ChessPiece.PieceType.Queen => 900,
            ChessPiece.PieceType.King => 20000,
            _ => 0
        };
    }

    #endregion
}
