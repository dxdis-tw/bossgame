using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 弓的大招的可調數值（A，12-03；12-07 照參考影片重做施放流程）。放在 BowWeapon 的「大招」欄位：
/// 雙擊 Bow.prefab → Inspector 的 Bow Weapon → Ultimate（點小三角形展開）→ 改 → Ctrl+S。
/// 12-07 拿掉的欄位：appearTime（換成 gatherTime＋forgeTime）、holdTime（換成 fullDrawTime）
/// </summary>
[System.Serializable]
public class BowUltimateSettings
{
    [Header("大招條")]
    [Tooltip("大招條要累積到多少才能放。射中造成多少傷害就累積多少（拉滿的箭 20 → 5 箭）。跟打刀一樣 100")]
    [Min(1f)] public float chargeRequired = 100f;

    [Header("施放（秒）：聚光 → 成劍 → 拉弓化箭 → 拉滿 → 放箭 → 收勢（12-07 照參考影片重做）")]
    [Tooltip("聚光：背景暗下來、背後出現紅色法陣、紅色光點往手上聚、手前長出一顆光球。0 = 跳過")]
    [Min(0f)] public float gatherTime = 0.35f;
    [Tooltip("成劍：一道紅光從天上落到手上，螺旋劍從柄頭開始一路長出來，劍尖一閃。0 = 跳過（劍憑空出現，12-03 的做法）")]
    [Min(0f)] public float forgeTime = 0.25f;
    [Tooltip("拉弓：把劍往後拉滿、劍開始轉；前半段劍會拉長變細，化成箭")]
    [Min(0.01f)] public float drawTime = 0.4f;
    [Tooltip("拉滿：劍尖十字星芒、紅色電光、劍尖前面出現側面的法陣，停一下才放。0 = 拉滿馬上放")]
    [Min(0f)] public float fullDrawTime = 0.2f;
    [Tooltip("放箭後拉弓姿勢再維持幾秒，才解除鎖定（和無敵）")]
    [Min(0f)] public float followThroughTime = 0.25f;
    [Tooltip("從按下到收勢結束都無敵（12-03 使用者決定：施放中站著不能動，所以給無敵）")]
    public bool invincibleWhileCasting = true;

    [Header("暗場與鏡頭（12-07）")]
    [Tooltip("從按下到爆炸，背景暗到多少（0 = 不變暗；0.55 = 畫面中間暗 55%，四周更暗）。角色、Boss、子彈不會變暗")]
    [Range(0f, 0.7f)] public float castDarkness = 0.55f;
    [Tooltip("施放時鏡頭推近多少（0 = 不推，0.06 = 拉近 6%），放箭後彈回。只有 Main、Test_D 有，Test_A 沒反應")]
    [Range(0f, 0.3f)] public float castZoom = 0.06f;

    [Header("螺旋劍（射出去的箭）")]
    [Tooltip("剛成形時劍的長度（單位）。角色身高約 1.5")]
    [Min(0.1f)] public float swordLength = 1.3f;
    [Tooltip("化成箭之後的長度（單位），也是射出去的長度。一般的箭 0.8")]
    [Min(0.1f)] public float arrowLength = 1.6f;
    [Tooltip("化成箭之後的粗細：1 = 跟剛成形的劍一樣的比例，越小越細長")]
    [Range(0.3f, 1f)] public float arrowThickness = 0.7f;
    [Tooltip("飛行速度（單位／秒）。一般的箭拉滿是 30")]
    [Min(1f)] public float arrowSpeed = 34f;
    [Tooltip("最多飛幾秒，時間到還沒打到東西就在空中爆炸")]
    [Min(0.05f)] public float maxFlightTime = 0.9f;
    [Tooltip("施放時的光的顏色：聚光的光點和光球、天上落下的紅光、成劍的光、電光、星芒（法陣是畫好的紅色，不受影響）。" +
             "參考影片：施放是紅色，飛出去變藍色")]
    public Color castColor = new Color(1f, 0.24f, 0.18f, 1f);
    [Tooltip("飛出去之後的光的顏色：拖尾、漩渦環、命中的光、爆炸的光柱和衝擊環。劍本身固定是銀色劍身、金色護手；" +
             "劍後面的光暈固定是深藍色（太亮會看不到劍）。刻意用淡藍白，避開 Boss 子彈的金色和紅色")]
    public Color color = new Color(0.62f, 0.9f, 1f, 1f);
    [Tooltip("飛的時候、爆炸時，把碰到的 Boss 子彈打散")]
    public bool clearBullets = true;

    [Header("命中與爆炸")]
    [Tooltip("插進 Boss 時的傷害")]
    [Min(0f)] public float impactDamage = 20f;
    [Tooltip("插進去後幾秒爆炸（12-03 使用者選 0.3 秒自動爆）。這段時間天上有一道光慢慢照下來")]
    [Min(0f)] public float detonateDelay = 0.3f;
    [Tooltip("爆炸傷害：半徑內每個會受傷的東西各扣一次，不會打到玩家。插入 20＋爆炸 70 = 90，跟打刀的大招一樣（Boss 300 血）")]
    [Min(0f)] public float explosionDamage = 70f;
    [Tooltip("爆炸半徑（單位，傷害的範圍）。Boss 的身體大約寬 0.65、高 1.4")]
    [Min(0.1f)] public float explosionRadius = 2.4f;
    [Tooltip("爆炸的畫面比傷害範圍大幾倍（只影響畫面，不影響傷害）")]
    [Min(0.3f)] public float explosionVisualScale = 1.5f;
    [Tooltip("爆炸的火球從出現到散掉幾秒（白藍光球 → 橘紅火球 → 粉紅 → 紫色淡掉）")]
    [Min(0.2f)] public float explosionDuration = 1.3f;

    [Header("手感")]
    [Tooltip("放箭時角色往後退的速度（單位／秒，退 0.1 秒）。0 = 不退")]
    [Min(0f)] public float releaseKnockback = 4f;
    [Tooltip("放箭時鏡頭震動（0～1）。只有 Main、Test_D 有鏡頭震動，Test_A 沒反應")]
    [Range(0f, 1f)] public float releaseShake = 0.35f;
    [Tooltip("爆炸時鏡頭震動（0～1）")]
    [Range(0f, 1f)] public float explosionShake = 1f;
    [Tooltip("爆炸時鏡頭往前推近多少（0～0.3）")]
    [Range(0f, 0.3f)] public float explosionPunch = 0.12f;
    [Tooltip("爆炸時整個畫面閃白的亮度（0 = 不閃）")]
    [Range(0f, 1f)] public float screenFlash = 0.45f;
}

