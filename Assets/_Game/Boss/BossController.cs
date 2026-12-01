using System.Collections;
using System.Collections.Generic;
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
    Death,
    // 2026-12-01 A 代加（C 同意）：一階段第 2、3 招和後跳
    SnipeAttack,
    BurstAttack,
    Backstep
}

/// <summary>
/// C 的 Boss。一階段：扇形彈、狙擊、連射，玩家太近會後跳；
/// 二階段：扇形彈、狙擊、彈幕、突進斬。
/// 所有移動都在協程裡做，StopAllCoroutines() 會讓 Boss 停在原地（D 的自動測試會用到）。
/// 注意：Boss 本體不要實作 IParryable（A 的箭會把有 IParryable 的東西當子彈穿過），
/// 刀砍的彈刀由子物件 BossSlashAttack 處理。
/// </summary>
public class BossController : MonoBehaviour, IDamageable
{
    [Header("Stats & Phases")]
    [SerializeField] private float maxHealth = 300f;
    [SerializeField] private float phase2HealthThreshold = 150f;
    private float currentHealth;
    private bool isPhase2;
    private bool phase2Triggered;

    [Header("Pacing 節奏")]
    [Tooltip("開場第一招前的等待秒數（加上出手準備 0.4 秒 ≈ 1.2 秒射出第一發；D 的自動測試在 1.3 秒時檢查）")]
    [SerializeField] private float firstIdleDelay = 0.75f;
    [Tooltip("一階段每招之間站著不動的秒數")]
    [SerializeField] private float phase1IdleDelay = 1.0f;
    [Tooltip("二階段每招之間站著不動的秒數（越小越兇）")]
    [SerializeField] private float phase2IdleDelay = 0.6f;
    [Tooltip("進入二階段的演出秒數（之後立刻放 5 發扇形彈；D 的自動測試在 2.1 秒時檢查）")]
    [SerializeField] private float phase2TransitionTime = 1.6f;

