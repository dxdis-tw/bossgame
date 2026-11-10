using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 【測試用】只在 Test_A 場景自動出現，不用手動掛，也不會影響 D 的場景和正式遊戲。
///   - 左上角顯示血量
///   - 死掉時顯示提示，幾秒後自動重來
///   - 隨時按 R 重新開始
/// </summary>
public class TestAHelper : MonoBehaviour
{
    const string SceneName = "Test_A";
    const float RestartDelay = 1.5f;

    static TestAHelper instance;

    PlayerHealth player;
    float deadTimer;
    GUIStyle style;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (SceneManager.GetActiveScene().name != SceneName || instance != null) return;
        var go = new GameObject("TestAHelper（測試用）");
        instance = go.AddComponent<TestAHelper>();
        DontDestroyOnLoad(go);  // 重新載入場景時保留自己
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        if (player == null) player = FindAnyObjectByType<PlayerHealth>();

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame) { Restart(); return; }

        if (player != null && player.IsDead)
        {
            deadTimer += Time.deltaTime;
            if (deadTimer >= RestartDelay) Restart();
        }
        else deadTimer = 0f;
    }

    void Restart()
    {
        deadTimer = 0f;
        player = null;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(18, Screen.height / 40) };
            style.normal.textColor = Color.white;
        }

        string text = player == null
            ? "找不到玩家"
            : $"血量 {player.CurrentHealth:0} / {player.maxHealth:0}";
        text += "\nR：重新開始";
        if (player != null && player.IsDead) text += "\n\n你死了！馬上自動重來…";

        GUI.Label(new Rect(20, 20, Screen.width, Screen.height), text, style);
    }
}