/// <summary>
/// 弓的大招「幻想崩壞箭」（A，12-03；12-07 照使用者給的參考影片重做）。靈感：把螺旋劍當箭射出去，再讓它爆炸。
/// 參考影片只借演出的順序和鏡頭（聚光 → 成劍 → 化箭 → 拉滿 → 放箭 → 飛行 → 爆炸），人物、劍、法陣、特效都是我們自己的。
/// BowWeapon.Awake 會自動加上這個元件（不用改 Bow.prefab）；數值在 BowWeapon 的「大招」欄位（BowUltimateSettings）。
///
/// 大招條（做法照 B 的 UchigatanaComboAttack：大招條由「目前拿著的武器」自己管）：
///   - 拿弓時，射中東西造成多少傷害就累積多少（收 GameEvents.PlayerDamageDealt，箭打到東西時會發）
///   - 用 GameEvents.RaiseUltimateChargeChanged 發給 D 的 HUD；換武器、開新的一場時接著用 GameEvents.UltimateCharge 的值
///   - 大招自己造成的傷害不累積
/// 按鍵：鍵盤 R、手把 R2（跟打刀一樣，12-03 全隊配置）。條滿、在地上、可以動、沒在衝刺時才能放；拉弓拉到一半也可以放。
///
/// 流程（12-07，每一段的秒數都在 Inspector 調，0 = 跳過那一段）：
///   0. 按下：背景暗下來、鏡頭慢慢推近（BowUltimateStage）
///   1. 聚光：背後出現轉動的紅色法陣、紅色光點往手上聚、手前長出一顆光球
///   2. 成劍：一道紅光從天上落到手上，螺旋劍從柄頭開始一路長出來（前緣發光、掉火花），劍尖一閃
///   3. 拉弓化箭：往後拉滿、劍越轉越快；前半段劍拉長變細（劍身閃過一道白光）
///   4. 拉滿：劍尖十字星芒、身上和劍上竄紅色電光、劍尖前面出現側面的法陣，停一下
///   5. 放箭：UltimateArrow 飛出去；弦上爆光、兩個法陣爆開、速度線、腳下颳風、往後退、鏡頭彈回
///   6. 收勢：拉弓姿勢再留一下，解除鎖定
///   之後由 UltimateArrow 負責：飛行 → 插進 Boss → 天上的光照下來 → 爆炸（光柱、火球 6 格）→ 暗場亮回來
///   施放中鎖移動、無敵（PlayerHealth.ExtraInvincible）、一般的弓不能拉（BowWeapon.UltimateCasting）。
/// 放箭前被打斷（D 的暫停會關掉元件、Test_A 按 Q 收弓、玩家死掉）→ 還原所有狀態、暗場亮回來、大招條退還。箭射出去之後就不受影響。
/// 不改 Time.timeScale（D 的暫停、頓幀、勝利慢動作都靠它，自己改會打架）。
/// </summary>
public class BowUltimate : MonoBehaviour
{
    const float PullDistance = 0.3f;           // 剛開始拉時，螺旋劍比拉滿時前面多少（單位）
    const float RecoilPushTime = 0.1f;         // 放箭後往後退幾秒
    const float DrawSpinTurnsPerSecond = 3f;   // 拉滿時螺旋劍每秒轉幾圈（拉弓時從 0 慢慢加快）
    const float StretchPortion = 0.45f;        // 拉弓的前幾成時間裡，劍拉長變細（化成箭）
    const float BackSigilSize = 1.9f;          // 背後法陣的直徑（單位）。角色身高約 1.5
    const float BackSigilAhead = 0.35f;        // 背後法陣的中心在成劍的位置前面多少（單位，大約在弓的位置）
    const float BackSigilSpin = 55f;           // 背後法陣每秒轉幾度
    const float FrontSigilSize = 0.95f;        // 拉滿時劍尖前面法陣的直徑（單位）
    const float FrontSigilSquash = 0.3f;       // 劍尖前面的法陣是從側面看的（壓扁成橢圓）
    const float FrontSigilSpin = 360f;         // 劍尖前面的法陣每秒轉幾度
    const float BoltInterval = 0.035f;         // 電光每隔幾秒換一次形狀
    const float MoteInterval = 0.018f;         // 聚光時每隔幾秒生一個光點

    BowWeapon bow;
    PlayerController controller;
    PlayerAnimator animator;
    PlayerDash dash;
    PlayerParry parry;
    PlayerHealth health;
    Rigidbody2D body;
    Collider2D bodyCollider;
    InputAction ultimateAction;

    float charge;
    bool initialized;
    Coroutine castRoutine;
    bool casting;      // 按下到收勢結束
    bool released;     // 箭已經射出去了（之後被打斷也不退還）
    bool arrowAlive;   // 箭還在飛、還沒爆：這段時間的傷害不累積大招條
    bool ownsMovement, ownsInvincible, ownsAim;
    BowUltimateStage stage;   // 暗場和鏡頭推近：放箭時交給箭（爆炸時才亮回來）

    // 弦上的螺旋劍：掛在角色的 Visual 底下，跟著翻面、後仰、後座。
    // 前後順序：深藍光暈（9）→ 角色（10）→ 劍的深色描邊（11）→ 劍（12）→ 劍上的白光、成劍的光（13）
    Transform castRoot;
    SpriteRenderer castSword, castOutline, castAura, castSheen, forgeGlow;
    float castLength = 1.3f, castWidth = 1.3f;   // 劍的長、粗（劍的圖在 scale 1 時長 1、粗 0.25 單位）
    float castSpin;

    // 施放特效（世界座標，掛在 FxParent 底下，每一格由 CastRoutine 擺位置）
    // 前後順序：背後的法陣（8）→ 角色（10）→ 光球、劍尖前面的法陣（13）→ 星芒、紅色電光（14）→ 電光的白芯（15）
    Transform castFx, frontSigilRoot;
    SpriteRenderer backSigil, orb, frontSigil, tipStar;
    LineRenderer[] bolts;   // 3 道電光，每道一條粗的紅光（偶數）＋一條細的白芯（奇數）
    float sigilClock;       // 法陣轉了多久（秒）

    static readonly BowUltimateSettings DefaultSettings = new BowUltimateSettings();

    BowUltimateSettings Settings => bow != null && bow.ultimate != null ? bow.ultimate : DefaultSettings;
    float ChargeMaximum => Mathf.Max(1f, Settings.chargeRequired);

    /// <summary>正在放大招（按下到收勢結束）</summary>
    public bool IsCasting => casting;
    /// <summary>目前的大招條</summary>
    public float CurrentCharge => charge;
    /// <summary>大招條滿了</summary>
    public bool IsReady => charge >= ChargeMaximum;

