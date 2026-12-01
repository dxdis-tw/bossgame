using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// 玩家的左右移動與跳躍（橫向卷軸）。
/// 衝刺、彈刀、硬直時會由其他腳本把 CanMove 設成 false 來鎖住移動。
///
/// 按鍵（來自 Assets/Settings/InputSystem_Actions，全隊共用）：
///   A / D 或 ←/→、左搖桿 ：移動
///   空白鍵、搖桿 ✕（A）  ：跳躍
/// 另外加的（在這支程式裡，不用改共用檔）：
///   搖桿十字鍵 ：移動（dpadMoveAction，左搖桿沒推時才用）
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
    [Tooltip("往下掉時重力變成幾倍。大於 1 會掉得比上升快、比較不飄（空洞騎士、死亡細胞都是這樣）。1 = 上升下降一樣快")]
    [Min(1f)] public float fallGravityMultiplier = 1.5f;

    [Header("頂點懸停（跳到最高點附近時多停一下）")]
    [Tooltip("跳到最高點附近時，重力變成幾倍。0.5 = 減半，在空中多停一下，跳躍比較有彈性；1 = 關掉這個功能。" +
             "只有按住跳躍鍵跳到頂才會懸停（短按小跳不會），走下平台掉下去也不會")]
    [Range(0f, 1f)] public float jumpHangGravityMultiplier = 0.5f;
    [Tooltip("上下速度小於這個值時，算「在最高點附近」。越大，懸停的範圍越大、停越久")]
    [Min(0f)] public float jumpHangSpeedThreshold = 1f;

    [Header("輸入")]
    [Tooltip("遊戲中關閉中文輸入法。注音輸入法按 Shift 會切成中文模式，之後 A/D/空白鍵會被輸入法吃掉、角色完全不能動")]
    public bool disableImeWhilePlaying = true;
    [Tooltip("另外加的搖桿十字鍵移動（全隊共用的 InputSystem_Actions 裡，移動只有左搖桿）。只用左右，左搖桿沒推的時候才用")]
    public InputAction dpadMoveAction = new InputAction("DpadMove", InputActionType.Value, "<Gamepad>/dpad", expectedControlType: "Vector2");

    /// <summary>面向：1 = 右，-1 = 左。武器和衝刺會用到。</summary>
    public int FacingDirection { get; private set; } = 1;

    /// <summary>是否站在地上</summary>
    public bool IsGrounded { get; private set; }

    /// <summary>目前是否能移動（衝刺、硬直時會被關掉）</summary>
    public bool CanMove { get; set; } = true;

    /// <summary>
    /// CanMove 是 false 時還能不能轉向。彈刀揮空的硬直中由 PlayerParry 打開：不能移動，但可以轉身面向敵人
    /// （12-01 使用者：彈刀時也要能轉向）。衝刺、B 的攻擊不會打開，維持原本的方向
    /// </summary>
    public bool CanTurnWhileLocked { get; set; }

    /// <summary>目前左右輸入（-1 ~ 1）</summary>
    public float MoveInput { get; private set; }

    /// <summary>移動速度倍率（1 = 正常）。弓拉弓時會調低，放箭或取消後還原</summary>
    public float SpeedMultiplier { get; set; } = 1f;

    /// <summary>真的起跳的那一瞬間會發出（包含土狼時間跳、落地前提早按的跳）。動畫用它播起跳動作</summary>
    public event System.Action Jumped;

    Rigidbody2D rb;
    InputAction moveAction;
    InputAction jumpAction;
    ContactFilter2D groundFilter;

    float coyoteTimer;
    float jumpBufferTimer;

    // 頂點懸停用：這次在空中是不是「真的起跳」、有沒有提早放開跳躍鍵（短跳）
    bool airborneFromJump;
    bool jumpWasCut;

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
        dpadMoveAction.Enable();
    }

    void OnDisable()
    {
        // 離開遊戲或暫停時把輸入法還回去，才能在編輯器裡打中文
        if (disableImeWhilePlaying && Keyboard.current != null) Keyboard.current.SetIMEEnabled(true);
        dpadMoveAction.Disable();  // D 的暫停會關掉這個元件，十字鍵也跟著停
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

        if (!CanMove)
        {
            if (CanTurnWhileLocked) UpdateFacing();  // 彈刀揮空的硬直中：不能動，但可以轉身
            return;
        }

        UpdateFacing();

        // 跳躍
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            airborneFromJump = true;
            jumpWasCut = false;
            Jumped?.Invoke();
        }

        // 放開跳躍鍵時減速 → 短按小跳（短跳不做頂點懸停，才會俐落）
        if (jumpAction.WasReleasedThisFrame() && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
            jumpWasCut = true;
        }
    }

    /// <summary>依左右輸入轉向，並用根物件的縮放翻轉角色</summary>
    void UpdateFacing()
    {
        if (MoveInput > 0.01f) FacingDirection = 1;
        else if (MoveInput < -0.01f) FacingDirection = -1;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * FacingDirection;
        transform.localScale = scale;
    }

    void FixedUpdate()
    {
        float vy = rb.linearVelocity.y;

        // 落地了（而且不是正在往上跳）→ 這次跳躍結束
        if (IsGrounded && vy <= 0.01f) airborneFromJump = false;

        // 這一格的重力要變幾倍（參考 REFERENCES.md 的平台跳躍 14 技巧）：
        //   頂點懸停：真的起跳、沒有短跳、上下速度很小 → 重力變小，在最高點多停一下
        //   往下掉：重力變大 → 掉得比較快、不飄
        float gravityMultiplier = 1f;
        if (airborneFromJump && !jumpWasCut && Mathf.Abs(vy) < jumpHangSpeedThreshold)
            gravityMultiplier = jumpHangGravityMultiplier;
        else if (vy < 0f)
            gravityMultiplier = fallGravityMultiplier;

        // 用「多加／少加速度」的方式改重力，放在 CanMove 前面，硬直中也一樣。
        // 不直接改 rb.gravityScale：衝刺會暫時把它設成 0 再還原，直接改會互相打架。
        // 乘上 rb.gravityScale，所以衝刺中（重力 0）自動不加。
        if (gravityMultiplier != 1f)
            rb.linearVelocity += Vector2.up * (Physics2D.gravity.y * rb.gravityScale * (gravityMultiplier - 1f) * Time.fixedDeltaTime);

        if (!CanMove) return;
        rb.linearVelocity = new Vector2(MoveInput * moveSpeed * SpeedMultiplier, rb.linearVelocity.y);
    }

    /// <summary>
    /// 讀左右輸入。一般情況直接用 Move 的值；
    /// 但左右兩個鍵同時按住時，Move 會變成 0（互相抵消），這時改用「最後按下」的那個方向。
    /// </summary>
    float ReadMoveInput()
    {
        float x = moveAction.ReadValue<Vector2>().x;
        // 十字鍵（另外加的）：左搖桿和鍵盤都沒在動的時候才用
        if (Mathf.Abs(x) < 0.01f) x = dpadMoveAction.ReadValue<Vector2>().x;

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
