// LWFuseBob.cs — 퓨즈가 눈에 띄게 천천히 돌며 위아래로 떠 있고, 주황 유리관이 숨 쉬듯 빛남 (모양만, 줍기는 MarketInteractable Kind.Fuse)
//   지금은 실행 때 FuseModel 이 마트와 같은 카트리지 퓨즈로 바꿔 바닥에 눕히므로, 그 경우엔 이 스크립트가 스스로 꺼진다.
//   빛남: 유리관 재질의 발광(_EmissionColor)과 퓨즈에 달린 점광원을 같은 박자로 밝혔다 줄임.
//   재질 파일(LW_FuseGlass)은 건드리지 않고 실행 중에만 덮어씀 (MaterialPropertyBlock).
using System.Collections.Generic;
using UnityEngine;

namespace LotteWorld.Gameplay
{
    public class LWFuseBob : MonoBehaviour
    {
        public Transform visual;
        public float spinSpeed = 60f, bobHeight = 0.08f, bobSpeed = 2f;

        [Header("빛남")]
        [Tooltip("유리관이 내는 빛 색")] public Color glowColor = new Color(1f, 0.5f, 0.1f);
        [Tooltip("유리관 발광 세기 (가장 어두울 때 / 가장 밝을 때). 1 을 넘으면 주변으로 번져 보임(Bloom)")]
        public float glowMin = 4f, glowMax = 9f;
        [Tooltip("밝아졌다 어두워지는 빠르기 (초당 횟수)")] public float pulseRate = 0.6f;
        [Tooltip("주변을 비추는 빛 세기 (가장 밝을 때)")] public float lightIntensity = 4f;
        [Tooltip("주변을 비추는 빛이 닿는 거리 (m)")] public float lightRange = 6f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        Vector3 basePos;
        readonly List<Renderer> glass = new List<Renderer>();
        MaterialPropertyBlock block;
        Light glow;
        float phase;

        void Awake()
        {
            if (!visual) visual = transform;
            basePos = visual.localPosition;
            phase = Random.value * 10f;   // 퓨즈마다 박자가 조금씩 다르게

            // 빛나는 부분 = 발광이 켜진 재질을 쓰는 조각 (주황 유리관). 은색 캡은 그대로 둠
            foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                if (m != null && m.HasProperty(EmissionId) && m.IsKeywordEnabled("_EMISSION")) glass.Add(r);
            }
            block = new MaterialPropertyBlock();

            glow = visual.GetComponentInChildren<Light>(true);
            if (glow == null)
            {
                glow = new GameObject("Glow").AddComponent<Light>();
                glow.transform.SetParent(visual, false);
                glow.type = LightType.Point;
                glow.shadows = LightShadows.None;
            }
            glow.color = glowColor;
            glow.range = lightRange;
        }

        // 마트와 같은 카트리지 퓨즈 모양(FuseModel)으로 바뀌었으면 떠서 돌기·빛 조절은 그쪽이 맡으므로 끔
        // 씬을 불러올 때 바꾸는 것을 놓쳤어도 여기서 확실히 바꿈
        void Start()
        {
            if (!Converted())
            {
                visual.localPosition = basePos;   // 떠 있던 높이 말고 원래 자리 기준으로 만들게
                try { OutOfService.FuseModel.Convert(GetComponent<OutOfService.MarketInteractable>()); }
                catch (System.Exception e) { Debug.LogException(e, this); }
            }
            if (Converted()) { enabled = false; ResetGlass(); }
        }

        // 숨겨진 원통에 남은 발광 덮어쓰기를 지움
        void ResetGlass()
        {
            foreach (var r in glass) if (r != null) r.SetPropertyBlock(null);
        }
        bool Converted() { return transform.Find("Fuse Model") != null; }

        void Update()
        {
            if (Converted()) { enabled = false; return; }
            visual.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            visual.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        }

        // 등 관리(ParkLights)가 Update 에서 거리별 밝기를 정한 뒤에 덮어쓰도록 LateUpdate 에서 함
        void LateUpdate()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin((Time.time + phase) * pulseRate * 2f * Mathf.PI);
            Color emission = glowColor * Mathf.Lerp(glowMin, glowMax, pulse);
            for (int i = 0; i < glass.Count; i++)
            {
                if (glass[i] == null) continue;
                glass[i].GetPropertyBlock(block);
                block.SetColor(EmissionId, emission);
                glass[i].SetPropertyBlock(block);
            }
            if (glow != null) glow.intensity = lightIntensity * Mathf.Lerp(0.6f, 1f, pulse);
        }
    }
}