    [Header("Ranged Attack 射擊")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private float bulletSpeed = 9f;
    [SerializeField] private float bulletDamage = 15f;
    [Tooltip("子彈從哪裡射出：相對 Boss 中心，x = 往面向那邊多遠、y = 往上多高（預設是射擊動畫裡手的位置）")]
    [SerializeField] private Vector2 firePointOffset = new Vector2(0.55f, 0.3f);
    [Tooltip("射擊動畫開始後多久射出子彈（動畫裡手伸出去、紅光出現的時間）。也是給玩家看的預告")]
    [SerializeField] private float shootWindup = 0.4f;

    [Header("Snipe 狙擊（一階段第 2 招）")]
    [Tooltip("紅色瞄準線跟著玩家移動的秒數")]
    [SerializeField] private float snipeTrackTime = 0.55f;
    [Tooltip("瞄準線停住、閃爍到開槍的秒數（玩家要在這段時間躲開或準備彈刀）")]
    [SerializeField] private float snipeLockTime = 0.4f;
    [SerializeField] private float snipeBulletSpeed = 18f;
    [SerializeField] private float snipeDamage = 20f;
    [Tooltip("狙擊彈的大小（一般子彈是 0.5）")]
    [SerializeField] private float snipeBulletScale = 0.85f;
    [Tooltip("狙擊彈能不能彈刀（能彈的是黃色）")]
    [SerializeField] private bool snipeCanBeParried = true;
    [SerializeField] private float snipeRecovery = 1.0f;

    [Header("Burst 連射（一階段第 3 招）")]
    [SerializeField] private int burstCount = 3;
    [Tooltip("每發之間的秒數")]
    [SerializeField] private float burstInterval = 0.2f;
    [SerializeField] private float burstBulletSpeed = 12f;
    [Tooltip("每發是黃色（可彈）的機率")]
    [SerializeField, Range(0f, 1f)] private float burstParryChance = 0.5f;
    [SerializeField] private float burstRecovery = 1.2f;

    [Header("Backstep 後跳")]
    [Tooltip("玩家比這個距離近時，Boss 會往後跳開")]
    [SerializeField] private float backstepTriggerDistance = 3f;
    [SerializeField] private float backstepDistance = 3.5f;
    [SerializeField] private float backstepDuration = 0.4f;
    [Tooltip("跳躍的高度")]
    [SerializeField] private float backstepHeight = 0.9f;
    [Tooltip("兩次後跳之間至少隔幾秒")]
    [SerializeField] private float backstepCooldown = 3f;

    [Header("Phase 2 Dash Slash 突進斬")]
    [Tooltip("預告時間：Boss 閃紅、地上出現紅框，之後衝向玩家")]
    [SerializeField] private float slashTelegraph = 0.6f;
    [Tooltip("衝刺花的秒數")]
    [SerializeField] private float slashDashDuration = 0.22f;
    [Tooltip("衝到離玩家多遠停下")]
    [SerializeField] private float slashStopDistance = 1.3f;
    [Tooltip("刀砍判定圓的中心：Boss 前方多遠")]
    [SerializeField] private float slashReach = 1.2f;
    [Tooltip("刀砍判定圓的半徑")]
    [SerializeField] private float slashHitRadius = 1.2f;
    [SerializeField] private float slashDamage = 25f;
    [SerializeField] private float slashRecovery = 0.8f;
    [Tooltip("二階段選招時，選突進斬的機率")]
    [SerializeField, Range(0f, 1f)] private float slashChance = 0.45f;
    [Tooltip("刀砍能不能被彈刀。能彈的話，彈開後 Boss 會硬直（12-01 決定：可以彈）")]
    [SerializeField] private bool slashCanBeParried = true;
    [Tooltip("刀砍被彈開後硬直幾秒")]
    [SerializeField] private float slashParryStagger = 1.5f;
    [SerializeField] private LayerMask slashHitLayers = ~0;

    [Header("Arena 場地")]
    [Tooltip("Boss 移動時跟左右牆保持的距離")]
    [SerializeField] private float wallMargin = 0.5f;
    [Tooltip("找不到牆時，Boss 最多離出生點多遠")]
    [SerializeField] private float fallbackRange = 8f;

    [Header("Telegraph 預告顏色")]
    [SerializeField] private Color telegraphTint = new Color(1f, 0.35f, 0.35f, 1f);
    [SerializeField] private Color aimLineColor = new Color(1f, 0.15f, 0.15f, 0.55f);
    [SerializeField] private Color groundMarkColor = new Color(1f, 0.1f, 0.1f, 0.45f);

    private BossAnimatorController animationDriver;
    private Transform player;
    private BossState currentState;
    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private Color baseColor = Color.white;
    private float groundY;          // Boss 站在地上時的 y（出生時的位置）
    private float feetOffset;       // 中心到腳底的距離
    private float minX, maxX;       // 可以移動的範圍
    private float facing = -1f;     // 1 = 面向右，-1 = 面向左（圖預設面向右）
    private bool firstAttackDone;
    private BossState lastAttack = BossState.Idle;
    private float nextBackstepTime;
    private readonly List<GameObject> telegraphs = new List<GameObject>();
    private bool started;           // Start 跑完、groundY 設好之後才是 true
    private BossSlashAttack slashSource;  // 刀砍的攻擊來源（被彈刀時由它通知 Boss）
    private static Sprite lineSprite;    // pivot 在左邊（瞄準線）
    private static Sprite centerSprite;  // pivot 在中心（地上紅框）

    private void Awake()
    {
        animationDriver = GetComponent<BossAnimatorController>();
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) baseColor = spriteRenderer.color;
        if (body != null) body.interpolation = RigidbodyInterpolation2D.Interpolate;  // 移動時畫面比較順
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

        groundY = transform.position.y;
        feetOffset = bodyCollider != null ? transform.position.y - bodyCollider.bounds.min.y : 0.8f;
        started = true;
        FindArenaBounds();
        FacePlayer();

        GameEvents.RaiseBossHealthChanged(currentHealth, maxHealth);
        GameEvents.RaiseBossPhaseChanged(1); // D's health bar needs initial phase.
        TransitionToState(BossState.Idle);
    }

