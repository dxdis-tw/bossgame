using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 二階段轉場的過場演出（12-06 A）。使用者給的參考：《血源詛咒》Ludwig 的二階段轉場（YouTube MPXPSX93sFY 的 2:21～3:10）。
/// 只借參考影片的「鏡頭語言」（暗場、光先來、特寫、舉劍、回到戰鬥馬上出招），角色、劍、圖都是我們自己的：
///   1. 一進轉場：上下黑邊滑進來、場景暗下來、玩家不能動（像過場動畫）
///   2. Boss 趴平後停一下：插在地上的劍先亮起月光（光柱、光點飄向 Boss），月光慢慢照到 Boss 身上
///   3. 特寫插畫「倒地睜眼」（Codex 畫：Resources/DuelTrial/CutinAwaken.png）
///   4. Boss 爬起來、瞬移、拔劍（都是 D 的動畫，不動）；劍離開石頭時月光爆開、場景亮一點
///   5. 劍舉到最高時特寫插畫「舉劍敬禮」（CutinOath.png）
///   6. D 的鏡頭拉回戰鬥畫面時：黑邊退掉、場景變亮、玩家恢復操作 → 約 1 秒後月光大斬出手（照樣可以彈、躲、打碎）
///
/// 掛在 D 的「Sword awakening」物件上（跟 DuelAwakeningFx、DuelMoonlight 同一個），
/// 轉場結束 D 刪掉那個物件時，這裡也一起刪掉（OnDestroy 會解鎖玩家、把 Boss 的顏色還原、刪掉這裡建的東西）。
///
/// 時間：D 的動畫是照經過的時間換格。BossController 的轉場用 AwakeningClock／SaluteClock 換算時間，
///   讓動畫在兩個地方停格（插特寫）；其他段落的時間都不變。
/// 圖層：暗場畫在背景（≤ 2）和 Boss（5）之間的 3，所以 Boss、劍、D 的月光不會被蓋暗；Boss 自己用顏色變暗（DuelSwordRig.SetBodyColors）。
///   月光用 D 的疊加材質 MoonlightCut（顏色越疊越亮）畫在 8、9。玩家（10）不會變暗，但鏡頭拉近時通常不在畫面裡。
///   黑邊、特寫是蓋在螢幕上的畫布（D 的 HUD 是 0，這裡 1；D 的打擊回饋 50、勝利舞 100 還是在最上面）。
///   畫布放在場景最上層（Unity 手冊：Screen Space Overlay 的畫布要放最上層，不然可能畫不出來），由這個元件負責刪。
/// 暫停：D 的暫停會關掉場上所有元件（包括這個），OnDisable 把畫布藏起來、OnEnable 再打開，所以暫停選單不會被蓋住。
/// 出錯：讀不到 D 的月光材質、圖時 Begin 會丟例外，BossController 接住後拿掉演出，轉場照 D 原本的時間跑（不會卡住）。
/// </summary>
[DefaultExecutionOrder(1000)]  // 在 D 移動鏡頭（DuelAwakeningFx.LateUpdate）之後才擺暗場，才不會慢一格
internal sealed class DuelCinematic : MonoBehaviour
{
    internal struct Settings
    {
        public bool lockPlayer, shortIntro;
        public float darkness;   // 場景最暗時的黑色不透明度（0～1）
        public float callTime;   // 趴平後，劍的月光照過來（停格）的秒數
        public float cutinTime;  // 每張特寫的秒數（含淡入淡出），0 = 不放
    }

    // First hold on the prone drawing, second hold on the raised blade.
    const float HoldAt = DuelSwordRig.RiseStartFrame / (float)DuelSwordRig.MotionFps, OathAt = 1.85f;
    const float FadeIn = .25f, FadeOut = .35f, BarSize = .11f;
    const float MinCutin = FadeIn + FadeOut + .2f;  // 特寫最短 0.8 秒（再短的話淡入淡出會疊在一起、對不上停格）
    const float ShadeCenter = .8f;  // 暗場圖中間的不透明度（邊緣是 1，所以邊緣更暗）
    static readonly Color NightTint = new Color(.34f, .36f, .46f);
    static readonly Color MoonTint = new Color(.62f, .82f, .86f);
    static readonly Color DrawnTint = new Color(.88f, .97f, .98f);
    static readonly Color MoonColor = new Color(.36f, .96f, .80f);  // 跟 D 的月光特效同一種青綠色

