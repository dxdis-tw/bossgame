using UnityEditor;
using UnityEngine;

public sealed class UchigatanaParryFrameImporter : AssetPostprocessor
{
    const string FrameFolder = "Assets/_Game/Weapons/Resources/UchigatanaParry/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(FrameFolder, System.StringComparison.Ordinal)) return;

        // 每張圖裁切不同，以腰部中心和鞋底對齊玩家原有的 Visual 原點。
        Vector2 pivot;
        float pixelsPerUnit;
        switch (System.IO.Path.GetFileNameWithoutExtension(assetPath))
        {
            case "Ready":
                pivot = new Vector2(970f / 1536f, 16f / 1024f);
                pixelsPerUnit = 870f;
                break;
            case "Slash":
                pivot = new Vector2(880f / 1870f, 29f / 841f);
                pixelsPerUnit = 700f;
                break;
            case "Sheathe":
                pivot = new Vector2(955f / 1536f, 191f / 1024f);
                pixelsPerUnit = 700f;
                break;
            case "Finish":
                pivot = new Vector2(970f / 1870f, 14f / 841f);
                pixelsPerUnit = 800f;
                break;
            default:
                return;
        }

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }
}
