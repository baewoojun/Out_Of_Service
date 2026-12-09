// LWBuildingDoors.cs — 롯데월드 건물 문을 [E] 로 여닫을 수 있게 한다.
//
// 어드벤처의 건물 프리팹(반목조 식당, 지중해 카페, 둥근 탑 기념품점, 타운하우스, 성 상가)은 문짝이
// Door_L · Door_R · Door_Main · Door_Shop1… 이라는 이름의 빈 오브젝트(피벗 = 경첩) 아래에 따로 들어 있다.
// 씬 파일은 건드리지 않고, 씬이 열릴 때 그 피벗에 마트와 같은 여닫이문(MarketSwingDoor)을 붙인다.
// 그러면 플레이어가 문을 보고 [E] 를 누르면 열리고 닫힌다 (소리는 롯데월드 문 녹음, 소음 판정은 마트 문과 같다).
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
                    door.awayFromPlayer = true;   // 앞에서 열면 뒤로, 뒤에서 열면 앞으로
                    door.worldUpHinge = true;     // 피벗이 FBX 처럼 누워 있어도 세로 축으로 돈다
                    SetSound(door, t);
                    count++;
                }
            count += HingeMeshDoors(scene);
            if (count > 0) Debug.Log("[LWBuildingDoors] " + scene.name + ": 여닫을 수 있는 건물 문 " + count + "개");
        }

        // 매직아일랜드처럼 피벗 없이 문짝 메시(Door_xxx)만 있는 문: 경첩 자리에 피벗을 새로 만들어 그 아래로 옮기고 여닫이문을 붙인다.
        //   경첩 = 문짝 가로 방향의 한쪽 끝 바닥 (양문이면 짝 문에서 먼 바깥쪽 끝). 충돌체가 없으면 상자 충돌체를 붙인다.
        static int HingeMeshDoors(Scene scene)
        {
            var list = new System.Collections.Generic.List<Transform>();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!t.name.StartsWith("Door_") || t.name.Contains("__")) continue;      // 캐비닛 문짝(Door_L__Teal 등) 제외
                    if (t.GetComponent<Renderer>() == null) continue;
                    var mf = t.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                    if (t.GetComponentInParent<MarketSwingDoor>(true) != null) continue;
                    if (t.parent != null && t.parent.name.StartsWith("Door_")) continue;     // 이미 피벗 아래 있는 문짝
                    if (t.GetComponentInParent<HideSpot>(true) != null || UnderHideProp(t)) continue;
                    list.Add(t);
                }
            int n = 0;
            foreach (var t in list) if (Hinge(t, list)) n++;
            return n;
        }

        static bool Hinge(Transform t, System.Collections.Generic.List<Transform> all)
        {
            var b = t.GetComponent<MeshFilter>().sharedMesh.bounds;
            Vector3[] ax = { t.right, t.up, t.forward };
            float[] size = { b.size.x * Mathf.Abs(t.lossyScale.x), b.size.y * Mathf.Abs(t.lossyScale.y), b.size.z * Mathf.Abs(t.lossyScale.z) };
            int up = 0; for (int i = 1; i < 3; i++) if (Mathf.Abs(Vector3.Dot(ax[i], Vector3.up)) > Mathf.Abs(Vector3.Dot(ax[up], Vector3.up))) up = i;
            int a = (up + 1) % 3, c = (up + 2) % 3;
            int wide = size[a] >= size[c] ? a : c, thin = wide == a ? c : a;
            if (size[wide] < 0.4f || size[up] < 1.2f || size[wide] > 4f) return false;   // 문 크기가 아니면 건드리지 않음

            Vector3 center = t.TransformPoint(b.center);
            Vector3 wideDir = ax[wide]; wideDir.y = 0f; if (wideDir.sqrMagnitude < 1e-4f) return false; wideDir.Normalize();
            float half = size[wide] * 0.5f;
            // 양문이면 짝 문(이름 앞부분이 같고 4m 안)에서 먼 쪽 끝을 경첩으로
            float side = -1f;
            string stem = t.name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', 'L', 'R', '_');
            foreach (var o in all)
            {
                if (o == t || !o.name.StartsWith(stem) || (o.position - t.position).sqrMagnitude > 16f) continue;
                Vector3 oc = o.GetComponent<Renderer>().bounds.center;
                side = Vector3.Dot(oc - center, wideDir) > 0f ? -1f : 1f;
                break;
            }
            float bottom = t.GetComponent<Renderer>().bounds.min.y;
            Vector3 hingePos = center + wideDir * half * side; hingePos.y = bottom;
            Vector3 face = ax[thin]; face.y = 0f; if (face.sqrMagnitude < 1e-4f) face = Vector3.Cross(Vector3.up, wideDir);

            var pivot = new GameObject("Door_" + t.name.Substring(5) + "_Hinge").transform;
            pivot.SetParent(t.parent, false);
            pivot.SetPositionAndRotation(hingePos, Quaternion.LookRotation(face.normalized, Vector3.up));
            t.SetParent(pivot, true);
            if (t.GetComponent<Collider>() == null)
            {
                var box = t.gameObject.AddComponent<BoxCollider>();
                box.center = b.center; box.size = b.size;
            }
            var door = pivot.gameObject.AddComponent<MarketSwingDoor>();
            door.openAngle = OpenAngle;
            door.speed = Speed;
            door.awayFromPlayer = true;
            door.worldUpHinge = true;
            SetSound(door, pivot);
            return true;
        }

        // 여닫는 소리 = 녹음. 일반 문: Resources/LotteWorldSfx/lw_bldg_door_open · _close
        //   스폰 성문(서쪽 성 큰 양문): lw_door_open · lw_door_close (시작할 때 LWStartGate 가 여는 소리와 같은 녹음)
        static AudioClip openClip, closeClip, gateOpen, gateClose;
        static void SetSound(MarketSwingDoor door, Transform t)
        {
            if (IsSpawnGate(t))
            {
                if (!gateOpen) gateOpen = Resources.Load<AudioClip>("LotteWorldSfx/lw_door_open");
                if (!gateClose) gateClose = Resources.Load<AudioClip>("LotteWorldSfx/lw_door_close");
                door.openClip = gateOpen;
                door.closeClip = gateClose;
                return;
            }
            if (!openClip) openClip = Resources.Load<AudioClip>("LotteWorldSfx/lw_bldg_door_open");
            if (!closeClip) closeClip = Resources.Load<AudioClip>("LotteWorldSfx/lw_bldg_door_close");
            door.openClip = openClip;
            door.closeClip = closeClip;
        }

        static bool IsSpawnGate(Transform t)
        {
            if (t.name != "Door_GateL" && t.name != "Door_GateR") return false;
            for (Transform p = t.parent; p != null; p = p.parent)
                if (p.name.StartsWith("Bld_NWCastleHalls")) return true;
            return false;
        }

        static bool UnderHideProp(Transform t)
        {
            for (Transform p = t.parent; p != null; p = p.parent)
                if (p.name.StartsWith("HideProp")) return true;
            return false;
        }
    }
}
