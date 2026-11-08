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
    const string SpritePath = "Assets/_Game/UI/Art/White.png";
    const string MaterialPath = "Assets/_Game/UI/Art/Greybox.mat";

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

    // 建置後在獨立 Player 驗證，避免 Editor 進入 Play Mode 時的程式重載中斷協程。
    public static void RunTests()
    {
        CreateMissingAssets();
        ValidateSceneAssets();
        BuildPreview();
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-dResultsFile");
        string results = index >= 0 && index + 1 < args.Length ? args[index + 1] :
            Path.GetFullPath("Builds/DIntegrationPreview/test-results.txt");
        // 每次使用全新的暫存結果，絕不可把上次的 PASS 當成這次成功。
        string playerResult = Path.Combine(Path.GetTempPath(), "bossgame-d-" + Guid.NewGuid().ToString("N") + ".txt");
        var start = new System.Diagnostics.ProcessStartInfo {
            FileName = Path.GetFullPath("Builds/DIntegrationPreview/BossGame-D.exe"),
            Arguments = "-batchmode -nographics -dIntegrationTests -dResultsFile \"" + playerResult +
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
            if (process.ExitCode != 0) throw new InvalidOperationException("D tests failed. See " + results);
            if (!File.Exists(playerResult)) throw new InvalidOperationException("Player did not produce a fresh test result.");
            string report = File.ReadAllText(playerResult);
            File.WriteAllText(results, report);
            File.Delete(playerResult);
            if (!report.StartsWith("PASS:")) throw new InvalidOperationException(report);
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

        var player = Block(stage.transform, "Player", new Vector2(-7f, -1.5f), new Vector2(.85f, 1.6f), new Color32(94, 211, 184, 255));
        // 外觀尺寸設定在 SpriteRenderer.size，維持 Transform scale=1，方便 A 的轉向及 B 的掛點。
        var body = player.AddComponent<Rigidbody2D>();
        body.gravityScale = 3f; body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var collider = player.AddComponent<CapsuleCollider2D>(); collider.size = new Vector2(.85f, 1.6f);
        player.AddComponent<PlayerController>(); player.AddComponent<PlayerDash>();
        var parry = player.AddComponent<PlayerParry>(); parry.spriteToFlash = player.GetComponent<SpriteRenderer>();
        var health = player.AddComponent<PlayerHealth>(); health.spriteToFlash = player.GetComponent<SpriteRenderer>();
        if (test) health.hurtInvincibleDuration = 0f;
        Mount(player.transform, "WeaponMount", new Vector3(.65f, .2f, 0f));
        Mount(stage.transform, "BossSpawn", new Vector3(6.5f, -1.7f, 0f));
        Mount(stage.transform, "WeaponSelectionSpawn", new Vector3(0f, -1.9f, 0f));
        if (!battle)
            for (int i = 0; i < 3; i++)
            {
                Block(stage.transform, "Weapon Pedestal " + (i + 1), new Vector2(-2f + i * 4f, -2.35f), new Vector2(1.6f, .7f), new Color32(92, 78, 57, 255), true);
                Mount(stage.transform, "WeaponSlot" + (i + 1), new Vector3(-2f + i * 4f, -1.3f, 0f));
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

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
