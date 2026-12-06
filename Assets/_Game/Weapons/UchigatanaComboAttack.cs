using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>打刀五段連擊與四連斬大招，沿用受傷介面及大招條事件。</summary>
[DefaultExecutionOrder(-50)]
public sealed class UchigatanaComboAttack : MonoBehaviour
{
    const int UltimateStage = 5;
    const int CellPixels = 512;
    const int SheetColumns = 8;
    const int UltimateSheetRows = 4;
    const float UltimateFrameDuration = 1f / 40f;

    static readonly float[][] ComboDurations =
    {
        new[] { .045f, .035f, .035f, .045f, .040f, .040f, .045f, .040f },
        new[] { .040f, .035f, .035f, .045f, .040f, .040f, .045f, .040f },
        new[] { .050f, .045f, .040f, .050f, .050f, .055f, .055f, .050f },
        new[] { .065f, .075f, .045f, .060f, .065f, .070f, .075f, .070f },
        new[] { .090f, .160f, .050f, .070f, .100f, .140f, .160f, .180f }
    };
    static readonly float[] ComboDamage = { 1f, 1f, 1.2f, 1.5f, 2f };
    static readonly float[] ComboAdvance = { .15f, .15f, .10f, .05f, .65f };
    static readonly int[] UltimatePoseCells =
    {
        0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10,
        11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22,
        23, 24, 25, 26, 27, 28, 29, 30, 31, 0, 0, 0
    };
    static readonly int[] UltimateHitFrames = { 5, 11, 17, 24 };
    static readonly float[] UltimateDamage = { 1.5f, 1.5f, 2f, 2.5f };
    static readonly float[] UltimateAdvance = { .25f, .30f, .35f, .55f };

    [System.Serializable]
    public sealed class Settings
    {
        [Tooltip("第一段的傷害，其他段依序乘 1、1、1.2、1.5、2")]
        [Min(0)] public float damage = 12f;
        [Tooltip("播放倍率，大於 1 播得更快")]
        [Min(.1f)] public float playbackSpeed = 1f;
        [Tooltip("每格寬高倍率，1 為原始大小")]
        public Vector2 visualScale = Vector2.one;
        [Tooltip("普攻刀光的獨立寬高倍率，X 越大向前延伸越遠")]
        public Vector2 effectScale = new Vector2(1.5f, 1.2f);
        [Tooltip("命中範圍的寬高，單位與場景相同")]
        public Vector2 hitboxSize = new Vector2(1.25f, 1.15f);
        [Tooltip("命中範圍中心相對玩家，X 會依朝向翻轉")]
        public Vector2 hitboxOffset = new Vector2(.65f, .05f);
        [Tooltip("每段前進距離的倍率，0 表示原地攻擊")]
        [Min(0)] public float advanceScale = 1f;
        [Tooltip("可以受攻擊的物件圖層，仍會排除玩家自己")]
        public LayerMask targetLayers = ~0;
        [Tooltip("大招施放按鍵，預設 R，沿用新版 Input System")]
        public InputAction ultimateAction = new InputAction("UchigatanaUltimate", InputActionType.Button, "<Keyboard>/r");
        [Tooltip("累積多少傷害後蓄滿大招")]
        [Min(1f)] public float ultimateChargeRequired = 100f;
        [Tooltip("大招的額外命中範圍倍率")]
        [Min(1f)] public float ultimateRangeScale = 1.6f;
        [Tooltip("大招刀光的獨立寬高倍率")]
        public Vector2 ultimateEffectScale = new Vector2(2.28f, 1.64f);
        [Tooltip("大招刀光往出刀方向移出的距離")]
        [Min(0f)] public float ultimateEffectForwardOffset = .32f;
    }

    public Settings tuning = new Settings();
    public bool IsAttacking { get; private set; }
    float ultimateCharge;
    bool initialized;

