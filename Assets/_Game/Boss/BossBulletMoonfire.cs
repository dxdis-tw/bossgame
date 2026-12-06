using UnityEngine;

// 月光火球：Boss 子彈的外觀（12-07 D 做，C 同意）。
// 圖在 Resources/Moonfire/（黑底＋疊加發光，畫法照月光大斬）：
//   MoonlitGold 黃彈（可彈，圓潤的水滴）、BloodMoon 紅彈（不可彈，尖箭頭）、CrescentBreak 碎裂／彈開時的新月（白色，程式上色）。
// 只管畫面：碰撞、傷害、彈刀都還是 BossBullet。找不到圖或 shader 時什麼都不做，子彈維持原本的樣子。
// - 火球朝飛行方向；尾巴只露出已經飛過的那段（從手心長出來，不會蓋在 Boss 身上）
// - 出手時手心爆一顆星光、頭先小後大；被彈開時刀上閃新月、火球變淡藍色並從刀上重新長出尾巴；打中東西時碎成新月
[DisallowMultipleComponent]
internal sealed class BossBulletMoonfire : MonoBehaviour
{
    const float FlamePixelsPerUnit = 256f;   // 每格 512 像素 = 2 單位；火球全長約 1.5 單位
    const float CrackPixelsPerUnit = 365f;
    const float FrameRate = 10f;             // 飛行動畫每秒幾格（6 格循環，相鄰兩格混合）
    const float HeadMarginPixels = 70f;      // 一出生就看得到的頭（從尖端往後量）
    const float FeatherPixels = 60f;         // 尾巴裁切的柔邊
    internal const float CrackSize = 1.6f, ParryCrackSize = 1.8f, CrackLife = 6f / 14f;
    static readonly int BlendFrame = Shader.PropertyToID("_BlendFrame"), Reveal = Shader.PropertyToID("_Reveal");
    static readonly Color GoldGlow = new Color(1f, .86f, .55f), RedGlow = new Color(1f, .35f, .3f), ParriedGlow = new Color(.75f, .92f, 1f);

    static Sprite[] gold, red, crack;
    static Material fireMaterial, glowMaterial;
    static bool loaded;

    SpriteRenderer fx;
    Rigidbody2D rb;
    MaterialPropertyBlock block;
    Vector3 origin;
    float born, phase;
    int kind = -1;  // 0 黃、1 紅、2 被彈開

    static bool Ready => gold != null && red != null && crack != null && fireMaterial && glowMaterial;

    static bool Load()
    {
        if (loaded) return Ready;
        loaded = true;
        gold = Slice("MoonlitGold", new Vector2(.80f, .48f), FlamePixelsPerUnit);
        red = Slice("BloodMoon", new Vector2(.84f, .51f), FlamePixelsPerUnit);
        crack = Slice("CrescentBreak", new Vector2(.5f, .5f), CrackPixelsPerUnit);
        var fire = Resources.Load<Shader>("Moonfire/MoonfireBullet");
        var glow = Resources.Load<Shader>("DuelTrial/MoonlightCut");
        if (fire) fireMaterial = new Material(fire) { name = "Moonfire bullet" };
        if (glow) glowMaterial = new Material(glow) { name = "Moonfire burst" };
        if (!Ready) Debug.LogWarning("[BossBulletMoonfire] 找不到 Resources/Moonfire 的圖或 shader，子彈維持原本的樣子");
        return Ready;
    }

    // Domain Reload 關閉時，下一次 Play 重新讀
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache() { loaded = false; gold = red = crack = null; fireMaterial = glowMaterial = null; }

