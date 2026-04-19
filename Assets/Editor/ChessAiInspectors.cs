using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GameManager))]
public class GameManagerInspector : Editor
{
    private SerializedProperty matchMode;
    private SerializedProperty aiPlaysWhite;
    private SerializedProperty aiMoveDelay;
    private SerializedProperty aiVsAiTurnInterval;
    private SerializedProperty aiDifficulty;
    private SerializedProperty mediumMinimaxDepth;
    private SerializedProperty hardMinimaxDepth;
    private SerializedProperty mediumThinkTimeLimitMs;
    private SerializedProperty hardThinkTimeLimitMs;
    private SerializedProperty mediumNodeLimit;
    private SerializedProperty hardNodeLimit;
    private SerializedProperty aiEloRating;

    private SerializedProperty useOpeningBook;
    private SerializedProperty useStockfishMiddlegame;
    private SerializedProperty useOnlineTablebase;

    private SerializedProperty openingBookMaxPlies;
    private SerializedProperty openingBookResourcePath;

    private SerializedProperty onlineApiFailureCooldownMs;
    private SerializedProperty onlineApiRateLimitCooldownMs;

    private SerializedProperty onlineStockfishEndpoint;
    private SerializedProperty onlineStockfishBackupEndpoint;
    private SerializedProperty stockfishMinDepth;
    private SerializedProperty stockfishMaxDepth;
    private SerializedProperty stockfishMinMovetimeMs;
    private SerializedProperty stockfishMaxMovetimeMs;
    private SerializedProperty stockfishMinTimeoutMs;
    private SerializedProperty stockfishMaxTimeoutMs;
    private SerializedProperty stockfishDepth;
    private SerializedProperty stockfishMovetimeMs;
    private SerializedProperty stockfishTimeoutMs;

    private SerializedProperty useEloCalibration;
    private SerializedProperty eloCalibrationSlope;
    private SerializedProperty eloCalibrationOffset;

    private SerializedProperty tablebasePieceThreshold;
    private SerializedProperty tablebaseTimeoutMs;

