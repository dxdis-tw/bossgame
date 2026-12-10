using UnityEditor;
using UnityEngine;

/// <summary>保留打刀與長劍圖集的原始尺寸，播放程式會以 512 像素切格。</summary>
public sealed class UchigatanaComboImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        const string root = "Assets/_Game/Weapons/Resources/";
        if (!assetPath.StartsWith(root + "UchigatanaCombo/", System.StringComparison.Ordinal) &&
            !assetPath.StartsWith(root + "LongswordCombo/", System.StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.maxTextureSize = 4096;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
    }
}
