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
    Backstep,
    // 2026-12-01 A 代加（C 同意）：二階段近戰
    QuickSlash,
    JumpSlam
}

/// <summary>
/// C 的 Boss。一階段：扇形彈、狙擊、連射，玩家太近會後跳；
/// 二階段以近戰為主（突進斬、近身快斬、跳砍），遠程（扇形彈、狙擊、彈幕）為輔、不會連續出。
/// 扇形彈、連射、彈幕往出招時面向的方向射，不追玩家（狙擊例外：紅線指哪裡就射哪裡）。
/// 刀砍出手前手上「一閃」：看到就按彈刀，剛好彈到（三招都是一閃後 parryCueLead 秒砍到）。
/// 受擊（硬直）動畫只在被彈開時播；刀砍沒被彈開時，收招停在「刀還伸在前面」那一格。
/// 黃色 = 可以彈（突進斬、近身快斬，跟黃色子彈一樣）；紅色 = 不能彈、要用衝刺躲開（跳砍，12-01 使用者改的）。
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
    [SerializeField] private Vector2 firePointOffset = new Vector2(0.66f, 0.42f);
    [Tooltip("射擊抬手後到發射的時間；發射位置對準瞄準格的掌心")]
    [SerializeField] private float shootWindup = 0.4f;
    [Tooltip("扇形彈、連射、彈幕要不要瞄準玩家。\n" +
             "關（預設）= 出招前轉向玩家，之後整招都往面向的方向水平射，不追玩家：玩家跳起來、繞到背後就打不到（12-01 使用者：轉到哪裡就射哪裡）。\n" +
             "開 = 每一波（連射是每一發）都重新瞄準玩家現在的位置（以前的做法）。\n" +
             "狙擊不受影響（紅線指哪裡就射哪裡）")]
    [SerializeField] private bool aimBulletsAtPlayer = false;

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
    [Tooltip("一階段：玩家比這個距離近時，Boss 會往後跳開")]
    [SerializeField] private float backstepTriggerDistance = 3f;
    [SerializeField] private float backstepDistance = 3.5f;
    [SerializeField] private float backstepDuration = 0.4f;
    [Tooltip("跳躍的高度")]
    [SerializeField] private float backstepHeight = 0.9f;
    [Tooltip("兩次後跳之間至少隔幾秒")]
    [SerializeField] private float backstepCooldown = 3f;

    [Header("刀砍共用（突進斬、近身快斬、跳砍）")]
    [Tooltip("突進斬、近身快斬能不能被彈刀。能彈：出手前手上閃黃光，彈開後 Boss 硬直。不能彈：閃紅光。跳砍另外看 jumpSlamCanBeParried")]
    [SerializeField] private bool slashCanBeParried = true;
    [Tooltip("刀砍被彈開後硬直幾秒")]
    [SerializeField] private float slashParryStagger = 1.5f;
    [Tooltip("手上「一閃」之後幾秒砍到（三招都一樣）。彈刀判定 0.2 秒，所以一閃後（這個值 − 0.2）～（這個值）秒之間按彈刀都算；" +
             "紅光（不能彈）時就是衝刺躲開的時機（衝刺無敵也是 0.2 秒）。老是太晚、被砍到 → 調大；老是太早按、揮空 → 調小")]
    [SerializeField] private float parryCueLead = 0.35f;
    [SerializeField] private LayerMask slashHitLayers = ~0;

    [Header("Phase 2 Dash Slash 突進斬")]
    [Tooltip("蓄力姿勢＋地上框維持幾秒才衝向玩家（手上一閃固定在砍到前 parryCueLead 秒，大約是快衝出去的時候）")]
    [SerializeField] private float slashTelegraph = 0.6f;
    [Tooltip("衝刺花的秒數")]
    [SerializeField] private float slashDashDuration = 0.22f;
    [Tooltip("衝到離玩家多遠停下")]
    [SerializeField] private float slashStopDistance = 1.3f;
    [Tooltip("衝到之後多久判定（配合動畫的刀光格）")]
    [SerializeField] private float slashHitDelay = 0.04f;
    [Tooltip("刀砍判定圓的中心：Boss 前方多遠")]
    [SerializeField] private float slashReach = 1.2f;
    [Tooltip("刀砍判定圓的半徑")]
    [SerializeField] private float slashHitRadius = 1.2f;
    [SerializeField] private float slashDamage = 25f;
    [SerializeField] private float slashRecovery = 0.8f;

    [Header("Phase 2 Quick Slash 近身快斬")]
    [Tooltip("二階段：玩家比這個距離近時，改選近身招式（近身快斬、跳砍、後跳接突進斬）")]
    [SerializeField] private float closeRange = 2.5f;
    [Tooltip("蓄力姿勢維持幾秒才舉刀（手上一閃固定在砍到前 parryCueLead 秒）")]
    [SerializeField] private float quickSlashTelegraph = 0.4f;
    [Tooltip("判定圓的中心：Boss 前方多遠")]
    [SerializeField] private float quickSlashReach = 1.0f;
    [Tooltip("判定圓的半徑")]
    [SerializeField] private float quickSlashRadius = 1.1f;
    [SerializeField] private float quickSlashDamage = 20f;
    [SerializeField] private float quickSlashRecovery = 0.6f;

    [Header("Phase 2 Jump Slam 跳砍")]
    [Tooltip("跳砍能不能被彈刀。12-01 使用者改成不能彈：手上閃紅光、地上框是紅的，要用衝刺躲開或跑出框外")]
    [SerializeField] private bool jumpSlamCanBeParried = false;
    [Tooltip("起跳前蹲下的秒數（地上的框已經出現在玩家腳下）。12-01 從 0.35 改快")]
    [SerializeField] private float jumpCrouchTime = 0.25f;
    [Tooltip("跳到玩家頭上花的秒數（跳的時候會一路追到玩家的位置，一路往上衝不減速停住）。12-01 從 0.4 → 0.25 → 0.18 改快")]
    [SerializeField] private float jumpRiseTime = 0.18f;
    [Tooltip("跳多高（Boss 中心比站著時高多少）")]
    [SerializeField] private float jumpHeight = 3f;
    [Tooltip("跳到頭上之後，在空中跟著玩家左右移動的秒數。0 = 不跟（12-01 使用者：在上面不用追蹤，直接快速往下打）")]
    [SerializeField] private float jumpTrackTime = 0f;
    [Tooltip("在頭上跟著玩家的最快速度（單位／秒）。比玩家跑得慢一點，一直跑可以甩開")]
    [SerializeField] private float jumpTrackSpeed = 7f;
    [Tooltip("跳到最高點後停多久才往下砸（12-01 使用者測試後定 0.1；0 = 不停，一到頂點直接砸）。" +
             "手上一閃固定在砸到前 parryCueLead 秒：整招加起來比 parryCueLead 長時，紅光會提早閃（起跳那一刻或還在蹲的時候）")]
    [SerializeField] private float jumpLockTime = 0.1f;
    [Tooltip("往下砸的秒數（越來越快）。12-01 從 0.12 改快")]
    [SerializeField] private float jumpDropTime = 0.08f;
    [Tooltip("落地判定圓的半徑（以落點為中心）")]
    [SerializeField] private float jumpSlamRadius = 1.4f;
    [SerializeField] private float jumpSlamDamage = 25f;
    [Tooltip("落地時鏡頭晃多大（0～1，用 D 的 CameraShake）")]
    [SerializeField, Range(0f, 1f)] private float jumpSlamShake = 0.5f;
    [Tooltip("落地後收招幾秒（玩家反擊的時間）")]
    [SerializeField] private float jumpSlamRecovery = 1.0f;
    [Tooltip("落地後停在「刀砍進地面」那一格幾秒，之後換成起身拔刀（整個收招還是 jumpSlamRecovery 秒）")]
    [SerializeField] private float jumpImpactHold = 0.45f;

    [Header("Phase 2 選招比例（相對大小，不用加起來剛好 1）。近戰為主：遠程招式不會連續出")]
    [Tooltip("玩家很近（closeRange 以內）：近身快斬")]
    [SerializeField] private float closeQuickSlashWeight = 0.6f;
    [Tooltip("玩家很近：後跳拉開，落地馬上突進斬衝回來（背後貼牆或冷卻中就不會選）")]
    [SerializeField] private float closeBackstepWeight = 0.15f;
    [Tooltip("玩家很近：跳砍")]
    [SerializeField] private float closeJumpSlamWeight = 0.25f;
    [Tooltip("玩家不近：突進斬")]
    [SerializeField] private float dashSlashWeight = 0.4f;
    [Tooltip("玩家不近：跳砍")]
    [SerializeField] private float jumpSlamWeight = 0.35f;
    [Tooltip("玩家不近：彈幕（3 波扇形）。剛出過遠程招式時不會選")]
    [SerializeField] private float ultimateWeight = 0.08f;
    [Tooltip("玩家不近：5 發扇形彈。剛出過遠程招式時不會選")]
    [SerializeField] private float phase2SpreadWeight = 0.09f;
    [Tooltip("玩家不近：狙擊。剛出過遠程招式時不會選")]
    [SerializeField] private float phase2SnipeWeight = 0.08f;

    [Header("Arena 場地")]
    [Tooltip("Boss 移動時跟左右牆保持的距離")]
    [SerializeField] private float wallMargin = 0.5f;
    [Tooltip("找不到牆時，Boss 最多離出生點多遠")]
    [SerializeField] private float fallbackRange = 8f;

    [Header("Telegraph 預告")]
    [Tooltip("全身閃的顏色（進二階段、狙擊瞄準、後跳起跳）")]
    [SerializeField] private Color telegraphTint = new Color(1f, 0.35f, 0.35f, 1f);
    [SerializeField] private Color aimLineColor = new Color(1f, 0.15f, 0.15f, 0.55f);
    [Tooltip("可以彈的刀砍（突進斬、近身快斬）：手上一閃、地上框的顏色（黃色 = 可以彈，跟黃色子彈一樣）")]
    [SerializeField] private Color parryableFlashColor = new Color(1f, 0.85f, 0.2f, 1f);
    [Tooltip("不能彈的刀砍（跳砍）：手上一閃、地上框的顏色（紅色 = 要躲）")]
    [SerializeField] private Color unparryableFlashColor = new Color(1f, 0.2f, 0.15f, 1f);
    [Tooltip("地上預告框平常的不透明度（一閃的那一刻會跟著亮一下）")]
    [SerializeField, Range(0f, 1f)] private float groundMarkAlpha = 0.3f;
    [Tooltip("手上一閃的大小（單位）。剛出現時是這個的 1.6 倍，外面的光環會擴散到 2 倍")]
    [SerializeField] private float flashSize = 1.1f;
    [Tooltip("手上一閃持續幾秒（一出現就最亮，之後縮小淡掉）")]
    [SerializeField] private float flashDuration = 0.25f;
    [Tooltip("蓄力姿勢（刀砍第 3 格）拳頭的位置：相對 Boss 中心，x 往面向那邊")]
    [SerializeField] private Vector2 windupHandOffset = new Vector2(0.35f, 0.28f);
    [Tooltip("跳砍第 4 格（空中、刀舉過頭）握刀的手的位置（12-01 在 scratchpad 放大量的）")]
    [SerializeField] private Vector2 jumpHandOffset = new Vector2(0.45f, 0.88f);
    [Tooltip("跳砍第 1 格（蹲）握刀的手的位置：紅光在還在蹲的時候閃，就閃在這裡（12-01 量的）")]
    [SerializeField] private Vector2 jumpCrouchHandOffset = new Vector2(-0.03f, -0.28f);

    // C 的刀砍動畫（Boss_Slash，每格 1/12 秒）各格的用途：突進斬、近身快斬用
    private const int SlashWindupFrame = 3;  // 蓄力，拳頭在前
    private const int SlashRaisedFrame = 4;  // 刀舉過頭
    private const int SlashFollowThroughFrame = 7;  // 砍完、刀還伸在前面：沒被彈開時收招停在這格（第 8 格彎腰縮成一團，很像受擊硬直，不用）
    private const float SlashFrameTime = 1f / 12f;

    // 跳砍動畫（Boss_JumpSlam，12-01 用 ChatGPT 生的 8 格，見 Boss/PROMPTS.md）各格的用途
    private const int JumpCrouchFrame = 1;    // 蹲低準備跳
    private const int JumpTakeoffFrame = 2;   // 蹬地起跳
    private const int JumpRisingFrame = 3;    // 空中、刀往上舉
    private const int JumpAirFrame = 4;       // 跳到最高、刀舉過頭（一閃在這格握刀的手上）
    private const int JumpSwingFrame = 5;     // 開始往下揮
    private const int JumpChopFrame = 6;      // 往下劈、直的刀光
    private const int JumpImpactFrame = 7;    // 落地、刀砍進地面
    private const int JumpRecoverFrame = 8;   // 起身、把刀拔出來
    private const float JumpSwingLead = 0.08f;  // 往下砸之前幾秒先換成第 5 格（舉刀蓄勢）

    private BossAnimatorController animationDriver;
    private Coroutine shotPose;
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
    private static Sprite centerSprite;  // pivot 在中心（地上的框）
    private static Sprite flashSprite;   // 手上閃光（程式畫的四角星光）
    private static Sprite ringSprite;    // 一閃外面往外擴散的光環
    private static Sprite softSprite;    // 中間最亮的柔光圓（跳砍落地的衝擊波）
    private const int FlashSortingOrder = 30;  // 一閃畫在玩家（10）、武器（12）前面，貼身時也看得到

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
        shotPose = null;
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
            case BossState.QuickSlash: StartCoroutine(QuickSlashRoutine()); break;
            case BossState.JumpSlam: StartCoroutine(JumpSlamRoutine()); break;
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
        ChooseNextAttack();
    }

    /// <summary>選下一招並開始。一階段射擊為主（被貼近就後跳）；二階段近戰為主。</summary>
    private void ChooseNextAttack()
    {
        FacePlayer();

        // 開場第一招固定是扇形彈（讓玩家先認識黃色可彈的子彈）
        if (!firstAttackDone)
        {
            firstAttackDone = true;
            StartAttack(BossState.Phase1Attack);
            return;
        }

        float distance = DistanceToPlayer();
        if (!isPhase2)
        {
            // 一階段是射手：被貼近就往後跳開
            if (distance < backstepTriggerDistance && Time.time >= nextBackstepTime && CanBackstep())
                TransitionToState(BossState.Backstep);
            else
                StartAttack(PickPhase1Attack());
            return;
        }

        BossState next = PickPhase2Attack(distance);
        if (next == BossState.Backstep) TransitionToState(BossState.Backstep);
        else StartAttack(next);
    }

    private BossState PickPhase1Attack()
    {
        var options = new List<BossState> { BossState.Phase1Attack, BossState.SnipeAttack, BossState.BurstAttack };
        options.Remove(lastAttack);  // 不連續出同一招
        return options[Random.Range(0, options.Count)];
    }

    /// <summary>
    /// 二階段近戰為主：玩家很近 → 近身快斬、跳砍、後跳接突進斬（全部是近戰）；
    /// 不近 → 約 3/4 是突進斬、跳砍，剩下是遠程，而且剛出過遠程就不會再出遠程。
    /// </summary>
    private BossState PickPhase2Attack(float distance)
    {
        var options = new List<BossState>();
        var weights = new List<float>();
        if (distance < closeRange)
        {
            AddOption(options, weights, BossState.QuickSlash, closeQuickSlashWeight);
            if (Time.time >= nextBackstepTime && CanBackstep())
                AddOption(options, weights, BossState.Backstep, closeBackstepWeight);
            AddOption(options, weights, BossState.JumpSlam, closeJumpSlamWeight);
        }
        else
        {
            AddOption(options, weights, BossState.Phase2SlashAttack, dashSlashWeight);
            AddOption(options, weights, BossState.JumpSlam, jumpSlamWeight);
            if (!IsRangedAttack(lastAttack))  // 遠程為輔：剛射過就換近戰
            {
                AddOption(options, weights, BossState.UltimateAttack, ultimateWeight);
                AddOption(options, weights, BossState.Phase2Attack, phase2SpreadWeight);
                AddOption(options, weights, BossState.SnipeAttack, phase2SnipeWeight);
            }
        }
        return WeightedPick(options, weights, BossState.Phase2SlashAttack);
    }

    private static bool IsRangedAttack(BossState state)
    {
        return state == BossState.Phase1Attack || state == BossState.Phase2Attack || state == BossState.UltimateAttack ||
               state == BossState.SnipeAttack || state == BossState.BurstAttack;
    }

    private void AddOption(List<BossState> options, List<float> weights, BossState state, float weight)
    {
        if (weight <= 0f || state == lastAttack) return;  // 不連續出同一招
        options.Add(state);
        weights.Add(weight);
    }

    private static BossState WeightedPick(List<BossState> options, List<float> weights, BossState fallback)
    {
        float total = 0f;
        foreach (float w in weights) total += w;
        if (options.Count == 0 || total <= 0f) return fallback;
        float r = Random.value * total;
        for (int i = 0; i < options.Count; i++)
        {
            r -= weights[i];
            if (r <= 0f) return options[i];
        }
        return options[options.Count - 1];
    }

    private void StartAttack(BossState attack)
    {
        lastAttack = attack;
        TransitionToState(attack);
    }

    /// <summary>測試用（Test_A 按 3 叫 Boss 馬上跳砍）：馬上出某一招。進二階段的演出中、死亡時不理會。</summary>
    public void ForceAttack(BossState attack)
    {
        if (currentState == BossState.Phase2Transition || currentState == BossState.Death) return;
        StartAttack(attack);
    }

    // ───────────── 遠程招式 ─────────────

    // These poses run alongside the existing bullet timers. Changing state cancels them with the attack.
    private IEnumerator AimPose()
    {
        animationDriver.HoldFrame("Shoot", 1);
        yield return new WaitForSeconds(.055f);
        animationDriver.HoldFrame("Shoot", 2);
        yield return new WaitForSeconds(.075f);
        animationDriver.HoldFrame("Shoot", 3);
        yield return new WaitForSeconds(.055f);
        animationDriver.HoldFrame("Shoot", 4); // Palm extended: wait for the gameplay firing event.
    }

    private IEnumerator RecoilPose(bool last)
    {
        animationDriver.HoldFrame("Shoot", 5);
        yield return new WaitForSeconds(.05f); // Shoulder and knees absorb the kick.
        animationDriver.HoldFrame("Shoot", 6); // Chest returns before the trailing scarf settles.
        yield return new WaitForSeconds(last ? .085f : .055f);
        if (!last) { animationDriver.HoldFrame("Shoot", 4); yield break; }
        animationDriver.HoldFrame("Shoot", 7);
        yield return new WaitForSeconds(.075f);
        for (int frame = 8; frame <= 10; frame++)
        {
            animationDriver.HoldFrame("Shoot", frame);
            yield return new WaitForSeconds(SlashFrameTime);
        }
        animationDriver.PlayClip("Idle");
    }

    private void SetShotPose(IEnumerator pose)
    {
        if (animationDriver == null) return;
        if (shotPose != null) StopCoroutine(shotPose);
        shotPose = StartCoroutine(pose);
    }

    /// <summary>扇形彈（一階段 3 發、二階段 5 發）。出招前轉向玩家，之後往面向的方向射（見 BulletAim）。</summary>
    private IEnumerator SpreadRoutine(int count, float spread, float parryChance, float recovery)
    {
        FacePlayer();
        SetShotPose(AimPose());
        yield return new WaitForSeconds(shootWindup);
        ShootSpreadBullets(count, spread, parryChance);
        SetShotPose(RecoilPose(true));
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

        SetShotPose(AimPose());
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
        SetShotPose(RecoilPose(true));
        if (bullet != null) bullet.transform.localScale = Vector3.one * snipeBulletScale;

        yield return new WaitForSeconds(snipeRecovery);
        TransitionToState(BossState.Idle);
    }

    /// <summary>連射：出招前轉向玩家，之後往面向的方向連續射出幾發直線子彈（不追玩家，見 BulletAim）。</summary>
    private IEnumerator BurstRoutine()
    {
        FacePlayer();
        SetShotPose(AimPose());
        yield return new WaitForSeconds(shootWindup);
        for (int i = 0; i < burstCount; i++)
        {
            Fire(BulletAim() * burstBulletSpeed, bulletDamage, Random.value < burstParryChance);
            SetShotPose(RecoilPose(i == burstCount - 1));
            if (i < burstCount - 1) yield return new WaitForSeconds(burstInterval);
        }
        yield return new WaitForSeconds(burstRecovery);
        TransitionToState(BossState.Idle);
    }

    /// <summary>後跳：往遠離玩家的方向跳開。一階段落地後馬上出一招遠程；二階段落地後馬上突進斬衝回來。</summary>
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
        if (isPhase2) StartAttack(BossState.Phase2SlashAttack);  // 二階段近戰為主：拉開之後衝回來砍
        else StartAttack(Random.value < 0.5f ? BossState.SnipeAttack : BossState.BurstAttack);
    }

    /// <summary>彈幕：3 波 5 發扇形。出招前轉向玩家，3 波都往同一個方向射，中間不會轉身追玩家（見 BulletAim）。</summary>
    private IEnumerator UltimateAttackRoutine()
    {
        FacePlayer();
        SetShotPose(AimPose());
        yield return new WaitForSeconds(shootWindup);
        for (int wave = 0; wave < 3; wave++)
        {
            ShootSpreadBullets(5, 60f, 0.3f);
            SetShotPose(RecoilPose(wave == 2));
            yield return new WaitForSeconds(0.4f);
        }
        yield return new WaitForSeconds(1.6f);
        TransitionToState(BossState.Idle);
    }

    // ───────────── 刀砍（二階段）─────────────

    // 三招刀砍的時間表都是：先決定「什麼時候砍到」（hitTime），一閃固定在那之前 parryCueLead 秒，
    // 所以「看到一閃就按彈刀」三招都對得上。

    /// <summary>突進斬：蓄力姿勢＋地上框 → 手上一閃 → 衝到玩家面前 → 揮刀 → 收招（停在刀還伸在前面那格，見 SlashRecovery）。</summary>
    private IEnumerator DashSlashRoutine()
    {
        FacePlayer();
        HoldSlashFrame(SlashWindupFrame);
        Vector2 from = transform.position;
        float targetX = player != null ? player.position.x - facing * slashStopDistance : from.x;
        // 不要往反方向退，也不要超過牆
        if ((targetX - from.x) * facing < 0f) targetX = from.x;
        targetX = ClampX(targetX);
        Vector2 to = new Vector2(targetX, groundY);

        float dashToHit = slashDashDuration + slashHitDelay;  // 開始衝 → 砍到
        float hitTime = Time.time + Mathf.Max(slashTelegraph + dashToHit, parryCueLead);
        float cueTime = hitTime - parryCueLead;
        StartCoroutine(ParryCueAt(cueTime, windupHandOffset, slashCanBeParried));

        // 預告：地上的框標出會被砍到的範圍
        SpriteRenderer mark = CreateGroundMark(targetX + facing * slashReach, slashHitRadius * 2f, slashCanBeParried);
        while (Time.time < hitTime - dashToHit)
        {
            UpdateGroundMark(mark, cueTime, slashCanBeParried);
            yield return null;
        }

        float swingStart = Time.time;
        PlaySlashFrom(SlashWindupFrame);  // 衝刺時：第 3、4 格 → 衝到時大約是第 5 格（刀光）
        yield return MoveOverTime(from, to, slashDashDuration, 0f);
        while (Time.time < hitTime)
        {
            UpdateGroundMark(mark, cueTime, slashCanBeParried);
            yield return null;
        }
        CleanupTelegraphs();
        SlashHitAt(new Vector2(targetX + facing * slashReach, groundY), slashHitRadius, slashDamage, slashCanBeParried);
        if (currentState != BossState.Phase2SlashAttack) yield break;  // 被彈開了：已經在硬直、播受擊動畫，下面都不做

        yield return SlashRecovery(swingStart, SlashWindupFrame, slashRecovery);
        TransitionToState(BossState.Idle);
    }

    /// <summary>近身快斬：蓄力姿勢 → 手上一閃 → 舉刀、原地砍一刀（不衝刺）→ 收招（停在刀還伸在前面那格，見 SlashRecovery）。</summary>
    private IEnumerator QuickSlashRoutine()
    {
        FacePlayer();
        HoldSlashFrame(SlashWindupFrame);
        const float swingToHit = SlashFrameTime + 0.02f;  // 第 4 格（刀舉過頭）播完、第 5 格（刀光）剛出現時砍到
        float hitTime = Time.time + Mathf.Max(quickSlashTelegraph + swingToHit, parryCueLead);
        StartCoroutine(ParryCueAt(hitTime - parryCueLead, windupHandOffset, slashCanBeParried));
        while (Time.time < hitTime - swingToHit) yield return null;

        float swingStart = Time.time;
        PlaySlashFrom(SlashRaisedFrame);
        while (Time.time < hitTime) yield return null;
        Vector2 here = new Vector2(transform.position.x, groundY);
        SlashHitAt(here + Vector2.right * (facing * quickSlashReach), quickSlashRadius, quickSlashDamage, slashCanBeParried);
        if (currentState != BossState.QuickSlash) yield break;  // 被彈開了：已經在硬直、播受擊動畫，下面都不做

        yield return SlashRecovery(swingStart, SlashRaisedFrame, quickSlashRecovery);
        CleanupTelegraphs();
        TransitionToState(BossState.Idle);
    }

    /// <summary>
    /// 突進斬、近身快斬沒被彈開時的收招：刀砍動畫播到第 7 格（砍完、刀還伸在前面）就停在那格，recovery 秒後結束。
    /// 不播第 8 格：那格彎腰縮成一團，跟受擊硬直的圖很像，看起來像 Boss 被打到
    /// （12-01 使用者：沒彈反成功就不要用受擊動畫）。被彈開時才播硬直（受擊）動畫，見 OnSlashParried。
    /// swingStart = 呼叫 PlaySlashFrom(fromFrame) 的時間。
    /// </summary>
    private IEnumerator SlashRecovery(float swingStart, int fromFrame, float recovery)
    {
        float end = Time.time + recovery;
        // PlayFrom 從 fromFrame 的正中間開始播、每格 1/12 秒 → 第 7 格在 (6.5 − fromFrame) 格的時間之後出現
        float holdAt = swingStart + (SlashFollowThroughFrame - 0.5f - fromFrame) * SlashFrameTime;
        while (Time.time < holdAt && Time.time < end) yield return null;
        HoldSlashFrame(SlashFollowThroughFrame);
        while (Time.time < end) yield return null;
    }

    /// <summary>
    /// 跳砍（12-01 新動畫 Boss_JumpSlam，8 格）：蹲 → 跳到玩家頭上 → 在空中跟著玩家 → 停住、手上一閃 →
    /// 舉刀蓄勢 → 往下劈（直的刀光）→ 落地刀砍進地面＋衝擊波 → 起身拔刀。
    /// </summary>
    private IEnumerator JumpSlamRoutine()
    {
        FacePlayer();
        HoldJumpFrame(JumpCrouchFrame);
        float startX = transform.position.x;
        float apexY = groundY + jumpHeight;
        float x = startX;
        float targetX = ClampX(PlayerX(startX));
        SpriteRenderer mark = CreateGroundMark(targetX, jumpSlamRadius * 2f, jumpSlamCanBeParried);

        // 一開始就決定什麼時候砸到地上（蹲＋跳上去＋頭上跟著＋停住＋往下砸），一閃固定在那之前 parryCueLead 秒。
        // 12-01 使用者：「在上面不用追蹤，直接快速往下打」「空中還是像停了一下」→ 預設空中不跟、不停；
        // 空中只有約 0.26 秒、不夠 parryCueLead，所以紅光提早到還在蹲的時候閃（閃在蹲姿握刀的手上）
        float takeoffTime = Time.time + jumpCrouchTime;
        float hitTime = Time.time + Mathf.Max(jumpCrouchTime + jumpRiseTime + jumpTrackTime + jumpLockTime + jumpDropTime, parryCueLead);
        float cueTime = hitTime - parryCueLead;
        StartCoroutine(ParryCueAt(cueTime, cueTime < takeoffTime ? jumpCrouchHandOffset : jumpHandOffset, jumpSlamCanBeParried));

        // 1. 蹲（第 1 格）：地上的框已經跟著玩家
        float t = 0f;
        while (t < jumpCrouchTime)
        {
            t += Time.deltaTime;
            targetX = ClampX(PlayerX(targetX));
            MoveGroundMark(mark, targetX);
            UpdateGroundMark(mark, cueTime, jumpSlamCanBeParried);
            yield return null;
        }

        // 2. 起跳：往上衝到玩家頭上，x 一路追著玩家（第 2 格蹬地 → 第 3 格刀往上舉 → 第 4 格刀舉過頭）。
        //    空中不跟也不停的時候（預設），快到頂點就換成開始揮刀（第 5 格），一到頂點直接往下劈
        bool straightDown = jumpTrackTime + jumpLockTime < 0.01f;
        bool swung = false;
        HoldJumpFrame(JumpTakeoffFrame);
        int riseFrame = JumpTakeoffFrame;
        t = 0f;
        while (t < jumpRiseTime)
        {
            yield return new WaitForFixedUpdate();
            t += Time.fixedDeltaTime;
            float k = Mathf.Clamp01(t / jumpRiseTime);
            int frame = k < 0.3f ? JumpTakeoffFrame : (k < 0.6f ? JumpRisingFrame : (straightDown && k >= 0.85f ? JumpSwingFrame : JumpAirFrame));
            if (frame != riseFrame) { riseFrame = frame; HoldJumpFrame(frame); }
            if (frame == JumpSwingFrame) swung = true;
            // 一路往上衝：到頂點時還有一半的速度，不會像減速停住（以前是越接近頂點越慢、到頂點速度 0）
            float ease = k * (1.3f - 0.3f * k);
            targetX = ClampX(PlayerX(targetX));
            x = Mathf.Lerp(startX, targetX, ease);
            SetPosition(new Vector2(x, Mathf.Lerp(groundY, apexY, ease)));
            FacePlayerFrom(x);
            MoveGroundMark(mark, x);
            UpdateGroundMark(mark, cueTime, jumpSlamCanBeParried);
        }

        // 3. 在頭上跟著玩家（第 4 格刀舉過頭；jumpTrackTime 0 = 不跟，預設不跟）
        if (jumpTrackTime > 0f) { HoldJumpFrame(JumpAirFrame); swung = false; }
        t = 0f;
        while (t < jumpTrackTime)
        {
            yield return new WaitForFixedUpdate();
            t += Time.fixedDeltaTime;
            x = Mathf.MoveTowards(x, ClampX(PlayerX(x)), jumpTrackSpeed * Time.fixedDeltaTime);
            SetPosition(new Vector2(x, apexY));
            FacePlayerFrom(x);
            MoveGroundMark(mark, x);
            UpdateGroundMark(mark, cueTime, jumpSlamCanBeParried);
        }

        // 4. 停住（預設 0 秒 = 不停）：不再跟著玩家；往下砸之前一點點換成開始揮刀（第 5 格）
        while (Time.time < hitTime - jumpDropTime)
        {
            if (!swung && Time.time >= hitTime - jumpDropTime - JumpSwingLead)
            {
                swung = true;
                HoldJumpFrame(JumpSwingFrame);
            }
            UpdateGroundMark(mark, cueTime, jumpSlamCanBeParried);
            yield return null;
        }

        // 5. 往下劈（第 6 格，直的刀光）
        HoldJumpFrame(JumpChopFrame);
        t = 0f;
        while (t < jumpDropTime)
        {
            yield return new WaitForFixedUpdate();
            t += Time.fixedDeltaTime;
            float k = Mathf.Clamp01(t / jumpDropTime);
            // 一開始就帶著速度往下、越掉越快（以前從速度 0 開始加速，頂點會像停一下）
            SetPosition(new Vector2(x, Mathf.Lerp(apexY, groundY, k * (0.4f + 0.6f * k))));
            UpdateGroundMark(mark, cueTime, jumpSlamCanBeParried);
        }
        SetPosition(new Vector2(x, groundY));
        while (Time.time < hitTime) yield return null;

        // 6. 落地：刀砍進地面（第 7 格）＋判定、鏡頭震動、衝擊波 → 起身拔刀（第 8 格）
        CleanupTelegraphs();
        HoldJumpFrame(JumpImpactFrame);
        CameraShake.Shake(jumpSlamShake);
        StartCoroutine(SlamShockwave(x));
        SlashHitAt(new Vector2(x, groundY), jumpSlamRadius, jumpSlamDamage, jumpSlamCanBeParried);

        yield return new WaitForSeconds(jumpImpactHold);
        HoldJumpFrame(JumpRecoverFrame);
        yield return new WaitForSeconds(Mathf.Max(0f, jumpSlamRecovery - jumpImpactHold));
        TransitionToState(BossState.Idle);
    }

    /// <summary>在 center 半徑 radius 內打玩家一下（傷害來源是 BossSlashAttack；parryable = 這一刀能不能被彈）。</summary>
    private void SlashHitAt(Vector2 center, float radius, float damage, bool parryable)
    {
        if (player == null) return;
        Collider2D[] overlaps = Physics2D.OverlapCircleAll(center, radius, slashHitLayers);
        foreach (Collider2D col in overlaps)
        {
            if (col == null) continue;
            if (col.transform != player && !col.transform.IsChildOf(player)) continue;
            IDamageable target = player.GetComponent<IDamageable>();
            if (target == null) target = player.GetComponentInChildren<IDamageable>();
            if (target != null) target.TakeDamage(new DamageInfo(damage, SlashSource().gameObject, parryable));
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

    private void HoldSlashFrame(int frame)
    {
        if (animationDriver != null) animationDriver.HoldFrame("Slash", frame);
    }

    private void PlaySlashFrom(int frame)
    {
        if (animationDriver != null) animationDriver.PlayFrom("Slash", frame);
    }

    private void HoldJumpFrame(int frame)
    {
        if (animationDriver != null) animationDriver.HoldFrame("JumpSlam", frame);
    }

    // ───────────── 子彈 ─────────────

    private void ShootSpreadBullets(int bulletsPerShot, float spreadAngle, float parryableChance)
    {
        if (firePoint == null) return;
        Vector2 aim = BulletAim();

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

    /// <summary>
    /// 扇形彈、連射、彈幕的方向（扇形以這個方向為中心張開）。
    /// 預設往面向的方向水平射、不追玩家；面向只在出招一開始 FacePlayer() 轉一次，整招中間不會再轉。
    /// aimBulletsAtPlayer 打勾才改回瞄準玩家。
    /// </summary>
    private Vector2 BulletAim() => aimBulletsAtPlayer ? AimAtPlayer() : new Vector2(facing, 0f);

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
        // 二階段硬直完馬上照選招比例出招。以前固定放 5 發扇形彈：一直把子彈彈回去時，
        // Boss 就是「硬直 → 射 → 又被彈回來 → 硬直 → 射」，幾乎不近戰（12-01 使用者回報近戰太少）
        if (isPhase2) ChooseNextAttack();
        else TransitionToState(BossState.Idle);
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

    /// <summary>刀砍被彈刀時，由 BossSlashAttack 呼叫（那一招能彈時才會發生）。</summary>
    public void OnSlashParried()
    {
        bool parryable = currentState == BossState.JumpSlam ? jumpSlamCanBeParried : slashCanBeParried;
        if (!parryable || !IsSwordAttack(currentState)) return;
        TriggerStagger(slashParryStagger);
    }

    private static bool IsSwordAttack(BossState state)
    {
        return state == BossState.Phase2SlashAttack || state == BossState.QuickSlash || state == BossState.JumpSlam;
    }

    private void HandleDeath()
    {
        Debug.Log("Boss 擊敗！");
        SetTint(0f);
        GameEvents.RaiseBossDied();
        Destroy(gameObject, 1.5f);
    }

    // ───────────── 移動、面向、場地 ─────────────

    private void FacePlayer() => FacePlayerFrom(transform.position.x);

    /// <summary>面向玩家。跳在空中時 transform 會比實際位置慢一格（插值），所以可以直接給現在的 x。</summary>
    private void FacePlayerFrom(float x)
    {
        if (player != null)
        {
            float dx = player.position.x - x;
            if (Mathf.Abs(dx) > 0.1f) facing = Mathf.Sign(dx);
        }
        if (spriteRenderer != null) spriteRenderer.flipX = facing < 0f;  // 圖預設面向右
        if (firePoint != null)
            firePoint.position = transform.position + new Vector3(facing * firePointOffset.x, firePointOffset.y, 0f);
    }

    private float PlayerX(float fallback) => player != null ? player.position.x : fallback;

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
            // 會受傷的東西不是牆（Test_A 的靶子是實心碰撞框，會擋住 Boss 跳砍）
            if (hit.collider.GetComponentInParent<IDamageable>() != null) continue;
            if (hit.distance < bestDistance) { bestDistance = hit.distance; best = hit.point.x; }
        }
        return best;
    }

    // ───────────── 預告用的圖形 ─────────────

    private void SetTint(float amount)
    {
        if (spriteRenderer != null) spriteRenderer.color = Color.Lerp(baseColor, telegraphTint, amount);
    }

    /// <summary>刀砍預告（手上一閃、地上框）的顏色：可以彈 = 黃、不能彈 = 紅</summary>
    private Color CueColor(bool parryable) => parryable ? parryableFlashColor : unparryableFlashColor;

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

    /// <summary>地上的預告框（貼在 Boss 腳底的高度）。可以彈 = 黃、不能彈 = 紅</summary>
    private SpriteRenderer CreateGroundMark(float centerX, float width, bool parryable)
    {
        SpriteRenderer mark = CreateTelegraph("Slash Ground Mark", new Vector2(0.5f, 0.5f), WithAlpha(CueColor(parryable), groundMarkAlpha), 4);
        mark.transform.position = new Vector3(centerX, groundY - feetOffset + 0.06f, 0f);
        mark.transform.localScale = new Vector3(width, 0.12f, 1f);
        return mark;
    }

    private static void MoveGroundMark(SpriteRenderer mark, float centerX)
    {
        if (mark == null) return;
        Vector3 p = mark.transform.position;
        p.x = centerX;
        mark.transform.position = p;
    }

    /// <summary>
    /// 地上的框：平常淡淡的（不閃，免得跟手上的一閃搞混）；一閃的那一刻跟著亮一下，0.25 秒內淡回去。
    /// </summary>
    private void UpdateGroundMark(SpriteRenderer mark, float cueTime, bool parryable)
    {
        if (mark == null) return;
        float since = Time.time - cueTime;
        float flash = since >= 0f ? Mathf.Clamp01(1f - since / 0.25f) : 0f;
        mark.color = WithAlpha(CueColor(parryable), Mathf.Lerp(groundMarkAlpha, 0.95f, flash));
    }

    /// <summary>等到 cueTime 再一閃（呼叫的招式負責在 cueTime 之後剛好 parryCueLead 秒砍到）。</summary>
    private IEnumerator ParryCueAt(float cueTime, Vector2 handOffset, bool parryable)
    {
        while (Time.time < cueTime) yield return null;
        yield return HandFlash(handOffset, parryable);
    }

    /// <summary>
    /// 手上「一閃」（參考絕區零）：一出現就最大最亮（白色中心＋星光），外面一圈光環往外擴散，之後縮小淡掉。
    /// 可以彈 = 黃光（看到就按彈刀）、不能彈 = 紅光（看到就衝刺躲開）。一招只閃一次。
    /// handOffset 是手相對 Boss 中心的位置（x 往面向那邊），跟著 Boss 移動。
    /// </summary>
    private IEnumerator HandFlash(Vector2 handOffset, bool parryable)
    {
        if (flashSprite == null) flashSprite = CreateFlashSprite();
        if (ringSprite == null) ringSprite = CreateRoundSprite(true);
        GameObject root = new GameObject("Parry Cue（一閃）");
        root.transform.SetParent(transform.parent, true);
        telegraphs.Add(root);
        SpriteRenderer ring = AddFlashLayer(root, "Ring", ringSprite, FlashSortingOrder);
        SpriteRenderer star = AddFlashLayer(root, "Star", flashSprite, FlashSortingOrder + 1);
        SpriteRenderer core = AddFlashLayer(root, "Core", flashSprite, FlashSortingOrder + 2);  // 白色的中心，看起來更亮
        Color color = CueColor(parryable);

        float t = 0f;
        while (root != null && t < flashDuration)
        {
            float k = t / flashDuration;
            float alpha = k < 0.3f ? 1f : 1f - (k - 0.3f) / 0.7f;              // 前 3 成維持最亮
            float starSize = flashSize * (0.5f + 1.1f * (1f - k) * (1f - k));  // 1.6 倍 → 0.5 倍，一開始縮最快
            root.transform.position = transform.position + new Vector3(facing * handOffset.x, handOffset.y, 0f);
            star.transform.localScale = Vector3.one * starSize;
            star.transform.localRotation = Quaternion.Euler(0f, 0f, 25f * k);
            core.transform.localScale = Vector3.one * (starSize * 0.45f);
            core.transform.localRotation = star.transform.localRotation;
            ring.transform.localScale = Vector3.one * (flashSize * Mathf.Lerp(0.5f, 2f, Mathf.Sqrt(k)));
            star.color = WithAlpha(color, alpha);
            core.color = new Color(1f, 1f, 1f, alpha);
            ring.color = WithAlpha(color, alpha * 0.8f);
            yield return null;
            t += Time.deltaTime;
        }
        if (root != null)
        {
            telegraphs.Remove(root);
            Destroy(root);
        }
    }

    private static SpriteRenderer AddFlashLayer(GameObject root, string layerName, Sprite sprite, int sortingOrder)
    {
        GameObject go = new GameObject(layerName);
        go.transform.SetParent(root.transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    private static Color WithAlpha(Color c, float alpha)
    {
        c.a = alpha;
        return c;
    }

    /// <summary>跳砍落地：地上往左右散開的衝擊波（壓扁的柔光圓，0.3 秒淡掉）。</summary>
    private IEnumerator SlamShockwave(float x)
    {
        if (softSprite == null) softSprite = CreateRoundSprite(false);
        GameObject go = new GameObject("Slam Shockwave（落地衝擊波）");
        go.transform.SetParent(transform.parent, true);
        go.transform.position = new Vector3(x, groundY - feetOffset + 0.05f, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = softSprite;
        sr.sortingOrder = (spriteRenderer != null ? spriteRenderer.sortingOrder : 5) + 1;  // 畫在 Boss 腳前面
        telegraphs.Add(go);

        const float duration = 0.3f;
        float t = 0f;
        while (go != null && t < duration)
        {
            float k = t / duration;
            float ease = 1f - (1f - k) * (1f - k);
            go.transform.localScale = new Vector3(Mathf.Lerp(1f, jumpSlamRadius * 3f, ease), Mathf.Lerp(0.6f, 0.2f, ease), 1f);
            sr.color = new Color(1f, 0.93f, 0.8f, 0.9f * (1f - k));  // 偏暖的白色（塵土）
            yield return null;
            t += Time.deltaTime;
        }
        if (go != null)
        {
            telegraphs.Remove(go);
            Destroy(go);
        }
    }

    /// <summary>程式畫一張 64×64 的四角星光（白色，顏色由 SpriteRenderer.color 決定）。不用另外放圖檔。</summary>
    private static Sprite CreateFlashSprite()
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];
        float c = (size - 1) / 2f;
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float dx = (px - c) / c, dy = (py - c) / c;  // -1 ～ 1
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float glow = Mathf.Clamp01(1f - r); glow *= glow;   // 圓形光暈
                float core = Mathf.Exp(-r * r * 40f);                // 很亮的中心
                float rays = Mathf.Exp(-Mathf.Abs(dx) * 18f) * Mathf.Clamp01(1f - Mathf.Abs(dy))   // 直的光芒
                           + Mathf.Exp(-Mathf.Abs(dy) * 18f) * Mathf.Clamp01(1f - Mathf.Abs(dx)); // 橫的光芒
                float a = Mathf.Clamp01(core + rays * 0.9f + glow * 0.5f);
                pixels[py * size + px] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    /// <summary>程式畫 64×64 的白色圓形圖（顏色由 SpriteRenderer.color 決定）：ring = true 是一圈光環，false 是中間最亮的柔光圓。</summary>
    private static Sprite CreateRoundSprite(bool ring)
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];
        float c = (size - 1) / 2f;
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float dx = (px - c) / c, dy = (py - c) / c;  // -1 ～ 1
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a;
                if (ring)
                {
                    float d = (r - 0.8f) / 0.1f;  // 半徑 0.8 的一圈，邊緣柔和
                    a = Mathf.Exp(-d * d);
                }
                else
                {
                    a = Mathf.Clamp01(1f - r);
                    a *= a;
                }
                pixels[py * size + px] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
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
        // 選取 Boss 時在 Scene 視窗畫出刀砍範圍：黃 = 突進斬、橘 = 近身快斬、紅 = 跳砍
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + Vector3.right * (facing * slashReach), slashHitRadius);
        Gizmos.color = new Color(1f, 0.6f, 0f);
        Gizmos.DrawWireSphere(transform.position + Vector3.right * (facing * quickSlashReach), quickSlashRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, jumpSlamRadius);
    }
}
