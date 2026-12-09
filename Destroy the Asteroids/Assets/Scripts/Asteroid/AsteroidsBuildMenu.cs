#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

internal static class AsteroidsBuildMenu
{
    private const string DemoDefine = "DESTROY_ASTEROIDS_DEMO";

    [MenuItem("Destroy the Asteroids/Build Full Game")]
    private static void BuildFullGame() => Build(false);

    [MenuItem("Destroy the Asteroids/Build Demo")]
    private static void BuildDemo() => Build(true);

    private static void Build(bool demo)
    {
        BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
        if (target != BuildTarget.StandaloneWindows64 && target != BuildTarget.Android)
        {
            EditorUtility.DisplayDialog("Build", "Switch the active platform to Windows 64-bit or Android first.", "OK");
            return;
        }

        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();
        if (scenes.Length == 0 || scenes[0] != "Assets/Cena/Inicio.unity")
            throw new BuildFailedException("Assets/Cena/Inicio.unity must be the first enabled scene.");

        string name = demo ? "Destroy the Asteroids Demo" : "Destroy the Asteroids";
        string extension = target == BuildTarget.Android
            ? (EditorUserBuildSettings.buildAppBundle ? "aab" : "apk")
            : "exe";
        string path = EditorUtility.SaveFilePanel("Build " + name, "", name, extension);
        if (string.IsNullOrEmpty(path)) return;

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            target = target,
            targetGroup = BuildPipeline.GetBuildTargetGroup(target),
            locationPathName = path,
            extraScriptingDefines = demo ? new[] { DemoDefine } : Array.Empty<string>()
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Build ended with " + report.summary.result + ".");
        Debug.Log("Build saved to " + report.summary.outputPath);
    }
}
#endif
