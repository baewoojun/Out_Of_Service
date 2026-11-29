#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 매직아일랜드 야외 소품(MIST, 11/29) 놓기. 모양 = 11/26 확정 야외 소품 v2, 자리 = MIST_fill.json (db v113, 겹침 검사 후 151개)
// 순서: 1) Tools/LotteWorld/Magic Island/Setup Ride Materials (MIST 폴더도 같이 처리됨)
//       2) Tools/LotteWorld/Magic Island/Place Street Props (11-29)
// 변형 23개를 Rides/MIST/Prefabs/*.prefab 으로 만들고, MagicIsland/MI_Layout_v7/MIST_StreetProps 아래에 놓음.
// 좌표 = 매직아일랜드 모듈 좌표(x 동, z 북), 섬 바닥 = 로컬 y -6 (MIFA 와 같음). 다시 누르면 지우고 새로 놓음. 씬 저장은 직접.
public static class MagicIslandStreetSetup
{
    const string Dir = "Assets/Maps/LotteWorld/Rides/MIST";
    const string RootName = "MIST_StreetProps";
    static readonly string[] NoCollider = { "Shrub", "Twigs", "Flags", "Canopy", "Goods", "Chairs", "Awn", "Ribs", "Seat", "Fallen", "Butts", "Puddle", "In", "Rope", "Shade" };

    [System.Serializable] class Item { public string kind, var, note; public float x, z, yaw, ax, az, bx, bz; }
    [System.Serializable] class Fol { public string var, prefab; public float x, y, z, s, yaw; }
    [System.Serializable] class FolPlan { public Fol[] items; }
    const string FoliageDir = "Assets/Maps/LotteWorld/Foliage/Prefabs";
    [System.Serializable] class Plan { public int db_version; public Item[] items; }

    static Transform LayoutParent()
    {
        var mi = GameObject.Find("MagicIsland");
        if (mi == null) { Debug.LogError("[MIST] 씬에 MagicIsland 루트가 없음 — 매직아일랜드 씬을 열고 다시 누르세요"); return null; }
        return mi.transform.Find("MI_Layout_v7") ?? mi.transform;
    }

    [MenuItem("Tools/LotteWorld/Magic Island/Place Street Props (11-29)")]
    public static void Place()
    {
        var parentT = LayoutParent(); if (parentT == null) return;
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/MIST.fbx");
        var json = AssetDatabase.LoadAssetAtPath<TextAsset>($"{Dir}/MIST_fill.json");
        if (fbx == null || json == null) { Debug.LogError($"[MIST] {Dir}/MIST.fbx 또는 MIST_fill.json 없음"); return; }
        var plan = JsonUtility.FromJson<Plan>(json.text);
        var prefabs = BuildPrefabs(fbx, parentT);
        if (prefabs.Count == 0) { Debug.LogError("[MIST] FBX 안에서 변형(MIST_*)을 못 찾음"); return; }

        var old = parentT.Find(RootName); if (old) Undo.DestroyObjectImmediate(old.gameObject);
        var root = new GameObject(RootName); Undo.RegisterCreatedObjectUndo(root, "Place street props");
        root.transform.SetParent(parentT, false); root.isStatic = true;
        var groups = new Dictionary<string, Transform>();
        int n = 0, snapped = 0; var missing = new HashSet<string>();
        foreach (var it in plan.items)
        {
            if (!prefabs.TryGetValue(it.var, out var pf)) { missing.Add(it.var); continue; }
            if (!groups.TryGetValue(it.kind, out var g))
            {
                g = new GameObject(it.kind).transform; g.SetParent(root.transform, false); g.gameObject.isStatic = true; groups[it.kind] = g;
            }
            Vector3 lp; Quaternion lr; Vector3 ls = Vector3.one;
            if (it.kind == "bunting")
            {
                var a = new Vector2(it.ax, it.az); var b = new Vector2(it.bx, it.bz); var d = b - a;
                lp = new Vector3((a.x + b.x) / 2, -6f, (a.y + b.y) / 2);
                lr = Quaternion.Euler(0, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg, 0); ls = new Vector3(d.magnitude / 8f, 1, 1);
            }
            else { lp = new Vector3(it.x, -6f, it.z); lr = Quaternion.Euler(0, it.yaw, 0); }
            // 땅 높이 맞추기: 섬 바닥 근처(-7 ~ -4.5)에 닿는 콜라이더가 있으면 그 높이
            var wp = parentT.TransformPoint(new Vector3(lp.x, 0f, lp.z));
            float best = float.NegativeInfinity;
            foreach (var h in Physics.RaycastAll(wp, -parentT.up, 12f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(root.transform)) continue;
                float ly = parentT.InverseTransformPoint(h.point).y;
                if (ly > -7f && ly < -4.5f && ly > best) best = ly;
            }
            if (!float.IsNegativeInfinity(best)) { lp.y = best; snapped++; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, g);
            go.transform.localPosition = lp; go.transform.localRotation = lr; go.transform.localScale = ls;
            go.name = $"{it.var}_{n:000}"; n++;
        }
        Debug.Log($"[MIST] 야외 소품 {n}개 놓음 (땅 높이 맞춘 것 {snapped}개), 변형 {prefabs.Count}개 프리팹. " +
                  (missing.Count > 0 ? "못 찾은 변형: " + string.Join(", ", missing) : "") + " 씬 저장은 직접 해 주세요.");
    }