    // 3 欄 × 2 列，6 格
    static Sprite[] Slice(string name, Vector2 pivot, float pixelsPerUnit)
    {
        var texture = Resources.Load<Texture2D>("Moonfire/" + name);
        if (!texture) return null;
        int w = texture.width / 3, h = texture.height / 2;
        var frames = new Sprite[6];
        for (int i = 0; i < 6; i++)
            frames[i] = Sprite.Create(texture, new Rect(i % 3 * w, (1 - i / 3) * h, w, h), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        return frames;
    }

    static float TipPixels(int kind) => kind == 1 ? 470f : 450f;  // 圖上火球尖端的 x（每格 512 寬）

    // BossBullet.ApplyVisual 每次換外觀（出生、被彈開）都會呼叫
    internal void Apply(SpriteRenderer original, SpriteRenderer glow, TrailRenderer trail, bool canBeParried, bool isParried)
    {
        if (!Load()) return;
        if (fx == null)
        {
            var go = new GameObject("Moonfire");
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            fx = go.AddComponent<SpriteRenderer>();
            fx.sharedMaterial = fireMaterial;
            fx.sortingOrder = 15;
            rb = GetComponent<Rigidbody2D>();
            block = new MaterialPropertyBlock();
            phase = Random.value * 10f;
        }
        if (original) original.enabled = false;
        if (glow) glow.enabled = false;
        if (trail) { trail.emitting = false; trail.enabled = false; }

        int next = isParried ? 2 : canBeParried ? 0 : 1;
        if (kind < 0)
        {
            origin = transform.position;
            born = Time.time;
            SpawnBurst(transform.position, next == 1 ? RedGlow : GoldGlow, .9f, .14f, true);  // 出手：手心爆一顆星光
        }
        else if (next == 2 && kind != 2)
        {
            SpawnBurst(transform.position, ParriedGlow, ParryCrackSize, CrackLife, false);  // 彈刀成功：刀上閃新月
            origin = transform.position;  // 飛回去的火球從刀上重新長出尾巴
            born = Time.time;
        }
        kind = next;
        LateUpdate();
    }

    // 子彈打中東西、要被刪掉之前呼叫：碎成新月
    internal void Break()
    {
        if (fx == null || kind < 0) return;
        SpawnBurst(transform.position, kind == 1 ? RedGlow : kind == 2 ? ParriedGlow : GoldGlow, CrackSize, CrackLife, false);
        fx.enabled = false;
    }

    void LateUpdate()
    {
        if (fx == null || kind < 0) return;
        Vector2 v = rb ? rb.linearVelocity : Vector2.zero;
        if (v.sqrMagnitude > .01f) fx.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
        fx.color = kind == 2 ? ParriedGlow : Color.white;
        float pop = Mathf.Lerp(.65f, 1f, Mathf.SmoothStep(0f, 1f, (Time.time - born) / .08f));  // 頭一出來先小後大
        float pulse = 1f + .05f * Mathf.Sin((Time.time + phase) * 18f);
        float scale = pop * pulse * (kind == 2 ? 1.1f : 1f);
        fx.transform.localScale = Vector3.one * scale;

        // 尾巴只露出已經飛過的那段：尖端往後 HeadMargin + 飛過的距離之外，用柔邊裁掉
        float travelled = Vector2.Distance(transform.position, origin);
        float cut = TipPixels(kind) - HeadMarginPixels - FeatherPixels - travelled * FlamePixelsPerUnit / scale;
        var strip = kind == 1 ? red : gold;
        float frame = (Time.time + phase) * FrameRate;
        int i = ((int)Mathf.Floor(frame) % 6 + 6) % 6;
        var from = strip[i];
        Vector2 shift = strip[(i + 1) % 6].rect.position - from.rect.position;
        float w = from.texture.width;
        fx.sprite = from;
        block.SetVector(BlendFrame, new Vector4(shift.x / w, shift.y / from.texture.height, frame - Mathf.Floor(frame), 0));
        block.SetVector(Reveal, new Vector4((from.rect.x + cut) / w, FeatherPixels / w, 0, 0));
        fx.SetPropertyBlock(block);
    }

    // 星光／新月放在子彈的上一層（戰鬥場地），子彈刪掉後照樣播完；重開一場時跟著場地一起刪
    void SpawnBurst(Vector3 at, Color color, float size, float life, bool star)
    {
        var go = new GameObject(star ? "Moonfire muzzle star" : "Moonfire crescent");
        go.layer = gameObject.layer;
        go.transform.SetParent(transform.parent, false);
        go.transform.position = at;
        go.transform.rotation = Quaternion.Euler(0, 0, star ? 0f : Random.Range(-30f, 30f));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = glowMaterial;
        sr.sortingOrder = 16;
        sr.color = color;
        go.AddComponent<BossBulletMoonfireBurst>().Play(sr, crack, size, life, star);
    }
}

// 星光／新月自己播完就刪掉（跟著遊戲時間：暫停時停住、頓幀時變慢）
internal sealed class BossBulletMoonfireBurst : MonoBehaviour
{
    static readonly int BlendFrame = Shader.PropertyToID("_BlendFrame");
    SpriteRenderer sr;
    Sprite[] frames;
    MaterialPropertyBlock block;
    float start, life, size;
    bool star;
    Color color;

    internal void Play(SpriteRenderer renderer, Sprite[] strip, float scale, float duration, bool isStar)
    {
        sr = renderer; frames = strip; size = scale; life = duration; star = isStar;
        color = sr.color;
        start = Time.time;
        block = new MaterialPropertyBlock();
        Update();
    }

    void Update()
    {
        if (sr == null) return;
        float t = (Time.time - start) / life;
        if (t >= 1f) { Destroy(gameObject); return; }
        int i = 0, next = 0;
        float mix = 0f;
        if (star)
        {
            // 星光（新月圖的第 1 格）：一下子放大再縮小淡掉
            transform.localScale = Vector3.one * size * (t < .3f ? Mathf.Lerp(.5f, 1.25f, t / .3f) : Mathf.Lerp(1.25f, .7f, (t - .3f) / .7f));
            var c = color; c.a = t < .3f ? 1f : 1f - (t - .3f) / .7f; sr.color = c;
        }
        else
        {
            transform.localScale = Vector3.one * size;
            float frame = t * frames.Length;
            i = Mathf.Min((int)frame, frames.Length - 1);
            next = Mathf.Min(i + 1, frames.Length - 1);
            mix = frame - i;
        }
        var from = frames[i];
        Vector2 shift = frames[next].rect.position - from.rect.position;
        sr.sprite = from;
        block.SetVector(BlendFrame, new Vector4(shift.x / from.texture.width, shift.y / from.texture.height, mix, 0));
        sr.SetPropertyBlock(block);
    }
}
