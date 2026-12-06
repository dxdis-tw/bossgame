using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 衝刺兼閃避：往面向（或按住的方向）快速衝一段距離，衝刺中有無敵時間。
///
/// 按鍵：
/// - 左 Shift、按下左搖桿：全隊共用的 InputSystem_Actions 裡的 Sprint
/// - 搖桿 B（PS 手把的 ○）：這裡另外加的 gamepadDashAction，不用改共用檔
///
/// 連續衝刺（12-03 使用者：「dash 之後會有短暫的僵直，要能連續衝刺」）：
/// - 冷卻預設 0：衝完馬上可以再衝
/// - 衝刺中按的衝刺鍵會記住，這一下衝完直接接下一下（中間不會停、不會先變回跑步）
/// - 每一下都有無敵（使用者決定的：一直連衝就一直無敵）
/// - 空中次數預設 -1 ＝無限（使用者決定的：空中一直連衝可以一直橫著飛）
/// - 衝完不再把速度歸零：直接換成跑步速度（有按方向就繼續跑，沒按就停）
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerDash : MonoBehaviour
{
    [Tooltip("衝刺速度")]
    public float dashSpeed = 20f;
    [Tooltip("衝刺持續時間（秒）")]
    public float dashDuration = 0.15f;
    [Tooltip("無敵時間（秒），每一下衝刺都從頭算。通常跟衝刺時間差不多或稍長")]
    public float invincibleDuration = 0.2f;
    [Tooltip("衝完要等幾秒才能再衝。0 = 可以一直連續衝刺")]
    public float cooldown = 0f;
    [Tooltip("在空中最多能衝幾次（落地後重置）。-1 = 無限、0 = 空中不能衝")]
    public int maxAirDashes = -1;
    [Tooltip("還不能衝的時候（例如彈刀硬直快結束時）先按的衝刺鍵保留幾秒，能衝的那一刻自動衝出去。衝刺中按的不受這個限制，一定會接著衝")]
    public float dashBuffer = 0.15f;

    [Tooltip("另外加的搖桿衝刺鍵（預設搖桿 B＝PS 手把的 ○）。左 Shift、按下左搖桿在全隊共用的 InputSystem_Actions 裡，不在這裡")]
    public InputAction gamepadDashAction = new InputAction("GamepadDash", InputActionType.Button, "<Gamepad>/buttonEast");

    /// <summary>是否正在衝刺（連續衝刺時整段都是 true）</summary>
    public bool IsDashing { get; private set; }

    /// <summary>是否處於衝刺無敵（PlayerHealth 會檢查）</summary>
    public bool IsInvincible => invincibleTimer > 0f;

    PlayerController controller;
    Rigidbody2D rb;
    InputAction dashAction;

    float cooldownTimer;
    float bufferTimer;      // 還不能衝時先按的，剩幾秒有效
    bool dashQueued;        // 衝刺中又按了 → 這一下衝完接著衝
    float invincibleTimer;
    int airDashesLeft;

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        dashAction = InputSystem.actions.FindAction("Player/Sprint");
    }

    // D 的暫停會關掉這個元件，連帶關掉搖桿衝刺鍵
    void OnEnable() => gamepadDashAction.Enable();

    void OnDisable()
    {
        gamepadDashAction.Disable();
        bufferTimer = 0f;   // 暫停、死亡時先按的不算
    }

    void Update()
    {
        float dt = Time.deltaTime;
        cooldownTimer -= dt;
        bufferTimer -= dt;
        invincibleTimer -= dt;
        if (controller.IsGrounded) airDashesLeft = maxAirDashes;

        // 過場動畫中按的不算（解鎖後才不會自己衝出去）
        bool pressed = !controller.CinematicLock && (dashAction.WasPressedThisFrame() || gamepadDashAction.WasPressedThisFrame());
        if (pressed)
        {
            if (IsDashing) dashQueued = true;   // 衝刺中按的：DashRoutine 衝完這一下會接著衝
            else bufferTimer = dashBuffer;
        }

        if (IsDashing) return;
        if (!pressed && bufferTimer <= 0f) return;
        if (cooldownTimer > 0f || !controller.CanMove || !HasDashLeft()) return;

        bufferTimer = 0f;
        StartCoroutine(DashRoutine());
    }

    /// <summary>現在還能不能衝：在地上一定可以；空中看次數（-1 = 無限）</summary>
    bool HasDashLeft() => controller.IsGrounded || maxAirDashes < 0 || airDashesLeft > 0;

    IEnumerator DashRoutine()
    {
        IsDashing = true;
        controller.CanMove = false;

        float originalGravity = rb.gravityScale;
        rb.gravityScale = 0f; // 衝刺時不受重力，水平直線衝

        bool chain;
        do
        {
            dashQueued = false;
            if (!controller.IsGrounded && maxAirDashes >= 0) airDashesLeft--;

            // 有按方向就往按的方向衝，沒按就往面向衝；連續衝刺往反方向時角色跟著轉身
            float dir = Mathf.Abs(controller.MoveInput) > 0.01f
                ? Mathf.Sign(controller.MoveInput)
                : controller.FacingDirection;
            controller.Face(dir > 0f ? 1 : -1);

            rb.linearVelocity = new Vector2(dir * dashSpeed, 0f);
            invincibleTimer = Mathf.Max(invincibleTimer, invincibleDuration);

            yield return new WaitForSeconds(dashDuration);

            // 衝刺中又按了、沒有冷卻、元件沒被關掉（暫停、死亡）、空中還有次數、沒在過場動畫裡 → 直接接下一下
            // （12-06：Boss 二階段轉場鎖住操作時，衝完這一下就停，不會一直連衝下去）
            chain = dashQueued && cooldown <= 0f && isActiveAndEnabled && HasDashLeft() && !controller.CinematicLock;
        }
        while (chain);

        rb.gravityScale = originalGravity;
        // 不歸零：直接換成跑步速度（有按方向就繼續跑、沒按就停），上下速度 0（空中的話開始往下掉）
        rb.linearVelocity = new Vector2(controller.MoveInput * controller.moveSpeed * controller.SpeedMultiplier, 0f);
        controller.CanMove = true;
        IsDashing = false;
        cooldownTimer = cooldown;

        // 有冷卻時，衝刺中按的那一下留給冷卻結束（在 dashBuffer 秒內）。暫停、死亡中不留，免得之後突然衝出去
        if (dashQueued)
        {
            dashQueued = false;
            if (isActiveAndEnabled) bufferTimer = dashBuffer;
        }
    }
}
