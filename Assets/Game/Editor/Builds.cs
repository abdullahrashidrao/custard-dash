using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WobbleRun.EditorTools
{
    /// <summary>Test builds. Menu: Custard Dash > Build Android APK / Build Web.</summary>
    public static class Builds
    {
        [MenuItem("Custard Dash/Build Android APK (test)")]
        public static string Android()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            return Run(BuildTarget.Android, "Builds/Android/CustardDash.apk", BuildOptions.Development);
        }

        [MenuItem("Custard Dash/Build Web")]
        public static string Web()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            return Run(BuildTarget.WebGL, "Builds/Web", BuildOptions.None);
        }

        static string Run(BuildTarget target, string path, BuildOptions options)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.ScenePath },
                locationPathName = path,
                target = target,
                options = options,
            });
            var s = report.summary;
            return $"{s.result} {target} {s.totalSize / (1024f * 1024f):F1} MB in {s.totalTime.TotalSeconds:F0} s, errors {s.totalErrors} -> {path}";
        }
    }
}
