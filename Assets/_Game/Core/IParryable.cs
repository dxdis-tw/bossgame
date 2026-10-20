using UnityEngine;

/// <summary>
/// 可以被彈刀的攻擊（例如 Boss 的子彈）可以實作這個介面，
/// 被彈開時玩家會呼叫 OnParried，攻擊方自己決定要反彈、消失還是讓 Boss 硬直。
///
/// 規則：攻擊時把 DamageInfo.source 設成「實作 IParryable 的那個物件」（例如子彈自己）。
/// </summary>
public interface IParryable
{
    /// <param name="parrier">彈刀的人（玩家）</param>
    void OnParried(GameObject parrier);
}