    private void OnEnable()
    {
        matchMode = serializedObject.FindProperty("matchMode");
        aiPlaysWhite = serializedObject.FindProperty("aiPlaysWhite");
        aiMoveDelay = serializedObject.FindProperty("aiMoveDelay");
        aiVsAiTurnInterval = serializedObject.FindProperty("aiVsAiTurnInterval");
        aiDifficulty = serializedObject.FindProperty("aiDifficulty");
        mediumMinimaxDepth = serializedObject.FindProperty("mediumMinimaxDepth");
        hardMinimaxDepth = serializedObject.FindProperty("hardMinimaxDepth");
        mediumThinkTimeLimitMs = serializedObject.FindProperty("mediumThinkTimeLimitMs");
        hardThinkTimeLimitMs = serializedObject.FindProperty("hardThinkTimeLimitMs");
        mediumNodeLimit = serializedObject.FindProperty("mediumNodeLimit");
        hardNodeLimit = serializedObject.FindProperty("hardNodeLimit");
        aiEloRating = serializedObject.FindProperty("aiEloRating");

        useOpeningBook = serializedObject.FindProperty("useOpeningBook");
        useStockfishMiddlegame = serializedObject.FindProperty("useStockfishMiddlegame");
        useOnlineTablebase = serializedObject.FindProperty("useOnlineTablebase");

        openingBookMaxPlies = serializedObject.FindProperty("openingBookMaxPlies");
        openingBookResourcePath = serializedObject.FindProperty("openingBookResourcePath");

        onlineApiFailureCooldownMs = serializedObject.FindProperty("onlineApiFailureCooldownMs");
        onlineApiRateLimitCooldownMs = serializedObject.FindProperty("onlineApiRateLimitCooldownMs");

        onlineStockfishEndpoint = serializedObject.FindProperty("onlineStockfishEndpoint");
        onlineStockfishBackupEndpoint = serializedObject.FindProperty("onlineStockfishBackupEndpoint");
        stockfishMinDepth = serializedObject.FindProperty("stockfishMinDepth");
        stockfishMaxDepth = serializedObject.FindProperty("stockfishMaxDepth");
        stockfishMinMovetimeMs = serializedObject.FindProperty("stockfishMinMovetimeMs");
        stockfishMaxMovetimeMs = serializedObject.FindProperty("stockfishMaxMovetimeMs");
        stockfishMinTimeoutMs = serializedObject.FindProperty("stockfishMinTimeoutMs");
        stockfishMaxTimeoutMs = serializedObject.FindProperty("stockfishMaxTimeoutMs");
        stockfishDepth = serializedObject.FindProperty("stockfishDepth");
        stockfishMovetimeMs = serializedObject.FindProperty("stockfishMovetimeMs");
        stockfishTimeoutMs = serializedObject.FindProperty("stockfishTimeoutMs");

        useEloCalibration = serializedObject.FindProperty("useEloCalibration");
        eloCalibrationSlope = serializedObject.FindProperty("eloCalibrationSlope");
        eloCalibrationOffset = serializedObject.FindProperty("eloCalibrationOffset");

        tablebasePieceThreshold = serializedObject.FindProperty("tablebasePieceThreshold");
        tablebaseTimeoutMs = serializedObject.FindProperty("tablebaseTimeoutMs");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(matchMode);
        EditorGUILayout.PropertyField(aiPlaysWhite);
        EditorGUILayout.PropertyField(aiMoveDelay);
        EditorGUILayout.PropertyField(aiVsAiTurnInterval);
        EditorGUILayout.PropertyField(aiDifficulty);
        EditorGUILayout.PropertyField(aiEloRating);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Minimax Presets", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(mediumMinimaxDepth);
        EditorGUILayout.PropertyField(hardMinimaxDepth);
        EditorGUILayout.PropertyField(mediumThinkTimeLimitMs);
        EditorGUILayout.PropertyField(hardThinkTimeLimitMs);
        EditorGUILayout.PropertyField(mediumNodeLimit);
        EditorGUILayout.PropertyField(hardNodeLimit);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Hybrid Flags", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(useOpeningBook);
        EditorGUILayout.PropertyField(useStockfishMiddlegame);
        EditorGUILayout.PropertyField(useOnlineTablebase);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Opening Book", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(openingBookMaxPlies);
        EditorGUILayout.PropertyField(openingBookResourcePath);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Online API Configuration", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(onlineApiFailureCooldownMs);
        EditorGUILayout.PropertyField(onlineApiRateLimitCooldownMs);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Stockfish Online Middlegame", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(onlineStockfishEndpoint);
        EditorGUILayout.PropertyField(onlineStockfishBackupEndpoint);
        EditorGUILayout.PropertyField(stockfishMinDepth);
        EditorGUILayout.PropertyField(stockfishMaxDepth);
        EditorGUILayout.PropertyField(stockfishMinMovetimeMs);
        EditorGUILayout.PropertyField(stockfishMaxMovetimeMs);
        EditorGUILayout.PropertyField(stockfishMinTimeoutMs);
        EditorGUILayout.PropertyField(stockfishMaxTimeoutMs);
        EditorGUILayout.PropertyField(stockfishDepth);
        EditorGUILayout.PropertyField(stockfishMovetimeMs);
        EditorGUILayout.PropertyField(stockfishTimeoutMs);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Elo Calibration", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(useEloCalibration);
        EditorGUILayout.PropertyField(eloCalibrationSlope);
        EditorGUILayout.PropertyField(eloCalibrationOffset);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Endgame Tablebase", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(tablebasePieceThreshold);
        EditorGUILayout.PropertyField(tablebaseTimeoutMs);

        EditorGUILayout.Space(10);
        if (GUILayout.Button("Apply Elo Preset"))
        {
            GameManager gameManager = (GameManager)target;
            gameManager.SetAIEloRating(gameManager.GetAIEloRating());
            EditorUtility.SetDirty(gameManager);
        }

        serializedObject.ApplyModifiedProperties();
    }
}

[CustomEditor(typeof(AIGauntlet))]
public class AIGauntletInspector : Editor
{
    private SerializedProperty totalGames;
    private SerializedProperty maxPliesPerGame;
    private SerializedProperty baselineOldElo;
    private SerializedProperty autoRunOnStart;
    private SerializedProperty writeReportToFile;
    private SerializedProperty reportFilePrefix;
    private SerializedProperty progressLogInterval;
    private SerializedProperty stockfishParseFailureSampleLogLimit;

