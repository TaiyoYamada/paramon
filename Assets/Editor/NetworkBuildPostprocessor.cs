#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace Paramon.Editor
{
    internal static class NetworkBuildPostprocessor
    {
        [PostProcessBuild]
        private static void ConfigureNetwork(BuildTarget target, string buildPath)
        {
            if (target != BuildTarget.iOS)
                return;

            var projectPath = PBXProject.GetPBXProjectPath(buildPath);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);

            var framework = project.GetUnityFrameworkTargetGuid();
            var app = project.GetUnityMainTargetGuid();
            var sources = Path.Combine(Application.dataPath, "../native/Sources/ParamonNetwork");
            const string output = "Libraries/ParamonNetwork";
            Directory.CreateDirectory(Path.Combine(buildPath, output));

            foreach (var source in Directory.GetFiles(sources, "*.swift"))
            {
                var relativePath = output + "/" + Path.GetFileName(source);
                File.Copy(source, Path.Combine(buildPath, relativePath), true);
                var file = project.FindFileGuidByProjectPath(relativePath);
                if (string.IsNullOrEmpty(file))
                    file = project.AddFile(relativePath, relativePath, PBXSourceTree.Source);
                project.AddFileToBuild(framework, file);
            }

            project.AddFrameworkToProject(framework, "Network.framework", false);
            project.SetBuildProperty(framework, "SWIFT_VERSION", "6.0");
            project.SetBuildProperty(app, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "YES");
            project.WriteToFile(projectPath);

            var plistPath = Path.Combine(buildPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString("NSLocalNetworkUsageDescription", "近くの端末を見つけてローカル対戦するために使います。");
            const string servicesKey = "NSBonjourServices";
            var services = plist.root.values.TryGetValue(servicesKey, out var existing)
                ? existing.AsArray()
                : plist.root.CreateArray(servicesKey);
            if (!services.values.Exists(service => service.AsString() == "_paramon._tcp"))
                services.AddString("_paramon._tcp");
            plist.WriteToFile(plistPath);
        }
    }
}
#endif
