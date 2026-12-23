// LWRoomWallPanels.cs — 건물 방 안으로 들어온 청록색 바깥벽(LotteWorld_Shell/Facades_Teal)을 그 방의 벽 재질로 가린다.
//   서쪽 건물(Bld_NWCastleHalls: 시작 로비·선물 가게)과 연립 가게(Bld_Townhouses: 복도)는 자기 뒷벽이
//   껍데기 벽보다 0.2~1.3m 바깥에 있어서, 방 한쪽 면이 통째로 청록색으로 보였다.
//   → 껍데기 벽 2cm 앞에 얇은 벽면을 세운다. 재질과 무늬 크기는 바로 뒤에 숨은 그 방의 뒷벽에서 그대로 가져온다.
//   껍데기 벽·충돌체는 건드리지 않는다.
// 메뉴: Tools > LotteWorld > 방 안 청록벽 가리기 / 되돌리기      (다시 눌러도 됨. 씬 저장은 직접)
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using LotteWorld.Shell;

namespace LotteWorld.EditorTools
{
    public static class LWRoomWallPanels
    {
        const string RootName = "LotteWorld_RoomWallPanels";
        const string OutDir = "Assets/Maps/LotteWorld/SplitMeshes";
        const float Front = 0.22f;      // 벽 중심선에서 방 안쪽으로 (껍데기 앞면은 0.20)
        const float Step = 0.1f;        // 뒷벽 재질을 살피는 간격

        // 벽 번호(ShellSettings.Wall), 벽을 따라 잰 구간(m), 높이(m)
        struct Span { public int wall; public float s0, s1, top; public string bld; }
        static readonly Span[] Spans =
        {
            new Span { wall = 1,  s0 = 14.05f, s1 = 18.7f,  top = 8.8f, bld = "Bld_Townhouses" },      // 가운데 민트색 집의 복도만 (양옆은 건물 바깥)
            new Span { wall = 16, s0 = 26.05f, s1 = 48.36f, top = 8.8f, bld = "Bld_NWCastleHalls" },
            new Span { wall = 17, s0 = -0.05f, s1 = 79.85f, top = 8.8f, bld = "Bld_NWCastleHalls" },
        };

        struct Tri { public Vector3 a, b, c; public Vector2 ua, ub, uc; public Material mat; }

        [MenuItem("Tools/LotteWorld/방 안 청록벽 가리기", false, 312)]
        public static void Build()
        {
            Scene scene = SceneManager.GetSceneByName("Map3_LotteWorld");
            if (!scene.IsValid() || !scene.isLoaded) { Debug.LogWarning("[방 벽] Map3_LotteWorld 씬을 열어 두어야 함"); return; }
            Remove(scene);
            if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder("Assets/Maps/LotteWorld", "SplitMeshes");
            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            string log = "";
            foreach (Span sp in Spans)
            {
                Vector2 a = ShellSettings.Wall[sp.wall], b = ShellSettings.Wall[(sp.wall + 1) % ShellSettings.Wall.Length];
                Vector2 d2 = (b - a).normalized;
                Vector3 along = new Vector3(d2.x, 0f, d2.y), inward = new Vector3(-d2.y, 0f, d2.x);
                if (Vector3.Dot(inward, new Vector3(-a.x, 0f, -a.y)) < 0f) inward = -inward;
                Vector3 origin = new Vector3(a.x, 0f, a.y);
                List<Tri> tris = Collect(scene, sp, origin, along, inward);

                // 구간을 따라가며 바로 뒤에 숨은 뒷벽 재질이 바뀌는 곳에서 벽면을 나눈다
                int n = Mathf.Max(1, Mathf.RoundToInt((sp.s1 - sp.s0) / Step));
                var hits = new int[n];
                for (int i = 0; i < n; i++) hits[i] = BackWall(tris, origin + along * (sp.s0 + (i + 0.5f) * (sp.s1 - sp.s0) / n), inward);
                int last = -1;
                for (int i = 0; i < n; i++) if (hits[i] < 0) hits[i] = last; else last = hits[i];
                for (int i = n - 1, next = -1; i >= 0; i--) if (hits[i] < 0) hits[i] = next; else next = hits[i];
                if (hits[0] < 0) { log += "\n  벽 " + sp.wall + ": 뒷벽을 못 찾음"; continue; }
                // 1m 보다 짧은 토막(칸막이 두께)은 앞 벽면에 붙인다
                int from = 0;
                while (from < n)
                {
                    int to = from + 1;
                    while (to < n && (tris[hits[to]].mat == tris[hits[from]].mat || RunLength(tris, hits, to) * Step < 1f || n - to < 1f / Step)) to++;
                    float k = (sp.s1 - sp.s0) / n;
                    log += "\n  " + Panel(root.transform, sp, origin, along, inward, sp.s0 + from * k, sp.s0 + to * k, tris[hits[(from + to) / 2]].mat == tris[hits[from]].mat ? tris[hits[(from + to) / 2]] : tris[hits[from]]);
                    from = to;
                }
            }
            Undo.RegisterCreatedObjectUndo(root, "방 안 청록벽 가리기");
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[방 벽] 벽면을 세움 — 씬 저장(Ctrl+S) 필요" + log);
        }

