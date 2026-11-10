
using System.Collections;
using UnityEngine;

public enum BossState
{
    Idle,
    Phase1Attack,
    Phase2Transition,
    Phase2Attack,
    Phase2SlashAttack,
    UltimateAttack,
    Stagger,
    Death
}

public class BossController : MonoBehaviour, IDamageable
{
    [Header("Stats & Phases")]

    [SerializeField]
    private float maxHealth = 300f;

    [SerializeField]
    private float phase2HealthThreshold = 150f;

    private float currentHealth;

    private bool isPhase2;
    private bool phase2Triggered;

    [Header("Ranged Attack")]

    [SerializeField]
    private Transform firePoint;

    [SerializeField]
    private float bulletSpeed = 9f;

    [SerializeField]
    private float bulletDamage = 15f;

    [Header("Phase 2 Sword Slash")]

    [SerializeField]
    private float slashRange = 2.2f;

    [SerializeField]
    private float slashRadius = 1.1f;

    [SerializeField]
    private float slashDamage = 25f;

    [SerializeField]
    private float slashWindup = 0.55f;

    [SerializeField]
    private float slashRecovery = 0.8f;

    [SerializeField, Range(0f, 1f)]
    private float slashChance = 0.45f;

    [SerializeField]
    private LayerMask slashHitLayers = ~0;

    private Transform player;
    private BossState currentState;

    // =====================================
    // 初始化 Boss
    // =====================================
    private void Start()
    {
        currentHealth = maxHealth;

        // 如果沒有設定 FirePoint
        // 自動建立一個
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

        // 初始化 Boss 血量
        GameEvents.RaiseBossHealthChanged(
            currentHealth,
            maxHealth
        );

        // 通知 D 的血條目前為第一階段
        GameEvents.RaiseBossPhaseChanged(1);

        TransitionToState(BossState.Idle);
    }

