using UnityEngine;

/// <summary>
/// 弓射出的箭（A 負責）。用程式直接生成，不需要 Prefab（寫法參考 Player/Testing/TestProjectile.cs）。
///   - 往左或右水平射出，受一點重力往下掉（gravity），箭頭跟著飛行方向轉；箭越慢掉得越明顯
///   - 打到會受傷的東西（IDamageable，例如 C 的 Boss）→ 扣血，並發出 GameEvents.RaisePlayerDamageDealt 累積大招
///     （Boss 的 TakeDamage 不會自己發這個事件，所以由箭發；打 Boss 時只算 Boss 真的少掉的血，見 DealDamage）
///   - 不會打到玩家自己；跟子彈（實作 IParryable、本身不會受傷的東西）、別的箭互相穿過
///   - 撞到地板、牆壁會插在上面，過一下再消失
///   - 可以加拖尾（AddTrail，12-01 加：箭太小不好看清楚飛去哪）
/// </summary>
public class Arrow : MonoBehaviour
{
    /// <summary>沒打到東西時最多飛幾秒</summary>
    const float MaxLifetime = 3f;
    /// <summary>插在地板、牆上留幾秒</summary>
    const float StuckLifetime = 1f;

    float damage;
    float gravity;
    GameObject owner;
    Rigidbody2D rb;
    Collider2D col;
    bool finished;
    TrailRenderer trail;

    /// <summary>
    /// 射出一支箭。
    /// </summary>
    /// <param name="sprite">箭的圖（箭頭朝上）。沒給會用細長方塊代替</param>
    /// <param name="center">箭的中心（世界座標）</param>
    /// <param name="direction">1 = 往右，-1 = 往左</param>
    /// <param name="speed">箭速（單位／秒）</param>
    /// <param name="damage">傷害</param>
    /// <param name="length">箭的長度（單位）</param>
    /// <param name="owner">射箭的人（玩家），箭不會打到他</param>
    /// <param name="sortingOrder">繪製順序</param>
    /// <param name="gravity">往下的加速度（單位／秒²），0 = 完全直線飛</param>
    public static Arrow Spawn(Sprite sprite, Vector2 center, int direction, float speed, float damage,
                              float length, GameObject owner, int sortingOrder, float gravity)
    {
        var go = new GameObject("Arrow（箭）");
        go.transform.position = center;
        go.transform.rotation = Quaternion.Euler(0f, 0f, direction >= 0 ? -90f : 90f);  // 圖的箭頭朝上 → 轉成朝右／朝左

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = sortingOrder;
        Vector2 spriteSize;
        if (sprite != null)
        {
            sr.sprite = sprite;
            spriteSize = sprite.bounds.size;
            go.transform.localScale = Vector3.one * (length / spriteSize.y);
        }
        else
        {
            // 沒有箭的圖：用白色細長方塊代替，至少看得到
            sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            spriteSize = Vector2.one;
            go.transform.localScale = new Vector3(0.05f, length, 1f);
        }

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;  // 箭很快，避免穿過薄的東西
        rb.linearVelocity = new Vector2((direction >= 0 ? 1f : -1f) * speed, 0f);

        // 碰撞框：細長、貼著箭桿（圖的寬度大多是透明的）
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(spriteSize.x * 0.15f, spriteSize.y * 0.9f);

        var arrow = go.AddComponent<Arrow>();
        arrow.damage = damage;
        arrow.gravity = Mathf.Max(0f, gravity);
        arrow.owner = owner;
        arrow.rb = rb;
        arrow.col = box;

        Destroy(go, MaxLifetime);
        return arrow;
    }

