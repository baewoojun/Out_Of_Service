using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using HN = Hanul;
using OOS = OutOfService;

// 조립 검사: 길찾기 바닥으로 "걸어서 갈 수 있는가", 그리고 게임과 같은 방식(눈에서 쏘는 광선)으로 "손이 닿는가"를
// 모든 문·퓨즈·건전지·숨는 곳·메모·단추에 대해 확인한다.
//   길찾기는 여러 층을 건너는 먼 길을 한 번에 다 못 찾을 때가 있어(PathPartial), 바로 찾은 길과 층마다 둔 경유점(복도·계단참)을 이은 길 가운데 짧은 쪽을 쓴다.
namespace HanulBuild
{
    // 구운 길찾기 바닥을 얹고, 층마다 복도에 둔 경유점으로 먼 길을 이어 계산한다
    public sealed class NavNet : IDisposable
    {
        public const float INF = 1e9f; NavMeshDataInstance inst; public Vector3 start; public List<Vector3> hubs = new(); public List<int> hubF = new(); public float[,] D; List<(int i, float l)> startNear; public int H, stairHubs;
        public static NavNet Open(out string err)
        {
            err = null; var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(Uni.MapDir + "/Map4_University_NavMesh.asset"); if (!data) { err = "길찾기 바닥이 없음 (MapNav 먼저)"; return null; }
            NavMesh.RemoveAllNavMeshData(); var n = new NavNet { inst = NavMesh.AddNavMeshData(data) }; Physics.SyncTransforms();
            var sp = GameObject.Find("Spawn_Lobby"); if (!sp || !NavMesh.SamplePosition(sp.transform.position, out var st, 1.5f, NavMesh.AllAreas)) { n.Dispose(); err = "시작 자리(또는 그 바닥)가 없음"; return null; }
            n.start = st.position;
            for (int f = 0; f < 13; f++) foreach (float x in new[] { -61.2f, -30f, 0f, 30f, 61.2f }) foreach (float z in new[] { 13f, 10f })
                if (NavMesh.SamplePosition(new Vector3(x, Uni.FY[f] + .1f, z), out var hh, .8f, NavMesh.AllAreas) && Mathf.Abs(hh.position.y - Uni.FY[f]) < .35f) { n.hubs.Add(hh.position); n.hubF.Add(f); }
            // 계단실마다 그 층 층계참에도 경유점을 둔다. 없으면 가운데 탑(7~12층)처럼 복도 경유점이 계단에서 먼 층에서, 계단을 오르는 길이 층마다 복도까지 나갔다 들어온 길로 잡혀 길어진다
            var world = UnityEngine.Object.FindAnyObjectByType<HN.UniWorld>(FindObjectsInactive.Include);
            if (world) foreach (var c in world.cells)
            {
                if (c.boxes == null || c.boxes.Length == 0 || !c.name.StartsWith("S:")) continue; int f = c.floor; var bb = c.boxes[0]; foreach (var q in c.boxes) bb.Encapsulate(q); Vector3 pick = default; float bd = 1e9f;
                for (int ix = 0; ix < 5; ix++) for (int iz = 0; iz < 5; iz++)
                {
                    var p = new Vector3(Mathf.Lerp(bb.min.x + .4f, bb.max.x - .4f, ix / 4f), Uni.FY[f] + .1f, Mathf.Lerp(bb.min.z + .4f, bb.max.z - .4f, iz / 4f));
                    if (!NavMesh.SamplePosition(p, out var sh, .5f, NavMesh.AllAreas) || Mathf.Abs(sh.position.y - Uni.FY[f]) >= .35f) continue; float d = (p.x - bb.center.x) * (p.x - bb.center.x) + (p.z - bb.center.z) * (p.z - bb.center.z); if (d < bd) { bd = d; pick = sh.position; }
                }
                if (bd < 1e9f) { n.hubs.Add(pick); n.hubF.Add(f); n.stairHubs++; }
            }
            int H = n.H = n.hubs.Count; var D = n.D = new float[H, H];
            for (int i = 0; i < H; i++) for (int j = 0; j < H; j++) D[i, j] = i == j ? 0 : INF;
            for (int i = 0; i < H; i++) for (int j = i + 1; j < H; j++) { if (Mathf.Abs(n.hubF[i] - n.hubF[j]) > 1) continue; float l = n.Direct(n.hubs[i], n.hubs[j]); if (l >= 0) { D[i, j] = l; D[j, i] = l; } }
            for (int k = 0; k < H; k++) for (int i = 0; i < H; i++) { float dik = D[i, k]; if (dik >= INF) continue; for (int j = 0; j < H; j++) { float v = dik + D[k, j]; if (v < D[i, j]) D[i, j] = v; } }
            n.startNear = n.Near(n.start); return n;
        }
        public void Dispose() { NavMesh.RemoveNavMeshData(inst); }
        public static float PathLen(NavMeshPath p) { float l = 0; var c = p.corners; for (int i = 1; i < c.Length; i++) l += Vector3.Distance(c[i - 1], c[i]); return l; }
        public float Direct(Vector3 a, Vector3 b) { var np = new NavMeshPath(); NavMesh.CalculatePath(a, b, NavMesh.AllAreas, np); return np.status == NavMeshPathStatus.PathComplete ? PathLen(np) : -1; }
        // 한 점에서 가까운 경유점들까지의 길 (같은 층 먼저, 없으면 위아래 층)
        public List<(int i, float l)> Near(Vector3 p)
        {
            int f = Uni.StoreyOf(p.y); var r = new List<(int, float)>();
            for (int pass = 0; pass < 2 && r.Count == 0; pass++) for (int i = 0; i < H; i++) { if (Mathf.Abs(hubF[i] - f) != pass) continue; float l = Direct(p, hubs[i]); if (l >= 0) r.Add((i, l)); }
            return r;
        }
        public float Dist(Vector3 a, Vector3 b)
        {
            // 바로 찾은 길과 경유점을 이은 길 가운데 짧은 쪽. 바로 찾기는 아주 먼 길에서 끝까지 못 찾을 수 있어(PathPartial) 경유점 길을 함께 본다
            float l = Direct(a, b); var na = Near(a); var nb = Near(b); float best = l >= 0 ? l : INF;
            foreach (var (i, la) in na) foreach (var (j, lb) in nb) { float v = la + D[i, j] + lb; if (v < best) best = v; }
            return best >= INF ? -1 : best;
        }
        // 시작 자리에서 그 점까지 걸어가는 길이. 못 가면 -1. (찾는 쪽에서 출발해 보므로, 섬에 있는 점은 금방 "못 감"으로 끝난다)
        public float FromStart(Vector3 b)
        {
            var nb = Near(b); float best = INF; foreach (var (i, la) in startNear) foreach (var (j, lb) in nb) { float v = la + D[i, j] + lb; if (v < best) best = v; }
            if (best < INF) { if (Uni.StoreyOf(b.y) <= 2) { float l = Direct(start, b); if (l >= 0 && l < best) best = l; } return best; }
            if (Uni.StoreyOf(b.y) <= 2) return Direct(start, b); return -1;
        }
        public int ReachableHubs() => Enumerable.Range(0, H).Count(i => startNear.Any(s => D[s.i, i] < INF));
    }