    PlayerController player;
    PlayerParry parry;
    PlayerDash dash;
    PlayerHealth health;
    Rigidbody2D body;
    InputAction attackAction, jumpAction, dashAction;
    UchigatanaParryVisual parryVisual;
    SpriteRenderer original, ghost, pose, effect;
    SpriteRenderer[] weaponRenderers;
    bool[] hiddenWeapon;
    bool hiddenOriginal, hiddenGhost;
    readonly Sprite[][] frames = new Sprite[UltimateStage + 1][];
    readonly Sprite[][] effects = new Sprite[UltimateStage + 1][];
    readonly List<Sprite> ownedSprites = new List<Sprite>();
    readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
    readonly RaycastHit2D[] castHits = new RaycastHit2D[16];
    int stage, frame, facing, ultimateStrike;
    float elapsed, previousSpeedMultiplier, recoveryJumpBuffer, groundContactGraceUntil;
    bool queued, ownsMovement;
    float advanceRemaining, advanceTime;

    bool IsUltimate => stage == UltimateStage;
    float CurrentFrameDuration => IsUltimate ? UltimateFrameDuration : ComboDurations[stage][frame];
    bool IsHitFrame => IsUltimate
        ? ultimateStrike >= 0 && frame <= UltimateHitFrames[ultimateStrike] + 1
        : frame == 3 || frame == 4;

    void Start()
    {
        player = GetComponentInParent<PlayerController>();
        if (player == null || !player.TryGetComponent(out PlayerAnimator animator) ||
            animator.visual == null || !player.TryGetComponent(out body))
        {
            enabled = false;
            return;
        }
        player.TryGetComponent(out parry);
        player.TryGetComponent(out dash);
        player.TryGetComponent(out health);
        parryVisual = GetComponent<UchigatanaParryVisual>();
        attackAction = InputSystem.actions?.FindAction("Player/Attack");
        jumpAction = InputSystem.actions?.FindAction("Player/Jump");
        dashAction = InputSystem.actions?.FindAction("Player/Sprint");
        if (attackAction == null || !LoadFrames())
        {
            Debug.LogWarning("打刀連擊缺少共用攻擊鍵或影格，請確認素材匯入完成。", this);
            enabled = false;
            return;
        }
        if (frames[UltimateStage] == null)
            Debug.LogWarning("打刀四連斬缺少角色或刀光圖集，目前無法施放大招。", this);
        original = animator.visual;
        var ghostTransform = original.transform.Find("Crossfade Ghost");
        if (ghostTransform != null) ghost = ghostTransform.GetComponent<SpriteRenderer>();
        weaponRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        hiddenWeapon = new bool[weaponRenderers.Length];
        pose = CreateRenderer("Uchigatana Combo Pose", original.sortingOrder);
        effect = CreateRenderer("Uchigatana Combo Effect", original.sortingOrder + 2);
        ultimateCharge = Mathf.Clamp(GameEvents.UltimateCharge.Current, 0f, ChargeMaximum);
        initialized = true;
        tuning.ultimateAction.Enable();
        PublishCharge();
    }

    SpriteRenderer CreateRenderer(string label, int order)
    {
        var child = new GameObject(label);
        // 掛在玩家根物件，避免一般待機呼吸對連擊影格額外拉伸。
        child.transform.SetParent(player.transform, false);
        child.transform.localPosition = original.transform.localPosition;
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sharedMaterial = original.sharedMaterial;
        renderer.sortingLayerID = original.sortingLayerID;
        renderer.sortingOrder = order;
        renderer.enabled = false;
        return renderer;
    }

    bool LoadFrames()
    {
        for (int i = 0; i < UltimateStage; i++)
        {
            string path = "UchigatanaCombo/attack_" + (i + 1).ToString("00");
            frames[i] = LoadSheet(path, 1);
            effects[i] = LoadSheet(path + "_fx", 1);
            if (frames[i] == null || effects[i] == null) return false;
        }

        var ultimatePoses = LoadSheet("UchigatanaCombo/ultimate_poses", UltimateSheetRows);
        var ultimateEffects = LoadSheet("UchigatanaCombo/ultimate_fx", UltimateSheetRows);
        if (ultimatePoses == null || ultimateEffects == null) return true;
        frames[UltimateStage] = new Sprite[UltimatePoseCells.Length];
        for (int i = 0; i < UltimatePoseCells.Length; i++)
            frames[UltimateStage][i] = ultimatePoses[UltimatePoseCells[i]];
        effects[UltimateStage] = ultimateEffects;
        return true;
    }

