using UnityEngine;

public class TestInteractiveController : MonoBehaviour
{
    [Header("測試按鍵說明")]
    [SerializeField] private KeyCode damageKey = KeyCode.Space;      // 按 Space 扣 Boss 50 血
    [SerializeField] private KeyCode phase2Key = KeyCode.Alpha2;    // 按 2 鍵直接切換至二階段
    [SerializeField] private KeyCode parryBackKey = KeyCode.P;      // 按 P 鍵模擬彈反場上的 Boss 子彈

    private BossController boss;

    private void Update()
    {
        // 快取尋找 Boss
        if (boss == null)
        {
            boss = FindAnyObjectByType<BossController>();
            return;
        }

        // 1. 按下空白鍵：直接對 Boss 造成 50 點傷害（可用來測試血量門檻與死亡）
        if (Input.GetKeyDown(damageKey))
        {
            DamageInfo info = new DamageInfo(50f, gameObject, false);
            boss.TakeDamage(info);
            Debug.Log($"<color=yellow>[TestInput] 手動攻擊 Boss！扣除 50 點血量。</color>");
        }

        // 2. 按下 2 鍵：直接觸發 Boss 進入硬直 (Stagger) 狀態 2 秒
        if (Input.GetKeyDown(phase2Key))
        {
            boss.TriggerStagger(2.0f);
            Debug.Log($"<color=yellow>[TestInput] 手動觸發 Boss 進入 2 秒硬直 (Stagger)！</color>");
        }

        // 3. 按下 P 鍵：尋找場上最近的一顆黃色 Boss 子彈並模擬被「彈刀」
        if (Input.GetKeyDown(parryBackKey))
        {
            BossBullet[] bullets = FindObjectsByType<BossBullet>(FindObjectsSortMode.None);
            if (bullets.Length > 0)
            {
                // 找尋第一個子彈進行彈反
                bullets[0].OnParried(gameObject);
                Debug.Log($"<color=cyan>[TestInput] 模擬彈刀成功！子彈已被反彈回擊 Boss。</color>");
            }
            else
            {
                Debug.LogWarning("[TestInput] 場上目前沒有可彈反的 Boss 子彈！");
            }
        }
    }
}
