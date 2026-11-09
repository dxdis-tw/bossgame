using System;
using UnityEngine;

/// <summary>只放在 Test_D；模擬尚未交付的 B／C 事件，不放進正式 Main。</summary>
public sealed class DIntegrationSandbox : MonoBehaviour
{
    [Tooltip("Test_D 的流程元件")]
    public GameFlowController flow;
    [Tooltip("只供自動測試驗證武器掛點的空白 Prefab")]
    public GameObject weaponFixture;
    [Tooltip("只供自動測試驗證 Boss 掛點的空白 Prefab")]
    public GameObject bossFixture;
    GameObject initializedStage;

    void OnEnable() => flow.StateChanged += OnStateChanged;
    void OnDisable() => flow.StateChanged -= OnStateChanged;

    void Start()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dIntegrationTests") >= 0)
            StartCoroutine(DIntegrationSmokeTests.Run(flow, this));
    }

    void OnStateChanged()
    {
        if (flow.State != GameFlowState.Battle || initializedStage == flow.ActiveStage) return;
        initializedStage = flow.ActiveStage;
        GameEvents.RaiseBossHealthChanged(500f, 500f);
        GameEvents.RaiseBossPhaseChanged(1);
        GameEvents.RaiseUltimateChargeChanged(0f, 100f);
    }

    public void HitPlayer()
    {
        if (flow.State != GameFlowState.Battle) return;
        flow.ActiveStage.GetComponentInChildren<PlayerHealth>()?.TakeDamage(new DamageInfo(25f, gameObject));
    }

    public void HitBoss()
    {
        if (flow.State != GameFlowState.Battle) return;
        float remaining = Mathf.Max(0f, GameEvents.BossHealth.Current - 100f);
        GameEvents.RaiseBossHealthChanged(remaining, 500f);
        GameEvents.RaisePlayerDamageDealt(100f);
        if (remaining <= 0f) GameEvents.RaiseBossDied();
    }

    public void PhaseTwo() { if (flow.State == GameFlowState.Battle) GameEvents.RaiseBossPhaseChanged(2); }
    public void Charge() { if (flow.State == GameFlowState.Battle) GameEvents.RaiseUltimateChargeChanged(GameEvents.UltimateCharge.Current + 25f, 100f); }
    public void UseUltimate() { if (flow.State == GameFlowState.Battle && GameEvents.UltimateCharge.Normalized >= 1f) GameEvents.RaiseUltimateChargeChanged(0f, 100f); }
    public void Win() { if (flow.State == GameFlowState.Battle) GameEvents.RaiseBossDied(); }
    public void Lose() { if (flow.State == GameFlowState.Battle) GameEvents.RaisePlayerDied(); }
}
