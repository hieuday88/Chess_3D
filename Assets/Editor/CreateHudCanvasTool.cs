using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class CreateHudCanvasTool
{
    private static Font cachedFont;

    // --- BẢNG MÀU UI HIỆN ĐẠI (DARK THEME) ---
    private static readonly Color ColorBgOverlay = new Color(0.08f, 0.09f, 0.12f, 0.85f); // Nền mờ tối
    private static readonly Color ColorPanelBg = new Color(0.15f, 0.17f, 0.22f, 0.95f);   // Nền panel
    private static readonly Color ColorButtonNormal = new Color(0.22f, 0.25f, 0.32f, 1f); // Nút mặc định
    private static readonly Color ColorButtonAccent = new Color(0.18f, 0.5f, 0.93f, 1f);  // Nút nhấn mạnh (Xanh dương)
    private static readonly Color ColorButtonDanger = new Color(0.85f, 0.2f, 0.25f, 1f);  // Nút Reset (Đỏ)
    private static readonly Color ColorTextLabel = new Color(0.65f, 0.7f, 0.75f, 1f);     // Chữ nhãn (Xám nhạt)
    private static readonly Color ColorTextValue = new Color(0.95f, 0.95f, 0.98f, 1f);    // Chữ giá trị (Trắng)

    [MenuItem("Tools/Chess/Create Canvas HUD")]
    public static void CreateCanvasHud()
    {
        if (GameObject.Find("HUD_Canvas") != null)
        {
            Debug.LogWarning("[HUD Tool] HUD_Canvas already exists. Delete it first if you want to regenerate.");
            Selection.activeGameObject = GameObject.Find("HUD_Canvas");
            return;
        }

        EnsureEventSystem();

        // 1. Setup Canvas
        GameObject canvasObj = CreateUiObject("HUD_Canvas", null);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        RectTransform canvasRt = canvasObj.GetComponent<RectTransform>();
        StretchFull(canvasRt, 0f);

        // 2. Setup HUD Root (Main Container)
        GameObject root = CreatePanel("HUD_Root", canvasRt, ColorBgOverlay);
        RectTransform rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0f, 1f);
        rootRt.anchorMax = new Vector2(0f, 1f);
        rootRt.pivot = new Vector2(0f, 1f);
        rootRt.anchoredPosition = new Vector2(20f, -20f);
        rootRt.sizeDelta = new Vector2(400f, 760f); // Tối ưu chiều rộng cho gọn gàng

        // 3. Setup Expanded Root with VerticalLayoutGroup
        GameObject expandedRoot = CreateUiObject("ExpandedRoot", rootRt);
        StretchFull(expandedRoot.GetComponent<RectTransform>(), 0f);
        VerticalLayoutGroup vlg = expandedRoot.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(16, 16, 16, 16);
        vlg.spacing = 16f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // --- TOP BAR ---
        GameObject topBar = CreateUiObject("TopBar", expandedRoot.transform);
        SetLayoutElement(topBar, 32f);
        Button collapseBtn = CreateButton("CollapseToggleButton", topBar.transform, "H I D E   H U D", ColorButtonNormal, ColorTextValue);
        StretchFull(collapseBtn.GetComponent<RectTransform>(), 0f);
        Text collapseLabel = collapseBtn.transform.Find("CollapseToggleLabel")?.GetComponent<Text>();

        // --- STATUS PANEL ---
        GameObject statusPanel = CreatePanel("StatusPanel", expandedRoot.transform, ColorPanelBg);
        SetLayoutElement(statusPanel, 200f);
        VerticalLayoutGroup statusVlg = statusPanel.AddComponent<VerticalLayoutGroup>();
        statusVlg.padding = new RectOffset(12, 12, 12, 12);
        statusVlg.spacing = 8f;
        statusVlg.childControlWidth = true;
        statusVlg.childControlHeight = true;
        statusVlg.childForceExpandHeight = false;

        Text turnText = CreateValueRow(statusPanel.transform, "Turn", "TurnValueText");
        Text phaseText = CreateValueRow(statusPanel.transform, "Phase", "PhaseValueText");
        Text modeText = CreateValueRow(statusPanel.transform, "Mode", "ModeValueText");
        Text aiSideText = CreateValueRow(statusPanel.transform, "AI Side", "AISideValueText");
        Text difficultyText = CreateValueRow(statusPanel.transform, "Difficulty", "DifficultyValueText");
        Text aiStatusText = CreateValueRow(statusPanel.transform, "Status", "AIStatusValueText");
        Text thinkTimeText = CreateValueRow(statusPanel.transform, "Think Time", "ThinkTimeValueText");

        // --- MODE BUTTONS ---
        GameObject modeRow = CreateUiObject("ModeButtonsRow", expandedRoot.transform);
        SetLayoutElement(modeRow, 44f);
        HorizontalLayoutGroup modeLayout = modeRow.AddComponent<HorizontalLayoutGroup>();
        modeLayout.spacing = 10f;
        modeLayout.childControlWidth = true;
        modeLayout.childForceExpandWidth = true;

        Button modePvP = CreateButton("ModePvPButton", modeRow.transform, "PvP", ColorButtonAccent, ColorTextValue);
        Button modePvE = CreateButton("ModePvEButton", modeRow.transform, "PvE", ColorButtonNormal, ColorTextLabel);
        Button modeAiVsAi = CreateButton("ModeAiVsAiButton", modeRow.transform, "AI vs AI", ColorButtonNormal, ColorTextLabel);

        // --- AI SIDE BUTTONS ---
        GameObject aiSideRow = CreateUiObject("AISideButtonsRow", expandedRoot.transform);
        SetLayoutElement(aiSideRow, 44f);
        HorizontalLayoutGroup aiSideLayout = aiSideRow.AddComponent<HorizontalLayoutGroup>();
        aiSideLayout.spacing = 10f;
        aiSideLayout.childControlWidth = true;
        aiSideLayout.childForceExpandWidth = true;

        Button aiWhite = CreateButton("AIWhiteButton", aiSideRow.transform, "AI White", ColorButtonNormal, ColorTextLabel);
        Button aiBlack = CreateButton("AIBlackButton", aiSideRow.transform, "AI Black", ColorButtonNormal, ColorTextLabel);

        // --- ELO PANEL ---
        GameObject eloPanel = CreatePanel("EloPanel", expandedRoot.transform, ColorPanelBg);
        SetLayoutElement(eloPanel, 90f);

        Text eloLabel = CreateText("EloLabel", eloPanel.transform, "Target Elo", 14, FontStyle.Bold, TextAnchor.MiddleLeft, ColorTextLabel);
        RectTransform eloLabelRt = eloLabel.GetComponent<RectTransform>();
        eloLabelRt.anchorMin = new Vector2(0f, 1f); eloLabelRt.anchorMax = new Vector2(0f, 1f);
        eloLabelRt.pivot = new Vector2(0f, 1f); eloLabelRt.anchoredPosition = new Vector2(16f, -10f);
        eloLabelRt.sizeDelta = new Vector2(150f, 24f);

        Text eloValue = CreateText("EloValueText", eloPanel.transform, "1200", 18, FontStyle.Bold, TextAnchor.MiddleRight, ColorButtonAccent);
        RectTransform eloValueRt = eloValue.GetComponent<RectTransform>();
        eloValueRt.anchorMin = new Vector2(1f, 1f); eloValueRt.anchorMax = new Vector2(1f, 1f);
        eloValueRt.pivot = new Vector2(1f, 1f); eloValueRt.anchoredPosition = new Vector2(-16f, -10f);
        eloValueRt.sizeDelta = new Vector2(100f, 24f);

        Slider eloSlider = CreateSlider("EloSlider", eloPanel.transform);
        RectTransform sliderRt = eloSlider.GetComponent<RectTransform>();
        sliderRt.anchorMin = new Vector2(0f, 0f); sliderRt.anchorMax = new Vector2(1f, 0f);
        sliderRt.pivot = new Vector2(0.5f, 0f); sliderRt.anchoredPosition = new Vector2(0f, 16f);
        sliderRt.sizeDelta = new Vector2(-32f, 24f); // Padding left/right

        // --- RESET BUTTON ---
        Button resetBtn = CreateButton("ResetButton", expandedRoot.transform, "RESET GAME", ColorButtonDanger, ColorTextValue);
        SetLayoutElement(resetBtn.gameObject, 50f);

        // 4. Setup Collapsed Root
        GameObject collapsedRoot = CreatePanel("CollapsedRoot", rootRt, ColorBgOverlay);
        RectTransform collapsedRt = collapsedRoot.GetComponent<RectTransform>();
        SetStretchTop(collapsedRt, 0f, 0f, 0f, 88f);
        collapsedRoot.SetActive(false);

        VerticalLayoutGroup collapsedVlg = collapsedRoot.AddComponent<VerticalLayoutGroup>();
        collapsedVlg.padding = new RectOffset(12, 12, 10, 10);
        collapsedVlg.spacing = 6f;
        collapsedVlg.childControlWidth = true;
        collapsedVlg.childControlHeight = true;
        collapsedVlg.childForceExpandHeight = false;

        GameObject collapsedTopRow = CreateUiObject("CollapsedTopRow", collapsedRoot.transform);
        SetLayoutElement(collapsedTopRow, 28f);
        HorizontalLayoutGroup collapsedTopRowLayout = collapsedTopRow.AddComponent<HorizontalLayoutGroup>();
        collapsedTopRowLayout.spacing = 10f;
        collapsedTopRowLayout.childControlWidth = true;
        collapsedTopRowLayout.childForceExpandWidth = true;

        Text collapsedTurn = CreateText("CollapsedTurnValueText", collapsedTopRow.transform, "Turn: White", 14, FontStyle.Bold, TextAnchor.MiddleLeft, ColorTextValue);
        Text collapsedPhase = CreateText("CollapsedPhaseValueText", collapsedTopRow.transform, "Phase: Playing", 13, FontStyle.Normal, TextAnchor.MiddleLeft, ColorTextLabel);

        GameObject collapsedMidRow = CreateUiObject("CollapsedMidRow", collapsedRoot.transform);
        SetLayoutElement(collapsedMidRow, 24f);
        HorizontalLayoutGroup collapsedMidRowLayout = collapsedMidRow.AddComponent<HorizontalLayoutGroup>();
        collapsedMidRowLayout.spacing = 10f;
        collapsedMidRowLayout.childControlWidth = true;
        collapsedMidRowLayout.childForceExpandWidth = true;

        Text collapsedThinking = CreateText("CollapsedThinkingValueText", collapsedMidRow.transform, "Human Turn", 13, FontStyle.Bold, TextAnchor.MiddleLeft, ColorTextValue);
        Text collapsedThinkingTime = CreateText("CollapsedThinkingTimeValueText", collapsedMidRow.transform, "Thinking: last 0.000s", 13, FontStyle.Normal, TextAnchor.MiddleLeft, ColorTextLabel);

        Button expandBtn = CreateButton("ExpandButton", collapsedRoot.transform, "EXPAND HUD", ColorButtonAccent, ColorTextValue);
        SetLayoutElement(expandBtn.gameObject, 30f);
        Text expandLabel = expandBtn.transform.Find("ExpandLabel")?.GetComponent<Text>();

        // 5. Wire Controller
        GameObject controllerObj = CreateUiObject("HUD_Controller", canvasRt);
        GameHUDCanvasController controller = controllerObj.AddComponent<GameHUDCanvasController>();
        WireController(controller, expandedRoot, collapsedRoot, collapseBtn, collapseLabel, expandBtn, expandLabel, resetBtn,
            modePvP, modePvE, modeAiVsAi, aiWhite, aiBlack, eloSlider, eloValue,
            turnText, phaseText, modeText, aiSideText, difficultyText, aiStatusText, thinkTimeText,
            collapsedTurn, collapsedPhase, collapsedThinking, collapsedThinkingTime);

        Selection.activeGameObject = canvasObj;
        Debug.Log("[HUD Tool] Giao diện HUD mới đã được tạo thành công!");
    }

    private static void EnsureEventSystem()
    {
        EventSystem existing = Object.FindFirstObjectByType<EventSystem>();
        if (existing != null) return;
        GameObject esObj = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Undo.RegisterCreatedObjectUndo(esObj, "Create EventSystem");
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color)
    {
        GameObject panel = CreateUiObject(name, parent);
        Image image = panel.AddComponent<Image>();
        image.color = color;
        return panel;
    }

    private static Button CreateButton(string name, Transform parent, string label, Color bgColor, Color textColor)
    {
        GameObject btnObj = CreatePanel(name, parent, bgColor);
        Button btn = btnObj.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
        cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        cb.colorMultiplier = 1f;
        btn.colors = cb;

        Text t = CreateText(name.Replace("Button", "Label"), btnObj.transform, label, 14, FontStyle.Bold, TextAnchor.MiddleCenter, textColor);
        StretchFull(t.GetComponent<RectTransform>(), 0f);
        return btn;
    }

    private static Slider CreateSlider(string name, Transform parent)
    {
        GameObject root = CreateUiObject(name, parent);
        Image bg = root.AddComponent<Image>();
        bg.color = new Color(0.1f, 0.1f, 0.15f, 1f);
        Slider slider = root.AddComponent<Slider>();

        GameObject fillArea = CreateUiObject("Fill Area", root.transform);
        StretchFull(fillArea.GetComponent<RectTransform>(), 0f);

        GameObject fill = CreatePanel("Fill", fillArea.transform, ColorButtonAccent);
        StretchFull(fill.GetComponent<RectTransform>(), 0f);

        GameObject handleArea = CreateUiObject("Handle Slide Area", root.transform);
        StretchFull(handleArea.GetComponent<RectTransform>(), 0f);

        GameObject handle = CreatePanel("Handle", handleArea.transform, Color.white);
        RectTransform handleRt = handle.GetComponent<RectTransform>();
        handleRt.sizeDelta = new Vector2(20f, 0f); // Tự dãn chiều cao

        slider.targetGraphic = handle.GetComponent<Image>();
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = handleRt;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 600f;
        slider.maxValue = 3000f;
        slider.wholeNumbers = true;
        slider.value = 1200f;

        return slider;
    }

    private static Text CreateText(string name, Transform parent, string content, int fontSize, FontStyle fontStyle, TextAnchor anchor, Color color)
    {
        GameObject textObj = CreateUiObject(name, parent);
        Text text = textObj.AddComponent<Text>();
        text.text = content;
        text.font = GetDefaultFont();
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = anchor;
        text.color = color;
        return text;
    }

    private static Text CreateValueRow(Transform parent, string label, string valueObjectName)
    {
        GameObject row = CreateUiObject(label + "Row", parent);

        // Sử dụng HorizontalLayoutGroup để tự động chia cột an toàn
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childForceExpandWidth = true;
        hlg.childControlHeight = true;

        SetLayoutElement(row, 22f);

        Text key = CreateText(label + "Label", row.transform, label, 14, FontStyle.Normal, TextAnchor.MiddleLeft, ColorTextLabel);
        Text value = CreateText(valueObjectName, row.transform, "-", 14, FontStyle.Bold, TextAnchor.MiddleRight, ColorTextValue);

        LayoutElement keyLe = key.gameObject.AddComponent<LayoutElement>();
        keyLe.minWidth = 125f;
        keyLe.preferredWidth = 125f;

        return value;
    }

    private static void SetLayoutElement(GameObject go, float preferredHeight)
    {
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = preferredHeight;
        le.minHeight = preferredHeight;
    }

    private static void StretchFull(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    private static void SetStretchTop(RectTransform rt, float left, float right, float top, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(left, -(top + height));
        rt.offsetMax = new Vector2(-right, -top);
    }

    private static void WireController(
        GameHUDCanvasController controller,
        GameObject expandedRoot, GameObject collapsedRoot, Button collapseBtn, Text collapseLabel, Button expandBtn, Text expandLabel, Button resetBtn,
        Button modePvP, Button modePvE, Button modeAiVsAi, Button aiWhite, Button aiBlack, Slider eloSlider, Text eloValue,
        Text turnText, Text phaseText, Text modeText, Text aiSideText, Text difficultyText, Text aiStatusText, Text thinkTimeText,
        Text collapsedTurn, Text collapsedPhase, Text collapsedThinking, Text collapsedThinkingTime)
    {
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("expandedRoot").objectReferenceValue = expandedRoot;
        so.FindProperty("collapsedRoot").objectReferenceValue = collapsedRoot;
        so.FindProperty("collapseToggleButton").objectReferenceValue = collapseBtn;
        so.FindProperty("collapseToggleLabel").objectReferenceValue = collapseLabel;
        so.FindProperty("expandButton").objectReferenceValue = expandBtn;
        so.FindProperty("expandButtonLabel").objectReferenceValue = expandLabel;
        so.FindProperty("resetButton").objectReferenceValue = resetBtn;
        so.FindProperty("modePvPButton").objectReferenceValue = modePvP;
        so.FindProperty("modePvEButton").objectReferenceValue = modePvE;
        so.FindProperty("modeAiVsAiButton").objectReferenceValue = modeAiVsAi;
        so.FindProperty("aiWhiteButton").objectReferenceValue = aiWhite;
        so.FindProperty("aiBlackButton").objectReferenceValue = aiBlack;
        so.FindProperty("eloSlider").objectReferenceValue = eloSlider;
        so.FindProperty("eloValueText").objectReferenceValue = eloValue;
        so.FindProperty("turnText").objectReferenceValue = turnText;
        so.FindProperty("phaseText").objectReferenceValue = phaseText;
        so.FindProperty("modeText").objectReferenceValue = modeText;
        so.FindProperty("aiSideText").objectReferenceValue = aiSideText;
        so.FindProperty("difficultyText").objectReferenceValue = difficultyText;
        so.FindProperty("aiStatusText").objectReferenceValue = aiStatusText;
        so.FindProperty("thinkTimeText").objectReferenceValue = thinkTimeText;
        so.FindProperty("collapsedTurnText").objectReferenceValue = collapsedTurn;
        so.FindProperty("collapsedPhaseText").objectReferenceValue = collapsedPhase;
        so.FindProperty("collapsedThinkingText").objectReferenceValue = collapsedThinking;
        so.FindProperty("collapsedThinkingTimeText").objectReferenceValue = collapsedThinkingTime;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Font GetDefaultFont()
    {
        if (cachedFont == null) cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return cachedFont;
    }
}