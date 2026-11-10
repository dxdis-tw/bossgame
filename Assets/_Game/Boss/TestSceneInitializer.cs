using UnityEngine;
using UnityEngine.SceneManagement;

public class TestSceneInitializer : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInitialize()
    {
        // 嚴格限定僅在 Test_C 場景執行，正式場景絕不介入
        if (SceneManager.GetActiveScene().name != "Test_C")
            return;

        Debug.Log("=== [Test_C] 載入測試場景環境 ===");

        if (GameObject.FindGameObjectWithTag("Player") == null)
        {
            GameObject player = new GameObject("TestPlayer_Mock");
            player.tag = "Player";
            player.transform.position = new Vector3(-6f, 0f, 0f);
            player.AddComponent<SpriteRenderer>().sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16);
            player.AddComponent<BoxCollider2D>();
            player.AddComponent<TestPlayerMock>();
        }

        if (FindAnyObjectByType<BossController>() == null)
        {
            GameObject bossObj = new GameObject("Boss_TestInstance");
            bossObj.transform.position = new Vector3(6f, 0f, 0f);
            bossObj.AddComponent<SpriteRenderer>().sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16);
            bossObj.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            bossObj.AddComponent<BoxCollider2D>();
            bossObj.AddComponent<BossController>();
        }
    }
}

public class TestPlayerMock : MonoBehaviour, IDamageable
{
    public void TakeDamage(DamageInfo damageInfo)
    {
        Debug.Log($"<color=cyan>[TestPlayer] 受到傷害：{damageInfo.amount} | 來源：{damageInfo.source.name}</color>");
    }
}
