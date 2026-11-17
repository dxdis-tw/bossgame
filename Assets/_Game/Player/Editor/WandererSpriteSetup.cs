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
///   2. 設定 Pivot（圖的基準點）。水平都用「頭部中心」→ 換姿勢時頭不會左右跳
///      （不用整張圖的中心，因為斗篷飄開的寬度每張都不一樣，會讓角色左右抖）
///      垂直分兩種：
///      - 地上的姿勢（Idle、Run、Takeoff、Land、Dash、Shoot…）：腳底對齊 → 腳都踩在同一條線
///      - 空中的姿勢（Jump、Apex、Fall）：頭頂對齊站立時的頭頂高度 → 空中換圖時頭不會上下跳，
///        只有腳收起來或伸出去。不用最低點，因為空中最低點常常是斗篷尖，每張都不一樣
///   3. 用站立圖的身高算出 Pixels Per Unit，所有圖共用 → 換姿勢時角色不會忽大忽小
///      （ChatGPT 把角色畫小的圖，可以在 PoseScale 指定放大倍率，例如拉弓圖 1.16）
///   4. 套用到 Player.prefab：Visual 換成站立圖、腳底對齊碰撞框底部、
///      掛上 PlayerAnimator 並依檔名（Idle/Run/Run2/Takeoff/Jump/Apex/Fall/Land/Dash/Parry/Death/Shoot）放入各姿勢圖
///      （Shoot = 拉弓，另外依 ShootNockPixels 填「箭搭在弦上的位置」）
///   5. 依下面的 WaistPixels／HandPixels 表，把每張圖「腰間」和「手」的位置填進 PlayerAnimator
///      → 遊戲中武器平常插在腰間，攻擊時在手上
///
/// 之後生了新姿勢，只要放進資料夾、照命名規則取名，再按一次選單就好。
/// 新圖或重生的圖要先請 Claude 量手的位置、更新 HandPixels，武器才會在手上。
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

    // ───────────────────────────────────────────────────────────────────────
    // 武器位置表。像素位置（左上角是 0,0）＋武器角度，key 是檔名結尾（小寫）。
    // 角度：0 = 刀尖朝正上方，負的 = 往前倒（-90 朝正前方、-140 斜向前下），正的 = 往後倒（110 往後稍微朝下）。
    // 是 Claude 看圖量、用合成預覽挑的（2026-11-10，圖都是 1254×1254）。
    // 換了新圖或重生某張圖，這裡要重新量，不然武器會偏掉。沒列在這裡的圖，武器會停在上一張圖的位置。
    // ───────────────────────────────────────────────────────────────────────

    /// <summary>平常：刀收在鞘裡插在腰帶上。位置是「刀柄中間」，在肚子前面；刀鞘往後伸出斗篷</summary>
    static readonly Dictionary<string, (Vector2 pixel, float angle)> WaistPixels = new Dictionary<string, (Vector2 pixel, float angle)>
    {
        { "idle", (new Vector2(790, 450), 110f) },
        { "run",  (new Vector2(840, 500), 115f) },  // 身體前傾，刀鞘跟著稍微多往下
        { "run2", (new Vector2(845, 490), 115f) },
        { "jump", (new Vector2(790, 495), 115f) },
        { "fall", (new Vector2(780, 505), 110f) },
        { "land", (new Vector2(760, 655), 105f) },  // 蹲下時刀柄在大腿上方；角度比站著平一點，刀鞘尾端才不會插進地面
    };

    /// <summary>攻擊時（PlayerAnimator.WeaponInHand = true）：拿武器那隻手（朝前方那隻）</summary>
    static readonly Dictionary<string, (Vector2 pixel, float angle)> HandPixels = new Dictionary<string, (Vector2 pixel, float angle)>
    {
        { "idle", (new Vector2(803, 668), -140f) },  // 垂在身旁的前手，刀斜向前下
        { "run",  (new Vector2(968, 378),  -30f) },  // 往前擺的拳頭，刀往前上舉
        { "run2", (new Vector2(885, 432),  -30f) },  // 收在胸前的拳頭，跟 Run 同角度（跑步才不會亂晃）
        { "jump", (new Vector2(890, 482), -140f) },  // 11-11 新版（腳微彎的普通跳躍）：往前伸的開掌，跟 Fall 同角度
        { "fall", (new Vector2(912, 455), -140f) },  // 往前張開的手，刀斜向前下準備落地
        { "land", (new Vector2(935, 650), -120f) },  // 撐在膝蓋上的手，刀往前下方
        { "takeoff", (new Vector2(830, 322), -30f) },  // 起跳時收在胸前的拳頭，刀往前上舉
        { "apex", (new Vector2(960, 597), -120f) },    // 最高點往前張開的手，刀往前下方
        { "dash", (new Vector2(440, 625), 100f) },     // 11-17 衝刺：看得到的那隻手往後甩，刀往後
    };

    /// <summary>
    /// 拉弓圖：箭搭在弦上的位置（拉弦那隻手捏住弦的地方）。弓的程式會把「搭在弦上的箭」畫在這裡，
    /// 箭也從這裡射出去。角度沒用到（箭一律水平）。拉弓圖生好後由 Claude 量。
    /// </summary>
    static readonly Dictionary<string, (Vector2 pixel, float angle)> ShootNockPixels = new Dictionary<string, (Vector2 pixel, float angle)>
    {
        { "shoot", (new Vector2(573, 340), 0f) },  // 11-17：靠近臉頰的手，上下兩條弦在手指間交會的地方
    };

    /// <summary>
    /// 手動指定某張圖要放大幾倍。一般不用填（所有圖共用站立圖算出來的 PPU）；
    /// 但 ChatGPT 為了把東西塞進畫面而把角色畫小時（例如拉弓圖要放進整把弓），角色在遊戲裡會突然變小，這時才填。
    /// 量法：比對眼睛到下巴、眉毛到下巴、兜帽頂到胸前扣環的長度，跟站立圖比。
    /// </summary>
    static readonly Dictionary<string, float> PoseScale = new Dictionary<string, float>
    {
        { "shoot", 1.16f },  // 11-17：拉弓圖的角色約只有站立圖的 86%（眼睛到下巴 60 vs 70、眉毛到下巴 70 vs 80）
    };

    /// <summary>
    /// 手動指定「頭部中心」的 x 像素（左右對齊用）。一般不用填，工具會自動用圖最上面那段當頭；
    /// 但有東西比兜帽還高時（例如拉弓圖的弓尖），自動找會找到那個東西，角色換圖時就會左右跳，這時才填。
    /// </summary>
    static readonly Dictionary<string, float> HeadCenterXOverride = new Dictionary<string, float>
    {
        { "shoot", 540f },  // 11-17：弓尖比兜帽高很多。兜帽＋臉的重心 543、用眼睛位置換算 538，取 540
        { "dash", 1060f },  // 11-17：往後飛的辮子跟兜帽一樣高，自動算會偏到 979。兜帽＋臉的重心 1046、眼睛換算 1073，取 1060
    };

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
        int referenceHeight = reference.maxY - reference.minY + 1;  // 站立圖的身高（像素）
        float ppu = Mathf.Max(1f, referenceHeight / TargetHeight);

        for (int i = 0; i < infos.Count; i++)
        {
            ImageInfo info = infos[i];
            string lowerName = Path.GetFileNameWithoutExtension(info.path).ToLower();
            foreach (var pair in HeadCenterXOverride)
                if (lowerName.EndsWith(pair.Key)) { info.headCenterX = pair.Value; infos[i] = info; break; }

            // 角色畫得比較小的圖：PPU 除以倍率 → 遊戲裡放大回跟其他張一樣大
            float scale = 1f;
            foreach (var pair in PoseScale)
                if (lowerName.EndsWith(pair.Key)) { scale = Mathf.Max(0.01f, pair.Value); break; }
            float imagePpu = ppu / scale;

            bool air = IsAirPose(info.path);
            // 頭頂對齊用的「站立身高」也要換算成這張圖的像素
            Vector2 pivot = Pivot(info, Mathf.RoundToInt(referenceHeight / scale), air);
            Apply(info, imagePpu, pivot);

            Debug.Log($"[整理角色圖] {Path.GetFileName(info.path)}：PPU {imagePpu:F0}{(scale != 1f ? $"（放大 {scale:0.##} 倍）" : "")}，Pivot ({pivot.x:F2}, {pivot.y:F2})，{(air ? "空中姿勢：頭頂對齊" : "地上姿勢：腳底對齊")}");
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

            // 依檔名放入各姿勢圖（例如 Wanderer_Run.png → runSprite），同時填腰間和手的位置
            var waists = new List<PlayerAnimator.PoseAnchor>();
            var hands = new List<PlayerAnimator.PoseAnchor>();
            foreach (var info in infos)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(info.path);
                if (sprite == null) continue;
                string name = Path.GetFileNameWithoutExtension(info.path).ToLower();

                AddAnchor(WaistPixels, name, sprite, info, waists);  // 腰間功能已不用（2026-11-11 武器改由 B 做漂浮），新圖不再量腰
                if (!AddAnchor(HandPixels, name, sprite, info, hands))
                    Debug.Log($"[整理角色圖] {Path.GetFileName(info.path)} 還沒量過手的位置（給 B 備用，請 Claude 量）");

                if (name.EndsWith("idle")) animator.idleSprite = sprite;
                else if (name.EndsWith("run2")) animator.runSprite2 = sprite;
                else if (name.EndsWith("run")) animator.runSprite = sprite;
                else if (name.EndsWith("takeoff")) animator.takeoffSprite = sprite;
                else if (name.EndsWith("jump")) animator.jumpSprite = sprite;
                else if (name.EndsWith("apex")) animator.apexSprite = sprite;
                else if (name.EndsWith("fall")) animator.fallSprite = sprite;
                else if (name.EndsWith("land")) animator.landSprite = sprite;
                else if (name.EndsWith("dash")) animator.dashSprite = sprite;
                else if (name.EndsWith("parry")) animator.parrySprite = sprite;
                else if (name.EndsWith("death")) animator.deathSprite = sprite;
                else if (name.EndsWith("shoot"))
                {
                    animator.shootSprite = sprite;
                    var nocks = new List<PlayerAnimator.PoseAnchor>();
                    if (AddAnchor(ShootNockPixels, name, sprite, info, nocks)) animator.shootNock = nocks[0];
                    else
                    {
                        animator.shootNock = default;
                        Debug.Log($"[整理角色圖] {Path.GetFileName(info.path)} 還沒量過搭箭的位置，箭會先從武器掛點射出（請 Claude 量）");
                    }
                }
                else Debug.LogWarning($"[整理角色圖] {Path.GetFileName(info.path)} 檔名結尾不是 Idle/Run/Run2/Takeoff/Jump/Apex/Fall/Land/Dash/Parry/Death/Shoot，沒有放進 PlayerAnimator");
            }
            animator.waistPoints = waists.ToArray();
            animator.handPoints = hands.ToArray();
            Debug.Log($"[整理角色圖] 武器位置：腰間 {waists.Count} 張、手 {hands.Count} 張圖有量過（平常在腰間，攻擊時在手上）");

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

    /// <summary>
    /// 依檔名結尾查位置表（例如 wanderer_run2 → "run2"），查到就換算成 0～1 加進清單。
    /// 像素是左上原點，PlayerAnimator 要左下原點，所以 y 要反過來。
    /// </summary>
    static bool AddAnchor(Dictionary<string, (Vector2 pixel, float angle)> table, string lowerName, Sprite sprite,
                          ImageInfo info, List<PlayerAnimator.PoseAnchor> list)
    {
        foreach (var pair in table)
        {
            if (!lowerName.EndsWith(pair.Key)) continue;
            list.Add(new PlayerAnimator.PoseAnchor
            {
                sprite = sprite,
                uv = new Vector2(pair.Value.pixel.x / info.width, 1f - pair.Value.pixel.y / info.height),
                angle = pair.Value.angle,
            });
            return true;
        }
        return false;
    }

    /// <summary>空中的姿勢（檔名結尾 Jump／Apex／Fall）用頭頂對齊，其他用腳底對齊</summary>
    static bool IsAirPose(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path).ToLower();
        return name.EndsWith("jump") || name.EndsWith("apex") || name.EndsWith("fall");
    }

    /// <summary>
    /// 圖的基準點（0～1 的比例座標，左下角是 0,0）。水平在頭部正下方。
    /// 垂直：地上姿勢 = 腳底（最低點）；空中姿勢 = 頭頂往下一個「站立身高」的位置，
    /// 這樣頭頂會跟站立時一樣高。站立圖本身算出來剛好也是腳底。
    /// 結果可能超出 0～1（例如縮腳的圖），Unity 允許。
    /// </summary>
    static Vector2 Pivot(ImageInfo info, int referenceHeight, bool alignHeadTop)
    {
        float y = alignHeadTop ? info.maxY + 1 - referenceHeight : info.minY;
        return new Vector2((info.headCenterX + 0.5f) / info.width, y / info.height);
    }

    static void Apply(ImageInfo info, float ppu, Vector2 pivot)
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
        settings.spritePivot = pivot;
        importer.SetTextureSettings(settings);

        importer.SaveAndReimport();
    }
}
