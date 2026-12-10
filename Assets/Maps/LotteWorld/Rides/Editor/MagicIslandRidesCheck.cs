// MagicIslandRidesCheck.cs - 매직아일랜드 놀이기구 탑승 점검 (MagicIslandRides). 씬은 바꾸지 않는다.
//   메뉴 Tools/LotteWorld/Magic Island/놀이기구 탑승 점검, 또는 배치 모드 -executeMethod LotteWorld.Rides.EditorTools.MagicIslandRidesCheck.RunBatch
//   놀이기구마다 붙여서 Setup → 한 번 끝까지 운행(시뮬레이션) → 원래 자리로 돌아오는지, 좌석이 얼마나 움직이는지, 앉은 머리가 다른 물체에 묻히는지 Logs/ride_check.txt 에 적는다.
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
    public static class MagicIslandRidesCheck
    {
        [MenuItem("Tools/LotteWorld/Magic Island/놀이기구 탑승 점검")]
        public static void RunMenu() { Check(); EditorUtility.RevealInFinder("Logs/ride_check.txt"); }

        public static void RunBatch()
        {
            try
            {
                EditorSceneManager.OpenScene("Assets/Maps/LotteWorld/Map3_LotteWorld.unity", OpenSceneMode.Single);
                EditorSceneManager.OpenScene("Assets/Maps/LotteWorld/Map3_MagicIsland.unity", OpenSceneMode.Additive);
                Check();
            }
            finally { if (Application.isBatchMode) EditorApplication.Exit(0); }
        }

        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.FlattenHierarchy;

        static MethodInfo Find(System.Type t, string name)
        {
            for (; t != null; t = t.BaseType) { var m = t.GetMethod(name, F | BindingFlags.DeclaredOnly); if (m != null) return m; }
            return null;
        }

        static void Check()
        {
            var sb = new StringBuilder();
            // 소리 파일이 Resources 에서 불러와지는지
            var clips = new[] { "ride_chain_loop", "ride_roll_loop", "ride_wind_loop", "ride_brake_hiss", "ride_lapbar_lock", "ride_bell", "ride_cart_loop",
                                "ride_winch_loop", "ride_drop_release", "ride_swing_creak_loop", "ride_motor_loop", "ride_creak_loop", "ride_start_clunk", "carousel_music_loop" };
            var missing = clips.Where(c => Resources.Load<AudioClip>("LotteWorldSfx/" + c) == null).ToList();
            sb.AppendLine($"소리 파일 {clips.Length - missing.Count}/{clips.Length}" + (missing.Count > 0 ? "  없음: " + string.Join(", ", missing) : ""));
            var ids = new[] { "MI34", "MI35", "MI36", "MI37", "MI39", "MI40", "MI41", "MI42" };
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var id in ids)
            {
                var root = all.FirstOrDefault(t => t.name == id);
                if (root == null) { sb.AppendLine($"== {id}: 씬에 없음"); continue; }
                var rest = root.GetComponentsInChildren<Transform>(true).Select(t => (t, t.position, t.rotation)).ToList();
                SeatedRide ride = null;
                try
                {
                    ride = MagicIslandRidesBootstrap.Configure(root, id);
                    var type = ride.GetType();
                    Find(type, "Start").Invoke(ride, null);
                    bool ok = ride.enabled;
                    var isSeat = Find(type, "IsSeat");
                    var seats = root.GetComponentsInChildren<Transform>(true).Where(t => t != root && (bool)isSeat.Invoke(ride, new object[] { t })).ToList();
                    sb.AppendLine($"== {id} {type.Name}  준비 {(ok ? "OK" : "실패")}  좌석 {seats.Count}");
                    if (!ok || seats.Count == 0) continue;
                    var run = Find(type, "Run"); var reset = Find(type, "ResetPose");
                    var start = seats.Select(s => s.position).ToArray();
                    float dt = 1f / 30f, tm = 0f, maxRise = 0f, maxMove = 0f, maxSpeed = 0f, nextSample = 0.5f; int buried = 0, samples = 0;
                    var prev = start.ToArray(); var hitNames = new Dictionary<string, int>();
                    bool done = false;
                    while (!done && tm < 400f)
                    {
                        tm += dt;
                        done = (bool)run.Invoke(ride, new object[] { tm, dt });
                        if (tm < nextSample) continue;
                        nextSample += 0.5f;
                        Physics.SyncTransforms();
                        for (int i = 0; i < seats.Count; i++)
                        {
                            var p = seats[i].position;
                            maxRise = Mathf.Max(maxRise, p.y - start[i].y);
                            maxMove = Mathf.Max(maxMove, Vector3.Distance(p, start[i]));
                            maxSpeed = Mathf.Max(maxSpeed, Vector3.Distance(p, prev[i]) / 0.5f);
                            prev[i] = p;
                            // 앉은 사람 머리 (좌석 위 0.9 m) 가 다른 충돌체 안에 들어가면 기록 (놀이기구 자신은 뺌)
                            if (i % 4 != 0) continue;
                            samples++;
                            foreach (var c in Physics.OverlapSphere(p + Vector3.up * 0.9f, 0.18f, ~0, QueryTriggerInteraction.Ignore))
                            {
                                if (c.transform.IsChildOf(root)) continue;
                                buried++; string k = c.name; hitNames[k] = hitNames.TryGetValue(k, out var n) ? n + 1 : 1;
                            }
                        }
                    }
                    reset.Invoke(ride, null);
                    float back = 0f; for (int i = 0; i < seats.Count; i++) back = Mathf.Max(back, Vector3.Distance(seats[i].position, start[i]));
                    sb.AppendLine($"   운행 {tm:0.0}초 {(done ? "끝남" : "안 끝남!")}  최대 이동 {maxMove:0.0} m  최대 상승 {maxRise:0.0} m  최대 속도 {maxSpeed:0.0} m/s  복귀 오차 {back:0.000} m");
                    sb.AppendLine($"   머리 충돌 {buried}/{samples}" + (hitNames.Count > 0 ? "  : " + string.Join(", ", hitNames.OrderByDescending(kv => kv.Value).Take(6).Select(kv => $"{kv.Key}×{kv.Value}")) : ""));
                    sb.AppendLine($"   좌석 예: {seats[0].name} @ {seats[0].position}");
                    var srcs = root.GetComponentsInChildren<AudioSource>(true);
                    sb.AppendLine($"   소리 {srcs.Length}개: " + string.Join(", ", srcs.Select(x => (x.clip ? x.clip.name : "(없음)") + "@" + x.gameObject.name)));
                }
                catch (System.Exception e) { var x = e.InnerException ?? e; sb.AppendLine($"== {id} 오류: {x.Message}\n{x.StackTrace}"); }
                finally
                {
                    foreach (var (t, p, r) in rest) if (t) t.SetPositionAndRotation(p, r);
                    if (ride) Object.DestroyImmediate(ride);
                }
            }
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/ride_check.txt", sb.ToString());
            Debug.Log("[MagicIslandRidesCheck]\n" + sb);
        }
    }
}
#endif
