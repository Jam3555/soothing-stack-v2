using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SoothingStack.EditorTools
{
    /// <summary>
    /// Player builds. Output goes to Builds/ (git-ignored).
    /// Batch: Unity.exe -batchmode -quit -projectPath . -executeMethod SoothingStack.EditorTools.BuildScript.BuildWindows
    /// </summary>
    public static class BuildScript
    {
        public const string WindowsExe = "Builds/Windows/SoothingStack.exe";
        public const string AndroidApk = "Builds/Android/SoothingStack-greybox.apk";

        [MenuItem("Soothing Stack/Build Windows (test)")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, WindowsExe, BuildOptions.None);

        [MenuItem("Soothing Stack/Build Android APK (dev)")]
        public static void BuildAndroid() => Build(BuildTarget.Android, AndroidApk, BuildOptions.Development);

        static void Build(BuildTarget target, string path, BuildOptions options)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                GreyboxSceneBuilder.Build();
                scenes = new[] { GreyboxSceneBuilder.ScenePath };
            }

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = target,
                options = options
            });

            var summary = report.summary;
            Debug.Log($"[BuildScript] {target} {summary.result}: {path} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalErrors} errors)");
            if (Application.isBatchMode && summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
