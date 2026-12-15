using System.Collections;
using UnityEngine;

/// <summary>
/// 玩家血量。受傷時依序檢查：
///   1. 衝刺無敵中、或其他程式要求無敵（ExtraInvincible，弓的大招施放中）→ 不受傷
///   2. 長劍格擋會擋下黃彈、減免紅彈和 Boss 招式的傷害；打刀在窗口內彈反可彈的攻擊
///   3. 受傷後的短暫無敵中 → 只有同一輪連射的後續子彈能再扣血
///   4. 扣血
/// </summary>
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Tooltip("最大血量")]
    public float maxHealth = 100f;
    [Tooltip("受傷後的無敵時間（秒），避免一瞬間被連續打很多下")]
    public float hurtInvincibleDuration = 0.6f;

    [Header("測試用：受傷時閃紅")]
    public SpriteRenderer spriteToFlash;
    public Color hurtColor = Color.red;

    const float HeldGuardDamageMultiplier = .2f;
    public float CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }
    internal bool IgnoresProjectileHits => dash != null && (dash.IsDashing || dash.IsInvincible);

    /// <summary>
    /// 其他程式要求的無敵（12-03 加，弓的大招施放中用）。true 時跟衝刺無敵一樣：打到不扣血。
    /// 誰打開誰負責關掉（BowUltimate 在施放結束、被打斷時都會關）
    /// </summary>
    public bool ExtraInvincible { get; set; }

    /// <summary>受傷後的短暫無敵中（12-14 加：Boss 二階段的投技不抓剛被打到的玩家）</summary>
    public bool IsHurtInvincible => hurtInvincibleTimer > 0f;

    PlayerDash dash;
    PlayerParry parry;
    float hurtInvincibleTimer;
    object lastDamagingBurst;

    void Awake()
    {
        dash = GetComponent<PlayerDash>();
        parry = GetComponent<PlayerParry>();
        CurrentHealth = maxHealth;
    }

    void Start()
    {
        // 讓血條一開始就顯示正確數值
        GameEvents.RaisePlayerHealthChanged(CurrentHealth, maxHealth);
    }

    void Update()
    {
        hurtInvincibleTimer -= Time.deltaTime;
    }

    public void TakeDamage(DamageInfo info)
    {
        if (IsDead) return;

        if (dash != null && dash.IsInvincible) return;
        if (ExtraInvincible) return;   // 例如弓的大招施放中

        float damage = info.amount;
        bool reducedByGuard = false;
        if (parry != null && parry.IsGuarding)
        {
            if (info.guardHit == GuardHitKind.BossAttack || info.guardHit == GuardHitKind.GuardOnly)
            {
                if (info.guardHit == GuardHitKind.BossAttack && parry.IsPerfectGuardActive)
                {
                    parry.OnHeldGuardSuccess(perfect: true);
                    return;
                }
                reducedByGuard = true;
            }
            else
            {
                if (info.canBeParried)
                {
                    parry.OnHeldGuardSuccess();
                    return;
                }
                reducedByGuard = info.guardHit == GuardHitKind.Bullet;
            }
        }
        else if (parry != null && info.canBeParried && parry.IsParryWindowActive)
        {
            parry.OnParrySuccess(info);
            return;
        }

        bool sameBurst = info.burst != null && ReferenceEquals(info.burst, lastDamagingBurst);
        if (hurtInvincibleTimer > 0f && !sameBurst) return;

        if (reducedByGuard)
        {
            damage *= HeldGuardDamageMultiplier;
            if (damage > 0f) parry.OnHeldGuardSuccess();
        }
        CurrentHealth = Mathf.Max(CurrentHealth - damage, 0f);
        hurtInvincibleTimer = hurtInvincibleDuration;
        lastDamagingBurst = info.burst;
        GameEvents.RaisePlayerHealthChanged(CurrentHealth, maxHealth);

        if (spriteToFlash != null) StartCoroutine(FlashRoutine());

        if (CurrentHealth <= 0f) Die();
    }

    /// <summary>補血（之後如果有補品可以用）</summary>
    public void Heal(float amount)
    {
        if (IsDead) return;
        CurrentHealth = Mathf.Min(CurrentHealth + amount, maxHealth);
        GameEvents.RaisePlayerHealthChanged(CurrentHealth, maxHealth);
    }

    void Die()
    {
        IsDead = true;

        // 12-14：被 Boss 的投技抓住時先放開（角色圖、物理、武器程式還原），再發出死亡事件。
        // D 的敗北流程收到事件會暫停整個場景；放開得比它晚，會在暫停中又把動畫、武器打開（Codex 審查建議）
        if (TryGetComponent(out PlayerGrabbed grabbed)) grabbed.Release();

        // 停止所有操作
        if (TryGetComponent(out PlayerController controller)) controller.enabled = false;
        if (dash != null) dash.enabled = false;
        if (parry != null) parry.enabled = false;
        if (TryGetComponent(out Rigidbody2D rb)) rb.linearVelocity = Vector2.zero;

        GameEvents.RaisePlayerDied();
    }

    /// <summary>
    /// 停掉受傷閃紅（12-14：被投技抓住的玩家放開時用。不停的話，閃紅 0.1 秒後會把抓住時的顏色、透明度寫回去）。
    /// 停掉後的顏色由呼叫的人設定。這個元件只有閃紅會用協程
    /// </summary>
    internal void CancelHurtFlash() => StopAllCoroutines();

    IEnumerator FlashRoutine()
    {
        Color original = spriteToFlash.color;
        spriteToFlash.color = hurtColor;
        yield return new WaitForSeconds(0.1f);
        spriteToFlash.color = original;
    }
}
