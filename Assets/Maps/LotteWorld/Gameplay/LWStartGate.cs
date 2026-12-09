// LWStartGate.cs — 롯데월드 시작 연출: 서쪽 성(Bld_NWCastleHalls)의 큰 양문이 열리면서 시작
//   플레이어는 성 가운데 홀 안(문 뒤)에서 시작하고, 잠깐 뒤 문 두 짝이 공원 쪽(바깥)으로 천천히 열림
//   문짝은 이름으로 찾음 (Door_GateL / Door_GateR, 원점 = 경첩). 문짝의 콜라이더는 같이 돌아가서 다 열리기 전엔 막고 있음
// 씬에 따로 안 붙여도 LWGame 이 시작할 때 붙여 줌. 값을 바꾸고 싶으면 LW_Gameplay/Game 에 직접 붙이고 고치면 됨.
using System.Collections;
using UnityEngine;

namespace LotteWorld.Gameplay
{
    [DisallowMultipleComponent]
    public class LWStartGate : MonoBehaviour
    {
        public string buildingName = "Bld_NWCastleHalls";
        public string[] leafNames = { "Door_GateL", "Door_GateR" };
        [Tooltip("시작하고 문이 움직이기까지 (초)")] public float delay = 1.5f;
        [Tooltip("다 열리는 데 걸리는 시간 (초)")] public float openSeconds = 5f;
        [Tooltip("문짝이 열리는 각도")] public float openAngle = 100f;
        [Tooltip("문 열리는 소리. 비워 두면 Resources/LotteWorldSfx/lw_door_open 을 씀 (그것도 없으면 조용히 열림)")] public AudioClip openClip;
        [Range(0f, 1f)] public float volume = 0.9f;

        public bool IsOpen { get; private set; }

        IEnumerator Start()
        {
            var building = GameObject.Find(buildingName);
            if (building == null) { Debug.LogWarning("[LWStartGate] " + buildingName + " 이 없음 → 문 연출 건너뜀"); yield break; }

            var leaves = new Transform[leafNames.Length];
            Vector3 mid = Vector3.zero; int found = 0;
            foreach (var t in building.GetComponentsInChildren<Transform>(true))
                for (int i = 0; i < leafNames.Length; i++)
                    if (leaves[i] == null && t.name == leafNames[i]) { leaves[i] = t; mid += t.position; found++; }
            if (found == 0) { Debug.LogWarning("[LWStartGate] 문짝을 못 찾음 → 문 연출 건너뜀"); yield break; }
            mid /= found;

            // 바깥 방향 = 건물 가운데에서 문 쪽 (수평)
            Vector3 outward = mid - building.transform.position; outward.y = 0f;
            outward = outward.sqrMagnitude > 0.01f ? outward.normalized : building.transform.forward;

            // 문짝마다 바깥으로 열리는 회전 방향 (경첩 → 문짝 가운데 벡터를 돌려 봐서 바깥을 향하는 쪽)
            var signs = new float[leaves.Length];
            for (int i = 0; i < leaves.Length; i++)
            {
                if (leaves[i] == null) continue;
                var rends = leaves[i].GetComponentsInChildren<Renderer>();
                Vector3 c = leaves[i].position;
                if (rends.Length > 0) { var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds); c = b.center; }
                Vector3 arm = c - leaves[i].position; arm.y = 0f;
                signs[i] = Vector3.Dot(Quaternion.AngleAxis(90f, Vector3.up) * arm, outward) >= 0f ? 1f : -1f;
            }

            if (!openClip) openClip = Resources.Load<AudioClip>("LotteWorldSfx/lw_door_open");

            yield return new WaitForSeconds(delay);

            if (openClip)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false; src.spatialBlend = 0f;
                src.PlayOneShot(openClip, volume);
            }

            float done = 0f, t01 = 0f;
            while (t01 < 1f)
            {
                t01 = Mathf.Min(1f, t01 + Time.deltaTime / Mathf.Max(0.1f, openSeconds));
                float now = openAngle * Mathf.SmoothStep(0f, 1f, t01);
                for (int i = 0; i < leaves.Length; i++)
                    if (leaves[i]) leaves[i].RotateAround(leaves[i].position, Vector3.up, (now - done) * signs[i]);
                done = now;
                yield return null;
            }
            // 문짝에 붙은 여닫이문(LWBuildingDoors 가 붙임)에 "열린 상태"를 알려서 [E] 로 닫고 다시 열 수 있게
            for (int i = 0; i < leaves.Length; i++)
            {
                var door = leaves[i] ? leaves[i].GetComponent<OutOfService.MarketSwingDoor>() : null;
                if (door) door.MarkOpened();
            }
            IsOpen = true;
        }
    }
}
