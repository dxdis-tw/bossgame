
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
    private bool isParried;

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
            go.transform.SetParent(parent, true);

        go.transform.localScale = Vector3.one * 0.5f;

        // 建立子彈外觀
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();

        renderer.sprite = Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0, 0, 4, 4),
            new Vector2(0.5f, 0.5f),
            4
        );

        renderer.color = canBeParried ? Color.yellow : Color.red;
        renderer.sortingOrder = 10;

        // 建立子彈物理元件
        Rigidbody2D body = go.AddComponent<Rigidbody2D>();

        body.bodyType = RigidbodyType2D.Kinematic;

        // 允許 Kinematic 之間產生完整接觸
        body.useFullKinematicContacts = true;

        body.linearVelocity = velocity;

        body.collisionDetectionMode =
            CollisionDetectionMode2D.Continuous;

        // 建立碰撞器
        CircleCollider2D circle =
            go.AddComponent<CircleCollider2D>();

        circle.isTrigger = true;

        // 建立 BossBullet
        BossBullet bullet = go.AddComponent<BossBullet>();

        bullet.damage = damage;
        bullet.canBeParried = canBeParried;
        bullet.owner = owner;
        bullet.ownerBoss = boss;
        bullet.rb = body;
        bullet.sr = renderer;

        // 六秒後自動銷毀
        Destroy(go, 6f);

        return bullet;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        GameObject hit = other.attachedRigidbody != null
            ? other.attachedRigidbody.gameObject
            : other.gameObject;

        // 忽略其他 Boss 子彈
        if (hit.GetComponent<BossBullet>() != null)
            return;

        // =====================================
        // 反彈子彈命中 Boss
        // =====================================
        if (isParried &&
            ownerBoss != null &&
            (hit == ownerBoss.gameObject ||
             hit.transform.IsChildOf(ownerBoss.transform)))
        {
            // 反彈傷害為原本的 1.5 倍
            DamageInfo counterDamage = new DamageInfo(
                damage * 1.5f,
                gameObject,
                false
            );

            ownerBoss.TakeDamage(counterDamage);

            // Boss 進入兩秒硬直
            // 如果已死亡或正在二階段過場則不觸發
            ownerBoss.TriggerStagger(2f);

            Destroy(gameObject);
            return;
        }

        // 忽略彈刀玩家
        if (IsPartOf(hit, ignoreTarget) ||
            IsPartOf(other.gameObject, ignoreTarget))
        {
            return;
        }

        // 未彈反時不傷害原始發射者
        if (!isParried &&
            (IsPartOf(hit, owner) ||
             IsPartOf(other.gameObject, owner)))
        {
            return;
        }

        // =====================================
        // 子彈命中玩家
        // =====================================
        IDamageable target =
            hit.GetComponent<IDamageable>();

        if (target == null)
        {
            target =
                other.GetComponentInParent<IDamageable>();
        }

        if (target != null)
        {
            // source 必須是子彈本身
            // A 的 PlayerHealth 會根據 source 進行彈刀
            target.TakeDamage(
                new DamageInfo(
                    damage,
                    gameObject,
                    canBeParried && !isParried
                )
            );

            // 成功彈刀後不能立即銷毀子彈
            if (!isParried)
            {
                Destroy(gameObject);
            }

            return;
        }

        // 命中一般非 Trigger 障礙物
        if (!other.isTrigger)
        {
            Destroy(gameObject);
        }
    }

    // 判斷物件是否屬於指定物件或其子物件
    private static bool IsPartOf(
        GameObject candidate,
        GameObject root)
    {
        return candidate != null &&
               root != null &&
               (candidate == root ||
                candidate.transform.IsChildOf(root.transform));
    }

    // =====================================
    // 彈刀事件
    // =====================================
    public void OnParried(GameObject parrier)
    {
        // 不可彈反，或已經被彈反
        if (!canBeParried || isParried)
            return;

        isParried = true;

        // 避免反彈後再次打到玩家
        ignoreTarget = parrier;

        // 清除原本的擁有者
        owner = null;

        // 反轉速度並加速 1.6 倍
        rb.linearVelocity =
            -rb.linearVelocity * 1.6f;

        // 彈反後改成白色
        sr.color = Color.white;

        // 不使用 PlayerBullet Tag
        // 使用 isParried 判斷即可
    }
}