    public void TransitionToState(BossState nextState)
    {
        if (currentState == BossState.Death) return;

        currentState = nextState;
        StopAllCoroutines();
        CleanupTelegraphs();
        LandOnGround();
        if (animationDriver != null) animationDriver.PlayState(nextState);

        switch (nextState)
        {
            case BossState.Idle: StartCoroutine(IdleRoutine()); break;
            case BossState.Phase1Attack: StartCoroutine(SpreadRoutine(3, 25f, 0.7f, 2.0f)); break;
            case BossState.Phase2Transition: StartCoroutine(Phase2TransitionRoutine()); break;
            case BossState.Phase2Attack: StartCoroutine(SpreadRoutine(5, 40f, 0.5f, 1.4f)); break;
            case BossState.Phase2SlashAttack: StartCoroutine(DashSlashRoutine()); break;
            case BossState.UltimateAttack: StartCoroutine(UltimateAttackRoutine()); break;
            case BossState.SnipeAttack: StartCoroutine(SnipeRoutine()); break;
            case BossState.BurstAttack: StartCoroutine(BurstRoutine()); break;
            case BossState.Backstep: StartCoroutine(BackstepRoutine()); break;
            case BossState.Stagger: break;
            case BossState.Death: HandleDeath(); break;
        }
    }

    // ───────────── 選招 ─────────────

    private IEnumerator IdleRoutine()
    {
        FacePlayer();
        float wait = !firstAttackDone ? firstIdleDelay : (isPhase2 ? phase2IdleDelay : phase1IdleDelay);
        yield return new WaitForSeconds(wait);
        FacePlayer();

        // 開場第一招固定是扇形彈（讓玩家先認識黃色可彈的子彈）
        if (!firstAttackDone)
        {
            firstAttackDone = true;
            StartAttack(BossState.Phase1Attack);
            yield break;
        }

        float distance = DistanceToPlayer();
        if (distance < backstepTriggerDistance && Time.time >= nextBackstepTime && CanBackstep())
        {
            // 二階段被貼近時，一半機率直接砍回去
            if (isPhase2 && Random.value < 0.5f) StartAttack(BossState.Phase2SlashAttack);
            else TransitionToState(BossState.Backstep);
            yield break;
        }

        StartAttack(isPhase2 ? PickPhase2Attack(distance) : PickPhase1Attack());
    }

    private BossState PickPhase1Attack()
    {
        var options = new List<BossState> { BossState.Phase1Attack, BossState.SnipeAttack, BossState.BurstAttack };
        options.Remove(lastAttack);  // 不連續出同一招
        return options[Random.Range(0, options.Count)];
    }

    private BossState PickPhase2Attack(float distance)
    {
        // 玩家離很遠時比較常衝過去砍
        float slash = distance > 5f ? Mathf.Min(0.8f, slashChance + 0.2f) : slashChance;
        if (lastAttack != BossState.Phase2SlashAttack && Random.value < slash) return BossState.Phase2SlashAttack;

        var options = new List<BossState> { BossState.UltimateAttack, BossState.Phase2Attack, BossState.SnipeAttack };
        options.Remove(lastAttack);
        return options[Random.Range(0, options.Count)];
    }

    private void StartAttack(BossState attack)
    {
        lastAttack = attack;
        TransitionToState(attack);
    }

    // ───────────── 招式 ─────────────

    /// <summary>扇形彈（一階段 3 發、二階段 5 發）。</summary>
    private IEnumerator SpreadRoutine(int count, float spread, float parryChance, float recovery)
    {
        FacePlayer();
        yield return new WaitForSeconds(shootWindup);
        ShootSpreadBullets(count, spread, parryChance);
        yield return new WaitForSeconds(recovery);
        TransitionToState(BossState.Idle);
    }

    private IEnumerator Phase2TransitionRoutine()
    {
        Debug.Log("Boss 進入第二階段狂暴！");
        GameEvents.RaiseBossPhaseChanged(2);
        // 演出：閃紅
        float t = 0f;
        while (t < phase2TransitionTime)
        {
            t += Time.deltaTime;
            SetTint(Mathf.PingPong(t * 6f, 1f));
            yield return null;
        }
        SetTint(0f);
        isPhase2 = true;
        lastAttack = BossState.Phase2Attack;
        TransitionToState(BossState.Phase2Attack);
    }

