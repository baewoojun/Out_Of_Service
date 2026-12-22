// ReleaseBuild.cs — 배포용 빌드 (Tools > OUT OF SERVICE > 배포용 빌드).
//
// 왜: 그냥 빌드하면 한 판이 6.4GB 나온다. 대부분이 롯데월드 텍스처(4096 짜리 900장 남짓)와 마트 합친 메시다.
//     이 메뉴는 빌드하는 동안에만 텍스처 최대 크기를 낮춰서(원본 에셋·임포트 설정은 그대로) 용량을 줄인다.
//     처음 한 번은 텍스처를 다시 굽느라 오래 걸리고, 그 뒤로는 캐시가 있어 빠르다.
//   - 씬: Build Settings 에 켜져 있는 씬 그대로
//   - 결과: Builds/Builds/OutOfService_<월일_시분>/OutOfService.exe, 끝나면 용량을 콘솔에 찍는다
//   - "..._BackUpThisFolder_ButDontShipItWithYourGame" 폴더는 배포하지 말 것 (디버그 기호용)
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OutOfService.EditorTools
{
    static class ReleaseBuild
    {
        const string Menu = "Tools/OUT OF SERVICE/";
        // 빌드에서만 쓰는 텍스처 최대 크기. 0 이면 줄이지 않음 (원본 설정 그대로)
        const int MaxTextureSize = 2048;

        [MenuItem(Menu + "배포용 빌드 (텍스처 2048)", false, 100)]
        static void BuildRelease() => Build(MaxTextureSize);

        [MenuItem(Menu + "배포용 빌드 (원본 텍스처)", false, 101)]
        static void BuildFull() => Build(0);

        // batchmode: Unity.exe -batchmode -quit -projectPath . -executeMethod OutOfService.EditorTools.ReleaseBuild.BuildBatch
        public static void BuildBatch()
        {
            bool ok = Build(MaxTextureSize);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build(int maxTexture)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToArray();
            if (scenes.Length == 0) { Debug.LogError("[ReleaseBuild] Build Settings 에 켜진 씬이 없습니다."); return false; }

            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Builds"));
            string folder = Path.Combine(root, "OutOfService_" + DateTime.Now.ToString("MMdd_HHmm"));
            Directory.CreateDirectory(folder);

            int oldMax = EditorUserBuildSettings.overrideMaxTextureSize;
            try
            {
                EditorUserBuildSettings.overrideMaxTextureSize = maxTexture;
                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = Path.Combine(folder, "OutOfService.exe"),
                    target = BuildTarget.StandaloneWindows64,
                    // 데이터를 LZ4HC 로 압축한다: 설치 용량이 절반 아래로 준다(12-08 빌드 6.8 GB 의 zip 이 2.7 GB). 화면·메모리는 그대로
                    options = BuildOptions.CompressWithLz4HC,
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError($"[ReleaseBuild] 빌드 실패: {report.summary.result}, 오류 {report.summary.totalErrors}개");
                    return false;
                }
                long bytes = new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories)
                    .Where(f => !f.FullName.Contains("_BackUpThisFolder_ButDontShipItWithYourGame")).Sum(f => f.Length);
                Debug.Log($"[ReleaseBuild] 완료: {folder}\n  배포 용량 {bytes / (1024f * 1024f * 1024f):0.00} GB (텍스처 최대 {(maxTexture > 0 ? maxTexture.ToString() : "원본")}), 걸린 시간 {report.summary.totalTime:hh\\:mm\\:ss}");
                if (!Application.isBatchMode) EditorUtility.RevealInFinder(options.locationPathName);
                return true;
            }
            finally
            {
                EditorUserBuildSettings.overrideMaxTextureSize = oldMax;   // 에디터 화면 텍스처는 원래대로
            }
        }
    }
}
