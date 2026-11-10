using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 【編輯器工具】選單 BossGame → A → 整理角色圖並套用到玩家
///
/// ChatGPT 生的圖，角色在畫面裡的位置、留白每張都不太一樣。
/// 這個工具會自動：
///   1. 找出每張圖「不透明的範圍」（也就是角色本人）
///   2. 把 Pivot（圖的基準點）設在「頭部正下方的腳底高度」→ 換姿勢時腳底在同一條線、頭不會左右跳
///      （不用整張圖的中心，因為斗篷飄開的寬度每張都不一樣，會讓角色左右抖）
///   3. 用站立圖的身高算出 Pixels Per Unit，所有圖共用 → 換姿勢時角色不會忽大忽小
///   4. 套用到 Player.prefab：Visual 換成站立圖、腳底對齊碰撞框底部、
///      掛上 PlayerAnimator 並依檔名（Idle/Run/Jump/Fall/Dash/Parry/Death）放入各姿勢圖
///
/// 之後生了新姿勢，只要放進資料夾、照命名規則取名，再按一次選單就好。
/// </summary>
public static class WandererSpriteSetup
{
    const string Folder = "Assets/_Game/Player/Art/Wanderer";
    const string PrefabPath = "Assets/_Game/Player/Player.prefab";

    /// <summary>角色圖的繪製順序，數字越大越前面，確保畫在背景前</summary>
    const int SortingOrder = 10;

    /// <summary>站立圖的角色身高（單位）。碰撞框高 1.2，斗篷和兜帽可以稍微超出</summary>
    const float TargetHeight = 1.5f;

    /// <summary>透明度大於這個值才算是角色（0～255），用來忽略邊緣的淡淡雜點</summary>
    const byte AlphaThreshold = 25;

    /// <summary>角色最上面這個比例的範圍當作「頭部」，用來決定左右對齊的位置</summary>
    const float HeadPortion = 0.12f;

    struct ImageInfo
    {
        public string path;
        public int width, height;
        public int minX, maxX, minY, maxY;
        public float headCenterX;  // 頭部的水平中心（像素）
        public bool hasTransparentCorners;
    }

    [MenuItem("BossGame/A/整理角色圖並套用到玩家")]
    static void Run()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
        {
            EditorUtility.DisplayDialog("整理角色圖", "找不到資料夾：\n" + Folder, "好");
            return;
        }

