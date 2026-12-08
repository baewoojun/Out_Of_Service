// LWMeshSplit.cs - 재질별로 하나로 합쳐진 메시(Static_LW_Yellow 같은)를 떨어져 있는 조각마다 따로 나눔
// 메뉴: Tools > LotteWorld > 합친 메시 조각으로 나누기 (선택한 것)
//       Tools > LotteWorld > 합친 메시 조각 나누기 되돌리기 (선택한 것)
//
// 쓰는 법: Hierarchy 에서 Static_LW_Yellow 처럼 여러 물건이 한 덩어리인 오브젝트를 고르고(여러 개 가능) 메뉴를 누른다.
//   - 서로 붙어 있지 않은 부분(파라솔 우산 하나, 의자 하나 …)이 "조각_###" 오브젝트로 하나씩 생긴다
//   - 조각 이름 뒤의 "바닥 2.2m" 는 그 조각의 가장 낮은 높이 (원래 오브젝트 기준). 우산처럼 높이 떠 있는 조각을 찾기 쉽다
//   - 필요 없는 조각은 그냥 지우면 된다. 원래 오브젝트에 충돌체(MeshCollider)가 있었으면 조각마다 충돌체가 붙는다
//   - 원래 오브젝트는 지우지 않고 겉모습·충돌체만 끈다. [되돌리기] 를 누르면 조각을 지우고 원래대로 켠다
//   - 조각 메시는 Assets/Maps/LotteWorld/SplitMeshes/ 에 저장된다 (씬에서 쓰므로 같이 커밋해야 함)
// 씬 저장은 직접. Ctrl+Z 로도 되돌릴 수 있음
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LotteWorld.EditorTools
{
    public static class LWMeshSplit
    {
        const string OutDir = "Assets/Maps/LotteWorld/SplitMeshes";
        const string GroupSuffix = " (조각)";
        const float WeldStep = 0.0005f;   // 이 거리(m) 안의 꼭짓점은 붙어 있는 것으로 봄
        const float TouchGap = 0.02f;     // 상자 범위가 이만큼(m) 안으로 겹치는 조각은 한 조각으로 합침 (우산 윗면·아랫면 등)

        [MenuItem("Tools/LotteWorld/합친 메시 조각으로 나누기 (선택한 것)", false, 300)]
        static void SplitSelected()
        {
            var targets = new List<MeshFilter>();
            foreach (GameObject go in Selection.gameObjects)
            {
                var mf = go.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && go.GetComponent<MeshRenderer>() != null && !go.name.EndsWith(GroupSuffix)) targets.Add(mf);
            }
            if (targets.Count == 0) { EditorUtility.DisplayDialog("조각으로 나누기", "메시가 있는 오브젝트(예: Static_LW_Yellow)를 Hierarchy 에서 골라 주세요.", "확인"); return; }

            Undo.SetCurrentGroupName("합친 메시 조각으로 나누기");
            int group = Undo.GetCurrentGroup();
            var made = new List<Object>();
            foreach (MeshFilter mf in targets)
            {
                GameObject g = Split(mf);
                if (g != null) made.Add(g);
            }
            Undo.CollapseUndoOperations(group);
            if (made.Count > 0) Selection.objects = made.ToArray();
        }

        [MenuItem("Tools/LotteWorld/합친 메시 조각 나누기 되돌리기 (선택한 것)", false, 301)]
        static void RevertSelected()
        {
            Undo.SetCurrentGroupName("합친 메시 조각 나누기 되돌리기");
            int group = Undo.GetCurrentGroup(), count = 0;
            foreach (GameObject go in Selection.gameObjects)
            {
                // 조각 묶음 자체, 조각 하나, 또는 원래 오브젝트 중 무엇을 골라도 됨
                Transform holder = FindGroup(go.transform);
                if (holder == null) continue;
                Transform original = holder.parent != null ? holder.parent.Find(holder.name.Substring(0, holder.name.Length - GroupSuffix.Length)) : null;
                if (original != null) SetOriginal(original.gameObject, true);
                Undo.DestroyObjectImmediate(holder.gameObject);
                count++;
            }
            Undo.CollapseUndoOperations(group);
            Debug.Log("[LWMeshSplit] 조각 나누기 " + count + "개 되돌림");
        }

        static Transform FindGroup(Transform t)
        {
            if (t.name.EndsWith(GroupSuffix)) return t;
            if (t.parent != null && t.parent.name.EndsWith(GroupSuffix)) return t.parent;
            if (t.parent != null) { Transform g = t.parent.Find(t.name + GroupSuffix); if (g != null) return g; }
            return null;
        }

        static GameObject Split(MeshFilter mf)
        {
            GameObject src = mf.gameObject;
            if (src.transform.parent != null && src.transform.parent.Find(src.name + GroupSuffix) != null)
            {
                Debug.LogWarning("[LWMeshSplit] " + src.name + " 은 이미 나눠져 있음 (먼저 되돌리기)");
                return null;
            }

            Mesh mesh = mf.sharedMesh;
            bool ok;
            Vector3[] v, n; Vector4[] tan; Vector2[] uv, uv2; Color[] col; List<int[]> subs;
            try { ok = ReadMesh(mesh, out v, out n, out tan, out uv, out uv2, out col, out subs); }
            catch (System.Exception e) { Debug.LogException(e); ok = false; v = n = null; tan = null; uv = uv2 = null; col = null; subs = null; }
            if (!ok)
            {
                Debug.LogError("[LWMeshSplit] " + src.name + " 메시를 읽을 수 없음 (모델 임포트 설정 Read/Write 를 켜고 다시 해 보세요)");
                return null;
            }

            // 1) 꼭짓점 위치가 같은 것끼리 묶어 서로 이어진 삼각형 무리(섬)를 찾음
            var uf = new UnionFind(v.Length);
            var byPos = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++)
            {
                var key = new Vector3Int(Mathf.RoundToInt(v[i].x / WeldStep), Mathf.RoundToInt(v[i].y / WeldStep), Mathf.RoundToInt(v[i].z / WeldStep));
                if (byPos.TryGetValue(key, out int first)) uf.Union(i, first); else byPos[key] = i;
            }
            foreach (int[] tris in subs)
                for (int t = 0; t + 2 < tris.Length; t += 3) { uf.Union(tris[t], tris[t + 1]); uf.Union(tris[t], tris[t + 2]); }

            var islandOf = new Dictionary<int, int>();
            var boxes = new List<Bounds>();
            var islandIndex = new int[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                int r = uf.Find(i);
                if (!islandOf.TryGetValue(r, out int id)) { id = boxes.Count; islandOf[r] = id; boxes.Add(new Bounds(v[i], Vector3.zero)); }
                else { Bounds b = boxes[id]; b.Encapsulate(v[i]); boxes[id] = b; }
                islandIndex[i] = id;
            }

            // 2) 상자 범위가 거의 맞닿은 섬은 한 조각으로 (얇은 면이 위아래로 따로 놓인 경우 등)
            //    크기가 작은 섬끼리만 합침: 긴 벽·띠 장식의 상자 범위가 옆의 우산·의자까지 삼켜 버리지 않게
            var merge = new UnionFind(boxes.Count);
            for (int a = 0; a < boxes.Count; a++)
            {
                if (!Small(boxes[a])) continue;
                Bounds ba = boxes[a]; ba.Expand(TouchGap * 2f);
                for (int b = a + 1; b < boxes.Count; b++) if (Small(boxes[b]) && ba.Intersects(boxes[b])) merge.Union(a, b);
            }
            var pieceOf = new Dictionary<int, int>();
            int pieceCount = 0;
            var pieceIndex = new int[boxes.Count];
            for (int i = 0; i < boxes.Count; i++)
            {
                int r = merge.Find(i);
                if (!pieceOf.TryGetValue(r, out int p)) { p = pieceCount++; pieceOf[r] = p; }
                pieceIndex[i] = p;
            }
            if (pieceCount <= 1) { Debug.Log("[LWMeshSplit] " + src.name + " 은 떨어진 조각이 하나뿐이라 나누지 않음"); return null; }
            if (pieceCount > 2000 && !EditorUtility.DisplayDialog("조각으로 나누기", src.name + " 이 " + pieceCount + "조각으로 나뉩니다. 계속할까요?", "계속", "취소")) return null;

            // 3) 조각마다 새 메시
            var meshes = new Mesh[pieceCount];
            var centers = new Vector3[pieceCount];
            var floors = new float[pieceCount];
            {
                var pv = new List<int>[pieceCount];
                for (int p = 0; p < pieceCount; p++) pv[p] = new List<int>();
                for (int i = 0; i < v.Length; i++) pv[pieceIndex[islandIndex[i]]].Add(i);
                var remap = new int[v.Length];
                for (int p = 0; p < pieceCount; p++)
                {
                    EditorUtility.DisplayProgressBar("조각으로 나누기", src.name + " " + (p + 1) + "/" + pieceCount, (float)p / pieceCount);
                    List<int> ids = pv[p];
                    var b = new Bounds(v[ids[0]], Vector3.zero);
                    foreach (int i in ids) b.Encapsulate(v[i]);
                    centers[p] = b.center; floors[p] = b.min.y;
                    for (int k = 0; k < ids.Count; k++) remap[ids[k]] = k;

                    var m = new Mesh { name = src.name + "_조각_" + p.ToString("000") };
                    if (ids.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    m.SetVertices(Pick(v, ids, c => c - b.center));
                    if (n != null) m.SetNormals(Pick(n, ids, x => x));
                    if (tan != null) m.SetTangents(Pick(tan, ids, x => x));
                    if (uv != null) m.SetUVs(0, Pick(uv, ids, x => x));
                    if (uv2 != null) m.SetUVs(1, Pick(uv2, ids, x => x));
                    if (col != null) m.SetColors(Pick(col, ids, x => x));
                    m.subMeshCount = subs.Count;
                    for (int s = 0; s < subs.Count; s++)
                    {
                        var tri = new List<int>();
                        int[] all = subs[s];
                        for (int t = 0; t + 2 < all.Length; t += 3)
                            if (pieceIndex[islandIndex[all[t]]] == p) { tri.Add(remap[all[t]]); tri.Add(remap[all[t + 1]]); tri.Add(remap[all[t + 2]]); }
                        m.SetTriangles(tri, s, false);
                    }
                    m.RecalculateBounds();
                    meshes[p] = m;
                }
                EditorUtility.ClearProgressBar();
            }

            // 4) 메시 저장 (한 파일에 모아서)
            if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder("Assets/Maps/LotteWorld", "SplitMeshes");
            string scene = src.scene.IsValid() ? src.scene.name : "Scene";
            string path = AssetDatabase.GenerateUniqueAssetPath(OutDir + "/" + Safe(scene + "_" + src.name) + ".asset");
            AssetDatabase.CreateAsset(meshes[0], path);
            for (int p = 1; p < pieceCount; p++) AssetDatabase.AddObjectToAsset(meshes[p], path);
            AssetDatabase.SaveAssets();

            // 5) 씬에 조각 오브젝트 (원래 오브젝트 바로 옆, 같은 위치·회전·크기)
            var mr = src.GetComponent<MeshRenderer>();
            var mc = src.GetComponent<MeshCollider>();
            bool collide = mc != null && mc.enabled;
            var holder = new GameObject(src.name + GroupSuffix);
            Undo.RegisterCreatedObjectUndo(holder, "조각 묶음");
            Undo.SetTransformParent(holder.transform, src.transform.parent, "조각 묶음");
            holder.transform.localPosition = src.transform.localPosition;
            holder.transform.localRotation = src.transform.localRotation;
            holder.transform.localScale = src.transform.localScale;
            holder.transform.SetSiblingIndex(src.transform.GetSiblingIndex() + 1);
            holder.layer = src.layer;
            GameObjectUtility.SetStaticEditorFlags(holder, GameObjectUtility.GetStaticEditorFlags(src));

            // 낮은 것부터 번호 (우산처럼 높이 있는 조각이 뒤쪽 번호로 모임)
            var order = new int[pieceCount];
            for (int p = 0; p < pieceCount; p++) order[p] = p;
            System.Array.Sort(order, (a, b) => floors[a].CompareTo(floors[b]));
            int num = 0;
            foreach (int p in order)
            {
                var go = new GameObject("조각_" + (num++).ToString("000") + "  (바닥 " + floors[p].ToString("0.0") + "m)");
                go.transform.SetParent(holder.transform, false);
                go.transform.localPosition = centers[p];
                go.layer = src.layer;
                GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(src));
                go.AddComponent<MeshFilter>().sharedMesh = meshes[p];
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = mr.sharedMaterials;
                r.shadowCastingMode = mr.shadowCastingMode;
                r.receiveShadows = mr.receiveShadows;
                r.lightProbeUsage = mr.lightProbeUsage;
                r.reflectionProbeUsage = mr.reflectionProbeUsage;
                r.renderingLayerMask = mr.renderingLayerMask;
                if (collide)
                {
                    var c = go.AddComponent<MeshCollider>();
                    c.sharedMesh = meshes[p];
                    c.sharedMaterial = mc.sharedMaterial;
                }
            }

            SetOriginal(src, false);
            EditorSceneManager.MarkSceneDirty(src.scene);
            Debug.Log("[LWMeshSplit] " + src.name + " → " + pieceCount + "조각" + (collide ? " (조각마다 충돌체)" : "") + ", 메시: " + path);
            return holder;
        }

        // 원래 오브젝트의 겉모습·충돌체 켜기/끄기 (오브젝트 자체는 남겨 둠: 모델 프리팹 구조를 깨지 않게)
        static void SetOriginal(GameObject src, bool on)
        {
            var mr = src.GetComponent<MeshRenderer>();
            if (mr != null) { Undo.RecordObject(mr, "원래 메시"); mr.enabled = on; }
            foreach (var c in src.GetComponents<Collider>()) { Undo.RecordObject(c, "원래 충돌체"); c.enabled = on; }
            EditorSceneManager.MarkSceneDirty(src.scene);
        }

        static bool ReadMesh(Mesh mesh, out Vector3[] v, out Vector3[] n, out Vector4[] tan, out Vector2[] uv, out Vector2[] uv2, out Color[] col, out List<int[]> subs)
        {
            v = null; n = null; tan = null; uv = null; uv2 = null; col = null; subs = new List<int[]>();
            // 읽기 꺼진 모델 메시도 에디터에서는 읽기 전용 데이터로 읽을 수 있음
            using (var data = Mesh.AcquireReadOnlyMeshData(mesh))
            {
                Mesh.MeshData d = data[0];
                int count = d.vertexCount;
                if (count == 0) return false;
                var tv = new Unity.Collections.NativeArray<Vector3>(count, Unity.Collections.Allocator.Temp);
                d.GetVertices(tv); v = tv.ToArray(); tv.Dispose();
                if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal))
                { var a = new Unity.Collections.NativeArray<Vector3>(count, Unity.Collections.Allocator.Temp); d.GetNormals(a); n = a.ToArray(); a.Dispose(); }
                if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent))
                { var a = new Unity.Collections.NativeArray<Vector4>(count, Unity.Collections.Allocator.Temp); d.GetTangents(a); tan = a.ToArray(); a.Dispose(); }
                if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                { var a = new Unity.Collections.NativeArray<Vector2>(count, Unity.Collections.Allocator.Temp); d.GetUVs(0, a); uv = a.ToArray(); a.Dispose(); }
                if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1))
                { var a = new Unity.Collections.NativeArray<Vector2>(count, Unity.Collections.Allocator.Temp); d.GetUVs(1, a); uv2 = a.ToArray(); a.Dispose(); }
                if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))
                { var a = new Unity.Collections.NativeArray<Color>(count, Unity.Collections.Allocator.Temp); d.GetColors(a); col = a.ToArray(); a.Dispose(); }
                for (int s = 0; s < d.subMeshCount; s++)
                {
                    var desc = d.GetSubMesh(s);
                    var idx = new Unity.Collections.NativeArray<int>(desc.indexCount, Unity.Collections.Allocator.Temp);
                    d.GetIndices(idx, s);
                    subs.Add(idx.ToArray());
                    idx.Dispose();
                }
            }
            return true;
        }

        const float SmallPiece = 4f;   // 이보다 작은(m, 가로·세로·높이 모두) 섬만 맞닿은 것끼리 합침
        static bool Small(Bounds b) { Vector3 s = b.size; return s.x <= SmallPiece && s.y <= SmallPiece && s.z <= SmallPiece; }

        static List<T> Pick<T>(T[] src, List<int> ids, System.Func<T, T> f)
        {
            var list = new List<T>(ids.Count);
            foreach (int i in ids) list.Add(f(src[i]));
            return list;
        }

        static string Safe(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s;
        }

        class UnionFind
        {
            readonly int[] parent;
            public UnionFind(int n) { parent = new int[n]; for (int i = 0; i < n; i++) parent[i] = i; }
            public int Find(int i) { while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }
            public void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }
        }
    }
}
#endif
