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
    JumpSlam,
    DuelOpening,
    DuelAftercut,
    Archfall,
    RisingCut,
    SilverThread,
    // 2026-12-13 A 加：一階段被逼到邊緣時的脫身招式（BossController.Escape.cs）
    VaultShot,
    BlastJump
}

/// <summary>
/// C 的 Boss。一階段：扇形彈、雷射（原本的狙擊，12-04 改）、連射，玩家太近會後跳，
/// 被逼到邊緣跳不開時翻過玩家（翻身倒射、裂地騰躍＋投技，12-13／12-14 A，BossController.Escape.cs；裂地騰躍平常也會出）；
/// 二階段半血時拔劍，以兩次雷衝和一次裂痕引爆開場，收招後持刀待機。
/// 之後 D 的招（上挑斬 ↔ 拱門落劍，血 25% 以下加銀線）和 A 12-01 的舊招（突進斬、近身快斬、跳砍、
/// 後跳接突進斬、5 發扇形、彈幕、狙擊）混著出，比例看 legacyAttackChance（12-03 使用者：舊招直接加回去）。
/// 扇形彈、連射、彈幕往出招時面向的方向射，不追玩家（雷射例外：紅線一直跟著玩家，開火前一刻才停）。
/// 難度（12-04，BossDifficulty）：越難招式之間的空檔、收招越短；二階段近戰砍完有機會馬上接彈幕（TryFollowUp）。
/// 刀砍出手前手上「一閃」：看到就按彈刀，剛好彈到（三招都是一閃後 parryCueLead 秒砍到）。
/// 受擊（硬直）動畫只在被彈開時播；刀砍沒被彈開時，收招停在「刀還伸在前面」那一格。
/// 黃色 = 可以彈（突進斬、近身快斬，跟黃色子彈一樣）；紅色 = 不能彈、要用衝刺躲開（跳砍，12-01 使用者改的）。
/// 所有移動都在協程裡做，StopAllCoroutines() 會讓 Boss 停在原地（D 的自動測試會用到）。
/// 注意：Boss 本體不要實作 IParryable（A 的箭會把有 IParryable 的東西當子彈穿過），
/// 刀砍的彈刀由子物件 BossSlashAttack 處理。
/// </summary>
public partial class BossController : MonoBehaviour, IDamageable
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
    [Tooltip("二階段的持刀待機時間，也用於開場兩次衝斬之間")]
    [SerializeField] private float phase2IdleDelay = 0.6f;

    [Header("Difficulty 難度（12-04：標題畫面選，每次 Play 從 Normal 開始）")]
    [Tooltip("Easy：招式之間的空檔變長、收招變慢；二階段砍完不接彈幕")]
    [SerializeField] private BossDifficultyTuning easyTuning = new BossDifficultyTuning(1.5f, 1.3f, 0f, false);
    [Tooltip("Normal：空檔、收招跟原本一樣；二階段砍完 25% 接 5 發扇形")]
    [SerializeField] private BossDifficultyTuning normalTuning = new BossDifficultyTuning(1f, 1f, 0.25f, false);
    [Tooltip("Hard：空檔 0.6 倍、收招 0.7 倍；二階段砍完 40% 接 3 波彈幕")]
    [SerializeField] private BossDifficultyTuning hardTuning = new BossDifficultyTuning(0.6f, 0.7f, 0.4f, true);
    [Tooltip("Hell：不休息（空檔 0）、收招 0.4 倍；二階段砍完 70% 接 3 波彈幕")]
    [SerializeField] private BossDifficultyTuning hellTuning = new BossDifficultyTuning(0f, 0.4f, 0.7f, true);
    [Tooltip("二階段砍完要接彈幕時，玩家比這個距離（單位）近，Boss 會先往後跳開再射；背後是牆跳不開就不接（不會貼臉開槍）")]
    [SerializeField] private float followUpMinDistance = 2.5f;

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

    [Header("Laser 雷射（原本的狙擊，一階段第 2 招；12-04 改）")]
    [Tooltip("紅色瞄準線跟著玩家的秒數（一直跟到開火前一刻，看到停住才走開已經來不及）")]
    [SerializeField] private float laserTrackTime = 0.85f;
    [Tooltip("瞄準線停住、閃爍到開火的秒數。很短：只能看手上的紅光抓時機衝刺躲。用跳的也常躲掉的話調成 0.05")]
    [SerializeField] private float laserLockTime = 0.1f;
    [Tooltip("打中扣多少血（不能彈刀）")]
    [SerializeField] private float laserDamage = 20f;
    [Tooltip("雷射的粗細（單位），判定也是這麼粗")]
    [SerializeField] private float laserWidth = 0.35f;
    [Tooltip("雷射亮著幾秒。只有開火那一瞬間判定一次，之後只是畫面淡掉")]
    [SerializeField] private float laserFlashTime = 0.12f;
    [Tooltip("雷射外圈的顏色（中間是白色）")]
    [SerializeField] private Color laserColor = new Color(1f, 0.15f, 0.1f, 1f);
    [Tooltip("開火時鏡頭震動的強度")]
    [SerializeField] private float laserShake = 0.15f;
    [Tooltip("開火聲的音量（借紅色子彈的發射聲，音調壓低）")]
    [SerializeField] private float laserSoundVolume = 0.5f;
    [Tooltip("開火後收招幾秒（會再乘上難度的收招倍率）")]
    [SerializeField] private float laserRecovery = 1.0f;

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
    [Tooltip("二階段出舊招時：玩家比這個距離近，改選近身招式（近身快斬、跳砍、後跳接突進斬）")]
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

    [Header("Phase 2 舊招（12-03 加回來）")]
    [Tooltip("二階段每次出招，有多少機率出舊招（突進斬、近身快斬、跳砍、後跳、遠程，照下面的比例挑）；" +
             "其餘出 D 的招（上挑斬 ↔ 拱門落劍，血 25% 以下加銀線）。銀線該出的時候一定出銀線。0 = 只出 D 的招")]
    [SerializeField, Range(0f, 1f)] private float legacyAttackChance = 0.5f;
    [Tooltip("舊招的比例（相對大小，不用加起來剛好 1）。玩家很近（closeRange 以內）：近身快斬")]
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

    // One-based pose indices in the 24 FPS attack clips.
    private const int ShootAim = 7, ShootKick = 9, ShootRest = 19;
    private const int SlashWindup = 5, SlashBeforeHit = 8, SlashImpact = 9, SlashFollowThrough = 13, SlashRest = 19;
    private const int JumpCrouch = 3, JumpRise = 4, JumpApex = 9, JumpSwing = 11, JumpChop = 13, JumpImpact = 15, JumpRest = 19;
    private const float JumpSwingLead = .08f;

    private BossAnimatorController animationDriver;
    private Coroutine attackPose;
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
    private BossState endedState = BossState.Idle;     // 剛結束的招（轉回 Idle 時記下；砍完接彈幕用，12-04）
    private BossState afterBackstep = BossState.Idle;  // 後跳落地後要出的招（砍完接彈幕、玩家太近時先跳開）；Idle = 照原本
    private readonly List<GameObject> telegraphs = new List<GameObject>();
    private bool started;           // Start 跑完、groundY 設好之後才是 true
    private BossSlashAttack slashSource;  // 刀砍的攻擊來源（被彈刀時由它通知 Boss）
    private static Sprite lineSprite;    // pivot 在左邊（瞄準線）
    private static Sprite centerSprite;  // pivot 在中心（地上的框）
    private static Sprite flashSprite;   // 手上閃光（程式畫的四角星光）
    private static Sprite ringSprite;    // 一閃外面往外擴散的光環
    private static Sprite softSprite;    // 中間最亮的柔光圓（跳砍落地的衝擊波）
    private const int FlashSortingOrder = 30;  // 一閃畫在玩家（10）、武器（12）前面，貼身時也看得到
    private const int LaserSortingOrder = 26;  // 雷射畫在玩家、武器前面，一閃後面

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
        PlantDuelSword();
        FacePlayer();

        GameEvents.RaiseBossHealthChanged(currentHealth, maxHealth);
        GameEvents.RaiseBossPhaseChanged(1); // D's health bar needs initial phase.
        TransitionToState(BossState.Idle);
    }

    public void TransitionToState(BossState nextState)
    {
        if (currentState == BossState.Death || ((nextState==BossState.Archfall || nextState==BossState.RisingCut || nextState==BossState.SilverThread) && !DuelSwordDrawn)) return;
        // 12-15 A：Test_A 站著不動時，二階段轉場結束不自動出開場兩刀，直接持劍待機（要看就按數字鍵；BossController.TestHold.cs）
        if (HoldAttacksForTest && nextState == BossState.DuelOpening && currentState == BossState.Phase2Transition) nextState = BossState.Idle;

        if (nextState == BossState.Idle) endedState = currentState;  // 砍完接彈幕要知道剛結束的是哪一招（12-04）
        if (nextState != BossState.Backstep) afterBackstep = BossState.Idle;
        currentState = nextState;
        StopAllCoroutines();
        ReleaseRiftGrab();  // 12-14 A：被二階段投技抓住的玩家馬上放開（BossController.Escape.cs）
        attackPose = null;
        CleanupTelegraphs();
        LandOnGround();
        if (animationDriver != null) animationDriver.PlayState(nextState);

        SyncDuelPresentation(nextState);

        switch (nextState)
        {
            case BossState.SilverThread: StartCoroutine(SilverThreadRoutine()); break;
            case BossState.RisingCut: StartCoroutine(RisingCutRoutine()); break;
            case BossState.Archfall: StartCoroutine(ArchfallRoutine()); break;
            case BossState.DuelOpening: StartCoroutine(DuelSequence(opening:true)); break;
            case BossState.DuelAftercut: StartCoroutine(DuelSequence(opening:false)); break;
            case BossState.Idle: StartCoroutine(IdleRoutine()); break;
            case BossState.Phase1Attack: StartCoroutine(SpreadRoutine(3, 25f, 0.7f, Rec(2.0f))); break;
            case BossState.Phase2Transition: StartCoroutine(Phase2TransitionRoutine()); break;
            case BossState.Phase2Attack: StartCoroutine(SpreadRoutine(5, 40f, 0.5f, Rec(1.4f))); break;
            case BossState.Phase2SlashAttack: StartCoroutine(DashSlashRoutine()); break;
            case BossState.UltimateAttack: StartCoroutine(UltimateAttackRoutine()); break;
            case BossState.SnipeAttack: StartCoroutine(SnipeRoutine()); break;
            case BossState.BurstAttack: StartCoroutine(BurstRoutine()); break;
            case BossState.Backstep: StartCoroutine(BackstepRoutine()); break;
            case BossState.QuickSlash: StartCoroutine(QuickSlashRoutine()); break;
            case BossState.JumpSlam: StartCoroutine(JumpSlamRoutine()); break;
            case BossState.VaultShot: StartCoroutine(VaultShotRoutine()); break;   // 12-13 A
            case BossState.BlastJump: StartCoroutine(BlastJumpRoutine()); break;   // 12-13 A
            case BossState.Stagger: break;
            case BossState.Death: HandleDeath(); break;
        }
    }

    // ───────────── 選招 ─────────────

    private IEnumerator IdleRoutine()
    {
        FacePlayer();
        // 12-15 A：Test_A 叫出來的 Boss 站著不動，只轉身面向玩家，等數字鍵叫它出招（BossController.TestHold.cs；正式遊戲不會設）
        while (HoldAttacksForTest) { FacePlayer(); yield return null; }
        if (isPhase2)
        {
#if PHASE_TWO_TRIAL
            if (HoldForAttackPreview) yield break;
#endif
            if (TryFollowUp()) yield break;  // 12-04：近戰砍完有機會馬上接彈幕（機率看難度）
            yield return new WaitForSeconds(phase2IdleDelay * Tuning.idleScale);
            StartPhaseTwoAttack();
            yield break;
        }
        yield return new WaitForSeconds((firstAttackDone ? phase1IdleDelay : firstIdleDelay) * Tuning.idleScale);
        ChoosePhaseOneAttack();
    }

    /// <summary>一階段射擊為主，被貼近時後跳。</summary>
    private void ChoosePhaseOneAttack()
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
        // 12-13 A：被逼到邊緣（背後快沒空間）時翻過玩家，不然近戰會一直把 Boss 壓在牆邊（BossController.Escape.cs）
        // 12-14 A：沒被逼到角落時也有機會出裂地騰躍＋投技（一階段裂隙短，只在玩家貼近時）
        if (distance < backstepTriggerDistance && TryPickEscape(out BossState escape))
            StartAttack(escape);
        else if (distance < backstepTriggerDistance && Time.time >= nextBackstepTime && CanBackstep())
            TransitionToState(BossState.Backstep);
        else
            StartAttack(PickPhase1Attack());
    }

    private BossState PickPhase1Attack()
    {
        var options = new List<BossState> { BossState.Phase1Attack, BossState.SnipeAttack, BossState.BurstAttack };
        options.Remove(lastAttack);  // 不連續出同一招
        return options[Random.Range(0, options.Count)];
    }

    /// <summary>
    /// 二階段選下一招（12-03 使用者：舊招直接加回去）：銀線該出就出銀線；
    /// 否則照 legacyAttackChance 擲骰，出 A 的舊招或 D 的招。
    /// 舊招不碰 D 的計數（上挑斬／落劍交替、銀線間隔都只在 ChooseDuelAttack 裡動），所以 D 的招本身的順序不變。
    /// 12-14 A：被逼到角落、玩家貼近時先脫身（翻身倒射、裂地騰躍，見 BossController.Escape.cs）；
    /// 沒被逼到角落時，裂地騰躍冷卻好了也有機會出（不管遠近，riftJumpChance）。都不碰 D 的計數。
    /// </summary>
    private void StartPhaseTwoAttack()
    {
        bool threadDue = currentHealth <= maxHealth * .25f && normalAttacksBeforeSilverThread == 0;
        if (!threadDue && TryPickEscape(out BossState escape))
        {
            StartAttack(escape);
            return;
        }
        BossState next = !threadDue && Random.value < legacyAttackChance
            ? PickPhase2Attack(DistanceToPlayer())
            : ChooseDuelAttack();
        if (next == BossState.Backstep) TransitionToState(BossState.Backstep);
        else StartAttack(next);
    }

    /// <summary>
    /// 二階段的舊招（12-01 的選法）：玩家很近 → 近身快斬、跳砍、後跳接突進斬；
    /// 不近 → 突進斬、跳砍為主，遠程為輔，而且剛出過遠程就不會再出遠程。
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

    /// <summary>目前難度的數值（BossDifficulty.Current 由標題畫面、Test_A 按 0 改）</summary>
    private BossDifficultyTuning Tuning
    {
        get
        {
            switch (BossDifficulty.Current)
            {
                case BossDifficultyLevel.Easy: return easyTuning;
                case BossDifficultyLevel.Hard: return hardTuning;
                case BossDifficultyLevel.Hell: return hellTuning;
                default: return normalTuning;
            }
        }
    }

    /// <summary>收招時間乘上難度的倍率（A、C 的招才用；D 的招裡面的時間不動）</summary>
    private float Rec(float seconds) => seconds * Mathf.Max(0f, Tuning.recoveryScale);

    /// <summary>
    /// 二階段：近戰（近身快斬、突進斬、跳砍、上挑斬）砍完，照難度的機率馬上接彈幕（12-04 使用者）。
    /// 玩家太近（followUpMinDistance）時先後跳拉開再射；背後是牆跳不開就不接。
    /// 硬直、開場兩刀、D 的拱門／銀線、遠程招之後都不接（C 的測試要開場兩刀後待機、沒有子彈）。
    /// 不經過 StartPhaseTwoAttack／ChooseDuelAttack，D 的輪替計數不變；
    /// 接的是遠程招，lastAttack 會讓下一招不再出遠程，所以不會一直接下去。
    /// </summary>
    private bool TryFollowUp()
    {
        BossState ended = endedState;
        endedState = BossState.Idle;
        bool melee = ended == BossState.QuickSlash || ended == BossState.Phase2SlashAttack ||
                     ended == BossState.JumpSlam || ended == BossState.RisingCut;
        BossDifficultyTuning tuning = Tuning;
        if (!melee || tuning.followUpChance <= 0f || Random.value >= tuning.followUpChance) return false;

        BossState shot = tuning.followUpBarrage ? BossState.UltimateAttack : BossState.Phase2Attack;
        if (DistanceToPlayer() < followUpMinDistance)
        {
            if (!CanBackstep()) return false;
            afterBackstep = shot;  // BackstepRoutine 落地後出這一招
            TransitionToState(BossState.Backstep);
            return true;
        }
        StartAttack(shot);
        return true;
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
        // 12-13 A：脫身招式（Test_A 按 G／H）只在出得了的時候（一階段劍插在地上、12-14 起二階段劍拿在手上）。
        // 出不了（例如二階段轉場還沒拔劍）就不理會，不要打斷 Boss 正在做的招（Codex 審查建議）
        if ((attack == BossState.VaultShot || attack == BossState.BlastJump) && !CanEscapeNow()) return;
        afterBackstep = BossState.Idle;  // 接彈幕的後跳途中按 6，新的後跳不要沿用排好的射擊（Codex 審查建議）
        StartAttack(attack);
    }

    // ───────────── 遠程招式 ─────────────

    // Sample poses against scaled game time. Hit-stop also pauses the artwork.
    // This coroutine only changes sprites. Shot, movement and damage timers run independently.
    private IEnumerator PoseFrames(string clip, int first, int last, float duration)
    {
        float start = Time.time;
        int shown = -1;
        while (true)
        {
            float progress = duration > 0f ? Mathf.Clamp01((Time.time - start) / duration) : 1f;
            int frame = Mathf.RoundToInt(Mathf.Lerp(first, last, progress));
            if (frame != shown)
            {
                animationDriver.HoldFrame(clip, frame);
                HeldAttackFrame(clip,frame);
                shown = frame;
            }
            if (progress >= 1f) yield break;
            yield return null;
        }
    }

    private IEnumerator RecoilPose(bool last)
    {
        // Render recoil on the firing tick, even when a burst interrupts the aim.
        animationDriver.HoldFrame("Shoot", ShootKick);
        HeldAttackFrame("Shoot",ShootKick);
        if (last)
        {
            yield return PoseFrames("Shoot", ShootKick, ShootRest, .39f);
            animationDriver.PlayClip("Idle");
        }
        else yield return PoseFrames("Shoot", ShootKick, ShootAim, .105f);
    }

    private void SetPose(IEnumerator pose)
    {
        if (animationDriver == null) return;
        if (attackPose != null) StopCoroutine(attackPose);
        attackPose = StartCoroutine(pose);
    }

    /// <summary>扇形彈（一階段 3 發、二階段 5 發）。出招前轉向玩家，之後往面向的方向射（見 BulletAim）。</summary>
    private IEnumerator SpreadRoutine(int count, float spread, float parryChance, float recovery)
    {
        FacePlayer();
        SetPose(PoseFrames("Shoot", 1, ShootAim, .185f));
        yield return new WaitForSeconds(shootWindup);
        ShootSpreadBullets(count, spread, parryChance);
        SetPose(RecoilPose(true));
        yield return new WaitForSeconds(recovery);
        TransitionToState(BossState.Idle);
    }

    /// <summary>
    /// 雷射（原本的狙擊；12-04 使用者：不能彈、只能閃、射一瞬間、要有紅光）：
    /// 紅線一直跟著玩家 → 開火前 parryCueLead 秒手上閃紅光 → 紅線停住閃一下（很短）→ 雷射一瞬間打出去（FireLaser）。
    /// 紅線跟到最後一刻，走開來不及，要看紅光抓時機衝刺（衝刺無敵 0.2 秒 → 紅光後 0.15～0.35 秒按）。
    /// </summary>
    private IEnumerator SnipeRoutine()
    {
        const float aimPoseDuration = .185f;
        FacePlayer();
        SpriteRenderer line = CreateTelegraph("Laser Aim Line", new Vector2(0f, 0.5f), aimLineColor, 3);
        Vector2 aim = AimAtPlayer();
        float lockTime = Time.time + laserTrackTime;
        float fireTime = lockTime + laserLockTime;
        float aimPoseTime = fireTime - parryCueLead - aimPoseDuration;  // 紅光出現時剛好舉到瞄準格（手就在 firePoint）
        bool aiming = false;
        StartCoroutine(ParryCueAt(fireTime - parryCueLead, firePointOffset, false));  // 紅光 = 不能彈，要衝刺躲
        SoundManager.PlayEffect(SoundManager.LaserCharge);  // 12-07 D：充能聲（約 0.95 秒，接開火聲）

        // 1. 紅線跟著玩家（一直跟到開火前一刻）
        while (Time.time < lockTime)
        {
            FacePlayer();
            aim = AimAtPlayer();
            DrawLine(line, aim, 0.05f, 1f);
            if (!aiming && Time.time >= aimPoseTime)
            {
                aiming = true;
                SetPose(PoseFrames("Shoot", 1, ShootAim, aimPoseDuration));
            }
            yield return null;
        }
        if (!aiming) SetPose(PoseFrames("Shoot", 1, ShootAim, aimPoseDuration));

        // 2. 紅線停住、閃（laserLockTime 很短，看到停住才走開已經來不及）
        while (Time.time < fireTime)
        {
            bool on = Mathf.Repeat((Time.time - lockTime) * 12f, 1f) < 0.6f;
            DrawLine(line, aim, 0.1f, on ? 1f : 0.25f);
            SetTint(on ? 0.6f : 0f);
            yield return null;
        }
        SetTint(0f);
        RemoveTelegraph(line.gameObject);  // 只拿掉瞄準線（不用 CleanupTelegraphs：紅光、雷射的圖也在 telegraphs 裡）

        // 3. 雷射一瞬間打出去
        FireLaser(aim);
        SetPose(RecoilPose(true));
        yield return new WaitForSeconds(Rec(laserRecovery));
        TransitionToState(BossState.Idle);
    }

    /// <summary>連射：出招前轉向玩家，之後往面向的方向連續射出幾發直線子彈（不追玩家，見 BulletAim）。</summary>
    private IEnumerator BurstRoutine()
    {
        FacePlayer();
        SetPose(PoseFrames("Shoot", 1, ShootAim, .185f));
        yield return new WaitForSeconds(shootWindup);
        var burst = new object();
        for (int i = 0; i < burstCount; i++)
        {
            var bullet = Fire(BulletAim() * burstBulletSpeed, bulletDamage, Random.value < burstParryChance);
            if (bullet) bullet.Burst = burst;
            SetPose(RecoilPose(i == burstCount - 1));
            if (i < burstCount - 1) yield return new WaitForSeconds(burstInterval);
        }
        yield return new WaitForSeconds(Rec(burstRecovery));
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

        // 起跳前蹲一下（很短）。二階段拿著劍時：蹲 → 往後跳 → 落地（12-03 新姿勢）
        SetTint(0.3f);
        HoldMeleePose(DuelSwordRig.Pose.HopLand, 80f);
        yield return new WaitForSeconds(0.12f);
        SetTint(0f);
        HoldMeleePose(DuelSwordRig.Pose.HopBack, 110f);
        yield return MoveOverTime(from, to, backstepDuration, backstepHeight);
        HoldMeleePose(DuelSwordRig.Pose.HopLand, 80f);

        FacePlayer();
        if (afterBackstep != BossState.Idle)  // 12-04：砍完接彈幕時玩家太近 → 先跳開，落地出那一招
        {
            BossState next = afterBackstep;
            afterBackstep = BossState.Idle;
            // 跳完還是太近（玩家追上來、或背後的牆讓 Boss 跳不遠）就不射，照一般待機（不會貼臉開槍；Codex 審查建議）
            if (DistanceToPlayer() >= followUpMinDistance) StartAttack(next);
            else TransitionToState(BossState.Idle);
        }
        else if (isPhase2) StartAttack(BossState.Phase2SlashAttack);  // 二階段近戰為主：拉開之後衝回來砍
        else StartAttack(Random.value < 0.5f ? BossState.SnipeAttack : BossState.BurstAttack);
    }

    /// <summary>彈幕：3 波 5 發扇形。出招前轉向玩家，3 波都往同一個方向射，中間不會轉身追玩家（見 BulletAim）。</summary>
    private IEnumerator UltimateAttackRoutine()
    {
        FacePlayer();
        SetPose(PoseFrames("Shoot", 1, ShootAim, .185f));
        yield return new WaitForSeconds(shootWindup);
        for (int wave = 0; wave < 3; wave++)
        {
            ShootSpreadBullets(5, 60f, 0.3f);
            SetPose(RecoilPose(wave == 2));
            yield return new WaitForSeconds(wave == 2 ? Rec(0.4f) : 0.4f);  // 最後一波後面的 0.4 秒也算收招（Codex 審查建議）
        }
        yield return new WaitForSeconds(Rec(1.6f));
        TransitionToState(BossState.Idle);
    }

    // ───────────── 刀砍（二階段）─────────────

    // 三招刀砍的時間表都是：先決定「什麼時候砍到」（hitTime），一閃固定在那之前 parryCueLead 秒，
    // 所以「看到一閃就按彈刀」三招都對得上。

    /// <summary>突進斬：蓄力姿勢＋地上框 → 手上一閃 → 衝到玩家面前 → 揮刀 → 收刀回到待機。</summary>
    private IEnumerator DashSlashRoutine()
    {
        FacePlayer();
        SetPose(PoseFrames("Slash", 1, SlashWindup, Mathf.Min(.16f, slashTelegraph)));
        Vector2 from = transform.position;
        float targetX = player != null ? player.position.x - facing * slashStopDistance : from.x;
        // 不要往反方向退，也不要超過牆
        if ((targetX - from.x) * facing < 0f) targetX = from.x;
        targetX = ClampX(targetX);
        Vector2 to = new Vector2(targetX, groundY);

        float dashToHit = slashDashDuration + slashHitDelay;  // 開始衝 → 砍到
        float hitTime = Time.time + Mathf.Max(slashTelegraph + dashToHit, parryCueLead);
        float cueTime = hitTime - parryCueLead;
        StartCoroutine(ParryCueAt(cueTime, CueOffset(windupHandOffset, DuelSwordRig.Pose.CutWindup), slashCanBeParried));

        // 預告：地上的框標出會被砍到的範圍
        SpriteRenderer mark = CreateGroundMark(targetX + facing * slashReach, slashHitRadius * 2f, slashCanBeParried);
        while (Time.time < hitTime - dashToHit)
        {
            UpdateGroundMark(mark, cueTime, slashCanBeParried);
            yield return null;
        }

        SetPose(PoseFrames("Slash", SlashWindup, SlashBeforeHit, hitTime - Time.time));
        yield return MoveOverTime(from, to, slashDashDuration, 0f);
        while (Time.time < hitTime)
        {
            UpdateGroundMark(mark, cueTime, slashCanBeParried);
            yield return null;
        }
        CleanupTelegraphs();
        SetPose(PoseFrames("Slash", SlashImpact, SlashImpact, 0f));
        SlashHitAt(new Vector2(targetX + facing * slashReach, groundY), slashHitRadius, slashDamage, slashCanBeParried);
        if (currentState != BossState.Phase2SlashAttack) yield break;  // 被彈開了：已經在硬直、播受擊動畫，下面都不做

        yield return SlashRecovery(Rec(slashRecovery));
        TransitionToState(BossState.Idle);
    }

    /// <summary>近身快斬：蓄力姿勢 → 手上一閃 → 舉刀、原地砍一刀（不衝刺）→ 收刀回到待機。</summary>
    private IEnumerator QuickSlashRoutine()
    {
        FacePlayer();
        SetPose(PoseFrames("Slash", 1, SlashWindup, Mathf.Min(.16f, quickSlashTelegraph)));
        const float swingToHit = 1f / 12f + .02f;  // Original lead from the end of the tell to contact.
        float hitTime = Time.time + Mathf.Max(quickSlashTelegraph + swingToHit, parryCueLead);
        StartCoroutine(ParryCueAt(hitTime - parryCueLead, CueOffset(windupHandOffset, DuelSwordRig.Pose.CutOverhead), slashCanBeParried));
        while (Time.time < hitTime - swingToHit) yield return null;

        SetPose(PoseFrames("Slash", SlashWindup, SlashBeforeHit, hitTime - Time.time));
        while (Time.time < hitTime) yield return null;
        Vector2 here = new Vector2(transform.position.x, groundY);
        SetPose(PoseFrames("Slash", SlashImpact, SlashImpact, 0f));
        SlashHitAt(here + Vector2.right * (facing * quickSlashReach), quickSlashRadius, quickSlashDamage, slashCanBeParried);
        if (currentState != BossState.QuickSlash) yield break;  // 被彈開了：已經在硬直、播受擊動畫，下面都不做

        yield return SlashRecovery(Rec(quickSlashRecovery));
        CleanupTelegraphs();
        TransitionToState(BossState.Idle);
    }

    private IEnumerator SlashRecovery(float duration)
    {
        float start = Time.time;
        float end = start + duration;
        float followThrough = Mathf.Min(1f / 6f, duration * .4f);
        SetPose(PoseFrames("Slash", SlashImpact, SlashFollowThrough, followThrough));
        while (Time.time < start + followThrough) yield return null;
        SetPose(PoseFrames("Slash", SlashFollowThrough, SlashRest, end - Time.time));
        while (Time.time < end) yield return null;
    }

    /// <summary>
    /// 跳砍（Boss_JumpSlam）：蹲 → 跳到玩家頭上 → 在空中跟著玩家 → 停住、手上一閃 →
    /// 舉刀蓄勢 → 往下劈（直的刀光）→ 落地刀砍進地面＋衝擊波 → 起身拔刀。
    /// </summary>
    private IEnumerator JumpSlamRoutine()
    {
        FacePlayer();
        SetPose(PoseFrames("JumpSlam", 1, JumpCrouch, Mathf.Min(.12f, jumpCrouchTime)));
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
        StartCoroutine(ParryCueAt(cueTime, cueTime < takeoffTime
            ? CueOffset(jumpCrouchHandOffset, DuelSwordRig.Pose.SlamCrouch)
            : CueOffset(jumpHandOffset, DuelSwordRig.Pose.SlamApex), jumpSlamCanBeParried));

        // 此處的圖號對應原畫 PNG 檔名。補幀後的剪輯位置由上方常數指定。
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
        bool swung = straightDown;
        SetPose(PoseFrames("JumpSlam", JumpRise, straightDown ? JumpSwing : JumpApex, jumpRiseTime));
        t = 0f;
        while (t < jumpRiseTime)
        {
            yield return new WaitForFixedUpdate();
            t += Time.fixedDeltaTime;
            float k = Mathf.Clamp01(t / jumpRiseTime);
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
        if (jumpTrackTime > 0f) { SetPose(PoseFrames("JumpSlam", JumpApex, JumpApex, 0f)); swung = false; }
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
                SetPose(PoseFrames("JumpSlam", JumpApex, JumpSwing, hitTime - jumpDropTime - Time.time));
            }
            UpdateGroundMark(mark, cueTime, jumpSlamCanBeParried);
            yield return null;
        }

        // 5. 往下劈（第 6 格，直的刀光）
        SetPose(PoseFrames("JumpSlam", JumpSwing + 1, JumpChop + 1, jumpDropTime));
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
        SetPose(PoseFrames("JumpSlam", JumpImpact, JumpImpact, 0f));
        CameraShake.Shake(jumpSlamShake);
        StartCoroutine(SlamShockwave(x));
        SlashHitAt(new Vector2(x, groundY), jumpSlamRadius, jumpSlamDamage, jumpSlamCanBeParried);

        // 收招時間乘上難度倍率（Normal 跟原本一樣）；刀插地那一格最多停整個收招那麼久
        float recovery = Rec(jumpSlamRecovery);
        float impactHold = Mathf.Min(jumpImpactHold, recovery);
        yield return new WaitForSeconds(impactHold);
        SetPose(PoseFrames("JumpSlam", JumpImpact, JumpRest, recovery - impactHold));
        yield return new WaitForSeconds(Mathf.Max(0f, recovery - impactHold));
        TransitionToState(BossState.Idle);
    }

    /// <summary>在 center 半徑 radius 內打玩家一下（傷害來源是 BossSlashAttack；parryable = 這一刀能不能被彈）。</summary>
    private void SlashHitAt(Vector2 center, float radius, float damage, bool parryable)
    {
        SoundManager.PlayEffect(currentState == BossState.JumpSlam ? SoundManager.BossSlashHeavy : SoundManager.BossSlash);  // 12-07 D
        if (player == null) return;
        if (duel!=null && duel.InHand)
        {
            Vector2 direction = currentState==BossState.JumpSlam ? new Vector2(facing*.36f,-.93f) : new Vector2(facing,.16f);
            rift.Impact(center-direction*radius,center+direction*radius);
        }
        Collider2D[] overlaps = Physics2D.OverlapCircleAll(center, radius, slashHitLayers);
        foreach (Collider2D col in overlaps)
        {
            if (col == null) continue;
            if (col.transform != player && !col.transform.IsChildOf(player)) continue;
            IDamageable target = player.GetComponent<IDamageable>();
            if (target == null) target = player.GetComponentInChildren<IDamageable>();
            if (target != null) target.TakeDamage(DamageInfo.BossAttack(damage, SlashSource().gameObject, parryable));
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
        TransitionToState(BossState.Idle);
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        if (currentState == BossState.Death || currentState == BossState.Phase2Transition) return;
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
        if (currentState == BossState.RisingCut) DeflectRisingCut();
        bool severed = currentState == BossState.SilverThread;
        Vector2 contact = severed ? new Vector2(PlayerX(transform.position.x), silverThread.Height) : default;
        TriggerStagger(slashParryStagger);
        if (severed) StartCoroutine(ReflectSilverThread(contact));
    }

    private static bool IsSwordAttack(BossState state)
    {
        return state == BossState.SilverThread || state == BossState.RisingCut || state == BossState.DuelOpening || state == BossState.DuelAftercut || state == BossState.Phase2SlashAttack || state == BossState.QuickSlash || state == BossState.JumpSlam;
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

    /// <summary>被打斷（硬直、死亡、進二階段）時，如果在半空中就回到地上。</summary>
    private void LandOnGround()
    {
        if (!started) return;
        // 12-13 A：用物理的位置判斷、決定落點。transform 開了插值，會比物理的位置慢一格：
        // 以前用 transform，剛離地時判斷不到、空中快速移動時落點會往回拉一點（Codex 審查建議）
        Vector2 at = body != null ? body.position : (Vector2)transform.position;
        if (Mathf.Abs(at.y - groundY) >= 0.001f)
        {
            Vector3 p = new Vector3(at.x, groundY, transform.position.z);
            transform.position = p;
            if (body != null) body.position = p;
        }
        // 12-13 A：空中的招式（後跳、跳砍、脫身）每個物理步用 MovePosition 排好下一步。在物理步以外被打斷（例：一格裡扣血進二階段）時，
        // 下一步已經排好了（在半空中），直接設 position 不保證會取消它，Boss 會在下一個物理步被拉回空中、整段轉場浮在那裡。
        // 再排一次「站在地上這裡」蓋掉（同一個物理步裡最後一次 MovePosition 算數）；沒有排好的移動時就是原地不動。
        // 副作用：排完最後一步馬上換招（後跳落地接下一招）時，停在最後一步的前一步（後跳差不到 0.01 格）
        if (body != null) body.MovePosition(new Vector2(at.x, groundY));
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
    private IEnumerator HandFlash(Vector2 handOffset, bool parryable, float scale = 1f)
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
            float starSize = scale * flashSize * (0.5f + 1.1f * (1f - k) * (1f - k));  // 1.6 倍 → 0.5 倍，一開始縮最快
            root.transform.position = transform.position + new Vector3(facing * handOffset.x, handOffset.y, 0f);
            star.transform.localScale = Vector3.one * starSize;
            star.transform.localRotation = Quaternion.Euler(0f, 0f, 25f * k);
            core.transform.localScale = Vector3.one * (starSize * 0.45f);
            core.transform.localRotation = star.transform.localRotation;
            ring.transform.localScale = Vector3.one * (scale * flashSize * Mathf.Lerp(0.5f, 2f, Mathf.Sqrt(k)));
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

    /// <summary>雷射只在開火瞬間判定，碰到牆或地面就停。可以普通格擋，無法完美格擋或彈刀。</summary>
    private void FireLaser(Vector2 dir)
    {
        if (firePoint == null) return;
        Vector2 origin = firePoint.position;
        float radius = laserWidth * 0.5f;
        float length = LaserLength(origin, dir, radius);

        if (player != null && length > 0f)
        {
            // 沿著雷射掃一個圓（粗細 = laserWidth）。雷射本身沒有碰撞框：箭、弓的大招碰不到它
            foreach (RaycastHit2D hit in Physics2D.CircleCastAll(origin, radius, dir, length, slashHitLayers))
            {
                if (hit.distance >= length) continue;  // 跟擋住雷射的牆、地面一樣遠（或更遠）：被擋住了
                Collider2D col = hit.collider;
                if (col == null || (col.transform != player && !col.transform.IsChildOf(player))) continue;
                IDamageable target = player.GetComponent<IDamageable>();
                if (target == null) target = player.GetComponentInChildren<IDamageable>();
                if (target != null)
                    target.TakeDamage(new DamageInfo(laserDamage, gameObject) { guardHit = GuardHitKind.GuardOnly });
                break;  // 玩家有好幾個碰撞框時也只打一次
            }
        }

        StartCoroutine(LaserFlash(origin, dir, length));
        CameraShake.Shake(laserShake);
        BossBullet.PlayLaserSound(origin, laserSoundVolume);
    }

    /// <summary>
    /// 雷射能打多遠：碰到最近的牆、地面就停（略過的東西跟 FindWall 一樣），沒碰到就 30。
    /// 用跟判定一樣粗的圓去掃（Codex 審查建議）：細線找牆的話，雷射邊緣會穿過薄牆、擦過平台邊緣
    /// </summary>
    private float LaserLength(Vector2 origin, Vector2 dir, float radius)
    {
        float best = 30f;
        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(origin, radius, dir, best))
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            // 一開始就碰到的（Boss 貼牆、發射點卡在牆裡）不算，不然雷射長度變 0、整招打不出去
            if (hit.distance <= 0.01f) continue;
            Transform t = hit.collider.transform;
            if (t == transform || t.IsChildOf(transform)) continue;
            if (player != null && (t == player || t.IsChildOf(player))) continue;
            if (hit.collider.GetComponentInParent<IDamageable>() != null) continue;
            if (hit.distance < best) best = hit.distance;
        }
        return best;
    }

    /// <summary>雷射的樣子：紅色外光＋白色核心（同一張白色圖），一出現最粗最亮，laserFlashTime 秒內變細、淡掉</summary>
    private IEnumerator LaserFlash(Vector2 origin, Vector2 dir, float length)
    {
        SpriteRenderer glow = CreateTelegraph("Laser Glow", new Vector2(0f, 0.5f), laserColor, LaserSortingOrder);
        SpriteRenderer core = CreateTelegraph("Laser Core", new Vector2(0f, 0.5f), Color.white, LaserSortingOrder + 1);
        Quaternion rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        glow.transform.SetPositionAndRotation(origin, rotation);
        core.transform.SetPositionAndRotation(origin, rotation);

        float t = 0f;
        while (t < laserFlashTime)
        {
            if (glow == null || core == null) yield break;  // 換招時 CleanupTelegraphs 已經刪掉了
            float k = t / laserFlashTime;
            glow.transform.localScale = new Vector3(length, laserWidth * Mathf.Lerp(1.5f, 0.6f, k), 1f);
            glow.color = WithAlpha(laserColor, 0.9f * (1f - k));
            core.transform.localScale = new Vector3(length, laserWidth * 0.4f * (1f - k), 1f);
            core.color = new Color(1f, 1f, 1f, 1f - k);
            yield return null;
            t += Time.deltaTime;
        }
        if (glow != null) RemoveTelegraph(glow.gameObject);
        if (core != null) RemoveTelegraph(core.gameObject);
    }

    /// <summary>只刪掉一個預告圖形（其他的留著）</summary>
    private void RemoveTelegraph(GameObject go)
    {
        telegraphs.Remove(go);
        if (go != null) Destroy(go);
    }

    private void CleanupTelegraphs()
    {
        foreach (GameObject go in telegraphs) if (go != null) Destroy(go);
        telegraphs.Clear();
        SetTint(0f);
    }

    private void OnDestroy()
    {
        CleanupTelegraphs();
        ClearArchfall();
        silverThread?.Dispose();
        if (blinkFx) Destroy(blinkFx.gameObject);
        if (risingFx) Destroy(risingFx.gameObject);
        duel?.Dispose();
        if (thunder != null) Destroy(thunder.gameObject);
        if (rift != null) Destroy(rift.gameObject);
    }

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
