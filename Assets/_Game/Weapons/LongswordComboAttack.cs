using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>長劍普攻、大招、格擋、反擊與雙手側持待機。</summary>
[DefaultExecutionOrder(-50)]
public sealed partial class LongswordComboAttack : MonoBehaviour
{
    const string ResourceRoot = "LongswordCombo/Longsword_";
    const int StageCount = 4;
    const int FrameCount = 8;
    const int FirstHitFrame = 4;
    const int GuardWalkColumns = 3;
    const int GuardWalkRows = 2;
    const float PixelsPerUnit = 190f;
    // 格擋圖的斗篷和靴子比長劍待機圖亮，校正這個姿勢的色調。
    static readonly Color GuardTint = new Color(.91f, .91f, .88f);
    static readonly float[] DamageMultipliers = { 1f, 1f, 1.2f, 1.5f };
    static readonly float[] AdvanceDistances = { .15f, .15f, .10f, .25f };

    [SerializeField, Min(0f)] float damage = MeleeStrike.DefaultDamage;
    [SerializeField] Vector2 hitboxSize = new Vector2(1.25f, 1.15f);
    [SerializeField] Vector2 hitboxOffset = new Vector2(.65f, .05f);
    [SerializeField] LayerMask targetLayers = ~0;
    [SerializeField, Min(0f)] float advanceScale = 1f;

    [Serializable] sealed class IdleTiming { public int[] frameDurationsMs; }
    [Serializable] sealed class AttackTiming
    {
        public int row;
        public int effectCellWidth;
        public int[] frameDurationsMs;
        public int[] effectColumns;
    }
    [Serializable] sealed class ComboTiming
    {
        public int cellSize;
        public int[] pivotFromBottomLeft;
        public int[] guardWalkFrameDurationsMs;
        public IdleTiming idle;
        public AttackTiming[] attacks;
    }

    readonly MeleeStrike strike = new MeleeStrike();
    readonly List<Sprite> ownedSprites = new List<Sprite>();
    PlayerController player;
    PlayerHealth health;
    PlayerParry parry;
    PlayerDash dash;
    Rigidbody2D body;
    InputAction attackAction, jumpAction, dashAction;
    SpriteRenderer original, ghost, pose, effect;
    SpriteRenderer[] floatingWeapon;
    bool[] hiddenWeapon;
    bool hiddenOriginal, hiddenGhost, ownsRendering;

    ComboTiming timing;
    Sprite[] attacks, effects, idle, guardIdle, guardWalk, guardLoop;
    Sprite guard;
    int stage = -1, frame, idleFrame = -1, guardFrame, strikeFacing, observedFacing;
    bool startRequested, queued, showingGuard;
    float elapsed, previousSpeedMultiplier, groundGraceUntil;

    public bool IsAttacking => stage >= 0 || IsCastingUltimate || IsCountering;
    bool IsHitFrame => frame == FirstHitFrame || frame == FirstHitFrame + 1;
    bool Unavailable => !player.enabled || (health != null && health.IsDead) ||
        player.CinematicLock || (dash != null && dash.IsDashing);
    bool IsGuarding => parry != null && parry.IsGuarding;
    bool Blocked => Unavailable || IsGuarding || (parry != null && parry.IsParrying);
    bool CanShowGuard => guard != null && !Unavailable && IsGuarding;
    bool CanStart => !IsAttacking && player.CanMove && player.IsGrounded && !Blocked;
    bool CanIdle => player.CanMove && player.IsGrounded && Mathf.Abs(player.MoveInput) <= .01f && !Blocked;
    float FrameDuration => timing.attacks[stage].frameDurationsMs[frame] * .001f;

