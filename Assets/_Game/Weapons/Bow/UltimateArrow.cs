using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 弓的大招射出去的「幻想崩壞箭」（A，12-03）。BowUltimate 放箭時用 Spawn 生出來，不需要 Prefab。
///   - 箭是一把螺旋劍（BowUltimateFx.SwordFrame），飛的時候螺旋紋一直轉；插進去之後轉得更快（像在鑽）
///   - 水平直線飛（很快），後面拖一條粗光＋兩條繞著轉的細光（雙螺旋）
///   - 飛的時候碰到 Boss 的子彈，把子彈打散（BowUltimateSettings.clearBullets）
///   - 碰到會受傷的東西（IDamageable，例如 C 的 Boss、Test_A 的靶子；永遠不打玩家）
///     → 插在上面跟著動、扣「插入傷害」→ detonateDelay 秒內裂開發光 → 爆炸
///   - 撞到牆、地（不是 Trigger 的碰撞框），或飛滿 maxFlightTime 秒 → 原地爆炸
///   - 爆炸：半徑內每個會受傷的東西扣一次「爆炸傷害」（不打玩家）、清掉範圍內的子彈、特效＋鏡頭震動＋聲音
///   - 打到東西會發 GameEvents.RaisePlayerDamageDealt（跟一般的箭一樣）；大招自己的傷害不會再累積大招條（BowUltimate 會擋掉）
///   - 在 Main 打到 Boss 時，D 的 HitFeedback 會自動加上頓幀、Boss 閃白、傷害數字、手把震動
/// 子彈的判斷跟 Arrow.cs 一樣：可以彈（IParryable）、本身不會受傷；另外排除 Boss 身上的東西（Boss 的刀砍來源 BossSlashAttack）。
/// </summary>
public class UltimateArrow : MonoBehaviour
{
    const float HelixTurnsPerSecond = 9f;   // 螺旋光每秒轉幾圈
    const float HelixRadius = 0.18f;        // 螺旋光離箭的中線多遠（單位）
    const float StickDepth = 0.18f;         // 插進去時往前多推多少（箭長的幾倍）
    const float FailsafeSeconds = 10f;      // 不管發生什麼事，幾秒後一定刪掉
    const float FlightSpinTurnsPerSecond = 6f;   // 飛的時候螺旋劍每秒轉幾圈
    const float DrillSpinTurnsPerSecond = 12f;   // 插進去之後（鑽）每秒轉幾圈

    BowUltimateSettings settings;
    GameObject owner;          // 玩家：不打、不碰
    Transform fxParent;        // 特效掛在哪（Main 的戰鬥場地；Test_A 是 null）
    System.Action onFinished;  // 爆炸完（或箭不見了）通知 BowUltimate
    int direction;
    int order;
    float length;
    Rigidbody2D rb;
    SpriteRenderer blade, outline, aura;
    TrailRenderer coreTrail, helixA, helixB;
    float tailX;
    float flightTime, helixPhase, swordSpin;
    bool stuck, exploded, finished;
    Transform stuckTo;
    Vector3 stuckOffset;

