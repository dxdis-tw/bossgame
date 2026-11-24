#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
public class BossSpriteImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/_Game/Boss/Sprites/Boss_") || assetPath.EndsWith("Boss_OriginalSheet.png")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite;
        t.spriteImportMode = SpriteImportMode.Single;
        t.spritePixelsPerUnit = 100;
        t.alphaIsTransparency = true;
        t.filterMode = FilterMode.Point;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        t.spritePivot = new Vector2(0.5f, 0.1f);
    }
}
#endif
