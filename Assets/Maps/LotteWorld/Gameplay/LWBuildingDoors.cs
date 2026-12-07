// LWBuildingDoors.cs — 롯데월드 건물 문을 [E] 로 여닫을 수 있게 한다.
//
// 어드벤처의 건물 프리팹(반목조 식당, 지중해 카페, 둥근 탑 기념품점, 타운하우스, 성 상가)은 문짝이
// Door_L · Door_R · Door_Main · Door_Shop1… 이라는 이름의 빈 오브젝트(피벗 = 경첩) 아래에 따로 들어 있다.
// 씬 파일은 건드리지 않고, 씬이 열릴 때 그 피벗에 마트와 같은 여닫이문(MarketSwingDoor)을 붙인다.
// 그러면 플레이어가 문을 보고 [E] 를 누르면 열리고 닫힌다 (소리·소음도 마트 문과 같다).
//   - 문짝 아래에 충돌체가 있는 것만 문으로 본다 (없으면 [E] 가 닿지 않는다).
//   - 숨는 캐비닛(HideProp)의 문짝은 숨기 기능이 직접 움직이므로 건드리지 않는다.
using OutOfService;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LotteWorld.Gameplay
{
    public static class LWBuildingDoors
    {
        /// <summary>열리는 각도 (도). 음수 = 건물 안쪽으로 열린다 (문짝은 경첩에서 +X 쪽으로 뻗어 있다).</summary>
        public const float OpenAngle = -95f;
        public const float Speed = 150f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!scene.name.StartsWith("Map3_")) return;
            int count = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!t.name.StartsWith("Door_")) continue;
                    if (t.GetComponent<Renderer>() != null) continue;                    // 문짝 메시 자체가 아니라 그 위의 피벗만
                    if (t.GetComponent<MarketSwingDoor>() != null) continue;
                    if (t.GetComponentInChildren<Collider>(true) == null) continue;
                    if (t.GetComponentInParent<HideSpot>(true) != null || UnderHideProp(t)) continue;
                    var door = t.gameObject.AddComponent<MarketSwingDoor>();
                    door.openAngle = OpenAngle;
                    door.speed = Speed;
                    count++;
                }
            if (count > 0) Debug.Log("[LWBuildingDoors] " + scene.name + ": 여닫을 수 있는 건물 문 " + count + "개");
        }

        static bool UnderHideProp(Transform t)
        {
            for (Transform p = t.parent; p != null; p = p.parent)
                if (p.name.StartsWith("HideProp")) return true;
            return false;
        }
    }
}
