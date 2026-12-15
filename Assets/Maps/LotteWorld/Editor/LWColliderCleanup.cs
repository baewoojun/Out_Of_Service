// LWColliderCleanup.cs - 놀이공원 씬의 작은 장식물 충돌체 정리 (에디터)
// 메뉴: Tools > LotteWorld > 충돌체 > 작은 장식물 충돌체 미리 세어 보기
//       Tools > LotteWorld > 충돌체 > 작은 장식물 충돌체 떼기 (열린 씬)
//
// 실내관·매직월드에는 메시 충돌체가 2,800개쯤 있고 전부 원본 모양 그대로 충돌한다.
// 전구·나사·작은 장식처럼 가장 긴 쪽이 SmallSize(0.2 m) 보다 작은 물체는 걸려서 끼이기만 하고 막는 역할은 없으므로 충돌체를 뗀다.
//   - 떼는 대상: 트리거가 아닌 MeshCollider 중, 충돌체 경계의 가장 긴 변이 SmallSize 미만인 것
//   - 남기는 것: 스크립트(MonoBehaviour)·Rigidbody 가 자기나 부모에 달린 물체 (줍는 물건, 문, 놀이기구 등), 이름에 Blocker/Collider/Floor/Stair 가 든 것
//   - 삼각형이 아주 많은(2만 개 넘는) 충돌체는 떼지 않고 Console 에 이름만 적는다 → 상자 충돌체로 바꿀 후보
// Ctrl+Z 로 되돌릴 수 있음. 씬 저장은 직접.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LotteWorld.EditorTools
{
    public static class LWColliderCleanup
    {
        const float SmallSize = 0.2f;
        const int HeavyTriangles = 20000;
        static readonly string[] KeepNames = { "blocker", "collider", "floor", "stair", "ground", "wall" };

        [MenuItem("Tools/LotteWorld/충돌체/작은 장식물 충돌체 미리 세어 보기")]
        static void Preview() => Run(false);

        [MenuItem("Tools/LotteWorld/충돌체/작은 장식물 충돌체 떼기 (열린 씬)")]
        static void Apply() => Run(true);

        static void Run(bool apply)
        {
            var small = new List<MeshCollider>();
            var heavy = new StringBuilder();
            int total = 0, heavyCount = 0;
            foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mc.isTrigger || mc.sharedMesh == null) continue;
                total++;
                if (mc.sharedMesh.triangles.Length / 3 > HeavyTriangles && heavyCount++ < 40)
                    heavy.Append("\n  ").Append(Path(mc.transform)).Append("  (삼각형 ").Append(mc.sharedMesh.triangles.Length / 3).Append(")");
                if (Protected(mc)) continue;
                // 꺼진 물체는 bounds 가 비므로 메시 크기와 배율로 잰다
                Vector3 size = Vector3.Scale(mc.sharedMesh.bounds.size, Abs(mc.transform.lossyScale));
                if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < SmallSize) small.Add(mc);
            }

            if (apply && small.Count > 0)
            {
                Undo.SetCurrentGroupName("작은 장식물 충돌체 떼기");
                foreach (var mc in small)
                {
                    EditorSceneManager.MarkSceneDirty(mc.gameObject.scene);
                    Undo.DestroyObjectImmediate(mc);
                }
            }
            Debug.Log("[충돌체 정리] 메시 충돌체 " + total + "개 중 작은 장식물 " + small.Count + "개" + (apply ? "를 뗐습니다. 씬을 저장하세요 (Ctrl+Z 로 되돌리기)." : " (아직 떼지 않음)")
                + (heavyCount > 0 ? "\n삼각형이 많은 충돌체 " + heavyCount + "개 (상자 충돌체로 바꿀 후보):" + heavy : ""));
        }

        static bool Protected(MeshCollider mc)
        {
            for (Transform t = mc.transform; t != null; t = t.parent)
            {
                if (t.GetComponent<MonoBehaviour>() != null || t.GetComponent<Rigidbody>() != null) return true;
            }
            string n = mc.name.ToLowerInvariant();
            foreach (var k in KeepNames) if (n.Contains(k)) return true;
            return false;
        }

        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        static string Path(Transform t)
        {
            string s = t.name;
            for (int i = 0; i < 2 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }
    }
}
#endif
