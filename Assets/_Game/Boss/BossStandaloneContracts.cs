using System;
using UnityEngine;

// SAMPLE PROJECT ONLY: remove this file when merging with A/D shared combat code.
public interface IParryable { void OnParried(GameObject parrier); }
public interface IDamageable { void TakeDamage(DamageInfo info); }
[Serializable]
public struct DamageInfo
{
    public float amount;
    public GameObject source;
    public bool canBeParried;
    public DamageInfo(float amount, GameObject source, bool canBeParried)
    { this.amount = amount; this.source = source; this.canBeParried = canBeParried; }
}
public static class GameEvents
{
    public static event Action<float, float> BossHealthChanged;
    public static event Action<int> BossPhaseChanged;
    public static event Action BossDied;
    public static void RaiseBossHealthChanged(float hp, float max) => BossHealthChanged?.Invoke(hp, max);
    public static void RaiseBossPhaseChanged(int phase) => BossPhaseChanged?.Invoke(phase);
    public static void RaiseBossDied() => BossDied?.Invoke();
}
