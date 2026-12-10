// CometExpressRideCheck.cs — 혜성특급 탑승 점검 (Tools > LotteWorld > Magic Island > 혜성특급 탑승 점검).
//   매직아일랜드 씬의 MI38 에 CometExpressRide 를 잠깐 붙여 트랙을 만들고, 한 바퀴를 1 m 간격으로 따라가며
//   ① 트랙이 레일 메시와 맞는지 ② 차가 움직일 수 있는지(Static 아님) ③ 탄 사람 머리·차 몸이 벽·천장에 걸리는지 Logs/comet_check.txt 에 적는다.
//   씬은 바꾸지 않는다 (붙였던 것은 지움).
//   batchmode: -executeMethod LotteWorld.Rides.EditorTools.CometExpressRideCheck.RunBatch
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LotteWorld.Rides.EditorTools
{
    public static class CometExpressRideCheck
    {
        const string ScenePath = "Assets/Maps/LotteWorld/Map3_MagicIsland.unity";
        static readonly string[] Inside = { "RailSteel", "SpineNavy", "SupportGrey", "Tyre", "Booster", "Comet_Car", "Hazard", "GrateSteel", "EdgeYellow", "PlatformFloor", "Lift_Cable", "Station_" };

        [MenuItem("Tools/LotteWorld/Magic Island/혜성특급 탑승 점검")]
        static void RunMenu() { Run(); }

        public static void RunBatch()
        {
            bool ok = false;
            try { EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); ok = Run(); }
            finally { if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1); }
        }

        static bool Run()
        {
            var sb = new StringBuilder();
            var car1 = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Comet_Car_01");
            if (car1 == null) { Log(sb, "Comet_Car_01 없음 (매직아일랜드 씬을 열어야 함)"); Save(sb); return false; }
            var root = car1.parent;
            Log(sb, $"MI38 루트: {Path(root)}  위치 {root.position}  회전 {root.eulerAngles}  크기 {root.lossyScale}");

            // ② 정적 플래그
            int staticCount = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Comet_Car_") && GameObjectUtility.GetStaticEditorFlags(t.gameObject) != 0) { staticCount++; if (staticCount <= 5) Log(sb, "  정적: " + Path(t) + " " + GameObjectUtility.GetStaticEditorFlags(t.gameObject)); }
            Log(sb, $"차 관련 오브젝트 중 Static 표시: {staticCount}개" + (staticCount > 0 ? "  ← 빌드에서 안 움직일 수 있음" : ""));
            foreach (var n in new[] { "Comet_PathMarker_B", "Comet_PathMarker_C", "Comet_PathMarker_Up" })
                Log(sb, $"  {n}: " + (root.GetComponentsInChildren<Transform>(true).Any(t => t.name == n) ? "있음" : "없음"));

            // 트랙 만들기 (Start 대신 Build 를 직접 부름)
            var ride = root.gameObject.AddComponent<CometExpressRide>();
            var savedPos = new Dictionary<Transform, (Vector3, Quaternion)>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Comet_Car_")) savedPos[t] = (t.position, t.rotation);
            try
            {
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(CometExpressRide).GetMethod("Build", flags).Invoke(ride, null);
                bool ready = (bool)typeof(CometExpressRide).GetField("ready", flags).GetValue(ride);
                if (!ready) { Log(sb, "Build 실패 (콘솔 경고 참고)"); Save(sb); return false; }
                var P = (Vector3[])typeof(CometExpressRide).GetField("P", flags).GetValue(ride);
                float L = (float)typeof(CometExpressRide).GetField("L", flags).GetValue(ride);
                var carsField = typeof(CometExpressRide).GetField("cars", flags).GetValue(ride) as System.Collections.IList;
                var place = typeof(CometExpressRide).GetMethod("Place", flags);
                var frame = typeof(CometExpressRide).GetMethod("Frame", flags);
                Log(sb, $"트랙 {P.Length}점 길이 {L:0.0} m, 차 {carsField.Count}대");

                // ① 레일 메시와의 거리
                var railMf = root.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name.Contains("RailSteel"));
                if (railMf && railMf.sharedMesh)
                {
                    var vs = railMf.sharedMesh.vertices; var w = new Vector3[vs.Length];
                    for (int i = 0; i < vs.Length; i++) w[i] = railMf.transform.TransformPoint(vs[i]);
                    float worst = 0f; int worstI = 0; var dists = new List<float>();
                    for (int i = 0; i < P.Length; i += 2)
                    {
                        Vector3 p = root.TransformPoint(P[i]); float m = float.MaxValue;
                        foreach (var v in w) { float d = (v - p).sqrMagnitude; if (d < m) m = d; }
                        m = Mathf.Sqrt(m); dists.Add(m); if (m > worst) { worst = m; worstI = i; }
                    }
                    dists.Sort();
                    Log(sb, $"트랙 → 가장 가까운 레일 정점: 중간값 {dists[dists.Count / 2]:0.00} m, 최대 {worst:0.00} m (점 {worstI})" + (worst > 1.0f ? "  ← 크다! 트랙이 레일에서 벗어남" : "  (레일 두 줄 사이 가운데라 0.6 m 안팎이 정상)"));
                }
                else Log(sb, "레일 메시(RailSteel)를 못 찾음");

                // ③ 한 바퀴 따라가며 부딪힘 검사 (차 몸 + 탄 사람 머리)
                Physics.SyncTransforms();
                object car = carsField[carsField.Count - 1];   // 맨 앞(승강장 남쪽) 차 하나로
                var carT = (Transform)car.GetType().GetField("root").GetValue(car);
                var seatT = (Transform)car.GetType().GetField("seatL").GetValue(car);
                float home = (float)car.GetType().GetField("home").GetValue(car);
                var bodyHits = new Dictionary<string, int>(); var headHits = new Dictionary<string, int>();
                var firstHead = new Dictionary<string, float>(); var firstBody = new Dictionary<string, float>();
                int steps = 0;
                for (float d = 0f; d < L; d += 1f, steps++)
                {
                    place.Invoke(ride, new object[] { car, home + d });
                    Physics.SyncTransforms();
                    // 트랙 기준 자세 (FBX 루트가 누워 있어 carT.up 은 옆을 가리킴)
                    var fr = (Quaternion)frame.Invoke(ride, new object[] { home + d });
                    Vector3 up = fr * Vector3.up;
                    Vector3 c = carT.position + up * 0.6f;
                    foreach (var col in Physics.OverlapBox(c, new Vector3(0.65f, 0.45f, 0.9f), fr, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (col.transform.IsChildOf(carT) || Inside.Any(k => col.name.Contains(k))) continue;
                        bodyHits[col.name] = bodyHits.TryGetValue(col.name, out int k2) ? k2 + 1 : 1;
                        if (!firstBody.ContainsKey(col.name)) firstBody[col.name] = d;
                    }
                    Vector3 head = (seatT ? seatT.position : carT.position) + up * 0.75f;
                    foreach (var col in Physics.OverlapSphere(head, 0.25f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (col.transform.IsChildOf(carT) || Inside.Any(k => col.name.Contains(k))) continue;
                        headHits[col.name] = headHits.TryGetValue(col.name, out int k3) ? k3 + 1 : 1;
                        if (!firstHead.ContainsKey(col.name)) firstHead[col.name] = d;
                    }
                }
                Log(sb, $"한 바퀴 {steps}곳 검사. 차 몸이 레일·지지대 말고 다른 것과 겹친 곳: " + (bodyHits.Count == 0 ? "없음" : string.Join(", ", bodyHits.OrderByDescending(k => k.Value).Take(10).Select(k => $"{k.Key}×{k.Value} (처음 {firstBody[k.Key]:0} m)"))));
                Log(sb, "탄 사람 머리(좌석 위 0.75 m)가 겹친 곳: " + (headHits.Count == 0 ? "없음" : string.Join(", ", headHits.OrderByDescending(k => k.Value).Take(10).Select(k => $"{k.Key}×{k.Value} (처음 {firstHead[k.Key]:0} m)"))));
                int colliders = root.GetComponentsInChildren<Collider>(true).Length;
                Log(sb, $"MI38 아래 충돌체 {colliders}개 (0 이면 위 부딪힘 검사는 의미 없음 → 혜성특급 계단·승강장 충돌체 붙이기 메뉴 먼저)");
            }
            finally
            {
                foreach (var kv in savedPos) kv.Key.SetPositionAndRotation(kv.Value.Item1, kv.Value.Item2);
                Object.DestroyImmediate(ride);
            }
            Save(sb);
            return true;
        }

        static string Path(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
        static void Log(StringBuilder sb, string line) { sb.AppendLine(line); Debug.Log("[CometCheck] " + line); }
        static void Save(StringBuilder sb)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/comet_check.txt", sb.ToString());
        }
    }
}
#endif
