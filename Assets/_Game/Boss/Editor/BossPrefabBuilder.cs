#if UNITY_EDITOR
using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class BossPrefabBuilder
{
    public const string Root = "Assets/_Game/Boss";
    public static readonly string[] Names = { "Idle", "Shoot", "Slash", "Stagger", "Death", "JumpSlam" };
[MenuItem("BossGame/Boss/Build Prefab and Animations")]
[MenuItem("Tools/Boss/1 - Build Prefab and Animations")]
[MenuItem("Assets/Generate Boss Prefab And Animations")]
    public static void Build()
    {
        string dir = Root + "/Sprites", anim = Root + "/Animations";
        if (!AssetDatabase.IsValidFolder(dir)) { AssetDatabase.CreateFolder(Root, "Sprites"); Debug.LogError("Put Boss PNG frames in " + dir); return; }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var frames = new Sprite[Names.Length][];
        for (int i = 0; i < Names.Length; i++) {
            var paths = Directory.GetFiles(dir, "Boss_" + Names[i] + "_*.png").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal).ToArray();
            if (paths.Length == 0) { Debug.LogError("Missing frames: " + Names[i]); return; }
            string idle = dir + "/Boss_Idle_01.png";
            if (Names[i] == "Slash")
                paths = paths.Where(p => !p.EndsWith("/Boss_Slash_08.png", StringComparison.Ordinal)).Append(idle).ToArray();
            if (Names[i] == "JumpSlam")
                paths = new[] { idle }.Concat(paths).Append(idle).ToArray();
            if (paths.Length == 0) { Debug.LogError("Missing frames: " + Names[i]); return; }
            frames[i] = new Sprite[paths.Length];
            for (int j = 0; j < paths.Length; j++) {
                var imp = AssetImporter.GetAtPath(paths[j]) as TextureImporter;
                if (imp == null) { Debug.LogError("Invalid PNG: " + paths[j]); return; }
                if (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single) {
                    imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.alphaIsTransparency = true; imp.SaveAndReimport();
                }
                frames[i][j] = AssetDatabase.LoadAllAssetsAtPath(paths[j]).OfType<Sprite>().FirstOrDefault();
                if (frames[i][j] == null) { Debug.LogError("Cannot load Sprite: " + paths[j]); return; }
            }
        }
        var types = TypeCache.GetTypesDerivedFrom<MonoBehaviour>();
        var bossType = types.FirstOrDefault(t => t.Name == "BossController");
        var animatorType = types.FirstOrDefault(t => t.Name == "BossAnimatorController");
        if (bossType == null || animatorType == null) { Debug.LogError("Missing BossController or BossAnimatorController script"); return; }
        if (!AssetDatabase.IsValidFolder(anim)) AssetDatabase.CreateFolder(Root, "Animations");
        string cp = anim + "/Boss.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);
        if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(cp);
        var machine = ctrl.layers[0].stateMachine;
        for (int i = 0; i < Names.Length; i++) {
            string name = Names[i], path = anim + "/Boss_" + Names[i] + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
            clip.frameRate = name == "Shoot" || name == "Slash" || name == "JumpSlam" ? 24f : 12f;
            var keys = new ObjectReferenceKeyframe[frames[i].Length + 1];
            for (int j = 0; j < keys.Length; j++) keys[j] = new ObjectReferenceKeyframe { time = j / clip.frameRate, value = frames[i][Mathf.Min(j, frames[i].Length - 1)] };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = name == "Idle"; AnimationUtility.SetAnimationClipSettings(clip, settings);
            var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name) ?? machine.AddState(name);
            state.motion = clip; if (name == "Idle") machine.defaultState = state;
            EditorUtility.SetDirty(clip);
        }
        string pp = Root + "/Boss.prefab";
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(pp) != null;
        var boss = exists ? PrefabUtility.LoadPrefabContents(pp) : new GameObject("Boss");
        try {
            var sr = Ensure<SpriteRenderer>(boss); sr.sprite = frames[0][0]; sr.sortingOrder = 5;
            var a = Ensure<Animator>(boss); a.runtimeAnimatorController = ctrl; a.applyRootMotion = false;
            var rb = Ensure<Rigidbody2D>(boss); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0; rb.useFullKinematicContacts = true;
            var box = Ensure<BoxCollider2D>(boss); box.isTrigger = true; box.size = new Vector2(.65f, 1.4f); box.offset = new Vector2(0,-.1f);
            if (boss.GetComponent(animatorType) == null) boss.AddComponent(animatorType);
            var bc = boss.GetComponent(bossType); if (bc == null) bc = boss.AddComponent(bossType);
            var fp = boss.transform.Find("FirePoint"); if (fp == null) { fp = new GameObject("FirePoint").transform; fp.SetParent(boss.transform, false); fp.localPosition = new Vector3(-.65f,.1f,0); }
            var so = new SerializedObject(bc); var prop = so.FindProperty("firePoint"); if (prop != null && prop.propertyType == SerializedPropertyType.ObjectReference) { prop.objectReferenceValue = fp; so.ApplyModifiedPropertiesWithoutUndo(); }
            PrefabUtility.SaveAsPrefabAsset(boss, pp, out bool success); if (!success) { Debug.LogError("Prefab save failed"); return; }
        } finally { if (exists) PrefabUtility.UnloadPrefabContents(boss); else UnityEngine.Object.DestroyImmediate(boss); }
        EditorUtility.SetDirty(ctrl); EditorUtility.SetDirty(machine); AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); Debug.Log("Boss prefab and animations generated: " + pp);
    }
    private static T Ensure<T>(GameObject go) where T : Component { var c = go.GetComponent<T>(); return c == null ? go.AddComponent<T>() : c; }
}
#endif
