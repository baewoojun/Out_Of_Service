// RideCulling.cs - 멀리 있고 안 보이는 놀이기구는 "움직임 반영"만 쉬게 하는 판정 (최적화).
//
// 원리: 놀이기구의 진행 상태(각도·레일 위 위치)는 숫자라서 매 프레임 계속 계산한다 (거의 공짜).
//       비싼 건 그 숫자를 실제 오브젝트에 적용하는 것(트랜스폼 수백 개 + 메시 콜라이더 이동)이라, 그것만 건너뛴다.
//       다시 보이거나 가까워지면 그동안 계산해 둔 자리에 바로 놓이므로, 계속 돌고 있었던 것처럼 보인다.
//
// 움직이는 조건 (둘 중 하나):
//   1) 카메라에서 NearDistance 안 (등 뒤에 있어도 움직임: 소리·그림자·탑승·충돌이 맞게)
//   2) 카메라 시야(화면) 안에 있고 ViewDistance 안
// 값은 RideDirector 인스펙터에서 바꾼다.
using System.Collections.Generic;
using UnityEngine;

namespace LotteWorld.Rides
{
    public static class RideCulling
    {
        public static bool Enabled = true;
        public static float NearDistance = 30f;
        public static float ViewDistance = 400f;
        /// <summary>시야 판정 여유 (m). 화면 가장자리에서 멈춘 모습이 보이지 않게</summary>
        public static float Margin = 4f;

        /// <summary>직전 프레임에 움직인 / 쉰 단위 수 (확인용)</summary>
        public static int LastMoving { get; private set; }
        public static int LastSleeping { get; private set; }

        static readonly Plane[] planes = new Plane[6];
        static readonly Dictionary<Transform, Vector4> spheres = new Dictionary<Transform, Vector4>();
        static Camera cam;
        static Vector3 camPos;
        static int frame = -1, moving, sleeping;
        static bool hasCam;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { spheres.Clear(); cam = null; frame = -1; hasCam = false; LastMoving = LastSleeping = 0; }

        static void Refresh()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            LastMoving = moving; LastSleeping = sleeping; moving = sleeping = 0;
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            hasCam = cam != null;
            if (!hasCam) return;
            camPos = cam.transform.position;
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
        }

        /// <summary>이 공(세상 좌표) 안의 것을 이번 프레임에 실제로 움직여야 하나</summary>
        public static bool ShouldMove(Vector3 center, float radius)
        {
            if (!Enabled) return true;
            Refresh();
            if (!hasCam) return true;
            bool move = Test(center, radius);
            if (move) moving++; else sleeping++;
            return move;
        }

        static bool Test(Vector3 center, float radius)
        {
            float d = Vector3.Distance(camPos, center) - radius;
            if (d <= NearDistance) return true;
            if (d > ViewDistance) return false;
            float r = radius + Margin;
            for (int i = 0; i < 6; i++) if (planes[i].GetDistanceToPoint(center) < -r) return false;
            return true;
        }

        /// <summary>놀이기구 하나(root 아래 전체)를 감싸는 공. xyz = 중심(세상), w = 반지름. 처음 한 번만 계산</summary>
        public static Vector4 SphereOf(Transform root)
        {
            if (spheres.TryGetValue(root, out Vector4 s)) return s;
            bool any = false; Bounds b = new Bounds(root.position, Vector3.zero);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            // 돌거나 흔들리면 처음 자세의 상자 밖으로 나가므로 넉넉하게
            float radius = any ? b.extents.magnitude * 1.15f : 10f;
            s = new Vector4(b.center.x, b.center.y, b.center.z, radius);
            spheres[root] = s;
            return s;
        }
    }
}
