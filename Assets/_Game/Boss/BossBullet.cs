using UnityEngine;

[DisallowMultipleComponent]
public class BossBullet : MonoBehaviour, IParryable
{
    // ───── 外觀與參數 ─────
    private const float BulletScale = 0.5f;
    private const float ReflectSpeedMultiplier = 1.6f;
    private const float CounterDamageMultiplier = 1.5f;
    private const float StaggerDuration = 2.0f;
    private const float ReflectedLifetime = 3f; // 反彈後重新計時，避免剛彈回就被舊計時器銷毀

    private static readonly Color ParryableColor = Color.yellow;
    private static readonly Color UnparryableColor = Color.red;
    private static readonly Color ReflectedColor = Color.white;

    // 所有子彈共用同一個 Sprite，避免每發子彈都 new 一個而造成記憶體洩漏
    private static Sprite s_sharedSprite;

    private static Sprite SharedSprite
    {
        get
        {
            if (s_sharedSprite == null)
            {
                var tex = Texture2D.whiteTexture;
                s_sharedSprite = Sprite.Create(
                    tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    tex.width); // 讓 sprite 大小為 1 unit，再由 localScale 控制
                s_sharedSprite.name = "BossBullet_SharedSprite";
            }
            return s_sharedSprite;
        }
    }

    // ───── 執行期狀態 ─────
    private float damage;
    private bool canBeParried;
    private bool isReflected;
    private bool consumed;          // 防止同一幀多次觸發造成重複傷害
    private float lifeTimer;

    private GameObject owner;
    private GameObject ignoreTarget; // 彈刀者，反彈後不會再傷害到他
    private BossController ownerBoss;
    private Rigidbody2D rb;
    private SpriteRenderer sr;

    /// <param name="lifetime">子彈存活秒數（預設 6 秒）</param>
    public static BossBullet Spawn(
        Vector2 position,
        Vector2 velocity,
        float damage,
        bool canBeParried,
        GameObject owner,
        BossController boss,
        float lifetime = 6f)
    {
        var go = new GameObject(canBeParried ? "BossBullet (可彈)" : "BossBullet (不可彈)");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * BulletScale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SharedSprite;
        sr.color = canBeParried ? ParryableColor : UnparryableColor;
        sr.sortingOrder = 10;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; // 高速子彈不穿透
        rb.linearVelocity = velocity; // Unity 6 API

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f; // 配合 1 unit 的 sprite

        var bullet = go.AddComponent<BossBullet>();
        bullet.damage = damage;
        bullet.canBeParried = canBeParried;
        bullet.owner = owner;
        bullet.rb = rb;
        bullet.sr = sr;
        bullet.ownerBoss = boss;
        bullet.lifeTimer = lifetime;

        return bullet;
    }

    private void Update()
    {
        // 自己管理存活時間，反彈時才能重設，也不需要 Destroy(go, t)
        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (consumed) return;

        GameObject hit = other.attachedRigidbody != null
            ? other.attachedRigidbody.gameObject
            : other.gameObject;

        // 忽略發射者、彈刀者、其他子彈
        if (hit == owner || hit == ignoreTarget) return;
        if (hit.GetComponent<BossBullet>() != null) return;

        // 【彈刀回擊】被彈反後的子彈只會傷害 Boss（或其他敵方 IDamageable），不再傷害玩家
        if (isReflected)
        {
            if (ownerBoss != null && hit == ownerBoss.gameObject)
            {
                Consume();
                ownerBoss.TakeDamage(new DamageInfo(damage * CounterDamageMultiplier, gameObject, false));
                ownerBoss.TriggerStagger(StaggerDuration);
                return;
            }

            // 反彈後撞到牆壁才銷毀；碰到其他 trigger / 玩家一律穿過
            if (!other.isTrigger && !hit.TryGetComponent(out IDamageable _))
                Consume();
            return;
        }

        // 一般情況：擊中玩家或其他 IDamageable
        if (hit.TryGetComponent(out IDamageable target))
        {
            Consume();
            target.TakeDamage(new DamageInfo(damage, gameObject, canBeParried));
            return;
        }

        // 撞到牆壁或環境碰撞框
        if (!other.isTrigger) Consume();
    }

    // 實作 IParryable：玩家成功彈刀時呼叫
    public void OnParried(GameObject parrier)
    {
        // 不可彈的子彈、已反彈過的子彈、已命中的子彈都不處理
        if (!canBeParried || isReflected || consumed) return;

        isReflected = true;
        canBeParried = false;   // 不會被連續彈刀
        ignoreTarget = parrier; // 避免回擊時誤傷彈刀者
        owner = null;

        float speed = rb.linearVelocity.magnitude * ReflectSpeedMultiplier;

        // 優先朝 Boss 飛回去（追蹤感），沒有 Boss 時退回單純反向
        Vector2 dir;
        if (ownerBoss != null)
            dir = ((Vector2)ownerBoss.transform.position - rb.position).normalized;
        else
            dir = -rb.linearVelocity.normalized;

        rb.linearVelocity = dir * speed;
        sr.color = ReflectedColor;
        lifeTimer = ReflectedLifetime;
    }

    private void Consume()
    {
        consumed = true;
        Destroy(gameObject);
    }
}
