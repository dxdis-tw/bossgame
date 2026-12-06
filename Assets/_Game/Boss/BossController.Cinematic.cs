using UnityEngine;

/// <summary>
/// 12-06 A：二階段轉場的過場演出（參考《血源詛咒》Ludwig 的二階段轉場）。畫面都在 DuelCinematic.cs；
/// 這裡放 Boss Inspector 上可以調的欄位，和 D 的轉場程式（BossController.Duel.cs）呼叫的三個小函式。
/// 「Transition Cinematic」取消勾選 = 回到 D 原本的轉場（時間、畫面都跟以前一樣）。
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

    DuelCinematic cinematic;

    /// <summary>轉場一開始呼叫（D 建好 DuelAwakeningFx 之後）。演出元件掛在同一個物件上，轉場結束時一起被刪掉</summary>
    void BeginTransitionCinematic(GameObject stage, float floorY, bool shortIntro)
    {
        if (!transitionCinematic) return;
        cinematic = stage.AddComponent<DuelCinematic>();
        try
        {
            cinematic.Begin(duel, stage.GetComponent<DuelAwakeningFx>(), spriteRenderer, player, floorY,
                new DuelCinematic.Settings
                {
                    shortIntro = shortIntro,
                    lockPlayer = lockPlayerInTransition,
                    darkness = transitionDarkness,
                    callTime = moonlightCallTime,
                    cutinTime = cutinTime,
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
}
