#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BossDemoSceneBuilder
{
    [MenuItem("Tools/Boss/2 - Create Animation Demo Scene")]
    public static void CreateDemo()
    {
        string root = BossPrefabBuilder.Root;
        string prefabPath = root + "/Boss.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogError("Run Tools > Boss > 1 - Build Prefab and Animations first.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        string demoDir = root + "/Demo";
        if (!AssetDatabase.IsValidFolder(demoDir)) AssetDatabase.CreateFolder(root, "Demo");
        GameObject cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        Camera cam = cameraGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 3.5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.11f, 0.14f, 0.19f);
        cameraGo.transform.position = new Vector3(0, 0, -10);
        cameraGo.AddComponent<AudioListener>();
        GameObject boss = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        boss.transform.position = Vector3.zero;
        // Keep prefab's combat script and metadata intact; disable combat ONLY in this scene.
        BossController combat = boss.GetComponent<BossController>();
        if (combat != null) combat.enabled = false;
        // Remove old manual test components from demo instance so only one driver runs.
        foreach (MonoBehaviour component in boss.GetComponents<MonoBehaviour>())
        {
            if (component == null) continue;
            if (component != combat && component.GetType().Name.Contains("AnimationTester"))
                UnityEngine.Object.DestroyImmediate(component);
        }
        // 2D URP needs lighting for Sprite-Lit material. Use an unlit sprite material for demo.
        SpriteRenderer sr = boss.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                string matPath = root + "/Animations/BossDemoUnlit.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                sr.sharedMaterial = mat;
            }
        }
        if (boss.GetComponent<BossAnimationShowcase>() == null)
            boss.AddComponent<BossAnimationShowcase>();
        string scenePath = demoDir + "/BossAnimationShowcase.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        Selection.activeGameObject = boss;
        EditorGUIUtility.PingObject(boss);
        Debug.Log("Boss animation demo created: " + scenePath + " (press Play)");
    }
}
#endif