    /// <summary>特效、箭掛在哪：玩家的上一層（Main 的戰鬥場地，重來、回標題時一起刪掉）；Test_A 的玩家在最外層 → null</summary>
    Transform FxParent => controller != null ? controller.transform.parent : null;

    /// <summary>角色圖的繪製順序（10）</summary>
    int BaseOrder => animator != null && animator.visual != null ? animator.visual.sortingOrder : 10;

    /// <summary>角色圖的 Sorting Layer</summary>
    int VisualLayer => animator != null && animator.visual != null ? animator.visual.sortingLayerID : 0;

    void Awake()
    {
        bow = GetComponent<BowWeapon>();
        controller = GetComponentInParent<PlayerController>();
        if (controller != null)
        {
            animator = controller.GetComponent<PlayerAnimator>();
            dash = controller.GetComponent<PlayerDash>();
            parry = controller.GetComponent<PlayerParry>();
            health = controller.GetComponent<PlayerHealth>();
            body = controller.GetComponent<Rigidbody2D>();
            bodyCollider = controller.GetComponent<Collider2D>();
        }

        // 鍵盤 R、手把 R2（跟打刀的大招一樣）。不放進全隊共用的 InputSystem_Actions
        ultimateAction = new InputAction("BowUltimate", InputActionType.Button, "<Keyboard>/r");
        ultimateAction.AddBinding("<Gamepad>/rightTrigger");
    }

    void Start()
    {
        // 螺旋劍、法陣、爆炸的圖、材質、聲音先準備好（第一次放大招時才做會卡一下）
        if (controller != null) BowUltimateFx.WarmUp();

        // 換武器、開新的一場：接著用目前的大招條（D 開新的一場時會先歸零）
        charge = Mathf.Clamp(GameEvents.UltimateCharge.Current, 0f, ChargeMaximum);
        initialized = true;
        PublishCharge();
    }

    void OnEnable()
    {
        GameEvents.PlayerDamageDealt += OnDamageDealt;
        ultimateAction?.Enable();
        if (initialized) PublishCharge();
    }

    void OnDisable()
    {
        GameEvents.PlayerDamageDealt -= OnDamageDealt;
        ultimateAction?.Disable();
        CancelCast();   // D 的暫停、收起弓、換武器：還沒放箭的話大招條退還
    }

    void OnDestroy()
    {
        ultimateAction?.Dispose();
        if (castRoot != null) Destroy(castRoot.gameObject);
        if (castFx != null) Destroy(castFx.gameObject);
        if (stage != null) stage.FadeOut(0.25f);
    }

    void Update()
    {
        if (controller == null || ultimateAction == null) return;

        if (casting)
        {
            if (health != null && health.IsDead) CancelCast();   // 施放中死掉（沒開無敵時才可能）
            return;
        }
        if (ultimateAction.WasPressedThisFrame() && CanStart()) StartCast();
    }

    bool CanStart()
    {
        return charge >= ChargeMaximum && !arrowAlive
               && controller.enabled && controller.CanMove && controller.IsGrounded && Time.timeScale > 0f
               && (dash == null || !dash.IsDashing)
               && (parry == null || !parry.IsParrying)
               && (health == null || !health.IsDead);
    }

    // ───────────── 大招條 ─────────────

    void OnDamageDealt(float damage)
    {
        if (!initialized || casting || arrowAlive) return;   // 大招自己的傷害不累積
        if (health != null && health.IsDead) return;
        if (float.IsNaN(damage) || float.IsInfinity(damage)) return;
        charge = Mathf.Clamp(charge + Mathf.Max(0f, damage), 0f, ChargeMaximum);
        PublishCharge();
    }

    void PublishCharge() => GameEvents.RaiseUltimateChargeChanged(charge, ChargeMaximum);

    /// <summary>【測試用】大招條直接加滿（Test_A 按 U）</summary>
    public void DebugFillCharge()
    {
        charge = ChargeMaximum;
        initialized = true;
        PublishCharge();
    }

    // ───────────── 施放 ─────────────

    void StartCast()
    {
        // 扣光大招條（D 的 HUD 看到一下子少超過一半，會閃一下表示「用掉了」）
        charge = 0f;
        PublishCharge();

        casting = true;
        released = false;

        // 一般的弓：取消拉到一半的箭，施放中不能拉
        if (bow != null)
        {
            bow.CancelDrawForUltimate();
            bow.UltimateCasting = true;
        }

        // 鎖移動（跟打刀的大招一樣：只在原本可以動時鎖，結束時只還原自己鎖的）
        if (controller.CanMove)
        {
            controller.CanMove = false;
            ownsMovement = true;
        }
        StopHorizontal();

        if (Settings.invincibleWhileCasting && health != null)
        {
            health.ExtraInvincible = true;
            ownsInvincible = true;
        }

        if (animator != null)
        {
            animator.IsAiming = true;
            animator.AimCharge = 0f;
            ownsAim = true;
        }

        castRoutine = StartCoroutine(CastRoutine());
    }

    /// <summary>
    /// 施放流程（一步一步在 CastSteps）。途中出錯（例外）的話，協程會直接停在那裡：
    /// 照「被打斷」收拾（還原移動和無敵、暗場亮回來、還沒射出去就退還大招條），不然玩家會一直被鎖住、一直無敵
    /// </summary>
    IEnumerator CastRoutine()
    {
        IEnumerator steps = CastSteps();
        while (true)
        {
            bool more;
            try
            {
                more = steps.MoveNext();
            }
            catch (System.Exception e)
            {
                Debug.LogException(e, this);
                AbortCast();
                yield break;
            }
            if (!more) break;
            yield return steps.Current;
        }
        EndCast();
    }

