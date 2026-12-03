#if UNITY_EDITOR || PHASE_TWO_ROTATION_TEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs in Main using normal arena entry, damage, recovery and AI. No force-attack or preview calls.
internal sealed class PhaseTwoRotationTests : MonoBehaviour
{
    readonly List<string> results = new List<string>();
    string resultPath;
    int phaseEvents;
    bool failed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] args = Environment.GetCommandLineArgs();
        int flag = Array.IndexOf(args, "-check-rotation");
        if (flag < 0 || flag + 1 >= args.Length) return;
        var test = new GameObject("Phase two rotation checks").AddComponent<PhaseTwoRotationTests>();
        test.resultPath = args[flag + 1];
    }

    void Check(bool condition, string message)
    {
        results.Add((condition ? "PASS " : "FAIL ") + message);
        failed |= !condition;
        File.WriteAllLines(resultPath, results);
    }

    static BossState? ObservedCast(BossController boss)
    {
        if (boss.ActiveArchfall != null) return BossState.Archfall;
        if (boss.ThreadDisplay != null && boss.ThreadDisplay.Elapsed >= 0) return BossState.SilverThread;
        if (boss.RisingBeat != null) return BossState.RisingCut;
        return null;
    }

    void RecordEngineError(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            Check(false, message + "\n" + stack);
    }

    void OnDestroy() { Application.logMessageReceived -= RecordEngineError; }

    void CountPhase(int phase) { if (phase == 2) phaseEvents++; }

    IEnumerator Start()
    {
        Application.logMessageReceived += RecordEngineError;
        Application.runInBackground = true;
        Time.captureFramerate = 48;
        yield return null;
        yield return null;
        var flow = FindAnyObjectByType<GameFlowController>();
        Check(flow && SceneManager.GetActiveScene().name == "Main" && !flow.simulationMode &&
              flow.State == GameFlowState.Title && !flow.ActiveBoss, "retail Main opens on the title screen");
        flow.playVictoryCutscene = false;
        flow.StartRun();
        var selection = flow.ActiveStage.GetComponentInChildren<CorridorWeaponSelection>();
        flow.SelectWeapon(selection.weaponPrefabs.First(w => w && w.name.Contains("Uchigatana")));
        Check(flow.TryEnterArenaThroughGate(), "weapon selection and corridor gate accept entry");
        float deadline = Time.unscaledTime + 6;
        while (!flow.ActiveBoss && Time.unscaledTime < deadline) yield return null;
        yield return null;
        var boss = flow.ActiveBoss.GetComponent<BossController>();
        var health = flow.ActiveStage.GetComponentInChildren<PlayerHealth>();
        Check(boss && !boss.DuelSwordDrawn && GameEvents.BossPhase == 1, "real Boss prefab starts with the sword planted");
        yield return new WaitForSeconds(1.48f);
        Check(FindObjectsByType<BossBullet>().Any(b => b.BelongsToBoss(boss)), "phase one fires before the health transition");
        GameEvents.BossPhaseChanged += CountPhase;
        float max = GameEvents.BossHealth.Maximum;
        boss.TakeDamage(new DamageInfo(max*.5f, health.gameObject));
        bool outward = false, returning = false, guard = false;
        deadline = Time.time + 17;
        while (!guard && Time.time < deadline)
        {
            if (health.CurrentHealth < health.maxHealth) health.Heal(health.maxHealth);
            outward |= boss.ThunderCut == 1;
            returning |= boss.ThunderCut == 2;
            guard = boss.HoldingPhaseTwoGuard;
            yield return null;
        }
        Check(phaseEvents == 1 && outward && returning && guard && boss.DuelBladeAtHand,
              "half health equips the sword and plays both lightning cuts once");
        // Test immediately above the low-health boundary before crossing to exactly 25%.
        boss.TakeDamage(new DamageInfo(GameEvents.BossHealth.Current - max*.25f - 1f, health.gameObject));
        var casts = new List<BossState>();
        BossState? previous = null;
        bool paused = false, replayed = false, allArmed = true;
        deadline = Time.time + 52;
        while (casts.Count < 8 && Time.time < deadline)
        {
            if (health.CurrentHealth < health.maxHealth) health.Heal(health.maxHealth);
            var cast = ObservedCast(boss);
            if (cast.HasValue && cast != previous)
            {
                casts.Add(cast.Value);
                if (casts.Count == 4) boss.TakeDamage(new DamageInfo(1f, health.gameObject));
            }
            if (cast.HasValue) allArmed &= boss.DuelBladeAtHand;
            previous = cast;
            replayed |= boss.ThunderCut != 0;
            if (!paused && boss.ThreadDisplay != null && boss.ThreadDisplay.Elapsed >= BossController.ThreadLock)
            {
                flow.TogglePause(); yield return null;
                float age = boss.ThreadDisplay.Elapsed;
                for (int i = 0; i < 12; i++) yield return null;
                Check(flow.State == GameFlowState.Paused && Mathf.Approximately(age, boss.ThreadDisplay.Elapsed), "pause freezes the automatic silver thread");
                flow.TogglePause(); paused = true;
            }
            yield return null;
        }
        var expected = new[]{ BossState.RisingCut, BossState.Archfall, BossState.RisingCut, BossState.Archfall,
                              BossState.SilverThread, BossState.RisingCut, BossState.Archfall, BossState.SilverThread };
        Check(casts.SequenceEqual(expected), "automatic casts: " + string.Join(", ", casts));
        Check(allArmed && paused && !replayed && phaseEvents == 1, "guard cycles retain the sword without replaying the opening");
        boss.TakeDamage(new DamageInfo(max, health.gameObject));
        deadline = Time.unscaledTime + 16;
        while (flow.State != GameFlowState.Victory && Time.unscaledTime < deadline) yield return null;
        Check(flow.State == GameFlowState.Victory, "defeating the casting boss reaches victory");
        flow.RetryBattle(); yield return null; yield return null;
        var next = flow.ActiveBoss.GetComponent<BossController>();
        Check(next && next != boss && !next.DuelSwordDrawn && GameEvents.BossPhase == 1 &&
              GameEvents.BossHealth.Current == max && !GameObject.Find("Archfall blades"),
              "retry creates a fresh first-phase boss with full health and a planted sword");
        GameEvents.BossPhaseChanged -= CountPhase;
        File.AppendAllText(resultPath, failed ? "FAILED" : "ALL PASS");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit(failed ? 1 : 0);
#endif
    }
}
#endif
