using UnityEngine;

public class BossBullet : MonoBehaviour, IParryable
{
    private float damage;
    private bool canBeParried;
    private GameObject owner;
    private GameObject ignoreTarget;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private BossController ownerBoss;

    // 記錄子彈是否已經被彈反
    private bool isParried = false;

    public static BossBullet Spawn(
        Vector2 position,
        Vector2 velocity,
        float damage,
        bool canBeParried,
        GameObject owner,
        BossController boss,
        Transform parent = null)
    {
        GameObject go = new GameObject(
            canBeParried ? "BossBullet (可彈)" : "BossBullet (不可彈)"
        );

        go.transform.position = position;

        if (parent != null)
        {
            go.transform.SetParent(parent, true);
        }

        go.transform.localScale = Vector3.one * 0.5f;

        // 建立子彈外觀
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();

        sr.sprite = Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0, 0, 4, 4),
            new Vector2(0.5f, 0.5f),
            4
        );

        sr.color = canBeParried ? Color.yellow : Color.red;
        sr.sortingOrder = 10;

        // 建立 Rigidbody2D
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.linearVelocity = velocity;

        // 建立碰撞器
        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;

        // 建立子彈控制腳本
        BossBullet bullet = go.AddComponent<BossBullet>();

        bullet.damage = damage;
        bullet.canBeParried = canBeParried;
        bullet.owner = owner;
        bullet.rb = rb;
        bullet.sr = sr;
        bullet.ownerBoss = boss;

        // 六秒後自動刪除
        Destroy(go, 6f);

        return bullet;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        GameObject hit = other.attachedRigidbody != null
            ? other.attachedRigidbody.gameObject
            : other.gameObject;

        // 忽略指定對象
        if (hit == ignoreTarget)
            return;

        // 忽略其他 BossBullet
        if (hit.GetComponent<BossBullet>() != null)
            return;

        // ===================================
        // 反彈子彈命中 Boss
        // ===================================
        if (isParried &&
            ownerBoss != null &&
            (hit == ownerBoss.gameObject ||
             hit.transform.IsChildOf(ownerBoss.transform)))
        {
            DamageInfo counterDamage = new DamageInfo(
                damage * 1.5f,
                gameObject,
                false
            );

            ownerBoss.TakeDamage(counterDamage);

            // Boss 進入硬直
            ownerBoss.TriggerStagger(2.0f);

            Destroy(gameObject);
            return;
        }

        // 尚未彈反的子彈不能傷害發射者
        if (hit == owner)
            return;

        // ===================================
        // 子彈命中玩家
        // ===================================
        if (hit.TryGetComponent(out IDamageable target))
        {
            // source 必須是子彈本身
            // A 的 PlayerHealth 會透過 source 呼叫 OnParried
            target.TakeDamage(
                new DamageInfo(
                    damage,
                    gameObject,
                    canBeParried && !isParried
                )
            );

            // 只有未被彈反的子彈才刪除
            // 若 TakeDamage 中成功彈刀，
            // OnParried 會先將 isParried 設為 true
            if (!isParried)
            {
                Destroy(gameObject);
            }

            return;
        }

        // 命中一般實體障礙物
        if (!other.isTrigger)
        {
            Destroy(gameObject);
        }
    }

    // ===================================
    // A 的彈刀系統呼叫此方法
    // ===================================
    public void OnParried(GameObject parrier)
    {
        // 無法彈反或已經彈反過
        if (!canBeParried || isParried)
            return;

        isParried = true;

        // 避免反彈後再次傷害玩家
        ignoreTarget = parrier;

        // 取消原始擁有者
        owner = null;

        // 反轉速度並加速
        if (rb != null)
        {
            rb.linearVelocity = -rb.linearVelocity * 1.6f;
        }

        // 彈反後變成白色
        if (sr != null)
        {
            sr.color = Color.white;
        }

        // 不使用 PlayerBullet Tag
        // 直接透過 isParried 判斷即可
    }
}
