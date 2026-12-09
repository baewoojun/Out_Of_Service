// LWPropColliders.cs — 롯데월드·매직아일랜드에서 걸어서 뚫고 지나가던 소품에 충돌체를 붙인다 (런타임, 씬 파일은 안 건드림)
//
// 씬이 열릴 때 이름으로 찾는다. 이미 막히는 충돌체가 하나라도 있으면 건드리지 않는다.
//   나무(Tree_*)       : 줄기 자리(피벗)에 세운 캡슐. 잎·가지는 그대로 통과 (가지에 걸려 멈추지 않게)
//   수레·화분·덤불·울타리·화단·벽 판넬 : 겉모습을 감싸는 상자 (오브젝트 자신의 축 기준이라 돌아가 있어도 맞음)
// 조명·현수막·액자·만국기·풍선 레일처럼 머리 위나 벽에 붙은 것은 넣지 않는다.
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LotteWorld.Gameplay
{
    public static class LWPropColliders
    {
        static readonly string[] BoxNames =
        {
            "Prop_Cart_Balloons", "Churros_HQ", "Pot_PlantDry", "Pot_Plant", "Bush_Green", "Bush_Autumn",
            "Hedge_4m", "FlowerBed", "Prop_Wainscot", "Prop_Wainscot_Low",
        };
        static readonly Regex Number = new Regex(@"(\s*\(\d+\)|_\d+)$");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!scene.name.StartsWith("Map3_")) return;
            var boxSet = new HashSet<string>(BoxNames);
            int boxes = 0, trunks = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    string baseName = Number.Replace(t.name, "");
                    bool tree = baseName.StartsWith("Tree_");
                    if (!tree && !boxSet.Contains(baseName)) continue;
                    if (t.parent != null && Number.Replace(t.parent.name, "") == baseName) continue;   // 같은 이름 프리팹 안쪽 자식
                    if (Blocks(t)) continue;
                    if (tree ? AddTrunk(t) : AddBox(t)) { if (tree) trunks++; else boxes++; }
                }
            if (boxes + trunks > 0) Debug.Log("[LWPropColliders] " + scene.name + ": 소품 상자 " + boxes + "개, 나무 줄기 " + trunks + "개에 충돌체를 붙임");
        }

        static bool Blocks(Transform t)
        {
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) if (!c.isTrigger) return true;
            return false;
        }

        // 겉모습(메시 범위의 모서리 8개)을 이 오브젝트 축 기준으로 감싸는 상자
        static bool AddBox(Transform t)
        {
            bool any = false; var b = new Bounds();
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var r = mf.GetComponent<Renderer>(); if (r == null || !r.enabled) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = t.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            if (!any || b.size.sqrMagnitude < 0.01f) return false;
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = b.center;
            box.size = new Vector3(Mathf.Max(b.size.x, 0.05f), Mathf.Max(b.size.y, 0.05f), Mathf.Max(b.size.z, 0.05f));
            return true;
        }

        // 나무 줄기: 피벗(밑동)에서 위로 4 m 캡슐. 굵기는 나무 크기에 맞춰 0.2~0.5 m
        static bool AddTrunk(Transform t)
        {
            var rends = t.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return false;
            var wb = rends[0].bounds; foreach (var r in rends) wb.Encapsulate(r.bounds);
            float radius = Mathf.Clamp(Mathf.Min(wb.size.x, wb.size.z) * 0.03f, 0.2f, 0.5f);
            var go = new GameObject("TrunkCollider");
            go.transform.SetParent(t, false);
            go.transform.position = new Vector3(t.position.x, Mathf.Max(t.position.y, wb.min.y), t.position.z);
            go.transform.rotation = Quaternion.identity;
            var s = t.lossyScale; go.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(s.x)), 1f / Mathf.Max(0.001f, Mathf.Abs(s.y)), 1f / Mathf.Max(0.001f, Mathf.Abs(s.z)));
            var cap = go.AddComponent<CapsuleCollider>();
            cap.direction = 1; cap.radius = radius; cap.height = 4f; cap.center = new Vector3(0f, 2f, 0f);
            go.layer = t.gameObject.layer;
            return true;
        }
    }
}
