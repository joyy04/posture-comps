using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Builds all Posture Coach screens in code, so nothing has to be wired up by hand in the Editor.
/// Screens: Connect -> Calibration (sit, then stand) -> Live monitoring -> Summary.
/// Panels sit in a column on the right, leaving the skeleton visible in the middle.
/// </summary>
public class PostureCoachUI
{
    // ----- Colors -----
    public static readonly Color GreenCol = new Color(0.20f, 0.78f, 0.35f);
    public static readonly Color YellowCol = new Color(1.00f, 0.78f, 0.10f);
    public static readonly Color RedCol = new Color(0.90f, 0.22f, 0.22f);
    public static readonly Color PausedCol = new Color(0.60f, 0.63f, 0.68f);
    static readonly Color PanelCol = new Color(0.08f, 0.10f, 0.14f, 0.85f);
    static readonly Color TextCol = Color.white;
    static readonly Color SubtleText = new Color(0.80f, 0.84f, 0.90f);
    static readonly Color ButtonText = new Color(0.10f, 0.12f, 0.16f);

    public GameObject Root { get; private set; }

    // Connect screen
    GameObject connectPanel;
    TextMeshProUGUI sensorStatus;
    TMP_InputField participantInput;
    TextMeshProUGUI connectMessage;

    // Calibration screen
    GameObject calibPanel;
    TextMeshProUGUI calibStep, calibInstruction, calibCountdown, calibStatus, calibMessage;
    Button calibButton;
    TextMeshProUGUI calibButtonLabel;

    // Live screen
    GameObject livePanel;
    Image statusLight;
    TextMeshProUGUI liveState, liveMessage, liveMode, liveTimer;

    // Summary overlay
    GameObject summaryOverlay;
    TextMeshProUGUI summaryTitle, summaryGood, summaryTip, summaryLongest;
    readonly Image[] summaryBars = new Image[5];
    readonly TextMeshProUGUI[] summaryPercents = new TextMeshProUGUI[5];
    Button keepGoingButton;

    Sprite circleSprite;

    public string ParticipantId { get { return participantInput != null ? participantInput.text.Trim() : ""; } }

