using System.Collections.Generic;
using UnityEngine;
public static class AdvancedEvaluator
{
    public static int Evaluate(BoardState state)
    {
        PieceSquareTable.GamePhase phase = PieceSquareTable.DetermineGamePhase(state);
        PieceSquareTable.EvaluationWeights weights = PieceSquareTable.GetWeights(phase);

        int material = EvaluateMaterial(state);
        int kingSafety = EvaluateKingSafety(state, phase);
        int pawnStructure = EvaluatePawnStructure(state, phase);
        int mobility = EvaluateMobility(state);
        int positionValue = EvaluatePosition(state, phase);

        int score =
            (material * weights.materialWeight) / 100 +
            (kingSafety * weights.kingSafetyWeight) / 100 +
            (pawnStructure * weights.pawnStructureWeight) / 100 +
            (mobility * weights.mobilityWeight) / 100 +
            (positionValue * weights.pstWeight) / 100;

        return score;
    }

    #region 1. Material Value

    private static int EvaluateMaterial(BoardState state)
    {
        int score = 0;

        for (int x = 0; x < state.boardWidth; x++)
        {
            for (int y = 0; y < state.boardHeight; y++)
            {
                var piece = state.GetPieceAt(new Vector2Int(x, y));
                if (!piece.HasValue) continue;

                int value = PieceSquareTable.GetPieceBaseValue(piece.Value.type);
                score += piece.Value.isWhite ? value : -value;
            }
        }

        return score;
    }

    #endregion

    #region 2. King Safety

    private static int EvaluateKingSafety(BoardState state, PieceSquareTable.GamePhase phase)
    {
        int score = 0;

        var whiteKingPos = state.FindKing(true);
        var blackKingPos = state.FindKing(false);

        if (whiteKingPos.HasValue)
            score += EvaluateKingSafetyForColor(state, whiteKingPos.Value, true, phase);
        if (blackKingPos.HasValue)
            score -= EvaluateKingSafetyForColor(state, blackKingPos.Value, false, phase);

        return score;
    }

    private static int EvaluateKingSafetyForColor(BoardState state, Vector2Int kingPos, bool isWhite,
        PieceSquareTable.GamePhase phase)
    {
        int score = 0;

        score += CountPawnShelter(state, kingPos, isWhite) * 10;

        if (IsKingInCenter(kingPos))
        {
            score -= phase == PieceSquareTable.GamePhase.Endgame ? -50 : 50;
        }

        int attackers = CountAttackersNearKing(state, kingPos, !isWhite);
        score -= attackers * 30;

        score -= CountOpenFilesNearKing(state, kingPos, isWhite) * 20;

        return score;
    }

    private static int CountPawnShelter(BoardState state, Vector2Int kingPos, bool isWhite)
    {
        int shelter = 0;
        int kingRank = isWhite ? 7 : 0;
        int direction = isWhite ? -1 : 1;

        for (int x = kingPos.x - 1; x <= kingPos.x + 1; x++)
        {
            if (x < 0 || x >= 8) continue;

            Vector2Int checkPos = new Vector2Int(x, kingPos.y + direction);
            if (checkPos.y >= 0 && checkPos.y < 8)
            {
                var piece = state.GetPieceAt(checkPos);
                if (piece.HasValue && piece.Value.type == ChessPiece.PieceType.Pawn &&
                    piece.Value.isWhite == isWhite)
                {
                    shelter++;
                }
            }
        }

        return shelter;
    }

    private static bool IsKingInCenter(Vector2Int kingPos)
    {
        return kingPos.x >= 3 && kingPos.x <= 4 && kingPos.y >= 3 && kingPos.y <= 4;
    }

