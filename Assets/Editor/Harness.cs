using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Harness
{
    const string ScenePath = "Assets/Scenes/Dock.unity";

    [MenuItem("Paramon/Prepare Dock")]
    public static void Prepare()
    {
        Directory.CreateDirectory("Assets/Scenes");
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.companyName = "CSEd";
        PlayerSettings.productName = "PARAMON";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "jp.csed.paramon");
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPadOnly;
        PlayerSettings.iOS.targetOSVersionString = "16.0";
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.Default);
        PlayerSettings.iOS.SetLaunchScreenImage(null, iOSLaunchScreenImageType.iPadImage);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.defaultScreenWidth = 1180;
        PlayerSettings.defaultScreenHeight = 820;
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Artwork/AppIcon.png");
        var platform = UnityEditor.Build.NamedBuildTarget.iOS;
        foreach (var kind in PlayerSettings.GetSupportedIconKinds(platform))
        {
            var slots = PlayerSettings.GetPlatformIcons(platform, kind);
            foreach (var slot in slots)
                slot.SetTexture(icon);
            PlayerSettings.SetPlatformIcons(platform, kind, slots);
        }
        AssetDatabase.SaveAssets();
    }

    public static void Portraits() => PortraitStudio.Render();

#if UNITY_IOS
    [UnityEditor.Callbacks.PostProcessBuild]
    private static void LaunchImage(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS)
            return;
        // Apple TN3118。起動画面の画像はアプリ本体のアセットカタログから参照する。
        string set = Path.Combine(path, "Unity-iPhone/Images.xcassets/ParamonBay.imageset");
        Directory.CreateDirectory(set);
        File.Copy("Assets/Artwork/FirstFrame.png", Path.Combine(set, "FirstFrame.png"), true);
        File.WriteAllText(Path.Combine(set, "Contents.json"), @"{
  ""images"": [{ ""idiom"": ""universal"", ""filename"": ""FirstFrame.png"", ""scale"": ""1x"" }],
  ""info"": { ""author"": ""xcode"", ""version"": 1 }
}");
        string plistPath = Path.Combine(path, "Info.plist");
        var plist = new UnityEditor.iOS.Xcode.PlistDocument();
        plist.ReadFromFile(plistPath);
        plist.root.values.Remove("UILaunchStoryboardName");
        plist.root.values.Remove("UILaunchStoryboardName~ipad");
        var launch = plist.root.CreateDict("UILaunchScreen");
        launch.SetString("UIImageName", "ParamonBay");
        launch.SetBoolean("UIImageRespectsSafeAreaInsets", false);
        plist.WriteToFile(plistPath);
    }
#endif

    public static void Verify() => BattleChecks.Run();
    public static void Mac() => Build(BuildTarget.StandaloneOSX, "Builds/Paramon.app");
    public static void Simulator()
    {
        var previous = PlayerSettings.iOS.sdkVersion;
        try
        {
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
            PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            Build(BuildTarget.iOS, "Builds/Simulator");
        }
        finally
        {
            PlayerSettings.iOS.sdkVersion = previous;
            AssetDatabase.SaveAssets();
        }
    }

    public static void IOS() => Build(BuildTarget.iOS, "Builds/iOS");
    static void Build(BuildTarget target, string path)
    {
        Prepare();
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, target, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException(report.summary.result.ToString());
        Debug.Log($"Built {path} ({report.summary.totalSize} bytes)");
    }
}