    public void Build(UnityAction onStartSession, UnityAction onCalibButton, UnityAction onRecalibrate,
                      UnityAction onEndSession, UnityAction onKeepGoing, UnityAction onNewSession)
    {
        circleSprite = MakeCircleSprite(128);

        Root = new GameObject("PostureCoachCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = Root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = Root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1200);
        scaler.matchWidthOrHeight = 0.5f;

        if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            Debug.LogWarning("Posture Coach: no EventSystem in the scene, so buttons won't respond. Keep the scene's EventSystem object enabled.");

        // ---------- Connect ----------
        connectPanel = SidePanel("ConnectPanel");
        Label(connectPanel.transform, "Posture Coach", 52, 80, FontStyles.Bold);
        Label(connectPanel.transform, "Put on the sensors and check that the skeleton moves with you.", 28, 90, FontStyles.Normal, SubtleText);
        sensorStatus = Label(connectPanel.transform, "Sensors: waiting...", 30, 80, FontStyles.Bold, YellowCol);
        Label(connectPanel.transform, "Participant ID", 26, 40, FontStyles.Normal, SubtleText);
        participantInput = InputField(connectPanel.transform, "Enter ID...", 60);
        Spacer(connectPanel.transform, 10);
        MakeButton(connectPanel.transform, "Start Session", 80, onStartSession);
        connectMessage = Label(connectPanel.transform, "", 26, 70, FontStyles.Normal, YellowCol);

        // ---------- Calibration ----------
        calibPanel = SidePanel("CalibrationPanel");
        calibStep = Label(calibPanel.transform, "Step 1 of 2: Sitting", 40, 70, FontStyles.Bold);
        calibInstruction = Label(calibPanel.transform, "", 28, 130, FontStyles.Normal, SubtleText);
        calibCountdown = Label(calibPanel.transform, "", 140, 180, FontStyles.Bold);
        calibStatus = Label(calibPanel.transform, "", 32, 60, FontStyles.Bold, SubtleText);
        calibButton = MakeButton(calibPanel.transform, "Record", 80, onCalibButton);
        calibButtonLabel = calibButton.GetComponentInChildren<TextMeshProUGUI>();
        calibMessage = Label(calibPanel.transform, "", 26, 110, FontStyles.Normal, YellowCol);

        // ---------- Live ----------
        livePanel = SidePanel("LivePanel");
        liveMode = Label(livePanel.transform, "Sitting", 30, 50, FontStyles.Bold, SubtleText);
        GameObject lightHolder = new GameObject("LightHolder", typeof(RectTransform));
        lightHolder.transform.SetParent(livePanel.transform, false);
        lightHolder.AddComponent<LayoutElement>().preferredHeight = 200;
        statusLight = NewImage(lightHolder.transform, "StatusLight", GreenCol);
        statusLight.sprite = circleSprite;
        RectTransform lr = statusLight.rectTransform;
        lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f);
        lr.sizeDelta = new Vector2(180, 180);
        liveState = Label(livePanel.transform, "Good posture", 46, 70, FontStyles.Bold);
        liveMessage = Label(livePanel.transform, "", 30, 160, FontStyles.Normal, SubtleText);
        liveTimer = Label(livePanel.transform, "", 24, 70, FontStyles.Normal, SubtleText);
        MakeButton(livePanel.transform, "Recalibrate", 64, onRecalibrate);
        MakeButton(livePanel.transform, "End Session", 64, onEndSession);

        // ---------- Summary overlay ----------
        summaryOverlay = new GameObject("SummaryOverlay", typeof(RectTransform));
        summaryOverlay.transform.SetParent(Root.transform, false);
        Stretch(summaryOverlay.GetComponent<RectTransform>());
        Image dim = summaryOverlay.AddComponent<Image>();
        dim.color = new Color(0, 0, 0, 0.6f);

        GameObject card = Panel(summaryOverlay.transform, "SummaryCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                Vector2.zero, new Vector2(1000, 980));
        summaryTitle = Label(card.transform, "Your 5-minute summary", 48, 80, FontStyles.Bold);
        summaryGood = Label(card.transform, "", 40, 70, FontStyles.Bold, GreenCol);
        string[] names = { "Good posture", "Slouching", "Leaning", "Legs crossed", "Weight shifted" };
        Color[] cols = { GreenCol, RedCol, YellowCol, new Color(0.45f, 0.65f, 1f), new Color(0.75f, 0.55f, 1f) };
        for (int i = 0; i < 5; i++) BarRow(card.transform, names[i], cols[i], out summaryBars[i], out summaryPercents[i]);
        Spacer(card.transform, 10);
        summaryTip = Label(card.transform, "", 30, 110, FontStyles.Normal, SubtleText);
        summaryLongest = Label(card.transform, "", 26, 50, FontStyles.Normal, SubtleText);
        keepGoingButton = MakeButton(card.transform, "Keep going", 70, onKeepGoing);
        summaryEndButton = MakeButton(card.transform, "End session", 70, onEndSession);
        // "New session" replaces both buttons on the final summary
        newSessionButton = MakeButton(card.transform, "New session", 70, onNewSession);

        ShowConnect();
    }

    Button summaryEndButton;
    Button newSessionButton;

    // ===================== Screen switching =====================

    public void ShowConnect()
    {
        SetOnly(connectPanel);
        connectMessage.text = "";
    }

    public void ShowCalibration(int step, PostureMode mode)
    {
        SetOnly(calibPanel);
        calibStep.text = $"Step {step} of 2: {(mode == PostureMode.Sitting ? "Sitting" : "Standing")}";
        calibInstruction.text = mode == PostureMode.Sitting
            ? "Press Record, then sit comfortably and relax, the way you normally would."
            : "Press Record, then stand comfortably and relax, the way you normally would.";
        calibCountdown.text = "";
        calibStatus.text = "";
        calibMessage.text = "";
        calibButtonLabel.text = "Record";
        calibButton.interactable = true;
    }

    public void ShowLive() { SetOnly(livePanel); }

    public void ShowSummary(SessionSummary s, bool final, float summaryMinutes)
    {
        summaryOverlay.SetActive(true);
        summaryTitle.text = final ? "Session complete" : $"Your {summaryMinutes:0}-minute summary";
        summaryGood.text = $"Good posture {s.Percent(PostureProblem.None):0}% of the time";
        for (int i = 0; i < 5; i++)
        {
            float pct = s.Percent((PostureProblem)i);
            RectTransform fill = summaryBars[i].rectTransform;
            fill.anchorMax = new Vector2(Mathf.Clamp01(pct / 100f), 1f);
            summaryPercents[i].text = $"{pct:0}%";
        }
        summaryTip.text = Tip(s.MostCommonProblem());
        int longest = Mathf.RoundToInt(s.LongestBadStretch);
        summaryLongest.text = longest > 0 ? $"Longest stretch in one bad posture: {longest / 60}:{longest % 60:00}" : "";
        keepGoingButton.gameObject.SetActive(!final);
        summaryEndButton.gameObject.SetActive(!final);
        newSessionButton.gameObject.SetActive(final);
    }

    public void HideSummary() { summaryOverlay.SetActive(false); }

    void SetOnly(GameObject panel)
    {
        connectPanel.SetActive(panel == connectPanel);
        calibPanel.SetActive(panel == calibPanel);
        livePanel.SetActive(panel == livePanel);
        summaryOverlay.SetActive(false);
    }

    // ===================== Updates =====================

    public void SetSensorStatus(bool receiving, string overrideText = null)
    {
        sensorStatus.text = overrideText ?? (receiving ? "Sensors: receiving" : "Sensors: waiting for data...");
        sensorStatus.color = receiving ? GreenCol : YellowCol;
    }

    public void SetConnectMessage(string msg) { connectMessage.text = msg; }

    public void SetCalibration(string countdown, string status, bool buttonEnabled, string buttonLabel, string message)
    {
        calibCountdown.text = countdown;
        calibStatus.text = status;
        calibButton.interactable = buttonEnabled;
        calibButtonLabel.text = buttonLabel;
        if (message != null) calibMessage.text = message;
    }

    public void SetLive(AlertManager a, PostureMode mode, float sessionSeconds, float nextSummaryIn)
    {
        liveMode.text = mode == PostureMode.Sitting ? "Sitting" : "Standing";
        int t = Mathf.FloorToInt(sessionSeconds);
        int n = Mathf.Max(0, Mathf.CeilToInt(nextSummaryIn));
        liveTimer.text = $"Session {t / 60:00}:{t % 60:00}   |   Summary in {n / 60}:{n % 60:00}";

        switch (a.Light)
        {
            case CoachLight.Green:
                statusLight.color = GreenCol;
                liveState.text = "Good posture";
                liveMessage.text = "Nice! Keep it up.";
                break;
            case CoachLight.Yellow:
                statusLight.color = YellowCol;
                liveState.text = "Drifting";
                liveMessage.text = ShortMessage(a.ShownProblem, a.ShownSide);
                break;
            case CoachLight.Red:
                statusLight.color = RedCol;
                liveState.text = "Posture alert";
                liveMessage.text = FullMessage(a.ShownProblem, a.ShownSide, mode);
                break;
            default:
                statusLight.color = PausedCol;
                liveState.text = "Adjusting...";
                liveMessage.text = "Hold on while I check your position.";
                break;
        }
    }

    // ===================== Messages =====================

    static string SideWord(int side) { return side < 0 ? "left" : "right"; }

    public static string ShortMessage(PostureProblem p, int side)
    {
        switch (p)
        {
            case PostureProblem.Slouching: return "You're starting to slouch.";
            case PostureProblem.Leaning: return $"You're starting to lean {SideWord(side)}.";
            case PostureProblem.LegsCrossed: return "Your legs are crossed.";
            case PostureProblem.WeightShifted: return $"You're shifting onto your {SideWord(side)} hip.";
            default: return "";
        }
    }

    public static string FullMessage(PostureProblem p, int side, PostureMode mode)
    {
        switch (p)
        {
            case PostureProblem.Slouching:
                return mode == PostureMode.Sitting
                    ? "You're slouching. Sit back in your chair and lengthen your spine."
                    : "You're slouching. Stand tall and gently roll your shoulders back.";
            case PostureProblem.Leaning: return $"You're leaning to the {SideWord(side)}. Center your weight over your hips.";
            case PostureProblem.LegsCrossed: return "Your legs are crossed. Try placing both feet flat on the floor.";
            case PostureProblem.WeightShifted: return $"You're resting on your {SideWord(side)} hip. Spread your weight across both feet.";
            default: return "";
        }
    }

    static string Tip(PostureProblem p)
    {
        switch (p)
        {
            case PostureProblem.Slouching: return "You slouched most often. Try sitting all the way back in your chair, or raising your screen to eye level.";
            case PostureProblem.Leaning: return "You leaned to one side most often. Check that your screen and keyboard are centered in front of you.";
            case PostureProblem.LegsCrossed: return "You crossed your legs most often. Try keeping both feet flat on the floor.";
            case PostureProblem.WeightShifted: return "You rested on one hip most often. Try spreading your weight evenly across both feet.";
            default: return "Great job, you stayed in good posture!";
        }
    }

    // ===================== Building blocks =====================

    GameObject SidePanel(string name)
    {
        // Right-hand column, leaving the skeleton visible in the center
        return Panel(Root.transform, name, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(620f, 1080f));
    }

    static GameObject Panel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.AddComponent<Image>().color = PanelCol;

        VerticalLayoutGroup v = go.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(36, 36, 36, 36);
        v.spacing = 16;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return go;
    }

