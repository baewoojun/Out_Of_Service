// FaceFillLight.cs — 캐릭터 얼굴 앞에 작은 보조광(그림자 없음)을 달아, 위(정수리 쪽)에서 오는 빛 때문에
// 얼굴이 모자 챙·머리 그림자에 묻혀 시커멓게 보이는 것을 막는다.
//   - 머리 뼈(Head)를 따라다니고, 캐릭터 정면 쪽 offset 만큼 떨어진 곳에 있다.
//   - 범위가 짧아(기본 1.1m) 얼굴·상체만 살짝 밝히고 테이블·주변은 거의 건드리지 않는다.
//   - isMonster 가 true 가 되면 monsterIntensityFactor 까지 서서히 어두워진다 (괴물 모습은 어둡게 두어야 무섭다).
// 아줌마(AjummaSampler, MarketAjummaVisual)가 시작할 때 스스로 붙인다. 값은 인스펙터에서 조절.
using System;
using UnityEngine;

namespace OutOfService
{
    [DisallowMultipleComponent]
    public sealed class FaceFillLight : MonoBehaviour
    {
        [Tooltip("따라갈 머리 뼈 이름")] public string headBoneName = "Head";
        [Tooltip("사람 모습일 때 밝기")] public float intensity = 0.6f;
        [Tooltip("빛이 닿는 거리(m). 짧을수록 주변은 그대로")] public float range = 1.1f;
        public Color color = new Color(1f, 0.93f, 0.86f);
        [Tooltip("머리 뼈 기준 위치(m): x 오른쪽, y 위, z 캐릭터 정면")] public Vector3 offset = new Vector3(0f, -0.04f, 0.42f);
        [Tooltip("괴물이 되면 남길 밝기 비율")] [Range(0f, 1f)] public float monsterIntensityFactor = 1.6f;
        [Tooltip("괴물이 되면 빛이 닿는 거리 배율 (엎드려 기는 몸·팔다리까지 닿게)")] public float monsterRangeFactor = 2.4f;
        [Tooltip("사람 ↔ 괴물 밝기 전환 시간(초)")] public float fadeSeconds = 2f;

        /// <summary>괴물 모습인지 알려 주는 함수 (붙이는 쪽이 넣는다). 비어 있으면 사람 모습으로 본다.</summary>
        public Func<bool> isMonster;

        Light fill;
        Transform head;
        float factor = 1f;

        void Awake()
        {
            head = FindDeep(transform, headBoneName);
            var go = new GameObject("Face Fill Light");
            go.transform.SetParent(transform, false);
            fill = go.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.shadows = LightShadows.None;
            fill.color = color;
            fill.range = range;
            fill.intensity = intensity;
        }

        void OnEnable() { if (fill != null) fill.enabled = true; }
        void OnDisable() { if (fill != null) fill.enabled = false; }

        void LateUpdate()
        {
            if (fill == null) return;
            float scale = Mathf.Max(0.1f, transform.lossyScale.y);
            bool monster = isMonster != null && isMonster();
            float target = monster ? monsterIntensityFactor : 1f;
            factor = Mathf.MoveTowards(factor, target, Time.deltaTime / Mathf.Max(0.05f, fadeSeconds));

            Vector3 basePos = head != null ? head.position : transform.position + Vector3.up * (1.5f * scale);
            fill.transform.position = basePos + transform.rotation * (offset * scale);
            fill.range = range * scale * (monster ? Mathf.Lerp(1f, monsterRangeFactor, Mathf.InverseLerp(1f, monsterIntensityFactor, factor)) : 1f);
            fill.color = color;
            fill.intensity = intensity * factor;
            fill.enabled = factor > 0.01f && intensity > 0f;
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}
