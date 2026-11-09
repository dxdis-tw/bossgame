using UnityEngine;

/// <summary>供血條及大招條顯示的唯讀快照；未收到來源事件時不假設滿血。</summary>
public readonly struct MeterSnapshot
{
    public bool HasValue { get; }
    public float Current { get; }
    public float Maximum { get; }
    public float Normalized => Maximum > 0f ? Current / Maximum : 0f;

    public MeterSnapshot(float current, float maximum)
    {
        HasValue = true;
        Maximum = IsFinite(maximum) ? Mathf.Max(0f, maximum) : 0f;
        Current = IsFinite(current) ? Mathf.Clamp(current, 0f, Maximum) : 0f;
    }

    static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
