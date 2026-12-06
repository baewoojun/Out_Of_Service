using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 숨찬 소리. 스태미나가 startBelow(30%) 아래로 내려가면 거친 숨소리가 들리기 시작하고,
    /// 낮아질수록 커지며, 탈진하면 더 가쁜 숨으로 바뀐다. 회복해서 30% 위로 올라가도 몇 초 동안 서서히 잦아든다.
    /// PlayerController 가 자동으로 붙임. 소리 파일이 비어 있으면 Resources/PlayerAudio/Breathing 의 기본 숨소리를 씀.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerBreathing : MonoBehaviour
    {
        [Tooltip("이 비율(0~1) 아래로 스태미나가 떨어지면 숨소리 시작")] [Range(0f, 1f)] public float startBelow = 0.3f;
        [Tooltip("숨소리 최대 크기")] [Range(0f, 1f)] public float maxVolume = 0.6f;
        [Tooltip("막 숨차기 시작할 때 크기 (최대 대비)")] [Range(0f, 1f)] public float startVolume = 0.35f;
        [Tooltip("다시 회복한 뒤 숨소리가 잦아드는 시간 (초)")] public float calmDownTime = 3f;
        public AudioClip heavyBreath;
        public AudioClip exhaustedBreath;

        private PlayerStamina _stamina;
        private PlayerDeath _death;
        private AudioSource _heavy, _exhausted;
        private float _level;      // 0~1 숨찬 정도
        private float _exhaustMix; // 0 = 거친 숨, 1 = 가쁜 숨

        private void Awake()
        {
            _stamina = GetComponent<PlayerStamina>();
            _death = GetComponent<PlayerDeath>();
            if (heavyBreath == null) heavyBreath = Resources.Load<AudioClip>("PlayerAudio/Breathing/breath_heavy");
            if (exhaustedBreath == null) exhaustedBreath = Resources.Load<AudioClip>("PlayerAudio/Breathing/breath_exhausted");
            _heavy = MakeSource(heavyBreath);
            _exhausted = MakeSource(exhaustedBreath);
        }

        private AudioSource MakeSource(AudioClip clip)
        {
            if (clip == null) return null;
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        private void Update()
        {
            if (_stamina == null || (_heavy == null && _exhausted == null)) return;
            float dt = Time.deltaTime;
            bool dead = _death != null && _death.IsDead;
            float n = _stamina.Normalized;

            // 목표 숨찬 정도: 30% → startVolume, 0% → 1
            float target = 0f;
            if (!dead && n < startBelow)
                target = Mathf.Lerp(startVolume, 1f, Mathf.InverseLerp(startBelow, 0f, n));
            // 올라갈 땐 빠르게, 가라앉을 땐 천천히 (달리다 멈춰도 한동안 헐떡임)
            float up = 1.5f, down = 1f / Mathf.Max(0.1f, calmDownTime);
            _level = Mathf.MoveTowards(_level, target, (target > _level ? up : down) * dt);
            if (dead) _level = Mathf.MoveTowards(_level, 0f, 3f * dt);

            bool exhausted = _stamina.IsExhausted || n < 0.08f;
            _exhaustMix = Mathf.MoveTowards(_exhaustMix, exhausted ? 1f : 0f, dt * (exhausted ? 2f : 0.4f));

            float vol = _level * maxVolume;
            Drive(_heavy, vol * (_exhausted != null ? 1f - _exhaustMix : 1f), Mathf.Lerp(0.95f, 1.08f, _level));
            Drive(_exhausted, vol * _exhaustMix, Mathf.Lerp(0.97f, 1.05f, _level));
        }

        private static void Drive(AudioSource src, float volume, float pitch)
        {
            if (src == null) return;
            src.volume = volume;
            src.pitch = pitch;
            if (volume > 0.001f)
            {
                if (!src.isPlaying)
                {
                    src.time = Random.Range(0f, src.clip.length * 0.9f); // 매번 같은 숨부터 시작하지 않게
                    src.Play();
                }
            }
            else if (src.isPlaying) src.Stop();
        }
    }
}
