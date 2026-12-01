using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 打擊手感（D，12-01）：頓幀、Boss 被打閃白、打中火花、傷害數字、手把震動、彈刀成功演出。
/// GameFlowController 開場自動加在 GameFlow 物件上，只聽 GameEvents，不用改別人的程式、不用放進場景。
/// 每一項都可以在 Main 的 GameFlow 物件上單獨關掉、調數字。
/// </summary>
[DisallowMultipleComponent]
public sealed class HitFeedback : MonoBehaviour
{
    static HitFeedback instance;

    [Header("頓幀（打中的瞬間畫面停一下）")]
    [Tooltip("打開頓幀")]
    public bool hitStop = true;
    [Tooltip("打中 Boss 停幾秒：傷害小用 X，傷害達到「重擊傷害」用 Y")]
    public Vector2 bossHitStop = new Vector2(.035f, .07f);
    [Tooltip("一次打掉這麼多血算重擊（停比較久、火花和數字比較大、手把震比較大力）。打刀第 4 段 18、第 5 段 24、拉滿的箭 20")]
    public float heavyHitDamage = 18f;
    [Tooltip("彈刀成功停幾秒")]
    public float parryHitStop = .09f;
    [Tooltip("玩家被打中停幾秒")]
    public float playerHurtHitStop = .06f;
    [Tooltip("頓幀時的時間速度（0.02 = 幾乎停住）")]
    [Range(0f, .3f)] public float hitStopTimeScale = .02f;

    [Header("Boss 被打閃白")]
    public bool bossFlash = true;
    public Color flashColor = Color.white;
    [Tooltip("閃白多久（秒）")]
    public float flashTime = .09f;
    [Tooltip("閃白的濃度（0～1）")]
    [Range(0f, 1f)] public float flashStrength = .8f;

    [Header("打中火花")]
    public bool hitSparks = true;
    public Color sparkColor = new Color(1f, .9f, .62f);
    [Tooltip("一般打中噴幾顆火花（重擊 ×1.8）")]
    public int sparkCount = 9;
    [Tooltip("打中點的白色閃光大小（世界單位）")]
    public float impactSize = .9f;

    [Header("傷害數字")]
    public bool damageNumbers = true;
    public Color numberColor = Color.white;
    [Tooltip("重擊的數字顏色")]
    public Color heavyNumberColor = new Color(1f, .8f, .35f);
    [Tooltip("字的大小（重擊 ×1.35）")]
    public int numberSize = 34;
    [Tooltip("數字飄多久（秒）")]
    public float numberLife = .7f;

    [Header("手把震動（玩家最近 15 秒有用手把才會震）")]
    public bool rumble = true;
    [Tooltip("打中 Boss：X = 低頻馬達、Y = 高頻馬達（0～1）")]
    public Vector2 hitRumble = new Vector2(.15f, .3f);
    public Vector2 heavyHitRumble = new Vector2(.35f, .55f);
    public Vector2 parryRumble = new Vector2(.55f, .9f);
    public Vector2 hurtRumble = new Vector2(.8f, .35f);
    public Vector2 bossDiedRumble = new Vector2(.9f, .9f);

    [Header("彈刀成功演出")]
    public bool parryEffect = true;
    [Tooltip("全畫面閃白的濃度（0～1）")]
    [Range(0f, 1f)] public float parryScreenFlash = .3f;
    [Tooltip("鏡頭往內推多少（0.04 = 拉近 4%）")]
    [Range(0f, .2f)] public float parryZoomPunch = .045f;

    GameFlowController flow;
    float lastBossHealth = -1f, lastPlayerHealth = -1f;

    // 頓幀
    bool stopping;
    float stopEnd, savedTimeScale = 1f;

    // 閃白
    GameObject flashBoss;
    SpriteRenderer bossRenderer, overlay;
    float flashTimer;
    static Material silhouetteMaterial;

    // 火花
    ParticleSystem sparks;
    static Sprite dotSprite;
    static Material additiveMaterial;
    readonly System.Collections.Generic.List<(SpriteRenderer sr, float age, float size)> impacts =
        new System.Collections.Generic.List<(SpriteRenderer, float, float)>();

    // 傷害數字、畫面閃白
    GameHud hud;
    Canvas canvas;
    RectTransform canvasRect;
    Image screenFlash;
    float screenFlashAlpha;
    readonly System.Collections.Generic.List<(Text text, float age, Vector2 start, float scale)> numbers =
        new System.Collections.Generic.List<(Text, float, Vector2, float)>();

    // 手把
    bool rumbling;
    float rumbleEnd, lastPadUse = -999f;

    // 關閉 Domain Reload 時，不沿用上一輪 Play 的物件。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    /// <summary>GameFlowController 在暫停、換狀態、勝利前呼叫：馬上結束頓幀、把時間速度還原。</summary>
    public static void CancelHitStop()
    {
        if (instance != null) instance.EndHitStop();
    }