    // =====================================
    // Boss 狀態機
    // =====================================
    public void TransitionToState(BossState nextState)
    {
        // 已死亡就不能切換狀態
        if (currentState == BossState.Death)
            return;

        currentState = nextState;

        StopAllCoroutines();

        switch (nextState)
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

            case BossState.Phase2SlashAttack:
                StartCoroutine(Phase2SlashRoutine());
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

    // =====================================
    // 待機狀態
    // =====================================
    private IEnumerator IdleRoutine()
    {
        yield return new WaitForSeconds(1.2f);

        // 第一階段
        if (!isPhase2)
        {
            TransitionToState(BossState.Phase1Attack);
            yield break;
        }

        // 第二階段
        // 玩家靠近時，有機率使用刀招
        if (player != null &&
            Vector2.Distance(
                transform.position,
                player.position
            ) <= slashRange + slashRadius &&
            Random.value < slashChance)
        {
            TransitionToState(
                BossState.Phase2SlashAttack
            );
        }
        else if (Random.value > 0.4f)
        {
            TransitionToState(
                BossState.UltimateAttack
            );
        }
        else
        {
            TransitionToState(
                BossState.Phase2Attack
            );
        }
    }

    // =====================================
    // 第一階段攻擊
    // =====================================
    private IEnumerator Phase1AttackRoutine()
    {
        // 三發扇形子彈
        ShootSpreadBullets(
            3,
            25f,
            0.7f
        );

        yield return new WaitForSeconds(2.5f);

        TransitionToState(BossState.Idle);
    }

    // =====================================
    // 第二階段轉換
    // =====================================
    private IEnumerator Phase2TransitionRoutine()
    {
        Debug.Log("Boss 進入第二階段狂暴！");

        // 通知 UI 切換第二階段
        GameEvents.RaiseBossPhaseChanged(2);

        yield return new WaitForSeconds(2f);

        isPhase2 = true;

        TransitionToState(BossState.Phase2Attack);
    }

    // =====================================
    // 第二階段遠程攻擊
    // =====================================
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

    // =====================================
    // 第二階段近戰刀招
    // =====================================
    private IEnumerator Phase2SlashRoutine()
    {
        // 刀招蓄力
        Debug.Log("Boss 二階段：刀招蓄力");

        yield return new WaitForSeconds(slashWindup);

        // 判斷玩家位於 Boss 左側或右側
        float face =
            (player != null &&
             player.position.x < transform.position.x)
            ? -1f
            : 1f;

        // 計算刀招攻擊中心
        Vector2 center =
            (Vector2)transform.position +
            Vector2.right * (face * slashRange);

        // 偵測刀招範圍內的碰撞器
        Collider2D[] overlaps =
            Physics2D.OverlapCircleAll(
                center,
                slashRadius,
                slashHitLayers
            );

        // 避免多個 Collider 重複造成傷害
        if (player != null)
        {
            bool playerHit = false;

            foreach (Collider2D col in overlaps)
            {
                if (col == null)
                    continue;

                // 確認碰撞器屬於玩家
                if (col.transform == player ||
                    col.transform.IsChildOf(player))
                {
                    playerHit = true;
                    break;
                }
            }

            if (playerHit)
            {
                IDamageable target =
                    player.GetComponent<IDamageable>();

                if (target == null)
                {
                    target =
                        player.GetComponentInChildren<IDamageable>();
                }

                if (target != null)
                {
                    // 刀招造成 25 點基礎傷害
                    target.TakeDamage(
                        new DamageInfo(
                            slashDamage,
                            gameObject,
                            false
                        )
                    );
                }
            }
        }

        // 刀招收招時間
        yield return new WaitForSeconds(slashRecovery);

        TransitionToState(BossState.Idle);
    }

    // =====================================
    // 第二階段必殺技
    // =====================================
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

    // =====================================
    // 扇形子彈發射系統
    // =====================================
    private void ShootSpreadBullets(
        int bulletsPerShot,
        float spreadAngle,
        float parryableChance)
    {
        if (firePoint == null)
            return;

        // 朝玩家方向瞄準
        Vector2 aim = player != null
            ? ((Vector2)(
                player.position - firePoint.position
              )).normalized
            : Vector2.left;

        for (int i = 0; i < bulletsPerShot; i++)
        {
            float angle = bulletsPerShot > 1
                ? Mathf.Lerp(
                    -spreadAngle / 2f,
                    spreadAngle / 2f,
                    i / (float)(bulletsPerShot - 1)
                )
                : 0f;

            // 計算子彈方向
            Vector2 dir =
                Quaternion.Euler(0f, 0f, angle) * aim;

            // 隨機決定是否可以彈刀
            bool parryable =
                Random.value < parryableChance;

            // 產生 Boss 子彈
            BossBullet.Spawn(
                firePoint.position,
                dir * bulletSpeed,
                bulletDamage,
                parryable,
                gameObject,
                this,
                transform
            );
        }
    }

    // =====================================
    // Boss 硬直
    // =====================================
    public void TriggerStagger(float duration)
    {
        // 死亡或二階段過場中不能硬直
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

    // =====================================
    // 硬直結束
    // =====================================
    private IEnumerator StaggerRecoveryRoutine(
        float duration)
    {
        yield return new WaitForSeconds(duration);

        TransitionToState(
            isPhase2
                ? BossState.Phase2Attack
                : BossState.Idle
        );
    }

    // =====================================
    // Boss 受到傷害
    // =====================================
    public void TakeDamage(DamageInfo damageInfo)
    {
        if (currentState == BossState.Death)
            return;

        // 扣除血量
        currentHealth = Mathf.Max(
            0f,
            currentHealth - damageInfo.amount
        );

        // 更新血條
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

    // =====================================
    // Boss 死亡
    // =====================================
    private void HandleDeath()
    {
        Debug.Log("Boss 擊敗！");

        GameEvents.RaiseBossDied();

        Destroy(gameObject, 0.5f);
    }

    // =====================================
    // Scene 視窗顯示刀招範圍
    // =====================================
    private void OnDrawGizmosSelected()
    {
        if (player == null)
            return;

        float face =
            player.position.x < transform.position.x
                ? -1f
                : 1f;

        Vector3 center =
            transform.position +
            Vector3.right * (face * slashRange);

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            center,
            slashRadius
        );
    }
}
