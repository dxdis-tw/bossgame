using System.Collections;
using UnityEngine;

/// <summary>
/// 玩家血量。受傷時依序檢查：
///   1. 衝刺無敵中 → 不受傷
///   2. 彈刀窗口中且攻擊可彈 → 彈刀成功，不受傷
///   3. 受傷後的短暫無敵中 → 不受傷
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

    public float CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    PlayerDash dash;
    PlayerParry parry;
    float hurtInvincibleTimer;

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

        if (parry != null && parry.IsParryWindowActive && info.canBeParried)
        {
            parry.OnParrySuccess(info);
            return;
        }

        if (hurtInvincibleTimer > 0f) return;

        CurrentHealth = Mathf.Max(CurrentHealth - info.amount, 0f);
        hurtInvincibleTimer = hurtInvincibleDuration;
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

        // 停止所有操作
        if (TryGetComponent(out PlayerController controller)) controller.enabled = false;
        if (dash != null) dash.enabled = false;
        if (parry != null) parry.enabled = false;
        if (TryGetComponent(out Rigidbody2D rb)) rb.linearVelocity = Vector2.zero;

        GameEvents.RaisePlayerDied();
    }

    IEnumerator FlashRoutine()
    {
        Color original = spriteToFlash.color;
        spriteToFlash.color = hurtColor;
        yield return new WaitForSeconds(0.1f);
        spriteToFlash.color = original;
    }
}
