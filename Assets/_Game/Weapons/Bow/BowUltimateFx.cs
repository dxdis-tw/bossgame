using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 弓的大招「幻想崩壞箭」（A，12-03；12-07 照使用者給的參考影片重做）用的特效。
/// 圖是事先做好的 PNG（Resources/BowUltimate）：
///   - 螺旋劍、描邊、柔光、光環、火花、白色方塊：Weapons/Bow/Tools~/build_ultimate_art.ps1 用程式畫的（12-03）
///   - 星芒、光束、暗場：Weapons/Bow/Tools~/build_ultimate_fx.ps1 用程式畫的（12-07）
///   - 法陣、爆炸 6 格：Codex 畫的（12-07，黑底；原圖在 Weapons/Bow/Reference~/，提示詞在 Weapons/Bow/PROMPTS.md），
///     也是 build_ultimate_fx.ps1 整理的
/// 聲音用程式產生。
///
/// 兩種用法：
///   1. 靜態工具（BowUltimateFx.Xxx）：共用材質、圖、程式產生的聲音、各種特效「生一個出來」
///   2. 每個特效物件身上掛一個 BowUltimateFx 元件：自己放大縮小、變色淡掉、移動、換格，時間到就刪掉自己
///
/// 螺旋劍（SwordFrame）：照使用者 12-03 給的參考圖畫——銀色螺旋劍身、米金色護手（兩翼往劍尖彎、藍色鑲嵌）、
///   深藍握把加金箍、金色柄頭鑲藍寶石。8 張螺旋紋位置不同的圖，輪流換就像劍在旋轉。
///
/// 兩種畫法（材質）：
///   - 一般（半透明疊上去）：URP 的 Sprite-Unlit-Default，所有圖共用一個（SpriteMaterial）。劍、描邊、深藍光暈、煙、閃白用這個
///   - 發光（顏色往上加，越疊越亮，黑色 = 看不見）：弓自己的 shader（Resources/BowUltimate/BowUltimateAdditive.shader），
///     **每張圖一個材質**（LightMaterialFor）。法陣、爆炸、星芒、光束、亮光用這個（12-07 加）
///   - SpriteRenderer 不要用舊的 Sprites/Default、不同的圖不要共用同一個發光材質：連在一起畫時會沿用前一個的圖
///     （12-03 螺旋劍全黑的原因，見 CLAUDE.md「踩過的坑」）。拖尾、電光（沒有圖）照舊用 Sprites/Default
///
/// 注意：
///   - 時間用 Time.deltaTime：遊戲暫停、D 的頓幀（打中 Boss 時時間變慢一下）時特效也跟著停，看起來比較有力
///   - 特效掛在呼叫的人給的 parent 底下（Main 的戰鬥場地），重來、回標題時會跟著被刪掉
///   - 聲音：有 D 的 SoundManager（Main、Test_D）就交給它播（吃玩家設定的音量），沒有（Test_A）就自己播
///   - 圖第一次用時才讀、聲音第一次用時才做，會卡一下，所以 BowUltimate.Start 先呼叫 WarmUp 準備好
/// </summary>
public class BowUltimateFx : MonoBehaviour
{
    // ───────────── 每個特效物件自己的動畫 ─────────────

    SpriteRenderer sr;
    SpriteRenderer second;    // 換格時的下一格（兩格交叉淡化）
    Sprite[] frames;          // 有的話：照時間一格一格換（爆炸的 6 格）
    float framePower = 1f;    // 換格的快慢：1 = 平均；越大越「前面幾格很快換掉、後面幾格停比較久」
    bool painted;             // 黑底的圖（只能用發光畫）
    float duration = 0.3f;
    float age;
    Vector3 scaleFrom = Vector3.one, scaleTo = Vector3.one;
    Color colorFrom = Color.white, colorTo = Color.clear;
    float fadeStart;          // 顏色從這個進度（0～1）才開始變，之前維持 colorFrom
    float scaleEase = 1f;     // 1 = 等速變大；越大越「一開始變很快、後面變慢」（爆炸擴散的感覺）
    Vector2 velocity;
    float drag;
    float gravity;
    bool faceVelocity;
    float spin;
    bool dying;

