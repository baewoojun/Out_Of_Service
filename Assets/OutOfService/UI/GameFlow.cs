using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OutOfService
{
    // 타이틀 → 마트 → 롯데월드 → 재시작 / 타이틀 복귀 / 종료를 한곳에서 처리한다.
    // 씬 이름을 바꾸면 여기 상수와 표만 고치면 된다.
    public static class GameFlow
    {
        public const string TitleScene = "Title";
        public const string FirstLevelScene = "MarketPrototype_v7";
        public const string LotteWorldScene = "Map3_LotteWorld";

        // 맵 순서: 이 맵에서 탈출하면 다음 맵으로 (없으면 마지막 맵 → 탈출 화면에서 끝)
        static readonly Dictionary<string, string> Next = new Dictionary<string, string>
        {
            { FirstLevelScene, LotteWorldScene },
        };

        // 같이 여는 씬: 롯데월드 실내(어드벤처)는 야외(매직아일랜드) 씬과 한 판이라 함께 연다
        static readonly Dictionary<string, string[]> Companions = new Dictionary<string, string[]>
        {
            { LotteWorldScene, new[] { "Map3_MagicIsland" } },
        };

        public static bool HasTitle => Application.CanStreamedLevelBeLoaded(TitleScene);

        public static string NextLevelName => Next.TryGetValue(SceneManager.GetActiveScene().name, out var n) ? n : null;
        public static bool HasNextLevel => NextLevelName != null && CanLoad(NextLevelName);

        public static void StartGame() => Load(FirstLevelScene);
        internal static bool PrepareMarketContinue() => MarketCheckpoint.ContinueFrom(MarketCheckpoint.SaveFile);
        public static void ToTitle() => Load(TitleScene);
        public static void Restart() => Load(SceneManager.GetActiveScene().path);
        public static void NextLevel() { if (HasNextLevel) Load(NextLevelName); }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static void Load(string scene)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (LoadingScreen.Busy) return;   // 이미 맵을 여는 중
            if (MarketSettings.IsOpen) MarketSettings.Instance.Close();
            string name = Path.GetFileNameWithoutExtension(scene);
            Companions.TryGetValue(name, out var extra);

            // 맵은 로딩 화면(로딩률 표시)을 띄우고 연다. 타이틀은 가볍고 스스로 밝아지므로 바로 연다.
            if (name != TitleScene) { LoadingScreen.Run(scene, extra); return; }

            LoadOne(scene, LoadSceneMode.Single);
            if (extra != null)
                foreach (var c in extra) LoadOne(c, LoadSceneMode.Additive);
        }

        // 로딩 화면용: 진행 값을 읽을 수 있게 씬을 비동기로 연다.
        internal static AsyncOperation LoadOneAsync(string scene, LoadSceneMode mode)
        {
#if UNITY_EDITOR
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                string path = scene.EndsWith(".unity") ? scene : FindScenePath(scene);
                if (!string.IsNullOrEmpty(path))
                    return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(mode));
            }
#endif
            return SceneManager.LoadSceneAsync(scene, mode);
        }

        static bool CanLoad(string scene)
        {
            if (Application.CanStreamedLevelBeLoaded(scene)) return true;
#if UNITY_EDITOR
            return !string.IsNullOrEmpty(scene.EndsWith(".unity") ? scene : FindScenePath(scene));
#else
            return false;
#endif
        }

        static void LoadOne(string scene, LoadSceneMode mode)
        {
#if UNITY_EDITOR
            // 빌드 목록에 없는 씬도 에디터 플레이 중에는 열 수 있게 한다.
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                string path = scene.EndsWith(".unity") ? scene : FindScenePath(scene);
                if (!string.IsNullOrEmpty(path))
                {
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(mode));
                    return;
                }
            }
#endif
            SceneManager.LoadScene(scene, mode);
        }

#if UNITY_EDITOR
        static string FindScenePath(string name)
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets(name + " t:Scene"))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return path;
            }
            return null;
        }
#endif
    }
}
