using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

/// <summary>透過 -dIntegrationTests 執行實際 Play Mode 驗證；一般遊玩不會啟動。</summary>
public static class DIntegrationSmokeTests
{
    static readonly List<string> passed = new List<string>();

    public static IEnumerator Run(GameFlowController flow, DIntegrationSandbox sandbox)
    {
        Application.runInBackground = true;
        passed.Clear();
        var steps = Verify(flow, sandbox);
        Exception failure = null;
        while (true)
        {
            object current = null;
            bool more = false;
            try { more = steps.MoveNext(); if (more) current = steps.Current; }
            catch (Exception error) { failure = error; }
            if (failure != null || !more) break;
            yield return current;
        }
        string result = failure == null ? $"PASS: {passed.Count} assertions" : "FAIL: " + failure;
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-dResultsFile");
        if (index >= 0 && index + 1 < args.Length)
            File.WriteAllText(args[index + 1], result + "\n" + string.Join("\n", passed));
        Debug.Log(result);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(failure == null ? 0 : 1);
#else
        Application.Quit(failure == null ? 0 : 1);
#endif
    }

    static IEnumerator Verify(GameFlowController flow, DIntegrationSandbox sandbox)
    {
        yield return null;
        flow.playVictoryCutscene = false;   // 勝利 CG 另外手動看；自動測試只等 Boss 倒下的演出
        var feedback = flow.GetComponent<HitFeedback>();   // 頓幀會改時間速度、手把會震：自動測試關掉
        if (feedback != null) { feedback.hitStop = false; feedback.rumble = false; }
        var hud = UnityEngine.Object.FindAnyObjectByType<GameHud>();
        Check(hud != null, "HUD exists");
        Check(flow.State == GameFlowState.Title, "Starts at title");
        Check(!GameEvents.BossHealth.HasValue, "No invented Boss health before spawn");
        GameEvents.RaiseBossDied();
        Check(flow.State == GameFlowState.Title, "Ignores death events outside battle");
        Click(hud, "Start");
        yield return null;
        Check(flow.State == GameFlowState.Corridor, "Start button opens corridor");
        Check(Approx(hud.PlayerFill, 1f), "A's PlayerHealth initializes HUD");
        var initialPlayer = flow.ActiveStage.GetComponentInChildren<PlayerController>();
        var initialVisual = initialPlayer.transform.Find("Visual").GetComponent<SpriteRenderer>();
        Check(initialVisual.sprite != null && initialVisual.sprite.name.StartsWith("Wanderer_Idle"), "Integrated player uses A's illustrated character");
        Check(initialVisual.color == Color.white, "D no longer tints the character teal");
        Check(initialPlayer.GetComponent<PlayerAnimator>() != null, "A's procedural character animation remains attached");
        Check(InputSystem.actions.FindActionMap("Player").enabled, "Corridor enables gameplay input");
        bool corridorButton = false;
        foreach (var button in hud.GetComponentsInChildren<Button>()) corridorButton |= button.name == "BeginBattle";
        Check(!corridorButton, "Corridor has no BEFORE THE FIGHT window blocking the room");
        Check(flow.ArenaGate != null && flow.ArenaGate.Status == CorridorArenaGate.GateStatus.Open, "Corridor has an open arena gate on the right");
        Check(hud.GatePromptText.StartsWith("THE ARENA"), "Gate prompt marks the exit");
        // 模擬玩家往右走進出口
        var walker = flow.ActiveStage.GetComponentInChildren<PlayerController>().transform;
        walker.position = flow.ArenaGate.transform.position;
        yield return null;
        Check(flow.IsEnteringArena && flow.State == GameFlowState.Corridor, "Walking into the gate starts the arena transition");
        flow.TogglePause();
        Check(flow.State == GameFlowState.Corridor, "Pause is ignored during the arena transition");
        yield return new WaitForSecondsRealtime(flow.gateTransitionTime + .2f);
        Check(flow.State == GameFlowState.Battle && !flow.IsEnteringArena, "Walking right through the gate starts the battle");
        Check(flow.ArenaGate == null, "Arena gate is cleared with the corridor");
        Check(Approx(hud.BossFill, 1f), "Boss health initialized through event");
        Check(Approx(hud.UltimateFill, 0f), "Ultimate starts empty");
        Check(!hud.TestControlsVisible, "Test tools do not cover the duel on entry");
        Click(hud, "TestTools");
        Check(hud.TestControlsVisible, "Test tools can be expanded");
        Click(hud, "TestTools");
        Check(!hud.TestControlsVisible, "Test tools can be collapsed");
        sandbox.HitPlayer();
        Check(Approx(hud.PlayerFill, .75f), "Actual player damage updates HUD");
        sandbox.HitBoss();
        Check(Approx(hud.BossFill, .8f), "Boss damage updates HUD");
        Check(Approx(hud.UltimateFill, 0f), "UI does not double-count damage as charge");
        sandbox.PhaseTwo();
        Check(hud.PhaseText.EndsWith("02"), "Phase two displayed");
        Check(hud.EncounterAnnouncementText == "PHASE II", "Phase event announces the new encounter phase");
        GameEvents.RaisePlayerParried();
        Check(hud.CombatNoticeText == "PERFECT PARRY", "Parry event reaches combat feedback");
        for (int i = 0; i < 4; i++) sandbox.Charge();
        Check(Approx(hud.UltimateFill, 1f) && hud.UltimateText == "READY", "Ultimate full state");
        sandbox.UseUltimate();
        Check(Approx(hud.UltimateFill, 0f), "Ultimate use clears display");

        hud.gameObject.SetActive(false);
        GameEvents.RaisePlayerHealthChanged(25f, 100f);
        hud.gameObject.SetActive(true);
        Check(Approx(hud.PlayerFill, .25f), "Late HUD enable replays latest health");
        Check(hud.CriticalWarningVisible, "Low health warning replays the latest health");
        GameEvents.RaisePlayerHealthChanged(75f, 100f);
        Check(!hud.CriticalWarningVisible, "Recovered health clears the critical warning");
        GameEvents.RaiseBossHealthChanged(-30f, 500f);
        Check(Approx(hud.BossFill, 0f), "Negative health clamped");
        GameEvents.RaiseBossHealthChanged(900f, 500f);
        Check(Approx(hud.BossFill, 1f), "Over-max health clamped");
        GameEvents.RaiseUltimateChargeChanged(float.NaN, 0f);
        Check(Approx(hud.UltimateFill, 0f), "Invalid charge has finite fill");
        GameEvents.RaiseBossHealthChanged(float.PositiveInfinity, float.NaN);
        Check(Approx(hud.BossFill, 0f), "Invalid Boss values have finite fill");

        Click(hud, "Pause");
        Check(flow.State == GameFlowState.Paused && hud.PauseVisible, "Pause button shows pause menu");
        Check(Time.timeScale == 0f, "Pause freezes scaled time");
        Check(!InputSystem.actions.FindActionMap("Player").enabled, "Pause disables Player action map");
        Check(!flow.ActiveStage.GetComponentInChildren<PlayerParry>().enabled, "Pause disables independent parry input");
        GameEvents.RaiseBossDied();
        Check(flow.State == GameFlowState.Paused, "Frozen battle ignores death events");
        Click(hud, "Resume");
        Check(flow.State == GameFlowState.Battle && !hud.PauseVisible, "Resume returns to battle");
        Check(Time.timeScale == 1f && flow.ActiveStage.GetComponentInChildren<PlayerParry>().enabled, "Resume restores time and parry");

        // 由 Input System 收到按鍵，再經過實際 Update 切換流程，不直接呼叫 TogglePause。
        var keyboard = InputSystem.AddDevice<Keyboard>("DIntegrationTestKeyboard");
        var gamepad = InputSystem.AddDevice<Gamepad>("DIntegrationTestGamepad");
        try
        {
            // 使用 A 的實際 Prefab 與地面碰撞，驗證替換後仍可移動、轉向和跳躍。
            var player = flow.ActiveStage.GetComponentInChildren<PlayerController>();
            var mount = player.transform.Find("WeaponMount");
            yield return new WaitForSeconds(.5f);
            Check(player.IsGrounded, "A's Player Prefab settles on D's ground");
            float startX = player.transform.position.x;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A));
            yield return new WaitForSeconds(.1f);
            Check(player.FacingDirection == -1 && player.transform.position.x < startX,
                "A input moves and turns the integrated player");
            // A 會依姿勢移動掛點；只驗證朝向，不限制手部的確切位置。
            Check((mount.position.x - player.transform.position.x) * player.FacingDirection > 0f,
                "Weapon mount stays on the player's facing side");
            // 根物件以負縮放轉向；負號表示鏡像，三軸大小仍應為 1。
            Vector3 mountScale = mount.lossyScale;
            Check(Vector3.Distance(new Vector3(Mathf.Abs(mountScale.x), Mathf.Abs(mountScale.y), Mathf.Abs(mountScale.z)),
                    Vector3.one) < .001f, "Weapon mount keeps unit scale without stretching");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            float groundedY = player.transform.position.y;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            yield return new WaitForSeconds(.1f);
            Check(player.transform.position.y > groundedY + .05f,
                "Space input jumps from D's ground with A's collider");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            Check(flow.State == GameFlowState.Paused && hud.PauseVisible && Time.timeScale == 0f,
                "Escape input pauses gameplay");
            yield return null;
            Check(flow.State == GameFlowState.Paused, "Held Escape does not repeatedly toggle pause");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            Check(flow.State == GameFlowState.Battle && Time.timeScale == 1f,
                "Second Escape press resumes gameplay");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;

            InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.Start));
            yield return null;
            Check(flow.State == GameFlowState.Paused && hud.PauseVisible && Time.timeScale == 0f,
                "Gamepad Start input pauses gameplay");
            yield return null;
            Check(flow.State == GameFlowState.Paused, "Held Start does not repeatedly toggle pause");
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return null;
            InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.Start));
            yield return null;
            Check(flow.State == GameFlowState.Battle && Time.timeScale == 1f,
                "Second Start press resumes gameplay");
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return null;
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(gamepad);
        }

        var oldStage = flow.ActiveStage;
        sandbox.Win();
        Check(flow.State == GameFlowState.Battle && flow.IsWinning && !hud.ResultVisible,
            "Boss death plays the finish before the result appears");
        GameEvents.RaisePlayerDied();
        Check(flow.IsWinning && flow.State == GameFlowState.Battle, "Player death during the finish cannot cause defeat");
        flow.TogglePause();
        Check(flow.State == GameFlowState.Battle, "The finish cannot be paused");
        yield return new WaitForSecondsRealtime(flow.victoryDelay + .2f);
        Check(flow.State == GameFlowState.Victory && hud.ResultVisible && !flow.IsWinning, "Boss death shows victory");
        Check(hud.CombatNoticeText == "", "Result clears temporary combat feedback");
        Check(Time.timeScale == 0f, "Victory freezes combat");
        GameEvents.RaisePlayerDied();
        Check(flow.State == GameFlowState.Victory, "First result cannot be overwritten");
        Click(hud, "Retry");
        yield return null;
        Check(flow.State == GameFlowState.Battle && flow.ActiveStage != oldStage, "Retry creates fresh stage");
        Check(oldStage == null, "Retry removes old stage");
        Check(Approx(hud.PlayerFill, 1f) && !flow.ActiveStage.GetComponentInChildren<PlayerHealth>().IsDead, "Retry restores live player with full health");
        Check(Approx(hud.BossFill, 1f) && hud.PhaseText.EndsWith("01"), "Retry resets Boss and phase");
        Check(Approx(hud.UltimateFill, 0f) && Time.timeScale == 1f, "Retry resets ultimate and time");

        for (int i = 0; i < 4; i++) sandbox.HitPlayer();
        Check(flow.State == GameFlowState.Defeat && hud.ResultVisible, "Actual lethal player damage opens defeat");
        Check(Approx(hud.PlayerFill, 0f), "Defeat shows empty player health");
        Click(hud, "Retry");
        yield return null;
        Check(flow.State == GameFlowState.Battle && Approx(hud.PlayerFill, 1f), "Defeat retry restores player");
        for (int i = 0; i < 3; i++)
        {
            sandbox.Win();
            yield return WaitForVictory(flow);
            Click(hud, "Retry");
            yield return null;
            Check(flow.State == GameFlowState.Battle && Time.timeScale == 1f, "Repeated retry " + (i + 1));
        }
        flow.TogglePause();
        Click(hud, "Back");
        yield return null;
        Check(flow.State == GameFlowState.Title && flow.ActiveStage == null, "Paused back-to-title clears stage");
        Check(Time.timeScale == 1f, "Back-to-title restores time");
        Check(!GameEvents.PlayerHealth.HasValue && !GameEvents.BossHealth.HasValue, "Back-to-title clears cached health");

        flow.simulationMode = false;
        flow.StartRun();
        yield return null;
        Check(!flow.CanStartBattle, "Production requires weapon and Boss prefabs");
        Check(flow.ArenaGate.Status == CorridorArenaGate.GateStatus.Sealed, "Gate stays sealed without the team's Boss");
        Check(!flow.TryEnterArenaThroughGate(), "Sealed gate refuses entry");
        flow.BeginBattle();
        Check(flow.State == GameFlowState.Corridor, "Missing team prefabs cannot start empty battle");
        flow.SelectWeapon(flow.ActiveStage);
        Check(flow.SelectedWeaponPrefab == null, "Rejects temporary scene object as weapon prefab");
        flow.TogglePause(); flow.TogglePause();
        Check(flow.State == GameFlowState.Corridor, "Pause restores corridor instead of battle");
        flow.bossPrefab = sandbox.bossFixture;
        Check(!flow.CanStartBattle, "Boss alone does not bypass weapon selection");
        Check(flow.ArenaGate.Status == CorridorArenaGate.GateStatus.NeedsWeapon, "Gate asks for a weapon once the Boss is ready");
        flow.SelectWeapon(sandbox.weaponFixture);
        Check(flow.CanStartBattle, "Selected weapon and Boss unlock production battle");
        Check(flow.ArenaGate.Status == CorridorArenaGate.GateStatus.Open, "Gate opens after choosing a weapon");
        flow.BeginBattle();
        yield return null;
        Check(flow.State == GameFlowState.Battle, "Production prefab handoff starts battle");
        Check(flow.ActiveStage.transform.Find("Player/WeaponMount/FixtureWeapon(Clone)") != null, "Weapon instantiated under player mount");
        Check(flow.ActiveStage.transform.Find("BossSpawn/FixtureBoss(Clone)") != null, "Boss instantiated under arena spawn");
        oldStage = flow.ActiveStage;
        sandbox.Win();
        yield return WaitForVictory(flow);
        flow.RetryBattle();
        yield return null;
        Check(flow.State == GameFlowState.Battle && flow.ActiveStage != oldStage && flow.SelectedWeaponPrefab == sandbox.weaponFixture &&
            flow.ActiveStage.transform.Find("Player/WeaponMount/FixtureWeapon(Clone)") != null,
            "Production retry preserves loadout and respawns weapon");
        flow.ReturnToTitle();
        flow.enabled = false;
        Check(Time.timeScale == 1f, "Disabling flow restores original time scale");
        GameEvents.RaisePlayerDied();
        Check(flow.State == GameFlowState.Title, "Disabled flow no longer receives death events");
    }

    static IEnumerator WaitForVictory(GameFlowController flow)
    {
        float deadline = Time.unscaledTime + flow.victoryDelay + 1f;
        while (flow.State != GameFlowState.Victory && Time.unscaledTime < deadline) yield return null;
        Check(flow.State == GameFlowState.Victory, "Victory is ready for retry");
    }

    static void Click(GameHud hud, string name)
    {
        foreach (var button in hud.GetComponentsInChildren<Button>())
            if (button.name == name && button.interactable) { button.onClick.Invoke(); return; }
        throw new InvalidOperationException("Active button not found: " + name);
    }

    static bool Approx(float a, float b) => Mathf.Abs(a - b) < .001f;

    static void Check(bool value, string label)
    {
        if (!value) throw new InvalidOperationException(label);
        passed.Add("PASS " + label);
    }
}
