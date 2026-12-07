using UnityEngine;

[DefaultExecutionOrder(-20)]
internal sealed class MoonfireFlight : MonoBehaviour
{
    MoonfireArena arena;
    Rigidbody2D body;
    SpriteRenderer core, nativeGlow, painted;
    TrailRenderer nativeTrail;
    Sprite[] strip;
    MoonfireArena.Wake wake;
    float born;
    bool gold, reflected;
    int contactFrame = -1;
    Vector3 contactPoint;
    static readonly Color Ice = new Color(.72f, .88f, 1f);

    internal void Bind(MoonfireArena owner, BossBullet bullet)
    {
        arena = owner;
        body = bullet.GetComponent<Rigidbody2D>();
        core = bullet.GetComponent<SpriteRenderer>();
        nativeTrail = bullet.GetComponent<TrailRenderer>();
        nativeGlow = bullet.transform.Find("Energy Glow")?.GetComponent<SpriteRenderer>();
        gold = bullet.CanBeParried();
        strip = gold ? owner.Gold : owner.Blood;
        born = Time.time;
        painted = new GameObject("Moonfire flight").AddComponent<SpriteRenderer>();
        painted.transform.SetParent(transform, false);
        painted.sharedMaterial = owner.Light;
        painted.sortingLayerID = core.sortingLayerID;
        painted.sortingOrder = core.sortingOrder;
        painted.transform.localScale = Vector3.one * (gold ? 1.1f : 1.02f);
        NativeVisible(false);
        wake = owner.BeginWake(body.position, body.linearVelocity, gold);
        Paint();
    }

    void NativeVisible(bool visible)
    {
        core.forceRenderingOff = !visible;
        if (nativeGlow) nativeGlow.forceRenderingOff = !visible;
        if (nativeTrail) nativeTrail.forceRenderingOff = !visible;
    }

    void StopWake()
    {
        if (wake == null) return;
        wake.tip = transform.position;
        wake.stopped = Time.time;
        wake = null;
    }

    void LateUpdate() => Paint();

    void Paint()
    {
        if (!arena || reflected) return;
        // The existing projectile switches its core to pure white after a successful parry.
        if (gold && core.color == Color.white)
        {
            reflected = true;
            StopWake();
            painted.enabled = false;
            NativeVisible(true);
            arena.BreakAt(transform.position, Ice, core.sortingLayerID, core.sortingOrder);
            return;
        }
        var velocity = body.linearVelocity;
        painted.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
        painted.sprite = strip[(int)((Time.time - born) * 12f) % strip.Length];
        if (wake != null) wake.tip = transform.position;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // Let the projectile decide which collisions consume it. Only its destruction
        // on the contact frame makes this an impact (timeouts and stage cleanup stay quiet).
        if (!other.isTrigger || other.GetComponentInParent<IDamageable>() != null)
        {
            contactFrame = Time.frameCount;
            contactPoint = transform.position;
        }
    }

    void OnDestroy()
    {
        StopWake();
        if (arena && arena.isActiveAndEnabled && core && contactFrame == Time.frameCount)
            arena.BreakAt(contactPoint, reflected ? Ice : gold ? new Color(1f,.83f,.47f) : new Color(1f,.18f,.20f),
                          core.sortingLayerID, core.sortingOrder);
    }
}