    Settings settings;
    DuelSwordRig rig;
    DuelAwakeningFx fx;
    DuelMoonlight moon;
    PlayerController lockedPlayer;
    Transform boss;
    Camera shot;
    Texture2D awakenArt, oathArt;
    Color actorColor = Color.white, gloveColor = Color.white;  // 過場前 Boss 身體、手套的顏色（結束時還原）
    float floorY, scale, begun, awakeRaw = -1f, saluteRaw = -1f, ignitedAt = -1f, endedAt = -1f;
    bool ready, tinted, chimed, finished;

    Canvas canvas;
    RectTransform topBar, bottomBar;
    RawImage cutin;
    SpriteRenderer dark, pillar, swordGlow, washGlow, bladeGlow, bloom;
    readonly SpriteRenderer[] motes = new SpriteRenderer[14];
    Sprite[] pillarFrames;
    readonly List<Object> owned = new List<Object>();  // 這裡用程式建的物件、材質、圖，刪掉時一起清

    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
    static float Remap(float raw, float at, float hold) => raw < at ? raw : raw < at + hold ? at : raw - hold;
    static Color Light(float strength) => new Color(MoonColor.r, MoonColor.g, MoonColor.b, strength);
    T Own<T>(T thing) where T : Object { owned.Add(thing); return thing; }

    /// <summary>每張特寫實際的秒數（含淡入淡出）：0 = 不放；太短的會拉長到 MinCutin</summary>
    float CutinLength => settings.cutinTime <= 0f ? 0f : Mathf.Max(settings.cutinTime, MinCutin);

    float ProneHold => settings.shortIntro ? 0f : settings.callTime + (awakenArt ? CutinLength - FadeOut : 0f);
    float OathHold => oathArt ? CutinLength - FadeIn - FadeOut : 0f;
    public float ShotHoldTime => ProneHold + OathHold;

    public void Begin(DuelSwordRig sword, DuelAwakeningFx awakening, SpriteRenderer actor, Transform player, float floor, Settings s)
    {
        rig = sword;
        fx = awakening;
        settings = s;
        floorY = floor;
        boss = actor.transform;
        scale = Mathf.Abs(boss.lossyScale.y);
        shot = Camera.main;
        begun = Time.time;
        if (CutinLength > 0f)
        {
            if (!s.shortIntro) awakenArt = Resources.Load<Texture2D>("DuelTrial/CutinAwaken");
            oathArt = Resources.Load<Texture2D>("DuelTrial/CutinOath");
        }
        // 先把畫面上的東西都建好（出錯會丟例外，這時還沒鎖玩家、還沒改 Boss 的顏色），最後才鎖玩家
        BuildWorldLayers(actor);
        BuildCanvas();
        (actorColor, gloveColor) = rig.BodyColors;
        ready = true;
        if (s.lockPlayer && player != null)
        {
            lockedPlayer = player.GetComponent<PlayerController>();
            if (lockedPlayer != null) lockedPlayer.LockForCinematic(this);
        }
        LateUpdate();
    }

    /// <summary>D 的爬起來動畫用的時間：趴平（HoldAt）後停「月光照過來＋特寫」那麼久，之後接著播</summary>
    public float AwakeningClock(float raw)
    {
        awakeRaw = Mathf.Max(awakeRaw, raw);
        return Remap(raw, HoldAt, ProneHold);
    }

    /// <summary>D 的舉劍動畫（月光大斬）用的時間：劍舉到最高（OathAt）時停在特寫那麼久</summary>
    public float SaluteClock(float raw)
    {
        saluteRaw = Mathf.Max(saluteRaw, raw);
        return Remap(raw, OathAt, OathHold);
    }

