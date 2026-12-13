using System.Collections;
using UnityEngine;

/// <summary>
/// 脫身招式（12-13 A；使用者：近戰時 Boss 一階段只會後跳，很容易一直卡在邊界）。12-14 起二階段也有，而且更快、更兇。
/// 玩家貼近（backstepTriggerDistance 以內）而且 Boss 背後離牆不到 escapeCornerRoom 時出，兩招輪流、共用冷卻：
/// - 翻身倒射 VaultShot：蹲 → 跳過玩家頭頂 → 最高點頭下腳上，手上閃黃光，往下對玩家射黃色扇形（可以彈）
///   → 抱膝翻滾 → 落在玩家另一邊
/// - 炸地騰躍 BlastJump：手掌壓地（地上紅框，爆炸前手上閃紅光）→ 腳下爆炸（不能彈：紅光後抓時機衝刺、看到紅光就跳、或退出紅框）
///   → 被炸飛過玩家頭頂、滑翔 → 落在另一邊
/// 落地後面向玩家，Boss 背後有空間了，之後玩家再貼近就會照原本的後跳。
/// 姿勢圖：Sprites/Boss_Escape_01～08（Codex 畫的，見 PROMPTS.md「一階段脫身招式」），
/// 動畫 Boss_Escape（一格一個姿勢，用 HoldFrame 換）。
///
/// 二階段（12-14 A，使用者：「二階段也要有這些動作，甚至變更快更有威脅」）：
/// - 兩招都快 1/4（phase2EscapeTimeScale），翻身倒射改射 5 發、扇形更開。
///   Boss 本體顯示同一套圖，劍疊在握劍的手上（DuelSwordRig.Escape.cs）。
/// - 炸地騰躍改成「裂地騰躍」：手掌壓地 → 裂縫從手掌衝向兩邊的牆（整片地板紅框，裂開前手上閃紅光）
///   → 整片地板裂開（D 的空間裂隙的畫法，RiftTear.cs）。裂開後 riftCaptureWindow 秒內站在地上的玩家掉進裂隙
///   → Boss 被炸到空中、往上劈開天空 → 玩家從天上的裂隙掉下來、剛好被 Boss 抓住
///   → 甩一圈砸在地上（扣 riftThrowDamage，不能彈、不能擋）→ 丟出去。
///   躲法：看到紅光就跳（在空中不會掉進去），或一直衝刺（衝刺中不會掉進去）。
/// - 除了被逼到角落，二階段平常選招也會出裂地騰躍（riftJumpWeight，冷卻 riftJumpCooldown）。
/// - 投技的姿勢圖：Resources/DuelTrial/DuelThrowPoses（Codex 畫的 8 格，見 PROMPTS.md「二階段投技」）；沒讀到時掉進裂隙直接扣血。
/// </summary>
public partial class BossController
{
    [Header("Phase 1 Escape 脫身（12-13 A：被逼到邊緣時翻過玩家）")]
    [Tooltip("玩家貼近時，Boss 背後離牆比這個近（單位）就算被逼到角落，改出脫身招式（翻過玩家、落在另一邊）。" +
             "0 = 不出脫身招式（跟以前一樣只會後跳）")]
    [SerializeField] private float escapeCornerRoom = 2f;
    [Tooltip("兩次脫身之間至少隔幾秒（兩招共用）")]
    [SerializeField] private float escapeCooldown = 4f;
    [Tooltip("落在玩家另一邊多遠（單位）。玩家另一邊的空間不到 1.5 就不出")]
    [SerializeField] private float escapeLandBeyond = 3f;
    [Tooltip("落地後收招幾秒（會再乘上難度的收招倍率）")]
    [SerializeField] private float escapeLandRecovery = 0.45f;

    [Header("翻身倒射 VaultShot")]
    [Tooltip("起跳前蹲幾秒（身體微微發紅）")]
    [SerializeField] private float vaultCrouchTime = 0.28f;
    [Tooltip("跳到最高點的秒數")]
    [SerializeField] private float vaultRiseTime = 0.3f;
    [Tooltip("跳多高（Boss 中心比站著時高多少）")]
    [SerializeField] private float vaultHeight = 3.2f;
    [Tooltip("在最高點頭下腳上停幾秒（一到就閃黃光，vaultShotDelay 秒後開槍）")]
    [SerializeField] private float vaultHangTime = 0.3f;
    [Tooltip("到最高點、手上閃黃光之後幾秒開槍")]
    [SerializeField] private float vaultShotDelay = 0.15f;
    [Tooltip("往下射幾發（全部黃色，可以彈）")]
    [SerializeField, Min(1)] private int vaultBullets = 3;
    [Tooltip("扇形張開的角度")]
    [SerializeField] private float vaultSpread = 30f;
    [Tooltip("從最高點掉到地上的秒數")]
    [SerializeField] private float vaultFallTime = 0.28f;
    [Tooltip("倒立那一格（第 3 格）往下伸的手掌：相對 Boss 中心，x 往面向那邊（12-13 量的）。子彈和黃光從這裡出來")]
    [SerializeField] private Vector2 vaultPalmOffset = new Vector2(-0.1f, -1f);

    [Header("炸地騰躍 BlastJump")]
    [Tooltip("手掌壓地到爆炸的秒數。紅光在爆炸前 parryCueLead（0.35）秒閃：紅光後 0.15～0.35 秒衝刺（衝刺無敵只有 0.2 秒，跟跳砍一樣），" +
             "或看到紅光就跳、退出紅框都躲得掉")]
    [SerializeField] private float blastWindup = 0.55f;
    [Tooltip("爆炸的半徑（以 Boss 腳下為中心，地上的紅框就是這麼寬）")]
    [SerializeField] private float blastRadius = 1.9f;
    [Tooltip("爆炸打中扣多少血（不能彈）")]
    [SerializeField] private float blastDamage = 20f;
    [Tooltip("爆炸時鏡頭晃多大（0～1，用 D 的 CameraShake）")]
    [SerializeField, Range(0f, 1f)] private float blastShake = 0.35f;
    [Tooltip("被炸飛到最高點的秒數")]
    [SerializeField] private float blastRiseTime = 0.32f;
    [Tooltip("炸飛多高（Boss 中心比站著時高多少）")]
    [SerializeField] private float blastHeight = 3.6f;
    [Tooltip("在最高點附近滑翔的秒數")]
    [SerializeField] private float blastGlideTime = 0.28f;
    [Tooltip("滑翔完掉到地上的秒數")]
    [SerializeField] private float blastFallTime = 0.28f;
    [Tooltip("炸地那一格（第 6 格）壓在地上的手掌：相對 Boss 中心（12-13 量的；正面的姿勢，手在正中間）。紅光閃在這裡、爆炸也從這裡")]
    [SerializeField] private Vector2 blastPalmOffset = new Vector2(0f, -0.72f);

    [Header("二階段的脫身招式（12-14 A：更快、更兇）")]
    [Tooltip("二階段的翻身倒射、裂地騰躍：蹲、跳、停、滑翔、掉下來的秒數乘這個倍率（越小越快）。地板裂開前的蓄力（riftWindup）不乘")]
    [SerializeField, Range(0.3f, 1f)] private float phase2EscapeTimeScale = 0.75f;
    [Tooltip("二階段翻身倒射往下射幾發（全部黃色，可以彈）")]
    [SerializeField, Min(1)] private int phase2VaultBullets = 5;
    [Tooltip("二階段翻身倒射的扇形角度")]
    [SerializeField] private float phase2VaultSpread = 50f;
    [Tooltip("二階段平常選招時出裂地騰躍的比例（跟上面「二階段舊招」的比例一起抽）。0 = 只在被逼到角落時出")]
    [SerializeField, Range(0f, 1f)] private float riftJumpWeight = 0.2f;
    [Tooltip("兩次裂地騰躍之間至少隔幾秒")]
    [SerializeField] private float riftJumpCooldown = 8f;

