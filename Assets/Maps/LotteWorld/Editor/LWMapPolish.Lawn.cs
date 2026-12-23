// LWMapPolish.Lawn.cs — 맵 다듬기 4) 잔디
//   옛 잔디 메시에서 바닥(가장 넓은 풀 조각)과 돌 테두리만 가져오고, 원뿔 모양 풀과 각진 흙 조각은 버린다.
//   바닥은 풀밭 무늬로 다시 깔고, 그 위에 엇갈린 판 두 장짜리 풀 포기를 심는다. 화단·나무 둘레·소품이 덮은 자리는 비운다.
//   풀은 8m 칸마다 메시 하나이고 약 45m 밖에서는 그리지 않는다.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Random = System.Random;

namespace LotteWorld.EditorTools
{
    public static partial class LWMapPolish
    {
        static string Lawns(Scene scene, System.Func<MeshRenderer, bool> pick, string tag, bool newCurb)
        {
            if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Lawn");
            Material ground = GroundMat(), green = BladeMat("LW_GrassBlades", false), dry = BladeMat("LW_GrassBladesDry", true);
            ShowOld(scene, pick);
            List<MeshRenderer> olds = Renderers(scene).Where(pick).OrderBy(r => r.name).ToList();
            Transform root = MakeRoot(scene, LawnRoot).transform;
            string file = OutDir + "/Lawn_" + tag + ".asset";
            AssetDatabase.DeleteAsset(file);
            AssetDatabase.CreateAsset(new Mesh { name = "Lawn_" + tag }, file);      // 잔디 메시를 모두 담는 파일
            int tufts = 0, lawns = 0;
            foreach (MeshRenderer old in olds)
            {
                EditorUtility.DisplayProgressBar("맵 다듬기", "잔디 " + old.name, 0.5f);
                Mesh m = old.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = m.vertices.Select(p => old.transform.TransformPoint(p)).ToArray();
                Material[] mats = old.sharedMaterials;
                var tri = new List<int>();
                for (int s = 0; s < m.subMeshCount && s < mats.Length; s++) if (mats[s] != null && (mats[s].name.Contains("Grass") || mats[s].name.Contains("Lawn")) && !mats[s].name.Contains("Dry")) tri.AddRange(m.GetTriangles(s));
                int piece = 0;
                foreach (List<int> part in Pieces(v, tri))
                {
                    string id = old.name + (piece++ == 0 ? "" : "_" + piece);
                    var holder = new GameObject(id + "_New"); holder.transform.SetParent(root, false);

                    var gv = new List<Vector3>(); var gt = new List<int>(); var map = new Dictionary<int, int>();
                    foreach (int i in part) { int k; if (!map.TryGetValue(i, out k)) { map[i] = k = gv.Count; gv.Add(v[i]); } gt.Add(k); }
                    for (int i = 0; i < gt.Count; i += 3) if (Vector3.Cross(gv[gt[i + 1]] - gv[gt[i]], gv[gt[i + 2]] - gv[gt[i]]).y < 0f) { int x = gt[i + 1]; gt[i + 1] = gt[i + 2]; gt[i + 2] = x; }
                    Child(holder.transform, "Ground", Save(Flat(id + "_Ground", gv, gt), file), ground);
                    if (newCurb) Child(holder.transform, "Curb", Save(Ring(id + "_Curb", gv, gt), file), AssetDatabase.LoadAssetAtPath<Material>(Dir + "Foliage/Materials/NT_Curb.mat"));
                    else
                {
                        int cs = System.Array.FindIndex(mats, x => x != null && x.name.Contains("Curb"));
                        if (cs >= 0) Child(holder.transform, "Curb", Save(Copy(old.name + "_Curb", m, cs, v, old.transform), file), mats[cs]);
                }
                    float y = gv[0].y; var box = new Bounds(gv[0], Vector3.zero); foreach (Vector3 p in gv) box.Encapsulate(p);
                    var reach = new Bounds(box.center, box.size + new Vector3(1f, 4f, 1f)); var block = new Footprint(); var inside = new Footprint();
                    foreach (MeshRenderer r in Renderers(scene)) if (r.enabled && r != old && !r.transform.IsChildOf(root) && !Skip(r) && r.bounds.Intersects(reach)) block.Add(r, y + 0.04f, y + 0.5f, reach.Contains);
                    for (int i = 0; i < gt.Count; i += 3)
                {
                        Vector3 a = gv[gt[i]], b = gv[gt[i + 1]], c = gv[gt[i + 2]]; int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max((b - a).magnitude, Mathf.Max((c - a).magnitude, (c - b).magnitude)) / 0.14f));
                        for (int p = 0; p <= n; p++) for (int q = 0; q <= n - p; q++) { Vector3 w = a + (b - a) * p / n + (c - a) * q / n; inside.Mark(w.x, w.z); }
                }

                    int seed = 17; foreach (char ch in id) seed = seed * 31 + ch;
                    var rnd = new Random(seed); var chunks = new SortedDictionary<string, Blades>();
                    const float step = 0.29f;
                    for (float px = box.min.x; px < box.max.x; px += step) for (float pz = box.min.z; pz < box.max.z; pz += step)
                {
                        float x = px + F(rnd, -0.14f, 0.14f), z = pz + F(rnd, -0.14f, 0.14f);
                        if (!inside.Hit(x, z) || !inside.Hit(x + 0.25f, z) || !inside.Hit(x - 0.25f, z) || !inside.Hit(x, z + 0.25f) || !inside.Hit(x, z - 0.25f) || block.Near(x, z, 0.2f)) continue;
                        float lush = Mathf.PerlinNoise(x * 0.17f + 131f, z * 0.17f + 57f), worn = Mathf.PerlinNoise(x * 0.11f + 203f, z * 0.11f + 91f);
                        if (rnd.NextDouble() > 0.55f + lush * 0.6f) continue;
                        string key = Mathf.FloorToInt(x / 8f) + "_" + Mathf.FloorToInt(z / 8f); Blades b;
                        if (!chunks.TryGetValue(key, out b)) chunks[key] = b = new Blades();
                        int kind = worn + F(rnd, -0.12f, 0.12f) > 0.62f ? 1 : 0;      // 군데군데 마른 풀
                        b.Tuft(new Vector3(x, y - 0.015f, z), F(rnd, 0f, 180f), F(rnd, 0.45f, 0.8f), Mathf.Lerp(0.13f, 0.33f, lush) * F(rnd, 0.75f, 1.3f), kind, rnd); tufts++;
                }
                    foreach (var kv in chunks)
                {
                        GameObject go = Child(holder.transform, "Grass_" + kv.Key, Save(kv.Value.Build(id + "_Grass_" + kv.Key), file), green, dry);
                        var lg = go.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(0.15f, new Renderer[] { go.GetComponent<MeshRenderer>() }) }); lg.RecalculateBounds();
                }
                    lawns++;
                }
                SetOn(old, false);
            }
            AssetDatabase.SaveAssets();
            return lawns + "곳, 풀 포기 " + tufts + "개";
        }

        // 위를 보는 면을 서로 이어진 조각으로 나눈 것 가운데 3㎡ 넘는 것 (넓은 것부터)
        static List<List<int>> Pieces(Vector3[] v, List<int> t)
        {
            var flat = new List<int>();
            for (int i = 0; i < t.Count; i += 3) if (Mathf.Abs(Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).normalized.y) > 0.8f) { flat.Add(t[i]); flat.Add(t[i + 1]); flat.Add(t[i + 2]); }
            t = flat;
            var par = Enumerable.Range(0, v.Length).ToArray(); var weld = new Dictionary<Vector3Int, int>();
            foreach (int i in t.Distinct()) { Vector3Int k = Vector3Int.RoundToInt(v[i] * 200f); int j; if (weld.TryGetValue(k, out j)) par[Top(par, i)] = Top(par, j); else weld[k] = i; }
            for (int i = 0; i < t.Count; i += 3) { par[Top(par, t[i])] = Top(par, t[i + 1]); par[Top(par, t[i + 1])] = Top(par, t[i + 2]); }
            var area = new Dictionary<int, float>();
            for (int i = 0; i < t.Count; i += 3) { int k = Top(par, t[i]); float a; area.TryGetValue(k, out a); area[k] = a + Mathf.Abs(Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).y); }
            var all = new List<List<int>>();
            foreach (int k in area.Where(x => x.Value * 0.5f > 3f).OrderByDescending(x => x.Value).Select(x => x.Key))
            {
                var res = new List<int>();
                for (int i = 0; i < t.Count; i += 3) if (Top(par, t[i]) == k) { res.Add(t[i]); res.Add(t[i + 1]); res.Add(t[i + 2]); }
                // 아래를 보는 바닥면(두께 있는 판의 밑)은 뺀다
                float y = res.Average(i => v[i].y); if (all.Any(o => Mathf.Abs(o.Average(i => v[i].x) - res.Average(i => v[i].x)) < 0.5f && Mathf.Abs(o.Average(i => v[i].z) - res.Average(i => v[i].z)) < 0.5f && o.Average(i => v[i].y) >= y)) continue;
                all.RemoveAll(o => Mathf.Abs(o.Average(i => v[i].x) - res.Average(i => v[i].x)) < 0.5f && Mathf.Abs(o.Average(i => v[i].z) - res.Average(i => v[i].z)) < 0.5f);
                all.Add(res);
            }
            return all;
        }
        static int Top(int[] p, int i) { while (p[i] != i) { p[i] = p[p[i]]; i = p[i]; } return i; }

        static Mesh Flat(string name, List<Vector3> v, List<int> t)
        {
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetTriangles(t, 0);
            m.SetUVs(0, v.Select(p => new Vector2(p.x, p.z) / 2.6f).ToList()); m.SetNormals(v.Select(p => Vector3.up).ToList());
            m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        static Mesh Copy(string name, Mesh src, int sub, Vector3[] world, Transform t)
        {
            var map = new Dictionary<int, int>(); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            Vector3[] sn = src.normals; Vector2[] su = src.uv; Matrix4x4 nm = t.localToWorldMatrix.inverse.transpose;
            foreach (int i in src.GetTriangles(sub)) { int k; if (!map.TryGetValue(i, out k)) { map[i] = k = v.Count; v.Add(world[i]); n.Add(nm.MultiplyVector(sn[i]).normalized); uv.Add(su[i]); } tr.Add(k); }
            if (t.localToWorldMatrix.determinant < 0f) for (int i = 0; i < tr.Count; i += 3) { int x = tr[i + 1]; tr[i + 1] = tr[i + 2]; tr[i + 2] = x; }
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        // 잔디 둘레를 따라가는 낮은 돌 테두리 (너비 0.22m, 높이 0.14m)
        static Mesh Ring(string name, List<Vector3> v, List<int> t)
        {
            const float h = 0.14f, w = 0.22f;
            System.Func<Vector3, string> K = p => Mathf.RoundToInt(p.x * 100f) + "," + Mathf.RoundToInt(p.z * 100f);
            System.Func<int, int, string> E = (a, b) => { string ka = K(v[a]), kb = K(v[b]); return string.CompareOrdinal(ka, kb) < 0 ? ka + "|" + kb : kb + "|" + ka; };
            var count = new Dictionary<string, int>(); var edges = new List<Vector3[]>();
            for (int i = 0; i < t.Count; i++) { string key = E(t[i], t[i - i % 3 + (i + 1) % 3]); int c; count.TryGetValue(key, out c); count[key] = c + 1; }
            for (int i = 0; i < t.Count; i++)
            {
                int a = t[i], b = t[i - i % 3 + (i + 1) % 3], other = t[i - i % 3 + (i + 2) % 3]; if (count[E(a, b)] != 1) continue;
                Vector3 o = Vector3.Cross(Vector3.up, v[b] - v[a]).normalized; if (Vector3.Dot(o, v[other] - v[a]) > 0f) o = -o;
                edges.Add(new[] { v[a], v[b], o });
            }
            var sum = new Dictionary<string, Vector3>();
            foreach (var e in edges) for (int k = 0; k < 2; k++) { Vector3 s; sum.TryGetValue(K(e[k]), out s); sum[K(e[k])] = s + e[2]; }
            var mv = new List<Vector3>(); var uv = new List<Vector2>(); var mt = new List<int>();
            foreach (var e in edges)
            {
                Vector3 up = Vector3.up * h, dn = Vector3.down * 0.1f; var prof = new Vector3[2][];
                for (int k = 0; k < 2; k++) { Vector3 o = sum[K(e[k])].normalized; o *= w / Mathf.Max(0.5f, Vector3.Dot(o, e[2])); prof[k] = new[] { e[k] + dn, e[k] + up, e[k] + o + up, e[k] + o + dn }; }
                float len = (e[1] - e[0]).magnitude;
                for (int k = 0; k < 3; k++)
                {
                    int b = mv.Count; mv.Add(prof[0][k]); mv.Add(prof[1][k]); mv.Add(prof[1][k + 1]); mv.Add(prof[0][k + 1]);
                    float u = k * 0.25f; uv.Add(new Vector2(0, u)); uv.Add(new Vector2(len, u)); uv.Add(new Vector2(len, u + 0.25f)); uv.Add(new Vector2(0, u + 0.25f));
                    Vector3 want = k == 0 ? -e[2] : k == 1 ? Vector3.up : e[2];
                    bool front = Vector3.Dot(Vector3.Cross(mv[b + 1] - mv[b], mv[b + 2] - mv[b]), want) > 0f;
                    mt.AddRange(front ? new[] { b, b + 1, b + 2, b, b + 2, b + 3 } : new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                }
            }
            var m = new Mesh { name = name }; m.SetVertices(mv); m.SetUVs(0, uv); m.SetTriangles(mt, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        class Blades
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int>[] t = { new List<int>(), new List<int>() };
            public void Tuft(Vector3 p, float yaw, float w, float h, int sub, Random r)
            {
                for (int k = 0; k < 2; k++)
                {
                    Vector3 d = Quaternion.Euler(0f, yaw + k * F(r, 70f, 110f), 0f) * Vector3.right * (w * 0.5f), lean = new Vector3(F(r, -0.08f, 0.08f), 0f, F(r, -0.08f, 0.08f));
                    int b = v.Count; v.Add(p - d); v.Add(p + d); v.Add(p + d + lean + Vector3.up * h); v.Add(p - d + lean + Vector3.up * h);
                    for (int i = 0; i < 4; i++) n.Add(Vector3.up);      // 바닥과 똑같이 빛을 받게 위를 본다
                    float u0 = r.Next(0, 2) * 0.5f, u1 = u0 + 0.5f; if (r.Next(0, 2) == 0) { float x = u0; u0 = u1; u1 = x; }
                    uv.Add(new Vector2(u0, 0f)); uv.Add(new Vector2(u1, 0f)); uv.Add(new Vector2(u1, 1f)); uv.Add(new Vector2(u0, 1f));
                    t[sub].AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                }
            }
            public Mesh Build(string name)
            {
                var m = new Mesh { name = name, subMeshCount = 2 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t[0], 0); m.SetTriangles(t[1], 1); m.RecalculateBounds(); return m;
            }
        }

        static Mesh Save(Mesh m, string file) { MeshUtility.SetMeshCompression(m, ModelImporterMeshCompression.Medium); AssetDatabase.AddObjectToAsset(m, file); return m; }

        static GameObject Child(Transform parent, string name, Mesh mesh, params Material[] mats)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mats; r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static Material MatAt(string name, string from)
        {
            string path = OutDir + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { AssetDatabase.CopyAsset(Dir + from, path); m = AssetDatabase.LoadAssetAtPath<Material>(path); }
            return m;
        }

        static Material GroundMat()
        {
            Material m = MatAt("LW_LawnGround", "MagicIsland/Materials/MI_GrassDark.mat");
            foreach (string p in m.GetTexturePropertyNames()) if (m.GetTexture(p) != null) m.SetTextureScale(p, Vector2.one);
            m.SetColor("_BaseColor", new Color(0.62f, 0.64f, 0.5f)); m.SetFloat("_Smoothness", 0.05f); EditorUtility.SetDirty(m); return m;
        }

        static Material BladeMat(string name, bool dry)
        {
            string png = OutDir + "/" + name + ".png";
            if (!File.Exists(png))
            {
                File.WriteAllBytes(png, BladeTexture(dry)); AssetDatabase.ImportAsset(png);
                var ti = (TextureImporter)AssetImporter.GetAtPath(png);
                ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.4f; ti.maxTextureSize = 512; ti.SaveAndReimport();
            }
            Material m = MatAt(name, "Foliage/Materials/NT_Leaf2.mat"); var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
            foreach (string p in m.GetTexturePropertyNames()) m.SetTexture(p, p == "_BaseMap" || p == "_MainTex" ? tex : null);
            m.DisableKeyword("_NORMALMAP"); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.DisableKeyword("_OCCLUSIONMAP");
            m.SetColor("_BaseColor", Color.white); m.SetFloat("_Cutoff", 0.4f); m.SetFloat("_Smoothness", 0.05f); EditorUtility.SetDirty(m); return m;
        }

        // 풀잎 그림: 왼쪽·오른쪽 반에 서로 다른 포기 하나씩
        static byte[] BladeTexture(bool dry)
        {
            const int W = 512, H = 256; var px = new Color[W * H]; var rnd = new Random(dry ? 77 : 41);
            Color low = dry ? new Color(0.16f, 0.12f, 0.06f) : new Color(0.06f, 0.10f, 0.035f), high = dry ? new Color(0.46f, 0.38f, 0.20f) : new Color(0.25f, 0.34f, 0.12f);
            Color mid = (low + high) * 0.5f; mid.a = 0f; for (int i = 0; i < px.Length; i++) px[i] = mid;
            for (int half = 0; half < 2; half++)
                for (int b = 0; b < 46; b++)
                {
                    float x0 = half * 256 + F(rnd, 34f, 222f), tall = F(rnd, 0.35f, 0.97f) * H * (1f - 0.35f * Mathf.Abs(x0 - half * 256 - 128f) / 128f), bend = F(rnd, -42f, 42f), wide = F(rnd, 3.5f, 6.5f), tone = F(rnd, 0.75f, 1.2f);
                    for (int y = 0; y < tall; y++)
                    {
                        float k = y / tall, cx = x0 + bend * k * k, hw = wide * (1f - k * k * 0.92f);
                        for (int x = Mathf.CeilToInt(cx - hw); x <= cx + hw; x++)
                        {
                            if (x < half * 256 + 2 || x > half * 256 + 253) continue;
                            float rib = 1f - 0.22f * Mathf.Clamp01(1f - Mathf.Abs(x - cx) / 1.2f);
                            Color c = Color.Lerp(low, high, Mathf.Clamp01(y / (H * 0.7f))) * (tone * rib); c.a = 1f; px[y * W + x] = c;
                        }
                    }
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false); tex.SetPixels(px); byte[] png = tex.EncodeToPNG(); Object.DestroyImmediate(tex); return png;
        }
    }
}
#endif
