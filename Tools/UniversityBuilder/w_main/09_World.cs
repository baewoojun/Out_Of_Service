using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// 층 조립과 시험 장면(복도·계단·로비)
namespace HanulBuild
{
    public static partial class Uni
    {
        // 홀 다각형을 빛 탐지점·반사 상자로 나눈다. 긴 복도는 18m 씩
        public static List<Bounds> Boxes(Vector2[] poly, float y, float H, float max = 18) { var o = new List<Bounds>(); foreach (var r in Rects(Inset(poly, TK))) { float w = r.x1 - r.x0, d = r.z1 - r.z0; int nx = Mathf.Max(1, Mathf.CeilToInt(w / max)), nz = Mathf.Max(1, Mathf.CeilToInt(d / max)); for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { var b = new Bounds(); b.SetMinMax(V(r.x0 + w * i / nx, y, r.z0 + d * j / nz), V(r.x0 + w * (i + 1) / nx, y + H, r.z0 + d * (j + 1) / nz)); o.Add(b); } } return o; }
        public static List<Bounds> Boxes(Shaft q, int f) { var b = new Bounds(); float y = FY[f], h = f == q.hi ? q.Top(f) : q.Rise(f); b.SetMinMax(V(q.xi0, y, q.zi0), V(q.xi1, y + h, f == q.hi ? q.zl : q.zi1)); return new() { b }; }
    }
    public static class Site
    {
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static float N(string s) => float.Parse(s, CultureInfo.InvariantCulture); static Vector3 V3(string s) { var c = s.Split(','); return V(N(c[0]), N(c[1]), N(c[2])); }
        public static (Transform t, int f, List<Bounds> b) Make(string q, Transform floor = null)
        {
            if (q == "L") { var t = (Transform)typeof(Uni).GetMethod("BuildLobby")?.Invoke(null, new object[] { floor }); var b = new Bounds(); b.SetMinMax(V(-13.4f, 0, 0), V(13.4f, 8.7f, 17.4f)); return (t, 1, new() { b }); }
            if (q.StartsWith("S:")) { var s = q[2..]; var sh = Uni.Shafts.First(x => s.StartsWith(x.id) && int.TryParse(s[x.id.Length..], out _)); int f = int.Parse(s[sh.id.Length..]); return (Uni.BuildStairs(sh, f, floor), f, Uni.Boxes(sh, f)); }
            var h = Uni.Halls.FirstOrDefault(x => x.id == q); if (h != null) return (Uni.BuildHall(h, floor), h.fl, Uni.Boxes(h.poly, Uni.FY[h.fl], h.st.H));
            var r = Uni.R(q); var g = Uni.BuildRoom(r, floor); var bb = new Bounds(); bb.SetMinMax(V(r.x0 + .1f, Uni.FY[r.fl], r.z0 + .1f), V(r.x1 - .1f, Uni.FY[r.fl] + 2.8f, r.z1 - .1f)); return (g, r.fl, new() { bb });
        }
        // ids: 홀 이름(W3, C1), 계단(S:W3), 로비(L), 방 번호. 찍을 자리는 세계 x,z 와 첫 공간 바닥 기준 높이
        public static string Hall(string ids, string shots, float res)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); var log = new List<string>(); string dir = "Assets/_UT"; Directory.CreateDirectory(dir); AssetDatabase.Refresh(); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Uni.Mats(); Uni.marks.Clear(); Uni.sumTris = 0; Uni.sumInst = 0; Packs.Open(dir + "/PacksH", true); Shot.Air(); float Y = 0; bool first = true;
            foreach (var q0 in ids.Split(',')) { var q = q0.Trim(); long t0 = sw.ElapsedMilliseconds, a = Uni.sumTris; int n = Uni.sumInst; var (t, f, b) = Make(q); if (first) { Y = Uni.FY[f]; first = false; } foreach (var x in b) { Shot.Probes(t, x, 2.4f); Shot.Probe(t, x, 128); } log.Add($"{q}: 삼각형 {Uni.sumTris - a:N0}, 물건 {Uni.sumInst - n}, {sw.ElapsedMilliseconds - t0}ms"); }
            if (res > 0) Shot.Moon(null); else { foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) if (l.lightmapBakeType == LightmapBakeType.Baked && l.type == LightType.Rectangle) l.enabled = false; RenderSettings.ambientLight = new Color(.020f, .026f, .040f); }
            log.Add($"메시 {Packs.saved} 재사용 {Packs.reused} {Packs.bytes / 1e6:0.0}MB"); var sc = SceneManager.GetActiveScene(); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(sc, $"{dir}/hall.unity"); log.Add($"짓기 {sw.ElapsedMilliseconds}ms"); if (res > 0) log.Add(Shot.Bake(res, 2048, 32, 128, 3)); log.Add("표시 " + string.Join(", ", Uni.marks.GroupBy(m => m.type).Select(m => m.Key + " " + m.Count()))); log.Add(Take(shots, Y)); log.Add($"끝 {sw.ElapsedMilliseconds}ms"); return string.Join("\n", log);
        }
        public static string Take(string shots, float Y)
        {
            var l = new List<string>(); foreach (var s in shots.Split(';')) { var q = s.Trim(); if (q == "") continue; int i = q.IndexOf(':'); var nm = q[..i]; var rest = q[(i + 1)..].Split('#'); var pq = rest[0].Split('@'); var ab = pq[0].Split('>'); float fov = pq.Length > 1 ? N(pq[1]) : 75; Vector3 a = V3(ab[0]) + Vector3.up * Y, b = V3(ab[1]) + Vector3.up * Y; if (rest.Contains("flat")) Shot.Flat(nm, a, b, fov); else Shot.Take(nm, a, b, fov, rest.Contains("dark") ? 0 : 1); l.Add(nm); }
            return "찍음 " + string.Join(" ", l);
        }
        // 이미 지어 둔 시험 장면에서 다시 찍기
        public static string Again(string shots, float Y) { if (SceneManager.GetActiveScene().path != "Assets/_UT/hall.unity") EditorSceneManager.OpenScene("Assets/_UT/hall.unity"); return Take(shots, Y); }
    }
}
