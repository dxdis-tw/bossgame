using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>D 對 C 公開介面的實機驗收；不改 C 的程式，也不冒充 C 尚未交付的 Prefab。</summary>
public static class CBossIntegrationTests
{
    static readonly List<string> results = new List<string>();
    static readonly HashSet<string> runtimeErrors = new HashSet<string>();
    static int failures;

    public static IEnumerator Run(GameFlowController flow, DIntegrationSandbox sandbox)
    {
        Application.runInBackground = true;
        results.Clear(); runtimeErrors.Clear(); failures = 0;
        Application.logMessageReceived += CaptureError;
        var steps = Verify(flow, sandbox);
        while (true)
        {
            object current = null;
            bool more = false;
            try { more = steps.MoveNext(); if (more) current = steps.Current; }
            catch (Exception error) { Check(false, "Test aborted: " + error); }
            if (!more) break;
            yield return current;
        }
        (steps as IDisposable)?.Dispose();
        Application.logMessageReceived -= CaptureError;
        foreach (string error in runtimeErrors) Check(false, "Runtime error: " + error);
        string summary = failures == 0 ? $"PASS: {results.Count} assertions" :
            $"FAIL: {failures} failed, {results.Count - failures} passed";
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-dResultsFile");
        if (index >= 0 && index + 1 < args.Length)
            File.WriteAllText(args[index + 1], summary + "\n" + string.Join("\n", results));
        Debug.Log(summary);
        Application.Quit(failures == 0 ? 0 : 1);
    }

