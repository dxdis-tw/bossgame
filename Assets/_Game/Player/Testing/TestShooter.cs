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
    [Tooltip("幾秒射一輪")]
    public float fireInterval = 1f;
    [Tooltip("一輪射幾發（扇形散開，1 = 只射一發直線）")]
    [Min(1)] public int bulletsPerShot = 3;
    [Tooltip("扇形總角度（度），發數大於 1 才有用")]
    public float spreadAngle = 30f;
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

        Vector2 aim = (player.position - transform.position).normalized;

        for (int i = 0; i < bulletsPerShot; i++)
        {
            // 把子彈平均分在 -spreadAngle/2 ～ +spreadAngle/2 之間
            float angle = 0f;
            if (bulletsPerShot > 1)
                angle = Mathf.Lerp(-spreadAngle / 2f, spreadAngle / 2f, i / (float)(bulletsPerShot - 1));

            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * aim;
            bool canBeParried = Random.value < parryableChance;  // 每發各自決定顏色
            TestProjectile.Spawn(transform.position, dir * bulletSpeed, damage, canBeParried, gameObject);
        }
    }
}