    /// <summary>狙擊：紅線跟著玩家 → 停住閃爍 → 一發又快又大的子彈。</summary>
    private IEnumerator SnipeRoutine()
    {
        FacePlayer();
        SpriteRenderer line = CreateTelegraph("Snipe Aim Line", new Vector2(0f, 0.5f), aimLineColor, 3);
        Vector2 aim = AimAtPlayer();

        float t = 0f;
        while (t < snipeTrackTime)
        {
            t += Time.deltaTime;
            FacePlayer();
            aim = AimAtPlayer();
            DrawLine(line, aim, 0.05f, 1f);
            yield return null;
        }

        if (animationDriver != null) animationDriver.PlayClip("Shoot");
        t = 0f;
        while (t < snipeLockTime)
        {
            t += Time.deltaTime;
            bool on = Mathf.Repeat(t * 12f, 1f) < 0.6f;
            DrawLine(line, aim, 0.1f, on ? 1f : 0.25f);
            SetTint(on ? 0.6f : 0f);
            yield return null;
        }
        SetTint(0f);
        CleanupTelegraphs();

        BossBullet bullet = Fire(aim * snipeBulletSpeed, snipeDamage, snipeCanBeParried);
        if (bullet != null) bullet.transform.localScale = Vector3.one * snipeBulletScale;

        yield return new WaitForSeconds(snipeRecovery);
        TransitionToState(BossState.Idle);
    }

    /// <summary>連射：朝玩家連續射出幾發直線子彈，每發重新瞄準。</summary>
    private IEnumerator BurstRoutine()
    {
        FacePlayer();
        yield return new WaitForSeconds(shootWindup);
        for (int i = 0; i < burstCount; i++)
        {
            Fire(AimAtPlayer() * burstBulletSpeed, bulletDamage, Random.value < burstParryChance);
            if (i < burstCount - 1) yield return new WaitForSeconds(burstInterval);
        }
        yield return new WaitForSeconds(burstRecovery);
        TransitionToState(BossState.Idle);
    }

    /// <summary>後跳：往遠離玩家的方向跳開，落地後馬上出一招遠程。</summary>
    private IEnumerator BackstepRoutine()
    {
        nextBackstepTime = Time.time + backstepCooldown;
        FacePlayer();
        float away = -facing;
        Vector2 from = transform.position;
        Vector2 to = new Vector2(ClampX(from.x + away * backstepDistance), groundY);

        // 起跳前蹲一下（很短）
        SetTint(0.3f);
        yield return new WaitForSeconds(0.12f);
        SetTint(0f);
        yield return MoveOverTime(from, to, backstepDuration, backstepHeight);

        FacePlayer();
        StartAttack(isPhase2 ? BossState.SnipeAttack : (Random.value < 0.5f ? BossState.SnipeAttack : BossState.BurstAttack));
    }

    /// <summary>突進斬：閃紅＋地上紅框預告 → 衝到玩家面前 → 揮刀。</summary>
    private IEnumerator DashSlashRoutine()
    {
        FacePlayer();
        Vector2 from = transform.position;
        float targetX = player != null ? player.position.x - facing * slashStopDistance : from.x;
        // 不要往反方向退，也不要超過牆
        if ((targetX - from.x) * facing < 0f) targetX = from.x;
        targetX = ClampX(targetX);
        Vector2 to = new Vector2(targetX, groundY);

        // 預告：地上的紅框標出會被砍到的範圍
        SpriteRenderer mark = CreateTelegraph("Slash Ground Mark", new Vector2(0.5f, 0.5f), groundMarkColor, 4);
        mark.transform.position = new Vector3(targetX + facing * slashReach, groundY - feetOffset + 0.06f, 0f);
        mark.transform.localScale = new Vector3(slashHitRadius * 2f, 0.12f, 1f);

        float t = 0f;
        while (t < slashTelegraph)
        {
            t += Time.deltaTime;
            float pulse = Mathf.PingPong(t * 8f, 1f);
            SetTint(pulse);
            Color c = groundMarkColor; c.a *= 0.5f + 0.5f * pulse; mark.color = c;
            yield return null;
        }
        SetTint(0f);

        if (animationDriver != null) animationDriver.PlayClip("Slash");
        yield return MoveOverTime(from, to, slashDashDuration, 0f);
        // 動畫第 5～6 張是刀光，衝到之後稍等一下再判定
        yield return new WaitForSeconds(0.12f);
        CleanupTelegraphs();
        SlashHit();

        yield return new WaitForSeconds(slashRecovery);
        TransitionToState(BossState.Idle);
    }

