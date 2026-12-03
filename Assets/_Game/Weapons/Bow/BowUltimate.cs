using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 弓的大招的可調數值（A，12-03）。放在 BowWeapon 的「大招」欄位：
/// 雙擊 Bow.prefab → Inspector 的 Bow Weapon → Ultimate（點小三角形展開）→ 改 → Ctrl+S。
/// </summary>
[System.Serializable]
public class BowUltimateSettings
{
    [Header("大招條")]
    [Tooltip("大招條要累積到多少才能放。射中造成多少傷害就累積多少（拉滿的箭 20 → 5 箭）。跟打刀一樣 100")]
    [Min(1f)] public float chargeRequired = 100f;

    [Header("施放（秒）：出現 → 拉弓 → 拉滿停頓 → 放箭 → 收勢")]
    [Tooltip("出現：螺旋劍一閃、憑空出現在弦上（12-03 使用者：不需要虛影變實體，憑空出現就好）")]
    [Min(0f)] public float appearTime = 0.12f;
    [Tooltip("拉弓：把螺旋劍往後拉滿，劍開始轉")]
    [Min(0.01f)] public float drawTime = 0.4f;
    [Tooltip("拉滿之後停一下才放（蓄力的感覺）")]
    [Min(0f)] public float holdTime = 0.1f;
    [Tooltip("放箭後拉弓姿勢再維持幾秒，才解除鎖定（和無敵）")]
    [Min(0f)] public float followThroughTime = 0.25f;
    [Tooltip("從按下到收勢結束都無敵（12-03 使用者決定：施放中站著不能動，所以給無敵）")]
    public bool invincibleWhileCasting = true;

    [Header("螺旋劍（射出去的箭）")]
    [Tooltip("螺旋劍的長度（單位）。一般的箭 0.8，角色身高約 1.5")]
    [Min(0.1f)] public float arrowLength = 1.6f;
    [Tooltip("飛行速度（單位／秒）。一般的箭拉滿是 30")]
    [Min(1f)] public float arrowSpeed = 34f;
    [Tooltip("最多飛幾秒，時間到還沒打到東西就在空中爆炸")]
    [Min(0.05f)] public float maxFlightTime = 0.9f;
    [Tooltip("拖尾、爆炸、火花、光環的顏色。劍本身固定是銀色劍身、金色護手；劍後面的光暈固定是深藍色（太亮會看不到劍）。" +
             "刻意用淡藍白，避開 Boss 子彈的紅色和黃色")]
    public Color color = new Color(0.62f, 0.9f, 1f, 1f);
    [Tooltip("飛的時候、爆炸時，把碰到的 Boss 子彈打散")]
    public bool clearBullets = true;

    [Header("命中與爆炸")]
    [Tooltip("插進 Boss 時的傷害")]
    [Min(0f)] public float impactDamage = 20f;
    [Tooltip("插進去後幾秒爆炸（12-03 使用者選 0.3 秒自動爆）")]
    [Min(0f)] public float detonateDelay = 0.3f;
    [Tooltip("爆炸傷害：半徑內每個會受傷的東西各扣一次，不會打到玩家。插入 20＋爆炸 70 = 90，跟打刀的大招一樣（Boss 300 血）")]
    [Min(0f)] public float explosionDamage = 70f;
    [Tooltip("爆炸半徑（單位）。Boss 的身體大約寬 0.65、高 1.4")]
    [Min(0.1f)] public float explosionRadius = 2.4f;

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
/// 弓的大招「幻想崩壞箭」（A，12-03）。靈感：Fate 英靈衛宮的「幻想崩壞」——把螺旋劍當箭射出去，再讓它爆炸。
/// BowWeapon.Awake 會自動加上這個元件（不用改 Bow.prefab）；數值在 BowWeapon 的「大招」欄位（BowUltimateSettings）。
///
/// 大招條（做法照 B 的 UchigatanaComboAttack：大招條由「目前拿著的武器」自己管）：
///   - 拿弓時，射中東西造成多少傷害就累積多少（收 GameEvents.PlayerDamageDealt，箭打到東西時會發）
///   - 用 GameEvents.RaiseUltimateChargeChanged 發給 D 的 HUD；換武器、開新的一場時接著用 GameEvents.UltimateCharge 的值
///   - 大招自己造成的傷害不累積
/// 按鍵：鍵盤 R、手把 R2（跟打刀一樣，12-03 全隊配置）。條滿、在地上、可以動、沒在衝刺時才能放；拉弓拉到一半也可以放。
/// 流程：出現（螺旋劍一閃、憑空出現在弦上）→ 拉弓（劍開始轉）→ 拉滿停頓 → 放箭（UltimateArrow 飛出去）→ 收勢。
///   施放中鎖移動、無敵（PlayerHealth.ExtraInvincible）、一般的弓不能拉（BowWeapon.UltimateCasting）。
/// 放箭前被打斷（D 的暫停會關掉元件、Test_A 按 Q 收弓、玩家死掉）→ 還原所有狀態、大招條退還。箭射出去之後就不受影響。
/// 不改 Time.timeScale（D 的暫停、頓幀、勝利慢動作都靠它，自己改會打架）。
/// </summary>
public class BowUltimate : MonoBehaviour
{
    const float PullDistance = 0.3f;           // 剛開始拉時，螺旋劍比拉滿時前面多少（單位）
    const float RecoilPushTime = 0.1f;         // 放箭後往後退幾秒
    const float DrawSpinTurnsPerSecond = 3f;   // 拉滿時螺旋劍每秒轉幾圈（拉弓時從 0 慢慢加快）

