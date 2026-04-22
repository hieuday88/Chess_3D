using UnityEngine;
using UnityEngine.UI;

public class GameHUDCanvasController : MonoBehaviour
{
    [Header("Roots")]
    [SerializeField] private GameObject expandedRoot;
    [SerializeField] private GameObject collapsedRoot;

    [Header("Top Bar")]
    [SerializeField] private Button collapseToggleButton;
    [SerializeField] private Text collapseToggleLabel;

    [Header("Collapsed Controls")]
    [SerializeField] private Button expandButton;
    [SerializeField] private Text expandButtonLabel;

    [Header("Actions")]
    [SerializeField] private Button resetButton;

    [Header("Mode Buttons")]
    [SerializeField] private Button modePvPButton;
    [SerializeField] private Button modePvEButton;
    [SerializeField] private Button modeAiVsAiButton;

    [Header("AI Side Buttons")]
    [SerializeField] private Button aiWhiteButton;
    [SerializeField] private Button aiBlackButton;

    [Header("Elo")]
    [SerializeField] private Slider eloSlider;
    [SerializeField] private Text eloValueText;

    [Header("Status Labels")]
    [SerializeField] private Text turnText;
    [SerializeField] private Text phaseText;
    [SerializeField] private Text modeText;
    [SerializeField] private Text aiSideText;
    [SerializeField] private Text difficultyText;
    [SerializeField] private Text aiStatusText;
    [SerializeField] private Text thinkTimeText;

    [Header("Collapsed Labels")]
    [SerializeField] private Text collapsedTurnText;
    [SerializeField] private Text collapsedPhaseText;
    [SerializeField] private Text collapsedThinkingText;
    [SerializeField] private Text collapsedThinkingTimeText;

    [Header("Colors")]
    [SerializeField] private Color idleColor = new Color(0.1f, 0.55f, 0.1f, 1f);
    [SerializeField] private Color thinkingColor = new Color(0.8f, 0.6f, 0f, 1f);

    private bool isCollapsed;
    private bool suppressSliderCallback;

    private GameManager gm;
    private GameState gs;

    private void Awake()
    {
        BindUiEvents();
        RefreshLayoutVisibility();
    }

    private void OnEnable()
    {
        ResolveManagers();
        RefreshAll();
    }

    private void Update()
    {
        if (gm == null || gs == null)
        {
            ResolveManagers();
        }

        RefreshAll();
    }

    private void BindUiEvents()
    {
        if (collapseToggleButton != null)
        {
            collapseToggleButton.onClick.RemoveListener(ToggleCollapsed);
            collapseToggleButton.onClick.AddListener(ToggleCollapsed);
        }

        if (expandButton != null)
        {
            expandButton.onClick.RemoveListener(ExpandFromCollapsed);
            expandButton.onClick.AddListener(ExpandFromCollapsed);
        }

        if (resetButton != null)
        {
            resetButton.onClick.RemoveListener(OnResetClicked);
            resetButton.onClick.AddListener(OnResetClicked);
        }

        if (modePvPButton != null)
        {
            modePvPButton.onClick.RemoveListener(OnModePvPClicked);
            modePvPButton.onClick.AddListener(OnModePvPClicked);
        }

        if (modePvEButton != null)
        {
            modePvEButton.onClick.RemoveListener(OnModePvEClicked);
            modePvEButton.onClick.AddListener(OnModePvEClicked);
        }

        if (modeAiVsAiButton != null)
        {
            modeAiVsAiButton.onClick.RemoveListener(OnModeAiVsAiClicked);
            modeAiVsAiButton.onClick.AddListener(OnModeAiVsAiClicked);
        }

        if (aiWhiteButton != null)
        {
            aiWhiteButton.onClick.RemoveListener(OnAiWhiteClicked);
            aiWhiteButton.onClick.AddListener(OnAiWhiteClicked);
        }

        if (aiBlackButton != null)
        {
            aiBlackButton.onClick.RemoveListener(OnAiBlackClicked);
            aiBlackButton.onClick.AddListener(OnAiBlackClicked);
        }

        if (eloSlider != null)
        {
            eloSlider.onValueChanged.RemoveListener(OnEloSliderChanged);
            eloSlider.onValueChanged.AddListener(OnEloSliderChanged);
        }
    }

    private void ResolveManagers()
    {
        if (gm == null)
        {
            gm = FindFirstObjectByType<GameManager>();
        }

        if (gs == null)
        {
            gs = GameState.Instance;
        }
    }

    private void RefreshAll()
    {
        RefreshLayoutVisibility();
        RefreshStatusTexts();
        RefreshEloUi();
    }

