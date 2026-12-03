#if PHASE_TWO_TRIAL
using System;
using System.Collections;
using System.Linq;
using UnityEngine;

internal sealed class PhaseTwoQuickstart : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Environment.GetCommandLineArgs().Contains("-full-game"))
            new GameObject("Phase two quickstart").AddComponent<PhaseTwoQuickstart>();
    }
#if ARCHFALL_DEMO || RISING_CUT_DEMO || SILVER_THREAD_DEMO
    void Update()
    {
        var kb=UnityEngine.InputSystem.Keyboard.current;
        if(kb==null || !kb.f6Key.wasPressedThisFrame) return;
        var flow=FindAnyObjectByType<GameFlowController>();
        if(flow && flow.State==GameFlowState.Battle && flow.ActiveBoss)
#if SILVER_THREAD_DEMO
            flow.ActiveBoss.GetComponent<BossController>().PreviewSilverThread();
#elif RISING_CUT_DEMO
            flow.ActiveBoss.GetComponent<BossController>().PreviewRisingCut();
#else
            flow.ActiveBoss.GetComponent<BossController>().PreviewArchfall();
#endif
    }
#endif
    IEnumerator Start()
    {
        yield return null; yield return null;
        var flow=FindAnyObjectByType<GameFlowController>();
        flow.StartRun();
        var weapons=flow.ActiveStage.GetComponentInChildren<CorridorWeaponSelection>();
        flow.SelectWeapon(weapons.weaponPrefabs.First(x=>x && x.name.Contains("Uchigatana")));
        flow.BeginBattle();
        GameObject last = null;
        while (flow != null)
        {
            yield return null;
            var current = flow.ActiveBoss;
            if (current == null || current == last || flow.State != GameFlowState.Battle) continue;
            last = current;
            yield return null; yield return null;
            if (!current || flow.ActiveBoss != current) continue;
            var boss = current.GetComponent<BossController>();
            boss.HoldForAttackPreview = true;
            var player = flow.ActiveStage.GetComponentInChildren<PlayerHealth>();
            var rb = player.GetComponent<Rigidbody2D>();
            rb.position = new Vector2(boss.transform.position.x - 3f, rb.position.y);
            player.transform.position = rb.position;
            Physics2D.SyncTransforms();
            yield return new WaitForSeconds(1.48f);
            if (boss && player && !player.IsDead && flow.State == GameFlowState.Battle && GameEvents.BossPhase < 2)
                boss.TakeDamage(new DamageInfo(Mathf.Max(0, GameEvents.BossHealth.Current - GameEvents.BossHealth.Maximum * .5f), player.gameObject));
#if ARCHFALL_DEMO || RISING_CUT_DEMO || SILVER_THREAD_DEMO
            while(boss && current==flow.ActiveBoss && !boss.HoldingPhaseTwoGuard && (flow.State==GameFlowState.Battle || flow.State==GameFlowState.Paused))
                yield return null;
            if(boss && flow.ActiveBoss==current && boss.HoldingPhaseTwoGuard)
            {
                yield return new WaitForSeconds(.70f);
                if(boss && flow.ActiveBoss==current && flow.State==GameFlowState.Battle)
#if SILVER_THREAD_DEMO
                    { if (!Environment.GetCommandLineArgs().Contains("-record-silver")) boss.PreviewSilverThread(); }
#elif RISING_CUT_DEMO
                    { if (!Environment.GetCommandLineArgs().Contains("-record-rising")) boss.PreviewRisingCut(); }
#else
                    boss.PreviewArchfall();
#endif
            }
#endif
        }
    }
}
#endif