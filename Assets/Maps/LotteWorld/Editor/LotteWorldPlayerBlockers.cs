// 메뉴: Tools > LotteWorld > Player Blockers > Rebuild (열린 실내·야외 씬)
// 플레이어가 들어가면 안 되는 곳을 막는다. 다시 누르면 지우고 처음부터 다시 만든다.
//  1) 이미 울타리·난간·돌담이 있는 곳: 같은 자리에 보이지 않는 충돌체를 겹쳐 2.5 m 더 높인다 (점프 1.2 m 로 못 넘음)
//     - 상자 난간(VoidRailing)은 키 큰 상자, 메시 울타리는 '바닥+0.3 m 보다 높은 부분'을 0.8 m 간격으로 겹겹이 올려 쌓은 메시
//  2) 놀이기구 둘레(Rings): 둘레를 0.5 m 마다 재서 기존 울타리가 없는 틈에만 보이는 바리게이트를 세우고,
//     둘레 전체에 보이지 않는 벽(바닥 위 3.5 m)을 두른다
//  3) 물길(WaterEdges): 물 메시의 가장자리(한 삼각형만 쓰는 모서리)를 따라 보이지 않는 벽을 세운다 (후룸 물길)
// 만든 것은 씬마다 루트 "PlayerBlockers" 아래에만 있다. 원본 오브젝트는 건드리지 않는다. 씬 저장은 직접.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LotteWorldPlayerBlockers
{
    const string RootName = "PlayerBlockers";
    const string GenDir = "Assets/Maps/LotteWorld/PlayerBlockers";
    const string MeshDir = GenDir + "/Meshes";
    const float Raise = 2.5f;        // 기존 울타리 위로 더 올리는 높이
    const float LayerStep = 0.8f;    // 그 사이를 채우는 겹 간격
    const float WallHeight = 3.5f;   // 새 보이지 않는 벽 높이(바닥 기준)
    const float WallThick = 0.3f;
    const float BarrierLen = 2.0f;   // 바리게이트 한 칸 길이
    const float Sample = 0.5f;

    // ---- 1) 기존 울타리 높이기: 씬 안 오브젝트 이름(정확히 일치) -------------------------
    static readonly string[] RaiseMeshNames =
    {
        // 실내
        // 아이스링크 구멍 둘레 실제 난간 (1.16 m: 점프로 넘어 링크로 떨어지던 것. VoidRailing 은 블록아웃 시절 자리라 4 m 안쪽)
        "Rink_Railing",
        // 해적선·바구니 돌담(Static_StoneWall)은 넣지 않음: 탑승 데크·계단이 같은 메시라 높이면 타는 곳이 막힘
        // 야외 매직아일랜드: 호수·섬 둘레 난간, 놀이기구 울타리
        "Rail_Island", "Rail_Lakeside",
        "MI34_Static_GS_FenceBlue", "MI36_Static_GD_FenceBlue", "MI35_Static_PP_IronFence",
        "MI41_Static_ARC_FenceFramePurple", "MI41_Static_ARC_FenceSlatLilac",
        "MI37_Static_FD2_RailingGreen", "MI39_Static_STX_RailPurple",
    };
    const string BoxRailParent = "VoidRailing"; // 아이스링크 구멍 둘레 상자 난간(1.1 m)

    // ---- 2) 놀이기구 둘레: 이 메시들의 바닥 근처 꼭짓점 볼록껍질 + 여유 -----------------------
    struct Ring { public string Label; public string[] Sources; public float Margin; public float MaxVertY; }
    static readonly Ring[] Rings =
    {
        // 놀이기구(해적선·바구니·후룸·회전목마·야외 기구)는 넣지 않음: 플레이어가 걸어 들어가 E 로 탄다(RideSeats).
        // 입구를 막는 둘레라 비워 둔다. 타지 않는 위험 구역을 막을 때만 여기에 넣는다.
    };

    // ---- 3) 물길 가장자리 ----------------------------------------------------------------
    static readonly string[] WaterNames = { "Static_Water@Flume_A08", "Static_Pond@Flume_A08" };

    // 이 안에 들어가면 안 되는 표시(숨는 곳, 시작점, 퍼레이드 길)
    static readonly string[] KeepClearMarkers = { "PlayerSpawn", "HideSpot_", "ParadeWaypoint_" };

    [MenuItem("Tools/LotteWorld/Player Blockers/Rebuild (open scenes)")]
    public static void Rebuild()
    {
        Directory();
        var report = new List<string>();
        var built = new Dictionary<Scene, Transform>();
        Transform RootFor(Scene s)
        {
            if (built.TryGetValue(s, out var r)) return r;
            foreach (var g in s.GetRootGameObjects()) if (g.name == RootName) Undo.DestroyObjectImmediate(g);
            var go = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(go, s);
            Undo.RegisterCreatedObjectUndo(go, "Player Blockers");
            built[s] = go.transform;
            return go.transform;
        }
        // 이전 빌드 먼저 지움 (틈 검사에 섞이지 않게)
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            if (!s.isLoaded) continue;
            foreach (var g in s.GetRootGameObjects()) if (g.name == RootName) Undo.DestroyObjectImmediate(g);
        }
        Physics.SyncTransforms();

        // 1-a) 상자 난간
        foreach (var parent in FindAll(BoxRailParent))
        {
            var grp = Group(RootFor(parent.gameObject.scene), "Raise_" + parent.name);
            int n = 0;
            foreach (Transform c in parent)
            {
                var bc = c.GetComponent<BoxCollider>();
                if (bc == null || !c.gameObject.activeInHierarchy) continue;
                var go = new GameObject("Raise_" + c.name);
                go.transform.SetParent(grp, false);
                go.transform.SetPositionAndRotation(c.position, c.rotation);
                go.transform.localScale = c.lossyScale;
                var nb = go.AddComponent<BoxCollider>();
                float sy = Mathf.Max(1e-4f, c.lossyScale.y);
                float addLocal = Raise / sy;
                nb.size = new Vector3(bc.size.x, bc.size.y + addLocal, bc.size.z);
                nb.center = bc.center + new Vector3(0f, addLocal * 0.5f, 0f);
                MarkStatic(go); n++;
            }
            report.Add($"높인 상자 난간 {parent.name}: {n}개");
        }

        // 1-b) 메시 울타리
        foreach (var key in RaiseMeshNames)
        {
            foreach (var t in Find(key))
            {
                var mesh = SourceMesh(t);
                if (mesh == null) { report.Add($"!! {key}: 메시 없음"); continue; }
                var raised = RaisedMesh(mesh, t, key);
                var go = new GameObject("Raise_" + t.name);
                go.transform.SetParent(Group(RootFor(t.gameObject.scene), "Raise_Fences"), false);
                go.transform.SetPositionAndRotation(t.position, t.rotation);
                go.transform.localScale = t.lossyScale;
                go.AddComponent<MeshCollider>().sharedMesh = raised;
                MarkStatic(go);
                report.Add($"높인 울타리 {Path(t)}");
            }
        }

        // 2) 놀이기구 둘레 (보이는 바리게이트는 틈에만)
        var barrier = BarrierPrefab();
        var markers = MarkerPoints();
        foreach (var ring in Rings)
        {
            var srcs = ring.Sources.SelectMany(Find).ToList();
            if (srcs.Count == 0) { report.Add($"!! 둘레 {ring.Label}: 원본 없음"); continue; }
            var pts = new List<Vector2>();
            float baseY = float.MaxValue;
            foreach (var t in srcs)
            {
                var m = SourceMesh(t); if (m == null) continue;
                var vs = m.vertices; float minY = float.MaxValue;
                var w = new Vector3[vs.Length];
                for (int i = 0; i < vs.Length; i++) { w[i] = t.TransformPoint(vs[i]); minY = Mathf.Min(minY, w[i].y); }
                baseY = Mathf.Min(baseY, minY);
                foreach (var p in w) if (p.y <= minY + ring.MaxVertY) pts.Add(new Vector2(p.x, p.z));
            }
            var hull = Offset(ConvexHull(pts), ring.Margin);
            var scene = srcs[0].gameObject.scene;
            var grp = Group(RootFor(scene), "Ring_" + ring.Label);
            int barriers = 0; float gapLen = 0f;
            for (int i = 0; i < hull.Count; i++)
            {
                Vector2 a = hull[i], b = hull[(i + 1) % hull.Count];
                float len = Vector2.Distance(a, b);
                if (len < 0.05f) continue;
                Vector2 dir = (b - a) / len;
                // 보이지 않는 벽(구간마다 바닥 높이 다를 수 있음 -> 4 m 단위로 나눔)
                int parts = Mathf.Max(1, Mathf.CeilToInt(len / 4f));
                for (int k = 0; k < parts; k++)
                {
                    Vector2 p0 = a + dir * (len * k / parts), p1 = a + dir * (len * (k + 1) / parts);
                    Vector2 mid = (p0 + p1) * 0.5f;
                    float fy = FloorY(mid, baseY);
                    WallBox(grp, "Wall", mid, dir, Vector2.Distance(p0, p1) + 0.05f, fy - 0.2f, fy + WallHeight);
                }
                // 틈 찾기
                int steps = Mathf.Max(1, Mathf.RoundToInt(len / Sample));
                int runStart = -1;
                for (int s = 0; s <= steps; s++)
                {
                    // 틈 검사는 바깥으로 민 선이 아니라 원래 울타리 줄(여유만큼 안쪽)에서
                    Vector2 inward = new Vector2(-dir.y, dir.x) * ring.Margin;
                    bool open = s < steps && IsOpen(a + dir * (len * (s + 0.5f) / steps) + inward, baseY);
                    if (open && runStart < 0) runStart = s;
                    if (!open && runStart >= 0)
                    {
                        float t0 = len * runStart / steps, t1 = len * s / steps;
                        gapLen += t1 - t0;
                        barriers += PlaceBarriers(grp, barrier, a + dir * t0, a + dir * t1, baseY);
                        runStart = -1;
                    }
                }
            }
            foreach (var mk in markers)
                if (Inside(hull, new Vector2(mk.Value.x, mk.Value.z)) && Mathf.Abs(mk.Value.y - baseY) < 4f)
                    report.Add($"!! 둘레 {ring.Label} 안에 {mk.Key} 가 들어감 — 확인 필요");
            report.Add($"둘레 {ring.Label}: 꼭짓점 {hull.Count}, 틈 {gapLen:F1} m → 바리게이트 {barriers}개");
        }

        // 3) 물길 가장자리
        foreach (var key in WaterNames)
        {
            foreach (var t in Find(key))
            {
                var mesh = SourceMesh(t); if (mesh == null) continue;
                var wall = WaterEdgeMesh(mesh, t, key);
                var go = new GameObject("WaterEdge_" + t.name);
                go.transform.SetParent(Group(RootFor(t.gameObject.scene), "WaterEdges"), false);
                go.AddComponent<MeshCollider>().sharedMesh = wall;
                MarkStatic(go);
                report.Add($"물길 벽 {Path(t)}: 삼각형 {wall.triangles.Length / 3}");
            }
        }

        AssetDatabase.SaveAssets();
        foreach (var s in built.Keys) EditorSceneManager.MarkSceneDirty(s);
        Physics.SyncTransforms();
        Debug.Log("[PlayerBlockers]\n" + string.Join("\n", report));
    }

    [MenuItem("Tools/LotteWorld/Player Blockers/Remove (open scenes)")]
    public static void Remove()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            if (!s.isLoaded) continue;
            foreach (var g in s.GetRootGameObjects())
                if (g.name == RootName) { Undo.DestroyObjectImmediate(g); EditorSceneManager.MarkSceneDirty(s); }
        }
    }

    // ===== 찾기 =====
    // "이름" 또는 "이름@조상이름"
    static IEnumerable<Transform> Find(string key)
    {
        string name = key, anc = null;
        int at = key.IndexOf('@');
        if (at >= 0) { name = key.Substring(0, at); anc = key.Substring(at + 1); }
        foreach (var t in FindAll(name))
        {
            if (anc == null) { yield return t; continue; }
            for (var p = t.parent; p != null; p = p.parent) if (p.name == anc) { yield return t; break; }
        }
    }

    static IEnumerable<Transform> FindAll(string name)
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            if (!s.isLoaded) continue;
            foreach (var g in s.GetRootGameObjects())
            {
                if (g.name == RootName) continue;
                foreach (var t in g.GetComponentsInChildren<Transform>(false))
                    if (t.name == name) yield return t;
            }
        }
    }

    static Mesh SourceMesh(Transform t)
    {
        var mc = t.GetComponent<MeshCollider>();
        if (mc && mc.sharedMesh) return mc.sharedMesh;
        var mf = t.GetComponent<MeshFilter>();
        return mf ? mf.sharedMesh : null;
    }

    static Dictionary<string, Vector3> MarkerPoints()
    {
        var d = new Dictionary<string, Vector3>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            if (!s.isLoaded) continue;
            foreach (var g in s.GetRootGameObjects())
                foreach (var t in g.GetComponentsInChildren<Transform>(true))
                    foreach (var m in KeepClearMarkers)
                        if (t.name.StartsWith(m)) d[s.name + "/" + t.name] = t.position;
        }
        return d;
    }

    // ===== 1) 높인 메시: 바닥+0.3 m 보다 높은 꼭짓점을 0.8 m 씩 올린 사본을 Raise 까지 겹쳐 쌓음 =====
    static Mesh RaisedMesh(Mesh src, Transform t, string key)
    {
        var vs = src.vertices;
        var w = new Vector3[vs.Length];
        float minY = float.MaxValue;
        for (int i = 0; i < vs.Length; i++) { w[i] = t.TransformPoint(vs[i]); minY = Mathf.Min(minY, w[i].y); }
        // 바닥 높이가 곳곳 다른 큰 메시(호숫가 난간)는 꼭짓점마다 '가까운 아래쪽 꼭짓점' 대신 로컬 기준 사용:
        // 난간은 기둥 아래 끝이 바닥이므로, 각 꼭짓점 XZ 칸(1 m)의 최저 y 를 그 자리 바닥으로 본다
        var cellMin = new Dictionary<(int, int), float>();
        for (int i = 0; i < w.Length; i++)
        {
            var c = ((int)Mathf.Floor(w[i].x), (int)Mathf.Floor(w[i].z));
            cellMin[c] = cellMin.TryGetValue(c, out var y) ? Mathf.Min(y, w[i].y) : w[i].y;
        }
        float LocalFloor(Vector3 p)
        {
            int cx = (int)Mathf.Floor(p.x), cz = (int)Mathf.Floor(p.z);
            float best = float.MaxValue;
            for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
                if (cellMin.TryGetValue((cx + dx, cz + dz), out var y)) best = Mathf.Min(best, y);
            return best;
        }
        // 꼭짓점 바로 아래 실제 바닥(자기 자신·우리 충돌체 빼고). 못 찾으면 위의 칸 최저값
        var self = new HashSet<Collider>(t.GetComponents<Collider>());
        float Ground(Vector3 p)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 0.02f, Vector3.down, 15f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            foreach (var h in hits)
                if (!self.Contains(h.collider) && !IsOurs(h.collider) && h.point.y > best) best = h.point.y;
            return best == float.MinValue ? LocalFloor(p) : Mathf.Max(best, LocalFloor(p) - 0.05f);
        }
        // 윗부분을 한 번에 올리면 기둥 사이 가로대 밑이 비어 버린다 -> 원래 모양을 0.8 m 간격으로 여러 겹 쌓는다
        var lift = new bool[w.Length];
        var cache = new Dictionary<Vector3Int, float>();
        for (int i = 0; i < w.Length; i++)
        {
            var k = Vector3Int.RoundToInt(w[i] * 20f);
            if (!cache.TryGetValue(k, out var g)) { g = Ground(w[i]); cache[k] = g; }
            lift[i] = w[i].y > g + 0.3f;
        }
        int layers = Mathf.CeilToInt(Raise / LayerStep);
        var outV = new List<Vector3>(w.Length * layers);
        var outT = new List<int>();
        var srcT = src.triangles;
        for (int L = 1; L <= layers; L++)
        {
            float dy = Mathf.Min(Raise, L * LayerStep);
            int baseIdx = outV.Count;
            for (int i = 0; i < w.Length; i++)
                outV.Add(t.InverseTransformPoint(lift[i] ? w[i] + Vector3.up * dy : w[i]));
            foreach (int ti in srcT) outT.Add(baseIdx + ti);
        }
        var m = new Mesh { name = "Raise_" + Safe(key), indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        m.SetVertices(outV);
        m.SetTriangles(outT, 0);
        m.RecalculateBounds();
        return SaveMesh(m);
    }

    // ===== 3) 물 가장자리 벽 =====
    static Mesh WaterEdgeMesh(Mesh src, Transform t, string key)
    {
        var vs = src.vertices; var tri = src.triangles;
        var w = vs.Select(v => t.TransformPoint(v)).ToArray();
        // 내리는 곳(Exit_)·좌석(Seat_) 근처 물가는 비워 둠: 타고 내리는 자리
        var keep = new List<Vector2>();
        var rideRoot = t; while (rideRoot.parent != null) rideRoot = rideRoot.parent;
        foreach (var c in rideRoot.GetComponentsInChildren<Transform>(true))
            if (c.name.StartsWith("Exit_") || (c.name.StartsWith("Seat_") && !c.name.EndsWith("_Fwd"))) keep.Add(new Vector2(c.position.x, c.position.z));
        // 같은 위치 꼭짓점 합치기(UV 이음매)
        var idOf = new Dictionary<Vector3Int, int>();
        var weld = new int[w.Length];
        for (int i = 0; i < w.Length; i++)
        {
            var k = Vector3Int.RoundToInt(w[i] * 200f);
            if (!idOf.TryGetValue(k, out var id)) { id = i; idOf[k] = i; }
            weld[i] = id;
        }
        var count = new Dictionary<(int, int), int>();
        for (int i = 0; i < tri.Length; i += 3)
            for (int e = 0; e < 3; e++)
            {
                int a = weld[tri[i + e]], b = weld[tri[i + (e + 1) % 3]];
                var k = a < b ? (a, b) : (b, a);
                count[k] = count.TryGetValue(k, out var c) ? c + 1 : 1;
            }
        var verts = new List<Vector3>(); var idx = new List<int>();
        foreach (var kv in count)
        {
            if (kv.Value != 1) continue;
            Vector3 a = w[kv.Key.Item1], b = w[kv.Key.Item2];
            if (new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude < 1e-4f) continue; // 수직 모서리
            if (keep.Any(k => SegDist(k, new Vector2(a.x, a.z), new Vector2(b.x, b.z)) < KeepClearOfExit)) continue;
            // 1 m 이하 조각으로 나눠, 물 위에 다리·통로·승강장 바닥이 있으면 그 아래까지만 세움
            // (예전엔 무조건 3.5 m 라서 물길을 건너는 다리·통로를 벽이 뚫고 올라와 막았음)
            int pieces = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 1f));
            for (int pc = 0; pc < pieces; pc++)
            {
                Vector3 pa = Vector3.Lerp(a, b, (float)pc / pieces), pb = Vector3.Lerp(a, b, (float)(pc + 1) / pieces);
                float top = Mathf.Min(CeilingAbove(pa), CeilingAbove(Vector3.Lerp(pa, pb, 0.5f)), CeilingAbove(pb));
                if (top < 0.5f) continue;   // 바로 위가 막혀 있으면 벽이 필요 없음
                int s = verts.Count;
                verts.Add(pa + Vector3.down * 0.4f); verts.Add(pb + Vector3.down * 0.4f);
                verts.Add(pb + Vector3.up * top); verts.Add(pa + Vector3.up * top);
                idx.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3, s, s + 2, s + 1, s, s + 3, s + 2 }); // 양면
            }
        }
        var m = new Mesh { name = "WaterEdge_" + Safe(key), indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        m.SetVertices(verts); m.SetTriangles(idx, 0); m.RecalculateBounds();
        return SaveMesh(m);
    }

    const float KeepClearOfExit = 1.8f;

    // 물가 한 점 위로 WallHeight 안에 다른 바닥(다리·통로)이 있으면 그 밑면까지의 높이 (PlayerBlockers 자신은 무시)
    static float CeilingAbove(Vector3 p)
    {
        float top = WallHeight;
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 0.1f, Vector3.up, WallHeight, ~0, QueryTriggerInteraction.Ignore))
        {
            var r = h.transform; while (r.parent != null) r = r.parent;
            if (r.name == RootName) continue;
            top = Mathf.Min(top, h.distance + 0.1f - 0.15f);
        }
        return top;
    }
    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a; float l = ab.sqrMagnitude;
        float u = l < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / l);
        return (p - (a + ab * u)).magnitude;
    }

    // ===== 2) 둘레 =====
    static float FloorY(Vector2 xz, float baseY)
    {
        var hits = Physics.RaycastAll(new Vector3(xz.x, baseY + 3f, xz.y), Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MinValue;
        foreach (var h in hits)
        {
            if (IsOurs(h.collider)) continue;
            if (h.point.y < baseY + 1.0f && h.point.y > best) best = h.point.y; // 원본 메시가 땅 아래로 조금 묻혀 있어도 바깥 바닥을 잡도록
        }
        return best == float.MinValue ? baseY : best;
    }

    // 무릎~허리 높이에 무언가(기존 울타리·돌·벽)가 있으면 막힌 것
    static bool IsOpen(Vector2 xz, float baseY)
    {
        float fy = FloorY(xz, baseY);
        var c = new Vector3(xz.x, fy + 0.7f, xz.y); // 0.35~1.05 m
        var cols = Physics.OverlapBox(c, new Vector3(0.4f, 0.35f, 0.4f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        foreach (var col in cols) if (!IsOurs(col)) return false;
        return true;
    }

    static bool IsOurs(Collider c)
    {
        for (var p = c.transform; p != null; p = p.parent) if (p.name == RootName) return true;
        return false;
    }

    static int PlaceBarriers(Transform grp, GameObject prefab, Vector2 a, Vector2 b, float baseY)
    {
        float len = Vector2.Distance(a, b);
        if (len < 0.3f) return 0;
        int n = Mathf.Max(1, Mathf.CeilToInt((len + 0.4f) / BarrierLen));
        Vector2 dir = (b - a) / len;
        float span = n * BarrierLen, start = -(span - len) * 0.5f;
        for (int i = 0; i < n; i++)
        {
            Vector2 mid = a + dir * (start + BarrierLen * (i + 0.5f));
            float fy = FloorY(mid, baseY);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, grp);
            go.name = "Barricade";
            go.transform.SetPositionAndRotation(new Vector3(mid.x, fy, mid.y),
                Quaternion.LookRotation(new Vector3(-dir.y, 0f, dir.x)) * Quaternion.Euler(0f, (i % 2 == 0) ? 0f : 180f, 0f));
        }
        return n;
    }

    static void WallBox(Transform parent, string name, Vector2 mid, Vector2 dir, float len, float y0, float y1)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(new Vector3(mid.x, (y0 + y1) * 0.5f, mid.y), Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y)));
        go.AddComponent<BoxCollider>().size = new Vector3(WallThick, y1 - y0, len);
        MarkStatic(go);
    }

    static List<Vector2> ConvexHull(List<Vector2> pts)
    {
        var p = pts.Distinct().OrderBy(v => v.x).ThenBy(v => v.y).ToList();
        if (p.Count < 3) return p;
        float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
        var h = new List<Vector2>();
        foreach (var v in p) { while (h.Count >= 2 && Cross(h[h.Count - 2], h[h.Count - 1], v) <= 0) h.RemoveAt(h.Count - 1); h.Add(v); }
        int lower = h.Count + 1;
        for (int i = p.Count - 2; i >= 0; i--) { var v = p[i]; while (h.Count >= lower && Cross(h[h.Count - 2], h[h.Count - 1], v) <= 0) h.RemoveAt(h.Count - 1); h.Add(v); }
        h.RemoveAt(h.Count - 1);
        // 너무 촘촘한 꼭짓점 줄이기
        var o = new List<Vector2>();
        foreach (var v in h) if (o.Count == 0 || Vector2.Distance(o[o.Count - 1], v) > 0.8f) o.Add(v);
        if (o.Count > 2 && Vector2.Distance(o[0], o[o.Count - 1]) < 0.8f) o.RemoveAt(o.Count - 1);
        return o; // 반시계
    }

    static List<Vector2> Offset(List<Vector2> hull, float d)
    {
        var c = Vector2.zero; foreach (var v in hull) c += v; c /= hull.Count;
        var o = new List<Vector2>();
        int n = hull.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 prev = hull[(i - 1 + n) % n], cur = hull[i], next = hull[(i + 1) % n];
            Vector2 n1 = Perp((cur - prev).normalized), n2 = Perp((next - cur).normalized);
            Vector2 bis = (n1 + n2).normalized;
            float cos = Mathf.Max(0.35f, Vector2.Dot(bis, n1));
            o.Add(cur + bis * (d / cos));
        }
        return o;
        Vector2 Perp(Vector2 v) => new Vector2(v.y, -v.x); // 반시계 다각형의 바깥쪽
    }

    static bool Inside(List<Vector2> poly, Vector2 p)
    {
        bool c = false;
        for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            if (((poly[i].y > p.y) != (poly[j].y > p.y)) && (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)) c = !c;
        return c;
    }

    // ===== 바리게이트 프리팹: 철제 군중 차단대 + 빨강/흰 줄무늬 판 (길이 2 m, 높이 1.1 m) =====
    static GameObject BarrierPrefab()
    {
        string path = GenDir + "/Prop_Barricade.prefab";
        var steel = Mat("Assets/Maps/LotteWorld/Rides/PropsHQ/Materials/LW_PHQ_IronBlack.mat");
        var red = Mat("Assets/Maps/LotteWorld/Rides/PropsHQ/Materials/LW_PHQ_FadedRed.mat");
        var white = Mat("Assets/Maps/LotteWorld/Rides/PropsHQ/Materials/LW_PHQ_Cream.mat");
        var b = new BoxBuilder(3);
        const float L = 1.96f, H = 1.1f;
        float hl = L * 0.5f;
        // 기둥·발
        foreach (float x in new[] { -hl + 0.03f, hl - 0.03f })
        {
            b.Box(0, new Vector3(x, H * 0.5f + 0.02f, 0f), new Vector3(0.045f, H - 0.04f, 0.045f));
            b.Box(0, new Vector3(x, 0.015f, 0f), new Vector3(0.05f, 0.03f, 0.62f), Quaternion.Euler(0f, x < 0 ? 6f : -4f, 0f));
        }
        // 위·아래 가로대
        b.Box(0, new Vector3(0f, H - 0.02f, 0f), new Vector3(L, 0.04f, 0.04f));
        b.Box(0, new Vector3(0f, 0.12f, 0f), new Vector3(L, 0.035f, 0.035f));
        // 세로 살 (조금 휜 것 하나)
        int bars = 11;
        for (int i = 1; i <= bars; i++)
        {
            float x = -hl + L * i / (bars + 1);
            var rot = i == 7 ? Quaternion.Euler(0f, 0f, 3.5f) : Quaternion.identity;
            b.Box(0, new Vector3(x, 0.57f, 0f), new Vector3(0.018f, 0.9f, 0.018f), rot);
        }
        // 줄무늬 판 (0.62~0.92 m), 빨강/흰 번갈아
        int stripes = 8;
        for (int i = 0; i < stripes; i++)
        {
            float w = (L - 0.12f) / stripes;
            float x = -hl + 0.06f + w * (i + 0.5f);
            b.Box(i % 2 == 0 ? 1 : 2, new Vector3(x, 0.77f, 0.03f), new Vector3(w, 0.3f, 0.018f));
        }
        var mesh = b.Build("Prop_Barricade_Mesh");
        mesh = SaveMesh(mesh);

        var go = new GameObject("Prop_Barricade");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = new[] { steel, red, white };
        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, H * 0.5f, 0f); col.size = new Vector3(L, H, 0.25f);
        MarkStatic(go);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static Material Mat(string p)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) Debug.LogWarning("[PlayerBlockers] 재질 없음 " + p);
        return m;
    }

    class BoxBuilder
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int>[] sub;
        public BoxBuilder(int subs) { sub = new List<int>[subs]; for (int i = 0; i < subs; i++) sub[i] = new List<int>(); }
        public void Box(int s, Vector3 c, Vector3 size, Quaternion? r = null)
        {
            var q = r ?? Quaternion.identity; var h = size * 0.5f;
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var d in dirs)
            {
                Vector3 u = Mathf.Abs(d.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 w = Vector3.Cross(d, u);
                float hd = Mathf.Abs(Vector3.Dot(h, Abs(d))), hu = Mathf.Abs(Vector3.Dot(h, Abs(u))), hw = Mathf.Abs(Vector3.Dot(h, Abs(w)));
                int i0 = v.Count;
                for (int k = 0; k < 4; k++)
                {
                    float su = (k == 0 || k == 3) ? -1 : 1, sw = (k < 2) ? -1 : 1;
                    var local = d * hd + u * (su * hu) + w * (sw * hw);
                    var wp = c + q * local;
                    v.Add(wp); n.Add(q * d);
                    // 미터 단위 UV (텍스처가 반복되도록)
                    uv.Add(new Vector2(Vector3.Dot(wp, q * w), Vector3.Dot(wp, q * u)) * 1.5f);
                }
                sub[s].AddRange(new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 });
            }
        }
        static Vector3 Abs(Vector3 a) => new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z));
        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv);
            m.subMeshCount = sub.Length;
            for (int i = 0; i < sub.Length; i++) m.SetTriangles(sub[i], i);
            // 감는 방향이 노멀과 맞도록 확인 후 뒤집기
            FixWinding(m);
            m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        }
        static void FixWinding(Mesh m)
        {
            var vs = m.vertices; var ns = m.normals;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s);
                for (int i = 0; i < t.Length; i += 3)
                {
                    var fn = Vector3.Cross(vs[t[i + 1]] - vs[t[i]], vs[t[i + 2]] - vs[t[i]]);
                    if (Vector3.Dot(fn, ns[t[i]]) < 0) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
                }
                m.SetTriangles(t, s);
            }
        }
    }

    // ===== 공통 =====
    static Transform Group(Transform root, string name)
    {
        var t = root.Find(name);
        if (t) return t;
        var g = new GameObject(name); g.transform.SetParent(root, false);
        return g.transform;
    }

    static void MarkStatic(GameObject go) =>
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

    static Mesh SaveMesh(Mesh m)
    {
        string p = MeshDir + "/" + m.name + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(p);
        if (old != null) { EditorUtility.CopySerialized(m, old); return old; }
        AssetDatabase.CreateAsset(m, p);
        return m;
    }

    static void Directory()
    {
        if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets/Maps/LotteWorld", "PlayerBlockers");
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder(GenDir, "Meshes");
    }

    static string Safe(string s) => s.Replace('@', '_').Replace('/', '_');

    static string Path(Transform t)
    {
        var s = t.name;
        for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
        return s;
    }
}
