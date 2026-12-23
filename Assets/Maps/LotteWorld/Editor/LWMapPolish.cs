// LWMapPolish.cs — 롯데월드 맵 다듬기를 한 번에 적용한다.
// 메뉴: Tools > LotteWorld > ★ 맵 다듬기 한 번에 적용 / 한 번에 되돌리기
//   두 맵 씬(Map3_LotteWorld, Map3_MagicIsland)을 알아서 열고 → 전부 적용 → 저장 → 원래 보던 씬으로 돌아온다. 다시 눌러도 된다.
//   1) 방 안으로 들어온 청록 바깥벽 가리기            LWRoomWallPanels
//   2) 해적선 주변 바위, 극장 화단 덤불 교체            LWPropRefresh
//   3) 매직아일랜드 바닥 타일 크기                       (재질 MI_Paving, MI_PavingDark)
//   4) 실내 잔디밭 4곳, 매직아일랜드 잔디 6곳            LWMapPolish.Lawn.cs  (루트 LotteWorld_LawnNew)
//   5) 건물 뒤 외벽을 따라 비어 있던 띠                  LWMapPolish.Strip.cs (루트 LotteWorld_WallStrip)
// 옛 잔디는 지우지 않고 끈다. 만든 메시·재질·그림은 Assets/Maps/LotteWorld/Lawn 에 있다.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using LotteWorld.Look;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = System.Random;

namespace LotteWorld.EditorTools
{
    public static partial class LWMapPolish
    {
        const string Dir = "Assets/Maps/LotteWorld/";
        const string ParkPath = Dir + "Map3_LotteWorld.unity", IslandPath = Dir + "Map3_MagicIsland.unity";
        const string LawnRoot = "LotteWorld_LawnNew", StripRoot = "LotteWorld_WallStrip", OutDir = Dir + "Lawn";

        [MenuItem("Tools/LotteWorld/★ 맵 다듬기 한 번에 적용", false, 0)]
        public static void ApplyAll() { Debug.Log(Run(true)); }

        [MenuItem("Tools/LotteWorld/★ 맵 다듬기 한 번에 되돌리기", false, 1)]
        public static void RevertAll() { Debug.Log(Run(false)); }

        public static string Run(bool apply)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "[맵 다듬기] 플레이를 멈추고 다시 눌러야 함";
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return "[맵 다듬기] 취소함";
            SceneSetup[] before = EditorSceneManager.GetSceneManagerSetup();
            string log = apply ? "[맵 다듬기] 적용" : "[맵 다듬기] 되돌림";
            try
            {
                Scene park = EditorSceneManager.OpenScene(ParkPath, OpenSceneMode.Single);
                RemoveRoot(park, LawnRoot); RemoveRoot(park, StripRoot);
                if (apply)
                {
                    LWRoomWallPanels.Build(); LWPropRefresh.Swap(); Paving(1.25f, 1f);
                    log += "\n  실내 잔디: " + Lawns(park, IsParkLawn, "Park", false);
                    log += "\n  외벽 띠: " + Strip(park);
                }
                else
                {
                    LWRoomWallPanels.Revert(); LWPropRefresh.Revert(); Paving(0.5f, 0.5f);
                    ShowOld(park, IsParkLawn);
                }
                EditorSceneManager.MarkSceneDirty(park);
                bool ok = EditorSceneManager.SaveScene(park);

                Scene isle = EditorSceneManager.OpenScene(IslandPath, OpenSceneMode.Single);
                RemoveRoot(isle, LawnRoot);
                if (apply) log += "\n  매직아일랜드 잔디: " + Lawns(isle, IsIsleLawn, "Isle", true);
                else ShowOld(isle, IsIsleLawn);
                EditorSceneManager.MarkSceneDirty(isle);
                ok &= EditorSceneManager.SaveScene(isle);
                AssetDatabase.SaveAssets();
                log += ok ? "\n  두 맵 씬 저장함" : "\n  ★ 씬 저장 실패";
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                if (before != null && before.Length > 0 && before.All(s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(before);
            }
            return log;
        }

        static bool IsParkLawn(MeshRenderer r) { return r.name.StartsWith("Deco_Lawn_") && !r.name.EndsWith("_New"); }
        // Lawn_00, Lawn_01 은 놀이기구(MI40)에 든 잔디판 밑에 깔려 안 보이므로, 그 위의 잔디판을 바꾼다
        static bool IsIsleLawn(MeshRenderer r) { return r.name == "MI40_Static_STX_Lawn" || r.name.StartsWith("Lawn_") && r.name != "Lawn_00" && r.name != "Lawn_01" && r.transform.parent != null && r.transform.parent.name == "03_Floors"; }

        static void RemoveRoot(Scene s, string name) { foreach (GameObject g in s.GetRootGameObjects()) if (g.name == name) Object.DestroyImmediate(g); }
        static GameObject MakeRoot(Scene s, string name) { var g = new GameObject(name); if (g.scene != s) SceneManager.MoveGameObjectToScene(g, s); return g; }
        static IEnumerable<MeshRenderer> Renderers(Scene s) { return s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>()); }
        static void SetOn(MeshRenderer r, bool on) { r.enabled = on; if (PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r); EditorUtility.SetDirty(r); }
        static void ShowOld(Scene s, System.Func<MeshRenderer, bool> pick) { foreach (MeshRenderer r in Renderers(s).Where(pick)) SetOn(r, true); }
        static float F(Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }
        static bool Skip(Renderer r) { return r.name.Contains("Litter") || r.name.Contains("Decal"); }

