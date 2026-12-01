using UnityEngine;

/// <summary>
/// Boss 二階段刀砍的「攻擊來源」（2026-12-01 A 代加，C 同意）。
/// 刀砍打到玩家時，DamageInfo.source 設成這個物件；玩家彈刀成功時，
/// A 的 PlayerParry 會對 source 呼叫 OnParried → 這裡轉給 BossController，讓 Boss 硬直。
///
/// 為什麼不直接讓 BossController 實作 IParryable：
/// Core/IParryable.cs 的規則是「IParryable 放在攻擊物件上（例如子彈自己）」，
/// A 的箭會把有 IParryable 的東西當成子彈直接穿過。Boss 本體實作 IParryable 的話，箭就打不到 Boss。
/// 這個物件沒有碰撞框，只是當作攻擊來源。
/// </summary>
public class BossSlashAttack : MonoBehaviour, IParryable
{
    /// <summary>這把刀是哪個 Boss 的</summary>
    public BossController Owner { get; set; }

    public void OnParried(GameObject parrier)
    {
        if (Owner != null) Owner.OnSlashParried();
    }
}