    private static int CountAttackersNearKing(BoardState state, Vector2Int kingPos, bool attackerIsWhite)
    {
        int count = 0;

        for (int x = kingPos.x - 2; x <= kingPos.x + 2; x++)
        {
            for (int y = kingPos.y - 2; y <= kingPos.y + 2; y++)
            {
                if (x < 0 || x >= 8 || y < 0 || y >= 8) continue;
                if (x == kingPos.x && y == kingPos.y) continue;

                var piece = state.GetPieceAt(new Vector2Int(x, y));
                if (piece.HasValue && piece.Value.isWhite == attackerIsWhite &&
                    piece.Value.type != ChessPiece.PieceType.Pawn)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static int CountOpenFilesNearKing(BoardState state, Vector2Int kingPos, bool isWhite)
    {
        int openFiles = 0;

        for (int x = kingPos.x - 1; x <= kingPos.x + 1; x++)
        {
            if (x < 0 || x >= 8) continue;

            bool hasPawn = false;
            for (int y = 0; y < 8; y++)
            {
                var piece = state.GetPieceAt(new Vector2Int(x, y));
                if (piece.HasValue && piece.Value.type == ChessPiece.PieceType.Pawn)
                {
                    hasPawn = true;
                    break;
                }
            }

            if (!hasPawn) openFiles++;
        }

        return openFiles;
    }

    #endregion

    #region 3. Pawn Structure

    private static int EvaluatePawnStructure(BoardState state, PieceSquareTable.GamePhase phase)
    {
        int score = 0;

        score -= CountDoubledPawns(state, true) * 20;
        score += CountDoubledPawns(state, false) * 20;

        score -= CountIsolatedPawns(state, true) * 30;
        score += CountIsolatedPawns(state, false) * 30;

        score += CountPassedPawns(state, true) * (phase == PieceSquareTable.GamePhase.Endgame ? 200 : 50);
        score -= CountPassedPawns(state, false) * (phase == PieceSquareTable.GamePhase.Endgame ? 200 : 50);

        return score;
    }

    private static int CountDoubledPawns(BoardState state, bool isWhite)
    {
        int count = 0;

        for (int x = 0; x < 8; x++)
        {
            int pawnsOnFile = 0;
            for (int y = 0; y < 8; y++)
            {
                var piece = state.GetPieceAt(new Vector2Int(x, y));
                if (piece.HasValue && piece.Value.type == ChessPiece.PieceType.Pawn &&
                    piece.Value.isWhite == isWhite)
                {
                    pawnsOnFile++;
                }
            }

            if (pawnsOnFile > 1)
                count += pawnsOnFile - 1;
        }

        return count;
    }

    private static int CountIsolatedPawns(BoardState state, bool isWhite)
    {
        int count = 0;

        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                var piece = state.GetPieceAt(new Vector2Int(x, y));
                if (!piece.HasValue || piece.Value.type != ChessPiece.PieceType.Pawn ||
                    piece.Value.isWhite != isWhite)
                    continue;

                bool isolated = true;
                if (x > 0)
                {
                    for (int cy = 0; cy < 8; cy++)
                    {
                        var neighborPiece = state.GetPieceAt(new Vector2Int(x - 1, cy));
                        if (neighborPiece.HasValue && neighborPiece.Value.type == ChessPiece.PieceType.Pawn &&
                            neighborPiece.Value.isWhite == isWhite)
                        {
                            isolated = false;
                            break;
                        }
                    }
                }

                if (isolated && x < 7)
                {
                    for (int cy = 0; cy < 8; cy++)
                    {
                        var neighborPiece = state.GetPieceAt(new Vector2Int(x + 1, cy));
                        if (neighborPiece.HasValue && neighborPiece.Value.type == ChessPiece.PieceType.Pawn &&
                            neighborPiece.Value.isWhite == isWhite)
                        {
                            isolated = false;
                            break;
                        }
                    }
                }

                if (isolated) count++;
            }
        }

        return count;
    }

    private static int CountPassedPawns(BoardState state, bool isWhite)
    {
        int count = 0;
        int enemyPawnDirection = isWhite ? -1 : 1;

        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                var piece = state.GetPieceAt(new Vector2Int(x, y));
                if (!piece.HasValue || piece.Value.type != ChessPiece.PieceType.Pawn ||
                    piece.Value.isWhite != isWhite)
                    continue;

                bool isPassed = true;
                for (int checkX = x - 1; checkX <= x + 1; checkX++)
                {
                    if (checkX < 0 || checkX >= 8) continue;

                    int startY = y + enemyPawnDirection;
                    int endY = isWhite ? 0 : 7;

                    if (isWhite)
                    {
                        for (int checkY = startY; checkY >= endY; checkY--)
                        {
                            var enemyPiece = state.GetPieceAt(new Vector2Int(checkX, checkY));
                            if (enemyPiece.HasValue && enemyPiece.Value.type == ChessPiece.PieceType.Pawn &&
                                !enemyPiece.Value.isWhite)
                            {
                                isPassed = false;
                                break;
                            }
                        }
                    }
                    else
                    {
                        for (int checkY = startY; checkY <= endY; checkY++)
                        {
                            var enemyPiece = state.GetPieceAt(new Vector2Int(checkX, checkY));
                            if (enemyPiece.HasValue && enemyPiece.Value.type == ChessPiece.PieceType.Pawn &&
                                enemyPiece.Value.isWhite)
                            {
                                isPassed = false;
                                break;
                            }
                        }
                    }

                    if (!isPassed) break;
                }

                if (isPassed) count++;
            }
        }

