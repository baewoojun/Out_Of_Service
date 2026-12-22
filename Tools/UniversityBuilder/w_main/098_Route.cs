// 098_Route.cs — 시안 페이지용: 실제 길찾기 동선(시작 → 퓨즈 5개 → 정문)과 층별 단면을 JSON 으로 내보낸다
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using HN = Hanul;

namespace HanulBuild
{
    public static partial class Uni
    {
        static string RJ(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);
        static string routeHow = "";

        // 두 점 사이 실제 길의 꺾이는 점들. 층이 많이 다르면 층마다 둔 중계점을 따라 잇는다
        static List<Vector3> RouteCorners(NavNet net, Vector3 a, Vector3 b, out float lenOut)
        {
            float len = 0; var pts = new List<Vector3>();
            void Add(Vector3 p, Vector3 q)
            {
                var np = new NavMeshPath(); NavMesh.CalculatePath(p, q, NavMesh.AllAreas, np);
                if (np.status != NavMeshPathStatus.PathComplete) throw new Exception($"길 끊김 {P3(p)} → {P3(q)}");
                foreach (var c in np.corners) { if (pts.Count > 0 && (pts[^1] - c).sqrMagnitude < 1e-4f) continue; pts.Add(c); }
                len += NavNet.PathLen(np);
            }
            var dp = new NavMeshPath(); NavMesh.CalculatePath(a, b, NavMesh.AllAreas, dp); float direct = dp.status == NavMeshPathStatus.PathComplete ? NavNet.PathLen(dp) : -1; routeHow = $"바로 찾기 {dp.status} {NavNet.PathLen(dp):0}m";
            var na = net.Near(a); var nb = net.Near(b); float best = NavNet.INF; int bi = -1, bj = -1;
            foreach (var (i, la) in na) foreach (var (j, lb) in nb) { float v = la + net.D[i, j] + lb; if (v < best) { best = v; bi = i; bj = j; } }
            if (direct >= 0 && direct <= best + .01f) { routeHow += " → 바로 찾은 길"; Add(a, b); lenOut = len; return pts; }
            routeHow += $" → 경유점 길 {best:0}m";
            if (bi < 0) throw new Exception("길 없음");
            var chain = new List<int> { bi }; int cur = bi, guard = 0;
            while (cur != bj && guard++ < 400)
            {
                int nextHub = -1;
                for (int k = 0; k < net.H; k++)
                {
                    if (k == cur || Mathf.Abs(net.hubF[k] - net.hubF[cur]) > 1 || net.D[k, bj] >= NavNet.INF) continue;
                    float e = net.Direct(net.hubs[cur], net.hubs[k]); if (e < 0) continue;
                    if (Mathf.Abs(e + net.D[k, bj] - net.D[cur, bj]) < .05f) { nextHub = k; break; }
                }
                if (nextHub < 0) throw new Exception("중계점 잇기 실패");
                chain.Add(nextHub); cur = nextHub;
            }
            Add(a, net.hubs[chain[0]]); for (int i = 1; i < chain.Count; i++) Add(net.hubs[chain[i - 1]], net.hubs[chain[i]]); Add(net.hubs[chain[^1]], b);
            lenOut = len; return pts;
        }