    [Header("裂地騰躍 RiftJump（二階段的炸地騰躍＋投技，12-14 A）")]
    [Tooltip("手掌壓地到整片地板裂開的秒數（裂縫從手掌往兩邊的牆衝過去）。紅光在裂開前 parryCueLead（0.35）秒閃：看到紅光就跳")]
    [SerializeField] private float riftWindup = 0.6f;
    [Tooltip("地板裂開後幾秒內，站在地上（沒跳、沒在衝刺）的玩家會掉進裂隙")]
    [SerializeField] private float riftCaptureWindow = 0.3f;
    [Tooltip("腳離地板多高以內算「站在地上」（單位）")]
    [SerializeField] private float riftCaptureHeight = 0.35f;
    [Tooltip("地板裂開時鏡頭晃多大（0～1）")]
    [SerializeField, Range(0f, 1f)] private float riftRuptureShake = 0.45f;
    [Tooltip("地板裂隙張開多寬（D 的空間裂隙的寬度；D 自己的招最寬 0.48）")]
    [SerializeField] private float riftFloorWidth = 0.42f;
    [Tooltip("天上的裂隙開在 Boss 伸手的地方上面多高（單位；畫面頂端放不下時會低一點）")]
    [SerializeField] private float riftSkyGap = 1.7f;
    [Tooltip("天上的裂隙多長（單位）")]
    [SerializeField] private float riftSkyLength = 2.4f;
    [Tooltip("玩家從天上的裂隙掉到 Boss 手上的秒數")]
    [SerializeField] private float riftDropTime = 0.22f;
    [Tooltip("抓住之後停幾秒")]
    [SerializeField] private float riftCatchPause = 0.1f;
    [Tooltip("抓著玩家在空中甩、一路往下砸的秒數")]
    [SerializeField] private float riftWhirlTime = 0.36f;
    [Tooltip("砸在地上扣多少血（不能彈、不能擋）")]
    [SerializeField] private float riftThrowDamage = 35f;
    [Tooltip("砸地時鏡頭晃多大（0～1）")]
    [SerializeField, Range(0f, 1f)] private float riftSlamShake = 0.6f;
    [Tooltip("砸地後停幾秒")]
    [SerializeField] private float riftSlamHold = 0.32f;
    [Tooltip("把玩家丟出去多遠（單位）")]
    [SerializeField] private float riftTossDistance = 2.4f;
    [Tooltip("丟出去飛幾秒")]
    [SerializeField] private float riftTossTime = 0.34f;
    [Tooltip("玩家被丟到地上後躺幾秒才爬起來（這段 Boss 也在收招）")]
    [SerializeField] private float riftGetUpTime = 0.35f;

    // Boss_Escape 動畫的格（從 1 開始；Codex 畫的 8 個姿勢）
    private const int EscapeCrouch = 1, EscapeLeap = 2, EscapeInverted = 3, EscapeTuck = 4,
                      EscapeLand = 5, EscapeBlast = 6, EscapeLaunch = 7, EscapeGlide = 8;
    private const float EscapeMinBeyond = 1.5f;  // 玩家另一邊至少要有這麼多空間才出
    private const float EscapeMinFlight = 4f;    // 一次至少飛多遠（玩家衝刺穿過 Boss、跑到牆那邊時，還是要飛出角落）
    private const float EscapeMaxSpan = 8f;      // 一次最多飛多遠（Test_A 強制出招、玩家站很遠時）
    // 投技（DuelThrowPoses 的格）：1 劈開天空、2 伸手、3 抓住、4 甩、5 翻、6 砸地、7 丟出去、8 起身
    private const int ThrowSkyCut = 1, ThrowReach = 2, ThrowCatch = 3, ThrowWhirl = 4, ThrowFlip = 5,
                      ThrowSlam = 6, ThrowToss = 7, ThrowRise = 8;
    private const float RiftSinkTime = 0.18f;    // 玩家沉進地板裂隙的秒數
    private const float RiftCloseTime = 0.22f;   // 裂隙闔上的秒數
    private const float RiftLieLift = 0.35f;     // 玩家躺在地上時腳的高度（身體才不會一半在地板下面）
    private const float RiftThrowRoom = 3.2f;    // 往前摔需要的空間（Boss 中心到牆），不夠就往後摔
    private const float RiftWallMargin = 1.9f;   // 丟出去的落點離牆至少多遠（躺著的身體不會插進牆）
    private float nextEscapeTime;
    private BossState lastEscape = BossState.Idle;
    private int escapeArt = -1;                  // -1 = 還沒查；0 = Boss.controller 裡沒有 Boss_Escape；1 = 有
    private int escapeFrame;                     // 現在擺的是 Boss_Escape 的第幾格（0 = 沒有；二階段讓劍跟著手用）
    private float nextRiftJumpTime;
    private bool riftWatching, riftCaptured, riftSinkDone, riftThrowStarted;
    private float riftHoldUntil;                 // 地板裂隙張開到什麼時候（抓到人時延長到玩家沉下去）
    private PlayerGrabbed riftGrab;

    // ───────────── 選招 ─────────────

    /// <summary>
    /// Boss 被逼到角落（背後離牆不到 escapeCornerRoom）時選一招脫身，兩招輪流（第一次隨機）。
    /// 冷卻中、玩家另一邊也沒空間、沒有姿勢圖時不出（照原本的後跳或射擊）。呼叫的地方已經確認玩家貼近。
    /// 二階段的炸地騰躍（裂地騰躍）還在冷卻時改出翻身倒射。
    /// </summary>
    private bool TryPickEscape(out BossState escape)
    {
        escape = BossState.Idle;
        if (escapeCornerRoom <= 0f || Time.time < nextEscapeTime || !CanEscapeNow()) return false;
        float x = transform.position.x;
        float dir = EscapeDirection(x);
        float roomBehind = dir > 0f ? x - minX : maxX - x;
        if (roomBehind >= escapeCornerRoom) return false;
        if ((EscapeLandX(x, dir) - PlayerX(x)) * dir < EscapeMinBeyond) return false;  // 玩家另一邊也沒空間

        if (lastEscape == BossState.VaultShot) escape = BossState.BlastJump;
        else if (lastEscape == BossState.BlastJump) escape = BossState.VaultShot;
        else escape = Random.value < 0.5f ? BossState.VaultShot : BossState.BlastJump;
        if (escape == BossState.BlastJump && isPhase2 && !RiftJumpReady()) escape = BossState.VaultShot;
        return true;
    }

    /// <summary>
    /// 一階段劍還插在地上、二階段劍拿在手上時才出（12-14 起二階段也有）。進二階段的轉場中（還沒拔劍）不出。
    /// ForceAttack（Test_A 按 G／H）也先問這裡。
    /// </summary>
    private bool CanEscapeNow() => HasEscapeArt() && (isPhase2 ? DuelSwordDrawn : !DuelSwordDrawn);

    /// <summary>二階段的裂地騰躍冷卻好了沒有</summary>
    private bool RiftJumpReady() => isPhase2 && Time.time >= nextRiftJumpTime && CanEscapeNow();