        return count;
    }

    #endregion

    #region 4. Piece Mobility

    private static int EvaluateMobility(BoardState state)
    {
        int score = 0;

        for (int x = 0; x < state.boardWidth; x++)
        {
            for (int y = 0; y < state.boardHeight; y++)
            {
                var piece = state.GetPieceAt(new Vector2Int(x, y));
                if (!piece.HasValue || !piece.Value.isWhite) continue;

                int pieceScore = GetMobilityBonus(piece.Value.type);
                List<Vector2Int> pseudo = RulesEngine.GetPseudoLegalMoves(state, new Vector2Int(x, y), piece.Value.type);

                int legalMoveCount = 0;
                foreach (Vector2Int to in pseudo)
                {
                    if (RulesEngine.IsMoveLegal(state, new Vector2Int(x, y), to, true))
                        legalMoveCount++;
                }

                score += legalMoveCount * pieceScore;
            }
        }

        for (int x = 0; x < state.boardWidth; x++)
        {
            for (int y = 0; y < state.boardHeight; y++)
            {
                var piece = state.GetPieceAt(new Vector2Int(x, y));
                if (!piece.HasValue || piece.Value.isWhite) continue;

                int pieceScore = GetMobilityBonus(piece.Value.type);
                List<Vector2Int> pseudo = RulesEngine.GetPseudoLegalMoves(state, new Vector2Int(x, y), piece.Value.type);

                int legalMoveCount = 0;
                foreach (Vector2Int to in pseudo)
                {
                    if (RulesEngine.IsMoveLegal(state, new Vector2Int(x, y), to, false))
                        legalMoveCount++;
                }

                score -= legalMoveCount * pieceScore;
            }
        }

        return score;
    }

    private static int GetMobilityBonus(ChessPiece.PieceType type)
    {
        return type switch
        {
            ChessPiece.PieceType.Pawn => 1,
            ChessPiece.PieceType.Knight => 3,
            ChessPiece.PieceType.Bishop => 5,
            ChessPiece.PieceType.Rook => 7,
            ChessPiece.PieceType.Queen => 10,
            ChessPiece.PieceType.King => 2,
            _ => 0
        };
    }

    #endregion

    #region 5. Position (Piece Square Tables)

    private static int EvaluatePosition(BoardState state, PieceSquareTable.GamePhase phase)
    {
        int score = 0;

        for (int x = 0; x < state.boardWidth; x++)
        {
            for (int y = 0; y < state.boardHeight; y++)
            {
                var piece = state.GetPieceAt(new Vector2Int(x, y));
                if (!piece.HasValue) continue;

                int value = PieceSquareTable.GetPieceSquareValue(piece.Value.type, new Vector2Int(x, y),
                    piece.Value.isWhite, phase);
                score += value;
            }
        }

        return score;
    }

    #endregion
}
