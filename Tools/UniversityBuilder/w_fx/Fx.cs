using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using HN = Hanul;
namespace HanulBuild
{
    // 대학교 맵 화면 효과를 장면에 붙이는 도구 (편집 중에만 씀)
    public static partial class Fx
    {
        public const string Dir = "Assets/Maps/University/Fx";
        static readonly float[] FY = { -3.9f, 0, 5.2f, 9.1f, 13f, 16.9f, 20.8f, 24.7f, 28.6f, 32.5f, 36.4f, 40.3f, 44.2f };
        static HN.UniWorld World() => UnityEngine.Object.FindFirstObjectByType<HN.UniWorld>(FindObjectsInactive.Include);
        static Material Mat(string name, string shader)
        {
            string p = $"{Dir}/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); var s = Shader.Find(shader); if (!s) throw new Exception("셰이더 없음 " + shader); if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } m.shader = s; return m;
        }
        public static string Open()
        {
            if (EditorApplication.isPlaying) return "플레이 중"; var sc = EditorSceneManager.OpenScene("Assets/Maps/University/Map4_University.unity", OpenSceneMode.Single); return "열림 " + sc.name;
        }
        public static string Import()
        {
            AssetDatabase.Refresh(); void T(string f, Action<TextureImporter> a) { var ti = (TextureImporter)AssetImporter.GetAtPath($"{Dir}/{f}"); a(ti); ti.SaveAndReimport(); }
            T("fx_wear.png", t => { t.sRGBTexture = false; t.mipmapEnabled = true; t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = 8; t.textureCompression = TextureImporterCompression.CompressedHQ; });
            T("fx_glass_m.png", t => { t.sRGBTexture = false; t.mipmapEnabled = true; t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = 4; t.alphaSource = TextureImporterAlphaSource.FromInput; t.textureCompression = TextureImporterCompression.CompressedHQ; });
            // 공기의 뭉게짐: 32³ 되풀이 무늬
            const int n = 32; var tx = new Texture3D(n, n, n, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, name = "fx_air" }; var rnd = new System.Random(5); var d = new float[n * n * n]; float lo = 9, hi = -9;
            foreach (var (c, amp) in new[] { (4, 1f), (8, .55f), (16, .25f) }) { var g = new float[c * c * c]; for (int i = 0; i < g.Length; i++) g[i] = (float)rnd.NextDouble(); float G(int x, int y, int z) => g[(x % c) + (y % c) * c + (z % c) * c * c]; for (int z = 0; z < n; z++) for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float fx = (float)x * c / n, fy = (float)y * c / n, fz = (float)z * c / n; int a = (int)fx, b = (int)fy, e = (int)fz; float S(float t) => t * t * (3 - 2 * t); float u = S(fx - a), v = S(fy - b), w = S(fz - e); d[x + y * n + z * n * n] += amp * Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(G(a, b, e), G(a + 1, b, e), u), Mathf.Lerp(G(a, b + 1, e), G(a + 1, b + 1, e), u), v), Mathf.Lerp(Mathf.Lerp(G(a, b, e + 1), G(a + 1, b, e + 1), u), Mathf.Lerp(G(a, b + 1, e + 1), G(a + 1, b + 1, e + 1), u), v), w); } }
            foreach (var q in d) { lo = Mathf.Min(lo, q); hi = Mathf.Max(hi, q); } var by = new byte[d.Length]; for (int i = 0; i < d.Length; i++) by[i] = (byte)Mathf.RoundToInt((d[i] - lo) / (hi - lo) * 255); tx.SetPixelData(by, 0); tx.Apply(false, true); AssetDatabase.DeleteAsset($"{Dir}/fx_air.asset"); AssetDatabase.CreateAsset(tx, $"{Dir}/fx_air.asset");
            var hz = Mat("UniHaze", "Hanul/UniHaze"); hz.SetTexture("_Noise", tx); EditorUtility.SetDirty(hz); Mat("UniDust", "Hanul/UniDust"); Mat("UniHalo", "Hanul/UniHalo"); AssetDatabase.SaveAssets(); return "그림·재질 준비됨. 셰이더 오류: " + string.Join(" / ", new[] { "UniHaze", "UniDust", "UniHalo", "UniFloor", "UniContact" }.Select(q => { var s = AssetDatabase.LoadAssetAtPath<Shader>($"{Dir}/{q}.shader"); return s ? q + ":" + string.Join(";", ShaderUtil.GetShaderMessages(s).Select(m => m.message + "@" + m.line)) : q + ":없음"; }));
        }

        // 재질마다 비치는 정도: 매끈함 지도의 평균 × 매끈함 값
        static readonly Dictionary<string, float> MapAvg = new() { ["gr_floor"] = .89f, ["gr_orange"] = .89f, ["terrazzo"] = .80f, ["vinyl"] = .59f, ["ftile"] = .47f, ["paint"] = .45f, ["oak"] = .26f, ["wood"] = .30f, ["ctile"] = .15f, ["plaster"] = .08f, ["carpet"] = .06f, ["carpetg"] = .05f, ["wtile"] = .83f, ["brushed"] = .65f, ["oldtile"] = .5f };
        static readonly Dictionary<Material, (float s, string t)> smooth = new();
        static (float s, string t) Smooth(Material m)
        {
            if (smooth.TryGetValue(m, out var r)) return r; float k = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : 0; var t = m.HasProperty("_MetallicGlossMap") ? m.GetTexture("_MetallicGlossMap") : null; string n = t ? t.name : "-";
            if (t) { var key = n.EndsWith("_m") ? n[..^2] : n; if (!MapAvg.TryGetValue(key, out var a)) { a = Avg((Texture2D)t); MapAvg[key] = a; } k *= a; }
            return smooth[m] = (Mathf.Clamp01(k), n);
        }
        static float Avg(Texture2D t)
        {
            var rt = RenderTexture.GetTemporary(16, 16, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); Graphics.Blit(t, rt); var o = RenderTexture.active; RenderTexture.active = rt; var c = new Texture2D(16, 16, TextureFormat.RGBA32, false, true); c.ReadPixels(new Rect(0, 0, 16, 16), 0, 0); RenderTexture.active = o; RenderTexture.ReleaseTemporary(rt); float a = c.GetPixels().Average(q => q.a); UnityEngine.Object.DestroyImmediate(c); return a;
        }
        class Buf { public List<Vector3> v = new(); public List<Color32> c = new(); public List<int> t = new(); public Dictionary<(int, int, int), int> map = new(); }
        public static string Floors(float px)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); var w = World(); foreach (var o in Resources.FindObjectsOfTypeAll<Transform>().Where(q => q && q.name == "Fx floor" && q.gameObject.scene.IsValid()).ToList()) UnityEngine.Object.DestroyImmediate(o.gameObject);
            var bufs = new Dictionary<int, Buf>(); var used = new Dictionary<string, (float area, float s, string t)>(); var lo = Enumerable.Repeat(new Vector2(1e9f, 1e9f), 13).ToArray(); var hi = Enumerable.Repeat(new Vector2(-1e9f, -1e9f), 13).ToArray();
            for (int ci = 0; ci < w.cells.Length; ci++)
            {
                var c = w.cells[ci]; if (c.follow || c.floor < 0 || c.floor > 12) continue; float y0 = FY[c.floor]; Buf b = null;
                foreach (var root in c.roots) { if (!root) continue; foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var bb = mr.bounds; if (bb.min.y > y0 + .001f || bb.max.y < y0 - .001f) continue; var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var me = mf.sharedMesh; var v = me.vertices; var m = mr.transform.localToWorldMatrix; var ms = mr.sharedMaterials; Vector3[] wv = null;
                    for (int s = 0; s < me.subMeshCount && s < ms.Length; s++)
                    {
                        if (!ms[s] || ms[s].renderQueue > 2600) continue; var sb = me.GetSubMesh(s).bounds; wv ??= v.Select(q => m.MultiplyPoint3x4(q)).ToArray(); var t = me.GetTriangles(s); float area = 0; var (sm, tn) = Smooth(ms[s]); byte g = (byte)(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.16f, .82f, sm)) * 255), rough = (byte)((1 - sm) * 255);
                        for (int i = 0; i < t.Length; i += 3)
                        {
                            Vector3 p = wv[t[i]], q = wv[t[i + 1]], r = wv[t[i + 2]]; if (Mathf.Abs(p.y - y0) > .0006f || Mathf.Abs(q.y - y0) > .0006f || Mathf.Abs(r.y - y0) > .0006f) continue; var cr = Vector3.Cross(q - p, r - p); if (cr.y < 1e-6f) continue; area += cr.y * .5f; b ??= new Buf();
                            foreach (var e in new[] { p, q, r }) { var key = (Mathf.RoundToInt(e.x * 1000), Mathf.RoundToInt(e.z * 1000), g * 256 + rough); if (!b.map.TryGetValue(key, out int id)) { id = b.v.Count; b.map[key] = id; b.v.Add(new Vector3(e.x, y0 + .0008f, e.z)); b.c.Add(new Color32(g, rough, 0, 255)); } b.t.Add(id); lo[c.floor] = Vector2.Min(lo[c.floor], new Vector2(e.x, e.z)); hi[c.floor] = Vector2.Max(hi[c.floor], new Vector2(e.x, e.z)); }
                        }
                        if (area > 0) { used.TryGetValue(ms[s].name, out var u); used[ms[s].name] = (u.area + area, sm, tn); }
                    }
                } }
                if (b != null) bufs[ci] = b;
            }
            // 그늘 그림
            var info = new List<string>(); var fm = new Material[13]; var wear = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/fx_wear.png"); var bake = new Material(AssetDatabase.LoadAssetAtPath<Shader>($"{Dir}/UniContact.shader")); long bytes = 0;
            for (int f = 0; f < 13; f++)
            {
                if (hi[f].x < lo[f].x) continue; Vector2 a = lo[f] - Vector2.one * .3f, z = hi[f] + Vector2.one * .3f; int W = Mathf.Min(4096, Mathf.CeilToInt((z.x - a.x) / px / 4) * 4), H = Mathf.Min(4096, Mathf.CeilToInt((z.y - a.y) / px / 4) * 4); z = a + new Vector2(W, H) * px; var rect = new Vector4(a.x, a.y, 1 / (z.x - a.x), 1 / (z.y - a.y));
                string tp = $"{Dir}/fx_contact_{f:00}.png"; File.WriteAllBytes(tp, Contact(w, f, rect, W, H, px, bake)); bytes += new FileInfo(tp).Length; AssetDatabase.ImportAsset(tp); var ti = (TextureImporter)AssetImporter.GetAtPath(tp); ti.textureType = TextureImporterType.SingleChannel; var ts = new TextureImporterSettings(); ti.ReadTextureSettings(ts); ts.singleChannelComponent = TextureImporterSingleChannelComponent.Red; ti.SetTextureSettings(ts); ti.sRGBTexture = false; ti.npotScale = TextureImporterNPOTScale.None; ti.maxTextureSize = 4096; ti.wrapMode = TextureWrapMode.Clamp; ti.anisoLevel = 4; ti.mipmapEnabled = true; ti.textureCompression = TextureImporterCompression.Compressed; ti.SaveAndReimport();
                var m = Mat($"UniFloor_{f:00}", "Hanul/UniFloor"); m.SetTexture("_Contact", AssetDatabase.LoadAssetAtPath<Texture2D>(tp)); m.SetTexture("_Wear", wear); m.SetVector("_Rect", rect); EditorUtility.SetDirty(m); fm[f] = m; info.Add($"{f}:{W}×{H}");
            }
            UnityEngine.Object.DestroyImmediate(bake);
            string mp = $"{Dir}/FxFloors.asset"; AssetDatabase.DeleteAsset(mp); bool first = true; int tris = 0;
            foreach (var kv in bufs)
            {
                var b = kv.Value; var c = w.cells[kv.Key]; var me = new Mesh { name = "FxFloor " + c.name }; if (b.v.Count > 65000) me.indexFormat = IndexFormat.UInt32; me.SetVertices(b.v); me.SetColors(b.c); me.SetTriangles(b.t, 0); me.RecalculateBounds(); MeshUtility.Optimize(me); tris += b.t.Count / 3; if (first) { AssetDatabase.CreateAsset(me, mp); first = false; } else AssetDatabase.AddObjectToAsset(me, mp);
                var go = new GameObject("Fx floor"); go.transform.SetParent(c.roots.First(q => q), true); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); go.AddComponent<MeshFilter>().sharedMesh = me; Plain(go.AddComponent<MeshRenderer>(), fm[c.floor]);
            }
            AssetDatabase.SaveAssets(); Setup(); return $"바닥 {bufs.Count}칸 삼각형 {tris}, 그늘 그림 {bytes / 1e6:0.0}MB [{string.Join(" ", info)}] {sw.Elapsed.TotalSeconds:0.0}초\n" + string.Join("\n", used.OrderByDescending(q => q.Value.area).Select(q => $"{q.Key} {q.Value.area:0}㎡ 매끈 {q.Value.s:0.00} ({q.Value.t})"));
        }
        static void Plain(MeshRenderer r, Material m) { r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; }
        static byte[] Contact(HN.UniWorld w, int f, Vector4 rect, int W, int H, float px, Material bake)
        {
            float y0 = FY[f]; const float top = 1.3f; var seen = new HashSet<MeshRenderer>(); foreach (var c in w.cells) if (c.floor == f && !c.follow) foreach (var root in c.roots) if (root) foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true)) { var b = mr.bounds; if (mr.name != "Fx floor" && b.min.y < y0 + top && b.max.y > y0 + .02f && mr.enabled) seen.Add(mr); }
            var low = new RenderTexture(W, H, 24, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear); var hig = new RenderTexture(W, H, 24, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear); var ao = new RenderTexture(W, H, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear); low.Create(); hig.Create(); ao.Create();
            var cb = new CommandBuffer(); cb.SetGlobalVector("_FloorRect", rect); float sh = px * .55f / .4f;
            foreach (var (rt, pass, clear) in new[] { (low, 0, 99f), (hig, 1, -99f) }) { cb.SetRenderTarget(rt); cb.ClearRenderTarget(true, true, new Color(clear, 0, 0, 0)); foreach (var (sx, sz) in new[] { (sh, 0f), (-sh, 0f), (0f, sh), (0f, -sh) }) { cb.SetGlobalVector("_FloorY", new Vector4(y0, top, sx, sz)); foreach (var mr in seen) { var ms = mr.sharedMaterials; for (int s = 0; s < ms.Length; s++) if (ms[s] && ms[s].renderQueue <= 2600) cb.DrawRenderer(mr, bake, s, pass); } } }
            Graphics.ExecuteCommandBuffer(cb); cb.Release(); bake.SetTexture("_Low", low); bake.SetTexture("_Top", hig); bake.SetVector("_Px", new Vector4(1f / W, 1f / H, px, 0)); var old = RenderTexture.active; var c2 = new CommandBuffer(); c2.SetRenderTarget(ao); c2.DrawProcedural(Matrix4x4.identity, bake, 2, MeshTopology.Triangles, 3); Graphics.ExecuteCommandBuffer(c2); c2.Release();
            RenderTexture.active = ao; var t = new Texture2D(W, H, TextureFormat.R8, false, true); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = old; var png = t.EncodeToPNG(); UnityEngine.Object.DestroyImmediate(t); foreach (var r in new[] { low, hig, ao }) { r.Release(); UnityEngine.Object.DestroyImmediate(r); } return png;
        }
        public static string Setup()
        {
            var g = GameObject.Find("U_Gameplay"); if (!g) return "U_Gameplay 없음"; var a = g.GetComponent<HN.UniAir>() ?? g.AddComponent<HN.UniAir>(); a.haze = AssetDatabase.LoadAssetAtPath<Material>($"{Dir}/UniHaze.mat"); a.dust = AssetDatabase.LoadAssetAtPath<Material>($"{Dir}/UniDust.mat"); EditorUtility.SetDirty(a); EditorSceneManager.MarkSceneDirty(g.scene); return "부품 붙임";
        }
        // 불빛 번짐: 빛나는 재질의 면을 모아 표지판마다 하나씩
        public static string Glow()
        {
            var w = World(); foreach (var o in Resources.FindObjectsOfTypeAll<Transform>().Where(q => q && q.name == "Fx glow" && q.gameObject.scene.IsValid()).ToList()) UnityEngine.Object.DestroyImmediate(o.gameObject);
            var kinds = new Dictionary<string, (Color c, float r, float join)> { ["U_exit"] = (new Color(.16f, 1f, .46f) * .9f, 1.05f, .35f), ["U_C_flame"] = (new Color(1f, .52f, .20f) * 1.1f, .42f, .10f), ["U_lampOn"] = (new Color(1f, .80f, .55f) * .35f, .6f, .4f), ["U_e_lampOn"] = (new Color(1f, .72f, .42f) * .5f, .6f, .4f), ["U_g_moodOn"] = (new Color(1f, .66f, .36f) * .5f, .7f, .4f), ["U_e_bankG"] = (new Color(.55f, 1f, .6f) * .25f, .4f, .3f) };
            var halo = Mat("UniHalo", "Hanul/UniHalo"); string mp = $"{Dir}/FxGlow.asset"; AssetDatabase.DeleteAsset(mp); bool first = true; int n = 0; var cnt = new Dictionary<string, int>();
            foreach (var c in w.cells)
            {
                if (c.follow) continue; var found = new List<(Vector3 p, Vector3 n, Color c, float r)>();
                foreach (var root in c.roots) if (root) foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var ms = mr.sharedMaterials; for (int s = 0; s < ms.Length && s < mf.sharedMesh.subMeshCount; s++)
                    {
                        if (!ms[s] || !kinds.TryGetValue(ms[s].name, out var k)) continue; var v = mf.sharedMesh.vertices; var t = mf.sharedMesh.GetTriangles(s); var m = mr.transform.localToWorldMatrix; var gs = new List<(Vector3 sum, Vector3 nor, float a)>();
                        for (int i = 0; i < t.Length; i += 3) { Vector3 p = m.MultiplyPoint3x4(v[t[i]]), q = m.MultiplyPoint3x4(v[t[i + 1]]), r = m.MultiplyPoint3x4(v[t[i + 2]]); var cr = Vector3.Cross(q - p, r - p); float a = cr.magnitude; if (a < 1e-7f) continue; var nn = cr / a; var ce = (p + q + r) / 3; bool round = ms[s].name == "U_C_flame"; int hit = gs.FindIndex(g => (g.sum / g.a - ce).magnitude < k.join && (round || Vector3.Dot(g.nor.normalized, nn) > .6f)); if (hit < 0) gs.Add((ce * a, nn * a, a)); else gs[hit] = (gs[hit].sum + ce * a, gs[hit].nor + nn * a, gs[hit].a + a); }
                        foreach (var g in gs) { if (g.a < 2e-4f) continue; found.Add((g.sum / g.a, ms[s].name == "U_C_flame" ? Vector3.zero : g.nor.normalized, k.c, k.r)); cnt[ms[s].name] = cnt.GetValueOrDefault(ms[s].name) + 1; }
                    }
                }
                if (found.Count == 0) continue; var P = new List<Vector3>(); var N = new List<Vector3>(); var C = new List<Color>(); var U = new List<Vector3>(); var T = new List<int>();
                foreach (var (p, nn, col, r) in found) { int b = P.Count; for (int i = 0; i < 4; i++) { P.Add(p + nn * .02f); N.Add(nn); C.Add(col); U.Add(new Vector3(i == 1 || i == 2 ? 1 : -1, i >= 2 ? 1 : -1, r)); } T.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); }
                var me = new Mesh { name = "FxGlow " + c.name }; me.SetVertices(P); me.SetNormals(N); me.SetColors(C); me.SetUVs(0, U); me.SetTriangles(T, 0); var bd = new Bounds(P[0], Vector3.zero); foreach (var p in P) bd.Encapsulate(p); bd.Expand(2.4f); me.bounds = bd; if (first) { AssetDatabase.CreateAsset(me, mp); first = false; } else AssetDatabase.AddObjectToAsset(me, mp);
                var go = new GameObject("Fx glow"); go.transform.SetParent(c.roots.First(q => q), true); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); go.AddComponent<MeshFilter>().sharedMesh = me; Plain(go.AddComponent<MeshRenderer>(), halo); n++;
            }
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(w.gameObject.scene); return $"번짐 {n}칸: " + string.Join(", ", cnt.Select(q => q.Key + "×" + q.Value));
        }
        public static string Save() { if (EditorApplication.isPlaying) return "플레이 중에는 저장 안 함"; Night(); var sc = EditorSceneManager.GetActiveScene(); AssetDatabase.SaveAssets(); return "저장 " + EditorSceneManager.SaveScene(sc) + " " + new FileInfo(sc.path).Length / 1000 + "KB"; }
    }
}
