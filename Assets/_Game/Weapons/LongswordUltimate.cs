using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class LongswordComboAttack
{
    const string UltimateResources = "LongswordUltimate/";
    const float ChargeRequired = 100f;
    const int UltimateFrameCount = 48;
    const int ChopFirstFrame = 32;
    const int BeamFirstFrame = 40;
    const int FullBeamFirstFrame = 42;
    const int FullBeamEndFrame = 46;
    const int BeamHitCount = 9;
    const float BeamDamage = 10f;
    // V2 以普攻影格的 49.5% 輸出，還原同一世界比例。
    const float UltimatePixelsPerUnit = PixelsPerUnit * .495f;
    const float BeamMuzzle = 100f / UltimatePixelsPerUnit;
    const float BeamNativeLength = 554f / UltimatePixelsPerUnit;
    const float BeamHeight = 152f / UltimatePixelsPerUnit;

    [Serializable]
    sealed class UltimateTiming
    {
        public int[] frameDurationsMs;
    }

    readonly MeleeStrike beamStrike = new MeleeStrike();
    InputAction ultimateAction;
    SpriteRenderer ultimateEffect;
    Material ultimateMaterial;
    Sprite[] ultimatePoses, ultimateCastEffects, ultimateBeamEffects;
    float[] ultimateFrameEnds;
    float ultimateAge, fullBeamStart, fullBeamTime;
    int ultimateFrame = -1, ultimateStartedFrame, ultimateFacing, nextBeamHit;
    bool previousCanTurnWhileLocked, previousInvincibility;

    bool IsCastingUltimate => ultimateFrame >= 0;

    void EnableUltimateInput()
    {
        if (ultimateAction == null)
        {
            ultimateAction = new InputAction("LongswordUltimate", InputActionType.Button, "<Keyboard>/r");
            ultimateAction.AddBinding("<Gamepad>/rightTrigger");
        }
        ultimateAction.Enable();
        GameEvents.PlayerDamageDealt += ChargeUltimate;
    }

    void DisableUltimateInput()
    {
        GameEvents.PlayerDamageDealt -= ChargeUltimate;
        ultimateAction?.Disable();
    }

    void LoadUltimate()
    {
        var data = Resources.Load<TextAsset>(UltimateResources + "Timing");
        var clip = data != null ? JsonUtility.FromJson<UltimateTiming>(data.text) : null;
        if (ValidDurations(clip?.frameDurationsMs, UltimateFrameCount))
        {
            ultimatePoses = LoadUltimateSheet("Poses", UltimateFrameCount, 256, 272, new Vector2(146, 18));
            ultimateCastEffects = LoadUltimateSheet("Cast", 32, 384, 336, new Vector2(186, 30));
            ultimateBeamEffects = LoadUltimateSheet("Beam", 8, 624, 304, new Vector2(70, 66));
        }
        if (ultimatePoses == null || ultimateCastEffects == null || ultimateBeamEffects == null)
        {
            Debug.LogWarning("長劍大招缺少 V2 影格或時間表。", this);
            return;
        }

        ultimateFrameEnds = new float[UltimateFrameCount];
        int elapsedMs = 0;
        for (int i = 0; i < ultimateFrameEnds.Length; i++)
        {
            elapsedMs += clip.frameDurationsMs[i];
            ultimateFrameEnds[i] = elapsedMs * .001f;
        }
        fullBeamStart = ultimateFrameEnds[FullBeamFirstFrame - 1];
        fullBeamTime = ultimateFrameEnds[FullBeamEndFrame - 1] - fullBeamStart;
        ultimateEffect = CreateRenderer("Longsword Ultimate Effect", original.sortingOrder + 3);
        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ??
            Shader.Find("Sprites/Default");
        if (shader != null)
        {
            ultimateMaterial = new Material(shader) { name = "Longsword Ultimate FX" };
            ultimateEffect.sharedMaterial = ultimateMaterial;
        }
        GameEvents.RaiseUltimateChargeChanged(Mathf.Clamp(GameEvents.UltimateCharge.Current, 0f, ChargeRequired), ChargeRequired);
    }

    Sprite[] LoadUltimateSheet(string name, int count, int width, int height, Vector2 pivotPixels)
    {
        const int Columns = 4;
        int rows = count / Columns;
        var texture = Resources.Load<Texture2D>(UltimateResources + name);
        if (texture == null || texture.width != width * Columns || texture.height != height * rows) return null;

        var pivot = new Vector2(pivotPixels.x / width, pivotPixels.y / height);
        var frames = new Sprite[count];
        for (int i = 0; i < frames.Length; i++)
        {
            var rect = new Rect(i % Columns * width, (rows - 1 - i / Columns) * height, width, height);
            frames[i] = Sprite.Create(texture, rect, pivot, UltimatePixelsPerUnit, 0, SpriteMeshType.FullRect);
            ownedSprites.Add(frames[i]);
        }
        return frames;
    }

    void ChargeUltimate(float damageDealt)
    {
        if (ultimateEffect == null || IsCastingUltimate || (health != null && health.IsDead) ||
            damageDealt <= 0f || float.IsNaN(damageDealt) || float.IsInfinity(damageDealt)) return;
        float charge = Mathf.Min(ChargeRequired, GameEvents.UltimateCharge.Current + damageDealt);
        if (charge != GameEvents.UltimateCharge.Current)
            GameEvents.RaiseUltimateChargeChanged(charge, ChargeRequired);
    }

    bool TryStartUltimate()
    {
        if (ultimateEffect == null || !ultimateAction.WasPressedThisFrame() ||
            GameEvents.UltimateCharge.Current < ChargeRequired) return false;

        BeginUltimate();
        return true;
    }

    void BeginUltimate()
    {
        startRequested = false;
        idleFrame = -1;
        ultimateFrame = 0;
        ultimateAge = 0f;
        ultimateStartedFrame = Time.frameCount;
        nextBeamHit = 0;
        ultimateFacing = player.FacingDirection;
        previousCanTurnWhileLocked = player.CanTurnWhileLocked;
        player.CanMove = false;
        player.CanTurnWhileLocked = true;
        StopHorizontalMotion();
        if (health != null)
        {
            previousInvincibility = health.ExtraInvincible;
            health.ExtraInvincible = true;
        }
        HideOriginalRenderers();
        GameEvents.RaiseUltimateChargeChanged(0f, ChargeRequired);
        RenderUltimate();
    }

    void StopHorizontalMotion() =>
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);

    void AdvanceUltimate()
    {
        if (ultimateStartedFrame != Time.frameCount)
            // Boss 受擊有頓幀，大招仍按畫面時間播放，光束滿寬才會維持正好一秒。
            ultimateAge += Time.unscaledDeltaTime;

        while (ultimateFrame + 1 < UltimateFrameCount && ultimateAge >= ultimateFrameEnds[ultimateFrame])
        {
            ultimateFrame++;
            if (ultimateFrame == ChopFirstFrame)
            {
                ultimateFacing = player.FacingDirection;
                player.CanTurnWhileLocked = false;
                SoundManager.PlayEffect(SoundManager.SwordHeavy);
            }
            if (ultimateFrame == BeamFirstFrame) SoundManager.PlayEffect(SoundManager.LaserFire);
        }

        // 均分滿寬的一秒，在每個區段中央命中。掉幀時仍依序處理這一幀跨過的次數。
        while (IsCastingUltimate && nextBeamHit < BeamHitCount &&
            ultimateAge >= fullBeamStart + (nextBeamHit + .5f) / BeamHitCount * fullBeamTime)
        {
            nextBeamHit++;
            DealBeamPulse();
        }
        if (!IsCastingUltimate) return;
        if (ultimateAge >= ultimateFrameEnds[UltimateFrameCount - 1])
        {
            ReleaseUltimate(refundBeforeLaunch: false);
            EnterIdlePose();
            return;
        }
        RenderUltimate();
    }

    void RenderUltimate()
    {
        bool flip = ultimateFrame >= ChopFirstFrame && ultimateFacing != player.FacingDirection;
        pose.sprite = ultimatePoses[ultimateFrame];
        pose.flipX = flip;
        pose.color = original.color;
        pose.enabled = true;

        bool beam = ultimateFrame >= BeamFirstFrame;
        ultimateEffect.enabled = ultimateFrame >= FrameCount && ultimateFrame < UltimateFrameCount - 1;
        ultimateEffect.flipX = flip;
        if (!ultimateEffect.enabled) return;
        Transform effectTransform = ultimateEffect.transform;
        effectTransform.localPosition = pose.transform.localPosition;
        effectTransform.localScale = Vector3.one;
        if (beam)
        {
            effectTransform.localPosition += Vector3.right * (flip ? -BeamMuzzle : BeamMuzzle);
            effectTransform.localScale = new Vector3(BeamLength() / (BeamNativeLength * UltimateScaleX), 1f, 1f);
            ultimateEffect.sprite = ultimateBeamEffects[ultimateFrame - BeamFirstFrame];
        }
        else ultimateEffect.sprite = ultimateCastEffects[ultimateFrame - FrameCount];
    }

    float UltimateScaleX => Mathf.Max(.001f, Mathf.Abs(player.transform.lossyScale.x));

    float BeamLength()
    {
        float minimum = BeamNativeLength * UltimateScaleX;
        var camera = Camera.main;
        if (camera == null) return minimum;
        Vector3 anchor = pose.transform.position + Vector3.right * (BeamMuzzle * UltimateScaleX * ultimateFacing);
        float depth = camera.transform.InverseTransformPoint(anchor).z;
        Vector3 edge = camera.ViewportToWorldPoint(new Vector3(ultimateFacing > 0 ? 1f : 0f, .5f, depth));
        return Mathf.Max(minimum, (edge.x - anchor.x) * ultimateFacing + .35f);
    }

    void DealBeamPulse()
    {
        float length = BeamLength();
        float height = BeamHeight * Mathf.Abs(player.transform.lossyScale.y);
        float floorOffset = pose.transform.position.y - player.transform.position.y;
        var offset = new Vector2(BeamMuzzle * UltimateScaleX + length * .5f, floorOffset + height * .5f);
        beamStrike.ResetTargets();
        beamStrike.DealDamage(player, ultimateFacing, offset, new Vector2(length, height), targetLayers, BeamDamage);
    }

    void ReleaseUltimate(bool refundBeforeLaunch)
    {
        if (!IsCastingUltimate) return;
        bool refund = refundBeforeLaunch && ultimateFrame < BeamFirstFrame &&
            (health == null || !health.IsDead) && GameEvents.UltimateCharge.Maximum > 0f;
        ultimateFrame = -1;
        if (ultimateEffect != null)
        {
            ultimateEffect.enabled = false;
            ultimateEffect.sprite = null;
        }
        if (player != null)
        {
            player.CanMove = true;
            player.CanTurnWhileLocked = previousCanTurnWhileLocked;
        }
        if (health != null) health.ExtraInvincible = previousInvincibility;
        if (refund) GameEvents.RaiseUltimateChargeChanged(ChargeRequired, ChargeRequired);
    }

    void DestroyUltimate()
    {
        ultimateAction?.Dispose();
        if (ultimateEffect != null) ReleaseOwned(ultimateEffect.gameObject);
        if (ultimateMaterial != null) ReleaseOwned(ultimateMaterial);
    }
}
