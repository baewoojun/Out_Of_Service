using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
namespace HanulBuild
{
    public static partial class Fx
    {
        static Color[][] lmPix; static int lmN;
        static void LoadLm(Func<int, string> path)
        {
            int n = LmCount; lmPix = new Color[n][]; for (int i = 0; i < n; i++) { string tmp = $"{Dir}/tmp_px{i}.exr"; File.Copy(path(i), tmp, true); AssetDatabase.ImportAsset(tmp); var ti = (TextureImporter)AssetImporter.GetAtPath(tmp); ti.sRGBTexture = false; ti.isReadable = true; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None; ti.maxTextureSize = 4096; ti.SaveAndReimport(); var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tmp); lmPix[i] = t.GetPixels(); if (i > 0 && t.width != lmN || t.width != t.height) throw new Exception("빛 그림 크기가 서로 다르다. 이 도구는 크기가 같은 정사각형 그림만 다룬다"); lmN = t.width; AssetDatabase.DeleteAsset(tmp); }
        }
        static Color Px(int i, Vector2 uv) { float x = uv.x * lmN - .5f, y = uv.y * lmN - .5f; int a = Mathf.FloorToInt(x), b = Mathf.FloorToInt(y); float fx = x - a, fy = y - b; Color G(int u, int v) => lmPix[i][Mathf.Clamp(u, 0, lmN - 1) + Mathf.Clamp(v, 0, lmN - 1) * lmN]; return Color.Lerp(Color.Lerp(G(a, b), G(a + 1, b), fx), Color.Lerp(G(a, b + 1), G(a + 1, b + 1), fx), fy); }
        class FloorTri { public Vector2 a, b, c, ua, ub, uc; public int lm; }
        static Dictionary<(int, int, int), List<FloorTri>> floorGrid;
        static bool FloorAt(int f, Vector2 p, out int lm, out Vector2 uv)
        {
            lm = -1; uv = default; if (!floorGrid.TryGetValue((f, Mathf.FloorToInt(p.x / 4), Mathf.FloorToInt(p.y / 4)), out var l)) return false; foreach (var t in l) { Vector2 v0 = t.b - t.a, v1 = t.c - t.a, v2 = p - t.a; float d = v0.x * v1.y - v1.x * v0.y; if (Mathf.Abs(d) < 1e-9f) continue; float u = (v2.x * v1.y - v1.x * v2.y) / d, w = (v0.x * v2.y - v2.x * v0.y) / d; if (u < -1e-3f || w < -1e-3f || u + w > 1.001f) continue; lm = t.lm; uv = t.ua * (1 - u - w) + t.ub * u + t.uc * w; return true; } return false;
        }
        static void BuildFloorGrid(Hanul.UniWorld w)
        {
            floorGrid = new(); foreach (var c in w.cells) { if (c.follow || c.floor < 0 || c.floor > 12) continue; float y0 = FY[c.floor]; foreach (var root in c.roots) if (root) foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true)) { if (mr.lightmapIndex < 0 || mr.lightmapIndex >= lmPix.Length) continue; var bb = mr.bounds; if (bb.min.y > y0 + .001f || bb.max.y < y0 - .001f) continue; var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var me = mf.sharedMesh; var u2 = me.uv2; if (u2 == null || u2.Length == 0) continue; var v = me.vertices; var m = mr.transform.localToWorldMatrix; var st = mr.lightmapScaleOffset; Vector2 U(int i) => new(u2[i].x * st.x + st.z, u2[i].y * st.y + st.w); for (int s = 0; s < me.subMeshCount; s++) { var t = me.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { Vector3 p = m.MultiplyPoint3x4(v[t[i]]), q = m.MultiplyPoint3x4(v[t[i + 1]]), r = m.MultiplyPoint3x4(v[t[i + 2]]); if (Mathf.Abs(p.y - y0) > .0006f || Mathf.Abs(q.y - y0) > .0006f || Mathf.Abs(r.y - y0) > .0006f || Vector3.Cross(q - p, r - p).y < 1e-6f) continue; var ft = new FloorTri { a = new(p.x, p.z), b = new(q.x, q.z), c = new(r.x, r.z), ua = U(t[i]), ub = U(t[i + 1]), uc = U(t[i + 2]), lm = mr.lightmapIndex }; int x0 = Mathf.FloorToInt(Mathf.Min(p.x, q.x, r.x) / 4), x1 = Mathf.FloorToInt(Mathf.Max(p.x, q.x, r.x) / 4), z0 = Mathf.FloorToInt(Mathf.Min(p.z, q.z, r.z) / 4), z1 = Mathf.FloorToInt(Mathf.Max(p.z, q.z, r.z) / 4); for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { if (!floorGrid.TryGetValue((c.floor, x, z), out var l)) floorGrid[(c.floor, x, z)] = l = new(); l.Add(ft); } } } } }
        }
        // 바닥에 놓인 얇은 종이들의 빛 지도 색이 바로 밑 바닥과 얼마나 다른지. fix 면 종이 자리의 화소를 바닥 색으로 덮어쓴다
        public static string Papers(string bak, bool fix, string mats)
        {
            var w = World(); var o = new System.Text.StringBuilder(); LoadLm(i => fix ? $"Assets/Maps/University/Map4_University/Lightmap-{i}_comp_light.exr" : $"{bak}/Lightmap-{i}_comp_light.exr"); BuildFloorGrid(w); var set = mats.Split(',').ToHashSet(); int n = 0, bad = 0, no = 0, put = 0; var worst = new List<(float d, string s)>(); var texel = new Dictionary<(int, int), (Color c, int k)>();
            foreach (var c in w.cells)
            {
                if (c.follow || c.floor < 0 || c.floor > 12) continue; float y0 = FY[c.floor]; foreach (var root in c.roots) if (root) foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr.lightmapIndex < 0 || mr.lightmapIndex >= lmPix.Length) continue; var ms = mr.sharedMaterials; if (!ms.Any(q => q && set.Contains(q.name))) continue; var me = mr.GetComponent<MeshFilter>().sharedMesh; var u2 = me.uv2; if (u2 == null || u2.Length == 0) continue; var v = me.vertices; var m = mr.transform.localToWorldMatrix; var st = mr.lightmapScaleOffset; Vector2 U(int i) => new(u2[i].x * st.x + st.z, u2[i].y * st.y + st.w);
                    for (int s = 0; s < me.subMeshCount && s < ms.Length; s++)
                    {
                        if (!ms[s] || !set.Contains(ms[s].name)) continue; var t = me.GetTriangles(s); for (int i = 0; i < t.Length; i += 3)
                        {
                            Vector3 p = m.MultiplyPoint3x4(v[t[i]]), q = m.MultiplyPoint3x4(v[t[i + 1]]), r = m.MultiplyPoint3x4(v[t[i + 2]]); var ce = (p + q + r) / 3; if (ce.y < y0 || ce.y > y0 + .02f) continue; var cr = Vector3.Cross(q - p, r - p); if (cr.y < cr.magnitude * .7f) continue; n++; if (!FloorAt(c.floor, new(ce.x, ce.z), out int fl, out var fu)) { no++; continue; }
                            Vector2 a = U(t[i]), b = U(t[i + 1]), d = U(t[i + 2]); var pc = Px(mr.lightmapIndex, (a + b + d) / 3); var fc = Px(fl, fu); float lp = pc.r + pc.g + pc.b + .002f, lf = fc.r + fc.g + fc.b + .002f; float hue = Mathf.Abs(pc.r / lp - fc.r / lf) + Mathf.Abs(pc.g / lp - fc.g / lf) + Mathf.Abs(pc.b / lp - fc.b / lf); if (hue > .25f || lp > lf * 2.5f) bad++; worst.Add((hue * Mathf.Min(1, lp * 10), $"{c.name} ({ce.x:0.0},{ce.z:0.0}) 종이 ({pc.r:0.000},{pc.g:0.000},{pc.b:0.000}) 바닥 ({fc.r:0.000},{fc.g:0.000},{fc.b:0.000})"));
                            if (fix) { int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x, d.x) * lmN - .75f), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x, d.x) * lmN + .75f), z0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y, d.y) * lmN - .75f), z1 = Mathf.FloorToInt(Mathf.Max(a.y, b.y, d.y) * lmN + .75f); if (x1 - x0 > 12 || z1 - z0 > 12) continue; for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) if (x >= 0 && z >= 0 && x < lmN && z < lmN) { texel.TryGetValue((mr.lightmapIndex, x + z * lmN), out var k); texel[(mr.lightmapIndex, x + z * lmN)] = (k.c + fc, k.k + 1); } }
                        }
                    }
                }
            }
            if (fix) { foreach (var kv in texel) { lmPix[kv.Key.Item1][kv.Key.Item2] = kv.Value.c / kv.Value.k; put++; } for (int i = 0; i < lmPix.Length; i++) { var e = new Texture2D(lmN, lmN, TextureFormat.RGBAHalf, false, true); e.SetPixels(lmPix[i]); string dst = $"Assets/Maps/University/Map4_University/Lightmap-{i}_comp_light.exr"; File.WriteAllBytes(dst, e.EncodeToEXR(Texture2D.EXRFlags.CompressZIP)); UnityEngine.Object.DestroyImmediate(e); AssetDatabase.ImportAsset(dst); } }
            lmPix = null; floorGrid = null; return $"종이 삼각형 {n}, 색이 다른 것 {bad}, 바닥 못 찾음 {no}, 덮어쓴 화소 {put}\n" + string.Join("\n", worst.OrderByDescending(q => q.d).Take(10).Select(q => q.s));
        }
    }
}