    /// <summary>二階段平常選招時，裂地騰躍的比例（冷卻中、剛脫身過 = 0）。BossController.PickPhase2Attack 用</summary>
    private float RiftJumpPickWeight() => RiftJumpReady() && Time.time >= nextEscapeTime ? riftJumpWeight : 0f;

    private bool HasEscapeArt()
    {
        if (escapeArt < 0)
        {
            escapeArt = 0;
            var animator = GetComponent<Animator>();
            var controller = animator != null ? animator.runtimeAnimatorController : null;
            if (controller != null)
                foreach (AnimationClip clip in controller.animationClips)
                    if (clip != null && clip.name == "Boss_Escape") { escapeArt = 1; break; }
            if (escapeArt == 0) Debug.LogWarning("Boss：Boss.controller 裡沒有 Escape 動畫（Boss_Escape），不出脫身招式（翻身倒射、炸地騰躍）。");
        }
        return escapeArt == 1;
    }

    /// <summary>往哪邊翻：朝玩家那邊（翻過玩家）。玩家跟 Boss 疊在一起時，往空間比較大的那邊。</summary>
    private float EscapeDirection(float x)
    {
        float dx = PlayerX(x) - x;
        if (Mathf.Abs(dx) > 0.3f) return Mathf.Sign(dx);
        return x - minX < maxX - x ? 1f : -1f;
    }

    /// <summary>
    /// 落點：玩家另一邊 escapeLandBeyond 的地方。至少飛 EscapeMinFlight（玩家跑到 Boss 背後時也往 dir 那邊飛出角落），
    /// 最多飛 EscapeMaxSpan，不會超出場地。
    /// </summary>
    private float EscapeLandX(float x, float dir)
    {
        float target = PlayerX(x) + dir * escapeLandBeyond;
        if ((target - x) * dir < EscapeMinFlight) target = x + dir * EscapeMinFlight;
        return ClampX(Mathf.Clamp(target, x - EscapeMaxSpan, x + EscapeMaxSpan));
    }

    /// <summary>二階段的秒數乘 phase2EscapeTimeScale（更快）；一階段不變</summary>
    private float EscapeTime(float seconds) => isPhase2 ? seconds * phase2EscapeTimeScale : seconds;

    // ───────────── 翻身倒射 ─────────────

    /// <summary>翻身倒射：蹲 → 跳過玩家頭頂 → 最高點頭下腳上往下射黃色扇形 → 翻滾落在另一邊</summary>
    private IEnumerator VaultShotRoutine()
    {
        if (!CanEscapeNow()) { TransitionToState(BossState.Idle); yield break; }
        nextEscapeTime = Time.time + escapeCooldown;
        lastEscape = BossState.VaultShot;
        escapeFrame = 0;

        // 1. 蹲（第 1 格），身體微微發紅。往哪邊翻在出招這一刻就決定（跟選招時一樣：往玩家那邊、翻出角落），
        //    蹲的時候玩家衝刺到 Boss 背後也不會改成往牆那邊翻
        FacePlayer();
        float dir = EscapeDirection(BodyPosition().x);
        EscapePose(EscapeCrouch);
        SetTint(0.3f);
        yield return new WaitForSeconds(EscapeTime(vaultCrouchTime));
        SetTint(0f);

        // 落點在起跳這一刻才決定（蹲的時候玩家可能移動）；最高點在起跳點和落點的正中間
        Vector2 from = BodyPosition();
        float landX = EscapeLandX(from.x, dir);
        Vector2 apex = new Vector2(Mathf.Lerp(from.x, landX, 0.5f), groundY + vaultHeight);
        FaceDirection(dir);  // 空中頭朝飛的方向

        // 2. 起跳（第 2 格）→ 快到頂點時抱膝翻（第 4 格）
        EscapePose(EscapeLeap);
        bool tucked = false;
        yield return Fly(from, apex, EscapeTime(vaultRiseTime), true, k =>
        {
            if (!tucked && k >= 0.7f) { tucked = true; EscapePose(EscapeTuck); }
        });

        // 3. 最高點頭下腳上（第 3 格）：手上閃黃光，vaultShotDelay 秒後往下對玩家射（全部黃色，可以彈）。停的時候往前飄一點
        EscapePose(EscapeInverted);
        Coroutine cue = StartCoroutine(HandFlash(vaultPalmOffset, true));
        GameObject cueRoot = telegraphs.Count > 0 ? telegraphs[telegraphs.Count - 1] : null;  // HandFlash 一開始就把光加進預告
        float hangStart = Time.time;
        float hangTime = EscapeTime(vaultHangTime);
        float shotTime = hangStart + Mathf.Min(EscapeTime(vaultShotDelay), hangTime);
        // 往前飄最多 0.3，不超過落點（貼著場地邊緣強制出招、落點很近時，不會飄出場地；Codex 審查建議）
        Vector2 hangTo = apex + new Vector2(dir * Mathf.Min(0.3f, Mathf.Abs(landX - apex.x)), 0.06f);
        bool fired = false;
        while (Time.time < hangStart + hangTime)
        {
            yield return new WaitForFixedUpdate();
            float k = Mathf.Clamp01((Time.time - hangStart) / hangTime);
            SetPosition(Vector2.Lerp(apex, hangTo, Mathf.Sin(k * Mathf.PI * 0.5f)));
            if (!fired && Time.time >= shotTime) { fired = true; FireVaultFan(); }
        }
        if (!fired) FireVaultFan();
        // 離開倒立那格時黃光也收掉：二階段停的時間比黃光（0.25 秒）短，不收的話抱膝時手掌的位置還飄著黃光（Codex 審查建議）
        if (cueRoot != null)
        {
            StopCoroutine(cue);
            RemoveTelegraph(cueRoot);
        }

        // 4. 抱膝翻滾掉下去（第 4 格），飛過玩家之後轉身面向玩家
        EscapePose(EscapeTuck);
        Vector2 fallFrom = BodyPosition();
        yield return Fly(fallFrom, new Vector2(landX, groundY), EscapeTime(vaultFallTime), false,
            k => EscapeFacePlayerFrom(Mathf.Lerp(fallFrom.x, landX, k)));

        // 5. 落地（第 5 格）
        yield return EscapeLanding(landX);
    }

    /// <summary>從倒立那格的手掌往下對玩家射扇形（全部黃色，可以彈；二階段發數多、扇形開）。玩家跟手掌差不多高時，至少斜斜往下射，最外側那發也不會往上射。</summary>
    private void FireVaultFan()
    {
        Vector2 palm = (Vector2)transform.position + new Vector2(facing * vaultPalmOffset.x, vaultPalmOffset.y);
        Vector2 aim = player != null ? (Vector2)player.position - palm : Vector2.down;
        if (aim.sqrMagnitude < 0.0001f) aim = Vector2.down;
        aim.Normalize();
        int count = Mathf.Max(1, isPhase2 ? phase2VaultBullets : vaultBullets);
        float spread = isPhase2 ? phase2VaultSpread : vaultSpread;
        // 中間那發至少比水平低「半個扇形＋5°」（至少 20°），最外側那發才不會往上飛（二階段扇形開，Codex 審查建議）
        float minDown = Mathf.Clamp(spread * 0.5f + 5f, 20f, 85f) * Mathf.Deg2Rad;
        if (aim.y > -Mathf.Sin(minDown))
        {
            float sideX = Mathf.Abs(aim.x) > 0.0001f ? Mathf.Sign(aim.x) : facing;
            aim = new Vector2(sideX * Mathf.Cos(minDown), -Mathf.Sin(minDown));
        }
        for (int i = 0; i < count; i++)
        {
            float angle = count > 1 ? Mathf.Lerp(-spread / 2f, spread / 2f, i / (float)(count - 1)) : 0f;
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * aim;
            // 子彈掛在 Boss 的上一層（跟 Fire 一樣），Boss 移動時子彈不會跟著動
            BossBullet.Spawn(palm, direction * bulletSpeed, bulletDamage, true, gameObject, this, transform.parent);
        }
    }

