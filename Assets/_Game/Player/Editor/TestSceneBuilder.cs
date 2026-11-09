using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 【編輯器工具】一鍵建立 A 的測試場景 Test_A（地板、玩家、射擊台）。
/// 使用方式：Unity 上方選單 BossGame → A → 建立 Test_A 測試場景
///
/// 放在 Editor 資料夾裡，只在 Unity 編輯器中使用，不會被打包進遊戲。
/// </summary>
public static class TestSceneBuilder
{
    const string ScenePath = "Assets/_Game/Scenes/Test/Test_A.unity";
    const string TemplateScenePath = "Assets/Scenes/SampleScene.unity"; // 範本附的場景，已有攝影機和 2D 燈光
    const string SquareSpritePath = "Assets/_Game/Player/Testing/TestSquare.png";

    [MenuItem("BossGame/A/建立 Test_A 測試場景")]
    static void Build()
    {
        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Test_A 已經存在", "要覆蓋現有的 Test_A 場景嗎？\n（裡面的修改會不見）", "覆蓋", "取消"))
            return;

        // 先讓使用者存好目前開著的場景
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // 複製範本場景（攝影機 + Global Light 2D）
        AssetDatabase.DeleteAsset(ScenePath);
        if (!AssetDatabase.CopyAsset(TemplateScenePath, ScenePath))
        {
            EditorUtility.DisplayDialog("建立失敗", "找不到範本場景：" + TemplateScenePath, "OK");
            return;
        }
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Sprite square = GetOrCreateSquareSprite();
        Material spriteMaterial = FindSpriteMaterial();

        // 地板
        var ground = CreateBox("Ground", square, spriteMaterial, new Color(0.35f, 0.35f, 0.4f),
            new Vector3(0f, -3f, 0f), new Vector3(20f, 1f, 1f));
        ground.AddComponent<BoxCollider2D>();

        // 玩家
        var player = CreateBox("Player", square, spriteMaterial, Color.white,
            new Vector3(-3f, 0f, 0f), new Vector3(0.8f, 1.2f, 1f));
        var rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        player.AddComponent<BoxCollider2D>();
        player.AddComponent<PlayerController>();
        player.AddComponent<PlayerDash>();
        var parry = player.AddComponent<PlayerParry>();
        var health = player.AddComponent<PlayerHealth>();
        var playerSprite = player.GetComponent<SpriteRenderer>();
        parry.spriteToFlash = playerSprite;
        health.spriteToFlash = playerSprite;

        // 射擊台
        var shooter = CreateBox("Shooter", square, spriteMaterial, new Color(1f, 0.5f, 0f),
            new Vector3(8f, 0f, 0f), new Vector3(1f, 1f, 1f));
        shooter.AddComponent<TestShooter>();

        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = player;
        Debug.Log("Test_A 測試場景建立完成！按上方 ▶ 開始測試。");
    }

    static GameObject CreateBox(string name, Sprite sprite, Material material, Color color, Vector3 position, Vector3 scale)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        if (material != null) sr.sharedMaterial = material;
        return go;
    }

    /// <summary>產生一張白色方塊圖，當作測試用的角色和地板外觀。</summary>
    static Sprite GetOrCreateSquareSprite()
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
        if (sprite != null) return sprite;

        var tex = new Texture2D(32, 32);
        var pixels = new Color[32 * 32];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        File.WriteAllBytes(SquareSpritePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(SquareSpritePath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(SquareSpritePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = 32; // 32 像素 = 1 單位
        importer.filterMode = FilterMode.Point;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
    }

    /// <summary>找 URP 2D 的預設 Sprite 材質，讓方塊在 2D 燈光下正常顯示。</summary>
    static Material FindSpriteMaterial()
    {
        foreach (var guid in AssetDatabase.FindAssets("Sprite-Lit-Default t:Material"))
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (mat != null && mat.name == "Sprite-Lit-Default") return mat;
        }
        return null;
    }
}
