using UnityEngine;

/// <summary>
/// 依玩家目前的狀態換圖，並用程式做出動作感。掛在 Player 根物件上。
///
/// 每個動作只要一張圖（例如站立、跑步、跳躍各一張），
/// 呼吸、跑步晃動、跳躍拉長、落地壓扁、衝刺前傾都由這支程式做。
///
/// 只會動子物件 Visual（放圖片的那個），不會影響碰撞框和 WeaponMount。
/// 圖沒放的動作會自動借用別張：Fall 借 Jump，其他借 Idle；Idle 也沒放就維持原本的圖（方塊）。
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerAnimator : MonoBehaviour
{
    enum State { Idle, Run, Jump, Fall, Dash, Parry, Death }

    [Tooltip("顯示角色圖的 SpriteRenderer（子物件 Visual 上）。留空會自動在子物件裡找")]
    public SpriteRenderer visual;

    [Header("各動作的圖（拖 Wanderer_xxx 進來）")]
    [Tooltip("站立")] public Sprite idleSprite;
    [Tooltip("跑步")] public Sprite runSprite;
    [Tooltip("跑步第 2 張（換另一隻腳）。有放的話跑步時兩張輪流切換，沒放就只用第 1 張")]
    public Sprite runSprite2;
    [Tooltip("往上跳")] public Sprite jumpSprite;
    [Tooltip("往下掉（沒放會借用跳躍的圖）")] public Sprite fallSprite;
    [Tooltip("衝刺")] public Sprite dashSprite;
    [Tooltip("彈刀（包含揮空硬直）")] public Sprite parrySprite;
    [Tooltip("死亡（沒放會用站立的圖）")] public Sprite deathSprite;

    [Header("站立：呼吸")]
    [Tooltip("呼吸時身體伸縮的比例（0.02 = 2%）")]
    public float breathAmount = 0.02f;
    [Tooltip("每秒呼吸幾次")]
    public float breathRate = 0.8f;

    [Header("跑步：晃動")]
    [Tooltip("跑步時上下彈跳的高度（單位）")]
    public float runBobHeight = 0.05f;
    [Tooltip("每秒踏幾步")]
    public float runStepRate = 8f;
    [Tooltip("跑步時往前傾的角度")]
    public float runLeanAngle = 5f;

    [Header("空中")]
    [Tooltip("往上跳時縱向拉長的比例")]
    public float jumpStretch = 0.08f;
    [Tooltip("往下掉時縱向壓扁的比例")]
    public float fallSquash = 0.04f;

    [Header("落地")]
    [Tooltip("落地瞬間壓扁的比例")]
    public float landSquash = 0.15f;
    [Tooltip("落地壓扁恢復需要的時間（秒）")]
    public float landDuration = 0.12f;

    [Header("衝刺")]
    [Tooltip("衝刺時橫向拉長的比例")]
    public float dashStretch = 0.15f;
    [Tooltip("衝刺時往前傾的角度")]
    public float dashLeanAngle = 10f;

    [Header("彈刀")]
    [Tooltip("按下彈刀瞬間放大的比例")]
    public float parryPunch = 0.1f;
    [Tooltip("彈刀放大恢復需要的時間（秒）")]
    public float parryPunchDuration = 0.1f;

    [Header("死亡")]
    [Tooltip("死掉時往前倒下的角度（90 = 完全躺平）")]
    public float deathFallAngle = 85f;

    [Header("其他")]
    [Tooltip("姿勢切換的平滑速度，越大越快、越小越軟")]
    public float smoothing = 20f;
    [Tooltip("在空中時，往上的速度大於這個值算「跳」，否則算「掉」")]
    public float jumpFallThreshold = 0.1f;
    [Tooltip("左右輸入大於這個值才算在跑")]
    public float runThreshold = 0.01f;

    PlayerController controller;
    PlayerDash dash;
    PlayerParry parry;
    PlayerHealth health;
    Rigidbody2D body;

    Transform visualTransform;
    Vector3 baseLocalPosition;
    Vector3 baseLocalScale;
    float baseAngle;

    State current;
    float stateTime;
    bool wasGrounded = true;
    float landTimer;
    Vector2 poseScale = Vector2.one;  // 平滑過的拉伸／壓扁
    float poseLean;                   // 平滑過的傾斜角度

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        dash = GetComponent<PlayerDash>();
        parry = GetComponent<PlayerParry>();
        health = GetComponent<PlayerHealth>();
        body = GetComponent<Rigidbody2D>();
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();

        if (visual != null)
        {
            visualTransform = visual.transform;
            baseLocalPosition = visualTransform.localPosition;
            baseLocalScale = visualTransform.localScale;
            baseAngle = visualTransform.localEulerAngles.z;
        }
    }

    void OnDisable()
    {
        // 停用時（例如暫停）把 Visual 恢復原狀
        if (visualTransform == null) return;
        visualTransform.localPosition = baseLocalPosition;
        visualTransform.localScale = baseLocalScale;
        visualTransform.localRotation = Quaternion.Euler(0f, 0f, baseAngle);
    }

    void Update()
    {
        if (visualTransform == null) return;
        float dt = Time.deltaTime;

        State next = ChooseState();
        if (next != current) { current = next; stateTime = 0f; }
        stateTime += dt;

        // 剛落地 → 開始壓扁計時
        bool grounded = controller.IsGrounded;
        if (grounded && !wasGrounded) landTimer = landDuration;
        wasGrounded = grounded;
        if (landTimer > 0f) landTimer -= dt;

        UpdateSprite();
        UpdateMotion(dt);
    }

    /// <summary>依優先順序決定現在是什麼動作</summary>
    State ChooseState()
    {
        if (health != null && health.IsDead) return State.Death;
        if (dash != null && dash.IsDashing) return State.Dash;
        if (parry != null && parry.IsParrying) return State.Parry;

        if (!controller.IsGrounded)
        {
            float vy = body != null ? body.linearVelocity.y : 0f;
            return vy > jumpFallThreshold ? State.Jump : State.Fall;
        }

        if (Mathf.Abs(controller.MoveInput) > runThreshold) return State.Run;
        return State.Idle;
    }

    void UpdateSprite()
    {
        Sprite sprite = current switch
        {
            State.Run => RunFrame(),
            State.Jump => jumpSprite,
            State.Fall => fallSprite != null ? fallSprite : jumpSprite,
            State.Dash => dashSprite,
            State.Parry => parrySprite,
            State.Death => deathSprite,
            _ => idleSprite,
        };
        if (sprite == null) sprite = idleSprite;
        if (sprite != null && visual.sprite != sprite) visual.sprite = sprite;
    }

    /// <summary>跑步時每踏一步換一張圖（跟上下彈跳同步）</summary>
    Sprite RunFrame()
    {
        if (runSprite2 == null) return runSprite;
        int step = Mathf.FloorToInt(stateTime * runStepRate);
        return step % 2 == 0 ? runSprite : runSprite2;
    }

    void UpdateMotion(float dt)
    {
        // 1. 每個動作的基本姿勢（會平滑過渡）
        Vector2 targetScale = Vector2.one;
        float targetLean = 0f;
        switch (current)
        {
            case State.Run:
                targetLean = runLeanAngle;
                break;
            case State.Jump:
                targetScale = new Vector2(1f - jumpStretch * 0.5f, 1f + jumpStretch);
                break;
            case State.Fall:
                targetScale = new Vector2(1f + fallSquash * 0.5f, 1f - fallSquash);
                break;
            case State.Dash:
                targetScale = new Vector2(1f + dashStretch, 1f - dashStretch * 0.5f);
                targetLean = dashLeanAngle;
                break;
            case State.Death:
                targetLean = deathFallAngle;  // 以腳底為中心往前倒
                break;
        }
        float t = 1f - Mathf.Exp(-smoothing * dt);
        poseScale = Vector2.Lerp(poseScale, targetScale, t);
        poseLean = Mathf.Lerp(poseLean, targetLean, t);

        // 2. 疊上即時的晃動（不平滑，才會有彈性）
        float sx = poseScale.x, sy = poseScale.y, offsetY = 0f;

        if (current == State.Idle)
        {
            float breath = Mathf.Sin(stateTime * breathRate * Mathf.PI * 2f) * breathAmount;
            sy *= 1f + breath;
            sx *= 1f - breath * 0.5f;
        }
        else if (current == State.Run)
        {
            offsetY = Mathf.Abs(Mathf.Sin(stateTime * runStepRate * Mathf.PI)) * runBobHeight;
        }
        else if (current == State.Parry && parryPunchDuration > 0f)
        {
            float k = 1f - Mathf.Clamp01(stateTime / parryPunchDuration);
            sx *= 1f + parryPunch * k;
            sy *= 1f + parryPunch * k;
        }

        if (landTimer > 0f && landDuration > 0f && controller.IsGrounded)
        {
            float k = landTimer / landDuration;
            sy *= 1f - landSquash * k;
            sx *= 1f + landSquash * k * 0.5f;
        }

        // 3. 套用到 Visual。往前傾 = 角度取負（面向左時父物件翻面，會自動鏡像）
        visualTransform.localScale = new Vector3(baseLocalScale.x * sx, baseLocalScale.y * sy, baseLocalScale.z);
        visualTransform.localPosition = baseLocalPosition + Vector3.up * offsetY;
        visualTransform.localRotation = Quaternion.Euler(0f, 0f, baseAngle - poseLean);
    }
}
