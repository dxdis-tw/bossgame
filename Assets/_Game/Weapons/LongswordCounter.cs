using System;
using UnityEngine;

public sealed partial class LongswordComboAttack
{
    const float CounterDamage = 20f;
    const float CounterInputWindow = .65f;

    [Serializable] sealed class CounterEffectTiming
    {
        public int columns, rows;
        public int[] frameDurationsMs;
    }

    [Serializable] sealed class CounterTiming
    {
        public int columns, rows;
        public int[] frameDurationsMs;
        public int strikeFrameIndex;
        public CounterEffectTiming effects;
    }

    CounterTiming counterTiming;
    Sprite[] counterPoses, counterEffects;
    int counterFrame = -1;
    float counterReadyUntil = float.NegativeInfinity;

    bool IsCountering => counterFrame >= 0;

    void LoadCounter()
    {
        var data = Resources.Load<TextAsset>(ResourceRoot + "Counter_Timing");
        var clip = data != null ? JsonUtility.FromJson<CounterTiming>(data.text) : null;
        var fx = clip?.effects;
        if (clip != null && clip.columns > 0 && clip.rows > 0 &&
            clip.strikeFrameIndex > 0 && clip.strikeFrameIndex < (clip.frameDurationsMs?.Length ?? 0) &&
            ValidDurations(clip.frameDurationsMs, clip.frameDurationsMs.Length) &&
            clip.frameDurationsMs.Length <= clip.columns * clip.rows &&
            fx != null && fx.columns > 0 && fx.rows > 0 && ValidDurations(fx.frameDurationsMs, fx.columns * fx.rows))
        {
            counterPoses = LoadSheet("Counter", clip.columns, clip.rows);
            counterEffects = LoadSheet("Counter_FX", fx.columns, fx.rows);
            if (counterPoses != null && counterEffects != null)
            {
                counterTiming = clip;
                return;
            }
        }

        Debug.LogWarning("長劍反擊缺少影格或時間表。", this);
    }

    void OpenCounterWindow()
    {
        if (counterTiming != null) counterReadyUntil = Time.time + CounterInputWindow;
    }

    void ClearCounterWindow() => counterReadyUntil = float.NegativeInfinity;

    bool TryStartCounter()
    {
        // LateUpdate 讓這一幀較晚命中的攻擊也能先完成格擋判定。
        if (Time.time > counterReadyUntil || parry == null || IsAttacking || Unavailable ||
            !player.CanMove || !player.IsGrounded || WantsJumpOrDash() || !attackAction.WasPressedThisFrame()) return false;

        ClearCounterWindow();
        startRequested = false;
        PrepareMeleeAttack();
        parry.SuspendHeldGuard(this, true);
        strikeFacing = player.FacingDirection;
        strike.ResetTargets();
        counterFrame = 0;
        RenderCounter();
        return true;
    }

    void AdvanceCounter(float deltaTime)
    {
        elapsed += deltaTime;
        int[] durations = counterTiming.frameDurationsMs;
        while (elapsed >= durations[counterFrame] * .001f)
        {
            elapsed -= durations[counterFrame] * .001f;
            counterFrame++;
            if (counterFrame == durations.Length)
            {
                FinishAttack();
                return;
            }
            if (counterFrame == counterTiming.strikeFrameIndex)
            {
                SoundManager.PlayEffect(SoundManager.SwordHeavy);
                DealDamage(CounterDamage);
                if (!IsCountering) return;
            }
        }
        RenderCounter();
    }

    void RenderCounter()
    {
        pose.sprite = counterPoses[counterFrame];
        pose.enabled = true;
        pose.color = original.color;
        effect.sprite = null;
        if (counterFrame == counterTiming.strikeFrameIndex)
        {
            float remainingMs = elapsed * 1000f;
            int[] durations = counterTiming.effects.frameDurationsMs;
            for (int i = 0; i < durations.Length; i++)
            {
                if (remainingMs < durations[i])
                {
                    effect.sprite = counterEffects[i];
                    break;
                }
                remainingMs -= durations[i];
            }
        }
        effect.enabled = effect.sprite != null;
        UpdateAttackFacing();
    }
}