    private void RefreshLayoutVisibility()
    {
        if (expandedRoot != null)
        {
            expandedRoot.SetActive(!isCollapsed);
        }

        if (collapsedRoot != null)
        {
            collapsedRoot.SetActive(isCollapsed);
        }

        if (collapseToggleLabel != null)
        {
            collapseToggleLabel.text = "Collapse";
        }

        if (expandButtonLabel != null)
        {
            expandButtonLabel.text = "Expand";
        }
    }

    private void RefreshStatusTexts()
    {
        if (gs != null)
        {
            bool aiTurn = IsCurrentTurnAi();
            string turn = gs.IsWhiteToMove ? "White" : "Black";
            string turnOwner = aiTurn ? "AI" : "Human";
            string phase = gs.CurrentPhase.ToString();

            if (turnText != null)
            {
                turnText.text = $"{turn} ({turnOwner})";
            }

            if (phaseText != null)
            {
                phaseText.text = phase;
            }

            if (collapsedTurnText != null)
            {
                collapsedTurnText.text = $"Turn: {turn} ({turnOwner})";
            }

            if (collapsedPhaseText != null)
            {
                collapsedPhaseText.text = $"Phase: {phase}";
            }
        }

        if (gm != null)
        {
            if (modeText != null)
            {
                modeText.text = gm.GetMatchModeName();
            }

            if (aiSideText != null)
            {
                aiSideText.text = gm.IsAIVsAIMode() ? "Both" : (gm.IsAIWhiteSide() ? "White" : "Black");
            }

            if (difficultyText != null)
            {
                difficultyText.text = gm.GetAIDifficultyName();
            }

            bool thinking = gm.IsAIThinking();
            bool aiTurn = IsCurrentTurnAi();
            if (aiStatusText != null)
            {
                aiStatusText.text = thinking ? "AI Thinking..." : (aiTurn ? "AI Turn (Idle)" : "Human Turn");
                aiStatusText.color = thinking ? thinkingColor : idleColor;
            }

            float current = gm.GetCurrentAIThinkingSeconds();
            float last = gm.GetLastAIThinkingSeconds();
            string thinkingTime = thinking ? $"{current:0.000}s" : $"last {last:0.000}s";

            if (thinkTimeText != null)
            {
                thinkTimeText.text = $"{current:0.000}s (last: {last:0.000}s)";
            }

            if (collapsedThinkingText != null)
            {
                collapsedThinkingText.text = thinking ? "AI Thinking" : (aiTurn ? "AI Turn" : "Human Turn");
                collapsedThinkingText.color = thinking ? thinkingColor : idleColor;
            }

            if (collapsedThinkingTimeText != null)
            {
                collapsedThinkingTimeText.text = $"Thinking: {thinkingTime}";
            }
        }
    }

    private void RefreshEloUi()
    {
        if (gm == null || eloSlider == null)
        {
            return;
        }

        int min = gm.GetMinAIEloRating();
        int max = gm.GetMaxAIEloRating();
        int current = gm.GetAIEloRating();

        suppressSliderCallback = true;
        eloSlider.minValue = min;
        eloSlider.maxValue = max;
        eloSlider.wholeNumbers = true;
        eloSlider.value = current;
        suppressSliderCallback = false;

        if (eloValueText != null)
        {
            eloValueText.text = current.ToString();
        }
    }

    private void ToggleCollapsed()
    {
        isCollapsed = !isCollapsed;
        RefreshLayoutVisibility();
    }

    private void ExpandFromCollapsed()
    {
        isCollapsed = false;
        RefreshLayoutVisibility();
    }

    private void OnResetClicked()
    {
        if (gm != null)
        {
            gm.ResetMatch();
        }
    }

    private void OnModePvPClicked()
    {
        if (gm != null)
        {
            gm.SetModeHumanVsHuman();
        }
    }

    private void OnModePvEClicked()
    {
        if (gm != null)
        {
            gm.SetModeHumanVsAI();
        }
    }

    private void OnModeAiVsAiClicked()
    {
        if (gm != null)
        {
            gm.SetModeAIVsAI();
        }
    }

    private void OnAiWhiteClicked()
    {
        if (gm != null)
        {
            gm.SetAIPlaysWhite(true);
        }
    }

    private void OnAiBlackClicked()
    {
        if (gm != null)
        {
            gm.SetAIPlaysWhite(false);
        }
    }

    private void OnEloSliderChanged(float value)
    {
        if (suppressSliderCallback || gm == null)
        {
            return;
        }

        int elo = Mathf.RoundToInt(value);
        gm.SetAIEloRating(elo);

        if (eloValueText != null)
        {
            eloValueText.text = elo.ToString();
        }
    }

    private bool IsCurrentTurnAi()
    {
        if (gm == null || gs == null)
        {
            return false;
        }

        if (gm.IsAIVsAIMode())
        {
            return true;
        }

        if (!gm.IsPlayingAgainstAI())
        {
            return false;
        }

        bool whiteTurn = gs.IsWhiteToMove;
        return gm.IsAIWhiteSide() == whiteTurn;
    }
}