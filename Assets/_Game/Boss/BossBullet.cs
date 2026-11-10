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
    private bool isParried = false; // 記錄是否已經被彈反過

    public static BossBullet Spawn(Vector2 position, Vector2 velocity, float damage, bool canBeParried, GameObject owner, BossController boss, Transform parent = null)
    {
        var go = new GameObject(canBeParried ? "BossBullet (可彈)" : "BossBullet (不可彈)");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.5f;
        if (parent != null) go.transform.SetParent(parent); // 掛在關卡或 Boss 底下，確保重試時能正確清空

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        sr.color = canBeParried ? Color.yellow : Color.red;
        sr.sortingOrder = 10;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.linearVelocity = velocity; // Unity 6 新 API

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;

        var bullet = go.AddComponent<BossBullet>();
        bullet.damage = damage;
        bullet.canBeParried = canBeParried;
        bullet.owner = owner;
        bullet.rb = rb;
        bullet.sr = sr;
        bullet.ownerBoss = boss;

        Destroy(go, 6f);
        return bullet;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        GameObject hit = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        
        if (hit == owner || hit == ignoreTarget) return;
        if (hit.GetComponent<BossBullet>() != null) return;

        // 反彈後打中 Boss
        if (isParried && ownerBoss != null && hit == ownerBoss.gameObject)
        {
            DamageInfo counterDamage = new DamageInfo(damage * 1.5f, gameObject, false);
            ownerBoss.TakeDamage(counterDamage);
            ownerBoss.TriggerStagger(2.0f);
            Destroy(gameObject);
            return;
        }

        // 一般情況打中玩家
        if (hit.TryGetComponent(out IDamageable target))
        {
            // 共用結構欄位名稱修正為 amount
            target.TakeDamage(new DamageInfo(damage, gameObject, canBeParried));
            Destroy(gameObject);
            return;
        }

        if (!other.isTrigger) Destroy(gameObject);
    }

    public void OnParried(GameObject parrier)
    {
        // 若不可彈或已經彈反過則直接返回
        if (!canBeParried || isParried) return;

        isParried = true;
        ignoreTarget = parrier;
        owner = null;
        rb.linearVelocity = -rb.linearVelocity * 1.6f;
        sr.color = Color.white;
        gameObject.tag = "PlayerBullet";
    }
}