    static IEnumerator Verify(GameFlowController flow, DIntegrationSandbox sandbox)
    {
        yield return null;
        flow.playVictoryCutscene = false;   // 勝利 CG 另外手動看；自動測試只等 Boss 倒下的演出
        var feedback = flow.GetComponent<HitFeedback>();   // 頓幀會改時間速度、手把會震：自動測試關掉
        if (feedback != null) { feedback.hitStop = false; feedback.rumble = false; }
        Check(UnityEngine.Object.FindAnyObjectByType<BossController>() == null, "C test initializer does not create Boss in Test_D title");
        //Check(UnityEngine.Object.FindAnyObjectByType<TestPlayerMock>() == null, "C test initializer does not create mock player in Test_D");
        sandbox.StartTeamBossPreview();
        yield return null;
        yield return null;
        var boss = sandbox.TeamBoss;
        var hud = UnityEngine.Object.FindAnyObjectByType<GameHud>();
        var health = flow.ActiveStage.GetComponentInChildren<PlayerHealth>();
        Check(boss != null && flow.State == GameFlowState.Battle, "C's actual BossController starts inside D's battle");
        Check(GameEvents.BossHealth.Current == 300f && GameEvents.BossHealth.Maximum == 300f, "C initializes real 300 HP through shared events");
        Check(hud.BossFill == 1f, "HUD displays C's initial health");
        Check(boss.transform.Find("FirePoint") != null, "C creates a missing fire point");
        yield return new WaitForSeconds(1.3f);
        var bullets = UnityEngine.Object.FindObjectsByType<BossBullet>(FindObjectsSortMode.None);
        Check(bullets.Length == 3, "Phase one fires three actual C bullets");
        Check(Array.TrueForAll(bullets, b => b.transform.IsChildOf(flow.ActiveStage.transform)), "All C bullets belong to the current stage");
        if (bullets.Length > 0)
        {
            var bullet = bullets[0];
            Vector3 position = bullet.transform.position;
            flow.TogglePause();
            yield return new WaitForSecondsRealtime(.2f);
            Check(bullet != null && Vector3.Distance(position, bullet.transform.position) < .001f, "Pause freezes actual Boss projectiles");
            flow.TogglePause();
        }
        boss.TakeDamage(new DamageInfo(100f, health.gameObject));
        Check(GameEvents.BossHealth.Current == 200f && Mathf.Abs(hud.BossFill - 2f / 3f) < .001f, "Real Boss damage updates HUD");
        int phaseEvents = 0;
        Action<int> onPhase = phase => { if (phase == 2) phaseEvents++; };
        GameEvents.BossPhaseChanged += onPhase;
        boss.TakeDamage(new DamageInfo(50f, health.gameObject));
        boss.TakeDamage(new DamageInfo(10f, health.gameObject));
        Check(GameEvents.BossPhase == 2 && phaseEvents == 1, "Half health starts phase two once despite additional damage");
        Check(hud.EncounterAnnouncementText == "PHASE II", "C phase event reaches the HUD announcement");
        GameEvents.BossPhaseChanged -= onPhase;
        ClearBullets();
        float deadline = Time.unscaledTime + 27f;
        while (!boss.HoldingPhaseTwoGuard && Time.unscaledTime < deadline)
        {
            if (health.CurrentHealth < health.maxHealth) health.Heal(health.maxHealth);
            yield return null;
        }
        Check(boss.HoldingPhaseTwoGuard && boss.DuelSwordDrawn && UnityEngine.Object.FindObjectsByType<BossBullet>(FindObjectsSortMode.None).Length == 0, "Phase two equips the planted blade and completes the opening");
        ClearBullets();
        boss.StopAllCoroutines();
        yield return null;

        // 經過真實的 2D 物理接觸，不以 RaisePlayerDied 等事件代替受傷驗證。
        health.Heal(100f);
        yield return new WaitForSeconds(health.hurtInvincibleDuration + Time.fixedDeltaTime);
        health.hurtInvincibleDuration = 0f;
        float before = health.CurrentHealth;
        var red = SpawnNearPlayer(health, boss, false);
        yield return new WaitForSeconds(.2f);
        Check(red != null || health.CurrentHealth < before, "C can instantiate a damageable projectile");
        Check(health.CurrentHealth == before - 15f, "Unparried red projectile removes 15 HP through collision");
        ClearBullets();
        yield return null;

        var mouse = InputSystem.AddDevice<Mouse>("CBossParryMouse");
        int parries = 0;
        Action onParry = () => parries++;
        GameEvents.PlayerParried += onParry;
        try
        {
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
            yield return null;
            yield return null;
            Check(health.GetComponent<PlayerParry>().IsParryWindowActive, "Right mouse input opens A's actual parry window");
            before = health.CurrentHealth;
            var yellow = SpawnNearPlayer(health, boss, true);
            yield return new WaitForSeconds(.12f);
            Check(health.CurrentHealth == before, "Parried yellow projectile does not damage player");
            Check(parries == 1, "C parry callback completes and raises A's success event");
            var reflectedBody = yellow != null ? yellow.GetComponent<Rigidbody2D>() : null;
            Vector2 bossCenter = boss.GetComponent<Collider2D>().bounds.center;
            Check(reflectedBody && Vector2.Dot(reflectedBody.linearVelocity, bossCenter - reflectedBody.position) > 0f,
                "Reflected projectile survives player collision and heads toward its owner");
            if (reflectedBody)
            {
                Vector2 approach = reflectedBody.linearVelocity.normalized;
                Vector2 position = bossCenter - approach * (boss.GetComponent<Collider2D>().bounds.extents.magnitude + .5f);
                reflectedBody.position = position;
                yellow.transform.position = position;
                Physics2D.SyncTransforms();
                float bossBefore = GameEvents.BossHealth.Current;
                float hitDeadline = Time.time + 1f;
                while (yellow && GameEvents.BossHealth.Current == bossBefore && Time.time < hitDeadline) yield return null;
                Check(GameEvents.BossHealth.Current == bossBefore - 15f,
                    $"Reflected 15-damage projectile hits its owner (HP {bossBefore} to {GameEvents.BossHealth.Current})");
            }
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
        }
        finally
        {
            GameEvents.PlayerParried -= onParry;
            InputSystem.RemoveDevice(mouse);
        }
        ClearBullets();
        boss.TakeDamage(new DamageInfo(1000f, health.gameObject));
        Check(flow.IsWinning && !hud.ResultVisible, "C death plays the finish before D's victory menu");
        yield return new WaitForSecondsRealtime(flow.victoryDelay + .2f);
        Check(flow.State == GameFlowState.Victory && hud.ResultVisible, "C death opens D's victory menu");
        var oldStage = flow.ActiveStage;
        flow.RetryBattle();
        yield return null;
        yield return null;
        Check(oldStage == null && flow.ActiveStage != oldStage, "Retry destroys the previous Boss stage");
        Check(UnityEngine.Object.FindObjectsByType<BossBullet>(FindObjectsSortMode.None).Length == 0, "Retry leaves no old C projectiles");
        Check(GameEvents.BossHealth.Current == 300f && GameEvents.BossPhase == 1, "Retry resets actual Boss health and phase");
        Check(GameEvents.PlayerHealth.Current == 100f && flow.State == GameFlowState.Battle, "Retry restores player and combat");

        boss = sandbox.TeamBoss;
        health = flow.ActiveStage.GetComponentInChildren<PlayerHealth>();
        boss.StopAllCoroutines();
        phaseEvents = 0;
        GameEvents.BossPhaseChanged += onPhase;
        boss.TakeDamage(new DamageInfo(1000f, health.gameObject));
        yield return new WaitForSecondsRealtime(flow.victoryDelay + .2f);
        Check(flow.State == GameFlowState.Victory && phaseEvents == 0, "One-hit kill does not enter phase two");
        GameEvents.BossPhaseChanged -= onPhase;
        flow.RetryBattle();
        yield return null;
        yield return null;
        boss = sandbox.TeamBoss;
        boss.StopAllCoroutines();
        health = flow.ActiveStage.GetComponentInChildren<PlayerHealth>();
        health.TakeDamage(new DamageInfo(90f, boss.gameObject));
        health.hurtInvincibleDuration = 0f;
        yield return new WaitForSeconds(.65f);
        SpawnNearPlayer(health, boss, false);
        yield return new WaitForSecondsRealtime(.3f);
        Check(flow.State == GameFlowState.Defeat && hud.ResultVisible, "Lethal C projectile opens D's defeat menu");
        flow.ReturnToTitle();
        yield return null;
        Check(UnityEngine.Object.FindAnyObjectByType<BossController>() == null &&
            UnityEngine.Object.FindObjectsByType<BossBullet>(FindObjectsSortMode.None).Length == 0,
            "Return to title removes real Boss and all bullets");
    }

    static BossBullet SpawnNearPlayer(PlayerHealth player, BossController boss, bool parryable)
    {
        try
        {
            return BossBullet.Spawn((Vector2)player.transform.position + Vector2.right * .9f,
                Vector2.left * 6f, 15f, parryable, boss.gameObject, boss, boss.transform);
        }
        catch (Exception error) { Check(false, "BossBullet.Spawn threw: " + error.Message); return null; }
    }

    static void ClearBullets()
    {
        foreach (var bullet in UnityEngine.Object.FindObjectsByType<BossBullet>(FindObjectsSortMode.None))
            UnityEngine.Object.Destroy(bullet.gameObject);
    }

    static void CaptureError(string message, string trace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            runtimeErrors.Add(message);
    }

    static void Check(bool value, string label)
    {
        results.Add((value ? "PASS " : "FAIL ") + label);
        if (!value) failures++;
    }
}
