// LWGatePortalClear.cs — 롯데월드 북문 정면(매직아일랜드 쪽)에서 임시 껍데기 벽이 문 앞을 가리는 것을 걷어낸다.
//   북문 아치가 있는 건물(LotteWorld_NorthGate/MainGate)의 앞면은 z 125.8 인데, 그 0.6m 앞(z 126.4)에
//   건물 껍데기 벽(LotteWorld_Shell/Facades_Teal · Facades_White)과 임시 발코니 판(Blockout/Balcony2F_Slab)이 서 있다.
//   껍데기에는 문 자리가 x -57.5..-46.4, 높이 8.7m 까지만 뚫려 있어서, 바깥 문틀(Facade_GatePortal, x -57.7..-41.8, 높이 12m)
//   안쪽으로 청록 벽이 왼쪽 4.6m 와 위쪽 띠로 튀어나와 보였다.
//   → 바깥 문틀 안쪽 범위 전체에서 껍데기 벽·흰 띠·발코니 판을 잘라낸다 (보이는 메시와 충돌체 둘 다).
//   → 걷어내면 북문 건물 벽이 없는 자리가 뚫려 보이므로, 건물 앞면 바로 뒤에 같은 크림색 벽(NorthGate_PortalFill)을 세워 메운다.
// 메뉴: Tools > LotteWorld > 북문 앞 껍데기 벽 걷어내기      (다시 눌러도 됨. 씬 저장은 직접)
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LotteWorld.EditorTools
{
    public static class LWGatePortalClear
    {
        const string OutDir = "Assets/Maps/LotteWorld/SplitMeshes";
        static readonly string[] Targets = { "Facades_Teal", "Facades_White", "Balcony2F_Slab" };
        // 바깥 문틀 안쪽 (조금 넉넉하게: 넘치는 부분은 문틀 뒤라 보이지 않음)
        const float X0 = -57.95f, X1 = -41.55f, Y0 = -0.2f, Y1 = 12.05f, ZMin = 125.95f, ZMax = 126.95f;

        struct V { public Vector3 w, n; public Vector4 t; public Vector2 uv, uv2; }

        [MenuItem("Tools/LotteWorld/북문 앞 껍데기 벽 걷어내기", false, 311)]
        public static void Clear()
        {
            Scene scene = SceneManager.GetSceneByName("Map3_LotteWorld");
            if (!scene.IsValid() || !scene.isLoaded) { Debug.LogWarning("[북문 껍데기] Map3_LotteWorld 씬을 열어 두어야 함"); return; }
            if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder("Assets/Maps/LotteWorld", "SplitMeshes");
            string log = "";
            foreach (var root in scene.GetRootGameObjects())
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null || System.Array.IndexOf(Targets, mf.name) < 0) continue;
                    int cut;
                    Mesh m = Cut(mf, mf.name != "Facades_Teal", out cut);
                    if (m == null) continue;
                    string path = OutDir + "/NorthGatePortal_" + mf.name + ".asset";
                    AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(m, path);
                    Undo.RecordObject(mf, "북문 껍데기 벽");
                    mf.sharedMesh = m;
                    var mc = mf.GetComponent<MeshCollider>();
                    if (mc != null) { Undo.RecordObject(mc, "북문 껍데기 벽"); mc.sharedMesh = m; }
                    log += "  " + mf.name + " (면 " + cut + "개)";
                }
            log += Fill(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[북문 껍데기] 문틀 안쪽을 걷어냄:" + log + " — 씬 저장(Ctrl+S) 필요");
        }

        // 문 앞 얇은 층(z ZMin..ZMax) 안에 통째로 들어 있는 삼각형에서, 문틀 안쪽 사각형(x X0..X1, y Y0..Y1)에 걸친 부분을 잘라낸다
        // 껍데기를 걷어낸 자리 중 북문 건물 벽이 없는 곳(옆 기둥 자리, 위쪽 모서리)이 뚫려 보이므로,
        // 북문 건물 앞면 바로 뒤(5cm)에 같은 크림색 벽을 세운다. 건물 벽이 있는 곳은 그 벽이 앞에 보이고, 없는 곳만 이 벽이 보인다.
        // 아치가 있는 문 자리(껍데기에 원래 뚫려 있던 x OpenX0..OpenX1, 높이 OpenY 까지)는 비워 둔다.
        const string FillName = "NorthGate_PortalFill";
        const float OpenX0 = -57.6f, OpenX1 = -46.45f, OpenY = 8.55f, FillZ = 125.74f;

        static string Fill(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == FillName) Object.DestroyImmediate(root);
            Material cream = null;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
                if (r.sharedMaterial != null && r.sharedMaterial.name == "Tile_LW_CreamWhite") { cream = r.sharedMaterial; break; }

            var verts = new List<Vector3>(); var nors = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            Quad(X0, OpenX0, Y0, OpenY, verts, nors, uvs, tris);        // 문 자리 서쪽 가장자리
            Quad(OpenX1, X1, Y0, OpenY, verts, nors, uvs, tris);        // 문 자리 동쪽 기둥 자리
            Quad(X0, X1, OpenY, Y1, verts, nors, uvs, tris);            // 위쪽 띠
            // 바깥 문틀 뒷면(z ~126.9)과 이 벽(z FillZ) 사이가 1m 남짓 떠서 옆·위에서 틈으로 들여다보인다 → 문틀 안쪽 둘레를 따라 막는다
            const float rx0 = -57.72f, rx1 = -41.78f, ry = 11.92f, rz = 127.05f;
            Quad4(new Vector3(rx0, Y0, FillZ), new Vector3(rx0, ry, FillZ), new Vector3(rx0, ry, rz), new Vector3(rx0, Y0, rz), verts, nors, uvs, tris);     // 서쪽 옆면
            Quad4(new Vector3(rx1, Y0, FillZ), new Vector3(rx1, ry, FillZ), new Vector3(rx1, ry, rz), new Vector3(rx1, Y0, rz), verts, nors, uvs, tris);     // 동쪽 옆면
            Quad4(new Vector3(rx0, ry, FillZ), new Vector3(rx1, ry, FillZ), new Vector3(rx1, ry, rz), new Vector3(rx0, ry, rz), verts, nors, uvs, tris);     // 윗면
            var mesh = new Mesh { name = FillName };
            mesh.SetVertices(verts); mesh.SetNormals(nors); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            string path = OutDir + "/" + FillName + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(FillName);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = cream;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            Undo.RegisterCreatedObjectUndo(go, "북문 벽 메우기");
            return "  + 뚫린 자리를 크림색 벽으로 메움" + (cream == null ? " (재질 Tile_LW_CreamWhite 를 못 찾음)" : "");
        }

        // 네 점으로 된 면 한 장 (앞뒤 양면)
        static void Quad4(Vector3 a, Vector3 b, Vector3 c, Vector3 d, List<Vector3> verts, List<Vector3> nors, List<Vector2> uvs, List<int> tris)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            Vector3 u = (b - a).normalized, v = Vector3.Cross(n, u);
            for (int side = 0; side < 2; side++)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                foreach (Vector3 p in new[] { a, b, c, d }) { nors.Add(side == 0 ? n : -n); uvs.Add(new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)) * 0.5f); }
                if (side == 0) { tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i); tris.Add(i + 2); tris.Add(i + 3); }
                else { tris.Add(i); tris.Add(i + 2); tris.Add(i + 1); tris.Add(i); tris.Add(i + 3); tris.Add(i + 2); }
            }
        }

        // z = FillZ 에 서는 벽 한 장 (앞뒤 양면)
        static void Quad(float x0, float x1, float y0, float y1, List<Vector3> verts, List<Vector3> nors, List<Vector2> uvs, List<int> tris)
        {
            for (int side = 0; side < 2; side++)
            {
                int i = verts.Count;
                verts.Add(new Vector3(x0, y0, FillZ)); verts.Add(new Vector3(x0, y1, FillZ)); verts.Add(new Vector3(x1, y1, FillZ)); verts.Add(new Vector3(x1, y0, FillZ));
                Vector3 n = side == 0 ? Vector3.forward : Vector3.back;
                for (int k = 0; k < 4; k++) { nors.Add(n); uvs.Add(new Vector2(verts[i + k].x, verts[i + k].y) * 0.5f); }
                // 삼각형 (a,b,c) 의 앞면 = (b-a) x (c-a).  (0,1,2): (0,dy,0) x (dx,dy,0) = -z 방향
                if (side == 0) { tris.Add(i); tris.Add(i + 2); tris.Add(i + 1); tris.Add(i); tris.Add(i + 3); tris.Add(i + 2); }
                else { tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i); tris.Add(i + 2); tris.Add(i + 3); }
            }
        }

        static Mesh Cut(MeshFilter mf, bool deep, out int cut)
        {
            cut = 0;
            Mesh src = mf.sharedMesh; Transform tr = mf.transform;
            var pos = src.vertices; var nor = src.normals; var tan = src.tangents;
            var uv = new List<Vector2>(); src.GetUVs(0, uv);
            var uv2 = new List<Vector2>(); src.GetUVs(1, uv2);
            bool hasN = nor.Length == pos.Length, hasT = tan.Length == pos.Length, hasUv = uv.Count == pos.Length, hasUv2 = uv2.Count == pos.Length;
            var vs = new List<V>(pos.Length);
            for (int i = 0; i < pos.Length; i++)
                vs.Add(new V { w = tr.TransformPoint(pos[i]), n = hasN ? nor[i] : Vector3.forward, t = hasT ? tan[i] : new Vector4(1, 0, 0, 1), uv = hasUv ? uv[i] : Vector2.zero, uv2 = hasUv2 ? uv2[i] : Vector2.zero });

            var subs = new List<List<int>>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                int[] tris = src.GetTriangles(s);
                var keep = new List<int>(tris.Length);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    V a = vs[tris[i]], b = vs[tris[i + 1]], c = vs[tris[i + 2]];
                    float zLo = Mathf.Min(a.w.z, Mathf.Min(b.w.z, c.w.z)), zHi = Mathf.Max(a.w.z, Mathf.Max(b.w.z, c.w.z));
                    float xLo = Mathf.Min(a.w.x, Mathf.Min(b.w.x, c.w.x)), xHi = Mathf.Max(a.w.x, Mathf.Max(b.w.x, c.w.x));
                    float yLo = Mathf.Min(a.w.y, Mathf.Min(b.w.y, c.w.y)), yHi = Mathf.Max(a.w.y, Mathf.Max(b.w.y, c.w.y));
                    bool inLayer = deep ? (zHi > 124.5f && zLo < ZMax) : (zLo >= ZMin && zHi <= ZMax);   // 흰 띠·발코니 판은 안쪽으로 뻗은 면까지
                    if (!inLayer || xHi <= X0 || xLo >= X1 || yHi <= Y0 || yLo >= Y1)
                    {
                        keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
                        continue;
                    }
                    cut++;
                    var poly = new List<V> { a, b, c };
                    Emit(Clip(poly, 0, X0, false), vs, keep);
                    Emit(Clip(poly, 0, X1, true), vs, keep);
                    var mid = Clip(Clip(poly, 0, X0, true), 0, X1, false);
                    Emit(Clip(mid, 1, Y0, false), vs, keep);
                    Emit(Clip(mid, 1, Y1, true), vs, keep);
                }
                subs.Add(keep);
            }
            if (cut == 0) return null;

            var mesh = new Mesh { name = src.name + "_NorthGateOpen" };
            mesh.indexFormat = vs.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            var p2 = new List<Vector3>(vs.Count); var n2 = new List<Vector3>(vs.Count); var t2 = new List<Vector4>(vs.Count);
            var u2 = new List<Vector2>(vs.Count); var u3 = new List<Vector2>(vs.Count);
            foreach (V v in vs) { p2.Add(tr.InverseTransformPoint(v.w)); n2.Add(v.n); t2.Add(v.t); u2.Add(v.uv); u3.Add(v.uv2); }
            mesh.SetVertices(p2);
            if (hasN) mesh.SetNormals(n2);
            if (hasT) mesh.SetTangents(t2);
            if (hasUv) mesh.SetUVs(0, u2);
            if (hasUv2) mesh.SetUVs(1, u3);
            mesh.subMeshCount = subs.Count;
            for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s);
            mesh.RecalculateBounds();
            return mesh;
        }

        // 다각형에서 축(0 = x, 1 = y) 값이 limit 이상(greater) 또는 이하인 쪽만 남긴다
        static List<V> Clip(List<V> poly, int axis, float limit, bool greater)
        {
            var result = new List<V>();
            for (int i = 0; i < poly.Count; i++)
            {
                V a = poly[i], b = poly[(i + 1) % poly.Count];
                float da = (axis == 0 ? a.w.x : a.w.y) - limit, db = (axis == 0 ? b.w.x : b.w.y) - limit;
                if (!greater) { da = -da; db = -db; }
                bool ina = da >= 0f, inb = db >= 0f;
                if (ina) result.Add(a);
                if (ina != inb)
                {
                    float k = da / (da - db);
                    result.Add(new V { w = Vector3.Lerp(a.w, b.w, k), n = Vector3.Lerp(a.n, b.n, k).normalized, t = Vector4.Lerp(a.t, b.t, k), uv = Vector2.Lerp(a.uv, b.uv, k), uv2 = Vector2.Lerp(a.uv2, b.uv2, k) });
                }
            }
            return result;
        }

        static void Emit(List<V> poly, List<V> verts, List<int> tris)
        {
            if (poly.Count < 3) return;
            int first = verts.Count;
            verts.AddRange(poly);
            for (int i = 1; i < poly.Count - 1; i++)
            {
                if (Vector3.Cross(poly[i].w - poly[0].w, poly[i + 1].w - poly[0].w).sqrMagnitude < 1e-10f) continue;
                tris.Add(first); tris.Add(first + i); tris.Add(first + i + 1);
            }
        }
    }
}
#endif
