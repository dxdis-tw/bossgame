using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 彈刀：按下後開一個很短的「彈刀窗口」，窗口內被可彈刀的攻擊打到就不扣血。
/// 沒彈到東西的話會有短暫硬直，避免玩家一直狂按。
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
    /// 能不能彈刀。拿弓時不能彈刀（弓的 BowWeapon 裝備時設 false，換掉時設回 true）。
    /// 跟 enabled 分開：D 的暫停會直接開關這個元件，用同一個開關會互相打架。
    /// </summary>
    public bool AllowParry { get; set; } = true;

    PlayerController controller;
    PlayerDash dash;
    bool parriedSomething;
    float cooldownTimer;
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

    void OnEnable() => parryAction.Enable();
    void OnDisable() => parryAction.Disable();

    void Update()
    {
        cooldownTimer -= Time.deltaTime;

        if (!parryAction.WasPressedThisFrame()) return;
        if (!AllowParry) return;  // 拿弓時不能彈刀
        if (IsParrying || cooldownTimer > 0f || !controller.CanMove) return;
        if (dash != null && dash.IsDashing) return;

        StartCoroutine(ParryRoutine());
    }

    IEnumerator ParryRoutine()
    {
        IsParrying = true;
        IsParryWindowActive = true;
        parriedSomething = false;
        if (spriteToFlash != null) spriteToFlash.color = parryColor;

        yield return new WaitForSeconds(parryWindow);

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
    }
}
