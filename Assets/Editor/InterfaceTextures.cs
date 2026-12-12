using UnityEditor;
using UnityEngine;

public sealed class InterfaceTextures : AssetPostprocessor
{
    public override uint GetVersion() => 5;

    // 全周の遠景は縮小画像で焦点をぼかす。固定カメラの二枚は原寸だけで使う。
    static void CompressBackground(TextureImporter texture)
    {
        var device = texture.GetPlatformTextureSettings("iPhone");
        device.overridden = true;
        device.maxTextureSize = texture.maxTextureSize;
        device.format = TextureImporterFormat.ASTC_4x4;
        texture.SetPlatformTextureSettings(device);
        var desktop = texture.GetPlatformTextureSettings("Standalone");
        desktop.overridden = true;
        desktop.maxTextureSize = texture.maxTextureSize;
        desktop.format = TextureImporterFormat.BC7;
        texture.SetPlatformTextureSettings(desktop);
    }

    void OnPreprocessTexture()
    {
        if (assetPath == "Assets/Game/Stage/Resources/Grassland.png" ||
            assetPath == "Assets/Game/Stage/Resources/Ruins.png" ||
            assetPath == "Assets/Game/Stage/Resources/Falls.png")
        {
            var card = (TextureImporter)assetImporter;
            card.npotScale = TextureImporterNPOTScale.None;
            card.wrapMode = TextureWrapMode.Clamp;
            card.filterMode = FilterMode.Trilinear;
            return;
        }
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
        bool flow = assetPath == "Assets/Game/Stage/Resources/RiverFlow.png";
        bool panorama = flow || (assetPath.StartsWith("Assets/Game/Stage/Resources/") && assetPath.EndsWith("Sky.png"));
        if (panorama || assetPath == "Assets/Game/Stage/Resources/LaunchBay.png")
        {
            var scene = (TextureImporter)assetImporter;
            scene.sRGBTexture = !flow;
            scene.npotScale = panorama ? TextureImporterNPOTScale.ToLarger : TextureImporterNPOTScale.None;
            scene.wrapModeU = panorama ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            scene.wrapModeV = TextureWrapMode.Clamp;
            scene.filterMode = FilterMode.Trilinear;
            scene.maxTextureSize = flow ? 8192 : panorama ? 16384 : 4096;
            scene.textureCompression = TextureImporterCompression.CompressedHQ;
            scene.mipmapEnabled = panorama;
            CompressBackground(scene);
            return;
        }
        if (!assetPath.StartsWith("Assets/Game/Presentation/Resources/"))
            return;
        var texture = (TextureImporter)assetImporter;
        texture.npotScale = TextureImporterNPOTScale.None;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.alphaIsTransparency = !assetPath.EndsWith("/Hangar.png");
        texture.filterMode = FilterMode.Trilinear;
        texture.maxTextureSize = assetPath.Contains("/Portraits/") ? 256 :
                                 assetPath.EndsWith("/ReplayDesk.png") ? 4096 : 2048;
        texture.textureCompression = assetPath.EndsWith("/Keys.png") || assetPath.EndsWith("/Navigation.png")
            ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        if (assetPath.EndsWith("/Hangar.png"))
        {
            texture.mipmapEnabled = false;
            CompressBackground(texture);
        }
    }
}
