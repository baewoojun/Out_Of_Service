using UnityEngine;

namespace OutOfService.QA
{
    /// <summary>
    /// QA 전용 더미 괴물 (진짜 괴물 AI 는 배우준 담당). 플레이어 파트 연동 테스트용:
    ///  - 두 지점 사이를 순찰
    ///  - NoiseEvents 소음이 들리면 그 위치로 잠깐 조사하러 감 (발소리/컵라면 소음 테스트)
    ///  - 숨지 않은 플레이어에게 닿으면 즉사 (체력 없음 — 무적·섭취취소 테스트)
    ///  - Monster 레이어에 두면 무전기 노이즈 테스트 가능
    /// </summary>
    public class DummyMonster : MonoBehaviour
    {
        public Transform pointA;
        public Transform pointB;
        public float speed = 1.5f;
        public float investigateSpeed = 2.5f;
        public float investigateTime = 4f;

        [Header("공격")]
        public float attackRange = 1.4f;
        public float attackCooldown = 1.5f;

        private bool _toB = true;
        private Vector3 _noisePos;
        private float _investigateUntil = -1f;
        private float _lastAttack = -99f;
        private Transform _player;
        private PlayerHiding _hiding;
        private IDamageable _damageable;

        public bool IsInvestigating { get { return Time.time < _investigateUntil; } }

        private void OnEnable() { NoiseEvents.OnNoise += OnNoise; }
        private void OnDisable() { NoiseEvents.OnNoise -= OnNoise; }

        private void Start()
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null)
            {
                _player = pc.transform;
                _hiding = pc.GetComponent<PlayerHiding>();
                _damageable = pc.GetComponent<IDamageable>();
            }
        }

        private void OnNoise(Vector3 pos, float radius, GameObject source)
        {
            if (source == gameObject) return;
            if (Vector3.Distance(transform.position, pos) > radius) return;
            _noisePos = pos;
            _investigateUntil = Time.time + investigateTime;
        }

        private void Update()
        {
            Vector3 target;
            float spd;
            if (IsInvestigating)
            {
                target = _noisePos;
                spd = investigateSpeed;
            }
            else
            {
                if (pointA == null || pointB == null) return;
                target = _toB ? pointB.position : pointA.position;
                spd = speed;
                if (Flat(transform.position - target).magnitude < 0.2f) _toB = !_toB;
            }

            Vector3 dir = Flat(target - transform.position);
            if (dir.magnitude > 0.1f)
            {
                transform.position += dir.normalized * spd * Time.deltaTime;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * Time.deltaTime);
            }

            TryAttack();
        }

        private void TryAttack()
        {
            if (_player == null || _damageable == null) return;
            if (_hiding != null && _hiding.IsHidden) return;
            if (Time.time - _lastAttack < attackCooldown) return;
            if (Flat(_player.position - transform.position).magnitude > attackRange) return;
            var death = _damageable as PlayerDeath;
            if (death != null && death.IsDead) return;
            _lastAttack = Time.time;
            _damageable.TakeDamage(1f, gameObject); // 체력 없음: 데미지 값과 상관없이 즉사
            if (death != null && death.IsDead) HudMessage.Show("더미 괴물에게 잡혔다!");
            else HudMessage.Show("더미 괴물에게 닿았다 (무적이라 무사)");
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
            if (pointA != null && pointB != null) Gizmos.DrawLine(pointA.position, pointB.position);
        }
    }
}
