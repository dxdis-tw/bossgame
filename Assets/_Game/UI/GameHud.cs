using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>可重用的 HUD Prefab。只讀取事件快照，遊戲數值由 A／B／C 管理。</summary>
public sealed class GameHud : MonoBehaviour
{
    [Tooltip("場景內負責開始、暫停、勝敗及重試的流程元件")]
    public GameFlowController flow;
    [Tooltip("標題畫面的競技場插畫")]
    public Texture2D backdrop;
    [Tooltip("標題字型；未指定時使用內建字型")]
    public Font displayFont;
    [Tooltip("按鈕與數值字型；未指定時使用內建字型")]
    public Font bodyFont;

    public float PlayerFill => playerMeter.Fill.anchorMax.x;
    public float BossFill => bossMeter.Fill.anchorMax.x;
    public float UltimateFill => ultimateMeter.Fill.anchorMax.x;
    public string PhaseText => bossPhase.text;
    public string UltimateText => ultimateMeter.Value.text;
    public bool ResultVisible => resultPanel.activeSelf;
    public bool PauseVisible => pausePanel.activeSelf;

    static readonly Color Ink = new Color32(10, 17, 21, 255);
    static readonly Color Panel = new Color32(15, 25, 29, 243);
    static readonly Color Paper = new Color32(237, 231, 213, 255);
    static readonly Color Muted = new Color32(163, 177, 175, 255);
    static readonly Color Gold = new Color32(205, 170, 104, 255);
    static readonly Color Teal = new Color32(111, 199, 182, 255);
    static readonly Color Red = new Color32(207, 115, 101, 255);
    Font font;
    RectTransform canvas;
    GameObject titlePanel, corridorPanel, pausePanel, resultPanel, hud, testPanel;
    Text bossPhase, resultTitle, resultSubtitle, resultEyebrow, corridorHint;
    Button startBattleButton, pauseButton, startButton, resumeButton, retryButton, titleButton;
    Meter playerMeter, bossMeter, ultimateMeter;
    CanvasGroup reveal;
    GameFlowState lastState = (GameFlowState)(-1);

    sealed class Meter
    {
        public RectTransform Fill, Trail;
        public Text Value;
        public Image Glow;
        public Color Tint;
        public float Delay;
        public bool Ready;
        public void Set(MeterSnapshot snapshot, bool ultimate = false)
        {
            float value = snapshot.Normalized;
            if (value < Fill.anchorMax.x) Delay = .25f;
            else Trail.anchorMax = new Vector2(value, 1f);
            Fill.anchorMax = new Vector2(value, 1f);
            Ready = ultimate && snapshot.HasValue && snapshot.Maximum > 0f && snapshot.Current >= snapshot.Maximum;
            Value.text = !snapshot.HasValue ? "--" : Ready ? "READY" :
                $"{Mathf.CeilToInt(snapshot.Current)} / {Mathf.CeilToInt(snapshot.Maximum)}";
            Value.color = Ready ? Gold : Paper;
        }
        public void Tick()
        {
            Delay -= Time.unscaledDeltaTime;
            if (Delay <= 0f)
                Trail.anchorMax = new Vector2(Mathf.MoveTowards(Trail.anchorMax.x, Fill.anchorMax.x, Time.unscaledDeltaTime * .5f), 1f);
            Glow.color = new Color(Tint.r, Tint.g, Tint.b, Ready ? .14f + Mathf.Sin(Time.unscaledTime * 3f) * .06f : .04f);
        }
    }

    void Awake()
    {
        if (flow == null) flow = FindAnyObjectByType<GameFlowController>();
        if (flow == null) { Debug.LogError("GameHud 需要 GameFlowController。", this); enabled = false; return; }
        font = bodyFont != null ? bodyFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (displayFont == null) displayFont = font;
        BuildView();
    }

