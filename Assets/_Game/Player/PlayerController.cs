using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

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

    [Header("輸入")]
    [Tooltip("遊戲中關閉中文輸入法。注音輸入法按 Shift 會切成中文模式，之後 A/D/空白鍵會被輸入法吃掉、角色完全不能動")]
    public bool disableImeWhilePlaying = true;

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

    // 左右同時按住時，用「最後按下」的方向
    bool wasLeftHeld, wasRightHeld;
    int lastPressedDirection = 1;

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

    void OnEnable()
    {
        if (disableImeWhilePlaying && Keyboard.current != null) Keyboard.current.SetIMEEnabled(false);
    }

    void OnDisable()
    {
        // 離開遊戲或暫停時把輸入法還回去，才能在編輯器裡打中文
        if (disableImeWhilePlaying && Keyboard.current != null) Keyboard.current.SetIMEEnabled(true);
    }

    void Update()
    {
        MoveInput = ReadMoveInput();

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

    /// <summary>
    /// 讀左右輸入。一般情況直接用 Move 的值；
    /// 但左右兩個鍵同時按住時，Move 會變成 0（互相抵消），這時改用「最後按下」的那個方向。
    /// </summary>
    float ReadMoveInput()
    {
        float x = moveAction.ReadValue<Vector2>().x;

        // 看 Move 綁定的按鍵中，哪些「左」「右」鍵正被按著（A/D、←/→ 都算）
        bool leftHeld = false, rightHeld = false;
        foreach (var control in moveAction.controls)
        {
            if (control is not ButtonControl button || !button.isPressed) continue;
            int bindingIndex = moveAction.GetBindingIndexForControl(control);
            if (bindingIndex < 0) continue;
            string part = moveAction.bindings[bindingIndex].name;  // 綁定的部位名稱：left / right / up / down
            if (part == "left") leftHeld = true;
            else if (part == "right") rightHeld = true;
        }

        if (leftHeld && !wasLeftHeld) lastPressedDirection = -1;
        if (rightHeld && !wasRightHeld) lastPressedDirection = 1;
        wasLeftHeld = leftHeld;
        wasRightHeld = rightHeld;

        return leftHeld && rightHeld ? lastPressedDirection : x;
    }
}