    Sprite[] LoadSheet(string path, int rows)
    {
        var texture = Resources.Load<Texture2D>(path);
        if (texture == null || texture.width != SheetColumns * CellPixels ||
            texture.height != rows * CellPixels) return null;

        var sprites = new Sprite[SheetColumns * rows];
        for (int i = 0; i < sprites.Length; i++)
        {
            int x = i % SheetColumns * CellPixels;
            int y = (rows - 1 - i / SheetColumns) * CellPixels;
            sprites[i] = Sprite.Create(texture, new Rect(x, y, CellPixels, CellPixels),
                new Vector2(.5f, 42f / CellPixels), 280f, 0, SpriteMeshType.FullRect);
            ownedSprites.Add(sprites[i]);
        }
        return sprites;
    }

    void Update()
    {
        if (pose == null) return;
        if (health != null && health.IsDead)
        {
            StopAttack();
            return;
        }
        if (!player.enabled || Time.timeScale <= 0f) return;

        // 先釋放移動鎖，讓既有彈反與閃避在同一幀接收原本的輸入。
        bool jumpPressed = jumpAction?.WasPressedThisFrame() ?? false;
        bool interrupt = jumpPressed || (parry != null && parry.enabled && parry.parryAction.WasPressedThisFrame()) ||
            (dashAction?.WasPressedThisFrame() ?? false) ||
            (dash != null && dash.gamepadDashAction.WasPressedThisFrame());
        bool finalRecovery = IsUltimate
            ? frame > UltimateHitFrames[UltimateHitFrames.Length - 1] + 1
            : stage == UltimateStage - 1 && frame >= 5;
        bool lostGround = !player.IsGrounded && (IsUltimate || Time.time > groundContactGraceUntil);
        if (IsAttacking && ((!finalRecovery && interrupt) || lostGround ||
            (parry != null && parry.IsParrying) || (dash != null && dash.IsDashing)))
        {
            StopAttack();
            return;
        }
        if (IsAttacking && !IsUltimate && finalRecovery)
        {
            // 第五段收招仍擋下取消輸入，並等玩家的跳躍緩衝過期才解除這次鎖定。
            recoveryJumpBuffer = jumpPressed ? player.jumpBufferTime : recoveryJumpBuffer - Time.deltaTime;
            if (interrupt || recoveryJumpBuffer > 0f) LockMovement();
            else ReleaseMovement();
        }

        bool canStart = !IsAttacking && player.CanMove && player.IsGrounded &&
            !(parry != null && parry.IsParrying) && !(dash != null && dash.IsDashing);
        bool startedUltimate = canStart && tuning.ultimateAction.WasPressedThisFrame() && TryBeginUltimate();
        if (!startedUltimate && attackAction.WasPressedThisFrame())
        {
            if (IsAttacking) queued = stage < UltimateStage - 1;
            else if (canStart && !interrupt) BeginAttack();
        }

        if (IsUltimate) AdvancePlayback(Time.deltaTime);
    }

    void AdvancePlayback(float deltaTime)
    {
        if (!IsAttacking) return;
        elapsed += deltaTime * Mathf.Max(.1f, tuning.playbackSpeed);
        while (IsAttacking && elapsed >= CurrentFrameDuration)
        {
            elapsed -= CurrentFrameDuration;
            frame++;
            if (frame == frames[stage].Length)
            {
                if (!queued || stage >= UltimateStage - 1)
                {
                    StopAttack();
                    break;
                }
                stage++;
                frame = 0;
                queued = false;
                hitTargets.Clear();
            }
            EnterFrame();
        }
    }

    void BeginAttack() => BeginSequence(0);

    bool TryBeginUltimate()
    {
        if (frames[UltimateStage] == null || ultimateCharge < ChargeMaximum) return false;
        BeginSequence(UltimateStage);
        ultimateCharge = 0f;
        PublishCharge();
        return true;
    }

    void BeginSequence(int firstStage)
    {
        if (parryVisual != null) parryVisual.InterruptForAttack();
        hiddenOriginal = original.forceRenderingOff;
        original.forceRenderingOff = true;
        if (ghost != null)
        {
            hiddenGhost = ghost.forceRenderingOff;
            ghost.forceRenderingOff = true;
        }
        for (int i = 0; i < weaponRenderers.Length; i++)
        {
            hiddenWeapon[i] = weaponRenderers[i].forceRenderingOff;
            weaponRenderers[i].forceRenderingOff = true;
        }
        stage = firstStage;
        if (IsUltimate) LockMovement();
        else
        {
            // 讓原本的方向輸入照常更新朝向，攻擊期間的位移仍由武器控制。
            previousSpeedMultiplier = player.SpeedMultiplier;
            player.SpeedMultiplier = 0f;
        }
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        facing = player.FacingDirection;
        frame = 0;
        ultimateStrike = -1;
        elapsed = 0f;
        recoveryJumpBuffer = 0f;
        groundContactGraceUntil = float.NegativeInfinity;
        queued = false;
        hitTargets.Clear();
        IsAttacking = true;
        EnterFrame();
    }

