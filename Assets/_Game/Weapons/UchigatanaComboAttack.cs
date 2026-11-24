using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>打刀五段連擊與二連大斬擊，沿用受傷介面及大招條事件。</summary>
[DefaultExecutionOrder(-50)]
public sealed class UchigatanaComboAttack : MonoBehaviour
{
    static readonly float[][] Durations =
    {
        new[] { .045f, .035f, .035f, .045f, .040f, .040f, .045f, .040f },
        new[] { .040f, .035f, .035f, .045f, .040f, .040f, .045f, .040f },
        new[] { .050f, .045f, .040f, .050f, .050f, .055f, .055f, .050f },
        new[] { .065f, .075f, .045f, .060f, .065f, .070f, .075f, .070f },
        new[] { .090f, .160f, .050f, .070f, .100f, .140f, .160f, .180f },
        new[] { .100f, .180f, .100f, .070f, .100f, .080f, .080f, .080f },
        new[] { .080f, .100f, .060f, .080f, .120f, .180f, .180f, .200f }
    };
    static readonly float[] DamageMultipliers = { 1f, 1f, 1.2f, 1.5f, 2f, 3f, 4.5f };
    static readonly float[] Advance = { .15f, .15f, .10f, .05f, .65f, .6f, .85f };

    [System.Serializable]
    public sealed class Settings
    {
        [Tooltip("第一段的傷害，其他段依序乘 1、1、1.2、1.5、2")]
        [Min(0)] public float damage = 12f;
        [Tooltip("播放倍率，大於 1 播得更快")]
        [Min(.1f)] public float playbackSpeed = 1f;
        [Tooltip("每格寬高倍率，1 為原始大小")]
        public Vector2 visualScale = Vector2.one;
        [Tooltip("刀光的獨立寬高倍率，X 越大向前延伸越遠")]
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
    Sprite[][] frames = new Sprite[7][];
    Sprite[][] effects = new Sprite[7][];
    readonly List<Sprite> ownedSprites = new List<Sprite>();
    readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
    readonly RaycastHit2D[] castHits = new RaycastHit2D[16];
    int stage, frame, facing;
    float elapsed;
    bool queued, ownsMovement;
    float advanceRemaining, advanceTime;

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
        for (int i = 0; i < 7; i++)
        {
            string path = "UchigatanaCombo/attack_" + (i + 1).ToString("00");
            var texture = Resources.Load<Texture2D>(path);
            var effectTexture = Resources.Load<Texture2D>(path + "_fx");
            if (texture == null || effectTexture == null ||
                texture.width != 4096 || texture.height != 512 ||
                effectTexture.width != 4096 || effectTexture.height != 512) return false;
            frames[i] = Slice(texture);
            effects[i] = Slice(effectTexture);
        }
        return true;
    }

    Sprite[] Slice(Texture2D texture)
    {
        var sprites = new Sprite[8];
        for (int i = 0; i < sprites.Length; i++)
        {
            sprites[i] = Sprite.Create(texture, new Rect(i * 512, 0, 512, 512),
                new Vector2(.5f, 42f / 512f), 280f, 0, SpriteMeshType.FullRect);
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
        bool interrupt = (parry != null && parry.enabled && parry.parryAction.WasPressedThisFrame()) ||
            (dashAction?.WasPressedThisFrame() ?? false) ||
            (dash != null && dash.gamepadDashAction.WasPressedThisFrame()) ||
            (jumpAction?.WasPressedThisFrame() ?? false);
        bool finalRecovery = (stage == 4 || stage == 6) && frame >= 5;
        if (IsAttacking && ((!finalRecovery && interrupt) || !player.IsGrounded ||
            (parry != null && parry.IsParrying) || (dash != null && dash.IsDashing)))
        {
            StopAttack();
            return;
        }

        bool canStart = !IsAttacking && player.CanMove && player.IsGrounded &&
            !(parry != null && parry.IsParrying) && !(dash != null && dash.IsDashing);
        if (canStart && tuning.ultimateAction.WasPressedThisFrame() && ultimateCharge >= ChargeMaximum)
        {
            BeginSequence(5);
            ultimateCharge = 0f;
            PublishCharge();
        }
        else if (attackAction.WasPressedThisFrame())
        {
            if (IsAttacking) queued = stage < 4;
            else if (player.CanMove && player.IsGrounded &&
                !(parry != null && parry.IsParrying) && !(dash != null && dash.IsDashing))
                BeginAttack();
        }

        if (!IsAttacking) return;
        elapsed += Time.deltaTime * Mathf.Max(.1f, tuning.playbackSpeed);
        while (IsAttacking && elapsed >= Durations[stage][frame])
        {
            elapsed -= Durations[stage][frame];
            frame++;
            if (frame == 8)
            {
                if (stage != 5 && (!queued || stage >= 4))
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
        player.CanMove = false;
        ownsMovement = true;
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        facing = player.FacingDirection;
        stage = firstStage;
        frame = 0;
        elapsed = 0f;
        queued = false;
        hitTargets.Clear();
        IsAttacking = true;
        EnterFrame();
    }

    void EnterFrame()
    {
        pose.sprite = frames[stage][frame];
        effect.sprite = effects[stage][frame];
        pose.enabled = effect.enabled = true;
        if (frame == 3)
        {
            advanceRemaining = Advance[stage] * Mathf.Max(0f, tuning.advanceScale);
            advanceTime = Durations[stage][frame] / Mathf.Max(.1f, tuning.playbackSpeed);
        }
        if (frame == 3 || frame == 4) DealDamage();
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
        if (frame == 3 || frame == 4) DealDamage();
    }

    void DealDamage()
    {
        Vector2 center = (Vector2)player.transform.position +
            new Vector2(tuning.hitboxOffset.x * facing, tuning.hitboxOffset.y);
        Vector2 size = new Vector2(Mathf.Max(.01f, tuning.hitboxSize.x),
            Mathf.Max(.01f, tuning.hitboxSize.y));
        if (stage >= 5) size *= Mathf.Max(1f, tuning.ultimateRangeScale);
        foreach (var collider in Physics2D.OverlapBoxAll(center, size, 0f, tuning.targetLayers))
        {
            if (collider.transform.IsChildOf(player.transform)) continue;
            var target = collider.GetComponentInParent<IDamageable>();
            if (target == null || target is PlayerHealth || !hitTargets.Add(target)) continue;
            float damage = Mathf.Max(0f, tuning.damage) * DamageMultipliers[stage];
            target.TakeDamage(new DamageInfo(damage, player.gameObject));
            GameEvents.RaisePlayerDamageDealt(damage);
        }
    }

    void LateUpdate()
    {
        if (!IsAttacking) return;
        pose.color = original.color;
        pose.transform.localScale = new Vector3(tuning.visualScale.x, tuning.visualScale.y, 1f);
        float ultimateEffectScale = stage >= 5 ? 1.35f : 1f;
        effect.transform.localScale = new Vector3(
            tuning.visualScale.x * tuning.effectScale.x * ultimateEffectScale,
            tuning.visualScale.y * tuning.effectScale.y * ultimateEffectScale, 1f);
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
            (IsAttacking && stage >= 5) || float.IsNaN(damage) || float.IsInfinity(damage)) return;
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




