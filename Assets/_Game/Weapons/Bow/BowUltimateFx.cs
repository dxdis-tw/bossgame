using UnityEngine;

/// <summary>
/// 弓的大招「幻想崩壞箭」（A，12-03）用的特效。
/// 圖是事先做好的 PNG（Resources/BowUltimate，用 Weapons/Bow/Tools~/build_ultimate_art.ps1 產生），聲音用程式產生。
///
/// 兩種用法：
///   1. 靜態工具（BowUltimateFx.Xxx）：共用材質、圖、程式產生的聲音、各種特效「生一個出來」
///   2. 每個特效物件身上掛一個 BowUltimateFx 元件：自己放大縮小、變色淡掉、移動，時間到就刪掉自己
///
/// 螺旋劍（SwordFrame）：照使用者 12-03 給的參考圖畫——銀色螺旋劍身、米金色護手（兩翼往劍尖彎、藍色鑲嵌）、
///   深藍握把加金箍、金色柄頭鑲藍寶石。8 張螺旋紋位置不同的圖，輪流換就像劍在旋轉。
///
/// 注意：
///   - 材質：SpriteRenderer 用 URP 的 Sprite-Unlit-Default、拖尾用 Sprites/Default（都不受 2D 光影響）。
///     SpriteRenderer 不要用 Sprites/Default：連在一起畫時會沿用前一個的圖（12-03 螺旋劍全黑的原因，見「共用材質」）
///   - 這個專案沒有「相加混合」的 shader，發光都是一般的半透明疊上去
///   - 時間用 Time.deltaTime：遊戲暫停、D 的頓幀（打中 Boss 時時間變慢一下）時特效也跟著停，看起來比較有力
///   - 特效掛在呼叫的人給的 parent 底下（Main 的戰鬥場地），重來、回標題時會跟著被刪掉
///   - 聲音：有 D 的 SoundManager（Main、Test_D）就交給它播（吃玩家設定的音量），沒有（Test_A）就自己播
///   - 圖第一次用時才讀、聲音第一次用時才做，會卡一下，所以 BowUltimate.Start 先呼叫 WarmUp 準備好
/// </summary>
public class BowUltimateFx : MonoBehaviour
{
    // ───────────── 每個特效物件自己的動畫 ─────────────

    SpriteRenderer sr;
    float duration = 0.3f;
    float age;
    Vector3 scaleFrom = Vector3.one, scaleTo = Vector3.one;
    Color colorFrom = Color.white, colorTo = Color.clear;
    float scaleEase = 1f;   // 1 = 等速變大；越大越「一開始變很快、後面變慢」（爆炸擴散的感覺）
    Vector2 velocity;
    float drag;
    float gravity;
    bool faceVelocity;
    float spin;

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        float t = Mathf.Clamp01(age / duration);

        float st = 1f - Mathf.Pow(1f - t, scaleEase);
        transform.localScale = Vector3.LerpUnclamped(scaleFrom, scaleTo, st);
        if (sr != null) sr.color = Color.Lerp(colorFrom, colorTo, t);

        if (velocity != Vector2.zero || gravity != 0f)
        {
            if (drag > 0f) velocity *= 1f / (1f + drag * dt);
            velocity.y -= gravity * dt;
            transform.position += (Vector3)(velocity * dt);
            if (faceVelocity) FaceVelocity();
        }
        if (spin != 0f) transform.Rotate(0f, 0f, spin * dt);