    void EnterFrame()
    {
        pose.sprite = frames[stage][frame];
        effect.sprite = frame < effects[stage].Length ? effects[stage][frame] : null;
        pose.enabled = true;
        effect.enabled = effect.sprite != null;

        if (IsUltimate)
        {
            int nextStrike = ultimateStrike + 1;
            if (nextStrike < UltimateHitFrames.Length && frame == UltimateHitFrames[nextStrike])
            {
                ultimateStrike = nextStrike;
                hitTargets.Clear();
                StartAdvance(UltimateAdvance[ultimateStrike], 2f * UltimateFrameDuration);
                SoundManager.PlayEffect(SoundManager.SwordHeavy);   // 大招每一刀（12-01 D 代加）
            }
        }
        else if (frame == 3)
        {
            StartAdvance(ComboAdvance[stage], CurrentFrameDuration);
            // 揮刀聲：第 5 段用比較重的聲音（12-01 D 代加）
            SoundManager.PlayEffect(stage == UltimateStage - 1 ? SoundManager.SwordHeavy : SoundManager.SwordSwing);
        }
        if (IsHitFrame) DealDamage();
    }

    void StartAdvance(float distance, float duration)
    {
        advanceRemaining = distance * Mathf.Max(0f, tuning.advanceScale);
        advanceTime = duration / Mathf.Max(.1f, tuning.playbackSpeed);
    }

    void FixedUpdate()
    {
        if (!IsAttacking || !player.enabled || Time.timeScale <= 0f) return;
        if (advanceRemaining > 0f)
        {
            float step = advanceRemaining * Mathf.Min(1f, Time.fixedDeltaTime / Mathf.Max(.001f, advanceTime));
            var filter = ContactFilter2D.noFilter;
            filter.useTriggers = false;
            int count = body.Cast(Vector2.right * facing, filter, castHits, step + .02f);
            for (int i = 0; i < count; i++)
                step = Mathf.Min(step, Mathf.Max(0f, castHits[i].distance - .02f));
            body.position += Vector2.right * (step * facing);
            advanceRemaining -= step;
            advanceTime -= Time.fixedDeltaTime;
            if (step <= 0f || advanceTime <= 0f) advanceRemaining = 0f;
        }
        if (IsHitFrame) DealDamage();
    }

    void DealDamage()
    {
        Vector2 center = (Vector2)player.transform.position +
            new Vector2(tuning.hitboxOffset.x * facing, tuning.hitboxOffset.y);
        Vector2 size = new Vector2(Mathf.Max(.01f, tuning.hitboxSize.x),
            Mathf.Max(.01f, tuning.hitboxSize.y));
        if (IsUltimate) size *= Mathf.Max(1f, tuning.ultimateRangeScale);
        float multiplier = IsUltimate ? UltimateDamage[ultimateStrike] : ComboDamage[stage];
        float damage = Mathf.Max(0f, tuning.damage) * multiplier;
        foreach (var collider in Physics2D.OverlapBoxAll(center, size, 0f, tuning.targetLayers))
        {
            if (collider.transform.IsChildOf(player.transform)) continue;
            var target = collider.GetComponentInParent<IDamageable>();
            if (target == null || target is PlayerHealth || !hitTargets.Add(target)) continue;
            // 12-06 A 代改：打 Boss 或 Boss 身上的東西（例如 D 的月光波）時，大招條只算 Boss 真的少掉的血。
            // Boss 在二階段轉場（約 16 秒）和死亡時打不到，以前照樣累積，轉場中一直砍就能把大招條集滿。
            // 打不在 Boss 底下的東西（例如 UchigatanaComboValidation 的測試靶）照舊：傷害多少算多少。
            bool onBoss = collider.GetComponentInParent<BossController>() != null;
            float bossBefore = GameEvents.BossHealth.Current;
            target.TakeDamage(new DamageInfo(damage, player.gameObject));
            float dealt = onBoss ? bossBefore - GameEvents.BossHealth.Current : damage;
            if (!onBoss || dealt > 0f) GameEvents.RaisePlayerDamageDealt(dealt);   // 不在 Boss 底下：跟以前一樣照發
        }
    }

