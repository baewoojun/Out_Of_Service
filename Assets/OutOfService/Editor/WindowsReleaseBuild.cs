using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

internal static class WindowsReleaseBuild
{
    [MenuItem("Out Of Service/Build/Compressed Windows Player")]
    static void BuildFromMenu()
    {
        var path = EditorUtility.SaveFilePanel("Build Windows player", "Builds", "Out Of Service", "exe");
        if (!string.IsNullOrEmpty(path)) BuildAt(path);
    }

    public static void BuildFromCommandLine()
    {
        var path = Environment.GetEnvironmentVariable("OUTOFSERVICE_RELEASE_EXE");
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Set OUTOFSERVICE_RELEASE_EXE to the Windows player output path.");
        BuildAt(path);
    }

    internal static BuildReport BuildAt(string path)
    {
        var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (scenes.Length == 0 || Path.GetFileNameWithoutExtension(scenes[0]) != OutOfService.GameFlow.TitleScene)
            throw new InvalidOperationException("The title scene must be first in the enabled build scenes.");

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = path,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.CompressWithLz4HC | BuildOptions.DetailedBuildReport
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Windows build ended with {report.summary.result}.");

        Debug.Log($"Compressed Windows player built with {scenes.Length} scenes, {report.summary.totalSize:N0} bytes.");
        return report;
    }
}
