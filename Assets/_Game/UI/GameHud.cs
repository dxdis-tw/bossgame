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

    public float PlayerFill => playerMeter.Fill.anchorMax.x;
    public float BossFill => bossMeter.Fill.anchorMax.x;
    public float UltimateFill => ultimateMeter.Fill.anchorMax.x;
    public string PhaseText => bossPhase.text;
    public string UltimateText => ultimateMeter.Value.text;
    public bool ResultVisible => resultPanel.activeSelf;
    public bool PauseVisible => pausePanel.activeSelf;

    static readonly Color Ink = new Color32(13, 20, 28, 255);
    static readonly Color Panel = new Color32(22, 33, 44, 245);
    static readonly Color Muted = new Color32(156, 174, 187, 255);
    static readonly Color Gold = new Color32(239, 185, 94, 255);
    static readonly Color Teal = new Color32(94, 211, 184, 255);
    Font font;
    RectTransform canvas;
    GameObject titlePanel, corridorPanel, pausePanel, resultPanel, hud, testPanel;
    Text bossPhase, resultTitle, resultSubtitle, corridorHint;
    Button startBattleButton, pauseButton, startButton, resumeButton, retryButton, titleButton;
    Meter playerMeter, bossMeter, ultimateMeter;
    GameFlowState lastState = (GameFlowState)(-1);

    [System.Serializable]
    sealed class Meter
    {
        public RectTransform Fill;
        public Text Value;
        public void Set(MeterSnapshot snapshot, bool ultimate = false)
        {
            Fill.anchorMax = new Vector2(snapshot.Normalized, 1f);
            Value.text = !snapshot.HasValue ? "--" :
                ultimate && snapshot.Maximum > 0f && snapshot.Current >= snapshot.Maximum ? "READY" :
                $"{Mathf.CeilToInt(snapshot.Current)} / {Mathf.CeilToInt(snapshot.Maximum)}";
        }
    }

    void Awake()
    {
        if (flow == null) flow = FindAnyObjectByType<GameFlowController>();
        if (flow == null) { Debug.LogError("GameHud 需要 GameFlowController。", this); enabled = false; return; }
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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

    void RefreshMeter(float current, float maximum) => RefreshMeters();
    void RefreshPhase(int phase) => RefreshMeters();

    void RefreshMeters()
    {
        playerMeter.Set(GameEvents.PlayerHealth);
        bossMeter.Set(GameEvents.BossHealth);
        ultimateMeter.Set(GameEvents.UltimateCharge, true);
        bossPhase.text = $"PHASE  {GameEvents.BossPhase:00}";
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
        corridorHint.text = flow.CanStartBattle ? "Your next challenge awaits." : "Choose your weapon before entering the arena.";
        if (state == GameFlowState.Corridor && flow.bossPrefab == null && !flow.simulationMode)
            corridorHint.text = "The arena is not open yet. Explore the corridor or return to the title.";
        resultTitle.text = state == GameFlowState.Victory ? "VICTORY" : "TRY AGAIN";
        resultSubtitle.text = state == GameFlowState.Victory ? "The arena is yours." : "Find the rhythm. Come back stronger.";
        RefreshMeters();
        if (state != lastState)
        {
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
        scaler.matchWidthOrHeight = 0.5f;

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("UI EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        titlePanel = FullPanel("Title", Ink);
        var title = titlePanel.transform;
        Label(title, "Eyebrow", "B O S S G A M E   /   0 1", 21, Muted, new Vector2(-390, 240), new Vector2(600, 50));
        Label(title, "Heading", "ONE ARENA.\nONE CHANCE.", 78, Color.white, new Vector2(-390, 80), new Vector2(660, 220));
        Label(title, "Description", "Read the attack. Master the parry.\nTurn defense into your next opening.", 24, Muted, new Vector2(-390, -95), new Vector2(650, 90));
        startButton = MakeButton(title, "Start", "ENTER THE CORRIDOR", new Vector2(-480, -230), new Vector2(470, 70), flow.StartRun, true);
        MakeButton(title, "Quit", "QUIT", new Vector2(-480, -320), new Vector2(470, 55), Application.Quit);
        // 用幾何形狀構成標題插圖，不依賴外部美術資產。
        var ring = Box(title, "Arena Emblem", new Color32(36, 53, 65, 255), new Vector2(450, 50), new Vector2(330, 330));
        ring.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var cut = Box(title, "Blade", Gold, new Vector2(450, 65), new Vector2(14, 420));
        cut.localRotation = Quaternion.Euler(0f, 0f, -32f);
        Label(title, "Number", "01", 76, Color.white, new Vector2(445, 30), new Vector2(240, 140), TextAnchor.MiddleCenter);
        Label(title, "Controls", "A / D   MOVE     SPACE   JUMP     SHIFT   DASH     RIGHT CLICK   PARRY", 18, Muted, new Vector2(0, -410), new Vector2(1500, 40), TextAnchor.MiddleCenter);

        hud = FullPanel("HUD", Color.clear, false);
        playerMeter = MakeMeter(hud.transform, "PLAYER", new Vector2(-555, 365), new Vector2(360, 85), Teal);
        bossMeter = MakeMeter(hud.transform, "BOSS", new Vector2(0, 365), new Vector2(570, 85), Gold);
        ultimateMeter = MakeMeter(hud.transform, "ULTIMATE", new Vector2(-555, -355), new Vector2(360, 80), Gold);
        bossPhase = Label(hud.transform, "Phase", "PHASE  01", 16, Muted, new Vector2(0, 285), new Vector2(570, 35), TextAnchor.MiddleCenter);
        pauseButton = MakeButton(hud.transform, "Pause", "PAUSE  /  ESC", new Vector2(625, 370), new Vector2(240, 55), flow.TogglePause);
        Label(hud.transform, "Movement", "A / D   MOVE     SPACE   JUMP     SHIFT   DASH     RIGHT CLICK   PARRY", 17, Muted, new Vector2(240, -395), new Vector2(900, 40), TextAnchor.MiddleRight);

        corridorPanel = FullPanel("Corridor Menu", Color.clear, false);
        var corridor = Box(corridorPanel.transform, "Corridor Card", Panel, new Vector2(330, -220), new Vector2(780, 225));
        Label(corridor, "Title", "BEFORE THE FIGHT", 28, Color.white, new Vector2(0, 60), new Vector2(700, 50));
        corridorHint = Label(corridor, "Hint", "", 19, Muted, new Vector2(0, 5), new Vector2(700, 55));
        startBattleButton = MakeButton(corridor, "BeginBattle", "ENTER ARENA", new Vector2(-175, -65), new Vector2(340, 55), flow.BeginBattle, true);
        titleButton = MakeButton(corridor, "Back", "BACK TO TITLE", new Vector2(185, -65), new Vector2(330, 55), flow.ReturnToTitle);

        pausePanel = FullPanel("Pause Menu", new Color32(8, 15, 22, 230));
        Label(pausePanel.transform, "Heading", "TAKE A BREATH", 57, Color.white, new Vector2(0, 140), new Vector2(1000, 100), TextAnchor.MiddleCenter);
        Label(pausePanel.transform, "Hint", "The arena can wait.", 24, Muted, new Vector2(0, 55), new Vector2(900, 60), TextAnchor.MiddleCenter);
        resumeButton = MakeButton(pausePanel.transform, "Resume", "RESUME", new Vector2(0, -65), new Vector2(440, 65), flow.TogglePause, true);
        MakeButton(pausePanel.transform, "Back", "BACK TO TITLE", new Vector2(0, -150), new Vector2(440, 60), flow.ReturnToTitle);

        resultPanel = FullPanel("Result Menu", new Color32(8, 15, 22, 238));
        resultTitle = Label(resultPanel.transform, "Heading", "VICTORY", 80, Gold, new Vector2(0, 140), new Vector2(1100, 120), TextAnchor.MiddleCenter);
        resultSubtitle = Label(resultPanel.transform, "Hint", "", 24, Muted, new Vector2(0, 35), new Vector2(1000, 70), TextAnchor.MiddleCenter);
        retryButton = MakeButton(resultPanel.transform, "Retry", "FIGHT AGAIN", new Vector2(0, -90), new Vector2(440, 65), flow.RetryBattle, true);
        MakeButton(resultPanel.transform, "Back", "BACK TO TITLE", new Vector2(0, -175), new Vector2(440, 60), flow.ReturnToTitle);

        var sandbox = FindAnyObjectByType<DIntegrationSandbox>();
        if (sandbox != null && flow.simulationMode)
        {
            testPanel = FullPanel("Test D Controls", Color.clear, false);
            Label(testPanel.transform, "Label", "TEST D  /  EVENT SIMULATION", 16, Gold, new Vector2(60, -225), new Vector2(1000, 35), TextAnchor.MiddleCenter);
            string[] labels = { "PLAYER -25", "BOSS -100", "PHASE 2", "CHARGE +25", "USE ULT", "WIN", "LOSE" };
            UnityAction[] actions = { sandbox.HitPlayer, sandbox.HitBoss, sandbox.PhaseTwo, sandbox.Charge, sandbox.UseUltimate, sandbox.Win, sandbox.Lose };
            for (int i = 0; i < labels.Length; i++)
                MakeButton(testPanel.transform, labels[i], labels[i], new Vector2(-450 + i * 165, -280), new Vector2(155, 50), actions[i]);
        }
    }

    GameObject FullPanel(string name, Color color, bool blocksRaycasts = true)
    {
        var rect = Rect(canvas, name, Vector2.zero, Vector2.zero);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var background = rect.gameObject.AddComponent<Image>();
        background.color = color; background.raycastTarget = blocksRaycasts;
        return rect.gameObject;
    }

    Meter MakeMeter(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        var root = Rect(parent, name + " Meter", position, size);
        Label(root, "Name", name, 18, Muted, new Vector2(0, 20), new Vector2(size.x, 35));
        var value = Label(root, "Value", "--", 19, Color.white, new Vector2(0, 20), new Vector2(size.x, 35), TextAnchor.MiddleRight);
        var track = Box(root, "Track", new Color32(49, 62, 73, 255), new Vector2(0, -16), new Vector2(size.x, 12));
        var fill = Box(track, "Fill", color, Vector2.zero, Vector2.zero);
        fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one;
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        return new Meter { Fill = fill, Value = value };
    }

    RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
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

    Button MakeButton(Transform parent, string name, string label, Vector2 position, Vector2 size, UnityAction action, bool primary = false)
    {
        var rect = Box(parent, name, primary ? Gold : new Color32(38, 53, 66, 255), position, size);
        var background = rect.GetComponent<Image>(); background.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = background;
        var colors = button.colors;
        colors.highlightedColor = new Color(0.84f, 0.95f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.55f);
        button.colors = colors;
        button.onClick.AddListener(action);
        Label(rect, "Label", label, 20, primary ? Ink : Color.white, Vector2.zero, size - new Vector2(16, 6), TextAnchor.MiddleCenter);
        return button;
    }
}
