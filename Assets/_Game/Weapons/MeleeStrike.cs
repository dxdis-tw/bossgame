using System.Collections.Generic;
using UnityEngine;

/// <summary>近戰刀劍共用的單段命中與短距離推進。</summary>
internal sealed class MeleeStrike
{
    internal const float DefaultDamage = 12f;
    readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
    readonly RaycastHit2D[] castHits = new RaycastHit2D[16];
    float advanceRemaining, advanceTime;

    internal void ResetTargets() => hitTargets.Clear();

    internal void StartAdvance(float distance, float duration)
    {
        advanceRemaining = distance;
        advanceTime = duration;
    }

    internal void StopAdvance() => advanceRemaining = 0f;

    internal void ApplyAdvance(Rigidbody2D body, int facing)
    {
        if (advanceRemaining <= 0f) return;
        float step = advanceRemaining * Mathf.Min(1f, Time.fixedDeltaTime / Mathf.Max(.001f, advanceTime));
        Vector2 direction = Vector2.right * facing;
        var filter = ContactFilter2D.noFilter;
        filter.useTriggers = false;
        int count = body.Cast(direction, filter, castHits, step + .02f);
        for (int i = 0; i < count; i++)
            step = Mathf.Min(step, Mathf.Max(0f, castHits[i].distance - .02f));
        body.position += direction * step;
        advanceRemaining -= step;
        advanceTime -= Time.fixedDeltaTime;
        if (step <= 0f || advanceTime <= 0f) StopAdvance();
    }

    internal void DealDamage(PlayerController player, int facing, Vector2 offset, Vector2 size,
        LayerMask targetLayers, float damage)
    {
        Vector2 center = (Vector2)player.transform.position + new Vector2(offset.x * facing, offset.y);
        foreach (var collider in Physics2D.OverlapBoxAll(center, size, 0f, targetLayers))
        {
            if (collider.transform.IsChildOf(player.transform)) continue;
            var target = collider.GetComponentInParent<IDamageable>();
            if (target == null || target is PlayerHealth || !hitTargets.Add(target)) continue;

            // Boss 轉場或無敵時不會扣血。大招條只計入 Boss 實際受到的傷害。
            bool onBoss = collider.GetComponentInParent<BossController>() != null;
            float before = GameEvents.BossHealth.Current;
            target.TakeDamage(new DamageInfo(damage, player.gameObject));
            float dealt = onBoss ? before - GameEvents.BossHealth.Current : damage;
            if (!onBoss || dealt > 0f) GameEvents.RaisePlayerDamageDealt(dealt);
        }
    }
}
