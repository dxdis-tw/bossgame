using UnityEngine;

/// <summary>
/// 鏡頭小震動。D 的 GameFlowController 會自動掛到 Main Camera 上，聽 GameEvents 決定要震多大，
/// 不用放進場景、各組也不用改程式。
///
/// 其他人想自己加震動（例如 B 的第五段落地、C 的大招）：
///   CameraShake.Shake(0.4f);   // 0～1，越大越晃；連續呼叫會疊加，最多到 1
///   CameraShake.Punch(0.04f);  // 鏡頭往內推一下再彈回（0.04 = 拉近 4%），彈刀成功時用
/// </summary>
[DisallowMultipleComponent]
public sealed class CameraShake : MonoBehaviour
{
    static CameraShake instance;

    [Header("整體")]
    [Tooltip("全部震動的倍率：0 = 關掉，1 = 預設，2 = 加倍")]
    [Range(0f, 2f)] public float intensity = 1f;
    [Tooltip("震動量 1 時，鏡頭最多偏移多少（世界單位；畫面高約 13.6 單位）")]
    public float maxOffset = 0.3f;
    [Tooltip("震動量 1 時，鏡頭最多歪幾度")]
    public float maxRoll = 0.8f;
    [Tooltip("晃動頻率：越大越像抖動，越小越像搖晃")]
    public float frequency = 22f;
    [Tooltip("每秒消退多少震動量（1.8 = 從最大震動到停下約 0.55 秒）")]
    public float recoverySpeed = 1.8f;

    [Header("各事件的震動量（0～1，實際晃動 ≈ 震動量的平方，所以小數字會很輕）")]
    [Tooltip("彈刀成功")]
    [Range(0f, 1f)] public float parry = 0.45f;
    [Tooltip("玩家受傷")]
    [Range(0f, 1f)] public float playerHurt = 0.5f;
    [Tooltip("打中 Boss：傷害很小時用 X，傷害達到「打中 Boss 滿震傷害」時用 Y（12-01 調大：以前 0.2～0.35 幾乎看不出來）")]
    public Vector2 bossHit = new Vector2(0.32f, 0.5f);
    [Tooltip("一次打掉這麼多血時，用「打中 Boss」的最大震動量")]
    public float bossHitFullDamage = 25f;
    [Tooltip("Boss 進入第二階段")]
    [Range(0f, 1f)] public float bossPhaseTwo = 0.6f;
    [Tooltip("Boss 死亡")]
    [Range(0f, 1f)] public float bossDied = 0.75f;
    [Tooltip("玩家死亡")]
    [Range(0f, 1f)] public float playerDied = 0.55f;

    [Header("鏡頭推近（Punch）")]
    [Tooltip("推近後回到原本大小的速度（每秒）；越大彈回越快")]
    public float punchRecoverySpeed = 6f;

    float trauma;
    float punch;
    float baseOrthoSize = -1f;
    Camera cam;
    float seed;
    Vector3 appliedOffset;
    Quaternion appliedRoll = Quaternion.identity;
    float lastPlayerHealth = -1f, lastBossHealth = -1f;
    int lastPhase = 1;

    /// <summary>加一下震動（0～1）。場景裡沒有 CameraShake 時什麼都不做。</summary>
    public static void Shake(float amount)
    {
        if (instance != null) instance.AddTrauma(amount);
    }

    /// <summary>鏡頭往內推一下再彈回（0.04 = 拉近 4%）。場景裡沒有 CameraShake 時什麼都不做。</summary>
    public static void Punch(float amount)
    {
        if (instance != null) instance.punch = Mathf.Clamp(Mathf.Max(instance.punch, amount), 0f, .3f);
    }

    /// <summary>立刻停止震動（換關卡、回標題時用）。</summary>
    public static void Stop()
    {
        if (instance == null) return;
        instance.trauma = 0f;
        instance.punch = 0f;
    }

    public void AddTrauma(float amount) => trauma = Mathf.Clamp01(trauma + Mathf.Max(0f, amount));

    // 關閉 Domain Reload 時，不沿用上一輪 Play 的物件。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    void Awake()
    {
        seed = Random.value * 100f;
        cam = GetComponent<Camera>();
    }

