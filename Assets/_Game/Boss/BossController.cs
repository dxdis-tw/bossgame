using UnityEngine;
using System.Collections;

public enum BossState
{
    Idle,
    Phase1Attack,
    Phase2Transition,
    Phase2Attack,
    UltimateAttack,
    Stagger,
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
        
        // 若未在 Inspector 指派 FirePoint，自動建立一個
        if (firePoint == null)
        {
            GameObject fp = new GameObject("FirePoint");
            fp.transform.SetParent(transform);
            fp.transform.localPosition = new Vector3(-0.8f, 0f, 0f);
            firePoint = fp.transform;
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        GameEvents.RaiseBossHealthChanged(currentHealth, maxHealth);
        TransitionToState(BossState.Idle);
    }

    public void TransitionToState(BossState nextState)
    {
        // 若已死亡則不允許切換其他狀態
        if (currentState == BossState.Death) return;

        currentState = nextState;
        StopAllCoroutines();

        switch (currentState)
        {
            case BossState.Idle: StartCoroutine(IdleRoutine()); break;
            case BossState.Phase1Attack: StartCoroutine(Phase1AttackRoutine()); break;
            case BossState.Phase2Transition: StartCoroutine(Phase2TransitionRoutine()); break;
            case BossState.Phase2Attack: StartCoroutine(Phase2AttackRoutine()); break;
            case BossState.UltimateAttack: StartCoroutine(UltimateAttackRoutine()); break;
            case BossState.Stagger: break;
            case BossState.Death: HandleDeath(); break;
        }
    }

    private IEnumerator IdleRoutine()
    {
        yield return new WaitForSeconds(1.2f);
        if (isPhase2)
        {
            if (Random.value > 0.4f) TransitionToState(BossState.UltimateAttack);
            else TransitionToState(BossState.Phase2Attack);
        }
        else
        {
            TransitionToState(BossState.Phase1Attack);
        }
    }

    private IEnumerator Phase1AttackRoutine()
    {
        ShootSpreadBullets(3, 25f, 0.7f);
        yield return new WaitForSeconds(2.5f);
        if (!isPhase2) TransitionToState(BossState.Idle);
    }

    private IEnumerator Phase2TransitionRoutine()
    {
        Debug.Log("Boss 進入第二階段狂暴！");
        GameEvents.RaiseBossPhaseChanged(2);
        yield return new WaitForSeconds(2f);
        
        isPhase2 = true;
        TransitionToState(BossState.Phase2Attack);
    }

    private IEnumerator Phase2AttackRoutine()
    {
        ShootSpreadBullets(5, 40f, 0.5f);
        yield return new WaitForSeconds(1.8f);
        TransitionToState(BossState.Idle);
    }

    private IEnumerator UltimateAttackRoutine()
    {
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

            BossBullet.Spawn(firePoint.position, dir * bulletSpeed, bulletDamage, canBeParried, gameObject, this, transform);
        }
    }

    public void TriggerStagger(float duration)
    {
        if (currentState == BossState.Death || currentState == BossState.Phase2Transition) return;
        TransitionToState(BossState.Stagger);
        StartCoroutine(StaggerRecoveryRoutine(duration));
    }

    private IEnumerator StaggerRecoveryRoutine(float duration)
    {
        yield return new WaitForSeconds(duration);
        if (isPhase2) TransitionToState(BossState.Phase2Attack);
        else TransitionToState(BossState.Idle);
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        if (currentState == BossState.Death) return;

        // 欄位名稱修正為 amount
        currentHealth -= damageInfo.amount;
        GameEvents.RaiseBossHealthChanged(currentHealth, maxHealth);

        // 1. 優先檢查是否死亡（避免一擊致死誤觸發二階段）
        if (currentHealth <= 0)
        {
            TransitionToState(BossState.Death);
            return;
        }

        // 2. 檢查二階段門檻（若已在二階段或過場中則不重複觸發）
        if (!isPhase2 && currentState != BossState.Phase2Transition && currentHealth <= phase2HealthThreshold)
        {
            TransitionToState(BossState.Phase2Transition);
        }
    }

    private void HandleDeath()
    {
        Debug.Log("Boss 擊敗！");
        GameEvents.RaiseBossDied(); // 修正事件名稱
        Destroy(gameObject, 0.5f);
    }
}