    IEnumerator CastSteps()
    {
        BowUltimateSettings s = Settings;
        int dir = controller.FacingDirection >= 0 ? 1 : -1;
        Color cast = s.castColor;
        Color hot = Color.Lerp(cast, Color.white, 0.55f);   // 紅光最亮的地方（偏白）
        int behindOrder = BaseOrder - 2;   // 8：角色後面
        int frontOrder = BaseOrder + 3;    // 13：劍前面

        // 0. 背景暗下來、鏡頭慢慢推近（保險：最多暗「施放到放箭＋最多飛多久＋引爆」再多 2 秒）
        float stageSeconds = s.gatherTime + s.forgeTime + s.drawTime + s.fullDrawTime + s.maxFlightTime + s.detonateDelay + 2f;
        stage = BowUltimateStage.Begin(FxParent, s.castDarkness, s.castZoom, VisualLayer, stageSeconds);
        PrepareCastVisuals(s);
        PrepareCastFx();
        sigilClock = 0f;
        float t;

        // 1. 聚光：背後的法陣張開、光點往手上聚、手前長出光球
        if (s.gatherTime > 0f)
        {
            BowUltimateFx.PlayGather();
            t = 0f;
            float moteTimer = 0f;
            while (t < s.gatherTime)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / s.gatherTime);
                HoldPose(0f);
                Vector3 gather = GatherPoint();
                ShowBackSigil(dir, PopOut(k), 0.9f * Smooth(k / 0.4f));
                ShowOrb(gather, Mathf.Lerp(0.1f, 0.55f, k), WithAlpha(hot, Mathf.Lerp(0.25f, 0.9f, k)));
                moteTimer -= Time.deltaTime;
                while (moteTimer <= 0f)
                {
                    SpawnMote(gather, Random.value < 0.35f ? hot : cast, frontOrder);
                    moteTimer += MoteInterval;
                }
                yield return null;
            }
        }

        // 2. 成劍：天上落下一道紅光，劍從柄頭開始一路長出來
        bool forge = s.forgeTime > 0f;
        ShowSword(forge);
        BowUltimateFx.PlayCharge();
        Vector3 forgeAt = GatherPoint();
        if (forge)
        {
            Vector3 sky = new Vector3(forgeAt.x, Mathf.Max(BowUltimateFx.ViewTop() + 1f, forgeAt.y + 3f), forgeAt.z);
            BowUltimateFx.Beam(FxParent, sky, forgeAt, 0.55f, 0.08f, WithAlpha(cast, 0.9f), WithAlpha(cast, 0f), frontOrder, s.forgeTime + 0.1f);
            BowUltimateFx.Beam(FxParent, sky, forgeAt, 0.18f, 0.03f, WithAlpha(Color.white, 0.95f), WithAlpha(hot, 0f), frontOrder + 1, s.forgeTime + 0.05f);
            BowUltimateFx.Glare(FxParent, forgeAt, 0.3f, 1.6f, WithAlpha(hot, 0.9f), frontOrder, 0.3f);
            BowUltimateFx.Sparks(FxParent, forgeAt, 10, 2f, 6f, hot, frontOrder + 1, 0.3f, 0.3f, 2f);

            t = 0f;
            float sparkTimer = 0f;
            while (t < s.forgeTime)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / s.forgeTime);
                float reveal = 1f - (1f - k) * (1f - k);   // 一開始長得快，快到劍尖時慢下來
                HoldPose(0f);
                PlaceCastVisuals(0f, 1f);
                SetSwordSprites(BowUltimateFx.SwordReveal(reveal), BowUltimateFx.OutlineReveal(reveal));
                SetAura(0.5f * k, 0.6f + 0.4f * k);
                ShowForgeGlow(reveal, hot, t);
                ShowBackSigil(dir, 1f, 0.9f);
                ShowOrb(GatherPoint(), Mathf.Lerp(0.55f, 0.2f, k), WithAlpha(hot, 0.9f * (1f - k)));
                sparkTimer -= Time.deltaTime;
                if (sparkTimer <= 0f)
                {
                    SpawnForgeSpark(reveal, hot, frontOrder);
                    sparkTimer = 0.03f;
                }
                yield return null;
            }
            // 劍尖一閃
            BowUltimateFx.Star(FxParent, SwordWorldPoint(BowUltimateFx.SwordTipX), 1.1f, WithAlpha(Color.white, 0.95f), frontOrder + 1, 0.22f);
        }
        else
        {
            // 憑空出現（12-03 的做法）：劍後面一閃
            BowUltimateFx.Flash(FxParent, forgeAt, 0.4f, 2f, WithAlpha(Color.white, 0.6f), behindOrder, 0.2f);
            BowUltimateFx.Sparks(FxParent, forgeAt, 8, 2f, 6f, hot, frontOrder + 1, 0.3f, 0.3f, 0f);
        }
        SetSwordSprites(BowUltimateFx.SwordFrame(0), BowUltimateFx.SwordOutline);
        if (forgeGlow != null) forgeGlow.gameObject.SetActive(false);
        HideOrb();

        // 3. 拉弓化箭：往後拉滿、越轉越快；前半段劍拉長變細（劍身閃過一道白光）
        SoundManager.PlayEffect(SoundManager.BowDraw);
        t = 0f;
        float drawSparkTimer = 0f;
        while (t < s.drawTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / s.drawTime);
            float pull = Mathf.SmoothStep(0f, 1f, k);
            float stretch = Smooth(k / StretchPortion);
            SetCastSize(Mathf.Lerp(s.swordLength, s.arrowLength, stretch),
                        Mathf.Lerp(s.swordLength, s.arrowLength * s.arrowThickness, stretch));
            HoldPose(pull);
            PlaceCastVisuals(pull, 1f);
            SetSwordBrightness(Mathf.Lerp(0.9f, 1f, k));
            SetAura(0.5f + 0.15f * k, 1f + 0.25f * k);
            SpinCastSword(DrawSpinTurnsPerSecond * k);
            ShowSheen(0.85f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(k / StretchPortion)));
            ShowBackSigil(dir, 1f, Mathf.Lerp(0.9f, 0.65f, k));
            drawSparkTimer -= Time.deltaTime;
            if (drawSparkTimer <= 0f)
            {
                SpawnSwordSpark(hot, frontOrder);
                drawSparkTimer = 0.04f;
            }
            yield return null;
        }
        SetCastSize(s.arrowLength, s.arrowLength * s.arrowThickness);
        ShowSheen(0f);

        // 4. 拉滿：劍尖十字星芒、紅色電光、劍尖前面的法陣（側面），停一下
        if (s.fullDrawTime > 0f)
        {
            BowUltimateFx.PlayZap();
            CameraShake.Shake(0.2f);
            BowUltimateFx.Ring(FxParent, SwordWorldPoint(BowUltimateFx.SwordTipX), 0.15f, 1.1f, WithAlpha(Color.white, 0.9f), behindOrder, 0.22f);
            t = 0f;
            float boltTimer = 0f;
            while (t < s.fullDrawTime)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / s.fullDrawTime);
                HoldPose(1f);
                PlaceCastVisuals(1f, 1f + 0.12f * (1f - k));
                SetSwordBrightness(1f);
                SpinCastSword(DrawSpinTurnsPerSecond);
                Vector3 tip = SwordWorldPoint(BowUltimateFx.SwordTipX);
                ShowTipStar(tip, Mathf.Lerp(0.5f, 1.4f, Smooth(k / 0.3f)) * (0.9f + 0.1f * Mathf.Sin(t * 55f)), WithAlpha(hot, 1f), t);
                ShowFrontSigil(tip + Vector3.right * dir * 0.12f, FrontSigilSize * PopOut(k / 0.5f), 0.95f, dir);
                ShowBackSigil(dir, 1f, 0.7f);
                boltTimer -= Time.deltaTime;
                if (boltTimer <= 0f)
                {
                    RandomizeBolts(dir, cast, hot);
                    boltTimer = BoltInterval;
                }
                yield return null;
            }
        }

        // 5. 放箭
        Release(s, dir);

        // 6. 收勢：往後退一下，拉弓姿勢再留一下
        if (body != null && s.releaseKnockback > 0f)
            body.linearVelocity = new Vector2(-dir * s.releaseKnockback, body.linearVelocity.y);
        t = 0f;
        bool pushStopped = false;
        while (t < s.followThroughTime)
        {
            t += Time.deltaTime;
            if (!pushStopped && t >= RecoilPushTime)
            {
                StopHorizontal();
                pushStopped = true;
            }
            if (animator != null) animator.IsAiming = true;
            yield return null;
        }
        if (!pushStopped) StopHorizontal();
        // 結束（EndCast）由 CastRoutine 負責
    }

    void Release(BowUltimateSettings s, int dir)
    {
        Vector3 center = castSword != null ? castSword.transform.position : transform.position;
        Vector3 nockWorld = castSword != null ? SwordWorldPoint(-0.5f) : transform.position;
        Vector3 tip = castSword != null ? SwordWorldPoint(BowUltimateFx.SwordTipX) : transform.position;
        int order = BaseOrder + 7;   // 17：畫在 Boss 子彈（13～15）前面
        Color hot = Color.Lerp(s.castColor, Color.white, 0.55f);

        // 鏡頭彈回；暗場交給箭，爆炸時才亮回來
        if (stage != null) stage.ReleaseZoom();
        UltimateArrow.Spawn(s, center, dir, controller.gameObject, FxParent, order, stage, OnArrowFinished);
        // 箭生出來了才算「射出去」（生的時候出錯：大招條退還、暗場由 EndCast 收掉）
        released = true;
        arrowAlive = true;
        stage = null;

        BurstCastFx(dir);
        HideCastVisuals();
        HideCastFx();

        if (animator != null) animator.PlayShotRecoil();

        // 弦上爆光：紅色的大亮光＋白光＋十字星芒＋兩圈光環＋往前噴的火花
        BowUltimateFx.Glare(FxParent, nockWorld, 0.5f, 3.4f, WithAlpha(hot, 0.85f), order - 1, 0.32f);
        BowUltimateFx.Flash(FxParent, nockWorld, 0.4f, 2.2f, WithAlpha(Color.white, 0.7f), order - 1, 0.22f);
        BowUltimateFx.Star(FxParent, nockWorld, 3.4f, WithAlpha(hot, 1f), order + 2, 0.3f);
        BowUltimateFx.Ring(FxParent, nockWorld, 0.2f, 1.8f, WithAlpha(s.color, 0.9f), order - 1, 0.28f);
        BowUltimateFx.Ring(FxParent, nockWorld, 0.3f, 2.8f, WithAlpha(s.castColor, 0.75f), order - 1, 0.38f);
        BowUltimateFx.Sparks(FxParent, nockWorld, 12, 5f, 12f, Color.Lerp(s.color, Color.white, 0.5f), order + 2,
                             0.25f, 0.4f, 0f, 50f, dir >= 0 ? 0f : 180f);
        SpawnSpeedLines(tip, dir, s.color, order + 1);
        SpawnReleaseWind(dir);

        CameraShake.Shake(s.releaseShake);
        SoundManager.PlayEffect(SoundManager.BowShoot, 1f);   // Test_A 沒有 SoundManager，不會出聲也不會出錯
        BowUltimateFx.PlayShot();
    }

    void OnArrowFinished() => arrowAlive = false;

    /// <summary>施放結束（或被打斷）：還原移動、無敵、姿勢、一般的弓；還沒放箭就結束的話，暗場亮回來</summary>
    void EndCast()
    {
        casting = false;
        castRoutine = null;
        if (ownsMovement && controller != null) controller.CanMove = true;
        if (ownsInvincible && health != null) health.ExtraInvincible = false;
        if (ownsAim && animator != null)
        {
            animator.IsAiming = false;
            animator.AimCharge = 0f;
        }
        ownsMovement = ownsInvincible = ownsAim = false;
        if (bow != null) bow.UltimateCasting = false;
        HideCastVisuals();
        HideCastFx();
        if (stage != null)
        {
            stage.FadeOut(0.25f);
            stage = null;
        }
    }

    /// <summary>被打斷：停下施放流程；箭還沒射出去的話，大招條退還</summary>
    void CancelCast()
    {
        if (!casting) return;
        if (castRoutine != null) StopCoroutine(castRoutine);
        AbortCast();
    }

    /// <summary>收拾被打斷（或出錯）的施放：箭還沒射出去的話，大招條退還</summary>
    void AbortCast()
    {
        if (!casting) return;
        bool refund = !released;
        EndCast();
        if (refund)
        {
            charge = ChargeMaximum;
            PublishCharge();
        }
    }

    /// <summary>施放中：維持拉弓姿勢、站著不動</summary>
    void HoldPose(float aimCharge)
    {
        if (animator != null)
        {
            animator.IsAiming = true;
            animator.AimCharge = aimCharge;
        }
        StopHorizontal();
    }

    void StopHorizontal()
    {
        if (body != null) body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
    }

    // ───────────── 弦上的螺旋劍 ─────────────

    void PrepareCastVisuals(BowUltimateSettings s)
    {
        if (animator == null || animator.VisualTransform == null) return;
        int layer = VisualLayer;
        int order = BaseOrder;

        if (castRoot == null)
        {
            castRoot = new GameObject("幻想崩壞箭（弦上的螺旋劍）").transform;
            castRoot.SetParent(animator.VisualTransform, false);
            castAura = BowUltimateFx.MakeChildRenderer("Aura（深藍光暈）", BowUltimateFx.GlowSprite, castRoot, layer, order - 1);
            castOutline = BowUltimateFx.MakeChildRenderer("Outline（描邊）", BowUltimateFx.SwordOutline, castRoot, layer, order + 1);
            castSword = BowUltimateFx.MakeChildRenderer("Sword（螺旋劍）", BowUltimateFx.SwordFrame(0), castRoot, layer, order + 2);
            castSheen = BowUltimateFx.MakeChildLight("Sheen（化成箭時劍上的白光）", BowUltimateFx.BeamSprite, castRoot, layer, order + 3);
            forgeGlow = BowUltimateFx.MakeChildLight("Forge glow（成劍的光）", BowUltimateFx.GlowSprite, castRoot, layer, order + 3);
        }

        castSpin = 0f;
        // 每次都重新指定圖：圖被 Unity 卸載、重新讀過的話，才不會還指著舊的
        castAura.sprite = BowUltimateFx.GlowSprite;
        castOutline.sprite = BowUltimateFx.SwordOutline;
        castSword.sprite = BowUltimateFx.SwordFrame(0);
        BowUltimateFx.ShowLight(castSheen, BowUltimateFx.BeamSprite, WithAlpha(Color.white, 0f), false);
        BowUltimateFx.ShowLight(forgeGlow, BowUltimateFx.GlowSprite, WithAlpha(Color.white, 0f), false);
        castSheen.gameObject.SetActive(true);
        forgeGlow.gameObject.SetActive(true);
        SetCastSize(s.swordLength, s.swordLength);
        SetSwordBrightness(1f);
        SetAura(0f, 1f);
        PlaceCastVisuals(0f, 1f);
        castRoot.gameObject.SetActive(false);   // 成劍時才出現
    }

    /// <summary>劍出現在弦上。growFromHilt = 從柄頭開始長（成劍），否則整把直接出現</summary>
    void ShowSword(bool growFromHilt)
    {
        if (castRoot == null) return;
        castRoot.gameObject.SetActive(true);
        if (growFromHilt) SetSwordSprites(BowUltimateFx.SwordReveal(0.01f), BowUltimateFx.OutlineReveal(0.01f));
        else SetSwordSprites(BowUltimateFx.SwordFrame(0), BowUltimateFx.SwordOutline);
    }

    /// <summary>換弦上的劍和描邊的圖（成劍時是只露出一段的圖）</summary>
    void SetSwordSprites(Sprite sword, Sprite outline)
    {
        if (castSword != null) castSword.sprite = sword;
        if (castOutline != null) castOutline.sprite = outline;
    }

    /// <summary>劍的長、粗（單位；劍的圖在 scale 1 時長 1、粗 0.25）。描邊跟劍一樣大</summary>
    void SetCastSize(float length, float width)
    {
        castLength = Mathf.Max(0.1f, length);
        castWidth = Mathf.Max(0.05f, width);
        var scale = new Vector3(castLength, castWidth, 1f);
        if (castSword != null) castSword.transform.localScale = scale;
        if (castOutline != null) castOutline.transform.localScale = scale;
    }

    /// <summary>把螺旋劍放到弦上：pull = 拉了多少（0～1，拉滿時柄頭剛好在拉弦的手上），pop = 放大倍數</summary>
    void PlaceCastVisuals(float pull, float pop)
    {
        if (castRoot == null || animator == null || animator.VisualTransform == null) return;
        Vector2 nock = NockLocal();
        castRoot.localPosition = new Vector3(nock.x + castLength * 0.5f + PullDistance * (1f - pull), nock.y, 0f);
        castRoot.localRotation = Quaternion.identity;   // 螺旋劍的圖本來就是劍尖朝右（角色面向的方向）
        castRoot.localScale = Vector3.one * pop;
    }

    /// <summary>弦的位置（角色 Visual 裡的座標）。拉弓圖還沒換上的那一格，先用弓（武器掛點）的位置</summary>
    Vector2 NockLocal()
    {
        if (animator.TryGetShootNockLocal(out Vector2 local)) return local;
        return animator.VisualTransform.InverseTransformPoint(transform.position);
    }

    /// <summary>成劍的位置（世界座標）：拉弓前劍的柄頭（弦往前 PullDistance）。聚光的光點、光球、天上落下的紅光都在這裡</summary>
    Vector3 GatherPoint() => VisualPoint(PullDistance, 0f);

    /// <summary>背後法陣的中心（世界座標）：成劍的位置再往前一點、大約在弓的位置</summary>
    Vector3 BackSigilCenter() => VisualPoint(PullDistance + BackSigilAhead, 0.05f);

    /// <summary>弦往前 ahead、往上 up（角色 Visual 裡的單位）的世界座標</summary>
    Vector3 VisualPoint(float ahead, float up)
    {
        if (animator == null || animator.VisualTransform == null) return transform.position;
        Vector2 nock = NockLocal();
        Vector3 p = animator.VisualTransform.TransformPoint(new Vector3(nock.x + ahead, nock.y + up, 0f));
        p.z = 0f;
        return p;
    }

    /// <summary>螺旋劍上的一點（世界座標）：x = -0.5 柄頭那端、0 中間、BowUltimateFx.SwordTipX 劍尖</summary>
    Vector3 SwordWorldPoint(float x)
    {
        return castSword != null ? castSword.transform.TransformPoint(new Vector3(x, 0f, 0f)) : transform.position;
    }

    /// <summary>腳底的位置（世界座標）</summary>
    Vector3 FeetPoint()
    {
        if (bodyCollider != null)
        {
            Bounds b = bodyCollider.bounds;
            return new Vector3(b.center.x, b.min.y, 0f);
        }
        return controller.transform.position + Vector3.down * 0.6f;
    }

    /// <summary>胸口的位置（世界座標）：電光從這裡竄到劍上</summary>
    Vector3 ChestPoint()
    {
        if (bodyCollider != null) return bodyCollider.bounds.center + Vector3.up * 0.15f;
        return controller.transform.position + Vector3.up * 0.15f;
    }

    void SetSwordBrightness(float brightness)
    {
        if (castSword != null) castSword.color = new Color(brightness, brightness, brightness, 1f);
    }

    /// <summary>劍後面的深藍光暈（讓銀色的劍從暗底裡浮出來）：alpha = 多濃，size = 放大倍數</summary>
    void SetAura(float alpha, float size)
    {
        if (castAura == null) return;
        castAura.color = WithAlpha(BowUltimateFx.AuraColor, alpha);
        castAura.transform.localScale = new Vector3(castLength * 1.25f * size, castWidth * 0.45f * size, 1f);
    }

    /// <summary>化成箭時劍身上閃過的白光（alpha 0 = 看不到）</summary>
    void ShowSheen(float alpha)
    {
        if (castSheen == null) return;
        castSheen.transform.localPosition = new Vector3(castLength * 0.05f, 0f, 0f);
        castSheen.transform.localScale = new Vector3(castLength * 1.1f, castWidth * 0.9f, 1f);
        castSheen.color = WithAlpha(Color.white, Mathf.Clamp01(alpha));
    }

    /// <summary>成劍時，劍長到哪裡，那裡就有一團發光（reveal = 長了多少，0～1）</summary>
    void ShowForgeGlow(float reveal, Color color, float time)
    {
        if (forgeGlow == null) return;
        forgeGlow.transform.localPosition = new Vector3((-0.5f + reveal) * castLength, 0f, 0f);
        forgeGlow.transform.localScale = Vector3.one * (0.5f + 0.08f * Mathf.Sin(time * 50f));
        forgeGlow.color = WithAlpha(color, 0.95f);
    }

    /// <summary>弦上的螺旋劍轉動（換下一張螺旋紋的圖）</summary>
    void SpinCastSword(float turnsPerSecond)
    {
        if (castSword == null) return;
        castSpin += turnsPerSecond * Time.deltaTime;
        castSword.sprite = BowUltimateFx.SwordFrame(Mathf.FloorToInt(castSpin * BowUltimateFx.SwordFrameCount));
    }

    void HideCastVisuals()
    {
        if (castRoot != null) castRoot.gameObject.SetActive(false);
    }

    /// <summary>拉弓時，劍身上冒出的小火花</summary>
    void SpawnSwordSpark(Color color, int order)
    {
        if (castSword == null) return;
        Vector3 p = SwordWorldPoint(Random.Range(-0.25f, 0.45f));
        float side = Random.value < 0.5f ? 1f : -1f;
        BowUltimateFx.Spawn("Spark（劍上的光）", BowUltimateFx.SparkSprite, FxParent, p, order,
                            WithAlpha(Color.white, 0.9f), WithAlpha(color, 0f), Vector3.one * 0.25f, Vector3.one * 0.08f, 0.2f)
            .Move(new Vector2(Random.Range(-1f, 1f), side * Random.Range(1.5f, 3f)), 2f, 0f, true);
    }

    /// <summary>成劍時，從劍長到的地方掉下來的火花</summary>
    void SpawnForgeSpark(float reveal, Color color, int order)
    {
        if (castSword == null) return;
        Vector3 p = SwordWorldPoint(-0.5f + reveal);
        BowUltimateFx.SpawnLight("Spark（成劍的火花）", BowUltimateFx.SparkSprite, FxParent, p, order,
                                 WithAlpha(color, 0.95f), WithAlpha(color, 0f), Vector3.one * 0.3f, Vector3.one * 0.08f, 0.22f)
            .Move(new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(-2.5f, 2.5f)), 2f, 3f, true);
    }

    // ───────────── 施放特效（法陣、光球、星芒、電光）─────────────

    void PrepareCastFx()
    {
        int layer = VisualLayer;
        if (castFx == null)
        {
            int behind = BaseOrder - 2, front = BaseOrder + 3;
            castFx = new GameObject("幻想崩壞箭（施放特效）").transform;
            backSigil = BowUltimateFx.MakeChildLight("Sigil（背後的法陣）", BowUltimateFx.SigilSprite, castFx, layer, behind, true);
            orb = BowUltimateFx.MakeChildLight("Orb（手前的光球）", BowUltimateFx.GlowSprite, castFx, layer, front);
            frontSigilRoot = new GameObject("Front sigil（劍尖前面的法陣，側面）").transform;
            frontSigilRoot.SetParent(castFx, false);
            frontSigil = BowUltimateFx.MakeChildLight("Sigil", BowUltimateFx.SigilSprite, frontSigilRoot, layer, front, true);
            tipStar = BowUltimateFx.MakeChildLight("Star（劍尖的星芒）", BowUltimateFx.StarSprite, castFx, layer, front + 1);
            bolts = new LineRenderer[6];
            for (int i = 0; i < bolts.Length; i++)
            {
                bool core = i % 2 == 1;
                bolts[i] = BowUltimateFx.MakeLine(core ? "Bolt core（電光的白芯）" : "Bolt（紅色電光）", castFx,
                                                 core ? 0.025f : 0.085f, Color.white, layer, front + (core ? 2 : 1));
            }
        }
        // 掛在戰鬥場地底下（重來時一起刪掉）。位置都用世界座標擺，跟上一層在哪無關
        if (castFx.parent != FxParent) castFx.SetParent(FxParent, false);

        // 每次都重新指定圖（圖被 Unity 卸載、重新讀過的話，才不會還指著舊的）
        BowUltimateFx.ShowLight(backSigil, BowUltimateFx.SigilSprite, WithAlpha(Color.white, 0f), true);
        BowUltimateFx.ShowLight(orb, BowUltimateFx.GlowSprite, WithAlpha(Color.white, 0f), false);
        BowUltimateFx.ShowLight(frontSigil, BowUltimateFx.SigilSprite, WithAlpha(Color.white, 0f), true);
        BowUltimateFx.ShowLight(tipStar, BowUltimateFx.StarSprite, WithAlpha(Color.white, 0f), false);

        castFx.gameObject.SetActive(true);
        backSigil.gameObject.SetActive(false);
        orb.gameObject.SetActive(false);
        frontSigilRoot.gameObject.SetActive(false);
        tipStar.gameObject.SetActive(false);
        foreach (LineRenderer bolt in bolts) bolt.gameObject.SetActive(false);
    }

    void HideCastFx()
    {
        if (castFx != null) castFx.gameObject.SetActive(false);
    }

    /// <summary>背後的法陣：size = 張開了多少（0～1），alpha = 多亮。每一格呼叫一次（順便讓法陣轉）</summary>
    void ShowBackSigil(int dir, float size, float alpha)
    {
        sigilClock += Time.deltaTime;
        if (backSigil == null) return;
        backSigil.gameObject.SetActive(true);
        Transform t = backSigil.transform;
        t.position = BackSigilCenter();
        t.rotation = Quaternion.Euler(0f, 0f, -dir * BackSigilSpin * sigilClock);
        t.localScale = Vector3.one * Mathf.Max(0.001f, BackSigilSize * size);
        backSigil.color = WithAlpha(Color.white, Mathf.Clamp01(alpha));
    }

    void ShowOrb(Vector3 position, float size, Color color)
    {
        if (orb == null) return;
        orb.gameObject.SetActive(true);
        orb.transform.position = position;
        orb.transform.localScale = Vector3.one * Mathf.Max(0.001f, size);
        orb.color = color;
    }

    void HideOrb()
    {
        if (orb != null) orb.gameObject.SetActive(false);
    }

    void ShowTipStar(Vector3 position, float size, Color color, float time)
    {
        if (tipStar == null) return;
        tipStar.gameObject.SetActive(true);
        tipStar.transform.position = position;
        tipStar.transform.rotation = Quaternion.Euler(0f, 0f, 4f * Mathf.Sin(time * 23f));
        tipStar.transform.localScale = Vector3.one * Mathf.Max(0.001f, size);
        tipStar.color = color;
    }

    /// <summary>劍尖前面的法陣：從側面看（壓扁成直的橢圓），裡面的圖案一直轉，看起來像繞著箭的方向在轉</summary>
    void ShowFrontSigil(Vector3 position, float size, float alpha, int dir)
    {
        if (frontSigilRoot == null) return;
        size = Mathf.Max(0.001f, size);
        frontSigilRoot.gameObject.SetActive(true);
        frontSigilRoot.position = position;
        frontSigilRoot.rotation = Quaternion.identity;
        frontSigilRoot.localScale = new Vector3(FrontSigilSquash * size, size, 1f);
        frontSigil.transform.localRotation = Quaternion.Euler(0f, 0f, dir * FrontSigilSpin * sigilClock);
        frontSigil.transform.localScale = Vector3.one;
        frontSigil.color = WithAlpha(Color.white, Mathf.Clamp01(alpha));
    }

    /// <summary>
    /// 紅色電光換一次形狀（每道 85% 機率出現）：
    ///   第 1 道 胸口 → 劍身上隨便一點、第 2 道 沿著劍身從柄頭到劍尖、第 3 道 從劍尖往前竄出去
    /// </summary>
    void RandomizeBolts(int dir, Color cast, Color hot)
    {
        if (bolts == null || castSword == null) return;
        Vector3 tip = SwordWorldPoint(BowUltimateFx.SwordTipX);
        for (int b = 0; b < 3; b++)
        {
            LineRenderer glow = bolts[b * 2], core = bolts[b * 2 + 1];
            bool on = Random.value < 0.85f;
            glow.gameObject.SetActive(on);
            core.gameObject.SetActive(on);
            if (!on) continue;

            Vector3 from, to;
            int segments;
            float jag;
            if (b == 0)
            {
                from = ChestPoint() + (Vector3)(Random.insideUnitCircle * 0.35f);
                to = SwordWorldPoint(Random.Range(-0.3f, 0.4f));
                segments = 6;
                jag = 0.16f;
            }
            else if (b == 1)
            {
                from = SwordWorldPoint(-0.45f);
                to = tip;
                segments = 9;
                jag = 0.1f;
            }
            else
            {
                from = tip;
                to = tip + (Vector3)(Random.insideUnitCircle * 0.45f) + Vector3.right * dir * Random.Range(0.35f, 0.75f);
                segments = 5;
                jag = 0.14f;
            }
            BowUltimateFx.Bolt(glow, from, to, segments, jag);
            core.positionCount = glow.positionCount;
            for (int i = 0; i < glow.positionCount; i++) core.SetPosition(i, glow.GetPosition(i));
            glow.startColor = glow.endColor = WithAlpha(cast, 0.6f);
            core.startColor = core.endColor = WithAlpha(hot, 0.95f);
        }
    }

    /// <summary>聚光：一個紅色光點從手的四周飛向 target，越靠近越小</summary>
    void SpawnMote(Vector3 target, Color color, int order)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float distance = Random.Range(0.9f, 2f);
        Vector3 from = target + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * distance;
        float life = Random.Range(0.16f, 0.26f);
        float size = Random.Range(0.25f, 0.45f);
        BowUltimateFx.SpawnLight("Mote（往手上聚的光點）", BowUltimateFx.SparkSprite, FxParent, from, order,
                                 WithAlpha(color, 0.9f), WithAlpha(color, 0.2f), Vector3.one * size, Vector3.one * size * 0.4f, life)
            .Move((target - from) / life, 0f, 0f, true);
    }

    /// <summary>放箭時：背後的法陣、劍尖前面的法陣往外爆開、淡掉（另外生一個會自己消失的，原本的藏起來）</summary>
    void BurstCastFx(int dir)
    {
        if (backSigil != null && backSigil.gameObject.activeInHierarchy && backSigil.enabled)
        {
            Transform t = backSigil.transform;
            BowUltimateFx.SpawnLight("Sigil burst（背後的法陣爆開）", BowUltimateFx.SigilSprite, FxParent, t.position, backSigil.sortingOrder,
                                     backSigil.color, WithAlpha(backSigil.color, 0f), t.localScale, t.localScale * 1.4f, 0.3f, true)
                .Ease(2.5f).Angle(t.eulerAngles.z).Spin(-dir * BackSigilSpin * 3f);
        }
        if (frontSigilRoot != null && frontSigil != null && frontSigil.gameObject.activeInHierarchy && frontSigil.enabled)
        {
            Vector3 s = frontSigilRoot.localScale;
            BowUltimateFx.SpawnLight("Sigil burst（劍尖前面的法陣爆開）", BowUltimateFx.SigilSprite, FxParent, frontSigilRoot.position, frontSigil.sortingOrder,
                                     frontSigil.color, WithAlpha(frontSigil.color, 0f), s, new Vector3(s.x * 1.6f, s.y * 2.2f, 1f), 0.22f, true)
                .Ease(3f);
        }
    }

    /// <summary>放箭時往前衝的速度線（發光的細光束，往前飛、淡掉）</summary>
    void SpawnSpeedLines(Vector3 tip, int dir, Color color, int order)
    {
        for (int i = 0; i < 6; i++)
        {
            float length = Random.Range(1.2f, 2.6f);
            Vector3 p = tip + new Vector3(dir * Random.Range(-0.4f, 0.8f), Random.Range(-0.55f, 0.55f), 0f);
            BowUltimateFx.SpawnLight("Speed line（速度線）", BowUltimateFx.BeamSprite, FxParent, p, order,
                                     WithAlpha(Color.Lerp(color, Color.white, 0.5f), 0.8f), WithAlpha(color, 0f),
                                     new Vector3(length, 0.05f / BowUltimateFx.BeamThickness, 1f),
                                     new Vector3(length * 1.6f, 0.02f / BowUltimateFx.BeamThickness, 1f), Random.Range(0.12f, 0.2f))
                .Move(new Vector2(dir * Random.Range(18f, 30f), 0f));
        }
    }

    /// <summary>放箭時腳下颳起的風：灰白色的塵往後（和一點往前）散開</summary>
    void SpawnReleaseWind(int dir)
    {
        Vector3 feet = FeetPoint();
        var dust = new Color(0.78f, 0.8f, 0.86f, 0.45f);
        for (int i = 0; i < 5; i++)
        {
            int side = i < 3 ? -dir : dir;
            Vector3 p = feet + new Vector3(side * Random.Range(0.1f, 0.4f), Random.Range(0f, 0.12f), 0f);
            BowUltimateFx.Spawn("Wind（腳下的風）", BowUltimateFx.GlowSprite, FxParent, p, BaseOrder + 1,
                                dust, WithAlpha(dust, 0f), new Vector3(0.5f, 0.18f, 1f), new Vector3(1.8f, 0.42f, 1f), Random.Range(0.3f, 0.45f))
                .Move(new Vector2(side * Random.Range(4f, 7f), Random.Range(0.2f, 0.8f)), 4f);
        }
    }

    static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    /// <summary>0 → 1，最後稍微超過一點再彈回來（法陣張開的感覺）</summary>
    static float PopOut(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    static Color WithAlpha(Color color, float alpha) => BowUltimateFx.WithAlpha(color, alpha);
}