        if (age >= duration) Destroy(gameObject);
    }

    void FaceVelocity()
    {
        if (velocity.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
    }

    /// <summary>讓特效移動：初速、空氣阻力、往下的加速度、要不要朝著飛的方向轉（火花用）</summary>
    public BowUltimateFx Move(Vector2 startVelocity, float airDrag = 0f, float fallAcceleration = 0f, bool turnToVelocity = false)
    {
        velocity = startVelocity;
        drag = airDrag;
        gravity = fallAcceleration;
        faceVelocity = turnToVelocity;
        if (faceVelocity) FaceVelocity();
        return this;
    }

    /// <summary>變大的快慢：1 = 等速，越大越「一開始很快、後面變慢」</summary>
    public BowUltimateFx Ease(float power)
    {
        scaleEase = Mathf.Max(0.01f, power);
        return this;
    }

    /// <summary>每秒轉幾度</summary>
    public BowUltimateFx Spin(float degreesPerSecond)
    {
        spin = degreesPerSecond;
        return this;
    }

    /// <summary>設定角度（度，0 = 朝右）</summary>
    public BowUltimateFx Angle(float degrees)
    {
        transform.rotation = Quaternion.Euler(0f, 0f, degrees);
        return this;
    }

    // ───────────── 生特效 ─────────────

    /// <summary>生一個會自己變化、時間到自己消失的特效（顏色和大小從 From 變到 To）</summary>
    public static BowUltimateFx Spawn(string name, Sprite sprite, Transform parent, Vector3 position, int order,
                                      Color colorFrom, Color colorTo, Vector3 scaleFrom, Vector3 scaleTo, float duration)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scaleFrom;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = SpriteMaterial;
        renderer.sortingOrder = order;
        renderer.color = colorFrom;
        var fx = go.AddComponent<BowUltimateFx>();
        fx.sr = renderer;
        fx.duration = Mathf.Max(0.01f, duration);
        fx.scaleFrom = scaleFrom;
        fx.scaleTo = scaleTo;
        fx.colorFrom = colorFrom;
        fx.colorTo = colorTo;
        return fx;
    }

    /// <summary>一團光：從小變大、淡掉</summary>
    public static BowUltimateFx Flash(Transform parent, Vector3 center, float fromSize, float toSize, Color color, int order, float duration)
    {
        return Spawn("Flash（光）", GlowSprite, parent, center, order, color, WithAlpha(color, 0f),
                     Vector3.one * fromSize, Vector3.one * toSize, duration).Ease(2.5f);
    }

    /// <summary>一圈往外擴散的光環</summary>
    public static BowUltimateFx Ring(Transform parent, Vector3 center, float fromSize, float toSize, Color color, int order, float duration)
    {
        return Spawn("Ring（光環）", RingSprite, parent, center, order, color, WithAlpha(color, 0f),
                     Vector3.one * fromSize, Vector3.one * toSize, duration).Ease(3f);
    }

    /// <summary>
    /// 噴火花。coneDegrees = 噴的範圍（360 = 四面八方），coneDirection = 往哪邊噴（度，0 = 右、180 = 左）
    /// </summary>
    public static void Sparks(Transform parent, Vector3 center, int count, float speedMin, float speedMax, Color color,
                              int order, float life, float size, float fallAcceleration = 4f,
                              float coneDegrees = 360f, float coneDirection = 0f)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (coneDirection + Random.Range(-coneDegrees * 0.5f, coneDegrees * 0.5f)) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float s = size * Random.Range(0.7f, 1.3f);
            Spawn("Spark（火花）", SparkSprite, parent, center, order, color, WithAlpha(color, 0f),
                  new Vector3(s, s, 1f), new Vector3(s * 0.3f, s * 0.3f, 1f), life * Random.Range(0.6f, 1.2f))
                .Move(dir * Random.Range(speedMin, speedMax), 3f, fallAcceleration, true);
        }
    }

    /// <summary>
    /// 幻想崩壞的爆炸：白熱的中心、外圍的藍光、兩圈衝擊環、火花、煙。radius = 爆炸半徑（單位）
    /// </summary>
    public static void Explosion(Transform parent, Vector3 center, float radius, Color color, int order)
    {
        float d = radius * 2f;
        Color bright = Color.Lerp(color, Color.white, 0.5f);

        // 煙：灰藍色的團往上飄、慢慢散開
        for (int i = 0; i < 8; i++)
        {
            Vector3 p = center + (Vector3)(Random.insideUnitCircle * radius * 0.4f);
            Spawn("Smoke（煙）", GlowSprite, parent, p, order - 1,
                  new Color(0.72f, 0.8f, 0.88f, 0.4f), new Color(0.55f, 0.6f, 0.66f, 0f),
                  Vector3.one * radius * 0.5f, Vector3.one * radius * 1.1f, Random.Range(0.6f, 0.9f))
                .Move(new Vector2(Random.Range(-1f, 1f), Random.Range(0.6f, 1.6f)), 1.5f);
        }

        Flash(parent, center, d * 0.4f, d * 1.6f, WithAlpha(color, 0.75f), order + 1, 0.55f);   // 外圍的藍光
        Ring(parent, center, d * 0.1f, d * 1.5f, WithAlpha(color, 0.8f), order + 2, 0.5f);      // 慢的那圈
        Ring(parent, center, d * 0.15f, d * 1.15f, WithAlpha(Color.white, 0.95f), order + 2, 0.3f); // 快的那圈
        Flash(parent, center, d * 0.2f, d * 1.25f, Color.white, order + 3, 0.35f);              // 白熱的中心
        Sparks(parent, center, 36, 6f, 16f, bright, order + 4, 0.55f, 0.6f, 6f);
    }

    /// <summary>整個畫面閃白一下（alpha = 最亮時多白，0 = 不閃）</summary>
    public static void ScreenFlash(Transform parent, float alpha, float duration)
    {
        if (alpha <= 0f) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        float height = cam.orthographic ? cam.orthographicSize * 2f : 20f;
        float width = height * cam.aspect;
        Vector3 position = cam.transform.position;
        position.z = 0f;
        // 比畫面大一點，鏡頭震動、推近時也蓋得住
        Vector3 size = new Vector3(width * 1.4f, height * 1.4f, 1f);
        Spawn("Screen Flash（閃白）", WhiteSprite, parent, position, 60,
              WithAlpha(Color.white, alpha), WithAlpha(Color.white, 0f), size, size, duration);
    }

    // ───────────── 固定不動的零件（由呼叫的人自己控制）─────────────

    /// <summary>在 parent 底下建一個 SpriteRenderer（用 SpriteMaterial）</summary>
    public static SpriteRenderer MakeChildRenderer(string name, Sprite sprite, Transform parent, int sortingLayerID, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = SpriteMaterial;
        renderer.sortingLayerID = sortingLayerID;
        renderer.sortingOrder = order;
        return renderer;
    }

    /// <summary>在 parent 底下建一條拖尾（越後面越細、越透明；靠近箭的地方偏白）</summary>
    public static TrailRenderer MakeTrail(string name, Transform parent, Vector3 localPosition, float time, float width, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        var trail = go.AddComponent<TrailRenderer>();
        trail.time = time;
        trail.minVertexDistance = 0.03f;
        trail.widthMultiplier = width;
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.Lerp(color, Color.white, 0.6f), 0f), new GradientColorKey(color, 0.35f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;
        trail.numCapVertices = 2;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.sharedMaterial = TrailMaterial;
        trail.sortingOrder = order;
        trail.Clear();  // 從現在的位置開始畫，不要從原點拉一條線過來
        return trail;
    }

    /// <summary>拖尾不再畫新的，留在原地慢慢淡掉（不然箭一消失整條拖尾會跟著不見）</summary>
    public static void LeaveTrailBehind(TrailRenderer trail, Transform newParent)
    {
        if (trail == null) return;
        trail.emitting = false;
        trail.transform.SetParent(newParent, true);
        Destroy(trail.gameObject, trail.time + 0.1f);
    }

    public static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    // ───────────── 先準備好 ─────────────

    /// <summary>先把圖和聲音都準備好（第一次用時才讀、才做會卡一下）。BowUltimate.Start 呼叫</summary>
    public static void WarmUp()
    {
        for (int i = 0; i < SwordFrameCount; i++) SwordFrame(i);
        _ = SwordOutline;
        _ = GlowSprite;
        _ = RingSprite;
        _ = SparkSprite;
        _ = WhiteSprite;
        _ = BoomClip;
        _ = ShotClip;
        _ = CrackClip;
        _ = ChargeClip;
    }

    /// <summary>
    /// 程式做的東西（材質、聲音）標記成「不要自動清掉」（也不會存進場景）：專案關掉了 Domain Reload，
    /// static 會留到下一次 Play，不標記的話 Unity 停止 Play 時可能把它們當成沒在用的東西清掉
    /// </summary>
    static T Keep<T>(T obj) where T : Object
    {
        if (obj != null) obj.hideFlags = HideFlags.DontSave;
        return obj;
    }

    // ───────────── 共用材質 ─────────────
    // 12-03 第六輪查出螺旋劍「全黑」的真正原因：以前所有特效共用一個舊版內建的 Sprites/Default 材質，
    // 這個專案（Unity 6＋URP、SRP Batcher 開著）裡，用它的 SpriteRenderer 如果畫的順序連在一起，
    // 後面的會沿用前一個的圖：螺旋劍畫成描邊的圖（黑色剪影）、光暈畫成光環的圖、火花畫成描邊或別的圖。
    // → SpriteRenderer 改用 URP 自己的 Sprite-Unlit-Default（遊戲其他 sprite 用的同一套，每張 sprite 的圖和顏色都會正確帶入）。
    //   拖尾（TrailRenderer）沒有圖，照舊用 Sprites/Default（C 的子彈拖尾也這樣用）。

    static Material spriteMaterial, trailMaterial;

    /// <summary>
    /// 特效的 SpriteRenderer 用的材質：URP 的 Sprite-Unlit-Default（不受 2D 光影響、支援 SpriteRenderer 的顏色）。
    /// 出 Build 一定有：Assets/Settings/Renderer2D.asset 的 Default Unlit Material 就是用這個 shader
    /// </summary>
    public static Material SpriteMaterial
    {
        get
        {
            if (spriteMaterial != null) return spriteMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
            {
                Debug.LogWarning("[弓的大招] 找不到 URP 的 Sprite-Unlit-Default shader，改用 Sprites/Default（螺旋劍可能會畫錯圖）");
                return TrailMaterial;
            }
            spriteMaterial = Keep(new Material(shader) { name = "BowUltimateFx Sprite（Sprite-Unlit-Default）" });
            return spriteMaterial;
        }
    }

    /// <summary>拖尾（TrailRenderer）用的材質：Sprites/Default（出 Build 一定有、不受 2D 光影響、支援頂點顏色）</summary>
    public static Material TrailMaterial
    {
        get
        {
            if (trailMaterial != null) return trailMaterial;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogWarning("[弓的大招] 找不到 Sprites/Default shader，拖尾可能看不到");
                return null;
            }
            trailMaterial = Keep(new Material(shader) { name = "BowUltimateFx Trail（Sprites/Default）" });
            return trailMaterial;
        }
    }

    // ───────────── 圖：Resources/BowUltimate 裡的 PNG ─────────────
    // 12-03 第五輪以前這些圖是遊戲執行時用程式畫的（new Texture2D + Sprite.Create）。第五輪以為「畫錯圖」是這個造成的，
    // 改成事先做成 PNG 匯入（跟角色圖一樣），結果不是（真正原因是材質，見上面「共用材質」）。
    // PNG 還是保留：不用每次 Play 現做、Unity 會自己管理（停止 Play 時被卸載，用到時會從檔案再讀回來）。
    // PNG 用 Weapons/Bow/Tools~/build_ultimate_art.ps1 產生（螺旋劍的畫法都在那裡；要改劍的樣子就改腳本重跑）。

    const string ArtFolder = "BowUltimate/";   // Assets/_Game/Weapons/Bow/Resources/BowUltimate/

    static Sprite glowSprite, ringSprite, sparkSprite, whiteSprite, swordOutline;
    static readonly Sprite[] swordFrames = new Sprite[SwordFrameCount];

    /// <summary>讀 Resources/BowUltimate/file.png（讀過就記住；被卸載了就再讀一次）</summary>
    static Sprite LoadArt(ref Sprite cache, string file)
    {
        if (cache == null)
        {
            cache = Resources.Load<Sprite>(ArtFolder + file);
            if (cache == null)
                Debug.LogWarning($"[弓的大招] 找不到圖：Resources/{ArtFolder}{file}.png（用 Weapons/Bow/Tools~/build_ultimate_art.ps1 產生）");
        }
        return cache;
    }

    /// <summary>圓形柔光，直徑 1 單位</summary>
    public static Sprite GlowSprite => LoadArt(ref glowSprite, "BowUlt_Glow");

    /// <summary>細圓環，直徑 1 單位</summary>
    public static Sprite RingSprite => LoadArt(ref ringSprite, "BowUlt_Ring");

    /// <summary>細長的光（火花、裂縫用），長 1 單位、高 0.25 單位，朝右</summary>
    public static Sprite SparkSprite => LoadArt(ref sparkSprite, "BowUlt_Spark");

    /// <summary>白色方塊，1 × 1 單位（閃白用）</summary>
    public static Sprite WhiteSprite => LoadArt(ref whiteSprite, "BowUlt_White");

    // ───────────── 螺旋劍 ─────────────

    /// <summary>螺旋劍有幾張「轉動」的圖（螺旋紋的位置不同，輪流換就像劍在旋轉）</summary>
    public const int SwordFrameCount = 8;

    /// <summary>
    /// 螺旋劍第 index 張圖（會自動繞回 0～7）。長 1 單位、高 0.25 單位，劍尖朝右（+x），pivot 在正中間。
    /// 左到右：金色柄頭（藍寶石）→ 深藍握把（三道金箍）→ 米金色護手（往劍尖彎的兩翼、藍色鑲嵌）→ 銀色螺旋劍身（一路變尖）
    /// </summary>
    public static Sprite SwordFrame(int index)
    {
        int i = ((index % SwordFrameCount) + SwordFrameCount) % SwordFrameCount;
        return LoadArt(ref swordFrames[i], "BowUlt_Sword_" + i);
    }

    /// <summary>
    /// 螺旋劍的深色描邊（8 張劍的外形疊起來往外擴 3 像素）。放在劍的正後面、大小跟劍一樣，
    /// 背景再亮（白光、亮的背景）劍的輪廓都看得清楚
    /// </summary>
    public static Sprite SwordOutline => LoadArt(ref swordOutline, "BowUlt_SwordOutline");

    /// <summary>劍尖在圖上的位置（-0.5 = 柄頭那端、0.5 = 圖的最右邊）：圖寬 400 像素，劍尖在第 398 像素（腳本的 BladeEnd）</summary>
    public const float SwordTipX = 398f / 400f - 0.5f;

    /// <summary>
    /// 螺旋劍後面的光暈顏色：深藍色。12-03 使用者說「光太亮，完全看不到螺旋劍」：原本是很亮的淡藍色，
    /// 跟銀色的劍身差不多亮，劍就融進光裡 → 改成深藍色，讓銀色的劍從暗底裡浮出來（像參考圖的黑底）
    /// </summary>
    public static readonly Color AuraColor = new Color(0.08f, 0.16f, 0.45f, 1f);

    // ───────────── 程式產生的聲音 ─────────────

    static AudioClip boomClip, shotClip, crackClip, chargeClip;

    static AudioClip BoomClip => boomClip != null ? boomClip : (boomClip = MakeSound("Bow Ult Boom", 1.1f, 130f, 30f, 0.75f, 1.8f, 0.9f, 11));
    static AudioClip ShotClip => shotClip != null ? shotClip : (shotClip = MakeSound("Bow Ult Shot", 0.35f, 520f, 140f, 0.45f, 2.5f, 0.35f, 23));
    static AudioClip CrackClip => crackClip != null ? crackClip : (crackClip = MakeSound("Bow Ult Crack", 0.3f, 900f, 2400f, 0.35f, 0.6f, 0f, 37));
    static AudioClip ChargeClip => chargeClip != null ? chargeClip : (chargeClip = MakeSound("Bow Ult Charge", 0.45f, 600f, 1500f, 0.2f, 0.8f, 0f, 41));

    /// <summary>爆炸的「轟」：低沉的隆隆聲＋開頭一下「啪」</summary>
    public static void PlayBoom(float volume = 1f) => PlaySound(BoomClip, volume);

    /// <summary>放箭的「咻—碰」</summary>
    public static void PlayShot(float volume = 0.8f) => PlaySound(ShotClip, volume);

    /// <summary>劍插進去、快要爆炸前，越來越高的嗡嗡聲</summary>
    public static void PlayCrack(float volume = 0.5f) => PlaySound(CrackClip, volume);

    /// <summary>劍出現時的「嗡」</summary>
    public static void PlayCharge(float volume = 0.45f) => PlaySound(ChargeClip, volume);

    static void PlaySound(AudioClip clip, float volume)
    {
        if (clip == null) return;
        if (SoundManager.Exists)
        {
            SoundManager.Play(clip, volume);   // D 的 SoundManager：會乘上玩家設定的音效音量
            return;
        }
        // 沒有 SoundManager（例如 Test_A）：自己播，播完刪掉
        var go = new GameObject("Bow Ultimate Sound（弓的大招聲音）");
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // 2D 聲音，不管離鏡頭多遠都一樣大聲
        source.volume = volume;
        source.clip = clip;
        source.Play();
        Destroy(go, clip.length + 0.1f);
    }

    /// <summary>
    /// 用程式做一段聲音（做法參考 C 的 BossBullet.GenerateSound）：頻率從 startFreq 滑到 endFreq 的音，
    /// 混一些低頻雜音（noise 0～1）、開頭可以加一下「啪」（crack），音量照 (1 - 進度)^decayPower 變小
    /// </summary>
    static AudioClip MakeSound(string name, float seconds, float startFreq, float endFreq, float noise, float decayPower, float crack, int seed)
    {
        const int rate = 44100;
        int count = Mathf.Max(1, Mathf.CeilToInt(seconds * rate));
        var data = new float[count];
        var random = new System.Random(seed);
        double phase = 0.0;
        float rumble = 0f;
        for (int i = 0; i < count; i++)
        {
            float p = i / (float)count;
            float freq = Mathf.Lerp(startFreq, endFreq, p);
            phase += 2.0 * System.Math.PI * freq / rate;
            float tone = (float)(System.Math.Sin(phase) + 0.45 * System.Math.Sin(phase * 2.01) + 0.2 * System.Math.Sin(phase * 3.7));
            float white = (float)(random.NextDouble() * 2.0 - 1.0);
            rumble += (white - rumble) * 0.12f;   // 把雜音變低沉（簡單的低通濾波）
            float sample = tone * (1f - noise) * 0.5f + rumble * noise * 2.2f;
            sample += white * crack * Mathf.Exp(-i / (rate * 0.025f));
            float attack = Mathf.Clamp01(i / (rate * 0.004f));
            float envelope = attack * Mathf.Pow(1f - p, decayPower);
            data[i] = Mathf.Clamp(sample * envelope, -1f, 1f);
        }
        var clip = AudioClip.Create(name, count, 1, rate, false);
        clip.SetData(data, 0);
        return Keep(clip);
    }
}
