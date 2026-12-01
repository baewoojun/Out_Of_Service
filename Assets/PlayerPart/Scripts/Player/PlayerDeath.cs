using UnityEngine;
using UnityEngine.Events;

namespace OutOfService
{
    /// <summary>
    /// 플레이어 생사 (체력 없음): 괴물에게 한 번이라도 맞으면 바로 사망.
    /// 괴물 AI(배우준)는 지금처럼 IDamageable.TakeDamage 를 호출하면 된다 (데미지 값은 무시).
    /// 사망 시 onDied → UI 담당이 게임오버 화면을 연결. 누가 죽였는지는 Killer (사망 연출·도감용).
    /// </summary>
    public class PlayerDeath : MonoBehaviour, IDamageable
    {
        [Tooltip("무적 (QA·컷신용). 켜져 있으면 맞아도 죽지 않음")] public bool invulnerable;

        [Header("이벤트")]
        public UnityEvent onDied = new UnityEvent();
        [Tooltip("죽인 대상과 함께 (괴물별 사망 연출용)")] public UnityEvent<GameObject> onKilledBy = new UnityEvent<GameObject>();
        public UnityEvent onRespawned = new UnityEvent();

        public bool IsDead { get; private set; }
        /// <summary>마지막으로 플레이어를 죽인 대상 (없으면 null)</summary>
        public GameObject Killer { get; private set; }

        /// <summary>IDamageable: 어떤 공격이든 즉사</summary>
        public void TakeDamage(float amount, GameObject source)
        {
            Kill(source);
        }

        /// <summary>즉사 (함정·추락·컷신 등에서 직접 호출)</summary>
        public void Kill(GameObject source = null)
        {
            if (IsDead || invulnerable) return;
            IsDead = true;
            Killer = source;
            var controller = GetComponent<PlayerController>();
            if (controller != null) controller.enabled = false;
            onDied.Invoke();
            onKilledBy.Invoke(source);
        }

        /// <summary>부활 (체크포인트 재시작 등). 위치 이동은 PlayerController.Teleport 로 따로</summary>
        public void Respawn()
        {
            if (!IsDead) return;
            IsDead = false;
            Killer = null;
            var controller = GetComponent<PlayerController>();
            if (controller != null) controller.enabled = true;
            onRespawned.Invoke();
        }
    }
}
