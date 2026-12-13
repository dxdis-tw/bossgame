using UnityEngine;

// Only the bright leading rim has a hurtbox. Weapons can reach it before it touches the player.
internal sealed class DuelMoonwaveContact : MonoBehaviour, IDamageable, IParryable
{
    const float Damage = 24f;
    BoxCollider2D rim;
    Rigidbody2D body;
    PlayerHealth player;
    Collider2D playerShape;
    Bounds previous;
    bool tracking, hitPlayer;
    public bool Broken { get; private set; }
    public bool Parried { get; private set; }

    public void Prepare(PlayerHealth target)
    {
        player = target;
        playerShape = target ? target.GetComponent<Collider2D>() : null;
        body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0;
        rim = gameObject.AddComponent<BoxCollider2D>();
        rim.isTrigger = true;
        rim.enabled = false;
    }

    public void Track(Vector2 position, Vector2 size, bool dangerous)
    {
        if (Broken || Time.timeScale <= 0) return;
        body.position = position;
        Vector3 scale = transform.lossyScale;
        rim.size = new Vector2(size.x / Mathf.Abs(scale.x), size.y / Mathf.Abs(scale.y));
        rim.enabled = true;
        var current = new Bounds(position, size);
        if (dangerous && !hitPlayer && player && !player.IsDead && playerShape && playerShape.enabled)
        {
            // Sweep between render samples as well as testing the live front, including at low frame rates.
            var swept = current;
            if (tracking) swept.Encapsulate(previous);
            var target = playerShape.bounds;
            if (swept.min.x <= target.max.x && swept.max.x >= target.min.x &&
                swept.min.y <= target.max.y && swept.max.y >= target.min.y)
            {
                hitPlayer = true;
                player.TakeDamage(DamageInfo.BossAttack(Damage, gameObject, true));
            }
        }
        previous = current;
        tracking = true;
    }

    public void Clear()
    {
        rim.enabled = false;
        tracking = false;
    }

    public void TakeDamage(DamageInfo hit)
    {
        if (!rim.enabled || Broken || !player || !hit.source || !(hit.amount > 0) || Time.timeScale <= 0) return;
        var source = hit.source;
        if (source != player.gameObject && !source.transform.IsChildOf(player.transform) &&
            !source.GetComponent<Arrow>() && !source.GetComponent<UltimateArrow>()) return;
        Broken = true;
        Clear();
    }

    public void OnParried(GameObject parrier)
    {
        if (!rim.enabled || Broken || !player || parrier != player.gameObject) return;
        Broken = Parried = true;
        Clear();
    }
}
