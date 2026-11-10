using UnityEngine;

public class BossBullet : MonoBehaviour, IParryable
{
    private float damage;
    private bool canBeParried;
    private GameObject owner;
    private GameObject ignoreTarget; // 反彈後不再打到彈刀的人
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private BossController ownerBoss;

    public static BossBullet Spawn(Vector2 position, Vector2 velocity, float damage, bool canBeParried, GameObject owner, BossController boss)
    {
        var go = new GameObject(canBeParried ? "BossBullet (可彈)" : "BossBullet (不可彈)");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.5f;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        sr.color = canBeParried ? Color.yellow : Color.red; // 黃色可彈，紅色不可彈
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

        Destroy(go, 6f); // 6秒後自動銷毀
        return bullet;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        GameObject hit = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        
        // 若打到發射者本身或忽略目標則不處理
        if (hit == owner || hit == ignoreTarget) return;
        if (hit.GetComponent<BossBullet>() != null) return; // 子彈互相不碰撞

        // 【彈刀回擊機制】若被彈反後打中發射這顆子彈的 Boss 本身
        if (ownerBoss != null && hit == ownerBoss.gameObject)
        {
            DamageInfo counterDamage = new DamageInfo(damage * 1.5f, gameObject, false);
            ownerBoss.TakeDamage(counterDamage);
            ownerBoss.TriggerStagger(2.0f); // 觸發 2 秒硬直
            Destroy(gameObject);
            return;
        }

        // 一般情況：擊中玩家或其他 IDamageable 目標
        if (hit.TryGetComponent(out IDamageable target))
        {
            target.TakeDamage(new DamageInfo(damage, gameObject, canBeParried));
            Destroy(gameObject);
            return;
        }

        // 撞到牆壁或環境碰撞框時銷毀
        if (!other.isTrigger) Destroy(gameObject);
    }

    // 實作 IParryable 介面：當玩家成功彈刀時呼叫
    public void OnParried(GameObject parrier)
    {
        ignoreTarget = parrier; // 記錄彈刀者，避免回擊時誤傷玩家
        owner = null;           // 解除發射者歸屬
        rb.linearVelocity = -rb.linearVelocity * 1.6f; // 反向並加速彈回
        sr.color = Color.white; // 變為白色表示已反彈
    }
}