    private SerializedProperty calibrationMinElo;
    private SerializedProperty calibrationMaxElo;
    private SerializedProperty calibrationSampleCount;
    private SerializedProperty calibrationGamesPerSample;
    private SerializedProperty calibrationAutoApplyToGameManager;
    private SerializedProperty calibrationWriteReportToFile;

    private SerializedProperty calibrationStockfishMinDepth;
    private SerializedProperty calibrationStockfishMaxDepth;
    private SerializedProperty calibrationStockfishMinMovetimeMs;
    private SerializedProperty calibrationStockfishMaxMovetimeMs;
    private SerializedProperty calibrationStockfishMinTimeoutMs;
    private SerializedProperty calibrationStockfishMaxTimeoutMs;

    private SerializedProperty hybridUseOpeningBook;
    private SerializedProperty hybridBookMaxPlies;
    private SerializedProperty hybridBookResourcePath;
    private SerializedProperty hybridUseTablebase;
    private SerializedProperty hybridTablebasePieceThreshold;
    private SerializedProperty hybridTablebaseTimeoutMs;
    private SerializedProperty hybridTablebaseEndpoint;
    private SerializedProperty hybridUseStockfish;
    private SerializedProperty hybridStockfishEndpoint;
    private SerializedProperty hybridStockfishBackupEndpoint;
    private SerializedProperty hybridStockfishDepth;
    private SerializedProperty hybridStockfishMovetimeMs;
    private SerializedProperty hybridStockfishTimeoutMs;

    private SerializedProperty oldDepth;
    private SerializedProperty oldThinkTimeMs;
    private SerializedProperty oldNodeBudget;