    private void SlashHit()
    {
        if (player == null) return;
        Vector2 center = new Vector2(transform.position.x + facing * slashReach, transform.position.y);
        Collider2D[] overlaps = Physics2D.OverlapCircleAll(center, slashHitRadius, slashHitLayers);
        foreach (Collider2D col in overlaps)
        {
            if (col == null) continue;
            if (col.transform != player && !col.transform.IsChildOf(player)) continue;
            IDamageable target = player.GetComponent<IDamageable>();
            if (target == null) target = player.GetComponentInChildren<IDamageable>();
            if (target != null) target.TakeDamage(new DamageInfo(slashDamage, SlashSource().gameObject, slashCanBeParried));
            break;  // 玩家有好幾個碰撞框時也只打一次
        }
    }

    /// <summary>刀砍的攻擊來源（子物件，第一次砍的時候才建立）。照 Core/IParryable.cs 的規則，IParryable 放在攻擊物件上</summary>
    private BossSlashAttack SlashSource()
    {
        if (slashSource == null)
        {
            GameObject go = new GameObject("Slash Attack（刀砍的攻擊來源）");
            go.transform.SetParent(transform, false);
            slashSource = go.AddComponent<BossSlashAttack>();
            slashSource.Owner = this;
        }
        return slashSource;
    }

    private IEnumerator UltimateAttackRoutine()
    {
        FacePlayer();
        yield return new WaitForSeconds(shootWindup);
        for (int wave = 0; wave < 3; wave++)
        {
            ShootSpreadBullets(5, 60f, 0.3f);
            yield return new WaitForSeconds(0.4f);
        }
        yield return new WaitForSeconds(1.6f);
        TransitionToState(BossState.Idle);
    }

    // ───────────── 子彈 ─────────────

    private void ShootSpreadBullets(int bulletsPerShot, float spreadAngle, float parryableChance)
    {
        if (firePoint == null) return;
        Vector2 aim = AimAtPlayer();

        for (int i = 0; i < bulletsPerShot; i++)
        {
            float angle = bulletsPerShot > 1
                ? Mathf.Lerp(-spreadAngle / 2f, spreadAngle / 2f, i / (float)(bulletsPerShot - 1))
                : 0f;
            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * aim;
            Fire(dir * bulletSpeed, bulletDamage, Random.value < parryableChance);
        }
    }

    private BossBullet Fire(Vector2 velocity, float damage, bool parryable)
    {
        if (firePoint == null) return null;
        // 子彈掛在 Boss 的上一層（D 的關卡裡），不要掛在 Boss 身上，否則 Boss 移動時子彈會跟著動
        return BossBullet.Spawn(firePoint.position, velocity, damage, parryable, gameObject, this, transform.parent);
    }

    private Vector2 AimAtPlayer()
    {
        if (player == null || firePoint == null) return new Vector2(facing, 0f);
        Vector2 d = (Vector2)(player.position - firePoint.position);
        return d.sqrMagnitude > 0.0001f ? d.normalized : new Vector2(facing, 0f);
    }

    // ───────────── 受傷、硬直、死亡 ─────────────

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

    /// <summary>刀砍被彈刀時，由 BossSlashAttack 呼叫（slashCanBeParried 打勾才會發生）。</summary>
    public void OnSlashParried()
    {
        if (!slashCanBeParried || currentState != BossState.Phase2SlashAttack) return;
        TriggerStagger(slashParryStagger);
    }

    private void HandleDeath()
    {
        Debug.Log("Boss 擊敗！");
        SetTint(0f);
        GameEvents.RaiseBossDied();
        Destroy(gameObject, 1.5f);
    }

    // ───────────── 移動、面向、場地 ─────────────

