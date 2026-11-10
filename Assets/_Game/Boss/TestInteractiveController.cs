using UnityEngine;
using UnityEngine.InputSystem;

public class TestInteractiveController : MonoBehaviour
{
    private BossController boss;

    private void Update()
    {
        if (Keyboard.current == null) return;
        if (boss == null)
        {
            boss = FindAnyObjectByType<BossController>();
            return;
        }

        // 空白鍵：對 Boss 造成 50 傷害
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            boss.TakeDamage(new DamageInfo(50f, gameObject, false));
            Debug.Log("[TestInput] 手動造成 50 傷害");
        }

        // 2 鍵：觸發硬直 Stagger
        if (Keyboard.current.digit2Key.wasPressedThisFrame)
        {
            boss.TriggerStagger(2.0f);
            Debug.Log("[TestInput] 手動觸發 2 秒硬直 (Stagger)");
        }

        // P 鍵：模擬彈刀場上子彈
        if (Keyboard.current.pKey.wasPressedThisFrame)
        {
            BossBullet[] bullets = FindObjectsByType<BossBullet>(FindObjectsSortMode.None);
            if (bullets.Length > 0)
            {
                bullets[0].OnParried(gameObject);
                Debug.Log("[TestInput] 模擬彈刀成功！");
            }
        }
    }
}
