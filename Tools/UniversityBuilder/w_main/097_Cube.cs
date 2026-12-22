using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using HN = Hanul;

// 반사 상자 직접 굽기와 굽기 전 계산.
// 굽기 과정에 반사 상자를 맡기면 상자 254개가 저마다 건물 전체(670만 삼각형)를 여섯 번씩 그려서 그래픽 장치가 멈춘다(2026-12-19 시험에서 확인).
// 그래서 반사 상자는 Custom 으로 두어 굽기 과정에서 빼고, 가까운 칸만 켠 채로 하나씩 직접 굽는다.
namespace HanulBuild
{
    public static partial class Uni
    {
        public const string CubeDir = MapDir + "/Reflection";
        static List<ReflectionProbe> AllCubes() => UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include).OrderBy(p => PathOf(p.transform)).ToList();
        static string PathOf(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
        static Transform CellRootOf(Transform t, Transform map) { while (t.parent && t.parent != map) t = t.parent; return t.parent == map ? t : null; }

        // 굽기 과정이 반사 상자를 건드리지 않게 한다
        public static string MapCubesCustom()
        {
            MapOpen(); int n = 0; foreach (var p in AllCubes()) { if (p.mode != ReflectionProbeMode.Custom) { p.mode = ReflectionProbeMode.Custom; n++; } var b = p.size; p.farClipPlane = Mathf.Clamp(Mathf.Max(b.x, b.z) * .75f + 3f, 8f, 45f); EditorUtility.SetDirty(p); }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes(); return $"반사 상자 {n}개를 직접 굽기로 바꿈";
        }

        // 굽기 전 계산: 빛 지도에 올라가는 면의 넓이와, 촘촘함별 화소 수
        public static string MapTexels()
        {
            MapOpen(); double area = 0; int n = 0, nsmall = 0; var per = new Dictionary<string, double>(); var map = GameObject.Find("U_Map").transform;
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                var fl = GameObjectUtility.GetStaticEditorFlags(r.gameObject); if ((fl & StaticEditorFlags.ContributeGI) == 0 || r.receiveGI != ReceiveGI.Lightmaps) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                var m = mf.sharedMesh; var v = m.vertices; var t = m.triangles; var l2w = r.transform.localToWorldMatrix; double a = 0; for (int i = 0; i < t.Length; i += 3) { var p0 = l2w.MultiplyPoint3x4(v[t[i]]); var p1 = l2w.MultiplyPoint3x4(v[t[i + 1]]); var p2 = l2w.MultiplyPoint3x4(v[t[i + 2]]); a += Vector3.Cross(p1 - p0, p2 - p0).magnitude * .5; }
                a *= r.scaleInLightmap * r.scaleInLightmap; area += a; n++; if (a < 1) nsmall++; var c = CellRootOf(r.transform, map); string key = c ? c.name.Split(' ')[0] : "?"; per[key] = per.TryGetValue(key, out var q) ? q + a : a;
            }
            var o = new List<string> { $"빛 지도를 받는 물체 {n}개 (1㎡ 미만 {nsmall}개), 넓이 {area:0}㎡" };
            foreach (float res in new[] { 2f, 4f, 6f, 8f }) { double tex = area * res * res; o.Add($"  {res}화소/m → {tex / 1e6:0.0}백만 화소 ≈ 2048 지도 {tex / (2048.0 * 2048 * .72):0.0}장 (채움 72% 가정)"); }
            o.Add("넓은 칸: " + string.Join(", ", per.OrderByDescending(k => k.Value).Take(14).Select(k => $"{k.Key} {k.Value:0}"))); return string.Join("\n", o);
        }

