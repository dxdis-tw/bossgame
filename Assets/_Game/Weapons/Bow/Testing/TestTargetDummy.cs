using UnityEngine;

/// <summary>
/// 【測試用】弓的靶子（A 負責）。選單 BossGame → A → 在 Test_A 放弓和靶子 會自動放一個到 Test_A。
///   - 實作 IDamageable：被箭打到會扣血、閃白，頭上顯示血量和這次扣的血
///   - 血扣光後過一下自動回滿，可以一直練
///   - 左上角下面顯示「大招累積」：收到的 GameEvents.PlayerDamageDealt 總和，確認打到時有通知大招
///   - 子彈（IParryable）打到不算，不會影響練習
/// </summary>
public class TestTargetDummy : MonoBehaviour, IDamageable
{
    [Tooltip("靶子的血量")]
    public float maxHealth = 100f;
    [Tooltip("血扣光後幾秒回滿")]
    public float refillDelay = 1f;

    const float FlashDuration = 0.1f;
    const float HitTextDuration = 0.8f;

    float current;
    float lastHit;
    float hitTextTimer;
    float flashTimer;
    float refillTimer;
    float totalDamageEvents;
    SpriteRenderer sr;
    Color baseColor;
    GUIStyle style;

    void Awake()
    {
        current = maxHealth;
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;
    }

    void OnEnable() => GameEvents.PlayerDamageDealt += OnPlayerDamageDealt;
    void OnDisable() => GameEvents.PlayerDamageDealt -= OnPlayerDamageDealt;

    void OnPlayerDamageDealt(float amount) => totalDamageEvents += amount;

    public void TakeDamage(DamageInfo info)
    {
        // 子彈（可以彈刀的東西）打到不算
        if (info.source != null && info.source.GetComponent<IParryable>() != null) return;
        if (refillTimer > 0f) return;  // 回血中

        current = Mathf.Max(0f, current - info.amount);
        lastHit = info.amount;
        hitTextTimer = HitTextDuration;
        flashTimer = FlashDuration;
        if (current <= 0f) refillTimer = refillDelay;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (hitTextTimer > 0f) hitTextTimer -= dt;
        if (flashTimer > 0f) flashTimer -= dt;
        if (refillTimer > 0f)
        {
            refillTimer -= dt;
            if (refillTimer <= 0f) current = maxHealth;
        }
        if (sr != null) sr.color = flashTimer > 0f ? Color.white : baseColor;
    }

    void OnGUI()
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(16, Screen.height / 45), alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = Color.white;
        }

        // 靶子頭上：血量、這次扣的血
        Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * (transform.lossyScale.y * 0.5f + 0.5f));
        if (screen.z > 0f)
        {
            string text = refillTimer > 0f ? "打倒了！回血中…" : $"靶子 {current:0} / {maxHealth:0}";
            if (hitTextTimer > 0f) text += $"\n-{lastHit:0.#}";
            float y = Screen.height - screen.y;
            GUI.Label(new Rect(screen.x - 150, y - 50, 300, 60), text, style);
        }

        // 左上角（TestAHelper 的血量、按鍵說明、Boss 血量下面）：大招累積
        var left = new GUIStyle(style) { alignment = TextAnchor.UpperLeft };
        GUI.Label(new Rect(20, 20 + style.fontSize * 5.5f, Screen.width, 40), $"大招累積（收到的傷害事件）：{totalDamageEvents:0.#}", left);
    }
}
