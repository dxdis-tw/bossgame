using System.Collections;
using UnityEngine;

/// <summary>
/// 12-06 A：二階段轉場的過場演出（參考《血源詛咒》Ludwig 的二階段轉場）。畫面都在 DuelCinematic.cs；
/// 這裡放 Boss Inspector 上可以調的欄位，和 D 的轉場程式（BossController.Duel.cs）呼叫的三個小函式。
/// 「Transition Cinematic」取消勾選 = 回到 D 原本的轉場（時間、畫面都跟以前一樣）。
/// 12-13 A：過場中可以按住 Space（手把 ×）跳過，見 SkipTransition。D 的 BossController.Duel.cs 沒有改。
/// </summary>
public partial class BossController
{
    [Header("二階段轉場的過場演出（12-06 A）")]
    [Tooltip("打勾：二階段轉場像過場動畫——上下黑邊、場景變暗、插在地上的劍先發出月光、兩張特寫插畫。" +
             "取消勾選 = D 原本的轉場")]
    [SerializeField] bool transitionCinematic = true;
    [Tooltip("過場中玩家不能動（移動、跳、衝刺、彈刀、攻擊都不行）。鏡頭拉回戰鬥畫面時解開，那時離月光大斬出手還有約 1 秒")]
    [SerializeField] bool lockPlayerInTransition = true;
    [Tooltip("場景最暗時有多暗：0 = 不變暗、1 = 全黑。Boss、劍、月光不會被蓋暗（Boss 自己會跟著變暗再被月光照亮）")]
    [Range(0f, 1f)] [SerializeField] float transitionDarkness = .72f;
    [Tooltip("Boss 趴平後停在地上多久（秒），讓插在地上的劍的月光慢慢照過來。之後才放第一張特寫")]
    [Min(0f)] [SerializeField] float moonlightCallTime = .8f;
    [Tooltip("每張特寫插畫顯示多久（秒，含淡入淡出）。0 = 不放特寫；大於 0 但小於 0.8 會當作 0.8。" +
             "兩張特寫加上面的停留，轉場比 D 原本的多約 3 秒")]
    [Min(0f)] [SerializeField] float cutinTime = 1.6f;
    [Tooltip("過場中可以按住 Space（手把 ×）跳過整段轉場（12-13 A）：畫面黑一下，Boss 已經拿著劍站在劍旁邊，" +
             "停一下就出開場兩刀；月光大斬不出。要先勾 Transition Cinematic 和 Lock Player In Transition 才有" +
             "（沒鎖玩家時 Space／× 是跳躍，跳的時候按住會不小心跳過）")]
    [SerializeField] bool transitionSkippable = true;
    [Tooltip("要按住多久才跳過（秒）。右下角提示下面的細線會跟著填滿。0 = 一按就跳過")]
    [Min(0f)] [SerializeField] float transitionSkipHold = .8f;

    // 跳過之後，Boss 拿著劍站多久才出開場兩刀（秒）。D 原本在月光大斬之後也停約 0.85 秒
    const float SkipSettleTime = .8f;

    DuelCinematic cinematic;
    float skipStandX;  // 跳過時 Boss 站的位置 = D 的轉場裡瞬移到劍旁邊的落點

    /// <summary>轉場一開始呼叫（D 建好 DuelAwakeningFx 之後）。演出元件掛在同一個物件上，轉場結束時一起被刪掉</summary>
    void BeginTransitionCinematic(GameObject stage, float floorY)
    {
        if (!transitionCinematic) return;
        // 跳過時要站的位置：照抄 D 的 Phase2TransitionRoutine 算瞬移落點的方法（這時 Boss 還沒移動，算出來一樣）
        float from = body != null ? body.position.x : transform.position.x;
        float side = duel.plantedGrip.x >= from ? 1f : -1f;
        skipStandX = ClampX(duel.plantedGrip.x - side * .219f * transform.lossyScale.x);
        cinematic = stage.AddComponent<DuelCinematic>();
        try
        {
            cinematic.Begin(duel, stage.GetComponent<DuelAwakeningFx>(), spriteRenderer, player, floorY,
                new DuelCinematic.Settings
                {
                    lockPlayer = lockPlayerInTransition,
                    darkness = transitionDarkness,
                    callTime = moonlightCallTime,
                    cutinTime = cutinTime,
                    skipHold = transitionSkipHold,
                    // 沒鎖玩家時不能跳過：跳過鍵也是跳躍鍵，按住跳會不小心跳過（12-13 Codex 審查建議）
                    onSkip = transitionSkippable && lockPlayerInTransition ? new System.Action(SkipTransition) : null,
                });
        }
        catch (System.Exception error)
        {
            // 過場演出出錯不能卡住轉場：Console 記下錯誤、拿掉演出（OnDestroy 會解鎖玩家、還原顏色、刪掉建好的東西），
            // 轉場照 D 原本的時間跑
            Debug.LogException(error, this);
            cinematic.enabled = false;
            Destroy(cinematic);
            cinematic = null;
        }
    }

