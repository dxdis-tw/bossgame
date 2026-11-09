using System;
using UnityEngine;

/// <summary>
/// 全遊戲共用的事件。各系統透過這裡溝通，不需要直接找到對方的物件。
///
/// 發出事件：GameEvents.RaisePlayerDamageDealt(10f);
/// 監聽事件：
///   void OnEnable()  { GameEvents.PlayerDamageDealt += OnDamageDealt; }
///   void OnDisable() { GameEvents.PlayerDamageDealt -= OnDamageDealt; }
/// （一定要在 OnDisable 取消監聽，不然物件刪掉後會出錯）
/// </summary>
public static class GameEvents
{
    public static MeterSnapshot PlayerHealth { get; private set; }
    public static MeterSnapshot BossHealth { get; private set; }
    public static MeterSnapshot UltimateCharge { get; private set; }
    public static int BossPhase { get; private set; } = 1;

    /// <summary>B 在蓄力變動及消耗大招後回報目前值與上限；UI 不自行累積傷害。</summary>
    public static event Action<float, float> UltimateChargeChanged;

    /// <summary>玩家對敵人造成傷害（參數：傷害量）。給大招條累積用。</summary>
    public static event Action<float> PlayerDamageDealt;

    /// <summary>玩家彈刀成功。給特效、音效、hitstop 用。</summary>
    public static event Action PlayerParried;

    /// <summary>玩家血量改變（參數：目前血量、最大血量）。給血條用。</summary>
    public static event Action<float, float> PlayerHealthChanged;

    /// <summary>Boss 血量改變（參數：目前血量、最大血量）。給血條用。</summary>
    public static event Action<float, float> BossHealthChanged;

    /// <summary>Boss 進入新階段（參數：階段編號，1 或 2）。</summary>
    public static event Action<int> BossPhaseChanged;

    /// <summary>玩家死亡。</summary>
    public static event Action PlayerDied;

    /// <summary>Boss 死亡。</summary>
    public static event Action BossDied;

    public static void RaisePlayerDamageDealt(float amount) => PlayerDamageDealt?.Invoke(amount);
    public static void RaisePlayerParried() => PlayerParried?.Invoke();
    public static void RaisePlayerHealthChanged(float current, float max)
    {
        PlayerHealth = new MeterSnapshot(current, max);
        PlayerHealthChanged?.Invoke(PlayerHealth.Current, PlayerHealth.Maximum);
    }
    public static void RaiseBossHealthChanged(float current, float max)
    {
        BossHealth = new MeterSnapshot(current, max);
        BossHealthChanged?.Invoke(BossHealth.Current, BossHealth.Maximum);
    }
    public static void RaiseUltimateChargeChanged(float current, float max)
    {
        UltimateCharge = new MeterSnapshot(current, max);
        UltimateChargeChanged?.Invoke(UltimateCharge.Current, UltimateCharge.Maximum);
    }
    public static void RaiseBossPhaseChanged(int phase)
    {
        BossPhase = Mathf.Max(1, phase);
        BossPhaseChanged?.Invoke(BossPhase);
    }
    public static void RaisePlayerDied() => PlayerDied?.Invoke();
    public static void RaiseBossDied() => BossDied?.Invoke();

    /// <summary>D 在新一輪開始前清除快照，保留場景中現有的訂閱者。</summary>
    public static void ResetSessionState()
    {
        PlayerHealth = default;
        BossHealth = default;
        UltimateCharge = default;
        BossPhase = 1;
    }

    // 關閉 Domain Reload 時也不沿用上一輪 Play 的 static 訂閱及數值。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        PlayerDamageDealt = null;
        PlayerParried = null;
        PlayerHealthChanged = null;
        BossHealthChanged = null;
        BossPhaseChanged = null;
        UltimateChargeChanged = null;
        PlayerDied = null;
        BossDied = null;
        ResetSessionState();
    }
}