    void LateUpdate()
    {
        if (!ready || finished || rig == null) return;
        float now = Time.time;
        if (moon == null) moon = GetComponent<DuelMoonlight>();
        // 劍離開石頭（D 的 Release）→ 月光爆開
        if (ignitedAt < 0f && fx != null && fx.Current >= DuelAwakeningFx.Beat.Release) ignitedAt = now;
        // D 的鏡頭開始拉回戰鬥畫面（月光大斬出手前約 1 秒）→ 收掉過場、玩家恢復操作
        if (endedAt < 0f && ((moon != null && moon.CounterplayOpen) || (fx != null && fx.Current == DuelAwakeningFx.Beat.Return)))
        {
            endedAt = now;
            Unlock();
        }

        float keep = endedAt < 0f ? 1f : 1f - Ease((now - endedAt) / .55f);  // 收掉過場時 1 → 0
        float since = ignitedAt < 0f ? -1f : now - ignitedAt;                 // 拔出來之後幾秒（還沒 = -1）
        float t = now - begun;
        float r = settings.shortIntro ? Mathf.Min(t + .5f, HoldAt + settings.callTime) : Mathf.Max(0f, awakeRaw);
        float call = Ease(Mathf.InverseLerp(.55f, HoldAt + settings.callTime, r));         // 插著的劍亮起來
        float wash = Ease(Mathf.InverseLerp(HoldAt - .1f, HoldAt + settings.callTime, r));  // 月光照到 Boss
        if (!chimed && r >= .9f) { chimed = true; rig.Ring(.42f); }  // 劍在呼喚（D 的劍鳴聲）

        // 1. 黑邊
        float bars = Ease(t / .6f) * keep;
        topBar.anchorMin = new Vector2(0f, 1f - BarSize * bars);
        bottomBar.anchorMax = new Vector2(1f, BarSize * bars);

        // 2. 暗場（跟著鏡頭；拔出來後亮一點）
        float darkness = settings.darkness * Ease(t / 1f) * keep;
        if (since >= 0f) darkness *= Mathf.Lerp(1f, .8f, Ease(since / .5f));
        if (shot != null)
        {
            float height = shot.orthographicSize * 2.5f;
            Place(dark, shot.transform.position, new Vector2(height * shot.aspect, height), new Color(0f, 0f, 0f, darkness / ShadeCenter));
        }

        // 3. Boss 的顏色：跟著暗下來 → 月光照到變青白 → 拔劍後更亮；收掉過場時還原
        float night = settings.darkness > 0f ? Mathf.Clamp01(darkness / settings.darkness) : 0f;
        Color lit = Color.Lerp(NightTint, MoonTint, wash);
        if (since >= 0f) lit = Color.Lerp(lit, DrawnTint, Ease(since / .4f));
        Color light = Color.Lerp(Color.white, lit, night);
        rig.SetBodyColors(actorColor * light, gloveColor * light);
        tinted = true;

        // 4. 插在地上的劍的月光：光柱＋柔光（拔出來那一下爆開，然後消失）
        float burst = since < 0f ? 1f : (1f + .9f * (1f - Ease(since / .12f))) * (1f - Ease(since / .55f));
        float swordLight = call * burst * keep;
        float pulse = .9f + .1f * Mathf.Sin(t * 5.3f);
        Vector3 hilt = rig.plantedGrip;
        pillar.sprite = pillarFrames[(int)(t * 9f) % pillarFrames.Length];
        float pillarHeight = scale * Mathf.Lerp(1.3f, 3.6f, call) * (since < 0f ? 1f : 1f + .5f * Ease(since / .3f));
        Place(pillar, new Vector3(hilt.x, floorY - .04f * scale), Vector2.one * pillarHeight, Light(.85f * swordLight * pulse));
        Place(swordGlow, hilt, Vector2.one * (scale * Mathf.Lerp(1.2f, 3.4f, call)), Light(.5f * swordLight * pulse));

        // 5. 照在 Boss 身上的月光（跟著 Boss）
        Vector3 body = new Vector3(boss.position.x, floorY + .6f * scale);
        float onBoss = wash * (since < 0f ? 1f : Mathf.Lerp(1f, .6f, Ease(since / .6f))) * keep;
        Place(washGlow, body, Vector2.one * (scale * 3.2f), Light(.26f * onBoss));

        // 6. 拔出來的劍：爆開的閃光、劍身的光；舉劍時越來越亮
        if (since >= 0f && rig.InHand)
        {
            Vector3 hand = rig.Hand, tip = rig.Tip;
            float gather = Ease(Mathf.InverseLerp(.4f, OathAt, saluteRaw));
            float bladeLight = (Mathf.Lerp(.55f, .28f, Ease((since - .15f) / 1f)) * Ease(since / .15f) + .35f * gather) * keep;
            Place(bladeGlow, (hand + tip) * .5f, Vector2.one * (Vector3.Distance(hand, tip) * 1.5f + .8f * scale), Light(bladeLight));
            float screen = shot != null ? shot.orthographicSize * 2f * shot.aspect * 2.2f : 20f;
            Place(bloom, hand, Vector2.one * screen, Light(.31f * (1f - Ease(since / .6f)) * keep));
        }
        else bladeGlow.enabled = bloom.enabled = false;

        // 7. 光點：拔劍前從劍飄向 Boss；拔出來那一下往外爆開
        UpdateMotes(t, since, call, keep, hilt, body);

        // 8. 特寫
        UpdateCutin();

        if (endedAt >= 0f && keep <= 0f) Finish();
    }

