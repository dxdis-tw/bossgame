using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 衝刺兼閃避：往面向（或按住的方向）快速衝一段距離，衝刺中有無敵時間。
///
/// 按鍵：左 Shift（InputSystem_Actions 裡的 Sprint）
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerDash : MonoBehaviour
{
    [Tooltip("衝刺速度")]
    public float dashSpeed = 20f;
    [Tooltip("衝刺持續時間（秒）")]
    public float dashDuration = 0.15f;
    [Tooltip("無敵時間（秒），通常跟衝刺時間差不多或稍長")]
    public float invincibleDuration = 0.2f;
    [Tooltip("冷卻時間（秒）")]
    public float cooldown = 0.5f;
    [Tooltip("在空中最多能衝幾次（落地後重置）")]
    public int maxAirDashes = 1;

    /// <summary>是否正在衝刺</summary>
    public bool IsDashing { get; private set; }

    /// <summary>是否處於衝刺無敵（PlayerHealth 會檢查）</summary>
    public bool IsInvincible { get; private set; }

    PlayerController controller;
    Rigidbody2D rb;
    InputAction dashAction;

    float cooldownTimer;
    int airDashesLeft;

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        dashAction = InputSystem.actions.FindAction("Player/Sprint");
    }

    void Update()
    {
        cooldownTimer -= Time.deltaTime;
        if (controller.IsGrounded) airDashesLeft = maxAirDashes;

        if (!dashAction.WasPressedThisFrame()) return;
        if (IsDashing || cooldownTimer > 0f || !controller.CanMove) return;
        if (!controller.IsGrounded && airDashesLeft <= 0) return;

        StartCoroutine(DashRoutine());
    }

    IEnumerator DashRoutine()
    {
        if (!controller.IsGrounded) airDashesLeft--;

        // 有按方向就往按的方向衝，沒按就往面向衝
        float dir = Mathf.Abs(controller.MoveInput) > 0.01f
            ? Mathf.Sign(controller.MoveInput)
            : controller.FacingDirection;

        IsDashing = true;
        IsInvincible = true;
        controller.CanMove = false;

        float originalGravity = rb.gravityScale;
        rb.gravityScale = 0f; // 衝刺時不受重力，水平直線衝
        rb.linearVelocity = new Vector2(dir * dashSpeed, 0f);

        yield return new WaitForSeconds(dashDuration);

        rb.gravityScale = originalGravity;
        rb.linearVelocity = new Vector2(0f, 0f);
        controller.CanMove = true;
        IsDashing = false;
        cooldownTimer = cooldown;

        // 無敵時間比衝刺長的話，多等一下再關掉
        float extra = invincibleDuration - dashDuration;
        if (extra > 0f) yield return new WaitForSeconds(extra);
        IsInvincible = false;
    }
}