        // 굽기 시험: 고른 층만 켜 놓고 굽는 데 걸리는 시간을 잰다 (저장하지 않고, 끝나면 장면을 다시 연다)
        // floors = "F03,F04", winRange = 창 빛이 닿는 거리(0 이면 그대로), lampScale = 창이 아닌 등의 거리 배율
        public static string MapBakeTry(string floors, float res, int size, int direct, int indirect, int bounces, float winRange, string opt)
        {
            if (Lightmapping.isRunning) return "이미 굽는 중"; var sc = EditorSceneManager.OpenScene(MapScene, OpenSceneMode.Single); var map = GameObject.Find("U_Map").transform; var keep = floors.Split(','); int on = 0;
            foreach (Transform c in map) { bool k = floors == "" || keep.Any(f => c.name.StartsWith(f)) || c.name.StartsWith("Moon"); c.gameObject.SetActive(k); if (k) on++; }
            int nl = 0, nw = 0; foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) { if (l.lightmapBakeType != LightmapBakeType.Baked || l.type == LightType.Directional) continue; nl++; if (l.type == LightType.Rectangle) { nw++; if (winRange > 0) l.range = winRange; if (opt.Contains("nowin")) l.enabled = false; } if (opt.Contains("nolamp")) l.enabled = false; }
            var boosted = new List<(Material m, Color c)>(); float boost = 1; foreach (var q in opt.Split(';')) if (q.StartsWith("emit:")) boost = float.Parse(q.Substring(5), System.Globalization.CultureInfo.InvariantCulture);
            if (boost != 1) foreach (var m in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).SelectMany(r => r.sharedMaterials).Where(m => m && m.name.Contains("night")).Distinct()) { var c = m.GetColor("_EmissionColor"); boosted.Add((m, c)); m.SetColor("_EmissionColor", c * boost); }
            foreach (var p in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include)) p.mode = ReflectionProbeMode.Custom;
            Shot.Air(); var s = Shot.Bakery(res, size, direct, indirect, bounces, Shot.Mapper); if (opt.Contains("nofilter")) s.filteringMode = LightingSettings.FilterMode.None; Lightmapping.SetLightingSettingsForScene(sc, s); Lightmapping.Clear();
            var sw = System.Diagnostics.Stopwatch.StartNew(); bool ok = Lightmapping.Bake(); sw.Stop(); int n = LightmapSettings.lightmaps.Length; long b = 0; string dim = ""; foreach (var m in LightmapSettings.lightmaps) if (m.lightmapColor) { var p = AssetDatabase.GetAssetPath(m.lightmapColor); if (File.Exists(p)) b += new FileInfo(p).Length; dim += m.lightmapColor.width + " "; }
            foreach (var (m, c) in boosted) m.SetColor("_EmissionColor", c);
            string r = $"굽기 시험 [{floors}] {res}화소/m 직접 {direct} 간접 {indirect} 튕김 {bounces} 창빛 {winRange}m {opt}: {(ok ? "됨" : "실패")} {sw.Elapsed.TotalSeconds:0}초, 켠 묶음 {on}, 굽는 등 {nl}(창 {nw}), 빛 지도 {n}장 [{dim.Trim()}] {b / 1e6:0.0}MB, 빛 탐지점 {(LightmapSettings.lightProbes ? LightmapSettings.lightProbes.count : 0)}";
            if (opt.Contains("shot")) { foreach (var q in opt.Split(';').Where(x => x.StartsWith("cam:"))) { var a = q.Substring(4).Split('|'); var f = a[1].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); Shot.Take(a[0], new Vector3(f[0], f[1], f[2]), new Vector3(f[3], f[4], f[5]), f.Length > 6 ? f[6] : 70, f.Length > 7 ? f[7] : 0, 1280, 720, f.Length > 8 ? f[8] : 0); } }
            if (!opt.Contains("keep")) { Lightmapping.Clear(); EditorSceneManager.OpenScene(MapScene, OpenSceneMode.Single); }
            File.AppendAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), "..", "notes", "baketry.txt"), DateTime.Now.ToString("HH:mm ") + r + "\n"); return r;
        }

        // 반사 상자 굽기. from 번째부터 count 개 (이름순). 한 번에 조금씩 불러서 그래픽 장치에 숨 돌릴 틈을 준다.
        public static string MapCubes(int from, int count, string opt)
        {
            MapOpen(); Directory.CreateDirectory(CubeDir); var map = GameObject.Find("U_Map").transform; var all = AllCubes();
            // 켜고 끄는 단위: 층 묶음(F00…F12) 밑의 칸 하나하나. 층 묶음이 아닌 것(엘리베이터 칸, 달)은 그대로 둔다
            var roots = new List<Transform>(); foreach (Transform f in map) { if (f.name.Length > 3 && f.name[0] == 'F' && char.IsDigit(f.name[1]) && char.IsDigit(f.name[2])) foreach (Transform c in f) roots.Add(c); } var rb = new Dictionary<Transform, Bounds>();
            foreach (var c in roots) { var rs = c.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var q in rs) b.Encapsulate(q.bounds); rb[c] = b; }
            var was = roots.ToDictionary(c => c, c => c.gameObject.activeSelf); int done = 0, fail = 0; long bytes = 0; var sw = System.Diagnostics.Stopwatch.StartNew(); var names = new List<string>();
            try
            {
                for (int i = from; i < Mathf.Min(all.Count, from + count); i++)
                {
                    var p = all[i]; Transform cell = roots.FirstOrDefault(c => p.transform.IsChildOf(c)); var box = new Bounds(p.transform.position + p.center, p.size + Vector3.one * 5f);
                    foreach (var c in roots) { bool on = c == cell || !rb.ContainsKey(c) || rb[c].Intersects(box); if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }
                    string id = (cell ? cell.name.Split(' ')[0] : "X") + "_" + i.ToString("000"); string path = $"{CubeDir}/R_{id}.exr"; p.mode = ReflectionProbeMode.Custom;
                    if (!Lightmapping.BakeReflectionProbe(p, path)) { fail++; names.Add("실패 " + id); continue; }
                    var tex = AssetDatabase.LoadAssetAtPath<Cubemap>(path); if (!tex) { AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); tex = AssetDatabase.LoadAssetAtPath<Cubemap>(path); }
                    if (tex) { p.customBakedTexture = tex; EditorUtility.SetDirty(p); done++; bytes += new FileInfo(path).Length; } else { fail++; names.Add("그림 없음 " + id); }
                }
            }
            finally { foreach (var c in roots) if (c.gameObject.activeSelf != was[c]) c.gameObject.SetActive(was[c]); }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); if (opt != "nosave") EditorSceneManager.SaveOpenScenes();
            return $"반사 상자 {from}~{Mathf.Min(all.Count, from + count) - 1} / 전체 {all.Count}: 구움 {done}, 실패 {fail}, {bytes / 1024}KB, {sw.Elapsed.TotalSeconds:0.0}초 {string.Join(", ", names.Take(8))}";
        }
    }
}
