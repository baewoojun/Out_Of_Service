// LWMapPolish.Strip.cs — 맵 다듬기 5) 건물 뒤 외벽을 따라 비어 있던 띠
//   벽을 따라가며 묶음(울타리 줄 / 나무 / 치워 둔 수레 / 버려진 쉼터)을 벽에 붙여 놓는다. 이미 있는 프리팹만 쓴다.
//   벽에서 3.2m 안쪽만 쓰고 그 앞 2.6m 가 비어 있는 곳에만 놓아서 걸어 다닐 길은 남는다.
//   퓨즈·숨는 곳·표지판처럼 게임에 쓰는 자리 곁에는 놓지 않는다.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using LotteWorld.Shell;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = System.Random;

namespace LotteWorld.EditorTools
{
    public static partial class LWMapPolish
    {
        const string Fol = "Foliage/Prefabs/", Prop = "Rides/Props/Prefabs/", Rock = "RocksScan/Prefabs/";
        static readonly int[] StripWalls = { 4, 5, 6, 7, 8, 9, 10, 14, 15, 16 };      // ShellSettings.Wall 번호

        class Line { public int w; public Vector2 a, b; }
        // s = 묶음 시작점에서 벽을 따라, d = 벽에서 안쪽으로 (m)
        class Item { public string path; public float s, d, yaw, scale; public Item(string p, float s, float d, float yaw, float scale = 1f) { path = p; this.s = s; this.d = d; this.yaw = yaw; this.scale = scale; } }

        static string Strip(Scene scene)
        {
            EditorUtility.DisplayProgressBar("맵 다듬기", "외벽 띠", 0.7f);
            Transform root = MakeRoot(scene, StripRoot).transform;
            List<Line> lines = StripWalls.Select(w => new Line { w = w, a = ShellSettings.Wall[w], b = ShellSettings.Wall[(w + 1) % ShellSettings.Wall.Length] }).ToList();
            System.Func<Vector3, bool> near = p => lines.Any(l => Dist(new Vector2(p.x, p.z), l.a, l.b) < 8f);
            var block = new Footprint();
            foreach (MeshRenderer r in Renderers(scene))
            {
                Bounds b = r.bounds;
                if (!r.enabled || r.transform.IsChildOf(root) || b.min.y > 2f || b.max.y < 0.16f || Skip(r) || !lines.Any(l => Touches(b, l.a, l.b, 8f))) continue;
                block.Add(r, 0.16f, 2f, near);
            }
            List<Vector2> keep = scene.GetRootGameObjects().Where(g => g.name == "LW_Gameplay" || g.name.StartsWith("HideSpots") || g.name.StartsWith("HideProps") || g.name.StartsWith("LW_WaySign"))
                .SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.parent != null && t.position.y < 3f && t.position.y > -1f)
                .Select(t => new Vector2(t.position.x, t.position.z)).Distinct().ToList();

            int groups = 0, items = 0;
            foreach (Line l in lines)
            {
                float len = (l.b - l.a).magnitude; Vector2 al = (l.b - l.a) / len, inw = new Vector2(-al.y, al.x); if (Vector2.Dot(inw, -l.a) < 0f) inw = -inw;
                var rnd = new Random(5100 + l.w * 37); int kind = rnd.Next(0, 4); float face = Mathf.Atan2(inw.x, inw.y) * Mathf.Rad2Deg;
                for (float s = 2.5f; s < len - 3f;)
                {
                    float wide; List<Item> set = Group(kind % 4, l.w >= 14, rnd, out wide);
                    if (s + wide > len - 2f) break;
                    bool ok = true;
                    for (float q = s - 0.4f; ok && q <= s + wide + 0.4f; q += 0.2f)
                        for (float d = 0.5f; ok && d <= 5.8f; d += 0.2f) { Vector2 p = l.a + al * q + inw * d; if (block.Hit(p.x, p.y)) ok = false; }
                    Vector2 mid = l.a + al * (s + wide / 2f) + inw * 2f;
                    if (ok && keep.Any(k => (k - mid).magnitude < wide / 2f + 3f)) ok = false;
                    if (!ok) { s += 1f; continue; }
                    var holder = new GameObject("Strip_" + l.w + "_" + Mathf.RoundToInt(s)); holder.transform.SetParent(root, false);
                    foreach (Item it in set) if (Put(holder.transform, it, l.a + al * (s + it.s), inw, face)) items++;
                    groups++; kind += 1 + rnd.Next(0, 2); s += wide + F(rnd, 2.5f, 6f);
                }
            }
            return "묶음 " + groups + "개, 물건 " + items + "개";
        }

