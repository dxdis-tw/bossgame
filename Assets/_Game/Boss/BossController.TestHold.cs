/// <summary>
/// 【測試用，12-15 A】Test_A 按 B 叫出來的 Boss 站著不動，等測試鍵（數字鍵）叫它出招。
/// 正式遊戲（Main、Test_D）沒有人設 HoldAttacksForTest，一直是 false，Boss 照原本的方式自己出招。
/// 站著不動時：
///   - 待機不選下一招，只會轉身面向玩家（IdleRoutine 最前面）
///   - 二階段轉場結束不自動出開場兩刀，直接持劍待機（TransitionToState 最前面）
///   - 被打到照樣扣血、硬直，半血照樣進二階段（轉場、月光大斬照常）
///   - 後跳落地接的那一招（一階段接雷射或連射、二階段接突進斬）算後跳這一招的一部分，照常出
/// </summary>
public partial class BossController
{
    /// <summary>true = 不自己出招（Test_A 的 TestAHelper 設）</summary>
    internal bool HoldAttacksForTest { get; set; }

    /// <summary>站著待機（沒在出招、沒在硬直、沒在轉場）：Test_A 只在這時候接受數字鍵，不會打斷出到一半的招</summary>
    internal bool TestStandingIdle => currentState == BossState.Idle;

    /// <summary>已經是二階段（拿著劍）</summary>
    internal bool TestInPhaseTwo => isPhase2;

    /// <summary>正在進二階段的轉場</summary>
    internal bool TestInTransition => currentState == BossState.Phase2Transition;
}
