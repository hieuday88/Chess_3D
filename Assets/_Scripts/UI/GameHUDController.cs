using UnityEngine;
public class GameHUDController : MonoBehaviour
{
    private const float ExpandedHeight = 680f;
    private const float CollapsedHeight = 76f;

    private Rect panelRect = new Rect(12, 12, 440, ExpandedHeight);
    private bool isCollapsed;
    private Vector2 contentScroll;

    private GUIStyle titleStyle;
    private GUIStyle sectionStyle;
    private GUIStyle sectionBoxStyle;
    private GUIStyle labelStyle;
    private GUIStyle valueStyle;
    private GUIStyle buttonStyle;
    private GUIStyle miniButtonStyle;
    private GUIStyle statusStyle;

    private readonly GUILayoutOption fullWidth = GUILayout.ExpandWidth(true);
    private readonly GUILayoutOption buttonHeight = GUILayout.Height(30f);

    private void OnGUI()
    {
        if (FindFirstObjectByType<GameHUDCanvasController>() != null)
        {
            return;
        }

        EnsureStyles();

        GameManager gm = FindFirstObjectByType<GameManager>();
        GameState gs = GameState.Instance;

        panelRect.width = Mathf.Min(panelRect.width, Mathf.Max(320f, Screen.width - 16f));
        float expandedHeight = Mathf.Min(ExpandedHeight, Mathf.Max(CollapsedHeight, Screen.height - 20f));
        panelRect.height = isCollapsed ? CollapsedHeight : expandedHeight;
        panelRect.x = Mathf.Clamp(panelRect.x, 0f, Mathf.Max(0f, Screen.width - panelRect.width));
        panelRect.y = Mathf.Clamp(panelRect.y, 0f, Mathf.Max(0f, Screen.height - panelRect.height));
        panelRect = GUI.Window(101, panelRect, _ => DrawWindow(gm, gs), "Game HUD", titleStyle);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
        {
            return;
        }

        titleStyle = new GUIStyle(GUI.skin.window)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            padding = new RectOffset(12, 12, 24, 12)
        };

        sectionStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold
        };

        sectionBoxStyle = new GUIStyle(GUI.skin.box)
        {
            padding = new RectOffset(10, 10, 8, 10),
            margin = new RectOffset(0, 0, 0, 8)
        };

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Normal
        };

        valueStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            fixedHeight = 30f
        };

        miniButtonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            fixedWidth = 28f,
            fixedHeight = 24f,
            alignment = TextAnchor.MiddleCenter,
            margin = new RectOffset(2, 0, 2, 2)
        };

        statusStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };
    }

    private void DrawWindow(GameManager gm, GameState gs)
    {
        DrawTopBar();

        GUILayout.BeginVertical();

        if (gs == null)
        {
            GUILayout.Label("GameState: not ready", labelStyle);
            GUILayout.EndVertical();
            GUI.DragWindow();
            return;
        }

        Color oldBackground = GUI.backgroundColor;
        GUI.backgroundColor = new Color(1f, 0.4f, 0.4f, 1f);
        GUILayout.BeginVertical(sectionBoxStyle);
        if (GUILayout.Button("🔄 RESET GAME", buttonStyle, GUILayout.Height(32f)))
        {
            if (gm != null)
            {
                gm.ResetMatch();
            }
        }
        GUILayout.EndVertical();
        GUI.backgroundColor = oldBackground;
        GUILayout.Space(4);

        if (isCollapsed)
        {
            DrawCompactSummary(gs);
            GUILayout.EndVertical();
            GUI.DragWindow(new Rect(0f, 0f, panelRect.width - 36f, 24f));
            return;
        }

        float scrollHeight = Mathf.Max(140f, panelRect.height - 130f);
        contentScroll = GUILayout.BeginScrollView(contentScroll, GUILayout.Height(scrollHeight));

        GUI.backgroundColor = new Color(0.86f, 0.89f, 0.96f, 1f);

        GUILayout.BeginVertical(sectionBoxStyle);
        DrawSectionHeader("Match");
        DrawRow("Turn", gs.IsWhiteToMove ? "White" : "Black");
        DrawRow("Phase", gs.CurrentPhase.ToString());
        GUILayout.EndVertical();

        if (gm != null)
        {
            GUI.backgroundColor = new Color(0.90f, 0.95f, 0.90f, 1f);
            GUILayout.BeginVertical(sectionBoxStyle);
            DrawSectionHeader("AI");
            DrawRow("Mode", gm.GetMatchModeName());
            DrawRow("AI Side", gm.IsAIVsAIMode() ? "Both" : (gm.IsAIWhiteSide() ? "White" : "Black"));
            DrawRow("Difficulty", gm.GetAIDifficultyName());

            bool isThinking = gm.IsAIThinking();
            Color statusBg = GUI.backgroundColor;
            if (isThinking)
            {
                GUI.backgroundColor = new Color(1f, 1f, 0f, 1f);
            }
            else
            {
                GUI.backgroundColor = new Color(0.7f, 1f, 0.7f, 1f);
            }
            DrawRow("Status", isThinking ? "🤔 Thinking..." : "✓ Idle", statusStyle);
            GUI.backgroundColor = statusBg;

            float currentTime = gm.GetCurrentAIThinkingSeconds();
            float lastTime = gm.GetLastAIThinkingSeconds();
            DrawRow("Think Time", $"{currentTime:0.000}s (last: {lastTime:0.000}s)");
            GUILayout.EndVertical();

            GUI.backgroundColor = new Color(0.95f, 0.91f, 0.86f, 1f);
            GUILayout.BeginVertical(sectionBoxStyle);
            DrawSectionHeader("Mode");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("PvP", buttonStyle, fullWidth, buttonHeight))
            {
                gm.SetModeHumanVsHuman();
            }
            if (GUILayout.Button("PvE", buttonStyle, fullWidth, buttonHeight))
            {
                gm.SetModeHumanVsAI();
            }
            if (GUILayout.Button("AI vs AI", buttonStyle, fullWidth, buttonHeight))
            {
                gm.SetModeAIVsAI();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUI.backgroundColor = new Color(0.93f, 0.90f, 0.96f, 1f);
            GUILayout.BeginVertical(sectionBoxStyle);
            DrawSectionHeader("AI Settings");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("AI White", buttonStyle, fullWidth, buttonHeight))
            {
                gm.SetAIPlaysWhite(true);
            }
            if (GUILayout.Button("AI Black", buttonStyle, fullWidth, buttonHeight))
            {
                gm.SetAIPlaysWhite(false);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);

            int minElo = gm.GetMinAIEloRating();
            int maxElo = gm.GetMaxAIEloRating();
            int currentElo = gm.GetAIEloRating();
            float sliderValue = GUILayout.HorizontalSlider(currentElo, minElo, maxElo, fullWidth);
            int roundedElo = Mathf.RoundToInt(sliderValue);
            DrawRow("Target Elo", roundedElo.ToString());
            if (roundedElo != currentElo)
            {
                gm.SetAIEloRating(roundedElo);
            }
            GUILayout.EndVertical();
        }

        GUILayout.EndScrollView();

        GUI.backgroundColor = oldBackground;

        GUILayout.EndVertical();
        GUI.DragWindow(new Rect(0f, 0f, panelRect.width - 36f, 24f));
    }

    private void DrawTopBar()
    {
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        string toggleLabel = isCollapsed ? "+" : "-";
        if (GUILayout.Button(toggleLabel, miniButtonStyle))
        {
            isCollapsed = !isCollapsed;
        }

        GUILayout.EndHorizontal();
        GUILayout.Space(2);
    }

    private void DrawCompactSummary(GameState gs)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label("Turn: " + (gs.IsWhiteToMove ? "White" : "Black"), valueStyle);
        GUILayout.Space(12);
        GUILayout.Label("Phase: " + gs.CurrentPhase, labelStyle);
        GUILayout.EndHorizontal();
    }

    private void DrawSectionHeader(string text)
    {
        GUILayout.Label(text, sectionStyle);
        GUILayout.Space(2);
    }

    private void DrawRow(string label, string value)
    {
        DrawRow(label, value, valueStyle);
    }

    private void DrawRow(string label, string value, GUIStyle valueDrawStyle)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label + ":", labelStyle, GUILayout.Width(120f));
        GUILayout.Label(value, valueDrawStyle);
        GUILayout.EndHorizontal();
    }
}