        public static string MapRouteDump(string order)
        {
            MapOpen(); var net = NavNet.Open(out var err); if (net == null) return err;
            var sb = new StringBuilder(); var log = new List<string>();
            try
            {
                var targets = new List<(string name, Vector3 p)> { ("시작", net.start) };
                foreach (var id in order.Split(','))
                {
                    var g = GameObject.Find("Fuse " + id.Trim()); if (!g) { log.Add("퓨즈 못 찾음 " + id); continue; }
                    if (!NavMesh.SamplePosition(g.transform.position, out var h, 2.5f, NavMesh.AllAreas)) { log.Add("퓨즈 바닥 없음 " + id); continue; }
                    targets.Add((id.Trim(), h.position));
                }
                var gate = UnityEngine.Object.FindAnyObjectByType<LotteWorld.Gameplay.LWEscapeGate>();
                if (gate && NavMesh.SamplePosition(gate.transform.position + Vector3.forward * 1.2f, out var gh, 3f, NavMesh.AllAreas)) targets.Add(("정문", gh.position)); else log.Add("정문 못 찾음");
                sb.Append("{\"legs\":[");
                for (int i = 1; i < targets.Count; i++)
                {
                    var c = RouteCorners(net, targets[i - 1].p, targets[i].p, out float len);
                    sb.Append(i > 1 ? "," : "").Append($"{{\"from\":\"{targets[i - 1].name}\",\"to\":\"{targets[i].name}\",\"m\":{RJ(len)},\"pts\":[");
                    sb.Append(string.Join(",", c.Select(q => $"[{RJ(q.x)},{RJ(q.y)},{RJ(q.z)}]"))).Append("]}");
                    log.Add($"{targets[i - 1].name} → {targets[i].name} {len:0}m 꺾임 {c.Count} ({routeHow})");
                }
                sb.Append("],\"floors\":[");
                var w = UnityEngine.Object.FindAnyObjectByType<HN.UniWorld>(); bool first = true;
                for (int f = 0; f < 13; f++)
                {
                    var cs = w.cells.Where(c => c.floor == f && c.boxes.Length > 0 && !c.follow && !c.name.StartsWith("S:")).ToList(); if (cs.Count == 0) continue;
                    var iv = cs.SelectMany(c => c.boxes).Where(b => b.min.y < FY[f] + 1.5f).Select(b => (b.min.x, b.max.x)).OrderBy(q => q.Item1).ToList(); var merged = new List<(float a, float b)>();
                    foreach (var (a, b) in iv) { if (merged.Count > 0 && a <= merged[^1].b + .6f) merged[^1] = (merged[^1].a, Mathf.Max(merged[^1].b, b)); else merged.Add((a, b)); }
                    float top = f < 12 ? FY[f + 1] : FY[f] + 3.9f;
                    sb.Append(first ? "" : ",").Append($"{{\"f\":{f},\"y\":{RJ(FY[f])},\"top\":{RJ(top)},\"x\":[{string.Join(",", merged.Select(m => $"[{RJ(m.a)},{RJ(m.b)}]"))}]}}"); first = false;
                }
                sb.Append("],\"stairs\":[");
                first = true;
                foreach (var c in w.cells.Where(c => c.name.StartsWith("S:") && c.boxes.Length > 0))
                {
                    var b = c.boxes.OrderByDescending(q => q.size.x * q.size.z).First();
                    sb.Append(first ? "" : ",").Append($"{{\"n\":\"{c.name.Split(' ')[0]}\",\"f\":{c.floor},\"x0\":{RJ(b.min.x)},\"x1\":{RJ(b.max.x)},\"y0\":{RJ(c.boxes.Min(q => q.min.y))},\"y1\":{RJ(c.boxes.Max(q => q.max.y))}}}"); first = false;
                }
                sb.Append("],\"lifts\":[");
                first = true;
                foreach (var c in w.cells.Where(c => c.follow && c.boxes.Length > 0))
                {
                    var b = c.boxes[0]; sb.Append(first ? "" : ",").Append($"{{\"n\":\"{c.name}\",\"x0\":{RJ(b.min.x)},\"x1\":{RJ(b.max.x)}}}"); first = false;
                }
                sb.Append("],\"rooms\":[");
                first = true;
                foreach (var id in order.Split(','))
                {
                    var c = w.cells.FirstOrDefault(q => q.name.StartsWith(id.Trim() + " ")); if (c == null) continue; var b = c.boxes.OrderByDescending(q => q.size.x * q.size.z).First();
                    sb.Append(first ? "" : ",").Append($"{{\"id\":\"{id.Trim()}\",\"name\":\"{c.name.Substring(id.Trim().Length).Trim()}\",\"x0\":{RJ(b.min.x)},\"x1\":{RJ(b.max.x)},\"y0\":{RJ(b.min.y)},\"y1\":{RJ(b.max.y)}}}"); first = false;
                }
                sb.Append("]}");
            }
            catch (Exception e) { log.Add("오류 " + e.Message); }
            finally { net.Dispose(); }
            Out("route.json", new List<string> { sb.ToString() });
            return string.Join("\n", log);
        }
    }
}
