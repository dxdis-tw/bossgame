#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class SheathedWeaponSetup
{
    [MenuItem("BossGame/B Weapons/套用入鞘打刀")]
    public static void Apply()
    {
        const string folder = "Assets/_Game/Weapons/";
        const string image = folder + "art/UchigatanaSheathed.png";
        const string prefab = folder + "Prefabs/Uchigatana.prefab";
        var importer = AssetImporter.GetAtPath(image) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("找不到入鞘打刀圖片。");
            return;
        }
        if (importer.textureType != TextureImporterType.Sprite ||
            importer.spriteImportMode != SpriteImportMode.Single ||
            importer.spritePixelsPerUnit != 100f || !importer.alphaIsTransparency)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(image);
        if (sprite == null)
        {
            Debug.LogError("入鞘打刀圖片未能匯入成 Sprite。");
            return;
        }

        var root = PrefabUtility.LoadPrefabContents(prefab);
        try
        {
            var visual = root.transform.Find("Visual");
            var renderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
            if (renderer == null)
            {
                Debug.LogError("打刀 Prefab 缺少 Visual SpriteRenderer。");
                return;
            }
            renderer.sprite = sprite;
            visual.localRotation = Quaternion.identity;
            var oldSaya = visual.Find("Saya");
            if (oldSaya != null) Object.DestroyImmediate(oldSaya.gameObject);
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        Debug.Log("已套用入鞘打刀，保留原本的縮放。");
    }
}
#endif
