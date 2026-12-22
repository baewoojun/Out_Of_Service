using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class ClosingPlayerBuild
{
    // Dedicated Windows review player. Never regenerate or save the user's scenes.
    public static void Run()=>Build(false);
    public static void RunGame()=>Build(true);
    static void Build(bool complete)
    {
        string dir=complete?"Builds/HomewayFinal":"Builds/HomewayProfile";
        var scenes=complete? EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray():
            new[]{"Assets/Scenes/MarketPrototype_v7.unity"};
        if(complete && !scenes.Select(s=>Path.GetFileNameWithoutExtension(s)).SequenceEqual(
            new[]{"Title","MarketPrototype_v7","Map3_LotteWorld","Map3_MagicIsland"}))
            throw new InvalidOperationException("Unexpected enabled scenes. Check the player sequence.");
        Debug.Log("HOMEWAY Scenes "+string.Join(", ",scenes));
        Directory.CreateDirectory(dir);
        bool previous=PlayerSettings.enableFrameTimingStats;
        // This flag is scoped to the produced Windows player. Never switch
        // APIs on a running interactive editor or persist an order for the project.
        bool stable=complete && Application.isBatchMode &&
            Environment.GetCommandLineArgs().Contains("-preferD3D11");
        const BuildTarget win=BuildTarget.StandaloneWindows64;
        bool automatic=PlayerSettings.GetUseDefaultGraphicsAPIs(win);
        var apis=PlayerSettings.GetGraphicsAPIs(win);
        try {
            PlayerSettings.enableFrameTimingStats=!Environment.GetCommandLineArgs().Contains("-nativeTiming");
            if(stable){
                PlayerSettings.SetUseDefaultGraphicsAPIs(win,false);
                PlayerSettings.SetGraphicsAPIs(win,new[]{GraphicsDeviceType.Direct3D11,GraphicsDeviceType.Direct3D12});
                Debug.Log("HOMEWAY Windows player prefers Direct3D11, Direct3D12 selectable");
            }
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=scenes,
                locationPathName=dir+(complete?"/OutOfService.exe":"/Homeway.exe"),
                target=BuildTarget.StandaloneWindows64,
                options=complete && Environment.GetCommandLineArgs().Contains("-homewayScriptsOnly")
                    ? BuildOptions.BuildScriptsOnly : BuildOptions.None,
                extraScriptingDefines=new[]{"HOMEWAY_PROFILE"}
            });
            var summary=report.summary;
            Debug.Log($"HOMEWAY Windows {summary.result} {summary.totalTime.TotalSeconds:F1}s {summary.totalSize} bytes");
            if(summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Windows review build "+summary.result);
        } finally {
            PlayerSettings.enableFrameTimingStats=previous;
            if(stable){
                PlayerSettings.SetGraphicsAPIs(win,apis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(win,automatic);
            }
        }
    }
}
