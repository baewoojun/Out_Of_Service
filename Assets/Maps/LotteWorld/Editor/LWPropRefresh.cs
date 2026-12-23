// LWPropRefresh.cs — 놀이기구 FBX 안에 한 덩어리로 들어 있는 단순한 바위·덤불을, 이미 쓰고 있는 좋은 프리팹으로 바꾼다.
//   해적선(PirateShip_A07/Static_Rock): 무늬 없는 회색 언덕  → 스캔 바위(RocksScan/Prefabs)를 같은 자리에 묻어 놓음
//   극장(GardenStage/Static_Bush): 반들거리는 초록 알 모양   → 잎이 있는 덤불(Foliage/Prefabs/Bush_Green)
//   옛 메시는 지우지 않고 끈다. 덤불은 겉모습만 바꾸고 옛 충돌체를 그대로 쓴다. 새 것은 씬 루트 LotteWorld_PropRefresh 아래.
// 메뉴: Tools > LotteWorld > Look > 해적선 바위·극장 덤불 교체 / 되돌리기      (맵 씬만 열고 실행. 다시 눌러도 됨. 씬 저장은 직접)
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LotteWorld.Look
{
    public static class LWPropRefresh
    {
        const string RootName = "LotteWorld_PropRefresh";
        const string Dir = "Assets/Maps/LotteWorld/";
        static readonly string[] Rocks = { "Rock_Scan_C", "Rock_Scan_E", "Rock_Scan_C" };      // 회색(C)·갈색(E)만 (주황색 바위는 벽돌 바닥에서 튐)
        const float Floor = 0f;

        [MenuItem("Tools/LotteWorld/Look/해적선 바위·극장 덤불 교체")]
        public static void Swap()
        {
            Scene scene = SceneManager.GetSceneByName("Map3_LotteWorld");
            if (!scene.IsValid() || !scene.isLoaded) { Debug.LogWarning("[소품 교체] Map3_LotteWorld 씬을 열어 두어야 함"); return; }
            MeshRenderer rock = Find(scene, "PirateShip_A07", "Static_Rock"), bush = Find(scene, "GardenStage", "Static_Bush");
            if (rock == null || bush == null) { Debug.LogError("[소품 교체] 옛 바위나 덤불을 못 찾음 → 교체 안 함"); return; }
            Clear(scene);
            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            int nr = 0, nb = 0;
            foreach (Bounds b in Parts(rock))
                if (b.max.y > Floor + 0.12f) { PlaceRock(b, root.transform); nr++; }      // 바닥에 완전히 묻힌 것은 건너뜀
            foreach (Bounds b in Parts(bush)) { PlaceBush(b, root.transform); nb++; }
            Show(rock, false, true); Show(bush, false, false);
            Undo.RegisterCreatedObjectUndo(root, "바위·덤불 교체");
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[소품 교체] 바위 " + nr + "개, 덤불 " + nb + "개 (씬 저장은 직접)");
        }

        [MenuItem("Tools/LotteWorld/Look/해적선 바위·극장 덤불 교체 되돌리기")]
        public static void Revert()
        {
            Scene scene = SceneManager.GetSceneByName("Map3_LotteWorld");
            if (!scene.IsValid() || !scene.isLoaded) return;
            Clear(scene);
            MeshRenderer rock = Find(scene, "PirateShip_A07", "Static_Rock"), bush = Find(scene, "GardenStage", "Static_Bush");
            if (rock != null) Show(rock, true, true);
            if (bush != null) Show(bush, true, false);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void Clear(Scene scene)
        {
            foreach (GameObject g in scene.GetRootGameObjects()) if (g.name == RootName) Undo.DestroyObjectImmediate(g);
        }

        static MeshRenderer Find(Scene scene, string ride, string mesh)
        {
            foreach (GameObject g in scene.GetRootGameObjects())
                foreach (MeshRenderer r in g.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.name == mesh && r.transform.parent != null && r.transform.parent.parent != null && r.transform.parent.parent.name == ride) return r;
            return null;
        }

        static void Show(MeshRenderer r, bool on, bool withCollider)
        {
            Undo.RecordObject(r, "바위·덤불 교체"); r.enabled = on; PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            if (!withCollider) return;
            foreach (Collider c in r.GetComponents<Collider>()) { Undo.RecordObject(c, "바위·덤불 교체"); c.enabled = on; PrefabUtility.RecordPrefabInstancePropertyModifications(c); }
        }

        static int Hash(Vector3 p) { return Mathf.Abs(Mathf.RoundToInt(p.x * 7.3f) * 73856093 ^ Mathf.RoundToInt(p.z * 5.1f) * 19349663); }

        static void PlaceRock(Bounds old, Transform root)
        {
            int h = Hash(old.center); string name = Rocks[h % Rocks.Length];
            GameObject holder, inst; Bounds nb = Spawn(Dir + "RocksScan/Prefabs/" + name + ".prefab", name, root, out holder, out inst);
            float wide = (old.size.x + old.size.z) * 0.5f * 0.82f / ((nb.size.x + nb.size.z) * 0.5f);
            float seen = Mathf.Max(0.35f, (old.max.y - Floor) * 1.25f);                    // 바닥 위로 보이는 높이
            float tall = seen / 0.72f / nb.size.y;                                          // 아래 28% 는 바닥에 묻힘
            holder.transform.localScale = new Vector3(wide, tall, wide);
            holder.transform.rotation = Quaternion.Euler(0f, h % 360, 0f);
            holder.transform.position = new Vector3(old.center.x, Floor - 0.28f * nb.size.y * tall, old.center.z);
            Finish(holder);
        }

        static void PlaceBush(Bounds old, Transform root)
        {
            int h = Hash(old.center);
            GameObject holder, inst; Bounds nb = Spawn(Dir + "Foliage/Prefabs/Bush_Green.prefab", "Bush", root, out holder, out inst);
            float wide = (old.size.x + old.size.z) * 0.5f * 1.12f / ((nb.size.x + nb.size.z) * 0.5f);
            float tall = old.size.y * 1.1f / nb.size.y;
            holder.transform.localScale = new Vector3(wide, tall, wide);
            holder.transform.rotation = Quaternion.Euler(0f, h % 360, 0f);
            holder.transform.position = new Vector3(old.center.x, old.min.y, old.center.z);
            Finish(holder);
        }

        // 바닥 가운데가 원점인 껍데기 아래에 프리팹을 놓는다 (크기·회전은 껍데기에만 줘서 프리팹의 세우는 회전이 안 깨짐)
        static Bounds Spawn(string path, string name, Transform root, out GameObject holder, out GameObject inst)
        {
            holder = new GameObject(name);
            holder.transform.SetParent(root, false);
            inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), root.gameObject.scene);
            inst.transform.SetParent(holder.transform, true);
            inst.transform.position = Vector3.zero;
            Renderer[] rs = inst.GetComponentsInChildren<Renderer>(true);
            Bounds b = rs[0].bounds; foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            inst.transform.position = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            return b;
        }

        static void Finish(GameObject holder)
        {
            LODGroup lg = holder.GetComponentInChildren<LODGroup>(); if (lg != null) lg.RecalculateBounds();
        }

        // 한 메시 안에서 서로 떨어져 있는 조각마다 월드 크기를 구한다
        static List<Bounds> Parts(MeshRenderer r)
        {
            Mesh m = r.GetComponent<MeshFilter>().sharedMesh; Vector3[] v = m.vertices; int[] t = m.triangles; var par = new int[v.Length];
            var weld = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = r.transform.TransformPoint(v[i]); par[i] = i;
                Vector3Int k = Vector3Int.RoundToInt(v[i] * 200f); int j;
                if (weld.TryGetValue(k, out j)) par[i] = j; else weld[k] = i;
            }
            for (int i = 0; i < t.Length; i += 3) { par[Top(par, t[i])] = Top(par, t[i + 1]); par[Top(par, t[i + 1])] = Top(par, t[i + 2]); }
            var map = new Dictionary<int, Bounds>();
            for (int i = 0; i < v.Length; i++) { int k = Top(par, i); Bounds b; if (map.TryGetValue(k, out b)) b.Encapsulate(v[i]); else b = new Bounds(v[i], Vector3.zero); map[k] = b; }
            return new List<Bounds>(map.Values);
        }

        static int Top(int[] p, int i) { while (p[i] != i) { p[i] = p[p[i]]; i = p[i]; } return i; }
    }
}
#endif
