using UnityEngine;
using System.Collections;

public enum BossState
{
    Idle,
    Phase1Attack,
    Phase2Transition,
    Phase2Attack,
    UltimateAttack,
    Stagger, // 彈刀硬直狀態
    Death
}

public class BossController : MonoBehaviour, IDamageable
{
    [Header("Stats & Phases")]
    [SerializeField] private float maxHealth = 300f;
    private float currentHealth;
    [SerializeField] private float phase2HealthThreshold = 150f;

    [Header("Attack Settings")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private float bulletSpeed = 9f;
    [SerializeField] private float bulletDamage = 15f;

    private Transform player;
    private BossState currentState;
    private bool isPhase2 = false;

    private void Start()
    {
        currentHealth = maxHealth;
        
        // 自動尋找玩家位置
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        TransitionToState(BossState.Idle);
    }

    public void TransitionToState(BossState nextState)
    {
        currentState = nextState;
        StopAllCoroutines();

        switch (currentState)
        {
            case BossState.Idle:
                StartCoroutine(IdleRoutine());
                break;
            case BossState.Phase1Attack:
                StartCoroutine(Phase1AttackRoutine());
                break;
            case BossState.Phase2Transition:
                StartCoroutine(Phase2TransitionRoutine());
                break;
            case BossState.Phase2Attack:
                StartCoroutine(Phase2AttackRoutine());
                break;
            case BossState.UltimateAttack:
                StartCoroutine(UltimateAttackRoutine());
                break;
            case BossState.Stagger:
                // Stagger 狀態由 TriggerStagger 控制計時
                break;
            case BossState.Death:
                HandleDeath();
                break;
        }
    }

    private IEnumerator IdleRoutine()
    {
        yield return new WaitForSeconds(1.2f);
        if (isPhase2)
        {
            if (Random.value > 0.4f)
                TransitionToState(BossState.UltimateAttack);
            else
                TransitionToState(BossState.Phase2Attack);
        }
        else
        {
            TransitionToState(BossState.Phase1Attack);
        }
    }

    private IEnumerator Phase1AttackRoutine()
    {
        // 第一階段：射出 3 發扇形彈幕（70% 機率可彈刀）
        ShootSpreadBullets(3, 25f, 0.7f);
        yield return new WaitForSeconds(2.5f);

        if (!isPhase2)
            TransitionToState(BossState.Idle);
    }

    private IEnumerator Phase2TransitionRoutine()
    {
        Debug.Log("Boss 血量過半，進入第二階段狂暴！");
        // GameEvents.RaiseBossPhaseChanged(2); // 可依團隊規範對接
        yield return new WaitForSeconds(2f);
        
        isPhase2 = true;
        TransitionToState(BossState.Phase2Attack);
    }

    private IEnumerator Phase2AttackRoutine()
    {
        // 第二階段：更密集的 5 發扇形彈幕（50% 機率可彈刀）
        ShootSpreadBullets(5, 40f, 0.5f);
        yield return new WaitForSeconds(1.8f);

        TransitionToState(BossState.Idle);
    }

    private IEnumerator UltimateAttackRoutine()
    {
        Debug.Log("Boss 施放全方位大招彈幕！");
        for (int wave = 0; wave < 3; wave++)
        {
            ShootSpreadBullets(5, 60f, 0.3f);
            yield return new WaitForSeconds(0.4f);
        }
        yield return new WaitForSeconds(2f);

        TransitionToState(BossState.Idle);
    }

    private void ShootSpreadBullets(int bulletsPerShot, float spreadAngle, float parryableChance)
    {
        if (firePoint == null) return;

        Vector2 aim = (player != null) ? ((Vector2)(player.position - firePoint.position)).normalized : Vector2.left;

        for (int i = 0; i < bulletsPerShot; i++)
        {
            float angle = 0f;
            if (bulletsPerShot > 1)
                angle = Mathf.Lerp(-spreadAngle / 2f, spreadAngle / 2f, i / (float)(bulletsPerShot - 1));

            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * aim;
            bool canBeParried = Random.value < parryableChance;

            BossBullet.Spawn(firePoint.position, dir * bulletSpeed, bulletDamage, canBeParried, gameObject, this);
        }
    }

    // 外部（被反彈子彈）呼叫以觸發硬直
    public void TriggerStagger(float duration)
    {
        if (currentState == BossState.Death || currentState == BossState.Phase2Transition) return;

        Debug.Log($"Boss 遭到彈反回擊！進入硬直 {duration} 秒");
        TransitionToState(BossState.Stagger);
        StartCoroutine(StaggerRecoveryRoutine(duration));
    }

    private IEnumerator StaggerRecoveryRoutine(float duration)
    {
        yield return new WaitForSeconds(duration);

        if (isPhase2)
            TransitionToState(BossState.Phase2Attack);
        else
            TransitionToState(BossState.Idle);
    }

    // 實作 IDamageable 介面
    public void TakeDamage(DamageInfo damageInfo)
    {
        if (currentState == BossState.Death) return;

        currentHealth -= damageInfo.damage;
        
        // 透過 GameEvents 廣播血量給 UI (D 負責)
        // GameEvents.RaiseBossHealthChanged(currentHealth, maxHealth);

        if (!isPhase2 && currentHealth <= phase2HealthThreshold)
        {
            TransitionToState(BossState.Phase2Transition);
            return;
        }

        if (currentHealth <= 0)
        {
            TransitionToState(BossState.Death);
        }
    }

    private void HandleDeath()
    {
        Debug.Log("Boss 遭到擊敗！");
        // GameEvents.RaiseBossDefeated();
        Destroy(gameObject, 0.5f);
    }
}
