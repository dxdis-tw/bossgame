using System;
using UnityEngine;

/// <summary>Boss 的難度（12-04 使用者：標題畫面選，難度越高 Boss 的攻擊越密集）。</summary>
public enum BossDifficultyLevel { Easy, Normal, Hard, Hell }

/// <summary>
/// 目前選的難度。只影響 Boss，所以放在 Boss/（不用動 Core/）。
/// 標題畫面（D 的 GameHud）和 Test_A（按 0）會改它；每一級的數值在 BossController 的 Inspector「Difficulty 難度」那一段調。
/// </summary>
public static class BossDifficulty
{
    /// <summary>目前的難度。每次按 Play（或開遊戲）都從 Normal 開始</summary>
    public static BossDifficultyLevel Current { get; private set; } = BossDifficultyLevel.Normal;

    /// <summary>往後（+1）或往前（-1）換一級；到底會繞回另一頭（Hell 的下一個是 Easy）</summary>
    public static void Step(int delta)
    {
        int count = Enum.GetValues(typeof(BossDifficultyLevel)).Length;
        int next = ((int)Current + delta) % count;
        if (next < 0) next += count;
        Current = (BossDifficultyLevel)next;
    }

    // 專案關掉了 Domain Reload，static 會留到下一次 Play → 每次 Play 開始都重設成 Normal
    // （C、D 的自動測試也是照 Normal 的數值寫的）
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetForPlay() => Current = BossDifficultyLevel.Normal;
}

/// <summary>一個難度的數值（BossController 的 Inspector 有 4 組：Easy、Normal、Hard、Hell）</summary>
[Serializable]
public struct BossDifficultyTuning
{
    [Tooltip("招式和招式之間站著不動的時間倍率：1 = 原本、1.5 = 變長、0 = 不休息（一招接一招）")]
    public float idleScale;
    [Tooltip("每一招打完的收招時間倍率：1 = 原本、小於 1 = 收得快（下一招來得快）。D 的招（開場兩刀、上挑斬、拱門、銀線）裡面的時間不受影響")]
    public float recoveryScale;
    [Tooltip("二階段近戰（近身快斬、突進斬、跳砍、上挑斬）砍完，馬上接彈幕的機率：0 = 不接、1 = 每次都接")]
    [Range(0f, 1f)] public float followUpChance;
    [Tooltip("砍完接哪一招：勾 = 3 波彈幕（每發 7 成是紅色）、不勾 = 5 發扇形（一半紅色）")]
    public bool followUpBarrage;

    public BossDifficultyTuning(float idleScale, float recoveryScale, float followUpChance, bool followUpBarrage)
    {
        this.idleScale = idleScale;
        this.recoveryScale = recoveryScale;
        this.followUpChance = followUpChance;
        this.followUpBarrage = followUpBarrage;
    }
}