    // ───────────── 炸地騰躍 ─────────────

    /// <summary>炸地騰躍：手掌壓地（紅框＋紅光）→ 腳下爆炸（不能彈）→ 被炸飛過玩家頭頂、滑翔 → 落在另一邊。二階段改成裂地騰躍</summary>
    private IEnumerator BlastJumpRoutine()
    {
        if (!CanEscapeNow()) { TransitionToState(BossState.Idle); yield break; }
        if (isPhase2)
        {
            yield return RiftJumpRoutine();
            yield break;
        }
        nextEscapeTime = Time.time + escapeCooldown;
        lastEscape = BossState.BlastJump;
        escapeFrame = 0;

        // 1. 手掌壓地（第 6 格）：腳下紅框；爆炸前 parryCueLead 秒手上閃紅光。
        //    衝刺無敵只有 0.2 秒，要在紅光後 0.15～0.35 秒按（跟跳砍一樣）；看到紅光就跳、或退出紅框也躲得掉
        //    往哪邊飛在出招這一刻就決定：玩家看到紅光衝刺穿過 Boss、停在 Boss 和牆中間時，還是往空的那邊飛出角落
        FacePlayer();
        EscapePose(EscapeBlast);
        Vector2 from = BodyPosition();
        float dir = EscapeDirection(from.x);
        float blastX = from.x + facing * blastPalmOffset.x;
        SpriteRenderer mark = CreateGroundMark(blastX, blastRadius * 2f, false);
        float start = Time.time;
        float windup = Mathf.Max(blastWindup, parryCueLead);
        float cueTime = start + windup - parryCueLead;
        StartCoroutine(ParryCueAt(cueTime, blastPalmOffset, false));
        while (Time.time < start + windup)
        {
            SetTint(0.5f * Mathf.Clamp01((Time.time - start) / windup));
            UpdateGroundMark(mark, cueTime, false);
            yield return null;
        }
        SetTint(0f);
        if (mark != null) RemoveTelegraph(mark.gameObject);

        // 2. 爆炸：判定、光、灰塵、鏡頭震動、聲音
        Vector2 center = new Vector2(blastX, groundY - feetOffset + 0.3f);
        BlastHitAt(center, blastRadius, blastDamage);
        StartCoroutine(BlastBurst(center, blastRadius));
        StartCoroutine(GroundDust(blastX, blastRadius * 2.6f, 0.35f));
        CameraShake.Shake(blastShake);
        SoundManager.PlayEffect(SoundManager.BossSlashHeavy);

        // 3. 被炸飛（第 7 格）→ 快到頂點時換成滑翔（第 8 格，頭朝飛的方向）。落點照玩家現在的位置算
        float landX = EscapeLandX(from.x, dir);
        FaceDirection(dir);
        EscapePose(EscapeLaunch);
        Vector2 apex = new Vector2(Mathf.Lerp(from.x, landX, 0.4f), groundY + blastHeight);
        bool gliding = false;
        yield return Fly(from, apex, blastRiseTime, true, k =>
        {
            if (!gliding && k >= 0.55f) { gliding = true; EscapePose(EscapeGlide); }
        });
        EscapePose(EscapeGlide);
        Vector2 glideTo = new Vector2(Mathf.Lerp(from.x, landX, 0.72f), groundY + blastHeight - 0.35f);
        yield return Fly(apex, glideTo, blastGlideTime, false);

        // 4. 抱膝翻滾掉下去（第 4 格），飛過玩家之後轉身面向玩家
        EscapePose(EscapeTuck);
        Vector2 fallFrom = BodyPosition();
        yield return Fly(fallFrom, new Vector2(landX, groundY), blastFallTime, false,
            k => EscapeFacePlayerFrom(Mathf.Lerp(fallFrom.x, landX, k)));

        // 5. 落地（第 5 格）
        yield return EscapeLanding(landX);
    }

    /// <summary>爆炸：center 半徑 radius 內的玩家扣血（不能彈；衝刺無敵躲得掉，跳得夠高也打不到）</summary>
    private void BlastHitAt(Vector2 center, float radius, float damage)
    {
        if (player == null) return;
        foreach (Collider2D col in Physics2D.OverlapCircleAll(center, radius, slashHitLayers))
        {
            if (col == null || (col.transform != player && !col.transform.IsChildOf(player))) continue;
            IDamageable target = player.GetComponent<IDamageable>();
            if (target == null) target = player.GetComponentInChildren<IDamageable>();
            if (target != null) target.TakeDamage(DamageInfo.BossAttack(damage, gameObject));
            break;  // 玩家有好幾個碰撞框時也只打一次
        }
    }