        [MenuItem("Tools/LotteWorld/방 안 청록벽 가리기 되돌리기", false, 313)]
        public static void Revert()
        {
            Scene scene = SceneManager.GetSceneByName("Map3_LotteWorld");
            if (!scene.IsValid() || !scene.isLoaded) return;
            Remove(scene);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void Remove(Scene scene)
        {
            foreach (GameObject g in scene.GetRootGameObjects()) if (g.name == RootName) Undo.DestroyObjectImmediate(g);
        }

        static int RunLength(List<Tri> tris, int[] hits, int i)
        {
            int j = i;
            while (j < hits.Length && tris[hits[j]].mat == tris[hits[i]].mat) j++;
            return j - i;
        }

        // 껍데기 벽 뒤 2.5m 안에 있는 건물 벽 삼각형만 모은다
        static List<Tri> Collect(Scene scene, Span sp, Vector3 origin, Vector3 along, Vector3 inward)
        {
            var list = new List<Tri>();
            foreach (GameObject g in scene.GetRootGameObjects().Where(g => g.name.StartsWith(sp.bld)))
                foreach (MeshRenderer r in g.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (!r.enabled || mf == null || mf.sharedMesh == null) continue;
                    Mesh m = mf.sharedMesh; var v = m.vertices; var uv = m.uv; var mats = r.sharedMaterials;
                    if (uv.Length != v.Length) continue;
                    for (int i = 0; i < v.Length; i++) v[i] = r.transform.TransformPoint(v[i]);
                    for (int s = 0; s < m.subMeshCount && s < mats.Length; s++)
                    {
                        int[] t = m.GetTriangles(s);
                        for (int i = 0; i < t.Length; i += 3)
                        {
                            Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], nn = Vector3.Cross(b - a, c - a).normalized;
                            if (Mathf.Abs(Vector3.Dot(nn, inward)) < 0.9f) continue;
                            float o = Vector3.Dot((a + b + c) / 3f - origin, inward);
                            if (o > 0.2f || o < -2.5f) continue;
                            list.Add(new Tri { a = a, b = b, c = c, ua = uv[t[i]], ub = uv[t[i + 1]], uc = uv[t[i + 2]], mat = mats[s] });
                        }
                    }
                }
            return list;
        }

        // 눈높이(1.5m)에서 바깥쪽으로 쏘아 처음 만나는 건물 벽
        static int BackWall(List<Tri> tris, Vector3 foot, Vector3 inward)
        {
            int best = -1; float bd = 99f;
            Vector3 o = foot + Vector3.up * 1.5f + inward * Front, dir = -inward;
            for (int i = 0; i < tris.Count; i++)
            {
                Tri t = tris[i]; Vector3 e1 = t.b - t.a, e2 = t.c - t.a, p = Vector3.Cross(dir, e2); float det = Vector3.Dot(e1, p);
                if (Mathf.Abs(det) < 1e-7f) continue;
                Vector3 s = o - t.a; float u = Vector3.Dot(s, p) / det; if (u < 0f || u > 1f) continue;
                Vector3 q = Vector3.Cross(s, e1); float w = Vector3.Dot(dir, q) / det; if (w < 0f || u + w > 1f) continue;
                float h = Vector3.Dot(e2, q) / det;
                if (h > 0f && h < bd) { bd = h; best = i; }
            }
            return best;
        }

        static string Panel(Transform parent, Span sp, Vector3 origin, Vector3 along, Vector3 inward, float s0, float s1, Tri src)
        {
            Vector3 f = origin + inward * Front;
            var p = new[] { f + along * s0, f + along * s0 + Vector3.up * sp.top, f + along * s1 + Vector3.up * sp.top, f + along * s1 };
            for (int i = 0; i < 4; i++) if (p[i].y < 0.001f) p[i].y = 0f;
            bool flip = Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), inward) < 0f;
            string name = string.Format("RoomWall_{0}_{1:000}", sp.wall, Mathf.RoundToInt(s0 * 10f));
            var mesh = new Mesh { name = name };
            mesh.vertices = p;
            mesh.normals = new[] { inward, inward, inward, inward };
            mesh.uv = p.Select(x => Map(src, x)).ToArray();
            mesh.triangles = flip ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            string path = OutDir + "/" + name + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = src.mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return string.Format("{0}: {1:0.0}m  {2}", name, s1 - s0, src.mat != null ? src.mat.name : "-");
        }

        // 뒷벽 삼각형의 무늬 좌표를 같은 평면 위로 그대로 늘려 쓴다
        static Vector2 Map(Tri t, Vector3 p)
        {
            Vector3 e1 = t.b - t.a, e2 = t.c - t.a, w = p - t.a;
            float d11 = Vector3.Dot(e1, e1), d12 = Vector3.Dot(e1, e2), d22 = Vector3.Dot(e2, e2), w1 = Vector3.Dot(w, e1), w2 = Vector3.Dot(w, e2);
            float det = d11 * d22 - d12 * d12;
            float u = (d22 * w1 - d12 * w2) / det, v = (d11 * w2 - d12 * w1) / det;
            return t.ua + (t.ub - t.ua) * u + (t.uc - t.ua) * v;
        }
    }
}
#endif
