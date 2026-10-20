using UnityEngine;

/// <summary>
/// 【測試用】每隔一段時間往玩家射子彈，用來練習彈刀和衝刺閃避。
/// 正式的 Boss 由 C 負責，這個只放在 A 的測試場景。
///
/// 用法：建一個空物件，掛上這個腳本，按 Play 就會開始射。不需要做 Prefab。
///   黃色子彈 = 可以彈刀
///   紅色子彈 = 不能彈刀，只能閃
/// </summary>
public class TestShooter : MonoBehaviour
{
    [Tooltip("幾秒射一發")]
    public float fireInterval = 1.5f;
    [Tooltip("子彈速度")]
    public float bulletSpeed = 8f;
    [Tooltip("子彈傷害")]
    public float damage = 10f;
    [Tooltip("子彈可以被彈刀的機率（0 = 全部紅色，1 = 全部黃色）")]
    [Range(0f, 1f)] public float parryableChance = 0.7f;

    Transform player;
    float timer;

    void Start()
    {
        var health = FindAnyObjectByType<PlayerHealth>();
        if (health != null) player = health.transform;
        else Debug.LogWarning("TestShooter：場景裡找不到 PlayerHealth");
    }

    void Update()
    {
        if (player == null) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = fireInterval;

        Vector2 dir = (player.position - transform.position).normalized;
        bool canBeParried = Random.value < parryableChance;
        TestProjectile.Spawn(transform.position, dir * bulletSpeed, damage, canBeParried, gameObject);
    }
}
