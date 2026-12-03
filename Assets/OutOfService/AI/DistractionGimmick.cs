using UnityEngine;

namespace OutOfService.AI
{
    /// <summary>
    /// 괴물의 시선을 돌리거나(유인) 쫓아내는(퇴치) 기믹 공용 컴포넌트.
    /// 던지는 물건, 라디오 미끼, 알람, 플래시뱅, 소화기 등 어떤 오브젝트에든 붙여서 바로 사용할 수 있다.
    /// 반복 사용할수록 MonsterLearningMemory가 학습해 후반부에는 효과가 줄어들고 끝내 통하지 않게 된다.
    /// </summary>
    public class DistractionGimmick : MonoBehaviour
    {
        [Header("기믹 분류 (학습 키)")]
        public TacticCategory category = TacticCategory.SoundDecoy;

        [Tooltip("같은 ID를 공유하는 기믹끼리 학습 기억을 공유 (예: ThrownBottle, RadioDecoy, Flare, FireExtinguisher)")]
        public string tacticId = "SoundDecoy";

        [Tooltip("true = 괴물을 쫓아내거나 경직시키는 퇴치 기믹 / false = 특정 지점으로 시선을 돌리는 유인 기믹")]
        public bool isRepel = false;

        [Header("효과 수치 (미학습 초반 기준)")]
        [Tooltip("괴물이 이 기믹에 반응하는 최대 반경(m)")]
        public float effectiveRadius = 18f;

        [Tooltip("초반(미학습) 기준 괴물이 유인되거나 물러나는 시간(초)")]
        public float baseDuration = 7f;

        [Tooltip("소음 버스(NoiseEvents)에도 함께 전파할지 여부")]
        public bool alsoEmitNoise = true;

        [Header("충돌 자동 발동 (던지는 물건용)")]
        public bool triggerOnCollision = false;
        public float minImpactSpeed = 1.4f;
        public float retriggerCooldown = 1.5f;

        private float _nextAllowedTime;
        private Vector3 _lastInstigatorPos;
        private bool _hasInstigator;

        /// <summary>
        /// 플레이어가 물건을 던지거나 기믹을 설치/작동할 때 호출해 발신자 위치를 기록한다.
        /// (괴물이 적응 2단계 이상이 되면 이 방향을 역추적한다.)
        /// </summary>
        public void SetInstigatorPosition(Vector3 position)
        {
            _lastInstigatorPos = position;
            _hasInstigator = true;
        }

        /// <summary>
        /// 기믹을 즉시 발동한다 (버튼, 애니메이션 이벤트, 상호작용 스크립트에서 호출).
        /// </summary>
        public void Trigger()
        {
            if (!_hasInstigator && MarketPlayer.Instance != null)
            {
                _lastInstigatorPos = MarketPlayer.Instance.transform.position;
                _hasInstigator = true;
            }
            TriggerAt(transform.position);
        }

        public void Trigger(Vector3 instigatorPosition)
        {
            _lastInstigatorPos = instigatorPosition;
            _hasInstigator = true;
            TriggerAt(transform.position);
        }

        public void TriggerAt(Vector3 worldPos)
        {
            if (Time.time < _nextAllowedTime) return;
            _nextAllowedTime = Time.time + retriggerCooldown;

            if (alsoEmitNoise && !isRepel)
            {
                NoiseEvents.Emit(worldPos, effectiveRadius, gameObject);
            }

            GimmickEvents.Emit(new GimmickStimulus
            {
                Position = worldPos,
                InstigatorPosition = _hasInstigator ? _lastInstigatorPos : worldPos,
                HasInstigatorPosition = _hasInstigator,
                EffectiveRadius = effectiveRadius,
                BaseDuration = baseDuration,
                Category = category,
                TacticId = string.IsNullOrWhiteSpace(tacticId) ? gameObject.name : tacticId,
                IsRepel = isRepel,
                Source = gameObject
            });
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!triggerOnCollision) return;
            if (collision.relativeVelocity.magnitude < minImpactSpeed) return;
            TriggerAt(transform.position);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = isRepel ? new Color(1f, 0.35f, 0.2f, 0.5f) : new Color(0.25f, 0.9f, 1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, effectiveRadius);
        }
    }
}