    void OnEnable()
    {
        if (flow == null) return;
        flow.StateChanged += Refresh;
        GameEvents.PlayerHealthChanged += RefreshMeter;
        GameEvents.BossHealthChanged += RefreshMeter;
        GameEvents.UltimateChargeChanged += RefreshMeter;
        GameEvents.BossPhaseChanged += RefreshPhase;
        Refresh();
    }

    void OnDisable()
    {
        if (flow != null) flow.StateChanged -= Refresh;
        GameEvents.PlayerHealthChanged -= RefreshMeter;
        GameEvents.BossHealthChanged -= RefreshMeter;
        GameEvents.UltimateChargeChanged -= RefreshMeter;
        GameEvents.BossPhaseChanged -= RefreshPhase;
    }

    void Update()
    {
        playerMeter?.Tick(); bossMeter?.Tick(); ultimateMeter?.Tick();
        if (reveal != null) reveal.alpha = Mathf.MoveTowards(reveal.alpha, 1f, Time.unscaledDeltaTime * 4f);
    }

    void RefreshMeter(float current, float maximum) => RefreshMeters();
    void RefreshPhase(int phase) => RefreshMeters();

    void RefreshMeters()
    {
        playerMeter.Set(GameEvents.PlayerHealth);
        bossMeter.Set(GameEvents.BossHealth);
        ultimateMeter.Set(GameEvents.UltimateCharge, true);
        bossPhase.text = $"PHASE  {GameEvents.BossPhase:00}";
        bossPhase.color = GameEvents.BossPhase > 1 ? Red : Gold;
    }

