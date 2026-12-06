using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 숨찬 소리. 스태미나가 0% 가 되어 탈진하는 순간에만 가쁜 숨소리를 한 번 낸다.
    /// 다시 회복해서 탈진이 풀린 뒤 또 0% 가 되면 그때 다시 한 번 난다.
    /// PlayerController 가 자동으로 붙임. 소리 파일이 비어 있으면 Resources/PlayerAudio/Breathing 의 기본 숨소리를 씀.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerBreathing : MonoBehaviour
    {
        [Tooltip("숨소리 크기")] [Range(0f, 1f)] public float breathVolume = 0.3f;
        [HideInInspector] public float maxVolume = 0.6f; // 예전 값 (씬 호환용, 안 씀 → breathVolume 사용)
        public AudioClip exhaustedBreath;

        private PlayerStamina _stamina;
        private PlayerDeath _death;
        private AudioSource _source;
        private bool _wasExhausted;

        private void Awake()
        {
            _stamina = GetComponent<PlayerStamina>();
            _death = GetComponent<PlayerDeath>();
            if (exhaustedBreath == null) exhaustedBreath = Resources.Load<AudioClip>("PlayerAudio/Breathing/breath_exhausted");
            if (exhaustedBreath == null) exhaustedBreath = Resources.Load<AudioClip>("PlayerAudio/Breathing/breath_heavy");
            if (exhaustedBreath == null) return;
            _source = gameObject.AddComponent<AudioSource>();
            _source.clip = exhaustedBreath;
            _source.loop = false;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }

        private void Update()
        {
            if (_stamina == null || _source == null) return;
            bool dead = _death != null && _death.IsDead;
            if (dead) { if (_source.isPlaying) _source.Stop(); _wasExhausted = false; return; }

            bool exhausted = _stamina.IsExhausted;
            if (exhausted && !_wasExhausted)
            {
                _source.volume = breathVolume;
                _source.pitch = Random.Range(0.96f, 1.04f);
                _source.Play();
            }
            _wasExhausted = exhausted;
        }
    }
}
