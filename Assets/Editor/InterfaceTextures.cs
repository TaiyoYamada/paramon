using UnityEditor;
using UnityEngine;

public sealed class InterfaceTextures : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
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
