using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 彈刀：按下後開一個很短的「彈刀窗口」，窗口內被可彈刀的攻擊打到就不扣血。
/// 沒彈到東西的話會有短暫硬直，避免玩家一直狂按。
/// 彈到東西之後可以馬上再按，連射的子彈可以一發一發彈掉（12-01 D 改：以前要等這次窗口結束才能再按）。
/// 裝備長劍時，同一個按鍵改為按住格擋。
///
/// 按鍵：滑鼠右鍵、搖桿 LB（PS 手把的 L1）。可以在 Inspector 的 Parry Action 加其他按鍵。
/// 拿弓時不能彈刀（AllowParry = false，由弓的 BowWeapon 設定）。
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerParry : MonoBehaviour
{
    [Tooltip("彈刀按鍵：滑鼠右鍵、搖桿 LB（PS 手把的 L1）。按 + 可以再加按鍵")]
    public InputAction parryAction = CreateDefaultParryAction();

    [Tooltip("彈刀窗口長度（秒），越長越簡單")]
    public float parryWindow = 0.2f;
    [Tooltip("沒彈到時的硬直時間（秒）")]
    public float whiffStunDuration = 0.3f;
    [Tooltip("彈刀成功後到下次能彈刀的冷卻（秒），設 0 代表可以連續彈")]
    public float successCooldown = 0f;
    [SerializeField, Min(0f), Tooltip("長劍剛按下格擋時的完美格擋窗口（秒）")]
    float perfectGuardWindow = .15f;

    [Header("連續彈刀（12-01 D 改）")]
    [Tooltip("彈到東西之後可以馬上再按、重新開一個彈刀窗口（Boss 連射 3 發間隔只有 0.2 秒，要一發一發彈）。" +
             "關掉 = 跟以前一樣，要等這次窗口結束才能再按")]
    public bool chainAfterSuccess = true;
    [Tooltip("窗口裡還沒彈到東西就先按了下一下：這幾秒內按的，彈到東西的那一刻自動接下一個窗口，" +
             "提早了多久就多給多久（秒）。0 = 太早按的不算。只在窗口裡有用，揮空的硬直中按的一律不算")]
    public float chainBuffer = 0.15f;

    [Header("測試用：彈刀時讓角色變色（正式版不用）")]
    [Tooltip("彈刀窗口開著時要變色的圖。空的 = 不變色。" +
             "12-01 拿掉：以前接了角色的圖、顏色是青色，角色的紅色被吃掉、看起來變綠；現在有 B 的彈刀動畫，不需要了")]
    public SpriteRenderer spriteToFlash;
    [Tooltip("彈刀時的顏色（白色 = 不變色）")]
    public Color parryColor = Color.white;

    /// <summary>彈刀窗口是否開啟（PlayerHealth 會檢查）</summary>
    public bool IsParryWindowActive { get; private set; }

    /// <summary>是否正在彈刀動作中（含硬直）</summary>
    public bool IsParrying { get; private set; }

    /// <summary>
    /// 總共開過幾次彈刀窗口（每開一次 +1）。連續彈刀時 IsParrying 會一直是 true，
    /// 要知道「又彈了一次」看這個數字有沒有變（B 的打刀彈刀動畫用）。
    /// </summary>
    public int ParryCount { get; private set; }

    /// <summary>
    /// 能不能彈刀。拿弓時不能彈刀（弓的 BowWeapon 裝備時設 false，換掉時設回 true）。
    /// 跟 enabled 分開：D 的暫停會直接開關這個元件，用同一個開關會互相打架。
    /// </summary>
    public bool AllowParry { get; set; } = true;

    bool UsesHeldGuard => heldGuardOwner != null && heldGuardOwner.isActiveAndEnabled;
    bool CanHoldGuard => UsesHeldGuard && !heldGuardSuspended && isActiveAndEnabled && AllowParry &&
        controller != null && controller.isActiveAndEnabled && controller.CanMove && (dash == null || !dash.IsDashing);
    internal bool IsGuarding => CanHoldGuard && parryAction.IsPressed();
    internal bool IsPerfectGuardActive => IsGuarding && Time.time < perfectGuardUntil;
    internal event System.Action HeldGuardSucceeded;

    PlayerController controller;
    PlayerDash dash;
    MonoBehaviour heldGuardOwner;
    bool heldGuardSuspended;
    bool parriedSomething;
    float cooldownTimer;
    float perfectGuardUntil = float.NegativeInfinity;
    float bufferedPressTime = -1f;   // 窗口裡提早按的時間（-1 = 沒有）
    Coroutine parryRoutine;
    Color originalColor;

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        dash = GetComponent<PlayerDash>();
        if (spriteToFlash != null) originalColor = spriteToFlash.color;
    }

    /// <summary>新加這個元件時的預設按鍵（Player.prefab 上存的設定會蓋過這裡）</summary>
    static InputAction CreateDefaultParryAction()
    {
        var action = new InputAction("Parry", InputActionType.Button, "<Mouse>/rightButton");
        action.AddBinding("<Gamepad>/leftShoulder");  // 搖桿 LB／PS 手把的 L1
        return action;
    }

    void OnEnable()
    {
        parryAction.performed += StartPerfectGuard;
        parryAction.Enable();
    }

    void OnDisable()
    {
        parryAction.performed -= StartPerfectGuard;
        parryAction.Disable();
        perfectGuardUntil = float.NegativeInfinity;
    }

    void StartPerfectGuard(InputAction.CallbackContext _)
    {
        if (CanHoldGuard) perfectGuardUntil = Time.time + perfectGuardWindow;
    }

    internal void UseHeldGuard(MonoBehaviour owner)
    {
        heldGuardOwner = owner;
        heldGuardSuspended = false;
        perfectGuardUntil = float.NegativeInfinity;
        if (parryRoutine == null) return;

        StopCoroutine(parryRoutine);
        parryRoutine = null;
        if (IsParryWindowActive)
        {
            if (spriteToFlash != null) spriteToFlash.color = originalColor;
        }
        else
        {
            controller.CanMove = true;
            controller.CanTurnWhileLocked = false;
        }
        IsParryWindowActive = false;
        IsParrying = false;
        bufferedPressTime = -1f;
    }

    internal void ReleaseHeldGuard(MonoBehaviour owner)
    {
        if (heldGuardOwner != owner) return;
        heldGuardOwner = null;
        heldGuardSuspended = false;
        perfectGuardUntil = float.NegativeInfinity;
    }

    internal void SuspendHeldGuard(MonoBehaviour owner, bool suspended)
    {
        if (heldGuardOwner != owner) return;
        heldGuardSuspended = suspended;
        if (suspended) perfectGuardUntil = float.NegativeInfinity;
    }

    internal void OnHeldGuardSuccess(bool perfect = false)
    {
        HeldGuardSucceeded?.Invoke();
        if (perfect) GameEvents.RaisePlayerParried();
    }

    void Update()
    {
        cooldownTimer -= Time.deltaTime;

        if (UsesHeldGuard)
        {
            if (!IsGuarding) perfectGuardUntil = float.NegativeInfinity;
            return;
        }
        if (!parryAction.WasPressedThisFrame()) return;
        if (!AllowParry) return;  // 拿弓時不能彈刀
        if (dash != null && dash.IsDashing) return;

        // 窗口還開著時又按：彈到過東西 → 馬上開新窗口；還沒彈到 → 先記著，彈到的那一刻自動接
        if (IsParryWindowActive && chainAfterSuccess && controller.CanMove)
        {
            if (parriedSomething) StartParry();
            else bufferedPressTime = Time.time;
            return;
        }

        if (IsParrying || cooldownTimer > 0f || !controller.CanMove) return;
        StartParry();
    }

    /// <summary>開一個新的彈刀窗口（連續彈刀時會把還沒結束的那次直接換掉）。window 小於 0 = 用 parryWindow</summary>
    void StartParry(float window = -1f)
    {
        // 只會在窗口裡換掉（硬直中不會），所以不用還原 CanMove
        if (parryRoutine != null) StopCoroutine(parryRoutine);
        bufferedPressTime = -1f;
        ParryCount++;
        parryRoutine = StartCoroutine(ParryRoutine(window < 0f ? parryWindow : window));
    }

    IEnumerator ParryRoutine(float window)
    {
        IsParrying = true;
        IsParryWindowActive = true;
        parriedSomething = false;
        if (spriteToFlash != null) spriteToFlash.color = parryColor;

        yield return new WaitForSeconds(window);

        IsParryWindowActive = false;
        if (spriteToFlash != null) spriteToFlash.color = originalColor;

        if (!parriedSomething)
        {
            // 揮空 → 硬直：不能移動、不能再彈，但可以轉向（12-01 使用者：彈刀時也要能轉向）
            controller.CanMove = false;
            controller.CanTurnWhileLocked = true;
            yield return new WaitForSeconds(whiffStunDuration);
            controller.CanMove = true;
            controller.CanTurnWhileLocked = false;
        }
        else
        {
            cooldownTimer = successCooldown;
        }

        IsParrying = false;
        bufferedPressTime = -1f;
        parryRoutine = null;
    }

    /// <summary>
    /// 由 PlayerHealth 在彈刀成功時呼叫。
    /// </summary>
    public void OnParrySuccess(DamageInfo info)
    {
        parriedSomething = true;

        // 通知攻擊方（例如子彈要反彈）
        if (info.source != null && info.source.TryGetComponent(out IParryable parryable))
            parryable.OnParried(gameObject);

        // 通知其他系統（特效、音效、hitstop 由 D 處理）
        GameEvents.RaisePlayerParried();

        // 窗口裡提早按了下一下（連按）→ 彈到的這一刻直接接下一個窗口。
        // 提早了多久就多給多久：連射間隔 0.2 秒剛好等於窗口長度，只給 0.2 的話下一發會剛好卡在窗口結束那一格
        float early = Time.time - bufferedPressTime;
        if (chainAfterSuccess && IsParryWindowActive && bufferedPressTime >= 0f && early <= chainBuffer)
            StartParry(parryWindow + early);
    }
}
