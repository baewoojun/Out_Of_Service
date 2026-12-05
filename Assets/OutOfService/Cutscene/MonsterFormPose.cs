// MonsterFormPose.cs — 잡힘 컷신용 괴물 모델을 "괴물 모습"으로 고정한다.
//   - 시작할 때 Animator 의 bool 파라미터(예: Monster)를 켜서 괴물 동작 쪽으로 넘긴다.
//   - 동작(애니메이션)이 모양 변형(블렌드셰이프) 값을 덮어쓰므로, LateUpdate 에서 지정한 셰이프를 다시 넣는다.
// CaughtCutscene 은 컷신 모델의 스크립트를 모두 끄지만 이 컴포넌트만은 켜 둔다.
using UnityEngine;

namespace OutOfService
{
    public class MonsterFormPose : MonoBehaviour
    {
        [Tooltip("시작할 때 켤 Animator bool 파라미터 (비우면 건너뜀)")] public string animatorBool = "Monster";
        [Tooltip("모양 변형 이름 (예: Neck, Body, Mouth, Claws). 비우면 메시의 모든 셰이프")] public string[] blendShapes;
        [Range(0f, 100f)] public float weight = 100f;

        SkinnedMeshRenderer[] meshes;
        int[][] indices;

        void Start()
        {
            var anim = GetComponentInChildren<Animator>();
            if (anim != null && !string.IsNullOrEmpty(animatorBool) && HasBool(anim, animatorBool)) anim.SetBool(animatorBool, true);
            meshes = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            indices = BlendShapeIndices.Resolve(meshes, blendShapes);
        }

        void LateUpdate()
        {
            BlendShapeIndices.Apply(meshes, indices, weight);
        }

        static bool HasBool(Animator anim, string name)
        {
            foreach (var p in anim.parameters)
                if (p.type == AnimatorControllerParameterType.Bool && p.name == name) return true;
            return false;
        }
    }

    /// <summary>이름으로 고른 블렌드셰이프 번호를 메시마다 미리 찾아 두고, 한꺼번에 값을 넣는 도우미.</summary>
    public static class BlendShapeIndices
    {
        /// <summary>names 가 비어 있으면 메시의 모든 셰이프를 고른다. FBX 가 붙이는 "Mesh.Neck" 같은 접두사도 맞춰 본다.</summary>
        public static int[][] Resolve(SkinnedMeshRenderer[] meshes, string[] names)
        {
            if (meshes == null) return new int[0][];
            var result = new int[meshes.Length][];
            for (int m = 0; m < meshes.Length; m++)
            {
                Mesh mesh = meshes[m] != null ? meshes[m].sharedMesh : null;
                if (mesh == null) { result[m] = new int[0]; continue; }
                var list = new System.Collections.Generic.List<int>();
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    if (names == null || names.Length == 0 || Matches(mesh.GetBlendShapeName(i), names)) list.Add(i);
                }
                result[m] = list.ToArray();
            }
            return result;
        }

        public static void Apply(SkinnedMeshRenderer[] meshes, int[][] indices, float weight)
        {
            if (meshes == null || indices == null) return;
            for (int m = 0; m < meshes.Length && m < indices.Length; m++)
            {
                if (meshes[m] == null) continue;
                int[] idx = indices[m];
                for (int i = 0; i < idx.Length; i++) meshes[m].SetBlendShapeWeight(idx[i], weight);
            }
        }

        static bool Matches(string shapeName, string[] names)
        {
            int dot = shapeName.LastIndexOf('.');
            string shortName = dot >= 0 ? shapeName.Substring(dot + 1) : shapeName;
            foreach (string n in names)
                if (!string.IsNullOrEmpty(n) && (shortName == n || shapeName == n)) return true;
            return false;
        }
    }
}