    void Start()
    {
        player = GetComponentInParent<PlayerController>();
        if (player == null || !player.TryGetComponent(out PlayerAnimator animator) ||
            animator.visual == null || !player.TryGetComponent(out body))
        {
            enabled = false;
            return;
        }
        player.TryGetComponent(out health);
        player.TryGetComponent(out dash);
        attackAction = InputSystem.actions?.FindAction("Player/Attack");
        jumpAction = InputSystem.actions?.FindAction("Player/Jump");
        dashAction = InputSystem.actions?.FindAction("Player/Sprint");
        if (attackAction == null || !LoadFrames())
        {
            Debug.LogWarning("長劍缺少攻擊按鍵或動畫影格，無法播放連擊。", this);
            enabled = false;
            return;
        }

        original = animator.visual;
        ghost = original.transform.Find("Crossfade Ghost")?.GetComponent<SpriteRenderer>();
        floatingWeapon = GetComponentsInChildren<SpriteRenderer>(true);
        hiddenWeapon = new bool[floatingWeapon.Length];
        pose = CreateRenderer("Longsword Pose", original.sortingOrder);
        effect = CreateRenderer("Longsword Effect", original.sortingOrder + 2);
        LoadCounter();
        LoadUltimate();
    }

    bool LoadFrames()
    {
        var data = Resources.Load<TextAsset>(ResourceRoot + "Timing");
        if (data == null) return false;
        timing = JsonUtility.FromJson<ComboTiming>(data.text);
        if (timing == null || timing.cellSize <= 0 || timing.pivotFromBottomLeft?.Length != 2 ||
            timing.attacks?.Length != StageCount || !ValidDurations(timing.idle?.frameDurationsMs, 4)) return false;
        foreach (var clip in timing.attacks)
        {
            if (clip == null || clip.row < 0 || clip.row >= StageCount ||
                !ValidDurations(clip.frameDurationsMs, FrameCount) || clip.effectColumns == null) return false;
        }

        attacks = LoadSheet("Poses", FrameCount, StageCount);
        effects = LoadEffects();
        idle = LoadSheet("Idle", timing.idle.frameDurationsMs.Length, 1);
        var guardTexture = LoadAtlas("Guard", 1, 1);
        if (guardTexture != null)
        {
            guard = CreateCell(guardTexture, new Rect(0, 0, timing.cellSize, timing.cellSize));
            guardIdle = LoadSheet("GuardIdle", timing.idle.frameDurationsMs.Length, 1);
            if (ValidDurations(timing.guardWalkFrameDurationsMs, GuardWalkColumns * GuardWalkRows))
                guardWalk = LoadSheet("GuardWalk", GuardWalkColumns, GuardWalkRows);
        }
        else if (parry != null)
            Debug.LogWarning("長劍缺少格擋影格，無法顯示格擋姿勢。", this);
        return attacks != null && effects != null && idle != null;
    }

    static bool ValidDurations(int[] durations, int count)
    {
        if (durations?.Length != count) return false;
        foreach (int duration in durations) if (duration <= 0) return false;
        return true;
    }

    Sprite[] LoadSheet(string name, int columns, int rows)
    {
        var texture = LoadAtlas(name, columns, rows);
        if (texture == null) return null;
        int cell = timing.cellSize;
        var sprites = new Sprite[columns * rows];
        for (int i = 0; i < sprites.Length; i++)
        {
            var rect = new Rect(i % columns * cell, (rows - 1 - i / columns) * cell, cell, cell);
            sprites[i] = CreateCell(texture, rect);
        }
        return sprites;
    }

    Sprite[] LoadEffects()
    {
        var texture = LoadAtlas("FX", FrameCount, StageCount);
        if (texture == null) return null;
        int cell = timing.cellSize;
        var sprites = new Sprite[FrameCount * StageCount];
        foreach (var clip in timing.attacks)
        {
            // 直線劍光可以跨出角色的方形影格，仍以相同像素座標作為支點。
            int width = clip.effectCellWidth == 0 ? cell : clip.effectCellWidth;
            if (width < cell || width > texture.width) return null;
            int y = (StageCount - 1 - clip.row) * cell;
            foreach (int column in clip.effectColumns)
            {
                if (column < 0 || column >= FrameCount || column >= texture.width / width) return null;
                int index = clip.row * FrameCount + column;
                sprites[index] = CreateCell(texture, new Rect(column * width, y, width, cell));
            }
        }
        return sprites;
    }

