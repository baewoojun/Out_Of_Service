using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// 대학교 맵 도형 도구 (시안용 K2 의 게임판). 단위 m.
//   - 고정된 면은 방마다 메시 하나로 합치고, 빛 굽기용 UV2 를 직접 만든다
//   - 되풀이되는 물건은 Inst 로 한 번만 만들어 같은 메시를 여러 번 놓는다 (용량이 안 커지게)
//   - Col 로 부딪힘 상자를 같이 적는다
namespace HanulBuild
{
    public class K2
    {
        public const string Dir = "Assets/Maps/University", TexDir = Dir + "/Textures/", MatDir = Dir + "/Materials/", MeshDir = Dir + "/Meshes/";
        class Buf { public List<Vector3> v = new(), n = new(); public List<Vector2> u = new(), w = new(); public List<int> t = new(), c = new(); }
        public class PropMesh { public string key; public Mesh mesh; public Material[] mats; public Bounds b; public List<ColBox> cols = new(); public int tris; public bool glassOnly; public bool shadow = true; }
        public struct ColBox { public Vector3 c, s; public Quaternion q; public bool ceil; }   // ceil = 천장 판. 길찾기 바닥을 구울 때 뺀다(윗면이 걷는 바닥으로 구워지면 지붕 위에 못 가는 바닥이 생긴다)
        public class InstRec { public string key; public Vector3 p; public Quaternion q; public float s; public bool col; public string name; public Action<GameObject> then; }

        Dictionary<string, Buf> bufs = new(); public Matrix4x4 M = Matrix4x4.identity; public System.Random R = new(7);
        public readonly List<InstRec> insts = new(); public List<ColBox> cols = new(); int nChart, depth, chart = -1; public bool InProp => depth > 0;
        public static readonly Dictionary<string, PropMesh> Lib = new();
        public static Dictionary<string, Material> Mats = new(); public static readonly Dictionary<string, float> Uv = new();
        Buf B(string m) { if (!bufs.TryGetValue(m, out var b)) { if (!Mats.ContainsKey(m)) throw new Exception("재질 없음: " + m); bufs[m] = b = new Buf(); } return b; }
        public float Rf(float a, float b) => a + (float)R.NextDouble() * (b - a);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        public void At(Vector3 p, float yaw, Action a, float pitch = 0, float roll = 0) { var o = M; M = o * Matrix4x4.TRS(p, Quaternion.Euler(pitch, yaw, roll), Vector3.one); a(); M = o; }
        public void At(Vector3 p, Quaternion q, Action a) { var o = M; M = o * Matrix4x4.TRS(p, q, Vector3.one); a(); M = o; }

