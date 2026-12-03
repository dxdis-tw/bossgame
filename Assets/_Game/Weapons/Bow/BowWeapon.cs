using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// 弓（A 負責，2026-11-11 起）。掛在 Bow.prefab 根物件上；在走廊選了弓之後，
/// 會被生到玩家的 WeaponMount 底下（GameFlowController / CorridorWeaponSelection 負責生）。
///
/// 操作：按住攻擊鍵拉弓蓄力，放開射箭，往角色面向的方向水平射。
///   攻擊鍵：滑鼠左鍵、搖桿 R1（全隊共用的 Player/Attack；11-20 手把從 □ 改成 R1）
///   - 點一下馬上放 = 弱箭；拉滿（fullChargeTime 秒）= 強箭，更痛、更快
///   - 拉弓時移動變慢；拉弓中衝刺會取消拉弓
///   - 拿弓時不能彈刀（2026-11-11 使用者決定：弓不合理彈刀），右鍵沒反應；換回刀、大劍就恢復
///   - 弓不漂浮，只在拉弓時出現：角色換成拉弓圖（弓畫在圖裡），搭在弦上的箭由這支程式畫
///
/// 箭飛出去之後的事（扣血、插在地上）在 Arrow.cs。
/// 角色的拉弓圖、後仰、後座力在 Player/PlayerAnimator.cs（IsAiming、AimCharge、PlayShotRecoil）。
/// 大招「幻想崩壞箭」（12-03 加：鍵盤 R、手把 R2；射中累積大招條）在 BowUltimate.cs，
/// Awake 時自動加上；數值在下面的「大招」欄位。
/// </summary>
public class BowWeapon : MonoBehaviour
{
    [Header("箭的圖")]
    [Tooltip("箭的圖（Arrow.png，箭頭朝上）")]
    public Sprite arrowSprite;
    [Tooltip("箭在遊戲裡的長度（單位）。角色身高約 1.5")]
    public float arrowLength = 0.8f;

    [Header("蓄力")]
    [Tooltip("拉滿弓要幾秒")]
    [Min(0.01f)] public float fullChargeTime = 0.8f;
    [Tooltip("拉弓時移動速度變成幾倍（0.4 = 原本的 40%）")]
    [Range(0f, 1f)] public float aimMoveSpeedMultiplier = 0.4f;
    [Tooltip("剛開始拉弓時，搭在弦上的箭比拉滿時前面多少（單位）。越拉越往後，拉滿時箭尾剛好在拉弦的手上")]
    public float nockPullDistance = 0.12f;
    [Tooltip("拉滿的那一下，搭在弦上的箭放大多少（提示「可以放了」）")]
    public float fullChargePop = 0.3f;

    [Header("傷害與箭速")]
    [Tooltip("點一下馬上放（沒蓄力）的傷害")]
    public float minDamage = 5f;
    [Tooltip("拉滿弓的傷害（參考：Boss 血量 300，Boss 子彈打玩家一發 15）")]
    public float maxDamage = 20f;
    [Tooltip("沒蓄力的箭速（單位／秒）")]
    public float minArrowSpeed = 16f;
    [Tooltip("拉滿弓的箭速（單位／秒）")]
    public float maxArrowSpeed = 30f;
    [Tooltip("箭的重力（單位／秒²）。0 = 完全直線飛；越大越往下掉。箭越慢掉得越明顯：" +
             "5 的時候，沒蓄力的箭大約飛 11 單位會掉到地上，拉滿的大約 20 單位，所以拉滿也代表射得比較遠。" +
             "（11-17 使用者決定先用 0）")]
    [Min(0f)] public float arrowGravity = 0f;

