// MarketAjummaBooth.cs — 마트 1층 신선식품 구역에 시식 코너 아줌마(AjummaSamplingBooth)를 자동으로 놓는다.
//
// 마트 씬(MarketPrototype_v7.unity)은 여러 사람이 자주 고치는 큰 파일이라 씬에 직접 넣지 않고,
// 씬이 열릴 때 아래 자리에 프리팹을 만들어 넣는다. 자리를 바꾸려면 Spot 과 Yaw 만 고치면 된다.
//   - 씬에 이미 시식 아줌마(AjummaSampler)가 놓여 있으면 아무것도 하지 않는다 (직접 놓은 것을 우선).
//   - 프리팹은 Resources/Market/AjummaSamplingBooth_Market (원본 AjummaSamplingBooth 의 변형 프리팹).
using BunnyMonsterKit;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OutOfService
{
    public static class MarketAjummaBooth
    {
        public const string ResourcePath = "Market/AjummaSamplingBooth_Market";

        // 1층 신선식품 구역 한가운데, 과일 진열대 앞. 손님 쪽(시식대 앞)이 남쪽(정문 쪽)을 본다.
        static readonly Vector3 Spot = new Vector3(-31f, 0f, -4f);
        const float Yaw = 180f;
        /// <summary>true 면 마트 2층을 돌아다니는 아줌마 모습의 괴물을 끈다 (다시 살리려면 false)</summary>
        const bool RemoveRoamingAjumma = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != GameFlow.FirstLevelScene) return;

            // 2층을 돌아다니던 아줌마 모습의 괴물(예전 마네킹 자리, MarketThreat + MarketAjummaVisual)은 뺀다.
            // 시식 코너 아줌마와 얼굴이 같아서 둘이 같이 나오면 어색하다. 씬 파일은 그대로 두고 꺼 두기만 한다.
            if (RemoveRoamingAjumma)
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var visual in root.GetComponentsInChildren<MarketAjummaVisual>(true))
                    {
                        if (!visual.gameObject.activeSelf) continue;
                        visual.gameObject.SetActive(false);
                        Debug.Log("[MarketAjummaBooth] 돌아다니는 아줌마 괴물을 껐다: " + visual.name);
                    }

            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<AjummaSampler>(true) != null) return;

            var prefab = Resources.Load<GameObject>(ResourcePath);
            if (prefab == null) { Debug.LogWarning("[MarketAjummaBooth] 프리팹 없음: Resources/" + ResourcePath); return; }

            // 바닥 높이에 맞춘다 (플레이어·1인칭 팔 레이어는 빼고 쏜다)
            Vector3 pos = Spot;
            int mask = ~(LayerMask.GetMask("Player", "FirstPerson", "Ignore Raycast"));
            if (Physics.Raycast(Spot + Vector3.up * 1.6f, Vector3.down, out RaycastHit hit, 3f, mask, QueryTriggerInteraction.Ignore))
                pos.y = hit.point.y;

            var booth = Object.Instantiate(prefab, pos, Quaternion.Euler(0f, Yaw, 0f));
            booth.name = "AjummaSamplingBooth (자동 배치)";
            SceneManager.MoveGameObjectToScene(booth, scene);
            Debug.Log("[MarketAjummaBooth] 시식 코너 배치: " + pos.ToString("0.0"));
        }
    }
}
