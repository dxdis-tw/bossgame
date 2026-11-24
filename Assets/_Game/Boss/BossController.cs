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
    [SerializeField] private float maxHealth = 300f;
    [SerializeField] private float phase2HealthThreshold = 150f;
    private float currentHealth;
    private bool isPhase2;
    private bool phase2Triggered;

    [Header("Ranged Attack")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private float bulletSpeed = 9f;
    [SerializeField] private float bulletDamage = 15f;

    [Header("Phase 2 Sword Slash")]
    [SerializeField] private float slashRange = 2.2f;
    [SerializeField] private float slashRadius = 1.1f;
    [SerializeField] private float slashDamage = 25f;
    [SerializeField] private float slashWindup = 0.55f;
    [SerializeField] private float slashRecovery = 0.8f;
    [SerializeField, Range(0f, 1f)] private float slashChance = 0.45f;
    [SerializeField] private LayerMask slashHitLayers = ~0;

    private BossAnimatorController animationDriver;
    private Transform player;
    private BossState currentState;

    private void Awake()
    {
        animationDriver = GetComponent<BossAnimatorController>();
    }

    private void Start()
    {
        currentHealth = maxHealth;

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
        GameEvents.RaiseBossPhaseChanged(1); // D's health bar needs initial phase.
        TransitionToState(BossState.Idle);
    }

    public void TransitionToState(BossState nextState)
    {
        if (currentState == BossState.Death) return;

        currentState = nextState;
        StopAllCoroutines();
        if (animationDriver != null) animationDriver.PlayState(nextState);

        switch (nextState)
        {
            case BossState.Idle: StartCoroutine(IdleRoutine()); break;
            case BossState.Phase1Attack: StartCoroutine(Phase1AttackRoutine()); break;
            case BossState.Phase2Transition: StartCoroutine(Phase2TransitionRoutine()); break;
            case BossState.Phase2Attack: StartCoroutine(Phase2AttackRoutine()); break;
            case BossState.Phase2SlashAttack: StartCoroutine(Phase2SlashRoutine()); break;
            case BossState.UltimateAttack: StartCoroutine(UltimateAttackRoutine()); break;
            case BossState.Stagger: break;
            case BossState.Death: HandleDeath(); break;
        }
    }

    private IEnumerator IdleRoutine()
    {
        yield return new WaitForSeconds(1.2f);
        if (!isPhase2)
        {
            TransitionToState(BossState.Phase1Attack);
            yield break;
        }

        // Prioritize slash sometimes when the player is close enough.
        if (player != null &&
            Vector2.Distance(transform.position, player.position) <= slashRange + slashRadius &&
            Random.value < slashChance)
        {
            TransitionToState(BossState.Phase2SlashAttack);
        }
        else if (Random.value > 0.4f)
        {
            TransitionToState(BossState.UltimateAttack);
        }
        else
        {
            TransitionToState(BossState.Phase2Attack);
        }
    }

    private IEnumerator Phase1AttackRoutine()
    {
        ShootSpreadBullets(3, 25f, 0.7f);
        yield return new WaitForSeconds(2.5f);
        TransitionToState(BossState.Idle);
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

    private IEnumerator Phase2SlashRoutine()
    {
        // Telegraph: replace with an Animator trigger / VFX once the art is available.
        Debug.Log("Boss 二階段：刀招蓄力");
        yield return new WaitForSeconds(slashWindup);

        float face = (player != null && player.position.x < transform.position.x) ? -1f : 1f;
        Vector2 center = (Vector2)transform.position + Vector2.right * (face * slashRange);
        Collider2D[] overlaps = Physics2D.OverlapCircleAll(center, slashRadius, slashHitLayers);

        // Hit the player at most once even if they have multiple colliders.
        if (player != null)
        {
            bool playerHit = false;
            foreach (Collider2D col in overlaps)
            {
                if (col == null) continue;
                if (col.transform == player || col.transform.IsChildOf(player))
                {
                    playerHit = true;
                    break;
                }
            }

            if (playerHit)
            {
                IDamageable target = player.GetComponent<IDamageable>();
                if (target == null) target = player.GetComponentInChildren<IDamageable>();
                if (target != null)
                    target.TakeDamage(new DamageInfo(slashDamage, gameObject, false));
            }
        }

        yield return new WaitForSeconds(slashRecovery);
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

        Vector2 aim = player != null
            ? ((Vector2)(player.position - firePoint.position)).normalized
            : Vector2.left;

        for (int i = 0; i < bulletsPerShot; i++)
        {
            float angle = bulletsPerShot > 1
                ? Mathf.Lerp(-spreadAngle / 2f, spreadAngle / 2f, i / (float)(bulletsPerShot - 1))
                : 0f;
            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * aim;
            bool parryable = Random.value < parryableChance;
            BossBullet.Spawn(firePoint.position, dir * bulletSpeed,
                bulletDamage, parryable, gameObject, this, transform);
        }
    }

    public void TriggerStagger(float duration)
    {
        if (currentState == BossState.Death ||
            currentState == BossState.Phase2Transition) return;

        TransitionToState(BossState.Stagger);
        StartCoroutine(StaggerRecoveryRoutine(duration));
    }

    private IEnumerator StaggerRecoveryRoutine(float duration)
    {
        yield return new WaitForSeconds(duration);
        TransitionToState(isPhase2 ? BossState.Phase2Attack : BossState.Idle);
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        if (currentState == BossState.Death) return;
        currentHealth = Mathf.Max(0f, currentHealth - damageInfo.amount);
        GameEvents.RaiseBossHealthChanged(currentHealth, maxHealth);

        if (currentHealth <= 0f)
        {
            TransitionToState(BossState.Death);
            return;
        }

        if (!phase2Triggered && currentHealth <= phase2HealthThreshold)
        {
            phase2Triggered = true;
            TransitionToState(BossState.Phase2Transition);
        }
    }

    private void HandleDeath()
    {
        Debug.Log("Boss 擊敗！");
        GameEvents.RaiseBossDied();
        Destroy(gameObject, 1.5f);
    }

    private void OnDrawGizmosSelected()
    {
        if (player == null) return;
        float face = player.position.x < transform.position.x ? -1f : 1f;
        Vector3 center = transform.position + Vector3.right * (face * slashRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(center, slashRadius);
    }
}
