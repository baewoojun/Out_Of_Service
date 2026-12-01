using UnityEngine;

namespace OutOfService.QA
{
    /// <summary>
    /// 고장 난 형광등처럼 깜빡이는 조명 (QA 테스트 방 연출용, 맵 담당이 가져다 써도 됨).
    /// 대부분 켜져 있다가 가끔 몇 번 연달아 깜빡이고, 꺼질 때 등기구 머티리얼도 어두운 것으로 바꾼다.
    /// </summary>
    public class FlickerLight : MonoBehaviour
    {
        public Light targetLight;
        public Renderer fixtureRenderer;
        public Material onMaterial;
        public Material offMaterial;
        [Tooltip("깜빡임 묶음 사이 평균 간격(초)")] public float averageInterval = 4f;
        [Tooltip("한 번에 깜빡이는 횟수 범위")] public Vector2Int burstCount = new Vector2Int(2, 6);

        private float _baseIntensity;
        private float _nextBurst;
        private int _remaining;
        private float _nextToggle;
        private bool _on = true;

        private void Awake()
        {
            if (targetLight == null) targetLight = GetComponentInChildren<Light>();
            if (targetLight != null) _baseIntensity = targetLight.intensity;
            _nextBurst = Time.time + Random.Range(0.5f, averageInterval);
        }

        private void Update()
        {
            if (_remaining <= 0)
            {
                if (Time.time >= _nextBurst)
                {
                    _remaining = Random.Range(burstCount.x, burstCount.y + 1) * 2;
                    _nextToggle = Time.time;
                }
                else return;
            }

            if (Time.time < _nextToggle) return;
            Set(!_on);
            _remaining--;
            _nextToggle = Time.time + Random.Range(0.03f, 0.18f);
            if (_remaining <= 0)
            {
                Set(true);
                _nextBurst = Time.time + Random.Range(averageInterval * 0.5f, averageInterval * 1.5f);
            }
        }

        private void Set(bool on)
        {
            _on = on;
            if (targetLight != null) targetLight.intensity = on ? _baseIntensity : _baseIntensity * 0.05f;
            if (fixtureRenderer != null && onMaterial != null && offMaterial != null)
                fixtureRenderer.sharedMaterial = on ? onMaterial : offMaterial;
        }
    }
}