    BowWeapon bow;
    PlayerController controller;
    PlayerAnimator animator;
    PlayerDash dash;
    PlayerParry parry;
    PlayerHealth health;
    Rigidbody2D body;
    InputAction ultimateAction;

    float charge;
    bool initialized;
    Coroutine castRoutine;
    bool casting;      // 按下到收勢結束
    bool released;     // 箭已經射出去了（之後被打斷也不退還）
    bool arrowAlive;   // 箭還在飛、還沒爆：這段時間的傷害不累積大招條
    bool ownsMovement, ownsInvincible, ownsAim;

    // 弦上的螺旋劍：掛在角色的 Visual 底下，跟著翻面、後仰、後座。
    // 前後順序（12-03 使用者說光太亮看不到劍之後）：深藍光暈、出現時的白光在角色後面 → 角色 → 劍的深色描邊 → 劍
    Transform castRoot;
    SpriteRenderer castSword, castOutline, castAura;
    float castLength = 1.6f;
    float castSpin;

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
        }

        // 鍵盤 R、手把 R2（跟打刀的大招一樣）。不放進全隊共用的 InputSystem_Actions
        ultimateAction = new InputAction("BowUltimate", InputActionType.Button, "<Keyboard>/r");
        ultimateAction.AddBinding("<Gamepad>/rightTrigger");
    }

    void Start()
    {
        // 螺旋劍的圖、聲音先做好（第一次放大招時才做會卡一下）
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

    IEnumerator CastRoutine()
    {
        BowUltimateSettings s = Settings;
        int dir = controller.FacingDirection >= 0 ? 1 : -1;
        Color color = s.color;
        int fxOrder = BaseOrder + 3;
        PrepareCastVisuals(s);

        // 1. 出現：螺旋劍一閃、憑空出現在弦上（從大一點縮回原本大小）。
        //    閃光、光環畫在角色和劍的後面（12-03：以前畫在劍前面，把劍整個蓋住）
        int behindOrder = BaseOrder - 2;
        Vector3 appearAt = SwordWorldPoint(0f);
        BowUltimateFx.Flash(FxParent, appearAt, 0.4f, 2f, WithAlpha(Color.white, 0.6f), behindOrder, 0.2f);
        BowUltimateFx.Ring(FxParent, appearAt, 0.3f, 2f, WithAlpha(color, 0.7f), behindOrder, 0.25f);
        BowUltimateFx.Sparks(FxParent, appearAt, 8, 2f, 6f, Color.Lerp(color, Color.white, 0.5f), fxOrder + 1, 0.3f, 0.3f, 0f);
        BowUltimateFx.PlayCharge();
        float t = 0f;
        while (t < s.appearTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / s.appearTime);
            float pop = 1f + 0.35f * (1f - k) * (1f - k);
            HoldPose(0f);
            PlaceCastVisuals(0f, pop);
            SetAura(0.5f + 0.25f * (1f - k), pop);
            yield return null;
        }

        // 2. 拉弓：劍往後拉，越拉越亮、越轉越快，劍身冒出小火花
        SoundManager.PlayEffect(SoundManager.BowDraw);
        t = 0f;
        float sparkTimer = 0f;
        while (t < s.drawTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / s.drawTime);
            float pull = Mathf.SmoothStep(0f, 1f, k);
            HoldPose(pull);
            PlaceCastVisuals(pull, 1f);
            SetSwordBrightness(Mathf.Lerp(0.9f, 1f, k));
            SetAura(0.5f + 0.15f * k, 1f + 0.25f * k);
            SpinCastSword(DrawSpinTurnsPerSecond * k);
            sparkTimer -= Time.deltaTime;
            if (sparkTimer <= 0f)
            {
                SpawnSwordSpark(color, fxOrder);
                sparkTimer = 0.04f;
            }
            yield return null;
        }

        // 3. 拉滿停頓：劍尖一圈光，劍放大一下
        BowUltimateFx.Ring(FxParent, SwordWorldPoint(BowUltimateFx.SwordTipX), 0.15f, 1.1f, WithAlpha(Color.white, 0.9f), behindOrder, 0.22f);
        t = 0f;
        while (t < s.holdTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / s.holdTime);
            HoldPose(1f);
            PlaceCastVisuals(1f, 1f + 0.15f * (1f - k));
            SetSwordBrightness(1f);
            SpinCastSword(DrawSpinTurnsPerSecond);
            yield return null;
        }

        // 4. 放箭
        Release(s, dir);

        // 5. 收勢：往後退一下，拉弓姿勢再留一下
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

        EndCast();
    }

    void Release(BowUltimateSettings s, int dir)
    {
        released = true;
        Vector3 center = castSword != null ? castSword.transform.position : transform.position;
        Vector3 nockWorld = castSword != null ? SwordWorldPoint(-0.5f) : transform.position;
        int order = BaseOrder + 7;   // 17：畫在 Boss 子彈（13～15）前面

        arrowAlive = true;
        UltimateArrow.Spawn(s, center, dir, controller.gameObject, FxParent, order, OnArrowFinished);
        HideCastVisuals();

        if (animator != null) animator.PlayShotRecoil();

        // 弦上爆光：一團光＋一圈光環＋往前噴的火花（光畫在飛出去的劍後面，不蓋住劍）
        BowUltimateFx.Flash(FxParent, nockWorld, 0.4f, 2.2f, WithAlpha(Color.white, 0.7f), order - 1, 0.22f);
        BowUltimateFx.Ring(FxParent, nockWorld, 0.2f, 1.8f, WithAlpha(s.color, 0.9f), order - 1, 0.28f);
        BowUltimateFx.Sparks(FxParent, nockWorld, 12, 5f, 12f, Color.Lerp(s.color, Color.white, 0.5f), order + 2,
                             0.25f, 0.4f, 0f, 50f, dir >= 0 ? 0f : 180f);

        CameraShake.Shake(s.releaseShake);
        SoundManager.PlayEffect(SoundManager.BowShoot, 1f);   // Test_A 沒有 SoundManager，不會出聲也不會出錯
        BowUltimateFx.PlayShot();
    }

    void OnArrowFinished() => arrowAlive = false;

    /// <summary>施放結束（或被打斷）：還原移動、無敵、姿勢、一般的弓</summary>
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
    }

    /// <summary>被打斷：停下施放流程；箭還沒射出去的話，大招條退還</summary>
    void CancelCast()
    {
        if (!casting) return;
        if (castRoutine != null) StopCoroutine(castRoutine);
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
        int layer = animator.visual != null ? animator.visual.sortingLayerID : 0;
        int order = BaseOrder;

        if (castRoot == null)
        {
            castRoot = new GameObject("幻想崩壞箭（弦上的螺旋劍）").transform;
            castRoot.SetParent(animator.VisualTransform, false);
            castAura = BowUltimateFx.MakeChildRenderer("Aura（深藍光暈）", BowUltimateFx.GlowSprite, castRoot, layer, order - 1);
            castOutline = BowUltimateFx.MakeChildRenderer("Outline（描邊）", BowUltimateFx.SwordOutline, castRoot, layer, order + 1);
            castSword = BowUltimateFx.MakeChildRenderer("Sword（螺旋劍）", BowUltimateFx.SwordFrame(0), castRoot, layer, order + 2);
        }

        castLength = Mathf.Max(0.1f, s.arrowLength);
        castSpin = 0f;
        // 每次都重新指定圖：圖被 Unity 卸載、重新讀過的話，才不會還指著舊的
        castAura.sprite = BowUltimateFx.GlowSprite;
        castOutline.sprite = BowUltimateFx.SwordOutline;
        castSword.sprite = BowUltimateFx.SwordFrame(0);
        castSword.transform.localScale = Vector3.one * castLength;     // 螺旋劍的圖本身長 1 單位
        castOutline.transform.localScale = Vector3.one * castLength;   // 描邊跟劍一樣大
        SetSwordBrightness(1f);
        SetAura(0.75f, 1.35f);
        PlaceCastVisuals(0f, 1.35f);
        castRoot.gameObject.SetActive(true);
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

    /// <summary>螺旋劍上的一點（世界座標）：x = -0.5 柄頭那端、0 中間、BowUltimateFx.SwordTipX 劍尖</summary>
    Vector3 SwordWorldPoint(float x)
    {
        return castSword != null ? castSword.transform.TransformPoint(new Vector3(x, 0f, 0f)) : transform.position;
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
        castAura.transform.localScale = new Vector3(castLength * 1.25f * size, castLength * 0.45f * size, 1f);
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

    static Color WithAlpha(Color color, float alpha) => BowUltimateFx.WithAlpha(color, alpha);
}