    /// <summary>爆炸的光：白色中心、紅色往外擴散、一圈光環擴散到 radius，0.35 秒淡掉（畫在玩家前面）</summary>
    private IEnumerator BlastBurst(Vector2 center, float radius)
    {
        if (softSprite == null) softSprite = CreateRoundSprite(false);
        if (ringSprite == null) ringSprite = CreateRoundSprite(true);
        GameObject root = new GameObject("Ground Blast（炸地）");
        root.transform.SetParent(transform.parent, true);
        root.transform.position = center;
        telegraphs.Add(root);
        SpriteRenderer glow = AddFlashLayer(root, "Glow", softSprite, FlashSortingOrder - 3);
        SpriteRenderer ring = AddFlashLayer(root, "Ring", ringSprite, FlashSortingOrder - 2);
        SpriteRenderer core = AddFlashLayer(root, "Core", softSprite, FlashSortingOrder - 1);
        Color red = unparryableFlashColor;

        const float duration = 0.35f;
        float t = 0f;
        while (root != null && t < duration)
        {
            float k = t / duration;
            float ease = 1f - (1f - k) * (1f - k);
            glow.transform.localScale = Vector3.one * Mathf.Lerp(1f, radius * 2.4f, ease);
            glow.color = WithAlpha(red, 0.85f * (1f - k));
            ring.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, radius * 2.5f, Mathf.Sqrt(k));  // 光環半徑擴散到 radius
            ring.color = WithAlpha(Color.Lerp(Color.white, red, k), 1f - k);
            core.transform.localScale = Vector3.one * Mathf.Lerp(radius * 1.2f, 0.2f, k);
            core.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - k * 2f));
            yield return null;
            t += Time.deltaTime;
        }
        if (root != null) RemoveTelegraph(root);
    }

    // ───────────── 裂地騰躍（二階段，12-14 A） ─────────────

    /// <summary>二階段的炸地騰躍：整片地板裂開，站在地上的玩家掉進去 → 從天上的裂隙掉下來被 Boss 抓住摔（見最上面的說明）</summary>
    private IEnumerator RiftJumpRoutine()
    {
        float now = Time.time;
        nextEscapeTime = now + escapeCooldown;
        nextRiftJumpTime = now + riftJumpCooldown;
        lastEscape = BossState.BlastJump;
        escapeFrame = 0;
        riftWatching = riftCaptured = riftSinkDone = riftThrowStarted = false;
        riftGrab = null;

        // 1. 手掌壓地（第 6 格，劍舉在後面）：裂縫從手掌往兩邊的牆衝過去；整片地板紅框；裂開前 parryCueLead 秒手上閃紅光
        FacePlayer();
        EscapePose(EscapeBlast);
        Vector2 from = BodyPosition();
        float dir = EscapeDirection(from.x);
        float floor = groundY - feetOffset;
        ArenaWalls(out float leftWall, out float rightWall);
        float palmX = Mathf.Clamp(from.x + facing * blastPalmOffset.x, leftWall + 0.2f, rightWall - 0.2f);
        SpriteRenderer mark = CreateGroundMark((leftWall + rightWall) * 0.5f, rightWall - leftWall, false);
        RiftTear crackLeft = CreateRiftTear("Rift crack L（地板裂縫）");
        RiftTear crackRight = CreateRiftTear("Rift crack R（地板裂縫）");
        if (crackLeft != null) crackLeft.SetLine(new Vector2(palmX, floor), new Vector2(leftWall, floor));
        if (crackRight != null) crackRight.SetLine(new Vector2(palmX, floor), new Vector2(rightWall, floor));
        float start = Time.time;
        float windup = Mathf.Max(riftWindup, parryCueLead);
        float cueTime = start + windup - parryCueLead;
        StartCoroutine(ParryCueAt(cueTime, blastPalmOffset, false));
        while (Time.time < start + windup)
        {
            float k = Mathf.Clamp01((Time.time - start) / windup);
            SetTint(0.5f * k);
            UpdateGroundMark(mark, cueTime, false);
            float grow = Mathf.SmoothStep(0f, 1f, k / 0.6f);  // 前 6 成的時間裂到牆邊
            float crackWidth = Mathf.Lerp(0.02f, 0.07f, k);
            if (crackLeft != null) crackLeft.Set(grow, crackWidth, 0.9f);
            if (crackRight != null) crackRight.Set(grow, crackWidth, 0.9f);
            yield return null;
        }
        SetTint(0f);
        if (mark != null) RemoveTelegraph(mark.gameObject);
        if (crackLeft != null) RemoveTelegraph(crackLeft.gameObject);
        if (crackRight != null) RemoveTelegraph(crackRight.gameObject);

        // 2. 整片地板裂開：riftCaptureWindow 秒內站在地上的玩家掉進去（RiftCaptureWatch）
        RiftTear floorRift = CreateRiftTear("Floor rift（地板裂隙）");
        if (floorRift != null) floorRift.SetLine(new Vector2(leftWall, floor), new Vector2(rightWall, floor));
        riftHoldUntil = Time.time + riftCaptureWindow;
        StartCoroutine(FloorRiftLife(floorRift));
        StartCoroutine(GroundDust(palmX, blastRadius * 2.6f, 0.35f));
        CameraShake.Shake(riftRuptureShake);
        SoundManager.PlayEffect(SoundManager.BossSlashHeavy);
        riftWatching = true;
        StartCoroutine(RiftCaptureWatch(floor, riftCaptureWindow));

        // 3. 被炸到空中（第 7 格 → 第 8 格）。落點照玩家現在的位置算（沒抓到人時用）
        float landX = EscapeLandX(from.x, dir);
        FaceDirection(dir);
        EscapePose(EscapeLaunch);
        Vector2 apex = new Vector2(Mathf.Lerp(from.x, landX, 0.4f), groundY + blastHeight);
        bool gliding = false;
        yield return Fly(from, apex, EscapeTime(blastRiseTime), true, k =>
        {
            if (!gliding && k >= 0.55f) { gliding = true; EscapePose(EscapeGlide); }
        });

        // 4. 在最高點浮著等：還在收人、或玩家正在沉下去（最多等 1 秒，保險）
        EscapePose(EscapeGlide);
        float hoverStart = Time.time;
        while ((riftWatching || (riftCaptured && !riftSinkDone && RiftGrabAlive())) && Time.time - hoverStart < 1f)
        {
            SetPosition(apex + new Vector2(0f, 0.05f * Mathf.Sin((Time.time - hoverStart) * 9f)));
            yield return null;
        }

        // 5. 抓到人：投技
        if (riftCaptured && RiftGrabAlive())
        {
            yield return RiftThrowRoutine(riftGrab, apex, dir);
            yield break;
        }

        // 6. 沒抓到：滑翔 → 抱膝翻滾掉下去 → 落地（跟一階段一樣，快一點）
        Vector2 glideFrom = BodyPosition();
        Vector2 glideTo = new Vector2(Mathf.Lerp(from.x, landX, 0.72f), groundY + blastHeight - 0.35f);
        yield return Fly(glideFrom, glideTo, EscapeTime(blastGlideTime), false);
        EscapePose(EscapeTuck);
        Vector2 fallFrom = BodyPosition();
        yield return Fly(fallFrom, new Vector2(landX, groundY), EscapeTime(blastFallTime), false,
            k => EscapeFacePlayerFrom(Mathf.Lerp(fallFrom.x, landX, k)));
        yield return EscapeLanding(landX);
    }

    /// <summary>地板裂開後 window 秒內，每一格看玩家有沒有掉進去</summary>
    private IEnumerator RiftCaptureWatch(float floor, float window)
    {
        float end = Time.time + window;
        // 跟 FloorRiftLife 用同一個判斷（<）：剛好等於截止時間的那一格，裂隙開始闔上、也不會再抓人（Codex 審查建議）
        while (Time.time < end)
        {
            if (TryRiftCapture(floor)) break;
            yield return null;
        }
        riftWatching = false;
    }

    /// <summary>
    /// 玩家站在地上（沒跳、沒在衝刺、不是剛被打到的無敵中、不是弓的大招施放中）就掉進裂隙：抓住、開始往下沉。
    /// 投技的圖沒讀到時改成直接扣血。回傳 true = 這次裂開已經處理完玩家（抓到或扣血）。
    /// </summary>
    private bool TryRiftCapture(float floor)
    {
        // D 的暫停會關掉 Boss 和玩家的程式（協程還是會跑）：暫停中不抓人（Codex 審查建議）
        if (player == null || !isActiveAndEnabled) return false;
        var health = player.GetComponent<PlayerHealth>();
        var control = player.GetComponent<PlayerController>();
        if (health == null || control == null || health.IsDead || !control.isActiveAndEnabled) return false;
        if (health.ExtraInvincible || health.IsHurtInvincible) return false;
        var dash = player.GetComponent<PlayerDash>();
        if (dash != null && (dash.IsDashing || dash.IsInvincible)) return false;
        if (control.CinematicLock || !control.IsGrounded) return false;
        // 這一格剛起跳：速度已經往上，但 IsGrounded 要到下一個物理步才變 false（Codex 審查建議）
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null && rb.linearVelocity.y > 0.5f) return false;
        var box = player.GetComponent<Collider2D>();
        float bottom = box != null ? box.bounds.min.y : player.position.y;
        if (bottom > floor + riftCaptureHeight) return false;

        if (!DuelSwordRig.HasThrowArt)
        {
            health.TakeDamage(ThrowDamage());
            return true;
        }

        // 繫線（保險）：放在預告裡，Boss 換招、死掉時被清掉，玩家那邊下一格就自己放開。
        // 平常換招、死掉時 TransitionToState 會先馬上放開（ReleaseRiftGrab）
        var tether = new GameObject("Rift grab tether（抓住玩家，A）");
        tether.transform.SetParent(transform.parent, false);
        telegraphs.Add(tether);
        PlayerGrabbed grab = PlayerGrabbed.Begin(player.gameObject, this, tether, floor);
        if (grab == null)
        {
            RemoveTelegraph(tether);
            return false;
        }
        riftGrab = grab;
        riftCaptured = true;
        riftHoldUntil = Mathf.Max(riftHoldUntil, Time.time + RiftSinkTime + 0.05f);  // 裂隙等玩家沉下去才闔上
        StartCoroutine(RiftSink(grab, floor));
        return true;
    }

    /// <summary>玩家往下沉進地板裂隙（地板以下的部分看不到），之後一直藏著，直到投技開始</summary>
    private IEnumerator RiftSink(PlayerGrabbed grab, float floor)
    {
        Vector2 feet = grab.Feet;
        feet.y = Mathf.Max(feet.y, floor);
        float depth = grab.BodyHeight + 0.3f;
        grab.ClipBelow(floor);
        float t = 0f;
        while (t < RiftSinkTime)
        {
            if (!GrabAlive(grab)) yield break;
            float k = t / RiftSinkTime;
            grab.Hold(new Vector2(feet.x, feet.y - depth * k * k), 0f, 1f - k * k);
            yield return null;
            t += Time.deltaTime;
        }
        riftSinkDone = true;
        // 藏著也要每一格更新（不然玩家那邊的保險會以為 Boss 停了、自己放開）
        while (GrabAlive(grab) && !riftThrowStarted)
        {
            grab.Hold(new Vector2(feet.x, feet.y - depth), 0f, 0f);
            yield return null;
        }
    }

    /// <summary>地板裂隙：一下子整條張開（帶爆光）→ 撐到 riftHoldUntil → 闔上</summary>
    private IEnumerator FloorRiftLife(RiftTear tear)
    {
        if (tear == null) yield break;
        float start = Time.time;
        while (tear != null && Time.time < riftHoldUntil)
        {
            float age = Time.time - start;
            float open = Mathf.SmoothStep(0f, 1f, age / 0.06f);
            float flare = open * (1f - Mathf.SmoothStep(0f, 1f, (age - 0.06f) / 0.25f));
            tear.Set(1f, Mathf.Lerp(0.035f, riftFloorWidth, open), 1f, flare);
            yield return null;
        }
        yield return CloseTear(tear, riftFloorWidth, RiftCloseTime);
    }

    /// <summary>裂隙從 width 寬闔成一條線、淡掉，再刪掉</summary>
    private IEnumerator CloseTear(RiftTear tear, float width, float duration)
    {
        float start = Time.time;
        while (tear != null)
        {
            float k = (Time.time - start) / duration;
            if (k >= 1f) break;
            float close = Mathf.SmoothStep(0f, 1f, k);
            tear.Set(1f, width * (1f - close), 1f - close);
            yield return null;
        }
        if (tear != null) RemoveTelegraph(tear.gameObject);
    }

    /// <summary>砸地的裂口：沿著地板一下子裂開又闔上（約 0.33 秒）</summary>
    private IEnumerator RiftGash(Vector2 a, Vector2 b)
    {
        RiftTear tear = CreateRiftTear("Slam rift（砸地的裂口）");
        if (tear == null) yield break;
        tear.SetLine(a, b);
        float start = Time.time;
        while (tear != null)
        {
            float age = Time.time - start;
            if (age > 0.33f) break;
            float open = Mathf.SmoothStep(0f, 1f, age / 0.055f);
            float close = Mathf.SmoothStep(0f, 1f, (age - 0.1f) / 0.22f);
            tear.Set(Mathf.SmoothStep(0f, 1f, age / 0.08f), Mathf.Lerp(0.035f, 0.3f, open) * (1f - close), 1f - close, open * (1f - close));
            yield return null;
        }
        if (tear != null) RemoveTelegraph(tear.gameObject);
    }

    /// <summary>
    /// 投技：劈開天空（第 1 格）→ 玩家從天上的裂隙掉下來（第 2 格伸手）→ 抓住（第 3 格）→ 甩一圈往下砸（第 4、5 格）
    /// → 砸地扣血（第 6 格）→ 丟出去（第 7 格）→ 起身（第 8 格）。Boss 和玩家都每一格擺（玩家黏在 Boss 的手上）。
    /// 玩家中途不見了（死掉、被保險放開）時，Boss 照樣把動作做完，只是不扣血。
    /// </summary>
    private IEnumerator RiftThrowRoutine(PlayerGrabbed grab, Vector2 apex, float dir)
    {
        riftThrowStarted = true;
        escapeFrame = 0;  // 之後擺投技的姿勢（DuelThrowPoses），劍不再跟著 Boss_Escape 的手
        float floor = groundY - feetOffset;
        ArenaWalls(out float leftWall, out float rightWall);
        float side = dir >= 0f ? 1f : -1f;
        if ((side > 0f ? maxX - apex.x : apex.x - minX) < RiftThrowRoom) side = -side;  // 前面空間不夠就往後摔
        FaceDirection(side);
        if (GrabAlive(grab)) grab.Face(-side);  // 玩家面向 Boss
        SpriteRenderer grabHand = CreateGrabHandRenderer(grab);
        Vector2 center = BodyPosition();

        // 1. 劈開天空（第 1 格）：劍往上揮，Boss 伸手那邊的正上方開一道裂隙（畫面頂端放不下時低一點）
        Vector2 hover = center;
        Vector2 reach = HoldAt(ThrowReach, side, center);
        Camera cam = Camera.main;
        float skyTop = cam != null && cam.orthographic ? cam.transform.position.y + cam.orthographicSize - 0.5f : float.PositiveInfinity;
        // 伸手的地方上面連 1 格都放不下（炸飛高度 blastHeight 調很高時）：劈天空的時候 Boss 往下降，裂隙才在畫面裡（Codex 審查建議）
        float lack = Mathf.Min(reach.y + 1f - skyTop, center.y - groundY);
        if (lack > 0f)
        {
            center.y -= lack;
            reach.y -= lack;
        }
        float skyY = Mathf.Max(Mathf.Min(reach.y + riftSkyGap, skyTop), reach.y + 1f);
        RiftTear sky = CreateRiftTear("Sky rift（天上的裂隙）");
        if (sky != null)
            sky.SetLine(new Vector2(reach.x - side * riftSkyLength * 0.5f, skyY), new Vector2(reach.x + side * riftSkyLength * 0.5f, skyY));
        SoundManager.PlayEffect(SoundManager.BossSlash);
        duel.Trail(true);
        const float CutTime = 0.16f, OpenTime = 0.24f, SkyWidth = 0.34f;
        float t0 = Time.time;
        while (Time.time - t0 < OpenTime)
        {
            float u = Time.time - t0;
            SetPosition(Vector2.Lerp(hover, center, Mathf.SmoothStep(0f, 1f, u / OpenTime)));
            duel.ShowThrow(ThrowSkyCut, side, Mathf.Lerp(100f, 190f, Mathf.SmoothStep(0f, 1f, u / CutTime)));
            if (sky != null)
                sky.Set(Mathf.SmoothStep(0f, 1f, u / 0.12f), Mathf.Lerp(0.05f, SkyWidth, Mathf.SmoothStep(0f, 1f, u / OpenTime)), 1f, 1f - u / OpenTime);
            if (GrabAlive(grab)) grab.Hold(grab.Feet, 0f, 0f);  // 還藏著
            yield return null;
        }
        duel.Trail(false);

        // 2. 伸手（第 2 格）：玩家從天上的裂隙掉下來（裂隙上面的部分看不到），掉進 Boss 的手裡
        if (GrabAlive(grab)) grab.ClipAbove(skyY);
        SoundManager.PlayEffect(SoundManager.GateWhoosh);
        Vector2 dropFrom = new Vector2(reach.x, skyY);
        t0 = Time.time;
        while (true)
        {
            float k = Mathf.Clamp01((Time.time - t0) / Mathf.Max(0.01f, riftDropTime));
            SetPosition(center);
            duel.ShowThrow(ThrowReach, side);
            if (sky != null) sky.Set(1f, SkyWidth, 1f);
            if (GrabAlive(grab))
                grab.Hold(Vector2.Lerp(dropFrom, duel.ThrowHold(ThrowCatch, side), k * k), 0f, Mathf.Clamp01(k / 0.25f));
            if (k >= 1f) break;
            yield return null;
        }

        // 3. 抓住（第 3 格）：手上一閃、鏡頭小晃，停一下；天上的裂隙闔上
        StartCoroutine(BlastBurst(duel.ThrowHold(ThrowCatch, side), 0.45f));
        CameraShake.Shake(0.25f);
        StartCoroutine(CloseTear(sky, SkyWidth, 0.2f));
        t0 = Time.time;
        while (Time.time - t0 < riftCatchPause)
        {
            SetPosition(center);
            duel.ShowThrow(ThrowCatch, side);
            ShowGrabHand(grabHand, ThrowCatch, side);
            if (GrabAlive(grab)) grab.Hold(duel.ThrowHold(ThrowCatch, side), 0f);
            yield return null;
        }
        if (GrabAlive(grab)) grab.Unclip();

        // 4. 甩一圈往下砸（第 4 格 → 第 5 格）：Boss 從空中往前下方落，玩家繞著 Boss 的手轉一圈多，最後橫躺
        Vector2 slamPos = new Vector2(ClampX(center.x + side * 0.9f), groundY);
        SoundManager.PlayEffect(SoundManager.BossSlash, 0.8f);
        t0 = Time.time;
        while (true)
        {
            float k = Mathf.Clamp01((Time.time - t0) / Mathf.Max(0.01f, riftWhirlTime));
            int cell = k < 0.45f ? ThrowWhirl : ThrowFlip;
            SetPosition(new Vector2(Mathf.Lerp(center.x, slamPos.x, k), Mathf.Lerp(center.y, slamPos.y, k * k)));
            duel.ShowThrow(cell, side);
            ShowGrabHand(grabHand, cell, side);
            if (GrabAlive(grab))
            {
                float angle = -side * 450f * Mathf.SmoothStep(0f, 1f, k);
                Vector2 feet = duel.ThrowHold(cell, side);
                // 身體越接近橫躺，腳要離地板越高（身體才不會插進地板）
                feet.y = Mathf.Max(feet.y, floor + RiftLieLift * Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad)));
                grab.Hold(feet, angle);
            }
            if (k >= 1f) break;
            yield return null;
        }
        // 等 Boss 真的落到地上再砸（MovePosition 要到下一個物理步才生效）：Boss 的圖、抓人的手、玩家才不會錯開一格（Codex 審查建議）
        yield return new WaitForFixedUpdate();

        // 5. 砸地（第 6 格）：扣血、鏡頭大晃、地上裂一道口子
        Vector2 slamFeet = HoldAt(ThrowSlam, side, slamPos);
        slamFeet.y = floor + RiftLieLift;  // 玩家橫躺：腳（圖的基準點）在身體厚度的中間，抓人的手在它下面一點、貼著地板
        SetPosition(slamPos);
        duel.ShowThrow(ThrowSlam, side);
        ShowGrabHand(grabHand, ThrowSlam, side);
        if (GrabAlive(grab))
        {
            grab.Hold(slamFeet, -side * 90f, 1f, 0.9f);
            var health = player != null ? player.GetComponent<PlayerHealth>() : null;
            // 被摔死時 PlayerHealth 會先放開玩家（再發出死亡事件）；這行是保險
            if (health != null) health.TakeDamage(ThrowDamage());
            if (grab.IsDead) grab.Release(new Vector2(slamFeet.x, floor));
        }
        CameraShake.Shake(riftSlamShake);
        SoundManager.PlayEffect(SoundManager.BossSlashHeavy);
        StartCoroutine(GroundDust(slamFeet.x + side * 0.7f, 3f, 0.4f));
        StartCoroutine(RiftGash(new Vector2(slamFeet.x - side * 0.3f, floor), new Vector2(slamFeet.x + side * 2.2f, floor)));
        t0 = Time.time;
        while (Time.time - t0 < riftSlamHold)
        {
            SetPosition(slamPos);
            duel.ShowThrow(ThrowSlam, side);
            ShowGrabHand(grabHand, ThrowSlam, side);
            if (GrabAlive(grab)) grab.Hold(slamFeet, -side * 90f, 1f, Mathf.Lerp(0.9f, 1f, (Time.time - t0) / riftSlamHold));
            yield return null;
        }

        // 6. 丟出去（第 7 格）：玩家飛出去、在空中翻一圈，躺在地上
        ShowGrabHand(grabHand, 0, side);
        float tossX = Mathf.Clamp(slamFeet.x + side * riftTossDistance, leftWall + RiftWallMargin, rightWall - RiftWallMargin);
        Vector2 tossTo = new Vector2(tossX, floor + RiftLieLift);
        SoundManager.PlayEffect(SoundManager.GateWhoosh, 0.7f);
        t0 = Time.time;
        while (true)
        {
            float k = Mathf.Clamp01((Time.time - t0) / Mathf.Max(0.01f, riftTossTime));
            SetPosition(slamPos);
            duel.ShowThrow(ThrowToss, side);
            if (GrabAlive(grab))
                grab.Hold(Vector2.Lerp(slamFeet, tossTo, k) + Vector2.up * (4f * 1.3f * k * (1f - k)), -side * (90f + 360f * k));
            if (k >= 1f) break;
            yield return null;
        }
        if (GrabAlive(grab)) StartCoroutine(GroundDust(tossX + side * 0.6f, 1.8f, 0.3f));

        // 7. 起身（第 8 格）：玩家躺一下、從躺著轉回站著，之後放開（站在地上、面向 Boss）
        const float StandTime = 0.12f;
        t0 = Time.time;
        while (Time.time - t0 < riftGetUpTime + StandTime)
        {
            float u = Time.time - t0;
            SetPosition(slamPos);
            duel.ShowThrow(u < StandTime ? ThrowToss : ThrowRise, side);
            if (GrabAlive(grab))
            {
                float rise = Mathf.SmoothStep(0f, 1f, (u - riftGetUpTime) / StandTime);
                grab.Hold(new Vector2(tossX, Mathf.Lerp(floor + RiftLieLift, floor, rise)), -side * 90f * (1f - rise));
            }
            yield return null;
        }
        if (GrabAlive(grab)) grab.Release(new Vector2(tossX, floor));
        riftGrab = null;

        // 8. 收招：Boss 起身（第 8 格）後回待機
        duel.ShowThrow(ThrowRise, side);
        yield return new WaitForSeconds(Rec(escapeLandRecovery));
        TransitionToState(BossState.Idle);
    }

    private static bool GrabAlive(PlayerGrabbed grab) => grab != null && !grab.Released;
    private bool RiftGrabAlive() => GrabAlive(riftGrab);

    /// <summary>
    /// 換招、硬直、死掉時馬上放開被投技抓住的玩家（BossController.TransitionToState 呼叫）。
    /// 不等預告裡的繫線被刪掉（Destroy 要到這一格最後才生效）：D 的勝利、敗北流程可能在同一格就暫停整個場景（Codex 審查建議）
    /// </summary>
    private void ReleaseRiftGrab()
    {
        PlayerGrabbed grab = riftGrab;
        riftGrab = null;
        riftWatching = false;
        if (GrabAlive(grab)) grab.Release();
    }

    /// <summary>
    /// 投技的傷害：不能彈、也不能擋（DamageInfo.BossAttack 會被大劍的格擋減到 2 成，所以不用它）。
    /// 被抓的時候大劍的程式是關著的，本來就擋不了；投技圖沒讀到、直接扣血的時候也一樣擋不了（Codex 審查建議）
    /// </summary>
    private DamageInfo ThrowDamage() => new DamageInfo(riftThrowDamage, gameObject);

    /// <summary>投技第 cell 格抓人的手：Boss 中心在 bossCenter 時會在哪裡（事先算位置用）</summary>
    private Vector2 HoldAt(int cell, float side, Vector2 bossCenter) =>
        (Vector2)(duel.ThrowHold(cell, side) - transform.position) + bossCenter;

    /// <summary>牆的位置（場地可以走的範圍再往外 Boss 半個身體＋wallMargin）。地板裂隙從這面牆開到那面牆</summary>
    private void ArenaWalls(out float leftWall, out float rightWall)
    {
        float half = bodyCollider != null ? bodyCollider.bounds.extents.x : 0.5f;
        leftWall = minX - half - wallMargin;
        rightWall = maxX + half + wallMargin;
    }

    /// <summary>裂隙畫在玩家前面（玩家沉進去、從裡面掉出來時，被裂口蓋住的部分看起來在裂隙裡）</summary>
    private RiftTear CreateRiftTear(string label)
    {
        var anim = player != null ? player.GetComponent<PlayerAnimator>() : null;
        SpriteRenderer front = anim != null && anim.visual != null ? anim.visual : spriteRenderer;
        int layer = front != null ? front.sortingLayerID : 0;
        int order = anim != null && anim.visual != null ? anim.visual.sortingOrder + 1 : 11;
        RiftTear tear = RiftTear.Create(transform.parent, spriteRenderer, layer, order, label);
        if (tear != null) telegraphs.Add(tear.gameObject);
        return tear;
    }

    /// <summary>抓人的手的補丁（畫在玩家前面，看起來抓著玩家的腳）。放在預告裡，換招時一起清掉</summary>
    private SpriteRenderer CreateGrabHandRenderer(PlayerGrabbed grab)
    {
        var go = new GameObject("Grab hand（投技抓人的手，A）");
        go.transform.SetParent(transform.parent, false);
        telegraphs.Add(go);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = duel.BodyMaterial;
        sr.sortingLayerID = grab != null ? grab.VisualLayer : spriteRenderer.sortingLayerID;
        sr.sortingOrder = (grab != null ? grab.VisualOrder : 10) + 1;
        sr.enabled = false;
        return sr;
    }

    /// <summary>擺抓人的手的補丁（cell = 0：藏起來）</summary>
    private void ShowGrabHand(SpriteRenderer sr, int cell, float side)
    {
        if (sr == null) return;
        if (cell <= 0 || !duel.TryGetGrabHand(cell, side, out Sprite patch, out Vector3 at))
        {
            sr.enabled = false;
            return;
        }
        sr.sprite = patch;
        sr.flipX = side < 0f;
        sr.transform.position = new Vector3(at.x, at.y, sr.transform.position.z);
        sr.enabled = true;
    }

    // ───────────── 共用 ─────────────

    private void EscapePose(int frame)
    {
        escapeFrame = frame;
        if (animationDriver != null) animationDriver.HoldFrame("Escape", frame);
        SyncEscapeBlade();
    }

    /// <summary>二階段拿著劍時，劍跟著脫身姿勢的手（12-14）。一階段劍插在地上，不理會</summary>
    private void SyncEscapeBlade()
    {
        if (escapeFrame > 0 && DuelSwordDrawn) duel.FollowEscape(escapeFrame, facing);
    }

    /// <summary>Boss 現在的位置（Rigidbody 的位置；transform 開了插值，會慢一格）</summary>
    private Vector2 BodyPosition() => body != null ? body.position : (Vector2)transform.position;

    /// <summary>面向指定方向（飛過玩家的途中頭朝飛的方向；FacePlayerFrom 會一直轉向玩家）</summary>
    private void FaceDirection(float dir)
    {
        facing = dir >= 0f ? 1f : -1f;
        if (spriteRenderer != null) spriteRenderer.flipX = facing < 0f;  // 圖預設面向右
        if (firePoint != null)
            firePoint.position = transform.position + new Vector3(facing * firePointOffset.x, firePointOffset.y, 0f);
        SyncEscapeBlade();
    }

    /// <summary>面向玩家（脫身招式用：二階段轉身時劍也跟著換手的位置）</summary>
    private void EscapeFacePlayerFrom(float x)
    {
        float before = facing;
        FacePlayerFrom(x);
        if (facing != before) SyncEscapeBlade();
    }

    /// <summary>
    /// 空中從 from 飛到 to（x 等速）。rising = 往上（越接近終點越慢，像跳到頂點）；不然往下（越掉越快）。
    /// onStep 每一格拿到進度 0～1（換姿勢、轉身用）。
    /// </summary>
    private IEnumerator Fly(Vector2 from, Vector2 to, float duration, bool rising, System.Action<float> onStep = null)
    {
        float t = 0f;
        while (t < duration)
        {
            yield return new WaitForFixedUpdate();
            t += Time.fixedDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            float ky = rising ? 1f - (1f - k) * (1f - k) : k * k;
            SetPosition(new Vector2(Mathf.Lerp(from.x, to.x, k), Mathf.Lerp(from.y, to.y, ky)));
            onStep?.Invoke(k);
        }
        SetPosition(to);
    }

    /// <summary>落地（第 5 格）：腳下揚起一點灰塵，面向玩家，收招後回待機</summary>
    private IEnumerator EscapeLanding(float x)
    {
        SetPosition(new Vector2(x, groundY));
        EscapePose(EscapeLand);
        EscapeFacePlayerFrom(x);
        StartCoroutine(GroundDust(x, 2.2f, 0.3f));
        yield return new WaitForSeconds(Rec(escapeLandRecovery));
        TransitionToState(BossState.Idle);
    }

    /// <summary>地上往左右散開的灰塵（跟跳砍落地的衝擊波一樣的畫法，寬度、時間可以調）</summary>
    private IEnumerator GroundDust(float x, float width, float duration)
    {
        if (softSprite == null) softSprite = CreateRoundSprite(false);
        GameObject go = new GameObject("Escape Dust（灰塵）");
        go.transform.SetParent(transform.parent, true);
        go.transform.position = new Vector3(x, groundY - feetOffset + 0.05f, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = softSprite;
        sr.sortingOrder = (spriteRenderer != null ? spriteRenderer.sortingOrder : 5) + 1;  // 畫在 Boss 腳前面
        telegraphs.Add(go);

        float t = 0f;
        while (go != null && t < duration)
        {
            float k = t / duration;
            float ease = 1f - (1f - k) * (1f - k);
            go.transform.localScale = new Vector3(Mathf.Lerp(0.6f, width, ease), Mathf.Lerp(0.45f, 0.15f, ease), 1f);
            sr.color = new Color(1f, 0.93f, 0.8f, 0.8f * (1f - k));  // 偏暖的白色（塵土）
            yield return null;
            t += Time.deltaTime;
        }
        if (go != null) RemoveTelegraph(go);
    }
}