    void UpdateMotes(float t, float since, float call, float keep, Vector3 from, Vector3 to)
    {
        for (int i = 0; i < motes.Length; i++)
        {
            var sr = motes[i];
            float seed = i * .618034f % 1f;
            if (since < 0f)
            {
                // 一顆接一顆從劍飄向 Boss，中間往上拱
                const float Period = 1.8f;
                float u = (t / Period + i / (float)motes.Length) % 1f;
                Vector3 p = Vector3.Lerp(from, to, u) + new Vector3(0f, (Mathf.Sin(u * Mathf.PI) * .55f + (seed - .5f) * .5f) * scale);
                Place(sr, p, Vector2.one * (scale * (.14f + .08f * seed)), Light(.8f * call * keep * Mathf.Sin(u * Mathf.PI)));
            }
            else
            {
                // 拔出來那一下往外爆開（黃金角平均散開）
                float u = since / .7f;
                if (u >= 1f || !rig.InHand) { sr.enabled = false; continue; }
                float angle = i * 2.39996f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * .7f + .3f);
                Vector3 p = rig.Hand + direction * (Ease(u) * (1f + 1.4f * seed) * scale);
                Place(sr, p, Vector2.one * (scale * (.18f + .1f * seed) * (1f - .4f * u)), Light(.9f * (1f - u) * keep));
            }
        }
    }

    void UpdateCutin()
    {
        if (cutin == null) return;
        float length = CutinLength;
        float awaken = awakeRaw - (HoldAt + settings.callTime);  // 特寫 1：趴平停格的後半段
        float oath = saluteRaw - (OathAt - FadeIn);              // 特寫 2：劍舉到最高
        if (awakenArt && awakeRaw >= 0f && awaken >= 0f && awaken < length) ShowCutin(awakenArt, awaken, length, -1f);
        else if (oathArt && saluteRaw >= 0f && oath >= 0f && oath < length) ShowCutin(oathArt, oath, length, 1f);
        else cutin.enabled = false;
    }

    void ShowCutin(Texture2D art, float t, float length, float drift)
    {
        float alpha = Mathf.Min(Ease(t / FadeIn), Ease((length - t) / FadeOut));
        cutin.enabled = alpha > .003f;
        if (!cutin.enabled) return;
        cutin.texture = art;
        cutin.color = new Color(1f, 1f, 1f, alpha);
        // 只露出黑邊中間那一條（圖的上下各切掉一點），並且慢慢推近、往旁邊飄一點
        Rect panel = cutin.rectTransform.rect;
        float panelAspect = panel.width / Mathf.Max(1f, panel.height);
        float artAspect = art.width / (float)art.height;
        float w = 1f, h = 1f;
        if (panelAspect > artAspect) h = artAspect / panelAspect;
        else w = panelAspect / artAspect;
        float progress = t / length;
        float zoom = Mathf.Lerp(1.03f, 1.09f, progress);
        w /= zoom;
        h /= zoom;
        float x = .5f + drift * .012f * (progress - .5f);
        cutin.uvRect = new Rect(x - w * .5f, .5f - h * .5f, w, h);
    }

    void Unlock()
    {
        if (lockedPlayer != null) lockedPlayer.UnlockCinematic(this);
        lockedPlayer = null;
    }

    void RestoreColors()
    {
        if (!tinted || rig == null) return;
        tinted = false;
        rig.SetBodyColors(actorColor, gloveColor);
    }

    /// <summary>過場收完：關掉這裡畫的東西（D 的月光大斬還在播，物件等轉場結束 D 再刪）</summary>
    void Finish()
    {
        finished = true;
        Unlock();
        RestoreColors();
        if (canvas) Destroy(canvas.gameObject);
        canvas = null;
        cutin = null;
        dark.enabled = pillar.enabled = swordGlow.enabled = washGlow.enabled = bladeGlow.enabled = bloom.enabled = false;
        foreach (var mote in motes) mote.enabled = false;
    }

    // D 的暫停會關掉這個元件、繼續時再打開；場地被關掉（回標題、重來）時也會先關掉
    void OnEnable() { if (canvas) canvas.enabled = true; }
    void OnDisable() { if (canvas) canvas.enabled = false; }

    void OnDestroy()
    {
        Unlock();
        RestoreColors();
        foreach (var thing in owned) if (thing) Destroy(thing);
    }

    // ───── 建立畫面上的東西 ─────

    void BuildWorldLayers(SpriteRenderer actor)
    {
        // D 的月光材質和圖（DuelMoonlight 也用同一套）。讀不到就丟例外：BossController 會拿掉演出，轉場照 D 原本的跑
        var additive = Resources.Load<Shader>("DuelTrial/MoonlightCut");
        var aura = Resources.Load<Texture2D>("DuelTrial/MoonBladeAura");
        var moteSheet = Resources.Load<Texture2D>("DuelTrial/MoonMotes");
        if (additive == null || aura == null || moteSheet == null)
            throw new MissingReferenceException("過場演出讀不到 Resources/DuelTrial 的 MoonlightCut、MoonBladeAura 或 MoonMotes");

        int layer = actor.sortingLayerID;
        // 暗場是半透明的黑色：用 URP 的 Sprite-Unlit-Default（不要用舊的 Sprites/Default，見 CLAUDE.md「踩過的坑」）
        var unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (unlit == null) unlit = Shader.Find("Sprites/Default");
        dark = Layer("Cinematic darkness", MakeSprite(ShadeTexture()), Own(new Material(unlit)), layer, 3);
        // 月光：D 的疊加材質（顏色越疊越亮）。同一張圖的共用一個材質，不同圖的分開
        var glow = MakeSprite(GlowTexture());
        var glowMaterial = Own(new Material(additive));
        // Backlight silhouettes so the withdrawing hand and planted foot stay readable at the socket.
        int behindBoss = actor.sortingOrder - 1;
        swordGlow = Layer("Cinematic sword moonlight", glow, glowMaterial, layer, behindBoss);
        washGlow = Layer("Cinematic moonlight on boss", glow, glowMaterial, layer, behindBoss);
        bladeGlow = Layer("Cinematic drawn blade", glow, glowMaterial, layer, 8);
        bloom = Layer("Cinematic moonlight bloom", glow, glowMaterial, layer, behindBoss);
        pillarFrames = Slice(aura, 4, 1, new Vector2(.5f, .05f));
        pillar = Layer("Cinematic moonlight pillar", pillarFrames[0], Own(new Material(additive)), layer, behindBoss);
        var moteSprites = Slice(moteSheet, 2, 2, Vector2.one * .5f);
        var moteMaterial = Own(new Material(additive));
        for (int i = 0; i < motes.Length; i++)
            motes[i] = Layer("Cinematic mote " + i, moteSprites[i % moteSprites.Length], moteMaterial, layer, 9);
    }

    void BuildCanvas()
    {
        // 放在場景最上層（不掛在 Boss 底下），由這個元件刪（Finish、OnDestroy）
        var go = Own(new GameObject("Phase-two cinematic (A)", typeof(RectTransform), typeof(Canvas)));
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1;  // D 的 HUD（0）之上；D 的打擊回饋（50）、勝利舞（100）之下
        canvas.enabled = isActiveAndEnabled;
        cutin = Panel<RawImage>("Close-up", go.transform, new Vector2(0f, BarSize), new Vector2(1f, 1f - BarSize));
        cutin.enabled = false;
        var top = Panel<Image>("Letterbox top", go.transform, new Vector2(0f, 1f), Vector2.one);
        var bottom = Panel<Image>("Letterbox bottom", go.transform, Vector2.zero, new Vector2(1f, 0f));
        top.color = bottom.color = Color.black;
        topBar = top.rectTransform;
        bottomBar = bottom.rectTransform;
    }

    static T Panel<T>(string label, Transform parent, Vector2 min, Vector2 max) where T : Graphic
    {
        var go = new GameObject(label, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var graphic = go.AddComponent<T>();
        graphic.raycastTarget = false;  // 不擋滑鼠
        var rect = graphic.rectTransform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return graphic;
    }

    SpriteRenderer Layer(string label, Sprite sprite, Material material, int layer, int order)
    {
        var go = Own(new GameObject(label));
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = material;
        sr.sortingLayerID = layer;
        sr.sortingOrder = order;
        sr.enabled = false;
        return sr;
    }

    /// <summary>擺到世界座標的位置；size 是圖原本大小的倍數（這裡的圖都是 1 單位高）。顏色透明度太低就關掉</summary>
    void Place(SpriteRenderer sr, Vector3 position, Vector2 size, Color color)
    {
        sr.enabled = color.a > .003f;
        if (!sr.enabled) return;
        Vector3 parent = transform.lossyScale;  // 掛在 Boss 底下，要扣掉 Boss 的縮放
        sr.transform.SetPositionAndRotation(new Vector3(position.x, position.y, transform.position.z), Quaternion.identity);
        sr.transform.localScale = new Vector3(size.x / parent.x, size.y / parent.y, 1f);
        sr.color = color;
    }

    Sprite[] Slice(Texture2D texture, int columns, int rows, Vector2 pivot)
    {
        int w = texture.width / columns, h = texture.height / rows;
        var frames = new Sprite[columns * rows];
        for (int i = 0; i < frames.Length; i++)
            frames[i] = Own(Sprite.Create(texture, new Rect(i % columns * w, (rows - 1 - i / columns) * h, w, h), pivot, h, 0, SpriteMeshType.FullRect));
        return frames;
    }

    Sprite MakeSprite(Texture2D texture) =>
        Own(Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, texture.height, 0, SpriteMeshType.FullRect));

    /// <summary>柔光圓：中間最亮、往外淡到 0（疊加材質只看 RGB）</summary>
    Texture2D GlowTexture()
    {
        const int N = 128;
        var texture = Own(new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "Cinematic glow", wrapMode = TextureWrapMode.Clamp });
        var pixels = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + .5f) / N * 2f - 1f, dy = (y + .5f) / N * 2f - 1f;
                float f = Ease(1f - Mathf.Sqrt(dx * dx + dy * dy));
                byte v = (byte)(f * f * 255f);
                pixels[y * N + x] = new Color32(v, v, v, v);
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    /// <summary>暗場：黑色，中間不透明度 ShadeCenter、越往邊緣越暗（像鏡頭暗角）</summary>
    Texture2D ShadeTexture()
    {
        const int N = 128;
        var texture = Own(new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "Cinematic shade", wrapMode = TextureWrapMode.Clamp });
        var pixels = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + .5f) / N * 2f - 1f, dy = (y + .5f) / N * 2f - 1f;
                float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.45f, 1.05f, Mathf.Sqrt(dx * dx + dy * dy)));
                pixels[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Lerp(ShadeCenter, 1f, edge) * 255f));
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }
}