    private void OnEnable()
    {
        totalGames = serializedObject.FindProperty("totalGames");
        maxPliesPerGame = serializedObject.FindProperty("maxPliesPerGame");
        baselineOldElo = serializedObject.FindProperty("baselineOldElo");
        autoRunOnStart = serializedObject.FindProperty("autoRunOnStart");
        writeReportToFile = serializedObject.FindProperty("writeReportToFile");
        reportFilePrefix = serializedObject.FindProperty("reportFilePrefix");
        progressLogInterval = serializedObject.FindProperty("progressLogInterval");
        stockfishParseFailureSampleLogLimit = serializedObject.FindProperty("stockfishParseFailureSampleLogLimit");

        calibrationMinElo = serializedObject.FindProperty("calibrationMinElo");
        calibrationMaxElo = serializedObject.FindProperty("calibrationMaxElo");
        calibrationSampleCount = serializedObject.FindProperty("calibrationSampleCount");
        calibrationGamesPerSample = serializedObject.FindProperty("calibrationGamesPerSample");
        calibrationAutoApplyToGameManager = serializedObject.FindProperty("calibrationAutoApplyToGameManager");
        calibrationWriteReportToFile = serializedObject.FindProperty("calibrationWriteReportToFile");

        calibrationStockfishMinDepth = serializedObject.FindProperty("calibrationStockfishMinDepth");
        calibrationStockfishMaxDepth = serializedObject.FindProperty("calibrationStockfishMaxDepth");
        calibrationStockfishMinMovetimeMs = serializedObject.FindProperty("calibrationStockfishMinMovetimeMs");
        calibrationStockfishMaxMovetimeMs = serializedObject.FindProperty("calibrationStockfishMaxMovetimeMs");
        calibrationStockfishMinTimeoutMs = serializedObject.FindProperty("calibrationStockfishMinTimeoutMs");
        calibrationStockfishMaxTimeoutMs = serializedObject.FindProperty("calibrationStockfishMaxTimeoutMs");

        hybridUseOpeningBook = serializedObject.FindProperty("hybridUseOpeningBook");
        hybridBookMaxPlies = serializedObject.FindProperty("hybridBookMaxPlies");
        hybridBookResourcePath = serializedObject.FindProperty("hybridBookResourcePath");
        hybridUseTablebase = serializedObject.FindProperty("hybridUseTablebase");
        hybridTablebasePieceThreshold = serializedObject.FindProperty("hybridTablebasePieceThreshold");
        hybridTablebaseTimeoutMs = serializedObject.FindProperty("hybridTablebaseTimeoutMs");
        hybridTablebaseEndpoint = serializedObject.FindProperty("hybridTablebaseEndpoint");
        hybridUseStockfish = serializedObject.FindProperty("hybridUseStockfish");
        hybridStockfishEndpoint = serializedObject.FindProperty("hybridStockfishEndpoint");
        hybridStockfishBackupEndpoint = serializedObject.FindProperty("hybridStockfishBackupEndpoint");
        hybridStockfishDepth = serializedObject.FindProperty("hybridStockfishDepth");
        hybridStockfishMovetimeMs = serializedObject.FindProperty("hybridStockfishMovetimeMs");
        hybridStockfishTimeoutMs = serializedObject.FindProperty("hybridStockfishTimeoutMs");

        oldDepth = serializedObject.FindProperty("oldDepth");
        oldThinkTimeMs = serializedObject.FindProperty("oldThinkTimeMs");
        oldNodeBudget = serializedObject.FindProperty("oldNodeBudget");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField("Gauntlet", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(totalGames);
        EditorGUILayout.PropertyField(maxPliesPerGame);
        EditorGUILayout.PropertyField(baselineOldElo);
        EditorGUILayout.PropertyField(autoRunOnStart);
        EditorGUILayout.PropertyField(writeReportToFile);
        EditorGUILayout.PropertyField(reportFilePrefix);
        EditorGUILayout.PropertyField(progressLogInterval);
        EditorGUILayout.PropertyField(stockfishParseFailureSampleLogLimit);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Elo Calibration Sweep", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(calibrationMinElo);
        EditorGUILayout.PropertyField(calibrationMaxElo);
        EditorGUILayout.PropertyField(calibrationSampleCount);
        EditorGUILayout.PropertyField(calibrationGamesPerSample);
        EditorGUILayout.PropertyField(calibrationAutoApplyToGameManager);
        EditorGUILayout.PropertyField(calibrationWriteReportToFile);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Calibration Stockfish Mapping", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(calibrationStockfishMinDepth);
        EditorGUILayout.PropertyField(calibrationStockfishMaxDepth);
        EditorGUILayout.PropertyField(calibrationStockfishMinMovetimeMs);
        EditorGUILayout.PropertyField(calibrationStockfishMaxMovetimeMs);
        EditorGUILayout.PropertyField(calibrationStockfishMinTimeoutMs);
        EditorGUILayout.PropertyField(calibrationStockfishMaxTimeoutMs);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Hybrid AI Profile", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(hybridUseOpeningBook);
        EditorGUILayout.PropertyField(hybridBookMaxPlies);
        EditorGUILayout.PropertyField(hybridBookResourcePath);
        EditorGUILayout.PropertyField(hybridUseTablebase);
        EditorGUILayout.PropertyField(hybridTablebasePieceThreshold);
        EditorGUILayout.PropertyField(hybridTablebaseTimeoutMs);
        EditorGUILayout.PropertyField(hybridTablebaseEndpoint);
        EditorGUILayout.PropertyField(hybridUseStockfish);
        EditorGUILayout.PropertyField(hybridStockfishEndpoint);
        EditorGUILayout.PropertyField(hybridStockfishBackupEndpoint);
        EditorGUILayout.PropertyField(hybridStockfishDepth);
        EditorGUILayout.PropertyField(hybridStockfishMovetimeMs);
        EditorGUILayout.PropertyField(hybridStockfishTimeoutMs);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Legacy AI Profile", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(oldDepth);
        EditorGUILayout.PropertyField(oldThinkTimeMs);
        EditorGUILayout.PropertyField(oldNodeBudget);

        EditorGUILayout.Space(10);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Run AI Gauntlet"))
            {
                AIGauntlet gauntlet = (AIGauntlet)target;
                gauntlet.StartGauntlet();
            }

            if (GUILayout.Button("Run Elo Calibration"))
            {
                AIGauntlet gauntlet = (AIGauntlet)target;
                gauntlet.StartEloCalibrationSweep();
            }
        }

        serializedObject.ApplyModifiedProperties();
    }
}