    [Header("箭的拖尾（12-01 加）")]
    [Tooltip("箭後面拖一條會淡掉的光，比較看得清楚箭飛去哪")]
    public bool arrowTrail = true;
    [Tooltip("拖尾的顏色。刻意避開 Boss 子彈的紅色和黃色（黃色代表可以彈），免得玩家搞混。" +
             "alpha = 拉滿弓時最亮的地方有多不透明")]
    public Color trailColor = new Color(0.8f, 0.92f, 1f, 0.9f);
    [Tooltip("沒蓄力的拖尾留幾秒。實際長度 = 箭速 × 秒數（16 × 0.08 ≈ 1.3 單位）")]
    [Min(0f)] public float minTrailTime = 0.08f;
    [Tooltip("拉滿弓的拖尾留幾秒（30 × 0.12 ≈ 3.6 單位）")]
    [Min(0f)] public float maxTrailTime = 0.12f;
    [Tooltip("沒蓄力的拖尾寬度（單位）")]
    [Min(0f)] public float minTrailWidth = 0.05f;
    [Tooltip("拉滿弓的拖尾寬度（單位）")]
    [Min(0f)] public float maxTrailWidth = 0.12f;
    [Tooltip("沒蓄力時拖尾的亮度是拉滿的幾倍（0.6 = 比較淡），讓人一眼看出有沒有拉滿")]
    [Range(0f, 1f)] public float minTrailAlpha = 0.6f;

    [Header("節奏")]
    [Tooltip("射完後要等幾秒才能再拉弓。按住攻擊鍵的話，冷卻一結束就會自動開始拉")]
    public float cooldown = 0.25f;
    [Tooltip("放箭後拉弓姿勢再維持幾秒，讓放箭的動作看得出來")]
    public float followThroughTime = 0.12f;

    [Header("大招（12-03 加）")]
    [Tooltip("弓的大招「幻想崩壞箭」（鍵盤 R、手把 R2）的數值，點左邊的小三角形展開。程式在 BowUltimate.cs")]
    public BowUltimateSettings ultimate = new BowUltimateSettings();

    /// <summary>是否正在拉弓蓄力</summary>
    public bool IsCharging => charging;

    /// <summary>
    /// 弓的大招施放中（BowUltimate 設定）。這段時間不拉一般的弓，也不會把拉弓姿勢收掉（姿勢由大招控制）
    /// </summary>
    public bool UltimateCasting { get; set; }

    /// <summary>蓄力程度 0～1</summary>
    public float Charge01 => Mathf.Clamp01(chargeTime / fullChargeTime);

    const float PopDuration = 0.15f;
    const float UnchargedArrowBrightness = 0.75f;  // 還沒拉滿時，搭在弦上的箭稍微暗一點，拉滿才變亮

    PlayerController controller;
    PlayerAnimator animator;
    PlayerDash dash;
    PlayerParry parry;
    PlayerHealth health;
    InputAction attackAction;

    bool charging;
    float chargeTime;
    float cooldownTimer;
    float followThroughTimer;
    bool reachedFullCharge;
    float popTimer;
    SpriteRenderer nockedArrow;  // 搭在弦上的箭（放在角色的 Visual 底下，才會跟著翻面、傾斜、後座）