    /// <summary>
    /// 射出一支幻想崩壞箭。
    /// </summary>
    /// <param name="settings">數值（BowWeapon 的「大招」欄位）</param>
    /// <param name="center">箭的中心（世界座標）</param>
    /// <param name="direction">1 = 往右，-1 = 往左</param>
    /// <param name="owner">射箭的人（玩家），不會打到他</param>
    /// <param name="fxParent">箭和特效掛在哪（戰鬥場地，重來時會一起被刪掉；null = 場景最外層）</param>
    /// <param name="sortingOrder">劍形箭的繪製順序（光暈、拖尾畫在它後面）</param>
    /// <param name="onFinished">爆炸完（或箭不見了）時呼叫</param>
    public static UltimateArrow Spawn(BowUltimateSettings settings, Vector3 center, int direction, GameObject owner,
                                      Transform fxParent, int sortingOrder, System.Action onFinished)
    {
        direction = direction >= 0 ? 1 : -1;
        float length = Mathf.Max(0.1f, settings.arrowLength);

        var go = new GameObject("幻想崩壞箭（弓的大招）");
        go.transform.SetParent(fxParent, false);
        go.transform.position = center;

        var arrow = go.AddComponent<UltimateArrow>();
        arrow.settings = settings;
        arrow.owner = owner;
        arrow.fxParent = fxParent;
        arrow.onFinished = onFinished;
        arrow.direction = direction;
        arrow.order = sortingOrder;
        arrow.length = length;

        // 看得到的部分放在子物件：根物件不縮放、不翻面，碰撞框和插住的位置比較好算。
        // 前後順序（後 → 前）：深藍光暈 → 中間的光 → 螺旋光 → 劍的深色描邊 → 劍（12-03：光太亮看不到劍之後改的）
        arrow.aura = BowUltimateFx.MakeChildRenderer("Aura（深藍光暈）", BowUltimateFx.GlowSprite, go.transform, 0, sortingOrder - 4);
        arrow.aura.transform.localScale = new Vector3(length * 1.3f, length * 0.45f, 1f);
        arrow.aura.color = BowUltimateFx.WithAlpha(BowUltimateFx.AuraColor, 0.5f);
        arrow.outline = BowUltimateFx.MakeChildRenderer("Outline（描邊）", BowUltimateFx.SwordOutline, go.transform, 0, sortingOrder - 1);
        arrow.outline.transform.localScale = new Vector3(direction * length, length, 1f);
        arrow.blade = BowUltimateFx.MakeChildRenderer("Sword（螺旋劍）", BowUltimateFx.SwordFrame(0), go.transform, 0, sortingOrder);
        arrow.blade.transform.localScale = new Vector3(direction * length, length, 1f);   // 圖是劍尖朝右，往左射就左右翻

        var body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;   // 很快，避免穿過薄的東西
        body.linearVelocity = new Vector2(direction * settings.arrowSpeed, 0f);
        arrow.rb = body;

        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(length * 0.9f, 0.32f);

        // 拖尾：中間一條粗的光＋兩條繞著轉的細光（雙螺旋），都從箭尾拉出來
        arrow.tailX = -direction * length * 0.42f;
        Vector3 tail = new Vector3(arrow.tailX, 0f, 0f);
        Color c = settings.color;
        arrow.coreTrail = BowUltimateFx.MakeTrail("Core Trail（中間的光）", go.transform, tail, 0.16f, 0.3f, BowUltimateFx.WithAlpha(c, 0.45f), sortingOrder - 3);
        arrow.helixA = BowUltimateFx.MakeTrail("Helix A（螺旋光）", go.transform, tail, 0.24f, 0.07f, BowUltimateFx.WithAlpha(c, 0.95f), sortingOrder - 2);
        arrow.helixB = BowUltimateFx.MakeTrail("Helix B（螺旋光）", go.transform, tail, 0.24f, 0.07f, BowUltimateFx.WithAlpha(c, 0.95f), sortingOrder - 2);

        Destroy(go, FailsafeSeconds);
        return arrow;
    }

    void Update()
    {
        if (exploded || stuck) return;   // 插住之後由 BreakThenExplode 負責

        float dt = Time.deltaTime;
        flightTime += dt;

        // 兩條細光一上一下繞著轉（雙螺旋）
        helixPhase += dt * HelixTurnsPerSecond * Mathf.PI * 2f;
        float y = Mathf.Sin(helixPhase) * HelixRadius;
        if (helixA != null) helixA.transform.localPosition = new Vector3(tailX, y, 0f);
        if (helixB != null) helixB.transform.localPosition = new Vector3(tailX, -y, 0f);

        // 螺旋劍一直轉，光暈微微閃爍
        SpinSword(FlightSpinTurnsPerSecond, dt);
        if (aura != null) aura.color = BowUltimateFx.WithAlpha(BowUltimateFx.AuraColor, 0.45f + 0.1f * Mathf.Sin(flightTime * 40f));

        // 飛太久還沒打到東西 → 在空中爆炸
        if (flightTime >= settings.maxFlightTime) Detonate(TipPosition());
    }

