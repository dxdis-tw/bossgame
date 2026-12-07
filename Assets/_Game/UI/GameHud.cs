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
    [Header("Opening menu")]
    public Font titleLettering;
    public Font titleOptionFont;
    public Texture2D titleSword;
    public Texture2D titleFlame;
    [Header("Duel menus")]
    public Texture2D pauseLamp;
    public Texture2D victoryOlive;
    public Texture2D defeatBlade;
    [Header("Combat")]
    [Tooltip("透明的黑鐵劍與月桂徽記；用於戰鬥血條")]
    public Texture2D duelSeal;
    [Tooltip("顯示於 Boss 血條及登場提示的名稱")]
    public string bossDisplayName = "THE ADVERSARY";

    public float PlayerFill => playerMeter.Fill.anchorMax.x;
    public float BossFill => bossMeter.Fill.anchorMax.x;
    public float UltimateFill => ultimateMeter.Target;
    public string PhaseText => bossPhase.text;
    public string UltimateText => ultimateMeter.Value.text;
    public bool ResultVisible => resultPanel.activeSelf;
    public bool PauseVisible => pausePanel.activeSelf;
    public bool CriticalWarningVisible => criticalText.gameObject.activeSelf;
    public string CombatNoticeText => combatNotice.text;
    public string EncounterAnnouncementText => announcementTitle.text;
    public bool TestControlsVisible => testPanel != null && testPanel.activeSelf;
    public string GatePromptText => gatePrompt != null && gatePrompt.gameObject.activeSelf ? gatePrompt.text : "";
    public float TransitionFade => fade != null ? fade.alpha : 0f;

    static readonly Color Ink = new Color32(10, 17, 21, 255);
    static readonly Color Panel = new Color32(15, 25, 29, 243);
    static readonly Color Paper = new Color32(237, 231, 213, 255);
    static readonly Color Muted = new Color32(163, 177, 175, 255);
    static readonly Color Gold = new Color32(205, 170, 104, 255);
    static readonly Color Red = new Color32(207, 115, 101, 255);
    static readonly Color Blood = new Color32(166, 58, 47, 255);
    static readonly Color Vitality = new Color32(203, 211, 177, 255);
    const float MovementHintY = -411f;
    const float WeaponPromptPixels = 100f; // 與 CorridorWeaponSelection 的提示框高度一致（Screen.height - 100）
    Font font;
    RectTransform canvas, movementHint, gateArrow;
    Canvas rootCanvas;
    GameObject titlePanel, pausePanel, resultPanel, hud, testPanel, bossHud;
    Text bossPhase, resultTitle, gatePrompt;
    RawImage victoryPrint, defeatPrint;
    Image resultVeil;
    Text criticalText, announcementTitle, announcementDetail, combatNotice;
    readonly Image[] phaseMarks = new Image[2];
    Button pauseButton, startButton, resumeButton, retryButton;
    Button testToggle;
    Meter playerMeter, bossMeter;
    SuperMeter ultimateMeter;
    CanvasGroup reveal, announcement, notice, criticalEdges, fade;
    float announcementUntil, noticeUntil;
    int observedPhase = 1;
    bool showTestControls;
    GameFlowState lastState = (GameFlowState)(-1);

    sealed class Meter
    {
        public RectTransform Root, Fill, Trail;
        public Text Value;
        public Image Glow;
        public Graphic Face, ReadyAccent;
        public Color Tint;
        public float Delay, Impact;
        public bool Ready, Compact;
        public void Set(MeterSnapshot snapshot, bool ultimate = false)
        {
            float value = snapshot.Normalized;
            if (value < Fill.anchorMax.x) { Delay = .3f; Impact = 1f; }
            else Trail.anchorMax = new Vector2(value, 1f);
            Fill.anchorMax = new Vector2(value, 1f);
            Ready = ultimate && snapshot.HasValue && snapshot.Maximum > 0f && snapshot.Current >= snapshot.Maximum;
            Value.text = !snapshot.HasValue ? "--" : Ready ? "READY" : Compact ? $"{Mathf.RoundToInt(value * 100f):00}%" :
                $"{Mathf.CeilToInt(snapshot.Current)} / {Mathf.CeilToInt(snapshot.Maximum)}";
            Value.color = Ready ? Gold : Paper;
            if (ReadyAccent != null) ReadyAccent.gameObject.SetActive(Ready);
        }
        public void Tick()
        {
            Delay -= Time.unscaledDeltaTime;
            Impact = Mathf.MoveTowards(Impact, 0f, Time.unscaledDeltaTime * 3f);
            if (Delay <= 0f)
                Trail.anchorMax = new Vector2(Mathf.MoveTowards(Trail.anchorMax.x, Fill.anchorMax.x, Time.unscaledDeltaTime * .5f), 1f);
            Glow.color = new Color(Tint.r, Tint.g, Tint.b, Ready ? .16f + Mathf.Sin(Time.unscaledTime * 3f) * .05f : .025f + Impact * .17f);
        }
        public void SetTint(Color color) { Tint = color; Face.color = color; }
    }

    /// <summary>
    /// 大招條的顯示：充能時是深銅到琥珀的漸層，增加時金色滑上去、每滿一格閃一下；
    /// 集滿變成鮮明的熔金色，外框發光並有光澤掃過；放大招時整條閃一下，殘影像餘燼退掉。
    /// 只負責畫面，蓄力數值仍由 B 用 GameEvents.RaiseUltimateChargeChanged 回報。
    /// </summary>
    sealed class SuperMeter
    {
        public const int Segments = 6;
        static readonly Color BronzeLow = new Color32(118, 74, 34, 255);
        static readonly Color BronzeHigh = new Color32(214, 150, 62, 255);
        static readonly Color Molten = new Color32(255, 138, 24, 255);
        static readonly Color MoltenHot = new Color32(255, 214, 92, 255);
        static readonly Color MoltenText = new Color32(255, 226, 150, 255);
        static readonly Color RailIdle = new Color32(140, 116, 74, 255);
        static readonly Color Incoming = new Color(1f, .93f, .74f, .5f);
        static readonly Color Ember = new Color(.88f, .36f, .16f, .85f);

        public RectTransform Fill, Trail, Edge, Shine;
        public Graphic FillFace, TrailFace, Rail, ReadoutBorder, ShineFace, ReadyAccent;
        public readonly Graphic[] Glows = new Graphic[3];
        public Text Value;
        public readonly Graphic[] SegmentFlash = new Graphic[Segments];
        public Color Paper, Gold;
        /// <summary>最新回報的比例（0~1）；測試與外部讀這個值，畫面會慢慢追上。</summary>
        public float Target { get; private set; }
        readonly float[] flash = new float[Segments];
        float shown, trailing, trailDelay, readyBurst;
        bool ready, gaining;

        public void Set(MeterSnapshot snapshot)
        {
            float value = snapshot.HasValue ? snapshot.Normalized : 0f;
            bool wasReady = ready;
            ready = snapshot.HasValue && snapshot.Maximum > 0f && snapshot.Current >= snapshot.Maximum;
            if (value > Target + .0001f)
            {
                // 增加：新的那段先用淺色預覽，金色在 Tick 裡滑上去；跨過的格子閃一下
                int before = Mathf.FloorToInt(Target * Segments + .001f);
                int after = Mathf.FloorToInt(value * Segments + .001f);
                for (int i = before; i < after && i < Segments; i++) flash[i] = 1f;
                gaining = true;
            }
            else if (value < Target - .0001f)
            {
                // 減少：金色立刻退，殘影停一下再像餘燼退掉；一次掉超過一半（放大招）整條閃一下
                if (Target - value > .5f) for (int i = 0; i < Segments; i++) flash[i] = .9f;
                trailing = Mathf.Max(trailing, shown);
                shown = value; trailDelay = .25f; gaining = false;
            }
            Target = value;
            if (ready && !wasReady) readyBurst = 1f;
            Value.text = !snapshot.HasValue ? "--" : ready ? "READY" : $"{Mathf.RoundToInt(value * 100f):00}%";
            Apply();
        }

        public void Tick()
        {
            float dt = Time.unscaledDeltaTime;
            if (shown < Target) shown = Mathf.MoveTowards(shown, Target, dt * 1.4f);
            if (gaining) trailing = Target;
            else if ((trailDelay -= dt) <= 0f) trailing = Mathf.MoveTowards(trailing, shown, dt * .8f);
            if (trailing < shown) trailing = shown;
            for (int i = 0; i < Segments; i++) flash[i] = Mathf.MoveTowards(flash[i], 0f, dt * 2.6f);
            readyBurst = Mathf.MoveTowards(readyBurst, 0f, dt * 1.4f);
            Apply();
        }

        void Apply()
        {
            float t = Time.unscaledTime;
            float pulse = .5f + .5f * Mathf.Sin(t * 5f);
            Fill.anchorMax = new Vector2(shown, 1f);
            Trail.anchorMax = new Vector2(trailing, 1f);
            FillFace.color = ready ? Color.Lerp(Molten, MoltenHot, pulse * .6f + readyBurst * .4f) : Color.Lerp(BronzeLow, BronzeHigh, shown);
            TrailFace.color = gaining ? Incoming : Ember;
            Rail.color = ready ? Color.Lerp(RailIdle, MoltenHot, .3f + .25f * pulse) : RailIdle;
            ReadoutBorder.color = ready ? Color.Lerp(Molten, MoltenHot, pulse) : new Color(Gold.r, Gold.g, Gold.b, .45f);
            Value.color = ready ? MoltenText : Paper;
            ReadyAccent.color = MoltenHot;
            ReadyAccent.gameObject.SetActive(ready);

            bool edge = shown > .002f && shown < .998f;
            Edge.gameObject.SetActive(edge);
            if (edge) Edge.anchorMin = Edge.anchorMax = new Vector2(shown, .5f);

            Shine.gameObject.SetActive(ready);
            if (ready)
            {
                float p = Mathf.Repeat(t / 1.6f, 1f) * 1.4f - .2f;
                float x = Mathf.Clamp01(p);
                Shine.anchorMin = Shine.anchorMax = new Vector2(x, .5f);
                ShineFace.color = new Color(1f, .98f, .9f, .55f * Mathf.Sin(x * Mathf.PI));
            }

            float strongest = 0f;
            for (int i = 0; i < Segments; i++)
            {
                SegmentFlash[i].color = new Color(1f, .96f, .82f, flash[i] * .85f);
                strongest = Mathf.Max(strongest, flash[i]);
            }
            // 三層由大到小疊起來的柔光，中間最亮、往外漸淡
            float glow = ready ? .15f + .07f * pulse + readyBurst * .25f : .015f + strongest * .1f;
            Color glowColor = ready ? new Color(1f, .52f, .1f) : new Color(.9f, .62f, .28f);
            for (int i = 0; i < Glows.Length; i++)
                Glows[i].color = new Color(glowColor.r, glowColor.g, glowColor.b, glow * .45f);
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
        GameEvents.PlayerParried += ShowParry;
        observedPhase = GameEvents.BossPhase;
        Refresh();
    }

    void OnDisable()
    {
        if (flow != null) flow.StateChanged -= Refresh;
        GameEvents.PlayerHealthChanged -= RefreshMeter;
        GameEvents.BossHealthChanged -= RefreshMeter;
        GameEvents.UltimateChargeChanged -= RefreshMeter;
        GameEvents.BossPhaseChanged -= RefreshPhase;
        GameEvents.PlayerParried -= ShowParry;
    }

    void Update()
    {
        playerMeter?.Tick(); bossMeter?.Tick(); ultimateMeter?.Tick();
        if (reveal != null) reveal.alpha = Mathf.MoveTowards(reveal.alpha, 1f, Time.unscaledDeltaTime * 4f);
        if (announcement != null)
            announcement.alpha = Mathf.MoveTowards(announcement.alpha, Time.unscaledTime < announcementUntil ? 1f : 0f, Time.unscaledDeltaTime * 3f);
        if (notice != null)
            notice.alpha = Mathf.MoveTowards(notice.alpha, Time.unscaledTime < noticeUntil ? 1f : 0f, Time.unscaledDeltaTime * 5f);
        if (criticalEdges != null)
        {
            float target = CriticalWarningVisible ? .24f + Mathf.Sin(Time.unscaledTime * 2f) * .035f : 0f;
            criticalEdges.alpha = Mathf.MoveTowards(criticalEdges.alpha, target, Time.unscaledDeltaTime * 2f);
        }
        PlaceMovementHint();
        PlaceGatePrompt();
        if (fade != null)
        {
            // 走進出口時轉黑，進入戰鬥後再慢慢亮回來，看起來像走到下一個房間。
            bool entering = flow.IsEnteringArena;
            float speed = entering ? 1f / Mathf.Max(.05f, flow.gateTransitionTime) : 2.5f;
            fade.alpha = Mathf.MoveTowards(fade.alpha, entering ? 1f : 0f, Time.unscaledDeltaTime * speed);
            fade.gameObject.SetActive(fade.alpha > .001f);
        }
    }

    /// <summary>走廊出口上方的提示：可以通過時顯示 THE ARENA ＋往右的箭頭；還不行時，靠近才說明原因。</summary>
    void PlaceGatePrompt()
    {
        if (gatePrompt == null) return;
        var gate = flow.ArenaGate;
        bool visible = flow.State == GameFlowState.Corridor && gate != null && !flow.IsEnteringArena;
        bool open = visible && gate.Status == CorridorArenaGate.GateStatus.Open;
        if (visible)
        {
            switch (gate.Status)
            {
                case CorridorArenaGate.GateStatus.Open:
                    gatePrompt.text = "THE ARENA"; gatePrompt.color = Gold; break;
                case CorridorArenaGate.GateStatus.NeedsWeapon:
                    gatePrompt.text = "CHOOSE A WEAPON FIRST"; gatePrompt.color = Paper; visible = gate.PlayerNear; break;
                default:
                    gatePrompt.text = "THE ARENA GATE IS SEALED"; gatePrompt.color = Muted; visible = gate.PlayerNear; break;
            }
        }
        var camera = Camera.main;
        if (visible && camera != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvas, camera.WorldToScreenPoint(gate.PromptAnchor), null, out var local))
        {
            // 跟著出口在畫面上的位置；出口貼近畫面右緣，字太長時往左推，整行（含箭頭）都留在畫面內。
            float textHalf = gatePrompt.preferredWidth * .5f, margin = 28f, arrowRoom = open ? 64f : 0f;
            float limit = canvas.rect.width * .5f;
            local.x = Mathf.Clamp(local.x, -limit + textHalf + margin, limit - textHalf - arrowRoom - margin);
            gatePrompt.rectTransform.anchoredPosition = local;
        }
        if (gateArrow != null)
        {
            gateArrow.gameObject.SetActive(open);
            if (open) gateArrow.anchoredPosition = new Vector2(
                gatePrompt.preferredWidth * .5f + 24f + 4f * Mathf.Sin(Time.unscaledTime * 4f), 1f);
        }
        gatePrompt.gameObject.SetActive(visible);
    }

    /// <summary>
    /// B 的選武器提示（CorridorWeaponSelection.OnGUI）固定畫在畫面最下方約 100 像素。
    /// 走廊時把操作說明移到提示框上方，其他狀態維持原位，避免兩段文字重疊。
    /// </summary>
    void PlaceMovementHint()
    {
        if (movementHint == null || flow == null) return;
        float y = MovementHintY;
        if (flow.State == GameFlowState.Corridor)
        {
            float scale = rootCanvas != null && rootCanvas.scaleFactor > 0f ? rootCanvas.scaleFactor : 1f;
            y = -canvas.rect.height * .5f + WeaponPromptPixels / scale + movementHint.sizeDelta.y * .5f + 8f;
        }
        movementHint.anchoredPosition = new Vector2(0f, y);
    }

    void RefreshMeter(float current, float maximum) => RefreshMeters();
    void RefreshPhase(int phase)
    {
        if (flow.State == GameFlowState.Battle && phase > observedPhase)
            Announce(phase == 2 ? "PHASE II" : "PHASE " + phase, bossDisplayName, 2.4f);
        observedPhase = phase;
        RefreshMeters();
    }

    void Announce(string title, string detail, float duration)
    {
        announcementTitle.text = title;
        announcementDetail.text = detail;
        announcementUntil = Time.unscaledTime + duration;
    }

    void ShowParry()
    {
        if (flow.State != GameFlowState.Battle) return;
        combatNotice.text = "PERFECT PARRY";
        noticeUntil = Time.unscaledTime + .9f;
    }

    void RefreshMeters()
    {
        playerMeter.Set(GameEvents.PlayerHealth);
        bossMeter.Set(GameEvents.BossHealth);
        ultimateMeter.Set(GameEvents.UltimateCharge);
        bool critical = GameEvents.PlayerHealth.HasValue && GameEvents.PlayerHealth.Current > 0f &&
            GameEvents.PlayerHealth.Normalized <= .25f && flow.State == GameFlowState.Battle;
        criticalText.gameObject.SetActive(critical);
        playerMeter.SetTint(critical ? Red : Vitality);
        bossMeter.SetTint(GameEvents.BossPhase > 1 ? new Color32(196, 68, 46, 255) : Blood);
        bossPhase.text = $"PHASE  {GameEvents.BossPhase:00}";
        bossPhase.color = GameEvents.BossPhase > 1 ? Red : Gold;
        for (int i = 0; i < phaseMarks.Length; i++)
            phaseMarks[i].color = GameEvents.BossPhase > i ? Gold : new Color32(56, 51, 43, 255);
    }

    void Refresh()
    {
        var state = flow.State;
        titlePanel.SetActive(state == GameFlowState.Title);
        pausePanel.SetActive(state == GameFlowState.Paused);
        resultPanel.SetActive(state == GameFlowState.Victory || state == GameFlowState.Defeat);
        hud.SetActive(state == GameFlowState.Corridor || (state == GameFlowState.Battle && !flow.IsPlayingVictoryCutscene));
        // Boss 剛倒下、勝利視窗還沒出來時（IsWinning）不能暫停，也收起測試工具
        bool fighting = state == GameFlowState.Battle && !flow.IsWinning;
        pauseButton.gameObject.SetActive(state == GameFlowState.Corridor || fighting);
        bool hasEncounter = state == GameFlowState.Battle || state == GameFlowState.Victory || state == GameFlowState.Defeat ||
            (state == GameFlowState.Paused && GameEvents.BossHealth.HasValue);
        bossHud.SetActive(hasEncounter);
        if (testToggle != null) testToggle.gameObject.SetActive(fighting);
        if (testPanel != null) testPanel.SetActive(fighting && showTestControls);
        if (ResultVisible && state != lastState)
        {
            bool won = state == GameFlowState.Victory;
            resultTitle.text = won ? "Victory" : "Defeat";
            resultTitle.color = won ? new Color32(239, 222, 168, 255) : new Color32(236, 167, 142, 255);
            resultVeil.color = won ? new Color32(17, 26, 20, 202) : new Color32(30, 17, 20, 213);
            if (victoryPrint != null) victoryPrint.gameObject.SetActive(won);
            if (defeatPrint != null) defeatPrint.gameObject.SetActive(!won);
        }
        RefreshMeters();
        if (state != lastState)
        {
            if (state == GameFlowState.Battle && lastState != GameFlowState.Paused)
                Announce(bossDisplayName, "D U E L   B E G I N S", 2f);
            if (state != GameFlowState.Battle && state != GameFlowState.Paused)
            {
                announcementUntil = noticeUntil = 0f;
                announcement.alpha = notice.alpha = criticalEdges.alpha = 0f;
                combatNotice.text = "";
            }
            if (reveal != null) reveal.alpha = 1f;
            GameObject activePanel = state == GameFlowState.Title ? titlePanel : state == GameFlowState.Paused ? pausePanel :
                ResultVisible ? resultPanel : null;
            reveal = activePanel != null ? activePanel.GetComponent<CanvasGroup>() : null;
            if (reveal != null) reveal.alpha = 0f;
            Button selected = state == GameFlowState.Title ? startButton :
                state == GameFlowState.Paused ? resumeButton :
                ResultVisible ? retryButton : null;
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
        rootCanvas = root.GetComponent<Canvas>();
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
        var fadePanel = FullPanel("Arena Transition", Color.black, false);
        fade = fadePanel.GetComponent<CanvasGroup>();
        fade.alpha = 0f; fade.interactable = false; fade.blocksRaycasts = false;
        fadePanel.SetActive(false);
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
        Gradient(title, "Left Shade", new Color32(13, 22, 22, 108), Color.clear, true);

        var column = Rect(title, "Menu", Vector2.zero, Vector2.zero);
        column.anchorMin = column.anchorMax = new Vector2(.083f, .5f);
        // Legacy UI Text does not apply OpenType small-cap features.
        var heading = Label(column, "Heading", "B<size=93>OSS</size> G<size=93>AME</size>", 121, new Color32(242, 231, 205, 255),
            new Vector2(347, 117), new Vector2(700, 214));
        heading.font = titleLettering != null ? titleLettering : displayFont;
        TitlePrint(column, "Sword", titleSword, new Vector2(161, 30), 322f);

        startButton = TitleOption(column, "Start", "Enter the corridor", -68f, flow.StartRun);
        // 難度（12-04 A 加）：左右鍵／手把十字鍵切換，滑鼠點一下換下一級。只影響 Boss（Boss/BossDifficulty.cs）
        TitleMenuButton difficulty = null;
        difficulty = (TitleMenuButton)TitleOption(column, "Difficulty", DifficultyLabel(), -138f, () => ChangeDifficulty(difficulty, 1, false));
        difficulty.onHorizontal = step => ChangeDifficulty(difficulty, step, true);
        var quit = TitleOption(column, "Quit", "Quit game", -208f, Application.Quit);
        LinkMenuLoop(startButton, difficulty, quit);
    }

    static string DifficultyLabel() => $"◀  {BossDifficulty.Current}  ▶";

    /// <summary>難度那一列換一級（12-04 A 加）。滑鼠點的時候 TitleOption 已經播過點擊聲，左右鍵要自己播</summary>
    static void ChangeDifficulty(Button row, int step, bool playClick)
    {
        BossDifficulty.Step(step);
        if (playClick) SoundManager.PlayClick();
        if (row != null && row.targetGraphic is Text label) label.text = DifficultyLabel();
    }

    /// <summary>上下鍵在幾個選項之間循環（12-04 A 加：標題畫面變成三列）</summary>
    static void LinkMenuLoop(params Button[] buttons)
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = buttons[(i + buttons.Length - 1) % buttons.Length],
                selectOnDown = buttons[(i + 1) % buttons.Length]
            };
        }
    }

    RawImage TitlePrint(Transform parent, string name, Texture2D texture, Vector2 position, float width)
    {
        if (texture == null) return null;
        var size = new Vector2(width, width * texture.height / texture.width);
        var image = Rect(parent, name, position, size).gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }

    Button TitleOption(Transform parent, string name, string value, float y, UnityAction action)
    {
        var row = Box(parent, name, Color.clear, new Vector2(150, y), new Vector2(370, 64));
        row.GetComponent<Image>().raycastTarget = true;
        var label = Label(row, "Label", value, 38, Color.white, new Vector2(17, 0), new Vector2(334, 64));
        label.font = titleOptionFont != null ? titleOptionFont : font;
        var flame = TitlePrint(row, "Selection Flame", titleFlame, new Vector2(-174, 0), 17f);
        var button = row.gameObject.AddComponent<TitleMenuButton>();
        button.selectionMark = flame;
        if (flame != null) flame.enabled = false;
        button.targetGraphic = label;
        var colors = button.colors;
        colors.normalColor = new Color32(202, 193, 173, 255);
        colors.highlightedColor = colors.selectedColor = new Color32(255, 239, 201, 255);
        colors.pressedColor = new Color32(218, 164, 83, 255);
        colors.fadeDuration = .12f;
        button.colors = colors;
        button.onClick.AddListener(SoundManager.PlayClick);
        button.onClick.AddListener(action);
        return button;
    }

    void BuildHud()
    {
        hud = FullPanel("HUD", Color.clear, false);
        var topShade = Rect(hud.transform, "Top Shade", Vector2.zero, Vector2.zero);
        topShade.anchorMin = new Vector2(0, 1); topShade.anchorMax = Vector2.one;
        topShade.pivot = new Vector2(.5f, 1); topShade.sizeDelta = new Vector2(0, 165);
        var gradient = topShade.gameObject.AddComponent<HudGradient>();
        gradient.startColor = new Color(.02f, .035f, .04f, .92f); gradient.endColor = Color.clear; gradient.raycastTarget = false;
        var vitals = Rect(hud.transform, "Player Vitals", new Vector2(38, -34), new Vector2(406, 112));
        vitals.anchorMin = vitals.anchorMax = new Vector2(0, 1);
        vitals.pivot = new Vector2(0, 1);
        Seal(vitals, "Player Seal", new Vector2(-164, 10), 64, new Color(1f, .95f, .81f, .95f));
        Box(vitals, "Seal Rule", new Color(Gold.r, Gold.g, Gold.b, .38f), new Vector2(-164, -28), new Vector2(27, 1));
        playerMeter = MakeMeter(vitals, "VITALITY", new Vector2(35, 18), 320, Vitality, false, 13f);
        for (int i = 1; i < 4; i++)
            Box(playerMeter.Root, "Health Notch " + i, new Color(Paper.r, Paper.g, Paper.b, .3f),
                new Vector2(-160 + i * 80, -19), new Vector2(1, 3));
        criticalText = Label(vitals, "Critical Warning", "CRITICAL", 15, Red,
            new Vector2(125, -10), new Vector2(140, 20), TextAnchor.MiddleRight);
        ultimateMeter = MakeUltimateMeter(vitals, new Vector2(35, -34));
        pauseButton = MakePauseButton(hud.transform);

        bossHud = FullPanel("Boss Encounter", Color.clear, false);
        bossHud.transform.SetParent(hud.transform, false);
        var bottomShade = Rect(bossHud.transform, "Encounter Shade", Vector2.zero, Vector2.zero);
        bottomShade.anchorMin = Vector2.zero; bottomShade.anchorMax = Vector2.right;
        bottomShade.pivot = new Vector2(.5f, 0); bottomShade.sizeDelta = new Vector2(0, 260);
        var bottomGradient = bottomShade.gameObject.AddComponent<HudGradient>();
        bottomGradient.startColor = Color.clear; bottomGradient.endColor = new Color(.025f, .018f, .016f, .94f);
        bottomGradient.raycastTarget = false;
        Seal(bossHud.transform, "Adversary Seal", new Vector2(-636, -315), 110, Color.white);
        bossMeter = MakeMeter(bossHud.transform, bossDisplayName, new Vector2(20, -306), 1100, Blood, true, 18f);
        AddDivisions(bossMeter.Fill.parent, 1100, 18, 4);
        bossPhase = Label(bossHud.transform, "Phase", "PHASE  01", 17, Gold, new Vector2(-440, -357), new Vector2(180, 28));
        for (int i = 0; i < phaseMarks.Length; i++)
        {
            var mark = Box(bossHud.transform, "Phase Mark " + (i + 1), Gold,
                new Vector2(-333 + i * 22, -357), new Vector2(7, 7));
            mark.localRotation = Quaternion.Euler(0, 0, 45);
            phaseMarks[i] = mark.GetComponent<Image>();
        }
        Label(bossHud.transform, "Encounter Caption", "R E A D   T H E   S T R I K E", 15, Muted,
            new Vector2(20, -357), new Vector2(440, 28), TextAnchor.MiddleCenter);
        movementHint = Label(hud.transform, "Movement", "A / D   MOVE     SPACE   JUMP     SHIFT   DASH     RMB   PARRY", 17, Muted,
            new Vector2(0, MovementHintY), new Vector2(1050, 30), TextAnchor.MiddleCenter).rectTransform;

        var banner = Rect(hud.transform, "Encounter Announcement", new Vector2(0, 235), new Vector2(620, 125));
        announcement = banner.gameObject.AddComponent<CanvasGroup>(); announcement.alpha = 0f; announcement.blocksRaycasts = false;
        announcementTitle = Heading(banner, "Title", "", 45, Paper, new Vector2(0, 20), new Vector2(610, 62), TextAnchor.MiddleCenter);
        announcementDetail = Label(banner, "Detail", "", 17, Gold, new Vector2(0, -27), new Vector2(610, 30), TextAnchor.MiddleCenter);
        Ornament(banner, -52, Gold);
        var parry = Rect(hud.transform, "Combat Notice", new Vector2(0, 134), new Vector2(400, 44));
        notice = parry.gameObject.AddComponent<CanvasGroup>(); notice.alpha = 0f; notice.blocksRaycasts = false;
        combatNotice = Label(parry, "Notice", "", 22, Paper, Vector2.zero, new Vector2(400, 44), TextAnchor.MiddleCenter);

        var edges = Rect(hud.transform, "Critical Edges", Vector2.zero, Vector2.zero); Stretch(edges);
        criticalEdges = edges.gameObject.AddComponent<CanvasGroup>(); criticalEdges.alpha = 0f; criticalEdges.blocksRaycasts = false;
        EdgeShade(edges, "Left", true, true);
        EdgeShade(edges, "Right", true, false);
    }

    void EdgeShade(Transform parent, string name, bool horizontal, bool first)
    {
        var edge = Rect(parent, name, Vector2.zero, Vector2.zero);
        edge.anchorMin = new Vector2(first ? 0 : 1, 0); edge.anchorMax = new Vector2(first ? 0 : 1, 1);
        edge.pivot = new Vector2(first ? 0 : 1, .5f); edge.sizeDelta = new Vector2(140, 0);
        var shade = edge.gameObject.AddComponent<HudGradient>(); shade.horizontal = horizontal;
        shade.startColor = first ? Blood : Color.clear; shade.endColor = first ? Color.clear : Blood; shade.raycastTarget = false;
    }

    void Seal(Transform parent, string name, Vector2 position, float size, Color tint)
    {
        if (duelSeal == null) return;
        var image = Rect(parent, name, position, Vector2.one * size).gameObject.AddComponent<RawImage>();
        image.texture = duelSeal; image.color = tint; image.raycastTarget = false;
    }

    void AddDivisions(Transform parent, float width, float height, int divisions)
    {
        for (int i = 1; i < divisions; i++)
            Box(parent, "Etched Division " + i, new Color(.03f, .025f, .02f, .42f),
                new Vector2(-width / 2 + width * i / divisions, 0), new Vector2(1, height));
    }

    void BuildMenus()
    {
        // 走廊不再有 BEFORE THE FIGHT 視窗：選好武器往右走進出口就開戰（GameFlowController + CorridorArenaGate）。
        gatePrompt = Heading(hud.transform, "Arena Gate Prompt", "", 26, Gold, Vector2.zero, new Vector2(520, 40), TextAnchor.MiddleCenter);
        var promptShadow = gatePrompt.gameObject.AddComponent<Shadow>();
        promptShadow.effectColor = new Color(0f, 0f, 0f, .75f); promptShadow.effectDistance = new Vector2(2f, -2f);
        // 字型裡的 » 太小，改用兩條細線畫兩個 > 箭頭（第二個淡一點），會往右輕輕擺動提示「往右走」。
        gateArrow = Rect(gatePrompt.transform, "Arrow", Vector2.zero, new Vector2(30, 24));
        for (int chevron = 0; chevron < 2; chevron++)
            for (int half = 0; half < 2; half++)
            {
                var bar = Box(gateArrow, $"Chevron {chevron + 1} {(half == 0 ? "Upper" : "Lower")}", Gold,
                    new Vector2(chevron * 11f - 5f, half == 0 ? 4f : -4f), new Vector2(15f, 3.5f));
                bar.localRotation = Quaternion.Euler(0f, 0f, half == 0 ? -45f : 45f);
                var image = bar.GetComponent<Image>();
                image.color = new Color(Gold.r, Gold.g, Gold.b, chevron == 0 ? 1f : .5f);
                var barShadow = bar.gameObject.AddComponent<Shadow>();
                barShadow.effectColor = new Color(0f, 0f, 0f, .6f); barShadow.effectDistance = new Vector2(1.5f, -1.5f);
            }
        gatePrompt.gameObject.SetActive(false);

        pausePanel = FullPanel("Pause Menu", new Color32(13, 19, 19, 95));
        Gradient(pausePanel.transform, "Lamplight Shade", new Color32(15, 19, 18, 249), new Color32(15, 19, 18, 20), true);
        var pause = Rect(pausePanel.transform, "Menu", Vector2.zero, Vector2.zero);
        pause.anchorMin = pause.anchorMax = new Vector2(.13f, .5f);
        TitlePrint(pause, "Oil Lamp", pauseLamp, new Vector2(98, 159), 200f);
        MenuHeading(pause, "Paused", 94, new Vector2(300, 43));
        resumeButton = TitleOption(pause, "Resume", "Resume duel", -80, flow.TogglePause);
        var leavePause = TitleOption(pause, "Back", "Return to title", -150, flow.ReturnToTitle);
        LinkMenuOptions(resumeButton, leavePause);

        resultPanel = FullPanel("Result Menu", Ink);
        resultVeil = resultPanel.GetComponent<Image>();
        Gradient(resultPanel.transform, "Arena Shade", new Color32(12, 16, 17, 194), new Color32(12, 16, 17, 60), true);
        var result = Rect(resultPanel.transform, "Menu", new Vector2(-483, 0), Vector2.zero);
        resultTitle = MenuHeading(result, "", 112, new Vector2(300, 88));
        Box(result, "Rule", new Color32(199, 182, 143, 125), new Vector2(76, 3), new Vector2(152, 2));
        retryButton = TitleOption(result, "Retry", "Fight again", -80, flow.RetryBattle);
        var leaveResult = TitleOption(result, "Back", "Return to title", -150, flow.ReturnToTitle);
        LinkMenuOptions(retryButton, leaveResult);
        victoryPrint = TitlePrint(resultPanel.transform, "Olive Branch", victoryOlive, new Vector2(250, 24), 402f);
        defeatPrint = TitlePrint(resultPanel.transform, "Broken Blade", defeatBlade, new Vector2(250, 0), 476f);
    }

    Text MenuHeading(Transform parent, string value, int size, Vector2 position)
    {
        var heading = Label(parent, "Heading", value, size, Paper, position, new Vector2(600, 204));
        heading.font = titleLettering != null ? titleLettering : displayFont;
        return heading;
    }

    static void LinkMenuOptions(Button first, Button second)
    {
        var navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = second, selectOnUp = second };
        first.navigation = navigation;
        navigation.selectOnDown = navigation.selectOnUp = first;
        second.navigation = navigation;
    }

    void BuildTestControls()
    {
        var sandbox = FindAnyObjectByType<DIntegrationSandbox>();
        if (sandbox == null || !flow.simulationMode) return;
        testPanel = FullPanel("Test D Controls", Color.clear, false);
        var tray = FramedCard(testPanel.transform, "Simulation Tray", new Vector2(500, 118), new Vector2(450, 370));
        Label(tray, "Label", "TEST D / INTEGRATION", 16, Muted, new Vector2(0, 151), new Vector2(410, 30), TextAnchor.MiddleCenter);
        string[] labels = { "PLAYER -25", "BOSS -100", "PHASE 2", "CHARGE +25", "USE ULT", "WIN", "LOSE", "C BOSS" };
        UnityAction[] actions = { sandbox.HitPlayer, sandbox.HitBoss, sandbox.PhaseTwo, sandbox.Charge, sandbox.UseUltimate, sandbox.Win, sandbox.Lose, sandbox.StartTeamBossPreview };
        for (int i = 0; i < labels.Length; i++)
            MakeButton(tray, labels[i], labels[i], new Vector2(i % 2 == 0 ? -106 : 106, 92 - (i / 2) * 66), new Vector2(192, 46), actions[i]);
        testToggle = MakeButton(hud.transform, "TestTools", "TEST TOOLS", new Vector2(635, 315), new Vector2(218, 34), () => {
            showTestControls = !showTestControls; Refresh();
        });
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
        Border(rect, size - new Vector2(18, 18), new Color(Gold.r, Gold.g, Gold.b, .12f));
        foreach (int x in new[] { -1, 1 })
            foreach (int y in new[] { -1, 1 })
            {
                Box(rect, "Corner Rail", Gold, new Vector2(x * (size.x / 2 - 19), y * size.y / 2), new Vector2(38, 2));
                Box(rect, "Corner Post", Gold, new Vector2(x * size.x / 2, y * (size.y / 2 - 19)), new Vector2(2, 38));
            }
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

    Meter MakeMeter(Transform parent, string name, Vector2 position, float width, Color tint, bool boss = false, float height = 16f)
    {
        var root = Rect(parent, name + " Meter", position, new Vector2(width, 90));
        var glow = Box(root, "Meter Glow", new Color(tint.r, tint.g, tint.b, .025f), new Vector2(0, -7), new Vector2(width + 20, height + 18)).GetComponent<Image>();
        if (boss)
            Heading(root, "Name", name, 38, Paper, new Vector2(0, 35), new Vector2(width, 52), TextAnchor.MiddleCenter);
        else
            Label(root, "Name", name, 17, Gold, new Vector2(0, 22), new Vector2(width, 28));
        var value = Label(root, "Value", "--", boss ? 18 : 19, Paper,
            new Vector2(0, boss ? -51 : 22), new Vector2(width, 30), TextAnchor.MiddleRight);
        var casing = Box(root, "Iron Casing", new Color32(20, 19, 17, 255), new Vector2(0, -7), new Vector2(width + 8, height + 8));
        Border(casing, new Vector2(width + 10, height + 10), new Color(Gold.r, Gold.g, Gold.b, boss ? .65f : .38f));
        var track = Box(root, "Track", new Color32(46, 31, 27, 255), new Vector2(0, -7), new Vector2(width, height));
        var trail = Box(track, "Damage Trail", new Color32(226, 190, 126, 255), Vector2.zero, Vector2.zero); Stretch(trail);
        var fill = Box(track, "Fill", tint, Vector2.zero, Vector2.zero); Stretch(fill);
        Gradient(fill, "Forged Sheen", new Color(1f, .91f, .72f, .26f), new Color(0, 0, 0, .22f), false);
        foreach (int side in new[] { -1, 1 })
        {
            var rivet = Box(root, "End Rivet", Gold, new Vector2(side * (width / 2 + 9), -7), Vector2.one * (boss ? 7 : 5));
            rivet.localRotation = Quaternion.Euler(0, 0, 45);
        }
        return new Meter { Root = root, Fill = fill, Trail = trail, Value = value, Glow = glow, Face = fill.GetComponent<Image>(), Tint = tint };
    }

    // 格鬥遊戲的短分段槽：只改顯示，仍使用 B 回報的同一條蓄力值。
    // 由下到上：外光 → 陰影 → 黃銅框（有光澤）→ 鐵內框 → 槽底＋內陰影 → 殘影 → 金色（漸層＋上緣高光）→ 前端亮線 → 分格 → 格子閃光 → 集滿光澤。
    SuperMeter MakeUltimateMeter(Transform parent, Vector2 position)
    {
        const float width = 210f;
        const float height = 10f;
        var root = Rect(parent, "ULTIMATE Meter", position, new Vector2(320, 46));
        Label(root, "Name", "S U P E R", 15, Muted, new Vector2(-105, 20), new Vector2(110, 22));
        var meter = new SuperMeter();
        for (int i = 0; i < meter.Glows.Length; i++)
            meter.Glows[i] = SlantedBox(root, "Meter Glow " + (i + 1), Color.clear, new Vector2(-52, 0),
                new Vector2(246 - i * 9, 36 - i * 7), 10 - i * 2).GetComponent<Graphic>();
        SlantedBox(root, "Drop Shadow", new Color(0f, 0f, 0f, .5f), new Vector2(-50, -2), new Vector2(222, 20), 6);
        var rail = SlantedBox(root, "Brass Rail", new Color32(140, 116, 74, 255), new Vector2(-52, 0), new Vector2(218, 18), 6, true);
        SlantedBox(root, "Iron Inset", Ink, new Vector2(-52, 0), new Vector2(214, 14), 5);
        var track = SlantedBox(root, "Track", new Color32(26, 27, 23, 255), new Vector2(-52, 0), new Vector2(width, height), 4);
        Gradient(track, "Inner Shadow", new Color(0f, 0f, 0f, .55f), Color.clear, false);
        var trail = SlantedBox(track, "Charge Trail", Color.clear, Vector2.zero, Vector2.zero, 4);
        Stretch(trail); trail.anchorMax = new Vector2(0f, 1f);
        var fill = SlantedBox(track, "Fill", new Color32(118, 74, 34, 255), Vector2.zero, Vector2.zero, 4, true);
        Stretch(fill); fill.anchorMax = new Vector2(0f, 1f);
        var highlight = SlantedBox(fill, "Fill Highlight", new Color(1f, .95f, .8f, .3f), Vector2.zero, Vector2.zero, 3);
        highlight.anchorMin = new Vector2(0f, .55f); highlight.anchorMax = Vector2.one;
        highlight.offsetMin = new Vector2(3f, 0f); highlight.offsetMax = new Vector2(-2f, -1f);
        var edge = SlantedBox(track, "Fill Edge", new Color(1f, .95f, .82f, .9f), Vector2.zero, new Vector2(3f, height), 1);
        edge.pivot = new Vector2(1f, .5f);
        for (int i = 1; i < SuperMeter.Segments; i++)
            SlantedBox(track, "Segment Break " + i, Ink, new Vector2(-width / 2 + width * i / SuperMeter.Segments, 0), new Vector2(5, height + 2), 3);
        float cell = width / SuperMeter.Segments;
        for (int i = 0; i < SuperMeter.Segments; i++)
            meter.SegmentFlash[i] = SlantedBox(track, "Segment Flash " + (i + 1), Color.clear,
                new Vector2(-width / 2 + cell * (i + .5f), 0), new Vector2(cell - 5, height), 3).GetComponent<Graphic>();
        var shine = SlantedBox(track, "Full Shine", Color.clear, Vector2.zero, new Vector2(22f, height), 6);
        Box(root, "Lower Rule", new Color(Gold.r, Gold.g, Gold.b, .24f), new Vector2(-52, -15), new Vector2(206, 1));
        var border = SlantedBox(root, "Readout Border", new Color(Gold.r, Gold.g, Gold.b, .45f), new Vector2(118, 0), new Vector2(84, 30), 6);
        SlantedBox(root, "Readout Inset", new Color32(21, 29, 29, 255), new Vector2(118, 0), new Vector2(80, 26), 5);
        var accent = SlantedBox(root, "Ready Accent", Gold, new Vector2(76, 0), new Vector2(4, 22), 1).GetComponent<Graphic>();
        accent.gameObject.SetActive(false);
        var value = Label(root, "Value", "--", 21, Paper, new Vector2(118, 0), new Vector2(76, 28), TextAnchor.MiddleCenter);
        value.fontStyle = FontStyle.Bold;
        value.horizontalOverflow = HorizontalWrapMode.Overflow;
        meter.Fill = fill; meter.FillFace = fill.GetComponent<Graphic>();
        meter.Trail = trail; meter.TrailFace = trail.GetComponent<Graphic>();
        meter.Edge = edge; meter.Shine = shine; meter.ShineFace = shine.GetComponent<Graphic>();
        meter.Rail = rail.GetComponent<Graphic>(); meter.ReadoutBorder = border.GetComponent<Graphic>();
        meter.ReadyAccent = accent; meter.Value = value;
        meter.Paper = Paper; meter.Gold = Gold;
        meter.Set(default);
        return meter;
    }

    RectTransform SlantedBox(Transform parent, string name, Color color, Vector2 position, Vector2 size, float slant, bool sheen = false)
    {
        var rect = Rect(parent, name, position, size);
        var graphic = rect.gameObject.AddComponent<HudSlantedGraphic>();
        graphic.color = color; graphic.slant = slant; graphic.sheen = sheen; graphic.raycastTarget = false;
        return rect;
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

    Button MakePauseButton(Transform parent)
    {
        var hit = Box(parent, "Pause", Color.clear, new Vector2(-38, -34), new Vector2(176, 58));
        hit.anchorMin = hit.anchorMax = hit.pivot = Vector2.one;
        hit.GetComponent<Image>().raycastTarget = true;

        var rim = SlantedBox(hit, "Brass Rim", Color.white, Vector2.zero, new Vector2(168, 44), 12);
        SlantedBox(rim, "Enamel", Ink, Vector2.zero, new Vector2(164, 40), 11);
        SlantedBox(rim, "Engraved Field", new Color32(67, 63, 48, 255),
            new Vector2(-53, 0), new Vector2(44, 34), 9, true);
        for (int i = 0; i < 2; i++)
            SlantedBox(rim, "Pause Stroke " + i, Paper,
                new Vector2(-58 + i * 10, 0), new Vector2(6, 18), 2, true);

        var caption = Label(rim, "Label", "Pause", 24, Paper,
            new Vector2(0, 1), new Vector2(62, 37), TextAnchor.MiddleCenter);
        caption.font = titleOptionFont != null ? titleOptionFont : font;
        Box(rim, "Divider", new Color32(99, 89, 67, 255), new Vector2(34, 0), new Vector2(1, 16));
        Label(rim, "Shortcut", "ESC", 14, Gold,
            new Vector2(55, 0), new Vector2(40, 24), TextAnchor.MiddleCenter);

        var button = hit.gameObject.AddComponent<Button>();
        button.targetGraphic = rim.GetComponent<Graphic>();
        var colors = button.colors;
        colors.normalColor = new Color32(141, 119, 79, 255);
        colors.highlightedColor = colors.selectedColor = new Color32(255, 224, 161, 255);
        colors.pressedColor = Paper;
        colors.fadeDuration = .1f;
        button.colors = colors;
        button.onClick.AddListener(SoundManager.PlayClick);
        button.onClick.AddListener(flow.TogglePause);
        return button;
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
        button.onClick.AddListener(SoundManager.PlayClick);   // 選單點擊聲（沒有音檔就不播）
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
