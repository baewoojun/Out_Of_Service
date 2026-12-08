// CometExpressEntrance.cs — 혜성특급(매직아일랜드 MI38) 지하 계단 구덩이 위에 입구 건물을 놓는다.
//
// MI38.fbx 는 지하 역사만 들어 있어서 광장 한가운데에 계단 구덩이만 뚫려 있었다.
// 예전 배치에서 쓰던 건물(MagicIsland/Baked/Bld_CometExpress, 로비 + 대기줄이 있는 쇼 빌딩)을 그 위에 놓는다.
//   - 구덩이를 광선으로 재서 로비 안에 들어오게 건물을 돌려 놓는다 (정면 = 서쪽, 광장 길 쪽으로 문).
//   - 로비 바닥이 구덩이를 덮지 않게 그 자리만 뚫은 벽·바닥 메시를 새로 만들어 쓴다 (Rides/MI38/Entrance/).
//   - 들어갈 수 없는 건물 뒤쪽 절반은 로비 뒷벽에서 잘라내고 그 면을 벽으로 막는다.
//   - 문짝과 계단 자리를 막는 대기줄 난간은 끄고, 건물 자리에 있던 소품은 끈다 (지우지 않음).
// 메뉴: Tools > LotteWorld > Magic Island > 혜성특급 입구 건물 놓기 / 치우기.   다시 실행하면 치우고 새로 놓는다.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LotteWorld.Rides.EditorTools
{
    public static class CometExpressEntrance
    {
        const string ScenePath = "Assets/Maps/LotteWorld/Map3_MagicIsland.unity";
        const string FbxPath = "Assets/Maps/LotteWorld/MagicIsland/Baked/Bld_CometExpress/Bld_CometExpress.fbx";
        const string OutDir = "Assets/Maps/LotteWorld/Rides/MI38/Entrance";
        const string Name = "MI38_Entrance";
        const string HiddenTag = " (혜성특급 입구 자리라 끔)";
        const string Menu = "Tools/LotteWorld/Magic Island/";

        const float FrontYaw = 90f;          // 정면(문 쪽)이 서쪽을 보게
        const float LobbyOffset = 5.05f;     // 건물 중심에서 로비 한가운데까지 (정면 쪽으로, m)
        const float AlongOffset = -2f;       // 구덩이 중심에서 건물 중심을 길이 방향으로 민 거리 (m)
        const float Lift = 0.07f;            // 광장 바닥과 겹쳐 깜빡이지 않게 띄우는 높이
        const float HoleMargin = 0.12f;
        const float LobbyBack = 1.4f;        // 건물 중심에서 로비 뒷벽까지 (정면 쪽으로, m)

        // batchmode: -executeMethod LotteWorld.Rides.EditorTools.CometExpressEntrance.PlaceBatch
        public static void PlaceBatch()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            string log = Place(scene);
            File.WriteAllText("Logs/comet_place.txt", log);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem(Menu + "혜성특급 입구 건물 놓기", false, 62)]
        public static void PlaceMenu()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) { Debug.LogWarning("[혜성특급] Map3_MagicIsland 씬을 열어 두어야 함"); return; }
            Debug.Log(Place(scene));
        }

        [MenuItem(Menu + "혜성특급 입구 건물 치우기", false, 63)]
        public static void RemoveMenu()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) return;
            Remove(scene);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void Remove(Scene scene)
        {
            foreach (var go in scene.GetRootGameObjects())
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    if (t == null) continue;
                    if (t.name == Name) { Object.DestroyImmediate(t.gameObject); continue; }
                    if (t.name.EndsWith(HiddenTag)) { t.name = t.name.Substring(0, t.name.Length - HiddenTag.Length); t.gameObject.SetActive(true); }
                }
        }

        static string Place(Scene scene)
        {
            var sb = new StringBuilder(); Log = sb;
            Remove(scene);
            Transform ride = Find(scene, "MI38");
            if (ride == null) return "MI38 못 찾음";
            float ground = ride.position.y;
            Physics.SyncTransforms();

            // 1) 구덩이 재기: 계단 맨 위 근처에서 아래로 뚫린 곳
            Rect hole = MeasurePit(ride, ground);
            if (hole.width < 0.5f) return "구덩이를 찾지 못함";
            sb.AppendLine("구덩이 x " + hole.xMin.ToString("F2") + ".." + hole.xMax.ToString("F2") + "  z " + hole.yMin.ToString("F2") + ".." + hole.yMax.ToString("F2") + "  바닥 y " + ground.ToString("F2"));

            // 2) 건물 놓기
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (prefab == null) return "건물 모델 없음: " + FbxPath;
            var building = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            building.name = Name;
            building.transform.SetParent(ride.parent, true);
            Quaternion rot = Quaternion.Euler(0f, FrontYaw, 0f);
            Vector3 front = rot * Vector3.back;                    // 모델 정면 = -Z
            Vector3 along = rot * Vector3.right;
            Vector3 centre = new Vector3(hole.center.x, ground + Lift, hole.center.y) - front * LobbyOffset + along * AlongOffset;
            building.transform.SetPositionAndRotation(centre, rot);
            building.transform.localScale = Vector3.one;

            Bounds foot = new Bounds(centre, Vector3.zero);
            foreach (var r in building.GetComponentsInChildren<Renderer>()) foot.Encapsulate(r.bounds);
            sb.AppendLine("건물 중심 " + centre.ToString("F2") + "  차지하는 자리 x " + foot.min.x.ToString("F1") + ".." + foot.max.x.ToString("F1") + "  z " + foot.min.z.ToString("F1") + ".." + foot.max.z.ToString("F1") + "  높이 " + foot.size.y.ToString("F1"));

            // 건물 뒤쪽 절반은 들어갈 수 없는 덩어리라 로비 뒷벽에서 잘라낸다 (정면이 서쪽이라 x 가 이 값보다 큰 쪽을 버림)
            float backX = centre.x - LobbyBack + 0.3f;
            var cutPts = new List<Vector2>();
            // 3) 부품 정리: 바닥 뚫기, 문짝·난간 끄기, 충돌체, 조명
            Rect cut = new Rect(hole.xMin - HoleMargin, hole.yMin - HoleMargin, hole.width + HoleMargin * 2f, hole.height + HoleMargin * 2f);
            if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder(Path.GetDirectoryName(OutDir).Replace('\\', '/'), Path.GetFileName(OutDir));
            foreach (var mf in building.GetComponentsInChildren<MeshFilter>(true))
            {
                string n = mf.name;
                var r = mf.GetComponent<Renderer>();
                sb.AppendLine("  부품 " + n + "  x " + r.bounds.min.x.ToString("F1") + ".." + r.bounds.max.x.ToString("F1") + "  z " + r.bounds.min.z.ToString("F1") + ".." + r.bounds.max.z.ToString("F1") + "  y " + (r.bounds.min.y - ground).ToString("F2") + ".." + (r.bounds.max.y - ground).ToString("F2"));
                if (n.StartsWith("Door_")) { mf.gameObject.SetActive(false); sb.AppendLine("    문짝은 끔 (입구를 열어 둠)"); continue; }
                if (n == "Lobby_QueueRails") { mf.gameObject.SetActive(false); sb.AppendLine("    대기줄 난간은 끔 (계단 자리와 겹침)"); continue; }
                if (n == "Roof") { mf.gameObject.SetActive(false); sb.AppendLine("    원래 지붕은 끔 (줄인 건물에 맞는 지붕을 새로 얹음)"); continue; }

                int removed;
                Mesh final = CutFloor(mf, cut, ground + Lift, out removed);
                if (final != null) { mf.sharedMesh = final; sb.AppendLine("    바닥을 뚫음: 면 " + removed + "개"); }
                bool gone;
                Mesh trimmed = Trim(mf, backX, cutPts, out gone);
                if (gone) { mf.gameObject.SetActive(false); sb.AppendLine("    로비 뒤쪽이라 끔"); continue; }
                if (trimmed != null) { mf.sharedMesh = trimmed; final = trimmed; sb.AppendLine("    로비 뒤쪽을 잘라냄"); }
                if (final != null)
                {
                    string path = OutDir + "/CometExpress_" + n + "_Cut.asset";
                    AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(final, path);
                }
                if (n == "Walls_Lobby" || n == "Roof" || n == "Lobby_Crates" || n == "Lobby_Turnstile" || n == "Facade_Decor")
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
                if (n != "Lobby_Litter") GameObjectUtility.SetStaticEditorFlags(mf.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            }
            // 잘라낸 뒷면을 막는 벽 (잘린 단면의 바깥 윤곽 그대로)
            Mesh back = BackWall(cutPts, backX, building.transform);
            if (back != null)
            {
                string path = OutDir + "/CometExpress_BackWall.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(back, path);
                var go = new GameObject("BackWall");
                go.transform.SetParent(building.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = back;
                Transform walls = FindIn(building.transform, "Walls_Lobby");
                go.AddComponent<MeshRenderer>().sharedMaterial = walls != null ? walls.GetComponent<Renderer>().sharedMaterials[0] : null;
                go.AddComponent<MeshCollider>().sharedMesh = back;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            }
            foot.SetMinMax(foot.min, new Vector3(backX, foot.max.y, foot.max.z));
            BuildRoofAndBack(building.transform, foot, backX, ground + Lift);
            sb.AppendLine("로비만 남김: 건물 자리 x " + foot.min.x.ToString("F1") + ".." + foot.max.x.ToString("F1") + "  z " + foot.min.z.ToString("F1") + ".." + foot.max.z.ToString("F1"));
            Transform lightSpot = FindIn(building.transform, "Lobby_RoomLight");
            if (lightSpot != null && lightSpot.GetComponent<Light>() == null)
            {
                var l = lightSpot.gameObject.AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(1f, 0.82f, 0.6f); l.intensity = 2.2f; l.range = 9f; l.shadows = LightShadows.None;
            }

            // 계단 구멍 둘레 난간 (내려가는 쪽 한 면만 열어 둠)
            float xMid = BuildStairs(building.transform, ride, cut, ground + Lift, sb);
            BuildRail(building.transform, hole, ground + Lift, xMid);

            // 4) 건물 자리에 있던 소품 끄기
            var inner = new Rect(foot.min.x + 0.3f, foot.min.z + 0.3f, foot.size.x - 0.6f, foot.size.z - 0.6f);
            var off = new HashSet<Transform>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (r.transform.IsChildOf(building.transform) || r.transform.IsChildOf(ride)) continue;
                Bounds b = r.bounds;
                if (b.size.x > 15f || b.size.z > 15f || b.max.y < ground + 0.08f || b.min.y > ground + 16f) continue;   // 땅·길·먼 배경은 그대로
                if (!Overlaps(b, inner)) continue;
                Transform top = PropRoot(r.transform, building.transform);
                if (off.Add(top)) sb.AppendLine("  소품 끔: " + PathOf(top) + "  (" + b.center.x.ToString("F1") + ", " + b.center.z.ToString("F1") + ")");
            }
            foreach (Transform t in off) { t.gameObject.SetActive(false); t.name += HiddenTag; }

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            sb.Insert(0, "[혜성특급] 입구 건물을 놓음 (끈 소품 " + off.Count + "개)\n");
            return sb.ToString();
        }

        // 계단 맨 위(지면 높이) 둘레를 5cm 간격으로 쏴서 지면보다 0.3m 넘게 꺼진 곳의 범위를 구한다
        static Rect MeasurePit(Transform ride, float ground)
        {
            Bounds stairs = new Bounds(); bool any = false;
            foreach (var mf in ride.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.name.EndsWith("StairCore")) continue;
                foreach (Vector3 v in mf.sharedMesh.vertices)
                {
                    Vector3 w = mf.transform.TransformPoint(v);
                    if (w.y < ground - 1.2f) continue;
                    if (!any) { stairs = new Bounds(w, Vector3.zero); any = true; } else stairs.Encapsulate(w);
                }
            }
            if (!any) return new Rect();
            float xMin = float.MaxValue, xMax = float.MinValue, zMin = float.MaxValue, zMax = float.MinValue;
            const float step = 0.05f, pad = 4f;
            for (float x = stairs.min.x - pad; x <= stairs.max.x + pad; x += step)
                for (float z = stairs.min.z - pad; z <= stairs.max.z + pad; z += step)
                {
                    if (!Physics.Raycast(new Vector3(x, ground + 3f, z), Vector3.down, out var hit, 30f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.point.y > ground - 0.3f) continue;
                    xMin = Mathf.Min(xMin, x); xMax = Mathf.Max(xMax, x); zMin = Mathf.Min(zMin, z); zMax = Mathf.Max(zMax, z);
                }
            return xMin > xMax ? new Rect() : Rect.MinMaxRect(xMin, zMin, xMax, zMax);
        }

        static StringBuilder Log;

        struct V { public Vector3 world, normal; public Vector4 tangent; public Vector2 uv, uv2; }

        // 바닥(위를 보는 면) 중 hole 과 겹치는 삼각형을 hole 바깥 조각으로 잘라 다시 만든다. 뚫을 것이 없으면 null.
        static Mesh CutFloor(MeshFilter mf, Rect hole, float floorY, out int removed)
        {
            removed = 0;
            Mesh src = mf.sharedMesh;
            Transform t = mf.transform;
            var pos = src.vertices; var nor = src.normals; var tan = src.tangents;
            var uv = new List<Vector2>(); src.GetUVs(0, uv);
            var uv2 = new List<Vector2>(); src.GetUVs(1, uv2);
            bool hasN = nor.Length == pos.Length, hasT = tan.Length == pos.Length, hasUv = uv.Count == pos.Length, hasUv2 = uv2.Count == pos.Length;

            var outV = new List<V>();
            for (int i = 0; i < pos.Length; i++)
                outV.Add(new V { world = t.TransformPoint(pos[i]), normal = hasN ? nor[i] : Vector3.up, tangent = hasT ? tan[i] : new Vector4(1, 0, 0, 1), uv = hasUv ? uv[i] : Vector2.zero, uv2 = hasUv2 ? uv2[i] : Vector2.zero });

            var subs = new List<List<int>>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                int[] tris = src.GetTriangles(s);
                var keep = new List<int>(tris.Length);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    V a = outV[tris[i]], b = outV[tris[i + 1]], c = outV[tris[i + 2]];
                    Vector3 fn = Vector3.Cross(b.world - a.world, c.world - a.world).normalized;
                    float yLo = Mathf.Min(a.world.y, Mathf.Min(b.world.y, c.world.y)), yHi = Mathf.Max(a.world.y, Mathf.Max(b.world.y, c.world.y));
                    bool floor = (Mathf.Abs(fn.y) > 0.9f && yLo > floorY - 0.2f && yHi < floorY + 1.5f) || (yLo > floorY - 0.3f && yHi < floorY + 0.3f);   // 타일 옆면(줄눈)도 같이      // 바닥판 윗면·아랫면, 낮은 단
                    float x0 = Mathf.Min(a.world.x, Mathf.Min(b.world.x, c.world.x)), x1 = Mathf.Max(a.world.x, Mathf.Max(b.world.x, c.world.x));
                    float z0 = Mathf.Min(a.world.z, Mathf.Min(b.world.z, c.world.z)), z1 = Mathf.Max(a.world.z, Mathf.Max(b.world.z, c.world.z));
                    // 밑단 장식 상자(건물 전체 크기, 높이 0.6m)는 로비 안을 통째로 메우고 문턱을 막으므로 뺀다
                    if (mf.name == "Facade_Decor" && yLo > floorY - 0.1f && yHi < floorY + 0.7f && Mathf.Max(x1 - x0, z1 - z0) > 10f) { removed++; continue; }
                    if (!floor || x1 <= hole.xMin || x0 >= hole.xMax || z1 <= hole.yMin || z0 >= hole.yMax)
                    {
                        keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
                        continue;
                    }
                    removed++;
                    if (Log != null) Log.AppendLine("      자른 면 y " + (yLo - floorY).ToString("F2") + (fn.y > 0 ? " 위" : " 아래") + "  x " + x0.ToString("F1") + ".." + x1.ToString("F1") + "  z " + z0.ToString("F1") + ".." + z1.ToString("F1"));
                    var poly = new List<V> { a, b, c };
                    // hole 바깥은 겹치지 않는 네 구역: 서쪽 / 동쪽 / 가운데 남쪽 / 가운데 북쪽
                    Emit(Clip(poly, 0, hole.xMin, false), outV, keep);
                    Emit(Clip(poly, 0, hole.xMax, true), outV, keep);
                    var mid = Clip(Clip(poly, 0, hole.xMin, true), 0, hole.xMax, false);
                    Emit(Clip(mid, 2, hole.yMin, false), outV, keep);
                    Emit(Clip(mid, 2, hole.yMax, true), outV, keep);
                }
                subs.Add(keep);
            }
            if (removed == 0) return null;

            var mesh = new Mesh { name = src.name + "_Cut" };
            mesh.indexFormat = outV.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            var p2 = new List<Vector3>(outV.Count); var n2 = new List<Vector3>(outV.Count); var t2 = new List<Vector4>(outV.Count);
            var u2 = new List<Vector2>(outV.Count); var u3 = new List<Vector2>(outV.Count);
            foreach (V v in outV) { p2.Add(t.InverseTransformPoint(v.world)); n2.Add(v.normal); t2.Add(v.tangent); u2.Add(v.uv); u3.Add(v.uv2); }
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

        // x 가 limit 보다 큰 쪽을 잘라 버린 메시. 잘린 것이 없으면 null, 전부 잘리면 gone.
        static Mesh Trim(MeshFilter mf, float limit, List<Vector2> cutPts, out bool gone, int axis = 0, bool keepGreater = false, float onlyZFrom = float.NegativeInfinity)
        {
            gone = false;
            Mesh src = mf.sharedMesh; Transform t = mf.transform;
            var pos = src.vertices; var nor = src.normals; var tan = src.tangents;
            var uv = new List<Vector2>(); src.GetUVs(0, uv);
            var uv2 = new List<Vector2>(); src.GetUVs(1, uv2);
            bool hasN = nor.Length == pos.Length, hasT = tan.Length == pos.Length, hasUv = uv.Count == pos.Length, hasUv2 = uv2.Count == pos.Length;
            var outV = new List<V>();
            for (int i = 0; i < pos.Length; i++)
                outV.Add(new V { world = t.TransformPoint(pos[i]), normal = hasN ? nor[i] : Vector3.up, tangent = hasT ? tan[i] : new Vector4(1, 0, 0, 1), uv = hasUv ? uv[i] : Vector2.zero, uv2 = hasUv2 ? uv2[i] : Vector2.zero });
            int changed = 0, kept = 0;
            var subs = new List<List<int>>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                int[] tris = src.GetTriangles(s);
                var keep = new List<int>(tris.Length);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    V a = outV[tris[i]], b = outV[tris[i + 1]], c = outV[tris[i + 2]];
                    float sg = keepGreater ? -1f : 1f;                      // 버리는 쪽이 +가 되게
                    float va = sg * ((axis == 0 ? a.world.x : axis == 1 ? a.world.y : a.world.z) - limit);
                    float vb = sg * ((axis == 0 ? b.world.x : axis == 1 ? b.world.y : b.world.z) - limit);
                    float vc = sg * ((axis == 0 ? c.world.x : axis == 1 ? c.world.y : c.world.z) - limit);
                    float lo = Mathf.Min(va, Mathf.Min(vb, vc)), hi = Mathf.Max(va, Mathf.Max(vb, vc));
                    bool outside = Mathf.Min(a.world.z, Mathf.Min(b.world.z, c.world.z)) < onlyZFrom;
                    if (outside || hi <= 0.001f) { keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]); kept++; continue; }
                    changed++;
                    if (lo >= 0f) continue;
                    var poly = Clip(new List<V> { a, b, c }, axis, limit, keepGreater);
                    if (cutPts != null) foreach (V v in poly) if (Mathf.Abs(v.world.x - limit) < 0.002f) cutPts.Add(new Vector2(v.world.z, v.world.y));
                    Emit(poly, outV, keep); kept++;
                }
                subs.Add(keep);
            }
            if (changed == 0) return null;
            if (kept == 0) { gone = true; return null; }
            var mesh = new Mesh { name = src.name.Replace("_Cut", "") + "_Cut" };
            mesh.indexFormat = outV.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            var p2 = new List<Vector3>(outV.Count); var n2 = new List<Vector3>(outV.Count); var t2 = new List<Vector4>(outV.Count);
            var u2 = new List<Vector2>(outV.Count); var u3 = new List<Vector2>(outV.Count);
            foreach (V v in outV) { p2.Add(t.InverseTransformPoint(v.world)); n2.Add(v.normal); t2.Add(v.tangent); u2.Add(v.uv); u3.Add(v.uv2); }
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

        // 잘린 단면 점들의 볼록 윤곽으로 동쪽(+x)을 보는 벽을 만든다. pts = (z, y)
        static Mesh BackWall(List<Vector2> pts, float x, Transform parent)
        {
            if (pts.Count < 3) return null;
            pts.Sort((p, q) => p.x != q.x ? p.x.CompareTo(q.x) : p.y.CompareTo(q.y));
            var hull = new List<Vector2>();
            for (int pass = 0; pass < 2; pass++)
            {
                int start = hull.Count;
                for (int k = 0; k < pts.Count; k++)
                {
                    Vector2 p = pass == 0 ? pts[k] : pts[pts.Count - 1 - k];
                    while (hull.Count >= start + 2)
                    {
                        Vector2 a = hull[hull.Count - 2], b = hull[hull.Count - 1];
                        if ((b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x) > 1e-5f) break;
                        hull.RemoveAt(hull.Count - 1);
                    }
                    hull.Add(p);
                }
                hull.RemoveAt(hull.Count - 1);
            }
            if (hull.Count < 3) return null;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var nors = new List<Vector3>(); var tris = new List<int>();
            Vector3 nLocal = parent.InverseTransformDirection(Vector3.right);
            foreach (Vector2 h in hull) { verts.Add(parent.InverseTransformPoint(new Vector3(x, h.y, h.x))); uvs.Add(new Vector2(h.x, h.y) / 4f); nors.Add(nLocal); }
            for (int i = 1; i < hull.Count - 1; i++)
            {
                Vector3 a = new Vector3(x, hull[0].y, hull[0].x), b = new Vector3(x, hull[i].y, hull[i].x), c = new Vector3(x, hull[i + 1].y, hull[i + 1].x);
                if (Vector3.Cross(b - a, c - a).x > 0f) { tris.Add(0); tris.Add(i); tris.Add(i + 1); } else { tris.Add(0); tris.Add(i + 1); tris.Add(i); }
            }
            var mesh = new Mesh { name = "CometExpress_BackWall" };
            mesh.SetVertices(verts); mesh.SetNormals(nors); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }

        // 그 부품이거나, LWMeshSplit 로 나눈 그 부품의 조각("… (조각)" 묶음 아래)인가
        static bool PartOf(Transform t, string part)
        {
            return t.name.Contains(part) || (t.parent != null && t.parent.name.Contains(part));
        }

        static string AssetName(Transform t)
        {
            string n = (t.parent != null && t.parent.name.EndsWith("(조각)") ? t.parent.name + "_" : "") + t.name;
            var sb = new StringBuilder();
            foreach (char c in n) sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '.' ? c : '_');
            return sb.ToString();
        }

        static Material Mat(Transform building, string name)
        {
            foreach (var r in building.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.name == name) return m;
            return null;
        }

        static void Poly(Vector3 want, List<Vector3> verts, List<Vector3> nors, List<Vector2> uvs, List<int> tris, params Vector3[] pts)
        {
            Vector3 n = Vector3.Cross(pts[1] - pts[0], pts[2] - pts[0]).normalized;
            bool flip = Vector3.Dot(n, want) < 0f;
            if (flip) n = -n;
            Vector3 u = (pts[1] - pts[0]).normalized, v = Vector3.Cross(n, u);
            int first = verts.Count;
            foreach (Vector3 p in pts) { verts.Add(p); nors.Add(n); uvs.Add(new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)) / 4f); }
            for (int i = 1; i < pts.Length - 1; i++)
            {
                tris.Add(first);
                if (flip) { tris.Add(first + i + 1); tris.Add(first + i); } else { tris.Add(first + i); tris.Add(first + i + 1); }
            }
        }

        static void MakeObject(Transform building, string name, List<Vector3> verts, List<Vector3> nors, List<Vector2> uvs, List<List<int>> subs, List<Material> mats, bool collider)
        {
            var mesh = new Mesh { name = "CometExpress_" + name };
            mesh.SetVertices(verts); mesh.SetNormals(nors); mesh.SetUVs(0, uvs);
            mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            string path = OutDir + "/CometExpress_" + name + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats.ToArray();
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.transform.SetParent(building, true);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }

        // 줄인 건물(깊이 약 8m)에 맞는 모임지붕과, 밋밋한 뒷벽에 붙이는 밑단·기둥·띠 장식
        static void BuildRoofAndBack(Transform building, Bounds foot, float backX, float floorY)
        {
            Material red = Mat(building, "CometExpress_RoofRed"), gold = Mat(building, "CometExpress_Gold");
            Material dark = Mat(building, "CometExpress_StoneDark"), grey = Mat(building, "CometExpress_StoneGrey");

            // 지붕
            float xF = foot.min.x, xB = backX + 0.7f, zS = foot.min.z, zN = foot.max.z;
            float yE = floorY + 9.6f, half = (xB - xF) * 0.5f, yR = yE + 3.6f, xm = (xF + xB) * 0.5f;
            var verts = new List<Vector3>(); var nors = new List<Vector3>(); var uvs = new List<Vector2>();
            var tRed = new List<int>(); var tGold = new List<int>();
            Vector3 r0 = new Vector3(xm, yR, zS + half), r1 = new Vector3(xm, yR, zN - half);
            Vector3 a = new Vector3(xF, yE, zS), b = new Vector3(xF, yE, zN), c = new Vector3(xB, yE, zN), d = new Vector3(xB, yE, zS);
            Poly(new Vector3(-1f, 1f, 0f), verts, nors, uvs, tRed, a, b, r1, r0);
            Poly(new Vector3(1f, 1f, 0f), verts, nors, uvs, tRed, d, c, r1, r0);
            Poly(new Vector3(0f, 1f, -1f), verts, nors, uvs, tRed, a, d, r0);
            Poly(new Vector3(0f, 1f, 1f), verts, nors, uvs, tRed, b, c, r1);
            Poly(Vector3.down, verts, nors, uvs, tGold, a, b, c, d);                                          // 처마 밑
            Vector3 drop = Vector3.down * 0.3f;                                                              // 처마 돌림띠
            Poly(Vector3.left, verts, nors, uvs, tGold, a, b, b + drop, a + drop);
            Poly(Vector3.right, verts, nors, uvs, tGold, d, c, c + drop, d + drop);
            Poly(Vector3.back, verts, nors, uvs, tGold, a, d, d + drop, a + drop);
            Poly(Vector3.forward, verts, nors, uvs, tGold, b, c, c + drop, b + drop);
            MakeObject(building, "RoofNew", verts, nors, uvs, new List<List<int>> { tRed, tGold }, new List<Material> { red, gold }, false);

            // 뒷벽 장식 (벽면 x = backX 에서 바깥으로 살짝 나오게)
            verts = new List<Vector3>(); nors = new List<Vector3>(); uvs = new List<Vector2>();
            var tDark = new List<int>(); var tGrey = new List<int>(); tGold = new List<int>();
            float z0 = foot.min.z + 0.55f, z1 = foot.max.z - 0.55f, zc = (z0 + z1) * 0.5f, len = z1 - z0;
            Box(new Vector3(backX + 0.06f, floorY + 0.3f, zc), new Vector3(0.24f, 0.6f, len + 0.2f), verts, nors, uvs, tDark);        // 밑단
            Box(new Vector3(backX + 0.05f, floorY + 4.6f, zc), new Vector3(0.18f, 0.3f, len + 0.1f), verts, nors, uvs, tGold);        // 가운데 띠
            Box(new Vector3(backX + 0.05f, floorY + 9.1f, zc), new Vector3(0.2f, 0.45f, len + 0.1f), verts, nors, uvs, tGold);        // 처마 밑 띠
            int bays = Mathf.Max(2, Mathf.RoundToInt(len / 4.4f));
            for (int i = 0; i <= bays; i++)
                Box(new Vector3(backX + 0.05f, floorY + 4.85f, Mathf.Lerp(z0 + 0.3f, z1 - 0.3f, i / (float)bays)), new Vector3(0.22f, 8.5f, 0.6f), verts, nors, uvs, tGrey);   // 벽기둥
            for (int i = 0; i < bays; i++)                                                                                             // 칸마다 막힌 창틀
            {
                float z = Mathf.Lerp(z0 + 0.3f, z1 - 0.3f, (i + 0.5f) / bays);
                Box(new Vector3(backX + 0.03f, floorY + 6.9f, z), new Vector3(0.12f, 2.2f, 1.7f), verts, nors, uvs, tDark);
                Box(new Vector3(backX + 0.03f, floorY + 8.1f, z), new Vector3(0.16f, 0.18f, 2.0f), verts, nors, uvs, tGold);
                Box(new Vector3(backX + 0.03f, floorY + 5.75f, z), new Vector3(0.16f, 0.14f, 2.0f), verts, nors, uvs, tGrey);
            }
            MakeObject(building, "BackTrim", verts, nors, uvs, new List<List<int>> { tDark, tGrey, tGold }, new List<Material> { dark, grey, gold }, false);
        }

        // MI38 모델의 계단은 지면 4.68m 아래(통로 남쪽 끝)에서 시작해 북쪽으로 내려간다 → 그 위 4.68m 는 계단이 없는 수직 통로였다.
        // 통로 서쪽 절반에 위 계단을 새로 놓는다: 로비 바닥(북쪽 끝) → 남쪽으로 내려가 원래 계단 맨 위 참에 닿음 → 돌아서 동쪽 절반으로 원래 계단을 내려감.
        // 모델 좌표(블렌더 x, y, z) → 씬 (x + ride.x, z + ride.y, y + ride.z).   돌려주는 값 = 두 계단 사이 가운데 선의 x.
        static float BuildStairs(Transform building, Transform ride, Rect cut, float floorY, StringBuilder sb)
        {
            Vector3 o = ride.position;
            float xW = o.x - 141.2f, xE = o.x - 138.8f, xMid = (xW + xE) * 0.5f;
            float zWall = o.z + 69.0f, zLowTop = o.z + 69.53f, zLowEnd = o.z + 76.55f;
            float yLand = o.y - 4.68f, yBottom = o.y - 9.18f;
            float lowSlope = (yLand - yBottom) / (zLowEnd - zLowTop);          // 원래 계단: 북쪽으로 1m 갈 때 내려가는 높이

            const float landing = 1.4f;                                         // 돌아서는 참의 깊이 (통로 폭 전체)
            float zStart = cut.yMax, zEnd = zWall + landing;                    // 위 계단: zStart(북) → zEnd(남)
            const int steps = 24;
            float rise = (floorY - yLand) / steps, run = (zStart - zEnd) / steps;
            sb.AppendLine("위 계단: " + steps + "단, 단 높이 " + rise.ToString("F3") + "m, 디딤 " + run.ToString("F3") + "m, 경사 " + (Mathf.Atan2(rise, run) * Mathf.Rad2Deg).ToString("F0") + "도, 폭 " + (xMid - xW).ToString("F2") + "m");

            // 역사 천장(지면 1m 아래)이 계단통 위를 그대로 덮고 있다 → 계단통 자리만 뚫는다 (보이는 메시와 충돌체 둘 다)
            Rect shaft = Rect.MinMaxRect(xW, zWall, xE, zLowEnd + 0.45f);
            foreach (var mf in ride.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || PartOf(mf.transform, "StairCore") || PartOf(mf.transform, "PlatformFloor")) continue;
                var rr = mf.GetComponent<Renderer>();
                if (rr == null || !Overlaps(rr.bounds, shaft) || rr.bounds.max.y < o.y - 1.5f) continue;
                int n;
                Mesh holed = CutFloor(mf, shaft, o.y - 1.2f, out n);
                if (holed == null) continue;
                string path = OutDir + "/" + AssetName(mf.transform) + "_Hole.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(holed, path);
                mf.sharedMesh = holed;
                var mc = mf.GetComponent<MeshCollider>();
                if (mc != null) mc.sharedMesh = holed;
                sb.AppendLine("계단통 위를 막던 면을 뚫음: " + mf.name + " (면 " + n + "개)");
            }

            var verts = new List<Vector3>(); var nors = new List<Vector3>(); var uvs = new List<Vector2>();
            var tStep = new List<int>(); var tWall = new List<int>();
            float wx = (xW + xMid) * 0.5f, ww = xMid - xW;
            for (int i = 0; i < steps; i++)
            {
                float top = floorY - (i + 1) * rise, zc = zStart - (i + 0.5f) * run, thick = rise + 0.22f;
                Box(new Vector3(wx, top - thick * 0.5f, zc), new Vector3(ww, thick, run), verts, nors, uvs, tStep);
            }
            // 중간 참: 통로 폭 전체, 깊이 1.4m (원래 계단 첫 몇 단을 덮음)
            Box(new Vector3(xMid, yLand - 0.4f, (zWall + zEnd) * 0.5f), new Vector3(xE - xW, 0.8f, zEnd - zWall), verts, nors, uvs, tStep);
            // 아래 계단(동쪽 절반)을 참 끝에서 다시 놓는다: 원래 계단보다 늦게 시작해 같은 자리(통로 북쪽 끝 바닥)에서 끝나고, 원래 단은 그 밑에 묻힌다
            const int lowSteps = 24;
            float lowRise = (yLand - yBottom) / lowSteps, lowRun = (zLowEnd - zEnd) / lowSteps;
            float ex = (xMid + xE) * 0.5f, ew = xE - xMid;
            for (int i = 0; i < lowSteps - 1; i++)
            {
                float top = yLand - (i + 1) * lowRise, zc = zEnd + (i + 0.5f) * lowRun, thick = lowRise + 0.65f;
                thick = Mathf.Min(thick, top - yBottom + 0.02f);
                Box(new Vector3(ex, top - thick * 0.5f, zc), new Vector3(ew, thick, lowRun), verts, nors, uvs, tStep);
            }
            sb.AppendLine("아래 계단: " + lowSteps + "단, 단 높이 " + lowRise.ToString("F3") + "m, 디딤 " + lowRun.ToString("F3") + "m, 경사 " + (Mathf.Atan2(lowRise, lowRun) * Mathf.Rad2Deg).ToString("F0") + "도");

            // 다 내려온 자리 정면을 막는 통로 북쪽 벽: 지면 아래 6m 부터 밑은 뚫는다 (위쪽은 그대로)
            float yOpen = o.y - 6.0f;
            foreach (var mf in ride.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !PartOf(mf.transform, "StairCore")) continue;
                bool gone;
                Mesh opened = Trim(mf, yOpen, null, out gone, 1, true, zLowEnd - 0.35f);
                if (opened == null) continue;
                string path = OutDir + "/" + AssetName(mf.transform) + "_Open.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(opened, path);
                mf.sharedMesh = opened;
                var mc = mf.GetComponent<MeshCollider>();
                if (mc != null) mc.sharedMesh = opened;
                sb.AppendLine("계단 정면(북쪽) 벽 아래를 뚫음: " + mf.name);
            }
            Poly(Vector3.down, verts, nors, uvs, tWall,
                new Vector3(xW - 0.3f, yOpen, zLowEnd - 0.05f), new Vector3(xE + 0.3f, yOpen, zLowEnd - 0.05f), new Vector3(xE + 0.3f, yOpen, zLowEnd + 0.5f), new Vector3(xW - 0.3f, yOpen, zLowEnd + 0.5f));

            // 두 계단 사이 칸막이: 위 계단을 따라 1.05m 높이, 아래는 계단 밑면까지. 남쪽 끝은 머리가 닿는 구간만 원래 계단까지 막는다.
            float t = 0.06f, upSlope = rise / run;
            for (int side = 0; side < 2; side++)
            {
                float x = xMid + (side == 0 ? t * 0.5f : -t * 0.5f);
                Vector3 want = side == 0 ? Vector3.right : Vector3.left;
                Poly(want, verts, nors, uvs, tWall,
                    new Vector3(x, yLand - 0.25f, zEnd), new Vector3(x, floorY - 0.25f, zStart), new Vector3(x, floorY + 1.05f, zStart), new Vector3(x, yLand + 1.05f, zEnd));
                float zBlock = zEnd + 2.0f;                                     // 여기부터 북쪽은 위 계단 밑으로 2m 넘게 비어 있어 지나다님
                Poly(want, verts, nors, uvs, tWall,
                    new Vector3(x, yLand - (zEnd - zLowTop) * lowSlope - 0.3f, zEnd), new Vector3(x, yLand - (zBlock - zLowTop) * lowSlope - 0.3f, zBlock),
                    new Vector3(x, yLand + (zBlock - zEnd) * upSlope - 0.2f, zBlock), new Vector3(x, yLand - 0.2f, zEnd));
            }
            Poly(Vector3.up, verts, nors, uvs, tWall,
                new Vector3(xMid - t * 0.5f, yLand + 1.05f, zEnd), new Vector3(xMid + t * 0.5f, yLand + 1.05f, zEnd), new Vector3(xMid + t * 0.5f, floorY + 1.05f, zStart), new Vector3(xMid - t * 0.5f, floorY + 1.05f, zStart));
            // 서쪽 벽에는 승강장 쪽으로 높이 3m 남짓 트인 자리(모델 y 71.2~74.0, 지면에서 6.0m 아래까지)가 있어 위 계단 옆이 허공이 된다 → 막는다
            for (int side = 0; side < 2; side++)
            {
                float x = xW - 0.02f - side * 0.26f;
                Poly(side == 0 ? Vector3.right : Vector3.left, verts, nors, uvs, tWall,
                    new Vector3(x, o.y - 6.05f, o.z + 70.9f), new Vector3(x, o.y - 6.05f, o.z + 74.3f), new Vector3(x, floorY, o.z + 74.3f), new Vector3(x, floorY, o.z + 70.9f));
            }
            // 막은 벽의 윗면 (로비 바닥 끝과 벽 사이로 승강장이 내려다보이지 않게, 바닥 밑까지 덮는다)
            Poly(Vector3.up, verts, nors, uvs, tWall,
                new Vector3(xW - 0.5f, floorY - 0.03f, o.z + 70.9f), new Vector3(xW, floorY - 0.03f, o.z + 70.9f), new Vector3(xW, floorY - 0.03f, o.z + 74.3f), new Vector3(xW - 0.5f, floorY - 0.03f, o.z + 74.3f));
            // 위 계단 밑면 (아래 계단에서 올려다보이는 면)
            Poly(Vector3.down, verts, nors, uvs, tWall,
                new Vector3(xW, yLand - 0.24f, zEnd), new Vector3(xMid, yLand - 0.24f, zEnd), new Vector3(xMid, floorY - 0.24f, zStart), new Vector3(xW, floorY - 0.24f, zStart));

            Material stepMat = null, wallMat = null;
            foreach (var r in ride.GetComponentsInChildren<Renderer>(true))
            {
                if (PartOf(r.transform, "CE_PlatformFloor")) stepMat = r.sharedMaterial;
                if (PartOf(r.transform, "CE_StairCore")) wallMat = r.sharedMaterial;
            }
            MakeObject(building, "StairUpper", verts, nors, uvs, new List<List<int>> { tStep, tWall }, new List<Material> { stepMat != null ? stepMat : wallMat, wallMat != null ? wallMat : stepMat }, true);

            // 계단통 조명
            var lamp = new GameObject("StairLight");
            lamp.transform.position = new Vector3(xE - 0.4f, floorY - 1.2f, (zStart + zEnd) * 0.5f);
            var l = lamp.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.8f, 0.55f); l.intensity = 2.5f; l.range = 9f; l.shadows = LightShadows.None;
            lamp.transform.SetParent(building, true);
            return xMid;
        }

        // 구멍 둘레 난간(기둥 + 손잡이 + 중간대 + 걸레받이)을 두른다. 계단이 시작하는(얕은) 쪽은 열어 둔다.
        static void BuildRail(Transform building, Rect hole, float floorY, float xMid)
        {
            // 위 계단은 구멍 북쪽 끝의 서쪽 절반에서 시작한다 → 그 자리만 열고 나머지는 난간
            const float off = 0.14f, h = 1.05f;
            float x0 = hole.xMin - off, x1 = hole.xMax + off, z0 = hole.yMin - off, z1 = hole.yMax + off;
            var runs = new List<Vector3[]>
            {
                new[] { new Vector3(x0, floorY, z0), new Vector3(x0, floorY, z1) },
                new[] { new Vector3(x1, floorY, z0), new Vector3(x1, floorY, z1) },
                new[] { new Vector3(x0, floorY, z0), new Vector3(x1, floorY, z0) },
                new[] { new Vector3(xMid, floorY, z1), new Vector3(x1, floorY, z1) }
            };

            var go = new GameObject("StairRail");
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var verts = new List<Vector3>(); var nors = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            foreach (var run in runs)
            {
                Vector3 a = run[0], b = run[1];
                float len = Vector3.Distance(a, b);
                bool alongZ = Mathf.Abs(b.z - a.z) > Mathf.Abs(b.x - a.x);
                Vector3 mid = (a + b) * 0.5f;
                Vector3 longSize = alongZ ? new Vector3(0f, 0f, len + 0.07f) : new Vector3(len + 0.07f, 0f, 0f);
                Box(mid + Vector3.up * h, longSize + (alongZ ? new Vector3(0.07f, 0.07f, 0f) : new Vector3(0f, 0.07f, 0.07f)), verts, nors, uvs, tris);          // 손잡이
                Box(mid + Vector3.up * 0.55f, longSize + (alongZ ? new Vector3(0.04f, 0.04f, 0f) : new Vector3(0f, 0.04f, 0.04f)), verts, nors, uvs, tris);     // 중간대
                Box(mid + Vector3.up * 0.06f, longSize + (alongZ ? new Vector3(0.05f, 0.12f, 0f) : new Vector3(0f, 0.12f, 0.05f)), verts, nors, uvs, tris);     // 걸레받이
                int posts = Mathf.Max(2, Mathf.RoundToInt(len / 1.2f) + 1);
                for (int i = 0; i < posts; i++)
                    Box(Vector3.Lerp(a, b, i / (float)(posts - 1)) + Vector3.up * (h * 0.5f), new Vector3(0.07f, h, 0.07f), verts, nors, uvs, tris);
                var col = go.AddComponent<BoxCollider>();
                col.center = mid + Vector3.up * (h * 0.5f);
                col.size = alongZ ? new Vector3(0.1f, h, len) : new Vector3(len, h, 0.1f);
            }
            var mesh = new Mesh { name = "CometExpress_StairRail" };
            mesh.SetVertices(verts); mesh.SetNormals(nors); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            string path = OutDir + "/CometExpress_StairRail.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Transform rails = FindIn(building, "Lobby_QueueRails");
            go.AddComponent<MeshRenderer>().sharedMaterial = rails != null ? rails.GetComponent<Renderer>().sharedMaterial : null;
            go.transform.SetParent(building, true);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }

        static float Depth(float x, float z, float floorY)
        {
            return Physics.Raycast(new Vector3(x, floorY + 0.5f, z), Vector3.down, out var hit, 30f, ~0, QueryTriggerInteraction.Ignore) ? floorY - hit.point.y : 30f;
        }

        static void Box(Vector3 c, Vector3 size, List<Vector3> verts, List<Vector3> nors, List<Vector2> uvs, List<int> tris)
        {
            Vector3 e = size * 0.5f;
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (Vector3 n in dirs)
            {
                Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(n, u);
                Vector3 o = c + Vector3.Scale(n, e);
                Vector3 du = Vector3.Scale(u, e), dv = Vector3.Scale(v, e);
                int i = verts.Count;
                verts.Add(o - du - dv); verts.Add(o + du - dv); verts.Add(o + du + dv); verts.Add(o - du + dv);
                for (int k = 0; k < 4; k++) nors.Add(n);
                float su = du.magnitude * 2f, sv = dv.magnitude * 2f;
                uvs.Add(Vector2.zero); uvs.Add(new Vector2(su, 0f)); uvs.Add(new Vector2(su, sv)); uvs.Add(new Vector2(0f, sv));
                // Unity 에서 삼각형 (a,b,c) 의 앞면 방향 = (b-a) x (c-a)
                bool same = Vector3.Dot(Vector3.Cross(du, dv), n) > 0f;
                if (same) { tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i); tris.Add(i + 2); tris.Add(i + 3); }
                else { tris.Add(i); tris.Add(i + 2); tris.Add(i + 1); tris.Add(i); tris.Add(i + 3); tris.Add(i + 2); }
            }
        }

        // 볼록 다각형을 축(0 = x, 2 = z)의 한쪽만 남기게 자른다. greater = true 면 값이 limit 이상인 쪽을 남긴다.
        static List<V> Clip(List<V> poly, int axis, float limit, bool greater)
        {
            var result = new List<V>();
            for (int i = 0; i < poly.Count; i++)
            {
                V a = poly[i], b = poly[(i + 1) % poly.Count];
                float da = (axis == 0 ? a.world.x : axis == 1 ? a.world.y : a.world.z) - limit, db = (axis == 0 ? b.world.x : axis == 1 ? b.world.y : b.world.z) - limit;
                if (!greater) { da = -da; db = -db; }
                bool ina = da >= 0f, inb = db >= 0f;
                if (ina) result.Add(a);
                if (ina != inb)
                {
                    float k = da / (da - db);
                    result.Add(new V
                    {
                        world = Vector3.Lerp(a.world, b.world, k), normal = Vector3.Lerp(a.normal, b.normal, k).normalized,
                        tangent = Vector4.Lerp(a.tangent, b.tangent, k), uv = Vector2.Lerp(a.uv, b.uv, k), uv2 = Vector2.Lerp(a.uv2, b.uv2, k)
                    });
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
                Vector3 a = poly[0].world, b = poly[i].world, c = poly[i + 1].world;
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-10f) continue;       // 넓이 없는 조각
                tris.Add(first); tris.Add(first + i); tris.Add(first + i + 1);
            }
        }

        static bool Overlaps(Bounds b, Rect r)
        {
            return b.max.x > r.xMin && b.min.x < r.xMax && b.max.z > r.yMin && b.min.z < r.yMax;
        }

        // 소품 하나의 뿌리: 위로 올라가다가 묶음(전체 크기 15m 넘음)이 되기 직전의 오브젝트
        static Transform PropRoot(Transform t, Transform building)
        {
            Transform top = t;
            while (top.parent != null)
            {
                Transform p = top.parent;
                var rs = p.GetComponentsInChildren<Renderer>();
                Bounds b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                if (b.size.x > 15f || b.size.z > 15f || building.IsChildOf(p)) break;
                top = p;
            }
            return top;
        }

        static Transform Find(Scene scene, string name)
        {
            foreach (var go in scene.GetRootGameObjects())
            {
                Transform f = FindIn(go.transform, name);
                if (f != null) return f;
            }
            return null;
        }

        static Transform FindIn(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform f = FindIn(t.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        static string PathOf(Transform t)
        {
            string p = t.name;
            for (int i = 0; i < 2 && t.parent != null; i++) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }
    }
}
#endif