    // D 的暫停（GameFlowController.SuspendStage）會把場上所有元件關掉、時間停住，勝利舞也是（跳 12 秒）。
    // 特效是一下子的東西：被關掉就直接收掉，不要定在畫面上（例如大招把 Boss 打死，勝利舞時爆炸的光還停在那裡）
    void OnDisable()
    {
        if (dying) return;
        dying = true;
        Destroy(gameObject);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        float t = Mathf.Clamp01(age / duration);

        float st = 1f - Mathf.Pow(1f - t, scaleEase);
        transform.localScale = Vector3.LerpUnclamped(scaleFrom, scaleTo, st);
        Color color = Color.Lerp(colorFrom, colorTo, fadeStart > 0f ? Mathf.InverseLerp(fadeStart, 1f, t) : t);
        if (frames != null && frames.Length > 0) ShowFrames(t, color);
        else if (sr != null) sr.color = color;

        if (velocity != Vector2.zero || gravity != 0f)
        {
            if (drag > 0f) velocity *= 1f / (1f + drag * dt);
            velocity.y -= gravity * dt;
            transform.position += (Vector3)(velocity * dt);
            if (faceVelocity) FaceVelocity();
        }
        if (spin != 0f) transform.Rotate(0f, 0f, spin * dt);

        if (age >= duration)
        {
            dying = true;
            Destroy(gameObject);
        }
    }

