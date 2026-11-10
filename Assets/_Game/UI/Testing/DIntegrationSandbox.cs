using System;
using UnityEngine;

/// <summary>只放在 Test_D；可切換 UI 事件模擬與 C 實際 Boss 程式，不放進正式 Main。</summary>
public sealed class DIntegrationSandbox : MonoBehaviour
{
    [Tooltip("Test_D 的流程元件")]
    public GameFlowController flow;
    [Tooltip("只供自動測試驗證武器掛點的空白 Prefab")]
    public GameObject weaponFixture;
    [Tooltip("只供自動測試驗證 Boss 掛點的空白 Prefab")]
    public GameObject bossFixture;
    public bool UsesTeamBoss { get; private set; }
    public BossController TeamBoss { get; private set; }
    GameObject initializedStage;

    void OnEnable() => flow.StateChanged += OnStateChanged;
    void OnDisable() => flow.StateChanged -= OnStateChanged;

    void Start()
    {
        var args = Environment.GetCommandLineArgs();
        if (Array.IndexOf(args, "-dHudCapture") >= 0)
            StartCoroutine(DHudPreviewCapture.Run(flow));
        else if (Array.IndexOf(args, "-cBossTests") >= 0)
            StartCoroutine(CBossIntegrationTests.Run(flow, this));
        else if (Array.IndexOf(args, "-dIntegrationTests") >= 0)
            StartCoroutine(DIntegrationSmokeTests.Run(flow, this));
        else if (Array.IndexOf(args, "-cBossPreview") >= 0)
            StartTeamBossPreview();
    }

    void OnStateChanged()
    {
        if (flow.State != GameFlowState.Battle || initializedStage == flow.ActiveStage) return;
        initializedStage = flow.ActiveStage;
        if (UsesTeamBoss) SpawnTeamBoss();
        else GameEvents.RaiseBossHealthChanged(500f, 500f);
        GameEvents.RaiseBossPhaseChanged(1);
        GameEvents.RaiseUltimateChargeChanged(0f, 100f);
    }

    public void StartTeamBossPreview()
    {
        if (!flow.simulationMode) return;
        flow.ReturnToTitle();
        UsesTeamBoss = true;
        flow.StartRun();
        flow.BeginBattle();
    }

    void SpawnTeamBoss()
    {
        // C 尚未交付 Prefab：沿用 D 的測試外觀，攻擊、血量與階段完全由 C 的程式執行。
        var display = flow.ActiveStage.transform.Find("Test Boss Display");
        if (display == null) throw new InvalidOperationException("Test_D Boss display is missing.");
        var body = display.gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        var collider = display.gameObject.AddComponent<BoxCollider2D>();
        collider.size = display.GetComponent<SpriteRenderer>().size;
        TeamBoss = display.gameObject.AddComponent<BossController>();
        flow.ActiveStage.GetComponentInChildren<PlayerHealth>().hurtInvincibleDuration = .6f;
    }

    public void HitPlayer()
    {
        if (flow.State != GameFlowState.Battle) return;
        flow.ActiveStage.GetComponentInChildren<PlayerHealth>()?.TakeDamage(new DamageInfo(25f, gameObject));
    }

    public void HitBoss()
    {
        if (flow.State != GameFlowState.Battle) return;
        if (UsesTeamBoss)
        {
            if (TeamBoss != null) TeamBoss.TakeDamage(new DamageInfo(100f, gameObject));
            return;
        }
        float remaining = Mathf.Max(0f, GameEvents.BossHealth.Current - 100f);
        GameEvents.RaiseBossHealthChanged(remaining, 500f);
        GameEvents.RaisePlayerDamageDealt(100f);
        if (remaining <= 0f) GameEvents.RaiseBossDied();
    }

    public void PhaseTwo()
    {
        if (flow.State != GameFlowState.Battle) return;
        if (UsesTeamBoss && TeamBoss != null)
            TeamBoss.TakeDamage(new DamageInfo(Mathf.Max(0f, GameEvents.BossHealth.Current - GameEvents.BossHealth.Maximum * .5f), gameObject));
        else GameEvents.RaiseBossPhaseChanged(2);
    }
    public void Charge() { if (flow.State == GameFlowState.Battle) GameEvents.RaiseUltimateChargeChanged(GameEvents.UltimateCharge.Current + 25f, 100f); }
    public void UseUltimate() { if (flow.State == GameFlowState.Battle && GameEvents.UltimateCharge.Normalized >= 1f) GameEvents.RaiseUltimateChargeChanged(0f, 100f); }
    public void Win()
    {
        if (flow.State != GameFlowState.Battle) return;
        if (UsesTeamBoss && TeamBoss != null) TeamBoss.TakeDamage(new DamageInfo(GameEvents.BossHealth.Current, gameObject));
        else GameEvents.RaiseBossDied();
    }
    public void Lose() { if (flow.State == GameFlowState.Battle) GameEvents.RaisePlayerDied(); }
}
