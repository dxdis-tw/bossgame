using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 【測試用】只在 Test_A 場景自動出現，不用手動掛，也不會影響 D 的場景和正式遊戲。
///   - 左上角顯示血量
///   - 死掉時顯示提示，幾秒後自動重來
///   - 隨時按 R 重新開始
///   - 按 B 叫出 C 的 Boss（用 C 的 BossController，外觀是紅色方塊，做法跟 D 的 Test_D「C BOSS」按鈕一樣），
///     射擊台會先關掉；左上角顯示 Boss 血量。用來測弓打真 Boss（C 的 Boss Prefab 還沒進團隊專案）
/// </summary>
public class TestAHelper : MonoBehaviour
{
    const string SceneName = "Test_A";
    const float RestartDelay = 1.5f;
    const float BossSpawnX = 5f;  // 玩家在 x = -3、射擊台在 x = 8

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
        if (keyboard != null && keyboard.bKey.wasPressedThisFrame) SpawnBoss();

        if (player != null && player.IsDead)
        {
            deadTimer += Time.deltaTime;
            if (deadTimer >= RestartDelay) Restart();
        }
        else deadTimer = 0f;
    }

    /// <summary>
    /// 叫出 C 的 Boss：紅色方塊＋碰撞框＋C 的 BossController（攻擊、血量、二階段都是 C 的程式）。
    /// Boss 用 "Player" 標籤找玩家（Player.prefab 11-17 起有這個標籤）。已經有 Boss 就不重複叫
    /// </summary>
    void SpawnBoss()
    {
        if (FindAnyObjectByType<BossController>() != null) return;

        // 射擊台先關掉，才不會跟 Boss 的子彈混在一起
        foreach (var shooter in FindObjectsByType<TestShooter>()) shooter.enabled = false;

        var go = new GameObject("C 的 Boss（測試用，按 B 叫出）");
        go.transform.position = new Vector3(BossSpawnX, -1.3f, 0f);  // 站在 Test_A 地板上（地板頂端 y = -2.5，Boss 高 2.4）
        go.transform.localScale = new Vector3(1.6f, 2.4f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        sr.color = new Color(0.55f, 0.2f, 0.2f);
        sr.sortingOrder = 5;
        var body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        go.AddComponent<BoxCollider2D>();
        go.AddComponent<BossController>();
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
        text += "\nR：重新開始　B：叫出 C 的 Boss";
        if (FindAnyObjectByType<BossController>() != null && GameEvents.BossHealth.HasValue)
            text += $"\nBoss 血量 {GameEvents.BossHealth.Current:0} / {GameEvents.BossHealth.Maximum:0}";
        if (player != null && player.IsDead) text += "\n\n你死了！馬上自動重來…";

        GUI.Label(new Rect(20, 20, Screen.width, Screen.height), text, style);
    }
}