        static List<Item> Group(int kind, bool pirate, Random r, out float wide)
        {
            var l = new List<Item>();
            string[] trees = pirate ? new[] { "Tree_Palm_A", "Tree_Palm_B" } : new[] { "Tree_Pine_A", "Tree_Pine_B", "Tree_Autumn_A", "Tree_Dead_A" };
            string bush = pirate || r.Next(0, 2) == 0 ? "Bush_Green" : "Bush_Autumn";
            if (kind == 0)
            {   // 울타리 줄
                int n = r.Next(2, 4); wide = n * 4.2f + 2f;
                for (int i = 0; i < n; i++) l.Add(new Item(Fol + "Hedge_4m", 2.1f + i * 4.2f, 1.15f, 0f));
                l.Add(new Item(Fol + bush, n * 4.2f + 1.1f, 1.4f, F(r, 0f, 360f), 0.75f));
            }
            else if (kind == 1)
            {   // 나무, 덤불, 바위
                wide = 7.5f;
                l.Add(new Item(Fol + trees[r.Next(0, trees.Length)], 3.4f, 2.1f, F(r, 0f, 360f), 0.85f));
                l.Add(new Item(Fol + bush, 1.3f, 1.4f, F(r, 0f, 360f), 0.8f));
                l.Add(new Item(Rock + (r.Next(0, 2) == 0 ? "Rock_Scan_C" : "Rock_Scan_E"), 6.2f, 1.4f, F(r, 0f, 360f), 0.4f));
            }
            else if (kind == 2)
            {   // 치워 둔 수레와 물건
                wide = 8f;
                l.Add(new Item(Prop + (r.Next(0, 3) == 0 ? "Prop_Cart_Balloons" : "Prop_Cart"), 2f, 1.6f, F(r, -12f, 12f)));
                l.Add(new Item(Prop + "Prop_Bin_Tipped", 4.4f, 1.2f, F(r, -40f, 40f)));
                l.Add(new Item(Prop + "Prop_Dining_ClothTopple", 6.5f, 1.8f, F(r, 0f, 360f)));
            }
            else
            {   // 버려진 쉼터
                wide = 7f;
                l.Add(new Item(Prop + "Prop_Bench", 2.6f, 1.2f, 0f));
                l.Add(new Item(Fol + "Pot_PlantDry", 0.9f, 1.2f, F(r, 0f, 360f), 0.9f));
                l.Add(new Item(Prop + "Prop_Bin", 4.3f, 1.1f, F(r, 0f, 360f)));
                l.Add(new Item(Fol + "Pot_Plant", 5.8f, 1.2f, F(r, 0f, 360f), 0.9f));
            }
            return l;
        }

        static bool Put(Transform parent, Item it, Vector2 foot, Vector2 inw, float face)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + it.path + ".prefab"); if (pf == null) { Debug.LogError("[맵 다듬기] 프리팹 없음: " + it.path); return false; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent.gameObject.scene); go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(0f, face + it.yaw, 0f) * pf.transform.rotation; go.transform.localScale = pf.transform.localScale * it.scale;
            Vector2 p = foot + inw * it.d; go.transform.position = new Vector3(p.x, 0f, p.y);
            if (!it.path.Contains("Tree_") && !it.path.Contains("Bush_"))
            {   // 바닥에 앉힌다 (바위는 조금 묻음). 나무·덤불은 뿌리가 원점이라 그대로
                Renderer[] rs = go.GetComponentsInChildren<Renderer>(); Bounds b = rs[0].bounds; foreach (Renderer r in rs) b.Encapsulate(r.bounds);
                go.transform.position += Vector3.up * ((it.path.StartsWith(Rock) ? -0.25f * b.size.y : 0.01f) - b.min.y);
            }
            LODGroup lg = go.GetComponentInChildren<LODGroup>(); if (lg != null) lg.RecalculateBounds();
            return true;
        }

        static float Dist(Vector2 p, Vector2 a, Vector2 b) { Vector2 d = b - a; return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude; }
        static bool Touches(Bounds b, Vector2 p, Vector2 q, float r)
        {
            int n = Mathf.CeilToInt((q - p).magnitude / 4f);
            for (int i = 0; i <= n; i++) { Vector2 c = Vector2.Lerp(p, q, i / (float)n); if (c.x > b.min.x - r && c.x < b.max.x + r && c.y > b.min.z - r && c.y < b.max.z + r) return true; }
            return false;
        }
    }
}
#endif