    void LateUpdate()
    {
        // 插在 Boss 身上：每格跟著 Boss 移動。不直接設成 Boss 的子物件：Boss 轉身時會翻面，箭會跑到另一邊
        if (stuck && !exploded && stuckTo != null) transform.position = stuckTo.position + stuckOffset;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (stuck || exploded) return;

        GameObject hit = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;

        // 不碰射箭的人自己、其他的箭
        if (owner != null && (hit == owner || hit.transform.IsChildOf(owner.transform))) return;
        if (hit.GetComponent<Arrow>() != null || hit.GetComponent<UltimateArrow>() != null) return;

        // Boss 的子彈：打散，箭繼續飛
        if (IsEnemyBullet(hit))
        {
            if (settings.clearBullets) BreakBullet(hit);
            return;
        }

        var target = other.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            if (target is PlayerHealth) return;   // 保險：永遠不打玩家
            StickInto(target);
            return;
        }

        // 撞到牆、地板（不是 Trigger 的碰撞框）→ 原地爆炸
        if (!other.isTrigger) Detonate(TipPosition());
    }

    void OnDestroy() => Finish();

    /// <summary>
    /// Boss 的子彈：可以彈刀（IParryable）、本身不會受傷（跟 Arrow.cs 的判斷一樣），
    /// 而且不在 Boss 身上（Boss 的刀砍來源 BossSlashAttack 也實作 IParryable，是 Boss 的子物件，不能刪）
    /// </summary>
    public static bool IsEnemyBullet(GameObject go)
    {
        return go.GetComponent<IParryable>() != null
               && go.GetComponent<IDamageable>() == null
               && go.GetComponentInParent<BossController>() == null;
    }

    void BreakBullet(GameObject bullet)
    {
        BowUltimateFx.Sparks(fxParent, bullet.transform.position, 6, 2f, 6f, settings.color, order + 1, 0.25f, 0.3f, 2f);
        Destroy(bullet);
    }

    /// <summary>劍尖的位置（世界座標），稍微往裡面一點</summary>
    Vector3 TipPosition() => transform.position + new Vector3(direction * length * (BowUltimateFx.SwordTipX - 0.03f), 0f, 0f);

    /// <summary>換成下一張螺旋劍的圖（螺旋紋往前跑，看起來像在轉）</summary>
    void SpinSword(float turnsPerSecond, float dt)
    {
        if (blade == null) return;
        swordSpin += turnsPerSecond * dt;
        blade.sprite = BowUltimateFx.SwordFrame(Mathf.FloorToInt(swordSpin * BowUltimateFx.SwordFrameCount));
    }

    /// <summary>插進會受傷的東西：停住、扣插入傷害，然後準備爆炸</summary>
    void StickInto(IDamageable target)
    {
        stuck = true;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;   // 不再碰撞、不再被物理移動
        transform.position += new Vector3(direction * length * StickDepth, 0f, 0f);

        var targetComponent = target as Component;
        stuckTo = targetComponent != null ? targetComponent.transform : null;
        if (stuckTo != null) stuckOffset = transform.position - stuckTo.position;

        StopTrails();

        target.TakeDamage(new DamageInfo(settings.impactDamage, gameObject, false));
        GameEvents.RaisePlayerDamageDealt(settings.impactDamage);

        // 插進去的那一下：火花往回噴、一小圈光
        Vector3 tip = TipPosition();
        BowUltimateFx.Sparks(fxParent, tip, 14, 4f, 10f, Color.Lerp(settings.color, Color.white, 0.5f), order + 2,
                             0.3f, 0.45f, 5f, 120f, direction >= 0 ? 180f : 0f);
        BowUltimateFx.Ring(fxParent, tip, 0.2f, 1.2f, BowUltimateFx.WithAlpha(Color.white, 0.9f), order + 1, 0.2f);
        CameraShake.Shake(0.3f);

        StartCoroutine(BreakThenExplode());
    }

    /// <summary>崩壞：箭身裂開、越來越亮、越抖，時間到爆炸</summary>
    IEnumerator BreakThenExplode()
    {
        BowUltimateFx.PlayCrack();
        float delay = Mathf.Max(0f, settings.detonateDelay);

        // 裂縫的光：從箭頭往四周長出幾道細光（掛在箭底下，跟著箭動，爆炸時一起消失）
        Vector3 tip = TipPosition();
        for (int i = 0; i < 6; i++)
        {
            float angle = i * 60f + Random.Range(-20f, 20f);
            Vector3 dir = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
            float rayLength = Random.Range(0.5f, 0.9f);
            BowUltimateFx.Spawn("Crack（裂縫的光）", BowUltimateFx.SparkSprite, transform, tip + dir * rayLength * 0.5f, order + 1,
                                BowUltimateFx.WithAlpha(Color.white, 0.2f), Color.white,
                                Vector3.one * 0.1f, Vector3.one * rayLength, delay + 0.05f).Angle(angle);
        }

        float t = 0f;
        while (t < delay)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / delay);
            if (aura != null)
            {
                // 快爆炸了：光暈變大、從深藍慢慢變亮（劍有描邊，還是看得到）
                aura.transform.localScale = new Vector3(length * (1.3f + 0.8f * k), length * (0.45f + 0.6f * k), 1f);
                aura.color = BowUltimateFx.WithAlpha(Color.Lerp(BowUltimateFx.AuraColor, settings.color, k), 0.5f + 0.3f * k);
            }
            if (blade != null)
            {
                SpinSword(DrillSpinTurnsPerSecond, Time.deltaTime);                    // 插在裡面繼續鑽
                blade.transform.localPosition = Random.insideUnitCircle * 0.05f * k;   // 越來越抖
                float flicker = 0.75f + 0.25f * Mathf.Sin(t * 70f);                    // 越來越亮、一閃一閃
                float b = Mathf.Lerp(flicker, 1f, k * 0.5f);
                blade.color = Color.Lerp(new Color(b, b, b, 1f), Color.white, k * 0.4f);
            }
            yield return null;
        }

        Detonate(TipPosition());
    }

    /// <summary>爆炸：範圍傷害、清子彈、特效、鏡頭震動、聲音，然後刪掉箭</summary>
    void Detonate(Vector3 center)
    {
        if (exploded) return;
        exploded = true;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }
        StopTrails();

        ExplosionDamage(center);

        BowUltimateFx.Explosion(fxParent, center, settings.explosionRadius, settings.color, order);
        BowUltimateFx.ScreenFlash(fxParent, settings.screenFlash, 0.18f);
        CameraShake.Shake(settings.explosionShake);    // Main／Test_D 才有鏡頭震動，Test_A 沒反應
        CameraShake.Punch(settings.explosionPunch);
        BowUltimateFx.PlayBoom();

        Finish();
        Destroy(gameObject);
    }

    /// <summary>半徑內每個會受傷的東西扣一次爆炸傷害（不打玩家），順便清掉範圍內的子彈</summary>
    void ExplosionDamage(Vector3 center)
    {
        var done = new HashSet<IDamageable>();
        foreach (Collider2D c in Physics2D.OverlapCircleAll(center, settings.explosionRadius))
        {
            if (c == null) continue;
            GameObject hit = c.attachedRigidbody != null ? c.attachedRigidbody.gameObject : c.gameObject;
            if (owner != null && (hit == owner || hit.transform.IsChildOf(owner.transform))) continue;

            if (IsEnemyBullet(hit))
            {
                if (settings.clearBullets) BreakBullet(hit);
                continue;
            }

            var target = c.GetComponentInParent<IDamageable>();
            if (target == null || target is PlayerHealth || !done.Add(target)) continue;
            target.TakeDamage(new DamageInfo(settings.explosionDamage, gameObject, false));
            GameEvents.RaisePlayerDamageDealt(settings.explosionDamage);
        }
    }

    /// <summary>拖尾不再畫新的，留在原地淡掉</summary>
    void StopTrails()
    {
        BowUltimateFx.LeaveTrailBehind(coreTrail, fxParent);
        BowUltimateFx.LeaveTrailBehind(helixA, fxParent);
        BowUltimateFx.LeaveTrailBehind(helixB, fxParent);
        coreTrail = helixA = helixB = null;
    }

    void Finish()
    {
        if (finished) return;
        finished = true;
        onFinished?.Invoke();
    }
}
