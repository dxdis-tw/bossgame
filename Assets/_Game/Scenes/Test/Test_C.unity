using UnityEngine;

public class TestSceneInitializer : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInitialize()
    {
        // 確保只在測試場景生效（可透過場景名稱判斷，此處以自動偵測為例）
        if (FindAnyObjectByType<BossController>() != null && GameObject.FindGameObjectWithTag("Player") != null)
            return;

        Debug.Log("=== [Test_C] 正在自動建立測試場景環境 ===");

        // 1. 建立測試用玩家 (Player) 供 Boss 瞄準與攻擊
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            player = new GameObject("TestPlayer_Mock");
            player.tag = "Player";
            player.transform.position = new Vector3(-6f, 0f, 0f);
            
            var sr = player.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16);
            sr.color = Color.green; // 綠色代表玩家
            
            player.AddComponent<BoxCollider2D>();
            player.AddComponent<TestPlayerMock>();
            Debug.Log("[Test_C] 已自動生成測試玩家 (綠色方塊)");
        }

        // 2. 建立 Boss 與其組件
        BossController boss = FindAnyObjectByType<BossController>();
        if (boss == null)
        {
            GameObject bossObj = new GameObject("Boss_TestInstance");
            bossObj.transform.position = new Vector3(6f, 0f, 0f);
            bossObj.transform.localScale = Vector3.one * 1.5f;

            var sr = bossObj.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16);
            sr.color = Color.red; // 紅色代表 Boss

            var rb = bossObj.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            bossObj.AddComponent<BoxCollider2D>();

            // 建立子彈發射點 (FirePoint)
            GameObject firePoint = new GameObject("FirePoint");
            firePoint.transform.SetParent(bossObj.transform);
            firePoint.transform.localPosition = new Vector3(-0.8f, 0f, 0f);

            // 掛載 Boss 控制器
            boss = bossObj.AddComponent<BossController>();
            
            Debug.Log("[Test_C] 已自動生成 Boss (紅色方塊) 並配置完成！");
        }
        
        Debug.Log("=== [Test_C] 測試環境準備就緒，請點擊 Play 運行遊戲觀看 Console 訊息與彈幕 ===");
    }
}

/// <summary>
/// 模擬玩家接收傷害的簡單腳本
/// </summary>
public class TestPlayerMock : MonoBehaviour, IDamageable
{
    public void TakeDamage(DamageInfo damageInfo)
    {
        Debug.Log($"<color=cyan>[TestPlayer] 受到傷害：{damageInfo.damage} | 來源：{damageInfo.source.name} | 是否可彈刀：{damageInfo.canBeParried}</color>");
    }
}
