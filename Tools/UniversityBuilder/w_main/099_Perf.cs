// 099_Perf.cs — 프레임 시간 재기: 자리마다 순간이동 → 몇 초 기다림 → 몇 초 동안 매 프레임 값을 모아 가운데값과 상위 10% 를 적는다.
//   플레이 중에 Uni.PerfRun(기다림 초, 재는 초) 를 한 번 부르면, 편집기 update 가 자리를 차례로 돌며 notes/perf_settled.txt 에 한 줄씩 적고 마지막에 "끝" 을 적는다.
//   자리: 시작 자리(Spawn_Lobby) + notes/perf_spots.txt (이름|설명|x y z yaw pitch|…)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HN = Hanul;

namespace HanulBuild
{
    public static partial class Uni
    {
        static List<(string id, string name, Vector3 p, float yaw, float pitch)> perfSpots;
        static List<float> perfF, perfR, perfD;
        static int perfI;
        static double perfT0;
        static float perfSettle, perfSample;
        static bool perfSampling;
        static string perfFile;

        public static string PerfRun(float settle, float sample)
        {
            if (!EditorApplication.isPlaying) return "플레이 중이 아님";
            string root = Path.GetDirectoryName(Application.dataPath), notes = Path.GetFullPath(Path.Combine(root, "..", "notes"));
            perfSpots = new();
            var sp = GameObject.Find("Spawn_Lobby");
            if (sp) perfSpots.Add(("L", "L 로비 시작", sp.transform.position, sp.transform.eulerAngles.y, 0));
            foreach (var line in File.ReadAllLines(Path.Combine(notes, "perf_spots.txt")))
            {
                var c = line.Split('|'); if (c.Length < 3) continue;
                var v = c[2].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray(); if (v.Length < 5) continue;
                perfSpots.Add((c[0], c[1], new Vector3(v[0], v[1], v[2]), v[3], v[4]));
            }
            perfFile = Path.Combine(notes, "perf_settled.txt");
            File.WriteAllText(perfFile, $"품질 {QualitySettings.names[QualitySettings.GetQualityLevel()]}, 자리마다 {settle:0}초 기다린 뒤 {sample:0}초 동안 잼. 프레임·렌더·dt 는 가운데값 / 상위 10%\n");
            perfSettle = settle; perfSample = sample; perfI = -1; PerfNext();
            EditorApplication.update -= PerfTick; EditorApplication.update += PerfTick;
            return $"시작: 자리 {perfSpots.Count}곳";
        }

        static void PerfNext()
        {
            perfI++; perfSampling = false; perfT0 = EditorApplication.timeSinceStartup;
            if (perfI >= perfSpots.Count) { EditorApplication.update -= PerfTick; File.AppendAllText(perfFile, "끝\n"); return; }
            var s = perfSpots[perfI]; Go(s.p.x, s.p.y, s.p.z, s.yaw, s.pitch);
        }

        static (float mid, float p90) Mid(List<float> a)
        {
            if (a.Count == 0) return (0, 0); var b = a.OrderBy(x => x).ToList();
            return (b[b.Count / 2], b[Mathf.Min(b.Count - 1, (int)(b.Count * .9f))]);
        }

        static void PerfTick()
        {
            try
            {
                if (!EditorApplication.isPlaying) { EditorApplication.update -= PerfTick; File.AppendAllText(perfFile, "플레이가 멈춰 중단\n끝\n"); return; }
                double now = EditorApplication.timeSinceStartup;
                if (!perfSampling)
                {
                    if (now - perfT0 >= perfSettle) { perfSampling = true; perfT0 = now; perfF = new(); perfR = new(); perfD = new(); }
                    return;
                }
                perfF.Add(UnityStats.frameTime * 1000f); perfR.Add(UnityStats.renderTime * 1000f); perfD.Add(Time.unscaledDeltaTime * 1000f);
                if (now - perfT0 < perfSample) return;
                var s = perfSpots[perfI]; var f = Mid(perfF); var r = Mid(perfR); var d = Mid(perfD);
                var w = HN.UniWorld.Instance; int shown = 0; if (w) for (int i = 0; i < w.cells.Length; i++) if (w.IsShown(i)) shown++;
                File.AppendAllText(perfFile, $"{s.name}: 보이는 칸 {shown} | 그리기 {UnityStats.drawCalls} 삼각형 {UnityStats.triangles / 1000}k 패스 {UnityStats.setPassCalls} | 프레임 {f.mid:0.0}/{f.p90:0.0}ms 렌더 {r.mid:0.0}/{r.p90:0.0}ms dt {d.mid:0.0}/{d.p90:0.0}ms ({perfF.Count}프레임)\n");
                PerfNext();
            }
            catch (Exception e) { EditorApplication.update -= PerfTick; try { File.AppendAllText(perfFile, "오류: " + e.Message + "\n끝\n"); } catch { } }
        }
    }
}