    void Refresh()
    {
        var state = flow.State;
        titlePanel.SetActive(state == GameFlowState.Title);
        corridorPanel.SetActive(state == GameFlowState.Corridor);
        pausePanel.SetActive(state == GameFlowState.Paused);
        resultPanel.SetActive(state == GameFlowState.Victory || state == GameFlowState.Defeat);
        hud.SetActive(state != GameFlowState.Title);
        pauseButton.gameObject.SetActive(state == GameFlowState.Corridor || state == GameFlowState.Battle);
        bossMeter.Fill.parent.parent.gameObject.SetActive(state != GameFlowState.Corridor);
        bossPhase.gameObject.SetActive(state != GameFlowState.Corridor);
        if (testPanel != null) testPanel.SetActive(state == GameFlowState.Battle);
        startBattleButton.interactable = flow.CanStartBattle;
        startBattleButton.GetComponentInChildren<Text>().color = flow.CanStartBattle ? Ink : Muted;
        corridorHint.text = flow.CanStartBattle ? "Your weapon is ready. Step into the arena." : "Choose your weapon. Every opening counts.";
        if (state == GameFlowState.Corridor && flow.bossPrefab == null && !flow.simulationMode)
            corridorHint.text = "The gates are still closed. Explore the corridor.";
        bool victory = state == GameFlowState.Victory;
        resultTitle.text = victory ? "VICTORY" : "FALL. RISE. REPEAT.";
        resultTitle.color = victory ? Gold : Paper;
        resultEyebrow.text = victory ? "T H E   A R E N A   I S   Y O U R S" : "T H I S   I S   N O T   T H E   E N D";
        resultEyebrow.color = victory ? Gold : Red;
        resultSubtitle.text = victory ? "A steady hand. A perfect opening." : "Learn the rhythm. Return stronger.";
        RefreshMeters();
        if (state != lastState)
        {
            if (reveal != null) reveal.alpha = 1f;
            GameObject activePanel = state == GameFlowState.Title ? titlePanel : state == GameFlowState.Paused ? pausePanel :
                ResultVisible ? resultPanel : state == GameFlowState.Corridor ? corridorPanel : null;
            reveal = activePanel != null ? activePanel.GetComponent<CanvasGroup>() : null;
            if (reveal != null) reveal.alpha = 0f;
            Button selected = state == GameFlowState.Title ? startButton :
                state == GameFlowState.Paused ? resumeButton :
                ResultVisible ? retryButton : state == GameFlowState.Corridor ?
                (startBattleButton.interactable ? startBattleButton : titleButton) : null;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selected != null ? selected.gameObject : null);
            lastState = state;
        }
    }

    void BuildView()
    {
        var root = new GameObject("BossGame Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<RectTransform>();
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1600, 900);

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("UI EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        BuildTitle();
        BuildHud();
        BuildMenus();
        BuildTestControls();
    }

    void BuildTitle()
    {
        titlePanel = FullPanel("Title", Ink);
        var title = titlePanel.transform;
        if (backdrop != null)
        {
            var art = Rect(title, "Arena Artwork", Vector2.zero, new Vector2(1600, 900));
            var image = art.gameObject.AddComponent<RawImage>();
            image.texture = backdrop; image.raycastTarget = false;
            var aspect = art.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectRatio = (float)backdrop.width / backdrop.height;
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        }
        Gradient(title, "Left Shade", new Color(0.025f, .045f, .055f, .72f), Color.clear, true);
        Gradient(title, "Footer Shade", Color.clear, new Color(.025f, .045f, .055f, .9f), false);
        Label(title, "Edition", "B O S S G A M E   /   A R E N A   I", 18, Muted, new Vector2(-410, 365), new Vector2(580, 32));
        Box(title, "Edition Rule", Gold, new Vector2(-666, 319), new Vector2(68, 2));
        Label(title, "Eyebrow", "T H E   A R E N A   A W A I T S", 19, Gold, new Vector2(-410, 265), new Vector2(580, 36));
        Heading(title, "Heading", "BOSS\nGAME", 108, Paper, new Vector2(-410, 120), new Vector2(600, 350));
        Label(title, "Description", "Read the attack. Master the parry.\nTurn defense into your next opening.", 25, Muted, new Vector2(-410, -72), new Vector2(580, 76));
        startButton = MakeButton(title, "Start", "ENTER THE CORRIDOR", new Vector2(-480, -205), new Vector2(440, 66), flow.StartRun, true);
        MakeButton(title, "Quit", "QUIT GAME", new Vector2(-480, -287), new Vector2(440, 54), Application.Quit);
        Label(title, "Arena Caption", "I   /   THE THRESHOLD", 18, Paper, new Vector2(535, -286), new Vector2(330, 35), TextAnchor.MiddleRight);
        Box(title, "Footer Rule", new Color(Gold.r, Gold.g, Gold.b, .3f), new Vector2(0, -350), new Vector2(1400, 1));
        Controls(title, -391);
    }

    void BuildHud()
    {
        hud = FullPanel("HUD", Color.clear, false);
        var topShade = Rect(hud.transform, "Top Shade", Vector2.zero, Vector2.zero);
        topShade.anchorMin = new Vector2(0, 1); topShade.anchorMax = Vector2.one;
        topShade.pivot = new Vector2(.5f, 1); topShade.sizeDelta = new Vector2(0, 200);
        var gradient = topShade.gameObject.AddComponent<HudGradient>();
        gradient.startColor = new Color(.02f, .035f, .04f, .92f); gradient.endColor = Color.clear; gradient.raycastTarget = false;
        playerMeter = MakeMeter(hud.transform, "VITALITY", new Vector2(-550, 361), 340, Teal);
        bossMeter = MakeMeter(hud.transform, "THE ADVERSARY", new Vector2(0, 361), 560, Gold);
        ultimateMeter = MakeMeter(hud.transform, "ULTIMATE", new Vector2(-550, -355), 340, Gold);
        bossPhase = Label(hud.transform, "Phase", "PHASE  01", 17, Gold, new Vector2(0, 301), new Vector2(560, 30), TextAnchor.MiddleCenter);
        pauseButton = MakeButton(hud.transform, "Pause", "II   PAUSE / ESC", new Vector2(615, 365), new Vector2(210, 48), flow.TogglePause);
        Label(hud.transform, "Movement", "A / D  MOVE     SPACE  JUMP     SHIFT  DASH     RMB  PARRY", 19, Paper, new Vector2(310, -396), new Vector2(820, 35), TextAnchor.MiddleRight);
    }

    void BuildMenus()
    {
        corridorPanel = FullPanel("Corridor Menu", Color.clear, false);
        var corridor = FramedCard(corridorPanel.transform, "Corridor Card", new Vector2(305, -238), new Vector2(830, 224));
        Label(corridor, "Step", "0 1   /   P R E P A R A T I O N", 16, Gold, new Vector2(0, 80), new Vector2(750, 30));
        Heading(corridor, "Title", "BEFORE THE FIGHT", 35, Paper, new Vector2(0, 36), new Vector2(750, 46));
        corridorHint = Label(corridor, "Hint", "", 22, Muted, new Vector2(0, -8), new Vector2(750, 36));
        startBattleButton = MakeButton(corridor, "BeginBattle", "ENTER ARENA", new Vector2(-193, -68), new Vector2(365, 50), flow.BeginBattle, true);
        titleButton = MakeButton(corridor, "Back", "BACK TO TITLE", new Vector2(193, -68), new Vector2(365, 50), flow.ReturnToTitle);

        pausePanel = FullPanel("Pause Menu", new Color(.025f, .04f, .045f, .88f));
        var pause = FramedCard(pausePanel.transform, "Pause Card", Vector2.zero, new Vector2(720, 570));
        Ornament(pause, 217, Gold);
        Label(pause, "Eyebrow", "A   M O M E N T   O F   S T I L L N E S S", 18, Gold, new Vector2(0, 163), new Vector2(620, 36), TextAnchor.MiddleCenter);
        Heading(pause, "Heading", "TAKE A BREATH", 56, Paper, new Vector2(0, 89), new Vector2(660, 85), TextAnchor.MiddleCenter);
        Label(pause, "Hint", "The arena can wait.", 26, Muted, new Vector2(0, 21), new Vector2(620, 45), TextAnchor.MiddleCenter);
        resumeButton = MakeButton(pause, "Resume", "RESUME", new Vector2(0, -73), new Vector2(440, 64), flow.TogglePause, true);
        MakeButton(pause, "Back", "BACK TO TITLE", new Vector2(0, -154), new Vector2(440, 54), flow.ReturnToTitle);
        Label(pause, "Shortcut", "ESC / START   TO RETURN", 17, Muted, new Vector2(0, -228), new Vector2(600, 30), TextAnchor.MiddleCenter);

        resultPanel = FullPanel("Result Menu", new Color(.025f, .04f, .045f, .9f));
        var result = FramedCard(resultPanel.transform, "Result Card", Vector2.zero, new Vector2(1000, 610));
        Ornament(result, 233, Gold);
        resultEyebrow = Label(result, "Eyebrow", "", 18, Gold, new Vector2(0, 175), new Vector2(900, 36), TextAnchor.MiddleCenter);
        resultTitle = Heading(result, "Heading", "VICTORY", 76, Gold, new Vector2(0, 90), new Vector2(920, 105), TextAnchor.MiddleCenter);
        resultSubtitle = Label(result, "Hint", "", 27, Muted, new Vector2(0, 10), new Vector2(900, 45), TextAnchor.MiddleCenter);
        retryButton = MakeButton(result, "Retry", "FIGHT AGAIN", new Vector2(0, -95), new Vector2(440, 64), flow.RetryBattle, true);
        MakeButton(result, "Back", "BACK TO TITLE", new Vector2(0, -177), new Vector2(440, 54), flow.ReturnToTitle);
    }

    void BuildTestControls()
    {
        var sandbox = FindAnyObjectByType<DIntegrationSandbox>();
        if (sandbox == null || !flow.simulationMode) return;
        testPanel = FullPanel("Test D Controls", Color.clear, false);
        var tray = FramedCard(testPanel.transform, "Simulation Tray", new Vector2(125, -264), new Vector2(1190, 100));
        Label(tray, "Label", "TEST D   /   EVENT SIMULATION", 15, Muted, new Vector2(0, 30), new Vector2(1120, 25), TextAnchor.MiddleCenter);
        string[] labels = { "PLAYER -25", "BOSS -100", "PHASE 2", "CHARGE +25", "USE ULT", "WIN", "LOSE" };
        UnityAction[] actions = { sandbox.HitPlayer, sandbox.HitBoss, sandbox.PhaseTwo, sandbox.Charge, sandbox.UseUltimate, sandbox.Win, sandbox.Lose };
        for (int i = 0; i < labels.Length; i++)
            MakeButton(tray, labels[i], labels[i], new Vector2(-492 + i * 164, -14), new Vector2(152, 40), actions[i]);
    }

    void Controls(Transform parent, float y)
    {
        string[] keys = { "A / D", "SPACE", "SHIFT", "RMB" };
        string[] labels = { "MOVE", "JUMP", "DASH", "PARRY" };
        for (int i = 0; i < keys.Length; i++)
        {
            float x = -650 + i * 255;
            var key = Box(parent, keys[i] + " Key", new Color(.22f, .28f, .28f, .45f), new Vector2(x, y), new Vector2(88, 32));
            Label(key, "Key", keys[i], 17, Paper, Vector2.zero, new Vector2(88, 32), TextAnchor.MiddleCenter);
            Label(parent, keys[i] + " Hint", labels[i], 17, Muted, new Vector2(x + 114, y), new Vector2(115, 32));
        }
        Label(parent, "Footer", "READ. REACT. OVERCOME.", 16, Gold, new Vector2(500, y), new Vector2(400, 32), TextAnchor.MiddleRight);
    }

    GameObject FullPanel(string name, Color color, bool blocksRaycasts = true)
    {
        var rect = Rect(canvas, name, Vector2.zero, Vector2.zero);
        Stretch(rect);
        var background = rect.gameObject.AddComponent<Image>();
        background.color = color; background.raycastTarget = blocksRaycasts;
        rect.gameObject.AddComponent<CanvasGroup>();
        return rect.gameObject;
    }

    void Gradient(Transform parent, string name, Color start, Color end, bool horizontal)
    {
        var rect = Rect(parent, name, Vector2.zero, Vector2.zero); Stretch(rect);
        var gradient = rect.gameObject.AddComponent<HudGradient>();
        gradient.startColor = start; gradient.endColor = end; gradient.horizontal = horizontal; gradient.raycastTarget = false;
    }

    RectTransform FramedCard(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var rect = Box(parent, name, Panel, position, size);
        Border(rect, size, new Color(Gold.r, Gold.g, Gold.b, .32f));
        Box(rect, "Top Accent", Gold, new Vector2(0, size.y / 2), new Vector2(80, 2));
        return rect;
    }

    void Border(Transform parent, Vector2 size, Color color)
    {
        Box(parent, "Top", color, new Vector2(0, size.y / 2), new Vector2(size.x, 1));
        Box(parent, "Bottom", color, new Vector2(0, -size.y / 2), new Vector2(size.x, 1));
        Box(parent, "Left", color, new Vector2(-size.x / 2, 0), new Vector2(1, size.y));
        Box(parent, "Right", color, new Vector2(size.x / 2, 0), new Vector2(1, size.y));
    }

    void Ornament(Transform parent, float y, Color tint)
    {
        Box(parent, "Left Rule", new Color(tint.r, tint.g, tint.b, .45f), new Vector2(-89, y), new Vector2(130, 1));
        Box(parent, "Right Rule", new Color(tint.r, tint.g, tint.b, .45f), new Vector2(89, y), new Vector2(130, 1));
        var diamond = Box(parent, "Diamond", tint, new Vector2(0, y), new Vector2(9, 9));
        diamond.localRotation = Quaternion.Euler(0, 0, 45);
    }

    Meter MakeMeter(Transform parent, string name, Vector2 position, float width, Color tint)
    {
        var root = Rect(parent, name + " Meter", position, new Vector2(width, 80));
        var glow = Box(root, "Meter Shade", new Color(tint.r, tint.g, tint.b, .04f), new Vector2(0, -10), new Vector2(width + 24, 66)).GetComponent<Image>();
        Label(root, "Name", name, 20, tint, new Vector2(0, 21), new Vector2(width, 34));
        var value = Label(root, "Value", "--", 22, Paper, new Vector2(0, 21), new Vector2(width, 34), TextAnchor.MiddleRight);
        var track = Box(root, "Track", new Color32(27, 38, 40, 255), new Vector2(0, -13), new Vector2(width, 12));
        Border(track, new Vector2(width + 6, 18), new Color(tint.r, tint.g, tint.b, .45f));
        var trail = Box(track, "Damage Trail", new Color32(228, 215, 185, 255), Vector2.zero, Vector2.zero); Stretch(trail);
        var fill = Box(track, "Fill", tint, Vector2.zero, Vector2.zero); Stretch(fill);
        var sheen = Box(fill, "Sheen", new Color(1, 1, 1, .17f), Vector2.zero, Vector2.zero);
        Stretch(sheen); sheen.anchorMin = new Vector2(0, .7f);
        return new Meter { Fill = fill, Trail = trail, Value = value, Glow = glow, Tint = tint };
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        return rect;
    }

    RectTransform Box(Transform parent, string name, Color color, Vector2 position, Vector2 size)
    {
        var rect = Rect(parent, name, position, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color; image.raycastTarget = false;
        return rect;
    }

    Text Label(Transform parent, string name, string value, int size, Color color, Vector2 position, Vector2 dimensions, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var text = Rect(parent, name, position, dimensions).gameObject.AddComponent<Text>();
        text.font = font; text.text = value; text.fontSize = size; text.color = color;
        text.alignment = alignment; text.raycastTarget = false;
        return text;
    }

    Text Heading(Transform parent, string name, string value, int size, Color color, Vector2 position, Vector2 dimensions, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var text = Label(parent, name, value, size, color, position, dimensions, alignment);
        text.font = displayFont; text.lineSpacing = .86f;
        return text;
    }

    Button MakeButton(Transform parent, string name, string label, Vector2 position, Vector2 size, UnityAction action, bool primary = false)
    {
        var rect = Box(parent, name, Color.white, position, size);
        var background = rect.GetComponent<Image>(); background.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = background;
        var colors = button.colors;
        colors.normalColor = primary ? Gold : new Color32(22, 34, 38, 235);
        colors.highlightedColor = primary ? new Color32(231, 202, 146, 255) : new Color32(43, 61, 62, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = primary ? new Color32(171, 137, 80, 255) : new Color32(13, 22, 25, 255);
        colors.disabledColor = new Color32(55, 61, 58, 190);
        colors.fadeDuration = .15f; button.colors = colors;
        button.onClick.AddListener(action);
        Border(rect, size, new Color(Gold.r, Gold.g, Gold.b, primary ? .7f : .3f));
        var outline = Rect(rect, "Focus Frame", Vector2.zero, size + new Vector2(10, 10));
        Border(outline, size + new Vector2(10, 10), Gold);
        var focus = outline.gameObject.AddComponent<CanvasGroup>(); focus.alpha = 0;
        focus.blocksRaycasts = false;
        rect.gameObject.AddComponent<HudButtonFeedback>().focus = focus;
        Label(rect, "Label", label, size.y < 45 ? 18 : 23, primary ? Ink : Paper, Vector2.zero, size - new Vector2(20, 6), TextAnchor.MiddleCenter);
        return button;
    }
}
