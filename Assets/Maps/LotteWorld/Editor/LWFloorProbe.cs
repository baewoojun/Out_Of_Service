// LWFloorProbe.cs — 임시 진단 도구 (끝나면 지움). 지금 보고 있는 자리 둘레의 바닥 오브젝트와 높이를 Logs/floor_probe.txt 에 적는다.
// 메뉴: Tools > LotteWorld > 바닥 진단 (지금 보는 곳)
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LotteWorld.EditorTools
{
    public static class LWFloorProbe
    {
        [MenuItem("Tools/LotteWorld/바닥 진단 (지금 보는 곳)", false, 900)]
        public static void Run()
        {
            Camera cam = Application.isPlaying && Camera.main != null ? Camera.main : (SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera : null);
            if (cam == null) { Debug.LogWarning("[바닥 진단] 카메라를 찾지 못함"); return; }
            var sb = new StringBuilder();
            Vector3 p = cam.transform.position, f = cam.transform.forward; f.y = 0f; f.Normalize();
            Vector3 r = new Vector3(f.z, 0f, -f.x);
            sb.AppendLine("scene " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "  playing " + Application.isPlaying);
            sb.AppendLine("cam " + p.ToString("F2") + "  fwd " + f.ToString("F2"));
            Physics.SyncTransforms();

            // 앞쪽 16m x 좌우 8m 를 0.5m 간격으로: 위에서 아래로 쏴서 맞은 높이와 오브젝트
            sb.AppendLine("== 높이 (행 = 앞으로 0.5m씩, 열 = 왼쪽 -8m → 오른쪽 +8m, 값 = 카메라보다 낮은 정도 dm, .. = 안 맞음)");
            var names = new Dictionary<string, int>();
            for (float d = 0f; d <= 16f; d += 0.5f)
            {
                sb.Append(d.ToString("00.0") + " ");
                for (float s = -8f; s <= 8f; s += 0.5f)
                {
                    Vector3 o = p + f * d + r * s + Vector3.up * 1.5f;
                    if (Physics.Raycast(o, Vector3.down, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        int dm = Mathf.RoundToInt((p.y - hit.point.y) * 10f);
                        sb.Append(dm.ToString().PadLeft(4));
                        string n = PathOf(hit.collider.transform);
                        names.TryGetValue(n, out int k); names[n] = k + 1;
                    }
                    else sb.Append("  ..");
                }
                sb.AppendLine();
            }
            sb.AppendLine("== 맞은 충돌체");
            foreach (var kv in names) sb.AppendLine("  x" + kv.Value + "  " + kv.Key);

            // 둘레 20m 안, 카메라보다 낮은 데 걸친 렌더러 전부
            sb.AppendLine("== 둘레 렌더러 (카메라 아래 5m ~ 위 0.5m 에 걸친 것)");
            foreach (var rd in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                Bounds b = rd.bounds;
                Vector3 c = b.ClosestPoint(p + f * 6f);
                if ((new Vector2(c.x - p.x - f.x * 6f, c.z - p.z - f.z * 6f)).magnitude > 12f) continue;
                if (b.min.y > p.y + 0.5f || b.max.y < p.y - 5f) continue;
                var m = rd.sharedMaterial;
                string mat = m == null ? "재질 없음" : m.name + " / " + m.shader.name + " q" + m.renderQueue
                    + (m.HasProperty("_Surface") ? " surf" + m.GetFloat("_Surface") : "") + (m.HasProperty("_Cull") ? " cull" + m.GetFloat("_Cull") : "")
                    + (m.HasProperty("_BaseColor") ? " a" + m.GetColor("_BaseColor").a.ToString("F2") : "");
                sb.AppendLine("  " + (rd.enabled && rd.gameObject.activeInHierarchy ? "켜짐" : "꺼짐") + "  " + PathOf(rd.transform)
                    + "  x " + b.min.x.ToString("F1") + ".." + b.max.x.ToString("F1") + "  y " + (b.min.y - p.y).ToString("F2") + ".." + (b.max.y - p.y).ToString("F2")
                    + "  z " + b.min.z.ToString("F1") + ".." + b.max.z.ToString("F1") + "  [" + mat + "]" + (rd.GetComponent<Collider>() != null ? " 충돌체" : ""));
            }
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/floor_probe.txt", sb.ToString());
            Debug.Log("[바닥 진단] Logs/floor_probe.txt 에 적음");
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
