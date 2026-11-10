#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WeaponSelectionSetup
{
    const string Root = "Assets/_Game/Weapons/";
    [MenuItem("BossGame/B Weapons/建立並接上選武器")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var flow = Object.FindAnyObjectByType<GameFlowController>();
        if (flow == null || flow.corridorTemplate == null)
        {
            EditorUtility.DisplayDialog("選武器設定", "請先開啟有 GameFlow 的 Main 場景。", "確定");
            return;
        }
        string[] files = { "Uchigatana", "Greatsword", "Bow" };
        string[] labels = { "UCHIGATANA", "GREATSWORD", "BOW" };
        float[] heights = { 1.6f, 2.2f, 1.8f };
        var sprites = new Sprite[3];
        for (int i = 0; i < 3; i++)
        {
            string path = Root + "art/" + files[i] + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single)
            {
                EditorUtility.DisplayDialog("選武器設定", path + " 請先設成 Sprite、Single 並 Apply。", "確定");
                return;
            }
            sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprites[i] == null) return;
        }
        if (!AssetDatabase.IsValidFolder(Root + "Prefabs")) AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Prefabs");
        var weapons = new GameObject[3];
        for (int i = 0; i < 3; i++)
        {
            string path = Root + "Prefabs/" + files[i] + ".prefab";
            weapons[i] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            // 保留既有 Prefab，避免覆蓋後續的攻擊設定。
            if (weapons[i] != null) continue;
            var root = new GameObject(files[i]);
            try
            {
                root.AddComponent<EquippedWeapon>().displayName = labels[i];
                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                var renderer = visual.AddComponent<SpriteRenderer>();
                renderer.sprite = sprites[i];
                renderer.sortingOrder = 12;
                visual.transform.localScale = Vector3.one * (heights[i] / sprites[i].bounds.size.y);
                if (i != 2) visual.transform.localPosition = Vector3.up * (heights[i] * .34f);
                weapons[i] = PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }
        string selectionPath = Root + "Prefabs/WeaponSelection.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(selectionPath);
        if (prefab == null)
        {
            var root = new GameObject("WeaponSelection");
            try
            {
                var selector = root.AddComponent<CorridorWeaponSelection>();
                selector.weaponPrefabs = weapons;
                selector.displaySprites = sprites;
                prefab = PrefabUtility.SaveAsPrefabAsset(root, selectionPath);
            }
            finally { Object.DestroyImmediate(root); }
        }
        Undo.RecordObject(flow, "接上選武器");
        flow.weaponSelectionPrefab = prefab;
        PrefabUtility.RecordPrefabInstancePropertyModifications(flow);
        EditorUtility.SetDirty(flow);
        EditorSceneManager.MarkSceneDirty(flow.gameObject.scene);
        AssetDatabase.SaveAssets();
        Selection.activeObject = prefab;
        EditorUtility.DisplayDialog("設定完成", "已接上目前場景，請儲存場景。\nPlay → 開始遊戲 → 靠近武器台按 F。\n手把用 X（西側按鈕）。目前只有選擇與外觀，尚未實作攻擊。", "確定");
    }
}
#endif