    void LateUpdate()
    {
        if (!IsAttacking || !player.enabled || Time.timeScale <= 0f) return;
        if (!IsUltimate)
        {
            // 普攻在 PlayerController 更新方向後換格，讓本幀刀光與判定使用同一個朝向。
            if (facing != player.FacingDirection)
            {
                facing = player.FacingDirection;
                // 根物件翻面會重建 2D 碰撞接觸，等到物理與玩家各更新一次再判斷。
                if (player.IsGrounded) groundContactGraceUntil = Time.time + 2f * Time.fixedDeltaTime;
            }
            AdvancePlayback(Time.deltaTime);
            if (!IsAttacking) return;
        }
        pose.color = original.color;
        var poseTransform = pose.transform;
        var effectTransform = effect.transform;
        poseTransform.localScale = new Vector3(tuning.visualScale.x, tuning.visualScale.y, 1f);
        Vector2 effectScale = IsUltimate ? tuning.ultimateEffectScale : tuning.effectScale;
        effectTransform.localScale = new Vector3(
            tuning.visualScale.x * effectScale.x, tuning.visualScale.y * effectScale.y, 1f);
        // 兩個圖層都掛在玩家根物件下，角色翻面時本地偏移也會翻面。
        effectTransform.localPosition = poseTransform.localPosition +
            Vector3.right * (IsUltimate ? tuning.ultimateEffectForwardOffset : 0f);
    }

    void StopAttack()
    {
        if (!IsAttacking) return;
        IsAttacking = false;
        advanceRemaining = 0f;
        if (pose != null) pose.enabled = false;
        if (effect != null) effect.enabled = false;
        if (original != null) original.forceRenderingOff = hiddenOriginal;
        if (ghost != null) ghost.forceRenderingOff = hiddenGhost;
        for (int i = 0; i < weaponRenderers.Length; i++)
            if (weaponRenderers[i] != null) weaponRenderers[i].forceRenderingOff = hiddenWeapon[i];
        if (!IsUltimate && player != null && player.SpeedMultiplier == 0f)
            player.SpeedMultiplier = previousSpeedMultiplier;
        ReleaseMovement();
    }

    void LockMovement()
    {
        if (!player.CanMove) return;
        player.CanMove = false;
        ownsMovement = true;
    }

    void ReleaseMovement()
    {
        if (ownsMovement && player != null && !(health != null && health.IsDead) &&
            !(dash != null && dash.IsDashing) && !(parry != null && parry.IsParrying))
            player.CanMove = true;
        ownsMovement = false;
    }

    float ChargeMaximum => Mathf.Max(1f, tuning.ultimateChargeRequired);

    void OnEnable()
    {
        GameEvents.PlayerDamageDealt += ChargeUltimate;
        if (initialized)
        {
            tuning.ultimateAction.Enable();
            PublishCharge();
        }
    }

    void ChargeUltimate(float damage)
    {
        if (!initialized || !isActiveAndEnabled || (health != null && health.IsDead) ||
            (IsAttacking && IsUltimate) || float.IsNaN(damage) || float.IsInfinity(damage)) return;
        ultimateCharge = Mathf.Clamp(ultimateCharge + Mathf.Max(0f, damage), 0f, ChargeMaximum);
        PublishCharge();
    }

    void PublishCharge() => GameEvents.RaiseUltimateChargeChanged(ultimateCharge, ChargeMaximum);

    void OnDisable()
    {
        GameEvents.PlayerDamageDealt -= ChargeUltimate;
        if (initialized) tuning.ultimateAction.Disable();
        StopAttack();
    }

    static void ReleaseOwned(Object value)
    {
        if (Application.isPlaying) Destroy(value);
        else DestroyImmediate(value);
    }

    void OnDestroy()
    {
        StopAttack();
        if (pose != null) ReleaseOwned(pose.gameObject);
        if (effect != null) ReleaseOwned(effect.gameObject);
        foreach (var sprite in ownedSprites) if (sprite != null) ReleaseOwned(sprite);
    }
}