    /// <summary>D 的爬起來動畫用的時間（過場演出會讓它在趴平時停一下）。沒開過場演出 = 原本的時間</summary>
    float AwakeningClock(float raw) => cinematic ? cinematic.AwakeningClock(raw) : raw;

    /// <summary>D 的舉劍動畫用的時間（過場演出會讓它在劍舉到最高時停一下）。沒開過場演出 = 原本的時間</summary>
    float SaluteClock(float raw) => cinematic ? cinematic.SaluteClock(raw) : raw;

    /// <summary>
    /// 12-13 A（使用者：「把 Boss 的二階段改成可以跳過」）：玩家按住跳過鍵夠久時，由過場演出（DuelCinematic）呼叫。
    /// 停掉 D 的轉場協程，直接擺成轉場最後的樣子：Boss 站在劍旁邊、劍拔出石頭拿在手上、面向玩家；
    /// 刪掉轉場物件（D 的 DuelAwakeningFx 被刪掉時會把鏡頭還原成戰鬥畫面，過場演出也會解鎖玩家）；
    /// 停 SkipSettleTime 秒再出開場兩刀，跟 D 的轉場結尾一樣。月光大斬是轉場的最後一段，跳過就不出。
    /// 停住的這段 Boss 還在 Phase2Transition（打不到、不累積大招），跟原本轉場的結尾一樣。
    /// </summary>
    void SkipTransition()
    {
        if (currentState != BossState.Phase2Transition || duel == null) return;
        StopAllCoroutines();  // D 的轉場（爬起來、瞬移、拔劍、月光大斬）和月光大斬前手上的一閃
        attackPose = null;
        CleanupTelegraphs();  // 一閃停到一半留下來的物件
        // 瞬移到一半被跳過：收掉瞬移的特效、人顯示回來、插值換回 Awake 設的（瞬移時暫時改成 None）
        if (blinkFx) blinkFx.Clear();
        duel.HideForBlink(false, false);
        if (body != null) body.interpolation = RigidbodyInterpolation2D.Interpolate;
        if (!duel.InHand)
        {
            // 還沒握到劍：直接站到劍旁邊（D 的瞬移落點），把劍拿起來
            if (body != null) body.position = new Vector2(skipStandX, groundY);
            transform.position = new Vector3(skipStandX, groundY, transform.position.z);
            Physics2D.SyncTransforms();
            duel.Equip();
        }
        duel.ClearStone();  // 劍身整把露出來（插在石頭裡時地面以下是剪掉的）
        if (awakening != null)
        {
            awakening.Finish();  // 刪掉整個轉場物件（月光、過場演出都在上面）；鏡頭回到戰鬥畫面
            awakening = null;
        }
        cinematic = null;
        FacePlayer();
        duel.Held(DuelSwordRig.Pose.Guard, facing, 69f);  // D 的轉場最後也是這個姿勢、這個角度
        StartCoroutine(StartCombatAfterSkip());
    }

    IEnumerator StartCombatAfterSkip()
    {
        float until = Time.time + SkipSettleTime;
        while (Time.time < until)
        {
            FacePlayer();  // 玩家剛能動，Boss 拿著劍跟著轉向（LateUpdate 的 TurnTo 會把劍一起換邊）
            yield return null;
        }
        isPhase2 = firstAttackDone = true;  // 下面兩行跟 D 的 Phase2TransitionRoutine 最後一樣
        StartAttack(BossState.DuelOpening);
    }
}