    void OnEnable()
    {
        instance = this;
        GameEvents.PlayerParried += OnParried;
        GameEvents.PlayerHealthChanged += OnPlayerHealth;
        GameEvents.BossHealthChanged += OnBossHealth;
        GameEvents.BossPhaseChanged += OnBossPhase;
        GameEvents.BossDied += OnBossDied;
        GameEvents.PlayerDied += OnPlayerDied;
    }

    void OnDisable()
    {
        if (instance == this) instance = null;
        GameEvents.PlayerParried -= OnParried;
        GameEvents.PlayerHealthChanged -= OnPlayerHealth;
        GameEvents.BossHealthChanged -= OnBossHealth;
        GameEvents.BossPhaseChanged -= OnBossPhase;
        GameEvents.BossDied -= OnBossDied;
        GameEvents.PlayerDied -= OnPlayerDied;
        RemoveOffset();
        trauma = 0f;
        punch = 0f;
        RestoreZoom();
    }

    void OnParried() => AddTrauma(parry);
    void OnBossDied() => AddTrauma(bossDied);
    void OnPlayerDied() => AddTrauma(playerDied);

    // 血量變少才震；變多代表新的一場開始（回滿血），只記下數字。
    void OnPlayerHealth(float current, float max)
    {
        if (lastPlayerHealth >= 0f && current < lastPlayerHealth - .01f) AddTrauma(playerHurt);
        lastPlayerHealth = current;
    }

    // 用 Boss 血量變化判斷「打中了」，刀、箭、反彈子彈、測試按鈕都算得到。
    void OnBossHealth(float current, float max)
    {
        if (lastBossHealth >= 0f && current < lastBossHealth - .01f)
        {
            float t = bossHitFullDamage > 0f ? Mathf.Clamp01((lastBossHealth - current) / bossHitFullDamage) : 1f;
            AddTrauma(Mathf.Lerp(bossHit.x, bossHit.y, t));
        }
        lastBossHealth = current;
    }

    void OnBossPhase(int phase)
    {
        if (phase >= 2 && phase > lastPhase) AddTrauma(bossPhaseTwo);
        lastPhase = phase;
    }

    void LateUpdate()
    {
        UpdateZoom();
        // 先拿掉上一格加上去的偏移再重算，鏡頭就算被別的程式移動也不會越晃越歪。
        RemoveOffset();
        if (trauma <= 0f || Time.timeScale <= 0f) return;   // 暫停時不晃

        float shake = trauma * trauma * intensity;
        float t = Time.time * frequency;
        appliedOffset = new Vector3(Noise(0f, t), Noise(1f, t), 0f) * (maxOffset * shake);
        appliedRoll = Quaternion.Euler(0f, 0f, Noise(2f, t) * maxRoll * shake);
        transform.localPosition += appliedOffset;
        transform.localRotation *= appliedRoll;

        trauma = Mathf.Max(0f, trauma - recoverySpeed * Time.deltaTime);
    }

    float Noise(float channel, float t) => Mathf.PerlinNoise(seed + channel * 17.3f, t) * 2f - 1f;

    // 推近用真實時間（頓幀、暫停時也會彈回來，不會卡在拉近的狀態）
    void UpdateZoom()
    {
        if (cam == null || !cam.orthographic) return;
        if (punch <= 0f) { RestoreZoom(); return; }
        if (baseOrthoSize < 0f) baseOrthoSize = cam.orthographicSize;
        cam.orthographicSize = baseOrthoSize * (1f - punch);
        punch = Mathf.Max(0f, punch - punch * punchRecoverySpeed * Time.unscaledDeltaTime - .002f);
    }

    void RestoreZoom()
    {
        if (cam != null && baseOrthoSize > 0f) cam.orthographicSize = baseOrthoSize;
        baseOrthoSize = -1f;
    }

    void RemoveOffset()
    {
        transform.localPosition -= appliedOffset;
        transform.localRotation *= Quaternion.Inverse(appliedRoll);
        appliedOffset = Vector3.zero;
        appliedRoll = Quaternion.identity;
    }
}
