using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TurboCrash.EditorTools
{
    public static partial class TurboCrashBuilder
    {
        static readonly string[] BuildScenes = { MenuScenePath, LevelScenePath, ResultsScenePath };

        static void SetupBuildSettings()
        {
            var list = new EditorBuildSettingsScene[BuildScenes.Length];
            for (int i = 0; i < BuildScenes.Length; i++) list[i] = new EditorBuildSettingsScene(BuildScenes[i], true);
            EditorBuildSettings.scenes = list;
        }

        [MenuItem("Turbo Crash/3. Compilar Build Windows (.exe)", priority = 3)]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Build/Windows/TurboCrashOverdrive.exe");

        [MenuItem("Turbo Crash/3b. Compilar Build WebGL", priority = 4)]
        public static void BuildWebGL() => Build(BuildTarget.WebGL, "Build/WebGL");

        static void Build(BuildTarget target, string location)
        {
            if (!File.Exists(LevelScenePath)) GenerateAll();
            SetupBuildSettings();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(location)) ?? "Build");
            var options = new BuildPlayerOptions
            {
                scenes = BuildScenes,
                locationPathName = location,
                target = target,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            string msg = report.summary.result == BuildResult.Succeeded
                ? $"Build completada: {Path.GetFullPath(location)}\nTamaño: {report.summary.totalSize / (1024 * 1024)} MB"
                : $"La build ha fallado ({report.summary.result}). Revisa la consola.";
            Debug.Log("[TurboCrash] " + msg);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Turbo Crash", msg, "OK");
            if (report.summary.result == BuildResult.Succeeded && !Application.isBatchMode) EditorUtility.RevealInFinder(location);
        }

        /// <summary>Para línea de comandos: Unity -batchmode -quit -projectPath . -executeMethod TurboCrash.EditorTools.TurboCrashBuilder.CommandLineBuild</summary>
        public static void CommandLineBuild()
        {
            GenerateAll();
            BuildWindows();
        }
    }
}
