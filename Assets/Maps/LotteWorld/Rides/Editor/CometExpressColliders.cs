// CometExpressColliders.cs — 혜성특급(매직아일랜드 MI38) 지하 계단·승강장에 충돌체를 씬에 직접 붙임
//   MI38.fbx 는 충돌체 없이 들어와서 계단·바닥이 보이기만 하고 밟히지 않았음 → 지하 출입구 구덩이로 못 내려감.
//   "MI38" 아래 고정 메시(MI38_Static_CE_*) 중 밟거나 막는 것에만 MeshCollider 를 붙인다 (씬의 프리팹 사본에 추가 컴포넌트로 저장).
//   열차·게이트·빛줄기·행성·외계인 같은 장식과 움직이는 것은 붙이지 않음 (나중에 탑승을 넣을 때 따로).
//   Map3_MagicIsland 가 열려 있고 아직 하나도 없으면 자동으로 한 번 붙임 → 씬 저장(Ctrl+S)은 직접.
//   메뉴: Tools > LotteWorld > Magic Island > 혜성특급 계단·승강장 충돌체 붙이기 / 떼기   (Undo 됨)
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LotteWorld.Rides.EditorTools
{
    [InitializeOnLoad]
    public static class CometExpressColliders
    {
        const string SceneName = "Map3_MagicIsland";
        const string RootName = "MI38";
        const string Prefix = "MI38_Static_CE_";
        const string Menu = "Tools/LotteWorld/Magic Island/";

        // 밟는 바닥·계단, 부딪히는 벽·천장·난간·기둥
        static readonly string[] Solid =
        {
            "FloorConcrete", "PlatformFloor", "StairCore", "GrateSteel", "Hazard", "EdgeYellow", "GateYellow",
            "WallSpace", "CeilSpace", "SpineNavy", "SupportGrey", "PanelBlack", "BoothGlass", "Chrome", "RailSteel",
        };

        static CometExpressColliders()
        {
            EditorApplication.delayCall += AutoAdd;
            EditorSceneManager.sceneOpened += (s, m) => AutoAdd();
        }

        static void AutoAdd()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var root = FindRoot(out _);
            if (root == null || HasAny(root)) return;
            Add();
        }

        [MenuItem(Menu + "혜성특급 계단·승강장 충돌체 붙이기", false, 60)]
        public static void Add()
        {
            var root = FindRoot(out var scene);
            if (root == null) { Debug.LogWarning("[혜성특급] " + SceneName + " 씬을 열어 두어야 함 (MI38 못 찾음)"); return; }
            int added = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!IsSolid(mf.name) || mf.sharedMesh == null || mf.GetComponent<Collider>() != null) continue;
                var mc = Undo.AddComponent<MeshCollider>(mf.gameObject);
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false;
                added++;
            }
            if (added > 0) EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[혜성특급] 계단·승강장 충돌체 {added}개 붙임 — 씬 저장(Ctrl+S) 필요", root);
        }

        [MenuItem(Menu + "혜성특급 계단·승강장 충돌체 떼기", false, 61)]
        public static void Remove()
        {
            var root = FindRoot(out var scene);
            if (root == null) return;
            int removed = 0;
            foreach (var mc in root.GetComponentsInChildren<MeshCollider>(true))
            {
                if (!IsSolid(mc.name)) continue;
                Undo.DestroyObjectImmediate(mc);
                removed++;
            }
            if (removed > 0) EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[혜성특급] 충돌체 {removed}개 뗌");
        }

        static bool HasAny(Transform root)
        {
            foreach (var mc in root.GetComponentsInChildren<MeshCollider>(true)) if (IsSolid(mc.name)) return true;
            return false;
        }

        static Transform FindRoot(out Scene scene)
        {
            scene = SceneManager.GetSceneByName(SceneName);
            if (!scene.IsValid() || !scene.isLoaded) return null;
            foreach (var go in scene.GetRootGameObjects())
            {
                var t = FindDeep(go.transform, RootName);
                if (t != null) return t;
            }
            return null;
        }

        static bool IsSolid(string name)
        {
            if (!name.StartsWith(Prefix)) return false;
            string part = name.Substring(Prefix.Length);
            foreach (var s in Solid) if (part == s) return true;
            return false;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = FindDeep(t.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }
    }
}
#endif
