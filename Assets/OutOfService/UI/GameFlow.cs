using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OutOfService
{
    // 타이틀 → 마트 → 롯데월드 → 대학교 → 재시작 / 타이틀 복귀 / 종료를 한곳에서 처리한다.
    // 씬 이름을 바꾸면 여기 상수와 표만 고치면 된다.
    public static class GameFlow
    {
        public const string TitleScene = "Title";
        public const string FirstLevelScene = "MarketPrototype_v7";
        public const string LotteWorldScene = "Map3_LotteWorld";
        internal const string MagicIslandScene = "Map3_MagicIsland";
        public const string UniversityScene = "Map4_University";

        static LoadingScreen transition;
        internal static bool IsLoading => transition;

        // 맵 순서: 이 맵에서 탈출하면 다음 맵으로 (없으면 마지막 맵 → 탈출 화면에서 끝)
        static readonly Dictionary<string, string> Next = new Dictionary<string, string>
        {
            { FirstLevelScene, LotteWorldScene },
            { LotteWorldScene, UniversityScene },
        };

        // 같이 여는 씬: 롯데월드 실내(어드벤처)는 야외(매직아일랜드) 씬과 한 판이라 함께 연다
        static readonly Dictionary<string, string[]> Companions = new Dictionary<string, string[]>
        {
            { LotteWorldScene, new[] { MagicIslandScene } },
        };

        public static bool HasTitle => Application.CanStreamedLevelBeLoaded(TitleScene);

        public static string NextLevelName => Next.TryGetValue(SceneManager.GetActiveScene().name, out var n) ? n : null;
        public static bool HasNextLevel => NextLevelName != null && CanLoad(NextLevelName);
        /// <summary>지금 맵이 게임의 마지막 맵인지 (대학교. 대학교 씬이 없는 빌드에서는 롯데월드). 여기서 탈출하면 최종 엔딩.</summary>
        public static bool IsFinalLevel => SceneManager.GetActiveScene().name == UniversityScene
            || (SceneManager.GetActiveScene().name == LotteWorldScene && !HasNextLevel);

        // 시연용 스위치: true 면 마트에서 죽었을 때 사망 화면 없이 바로 롯데월드로 넘어간다. 시연이 끝나서 꺼 둠 (죽으면 사망 화면 → 다시 시작).
        public static bool DemoMartDeathGoesToLotteWorld = false;
        /// <summary>시연 모드에서 마트 사망이면 롯데월드를 열고 true</summary>
        internal static bool TryDemoSkipMartDeath()
        {
            if (!DemoMartDeathGoesToLotteWorld || SceneManager.GetActiveScene().name != FirstLevelScene || !CanLoad(LotteWorldScene)) return false;
            Debug.Log("[GameFlow] 시연 모드: 마트 사망 → 롯데월드로 이동");
            Load(LotteWorldScene);
            return true;
        }

        // 이번 판을 시작한 시각 (엔딩의 총 플레이 시간). 이어하기면 이어한 시각부터.
        static float runStartedAt = -1f;
        public static float RunSeconds => runStartedAt < 0f ? 0f : Time.unscaledTime - runStartedAt;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRun() { runStartedAt = -1f; transition = null; }

        public static void StartGame() { runStartedAt = Time.unscaledTime; MarketCheckpoint.BeginRun(); Load(FirstLevelScene); }
        internal static bool PrepareMarketContinue() => MarketCheckpoint.ContinueFrom(MarketCheckpoint.SaveFile);
        public static void ToTitle() { HomewayRoom.Shutdown(); Load(TitleScene); }
        public static void Restart()
        {
            if (IsLoading) return;
            // 롯데월드에서 죽으면 주운 퓨즈는 남긴 채 성문부터 다시 (LWCheckpoint)
            if (SceneManager.GetActiveScene().name == LotteWorldScene) LotteWorld.Gameplay.LWCheckpoint.PrepareContinue();
            // 대학교에서 죽으면 주운 퓨즈는 남긴 채 마지막으로 주운 퓨즈 방 앞에서 다시 (UniCheckpoint)
            else if (SceneManager.GetActiveScene().name == UniversityScene) Hanul.UniCheckpoint.PrepareContinue();
            // 마트에서 죽었으면 이번 판에 주운 퓨즈를 되살린다. 일시정지 메뉴의 다시 시작은 처음부터 (MarketCheckpoint)
            else if (SceneManager.GetActiveScene().name == FirstLevelScene)
            {
                if (MarketGame.Instance && MarketGame.Instance.failed) MarketCheckpoint.PrepareRetry();
                MarketCheckpoint.BeginRun();
            }
            Load(SceneManager.GetActiveScene().path);
        }

        public static void ContinueLotteWorld()
        {
            LotteWorld.Gameplay.LWCheckpoint.PrepareContinue();
            runStartedAt = Time.unscaledTime;
            Load(LotteWorldScene);
        }
        public static void ContinueUniversity()
        {
            Hanul.UniCheckpoint.PrepareContinue();
            runStartedAt = Time.unscaledTime;
            Load(UniversityScene);
        }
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
            if (IsLoading) return;
            if (!CanLoad(scene))
            {
                Debug.LogError($"[GameFlow] Scene is unavailable: {scene}");
                return;
            }

            string name = Path.GetFileNameWithoutExtension(scene);
            Companions.TryGetValue(name, out var extra);
            if (extra != null)
                foreach (string companion in extra)
                    if (!CanLoad(companion))
                    {
                        Debug.LogError($"[GameFlow] Companion scene is unavailable: {companion}");
                        return;
                    }

            if (MarketSettings.IsOpen) MarketSettings.Instance.Close();
            Time.timeScale = 0f;
            AudioListener.pause = false;
            transition = LoadingScreen.Create(name);
            Object.DontDestroyOnLoad(transition.gameObject);
            transition.StartCoroutine(LoadScenes(transition, scene, name == FirstLevelScene, extra));
        }

        static IEnumerator LoadScenes(LoadingScreen screen, string main, bool prepareMarket, string[] companions)
        {
            try
            {
                // Let the cover render before starting the first scene load.
                yield return null;
                int count = 1 + (companions?.Length ?? 0);
                // On the market map, reserve the last part of the bar for render preparation.
                float sceneShare = prepareMarket ? .8f : .99f;
                for (int index = 0; index < count; index++)
                {
                    string scene = index == 0 ? main : companions[index - 1];
                    var mode = index == 0 ? LoadSceneMode.Single : LoadSceneMode.Additive;
                    string status = scene == MagicIslandScene ? GameNames.Outdoor + " 불러오는 중" : "구역 불러오는 중";
                    var operation = LoadOne(scene, mode);
                    if (operation == null) yield break;

                    while (!operation.isDone)
                    {
                        float current = Mathf.Clamp01(operation.progress / .9f) * .99f;
                        screen.SetProgress(sceneShare * (index + current) / count, status);
                        yield return null;
                    }
                    screen.SetProgress(sceneShare * (index + 1) / count, status);
                }

                // Give the destination scene a frame to start before revealing it.
                yield return null;
                while (!MarketRenderPreparation.IsReady)
                {
                    screen.SetProgress(Mathf.Lerp(sceneShare, .99f, MarketRenderPreparation.Progress), MarketRenderPreparation.ProgressMessage);
                    yield return null;
                }
                yield return screen.Reveal();
            }
            finally
            {
                Time.timeScale = 1f;
                transition = null;
                Object.Destroy(screen.gameObject);
            }
        }

        static bool CanLoad(string scene)
        {
            if (string.IsNullOrEmpty(scene)) return false;
            if (Application.CanStreamedLevelBeLoaded(scene)) return true;
#if UNITY_EDITOR
            return scene.EndsWith(".unity")
                ? UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(scene) != null
                : FindScenePath(scene) != null;
#else
            return false;
#endif
        }

        static AsyncOperation LoadOne(string scene, LoadSceneMode mode)
        {
#if UNITY_EDITOR
            // 빌드 목록에 없는 씬도 에디터 플레이 중에는 열 수 있게 한다.
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                string path = scene.EndsWith(".unity") ? scene : FindScenePath(scene);
                return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(mode));
            }
#endif
            return SceneManager.LoadSceneAsync(scene, mode);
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
