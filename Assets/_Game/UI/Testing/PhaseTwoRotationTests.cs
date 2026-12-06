#if UNITY_EDITOR || PHASE_TWO_ROTATION_TEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runs the normal rotation in Main, then stages repeatable projectile contacts in the rematch.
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
        deadline = Time.time + 27;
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
        // Legacy attacks can interleave with the duel rotation. Time out a stalled rotation per move.
        const float maxWaitPerDuelAttack = 52f;
        deadline = Time.time + maxWaitPerDuelAttack;
        while (casts.Count < 8 && Time.time < deadline)
        {
            if (health.CurrentHealth < health.maxHealth) health.Heal(health.maxHealth);
            var cast = ObservedCast(boss);
            if (cast.HasValue && cast != previous)
            {
                casts.Add(cast.Value);
                deadline = Time.time + maxWaitPerDuelAttack;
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
        bool sawVictoryDance = false;
        deadline = Time.unscaledTime + 40f;
        while (flow.State != GameFlowState.Victory && Time.unscaledTime < deadline)
        {
            sawVictoryDance |= flow.IsPlayingVictoryCutscene;
            yield return null;
        }
        Check(sawVictoryDance && flow.State == GameFlowState.Victory, "victory dance finishes on the result screen");
        PressFightAgain();
        yield return null; yield return null;
        var next = flow.ActiveBoss ? flow.ActiveBoss.GetComponent<BossController>() : null;
        Check(next && next != boss && !next.DuelSwordDrawn && GameEvents.BossPhase == 1 &&
              GameEvents.BossHealth.Current == max && !GameObject.Find("Archfall blades"),
              "retry creates a fresh first-phase boss with full health and a planted sword");
        if (next && next != boss)
        {
            var retryHealth = flow.ActiveStage.GetComponentInChildren<PlayerHealth>();
            yield return CheckBurst(next, retryHealth, false);
            retryHealth.Heal(retryHealth.maxHealth);
            yield return new WaitForSeconds(retryHealth.hurtInvincibleDuration + Time.fixedDeltaTime);
            yield return CheckBurst(next, retryHealth, true);
            yield return CheckRetryCollapse(next, retryHealth);
            // Finish this fight with a defeat and retry via the other result screen.
            retryHealth.TakeDamage(new DamageInfo(retryHealth.maxHealth, next.gameObject));
            Check(flow.State == GameFlowState.Defeat, "defeat opens the result screen");
            PressFightAgain();
            yield return null; yield return null;
            if (flow.ActiveBoss && flow.ActiveBoss.GetComponent<BossController>() != next)
                yield return CheckRetryCollapse(flow.ActiveBoss.GetComponent<BossController>(), flow.ActiveStage.GetComponentInChildren<PlayerHealth>());
            else Check(false, "defeat retry creates a new boss");
        }
        GameEvents.BossPhaseChanged -= CountPhase;
        File.AppendAllText(resultPath, failed ? "FAILED" : "ALL PASS");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit(failed ? 1 : 0);
#endif
    }

    void PressFightAgain()
    {
        var retry = FindObjectsByType<Button>().FirstOrDefault(b => b.name == "Retry" && b.isActiveAndEnabled);
        Check(retry && retry.interactable, "Fight again is available on the result screen");
        if (retry && retry.interactable) retry.onClick.Invoke();
    }

    IEnumerator CheckBurst(BossController boss, PlayerHealth health, bool protectMiddleShot)
    {
        var body = health.GetComponent<Rigidbody2D>();
        body.position = new Vector2(boss.transform.position.x - 3.5f, body.position.y);
        health.transform.position = body.position;
        Physics2D.SyncTransforms();
        if (!health.TryGetComponent<BurstContactCounter>(out var contacts))
            contacts = health.gameObject.AddComponent<BurstContactCounter>();
        contacts.Shots.Clear();
        float startingHealth = health.CurrentHealth;
        var healthAfterEachShot = new List<float>();
        boss.ForceAttack(BossState.BurstAttack);
        float deadline = Time.time + 3f;
        while (contacts.Shots.Count < 3 && Time.time < deadline)
        {
            int previousCount = contacts.Shots.Count;
            yield return null;
            if (contacts.Shots.Count == previousCount) continue;
            healthAfterEachShot.Add(health.CurrentHealth);
            health.ExtraInvincible = protectMiddleShot && contacts.Shots.Count == 1;
        }
        health.ExtraInvincible = false;
        float afterFirst = startingHealth - 15f;
        float afterSecond = protectMiddleShot ? afterFirst : afterFirst - 15f;
        var expected = new[] { afterFirst, afterSecond, afterSecond - 15f };
        Check(healthAfterEachShot.SequenceEqual(expected),
              (protectMiddleShot ? "protecting the middle bullet" : "three unguarded bullets") +
              ": " + contacts.Shots.Count + " projectile contacts, HP " + startingHealth + " -> " + string.Join(" -> ", healthAfterEachShot));
        float after = health.CurrentHealth;
        health.TakeDamage(new DamageInfo(1f, boss.gameObject));
        Check(health.CurrentHealth == after, "ordinary damage still respects the post-hit grace period");
    }

    IEnumerator CheckRetryCollapse(BossController boss, PlayerHealth health)
    {
        health.ExtraInvincible = true;
        var actor = boss.transform.Find("Duel poses/Duelist").GetComponent<SpriteRenderer>();
        boss.TakeDamage(new DamageInfo(GameEvents.BossHealth.Maximum * .5f, health.gameObject));
        var frames = new HashSet<int>();
        float proneTime = 0f;
        float deadline = Time.time + 15f;
        bool sawCloseup = false, sawRise = false, sawReach = false;
        var camera = Camera.main;
        RawImage closeup = null;
        while (boss.IntroBeat != DuelAwakeningFx.Beat.Grip && Time.time < deadline)
        {
            yield return null;
            if (!closeup)
                closeup = GameObject.Find("Phase-two cinematic (A)/Close-up")?.GetComponent<RawImage>();
            bool showingEyes = closeup && closeup.isActiveAndEnabled && closeup.canvas.isActiveAndEnabled &&
                closeup.texture && closeup.texture.name == "CutinAwaken" && closeup.color.a > .9f;
            sawCloseup |= proneTime > 0f && showingEyes;
            var viewport = camera.WorldToViewportPoint(actor.bounds.center);
            if (viewport.z <= 0f || viewport.x <= 0f || viewport.x >= 1f || viewport.y <= .11f || viewport.y >= .89f) continue;
            var sprite = actor.sprite;
            if (!actor.enabled || actor.forceRenderingOff || !sprite || sprite.texture.name != "AwakeningMotion") continue;
            var rect = sprite.rect;
            int frame = 12 * Mathf.RoundToInt((sprite.texture.height - rect.yMax) / rect.height) +
                        Mathf.RoundToInt(rect.x / rect.width);
            if (frame <= DuelSwordRig.RiseStartFrame) frames.Add(frame);
            if (frame == DuelSwordRig.RiseStartFrame && !showingEyes) proneTime += Time.deltaTime;
            if (sawCloseup && frame > DuelSwordRig.NoticeFrame && frame < DuelSwordRig.ReachFrame) sawRise = true;
            if (sawRise && frame >= DuelSwordRig.ReachFrame && frame < DuelSwordRig.RecoveryFrames - 1) sawReach = true;
        }
        Check(frames.Count >= 12 && proneTime >= .25f && boss.IntroBeat == DuelAwakeningFx.Beat.Grip,
              "retry shows the fall and holds the prone pose before the grip: " + frames.Count +
              " distinct collapse cels, last collapse cel " + (frames.Count > 0 ? frames.Max() : -1) + ", prone " + proneTime.ToString("F2") + "s");
        Check(sawCloseup && sawRise && sawReach && boss.IntroBeat == DuelAwakeningFx.Beat.Grip,
              "retry plays the awake close-up, rises, reaches and grips in order: " + sawCloseup + ", " + sawRise + ", " + sawReach);
        health.ExtraInvincible = false;
    }
}

// Count distinct physical projectiles even when player invulnerability prevents a health event.
internal sealed class BurstContactCounter : MonoBehaviour
{
    internal readonly HashSet<BossBullet> Shots = new HashSet<BossBullet>();

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<BossBullet>(out var bullet)) Shots.Add(bullet);
    }
}
#endif