    /// <summary>照進度換格：這一格和下一格交叉淡化（發光是相加，兩格加起來亮度不變）</summary>
    void ShowFrames(float t, Color color)
    {
        float f = (1f - Mathf.Pow(1f - t, framePower)) * (frames.Length - 1);
        int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, frames.Length - 1);
        int j = Mathf.Min(i + 1, frames.Length - 1);
        float blend = Mathf.Clamp01(f - i);
        ShowLight(sr, frames[i], WithAlpha(color, color.a * (1f - blend)), painted);
        if (second != null) ShowLight(second, frames[j], WithAlpha(color, color.a * blend), painted);
    }

    void FaceVelocity()
    {
        if (velocity.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
    }

    /// <summary>讓特效移動：初速、空氣阻力、往下的加速度（負的 = 往上飄）、要不要朝著飛的方向轉（火花用）</summary>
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

    /// <summary>顏色（透明度）從進度 start（0～1）才開始變，之前維持一開始的顏色（爆炸的火球：先亮著，後面才淡掉）</summary>
    public BowUltimateFx FadeAfter(float start)
    {
        fadeStart = Mathf.Clamp01(start);
        return this;
    }

    /// <summary>
    /// 一格一格換圖（兩格交叉淡化）：在 duration 內從第一格換到最後一格。
    /// power 越大，前面幾格換得越快、後面幾格停越久（爆炸：白光一閃就過，火球停比較久）
    /// </summary>
    public BowUltimateFx Frames(Sprite[] sequence, float power = 1f)
    {
        frames = sequence;
        framePower = Mathf.Max(0.05f, power);
        if (frames != null && frames.Length > 1 && second == null && sr != null)
        {
            var go = new GameObject("Next frame（下一格）");
            go.transform.SetParent(transform, false);
            second = go.AddComponent<SpriteRenderer>();
            second.sortingLayerID = sr.sortingLayerID;
            second.sortingOrder = sr.sortingOrder;
        }
        if (frames != null && frames.Length > 0) ShowFrames(0f, colorFrom);
        return this;
    }

    // ───────────── 生特效 ─────────────

    /// <summary>生一個會自己變化、時間到自己消失的特效（顏色和大小從 From 變到 To）。一般的畫法（半透明疊上去）</summary>
    public static BowUltimateFx Spawn(string name, Sprite sprite, Transform parent, Vector3 position, int order,
                                      Color colorFrom, Color colorTo, Vector3 scaleFrom, Vector3 scaleTo, float duration)
    {
        return Create(name, sprite, parent, position, order, colorFrom, colorTo, scaleFrom, scaleTo, duration, false, false);
    }

    /// <summary>
    /// 跟 Spawn 一樣，但用發光的畫法（顏色往上加，越疊越亮）。painted = 黑底的圖（Codex 畫的法陣、爆炸）：
    /// 讀不到發光的 shader 時不畫（不然會變成黑色方塊）；白色＋透明度的圖改用一般畫法
    /// </summary>
    public static BowUltimateFx SpawnLight(string name, Sprite sprite, Transform parent, Vector3 position, int order,
                                           Color colorFrom, Color colorTo, Vector3 scaleFrom, Vector3 scaleTo, float duration,
                                           bool painted = false)
    {
        return Create(name, sprite, parent, position, order, colorFrom, colorTo, scaleFrom, scaleTo, duration, true, painted);
    }

    static BowUltimateFx Create(string name, Sprite sprite, Transform parent, Vector3 position, int order,
                                Color colorFrom, Color colorTo, Vector3 scaleFrom, Vector3 scaleTo, float duration,
                                bool light, bool painted)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scaleFrom;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = order;
        if (light) ShowLight(renderer, sprite, colorFrom, painted);
        else
        {
            renderer.sprite = sprite;
            renderer.sharedMaterial = SpriteMaterial;
            renderer.color = colorFrom;
        }
        var fx = go.AddComponent<BowUltimateFx>();
        fx.sr = renderer;
        fx.painted = painted;
        fx.duration = Mathf.Max(0.01f, duration);
        fx.scaleFrom = scaleFrom;
        fx.scaleTo = scaleTo;
        fx.colorFrom = colorFrom;
        fx.colorTo = colorTo;
        return fx;
    }

    /// <summary>一團光：從小變大、淡掉（一般畫法）</summary>
    public static BowUltimateFx Flash(Transform parent, Vector3 center, float fromSize, float toSize, Color color, int order, float duration)
    {
        return Spawn("Flash（光）", GlowSprite, parent, center, order, color, WithAlpha(color, 0f),
                     Vector3.one * fromSize, Vector3.one * toSize, duration).Ease(2.5f);
    }

    /// <summary>一團發光的亮光：從小變大、淡掉（發光畫法，越疊越亮）</summary>
    public static BowUltimateFx Glare(Transform parent, Vector3 center, float fromSize, float toSize, Color color, int order, float duration)
    {
        return SpawnLight("Glare（亮光）", GlowSprite, parent, center, order, color, WithAlpha(color, 0f),
                          Vector3.one * fromSize, Vector3.one * toSize, duration).Ease(2.5f);
    }

    /// <summary>十字星芒（發光）：一下子張開、淡掉。size = 橫的那道光的全長（單位）</summary>
    public static BowUltimateFx Star(Transform parent, Vector3 center, float size, Color color, int order, float duration, float angle = 0f)
    {
        return SpawnLight("Star（星芒）", StarSprite, parent, center, order, color, WithAlpha(color, 0f),
                          Vector3.one * size * 0.3f, Vector3.one * size, duration).Ease(4f).Angle(angle);
    }

    /// <summary>一道光束（發光），從 from 到 to，粗細從 widthFrom 變到 widthTo（單位）、顏色從 colorFrom 變到 colorTo</summary>
    public static BowUltimateFx Beam(Transform parent, Vector3 from, Vector3 to, float widthFrom, float widthTo,
                                     Color colorFrom, Color colorTo, int order, float duration)
    {
        Vector3 d = to - from;
        float length = Mathf.Max(0.001f, d.magnitude);
        return SpawnLight("Beam（光束）", BeamSprite, parent, (from + to) * 0.5f, order, colorFrom, colorTo,
                          new Vector3(length, widthFrom / BeamThickness, 1f), new Vector3(length, widthTo / BeamThickness, 1f), duration)
            .Angle(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
    }

    /// <summary>一圈往外擴散的光環</summary>
    public static BowUltimateFx Ring(Transform parent, Vector3 center, float fromSize, float toSize, Color color, int order, float duration)
    {
        return Spawn("Ring（光環）", RingSprite, parent, center, order, color, WithAlpha(color, 0f),
                     Vector3.one * fromSize, Vector3.one * toSize, duration).Ease(3f);
    }

    /// <summary>
    /// 噴火花。coneDegrees = 噴的範圍（360 = 四面八方），coneDirection = 往哪邊噴（度，0 = 右、180 = 左）。
    /// fallAcceleration 是負的 = 往上飄（餘燼）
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
    /// 幻想崩壞的爆炸（12-07 照參考影片重做）：radius = 畫面上爆炸的半徑（單位；傷害範圍另外算），duration = 火球從出現到散掉幾秒。
    ///   1. 光柱：從爆炸點往上直衝出畫面
    ///   2. 火球：Codex 畫的 6 格（白藍光球 → 藍色大光球 → 橘紅火球 → 粉紅 → 紫色淡掉），一邊換格一邊慢慢變大
    ///   3. 白熱的閃光、兩圈衝擊環、一圈橫向的衝擊波、火花、往上飄的粉紫色餘燼、煙
    /// 爆炸的圖讀不到時，火球改用 12-03 的柔光
    /// </summary>
    public static void Explosion(Transform parent, Vector3 center, float radius, float duration, Color color, Color castColor, int order)
    {
        float d = radius * 2f;
        Color bright = Color.Lerp(color, Color.white, 0.5f);
        Color ember = Color.Lerp(castColor, new Color(0.85f, 0.45f, 1f, 1f), 0.55f);   // 粉紫色的餘燼

        // 1. 光柱（參考影片：遠處一道光直衝上天，接著整片光爆開）
        Vector3 bottom = center + Vector3.down * radius * 0.3f;
        Vector3 top = new Vector3(center.x, Mathf.Max(ViewTop() + 1f, center.y + radius * 2f), center.z);
        Beam(parent, bottom, top, 0.25f, d * 0.2f, WithAlpha(Color.white, 1f), WithAlpha(color, 0f), order + 3, 0.32f);
        Beam(parent, bottom, top, 0.6f, d * 0.42f, WithAlpha(color, 0.8f), WithAlpha(color, 0f), order + 2, 0.45f);

        // 2. 煙：灰藍色的團往上飄、慢慢散開（畫在火球後面）
        for (int i = 0; i < 8; i++)
        {
            Vector3 p = center + (Vector3)(Random.insideUnitCircle * radius * 0.4f);
            Spawn("Smoke（煙）", GlowSprite, parent, p, order - 1,
                  new Color(0.6f, 0.62f, 0.72f, 0.35f), new Color(0.45f, 0.45f, 0.55f, 0f),
                  Vector3.one * radius * 0.5f, Vector3.one * radius * 1.2f, Random.Range(0.8f, 1.2f))
                .Move(new Vector2(Random.Range(-1f, 1f), Random.Range(0.6f, 1.6f)), 1.5f);
        }

        // 3. 火球
        Sprite[] frames = BurstFrames;
        if (frames != null && LightMaterialFor(frames[0]) != null)
        {
            float size = d / 0.9f;   // 最後幾格的火球大約佔圖的 85～90%
            SpawnLight("Burst（爆炸的火球）", frames[0], parent, center, order + 1, Color.white, WithAlpha(Color.white, 0f),
                       Vector3.one * size * 0.8f, Vector3.one * size, duration, true)
                .Frames(frames, 1.8f).FadeAfter(0.55f).Ease(2f);
        }
        else
        {
            Flash(parent, center, d * 0.4f, d * 1.6f, WithAlpha(color, 0.75f), order + 1, 0.55f);   // 外圍的藍光
            Flash(parent, center, d * 0.2f, d * 1.25f, Color.white, order + 3, 0.35f);              // 白熱的中心
        }

        // 4. 一開始的白熱閃光（發光，越疊越亮）
        Glare(parent, center, d * 0.15f, d * 0.9f, WithAlpha(Color.white, 1f), order + 2, 0.22f);

        // 5. 衝擊環、橫向的衝擊波
        Ring(parent, center, d * 0.1f, d * 1.5f, WithAlpha(color, 0.8f), order + 2, 0.5f);
        Ring(parent, center, d * 0.15f, d * 1.15f, WithAlpha(Color.white, 0.95f), order + 2, 0.3f);
        Spawn("Shockwave（橫向的衝擊波）", RingSprite, parent, center, order + 2, WithAlpha(bright, 0.85f), WithAlpha(color, 0f),
              new Vector3(d * 0.2f, d * 0.05f, 1f), new Vector3(d * 2.2f, d * 0.3f, 1f), 0.5f).Ease(3f);

        // 6. 火花、往上飄的餘燼
        Sparks(parent, center, 36, 6f, 16f, bright, order + 4, 0.55f, 0.6f, 6f);
        Sparks(parent, center, 22, 1.5f, 5f, ember, order + 4, Mathf.Max(0.6f, duration * 0.8f), 0.4f, -1.5f);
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

    /// <summary>畫面最上面的 y（世界座標）。沒有鏡頭時回傳 10</summary>
    public static float ViewTop()
    {
        Camera cam = Camera.main;
        if (cam == null) return 10f;
        return cam.transform.position.y + (cam.orthographic ? cam.orthographicSize : 8f);
    }

    // ───────────── 固定不動的零件（由呼叫的人自己控制）─────────────

    /// <summary>在 parent 底下建一個 SpriteRenderer（一般畫法，用 SpriteMaterial）</summary>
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

    /// <summary>在 parent 底下建一個發光的 SpriteRenderer（painted = 黑底的圖，見 SpawnLight）</summary>
    public static SpriteRenderer MakeChildLight(string name, Sprite sprite, Transform parent, int sortingLayerID, int order, bool painted = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sortingLayerID = sortingLayerID;
        renderer.sortingOrder = order;
        ShowLight(renderer, sprite, Color.white, painted);
        return renderer;
    }

    /// <summary>
    /// 把 SpriteRenderer 換成發光的畫法顯示 sprite（換圖時材質跟著換：每張圖一個發光材質）。
    /// 沒有發光材質時：painted（黑底的圖）就不畫，其他改用一般畫法。
    /// 每次都照「這張圖應該用的材質」設定（不只在換圖時），材質不會停在別張圖的或備用的
    /// </summary>
    public static void ShowLight(SpriteRenderer renderer, Sprite sprite, Color color, bool painted)
    {
        if (renderer == null) return;
        if (renderer.sprite != sprite) renderer.sprite = sprite;
        Material light = LightMaterialFor(sprite);
        Material wanted = light != null ? light : (painted ? null : SpriteMaterial);
        if (renderer.sharedMaterial != wanted) renderer.sharedMaterial = wanted;
        bool visible = sprite != null && wanted != null;
        if (renderer.enabled != visible) renderer.enabled = visible;
        renderer.color = color;
    }

    /// <summary>把光束擺在 from 到 to 之間，粗 width 單位（光束的圖朝右、長 1 單位）</summary>
    public static void PlaceBeam(Transform beam, Vector3 from, Vector3 to, float width)
    {
        Vector3 d = to - from;
        beam.position = (from + to) * 0.5f;
        beam.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        beam.localScale = new Vector3(Mathf.Max(0.001f, d.magnitude), width / BeamThickness, 1f);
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

    /// <summary>在 parent 底下建一條線（電光用；世界座標、用 Sprites/Default，沒有圖）</summary>
    public static LineRenderer MakeLine(string name, Transform parent, float width, Color color, int sortingLayerID, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.widthMultiplier = width;
        line.numCapVertices = 1;
        line.numCornerVertices = 0;
        line.startColor = line.endColor = color;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sharedMaterial = TrailMaterial;
        line.sortingLayerID = sortingLayerID;
        line.sortingOrder = order;
        line.positionCount = 0;
        return line;
    }

    /// <summary>把線擺成一道從 a 到 b 的閃電（segments 段，jag = 最多偏離直線多少單位；中間偏最多、兩端不偏）</summary>
    public static void Bolt(LineRenderer line, Vector3 a, Vector3 b, int segments, float jag)
    {
        if (line == null) return;
        segments = Mathf.Max(1, segments);
        Vector3 d = b - a;
        Vector3 normal = new Vector3(-d.y, d.x, 0f).normalized;
        line.positionCount = segments + 1;
        for (int i = 0; i <= segments; i++)
        {
            float k = i / (float)segments;
            float offset = (i == 0 || i == segments) ? 0f : Random.Range(-jag, jag) * Mathf.Sin(k * Mathf.PI);
            line.SetPosition(i, a + d * k + normal * offset);
        }
    }

    public static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    // ───────────── 先準備好 ─────────────

    /// <summary>先把圖、材質和聲音都準備好（第一次用時才讀、才做會卡一下）。BowUltimate.Start 呼叫</summary>
    public static void WarmUp()
    {
        for (int i = 0; i < SwordFrameCount; i++) SwordFrame(i);
        _ = SwordOutline;
        _ = GlowSprite;
        _ = RingSprite;
        _ = SparkSprite;
        _ = WhiteSprite;
        _ = StarSprite;
        _ = BeamSprite;
        _ = ShadeSprite;
        _ = SigilSprite;
        Sprite[] burst = BurstFrames;
        foreach (Sprite light in new[] { GlowSprite, StarSprite, BeamSprite, SigilSprite }) LightMaterialFor(light);
        if (burst != null) foreach (Sprite frame in burst) LightMaterialFor(frame);
        for (int step = 1; step <= RevealSteps; step++)
        {
            SwordReveal(step / (float)RevealSteps - 0.001f);
            OutlineReveal(step / (float)RevealSteps - 0.001f);
        }
        _ = BoomClip;
        _ = ShotClip;
        _ = CrackClip;
        _ = ChargeClip;
        _ = GatherClip;
        _ = ZapClip;
    }

    /// <summary>
    /// 程式做的東西（材質、聲音、成劍用的圖）標記成「不要自動清掉」（也不會存進場景）：專案關掉了 Domain Reload，
    /// static 會留到下一次 Play，不標記的話 Unity 停止 Play 時可能把它們當成沒在用的東西清掉
    /// </summary>
    static T Keep<T>(T obj) where T : Object
    {
        if (obj != null) obj.hideFlags = HideFlags.DontSave;
        return obj;
    }

    // ───────────── 材質 ─────────────
    // 12-03 第六輪查出螺旋劍「全黑」的真正原因：以前所有特效共用一個舊版內建的 Sprites/Default 材質，
    // 這個專案（Unity 6＋URP、SRP Batcher 開著）裡，用它的 SpriteRenderer 如果畫的順序連在一起，
    // 後面的會沿用前一個的圖：螺旋劍畫成描邊的圖（黑色剪影）、光暈畫成光環的圖、火花畫成描邊或別的圖。
    // → SpriteRenderer 改用 URP 自己的 Sprite-Unlit-Default（遊戲其他 sprite 用的同一套，每張 sprite 的圖和顏色都會正確帶入）。
    //   拖尾（TrailRenderer）、電光（LineRenderer）沒有圖，照舊用 Sprites/Default（C 的子彈拖尾也這樣用）。
    // 12-07 加了發光（相加）的材質：弓自己的 shader，每張圖一個材質（同一個材質永遠只畫同一張圖，就算沿用前一個的圖也不會錯）。

    static Material spriteMaterial, trailMaterial;
    static Shader lightShader;
    static bool lightShaderMissing;
    static readonly Dictionary<Texture, Material> lightMaterials = new Dictionary<Texture, Material>();

    // 關掉 Domain Reload 時，上一次 Play 找不到 shader 的紀錄不要留到這一次
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetMissingFlags() => lightShaderMissing = false;

    /// <summary>
    /// 一般畫法的材質：URP 的 Sprite-Unlit-Default（不受 2D 光影響、支援 SpriteRenderer 的顏色）。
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

    /// <summary>拖尾（TrailRenderer）、電光（LineRenderer）用的材質：Sprites/Default（出 Build 一定有、不受 2D 光影響、支援頂點顏色）</summary>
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

    /// <summary>
    /// 發光（相加）的材質：每張圖一個。讀不到 shader（Resources/BowUltimate/BowUltimateAdditive.shader）時回傳 null
    /// </summary>
    public static Material LightMaterialFor(Sprite sprite)
    {
        if (sprite == null || sprite.texture == null) return null;
        if (lightShader == null && !lightShaderMissing)
        {
            lightShader = Resources.Load<Shader>(ArtFolder + "BowUltimateAdditive");
            if (lightShader == null)
            {
                lightShaderMissing = true;
                Debug.LogWarning($"[弓的大招] 找不到發光的 shader：Resources/{ArtFolder}BowUltimateAdditive.shader，法陣和爆炸的火球不會畫");
            }
            else if (!lightShader.isSupported)
            {
                // 讀得到但這台電腦（顯示卡）不能用：當作沒有，改用備用的畫法
                lightShader = null;
                lightShaderMissing = true;
                Debug.LogWarning("[弓的大招] 發光的 shader（BowUltimateAdditive）在這台電腦不能用，法陣和爆炸的火球不會畫");
            }
        }
        if (lightShader == null) return null;

        Texture texture = sprite.texture;
        if (lightMaterials.TryGetValue(texture, out Material material) && material != null) return material;
        material = Keep(new Material(lightShader) { name = "BowUltimateFx Light（" + texture.name + "）", mainTexture = texture });
        lightMaterials[texture] = material;
        return material;
    }

    // ───────────── 圖：Resources/BowUltimate 裡的 PNG ─────────────
    // 12-03 第五輪以前這些圖是遊戲執行時用程式畫的（new Texture2D + Sprite.Create）。第五輪以為「畫錯圖」是這個造成的，
    // 改成事先做成 PNG 匯入（跟角色圖一樣），結果不是（真正原因是材質，見上面「材質」）。
    // PNG 還是保留：不用每次 Play 現做、Unity 會自己管理（停止 Play 時被卸載，用到時會從檔案再讀回來）。

    const string ArtFolder = "BowUltimate/";   // Assets/_Game/Weapons/Bow/Resources/BowUltimate/

    static Sprite glowSprite, ringSprite, sparkSprite, whiteSprite, swordOutline;
    static Sprite starSprite, beamSprite, shadeSprite, sigilSprite;
    static readonly Sprite[] swordFrames = new Sprite[SwordFrameCount];
    static readonly Sprite[] burstFrames = new Sprite[BurstFrameCount];

    /// <summary>讀 Resources/BowUltimate/file.png（讀過就記住；被卸載了就再讀一次）</summary>
    static Sprite LoadArt(ref Sprite cache, string file)
    {
        if (cache == null)
        {
            cache = Resources.Load<Sprite>(ArtFolder + file);
            if (cache == null)
                Debug.LogWarning($"[弓的大招] 找不到圖：Resources/{ArtFolder}{file}.png（用 Weapons/Bow/Tools~/ 裡的腳本產生）");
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

    /// <summary>十字星芒（白色＋透明度），1 × 1 單位：橫的光最長、直的短一點、斜的很淡</summary>
    public static Sprite StarSprite => LoadArt(ref starSprite, "BowUlt_Star");

    /// <summary>光束（白色＋透明度），長 1 單位、粗 BeamThickness 單位，朝右，兩端慢慢淡掉</summary>
    public static Sprite BeamSprite => LoadArt(ref beamSprite, "BowUlt_Beam");

    /// <summary>光束的圖有多粗（單位）</summary>
    public const float BeamThickness = 0.25f;

    /// <summary>暗場（白色，遊戲裡染成黑色），1 × 1 單位：中間不透明度 ShadeCenter、越往四周越不透明</summary>
    public static Sprite ShadeSprite => LoadArt(ref shadeSprite, "BowUlt_Shade");

    /// <summary>暗場的圖正中間的不透明度（要跟 build_ultimate_fx.ps1 的 Shade 一樣）</summary>
    public const float ShadeCenter = 0.7f;

    /// <summary>紅色的法陣（Codex 畫、黑底，只能用發光畫法），直徑 1 單位</summary>
    public static Sprite SigilSprite => LoadArt(ref sigilSprite, "BowUlt_Sigil");

    /// <summary>爆炸有幾格</summary>
    public const int BurstFrameCount = 6;

    /// <summary>
    /// 爆炸的 6 格（Codex 畫、黑底，只能用發光畫法），每格 1 × 1 單位：
    /// 0 白藍的小光點 → 1 白熱的光球 → 2 藍色的大光球 → 3 橘紅火球 → 4 粉紅 → 5 紫色、散開。有一張讀不到就回傳 null
    /// </summary>
    public static Sprite[] BurstFrames
    {
        get
        {
            for (int i = 0; i < BurstFrameCount; i++)
                if (LoadArt(ref burstFrames[i], "BowUlt_Burst_" + i) == null) return null;
            return burstFrames;
        }
    }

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

    // ───────────── 成劍：劍從柄頭那端一路長出來（12-07）─────────────

    /// <summary>成劍時，劍（和描邊）分成幾段露出來</summary>
    public const int RevealSteps = 12;

    static readonly Sprite[] swordReveal = new Sprite[RevealSteps];
    static readonly Sprite[] outlineReveal = new Sprite[RevealSteps];

    /// <summary>螺旋劍（第 0 張）只露出柄頭那端的 amount（0～1）。擺的位置、大小跟整把劍一樣，不用另外算</summary>
    public static Sprite SwordReveal(float amount) => Reveal(SwordFrame(0), amount, swordReveal);

    /// <summary>描邊只露出柄頭那端的 amount（0～1），跟 SwordReveal 對齊</summary>
    public static Sprite OutlineReveal(float amount) => Reveal(SwordOutline, amount, outlineReveal);

    /// <summary>
    /// 從整張圖切出左邊的一段（Sprite.Create 只是指到同一張圖的一部分，不用另外存 PNG）。
    /// pivot 用整張圖的（換算成這一段的比例），所以擺在同一個位置時，露出來的部分跟整把劍完全重疊
    /// </summary>
    static Sprite Reveal(Sprite full, float amount, Sprite[] cache)
    {
        if (full == null) return null;
        if (amount >= 0.999f) return full;
        int step = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(0.001f, amount) * RevealSteps), 1, RevealSteps) - 1;
        Sprite piece = cache[step];
        if (piece == null || piece.texture != full.texture)
        {
            if (piece != null) Destroy(piece);
            Rect rect = full.rect;
            float width = Mathf.Max(1f, Mathf.Round(rect.width * (step + 1) / RevealSteps));
            var pivot = new Vector2(full.pivot.x / width, full.pivot.y / rect.height);
            piece = Keep(Sprite.Create(full.texture, new Rect(rect.x, rect.y, width, rect.height), pivot,
                                       full.pixelsPerUnit, 0, SpriteMeshType.FullRect));
            piece.name = full.name + " reveal " + (step + 1);
            cache[step] = piece;
        }
        return piece;
    }

    // ───────────── 程式產生的聲音 ─────────────

    static AudioClip boomClip, shotClip, crackClip, chargeClip, gatherClip, zapClip;

    static AudioClip BoomClip => boomClip != null ? boomClip : (boomClip = MakeSound("Bow Ult Boom", 1.1f, 130f, 30f, 0.75f, 1.8f, 0.9f, 11));
    static AudioClip ShotClip => shotClip != null ? shotClip : (shotClip = MakeSound("Bow Ult Shot", 0.35f, 520f, 140f, 0.45f, 2.5f, 0.35f, 23));
    static AudioClip CrackClip => crackClip != null ? crackClip : (crackClip = MakeSound("Bow Ult Crack", 0.3f, 900f, 2400f, 0.35f, 0.6f, 0f, 37));
    static AudioClip ChargeClip => chargeClip != null ? chargeClip : (chargeClip = MakeSound("Bow Ult Charge", 0.45f, 600f, 1500f, 0.2f, 0.8f, 0f, 41));
    static AudioClip GatherClip => gatherClip != null ? gatherClip : (gatherClip = MakeSound("Bow Ult Gather", 0.6f, 160f, 720f, 0.35f, 0.5f, 0f, 53));
    static AudioClip ZapClip => zapClip != null ? zapClip : (zapClip = MakeSound("Bow Ult Zap", 0.28f, 2600f, 900f, 0.85f, 1.2f, 0.5f, 61));

    /// <summary>爆炸的「轟」：低沉的隆隆聲＋開頭一下「啪」</summary>
    public static void PlayBoom(float volume = 1f) => PlaySound(BoomClip, volume);

    /// <summary>放箭的「咻—碰」</summary>
    public static void PlayShot(float volume = 0.8f) => PlaySound(ShotClip, volume);

    /// <summary>劍插進去、快要爆炸前，越來越高的嗡嗡聲</summary>
    public static void PlayCrack(float volume = 0.5f) => PlaySound(CrackClip, volume);

    /// <summary>劍成形時的「嗡」</summary>
    public static void PlayCharge(float volume = 0.45f) => PlaySound(ChargeClip, volume);

    /// <summary>聚光：從低往上爬的嗡聲（12-07）</summary>
    public static void PlayGather(float volume = 0.4f) => PlaySound(GatherClip, volume);

    /// <summary>拉滿時的電光「滋滋」（12-07）</summary>
    public static void PlayZap(float volume = 0.35f) => PlaySound(ZapClip, volume);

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
