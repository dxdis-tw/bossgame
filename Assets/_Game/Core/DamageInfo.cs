using UnityEngine;

/// <summary>
/// 一次攻擊的資料。所有攻擊（玩家的刀、Boss 的子彈…）都用這個傳遞傷害。
/// </summary>
public struct DamageInfo
{
    /// <summary>傷害數值</summary>
    public float amount;

    /// <summary>是誰打的（用來判斷方向、反彈子彈等）</summary>
    public GameObject source;

    /// <summary>這個攻擊能不能被彈刀</summary>
    public bool canBeParried;

    // Only separate bullets in one burst share this token. Unrelated hits leave it null.
    internal object burst;

    public DamageInfo(float amount, GameObject source, bool canBeParried = false)
    {
        this.amount = amount;
        this.source = source;
        this.canBeParried = canBeParried;
        burst = null;
    }
}
