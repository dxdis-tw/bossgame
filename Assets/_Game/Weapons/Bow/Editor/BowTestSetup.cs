using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 【編輯器工具】選單 BossGame → A → 在 Test_A 放弓和靶子
///   1. 打開 Test_A（目前開著別的場景的話，會先問要不要存）
///   2. 把 Weapons/Bow/Bow.prefab 放到玩家的 WeaponMount 底下（已經放過會先拿掉舊的）
///   3. 在射擊台後面放一個靶子（TestTargetDummy），不會擋到射向玩家的子彈
///   4. 存檔
/// 放在 Editor 資料夾裡，只在 Unity 編輯器中使用，不會被打包進遊戲。
/// </summary>
public static class BowTestSetup
{
    const string ScenePath = "Assets/_Game/Scenes/Test/Test_A.unity";
    const string BowPrefabPath = "Assets/_Game/Weapons/Bow/Bow.prefab";
    const string SquareSpritePath = "Assets/_Game/Player/Testing/TestSquare.png";
    const string DummyName = "靶子 TestTargetDummy（測試用）";

    /// <summary>靶子位置：射擊台（x = 8）後面、站在地板上（地板頂端 y = -2.5，靶子高 1.6）</summary>
    static readonly Vector3 DummyPosition = new Vector3(9.3f, -1.7f, 0f);
    static readonly Vector3 DummyScale = new Vector3(0.8f, 1.6f, 1f);

    [MenuItem("BossGame/A/在 Test_A 放弓和靶子")]
    static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("放弓和靶子", "請先按上方的 ▶ 停止 Play，再按一次這個選單。", "好");
            return;
        }

        var bowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BowPrefabPath);
        if (bowPrefab == null || bowPrefab.GetComponent<BowWeapon>() == null)
        {
            EditorUtility.DisplayDialog("放弓和靶子",
                "找不到 " + BowPrefabPath + "，或上面沒有 BowWeapon。\n\n" +
                "請先在 Project 視窗把 Weapons/Prefabs/Bow.prefab 拖進 Weapons/Bow/ 資料夾，再請 Claude 把 BowWeapon 接上。", "好");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        var player = Object.FindAnyObjectByType<PlayerController>();
        Transform mount = player != null ? player.transform.Find("WeaponMount") : null;
        if (mount == null)
        {
            EditorUtility.DisplayDialog("放弓和靶子", "Test_A 裡找不到玩家，或玩家底下沒有 WeaponMount。", "好");
            return;
        }

        // 弓：已經放過就先拿掉，避免重複
        foreach (var old in mount.GetComponentsInChildren<BowWeapon>(true))
            Undo.DestroyObjectImmediate(old.gameObject);
        var bow = (GameObject)PrefabUtility.InstantiatePrefab(bowPrefab, mount);
        Undo.RegisterCreatedObjectUndo(bow, "放弓");
        bow.transform.localPosition = Vector3.zero;
        bow.transform.localRotation = Quaternion.identity;
        bow.transform.localScale = Vector3.one;

        // 靶子：沒有才放
        if (Object.FindAnyObjectByType<TestTargetDummy>() == null)
        {
            var dummy = new GameObject(DummyName);
            Undo.RegisterCreatedObjectUndo(dummy, "放靶子");
            dummy.transform.position = DummyPosition;
            dummy.transform.localScale = DummyScale;
            var sr = dummy.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
            sr.color = new Color(0.75f, 0.55f, 0.3f);
            sr.sortingOrder = 5;
            Material spriteMaterial = FindSpriteMaterial();
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            dummy.AddComponent<BoxCollider2D>();
            dummy.AddComponent<TestTargetDummy>();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = bow;
        Debug.Log("[放弓和靶子] 完成！按 ▶ Play，按住滑鼠左鍵拉弓、放開射箭，靶子在右邊射擊台後面。");
    }

    /// <summary>找 URP 2D 的預設 Sprite 材質（跟 TestSceneBuilder 一樣），讓方塊在 2D 燈光下正常顯示</summary>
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