    void Awake()
    {
        controller = GetComponentInParent<PlayerController>();
        if (controller != null)
        {
            animator = controller.GetComponent<PlayerAnimator>();
            dash = controller.GetComponent<PlayerDash>();
            parry = controller.GetComponent<PlayerParry>();
            health = controller.GetComponent<PlayerHealth>();
        }
        attackAction = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Attack") : null;

        // 弓只畫在角色的拉弓圖裡：Prefab 原本放弓圖的子物件（Visual）不顯示
        foreach (var r in GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = false;

        // 大招（12-03）：在這裡加上去，就不用改 Bow.prefab（做法跟 B 的 EquippedWeapon 加打刀連擊一樣）
        if (GetComponent<BowUltimate>() == null) gameObject.AddComponent<BowUltimate>();
    }

    void OnEnable()
    {
        // 拿弓時不能彈刀（右鍵沒反應）。換掉弓時在 OnDisable 恢復
        if (parry != null) parry.AllowParry = false;
    }

    void OnDisable()
    {
        // 武器被換掉、玩家被刪掉時：把借來的狀態還回去
        if (parry != null) parry.AllowParry = true;
        StopCharging();
        EndAim();
        if (nockedArrow != null) nockedArrow.enabled = false;
    }

    void OnDestroy()
    {
        if (nockedArrow != null) Destroy(nockedArrow.gameObject);
    }

    void Update()
    {
        if (controller == null || attackAction == null) return;
        if (UltimateCasting) return;   // 大招施放中：不拉一般的弓，拉弓姿勢由 BowUltimate 控制
        float dt = Time.deltaTime;
        if (cooldownTimer > 0f) cooldownTimer -= dt;
        if (popTimer > 0f) popTimer -= dt;

        // 放箭後的收尾姿勢
        if (followThroughTimer > 0f)
        {
            followThroughTimer -= dt;
            if (followThroughTimer <= 0f && !charging) EndAim();
        }

        // 被衝刺、彈刀、硬直、死亡打斷 → 取消拉弓（不射）
        if (charging && !CanShoot())
        {
            StopCharging();
            EndAim();
        }

        // 開始拉弓：按住攻擊鍵、而且現在可以射。冷卻中一直按著的話，冷卻一結束就開始拉
        if (!charging && cooldownTimer <= 0f && AttackHeld() && CanShoot())
        {
            // 剛按下時滑鼠在 UI 按鈕上（例如 D 的測試按鈕）→ 是在點按鈕，不是要射箭
            if (!(attackAction.WasPressedThisFrame() && PointerOverUI())) StartCharging();
        }

        if (charging)
        {
            chargeTime += dt;
            if (animator != null) animator.AimCharge = Charge01;
            if (!reachedFullCharge && Charge01 >= 1f)
            {
                reachedFullCharge = true;
                popTimer = PopDuration;
            }
            if (!AttackHeld()) Release();  // 放開就射（很快點一下也算，射出弱箭）
        }

        UpdateNockedArrow();
    }

    /// <summary>攻擊鍵有沒有按著（全隊共用的 Player/Attack：滑鼠左鍵、搖桿 R1）</summary>
    bool AttackHeld() => attackAction.IsPressed();

    bool CanShoot()
    {
        return controller.enabled && controller.CanMove && Time.timeScale > 0f
               && (dash == null || !dash.IsDashing)
               && (parry == null || !parry.IsParrying)
               && (health == null || !health.IsDead);
    }

    static bool PointerOverUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    void StartCharging()
    {
        charging = true;
        chargeTime = 0f;
        reachedFullCharge = false;
        followThroughTimer = 0f;
        controller.SpeedMultiplier = aimMoveSpeedMultiplier;
        if (animator != null)
        {
            animator.IsAiming = true;
            animator.AimCharge = 0f;
        }
        EnsureNockedArrow();
        UpdateNockedArrow();  // 先放到位置再顯示，避免第一格出現在奇怪的地方
        if (nockedArrow != null) nockedArrow.enabled = true;
        SoundManager.PlayEffect(SoundManager.BowDraw);   // 拉弓聲（D 的 SoundManager，12-01 D 代加）
    }

    void Release()
    {
        float charge = Charge01;
        int direction = controller.FacingDirection >= 0 ? 1 : -1;

        // 箭從「搭在弦上的箭」現在的位置飛出去，看起來才連得起來
        Vector3 center = nockedArrow != null ? nockedArrow.transform.position : NockWorldPosition() + Vector3.right * (direction * arrowLength * 0.5f);
        int order = nockedArrow != null ? nockedArrow.sortingOrder : 11;
        Arrow arrow = Arrow.Spawn(arrowSprite, center, direction,
            Mathf.Lerp(minArrowSpeed, maxArrowSpeed, charge),
            Mathf.Lerp(minDamage, maxDamage, charge),
            arrowLength, controller.gameObject, order, arrowGravity);

        // 拖尾：拉得越滿越長、越粗、越亮
        if (arrowTrail && arrow != null)
        {
            Color c = trailColor;
            c.a *= Mathf.Lerp(minTrailAlpha, 1f, charge);
            arrow.AddTrail(c, Mathf.Lerp(minTrailTime, maxTrailTime, charge), Mathf.Lerp(minTrailWidth, maxTrailWidth, charge));
        }

        StopCharging();
        cooldownTimer = cooldown;
        if (animator != null) animator.PlayShotRecoil();
        SoundManager.PlayEffect(SoundManager.BowShoot, Mathf.Lerp(.7f, 1f, charge));   // 放箭聲：拉越滿越大聲（12-01 D 代加）

        // 拉弓姿勢再留一下下（放箭的動作），時間到再換回一般姿勢
        followThroughTimer = followThroughTime;
        if (followThroughTime <= 0f) EndAim();
    }

    /// <summary>結束蓄力：還原移動速度、收起搭在弦上的箭（拉弓姿勢由 EndAim 收）</summary>
    void StopCharging()
    {
        charging = false;
        chargeTime = 0f;
        popTimer = 0f;
        if (controller != null) controller.SpeedMultiplier = 1f;
        if (animator != null) animator.AimCharge = 0f;
        if (nockedArrow != null) nockedArrow.enabled = false;
    }

    /// <summary>大招開始時呼叫：取消拉到一半的箭（不射）、收起搭在弦上的箭、收掉一般的拉弓姿勢</summary>
    public void CancelDrawForUltimate()
    {
        StopCharging();
        EndAim();
    }

    /// <summary>角色換回一般姿勢</summary>
    void EndAim()
    {
        followThroughTimer = 0f;
        if (animator != null) animator.IsAiming = false;
    }

    /// <summary>箭搭在弦上的位置（世界座標）。有拉弓圖、量過位置就用圖上的；不然用武器掛點（弓的根物件）</summary>
    Vector3 NockWorldPosition()
    {
        if (animator != null && animator.VisualTransform != null && animator.TryGetShootNockLocal(out Vector2 local))
            return animator.VisualTransform.TransformPoint(local);
        return transform.position;
    }

    void EnsureNockedArrow()
    {
        if (nockedArrow != null || animator == null || animator.VisualTransform == null) return;
        var go = new GameObject("Nocked Arrow（搭在弦上的箭）");
        go.transform.SetParent(animator.VisualTransform, false);
        nockedArrow = go.AddComponent<SpriteRenderer>();
        nockedArrow.sprite = arrowSprite;
        if (animator.visual != null)
        {
            nockedArrow.sharedMaterial = animator.visual.sharedMaterial;
            nockedArrow.sortingLayerID = animator.visual.sortingLayerID;
            nockedArrow.sortingOrder = animator.visual.sortingOrder + 1;  // 畫在角色前面
        }
        nockedArrow.enabled = false;
    }

    /// <summary>每格把搭在弦上的箭放到弦的位置，越拉越往後；拉滿時放大一下、變亮</summary>
    void UpdateNockedArrow()
    {
        if (nockedArrow == null || !charging || animator == null || animator.VisualTransform == null) return;
        Transform visual = animator.VisualTransform;

        // 弦的位置（Visual 裡的座標）。Visual 的 +x 就是角色面向的方向（面向左時父物件翻面）
        Vector2 nock = animator.TryGetShootNockLocal(out Vector2 local)
            ? local
            : (Vector2)visual.InverseTransformPoint(transform.position);
        float charge = Charge01;
        float pop = popTimer > 0f ? 1f + fullChargePop * (popTimer / PopDuration) : 1f;

        float spriteLength = arrowSprite != null ? arrowSprite.bounds.size.y : 1f;
        // 拉弓圖畫的是拉滿的姿勢（手在臉頰旁）：剛開始拉時箭比較前面，越拉越往後，拉滿時箭尾剛好在手上
        nockedArrow.transform.localPosition = new Vector3(nock.x + arrowLength * 0.5f + nockPullDistance * (1f - charge), nock.y, 0f);
        nockedArrow.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);  // 圖的箭頭朝上 → 轉成朝前
        nockedArrow.transform.localScale = Vector3.one * (arrowLength / spriteLength * pop);

        float brightness = reachedFullCharge ? 1f : UnchargedArrowBrightness;
        nockedArrow.color = new Color(brightness, brightness, brightness, 1f);
    }
}
