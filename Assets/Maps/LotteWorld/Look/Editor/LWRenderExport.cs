// LWRenderExport.cs — 블렌더 렌더(PPT 사진)용으로 롯데월드 씬 두 개를 통째로 내보낸다. 씬은 바꾸지도 저장하지도 않는다.
// 메뉴: Tools > LotteWorld > Render Export (블렌더용)
// 결과: Assets/_render_export~/  (~ 로 끝나는 폴더라 Unity 가 읽지 않음)
//   lw_index.json : 재질·조각·조명·표시점(퓨즈·스폰·숨는 곳)
//   lw_geom_<k>.bin : 조각마다 월드 좌표 위치(float3) · 노멀(float3) · UV(float2) · 삼각형(int32), 텍스처 JPG/PNG 바이트
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LWRenderExport
{
    const string OutDir = "Assets/_render_export~";
    static readonly string[] ScenePaths = { "Assets/Maps/LotteWorld/Map3_LotteWorld.unity", "Assets/Maps/LotteWorld/Map3_MagicIsland.unity" };
    const long PartLimit = 120L * 1024 * 1024;
    static readonly string[] Exclude = { "LotteWorld_Interior", "LW_Gameplay/Monsters", "Blockout/", "HideSpots (자동 배치)" };

    class Writer
    {
        public int part = -1; public FileStream fs; public System.IO.Compression.GZipStream gz; public BinaryWriter bw; public long pos;
        public void Ensure(long need)
        {
            if (bw != null && pos + need < PartLimit) return;
            if (bw != null) { bw.Flush(); gz.Close(); fs.Close(); }
            part++; fs = new FileStream(OutDir + "/lw_geom_" + part + ".bin.gz", FileMode.Create); gz = new System.IO.Compression.GZipStream(fs, System.IO.Compression.CompressionLevel.Optimal); bw = new BinaryWriter(gz); pos = 0;
        }
        public void Close() { if (bw != null) { bw.Flush(); gz.Close(); fs.Close(); } }
    }

    static string J(string s) { return "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }
    static string F(float f) { return f.ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture); }
    static string PathOf(Transform t) { var sb = new StringBuilder(t.name); while (t.parent != null) { t = t.parent; sb.Insert(0, t.name + "/"); } return sb.ToString(); }

    [MenuItem("Tools/LotteWorld/Render Export (블렌더용)")]
    public static void Export()
    {
        Directory.CreateDirectory(OutDir);
        foreach (var f in Directory.GetFiles(OutDir)) File.Delete(f);
        var opened = new List<Scene>();
        foreach (var p in ScenePaths)
        {
            var s = SceneManager.GetSceneByPath(p);
            if (!s.IsValid() || !s.isLoaded) { s = EditorSceneManager.OpenScene(p, OpenSceneMode.Additive); opened.Add(s); }
        }
        var w = new Writer();
        var mats = new Dictionary<Material, int>(); var matJson = new List<string>();
        var texs = new Dictionary<Texture, int>(); var texJson = new List<string>();
        var chunks = new List<string>(); var lights = new List<string>(); var marks = new List<string>();
        long tris = 0;
        try
        {
            for (int si = 0; si < SceneManager.sceneCount; si++)
            {
                var scene = SceneManager.GetSceneAt(si);
                if (!scene.isLoaded) continue;
                bool mine = System.Array.IndexOf(ScenePaths, scene.path) >= 0;
                if (!mine) continue;
                // LOD0 아닌 렌더러 건너뛰기
                var skip = new HashSet<Renderer>();
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var lg in root.GetComponentsInChildren<LODGroup>(false))
                    { var lods = lg.GetLODs(); for (int i = 1; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r) skip.Add(r); }
                foreach (var root in scene.GetRootGameObjects())
                {
                    EditorUtility.DisplayProgressBar("Render Export", scene.name + " / " + root.name, 0.5f);
                    foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(false))
                    {
                        if (!mr.enabled || skip.Contains(mr)) continue;
                        var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                        Dump(w, mf.sharedMesh, mr.transform.localToWorldMatrix, mr.sharedMaterials, PathOf(mr.transform), scene.name, mats, matJson, texs, texJson, chunks, ref tris);
                    }
                    foreach (var sr in root.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                    {
                        if (!sr.enabled || !sr.sharedMesh) continue;
                        var m = new Mesh(); sr.BakeMesh(m, true);
                        Dump(w, m, Matrix4x4.TRS(sr.transform.position, sr.transform.rotation, Vector3.one), sr.sharedMaterials, PathOf(sr.transform), scene.name, mats, matJson, texs, texJson, chunks, ref tris);
                        Object.DestroyImmediate(m);
                    }
                    foreach (var l in root.GetComponentsInChildren<Light>(false))
                    {
                        if (!l.enabled) continue;
                        var p = l.transform.position; var fw = l.transform.forward;
                        lights.Add("{\"name\":" + J(PathOf(l.transform)) + ",\"type\":" + J(l.type.ToString()) + ",\"p\":[" + F(p.x) + "," + F(p.y) + "," + F(p.z) + "],\"fwd\":[" + F(fw.x) + "," + F(fw.y) + "," + F(fw.z) +
                                   "],\"col\":[" + F(l.color.r) + "," + F(l.color.g) + "," + F(l.color.b) + "],\"int\":" + F(l.intensity) + ",\"range\":" + F(l.range) + ",\"spot\":" + F(l.spotAngle) + "}");
                    }
                    foreach (var t in root.GetComponentsInChildren<Transform>(false))
                    {
                        string n = t.name;
                        if (n.StartsWith("Fuse_") || n.StartsWith("Spawn_") || n == "HideSpot" || n.StartsWith("Monster") || n.StartsWith("LW_Player") || n.Contains("Escape") || n.Contains("Hide") || n.Contains("Quiz") || n.Contains("Board"))
                        {
                            var p = t.position; var fw = t.forward;
                            marks.Add("{\"name\":" + J(PathOf(t)) + ",\"scene\":" + J(scene.name) + ",\"p\":[" + F(p.x) + "," + F(p.y) + "," + F(p.z) + "],\"fwd\":[" + F(fw.x) + "," + F(fw.y) + "," + F(fw.z) + "]}");
                        }
                    }
                }
            }
        }
        finally
        {
            w.Close();
            EditorUtility.ClearProgressBar();
            foreach (var s in opened) EditorSceneManager.CloseScene(s, true);
        }
        var sb = new StringBuilder("{\n\"parts\":" + (w.part + 1) + ",\n\"materials\":[\n" + string.Join(",\n", matJson) + "],\n\"textures\":[\n" + string.Join(",\n", texJson) + "],\n\"chunks\":[\n" + string.Join(",\n", chunks) +
                                   "],\n\"lights\":[\n" + string.Join(",\n", lights) + "],\n\"marks\":[\n" + string.Join(",\n", marks) + "]}\n");
        File.WriteAllText(OutDir + "/lw_index.json", sb.ToString());
        Debug.Log("[Render Export] 끝: 조각 " + chunks.Count + ", 삼각형 " + tris + ", 재질 " + matJson.Count + ", 텍스처 " + texJson.Count + ", 조명 " + lights.Count + ", 표시점 " + marks.Count + ", 파일 " + (w.part + 1) + "개 → " + System.IO.Path.GetFullPath(OutDir));
    }

    static int MatId(Material m, Writer w, Dictionary<Material, int> mats, List<string> matJson, Dictionary<Texture, int> texs, List<string> texJson)
    {
        if (m == null) return -1;
        if (mats.TryGetValue(m, out int id)) return id;
        id = matJson.Count; mats[m] = id;
        Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
        Texture bt = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : (m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null);
        Color e = Color.black; Texture et = null;
        if (m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor")) { e = m.GetColor("_EmissionColor"); if (m.HasProperty("_EmissionMap")) et = m.GetTexture("_EmissionMap"); }
        float clip = m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > 0.5f ? (m.HasProperty("_Cutoff") ? m.GetFloat("_Cutoff") : 0.5f) : 0f;
        bool transp = m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f;
        float sm = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : 0.3f;
        float mt = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
        Vector2 ts = m.HasProperty("_BaseMap") ? m.GetTextureScale("_BaseMap") : Vector2.one, to = m.HasProperty("_BaseMap") ? m.GetTextureOffset("_BaseMap") : Vector2.zero;
        int bti = TexId(bt, w, texs, texJson, clip > 0 || transp), eti = TexId(et, w, texs, texJson, false);
        matJson.Add("{\"name\":" + J(m.name) + ",\"shader\":" + J(m.shader ? m.shader.name : "") + ",\"col\":[" + F(c.r) + "," + F(c.g) + "," + F(c.b) + "," + F(c.a) + "],\"tex\":" + bti +
                    ",\"emi\":[" + F(e.r) + "," + F(e.g) + "," + F(e.b) + "],\"etex\":" + eti + ",\"clip\":" + F(clip) + ",\"transp\":" + (transp ? "true" : "false") + ",\"smooth\":" + F(sm) + ",\"metal\":" + F(mt) +
                    ",\"ts\":[" + F(ts.x) + "," + F(ts.y) + "],\"to\":[" + F(to.x) + "," + F(to.y) + "]}");
        return id;
    }

    static int TexId(Texture t, Writer w, Dictionary<Texture, int> texs, List<string> texJson, bool alpha)
    {
        if (t == null || !(t is Texture2D)) return -1;
        if (texs.TryGetValue(t, out int id)) return id;
        id = texJson.Count; texs[t] = id;
        int max = 512, tw = t.width, th = t.height; float k = Mathf.Min(1f, (float)max / Mathf.Max(tw, th)); tw = Mathf.Max(4, (int)(tw * k)); th = Mathf.Max(4, (int)(th * k));
        var rt = RenderTexture.GetTemporary(tw, th, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(t, rt);
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tx = new Texture2D(tw, th, TextureFormat.RGBA32, false, false); tx.ReadPixels(new Rect(0, 0, tw, th), 0, 0); tx.Apply();
        RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        byte[] bytes = alpha ? tx.EncodeToPNG() : tx.EncodeToJPG(88);
        Object.DestroyImmediate(tx);
        w.Ensure(bytes.Length); long off = w.pos; w.bw.Write(bytes); w.pos += bytes.Length;
        texJson.Add("{\"name\":" + J(t.name) + ",\"part\":" + w.part + ",\"off\":" + off + ",\"len\":" + bytes.Length + ",\"fmt\":" + J(alpha ? "png" : "jpg") + "}");
        return id;
    }

    static void Dump(Writer w, Mesh mesh, Matrix4x4 M, Material[] ms, string path, string scene, Dictionary<Material, int> mats, List<string> matJson, Dictionary<Texture, int> texs, List<string> texJson, List<string> chunks, ref long tris)
    {
        foreach (var ex in Exclude) if (path.StartsWith(ex) || path.Contains("/" + ex)) return;
        Vector3[] v; Vector3[] n; Vector2[] uv;
        try { v = mesh.vertices; n = mesh.normals; uv = mesh.uv; } catch { return; }
        if (v == null || v.Length == 0) return;
        var N = M.inverse.transpose;
        for (int sub = 0; sub < mesh.subMeshCount; sub++)
        {
            if (mesh.GetTopology(sub) != MeshTopology.Triangles) continue;
            int[] idx = mesh.GetTriangles(sub); if (idx.Length == 0) continue;
            var mat = ms != null && ms.Length > 0 ? ms[Mathf.Min(sub, ms.Length - 1)] : null;
            int mid = MatId(mat, w, mats, matJson, texs, texJson);
            // 쓰는 꼭짓점만
            var map = new Dictionary<int, int>(); var order = new List<int>();
            for (int i = 0; i < idx.Length; i++) if (!map.ContainsKey(idx[i])) { map[idx[i]] = order.Count; order.Add(idx[i]); }
            bool i16 = order.Count <= 65535;
            long need = order.Count * 19L + idx.Length * (i16 ? 2L : 4L);
            w.Ensure(need); long off = w.pos;
            foreach (int o in order) { var p = M.MultiplyPoint3x4(v[o]); w.bw.Write(p.x); w.bw.Write(p.y); w.bw.Write(p.z); }
            foreach (int o in order) { var q = (n != null && n.Length == v.Length) ? N.MultiplyVector(n[o]).normalized : Vector3.up;
                w.bw.Write((sbyte)Mathf.RoundToInt(q.x * 127f)); w.bw.Write((sbyte)Mathf.RoundToInt(q.y * 127f)); w.bw.Write((sbyte)Mathf.RoundToInt(q.z * 127f)); }
            foreach (int o in order) { var t = (uv != null && uv.Length == v.Length) ? uv[o] : Vector2.zero; w.bw.Write(Mathf.FloatToHalf(t.x)); w.bw.Write(Mathf.FloatToHalf(t.y)); }
            for (int i = 0; i < idx.Length; i++) { if (i16) w.bw.Write((ushort)map[idx[i]]); else w.bw.Write(map[idx[i]]); }
            w.pos += need; tris += idx.Length / 3;
            chunks.Add("{\"name\":" + J(path) + ",\"scene\":" + J(scene) + ",\"mat\":" + mid + ",\"part\":" + w.part + ",\"off\":" + off + ",\"nv\":" + order.Count + ",\"ni\":" + idx.Length + ",\"i16\":" + (i16 ? "true" : "false") + ",\"flip\":" + (M.determinant < 0 ? "true" : "false") + "}");
        }
    }
}
#endif
