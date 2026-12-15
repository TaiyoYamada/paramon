using UnityEditor;
using UnityEngine;

public sealed class InterfaceTextures : AssetPostprocessor
{
    public override uint GetVersion() => 11;

    static void CompressTexture(TextureImporter texture)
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
        if (assetPath == "Assets/Artwork/AppIcon.png")
        {
            // iPad用に縮小する前に圧縮すると、目の光と耳の細い縁に色がにじむ。
            var icon = (TextureImporter)assetImporter;
            icon.textureCompression = TextureImporterCompression.Uncompressed;
            icon.mipmapEnabled = false;
            return;
        }
        if (assetPath == "Assets/Game/Stage/Resources/HangarLight.exr")
        {
            var probe = (TextureImporter)assetImporter;
            var settings = new TextureImporterSettings();
            probe.ReadTextureSettings(settings);
            settings.textureShape = TextureImporterShape.TextureCube;
            settings.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
            probe.SetTextureSettings(settings);
            probe.sRGBTexture = false;
            probe.mipmapEnabled = true;
            probe.maxTextureSize = 256;
            probe.filterMode = FilterMode.Trilinear;
            probe.textureCompression = TextureImporterCompression.Uncompressed;
            return;
        }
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
        bool flow = assetPath == "Assets/Game/Stage/Resources/RiverFlow.png";
        bool opening = assetPath == "Assets/Game/Stage/Resources/Opening.png";
        bool panorama =
            flow || (assetPath.StartsWith("Assets/Game/Stage/Resources/") && assetPath.EndsWith("Sky.png"));
        if (panorama || opening || assetPath == "Assets/Game/Stage/Resources/LaunchBay.png")
        {
            var scene = (TextureImporter)assetImporter;
            scene.sRGBTexture = !flow && !opening;
            scene.npotScale = panorama ? TextureImporterNPOTScale.ToLarger : TextureImporterNPOTScale.None;
            scene.wrapModeU = panorama ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            scene.wrapModeV = TextureWrapMode.Clamp;
            scene.filterMode = FilterMode.Trilinear;
            scene.maxTextureSize = flow ? 8192 : panorama ? 16384 : 4096;
            scene.textureCompression = TextureImporterCompression.CompressedHQ;
            scene.mipmapEnabled = panorama;
            CompressTexture(scene);
            return;
        }
        if (!assetPath.StartsWith("Assets/Game/Presentation/Resources/"))
            return;
        var texture = (TextureImporter)assetImporter;
        texture.npotScale = TextureImporterNPOTScale.None;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.alphaIsTransparency = !assetPath.EndsWith("/Hangar.png");
        texture.filterMode = FilterMode.Trilinear;
        texture.maxTextureSize = assetPath.Contains("/Portraits/")
                                     ? (char.IsDigit(System.IO.Path.GetFileName(assetPath)[0]) ? 512 : 256)
                                 : assetPath.EndsWith("/ReplayDesk.png") || assetPath.EndsWith("/Igniter.png")
                                     ? 4096
                                     : 2048;
        texture.textureCompression = assetPath.EndsWith("/Keys.png") || assetPath.EndsWith("/Navigation.png")
                                         ? TextureImporterCompression.Uncompressed
                                         : TextureImporterCompression.CompressedHQ;
        if (assetPath.Contains("/Portraits/") ||
            texture.textureCompression == TextureImporterCompression.Uncompressed)
            return;
        // 3分割の端幅やロゴの表示範囲を画像の縦横比から決めるものは変形しない。
        texture.mipmapEnabled = !assetPath.EndsWith("/Hangar.png");
        if (assetPath.EndsWith("/Header.png") || assetPath.EndsWith("/Switches.png") ||
            assetPath.EndsWith("/Mark.png"))
        {
            texture.ClearPlatformTextureSettings("Standalone");
            texture.ClearPlatformTextureSettings("iPhone");
            return;
        }
        // 縦か横がiPadの表示幅より小さくなる二枚は、一段上の解像度を使う。
        if (texture.mipmapEnabled)
            texture.npotScale = assetPath.EndsWith("/ReplayDesk.png") || assetPath.EndsWith("/Wardrobe.png")
                                    ? TextureImporterNPOTScale.ToLarger
                                    : TextureImporterNPOTScale.ToNearest;
        CompressTexture(texture);
    }
}