    private void FacePlayer()
    {
        if (player != null)
        {
            float dx = player.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.1f) facing = Mathf.Sign(dx);
        }
        if (spriteRenderer != null) spriteRenderer.flipX = facing < 0f;  // 圖預設面向右
        if (firePoint != null)
            firePoint.position = transform.position + new Vector3(facing * firePointOffset.x, firePointOffset.y, 0f);
    }

    private float DistanceToPlayer()
    {
        return player != null ? Mathf.Abs(player.position.x - transform.position.x) : float.MaxValue;
    }

    private bool CanBackstep()
    {
        float x = transform.position.x;
        float target = ClampX(x - facing * backstepDistance);
        return Mathf.Abs(target - x) >= 1f;  // 背後已經貼牆就不跳
    }

    private IEnumerator MoveOverTime(Vector2 from, Vector2 to, float duration, float arcHeight)
    {
        float t = 0f;
        while (t < duration)
        {
            yield return new WaitForFixedUpdate();
            t += Time.fixedDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            float ease = 1f - (1f - k) * (1f - k);  // 一開始快、最後慢
            Vector2 p = Vector2.Lerp(from, to, ease);
            p.y += Mathf.Sin(k * Mathf.PI) * arcHeight;
            SetPosition(p);
        }
        SetPosition(to);
    }

    private void SetPosition(Vector2 p)
    {
        if (body != null) body.MovePosition(p);
        else transform.position = new Vector3(p.x, p.y, transform.position.z);
    }

    /// <summary>被打斷（硬直、死亡）時，如果在半空中就回到地上。</summary>
    private void LandOnGround()
    {
        if (!started || Mathf.Abs(transform.position.y - groundY) < 0.001f) return;
        Vector3 p = transform.position; p.y = groundY;
        transform.position = p;
        if (body != null) body.position = p;
    }

    private float ClampX(float x) => Mathf.Clamp(x, minX, maxX);

    /// <summary>往左右找牆（不是 trigger、不是玩家、不是自己的碰撞框），算出可以移動的範圍。</summary>
    private void FindArenaBounds()
    {
        float halfWidth = bodyCollider != null ? bodyCollider.bounds.extents.x : 0.5f;
        Vector2 origin = transform.position;
        minX = FindWall(origin, Vector2.left, origin.x - fallbackRange) + halfWidth + wallMargin;
        maxX = FindWall(origin, Vector2.right, origin.x + fallbackRange) - halfWidth - wallMargin;
        if (minX > maxX) { minX = maxX = origin.x; }
    }

    private float FindWall(Vector2 origin, Vector2 dir, float fallback)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, 40f);
        float best = fallback;
        float bestDistance = float.MaxValue;
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            Transform t = hit.collider.transform;
            if (t == transform || t.IsChildOf(transform)) continue;
            if (player != null && (t == player || t.IsChildOf(player))) continue;
            if (hit.distance < bestDistance) { bestDistance = hit.distance; best = hit.point.x; }
        }
        return best;
    }

    // ───────────── 預告用的圖形 ─────────────

    private void SetTint(float amount)
    {
        if (spriteRenderer != null) spriteRenderer.color = Color.Lerp(baseColor, telegraphTint, amount);
    }

    private SpriteRenderer CreateTelegraph(string objectName, Vector2 pivot, Color color, int sortingOrder)
    {
        // 1×1 單位的白色方塊，用縮放改成線或框
        if (lineSprite == null)
            lineSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0f, 0.5f), 4);
        if (centerSprite == null)
            centerSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(transform.parent, true);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        // 線從起點往一個方向延伸（pivot 在左邊），框以中心為準
        sr.sprite = pivot.x < 0.25f ? lineSprite : centerSprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        telegraphs.Add(go);
        return sr;
    }

    private void DrawLine(SpriteRenderer line, Vector2 dir, float thickness, float alpha)
    {
        if (line == null || firePoint == null) return;
        line.transform.position = firePoint.position;
        line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        line.transform.localScale = new Vector3(30f, thickness, 1f);
        Color c = aimLineColor; c.a *= alpha; line.color = c;
    }

    private void CleanupTelegraphs()
    {
        foreach (GameObject go in telegraphs) if (go != null) Destroy(go);
        telegraphs.Clear();
        SetTint(0f);
    }

    private void OnDestroy() => CleanupTelegraphs();

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + Vector3.right * (facing * slashReach), slashHitRadius);
    }
}