    public static partial class Uni
    {
        static float PathLen(NavMeshPath p) => NavNet.PathLen(p);
        static Vector3 P3of(string s) { var c = s.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); return new Vector3(c[0], c[1], c[2]); }
        // 결과 글을 작업 폴더의 notes 에(있을 때), 없으면 프로젝트의 Logs 에 적는다. 적다가 실패해도 검사 결과는 돌려준다
        static void Out(string name, List<string> o)
        {
            try { string root = Path.GetDirectoryName(Application.dataPath), dir = Path.Combine(root, "..", "notes"); if (!Directory.Exists(dir)) { dir = Path.Combine(root, "Logs"); Directory.CreateDirectory(dir); } File.WriteAllText(Path.Combine(dir, name), string.Join("\n", o)); }
            catch (Exception e) { o.Add("(결과 파일을 못 씀: " + e.Message + ")"); }
        }

        // 두 점 사이의 길: 끊기면 어디까지 갔는지(마지막 모서리)를 알려 준다. pts = "x,y,z>x,y,z;…"
        public static string MapPath(string pts)
        {
            MapOpen(); var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(MapDir + "/Map4_University_NavMesh.asset"); if (!data) return "길찾기 바닥이 없음"; NavMesh.RemoveAllNavMeshData(); var inst = NavMesh.AddNavMeshData(data); var o = new List<string>();
            try
            {
                foreach (var pair in pts.Split(';'))
                {
                    var ab = pair.Split('>'); Vector3 a = P3of(ab[0]), b = P3of(ab[1]); bool sa = NavMesh.SamplePosition(a, out var ha, 2f, NavMesh.AllAreas), sb = NavMesh.SamplePosition(b, out var hb, 2f, NavMesh.AllAreas); if (!sa || !sb) { o.Add($"{pair}: 바닥 없음 ({(sa ? "" : "출발 ")}{(sb ? "" : "도착")})"); continue; }
                    var np = new NavMeshPath(); NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, np); var c2 = np.corners; o.Add($"{pair}: {np.status} {PathLen(np):0.0}m, 모서리 {c2.Length}, 끝 {(c2.Length > 0 ? P3(c2[^1]) : "-")} (도착점 {P3(hb.position)})");
                }
            }
            finally { NavMesh.RemoveNavMeshData(inst); }
            return string.Join("\n", o);
        }

        // 조립한 장면에서 사진 찍기. shots = "이름|px,py,pz|lx,ly,lz|화각|flat 또는 torch 또는 dark;…" (좌표는 장면 좌표 그대로)
        // 칸 이름으로 찍기: "이름=칸앞글자[@c|@h][~손전등 0..1]" 여러 개를 ; 로. 방은 한 모서리에서 맞은편 모서리로, 복도(@h)는 한쪽 끝에서 길게
        public static string MapPicCells(string list)
        {
            MapOpen(); var w = UnityEngine.Object.FindAnyObjectByType<HN.UniWorld>(); if (!w) return "UniWorld 없음"; var l = new List<string>();
            foreach (var s in list.Split(';'))
            {
                var a = s.Trim().Split('='); if (a.Length < 2) continue; string name = a[0], spec = a[1]; float torch = 1; int ti = spec.IndexOf('~'); if (ti >= 0) { torch = float.Parse(spec.Substring(ti + 1), System.Globalization.CultureInfo.InvariantCulture); spec = spec.Substring(0, ti); }
                bool hall = spec.EndsWith("@h"), corner2 = spec.EndsWith("@c"); string id = spec.Split('@')[0];
                var c = w.cells.FirstOrDefault(q => q.name == id) ?? w.cells.FirstOrDefault(q => q.name.StartsWith(id + " ")) ?? w.cells.FirstOrDefault(q => q.name.StartsWith(id)); if (c == null || c.boxes.Length == 0) { l.Add(name + ":칸없음"); continue; }
                var b = c.boxes[0]; foreach (var q in c.boxes) if (q.size.x * q.size.z > b.size.x * b.size.z) b = q; float y = b.min.y + 1.62f; Vector3 p, look;
                if (hall) { bool alongX = b.size.x >= b.size.z; p = alongX ? new Vector3(b.min.x + .6f, y, b.center.z) : new Vector3(b.center.x, y, b.min.z + .6f); look = alongX ? new Vector3(b.max.x, y - .25f, b.center.z) : new Vector3(b.center.x, y - .25f, b.max.z); }
                else if (corner2) { p = new Vector3(b.max.x - .7f, y, b.min.z + .7f); look = new Vector3(b.min.x + 1f, y - .5f, b.max.z - 1f); }
                else { p = new Vector3(b.min.x + .7f, y, b.min.z + .7f); look = new Vector3(b.max.x - 1f, y - .5f, b.max.z - 1f); }
                Shot.Take(name, p, look, 75, torch); l.Add(name);
            }
            return "찍음 " + string.Join(" ", l);
        }
        public static string MapPic(string shots)
        {
            MapOpen(); var l = new List<string>();
            foreach (var s in shots.Split(';')) { var a = s.Trim().Split('|'); if (a.Length < 3) continue; float fov = a.Length > 3 ? float.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture) : 75; string mode = a.Length > 4 ? a[4] : "flat"; if (mode == "flat") Shot.Flat(a[0], P3of(a[1]), P3of(a[2]), fov); else Shot.Take(a[0], P3of(a[1]), P3of(a[2]), fov, mode == "dark" ? 0 : 1); l.Add(a[0]); }
            return "찍음 " + string.Join(" ", l);
        }

        // 한 자리 둘레의 바닥 지도(위에서 본 글자 그림). pts = "x,y,z;…", half = 반 너비(m), step = 칸 크기
        //   . 걸어서 닿는 바닥   o 바닥은 있으나 시작 자리에서 못 감(섬)   ^ 층 바닥보다 높은 바닥(단, 계단)   글자 = 가구(아래 풀이)   # 벽   빈칸 = 가구는 없지만 몸이 안 들어가는 틈
        //   X 물어본 자리.  위쪽이 +z(북), 오른쪽이 +x(동)
        public static string MapSpot(string pts, float half, float step)
        {
            MapOpen(); var net = NavNet.Open(out var err); if (net == null) return err; var o = new List<string>();
            try
            {
                foreach (var s in pts.Split(';'))
                {
                    var p = P3of(s); int f = StoreyOf(p.y); int n = Mathf.RoundToInt(half / step);
                    o.Add($"@{P3(p)} {FloorKo[f]} (칸 {step:0.00}m, 가운데가 물어본 자리)"); var legend = new Dictionary<string, char>(); const string letters = "ABCDEFGHIJKLMNPQRSTUVWYZabcdefghijklmnpqrstuvwyz0123456789";
                    for (int iz = n; iz >= -n; iz--)
                    {
                        var row = new System.Text.StringBuilder();
                        for (int ix = -n; ix <= n; ix++)
                        {
                            float by = Mathf.Abs(p.y - FY[f]) > .3f ? p.y : FY[f];   /* 무대처럼 층 바닥보다 높은 곳은 물어본 높이를 바닥으로 본다 */
                            var q = new Vector3(p.x + ix * step, by + .05f, p.z + iz * step);
                            if (NavMesh.SamplePosition(q, out var h, step * .55f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - q.y) <= 1.2f) { row.Append(ix == 0 && iz == 0 ? 'X' : net.FromStart(h.position) >= 0 ? (Mathf.Abs(h.position.y - by) > .25f ? '^' : '.') : 'o'); continue; }
                            var cs = Physics.OverlapBox(new Vector3(q.x, by + .9f, q.z), new Vector3(step * .45f, .8f, step * .45f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore); if (cs.Length == 0) { row.Append(ix == 0 && iz == 0 ? 'X' : ' '); continue; }
                            var k0 = cs.OrderBy(c => c.bounds.size.x * c.bounds.size.z).First(); string nm = k0.transform.name is "c" or "Col" or "ColR" ? (k0.transform.parent ? k0.transform.parent.name + "/" + k0.transform.name : k0.transform.name) : k0.transform.name; if (nm.EndsWith("/Col") && (k0.bounds.size.x > 2.5f || k0.bounds.size.z > 2.5f)) { row.Append('#'); continue; }
                            if (!legend.TryGetValue(nm, out char ch)) { ch = legend.Count < letters.Length ? letters[legend.Count] : '?'; legend[nm] = ch; } row.Append(ch);
                        }
                        o.Add("  " + row);
                    }
                    o.Add("    " + string.Join("  ", legend.Select(kv => kv.Value + "=" + kv.Key)));
                }
            }
            finally { net.Dispose(); }
            Out("mapspot.txt", o); return string.Join("\n", o);
        }

        // 걸어서 못 가는 바닥 찾기: 길찾기 바닥을 이어진 덩어리로 나누고, 시작 자리와 이어지지 않는 덩어리를 넓이 순으로 알려 준다
        //   (가구 위에 생긴 작은 바닥은 뺀다: 층 바닥에서 0.25m 넘게 떠 있는 평평한 것, minArea 보다 좁은 것)
        public static string MapIslands(float minArea)
        {
            MapOpen(); var net = NavNet.Open(out var err); if (net == null) return err; var o = new List<string>(); var sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                var tri = NavMesh.CalculateTriangulation(); var vs = tri.vertices; var ix = tri.indices; int T = ix.Length / 3; var par = new int[T]; for (int i = 0; i < T; i++) par[i] = i; int Find(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
                // 같은 자리의 꼭짓점은 하나로 보고, 모서리를 함께 쓰는 세모끼리 잇는다
                var vid = new Dictionary<(int, int, int), int>(); var vmap = new int[vs.Length]; for (int i = 0; i < vs.Length; i++) { var key = (Mathf.RoundToInt(vs[i].x * 50), Mathf.RoundToInt(vs[i].y * 20), Mathf.RoundToInt(vs[i].z * 50)); if (!vid.TryGetValue(key, out int id)) { id = vid.Count; vid[key] = id; } vmap[i] = id; }
                var edge = new Dictionary<(int, int), int>(); for (int t2 = 0; t2 < T; t2++) for (int e = 0; e < 3; e++) { int a = vmap[ix[t2 * 3 + e]], b2 = vmap[ix[t2 * 3 + (e + 1) % 3]]; var key = a < b2 ? (a, b2) : (b2, a); if (edge.TryGetValue(key, out int other)) { int ra = Find(t2), rb = Find(other); if (ra != rb) par[ra] = rb; } else edge[key] = t2; }
                var comp = new Dictionary<int, (float area, Vector3 sum, Vector3 mn, Vector3 mx, int rep)>();
                for (int t2 = 0; t2 < T; t2++) { Vector3 a = vs[ix[t2 * 3]], b2 = vs[ix[t2 * 3 + 1]], c = vs[ix[t2 * 3 + 2]]; float ar = Vector3.Cross(b2 - a, c - a).magnitude / 2; var cen = (a + b2 + c) / 3; int r = Find(t2); if (!comp.TryGetValue(r, out var v)) v = (0, Vector3.zero, cen, cen, t2); comp[r] = (v.area + ar, v.sum + cen * ar, Vector3.Min(v.mn, Vector3.Min(a, Vector3.Min(b2, c))), Vector3.Max(v.mx, Vector3.Max(a, Vector3.Max(b2, c))), v.rep); }
                var cells = new List<(string n, Bounds b)>(); var map = GameObject.Find("U_Map"); if (map) foreach (Transform fl in map.transform) foreach (Transform cell in fl) { var rs = cell.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue; var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); cells.Add((cell.name, bb)); }
                string CellAt(Vector3 p) { string best = "?"; float bv = 1e12f; foreach (var (n, b2) in cells) { if (!b2.Contains(p + Vector3.up * .5f)) continue; float v = b2.size.x * b2.size.y * b2.size.z; if (v < bv) { bv = v; best = n; } } return best; }
                int nComp = comp.Count, nBad = 0; float badArea = 0, total = 0; var rows = new List<(float area, string s)>();
                foreach (var kv in comp)
                {
                    var v = kv.Value; total += v.area; if (v.area < minArea) continue; var cen = v.sum / v.area; int f = StoreyOf(cen.y); float up = v.mn.y - FY[f]; if (up > .25f && v.mx.y - v.mn.y < .3f && v.area < 12) continue;
                    int t2 = v.rep; var rep = (vs[ix[t2 * 3]] + vs[ix[t2 * 3 + 1]] + vs[ix[t2 * 3 + 2]]) / 3; if (net.FromStart(rep) >= 0) continue;
                    nBad++; badArea += v.area; rows.Add((v.area, $"{v.area,6:0.0}㎡  {FloorKo[f]} {CellAt(cen)}  가운데 {P3(cen)}  범위 x {v.mn.x:0.0}~{v.mx.x:0.0}, z {v.mn.z:0.0}~{v.mx.z:0.0}, 바닥에서 {up:0.00}m"));
                }
                o.Add($"길찾기 바닥 {total:0}㎡, 덩어리 {nComp}개 가운데 못 가는 것 {nBad}개 {badArea:0}㎡ (넓이 {minArea}㎡ 이상, 가구 위 제외)  [{sw.ElapsedMilliseconds / 1000}s]"); o.AddRange(rows.OrderByDescending(r => r.area).Select(r => r.s));
            }
            finally { net.Dispose(); }
            Out("mapislands.txt", o); return string.Join("\n", o.Take(120));
        }

        // 못 가는 바닥 지우기: 구운 뒤 시작 자리와 이어지지 않는 덩어리(넓이 minArea 이상)를 "굽지 않을 상자"로 UniNav 에 적고 다시 굽는다.
        //   상자가 닿는 바닥까지 지우면(닿는 넓이가 줄면) 그 상자는 버린다. 괴물 자리를 길찾기 바닥에서 아무 데나 뽑아도 못 가는 곳이 걸리지 않게 하려는 것이다.
        public static string MapNavClean(float minArea)
        {
            MapOpen(); var o = new List<string>(); var scene = SceneManager.GetActiveScene(); var nav = UnityEngine.Object.FindAnyObjectByType<HN.UniNav>(FindObjectsInactive.Include); if (!nav) return "UniNav 가 없음 (MapNav 먼저)";
            (float reach, List<Bounds> isl) Scan()
            {
                var net = NavNet.Open(out var err); if (net == null) return (-1, null); var isl = new List<Bounds>(); float reach = 0;
                try
                {
                    var tri = NavMesh.CalculateTriangulation(); var vs = tri.vertices; var ix = tri.indices; int T = ix.Length / 3; var par = new int[T]; for (int i = 0; i < T; i++) par[i] = i; int Find(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
                    var vid = new Dictionary<(int, int, int), int>(); var vmap = new int[vs.Length]; for (int i = 0; i < vs.Length; i++) { var key = (Mathf.RoundToInt(vs[i].x * 50), Mathf.RoundToInt(vs[i].y * 20), Mathf.RoundToInt(vs[i].z * 50)); if (!vid.TryGetValue(key, out int id)) { id = vid.Count; vid[key] = id; } vmap[i] = id; }
                    var edge = new Dictionary<(int, int), int>(); for (int t2 = 0; t2 < T; t2++) for (int e = 0; e < 3; e++) { int a = vmap[ix[t2 * 3 + e]], b2 = vmap[ix[t2 * 3 + (e + 1) % 3]]; var key = a < b2 ? (a, b2) : (b2, a); if (edge.TryGetValue(key, out int other)) { int ra = Find(t2), rb = Find(other); if (ra != rb) par[ra] = rb; } else edge[key] = t2; }
                    var comp = new Dictionary<int, (float area, Bounds b, int rep)>();
                    for (int t2 = 0; t2 < T; t2++) { Vector3 a = vs[ix[t2 * 3]], b2 = vs[ix[t2 * 3 + 1]], c = vs[ix[t2 * 3 + 2]]; float ar = Vector3.Cross(b2 - a, c - a).magnitude / 2; int r = Find(t2); if (!comp.TryGetValue(r, out var v)) v = (0, new Bounds(a, Vector3.zero), t2); var bb = v.b; bb.Encapsulate(a); bb.Encapsulate(b2); bb.Encapsulate(c); comp[r] = (v.area + ar, bb, v.rep); }
                    foreach (var v in comp.Values) { int t2 = v.rep; var rep = (vs[ix[t2 * 3]] + vs[ix[t2 * 3 + 1]] + vs[ix[t2 * 3 + 2]]) / 3; if (net.FromStart(rep) >= 0) reach += v.area; else if (v.area >= minArea) isl.Add(v.b); }
                }
                finally { net.Dispose(); }
                return (reach, isl);
            }
            var (r0, isl0) = Scan(); if (isl0 == null) return "길찾기 바닥이 없음"; if (isl0.Count == 0) return $"못 가는 바닥 없음 (닿는 바닥 {r0:0}㎡)";
            var boxes = new List<Bounds>(nav.noWalk ?? Array.Empty<Bounds>()); int before = boxes.Count; foreach (var b in isl0) { var e = b; e.SetMinMax(b.min - new Vector3(.15f, .35f, .15f), b.max + new Vector3(.15f, .6f, .15f)); boxes.Add(e); }
            nav.noWalk = boxes.ToArray(); EditorUtility.SetDirty(nav); EditorSceneManager.MarkSceneDirty(scene); o.Add(Hanul.EditorTools.UniTools.BakeNav());
            var (r1, isl1) = Scan();
            // 닿는 바닥이 줄었으면 새 상자를 하나씩 빼 보며 범인을 찾는다
            if (r1 < r0 - .5f)
            {
                o.Add($"!! 닿는 바닥이 줄어듦 {r0:0.0} → {r1:0.0}㎡: 상자를 하나씩 확인"); var keep = boxes.Take(before).ToList();
                foreach (var b in boxes.Skip(before)) { keep.Add(b); nav.noWalk = keep.ToArray(); Hanul.EditorTools.UniTools.BakeNav(); var (r2, _) = Scan(); if (r2 < r0 - .5f) { keep.RemoveAt(keep.Count - 1); o.Add($"   버림: {P3(b.center)} 크기 {P3(b.size)}"); } }
                nav.noWalk = keep.ToArray(); EditorUtility.SetDirty(nav); o.Add(Hanul.EditorTools.UniTools.BakeNav()); (r1, isl1) = Scan();
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            o.Insert(0, $"못 가는 바닥 {isl0.Count}곳을 굽지 않게 함 → 남은 것 {isl1.Count}곳, 닿는 바닥 {r0:0.0} → {r1:0.0}㎡, 굽지 않을 상자 {nav.noWalk.Length}개"); return string.Join("\n", o);
        }

        // 그 높이가 속한 층 (바닥에서 0.5m 아래까지는 그 층으로 본다)
        public static int StoreyOf(float y) { int f = 0; for (int i = 0; i < 13; i++) if (FY[i] <= y + .5f) f = i; return f; }

        // 손이 닿는가: 물건 둘레의 설 자리에서, 서거나 앉은 눈높이로 광선을 쏘아 그 물건이 맨 먼저 맞아야 하고(게임의 E 와 같은 규칙), 그 자리까지 걸어갈 수 있어야 한다.
        //   닿으면 null, 아니면 까닭. stands = 걸어갈 수 있는 설 자리 가운데 보이는 것(가까운 순)
        static string Reach(NavNet net, Component comp, Type owner, float range, bool triggers, List<Vector3> stands = null)
        {
            var t = comp.transform; if (!comp.gameObject.activeInHierarchy) return null;
            var cols = t.GetComponentsInChildren<Collider>(false).Where(c => c.enabled && (triggers || !c.isTrigger)).ToArray(); if (cols.Length == 0) return "부딪힘 상자가 없어 누를 수 없음";
            var targets = cols.Select(c => c.bounds.center).ToList(); bool anyStand = false, anySee = false; var cands = new List<(float d, Vector3 nav)>();
            foreach (var ip in targets.Take(2)) foreach (float r in new[] { .45f, .8f, 1.2f, 1.6f, 2.0f, 2.5f }) for (int a = 0; a < 12; a++)
            {
                float ang = a * Mathf.PI / 6 + r; var top = new Vector3(ip.x + Mathf.Cos(ang) * r, ip.y + .3f, ip.z + Mathf.Sin(ang) * r);
                if (!Physics.Raycast(top, Vector3.down, out var g, 3.2f, ~0, QueryTriggerInteraction.Ignore)) continue; if (!NavMesh.SamplePosition(g.point, out var nh, .3f, NavMesh.AllAreas)) continue; anyStand = true;
                foreach (float eyeH in new[] { 1.6f, .85f })
                {
                    var eye = nh.position + Vector3.up * eyeH; bool seen = false; float dBest = 99;
                    foreach (var tp in targets)
                    {
                        var dir = tp - eye; float dist = dir.magnitude; if (dist > range - .05f) continue;
                        if (Physics.Raycast(eye, dir / dist, out var hit, range, ~0, triggers ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent(owner) == comp) { seen = true; dBest = Mathf.Min(dBest, hit.distance); }
                    }
                    if (seen) { anySee = true; cands.Add((dBest, nh.position)); break; }
                }
            }
            if (!anyStand) return "둘레 2.5m 안에 설 바닥이 없음"; if (!anySee) return $"설 자리는 있으나 {range:0.0}m 안에서 보이지 않음(가려짐)";
            int tries = 0; bool ok = false; foreach (var c in cands.OrderBy(c => c.d)) { if (tries++ >= 60) break; if (net.FromStart(c.nav) >= 0) { ok = true; if (stands == null) break; stands.Add(c.nav); } }
            return ok ? null : "보이는 자리까지 걸어갈 수 없음";
        }

        // 굽고 난 뒤의 손질 (장면을 고쳐 저장한다):
        //   1) 숨는 곳의 "나올 자리"가 걸어서 닿는 바닥 위가 아니면(가구 틈, 벽 속) 가장 가까운 닿는 바닥으로 옮긴다. 나온 사람이 가구에 끼지 않게.
        //   2) 숨는 상자가 커튼·가구에 가려 어디서도 조준할 수 없으면, 가리는 물건 바로 앞에 손잡이 상자를 하나 더 단다(그 물건을 보고 E).
        public static string MapFixHides()
        {
            MapOpen(); var net = NavNet.Open(out var err); if (net == null) return err; var o = new List<string>(); int moved = 0, handles = 0, bad = 0; var scene = SceneManager.GetActiveScene();
            try
            {
                foreach (var h in UnityEngine.Object.FindObjectsByType<OOS.HideSpot>(FindObjectsInactive.Include).OrderBy(x => Top(x.transform) + x.spotName))
                {
                    string who = $"{Top(h.transform)} '{h.spotName}'"; var ex = h.exitPoint.position; var hp = h.GetComponent<Collider>() ? h.GetComponent<Collider>().bounds.center : h.transform.position;
                    // 1) 나올 자리
                    bool exOk = NavMesh.SamplePosition(ex, out var eh, .3f, NavMesh.AllAreas) && Mathf.Abs(eh.position.y - ex.y) < .45f && net.FromStart(eh.position) >= 0;
                    if (!exOk)
                    {
                        Vector3 best = ex; float bs = 1e9f;
                        foreach (var c0 in new[] { ex, new Vector3(hp.x, ex.y, hp.z) }) foreach (float r in new[] { .3f, .6f, .9f, 1.2f, 1.5f, 1.8f, 2.1f, 2.4f }) for (int a = 0; a < 16; a++)
                        {
                            float ang = a * Mathf.PI / 8; var top = new Vector3(c0.x + Mathf.Cos(ang) * r, ex.y + .6f, c0.z + Mathf.Sin(ang) * r); if (!Physics.Raycast(top, Vector3.down, out var g, 1.6f, ~0, QueryTriggerInteraction.Ignore)) continue; if (!NavMesh.SamplePosition(g.point, out var nh, .25f, NavMesh.AllAreas)) continue;
                            float sc = Vector3.Distance(nh.position, ex) + .5f * Vector3.Distance(nh.position, new Vector3(hp.x, nh.position.y, hp.z)); if (sc >= bs) continue; if (net.FromStart(nh.position) < 0) continue; bs = sc; best = nh.position;
                        }
                        if (bs < 1e9f) { float d = Vector3.Distance(best, ex); Undo.RecordObject(h.exitPoint, "exit"); h.exitPoint.position = best; EditorUtility.SetDirty(h.exitPoint); moved++; o.Add($"나올 자리 옮김: {who} {d:0.00}m ({P3(ex)} → {P3(best)})"); ex = best; }
                        else { bad++; o.Add($"!! 나올 자리를 못 찾음: {who} @{P3(ex)}"); }
                    }
                    // 2) 조준
                    var stands = new List<Vector3>(); var why = Reach(net, h, typeof(OOS.HideSpot), 2.2f, true, stands); if (why == null) continue;
                    // 가려졌다: 걸어갈 수 있는 설 자리 가운데 나올 자리에 가까운 곳에서 숨는 곳 쪽을 보고, 처음 가리는 물건 앞에 손잡이를 둔다
                    Vector3 stand = ex; bool found = false; float bd = 1e9f;
                    foreach (float r in new[] { 0f, .4f, .8f, 1.2f, 1.6f, 2.0f, 2.4f, 2.8f }) for (int a = 0; a < (r == 0 ? 1 : 12); a++)
                    {
                        float ang = a * Mathf.PI / 6; var top = new Vector3(ex.x + Mathf.Cos(ang) * r, ex.y + .6f, ex.z + Mathf.Sin(ang) * r); if (!Physics.Raycast(top, Vector3.down, out var g, 1.6f, ~0, QueryTriggerInteraction.Ignore)) continue; if (!NavMesh.SamplePosition(g.point, out var nh, .25f, NavMesh.AllAreas)) continue;
                        float d = Vector3.Distance(nh.position, new Vector3(hp.x, nh.position.y, hp.z)); if (d < .6f || d >= bd) continue; if (net.FromStart(nh.position) < 0) continue; bd = d; stand = nh.position; found = true;
                    }
                    if (!found) { bad++; o.Add($"!! 조준할 자리가 없음: {who} ({why})"); continue; }
                    var eye = stand + Vector3.up * 1.6f; var aim = new Vector3(hp.x, Mathf.Clamp(hp.y, stand.y + .7f, stand.y + 1.5f), hp.z); var dir = (aim - eye).normalized; float reach = Mathf.Min(1.7f, Vector3.Distance(eye, aim) - .1f);
                    Vector3 at = Physics.Raycast(eye, dir, out var hit, reach, ~0, QueryTriggerInteraction.Ignore) ? hit.point - dir * .12f : eye + dir * reach;
                    var bc = h.gameObject.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.center = h.transform.InverseTransformPoint(at); bc.size = new Vector3(.5f, 1.0f, .5f); EditorUtility.SetDirty(h.gameObject); handles++; Physics.SyncTransforms();
                    var again = Reach(net, h, typeof(OOS.HideSpot), 2.2f, true); o.Add($"손잡이 상자 추가: {who} @{P3(at)} (설 자리 {P3(stand)}에서 {bd:0.0}m) → {(again == null ? "조준됨" : "!! 여전히 " + again)}"); if (again != null) bad++;
                }
                o.Insert(0, $"숨는 곳 손질: 나올 자리 옮김 {moved}, 손잡이 상자 {handles}, 남은 문제 {bad}");
                if (moved + handles > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
            }
            finally { net.Dispose(); }
            Out("mapfixhides.txt", o); return string.Join("\n", o.Take(60));
        }

        public static string MapCheck(string opt)
        {
            MapOpen(); var net = NavNet.Open(out var err); if (net == null) return err; var o = new List<string>(); var bad = new List<string>(); var sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                var start = net.start;
                (bool ok, float len, Vector3 at) To(Vector3 p, float reach)
                {
                    if (!NavMesh.SamplePosition(p, out var h, reach, NavMesh.AllAreas)) return (false, -1, p); float l = net.FromStart(h.position); return (l >= 0, l >= 0 ? l : 0, h.position);
                }
                o.Add($"경유점 {net.H}개 (계단참 {net.stairHubs}개 포함), 시작에서 닿는 경유점 {net.ReachableHubs()}개");

                // 문: 앞뒤 0.9m 사이를 걸어서 지날 수 있는가
                int nd = 0; foreach (var d in UnityEngine.Object.FindObjectsByType<HN.UniDoor>(FindObjectsInactive.Include))
                {
                    nd++; var t = d.transform; Vector3 a = t.position - t.forward * .9f, b = t.position + t.forward * .9f; bool sa = NavMesh.SamplePosition(a, out var ha, .6f, NavMesh.AllAreas), sb = NavMesh.SamplePosition(b, out var hb, .6f, NavMesh.AllAreas);
                    if (!sa || !sb) { bad.Add($"문 {Top(t)} @{P3(t.position)}: 문 {(!sa ? "앞" : "뒤")}에 바닥 없음"); continue; }
                    float l = net.Direct(ha.position, hb.position); if (l < 0 || l > 4.5f) bad.Add($"문 {Top(t)} @{P3(t.position)}: 지나갈 수 없음 ({l:0.0}m)");
                    if (net.FromStart(ha.position) < 0 || net.FromStart(hb.position) < 0) bad.Add($"문 {Top(t)} @{P3(t.position)}: 시작 자리에서 문 {(net.FromStart(ha.position) < 0 ? "앞" : "뒤")}으로 올 수 없음");
                    var whyD = Reach(net, d, typeof(HN.UniDoor), 2.2f, true); if (whyD != null) bad.Add($"문 {Top(t)} @{P3(t.position)}: {whyD}");
                }
                var world = UnityEngine.Object.FindAnyObjectByType<HN.UniWorld>(FindObjectsInactive.Include);
                int nh2 = 0; foreach (var h in UnityEngine.Object.FindObjectsByType<OOS.HideSpot>(FindObjectsInactive.Include))
                {
                    // 숨는 상자(와 손잡이 상자)는 제 칸 안에 있어야 한다: 벽 밖으로 나가면 복도에서 벽을 보고도 "숨기"가 뜬다
                    if (world)
                    {
                        var hq = h.transform.position; /* 숨는 상자의 가운데. 숨는 점은 낮은 곳에서 바닥 밑으로 내려가 있어 아래층 칸으로 잘못 짚인다 */ int ci = -1; float ba = 1e12f; for (int i = 0; i < world.cells.Length; i++) foreach (var b0 in world.cells[i].boxes) { var e = b0; e.Expand(new Vector3(.5f, .6f, .5f)); if (!e.Contains(hq)) continue; float ar = b0.size.x * b0.size.z; if (ar < ba) { ba = ar; ci = i; } }
                        if (ci < 0) bad.Add($"숨는 곳 {Top(h.transform)} '{h.spotName}' @{P3(hq)}: 어느 칸에도 들어 있지 않음");
                        else foreach (var bc in h.GetComponents<BoxCollider>())
                        {
                            var wb = bc.bounds; bool inside = true; foreach (float cx in new[] { wb.min.x, wb.max.x }) foreach (float cz in new[] { wb.min.z, wb.max.z }) { bool any = false; foreach (var b0 in world.cells[ci].boxes) if (cx >= b0.min.x - .03f && cx <= b0.max.x + .03f && cz >= b0.min.z - .03f && cz <= b0.max.z + .03f) { any = true; break; } if (!any) inside = false; }
                            if (!inside) bad.Add($"숨는 곳 {Top(h.transform)} '{h.spotName}': 상자가 제 칸({world.cells[ci].name}) 밖으로 나감 x {wb.min.x:0.00}~{wb.max.x:0.00}, z {wb.min.z:0.00}~{wb.max.z:0.00}");
                        }
                    }
                    nh2++; var ex = h.exitPoint.position; bool exOk = NavMesh.SamplePosition(ex, out var eh, .3f, NavMesh.AllAreas) && Mathf.Abs(eh.position.y - ex.y) < .45f; if (!exOk) bad.Add($"숨는 곳 {Top(h.transform)} '{h.spotName}' 나올 자리 @{P3(ex)}: 바닥 없음(물건 위거나 벽 속)"); else if (net.FromStart(eh.position) < 0) bad.Add($"숨는 곳 {Top(h.transform)} '{h.spotName}' 나올 자리 @{P3(ex)}: 갈 수 없음");
                    var hp = h.hidePoint.position; float dd = Vector3.Distance(new Vector3(hp.x, 0, hp.z), new Vector3(ex.x, 0, ex.z)); if (dd > 2.2f) o.Add($"참고: 숨는 곳 {Top(h.transform)} '{h.spotName}' 나올 자리가 {dd:0.0}m 떨어짐");
                    var why = Reach(net, h, typeof(OOS.HideSpot), 2.2f, true); if (why != null) bad.Add($"숨는 곳 {Top(h.transform)} '{h.spotName}' @{P3(h.transform.position)}: {why}");
                }
                int nb = 0, nfz = 0, nn = 0, off = 0; foreach (var it in UnityEngine.Object.FindObjectsByType<OOS.MarketInteractable>(FindObjectsInactive.Include))
                {
                    var p = it.transform.position; bool fuse = it.kind == OOS.MarketInteractable.Kind.Fuse; if (fuse) nfz++; else if (it.kind == OOS.MarketInteractable.Kind.Battery) nb++; if (!it.gameObject.activeInHierarchy) { off++; continue; }
                    var why = Reach(net, it, typeof(OOS.MarketInteractable), 2.2f, false); if (why != null) bad.Add($"{it.kind} {Top(it.transform)} @{P3(p)}: {why}");
                    if (fuse) { var r = To(p, 2.5f); o.Add($"퓨즈 {Top(it.transform)}: 시작에서 {(r.ok ? r.len.ToString("0") + "m" : "길 없음")}"); }
                }
                foreach (var n in UnityEngine.Object.FindObjectsByType<HN.UniNote>(FindObjectsInactive.Include)) { nn++; var why = Reach(net, n, typeof(HN.UniNote), 2.2f, true); if (why != null) bad.Add($"메모 '{n.title}' @{P3(n.transform.position)}: {why}"); }
                int nbt = 0; foreach (var b in UnityEngine.Object.FindObjectsByType<HN.UniElevatorButton>(FindObjectsInactive.Include)) { if (b.inCar) continue; nbt++; var why = Reach(net, b, typeof(HN.UniElevatorButton), 2.2f, true); if (why != null) bad.Add($"엘리베이터 단추 {b.floor}층 @{P3(b.transform.position)}: {why}"); }
                int nbd = 0; foreach (var b in UnityEngine.Object.FindObjectsByType<HN.UniBoard>(FindObjectsInactive.Include)) { nbd++; var why = Reach(net, b, typeof(HN.UniBoard), 2.2f, true); if (why != null) bad.Add($"안내도 @{P3(b.transform.position)}: {why}"); }
                int nlk = 0; foreach (var b in UnityEngine.Object.FindObjectsByType<HN.UniLockedDoor>(FindObjectsInactive.Include)) { nlk++; var why = Reach(net, b, typeof(HN.UniLockedDoor), 2.2f, true); if (why != null) bad.Add($"잠긴 문 {Top(b.transform)} @{P3(b.transform.position)}: {why}"); }

                // 정해 둔 동선의 길이
                var fs = UnityEngine.Object.FindObjectsByType<HN.UniFuseSpot>(FindObjectsInactive.Include).ToDictionary(f => f.id, f => f.transform.position); var order = new[] { "B107", "103", "301", "601", "1201" }; Vector3 cur = start; float total = 0; var legs = new List<string>();
                foreach (var id in order)
                {
                    if (!fs.TryGetValue(id, out var p)) { legs.Add(id + " 없음"); continue; } if (!NavMesh.SamplePosition(p, out var h, 2.5f, NavMesh.AllAreas)) { legs.Add(id + " 바닥 없음"); continue; }
                    float l = net.Dist(cur, h.position); legs.Add($"{id} {(l >= 0 ? l.ToString("0") + "m" : "길 없음")}"); if (l >= 0) { total += l; cur = h.position; }
                }
                float back = net.Dist(cur, start); legs.Add($"정문(걸어서) {(back >= 0 ? back.ToString("0") + "m" : "길 없음")}");
                o.Insert(0, $"검사: 문 {nd}, 잠긴 문 {nlk}, 숨는 곳 {nh2}, 건전지 {nb}, 퓨즈 {nfz}, 메모 {nn}, 단추 {nbt}, 안내도 {nbd} (꺼진 것 {off}) → 문제 {bad.Count}  [{sw.ElapsedMilliseconds / 1000}s]");
                o.Insert(1, $"동선: {string.Join(" → ", legs)} / 퓨즈 다섯 개까지 {total:0}m = 걷기 {total / 2.2f / 60:0.0}분, 뛰기 {total / 5.5f / 60:0.0}분 (찾는 시간, 엘리베이터 빼고)");
                // 막아 둔 계단이 정말 막혔는지: 층 사이를 바로 오르는 길이 없어야 한다
                (string n, Vector3 a, Vector3 b)[] blocks = { ("서쪽 계단 3↔4", new Vector3(-63.5f, FY[3], 16f), new Vector3(-63.5f, FY[4], 16f)), ("동쪽 계단 5↔6", new Vector3(63.5f, FY[5], 16f), new Vector3(63.5f, FY[6], 16f)), ("동쪽 계단 1↔2", new Vector3(61.2f, FY[1], 13f), new Vector3(63.5f, FY[2], 16f)) };
                foreach (var bl in blocks)
                {
                    if (!NavMesh.SamplePosition(bl.a, out var ha, 2.5f, NavMesh.AllAreas) || !NavMesh.SamplePosition(bl.b, out var hb, 2.5f, NavMesh.AllAreas)) { o.Add($"{bl.n}: 바닥을 못 찾음"); continue; }
                    float l = net.Dist(ha.position, hb.position); o.Add($"{bl.n}: {(l < 0 ? "길 없음(완전히 끊김)" : l < 40 ? $"!! 막히지 않음 ({l:0}m)" : $"돌아가야 함 ({l:0}m)")}"); if (l >= 0 && l < 40) bad.Add($"{bl.n}: 막혀야 하는데 {l:0}m 로 지나감");
                }
                // 층과 층을 잇는 길 (계단): 아래층 경유점에서 윗층 경유점까지 가장 짧은 것
                var fl = new List<string>(); for (int f = 0; f < 12; f++) { float best = NavNet.INF; for (int i = 0; i < net.H; i++) for (int j = 0; j < net.H; j++) if (net.hubF[i] == f && net.hubF[j] == f + 1 && net.D[i, j] < best) best = net.D[i, j]; fl.Add($"{FloorKo[f]}→{FloorKo[f + 1]} {(best >= NavNet.INF ? "끊김" : best.ToString("0") + "m")}"); if (best >= NavNet.INF) bad.Add($"층 사이 길 끊김: {FloorKo[f]}→{FloorKo[f + 1]}"); }
                o.Add("층 사이: " + string.Join(", ", fl));
            }
            finally { net.Dispose(); }
            o.AddRange(bad.OrderBy(q => q)); Out("mapcheck.txt", o); return string.Join("\n", o.Take(opt == "all" ? 400 : 90));
        }

        // 짓기 → 길찾기 바닥 굽기 → 숨는 곳 손질 → 검사를 한 번에. only·opt 는 MapBuild 와 같다
        public static string MapAll(string only, string opt)
        {
            var o = new List<string>(); o.Add(MapBuild(only, opt)); o.Add("── 길찾기 ──"); o.Add(MapNav()); o.Add(MapNavClean(1f)); o.Add("── 숨는 곳 손질 ──"); o.Add(MapFixHides()); o.Add("── 못 가는 바닥 ──"); o.Add(MapIslands(1f)); o.Add("── 검사 ──"); o.Add(MapCheck("")); return string.Join("\n", o);
        }
    }
}
