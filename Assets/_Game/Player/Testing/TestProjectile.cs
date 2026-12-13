using UnityEngine;

/// <summary>
/// 【測試用】TestShooter 射出的子彈。用程式直接生成，不需要 Prefab。
/// 被彈刀時會反彈回去，變成白色，不會再打到玩家。
///
/// C 做 Boss 子彈時可以參考這個寫法：
///   1. 用 DamageInfo 打人（source 設成子彈自己）
///   2. 實作 IParryable，決定被彈刀時要做什麼
/// </summary>
public class TestProjectile : MonoBehaviour, IParryable
{
    float damage;
    bool canBeParried;
    GameObject owner;
    GameObject ignoreTarget; // 反彈後不再打到彈刀的人
    Rigidbody2D rb;
    SpriteRenderer sr;

    public static TestProjectile Spawn(Vector2 position, Vector2 velocity, float damage, bool canBeParried, GameObject owner)
    {
        var go = new GameObject(canBeParried ? "TestBullet (可彈)" : "TestBullet (不可彈)");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.4f;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        sr.color = canBeParried ? Color.yellow : Color.red;
        sr.sortingOrder = 10;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.linearVelocity = velocity;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;

        var p = go.AddComponent<TestProjectile>();
        p.damage = damage;
        p.canBeParried = canBeParried;
        p.owner = owner;
        p.rb = rb;
        p.sr = sr;

        Destroy(go, 5f);
        return p;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        GameObject hit = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        if (hit == owner || hit == ignoreTarget) return;
        if (hit.GetComponent<TestProjectile>() != null) return; // 子彈互相不碰

        if (hit.TryGetComponent(out IDamageable target))
        {
            if (target is PlayerHealth player && player.IgnoresProjectileHits) return;

            target.TakeDamage(new DamageInfo(damage, gameObject, canBeParried) { guardHit = GuardHitKind.Bullet });
            if (ignoreTarget == hit) return; // 剛剛被彈開了，子彈繼續飛
            Destroy(gameObject);
            return;
        }

        if (!other.isTrigger) Destroy(gameObject); // 撞到地板、牆壁
    }

    public void OnParried(GameObject parrier)
    {
        ignoreTarget = parrier;
        owner = null;
        rb.linearVelocity = -rb.linearVelocity * 1.5f;
        sr.color = Color.white;
    }
}
