#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
public static class MIDebugWhere
{
    [MenuItem("Tools/LotteWorld/Magic Island/Debug Where (bridge vs rail)")]
    public static void Run()
    {
        Vector3 lamp = Vector3.zero; Transform lay = null;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name == "Br_LampLight_00") lamp = t.position;
            if (t.name == "MI_Layout_v7") lay = t;
        }
        Debug.Log("[WHERE2] lamp00 world=" + lamp.ToString("F2"));
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var m = mf.sharedMesh; if (m == null) continue;
            var r = mf.GetComponent<Renderer>();
            if (r == null) continue;
            // 등불에서 수평 6 m 안에 꼭짓점이 있고, 가늘고 검은 난간 같은 것만
            var b = r.bounds;
            if (b.SqrDistance(lamp) > 36f) continue;
            if (mf.name.StartsWith("MIBR_") || mf.name.StartsWith("Door_") || mf.name.StartsWith("Elevator") || mf.name.StartsWith("Escalator")) continue;
            int near = 0; var vs = m.vertices; var tr = mf.transform;
            for (int i = 0; i < vs.Length; i++) { var w = tr.TransformPoint(vs[i]); float dx = w.x - lamp.x, dz = w.z - lamp.z; if (dx * dx + dz * dz < 36f) near++; }
            if (near == 0) continue;
            string path = mf.name; var p = mf.transform.parent; while (p != null) { path = p.name + "/" + path; p = p.parent; }
            Debug.Log($"[WHERE2] {path} active={mf.gameObject.activeInHierarchy} mesh={m.name} asset={AssetDatabase.GetAssetPath(m)} verts={vs.Length} near6m={near} scene={mf.gameObject.scene.name}");
        }
        Debug.Log("[WHERE2] done");
    }
}
#endif