    public void Initialize(GameFlowController owner) => flow = owner;

    // 畫布先建好：第一次打中時位置才算得準
    void Start() => EnsureCanvas();

    void OnEnable()
    {
        instance = this;
        GameEvents.BossHealthChanged += OnBossHealth;
        GameEvents.PlayerHealthChanged += OnPlayerHealth;
        GameEvents.PlayerParried += OnParried;
        GameEvents.BossDied += OnBossDied;
    }

    void OnDisable()
    {
        if (instance == this) instance = null;
        GameEvents.BossHealthChanged -= OnBossHealth;
        GameEvents.PlayerHealthChanged -= OnPlayerHealth;
        GameEvents.PlayerParried -= OnParried;
        GameEvents.BossDied -= OnBossDied;
        EndHitStop();
        StopRumble();
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused) StopRumble();
    }

    bool InFight => flow != null && flow.State == GameFlowState.Battle && !flow.IsWinning && !flow.IsEnteringArena;

    // ───────── 事件 ─────────

    void OnBossHealth(float current, float max)
    {
        float before = lastBossHealth;
        lastBossHealth = current;
        if (before < 0f || current >= before - .01f) return;   // 回滿血（新的一場）只記下數字
        float damage = before - current;
        bool heavy = damage >= heavyHitDamage - .01f;
        bool lethal = current <= 0f;
        Vector3 point = HitPoint(out float awayFromPlayer);

        if (!lethal)
        {
            float t = heavyHitDamage > 0f ? Mathf.Clamp01(damage / heavyHitDamage) : 1f;
            DoHitStop(Mathf.Lerp(bossHitStop.x, bossHitStop.y, t));
        }
        if (bossFlash) flashTimer = flashTime;
        if (hitSparks) SpawnSparks(point, awayFromPlayer, heavy || lethal);
        if (damageNumbers) SpawnNumber(point, damage, heavy || lethal);
        Rumble(heavy ? heavyHitRumble : hitRumble, heavy ? .12f : .07f);
    }

    void OnPlayerHealth(float current, float max)
    {
        float before = lastPlayerHealth;
        lastPlayerHealth = current;
        if (before < 0f || current >= before - .01f) return;
        DoHitStop(playerHurtHitStop);
        Rumble(hurtRumble, .2f);
    }

    void OnParried()
    {
        DoHitStop(parryHitStop);
        Rumble(parryRumble, .16f);
        if (!parryEffect) return;
        screenFlashAlpha = Mathf.Max(screenFlashAlpha, parryScreenFlash);
        CameraShake.Punch(parryZoomPunch);
    }

    void OnBossDied() => Rumble(bossDiedRumble, .45f);

    // ───────── 頓幀 ─────────

    void DoHitStop(float seconds)
    {
        if (!hitStop || seconds <= 0f || !InFight) return;
        if (!stopping)
        {
            if (Time.timeScale <= 0f) return;
            savedTimeScale = Time.timeScale;
            stopping = true;
        }
        stopEnd = Mathf.Max(stopEnd, Time.unscaledTime + seconds);
        Time.timeScale = savedTimeScale * hitStopTimeScale;
    }

    void EndHitStop()
    {
        if (!stopping) return;
        stopping = false;
        // 還在戰鬥中才還原；暫停、勝負時 GameFlowController 會自己設時間速度
        if (InFight) Time.timeScale = savedTimeScale;
    }

    // ───────── 每格更新（全部用真實時間：頓幀中特效照樣淡出）─────────

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (stopping && (Time.unscaledTime >= stopEnd || !InFight)) EndHitStop();
        TrackGamepadUse();
        if (rumbling && (Time.unscaledTime >= rumbleEnd || flow == null || flow.State != GameFlowState.Battle)) StopRumble();

        // 白色閃光（打中點）
        for (int i = impacts.Count - 1; i >= 0; i--)
        {
            var (sr, age, size) = impacts[i];
            age += dt;
            if (sr == null || age >= .12f) { if (sr != null) Destroy(sr.gameObject); impacts.RemoveAt(i); continue; }
            float k = age / .12f;
            sr.transform.localScale = Vector3.one * size * Mathf.Lerp(.5f, 1.2f, Mathf.Sqrt(k));
            var c = sr.color; c.a = 1f - k; sr.color = c;
            impacts[i] = (sr, age, size);
        }

        // 傷害數字：先放大彈一下，再往上飄、淡出
        for (int i = numbers.Count - 1; i >= 0; i--)
        {
            var (text, age, start, scale) = numbers[i];
            age += dt;
            if (text == null || age >= numberLife) { if (text != null) Destroy(text.gameObject); numbers.RemoveAt(i); continue; }
            float k = age / numberLife;
            float pop = age < .08f ? Mathf.Lerp(1.5f, 1f, age / .08f) : 1f;
            text.rectTransform.localScale = Vector3.one * scale * pop;
            text.rectTransform.anchoredPosition = start + new Vector2(0f, 70f * (1f - (1f - k) * (1f - k)));
            var c = text.color; c.a = k < .6f ? 1f : 1f - (k - .6f) / .4f; text.color = c;
            numbers[i] = (text, age, start, scale);
        }

        if (screenFlash != null)
        {
            screenFlashAlpha = Mathf.Max(0f, screenFlashAlpha - dt * 2.2f);
            screenFlash.color = new Color(1f, 1f, 1f, screenFlashAlpha);
            screenFlash.enabled = screenFlashAlpha > 0f;
        }
        else if (screenFlashAlpha > 0f) EnsureCanvas();

        if (flashTimer > 0f) flashTimer -= dt;
    }

    // Boss 的動畫在 Update 換圖，閃白的剪影在 LateUpdate 跟著換
    void LateUpdate()
    {
        if (!bossFlash || flow == null) return;
        var boss = flow.ActiveBoss;
        if (boss != flashBoss) { flashBoss = boss; bossRenderer = null; overlay = null; }
        if (boss == null) return;
        if (bossRenderer == null)
        {
            bossRenderer = boss.GetComponent<SpriteRenderer>();
            if (bossRenderer == null) bossRenderer = boss.GetComponentInChildren<SpriteRenderer>();
            if (bossRenderer == null) return;
        }
        if (overlay == null)
        {
            var material = SilhouetteMaterial();
            if (material == null) { bossFlash = false; return; }
            var go = new GameObject("Hit Flash (D)");
            go.transform.SetParent(bossRenderer.transform, false);
            overlay = go.AddComponent<SpriteRenderer>();
            overlay.sharedMaterial = material;
        }
        float a = flashTime > 0f ? Mathf.Clamp01(flashTimer / flashTime) * flashStrength : 0f;
        overlay.enabled = a > 0f && bossRenderer.enabled;
        if (!overlay.enabled) return;
        overlay.sprite = bossRenderer.sprite;
        overlay.flipX = bossRenderer.flipX;
        overlay.flipY = bossRenderer.flipY;
        overlay.sortingLayerID = bossRenderer.sortingLayerID;
        overlay.sortingOrder = bossRenderer.sortingOrder + 1;
        overlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, a);
    }

    static Material SilhouetteMaterial()
    {
        if (silhouetteMaterial != null) return silhouetteMaterial;
        var shader = Resources.Load<Shader>("BossGameSpriteSilhouette");
        if (shader == null || !shader.isSupported)
        {
            Debug.LogWarning("[HitFeedback] 找不到 BossGameSpriteSilhouette shader，Boss 閃白先關掉");
            return null;
        }
        silhouetteMaterial = new Material(shader) { name = "Boss Hit Flash" };
        return silhouetteMaterial;
    }

    // ───────── 打中點、火花 ─────────

    /// <summary>Boss 身上靠近玩家那一側的一個點；awayFromPlayer = 火花要往哪邊噴（1 右、-1 左）。</summary>
    Vector3 HitPoint(out float awayFromPlayer)
    {
        awayFromPlayer = 1f;
        var boss = flow != null ? flow.ActiveBoss : null;
        var sr = boss != null ? boss.GetComponent<SpriteRenderer>() : null;
        if (sr == null)
            return boss != null ? boss.transform.position : (Camera.main != null ? Camera.main.transform.position + Vector3.forward * 10f : Vector3.zero);
        Bounds b = sr.bounds;
        var player = GameObject.FindGameObjectWithTag("Player");
        float side = player != null && player.transform.position.x < b.center.x ? -1f : 1f;
        awayFromPlayer = -side;
        return new Vector3(b.center.x + side * b.extents.x * .3f,
            b.center.y + Random.Range(-.15f, .25f) * b.extents.y, 0f);
    }

    void SpawnSparks(Vector3 point, float direction, bool heavy)
    {
        EnsureSparks();
        int count = Mathf.RoundToInt(sparkCount * (heavy ? 1.8f : 1f));
        var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(-60f, 60f) * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(angle) * direction, Mathf.Sin(angle));
            p.position = point;
            p.velocity = dir * Random.Range(heavy ? 6f : 4f, heavy ? 12f : 9f);
            p.startLifetime = Random.Range(.12f, heavy ? .32f : .24f);
            p.startSize = Random.Range(.05f, heavy ? .12f : .09f);
            p.startColor = Color.Lerp(sparkColor, Color.white, Random.value * .5f);
            sparks.Emit(p, 1);
        }

        // 打中點的白色閃光
        var go = new GameObject("Hit Impact (D)");
        go.transform.position = point;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = DotSprite();
        sr.sharedMaterial = AdditiveMaterial();
        sr.sortingOrder = 40;
        sr.color = new Color(1f, .97f, .85f, 1f);
        impacts.Add((sr, 0f, impactSize * (heavy ? 1.5f : 1f)));
    }

    void EnsureSparks()
    {
        if (sparks != null) return;
        var go = new GameObject("Hit Sparks (D)");
        go.transform.SetParent(transform, false);
        sparks = go.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = sparks.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.useUnscaledTime = true;          // 頓幀時火花照樣飛出去
        main.gravityModifier = .6f;
        main.maxParticles = 300;
        var emission = sparks.emission;
        emission.enabled = false;
        var shape = sparks.shape;
        shape.enabled = false;
        var drag = sparks.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.drag = 4f;
        var size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        var renderer = sparks.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = .045f;
        renderer.lengthScale = 1.5f;
        renderer.sharedMaterial = AdditiveMaterial();
        renderer.sortingOrder = 41;
        sparks.Play();
    }

    static Sprite DotSprite()
    {
        if (dotSprite != null) return dotSprite;
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        dotSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
        return dotSprite;
    }

    static Material AdditiveMaterial()
    {
        if (additiveMaterial != null) return additiveMaterial;
        // 跟 C 的子彈一樣用 Sprites/Default（每個專案都有，出 Build 也有）
        var shader = Shader.Find("Sprites/Default");
        additiveMaterial = new Material(shader) { name = "Hit FX", mainTexture = DotSprite().texture };
        return additiveMaterial;
    }

    // ───────── 傷害數字、畫面閃白 ─────────

    void EnsureCanvas()
    {
        if (canvas != null) return;
        var go = new GameObject("Hit Feedback UI (D)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;             // HUD（0）之上、勝利舞影片（100）之下
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1600, 900);
        canvasRect = (RectTransform)go.transform;

        var flash = new GameObject("Parry Flash", typeof(RectTransform));
        flash.transform.SetParent(go.transform, false);
        screenFlash = flash.AddComponent<Image>();
        screenFlash.raycastTarget = false;
        screenFlash.color = new Color(1f, 1f, 1f, 0f);
        var r = screenFlash.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        screenFlash.enabled = false;
    }

    void SpawnNumber(Vector3 worldPoint, float damage, bool heavy)
    {
        var cam = Camera.main;
        if (cam == null) return;
        EnsureCanvas();
        Vector3 screen = cam.WorldToScreenPoint(worldPoint);
        if (screen.z < 0f) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local)) return;

        var go = new GameObject("Damage " + damage.ToString("0"), typeof(RectTransform));
        go.transform.SetParent(canvasRect, false);
        var text = go.AddComponent<Text>();
        if (hud == null) hud = FindAnyObjectByType<GameHud>();
        text.font = hud != null && hud.displayFont != null ? hud.displayFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = Mathf.RoundToInt(numberSize * (heavy ? 1.35f : 1f));
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = Mathf.RoundToInt(damage).ToString();
        text.color = heavy ? heavyNumberColor : numberColor;
        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, .75f);
        outline.effectDistance = new Vector2(2f, -2f);
        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        // canvasRect 的原點在畫面中間
        Vector2 start = local + new Vector2(Random.Range(-18f, 18f), 30f);
        rect.anchoredPosition = start;
        rect.sizeDelta = new Vector2(200f, 60f);
        numbers.Add((text, 0f, start, 1f));
    }

    // ───────── 手把震動 ─────────

    void TrackGamepadUse()
    {
        var pad = Gamepad.current;
        if (pad == null) return;
        if (pad.leftStick.ReadValue().sqrMagnitude > .04f || pad.dpad.ReadValue().sqrMagnitude > .04f ||
            pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed || pad.buttonNorth.isPressed ||
            pad.leftShoulder.isPressed || pad.rightShoulder.isPressed || pad.leftTrigger.isPressed || pad.rightTrigger.isPressed)
            lastPadUse = Time.unscaledTime;
    }

    void Rumble(Vector2 motors, float seconds)
    {
        if (!rumble || !InFightOrJustEnded()) return;
        var pad = Gamepad.current;
        if (pad == null || Time.unscaledTime - lastPadUse > 15f) return;
        pad.SetMotorSpeeds(Mathf.Clamp01(motors.x), Mathf.Clamp01(motors.y));
        rumbling = true;
        rumbleEnd = Mathf.Max(rumbleEnd, Time.unscaledTime + seconds);
    }

    // Boss 倒下的那一下 IsWinning 已經是 true，也要能震
    bool InFightOrJustEnded() => flow != null && flow.State == GameFlowState.Battle;

    void StopRumble()
    {
        if (!rumbling) return;
        rumbling = false;
        Gamepad.current?.SetMotorSpeeds(0f, 0f);
    }
}
