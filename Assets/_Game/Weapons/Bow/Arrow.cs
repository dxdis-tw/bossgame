using UnityEngine;

/// <summary>
/// 弓射出的箭（A 負責）。用程式直接生成，不需要 Prefab（寫法參考 Player/Testing/TestProjectile.cs）。
///   - 往左或右水平射出，受一點重力往下掉（gravity），箭頭跟著飛行方向轉；箭越慢掉得越明顯
///   - 打到會受傷的東西（IDamageable，例如 C 的 Boss）→ 扣血，並發出 GameEvents.RaisePlayerDamageDealt 累積大招
///     （Boss 的 TakeDamage 不會自己發這個事件，所以由箭發）
///   - 不會打到玩家自己；跟子彈（實作 IParryable 的東西）、別的箭互相穿過
///   - 撞到地板、牆壁會插在上面，過一下再消失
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

        // 子彈（可以彈刀的東西都有 IParryable）、別的箭：互相穿過
        if (hit.GetComponent<IParryable>() != null || hit.GetComponent<Arrow>() != null) return;

        var target = other.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            if (target is PlayerHealth) return;  // 保險：箭永遠不打玩家
            target.TakeDamage(new DamageInfo(damage, gameObject, false));
            GameEvents.RaisePlayerDamageDealt(damage);  // 給大招條累積
            finished = true;
            Destroy(gameObject);
            return;
        }

        // 撞到地板、牆壁（不是 Trigger 的碰撞框）→ 插在上面
        if (!other.isTrigger) Stick();
    }

    void Stick()
    {
        finished = true;
        rb.linearVelocity = Vector2.zero;
        col.enabled = false;
        Destroy(gameObject, StuckLifetime);
    }
}
