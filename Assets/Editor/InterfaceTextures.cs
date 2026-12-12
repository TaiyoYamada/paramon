using UnityEditor;
using UnityEngine;

public sealed class InterfaceTextures : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (assetPath.StartsWith("Assets/Game/Stage/Resources/") && assetPath.EndsWith("_1k.jpg"))
        {
            var terrain = (TextureImporter)assetImporter;
            if (assetPath.EndsWith("_nor_gl_1k.jpg"))
                terrain.textureType = TextureImporterType.NormalMap;
            terrain.anisoLevel = 4;
            terrain.filterMode = FilterMode.Trilinear;
            terrain.textureCompression = TextureImporterCompression.CompressedHQ;
            return;
        }
        bool sky = assetPath.StartsWith("Assets/Game/Stage/Resources/") && assetPath.EndsWith("Sky.png");
        if (sky || assetPath == "Assets/Game/Stage/Resources/LaunchBay.png")
        {
            var scene = (TextureImporter)assetImporter;
            scene.npotScale = TextureImporterNPOTScale.None;
            scene.wrapModeU = sky ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            scene.wrapModeV = TextureWrapMode.Clamp;
            scene.filterMode = FilterMode.Trilinear;
            scene.maxTextureSize = sky ? 16384 : 4096;
            scene.textureCompression = TextureImporterCompression.CompressedHQ;
            return;
        }
        if (!assetPath.StartsWith("Assets/Game/Presentation/Resources/"))
            return;
        var texture = (TextureImporter)assetImporter;
        texture.npotScale = TextureImporterNPOTScale.None;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.alphaIsTransparency = !assetPath.EndsWith("/Hangar.png");
        texture.filterMode = FilterMode.Trilinear;
        texture.maxTextureSize = assetPath.Contains("/Portraits/") ? 256 : 2048;
        texture.textureCompression = assetPath.EndsWith("/Keys.png") || assetPath.EndsWith("/Navigation.png")
            ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
    }
}