    Texture2D LoadAtlas(string name, int columns, int rows)
    {
        var texture = Resources.Load<Texture2D>(ResourceRoot + name);
        int cell = timing.cellSize;
        return texture != null && texture.width == columns * cell && texture.height == rows * cell
            ? texture
            : null;
    }

    Sprite CreateCell(Texture2D texture, Rect rect)
    {
        var pivot = new Vector2(timing.pivotFromBottomLeft[0] / rect.width, timing.pivotFromBottomLeft[1] / rect.height);
        var sprite = Sprite.Create(texture, rect, pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
        ownedSprites.Add(sprite);
        return sprite;
    }

    SpriteRenderer CreateRenderer(string label, int sortingOrder)
    {
        var child = new GameObject(label);
        child.transform.SetParent(player.transform, false);
        child.transform.localPosition = original.transform.localPosition;
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sharedMaterial = original.sharedMaterial;
        renderer.sortingLayerID = original.sortingLayerID;
        renderer.sortingOrder = sortingOrder;
        renderer.enabled = false;
        return renderer;
    }

    void Update()
    {
        if (pose == null || Time.timeScale <= 0f) return;
        bool jumpOrDash = WantsJumpOrDash();
        if (Unavailable || !player.CanMove || jumpOrDash) ClearCounterWindow();
        if (IsCastingUltimate)
        {
            if (!player.enabled || (health != null && health.IsDead) ||
                (ultimateFrame < BeamFirstFrame && player.CinematicLock)) StopSequence();
            return;
        }
        if (IsCountering)
        {
            if (Unavailable || !player.CanMove || jumpOrDash || (!player.IsGrounded && Time.time > groundGraceUntil))
                StopSequence();
            return;
        }
        if (CanShowGuard) return;
        if (Blocked)
        {
            StopSequence();
            return;
        }
        if (CanStart && TryStartUltimate())
        {
            ClearCounterWindow();
            showingGuard = false;
            return;
        }

        bool interrupt = jumpOrDash ||
            (parry != null && parry.enabled && parry.parryAction.WasPressedThisFrame());
        // 先解除普攻的速度限制，讓原本的跳躍、閃避或彈反在同一幀接手。
        if (interrupt || (IsAttacking && !player.IsGrounded && Time.time > groundGraceUntil))
        {
            StopSequence();
            return;
        }
        if (!attackAction.WasPressedThisFrame()) return;
        if (IsAttacking) queued = stage < StageCount - 1;
        else startRequested = CanStart;
    }

    bool WantsJumpOrDash() =>
        (jumpAction?.WasPressedThisFrame() ?? false) || (dashAction?.WasPressedThisFrame() ?? false) ||
        (dash != null && dash.gamepadDashAction.WasPressedThisFrame());

    void LateUpdate()
    {
        if (pose == null || !player.enabled || Time.timeScale <= 0f) return;
        if (IsCastingUltimate)
        {
            AdvanceUltimate();
            return;
        }
        if (IsCountering)
        {
            if (Unavailable || !player.CanMove)
            {
                StopSequence();
                return;
            }
            ObserveAttackFacing();
            AdvanceCounter(Time.deltaTime);
            return;
        }
        if (CanShowGuard)
        {
            ShowGuard();
            TryStartCounter();
            return;
        }
        if (TryStartCounter()) return;
        if (startRequested)
        {
            startRequested = false;
            if (CanStart)
            {
                BeginAttack();
                return;
            }
        }
        if (showingGuard)
        {
            if (CanIdle) EnterIdlePose();
            else StopSequence();
            return;
        }

        if (IsAttacking)
        {
            ObserveAttackFacing();
            AdvancePlayback(Time.deltaTime);
            if (IsAttacking) UpdateAttackFacing();
        }
        else if (idleFrame >= 0)
        {
            if (!CanIdle) StopSequence();
            else AdvanceIdle(Time.deltaTime);
        }
        if (pose.enabled) pose.color = original.color;
    }

    void ObserveAttackFacing()
    {
        // 根物件翻面會重建地面接觸，給新接觸兩個物理影格恢復。
        if (observedFacing != player.FacingDirection && player.IsGrounded)
            groundGraceUntil = Time.time + 2f * Time.fixedDeltaTime;
        observedFacing = player.FacingDirection;
    }

    void ShowGuard()
    {
        if (!showingGuard)
        {
            showingGuard = true;
            guardLoop = null;
            startRequested = false;
            ReleaseAttack();
            idleFrame = -1;
            HideOriginalRenderers();
        }
        pose.sprite = GuardPose();
        pose.flipX = false;
        pose.color = original.color * GuardTint;
        pose.enabled = true;
    }

    Sprite GuardPose()
    {
        bool walking = Mathf.Abs(player.MoveInput) > .01f && Mathf.Abs(body.linearVelocity.x) > .01f;
        Sprite[] nextLoop = player.IsGrounded ? (walking ? guardWalk : guardIdle) : null;
        if (guardLoop != nextLoop)
        {
            guardLoop = nextLoop;
            guardFrame = 0;
            elapsed = 0f;
        }
        else if (guardLoop != null)
        {
            int[] durations = walking ? timing.guardWalkFrameDurationsMs : timing.idle.frameDurationsMs;
            AdvanceLoop(ref guardFrame, durations, Time.deltaTime);
        }
        return guardLoop != null ? guardLoop[guardFrame] : guard;
    }

    void BeginAttack()
    {
        ClearCounterWindow();
        PrepareMeleeAttack();
        StartStage(0);
    }

    void PrepareMeleeAttack()
    {
        showingGuard = false;
        HideOriginalRenderers();
        idleFrame = -1;
        previousSpeedMultiplier = player.SpeedMultiplier;
        player.SpeedMultiplier = 0f;
        StopHorizontalMotion();
        observedFacing = player.FacingDirection;
        groundGraceUntil = float.NegativeInfinity;
        elapsed = 0f;
        pose.color = original.color;
    }

    void StartStage(int next)
    {
        stage = next;
        frame = 0;
        queued = false;
        // 本段鎖住出劍方向，下段才使用玩家最新的左右朝向。
        strikeFacing = player.FacingDirection;
        strike.ResetTargets();
        strike.StopAdvance();
        EnterFrame();
        UpdateAttackFacing();
    }

    void AdvancePlayback(float deltaTime)
    {
        elapsed += deltaTime;
        while (IsAttacking && elapsed >= FrameDuration)
        {
            elapsed -= FrameDuration;
            frame++;
            if (frame < FrameCount) EnterFrame();
            else if (queued && stage < StageCount - 1) StartStage(stage + 1);
            else FinishAttack();
        }
    }

    void EnterFrame()
    {
        AttackTiming clip = timing.attacks[stage];
        int index = clip.row * FrameCount + frame;
        pose.sprite = attacks[index];
        pose.enabled = true;
        effect.sprite = effects[index];
        effect.enabled = effect.sprite != null;
        if (frame == FirstHitFrame)
        {
            strike.StartAdvance(AdvanceDistances[stage] * Mathf.Max(0f, advanceScale), FrameDuration);
            SoundManager.PlayEffect(stage == StageCount - 1 ? SoundManager.SwordHeavy : SoundManager.SwordSwing);
        }
        if (IsHitFrame) DealDamage();
    }

    void UpdateAttackFacing()
    {
        // 玩家根物件會即時翻面，用 SpriteRenderer 抵消同一段內改變的朝向。
        pose.flipX = effect.flipX = strikeFacing != player.FacingDirection;
    }

    void FixedUpdate()
    {
        if (IsCastingUltimate)
        {
            if (player.enabled && !Blocked) StopHorizontalMotion();
            return;
        }
        if (stage < 0 || !player.enabled || Blocked || Time.timeScale <= 0f) return;
        strike.ApplyAdvance(body, strikeFacing);
        if (IsHitFrame) DealDamage();
    }

    void DealDamage() => DealDamage(Mathf.Max(0f, damage) * DamageMultipliers[stage]);

    void DealDamage(float amount)
    {
        var size = new Vector2(Mathf.Max(.01f, hitboxSize.x), Mathf.Max(.01f, hitboxSize.y));
        strike.DealDamage(player, strikeFacing, hitboxOffset, size, targetLayers, amount);
    }

    void FinishAttack()
    {
        ReleaseAttack();
        if (CanShowGuard)
        {
            ShowGuard();
            return;
        }
        if (!CanIdle)
        {
            StopSequence();
            return;
        }
        EnterIdlePose();
    }

    void EnterIdlePose()
    {
        showingGuard = false;
        idleFrame = 0;
        elapsed = 0f;
        pose.flipX = false;
        pose.color = original.color;
        pose.sprite = idle[idleFrame];
        pose.enabled = true;
    }

    void AdvanceIdle(float deltaTime)
    {
        AdvanceLoop(ref idleFrame, timing.idle.frameDurationsMs, deltaTime);
        pose.sprite = idle[idleFrame];
    }

    void AdvanceLoop(ref int frameIndex, int[] durations, float deltaTime)
    {
        elapsed += deltaTime;
        while (elapsed >= durations[frameIndex] * .001f)
        {
            elapsed -= durations[frameIndex] * .001f;
            frameIndex = (frameIndex + 1) % durations.Length;
        }
    }

    void ReleaseAttack()
    {
        if (stage < 0 && !IsCountering) return;
        if (IsCountering && parry != null) parry.SuspendHeldGuard(this, false);
        counterFrame = -1;
        stage = -1;
        queued = false;
        strike.StopAdvance();
        if (effect != null)
        {
            effect.enabled = false;
            effect.sprite = null;
        }
        if (player != null && player.SpeedMultiplier == 0f)
            player.SpeedMultiplier = previousSpeedMultiplier;
    }

    void HideOriginalRenderers()
    {
        if (ownsRendering) return;
        ownsRendering = true;
        hiddenOriginal = original.forceRenderingOff;
        original.forceRenderingOff = true;
        if (ghost != null)
        {
            hiddenGhost = ghost.forceRenderingOff;
            ghost.forceRenderingOff = true;
        }
        for (int i = 0; i < floatingWeapon.Length; i++)
        {
            hiddenWeapon[i] = floatingWeapon[i].forceRenderingOff;
            floatingWeapon[i].forceRenderingOff = true;
        }
    }

    void StopSequence()
    {
        startRequested = false;
        ReleaseUltimate(refundBeforeLaunch: true);
        ReleaseAttack();
        idleFrame = -1;
        showingGuard = false;
        guardLoop = null;
        if (!ownsRendering) return;
        ownsRendering = false;
        if (pose != null) pose.enabled = false;
        if (original != null) original.forceRenderingOff = hiddenOriginal;
        if (ghost != null) ghost.forceRenderingOff = hiddenGhost;
        for (int i = 0; i < floatingWeapon.Length; i++)
            if (floatingWeapon[i] != null) floatingWeapon[i].forceRenderingOff = hiddenWeapon[i];
    }

    void OnEnable()
    {
        parry = GetComponentInParent<PlayerParry>();
        if (parry != null)
        {
            parry.UseHeldGuard(this);
            parry.HeldGuardSucceeded += OpenCounterWindow;
        }
        EnableUltimateInput();
    }

    void OnDisable()
    {
        if (parry != null)
        {
            parry.HeldGuardSucceeded -= OpenCounterWindow;
            parry.ReleaseHeldGuard(this);
        }
        ClearCounterWindow();
        DisableUltimateInput();
        StopSequence();
    }

    static void ReleaseOwned(UnityEngine.Object asset)
    {
        if (Application.isPlaying) Destroy(asset);
        else DestroyImmediate(asset);
    }

    void OnDestroy()
    {
        StopSequence();
        DestroyUltimate();
        if (pose != null) ReleaseOwned(pose.gameObject);
        if (effect != null) ReleaseOwned(effect.gameObject);
        foreach (var sprite in ownedSprites) if (sprite != null) ReleaseOwned(sprite);
    }
}
