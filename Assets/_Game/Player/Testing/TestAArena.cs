using UnityEngine;

/// <summary>
/// 【測試用，12-15】把 Test_A 的場地換成 Main 的 Boss 戰場地：D 的手繪背景（BattleArcade）、石台正面、深色地基，
/// 地板寬度（25）和鏡頭大小（6.8）也跟 Main 一樣，Boss 的活動範圍、裂地騰躍的裂隙、拱門落劍的位置才會跟正式戰鬥一樣。
/// 位置照 D 在 Main 擺的（Core/Editor/DIntegrationTools.cs 的 ApplyVisualTheme），只是整組往上移 0.2：
/// Main 的地板頂端是 -2.7，Test_A 是 -2.5。
/// 背景物件的名字一定要是「Arena Backdrop」，而且 Boss 要放在場地底下（TestAHelper 叫 Boss 時會放）：
/// D 的拱門落劍、上挑斬的石頭、空間裂隙、銀線，和 A 的裂地騰躍，都會往 Boss 的上層找這個名字，拿背景來畫。
/// 只在編輯器裡建（圖用 AssetDatabase 讀；Test_A 本來就只在編輯器裡用）。沒有改 Test_A 場景檔，按 T 重來時會重建。
/// </summary>
public static class TestAArena
{
    public const string StageName = "Test_A 場地（Main 的背景，測試用）";
    const string ArtFolder = "Assets/_Game/UI/Art/";
    const float MainFloorTop = -2.7f;     // Main 的地板頂端（場地裡的座標）
    const float MainFloorWidth = 25f;     // Main 的地板寬度
    const float MainCameraSize = 6.8f;    // Main 的鏡頭大小

    static Sprite block;                  // 地基用的白色方塊

    /// <summary>建好場地，回傳場地的根物件（Boss 放這底下）。找不到地板或圖就回傳 null（Test_A 維持原樣）。</summary>
    public static Transform Build()
    {
#if UNITY_EDITOR
        var existing = GameObject.Find(StageName);
        if (existing != null) return existing.transform;
        var ground = GameObject.Find("Ground");
        var floor = ground != null ? ground.GetComponent<Collider2D>() : null;
        var material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "Greybox.mat");
        var painting = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "HandPainted/BattleArcade.png");
        var stone = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "HandPainted/StonePlatform.png");
        if (floor == null || painting == null || stone == null) return null;

        // 地板加寬成跟 Main 一樣（Test_A 原本 20）。灰色方塊藏起來，改由石台的圖蓋在上面；碰撞框照用
        Vector3 size = ground.transform.localScale;
        ground.transform.localScale = new Vector3(size.x * MainFloorWidth / floor.bounds.size.x, size.y, size.z);
        Physics2D.SyncTransforms();
        if (ground.TryGetComponent<SpriteRenderer>(out var grey)) grey.enabled = false;
        Bounds b = floor.bounds;

        var stage = new GameObject(StageName).transform;
        stage.position = new Vector3(b.center.x, b.max.y - MainFloorTop, 0f);

        // 背景：高 15、顏色壓暗一點、畫在最後面（跟 Main 一樣）
        var backdrop = MakeRenderer(stage, "Arena Backdrop", painting, material, -30, new Color(.70f, .75f, .72f));
        backdrop.transform.localPosition = new Vector3(0f, 1.05f, 4f);
        backdrop.transform.localScale = Vector3.one * (15f / painting.bounds.size.y);

        // 石台正面：高 2.5、跟地板一樣寬，上緣對齊地板頂端
        var facing = MakeRenderer(stage, "Stone Platform Facing", stone, material, 1, new Color(.78f, .80f, .75f));
        float stoneScale = 2.5f / stone.bounds.size.y;
        facing.drawMode = SpriteDrawMode.Tiled;
        facing.tileMode = SpriteTileMode.Continuous;
        facing.size = new Vector2(b.size.x / stoneScale, stone.bounds.size.y);
        facing.transform.localScale = new Vector3(stoneScale, stoneScale, 1f);
        facing.transform.localPosition = new Vector3(0f, -3.95f, 0f);

        // 地基：石台下面的深色方塊，鏡頭拉大後下面才不會露出空白
        if (block == null)
            block = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(.5f, .5f), 4f);
        var foundation = MakeRenderer(stage, "Arena Foundation", block, material, -1, new Color32(25, 31, 29, 255));
        foundation.transform.localPosition = new Vector3(0f, -5.5f, 0f);
        foundation.transform.localScale = new Vector3(Mathf.Max(32f, b.size.x + 7f), 4f, 1f);

        // 鏡頭：跟 Main 一樣大，地板在畫面上的位置也一樣
        var view = Camera.main;
        if (view != null)
        {
            view.orthographicSize = MainCameraSize;
            view.transform.position = new Vector3(view.transform.position.x, stage.position.y, view.transform.position.z);
        }
        return stage;
#else
        return null;
#endif
    }

    static SpriteRenderer MakeRenderer(Transform parent, string name, Sprite sprite, Material material, int order, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        if (material != null) renderer.sharedMaterial = material;
        renderer.sortingOrder = order;
        renderer.color = color;
        return renderer;
    }
}
