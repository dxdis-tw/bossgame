using UnityEngine;

/// <summary>
/// 依玩家目前的狀態換圖，並用程式做出動作感。掛在 Player 根物件上。
///
/// 每個動作只要一張圖（例如站立、跑步、跳躍各一張），
/// 呼吸、跑步晃動、跳躍拉長、落地壓扁、衝刺前傾都由這支程式做。
///
/// 跳躍分成 5 段（參考空洞騎士、死亡細胞：按下立刻離地，不先蹲）：
///   蹬地 Takeoff（起跳後 takeoffDuration 秒）→ 上升 Jump → 最高點 Apex（上下速度都很小）
///   → 下落 Fall → 落地 Land（著地後 landDuration 秒）
///
/// 只會動子物件 Visual（放圖片的那個），不會影響碰撞框和 WeaponMount。
/// 圖沒放的動作會自動借用別張：Takeoff 借 Jump；沒有 Apex 就直接分上升／下落；
/// Fall 借 Apex 再借 Jump；Land 沒圖就只壓扁；其他借 Idle；Idle 也沒放就維持原本的圖（方塊）。
///
/// 換圖時會「交叉淡化」：舊圖疊在新圖上面，在 crossfadeDuration 秒內慢慢淡掉，姿勢不會啪一下跳過去。
/// 衝刺、彈刀、死亡要立刻看得出來，所以直接換；跑步兩張圖輪流也直接換（淡化會糊掉）。
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerAnimator : MonoBehaviour
{
    enum State { Idle, Run, Takeoff, Jump, Apex, Fall, Land, Dash, Parry, Death }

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
    [Tooltip("衝刺時往前傾的角度")]
    public float dashLeanAngle = 10f;

    [Header("彈刀")]
    [Tooltip("按下彈刀瞬間放大的比例")]
    public float parryPunch = 0.1f;
    [Tooltip("彈刀放大恢復需要的時間（秒）")]
    public float parryPunchDuration = 0.1f;

    [Header("死亡")]
    [Tooltip("死掉時往前倒下的角度（90 = 完全躺平）")]
    public float deathFallAngle = 85f;

    [Header("換圖淡化")]
    [Tooltip("換圖時舊圖慢慢淡掉的時間（秒），讓換姿勢比較自然。0 = 直接換。太長會像殘影")]
    public float crossfadeDuration = 0.1f;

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
    Vector2 poseScale = Vector2.one;  // 平滑過的拉伸／壓扁
    float poseLean;                   // 平滑過的傾斜角度

    // 交叉淡化用：Visual 底下的子物件，顯示「上一張圖」並慢慢變透明
    const string GhostName = "Crossfade Ghost";
    SpriteRenderer ghost;
    float ghostTimer;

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

        State next = ChooseState();
        bool stateChanged = next != current;
        if (stateChanged) { current = next; stateTime = 0f; }
        stateTime += dt;

        UpdateSprite(stateChanged);
        UpdateMotion(dt);
        UpdateGhost(dt);
    }

    /// <summary>依優先順序決定現在是什麼動作</summary>
    State ChooseState()
    {
        if (health != null && health.IsDead) return State.Death;
        if (dash != null && dash.IsDashing) return State.Dash;
        if (parry != null && parry.IsParrying) return State.Parry;

        float vy = body != null ? body.linearVelocity.y : 0f;

        // 蹬地放在「是否在地上」前面：按下跳的那一格就換圖，不用等物理離地
        if (takeoffTimer > 0f && vy > 0f) return State.Takeoff;

        if (!controller.IsGrounded)
        {
            if (apexSprite != null && Mathf.Abs(vy) < apexSpeed) return State.Apex;
            return vy > jumpFallThreshold ? State.Jump : State.Fall;
        }

        if (landTimer > 0f && landSprite != null) return State.Land;  // 沒有落地圖就照常站／跑，只做壓扁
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
            State.Fall => FirstAvailable(fallSprite, apexSprite, jumpSprite),
            State.Land => landSprite,
            State.Dash => dashSprite,
            State.Parry => parrySprite,
            State.Death => deathSprite,
            _ => idleSprite,
        };
        if (sprite == null) sprite = idleSprite;
        if (sprite == null || visual.sprite == sprite) return;

        Sprite previous = visual.sprite;
        visual.sprite = sprite;

        // 衝刺、彈刀、死亡要立刻看得出來 → 直接換；跑步兩張輪流（狀態沒變）也直接換
        bool instant = current == State.Dash || current == State.Parry || current == State.Death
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

        // 3. 套用到 Visual。往前傾 = 角度取負（面向左時父物件翻面，會自動鏡像）
        visualTransform.localScale = new Vector3(baseLocalScale.x * sx, baseLocalScale.y * sy, baseLocalScale.z);
        visualTransform.localPosition = baseLocalPosition + Vector3.up * offsetY;
        visualTransform.localRotation = Quaternion.Euler(0f, 0f, baseAngle - poseLean);
    }
}
