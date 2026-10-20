using System;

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
    public static void RaisePlayerHealthChanged(float current, float max) => PlayerHealthChanged?.Invoke(current, max);
    public static void RaiseBossHealthChanged(float current, float max) => BossHealthChanged?.Invoke(current, max);
    public static void RaiseBossPhaseChanged(int phase) => BossPhaseChanged?.Invoke(phase);
    public static void RaisePlayerDied() => PlayerDied?.Invoke();
    public static void RaiseBossDied() => BossDied?.Invoke();
}
