using UnityEditor;
using UnityEngine;

/// <summary>
/// D 的試玩工具（12-01）：Play 中從選單直接進戰鬥、讓 Boss 扣血、觸發彈刀特效……
/// 用來快速看打擊手感、勝利舞、Boss 射擊，不用每次從走廊走過去。只在編輯器裡有，不會進遊戲。
/// 選單：BossGame → D 試玩（Play 中）
/// </summary>
public static class DPlaytestTools
{
    const string Root = "BossGame/D 試玩（Play 中）/";

    static GameFlowController Flow => Object.FindAnyObjectByType<GameFlowController>();
    static BossController Boss => Flow != null && Flow.ActiveBoss != null ? Flow.ActiveBoss.GetComponent<BossController>() : null;
    static GameObject Player => GameObject.FindGameObjectWithTag("Player");

    static bool Playing() => EditorApplication.isPlaying && Flow != null;

    // 玩家不會死：被打到就補滿血（被打的紅閃、扣血的特效照常），Console 會記錄被打和彈刀成功，方便算有沒有彈掉
    const string GodModePath = Root + "玩家不會死（開／關）";
    static bool godMode;
    static bool parryLogHooked;

    [InitializeOnLoadMethod]
    static void HookEditorUpdate()
    {
        EditorApplication.update += GodModeTick;
        // GameEvents 每次進 Play 會清空事件，要重新掛
        EditorApplication.playModeStateChanged += _ => parryLogHooked = false;
    }

    static void GodModeTick()
    {
        if (!godMode || !EditorApplication.isPlaying) return;
        var player = Player;
        var health = player != null ? player.GetComponent<PlayerHealth>() : null;
        if (health == null || health.IsDead) return;
        if (!parryLogHooked)
        {
            GameEvents.PlayerParried += LogParry;
            parryLogHooked = true;
        }
        float lost = health.maxHealth - health.CurrentHealth;
        if (lost <= 0f) return;
        Debug.Log("[D 試玩] 玩家被打到 -" + lost + "（不會死：補滿）");
        health.Heal(lost);
    }

    static void LogParry()
    {
        if (godMode) Debug.Log("[D 試玩] 彈刀成功");
    }

    [MenuItem(GodModePath, false, 60)]
    static void ToggleGodMode()
    {
        godMode = !godMode;
        Debug.Log("[D 試玩] 玩家不會死：" + (godMode ? "開" : "關"));
    }

    [MenuItem(GodModePath, true)]
    static bool ValidateGodMode()
    {
        Menu.SetChecked(GodModePath, godMode);
        return Playing();
    }

    // 點 Unity 的選單時 Game 視窗會失去焦點、遊戲自動暫停（D 的暫停功能），先繼續再做事
    static void ResumeIfPaused()
    {
        var flow = Flow;
        if (flow != null && flow.State == GameFlowState.Paused) flow.TogglePause();
    }

    [MenuItem(Root + "拿打刀直接進戰鬥", false, 1)]
    static void EnterWithUchigatana() => EnterBattle("Assets/_Game/Weapons/Prefabs/Uchigatana.prefab");

    [MenuItem(Root + "拿弓直接進戰鬥", false, 2)]
    static void EnterWithBow() => EnterBattle("Assets/_Game/Weapons/Bow/Bow.prefab");

    static void EnterBattle(string weaponPath)
    {
        var flow = Flow;
        if (flow.State == GameFlowState.Title) flow.StartRun();
        if (flow.State != GameFlowState.Corridor) { Debug.LogWarning("[D 試玩] 要在標題或走廊才能直接進戰鬥"); return; }
        var weapon = AssetDatabase.LoadAssetAtPath<GameObject>(weaponPath);
        if (weapon == null) { Debug.LogWarning("[D 試玩] 找不到武器 " + weaponPath); return; }
        flow.SelectWeapon(weapon);
        flow.BeginBattle();
        Debug.Log("[D 試玩] 進戰鬥：" + weapon.name + "，狀態 " + flow.State);
    }

