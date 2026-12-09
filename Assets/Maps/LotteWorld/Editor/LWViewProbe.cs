// LWViewProbe.cs — 임시 진단 도구 (끝나면 지움). 지금 화면에 무엇이 보이는지(오브젝트·재질·위치)를 Logs/view_probe.txt 에 적는다.
// 메뉴: Tools > LotteWorld > 화면 진단 (지금 보는 곳)
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LotteWorld.EditorTools
{
    public static class LWViewProbe
    {
        class Info { public char key; public string path, mat; public int count; public Bounds hits; public bool any; public float dMin = 1e9f, dMax; }

        [MenuItem("Tools/LotteWorld/화면 진단 (지금 보는 곳)", false, 901)]
        public static void Run()
        {
            Camera cam = Application.isPlaying && Camera.main != null ? Camera.main : (SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera : null);
            if (cam == null) { Debug.LogWarning("[화면 진단] 카메라를 찾지 못함"); return; }
            const int W = 56, H = 28; const float Far = 80f;
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            var list = new List<MeshRenderer>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                if (!GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
                if (r.bounds.SqrDistance(cam.transform.position) > Far * Far) continue;
                list.Add(r);
            }
            // 메시마다 꼭짓점을 한 번만 월드로 바꿔 둠
            var worldV = new List<Vector3[]>(); var tris = new List<int[]>();
            foreach (var r in list)
            {
                var m = r.GetComponent<MeshFilter>().sharedMesh;
                var v = m.vertices; var t = r.transform;
                for (int i = 0; i < v.Length; i++) v[i] = t.TransformPoint(v[i]);
                worldV.Add(v); tris.Add(m.triangles);
            }
            var infos = new Dictionary<int, Info>();
            string keys = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            var sb = new StringBuilder();
            sb.AppendLine("cam " + cam.transform.position.ToString("F2") + "  fwd " + cam.transform.forward.ToString("F2") + "  렌더러 " + list.Count + "개 검사");
            var rows = new StringBuilder();
            for (int y = H - 1; y >= 0; y--)
            {
                for (int x = 0; x < W; x++)
                {
                    Ray ray = cam.ViewportPointToRay(new Vector3((x + 0.5f) / W, (y + 0.5f) / H, 0f));
                    float best = Far; int bestI = -1;
                    for (int k = 0; k < list.Count; k++)
                    {
                        if (!list[k].bounds.IntersectRay(ray, out float bd) || bd > best) continue;
                        var v = worldV[k]; var t = tris[k];
                        for (int i = 0; i < t.Length; i += 3)
                        {
                            float d = Hit(ray, v[t[i]], v[t[i + 1]], v[t[i + 2]]);
                            if (d > 0.05f && d < best) { best = d; bestI = k; }
                        }
                    }
                    if (bestI < 0) { rows.Append('.'); continue; }
                    if (!infos.TryGetValue(bestI, out var info))
                    {
                        var r = list[bestI]; var m = r.sharedMaterial;
                        info = new Info { key = keys[Mathf.Min(infos.Count, keys.Length - 1)], path = PathOf(r.transform), mat = m == null ? "재질 없음" : m.name };
                        infos[bestI] = info;
                    }
                    Vector3 p = ray.GetPoint(best);
                    if (!info.any) { info.hits = new Bounds(p, Vector3.zero); info.any = true; } else info.hits.Encapsulate(p);
                    info.count++; info.dMin = Mathf.Min(info.dMin, best); info.dMax = Mathf.Max(info.dMax, best);
                    rows.Append(info.key);
                }
                rows.AppendLine();
            }
            sb.Append(rows);
            foreach (var kv in infos)
            {
                var i = kv.Value; Bounds b = i.hits;
                sb.AppendLine(i.key + "  x" + i.count + "  " + i.path + "  [" + i.mat + "]  거리 " + i.dMin.ToString("F1") + ".." + i.dMax.ToString("F1")
                    + "  보인 자리 x " + b.min.x.ToString("F1") + ".." + b.max.x.ToString("F1") + "  y " + b.min.y.ToString("F1") + ".." + b.max.y.ToString("F1") + "  z " + b.min.z.ToString("F1") + ".." + b.max.z.ToString("F1"));
            }
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/view_probe.txt", sb.ToString());
            Debug.Log("[화면 진단] Logs/view_probe.txt 에 적음");
        }

        // 광선과 삼각형 (앞면·뒷면 모두). 안 맞으면 -1
        static float Hit(Ray ray, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 e1 = b - a, e2 = c - a, pv = Vector3.Cross(ray.direction, e2);
            float det = Vector3.Dot(e1, pv);
            if (det > -1e-7f && det < 1e-7f) return -1f;
            float inv = 1f / det;
            Vector3 tv = ray.origin - a;
            float u = Vector3.Dot(tv, pv) * inv;
            if (u < 0f || u > 1f) return -1f;
            Vector3 qv = Vector3.Cross(tv, e1);
            float v = Vector3.Dot(ray.direction, qv) * inv;
            if (v < 0f || u + v > 1f) return -1f;
            return Vector3.Dot(e2, qv) * inv;
        }

        static string PathOf(Transform t)
        {
            string s = t.name;
            for (int i = 0; i < 3 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }
    }
}
#endif