    /// <summary>
    /// 在箭尾加一條會淡掉的光（BowWeapon 放箭時呼叫）。
    /// </summary>
    /// <param name="color">顏色（alpha = 最亮的地方有多不透明）</param>
    /// <param name="time">拖尾留幾秒。實際長度 = 箭速 × 秒數</param>
    /// <param name="width">靠近箭的那一端有多寬（單位），越後面越細</param>
    public void AddTrail(Color color, float time, float width)
    {
        if (time <= 0f || width <= 0f || trail != null) return;
        var sr = GetComponent<SpriteRenderer>();

        // 拖尾放在箭尾：圖的箭頭朝上，所以箭尾在本地座標的下方
        var go = new GameObject("Arrow Trail（拖尾）");
        go.transform.SetParent(transform, false);
        float halfLength = sr != null && sr.sprite != null ? sr.sprite.bounds.extents.y : 0.5f;
        go.transform.localPosition = new Vector3(0f, -halfLength * 0.8f, 0f);

        trail = go.AddComponent<TrailRenderer>();
        trail.time = time;
        trail.minVertexDistance = 0.05f;
        trail.widthMultiplier = width;
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);  // 靠近箭最寬，越後面越細
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(0f, 1f) });  // 越後面越透明
        trail.colorGradient = gradient;
        trail.numCapVertices = 2;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
        if (sr != null)
        {
            // 跟箭用同一個材質（URP 2D 的 Sprite 材質，出 Build 時一定會被包進去）
            trail.sharedMaterial = sr.sharedMaterial;
            trail.sortingLayerID = sr.sortingLayerID;
            trail.sortingOrder = sr.sortingOrder - 1;  // 畫在箭後面
        }
        trail.Clear();  // 從現在的位置開始畫，不要從原點拉一條線過來
    }

    /// <summary>箭消失時，拖尾留在原地慢慢淡掉（不然打中 Boss 的瞬間拖尾會整條不見）</summary>
    void LeaveTrailBehind()
    {
        if (trail == null) return;
        trail.emitting = false;
        trail.transform.SetParent(null, true);
        Destroy(trail.gameObject, trail.time + 0.1f);
        trail = null;
    }

    /// <summary>
    /// 重力：箭是 Kinematic（不受 Unity 的重力），所以自己每一格往下加速，
    /// 再把箭頭轉向飛行方向（圖的箭頭朝上，所以角度要減 90）
    /// </summary>
    void FixedUpdate()
    {
        if (finished || gravity <= 0f) return;
        Vector2 v = rb.linearVelocity;
        v.y -= gravity * Time.fixedDeltaTime;
        rb.linearVelocity = v;
        rb.MoveRotation(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 90f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (finished) return;

        GameObject hit = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;

        // 不打射箭的人自己
        if (owner != null && (hit == owner || hit.transform.IsChildOf(owner.transform))) return;

        // 子彈（可以彈刀、本身不會受傷的東西，例如 C 的 BossBullet）、別的箭：互相穿過。
        // 不能只看「有沒有 IParryable」：12-01 Boss 本體一度實作 IParryable（刀砍可以彈），箭就整個穿過 Boss、打不到
        bool isBullet = hit.GetComponent<IParryable>() != null && hit.GetComponent<IDamageable>() == null;
        if (isBullet || hit.GetComponent<Arrow>() != null) return;

        var target = other.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            if (target is PlayerHealth) return;  // 保險：箭永遠不打玩家
            DealDamage(target, new DamageInfo(damage, gameObject, false));  // 扣血＋給大招條累積
            finished = true;
            LeaveTrailBehind();
            Destroy(gameObject);
            return;
        }

        // 撞到地板、牆壁（不是 Trigger 的碰撞框）→ 插在上面
        if (!other.isTrigger) Stick();
    }

    /// <summary>
    /// 扣血，並把「玩家對敵人造成的傷害」發給大招條（GameEvents.RaisePlayerDamageDealt）。Arrow、UltimateArrow 共用。
    /// 12-06：打 Boss 或 Boss 身上的東西（例如 D 的月光波）時，只算 Boss 真的少掉的血。
    ///   以前打到就照傷害算：Boss 在二階段轉場（約 16 秒）和死亡時打不到（TakeDamage 直接 return），
    ///   轉場中一直射就能把大招條集滿；打碎月光波（Boss 的血沒少）也會累積。
    /// 打不在 Boss 底下的東西（Test_A 的練習靶）照舊：傷害多少算多少。
    /// </summary>
    internal static void DealDamage(IDamageable target, DamageInfo info)
    {
        var part = target as Component;
        bool onBoss = part != null && part.GetComponentInParent<BossController>() != null;
        float bossBefore = GameEvents.BossHealth.Current;   // Boss 一出場就會寫入；真的扣血時才會變
        target.TakeDamage(info);
        float dealt = onBoss ? bossBefore - GameEvents.BossHealth.Current : info.amount;
        if (!onBoss || dealt > 0f) GameEvents.RaisePlayerDamageDealt(dealt);   // 不在 Boss 底下：跟以前一樣照發
    }

    void Stick()
    {
        finished = true;
        rb.linearVelocity = Vector2.zero;
        col.enabled = false;
        if (trail != null) trail.emitting = false;  // 插住了：不再畫新的，舊的自己淡掉
        Destroy(gameObject, StuckLifetime);
    }
}
