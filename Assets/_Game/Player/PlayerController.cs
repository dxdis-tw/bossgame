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
    [Tooltip("搖桿回彈保護（12-03 加）：快速把左搖桿往一邊撥再放開，搖桿彈回中間時常會「衝過頭」到另一邊一下下，" +
             "角色就轉回去了（使用者：面向左時快速往右撥，結果還是面向左）。往一邊推超過一半之後這麼多秒內，" +
             "反方向的小幅度輸入當作沒推。0 = 關掉")]
    [Min(0f)] public float stickSnapbackWindow = 0.1f;
    [Tooltip("搖桿回彈保護：反方向推得比這個幅度小（0～1）才當成回彈。真的要轉身時會推得比這大，不會被擋")]
    [Range(0f, 1f)] public float stickSnapbackMaxInput = 0.6f;

    /// <summary>面向：1 = 右，-1 = 左。武器和衝刺會用到。</summary>
    public int FacingDirection { get; private set; } = 1;

    /// <summary>是否站在地上</summary>
    public bool IsGrounded { get; private set; }

    /// <summary>目前是否能移動（衝刺、硬直時會被關掉）。過場動畫鎖住（CinematicLock）時一律是 false</summary>
    public bool CanMove { get => canMove && !CinematicLock; set => canMove = value; }
    bool canMove = true;

    /// <summary>
    /// 過場動畫鎖住操作（12-06 加：Boss 二階段轉場改成過場動畫，見 Boss/DuelCinematic.cs）。
    /// 鎖住時 CanMove 一律是 false（移動、跳、衝刺、彈刀、B 的刀、弓都不能開始）、左右速度歸零、不讀左右輸入，按跳、按衝刺也不算。
    /// 衝刺、彈刀這些照樣可以設 CanMove（記在 canMove），解鎖後就是它們最後設的值，不會互相打架。
    /// 「誰鎖的誰解」：鎖住的元件被刪掉時自動解開（Unity 的 null 判斷），不會一直卡住
    /// </summary>
    public bool CinematicLock => cinematicLockOwner != null;
    UnityEngine.Object cinematicLockOwner;

    /// <summary>開始過場鎖（owner = 鎖住的元件）</summary>
    public void LockForCinematic(UnityEngine.Object owner) => cinematicLockOwner = owner;

    /// <summary>解開 owner 自己上的鎖（別的元件上的鎖不受影響）</summary>
    public void UnlockCinematic(UnityEngine.Object owner)
    {
        if (cinematicLockOwner == owner) cinematicLockOwner = null;
    }

    /// <summary>
    /// CanMove 是 false 時還能不能轉向。彈刀揮空的硬直中由 PlayerParry 打開：不能移動，但可以轉身面向敵人
    /// （12-01 使用者：彈刀時也要能轉向）。衝刺、B 的攻擊不會打開，維持原本的方向
    /// </summary>
    public bool CanTurnWhileLocked { get; set; }

    /// <summary>目前左右輸入（-1 ~ 1）</summary>
    public float MoveInput { get; private set; }

    /// <summary>移動速度倍率（1 = 正常）。弓拉弓時會調低，放箭或取消後還原</summary>
    public float SpeedMultiplier { get; set; } = 1f;

    const float GuardMoveSpeedMultiplier = .5f;
    internal float HorizontalMoveSpeed => moveSpeed * SpeedMultiplier *
        (parry != null && parry.IsGuarding ? GuardMoveSpeedMultiplier : 1f);

    /// <summary>真的起跳的那一瞬間會發出（包含土狼時間跳、落地前提早按的跳）。動畫用它播起跳動作</summary>
    public event System.Action Jumped;

    /// <summary>【測試用】被當成搖桿回彈、忽略掉的次數（TestAHelper 會寫進 Console）</summary>
    public int SnapbackIgnoredCount { get; private set; }
    /// <summary>【測試用】最後一次被忽略的搖桿左右值</summary>
    public float LastSnapbackInput { get; private set; }

    Rigidbody2D rb;
    PlayerParry parry;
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

    // 搖桿回彈保護：最後一次推超過一半的方向和時間
    const float StrongStickInput = 0.5f;
    float lastStrongDirection;
    float lastStrongTime = -10f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        TryGetComponent(out parry);
        rb.freezeRotation = true; // 角色不要被撞到翻倒
        rb.interpolation = RigidbodyInterpolation2D.Interpolate; // 畫面比較順

        moveAction = InputSystem.actions.FindAction("Player/Move");
        jumpAction = InputSystem.actions.FindAction("Player/Jump");

        // 判斷「腳下有沒有東西」：只算法線朝上的接觸面（地板），牆壁和天花板不算
        groundFilter = new ContactFilter2D();
        groundFilter.SetNormalAngle(45f, 135f);
    }

    // 等走廊建立完，再讓玩家從左門進入練習室。
    void Start() => CorridorPracticeRoom.TryAttach(this);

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
        MoveInput = CinematicLock ? 0f : ReadMoveInput();  // 過場中當作沒按（跑步動畫才不會原地跑）

        IsGrounded = rb.IsTouching(groundFilter);
        coyoteTimer = IsGrounded ? coyoteTime : coyoteTimer - Time.deltaTime;

        if (jumpAction.WasPressedThisFrame() && !CinematicLock)  // 過場中按的不算（解鎖後才不會自己跳起來）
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
        ApplyFacing();
    }

    /// <summary>
    /// 直接轉向（1 = 右、-1 = 左），移動被鎖住時也會轉。
    /// PlayerDash 用：連續衝刺時整段都鎖住移動，往反方向接著衝時要讓角色跟著轉身
    /// </summary>
    public void Face(int direction)
    {
        if (direction == 0) return;
        FacingDirection = direction > 0 ? 1 : -1;
        ApplyFacing();
    }

    /// <summary>用根物件的縮放翻轉角色</summary>
    void ApplyFacing()
    {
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

        if (CinematicLock)
        {
            // 過場中停在原地：剛好在衝刺、跑步時被鎖住，速度不會一直滑下去（重力照常）
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }
        if (!CanMove) return;
        rb.linearVelocity = new Vector2(MoveInput * HorizontalMoveSpeed, rb.linearVelocity.y);
    }

    /// <summary>
    /// 讀左右輸入。一般情況直接用 Move 的值；
    /// 但左右兩個鍵同時按住時，Move 會變成 0（互相抵消），這時改用「最後按下」的那個方向。
    /// </summary>
    float ReadMoveInput()
    {
        float x = FilterStickSnapback(moveAction.ReadValue<Vector2>().x);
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

    /// <summary>
    /// 搖桿回彈保護（12-03）：快速往一邊撥再放開時，搖桿彈回中間會衝過頭到另一邊一下
    /// （例：往右撥 → 放開的那一下讀到 -0.3），角色就轉回去了。
    /// 推超過一半之後 stickSnapbackWindow 秒內、反方向又小於 stickSnapbackMaxInput 的輸入，當作沒推。
    /// 鍵盤、十字鍵的值永遠是 ±1，不會被擋
    /// </summary>
    float FilterStickSnapback(float x)
    {
        float now = Time.unscaledTime;   // 用真實時間：D 的頓幀（時間變慢一下）時才不會擋太久
        if (stickSnapbackWindow > 0f && lastStrongDirection != 0f && x * lastStrongDirection < 0f
            && now - lastStrongTime < stickSnapbackWindow && Mathf.Abs(x) < stickSnapbackMaxInput)
        {
            SnapbackIgnoredCount++;
            LastSnapbackInput = x;
            return 0f;
        }
        if (Mathf.Abs(x) >= StrongStickInput)
        {
            lastStrongDirection = Mathf.Sign(x);
            lastStrongTime = now;
        }
        return x;
    }
}
