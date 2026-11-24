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
        GameObject go = new GameObject(canBeParried ? "BossBullet (可彈)" : "BossBullet (不可彈)");
        go.transform.position = position;
        if (parent != null) go.transform.SetParent(parent, true);
        go.transform.localScale = Vector3.one * 0.5f;

        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = Sprite.Create(Texture2D.whiteTexture,
            new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        renderer.color = canBeParried ? Color.yellow : Color.red;
        renderer.sortingOrder = 10;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.useFullKinematicContacts = true;
        body.linearVelocity = velocity;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;

        BossBullet bullet = go.AddComponent<BossBullet>();
        bullet.damage = damage;
        bullet.canBeParried = canBeParried;
        bullet.owner = owner;
        bullet.ownerBoss = boss;
        bullet.rb = body;
        bullet.sr = renderer;

        Destroy(go, 6f);
        return bullet;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        GameObject hit = other.attachedRigidbody != null
            ? other.attachedRigidbody.gameObject
            : other.gameObject;

        if (hit.GetComponent<BossBullet>() != null) return;

        // After a parry, damage the boss before applying owner-ignore logic.
        if (isParried && ownerBoss != null &&
            (hit == ownerBoss.gameObject || hit.transform.IsChildOf(ownerBoss.transform)))
        {
            ownerBoss.TakeDamage(new DamageInfo(damage * 1.5f, gameObject, false));
            ownerBoss.TriggerStagger(2f); // Death / transition states reject stagger.
            Destroy(gameObject);
            return;
        }

        if (IsPartOf(hit, ignoreTarget) || IsPartOf(other.gameObject, ignoreTarget)) return;
        if (!isParried && (IsPartOf(hit, owner) || IsPartOf(other.gameObject, owner))) return;

        // A's PlayerHealth receives this bullet as DamageInfo.source.
        IDamageable target = hit.GetComponent<IDamageable>();
        if (target == null) target = other.GetComponentInParent<IDamageable>();

        if (target != null)
        {
            // A may call OnParried synchronously inside TakeDamage.
            target.TakeDamage(new DamageInfo(damage, gameObject, canBeParried && !isParried));
            if (!isParried) Destroy(gameObject);
            return;
        }

        if (!other.isTrigger) Destroy(gameObject);
    }

    private static bool IsPartOf(GameObject candidate, GameObject root)
    {
        return candidate != null && root != null &&
            (candidate == root || candidate.transform.IsChildOf(root.transform));
    }

    public void OnParried(GameObject parrier)
    {
        if (!canBeParried || isParried) return;

        isParried = true;
        ignoreTarget = parrier;
        owner = null;
        rb.linearVelocity = -rb.linearVelocity * 1.6f;
        sr.color = Color.white;
        // No PlayerBullet tag: this project does not declare one.
    }
}
