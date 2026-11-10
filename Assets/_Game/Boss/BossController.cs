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

    [SerializeField]
    private float phase2HealthThreshold = 150f;

    [Header("Attack Settings")]
    [SerializeField] private Transform firePoint;

    [SerializeField] private float bulletSpeed = 9f;
    [SerializeField] private float bulletDamage = 15f;

    private Transform player;

    private BossState currentState;

    private bool isPhase2 = false;

    // 防止第二階段過場重複觸發
    private bool phase2Triggered = false;

    private void Start()
    {
        currentHealth = maxHealth;

        // 沒有指定 FirePoint 時自動建立
        if (firePoint == null)
        {
            GameObject fp = new GameObject("FirePoint");

            fp.transform.SetParent(transform);

            fp.transform.localPosition =
                new Vector3(-0.8f, 0f, 0f);

            firePoint = fp.transform;
        }

        // 尋找玩家
        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObj != null)
        {
            player = playerObj.transform;
        }

        // 初始化 Boss 血量 UI
        GameEvents.RaiseBossHealthChanged(
            currentHealth,
            maxHealth
        );

        TransitionToState(BossState.Idle);
    }

    // ===================================
    // Boss 狀態切換
    // ===================================
    public void TransitionToState(BossState nextState)
    {
        // 死亡後不能再切換狀態
        if (currentState == BossState.Death)
            return;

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
                break;

            case BossState.Death:
                HandleDeath();
                break;
        }
    }

    // ===================================
    // 待機
    // ===================================
    private IEnumerator IdleRoutine()
    {
        yield return new WaitForSeconds(1.2f);

        if (isPhase2)
        {
            if (Random.value > 0.4f)
            {
                TransitionToState(BossState.UltimateAttack);
            }
            else
            {
                TransitionToState(BossState.Phase2Attack);
            }
        }
        else
        {
            TransitionToState(BossState.Phase1Attack);
        }
    }

    // ===================================
    // 第一階段攻擊
    // ===================================
    private IEnumerator Phase1AttackRoutine()
    {
        // 三發扇形子彈
        ShootSpreadBullets(
            3,
            25f,
            0.7f
        );

        yield return new WaitForSeconds(2.5f);

        if (!isPhase2)
        {
            TransitionToState(BossState.Idle);
        }
    }

    // ===================================
    // 第二階段過場
    // ===================================
    private IEnumerator Phase2TransitionRoutine()
    {
        Debug.Log("Boss 進入第二階段狂暴！");

        GameEvents.RaiseBossPhaseChanged(2);

        yield return new WaitForSeconds(2f);

        isPhase2 = true;

        TransitionToState(BossState.Phase2Attack);
    }

    // ===================================
    // 第二階段攻擊
    // ===================================
    private IEnumerator Phase2AttackRoutine()
    {
        // 五發扇形子彈
        ShootSpreadBullets(
            5,
            40f,
            0.5f
        );

        yield return new WaitForSeconds(1.8f);

        TransitionToState(BossState.Idle);
    }

    // ===================================
    // 必殺技
    // ===================================
    private IEnumerator UltimateAttackRoutine()
    {
        // 連續三波彈幕
        for (int wave = 0; wave < 3; wave++)
        {
            ShootSpreadBullets(
                5,
                60f,
                0.3f
            );

            yield return new WaitForSeconds(0.4f);
        }

        yield return new WaitForSeconds(2f);

        TransitionToState(BossState.Idle);
    }

    // ===================================
    // 發射扇形子彈
    // ===================================
    private void ShootSpreadBullets(
        int bulletsPerShot,
        float spreadAngle,
        float parryableChance)
    {
        if (firePoint == null)
            return;

        Vector2 aim = player != null
            ? ((Vector2)(player.position - firePoint.position)).normalized
            : Vector2.left;

        for (int i = 0; i < bulletsPerShot; i++)
        {
            float angle = 0f;

            if (bulletsPerShot > 1)
            {
                angle = Mathf.Lerp(
                    -spreadAngle / 2f,
                    spreadAngle / 2f,
                    i / (float)(bulletsPerShot - 1)
                );
            }

            Vector2 dir =
                Quaternion.Euler(0f, 0f, angle) * aim;

            bool canBeParried =
                Random.value < parryableChance;

            BossBullet.Spawn(
                firePoint.position,
                dir * bulletSpeed,
                bulletDamage,
                canBeParried,
                gameObject,
                this,
                transform
            );
        }
    }

    // ===================================
    // Boss 硬直
    // ===================================
    public void TriggerStagger(float duration)
    {
        if (currentState == BossState.Death ||
            currentState == BossState.Phase2Transition)
        {
            return;
        }

        TransitionToState(BossState.Stagger);

        StartCoroutine(
            StaggerRecoveryRoutine(duration)
        );
    }

    private IEnumerator StaggerRecoveryRoutine(float duration)
    {
        yield return new WaitForSeconds(duration);

        if (isPhase2)
        {
            TransitionToState(BossState.Phase2Attack);
        }
        else
        {
            TransitionToState(BossState.Idle);
        }
    }

    // ===================================
    // Boss 受到傷害
    // ===================================
    public void TakeDamage(DamageInfo damageInfo)
    {
        if (currentState == BossState.Death)
            return;

        currentHealth = Mathf.Max(
            0f,
            currentHealth - damageInfo.amount
        );

        // 更新 Boss 血量 UI
        GameEvents.RaiseBossHealthChanged(
            currentHealth,
            maxHealth
        );

        // 優先檢查死亡
        if (currentHealth <= 0f)
        {
            TransitionToState(BossState.Death);
            return;
        }

        // 第二階段血量門檻
        if (!phase2Triggered &&
            currentHealth <= phase2HealthThreshold)
        {
            phase2Triggered = true;

            TransitionToState(
                BossState.Phase2Transition
            );
        }
    }

    // ===================================
    // Boss 死亡
    // ===================================
    private void HandleDeath()
    {
        Debug.Log("Boss 擊敗！");

        // 通知遊戲管理系統
        GameEvents.RaiseBossDied();

        // 刪除 Boss
        Destroy(gameObject, 0.5f);
    }
}