        var infos = new List<ImageInfo>();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) continue;
            if (Measure(path, out ImageInfo info)) infos.Add(info);
        }

        if (infos.Count == 0)
        {
            EditorUtility.DisplayDialog("整理角色圖", "資料夾裡沒有 PNG 圖片：\n" + Folder, "好");
            return;
        }

        // 用站立圖（檔名含 idle）的身高決定共用的 Pixels Per Unit
        ImageInfo reference = infos[0];
        foreach (var info in infos)
            if (Path.GetFileNameWithoutExtension(info.path).ToLower().Contains("idle")) { reference = info; break; }
        float opaqueHeight = reference.maxY - reference.minY + 1;
        float ppu = Mathf.Max(1f, opaqueHeight / TargetHeight);

        foreach (var info in infos)
        {
            Apply(info, ppu);

            Vector2 pivot = Pivot(info);
            Debug.Log($"[整理角色圖] {Path.GetFileName(info.path)}：PPU {ppu:F0}，Pivot ({pivot.x:F2}, {pivot.y:F2})");
            if (!info.hasTransparentCorners)
                Debug.LogWarning($"[整理角色圖] {Path.GetFileName(info.path)} 的四個角不是透明的，可能沒有去背！請回 ChatGPT 要求透明背景。");
        }

        Debug.Log($"[整理角色圖] 完成 {infos.Count} 張，基準圖：{Path.GetFileName(reference.path)}");

        ApplyToPrefab(infos);
    }

    /// <summary>把圖套到 Player.prefab 上</summary>
    static void ApplyToPrefab(List<ImageInfo> infos)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform visualTransform = root.transform.Find("Visual");
            SpriteRenderer visual = visualTransform != null ? visualTransform.GetComponent<SpriteRenderer>() : null;
            if (visual == null)
            {
                Debug.LogError("[整理角色圖] Player.prefab 裡找不到子物件 Visual（要有 SpriteRenderer），沒有套用");
                return;
            }

            var animator = root.GetComponent<PlayerAnimator>();
            if (animator == null) animator = root.AddComponent<PlayerAnimator>();
            animator.visual = visual;

            // 依檔名放入各姿勢圖（例如 Wanderer_Run.png → runSprite）
            foreach (var info in infos)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(info.path);
                if (sprite == null) continue;
                string name = Path.GetFileNameWithoutExtension(info.path).ToLower();
                if (name.EndsWith("idle")) animator.idleSprite = sprite;
                else if (name.EndsWith("run2")) animator.runSprite2 = sprite;
                else if (name.EndsWith("run")) animator.runSprite = sprite;
                else if (name.EndsWith("jump")) animator.jumpSprite = sprite;
                else if (name.EndsWith("fall")) animator.fallSprite = sprite;
                else if (name.EndsWith("dash")) animator.dashSprite = sprite;
                else if (name.EndsWith("parry")) animator.parrySprite = sprite;
                else if (name.EndsWith("death")) animator.deathSprite = sprite;
                else Debug.LogWarning($"[整理角色圖] {Path.GetFileName(info.path)} 檔名結尾不是 Idle/Run/Run2/Jump/Fall/Dash/Parry/Death，沒有放進 PlayerAnimator");
            }

            if (animator.idleSprite == null)
            {
                Debug.LogError("[整理角色圖] 找不到站立圖（檔名要以 Idle 結尾，例如 Wanderer_Idle.png），沒有套用");
                return;
            }

            // Visual：顯示站立圖、不拉伸、腳底（pivot）對齊碰撞框底部
            visual.sprite = animator.idleSprite;
            visual.sortingOrder = SortingOrder;
            visualTransform.localScale = Vector3.one;
            visualTransform.localRotation = Quaternion.identity;
            float feetY = 0f;
            var box = root.GetComponent<BoxCollider2D>();
            if (box != null) feetY = box.offset.y - box.size.y * 0.5f;
            visualTransform.localPosition = new Vector3(0f, feetY, 0f);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log($"[整理角色圖] 已套用到 {PrefabPath}：腳底 Y = {feetY:F2}，排序 {SortingOrder}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>讀 PNG 的像素，找出角色（不透明部分）的範圍</summary>
    static bool Measure(string path, out ImageInfo info)
    {
        info = new ImageInfo { path = path };
        var tex = new Texture2D(2, 2);
        try
        {
            if (!tex.LoadImage(File.ReadAllBytes(path))) return false;
            int w = tex.width, h = tex.height;
            Color32[] pixels = tex.GetPixels32();  // 第 0 列是圖片最下面

            int minX = w, maxX = -1, minY = h, maxY = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (pixels[y * w + x].a <= AlphaThreshold) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }

            if (maxX < 0) { Debug.LogWarning($"[整理角色圖] {path} 整張都是透明的，略過"); return false; }

            info.width = w; info.height = h;
            info.minX = minX; info.maxX = maxX; info.minY = minY; info.maxY = maxY;

            // 頭部 = 角色最上面一小段（像素第 0 列在最下面，所以頭在 maxY 那一端）
            int headStartY = maxY - Mathf.CeilToInt((maxY - minY) * HeadPortion);
            long sumX = 0; int count = 0;
            for (int y = headStartY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    if (pixels[y * w + x].a > AlphaThreshold) { sumX += x; count++; }
            info.headCenterX = count > 0 ? (float)sumX / count : (minX + maxX) * 0.5f;
            info.hasTransparentCorners =
                pixels[0].a <= AlphaThreshold && pixels[w - 1].a <= AlphaThreshold &&
                pixels[(h - 1) * w].a <= AlphaThreshold && pixels[h * w - 1].a <= AlphaThreshold;
            return true;
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }
    }

    /// <summary>頭部正下方、腳底高度的位置（0～1 的比例座標，左下角是 0,0）</summary>
    static Vector2 Pivot(ImageInfo info) => new Vector2(
        (info.headCenterX + 0.5f) / info.width,
        (float)info.minY / info.height);

    static void Apply(ImageInfo info, float ppu)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(info.path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Bilinear;  // 手繪風用 Bilinear，像素風才用 Point
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = 2048;  // ChatGPT 的圖最大約 1536，不要被縮小

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spritePixelsPerUnit = ppu;
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = Pivot(info);
        importer.SetTextureSettings(settings);

        importer.SaveAndReimport();
    }
}