    [MenuItem("Tools/LotteWorld/Magic Island/Remove Street Props (11-29)")]
    public static void Remove()
    {
        var parentT = LayoutParent(); if (parentT == null) return;
        var old = parentT.Find(RootName); if (old) { Undo.DestroyObjectImmediate(old.gameObject); Debug.Log("[MIST] 야외 소품 지움"); }
    }

    // FBX 안 변형(빈 오브젝트 MIST_<변형>)마다 프리팹: 원점 = 변형 원점, 축 = 레이아웃 로컬(x 동, y 위, z 북)
    static Dictionary<string, GameObject> BuildPrefabs(GameObject fbx, Transform parentT)
    {
        var res = new Dictionary<string, GameObject>();
        string pdir = Dir + "/Prefabs"; if (!AssetDatabase.IsValidFolder(pdir)) AssetDatabase.CreateFolder(Dir, "Prefabs");
        var tmp = (GameObject)PrefabUtility.InstantiatePrefab(fbx, parentT);
        // MIFA 와 같은 루트 회전 처리
        if (Mathf.Abs(Mathf.DeltaAngle(tmp.transform.localEulerAngles.x, 0f)) < 1f) tmp.transform.localRotation = Quaternion.Euler(90f, 0f, 0f) * tmp.transform.localRotation;
        var fj = AssetDatabase.LoadAssetAtPath<TextAsset>($"{Dir}/MIST_foliage.json");
        var fol = fj != null ? JsonUtility.FromJson<FolPlan>(fj.text).items : new Fol[0];
        var vars = tmp.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("MIST_") && t.GetComponent<MeshFilter>() == null && t.GetComponentInChildren<MeshFilter>(true) != null && t.parent != null && !t.parent.name.StartsWith("MIST_")).ToList();
        foreach (var v in vars)
        {
            string vn = v.name.Substring(5);
            var wrap = new GameObject("MIST_" + vn); wrap.transform.SetParent(parentT, false);
            var c = Object.Instantiate(v.gameObject, wrap.transform, true);
            c.transform.position = wrap.transform.position;     // 변형 원점 = 프리팹 원점 (회전은 월드 그대로 = 축 변환 포함)
            c.name = "Model";
            var rends = c.GetComponentsInChildren<Renderer>(true);
            foreach (var mf in c.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && !NoCollider.Any(k => mf.name.Contains("_" + k)))
                    mf.gameObject.AddComponent<MeshCollider>().convex = false;
            var lod = wrap.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(vn.StartsWith("Bunting") ? 0.006f : 0.012f, rends) }); lod.RecalculateBounds();
            // 화단 잎: 어드벤처와 같은 Foliage 프리팹(잎 카드)을 얹음. 블렌더 (x, y 북, z 위) → 로컬 (x, z, y)
            foreach (var f in fol.Where(q => q.var == vn))
            {
                var fp = AssetDatabase.LoadAssetAtPath<GameObject>($"{FoliageDir}/{f.prefab}.prefab");
                if (fp == null) { Debug.LogWarning("[MIST] Foliage 프리팹 없음: " + f.prefab); continue; }
                var fi = (GameObject)PrefabUtility.InstantiatePrefab(fp, wrap.transform);
                fi.transform.localPosition = new Vector3(f.x, f.z, f.y);
                fi.transform.localRotation = Quaternion.Euler(0f, f.yaw, 0f) * fp.transform.localRotation;
                fi.transform.localScale = fp.transform.localScale * f.s;
            }
            foreach (var t in wrap.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
            string path = $"{pdir}/MIST_{vn}.prefab";
            res[vn] = PrefabUtility.SaveAsPrefabAsset(wrap, path);
            Object.DestroyImmediate(wrap);
        }
        Object.DestroyImmediate(tmp);
        AssetDatabase.SaveAssets();
        return res;
    }
}
#endif