    [MenuItem(Root + "Boss 扣 12 血（一般打中）", false, 20)]
    static void HitBossLight() => HitBoss(12f);

    [MenuItem(Root + "Boss 扣 24 血（重擊）", false, 21)]
    static void HitBossHeavy() => HitBoss(24f);

    [MenuItem(Root + "Boss 直接打倒（看勝利演出、勝利舞）", false, 22)]
    static void KillBoss() => HitBoss(9999f);

    static void HitBoss(float damage)
    {
        ResumeIfPaused();
        var boss = Boss;
        if (boss == null) { Debug.LogWarning("[D 試玩] 戰鬥中才有 Boss"); return; }
        boss.TakeDamage(new DamageInfo(damage, Player));
        Debug.Log("[D 試玩] Boss 扣 " + damage + " 血");
    }

    [MenuItem(Root + "讓 Boss 射扇形彈（看射擊動畫）", false, 40)]
    static void BossShoot()
    {
        ResumeIfPaused();
        var boss = Boss;
        if (boss == null) { Debug.LogWarning("[D 試玩] 戰鬥中才有 Boss"); return; }
        boss.ForceAttack(BossState.Phase1Attack);
    }

    [MenuItem(Root + "讓 Boss 連射 3 發（全黃、測連續彈刀）", false, 41)]
    static void BossBurst()
    {
        ResumeIfPaused();
        var boss = Boss;
        if (boss == null) { Debug.LogWarning("[D 試玩] 戰鬥中才有 Boss"); return; }
        // 連射平常一半黃、一半紅（紅的不能彈）。這次 Play 中改成全黃，停止 Play 就恢復（不會改到 C 的 Prefab）
        var so = new SerializedObject(boss);
        var chance = so.FindProperty("burstParryChance");
        if (chance != null)
        {
            chance.floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        boss.ForceAttack(BossState.BurstAttack);
    }

    [MenuItem(Root + "自動測連續彈刀（在走廊、看 Console）", false, 61)]
    static void TestParryChain()
    {
        ResumeIfPaused();
        var flow = Flow;
        if (flow.State == GameFlowState.Title) flow.StartRun();
        if (flow.State != GameFlowState.Corridor) { Debug.LogWarning("[D 試玩] 要在標題或走廊才能測（戰鬥中 Boss 會干擾）"); return; }
        DParryChainTest.Run();
    }

    [MenuItem(Root + "彈刀成功特效", false, 42)]
    static void ParryEffect()
    {
        ResumeIfPaused();
        if (Flow.State != GameFlowState.Battle) { Debug.LogWarning("[D 試玩] 戰鬥中才有效果"); return; }
        GameEvents.RaisePlayerParried();
    }

    [MenuItem(Root + "玩家被打中 10 血", false, 43)]
    static void HurtPlayer()
    {
        ResumeIfPaused();
        var player = Player;
        var health = player != null ? player.GetComponent<PlayerHealth>() : null;
        if (health == null) { Debug.LogWarning("[D 試玩] 找不到玩家"); return; }
        health.TakeDamage(new DamageInfo(10f, Flow.ActiveBoss));
    }

    [MenuItem(Root + "拿打刀直接進戰鬥", true)]
    [MenuItem(Root + "拿弓直接進戰鬥", true)]
    [MenuItem(Root + "Boss 扣 12 血（一般打中）", true)]
    [MenuItem(Root + "Boss 扣 24 血（重擊）", true)]
    [MenuItem(Root + "Boss 直接打倒（看勝利演出、勝利舞）", true)]
    [MenuItem(Root + "讓 Boss 射扇形彈（看射擊動畫）", true)]
    [MenuItem(Root + "讓 Boss 連射 3 發（全黃、測連續彈刀）", true)]
    [MenuItem(Root + "彈刀成功特效", true)]
    [MenuItem(Root + "玩家被打中 10 血", true)]
    [MenuItem(Root + "自動測連續彈刀（在走廊、看 Console）", true)]
    static bool Validate() => Playing();
}
