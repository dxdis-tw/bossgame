using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>由 Unity 建立場景／Prefab／meta，並提供不修改 ProjectSettings 的建置入口。</summary>
public static class DIntegrationTools
{
    const string MainScene = "Assets/_Game/Scenes/Main.unity";
    const string TestScene = "Assets/_Game/Scenes/Test/Test_D.unity";
    const string HudPrefab = "Assets/_Game/UI/Prefabs/GameHud.prefab";
    const string PlayerPrefab = "Assets/_Game/Player/Player.prefab";
    const string SpritePath = "Assets/_Game/UI/Art/White.png";
    const string MaterialPath = "Assets/_Game/UI/Art/Greybox.mat";
    const string ThemeFolder = "Assets/_Game/UI/Art/HandPainted/";
    const string TitleArt = ThemeFolder + "TitleArena.png";
    const string BattleArt = ThemeFolder + "BattleArcade.png";
    const string CorridorArt = ThemeFolder + "ArmoryCorridor.png";
    const string GroundArt = ThemeFolder + "StonePlatform.png";
    const string PedestalArt = ThemeFolder + "WeaponPedestal.png";
    const string DuelSealArt = "Assets/_Game/UI/Art/BossDuel/DuelSeal.png";

    [MenuItem("BossGame/D Integration/Create Missing Assets")]
    public static void CreateMissingAssets()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureFolder("Assets/_Game/UI/Prefabs");
        EnsureFolder("Assets/_Game/UI/Art");
        EnsureFolder("Assets/_Game/Scenes/Test");
        CreateArt();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefab) == null)
        {
            var root = new GameObject("GameHud");
            root.AddComponent<GameHud>();
            PrefabUtility.SaveAsPrefabAsset(root, HudPrefab);
            UnityEngine.Object.DestroyImmediate(root);
        }
        if (!File.Exists(MainScene)) CreateScene(MainScene, false);
        if (!File.Exists(TestScene)) CreateScene(TestScene, true);
        ConfigureTestFixtures();
        ConfigureVisualAssets();
        AssetDatabase.SaveAssets();
        Debug.Log("D integration scenes and prefab are ready.");
    }

    [MenuItem("BossGame/D Integration/Open Main")]
    public static void OpenMain()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(MainScene);
    }

    [MenuItem("BossGame/D Integration/Open Test D")]
    public static void OpenTest()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(TestScene);
    }

    [MenuItem("BossGame/D Integration/Integrate Player Prefab")]
    public static void IntegratePlayerPrefab()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        CreateMissingAssets();
        foreach (string path in new[] { MainScene, TestScene })
        {
            var scene = EditorSceneManager.OpenScene(path);
            var flow = UnityEngine.Object.FindAnyObjectByType<GameFlowController>();
            foreach (var stage in new[] { flow.corridorTemplate, flow.battleTemplate })
            {
                var previous = stage.transform.Find("Player");
                if (previous != null && PrefabUtility.GetCorrespondingObjectFromSource(previous.gameObject) ==
                    AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab))
                {
                    RestorePlayerArtwork(previous.gameObject);
                    continue;
                }
                Vector3 spawn = previous != null ? previous.localPosition : new Vector3(-7f, -1.5f, 0f);
                if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
                CreatePlayer(stage.transform, spawn, path == TestScene);
            }
            // A 的角色沿用 URP Sprite-Lit 材質，D 的關卡補上白色全域光。
            if (!Array.Exists(UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsSortMode.None),
                light => light.lightType == UnityEngine.Rendering.Universal.Light2D.LightType.Global))
            {
                var light = new GameObject("Arena Global Light").AddComponent<UnityEngine.Rendering.Universal.Light2D>();
                light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;
                light.color = Color.white;
                light.intensity = 1f;
            }
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        ValidateSceneAssets();
        Debug.Log("PASS: A's Player Prefab connected to Main and Test_D.");
    }

    // 保留 A 的 Prefab 連結，之後玩家元件或美術更新可直接傳到正式關卡。
    static GameObject CreatePlayer(Transform parent, Vector3 position, bool test)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
        if (source == null || source.transform.Find("WeaponMount") == null)
            throw new InvalidOperationException("A's Player Prefab or WeaponMount is missing.");
        var player = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
        player.name = "Player";
        player.transform.localPosition = position;
        player.tag = "Player";
        RestorePlayerArtwork(player);
        if (test)
        {
            var health = player.GetComponent<PlayerHealth>();
            health.hurtInvincibleDuration = 0f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(health);
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(player);
        PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
        return player;
    }

    // 只回復 D 曾加入的顏色與材質覆寫；角色圖、動畫、碰撞與掛點繼續跟隨 A 的 Prefab。
    static void RestorePlayerArtwork(GameObject player)
    {
        foreach (var sprite in player.GetComponentsInChildren<SpriteRenderer>(true))
        {
            var serialized = new SerializedObject(sprite);
            PrefabUtility.RevertPropertyOverride(serialized.FindProperty("m_Color"), InteractionMode.AutomatedAction);
            serialized.Update();
            PrefabUtility.RevertPropertyOverride(serialized.FindProperty("m_Materials"), InteractionMode.AutomatedAction);
        }
    }

    public static void IntegrateAndTest()
    {
        IntegratePlayerPrefab();
        RunTests();
    }

    // 建置後在獨立 Player 驗證，避免 Editor 進入 Play Mode 時的程式重載中斷協程。
    public static void RunTests()
    {
        CreateMissingAssets();
        ValidateSceneAssets();
        BuildPreview();
        RunBuiltPlayerTests("-dIntegrationTests");
    }

    // 先 Build Windows Preview，再對同一份執行檔檢查 C 的實際程式。
    public static void RunBossTests() => RunBuiltPlayerTests("-cBossTests");

    static void RunBuiltPlayerTests(string testSwitch)
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-dResultsFile");
        string results = index >= 0 && index + 1 < args.Length ? args[index + 1] :
            Path.GetFullPath("Builds/DIntegrationPreview/test-results.txt");
        // 每次使用全新的暫存結果，絕不可把上次的 PASS 當成這次成功。
        string playerResult = Path.Combine(Path.GetTempPath(), "bossgame-d-" + Guid.NewGuid().ToString("N") + ".txt");
        var start = new System.Diagnostics.ProcessStartInfo {
            FileName = Path.GetFullPath("Builds/DIntegrationPreview/BossGame-D.exe"),
            Arguments = "-batchmode -nographics " + testSwitch + " -dResultsFile \"" + playerResult +
                "\" -logFile -",
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8
        };
        using (var process = System.Diagnostics.Process.Start(start))
        {
            // 原生 Player 的 logFile 對非 ASCII 路徑不穩定，透過 managed IO 儲存輸出。
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(90000)) { process.Kill(); throw new TimeoutException("D tests timed out."); }
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(results)));
            File.WriteAllText(results + ".player.log", output.Result + errors.Result);
            if (!File.Exists(playerResult)) throw new InvalidOperationException("Player did not produce a fresh test result.");
            string report = File.ReadAllText(playerResult);
            File.WriteAllText(results, report);
            File.Delete(playerResult);
            if (process.ExitCode != 0 || !report.StartsWith("PASS:")) throw new InvalidOperationException(report);
        }
        Debug.Log(File.ReadAllText(results));
    }

    public static void ValidateSceneAssets()
    {
        foreach (string path in new[] { MainScene, TestScene })
        {
            var scene = EditorSceneManager.OpenScene(path);
            var flow = UnityEngine.Object.FindAnyObjectByType<GameFlowController>();
            if (flow == null || flow.corridorTemplate == null || flow.battleTemplate == null)
                throw new InvalidOperationException("Missing stage references: " + path);
            if (flow.simulationMode != (path == TestScene))
                throw new InvalidOperationException("Wrong simulation setting: " + path);
            if (path == MainScene && UnityEngine.Object.FindAnyObjectByType<DIntegrationSandbox>() != null)
                throw new InvalidOperationException("Test controls must not be in Main.");
            if (flow.corridorTemplate.transform.Find("ArenaGate") == null)
                throw new InvalidOperationException("Corridor needs an ArenaGate mount for walking into the arena: " + path);
            foreach (var stage in new[] { flow.corridorTemplate, flow.battleTemplate })
            {
                var player = stage.transform.Find("Player");
                if (player == null || PrefabUtility.GetCorrespondingObjectFromSource(player.gameObject) !=
                    AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab))
                    throw new InvalidOperationException("Stage must use A's Player Prefab: " + path);
                var mount = player.Find("WeaponMount");
                var visual = player.GetComponentInChildren<SpriteRenderer>(true);
                var sourceVisual = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab).GetComponentInChildren<SpriteRenderer>(true);
                if (visual == null || visual.sprite != sourceVisual.sprite || visual.color != sourceVisual.color ||
                    visual.sharedMaterial != sourceVisual.sharedMaterial)
                    throw new InvalidOperationException("Player artwork must follow A's Prefab: " + path);
                if (!player.CompareTag("Player") || mount == null ||
                    Vector3.Distance(mount.position - player.position, new Vector3(.65f, .2f, 0f)) > .001f ||
                    Vector3.Distance(mount.lossyScale, Vector3.one) > .001f)
                    throw new InvalidOperationException("Player tag or weapon mount contract changed: " + path);
            }
            foreach (var root in scene.GetRootGameObjects())
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) != 0)
                        throw new InvalidOperationException("Missing script: " + child.name);
        }
        Debug.Log("PASS: Main/Test_D references and test isolation.");
    }

    [MenuItem("BossGame/D Integration/Build Windows Preview")]
    public static void BuildPreview()
    {
        Build(new[] { TestScene }, "Builds/DIntegrationPreview/BossGame-D.exe", BuildOptions.None);
    }

    [MenuItem("BossGame/D Integration/Build Windows Game")]
    public static void BuildGame()
    {
        Build(new[] { MainScene }, "Builds/BossGame/BossGame.exe", BuildOptions.None);
    }

    static void Build(string[] scenes, string location, BuildOptions options)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(location));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = scenes, locationPathName = location,
            target = BuildTarget.StandaloneWindows64, options = options
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Build failed: " + report.summary.result);
        Debug.Log("PASS: Windows build " + location);
    }

    static void CreateScene(string path, bool test)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        var camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true; camera.orthographicSize = 6.8f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(13, 20, 28, 255);

        var system = new GameObject("GameFlow");
        var flow = system.AddComponent<GameFlowController>();
        flow.simulationMode = test;
        flow.corridorTemplate = Stage("CorridorTemplate", false, test);
        flow.battleTemplate = Stage("BattleTemplate", true, test);
        if (test)
        {
            var sandbox = system.AddComponent<DIntegrationSandbox>(); sandbox.flow = flow;
        }
        var hud = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefab));
        hud.GetComponent<GameHud>().flow = flow;
        PrefabUtility.RecordPrefabInstancePropertyModifications(hud.GetComponent<GameHud>());
        EditorSceneManager.SaveScene(scene, path);
    }

    static GameObject Stage(string name, bool battle, bool test)
    {
        var stage = new GameObject(name); stage.SetActive(false);
        Block(stage.transform, "Ground", new Vector2(0f, -3.1f), new Vector2(25f, .8f), new Color32(58, 74, 86, 255), true);
        Block(stage.transform, "Left Boundary", new Vector2(-12.2f, 0f), new Vector2(.5f, 8f), new Color32(34, 46, 58, 255), true);
        Block(stage.transform, "Right Boundary", new Vector2(12.2f, 0f), new Vector2(.5f, 8f), new Color32(34, 46, 58, 255), true);
        for (int i = -2; i <= 2; i++)
            Block(stage.transform, "Background Pillar " + i, new Vector2(i * 4.8f, 0f), new Vector2(.24f, 9f), new Color32(29, 43, 54, 255), false, -5);

        // 走廊的玩家從最左邊出發，讓三座武器台之間留出空間（2026-11-17 間距 4 → 6）。
        CreatePlayer(stage.transform, new Vector3(battle ? -7f : -10f, -1.5f, 0f), test);
        Mount(stage.transform, "BossSpawn", new Vector3(6.5f, -1.9f, 0f));   // C 的 Boss 腳底在中心下方 0.8，-1.9 剛好站在地板（-2.7）上
        Mount(stage.transform, "WeaponSelectionSpawn", new Vector3(0f, -1.9f, 0f));
        if (!battle)
        {
            for (int i = 0; i < 3; i++)
            {
                Block(stage.transform, "Weapon Pedestal " + (i + 1), new Vector2(-6f + i * 6f, -2.35f), new Vector2(1.6f, .7f), new Color32(92, 78, 57, 255), true);
                Mount(stage.transform, "WeaponSlot" + (i + 1), new Vector3(-6f + i * 6f, -1.3f, 0f));
            }
            // 走廊右邊的競技場出口：玩家走進去就開戰（取代原本的 ENTER ARENA 按鈕）。
            Mount(stage.transform, "ArenaGate", new Vector3(10.8f, -1.5f, 0f));
        }
        if (test && battle)
            Block(stage.transform, "Test Boss Display", new Vector2(6.5f, -1.5f), new Vector2(1.8f, 2.4f), new Color32(239, 185, 94, 255));
        return stage;
    }

    static GameObject Block(Transform parent, string name, Vector2 position, Vector2 size, Color color, bool solid = false, int order = 0)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = position;
        var sprite = go.AddComponent<SpriteRenderer>();
        sprite.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        sprite.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        sprite.drawMode = SpriteDrawMode.Sliced; sprite.size = size; sprite.color = color; sprite.sortingOrder = order;
        if (solid) go.AddComponent<BoxCollider2D>().size = size;
        return go;
    }

    static void Mount(Transform parent, string name, Vector3 position)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = position;
    }

    static void CreateArt()
    {
        if (!File.Exists(SpritePath))
        {
            var texture = new Texture2D(2, 2);
            texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white }); texture.Apply();
            File.WriteAllBytes(SpritePath, texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(SpritePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 2f;
            importer.spriteBorder = new Vector4(.5f, .5f, .5f, .5f);
            importer.filterMode = FilterMode.Point; importer.SaveAndReimport();
        }
        var spriteImporter = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
        var settings = new TextureImporterSettings();
        spriteImporter.ReadTextureSettings(settings);
        if (settings.spriteMeshType != SpriteMeshType.FullRect)
        {
            settings.spriteMeshType = SpriteMeshType.FullRect;
            spriteImporter.SetTextureSettings(settings); spriteImporter.SaveAndReimport();
        }
        if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) throw new InvalidOperationException("URP 2D unlit shader missing.");
            AssetDatabase.CreateAsset(new Material(shader), MaterialPath);
        }
    }

    static void ConfigureTestFixtures()
    {
        const string folder = "Assets/_Game/UI/Testing/Fixtures";
        EnsureFolder(folder);
        foreach (string name in new[] { "FixtureWeapon", "FixtureBoss" })
        {
            string path = folder + "/" + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) continue;
            var fixture = new GameObject(name);
            PrefabUtility.SaveAsPrefabAsset(fixture, path);
            UnityEngine.Object.DestroyImmediate(fixture);
        }
        var scene = EditorSceneManager.OpenScene(TestScene);
        var sandbox = UnityEngine.Object.FindAnyObjectByType<DIntegrationSandbox>();
        bool changed = false;
        if (sandbox.weaponFixture == null)
        {
            sandbox.weaponFixture = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/FixtureWeapon.prefab"); changed = true;
        }
        if (sandbox.bossFixture == null)
        {
            sandbox.bossFixture = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/FixtureBoss.prefab"); changed = true;
        }
        if (changed) EditorSceneManager.SaveScene(scene);
    }

    static void ConfigureVisualAssets()
    {
        foreach (string path in new[] { TitleArt, BattleArt, CorridorArt, GroundArt, PedestalArt })
            ConfigureThemeSprite(path);
        var sealImporter = AssetImporter.GetAtPath(DuelSealArt) as TextureImporter;
        if (sealImporter == null) throw new InvalidOperationException("Missing duel seal artwork.");
        if (sealImporter.mipmapEnabled || !sealImporter.alphaIsTransparency || sealImporter.maxTextureSize != 512 ||
            sealImporter.textureCompression != TextureImporterCompression.Uncompressed)
        {
            sealImporter.textureType = TextureImporterType.Default;
            sealImporter.alphaIsTransparency = true;
            sealImporter.mipmapEnabled = false;
            sealImporter.maxTextureSize = 512;
            sealImporter.npotScale = TextureImporterNPOTScale.None;
            sealImporter.textureCompression = TextureImporterCompression.Uncompressed;
            sealImporter.wrapMode = TextureWrapMode.Clamp;
            sealImporter.SaveAndReimport();
        }
        ReadOpaqueBounds(DuelSealArt);
        var root = PrefabUtility.LoadPrefabContents(HudPrefab);
        try
        {
            var hud = root.GetComponent<GameHud>();
            hud.duelSeal = AssetDatabase.LoadAssetAtPath<Texture2D>(DuelSealArt);
            if (hud.backdrop == null)
                hud.backdrop = AssetDatabase.LoadAssetAtPath<Texture2D>(TitleArt);
            if (hud.displayFont == null) hud.displayFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/UI/Fonts/Bellefair-Regular.ttf");
            if (hud.bodyFont == null) hud.bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/UI/Fonts/Rajdhani-Medium.ttf");
            hud.titleLettering = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/UI/Fonts/SpectralSC-Medium.ttf");
            hud.titleOptionFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/UI/Fonts/Spectral-Regular.ttf");
            hud.titleSword = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/UI/Art/Title/PrinterSword.png");
            hud.titleFlame = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/UI/Art/Title/BrazierFlame.png");
            const string duelMenus = "Assets/_Game/UI/Art/DuelMenus/";
            hud.pauseLamp = AssetDatabase.LoadAssetAtPath<Texture2D>(duelMenus + "Lamp.png");
            hud.pauseSeal = AssetDatabase.LoadAssetAtPath<Texture2D>(duelMenus + "PauseSeal.png");
            hud.victoryOlive = AssetDatabase.LoadAssetAtPath<Texture2D>(duelMenus + "OliveBranch.png");
            hud.defeatBlade = AssetDatabase.LoadAssetAtPath<Texture2D>(duelMenus + "BrokenBlade.png");
            if (hud.pauseLamp == null || hud.pauseSeal == null || hud.victoryOlive == null || hud.defeatBlade == null)
                throw new InvalidOperationException("Duel menu artwork missing.");
            if (hud.titleLettering == null || hud.titleOptionFont == null || hud.titleSword == null || hud.titleFlame == null)
                throw new InvalidOperationException("Opening menu artwork or fonts missing.");
            if (hud.backdrop == null || hud.displayFont == null || hud.bodyFont == null)
                throw new InvalidOperationException("HUD artwork or fonts missing.");
            PrefabUtility.SaveAsPrefabAsset(root, HudPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void ConfigureThemeSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Missing theme artwork: " + path);
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        int maximum = path == PedestalArt ? 1024 : 2048;
        bool transparent = path == PedestalArt;
        if (importer.textureType == TextureImporterType.Sprite && !importer.mipmapEnabled &&
            importer.maxTextureSize == maximum && importer.alphaIsTransparency == transparent &&
            settings.spriteMeshType == SpriteMeshType.FullRect && importer.npotScale == TextureImporterNPOTScale.None)
            return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = maximum;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = transparent;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    // 只更新 D 的美術節點及裝飾顏色，不重建玩家、碰撞或團隊的 Prefab 掛點。
    [MenuItem("BossGame/D Integration/Apply Visual Theme")]
    public static void ApplyVisualTheme()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        CreateMissingAssets();
        Rect pedestalBounds = ReadOpaqueBounds(PedestalArt);
        foreach (string path in new[] { MainScene, TestScene })
        {
            var scene = EditorSceneManager.OpenScene(path);
            var flow = UnityEngine.Object.FindAnyObjectByType<GameFlowController>();
            foreach (var stage in new[] { flow.corridorTemplate, flow.battleTemplate })
            {
                var art = stage.transform.Find("Arena Backdrop");
                if (art == null)
                {
                    var go = new GameObject("Arena Backdrop", typeof(SpriteRenderer));
                    go.transform.SetParent(stage.transform, false); art = go.transform;
                }
                art.localPosition = new Vector3(0f, 1.05f, 4f);
                var renderer = art.GetComponent<SpriteRenderer>();
                renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(stage == flow.battleTemplate ? BattleArt : CorridorArt);
                renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
                renderer.sortingOrder = -30;
                renderer.color = new Color(.70f, .75f, .72f, 1f);
                float scale = 15f / renderer.sprite.bounds.size.y;
                art.localScale = new Vector3(scale, scale, 1f);
                foreach (var sprite in stage.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sprite.name.StartsWith("Background Pillar") || sprite.name.EndsWith("Boundary")) sprite.enabled = false;
                    if (sprite.name == "Ground" || sprite.name == "Arena Edge" || sprite.name.StartsWith("Floor Seam")) sprite.enabled = false;
                    if (sprite.name.StartsWith("Weapon Pedestal"))
                    {
                        sprite.enabled = false;
                        var pedestal = Decoration(sprite.transform, "Pedestal Artwork", PedestalArt, 2);
                        // 透明留白不參與尺寸計算；對齊原碰撞框高度，保留石沿的少量外挑。
                        float pedestalScale = sprite.GetComponent<BoxCollider2D>().size.y /
                            (pedestal.sprite.bounds.size.y * pedestalBounds.height);
                        pedestal.transform.localScale = Vector3.one * pedestalScale;
                        var center = pedestalBounds.center - Vector2.one * .5f;
                        pedestal.transform.localPosition = new Vector3(-center.x * pedestal.sprite.bounds.size.x * pedestalScale,
                            -center.y * pedestal.sprite.bounds.size.y * pedestalScale, 0f);
                    }
                }
                if (stage.transform.Find("Arena Foundation") == null)
                    Block(stage.transform, "Arena Foundation", new Vector2(0, -5.5f), new Vector2(32, 4f), Color.white, false, -1);
                stage.transform.Find("Arena Foundation").GetComponent<SpriteRenderer>().color = new Color32(25, 31, 29, 255);
                var ground = Decoration(stage.transform, "Stone Platform Facing", GroundArt, 1);
                float groundScale = 2.5f / ground.sprite.bounds.size.y;
                ground.drawMode = SpriteDrawMode.Tiled;
                ground.tileMode = SpriteTileMode.Continuous;
                ground.size = new Vector2(25f / groundScale, ground.sprite.bounds.size.y);
                ground.transform.localScale = new Vector3(groundScale, groundScale, 1f);
                ground.transform.localPosition = new Vector3(0f, -3.95f, 0f);
                ground.color = new Color(.78f, .80f, .75f, 1f);
            }
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("PASS: Visual theme applied without replacing gameplay objects.");
    }

    static SpriteRenderer Decoration(Transform parent, string name, string spritePath, int order)
    {
        var child = parent.Find(name);
        if (child == null)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false); child = go.transform;
        }
        var renderer = child.GetComponent<SpriteRenderer>();
        renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        renderer.sortingOrder = order;
        return renderer;
    }

    // 只分析原圖的透明範圍，不改動 PNG，也不讓發佈貼圖保留 CPU 讀取副本。
    static Rect ReadOpaqueBounds(string path)
    {
        var texture = new Texture2D(2, 2);
        try
        {
            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path))) throw new InvalidOperationException("Invalid PNG: " + path);
            var pixels = texture.GetPixels32();
            int minX = texture.width, minY = texture.height, maxX = -1, maxY = -1;
            for (int y = 0; y < texture.height; y++)
                for (int x = 0; x < texture.width; x++)
                    if (pixels[y * texture.width + x].a > 32)
                    { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
            if (maxX < minX || maxY < minY) throw new InvalidOperationException("Empty transparent prop: " + path);
            if (minX == 0 && minY == 0 && maxX == texture.width - 1 && maxY == texture.height - 1)
                throw new InvalidOperationException("Pedestal must have a transparent background.");
            return new Rect((float)minX / texture.width, (float)minY / texture.height,
                (float)(maxX - minX + 1) / texture.width, (float)(maxY - minY + 1) / texture.height);
        }
        finally { UnityEngine.Object.DestroyImmediate(texture); }
    }

    public static void PolishAndValidate()
    {
        ApplyVisualTheme();
        RunTests();
        BuildGame();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