    static TextMeshProUGUI Label(Transform parent, string text, float size, float height, FontStyles style, Color? color = null)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color ?? TextCol;
        t.alignment = TextAlignmentOptions.Center;
        go.AddComponent<LayoutElement>().preferredHeight = height;
        return t;
    }

    static void Spacer(Transform parent, float height)
    {
        GameObject go = new GameObject("Spacer", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = height;
    }

    static Button MakeButton(Transform parent, string label, float height, UnityAction onClick)
    {
        GameObject go = TMP_DefaultControls.CreateButton(new TMP_DefaultControls.Resources());
        go.name = "Button_" + label.Replace(" ", "");
        go.transform.SetParent(parent, false);
        Button b = go.GetComponent<Button>();
        if (onClick != null) b.onClick.AddListener(onClick);
        TextMeshProUGUI t = go.GetComponentInChildren<TextMeshProUGUI>();
        t.text = label;
        t.fontSize = 30;
        t.color = ButtonText;
        go.AddComponent<LayoutElement>().preferredHeight = height;
        return b;
    }

    static TMP_InputField InputField(Transform parent, string placeholder, float height)
    {
        GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
        go.name = "ParticipantIDInput";
        go.transform.SetParent(parent, false);
        TMP_InputField f = go.GetComponent<TMP_InputField>();
        if (f.placeholder is TMP_Text ph) ph.text = placeholder;
        if (f.textComponent != null) f.textComponent.fontSize = 30;
        if (f.placeholder is TMP_Text ph2) ph2.fontSize = 30;
        go.AddComponent<LayoutElement>().preferredHeight = height;
        return f;
    }

    static Image NewImage(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    static void BarRow(Transform parent, string name, Color color, out Image fill, out TextMeshProUGUI percent)
    {
        GameObject row = new GameObject("Bar_" + name, typeof(RectTransform));
        row.transform.SetParent(parent, false);
        row.AddComponent<LayoutElement>().preferredHeight = 48;

        TextMeshProUGUI label = Label(row.transform, name, 28, 48, FontStyles.Normal);
        label.alignment = TextAlignmentOptions.Left;
        Place(label.rectTransform, 0f, 0.32f);

        Image bg = NewImage(row.transform, "BarBackground", new Color(1f, 1f, 1f, 0.12f));
        Place(bg.rectTransform, 0.33f, 0.85f);
        bg.rectTransform.offsetMin = new Vector2(0, 8);
        bg.rectTransform.offsetMax = new Vector2(0, -8);

        fill = NewImage(bg.transform, "BarFill", color);
        RectTransform fr = fill.rectTransform;
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = new Vector2(0f, 1f);
        fr.offsetMin = fr.offsetMax = Vector2.zero;

        percent = Label(row.transform, "0%", 28, 48, FontStyles.Bold);
        percent.alignment = TextAlignmentOptions.Right;
        Place(percent.rectTransform, 0.86f, 1f);
    }

    // Stretch a child across a horizontal slice (0..1) of its parent
    static void Place(RectTransform rt, float xMin, float xMax)
    {
        LayoutElement le = rt.GetComponent<LayoutElement>();
        if (le != null) le.ignoreLayout = true;
        rt.anchorMin = new Vector2(xMin, 0f);
        rt.anchorMax = new Vector2(xMax, 1f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static Sprite MakeCircleSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float a = Mathf.Clamp01(r - d);   // soft 1-pixel edge
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