        // ── 되풀이 물건 ── key 가 같으면 처음 한 번만 만들고 다음부터는 같은 메시를 놓는다
        public bool Merge;   // 켜면 되풀이 물건도 지금 메시에 합쳐 그린다 (방 껍데기용)
        public void Inst(string key, Vector3 p, float yaw, Action a, float pitch = 0, float roll = 0, float s = 1, bool col = true, string name = null, Action<GameObject> then = null)
        {
            if (depth > 0 || Merge) { At(p, yaw, a, pitch, roll); return; }
            Def(key, a); var m = M * Matrix4x4.TRS(p, Quaternion.Euler(pitch, yaw, roll), Vector3.one);
            insts.Add(new InstRec { key = key, p = m.GetPosition(), q = m.rotation, s = s, col = col, name = name ?? key, then = then });
        }
        public PropMesh Def(string key, Action a)
        {
            if (Lib.TryGetValue(key, out var pm)) return pm;
            var sb = bufs; var sm = M; var sr = R; var sc = cols; int sch = chart; chart = -1; depth++; bufs = new(); M = Matrix4x4.identity; R = new System.Random(Hash(key)); cols = new();
            try { a(); pm = MakeProp(key); } finally { bufs = sb; M = sm; R = sr; cols = sc; depth--; chart = sch; }
            return Lib[key] = pm;
        }
        public static int Hash(string s) { unchecked { int h = 23; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; } }
        PropMesh MakeProp(string key)
        {
            var pm = new PropMesh { key = key, cols = cols }; var ks = bufs.Keys.OrderBy(q => Mats[q].renderQueue >= 3000 ? 1 : 0).ThenBy(q => q, StringComparer.Ordinal).ToList();
            pm.mesh = Join(key, ks, false, out pm.tris, out _); pm.mats = ks.Select(q => Mats[q]).ToArray(); pm.b = pm.mesh.bounds; pm.glassOnly = ks.All(q => Mats[q].renderQueue >= 3000); return pm;
        }
        // 부딪힘 상자 (지금 좌표계 기준 가운데 c, 크기 s)
        public void Col(Vector3 c, Vector3 s) => cols.Add(new ColBox { c = M.MultiplyPoint3x4(c), s = s, q = M.rotation });
        public void ColB(float x0, float x1, float y0, float y1, float z0, float z1) => Col(V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)));
        public void ColCeil(float x0, float x1, float y0, float y1, float z0, float z1) => cols.Add(new ColBox { c = M.MultiplyPoint3x4(V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)), s = V(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)), q = M.rotation, ceil = true });

        // ── 재질 ── 무채색 텍스처는 평균 밝기로 나눠서, 원하는 색을 0~255 로 바로 적는다
        static readonly Dictionary<string, float> Mean = new() { ["plaster"] = 214, ["oak"] = 196, ["jersey"] = 200, ["fleece"] = 200, ["shutter"] = 180, ["oldtile"] = 180, ["carpet"] = 160, ["leather"] = 180, ["brushed"] = 198, ["paint"] = 205 };
        static Texture2D Tx(string n) { foreach (var e in new[] { ".jpg", ".png" }) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + n + e); if (t) return t; } return null; }
        static Material MatAsset(string name)
        {
            string path = MatDir + "U_" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { Directory.CreateDirectory(MatDir); m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "U_" + name }; AssetDatabase.CreateAsset(m, path); }
            m.enableInstancing = true; foreach (var kw in m.enabledKeywords.ToArray()) m.DisableKeyword(kw); foreach (var t in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap", "_EmissionMap" }) m.SetTexture(t, null); m.SetFloat("_AlphaClip", 0); m.SetFloat("_Cull", 2); m.SetFloat("_Surface", 0); m.SetInt("_SrcBlend", 1); m.SetInt("_DstBlend", 0); m.SetInt("_ZWrite", 1); m.SetOverrideTag("RenderType", ""); m.renderQueue = -1; m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; return m;
        }
        public static Material Mt(string name, string tex, float size, float r, float g, float b, float smooth = .5f, float metal = 0, float bump = 1, Color? emit = null)
        {
            var m = MatAsset(name); float mean = tex != null && Mean.TryGetValue(tex, out var mm) ? Mathf.GammaToLinearSpace(mm / 255f) : 1; float C(float c) => Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(c / 255f) / mean);
            m.SetColor("_BaseColor", new Color(C(r), C(g), C(b))); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); Uv[name] = 1 / size;
            if (tex != null)
            {
                var ct = Tx(tex + "_c"); if (!ct) throw new Exception("무늬 없음 " + tex); m.SetTexture("_BaseMap", ct); var nt = Tx(tex + "_n"); if (nt && bump > 0) { m.SetTexture("_BumpMap", nt); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
                var mk = Tx(tex + "_m"); if (mk) { m.SetTexture("_MetallicGlossMap", mk); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetTexture("_OcclusionMap", mk); m.SetFloat("_OcclusionStrength", 1); m.EnableKeyword("_OCCLUSIONMAP"); m.SetFloat("_Smoothness", smooth); }
            }
            if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            EditorUtility.SetDirty(m); Mats[name] = m; return m;
        }
        // 그림 한 장짜리 재질(포스터·화면·간판). emit>0 이면 화면처럼 빛난다
        public static Material Pic(string name, string tex, float smooth = .3f, float emit = 0, bool cut = false, Color? tint = null)
        {
            var m = Mt(name, null, 1, 255, 255, 255, smooth); var t = Tx(tex + "_c"); if (!t) throw new Exception("그림 없음 " + tex); m.SetTexture("_BaseMap", t); if (tint.HasValue) m.SetColor("_BaseColor", tint.Value);
            if (emit > 0) { m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", Color.white * emit); m.SetColor("_BaseColor", new Color(.05f, .05f, .05f)); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            if (cut) { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", .5f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450; m.SetFloat("_Cull", 0); } return m;
        }
        public static Material Stain(string name, string tex)
        {
            string path = MatDir + "U_" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { Directory.CreateDirectory(MatDir); m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "U_" + name }; AssetDatabase.CreateAsset(m, path); }
            m.enableInstancing = true; m.SetTexture("_BaseMap", Tx(tex + "_c")); m.SetColor("_BaseColor", new Color(.10f, .09f, .08f, .85f)); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetOverrideTag("RenderType", "Transparent"); m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_SrcBlendAlpha", (int)BlendMode.One); m.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 2990 + 10; Uv[name] = 1; EditorUtility.SetDirty(m); Mats[name] = m; return m;
        }
        public static Material Glass(string name, float r, float g, float b, float a, float smooth, string tex = null, float size = 1)
        {
            var m = Mt(name, null, size, r, g, b, smooth); var c = m.GetColor("_BaseColor"); c.a = a; m.SetColor("_BaseColor", c); if (tex != null) m.SetTexture("_BaseMap", Tx(tex + "_c"));
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetOverrideTag("RenderType", "Transparent"); m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_SrcBlendAlpha", (int)BlendMode.One); m.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; return m;
        }

        // 같은 평면에 있는 여러 면을 빛 굽기 조각 하나로 묶는다
        public void Flat(Action a) { int o = chart; chart = nChart++; a(); chart = o; }
        int Ch() => chart >= 0 ? chart : nChart++;
        // ── 면 ── ch = 빛 굽기 조각 번호, wa..wd = 그 조각 안의 위치(m)
        void Q4(Buf f, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, int ch, Vector2 wa, Vector2 wb, Vector2 wc, Vector2 wd)
        {
            int i = f.v.Count; f.v.Add(M.MultiplyPoint3x4(a)); f.v.Add(M.MultiplyPoint3x4(b)); f.v.Add(M.MultiplyPoint3x4(c)); f.v.Add(M.MultiplyPoint3x4(d)); f.n.Add(M.MultiplyVector(na).normalized); f.n.Add(M.MultiplyVector(nb).normalized); f.n.Add(M.MultiplyVector(nc).normalized); f.n.Add(M.MultiplyVector(nd).normalized);
            f.u.Add(ua); f.u.Add(ub); f.u.Add(uc); f.u.Add(ud); f.w.Add(wa); f.w.Add(wb); f.w.Add(wc); f.w.Add(wd); for (int q = 0; q < 4; q++) f.c.Add(ch); f.t.Add(i); f.t.Add(i + 1); f.t.Add(i + 2); f.t.Add(i); f.t.Add(i + 2); f.t.Add(i + 3);
        }
        static void Axes(Vector3 nl, out Vector3 U, out Vector3 W) { if (Mathf.Abs(nl.y) > .85f) { U = Vector3.right; W = Vector3.forward; } else { U = Vector3.Cross(Vector3.up, nl).normalized; W = Vector3.Cross(nl, U); } }
        // 바깥에서 봐서 시계 방향 a,b,c,d
        public void Quad(string m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 off = default, Vector3? nrm = null)
        {
            var f = B(m); float q = Uv[m]; var nl = Vector3.Cross(b - a, c - a); if (nl.sqrMagnitude < 1e-14f) nl = Vector3.Cross(c - a, d - a); nl.Normalize(); Axes(nl, out var U, out var W);
            Vector2 u(Vector3 p) => new Vector2(Vector3.Dot(p, U), Vector3.Dot(p, W)); var n = nrm ?? nl; Q4(f, a, b, c, d, n, n, n, n, u(a) * q + off, u(b) * q + off, u(c) * q + off, u(d) * q + off, Ch(), u(a), u(b), u(c), u(d));
        }
        // 그림판: 가운데 c, 보는 쪽에서 오른쪽 r, 위 up
        public void Img(string m, Vector3 c, Vector3 r, Vector3 up, float w, float h, float u0 = 0, float v0 = 0, float u1 = 1, float v1 = 1)
        {
            var f = B(m); r = r.normalized * w / 2; up = up.normalized * h / 2; var n = Vector3.Cross(up, r).normalized; Q4(f, c - r - up, c - r + up, c + r + up, c + r - up, n, n, n, n, new(u0, v0), new(u0, v1), new(u1, v1), new(u1, v0), nChart++, new(0, 0), new(0, h), new(w, h), new(w, 0));
        }
        public void RawQuad(string m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud) { var n = Vector3.Cross(b - a, c - a).normalized; Axes(n, out var U, out var W); Vector2 u(Vector3 p) => new Vector2(Vector3.Dot(p, U), Vector3.Dot(p, W)); Q4(B(m), a, b, c, d, n, n, n, n, ua, ub, uc, ud, nChart++, u(a), u(b), u(c), u(d)); }
        // hide: 안 보이는 면을 뺀다 (x- x+ y- y+ z- z+ 순서로 0/1 여섯 글자, 1 = 만듦)
        public void Box(string m, float x0, float x1, float y0, float y1, float z0, float z1, string on = "111111")
        {
            if (on[4] == '1') Quad(m, V(x0, y0, z0), V(x0, y1, z0), V(x1, y1, z0), V(x1, y0, z0)); if (on[5] == '1') Quad(m, V(x1, y0, z1), V(x1, y1, z1), V(x0, y1, z1), V(x0, y0, z1)); if (on[0] == '1') Quad(m, V(x0, y0, z1), V(x0, y1, z1), V(x0, y1, z0), V(x0, y0, z0));
            if (on[1] == '1') Quad(m, V(x1, y0, z0), V(x1, y1, z0), V(x1, y1, z1), V(x1, y0, z1)); if (on[3] == '1') Quad(m, V(x0, y1, z0), V(x0, y1, z1), V(x1, y1, z1), V(x1, y1, z0)); if (on[2] == '1') Quad(m, V(x0, y0, z1), V(x0, y0, z0), V(x1, y0, z0), V(x1, y0, z1));
        }
        static Vector3 Abs(Vector3 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        static List<float> Steps(float s, float r, int n, int k) { var l = new List<float>(); for (int i = 0; i <= n; i++) l.Add(-s / 2 + r * (1 - Mathf.Cos(i / (float)n * Mathf.PI / 2))); for (int i = 1; i < k; i++) l.Add(Mathf.Lerp(-s / 2 + r, s / 2 - r, i / (float)k)); for (int i = 0; i <= n; i++) l.Add(s / 2 - r + r * Mathf.Sin(i / (float)n * Mathf.PI / 2)); return l; }
        static readonly Vector3[] Ax = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        // 모서리가 둥근 상자. bulge = 면이 부푼 정도(쿠션). 게임판은 둥근 부분 조각 수를 줄였다 (Fine 을 켜면 시안과 같음)
        public bool Fine = false;
        public void RBox(string m, Vector3 c, Vector3 s, float r = -1, int N = 0, Vector3 bulge = default, int K = 0)
        {
            float mn = Mathf.Min(s.x, Mathf.Min(s.y, s.z)); if (r < 0) r = Mathf.Min(.005f, mn * .3f); r = Mathf.Min(r, mn * .4995f); if (N == 0) N = r > .03f ? 4 : r > .009f ? 2 : 1; if (K == 0) K = bulge == default ? 1 : 7; if (!Fine) { N = r > .06f ? Mathf.Min(N, 4) : r > .02f ? Mathf.Min(N, 2) : 1; K = Mathf.Min(K, 4); }
            var f = B(m); float q = Uv[m]; Vector2 o = new(Rf(0, 7), Rf(0, 7)); var inner = s / 2 - Vector3.one * r; if (!Fine && bulge == default) { if (r < .0022f || mn < .007f) { Plain(f, c, s, q, o); return; } if (N == 1) { Chamfer(f, c, s, r, q, o); return; } }
            foreach (var n in Ax)
            {
                Vector3 u = Mathf.Abs(n.y) > .5f ? Vector3.right : Vector3.Cross(Vector3.up, n), w = Vector3.Cross(n, u); float su = Vector3.Dot(s, Abs(u)), sw = Vector3.Dot(s, Abs(w)), sn = Vector3.Dot(s, Abs(n)), bg = Vector3.Dot(bulge, Abs(n));
                var cu = Steps(su, r, N, K); var cw = Steps(sw, r, N, K); int i0 = f.v.Count, W = cu.Count, ch = nChart++; bool swap = su > sw;
                foreach (var b in cw) foreach (var a in cu)
                {
                    var p = n * sn / 2 + u * a + w * b; var qq = V(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z)); var d = (p - qq).normalized; var pos = qq + d * r; var nn = d;
                    if (bg != 0) { float ta = 2 * a / su, tb = 2 * b / sw; pos += n * bg * (1 - ta * ta) * (1 - tb * tb); nn = (d + u * bg * 4 * ta / su * (1 - tb * tb) + w * bg * 4 * tb / sw * (1 - ta * ta)).normalized; }
                    f.v.Add(M.MultiplyPoint3x4(c + pos)); f.n.Add(M.MultiplyVector(nn).normalized); f.u.Add((swap ? new Vector2(b, a) : new Vector2(a, b)) * q + o); f.w.Add(new Vector2(a, b)); f.c.Add(ch);
                }
                for (int y = 0; y < cw.Count - 1; y++) for (int x = 0; x < W - 1; x++) { int i = i0 + y * W + x; f.t.Add(i); f.t.Add(i + 1); f.t.Add(i + W + 1); f.t.Add(i); f.t.Add(i + W + 1); f.t.Add(i + W); }
            }
        }
        // 축 a 면의 꼭짓점: 부호 세 개로 구석을 고르고, a 방향으로는 면까지, 나머지는 r 만큼 안쪽. 법선은 면 방향이라 모서리가 둥글게 보인다
        void Chamfer(Buf f, Vector3 c, Vector3 s, float r, float q, Vector2 o)
        {
            var h = s / 2; int[,] id = new int[3, 8]; var uv2 = new Vector2[3, 8]; var chs = new int[3, 2]; Vector3 Sg(int k) => new((k & 1) != 0 ? 1 : -1, (k & 2) != 0 ? 1 : -1, (k & 4) != 0 ? 1 : -1);
            Vector3 Pos(int a, int k) { var g = Sg(k); var p = new Vector3(g.x * (h.x - r), g.y * (h.y - r), g.z * (h.z - r)); p[a] = g[a] * h[a]; return p; }
            for (int a = 0; a < 3; a++) for (int e = 0; e < 2; e++)
                {
                    chs[a, e] = nChart++; var n = Vector3.zero; n[a] = e == 1 ? 1 : -1; Vector3 u = a == 1 ? Vector3.right : Vector3.Cross(Vector3.up, n), w = Vector3.Cross(n, u); bool swap = Vector3.Dot(s, Abs(u)) > Vector3.Dot(s, Abs(w)); var ks = new List<int>(); for (int k = 0; k < 8; k++) if (((k >> a) & 1) == e) ks.Add(k);
                    foreach (var k in ks) { var p = Pos(a, k); var l = new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, w)); id[a, k] = f.v.Count; uv2[a, k] = l; f.v.Add(M.MultiplyPoint3x4(c + p)); f.n.Add(M.MultiplyVector(n).normalized); f.u.Add((swap ? new Vector2(l.y, l.x) : l) * q + o); f.w.Add(l); f.c.Add(chs[a, e]); }
                    ks.Sort((A, B) => { var pa = uv2[a, A]; var pb = uv2[a, B]; return Mathf.Atan2(pa.y, pa.x).CompareTo(Mathf.Atan2(pb.y, pb.x)); }); Tri(f, id[a, ks[0]], id[a, ks[1]], id[a, ks[2]], n); Tri(f, id[a, ks[0]], id[a, ks[2]], id[a, ks[3]], n);
                }
            int Dup(int a, int k, int like, int lk) { if (InProp) return id[a, k]; int i = f.v.Count; f.v.Add(f.v[id[a, k]]); f.n.Add(f.n[id[a, k]]); f.u.Add(f.u[id[a, k]]); f.w.Add(uv2[like, lk]); f.c.Add(chs[like, (lk >> like) & 1]); return i; }   // 고정된 면이면 빛 굽기 자리를 옆면 가장자리로 모은다
            for (int a = 0; a < 3; a++) for (int b = a + 1; b < 3; b++) { int t = 3 - a - b; for (int k = 0; k < 8; k++) { if (((k >> t) & 1) == 1) continue; int k2 = k | (1 << t); var g = Sg(k); g[t] = 0; int p0 = id[a, k], p1 = Dup(b, k, a, k), p2 = Dup(b, k2, a, k2), p3 = id[a, k2]; Tri(f, p0, p1, p2, g); Tri(f, p0, p2, p3, g); } }
            for (int k = 0; k < 8; k++) Tri(f, id[0, k], Dup(1, k, 0, k), Dup(2, k, 0, k), Sg(k));
        }
        void Tri(Buf f, int a, int b, int c, Vector3 outward) { var n = Vector3.Cross(f.v[b] - f.v[a], f.v[c] - f.v[a]); if (Vector3.Dot(n, M.MultiplyVector(outward)) < 0) (b, c) = (c, b); f.t.Add(a); f.t.Add(b); f.t.Add(c); }
        void Plain(Buf f, Vector3 c, Vector3 s, float q, Vector2 o)
        {
            foreach (var n in Ax) { Vector3 u = Mathf.Abs(n.y) > .5f ? Vector3.right : Vector3.Cross(Vector3.up, n), w = Vector3.Cross(n, u); float su = Vector3.Dot(s, Abs(u)) / 2, sw = Vector3.Dot(s, Abs(w)) / 2, sn = Vector3.Dot(s, Abs(n)) / 2; bool swap = su > sw; Vector3 P(float a, float b) => c + n * sn + u * a + w * b; Vector2 T(float a, float b) => (swap ? new Vector2(b, a) : new Vector2(a, b)) * q + o; Q4(f, P(-su, -sw), P(su, -sw), P(su, sw), P(-su, sw), n, n, n, n, T(-su, -sw), T(su, -sw), T(su, sw), T(-su, sw), nChart++, new(-su, -sw), new(su, -sw), new(su, sw), new(-su, sw)); }
        }
        public void RB(string m, float x0, float x1, float y0, float y1, float z0, float z1, float r = -1) => RBox(m, V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)), r);
        public void Bar(string m, Vector3 a, Vector3 b, float w, float h, float r = -1) { var d = b - a; if (d.sqrMagnitude < 1e-8f) return; At((a + b) / 2, Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > .98f ? Vector3.forward : Vector3.up), () => RBox(m, Vector3.zero, V(w, h, d.magnitude), r)); }

        // ── 단면을 길 따라 밀기 ── 단면은 (오른쪽, 위), 시계 방향으로 닫으면 바깥이 앞
        static Vector2 Nr(Vector2 a, Vector2 b) { var d = b - a; return new Vector2(-d.y, d.x).normalized; }
        static List<(Vector2 a, Vector2 b, Vector2 na, Vector2 nb, float la, float lb)> Edges(IList<Vector2> p, bool closed, float ang)
        {
            int n = p.Count, e = closed ? n : n - 1; var nn = new Vector2[e]; for (int i = 0; i < e; i++) nn[i] = Nr(p[i], p[(i + 1) % n]); var o = new List<(Vector2, Vector2, Vector2, Vector2, float, float)>(); float l = 0, c = Mathf.Cos(ang * Mathf.Deg2Rad);
            for (int i = 0; i < e; i++) { int pr = i - 1 < 0 ? (closed ? e - 1 : -1) : i - 1, nx = i + 1 >= e ? (closed ? 0 : -1) : i + 1; var a = p[i]; var b = p[(i + 1) % n]; float L = (b - a).magnitude; if (L < 1e-6f) continue; var na = pr >= 0 && Vector2.Dot(nn[pr], nn[i]) > c ? (nn[pr] + nn[i]).normalized : nn[i]; var nb = nx >= 0 && Vector2.Dot(nn[nx], nn[i]) > c ? (nn[nx] + nn[i]).normalized : nn[i]; o.Add((a, b, na, nb, l, l + L)); l += L; }
            return o;
        }
        public void Sweep(string m, IList<Vector2> prof, IList<Vector3> path, bool closedProf = true, float ang = 35, Vector3? up0 = null, bool loop = false, bool caps = true, bool pt = false)
        {
            var f = B(m); float q = Uv[m]; int n = path.Count, ch = nChart++; var up = up0 ?? Vector3.up; var fr = new (Vector3 p, Vector3 r, Vector3 u, float s)[n]; float len = 0; Vector3 lastR = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                Vector3 t0 = i > 0 ? (path[i] - path[i - 1]).normalized : loop ? (path[0] - path[n - 1]).normalized : Vector3.zero, t1 = i < n - 1 ? (path[i + 1] - path[i]).normalized : loop ? (path[0] - path[n - 1]).normalized : Vector3.zero; var t = (t0 + t1).normalized; float k = t0 != Vector3.zero && t1 != Vector3.zero ? 1 / Mathf.Max(.3f, Vector3.Dot(t, t1)) : 1;
                var r = pt && lastR != Vector3.zero ? lastR - t * Vector3.Dot(lastR, t) : Vector3.Cross(up, t); if (r.sqrMagnitude < 1e-4f) r = lastR != Vector3.zero ? lastR : Vector3.Cross(Vector3.forward, t).sqrMagnitude > 1e-4f ? Vector3.Cross(Vector3.forward, t) : Vector3.right; r.Normalize(); lastR = r; if (i > 0) len += (path[i] - path[i - 1]).magnitude; fr[i] = (path[i], r * k, Vector3.Cross(t, r).normalized, len);
            }
            Vector3 P(int i, Vector2 a) => fr[i].p + fr[i].r * a.x + fr[i].u * a.y; Vector3 Nn(int i, Vector2 a) => (fr[i].r.normalized * a.x + fr[i].u * a.y).normalized; var ed = Edges(prof, closedProf, ang); int segs = loop ? n : n - 1;
            for (int i = 0; i < segs; i++) { int j = (i + 1) % n; float s0 = fr[i].s, s1 = j == 0 ? fr[i].s + (path[0] - path[i]).magnitude : fr[j].s; foreach (var e in ed) { Vector2 A = new(e.la, s0), Bb = new(e.la, s1), C = new(e.lb, s1), D = new(e.lb, s0); Q4(f, P(i, e.a), P(j, e.a), P(j, e.b), P(i, e.b), Nn(i, e.na), Nn(j, e.na), Nn(j, e.nb), Nn(i, e.nb), A * q, Bb * q, C * q, D * q, ch, A, Bb, C, D); } }
            if (caps && closedProf && !loop) { for (int e = 0; e < 2; e++) { int i = e == 0 ? 0 : n - 1, cc = nChart++; var t = Vector3.Cross(fr[i].r, fr[i].u).normalized * (e == 0 ? -1 : 1); int b0 = f.v.Count; foreach (var p in prof) { f.v.Add(M.MultiplyPoint3x4(P(i, p))); f.n.Add(M.MultiplyVector(t).normalized); f.u.Add(p * q); f.w.Add(p); f.c.Add(cc); } for (int k = 1; k + 1 < prof.Count; k++) { f.t.Add(b0); if (e == 1) { f.t.Add(b0 + k + 1); f.t.Add(b0 + k); } else { f.t.Add(b0 + k); f.t.Add(b0 + k + 1); } } } }
        }
        public static Vector2[] Circle(float r, int seg) { var o = new Vector2[seg]; for (int i = 0; i < seg; i++) { float a = -Mathf.PI * 2 * i / seg; o[i] = new(Mathf.Cos(a) * r, Mathf.Sin(a) * r); } return o; }
        public static Vector2[] Rect2(float w, float h, float r, int n = 3) { var o = new List<Vector2>(); (float x, float y, float a)[] c = { (w / 2 - r, h / 2 - r, 90), (w / 2 - r, -h / 2 + r, 0), (-w / 2 + r, -h / 2 + r, -90), (-w / 2 + r, h / 2 - r, -180) }; foreach (var k in c) for (int i = 0; i <= n; i++) { float a = (k.a - 90f * i / n) * Mathf.Deg2Rad; o.Add(new(k.x + Mathf.Cos(a) * r, k.y + Mathf.Sin(a) * r)); } return o.ToArray(); }
        public static List<Vector3> Curve(IList<Vector3> p, int sub) { var o = new List<Vector3>(); for (int i = 0; i + 1 < p.Count; i++) { Vector3 a = i > 0 ? p[i - 1] : p[0] * 2 - p[1], b = p[i], c = p[i + 1], d = i + 2 < p.Count ? p[i + 2] : c * 2 - b; for (int k = 0; k < sub; k++) { float t = k / (float)sub; o.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); } } o.Add(p[^1]); return o; }
        int Sg(int seg, float r) => Fine ? seg : Mathf.Clamp(Mathf.Min(seg, r < .012f ? 6 : r < .03f ? 8 : r < .08f ? 14 : r < .3f ? 22 : 40), 5, 72);
        public void Tube(string m, float r, int seg, int sub, params Vector3[] p) { if (!Fine) sub = Mathf.Max(1, Mathf.Min(sub, 4)); Sweep(m, Circle(r, Sg(seg, r)), sub > 1 ? Curve(p, sub) : p, true, 80, p.Length > 1 && Mathf.Abs((p[1] - p[0]).normalized.y) > .9f ? Vector3.forward : Vector3.up, false, true, true); }
        // ── 회전체 ── 아래에서 위로 적은 (반지름, 높이)
        public void Lathe(string m, Vector3 c, int seg, params Vector2[] pr) => LatheA(m, c, seg, 35, pr);
        public void LatheA(string m, Vector3 c, int seg, float ang, Vector2[] pr, float a0 = 0, float a1 = 360)
        {
            float R0 = 0; foreach (var p in pr) R0 = Mathf.Max(R0, p.x); if (a1 - a0 > 359) seg = Sg(seg, R0); var f = B(m); float q = Uv[m], uo = Rf(0, 5); int ch = nChart++; foreach (var e in Edges(pr, false, ang)) { float rr = Mathf.Max(e.a.x, e.b.x); for (int s = 0; s < seg; s++) { float t0 = Mathf.Lerp(a0, a1, s / (float)seg) * Mathf.Deg2Rad, t1 = Mathf.Lerp(a0, a1, (s + 1) / (float)seg) * Mathf.Deg2Rad; Vector3 P(Vector2 p, float t) => c + V(p.x * Mathf.Cos(t), p.y, p.x * Mathf.Sin(t)); Vector3 Nn(Vector2 n, float t) => V(-n.x * Mathf.Cos(t), -n.y, -n.x * Mathf.Sin(t)); Q4(f, P(e.a, t0), P(e.b, t0), P(e.b, t1), P(e.a, t1), Nn(e.na, t0), Nn(e.nb, t0), Nn(e.nb, t1), Nn(e.na, t1), new Vector2(t0 * rr + uo, e.la) * q, new Vector2(t0 * rr + uo, e.lb) * q, new Vector2(t1 * rr + uo, e.lb) * q, new Vector2(t1 * rr + uo, e.la) * q, ch, new(t0 * R0, e.la), new(t0 * R0, e.lb), new(t1 * R0, e.lb), new(t1 * R0, e.la)); } }
        }
        public void Cyl(string m, Vector3 c, float r, float h, int seg = 28, float bev = -1) { if (bev < 0) bev = Mathf.Min(.003f, Mathf.Min(r, h) * .25f); if (!Fine && r < .03f) { Lathe(m, c, seg, new(0, 0), new(r, 0), new(r, h), new(0, h)); return; } Lathe(m, c, seg, new(0, 0), new(r - bev, 0), new(r, bev), new(r, h - bev), new(r - bev, h), new(0, h)); }

        // ── 돌판 ── 판마다 무늬 위치와 기울기가 조금씩 달라 비치는 그림이 이음매에서 어긋난다. 빛 굽기 조각은 판 전체가 하나
        int slabCh; Vector2 slabO;
        public void Slabs(Func<int, int, Vector2, string> mat, Vector3 o, Vector3 u, Vector3 w, float lu, float lw, float su, float sw, float gap = .003f, float tilt = .12f, bool brick = false, string grout = "grout", float dep = .003f)
        {
            var n = Vector3.Cross(w, u).normalized; if (grout != null) Quad(grout, o - n * dep, o + w * lw - n * dep, o + w * lw + u * lu - n * dep, o + u * lu - n * dep);
            int ny = Mathf.CeilToInt(lw / sw - 1e-3f), nx = Mathf.CeilToInt(lu / su - 1e-3f) + (brick ? 1 : 0); slabs.Clear();
            for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++)
                {
                    float a = x * su - (brick && y % 2 == 1 ? su / 2 : 0), b = a + su, c = y * sw, d = c + sw; a = Mathf.Max(a, 0); b = Mathf.Min(b, lu); d = Mathf.Min(d, lw); if (b - a < .02f || d - c < .02f) continue; var m = mat(x, y, new((a + b) / 2, (c + d) / 2)); if (m == null) continue; if (!slabs.TryGetValue(m, out slabCh)) slabs[m] = slabCh = nChart++; slabO = Vector2.zero; Slab(m, o, u, w, n, a, b, c, d, gap, tilt, dep, slabCh);
                }
        }
        readonly Dictionary<string, int> slabs = new(); public float edge = .55f; public int grain = 0;
        public void Slab(string m, Vector3 o, Vector3 u, Vector3 w, Vector3 n, float a, float b, float c, float d, float gap, float tilt, float dep, int ch = -1)
        {
            if (ch < 0) ch = nChart++; float g = gap / 2, v = Mathf.Min(.0016f, dep * .8f); Vector2 off = new(Rf(0, 9), Rf(0, 9)); var f = B(m); float q = Uv[m]; var nn = (n + (u * Rf(-1, 1) + w * Rf(-1, 1)) * tilt * Mathf.Deg2Rad).normalized; bool sp = R.Next(2) == 0 && grain == 0;
            Vector3 P(float x, float y, float h) => o + u * x + w * y + n * h; Vector2 T(float x, float y) => (sp ? new Vector2(x - a, y - c) : new Vector2(y - c, a - x)) * q + off;
            Q4(f, P(a + g + v, c + g + v, 0), P(a + g + v, d - g - v, 0), P(b - g - v, d - g - v, 0), P(b - g - v, c + g + v, 0), nn, nn, nn, nn, T(a + g + v, c + g + v), T(a + g + v, d - g - v), T(b - g - v, d - g - v), T(b - g - v, c + g + v), ch, new(a + g, c + g), new(a + g, d - g), new(b - g, d - g), new(b - g, c + g));
            (float x0, float y0, float x1, float y1, Vector3 s)[] e = { (a, c, a, d, -u), (a, d, b, d, w), (b, d, b, c, u), (b, c, a, c, -w) };
            foreach (var k in e) { float I(float z, float lo, float hi, float t) => z <= lo + 1e-5f ? lo + t : hi - t; Vector3 O(float x, float y, float t, float h) => P(I(x, a, b, t), I(y, c, d, t), h); Vector2 L(float x, float y) => new(I(x, a, b, g), I(y, c, d, g)); var nb = (n + k.s * edge).normalized; Q4(f, O(k.x0, k.y0, g, -dep), O(k.x1, k.y1, g, -dep), O(k.x1, k.y1, g + v, 0), O(k.x0, k.y0, g + v, 0), nb, nb, nb, nb, T(k.x0, k.y0), T(k.x1, k.y1), T(k.x1, k.y1), T(k.x0, k.y0), ch, L(k.x0, k.y0), L(k.x1, k.y1), L(k.x1, k.y1), L(k.x0, k.y0)); }
        }
        // 돌판을 두른 둥근 기둥
        public void SlabColumn(string m, Vector3 c, float r, float y0, float y1, int around, float course, int seg = 10, float gap = .004f, string grout = "grout")
        {
            if (!Fine) seg = Mathf.Min(seg, 8); LatheA(grout, c, around * seg, 35, new Vector2[] { new(r - .004f, y0), new(r - .004f, y1) }); int ny = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / course)); float h = (y1 - y0) / ny, ga = gap / r * Mathf.Rad2Deg;
            for (int y = 0; y < ny; y++) for (int i = 0; i < around; i++) { float a0 = 360f * i / around + ga / 2, a1 = 360f * (i + 1) / around - ga / 2, b = y0 + y * h + gap / 2, t = y0 + (y + 1) * h - gap / 2; LatheA(m, c, seg, 20, new Vector2[] { new(r - .004f, b), new(r, b + .0015f), new(r, t - .0015f), new(r - .004f, t) }, a0, a1); }
        }
        // 주름 커튼
        public void Curtain(string m, Vector3 a, Vector3 b, float y0, float y1, float fold, float depth, int sub = 8)
        {
            if (!Fine) sub = Mathf.Min(sub, 6); var d = b - a; float L = d.magnitude; d /= L; var s = Vector3.Cross(Vector3.up, d); int n = Mathf.RoundToInt(L / fold) * sub, c0 = nChart++, c1 = nChart++; var f = B(m); float q = Uv[m], ph = Rf(0, 6); float O(float x, float y) => Mathf.Sin(x / fold * 6.283f + Mathf.Sin(x * 1.7f + ph) * .7f) * depth * Mathf.Lerp(1.1f, .75f, (y - y0) / (y1 - y0)); int rows = Fine ? 4 : 2;
            for (int r = 0; r < rows; r++) for (int i = 0; i < n; i++) { float x0 = L * i / n, x1 = L * (i + 1) / n, ya = Mathf.Lerp(y0, y1, r / (float)rows), yb = Mathf.Lerp(y0, y1, (r + 1) / (float)rows); Vector3 P(float x, float y) => a + d * x + s * O(x, y) + Vector3.up * y; Vector3 N(float x, float y) { float g = (O(x + .004f, y) - O(x - .004f, y)) / .008f; return (s - d * g).normalized; } Vector2 A = new(x0, ya), Bb = new(x0, yb), C = new(x1, yb), D = new(x1, ya); Q4(f, P(x0, ya), P(x0, yb), P(x1, yb), P(x1, ya), -N(x0, ya), -N(x0, yb), -N(x1, yb), -N(x1, ya), A * q, Bb * q, C * q, D * q, c0, A, Bb, C, D); Q4(f, P(x1, ya), P(x1, yb), P(x0, yb), P(x0, ya), N(x1, ya), N(x1, yb), N(x0, yb), N(x0, ya), D * q, C * q, Bb * q, A * q, c1, D, C, Bb, A); }
        }

        // ── 메시 굳히기 ──
        static bool Win(string m) => m.StartsWith("night");
        public static float Density = 8;   // 빛 굽기 촘촘함 (텍셀/m)
        // 조각들을 정사각형 안에 채워 넣고 UV2(0~1)를 만든다. atlas = 한 변 길이(m)
        Mesh Join(string name, List<string> keys, bool lm, out int tris, out float atlas)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var w = new List<Vector2>(); var c = new List<int>(); var subs = new List<int[]>(); tris = 0; atlas = 1;
            foreach (var key in keys) { var b = bufs[key]; int o = v.Count; v.AddRange(b.v); n.AddRange(b.n); u.AddRange(b.u); w.AddRange(b.w); c.AddRange(b.c); subs.Add(b.t.Select(t => t + o).ToArray()); tris += b.t.Count / 3; }
            var me = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; me.SetVertices(v); me.SetNormals(n); me.SetUVs(0, u); if (lm) me.SetUVs(1, Pack(w, c, out atlas)); me.subMeshCount = subs.Count; for (int i = 0; i < subs.Count; i++) me.SetTriangles(subs[i], i, false); me.RecalculateBounds(); me.RecalculateTangents(); return me;
        }
        static List<Vector2> Pack(List<Vector2> w, List<int> c, out float atlas)
        {
            var mn = new Dictionary<int, Vector2>(); var mx = new Dictionary<int, Vector2>(); for (int i = 0; i < w.Count; i++) { var k = c[i]; if (!mn.TryGetValue(k, out var a)) { mn[k] = mx[k] = w[i]; } else { mn[k] = Vector2.Min(a, w[i]); mx[k] = Vector2.Max(mx[k], w[i]); } }
            float pad = 2.5f / Density; var it = mn.Keys.Select(k => { var d = mx[k] - mn[k]; bool rot = d.y > d.x; return (k, w: (rot ? d.y : d.x) + pad, h: (rot ? d.x : d.y) + pad, rot); }).OrderByDescending(q => q.h).ThenByDescending(q => q.w).ThenBy(q => q.k).ToList();
            float area = it.Sum(q => q.w * q.h), W = Mathf.Max(Mathf.Sqrt(area) * 1.04f, it.Max(q => q.w)); var pos = new Dictionary<int, (float x, float y, bool rot)>();
            for (int tr = 0; tr < 12; tr++) { float H = Shelf(it, W, pos); if (H <= W * 1.02f || tr == 11) { atlas = Mathf.Max(W, H); var o = new List<Vector2>(w.Count); for (int i = 0; i < w.Count; i++) { var p = pos[c[i]]; var l = w[i] - mn[c[i]]; if (p.rot) l = new Vector2(l.y, l.x); o.Add(new Vector2((p.x + pad / 2 + l.x) / atlas, (p.y + pad / 2 + l.y) / atlas)); } return o; } W *= 1.05f; }
            atlas = W; return w;
        }
        // 선반 채우기: 키 큰 것부터, 남은 선반 중 가장 딱 맞는 곳에
        static float Shelf(List<(int k, float w, float h, bool rot)> it, float W, Dictionary<int, (float, float, bool)> pos)
        {
            pos.Clear(); var sh = new List<(float y, float h, float x)>(); float H = 0; foreach (var q in it) { int best = -1; float bw = 1e9f; for (int i = 0; i < sh.Count; i++) { var s = sh[i]; if (s.x + q.w <= W + 1e-4f && q.h <= s.h + 1e-4f) { float waste = s.h - q.h; if (waste < bw) { bw = waste; best = i; } } } if (best >= 0 && bw < Mathf.Max(.35f, q.h * .8f)) { var s = sh[best]; pos[q.k] = (s.x, s.y, q.rot); sh[best] = (s.y, s.h, s.x + q.w); } else { pos[q.k] = (0, H, q.rot); sh.Add((H, q.h, q.w)); H += q.h; } } return H;
        }

        public class BuildInfo { public GameObject go; public int tris, insts, cols; public float atlas; }
        // 지금까지 그린 것을 씬에 놓는다. 고정된 면 = 빛 구움, 유리 = 따로, 물건 = 같은 메시 여러 개
        public BuildInfo Build(string name, Transform parent, Func<Mesh, string, Mesh> save, float lmScale = 1, bool split = true)
        {
            var info = new BuildInfo { go = new GameObject(name) }; var root = info.go.transform; if (parent) root.SetParent(parent, false);
            var all = bufs.Keys.OrderBy(q => q, StringComparer.Ordinal).ToList(); var solid = all.Where(q => Mats[q].renderQueue < 3000 && !Win(q)).ToList(); var win = all.Where(Win).ToList(); var glass = all.Where(q => Mats[q].renderQueue >= 3000).ToList();
            if (solid.Count > 0)
            {
                var me = Join(name, solid, true, out int t, out float at); info.tris += t; info.atlas = at; me = save(me, name); var g = new GameObject("Shell"); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = me; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = solid.Select(q => Mats[q]).ToArray(); r.shadowCastingMode = ShadowCastingMode.On; r.receiveGI = ReceiveGI.Lightmaps; r.scaleInLightmap = lmScale;
                GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            }
            if (win.Count > 0)
            {
                var me = Join(name + "_Win", win, false, out int t, out _); info.tris += t; me = save(me, name + "_Win"); var g = new GameObject("Window"); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = me; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = win.Select(q => Mats[q]).ToArray(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            }
            if (glass.Count > 0)
            {
                var me = Join(name + "_Glass", glass, false, out int t, out _); info.tris += t; me = save(me, name + "_Glass"); var g = new GameObject("Glass"); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = me; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = glass.Select(q => Mats[q]).ToArray(); r.shadowCastingMode = ShadowCastingMode.Off; GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.OccludeeStatic);
            }
            if (insts.Count > 0)
            {
                var pr = new GameObject("Props").transform; pr.SetParent(root, false);
                foreach (var i in insts) { var g = Spawn(i, pr, save); info.tris += Lib[i.key].tris; i.then?.Invoke(g); }
            }
            AddCols(root, cols, "Col"); info.insts = insts.Count; info.cols = cols.Count; bufs = new(); insts.Clear(); cols = new(); nChart = 0; return info;
        }
        public static GameObject Spawn(InstRec i, Transform parent, Func<Mesh, string, Mesh> save)
        {
            var pm = Lib[i.key]; if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(pm.mesh))) pm.mesh = save(pm.mesh, "@" + pm.key); var g = new GameObject(i.name); g.transform.SetParent(parent, false); g.transform.localPosition = i.p; g.transform.localRotation = i.q; if (i.s != 1) g.transform.localScale = Vector3.one * i.s; g.AddComponent<MeshFilter>().sharedMesh = pm.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = pm.mats; r.receiveGI = ReceiveGI.LightProbes; float big = pm.b.size.magnitude; r.shadowCastingMode = pm.glassOnly || !pm.shadow || big < .12f ? ShadowCastingMode.Off : ShadowCastingMode.On;
            var fl = StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic; if (big > .35f && !pm.glassOnly) fl |= StaticEditorFlags.ContributeGI; GameObjectUtility.SetStaticEditorFlags(g, fl);
            if (i.col) foreach (var c in pm.cols) { if (c.ceil) { var hc = new GameObject("ColCeil"); hc.transform.SetParent(g.transform, false); hc.transform.localPosition = c.c; hc.transform.localRotation = c.q; hc.AddComponent<BoxCollider>().size = c.s; continue; } if (Quaternion.Angle(c.q, Quaternion.identity) < .5f) { var b = g.AddComponent<BoxCollider>(); b.center = c.c; b.size = c.s; } else { var h = new GameObject("c"); h.transform.SetParent(g.transform, false); h.transform.localPosition = c.c; h.transform.localRotation = c.q; h.AddComponent<BoxCollider>().size = c.s; } } return g;
        }
        // 축에 나란한 상자는 한 물체에 몰아 넣는다 (씬 파일이 작아짐)
        public static void AddCols(Transform root, List<ColBox> cols, string name)
        {
            if (cols.Count == 0) return; GameObject flat = null; foreach (var c in cols)
            {
                if (c.ceil) { var hc = new GameObject(name + "Ceil"); hc.transform.SetParent(root, false); hc.transform.localPosition = c.c; hc.transform.localRotation = c.q; hc.AddComponent<BoxCollider>().size = c.s; continue; }
                var e = c.q.eulerAngles; bool ax = Mathf.Abs(Mathf.DeltaAngle(e.x, 0)) < .05f && Mathf.Abs(Mathf.DeltaAngle(e.z, 0)) < .05f; float y = Mathf.Repeat(e.y, 90); ax &= y < .05f || y > 89.95f;
                if (ax) { if (!flat) { flat = new GameObject(name); flat.transform.SetParent(root, false); flat.isStatic = false; } var b = flat.AddComponent<BoxCollider>(); b.center = c.c; bool sw = Mathf.RoundToInt(e.y / 90) % 2 != 0; b.size = sw ? new Vector3(c.s.z, c.s.y, c.s.x) : c.s; }
                else { var h = new GameObject(name + "R"); h.transform.SetParent(root, false); h.transform.localPosition = c.c; h.transform.localRotation = c.q; h.AddComponent<BoxCollider>().size = c.s; }
            }
        }
        public long BufTris() => bufs.Values.Sum(b => (long)b.t.Count / 3);
    }
    public static class K2X
    {
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        public static void Frus(this K2 k, string m, float a, float y0, float b, float y1) { Vector3[] p = { V(-a, y0, -a), V(a, y0, -a), V(a, y0, a), V(-a, y0, a) }, q = { V(-b, y1, -b), V(b, y1, -b), V(b, y1, b), V(-b, y1, b) }; for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; k.Quad(m, p[i], p[j], q[j], q[i]); k.Quad(m, p[j], p[i], q[i], q[j]); } }
        public static void Cyl2(this K2 k, string m, Vector3 c, Vector3 dir, float r, float h, int seg = 22) => k.At(c, Quaternion.FromToRotation(Vector3.up, dir), () => k.Cyl(m, Vector3.zero, r, h, seg));
        // 양면 띠: a,b(왼쪽 아래·위) c,d(오른쪽 위·아래)
        public static void ImgQ(this K2 k, string m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u0, float u1) => k.RawQuad(m, a, b, c, d, new Vector2(u0, 0), new Vector2(u0, 1), new Vector2(u1, 1), new Vector2(u1, 0));
    }
}
