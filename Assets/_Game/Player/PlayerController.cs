using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 玩家的左右移動與跳躍（橫向卷軸）。
/// 衝刺、彈刀、硬直時會由其他腳本把 CanMove 設成 false 來鎖住移動。
///
/// 按鍵（來自 Assets/Settings/InputSystem_Actions）：
///   A / D 或 ←/→ ：移動
///   空白鍵        ：跳躍
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("移動")]
    [Tooltip("左右移動速度")]
    public float moveSpeed = 7f;

    [Header("跳躍")]
    [Tooltip("跳躍的初速度，越大跳越高")]
    public float jumpForce = 14f;
    [Tooltip("離開地面後還能跳的寬限時間（秒），讓跳躍手感比較好")]
    public float coyoteTime = 0.1f;
    [Tooltip("提早按跳躍的緩衝時間（秒），落地瞬間會自動跳")]
    public float jumpBufferTime = 0.1f;
    [Tooltip("放開空白鍵時，上升速度乘上這個值（做出短按小跳、長按大跳）")]
    [Range(0f, 1f)] public float jumpCutMultiplier = 0.5f;

    /// <summary>面向：1 = 右，-1 = 左。武器和衝刺會用到。</summary>
    public int FacingDirection { get; private set; } = 1;

    /// <summary>是否站在地上</summary>
    public bool IsGrounded { get; private set; }

    /// <summary>目前是否能移動（衝刺、硬直時會被關掉）</summary>
    public bool CanMove { get; set; } = true;

    /// <summary>目前左右輸入（-1 ~ 1）</summary>
    public float MoveInput { get; private set; }

    Rigidbody2D rb;
    InputAction moveAction;
    InputAction jumpAction;
    ContactFilter2D groundFilter;

    float coyoteTimer;
    float jumpBufferTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true; // 角色不要被撞到翻倒
        rb.interpolation = RigidbodyInterpolation2D.Interpolate; // 畫面比較順

        moveAction = InputSystem.actions.FindAction("Player/Move");
        jumpAction = InputSystem.actions.FindAction("Player/Jump");

        // 判斷「腳下有沒有東西」：只算法線朝上的接觸面（地板），牆壁和天花板不算
        groundFilter = new ContactFilter2D();
        groundFilter.SetNormalAngle(45f, 135f);
    }

    void Update()
    {
        MoveInput = moveAction.ReadValue<Vector2>().x;

        IsGrounded = rb.IsTouching(groundFilter);
        coyoteTimer = IsGrounded ? coyoteTime : coyoteTimer - Time.deltaTime;

        if (jumpAction.WasPressedThisFrame())
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer -= Time.deltaTime;

        if (!CanMove) return;

        // 轉向
        if (MoveInput > 0.01f) FacingDirection = 1;
        else if (MoveInput < -0.01f) FacingDirection = -1;

        // 跳躍
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
        }

        // 放開跳躍鍵時減速 → 短按小跳
        if (jumpAction.WasReleasedThisFrame() && rb.linearVelocity.y > 0f)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);

        // 用縮放翻轉角色圖片（換成真的圖之後就會看出面向）
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * FacingDirection;
        transform.localScale = scale;
    }

    void FixedUpdate()
    {
        if (!CanMove) return;
        rb.linearVelocity = new Vector2(MoveInput * moveSpeed, rb.linearVelocity.y);
    }
}
