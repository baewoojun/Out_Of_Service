using System.Collections.Generic;
using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 전신 모델(OutfitData.bodyPrefab)의 Animator 에 플레이어 상태를 넘겨 준다. Player 에 붙인다.
    /// FirstPersonBody 가 있으면 화면용·그림자용 몸 애니메이터 둘 다 같은 값으로 움직임.
    /// 파라미터 (Controller 에 없는 것은 무시):
    ///   Speed (Float)  수평 속도 m/s        MoveX / MoveY (Float)  몸 기준 좌우·앞뒤 속도 m/s
    ///   Crouch / Hidden / Grounded / Dead (Bool)
    ///   AirTime (Float)  공중에 뜬 시간
    ///   Use / Pickup / Interact / Jump (Trigger)  먹기·마시기 / 줍기 / 문·사물함 열기 / 점프
    /// 다른 팀원 스크립트에서 동작을 넣고 싶으면 PlayAction("Interact") 처럼 호출.
    /// </summary>
    public class PlayerBodyAnimator : MonoBehaviour
    {
        public float speedSmoothing = 10f;

        [Header("발 미끄러짐 방지 (거울·그림자 속 몸)")]
        [Tooltip("실제 이동 속도에 맞춰 걷기/달리기 재생 속도를 조절")] public bool matchFootSpeed = true;
        [Tooltip("블렌드 트리의 걷기·달리기·앉아 걷기 위치 (m/s) — PlayerCharacterSetup 과 같게")]
        public float walkBlendSpeed = 2.2f, runBlendSpeed = 5.5f, crouchBlendSpeed = 1.5f;
        [Tooltip("각 동작을 1배속으로 틀었을 때 발이 실제로 나아가는 속도 (m/s). 재생 속도 자동 맞춤 로그의 '원래 속도 × 배율'")]
        public float walkFootForward = 2.0f, walkFootBackward = 1.1f, walkFootSide = 2.15f;
        public float runFootForward = 3.4f, runFootBackward = 4.4f, runFootSide = 4.45f;
        public float crouchFootSpeed = 1.5f;
        [Tooltip("재생 속도 범위 (너무 느리거나 빠르면 어색함)")] public float minPlaySpeed = 0.5f, maxPlaySpeed = 2f;
        private float _playSpeed = 1f;

        private PlayerController _controller;
        private PlayerOutfit _outfit;
        private PlayerHiding _hiding;
        private PlayerDeath _death;
        private ItemUser _itemUser;
        private PlayerInventory _inventory;
        private GameObject _body;
        private readonly List<Animator> _animators = new List<Animator>();
        private readonly HashSet<int> _params = new HashSet<int>();
        private Vector3 _lastPos;
        private Vector3 _localVel;
        private float _speed;
        private float _idleTime, _nextFidget = 12f;

        private static readonly int SpeedH = Animator.StringToHash("Speed");
        private static readonly int MoveXH = Animator.StringToHash("MoveX");
        private static readonly int MoveYH = Animator.StringToHash("MoveY");
        private static readonly int CrouchH = Animator.StringToHash("Crouch");
        private static readonly int HiddenH = Animator.StringToHash("Hidden");
        private static readonly int GroundedH = Animator.StringToHash("Grounded");
        private static readonly int DeadH = Animator.StringToHash("Dead");
        private static readonly int AirTimeH = Animator.StringToHash("AirTime");

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _outfit = GetComponent<PlayerOutfit>();
            _hiding = GetComponent<PlayerHiding>();
            _death = GetComponent<PlayerDeath>();
            _itemUser = GetComponent<ItemUser>();
            _inventory = GetComponent<PlayerInventory>();
            _lastPos = transform.position;
        }

        private void OnEnable()
        {
            if (_itemUser != null) _itemUser.onUseStarted.AddListener(OnUse);
            if (_inventory != null) _inventory.onItemAdded.AddListener(OnPicked);
            if (_outfit != null) _outfit.onChangeStarted.AddListener(OnOutfitChange);
            if (_controller != null) _controller.Jumped += OnJumped;
        }

        private void OnDisable()
        {
            if (_itemUser != null) _itemUser.onUseStarted.RemoveListener(OnUse);
            if (_inventory != null) _inventory.onItemAdded.RemoveListener(OnPicked);
            if (_outfit != null) _outfit.onChangeStarted.RemoveListener(OnOutfitChange);
            if (_controller != null) _controller.Jumped -= OnJumped;
        }

        private void OnUse(ConsumableData _) { PlayAction("Use"); }
        private void OnPicked(ItemData _, int __) { PlayAction("Pickup"); }
        private void OnOutfitChange(OutfitData _) { PlayAction("Interact"); }
        private void OnJumped() { PlayAction("Jump"); }

        /// <summary>한 번 재생하는 동작 (Trigger 이름). 예: PlayAction("Interact")</summary>
        public void PlayAction(string trigger)
        {
            int h = Animator.StringToHash(trigger);
            if (!_params.Contains(h)) return;
            foreach (var a in _animators) if (a != null) a.SetTrigger(h);
        }

        private void Update()
        {
            if (_outfit == null) return;
            if (_outfit.BodyInstance != _body) BindBody(_outfit.BodyInstance);

            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            bool hidden = _hiding != null && _hiding.IsHidden;
            Vector3 delta = transform.position - _lastPos;
            _lastPos = transform.position;
            delta.y = 0f;
            Vector3 raw = hidden ? Vector3.zero : transform.InverseTransformDirection(delta) / dt; // 숨기 순간이동은 속도로 치지 않음
            if (raw.magnitude > 12f) raw = Vector3.zero; // 순간이동(텔레포트) 무시
            float k = 1f - Mathf.Exp(-speedSmoothing * dt);
            _localVel = Vector3.Lerp(_localVel, raw, k);
            _speed = new Vector2(_localVel.x, _localVel.z).magnitude;

            if (_animators.Count == 0) return;

            // 오래 가만히 서 있으면 가끔 두리번 (12~20초마다)
            bool still = _speed < 0.1f && _controller != null && _controller.State == MoveState.Idle && !hidden;
            _idleTime = still ? _idleTime + dt : 0f;
            if (_idleTime > _nextFidget)
            {
                _idleTime = 0f;
                _nextFidget = Random.Range(12f, 20f);
                PlayAction("Fidget");
            }
            bool crouch = _controller != null && _controller.State == MoveState.Crouch;
            bool grounded = _controller == null || _controller.IsGrounded;
            bool dead = _death != null && _death.IsDead;

            // ── 발 미끄러짐 방지 ──
            // 블렌드 트리에는 항상 "온전한" 걷기/달리기 동작이 나오도록 값을 주고 (대기 동작과 섞이면 발이 끌림),
            // 실제 이동 속도와 그 동작의 발 속도 비율로 재생 속도를 맞춘다 → 발이 바닥을 딛고 밀어내는 것처럼 보임
            Vector3 param = _localVel;
            float targetPlay = 1f;
            if (matchFootSpeed && grounded && !hidden && !dead && _speed > 0.02f)
            {
                Vector2 dir = new Vector2(_localVel.x, _localVel.z) / _speed;
                float refWalk = crouch ? crouchBlendSpeed : walkBlendSpeed;
                float p;
                float animSpeed;
                if (crouch)
                {
                    p = refWalk * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.35f, _speed));
                    animSpeed = DirSpeed(dir, crouchFootSpeed, crouchFootSpeed, crouchFootSpeed);
                }
                else if (_speed <= walkBlendSpeed)
                {
                    p = refWalk * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.35f, _speed));
                    animSpeed = DirSpeed(dir, walkFootForward, walkFootBackward, walkFootSide);
                }
                else
                {
                    p = _speed; // 걷기~달리기 사이는 블렌드 트리가 섞음
                    float t = Mathf.InverseLerp(walkBlendSpeed, runBlendSpeed, _speed);
                    animSpeed = Mathf.Lerp(DirSpeed(dir, walkFootForward, walkFootBackward, walkFootSide),
                                           DirSpeed(dir, runFootForward, runFootBackward, runFootSide), t);
                }
                param = new Vector3(dir.x * p, 0f, dir.y * p);
                // 출발 직후(대기와 섞이는 구간)는 원래 속도로, 온전한 걸음부터 발 속도에 맞춤
                float full = Mathf.InverseLerp(0.15f, 0.5f, _speed);
                targetPlay = Mathf.Lerp(1f, Mathf.Clamp(_speed / Mathf.Max(0.1f, animSpeed), minPlaySpeed, maxPlaySpeed), full);
            }
            _playSpeed = Mathf.Lerp(_playSpeed, targetPlay, k);

            foreach (var a in _animators)
            {
                if (a == null) continue;
                // 재생 속도는 이동 동작(Locomotion / Crouch)일 때만 — 먹기·줍기·점프 같은 동작은 원래 속도
                bool loco = IsLoco(a.GetCurrentAnimatorStateInfo(0))
                            && (!a.IsInTransition(0) || IsLoco(a.GetNextAnimatorStateInfo(0)));
                a.speed = loco ? _playSpeed : 1f;
                SetF(a, SpeedH, new Vector2(param.x, param.z).magnitude);
                SetF(a, MoveXH, param.x);
                SetF(a, MoveYH, param.z);
                SetB(a, CrouchH, crouch);
                SetB(a, HiddenH, hidden);
                SetB(a, GroundedH, grounded);
                SetB(a, DeadH, dead);
                SetF(a, AirTimeH, _controller != null ? _controller.AirTime : 0f);
            }
        }

        private static bool IsLoco(AnimatorStateInfo s) { return s.IsName("Locomotion") || s.IsName("Crouch"); }

        /// <summary>이동 방향(몸 기준 단위 벡터)에 따른 동작의 발 속도: 앞·뒤·옆 값을 방향 비율로 섞음</summary>
        private static float DirSpeed(Vector2 dir, float forward, float backward, float side)
        {
            float f = Mathf.Max(0f, dir.y), b = Mathf.Max(0f, -dir.y), s = Mathf.Abs(dir.x);
            float sum = f + b + s;
            if (sum < 0.0001f) return forward;
            return (f * forward + b * backward + s * side) / sum;
        }

        private void SetF(Animator a, int h, float v) { if (_params.Contains(h)) a.SetFloat(h, v); }
        private void SetB(Animator a, int h, bool v) { if (_params.Contains(h)) a.SetBool(h, v); }

        private void BindBody(GameObject body)
        {
            _body = body;
            _animators.Clear();
            _params.Clear();
            if (body == null) return;

            var fp = body.GetComponent<FirstPersonBody>();
            if (fp != null && fp.enabled) _animators.AddRange(fp.Animators);
            else _animators.AddRange(body.GetComponentsInChildren<Animator>());
            _animators.RemoveAll(a => a == null || a.runtimeAnimatorController == null);

            foreach (var a in _animators)
            {
                a.applyRootMotion = false;                          // 이동은 CharacterController 가 담당
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;  // 그림자 전용 몸도 항상 움직이게
                foreach (var p in a.parameters) _params.Add(p.nameHash);
            }
        }
    }
}