        static void Paving(float paving, float dark)
        {
            foreach (string n in new[] { "MI_Paving", "MI_PavingDark" })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(Dir + "MagicIsland/Materials/" + n + ".mat");
                if (m == null) continue;
                foreach (string p in m.GetTexturePropertyNames()) if (m.GetTexture(p) != null) m.SetTextureScale(p, Vector2.one * (n == "MI_Paving" ? paving : dark));
                EditorUtility.SetDirty(m);
            }
        }

        // 막힌 자리 표: 켜져 있는 겉모습 가운데 높이 lo~hi 에 걸친 삼각형이 덮는 20cm 칸을 표시한다
        // (충돌체는 실행 중에 붙는 것이 많아서 편집 중에는 믿을 수 없음)
        class Footprint
        {
            const float Cell = 0.2f;
            readonly HashSet<Vector2Int> on = new HashSet<Vector2Int>();
            static Vector2Int Key(float x, float z) { return new Vector2Int(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell)); }
            public void Mark(float x, float z) { on.Add(Key(x, z)); }
            public bool Hit(float x, float z) { return on.Contains(Key(x, z)); }
            public bool Near(float x, float z, float r)
            {
                for (float i = -r; i <= r + 0.01f; i += Cell) for (float j = -r; j <= r + 0.01f; j += Cell) if (Hit(x + i, z + j)) return true;
                return false;
            }
            public void Add(Renderer r, float lo, float hi, System.Func<Vector3, bool> want)
            {
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return;
                Mesh m = mf.sharedMesh; Vector3[] v = m.vertices; int[] t = m.triangles; Matrix4x4 l2w = r.localToWorldMatrix;
                for (int i = 0; i < v.Length; i++) v[i] = l2w.MultiplyPoint3x4(v[i]);
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                    if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < lo || Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > hi) continue;
                    float size = Mathf.Max((b - a).magnitude, Mathf.Max((c - a).magnitude, (c - b).magnitude));
                    if (size < 4f && !want(a)) continue;
                    int n = Mathf.Clamp(Mathf.CeilToInt(size / (Cell * 0.9f)), 1, 900);
                    for (int p = 0; p <= n; p++) for (int q = 0; q <= n - p; q++)
                    {
                        Vector3 w = a + (b - a) * p / n + (c - a) * q / n;
                        if (w.y >= lo && w.y <= hi && (size < 4f || want(w))) Mark(w.x, w.z);
                    }
                }
            }
        }
    }
}
#endif
