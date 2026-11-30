using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 무전기 = 괴물 탐지기. 인벤토리에 있으면 항상 동작 (손에 들 필요 없음):
    ///  괴물이 detectRadius(20m) 안에 들어오면 지지직 잡음이 나기 시작하고, 가까울수록 커지고 거칠어진다.
    ///  maxNoiseDistance(4m) 안이면 최대.
    /// 괴물은 monsterMask 레이어(기본 "Monster")에 콜라이더가 있어야 탐지된다 (괴물 AI 담당과 맞출 것).
    /// staticSource 의 clip 이 비어 있으면 무전기 잡음을 코드로 만들어 씀 → 사운드 담당이 진짜 음원을 넣으면 그걸 사용.
    /// Player 오브젝트(또는 그 자식)에 붙인다.
    /// </summary>
    public class Radio : MonoBehaviour
    {
        public ItemData radioItem;

        [Header("괴물 감지")]
        [Tooltip("괴물 레이어 (괴물 AI 담당과 맞출 것)")] public LayerMask monsterMask;
        public float detectRadius = 20f;
        [Tooltip("이 거리 안이면 잡음 최대")] public float maxNoiseDistance = 4f;
        public float checkInterval = 0.2f;

        [Header("잡음 소리")]
        [Tooltip("loop 재생할 오디오 소스. 비우면 자동 생성")] public AudioSource staticSource;
        [Tooltip("최대 볼륨")] [Range(0f, 1f)] public float maxVolume = 0.8f;
        [Tooltip("무전기 전체 크기 (0~1). 시끄러우면 이것만 낮추면 됨. 가장 가까울 때 = maxVolume × 이 값")] [Range(0f, 1f)] public float loudness = 0.25f;
        [Tooltip("괴물이 감지 범위 끝에 있을 때 볼륨 — 처음 잡히는 순간도 들리게")] [Range(0f, 1f)] public float minAudibleVolume = 0.08f;
        [Tooltip("거리 → 볼륨 곡선. 1 = 거리에 정비례, 클수록 멀 땐 조용하다가 가까워질수록 확 커짐")] [Range(0.5f, 3f)] public float volumeCurve = 1.5f;
        [Tooltip("잡음이 끊겼다 이어졌다 하는 정도 (0 = 일정). 멀 때 가장 크고 가까울수록 줄어 거리감이 묻히지 않음")] [Range(0f, 1f)] public float flutter = 0.3f;

        /// <summary>0~1 잡음 강도 (HUD 에 무전기 아이콘 흔들기 등)</summary>
        public float NoiseLevel { get; private set; }
        /// <summary>감지된 가장 가까운 괴물까지 거리 (없으면 무한대)</summary>
        public float NearestMonsterDistance { get; private set; }

        public bool HasRadio
        {
            get { return radioItem == null || (_inventory != null && _inventory.Has(radioItem)); }
        }

        private PlayerInventory _inventory;
        private float _timer;
        private float _smoothed;
        private readonly Collider[] _hits = new Collider[16];
        private static AudioClip _generated;

        private void Awake()
        {
            _inventory = GetComponentInParent<PlayerInventory>();
            NearestMonsterDistance = float.PositiveInfinity;
            // 인스펙터에서 레이어를 안 골랐으면 "Monster" 레이어를 자동 사용 (괴물 AI 쪽 프리팹과 맞추기 쉽게)
            if (monsterMask.value == 0)
            {
                monsterMask = LayerMask.GetMask("Monster");
                if (monsterMask.value == 0)
                    Debug.LogWarning("[Radio] Monster 레이어가 없어 괴물을 감지할 수 없습니다. Tags and Layers 에 Monster 레이어를 추가하세요.", this);
            }
            if (staticSource == null)
            {
                staticSource = gameObject.AddComponent<AudioSource>();
                staticSource.playOnAwake = false;
            }
            staticSource.loop = true;
            staticSource.spatialBlend = 0f; // 주머니 속 무전기: 귀 바로 옆에서 들림
            staticSource.volume = 0f;
            if (staticSource.clip == null) staticSource.clip = StaticClip();
        }

        private void Update()
        {
            if (!HasRadio)
            {
                NoiseLevel = 0f;
                NearestMonsterDistance = float.PositiveInfinity;
            }
            else
            {
                _timer -= Time.deltaTime;
                if (_timer <= 0f)
                {
                    _timer = checkInterval;
                    NoiseLevel = ComputeNoiseLevel();
                }
            }

            // 갑자기 튀지 않게 부드럽게, 멀어질 땐 조금 더 천천히 잦아듦
            float rate = NoiseLevel > _smoothed ? 3f : 1.5f;
            _smoothed = Mathf.MoveTowards(_smoothed, NoiseLevel, Time.deltaTime * rate);
            UpdateAudio();
        }

        private void UpdateAudio()
        {
            if (staticSource == null || staticSource.clip == null) return;
            if (_smoothed <= 0.001f)
            {
                staticSource.volume = 0f;
                if (staticSource.isPlaying) staticSource.Stop();
                return;
            }
            if (!staticSource.isPlaying)
            {
                staticSource.time = Random.Range(0f, staticSource.clip.length * 0.9f); // 매번 같은 지점부터 시작하지 않게
                staticSource.Play();
            }
            // 볼륨: 처음 잡힐 때도 들리게 최소값부터 + 무전 신호처럼 일렁임 (가까울수록 빨리 일렁임)
            float loudest = maxVolume * loudness;
            float floor = Mathf.Min(minAudibleVolume, loudest * 0.25f); // 처음 잡힐 때도 들리되, 전체 크기에 맞춰 같이 작아짐
            float baseVol = Mathf.Lerp(floor, loudest, Mathf.Pow(_smoothed, volumeCurve));
            // 일렁임: 멀 땐 신호가 약해 끊기듯, 가까울수록 줄여서 "가까워질수록 커진다"가 확실히 들리게
            float flutterAmt = flutter * Mathf.Lerp(1f, 0.35f, _smoothed);
            float n = Mathf.PerlinNoise(Time.time * Mathf.Lerp(2f, 9f, _smoothed), 0.37f);
            float wobble = 1f - flutterAmt + flutterAmt * 2f * n;
            staticSource.volume = Mathf.Clamp01(baseVol * wobble);
            // 가까울수록 살짝 높고 거친 소리
            staticSource.pitch = Mathf.Lerp(0.92f, 1.12f, _smoothed);
        }

        private float ComputeNoiseLevel()
        {
            int n = Physics.OverlapSphereNonAlloc(transform.position, detectRadius, _hits, monsterMask, QueryTriggerInteraction.Collide);
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = _hits[i].ClosestPoint(transform.position);
                float d = Vector3.Distance(transform.position, p);
                if (d < nearest) nearest = d;
            }
            NearestMonsterDistance = nearest;
            if (float.IsInfinity(nearest)) return 0f;
            return 1f - Mathf.InverseLerp(maxNoiseDistance, detectRadius, nearest);
        }

        /// <summary>
        /// 무전기 잡음 (3초 반복): 대역을 좁힌 백색 소음 + 쉬익거리는 고음 + 탁탁 튀는 소리 + 낮은 웅웅거림.
        /// 반복 경계가 티 나지 않게 앞뒤를 교차 페이드.
        /// </summary>
        public static AudioClip StaticClip()
        {
            if (_generated != null) return _generated;
            float[] data = StaticSamples(44100);
            _generated = AudioClip.Create("RadioStatic", data.Length, 1, 44100, false);
            _generated.SetData(data, 0);
            return _generated;
        }

        /// <summary>잡음 파형 (모노, -1~1). 테스트에서 WAV 로 저장해 들어볼 수 있게 공개</summary>
        public static float[] StaticSamples(int rate)
        {
            const float seconds = 3f;
            int len = (int)(rate * seconds);
            int fade = rate / 5;
            var raw = new float[len + fade];
            var rnd = new System.Random(2310);
            float lp = 0f, lp2 = 0f, hpPrev = 0f, hpOut = 0f, crackle = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
                // 무전기 스피커 대역 (대략 300Hz~3kHz): 저역 통과 2번 + 고역 통과
                lp += 0.35f * (white - lp);
                lp2 += 0.5f * (lp - lp2);
                hpOut = 0.96f * (hpOut + lp2 - hpPrev);
                hpPrev = lp2;
                float hiss = white * 0.12f;
                // 탁탁 튀는 소리: 가끔 짧게 터지고 빨리 사라짐
                if (rnd.NextDouble() < 0.0009) crackle = (float)(rnd.NextDouble() * 0.9 + 0.4);
                crackle *= 0.985f;
                float t = i / (float)rate;
                float hum = Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.04f;
                // 신호가 들쑥날쑥한 느낌 (느린 진폭 변화)
                float amp = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.7f * t) * Mathf.Sin(2f * Mathf.PI * 2.3f * t);
                raw[i] = (hpOut * 1.6f + hiss + crackle * white * 0.6f + hum) * amp;
            }
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float v = raw[i];
                if (i < fade) { float k = i / (float)fade; v = v * k + raw[len + i] * (1f - k); }
                data[i] = Mathf.Clamp(v * 0.72f, -1f, 1f); // 탁 튀는 순간에도 찢어지지 않게
            }
            return data;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, detectRadius);
            Gizmos.color = new Color(1f, 0.2f, 0f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, maxNoiseDistance);
        }
    }
}
