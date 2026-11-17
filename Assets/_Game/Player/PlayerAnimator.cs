using UnityEngine;

/// <summary>
/// 依玩家目前的狀態換圖，並用程式做出動作感。掛在 Player 根物件上。
///
/// 每個動作只要一張圖（例如站立、跑步、跳躍各一張），
/// 呼吸、跑步晃動、跳躍拉長、落地壓扁、衝刺前傾都由這支程式做。
///
/// 跳躍最多分成 5 段（參考空洞騎士、死亡細胞：按下立刻離地，不先蹲）：
///   蹬地 Takeoff（起跳後 takeoffDuration 秒）→ 上升 Jump → 最高點 Apex（上下速度都很小）
///   → 下落 Fall → 落地 Land（著地後 landDuration 秒）
/// 蹬地、最高點、下落、落地可以用 useTakeoffSprite / useApexSprite / useFallSprite / useLandSprite 關掉。
/// 2026-11-11 使用者覺得 5 段換圖太明顯（一秒換 6 次圖，蹬地、落地各只出現 0.1 秒像閃一下），
/// 試過「上升 → 下落」兩張也還是怪，最後決定**整個空中只用上升圖一張**（預設全部關），
/// 跳躍感靠拉伸、前傾、落地壓扁表現。
///
/// 會動子物件 Visual（放圖片的那個），不會影響碰撞框。
/// 遊戲執行時也會移動 WeaponMount（B 的武器掛在底下），跟著身體拉伸、傾斜：
///   平常 → 目前這張圖的「腰間」（刀收在鞘裡插在腰帶上）
///   WeaponInHand = true（B 的攻擊程式設定）→ 目前這張圖的「手」上；腰 ↔ 手之間會平滑移動，像拔刀
/// Prefab 上存的 WeaponMount 位置不變（D 的檢查工具規定是 0.65, 0.2）。
/// weaponFollowsBody 目前預設關閉（2026-11-10：還沒跟 B 討論好），關閉時 WeaponMount 完全不動，跟以前一樣。
/// 圖沒放的動作會自動借用別張：Takeoff 借 Jump；沒有 Apex 就直接分上升／下落；
/// Fall 借 Apex 再借 Jump；Land 沒圖就只壓扁；其他借 Idle；Idle 也沒放就維持原本的圖（方塊）。
///
/// crossfadeDuration 大於 0 時，換圖會「交叉淡化」：舊圖疊在新圖上面，在 crossfadeDuration 秒內慢慢淡掉。
/// （2026-11-11 起預設 0 = 直接換圖，使用者不要淡化）
/// 衝刺、彈刀、死亡要立刻看得出來，所以直接換；跑步兩張圖輪流也直接換（淡化會糊掉）。
///
/// 弓（Weapons/Bow/BowWeapon.cs）拉弓時把 IsAiming 設成 true → 顯示拉弓圖 shootSprite，
/// 越拉（AimCharge）越往後仰；放箭時呼叫 PlayShotRecoil() 做後座力。
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerAnimator : MonoBehaviour
{
    enum State { Idle, Run, Takeoff, Jump, Apex, Fall, Land, Dash, Parry, Death, Aim }

    /// <summary>某一張圖裡武器要放的位置（手或腰間）和角度</summary>
    [System.Serializable]
    public struct PoseAnchor
    {
        [Tooltip("哪一張圖")]
        public Sprite sprite;
        [Tooltip("位置，0～1 的比例（左下角是 0,0）。由整理角色圖的選單自動填")]
        public Vector2 uv;
        [Tooltip("武器在這個姿勢的角度（度）。0 = 刀尖朝正上方，負的 = 往前倒（-90 朝正前方、-140 斜向前下），正的 = 往後倒")]
        public float angle;
    }

    /// <summary>
    /// 給 B 的攻擊程式用：true = 刀拿在手上（攻擊中），false = 收在腰間。
    /// 例：GetComponentInParent&lt;PlayerAnimator&gt;().WeaponInHand = true;
    /// </summary>
    public bool WeaponInHand { get; set; }

    /// <summary>給弓（BowWeapon）用：true = 拉弓中，顯示拉弓圖</summary>
    public bool IsAiming { get; set; }

    /// <summary>給弓用：蓄力程度 0～1，越滿身體越往後仰</summary>
    public float AimCharge { get; set; }

    /// <summary>給弓用：放箭時呼叫，角色往後退一下、壓扁一下（後座力）</summary>
    public void PlayShotRecoil() => recoilTimer = recoilDuration;

    /// <summary>顯示角色圖的子物件（Visual）。弓把「搭在弦上的箭」放在它底下，才會跟著翻面、傾斜</summary>
    public Transform VisualTransform => visualTransform;

    /// <summary>
    /// 給弓用：目前顯示的是拉弓圖時，回傳箭搭在弦上的位置（Visual 裡的座標，單位）。
    /// 還沒有拉弓圖、或位置還沒量過時回傳 false，弓會改用武器掛點的位置。
    /// </summary>
    public bool TryGetShootNockLocal(out Vector2 local)
    {
        local = Vector2.zero;
        if (visual == null || shootSprite == null || visual.sprite != shootSprite || shootNock.sprite != shootSprite) return false;
        local = AnchorToLocal(shootNock.uv, shootSprite);
        return true;
    }

    [Tooltip("顯示角色圖的 SpriteRenderer（子物件 Visual 上）。留空會自動在子物件裡找")]
    public SpriteRenderer visual;

    [Header("各動作的圖（拖 Wanderer_xxx 進來）")]
    [Tooltip("站立")] public Sprite idleSprite;
    [Tooltip("跑步")] public Sprite runSprite;
    [Tooltip("跑步第 2 張（換另一隻腳）。有放的話跑步時兩張輪流切換，沒放就只用第 1 張")]
    public Sprite runSprite2;
    [Tooltip("蹬地：腳剛離地、全身往上伸直的那一下（沒放會借用往上跳的圖）")]
    public Sprite takeoffSprite;
    [Tooltip("往上跳（上升中）")] public Sprite jumpSprite;
    [Tooltip("最高點：快到頂、身體放鬆的那一下（沒放就直接從上升換成下落）")]
    public Sprite apexSprite;
    [Tooltip("往下掉（沒放會借用最高點的圖，再沒有就借往上跳的圖）")] public Sprite fallSprite;
    [Tooltip("落地瞬間蹲低緩衝（沒放會用站立的圖）")] public Sprite landSprite;
    [Tooltip("衝刺")] public Sprite dashSprite;
    [Tooltip("彈刀（包含揮空硬直）")] public Sprite parrySprite;
    [Tooltip("死亡（沒放會用站立的圖）")] public Sprite deathSprite;
    [Tooltip("拉弓（弓畫在圖裡、沒有箭，箭由弓的程式另外畫）。沒放的話在地上借站立圖、在空中借上升圖")]
    public Sprite shootSprite;

    [Header("跳躍用哪些圖（換圖太頻繁會像幻燈片，可以關掉幾張）")]
    [Tooltip("打勾：往下掉時換成下落圖。取消：下落也用上升圖，整個空中只用一張圖（2026-11-11 使用者試過，只用一張最順）")]
    public bool useFallSprite = false;
    [Tooltip("打勾：起跳後先顯示蹬地圖 takeoffDuration 秒。取消：一跳就直接換成上升圖（起跳拉長照樣有）。" +
             "蹬地圖只顯示 0.1 秒、緊接著又換上升圖，容易像閃一下")]
    public bool useTakeoffSprite = false;
    [Tooltip("打勾：快到最高點時換成最高點圖。取消：最高點不換圖")]
    public bool useApexSprite = false;
    [Tooltip("打勾：落地時顯示蹲低的落地圖 landDuration 秒。取消：落地只用站立圖壓扁再彈回（比較順）")]
    public bool useLandSprite = false;

    [Header("站立：呼吸")]
    [Tooltip("呼吸時身體伸縮的比例（0.02 = 2%）")]
    public float breathAmount = 0.02f;
    [Tooltip("每秒呼吸幾次")]
    public float breathRate = 0.8f;

    [Header("跑步：晃動")]
    [Tooltip("跑步時上下彈跳的高度（單位）")]
    public float runBobHeight = 0.05f;
    [Tooltip("每秒踏幾步")]
    public float runStepRate = 8f;
    [Tooltip("跑步時往前傾的角度")]
    public float runLeanAngle = 5f;

    [Header("起跳")]
    [Tooltip("離地瞬間縱向拉長的比例（像彈簧彈出去）")]
    public float takeoffStretch = 0.12f;
    [Tooltip("起跳後顯示蹬地圖、並從拉長恢復的時間（秒）")]
    public float takeoffDuration = 0.1f;

    [Header("空中（依速度連續變化，越接近最高點越放鬆）")]
    [Tooltip("上下速度都小於這個值時算「最高點」。越大，最高點的圖顯示越久（2.5 約 0.17 秒）")]
    public float apexSpeed = 2.5f;
    [Tooltip("上升最快時縱向拉長的比例")]
    public float jumpStretch = 0.08f;
    [Tooltip("下落最快時縱向拉長的比例")]
    public float fallStretch = 0.06f;
    [Tooltip("上升速度達到這個值時拉長到最大（通常等於跳躍力）")]
    public float riseSpeedForMaxStretch = 14f;
    [Tooltip("下落速度達到這個值時拉長到最大")]
    public float fallSpeedForMaxStretch = 20f;
    [Tooltip("在空中往前移動時往前傾的角度")]
    public float airLeanAngle = 6f;
    [Tooltip("水平速度達到這個值時傾斜到最大（通常等於移動速度）")]
    public float airSpeedForMaxLean = 7f;

    [Header("落地")]
    [Tooltip("落地瞬間壓扁的比例")]
    public float landSquash = 0.15f;
    [Tooltip("落地動作持續的時間（秒），這段時間會顯示落地圖並壓扁再回彈")]
    public float landDuration = 0.12f;

    [Header("衝刺")]
    [Tooltip("衝刺時橫向拉長的比例")]
    public float dashStretch = 0.15f;
    [Tooltip("衝刺時往前傾的角度。有衝刺圖（身體本來就壓低）時建議 0：圖以腳底為中心轉，傾斜會讓後腳浮起來（11-17 起 0）")]
    public float dashLeanAngle = 0f;

    [Header("彈刀")]
    [Tooltip("按下彈刀瞬間放大的比例")]
    public float parryPunch = 0.1f;
    [Tooltip("彈刀放大恢復需要的時間（秒）")]
    public float parryPunchDuration = 0.1f;

    [Header("死亡")]
    [Tooltip("死掉時往前倒下的角度（90 = 完全躺平）")]
    public float deathFallAngle = 85f;

    [Header("拉弓（弓）")]
    [Tooltip("拉弓圖裡箭搭在弦上的位置。由選單 BossGame → A → 整理角色圖並套用到玩家 自動填入，不用手動改")]
    public PoseAnchor shootNock;
    [Tooltip("弓拉滿時身體往後仰的角度")]
    public float aimLeanBack = 4f;
    [Tooltip("放箭時角色往後退多少（單位），做出後座力")]
    public float recoilKick = 0.06f;
    [Tooltip("放箭時橫向壓扁的比例")]
    public float recoilSquash = 0.05f;
    [Tooltip("後座力恢復需要的時間（秒）")]
    public float recoilDuration = 0.12f;

    [Header("換圖淡化")]
    [Tooltip("換圖時舊圖慢慢淡掉的時間（秒）。0 = 直接換（2026-11-11 使用者決定不要淡化）。調大比較柔但像殘影")]
    public float crossfadeDuration = 0f;

    [Header("武器掛點（平常在腰間，攻擊時在手上）")]
    [Tooltip("打勾：遊戲執行時 WeaponMount 會跟著目前這張圖的腰間／手移動。取消：WeaponMount 固定在 Prefab 設定的位置。" +
             "目前預設關閉，等跟 B 討論好武器怎麼顯示再打開（Play 中勾起來可以先看效果，停止後會自動恢復）")]
    public bool weaponFollowsBody = false;
    [Tooltip("武器掛點。留空會自動找名叫 WeaponMount 的子物件")]
    public Transform weaponMount;
    [Tooltip("掛點移到新位置有多快，越大越快（30 大約 0.1 秒到位，跟換圖淡化差不多；腰 → 手也是這個速度，像拔刀）")]
    public float handFollowSpeed = 30f;
    [Tooltip("每張圖的腰間（刀插在腰帶上的位置）。由選單 BossGame → A → 整理角色圖並套用到玩家 自動填入，不用手動改")]
    public PoseAnchor[] waistPoints;
    [Tooltip("每張圖的手（攻擊時拿刀的位置）。由選單 BossGame → A → 整理角色圖並套用到玩家 自動填入，不用手動改")]
    public PoseAnchor[] handPoints;

    [Header("其他")]
    [Tooltip("姿勢切換的平滑速度，越大越快、越小越軟")]
    public float smoothing = 20f;
    [Tooltip("沒有最高點圖時：在空中往上的速度大於這個值算「跳」，否則算「掉」")]
    public float jumpFallThreshold = 0.1f;
    [Tooltip("左右輸入大於這個值才算在跑")]
    public float runThreshold = 0.01f;

    PlayerController controller;
    PlayerDash dash;
    PlayerParry parry;
    PlayerHealth health;
    Rigidbody2D body;

    Transform visualTransform;
    Vector3 baseLocalPosition;
    Vector3 baseLocalScale;
    float baseAngle;

    State current;
    float stateTime;
    bool wasGrounded = true;
    float landTimer;
    float takeoffTimer;
    float recoilTimer;
    Vector2 poseScale = Vector2.one;  // 平滑過的拉伸／壓扁
    float poseLean;                   // 平滑過的傾斜角度

    // 交叉淡化用：Visual 底下的子物件，顯示「上一張圖」並慢慢變透明
    const string GhostName = "Crossfade Ghost";
    SpriteRenderer ghost;
    float ghostTimer;

    // 武器掛點跟著腰間／手
    Vector3 mountBaseLocalPosition;
    Quaternion mountBaseLocalRotation;
    Sprite handSprite;          // 上次查位置的圖（同一張圖、同一個模式不用重查）
    bool handLookupInHand;      // 上次查的是手（true）還是腰間（false）
    bool hasHandTarget;         // 有沒有查到過任何位置
    Vector2 handTarget;         // 目標：手在 Visual 裡的位置（單位）
    Vector2 handCurrent;        // 平滑移動中的位置
    float handTargetAngle;      // 目標：這個姿勢的武器角度
    float handCurrentAngle;     // 平滑轉動中的角度
    bool handSnapped;           // 第一次直接放到位，不要從原點滑過去

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        dash = GetComponent<PlayerDash>();
        parry = GetComponent<PlayerParry>();
        health = GetComponent<PlayerHealth>();
        body = GetComponent<Rigidbody2D>();
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();

        if (visual != null)
        {
            visualTransform = visual.transform;
            baseLocalPosition = visualTransform.localPosition;
            baseLocalScale = visualTransform.localScale;
            baseAngle = visualTransform.localEulerAngles.z;
            CreateGhost();
        }

        if (weaponMount == null) weaponMount = transform.Find("WeaponMount");
        if (weaponMount != null)
        {
            mountBaseLocalPosition = weaponMount.localPosition;
            mountBaseLocalRotation = weaponMount.localRotation;
        }
    }

    void OnEnable()
    {
        // 玩家真的起跳時才播蹬地動作（土狼時間跳、提早按的跳也算）
        if (controller != null) controller.Jumped += OnJumped;
    }

    void OnJumped() => takeoffTimer = takeoffDuration;

    /// <summary>
    /// 在 Visual 底下建立淡化用的子物件（只在遊戲執行時建立，不會存進 Prefab）。
    /// 放在 Visual 底下 → 自動跟著拉伸、傾斜、翻面；每張圖的基準點都對齊過，所以疊起來位置一致。
    /// 如果已經有（例如整個場景被複製過），就沿用，不重複建立。
    /// </summary>
    void CreateGhost()
    {
        Transform existing = visualTransform.Find(GhostName);
        if (existing != null) ghost = existing.GetComponent<SpriteRenderer>();
        if (ghost == null)
        {
            var go = new GameObject(GhostName);
            go.transform.SetParent(visualTransform, false);
            ghost = go.AddComponent<SpriteRenderer>();
        }
        ghost.sharedMaterial = visual.sharedMaterial;
        ghost.sortingLayerID = visual.sortingLayerID;
        ghost.sortingOrder = visual.sortingOrder + 1;  // 角色 10、淡化 11、武器 12
        ghost.enabled = false;
    }

    void StartGhost(Sprite previous)
    {
        if (ghost == null) return;
        ghost.sprite = previous;
        ghost.flipX = visual.flipX;
        ghost.flipY = visual.flipY;
        ghostTimer = crossfadeDuration;
        UpdateGhost(0f);
    }

    void StopGhost()
    {
        ghostTimer = 0f;
        if (ghost != null) ghost.enabled = false;
    }

    /// <summary>舊圖慢慢變透明。顏色跟著主圖（受傷閃紅、彈刀閃光時一起變色）</summary>
    void UpdateGhost(float dt)
    {
        if (ghost == null || ghostTimer <= 0f) return;
        ghostTimer -= dt;
        if (ghostTimer <= 0f || crossfadeDuration <= 0f) { StopGhost(); return; }

        float k = ghostTimer / crossfadeDuration;   // 1 → 0
        Color c = visual.color;
        c.a *= k * k;                               // 先淡得快、後面收尾慢，比較柔
        ghost.color = c;
        ghost.enabled = true;
    }

    void OnDisable()
    {
        if (controller != null) controller.Jumped -= OnJumped;
        StopGhost();
        ResetWeaponMount();
        recoilTimer = 0f;

        // 停用時（例如暫停）把 Visual 恢復原狀
        if (visualTransform == null) return;
        visualTransform.localPosition = baseLocalPosition;
        visualTransform.localScale = baseLocalScale;
        visualTransform.localRotation = Quaternion.Euler(0f, 0f, baseAngle);
    }

    void Update()
    {
        if (visualTransform == null) return;
        float dt = Time.deltaTime;

        // 剛落地 → 開始落地動作（起跳由 PlayerController.Jumped 通知，見 OnJumped）
        bool grounded = controller.IsGrounded;
        if (grounded && !wasGrounded) landTimer = landDuration;
        wasGrounded = grounded;
        if (landTimer > 0f) landTimer -= dt;
        if (takeoffTimer > 0f) takeoffTimer -= dt;
        if (recoilTimer > 0f) recoilTimer -= dt;

        State next = ChooseState();
        bool stateChanged = next != current;
        if (stateChanged) { current = next; stateTime = 0f; }
        stateTime += dt;

        UpdateSprite(stateChanged);
        UpdateMotion(dt);
        UpdateGhost(dt);
        UpdateWeaponMount(dt);
    }

    /// <summary>
    /// 把 WeaponMount 移到目前這張圖的手上。放在 UpdateMotion 後面，
    /// 才會用到這一格的拉伸、傾斜、跑步彈跳。
    /// </summary>
    void UpdateWeaponMount(float dt)
    {
        if (weaponMount == null || visualTransform == null) return;
        if (!weaponFollowsBody) { ResetWeaponMount(); return; }

        // 換圖或切換腰／手了才重查；這張圖沒量過就留在上一個位置
        if (visual.sprite != handSprite || WeaponInHand != handLookupInHand)
        {
            handSprite = visual.sprite;
            handLookupInHand = WeaponInHand;
            // 腰間沒量過（例如舊的 Prefab）就退回用手的位置
            PoseAnchor[] anchors = WeaponInHand || waistPoints == null || waistPoints.Length == 0 ? handPoints : waistPoints;
            if (TryGetAnchor(anchors, handSprite, out Vector2 point, out float angle))
            {
                handTarget = point;
                handTargetAngle = angle;
                hasHandTarget = true;
            }
        }
        if (!hasHandTarget) return;

        if (!handSnapped)
        {
            handCurrent = handTarget;
            handCurrentAngle = handTargetAngle;
            handSnapped = true;
        }
        else
        {
            // 換姿勢、腰 ↔ 手時，位置和角度一起平滑過去（腰 → 手看起來像拔刀）
            float t = 1f - Mathf.Exp(-handFollowSpeed * dt);
            handCurrent = Vector2.Lerp(handCurrent, handTarget, t);
            handCurrentAngle = Mathf.LerpAngle(handCurrentAngle, handTargetAngle, t);
        }

        // Visual 裡的位置 → 世界座標（自動包含拉伸、傾斜、面向翻轉）
        Vector3 world = visualTransform.TransformPoint(handCurrent);
        weaponMount.position = new Vector3(world.x, world.y, weaponMount.position.z);
        // 身體前傾、死亡倒下時跟著轉，再加上這個姿勢的武器角度
        weaponMount.localRotation = visualTransform.localRotation * Quaternion.Euler(0f, 0f, handCurrentAngle);
    }

    /// <summary>查某張圖的腰間／手在 Visual 裡的位置（單位，相對於圖的基準點）和武器角度</summary>
    static bool TryGetAnchor(PoseAnchor[] anchors, Sprite sprite, out Vector2 position, out float angle)
    {
        position = Vector2.zero;
        angle = 0f;
        if (sprite == null || anchors == null) return false;
        foreach (var anchor in anchors)
        {
            if (anchor.sprite != sprite) continue;
            position = AnchorToLocal(anchor.uv, sprite);
            angle = anchor.angle;
            return true;
        }
        return false;
    }

    /// <summary>圖裡 0～1 的位置 → Visual 裡的座標（單位，以圖的基準點為原點）</summary>
    static Vector2 AnchorToLocal(Vector2 uv, Sprite sprite)
    {
        Vector2 pixel = Vector2.Scale(uv, sprite.rect.size);   // 0～1 → 圖裡的像素
        return (pixel - sprite.pivot) / sprite.pixelsPerUnit;  // 以基準點為原點，換成單位
    }

    /// <summary>WeaponMount 回到 Prefab 設定的位置</summary>
    void ResetWeaponMount()
    {
        handSprite = null;
        handSnapped = false;
        if (weaponMount == null) return;
        weaponMount.localPosition = mountBaseLocalPosition;
        weaponMount.localRotation = mountBaseLocalRotation;
    }

    /// <summary>依優先順序決定現在是什麼動作</summary>
    State ChooseState()
    {
        if (health != null && health.IsDead) return State.Death;
        if (dash != null && dash.IsDashing) return State.Dash;
        if (parry != null && parry.IsParrying) return State.Parry;
        if (IsAiming) return State.Aim;  // 拉弓：地上、空中都用拉弓圖

        float vy = body != null ? body.linearVelocity.y : 0f;

        // 蹬地放在「是否在地上」前面：按下跳的那一格就換圖，不用等物理離地
        // 不用蹬地圖時直接換上升圖（拉長的動作在 UpdateMotion 照樣做）
        if (takeoffTimer > 0f && vy > 0f) return useTakeoffSprite ? State.Takeoff : State.Jump;

        if (!controller.IsGrounded)
        {
            if (useApexSprite && apexSprite != null && Mathf.Abs(vy) < apexSpeed) return State.Apex;
            return vy > jumpFallThreshold ? State.Jump : State.Fall;
        }

        // 不用落地圖（或沒有圖）就照常站／跑，只做壓扁
        if (useLandSprite && landTimer > 0f && landSprite != null) return State.Land;
        if (Mathf.Abs(controller.MoveInput) > runThreshold) return State.Run;
        return State.Idle;
    }

    void UpdateSprite(bool stateChanged)
    {
        Sprite sprite = current switch
        {
            State.Run => RunFrame(),
            State.Takeoff => FirstAvailable(takeoffSprite, jumpSprite),
            State.Jump => jumpSprite,
            State.Apex => apexSprite,
            State.Fall => useFallSprite ? FirstAvailable(fallSprite, apexSprite, jumpSprite) : FirstAvailable(jumpSprite, fallSprite),
            State.Land => landSprite,
            State.Dash => dashSprite,
            State.Parry => parrySprite,
            State.Death => deathSprite,
            State.Aim => shootSprite,
            _ => idleSprite,
        };
        // 沒有圖（例如衝刺、彈刀圖還沒生）：在地上借站立圖，在空中借上升圖，才不會跳到一半突然站直
        if (sprite == null) sprite = controller.IsGrounded ? idleSprite : FirstAvailable(jumpSprite, idleSprite);
        if (sprite == null || visual.sprite == sprite) return;

        Sprite previous = visual.sprite;
        visual.sprite = sprite;

        // 衝刺、彈刀、死亡、拉弓要立刻看得出來 → 直接換；跑步兩張輪流（狀態沒變）也直接換
        bool instant = current == State.Dash || current == State.Parry || current == State.Death || current == State.Aim
                       || (current == State.Run && !stateChanged);
        if (instant || crossfadeDuration <= 0f || previous == null) StopGhost();
        else StartGhost(previous);
    }

    /// <summary>回傳第一張有放的圖（缺圖時借用別張）。用 != null 判斷，因為 Unity 物件的 null 比較特殊，不能用 ??</summary>
    static Sprite FirstAvailable(params Sprite[] sprites)
    {
        foreach (var sprite in sprites)
            if (sprite != null) return sprite;
        return null;
    }

    /// <summary>跑步時每踏一步換一張圖（跟上下彈跳同步）</summary>
    Sprite RunFrame()
    {
        if (runSprite2 == null) return runSprite;
        int step = Mathf.FloorToInt(stateTime * runStepRate);
        return step % 2 == 0 ? runSprite : runSprite2;
    }

    void UpdateMotion(float dt)
    {
        // 1. 每個動作的基本姿勢（會平滑過渡）
        Vector2 targetScale = Vector2.one;
        float targetLean = 0f;
        switch (current)
        {
            case State.Run:
                targetLean = runLeanAngle;
                break;
            case State.Takeoff:
            case State.Jump:
            case State.Apex:
            case State.Fall:
            {
                // 依速度連續變化：上升越快越長，接近最高點恢復，下落越快又慢慢拉長
                float vy = body != null ? body.linearVelocity.y : 0f;
                float stretch = vy > 0f
                    ? jumpStretch * Mathf.Clamp01(vy / Mathf.Max(0.01f, riseSpeedForMaxStretch))
                    : fallStretch * Mathf.Clamp01(-vy / Mathf.Max(0.01f, fallSpeedForMaxStretch));
                targetScale = new Vector2(1f - stretch * 0.5f, 1f + stretch);

                // 往前跳時身體跟著前傾
                float vx = body != null ? Mathf.Abs(body.linearVelocity.x) : 0f;
                targetLean = airLeanAngle * Mathf.Clamp01(vx / Mathf.Max(0.01f, airSpeedForMaxLean));
                break;
            }
            case State.Dash:
                targetScale = new Vector2(1f + dashStretch, 1f - dashStretch * 0.5f);
                targetLean = dashLeanAngle;
                break;
            case State.Death:
                targetLean = deathFallAngle;  // 以腳底為中心往前倒
                break;
            case State.Aim:
                targetLean = -aimLeanBack * Mathf.Clamp01(AimCharge);  // 越拉越往後仰（負的 = 往後）
                break;
        }
        float t = 1f - Mathf.Exp(-smoothing * dt);
        poseScale = Vector2.Lerp(poseScale, targetScale, t);
        poseLean = Mathf.Lerp(poseLean, targetLean, t);

        // 2. 疊上即時的晃動（不平滑，才會有彈性）
        float sx = poseScale.x, sy = poseScale.y, offsetY = 0f;

        if (current == State.Idle)
        {
            float breath = Mathf.Sin(stateTime * breathRate * Mathf.PI * 2f) * breathAmount;
            sy *= 1f + breath;
            sx *= 1f - breath * 0.5f;
        }
        else if (current == State.Run)
        {
            offsetY = Mathf.Abs(Mathf.Sin(stateTime * runStepRate * Mathf.PI)) * runBobHeight;
        }
        else if (current == State.Parry && parryPunchDuration > 0f)
        {
            float k = 1f - Mathf.Clamp01(stateTime / parryPunchDuration);
            sx *= 1f + parryPunch * k;
            sy *= 1f + parryPunch * k;
        }

        if (takeoffTimer > 0f && takeoffDuration > 0f)
        {
            float k = takeoffTimer / takeoffDuration;
            sy *= 1f + takeoffStretch * k;
            sx *= 1f - takeoffStretch * k * 0.5f;
        }

        if (landTimer > 0f && landDuration > 0f && controller.IsGrounded)
        {
            float k = landTimer / landDuration;
            sy *= 1f - landSquash * k;
            sx *= 1f + landSquash * k * 0.5f;
        }

        // 放箭的後座力：往後退一點、橫向壓扁一下（Visual 的 -x 就是背後，面向左時父物件翻面會自動鏡像）
        float offsetX = 0f;
        if (recoilTimer > 0f && recoilDuration > 0f)
        {
            float k = recoilTimer / recoilDuration;
            offsetX = -recoilKick * k;
            sx *= 1f - recoilSquash * k;
        }

        // 3. 套用到 Visual。往前傾 = 角度取負（面向左時父物件翻面，會自動鏡像）
        visualTransform.localScale = new Vector3(baseLocalScale.x * sx, baseLocalScale.y * sy, baseLocalScale.z);
        visualTransform.localPosition = baseLocalPosition + new Vector3(offsetX, offsetY, 0f);
        visualTransform.localRotation = Quaternion.Euler(0f, 0f, baseAngle - poseLean);
    }
}
