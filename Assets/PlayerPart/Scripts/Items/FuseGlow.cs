using UnityEngine;

namespace OutOfService
{
    /// <summary>퓨즈 유리관의 발광과 주변을 비추는 빛을 같은 박자로 밝혔다 줄임 (어두운 곳에서 눈에 띄게).</summary>
    public class FuseGlow : MonoBehaviour
    {
        public Renderer glass;
        public Light glow;
        [Tooltip("유리관이 내는 빛 색")] public Color glowColor = new Color(1f, 0.5f, 0.1f);
        [Tooltip("유리관 발광 세기 (가장 어두울 때 / 가장 밝을 때)")] public float glowMin = 4f, glowMax = 9f;
        [Tooltip("밝아졌다 어두워지는 빠르기 (초당 횟수)")] public float pulseRate = 0.6f;
        [Tooltip("주변을 비추는 빛 세기 (가장 밝을 때)")] public float lightIntensity = 5f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _block;
        private float _phase;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _phase = Random.value * 10f; // 퓨즈마다 박자가 조금씩 다르게
        }

        private void LateUpdate()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin((Time.time + _phase) * pulseRate * 2f * Mathf.PI);
            if (glass != null)
            {
                if (_block == null) _block = new MaterialPropertyBlock();
                glass.GetPropertyBlock(_block);
                _block.SetColor(EmissionId, glowColor * Mathf.Lerp(glowMin, glowMax, pulse));
                glass.SetPropertyBlock(_block);
            }
            if (glow != null) glow.intensity = lightIntensity * Mathf.Lerp(0.6f, 1f, pulse);
        }
    }
}
