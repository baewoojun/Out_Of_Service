using System.Collections.Generic;
using UnityEngine;

namespace OutOfService
{
    public enum MoveState { Idle, Walk, Sprint, Crouch }

    /// <summary>
    /// 1인칭 플레이어 이동: 걷기 / 달리기(스태미나 소모) / 앉기 / 마우스 시점 / 중력.
    /// 이동 중 일정 간격마다 NoiseEvents 로 발소리 소음을 낸다 (달리기 = 크게, 앉기 = 거의 없음).
    ///
    /// 자연스러운 움직임을 위해:
    ///  - 앞 > 옆 > 뒤 순으로 속도가 다름 (뒷걸음질은 느림)
    ///  - 출발은 부드럽게, 멈출 땐 조금 더 빨리 (무게감)
    ///  - 벽에 부딪히면 그만큼 속도를 잃음 (벽 따라 미끄러진 뒤 튀어 나가지 않음)
    ///  - 내리막·계단을 내려갈 때 땅에 붙어 감 (통통 튀거나 공중 판정 안 됨)
    ///  - 높은 곳에서 떨어지면 착지 후 잠깐 느려짐
    ///  - 카메라 흔들림·기울기·시야각은 CameraMotion 이 계산 (없으면 자동 추가)
    ///
    /// 계층 구조 예:
    ///   Player (CharacterController, PlayerController, PlayerInputReader, PlayerStamina, PlayerDeath ...)
    ///     └ CameraPivot (Camera, PlayerInteractor, Flashlight)
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputReader))]
    [RequireComponent(typeof(PlayerStamina))]
    public class PlayerController : MonoBehaviour
    {
        const float JumpLandingRecovery = 0.12f;
        const float MaximumFallSpeed = 36f;

        [Header("참조")]
        public Transform cameraPivot;

        [Header("속도 (m/s)")]
        public float walkSpeed = 2.2f; // 걷기 애니메이션 보폭에 맞춘 속도 (3 → 2.2, 발 미끄러짐 방지)
        public float sprintSpeed = 5.5f;
        public float crouchSpeed = 1.5f;
        [Tooltip("옆걸음 속도 배수")] [Range(0.3f, 1f)] public float strafeSpeedMultiplier = 0.9f;
        [Tooltip("뒷걸음 속도 배수")] [Range(0.3f, 1f)] public float backwardSpeedMultiplier = 0.7f;
        [Tooltip("출발할 때 가속 (m/s²)")] public float acceleration = 10f;
        [Tooltip("멈추거나 느려질 때 감속 (m/s²) — 가속보다 크면 발을 딛고 서는 느낌")] public float deceleration = 14f;
        [Tooltip("달리기로 바꿀 때 가속 (m/s²) — 달리기는 천천히 붙음")] public float sprintAcceleration = 7f;
        public float gravity = -20f;

        [Header("땅에 붙기 (내리막·계단)")]
        [Tooltip("내려갈 때 이 높이까지는 땅으로 끌어내림 (m)")] public float groundSnapDistance = 0.35f;

        [Header("점프")]
        [Tooltip("점프 높이 (m)")] public float jumpHeight = 0.9f;
        [HideInInspector] public float jumpStaminaCost = 0f; // 안 씀: 점프는 스태미나를 쓰지 않음
        [Tooltip("공중에서 방향을 바꿀 수 있는 정도 (0 = 못 바꿈, 1 = 땅과 같음)")] [Range(0f, 1f)] public float airControl = 0.3f;
        [Tooltip("발판에서 떨어진 직후에도 점프가 되는 시간 (초)")] public float coyoteTime = 0.12f;
        [Tooltip("착지 직전에 눌러도 점프가 되는 시간 (초)")] public float jumpBuffer = 0.15f;
        [Tooltip("착지 소음 반경 (m). 높은 데서 떨어질수록 커짐")] public float landNoiseRadius = 7f;
        [Tooltip("세게 떨어지면 착지 후 이 비율까지 느려졌다가 회복")] [Range(0f, 1f)] public float hardLandingSlowdown = 0.45f;
        [Tooltip("착지 후 원래 속도로 돌아오는 시간 (초)")] public float landingRecoveryTime = 0.45f;
        public AudioClip jumpClip;
        public AudioClip landClip;

        [Header("앉기")]
        public float standHeight = 1.8f;
        public float crouchHeight = 1.0f;
        public float standCameraY = 1.6f;
        public float crouchCameraY = 0.95f; // 전신 몸의 앉은 자세 눈높이에 맞춤 (천장 1.0m 아래)
        [Tooltip("앉고 일어나는 시간 (초)")] public float crouchTransitionTime = 0.18f;
        [HideInInspector] public float crouchLerpSpeed = 10f; // 예전 값 (씬 호환용, 안 씀)

        [Header("시점")]
        public float minPitch = -80f;
        public float maxPitch = 80f;

        [Header("발소리 소음 (반경 m)")]
        public float walkNoiseRadius = 4f;
        public float sprintNoiseRadius = 12f;
        public float crouchNoiseRadius = 0f;
        [HideInInspector] public float walkStepInterval = 0.55f;   // 예전 값 (씬 호환용, 안 씀 → walkStepTime)
        [HideInInspector] public float sprintStepInterval = 0.33f; // 예전 값 (씬 호환용, 안 씀 → sprintStepTime)
        [HideInInspector] public float crouchStepInterval = 0.8f;  // 예전 값 (씬 호환용, 안 씀 → crouchStepTime)
        [Header("발소리 박자 (초마다 한 걸음)")]
        [Tooltip("걸을 때 발소리 간격 (초)")] public float walkStepTime = 0.75f;
        [Tooltip("달릴 때 발소리 간격 (초)")] public float sprintStepTime = 0.48f;
        [Tooltip("앉아서 걸을 때 발소리 간격 (초)")] public float crouchStepTime = 1.05f;
        [Tooltip("켜면 몸 애니메이션의 발이 땅에 닿는 순간에 맞춰 발소리를 냄. 끄면(기본) 위 간격대로 일정하게")]
        public bool footstepsFollowBody = false;
        public AudioSource footstepSource;
        public AudioClip[] footstepClips;
        [Tooltip("발소리 전체 크기 (0~1). 발소리 소리 파일이 비어 있으면 Resources/PlayerAudio/Footsteps 의 기본 발소리를 씀")]
        [Range(0f, 1f)] public float footstepVolume = 0.55f;

        public MoveState State { get; private set; }
        public bool IsGrounded => _cc && _cc.enabled && _verticalVelocity <= 0f && _cc.isGrounded;
        /// <summary>숨기·섭취·컷신 등으로 이동이 잠겨 있는지</summary>
        public bool IsMovementLocked { get { return _moveLocks.Count > 0; } }
        public bool IsLookLocked { get { return _lookLocks.Count > 0; } }
        /// <summary>지금까지 걸음 수 (발이 닿을 때마다 +1). 화면 흔들림 좌우 박자용</summary>
        public int StepCount { get; private set; }
        /// <summary>0~1: 지난 발걸음에서 다음 발걸음까지 진행도 (0 = 방금 발이 닿음)</summary>
        public float StepPhase { get; private set; }
        /// <summary>몸 애니메이션이 발걸음을 알려 주는 중인지</summary>
        public bool ExternalStepsActive { get { return Time.time < _externalStepUntil; } }

        /// <summary>위아래 속도 (m/s, +위)</summary>
        public float VerticalVelocity { get { return _verticalVelocity; } }
        /// <summary>실제 수평 이동 속도 (월드, m/s)</summary>
        public Vector3 HorizontalVelocity { get { return _horizontalVelocity; } }
        /// <summary>실제 수평 속도를 플레이어 기준으로 (x = 오른쪽, z = 앞)</summary>
        public Vector3 LocalVelocity { get { return transform.InverseTransformDirection(_horizontalVelocity); } }
        /// <summary>점프해서 아직 착지하지 않음</summary>
        public bool IsJumping { get; private set; }
        /// <summary>마지막으로 땅에 닿은 뒤 지난 시간 (초)</summary>
        public float AirTime { get; private set; }
        /// <summary>카메라 흔들림을 뺀 원래 눈 위치 (월드). 전신 몸이 이 위치에 맞춰 서야 흔들림이 몸까지 번지지 않음</summary>
        public Vector3 StableEyePosition
        {
            get
            {
                if (cameraPivot == null) return transform.position + Vector3.up * standCameraY;
                Transform parent = cameraPivot.parent != null ? cameraPivot.parent : transform;
                return parent.TransformPoint(new Vector3(_camBaseLocal.x, _camBaseY, _camBaseLocal.z));
            }
        }

        /// <summary>점프한 순간</summary>
        public event System.Action Jumped;
        /// <summary>착지한 순간 (떨어지던 속도 m/s, 양수)</summary>
        public event System.Action<float> Landed;
        /// <summary>발이 땅에 닿아 발소리가 난 순간</summary>
        public event System.Action<MoveState> Footstep;

        private CharacterController _cc;
        private bool _coverCrouch;
        private PlayerInputReader _input;
        private PlayerStamina _stamina;
        private CameraMotion _motion;
        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _pitch;
        private float _stepTimer;
        private float _lastStepTime = -10f;
        private float _lastStepInterval = 0.5f;
        private float _externalStepUntil = -1f;
        private float _jumpBufferTimer;
        private float _jumpRecovery;
        private float _groundStepOffset;
        private bool _groundJumpAvailable;
        private bool _wasGrounded = true;
        private float _landSlow;      // 0 = 정상 속도, 1 = 최대로 느려짐
        private Vector3 _camBaseLocal;
        private float _camBaseY = -1f;
        private float _camYVel;
        private int _lastClip = -1;
        private readonly HashSet<object> _moveLocks = new HashSet<object>();
        private readonly HashSet<object> _lookLocks = new HashSet<object>();

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _groundStepOffset = _cc.stepOffset;
            _input = GetComponent<PlayerInputReader>();
            _stamina = GetComponent<PlayerStamina>();
            if (cameraPivot == null && Camera.main != null) cameraPivot = Camera.main.transform;
            if (cameraPivot != null) _camBaseLocal = cameraPivot.localPosition;
            _cc.height = standHeight;
            _cc.center = new Vector3(0f, standHeight * 0.5f, 0f);
            _motion = GetComponent<CameraMotion>();
            if (_motion == null) _motion = gameObject.AddComponent<CameraMotion>();

            // 발소리: 소리 파일·스피커가 안 걸려 있으면 기본 발소리를 붙임
            if (footstepClips == null || footstepClips.Length == 0)
                footstepClips = Resources.LoadAll<AudioClip>("PlayerAudio/Footsteps");
            if (footstepSource == null)
            {
                footstepSource = gameObject.AddComponent<AudioSource>();
                footstepSource.playOnAwake = false;
                footstepSource.spatialBlend = 0f; // 내 발소리는 귀 바로 아래 → 2D
            }
            // 숨소리 (스태미나 30% 이하부터)
            if (GetComponent<PlayerBreathing>() == null) gameObject.AddComponent<PlayerBreathing>();
            // 아이템 줍는 소리
            if (GetComponent<PlayerPickupSound>() == null) gameObject.AddComponent<PlayerPickupSound>();
        }

        private void OnEnable()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _horizontalVelocity = Vector3.zero;
            ResetJump();
            if (_cc) _cc.stepOffset = _groundStepOffset;
            State = MoveState.Idle;
        }

        /// <summary>이동 잠금 추가. key 는 잠금 주체(예: this). 같은 key 로 Unlock.</summary>
        public void LockMovement(object key) { _moveLocks.Add(key); }
        public void UnlockMovement(object key) { _moveLocks.Remove(key); }
        public void LockLook(object key) { _lookLocks.Add(key); }
        public void UnlockLook(object key) { _lookLocks.Remove(key); }

        /// <summary>순간이동 (숨기·리스폰). CharacterController 를 잠깐 꺼야 위치가 적용된다.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            bool was = _cc.enabled;
            _cc.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
            _cc.enabled = was;
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            ResetJump();
            _wasGrounded = true; // 순간이동을 착지로 치지 않음
            if (_motion != null) _motion.ResetMotion();
        }

        /// <summary>
        /// 충돌체 on/off. 숨기 장소 콜라이더 안에 들어갔을 때 밀려나지 않도록 꺼 둔다.
        /// 꺼져 있는 동안에는 이동·중력이 적용되지 않는다.
        /// </summary>
        public void SetCollisionEnabled(bool enabled)
        {
            _cc.enabled = enabled;
            _verticalVelocity = 0f;
            ResetJump();
        }

        internal void SetCoverCrouch(bool active) => _coverCrouch = active;

        private void ResetJump()
        {
            _jumpBufferTimer = 0f;
            _jumpRecovery = 0f;
            _groundJumpAvailable = false;
            IsJumping = false;
            AirTime = 0f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            HandleLook();

            Vector2 move = IsMovementLocked ? Vector2.zero : _input.Move;
            bool moving = move.sqrMagnitude > 0.01f;
            bool crouching = _coverCrouch || (!IsMovementLocked && _input.CrouchHeld);
            bool wantsSprint = moving && !crouching && _input.SprintHeld && move.y > 0.1f; // 앞으로 갈 때만 달리기
            bool sprinting = _stamina.Tick(dt, wantsSprint);

            if (!moving) State = crouching ? MoveState.Crouch : MoveState.Idle;
            else if (crouching) State = MoveState.Crouch;
            else if (sprinting) State = MoveState.Sprint;
            else State = MoveState.Walk;

            float targetSpeed = !moving ? 0f
                : State == MoveState.Sprint ? sprintSpeed
                : State == MoveState.Crouch ? crouchSpeed
                : walkSpeed;
            targetSpeed *= DirectionalMultiplier(move);
            _landSlow = Mathf.MoveTowards(_landSlow, 0f, dt / Mathf.Max(0.01f, landingRecoveryTime));
            targetSpeed *= Mathf.Lerp(1f, hardLandingSlowdown, Mathf.SmoothStep(0f, 1f, _landSlow));

            Vector3 wishDir = (transform.right * move.x + transform.forward * move.y);
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();
            bool grounded = IsGrounded;
            if (grounded || !_cc.enabled) AirTime = 0f; else AirTime += dt;

            // In the air, steer with the momentum already carried off the ground.
            // Holding sprint or alternating strafe inputs cannot create new speed.
            float speedLimit = Mathf.Max(Mathf.Max(walkSpeed, sprintSpeed), crouchSpeed);
            if (!grounded) speedLimit = Mathf.Min(speedLimit, _horizontalVelocity.magnitude);
            Vector3 targetVel = wishDir * targetSpeed;
            targetVel = Vector3.ClampMagnitude(targetVel, speedLimit);
            _horizontalVelocity = IsMovementLocked ? Vector3.zero : Vector3.ClampMagnitude(
                Vector3.MoveTowards(_horizontalVelocity, targetVel, AccelFor(targetVel, grounded) * dt), speedLimit);

            HandleJump(crouching, grounded, dt);

            if (grounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity = Mathf.Max(-MaximumFallSpeed, _verticalVelocity + gravity * dt);

            float fallSpeed = -_verticalVelocity;
            if (_cc.enabled)
            {
                MoveWithCollision(dt, grounded);
                if (!IsGrounded && _wasGrounded && !IsJumping && _verticalVelocity <= 0f) SnapToGround();
            }
            CheckLanding(fallSpeed);

            UpdateCrouchHeight(crouching, dt);
            UpdateFootsteps(moving, dt);
            ApplyCamera(dt);
        }

        /// <summary>앞 = 1, 옆 = strafeSpeedMultiplier, 뒤 = backwardSpeedMultiplier, 대각선은 그 사이</summary>
        private float DirectionalMultiplier(Vector2 move)
        {
            if (move.sqrMagnitude < 0.0001f) return 1f;
            Vector2 d = move.normalized;
            return d.y >= 0f ? Mathf.Lerp(strafeSpeedMultiplier, 1f, d.y)
                             : Mathf.Lerp(strafeSpeedMultiplier, backwardSpeedMultiplier, -d.y);
        }

        private float AccelFor(Vector3 targetVel, bool grounded)
        {
            float a;
            // 목표 방향으로 더 빨라지는 중이면 가속, 느려지거나 방향을 트는 중이면 감속 값 (발로 버팀)
            float along = Vector3.Dot(_horizontalVelocity, targetVel.sqrMagnitude > 0.0001f ? targetVel.normalized : Vector3.zero);
            bool speedingUp = targetVel.sqrMagnitude > 0.0001f && along < targetVel.magnitude - 0.01f && along >= 0f;
            if (!speedingUp) a = deceleration;
            else a = (State == MoveState.Sprint && along > walkSpeed * 0.9f) ? sprintAcceleration : acceleration;
            return grounded ? a : a * airControl;
        }

        private void MoveWithCollision(float dt, bool grounded)
        {
            // Bound the per-sweep travel even when a frame stalls or the player falls.
            float maxDistance = Mathf.Max(0.06f, _cc.radius * 0.45f);
            float distance = Mathf.Max(_horizontalVelocity.magnitude, Mathf.Abs(_verticalVelocity)) * dt;
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / maxDistance));
            float stepTime = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                float stepOffset = grounded && !IsJumping && _verticalVelocity <= 0f ? _groundStepOffset : 0f;
                if (_cc.stepOffset != stepOffset) _cc.stepOffset = stepOffset;
                Vector3 before = transform.position;
                CollisionFlags flags = _cc.Move((_horizontalVelocity + Vector3.up * _verticalVelocity) * stepTime);
                if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f) _verticalVelocity = 0f;
                if ((flags & CollisionFlags.Sides) != 0)
                    LoseMomentumAgainstWall((transform.position - before) / stepTime);
                grounded = (flags & CollisionFlags.Below) != 0 && _verticalVelocity <= 0f;
                if (grounded) _verticalVelocity = -2f;
            }
        }

        /// <summary>벽에 막힌 만큼 속도를 버림 — 벽을 따라 미끄러지는 성분만 남김</summary>
        private void LoseMomentumAgainstWall(Vector3 actual)
        {
            actual.y = 0f;
            if (actual.sqrMagnitude < _horizontalVelocity.sqrMagnitude)
                _horizontalVelocity = Vector3.ClampMagnitude(_horizontalVelocity, actual.magnitude);
            // 방향도 실제로 움직인 쪽으로 (벽에 비스듬히 걸을 때 미끄러지는 방향)
            if (actual.sqrMagnitude > 0.0001f)
                _horizontalVelocity = actual.normalized * _horizontalVelocity.magnitude;
        }

        /// <summary>내리막·계단 아래로 걸을 때 공중에 뜨지 않게 땅으로 끌어내림</summary>
        private void SnapToGround()
        {
            float r = _cc.radius;
            const float skin = 0.05f;
            Vector3 origin = transform.position + _cc.center - Vector3.up * (_cc.height * 0.5f - r - skin);
            int mask = ~0;
            int fp = LayerMask.NameToLayer("FirstPerson");
            if (fp >= 0) mask &= ~(1 << fp);
            RaycastHit hit;
            if (!Physics.SphereCast(origin, r * 0.95f, Vector3.down, out hit, groundSnapDistance + skin, mask, QueryTriggerInteraction.Ignore)) return;
            if (Vector3.Angle(hit.normal, Vector3.up) > _cc.slopeLimit + 1f) return; // 너무 가파르면 그냥 떨어짐
            if ((_cc.Move(Vector3.down * (hit.distance + 0.01f)) & CollisionFlags.Below) != 0)
                _verticalVelocity = -2f;
        }

        private void HandleJump(bool crouching, bool grounded, float dt)
        {
            if (_input.JumpPressed && !IsMovementLocked) _jumpBufferTimer = jumpBuffer;
            else if (IsMovementLocked) _jumpBufferTimer = 0f;
            else _jumpBufferTimer -= dt;
            if (grounded) _jumpRecovery = Mathf.Max(0f, _jumpRecovery - dt);
            if (_jumpBufferTimer <= 0f) return;

            bool canJump = _cc.enabled && _groundJumpAvailable && _jumpRecovery <= 0f && !IsJumping &&
                (grounded || AirTime <= coyoteTime) && !crouching && !IsMovementLocked && jumpHeight > 0f;
            if (!canJump) return;
            if (_cc.height < standHeight - 0.05f) return; // 앉았다 일어나는 중
            // 점프는 스태미나를 쓰지 않음 (지쳐 있어도 점프 가능)

            _jumpBufferTimer = 0f;
            _groundJumpAvailable = false;
            _verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
            IsJumping = true;
            AirTime = coyoteTime + 0.01f; // 공중에서 또 점프 못 하게
            if (footstepSource != null && jumpClip != null) footstepSource.PlayOneShot(jumpClip, 0.6f);
            if (Jumped != null) Jumped();
        }

        private void CheckLanding(float fallSpeed)
        {
            bool grounded = IsGrounded;
            if (grounded)
            {
                if (!_wasGrounded || IsJumping) _jumpRecovery = JumpLandingRecovery;
                _groundJumpAvailable = true;
                IsJumping = false;
            }
            if (grounded && !_wasGrounded && fallSpeed > 1f)
            {
                // 착지 소리 = 소음 (높이 떨어질수록 크게, 앉아서 착지하면 작게)
                float k = Mathf.Clamp(fallSpeed / 6f, 0.4f, 2f) * (_input.CrouchHeld ? 0.4f : 1f);
                NoiseEvents.Emit(transform.position, landNoiseRadius * k, gameObject);
                if (footstepSource != null)
                {
                    AudioClip c = landClip != null ? landClip : PickFootstepClip();
                    if (c != null) footstepSource.PlayOneShot(c, Mathf.Clamp01(0.5f * k));
                }
                // 세게 떨어질수록 착지 후 잠깐 느려짐 (점프 한 번 높이 ≈ 6m/s 는 거의 안 느려짐)
                _landSlow = Mathf.Max(_landSlow, Mathf.Clamp01((fallSpeed - 5f) / 6f));
                if (Landed != null) Landed(fallSpeed);
            }
            _wasGrounded = grounded;
        }

        private void HandleLook()
        {
            if (IsLookLocked || cameraPivot == null) return;
            Vector2 look = _input.Look;
            transform.Rotate(0f, look.x, 0f);
            _pitch = Mathf.Clamp(_pitch + look.y, minPitch, maxPitch);
        }

        /// <summary>시점(pitch) + 카메라 흔들림을 카메라에 적용</summary>
        private void ApplyCamera(float dt)
        {
            if (cameraPivot == null) return;
            Vector3 posOffset = Vector3.zero;
            Quaternion rotOffset = Quaternion.identity;
            if (_motion != null && _motion.enabled) _motion.Tick(this, dt, out posOffset, out rotOffset);

            cameraPivot.localPosition = new Vector3(_camBaseLocal.x, _camBaseY, _camBaseLocal.z) + posOffset;
            // 숨기 등으로 시점이 잠기면 카메라 방향은 그쪽에서 정함
            if (!IsLookLocked) cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f) * rotOffset;
        }

        private void UpdateCrouchHeight(bool crouching, float dt)
        {
            // 일어서려는데 머리 위가 막혀 있으면 계속 앉아 있음
            // (놀이기구에 앉았을 때는 좌석·지붕이 걸려 시점이 낮은 채로 남지 않게 건너뜀)
            bool seated = MarketPlayer.Instance != null && MarketPlayer.Instance.Seated;
            if (!crouching && !seated && _cc.height < standHeight - 0.01f && IsCeilingBlocked()) crouching = true;

            float targetH = crouching ? crouchHeight : standHeight;
            if (_coverCrouch) targetH = Mathf.Min(targetH, .78f);
            float k = 1f - Mathf.Exp(-dt * 4.6f / Mathf.Max(0.02f, crouchTransitionTime)); // crouchTransitionTime 안에 99%
            float newH = Mathf.Lerp(_cc.height, targetH, k);
            if (Mathf.Abs(newH - targetH) < 0.002f) newH = targetH;
            _cc.height = newH;
            _cc.center = new Vector3(0f, newH * 0.5f, 0f);

            if (cameraPivot != null)
            {
                float targetCam = crouching ? crouchCameraY : standCameraY;
                if (_coverCrouch) targetCam = Mathf.Min(targetCam, .68f);
                if (_camBaseY < 0f) _camBaseY = cameraPivot.localPosition.y;
                // 머리가 먼저 출발하고 끝에서 살짝 감속 (SmoothDamp) — 앉고 일어설 때 사람 같은 곡선
                _camBaseY = Mathf.SmoothDamp(_camBaseY, targetCam, ref _camYVel, crouchTransitionTime * 0.6f, Mathf.Infinity, dt);
            }
        }

        private bool IsCeilingBlocked()
        {
            float radius = _cc.radius * 0.9f;
            Vector3 origin = transform.position + Vector3.up * (_cc.height - radius);
            float dist = standHeight - _cc.height;
            return Physics.SphereCast(origin, radius, Vector3.up, out _, dist, ~0, QueryTriggerInteraction.Ignore);
        }

        private void UpdateFootsteps(bool moving, float dt)
        {
            bool walking = moving && IsGrounded && !IsMovementLocked;
            if (!walking)
            {
                _stepTimer = 0f;
                StepPhase = 0f;
                return;
            }

            float baseSpeed = State == MoveState.Sprint ? sprintSpeed : State == MoveState.Crouch ? crouchSpeed : walkSpeed;
            float interval = State == MoveState.Sprint ? sprintStepTime
                : State == MoveState.Crouch ? crouchStepTime
                : walkStepTime;
            // 실제 속도에 맞춘 보폭 박자: 막 출발할 때·뒷걸음질은 천천히 (보폭은 거의 같고 걸음이 느려짐)
            float speedRatio = Mathf.Clamp(_horizontalVelocity.magnitude / Mathf.Max(0.1f, baseSpeed), 0.55f, 1.15f);
            interval /= Mathf.Sqrt(speedRatio);

            // 몸 애니메이션이 발걸음을 알려 주면(FirstPersonBody) 그 박자를 따름 → 소리·흔들림이 다리와 맞음
            bool driven = ExternalStepsActive;
            if (driven)
            {
                float since = Time.time - _lastStepTime;
                StepPhase = _lastStepInterval > 0.05f ? Mathf.Clamp01(since / _lastStepInterval) : 0f;
                return;
            }

            _stepTimer += dt;
            if (_stepTimer >= interval)
            {
                // 남은 시간은 다음 걸음으로 넘김 (프레임이 길게 끊겼으면 버림)
                _stepTimer -= interval;
                if (_stepTimer >= interval) _stepTimer = 0f;
                DoFootstep();
            }
            // 발을 디딘 프레임에도 StepCount 와 StepPhase 가 맞물리게 함:
            // StepCount 만 오르고 StepPhase 가 1 로 남으면 박자가 한 프레임 동안 한 걸음 앞서 손·카메라가 튐
            StepPhase = Mathf.Clamp01(_stepTimer / interval);
        }

        /// <summary>
        /// 몸 애니메이션의 발이 땅에 닿은 순간 호출 (FirstPersonBody). 걷는 중일 때만 소리·소음을 냄.
        /// 이걸 부르는 동안엔 타이머 발걸음은 꺼짐.
        /// </summary>
        public void NotifyFootContact()
        {
            if (!footstepsFollowBody) return; // 발소리는 애니메이션과 상관없이 정해진 간격대로
            float now = Time.time;
            if (now - _lastStepTime < 0.12f) return; // 두 발이 거의 동시에 닿는 경우 한 번만
            float interval = now - _lastStepTime;
            _lastStepTime = now;
            _externalStepUntil = now + 1.5f;
            if (interval < 1.5f) _lastStepInterval = interval;
            if (State == MoveState.Idle || !IsGrounded || IsMovementLocked) return;
            StepCount++;
            DoFootstep();
        }

        private void DoFootstep()
        {
            if (!ExternalStepsActive) StepCount++;
            float radius = State == MoveState.Sprint ? sprintNoiseRadius
                : State == MoveState.Crouch ? crouchNoiseRadius
                : walkNoiseRadius;

            if (radius > 0f) NoiseEvents.Emit(transform.position, radius, gameObject);

            AudioClip clip = PickFootstepClip();
            if (footstepSource != null && clip != null)
            {
                // 같은 소리가 연달아 나지 않게 + 속도·좌우 발에 따라 살짝 다르게 (기계적인 반복 느낌 제거)
                float speed01 = Mathf.Clamp01(_horizontalVelocity.magnitude / Mathf.Max(0.1f, sprintSpeed));
                float baseVol = State == MoveState.Sprint ? 1f : State == MoveState.Crouch ? 0.25f : 0.6f;
                footstepSource.pitch = Random.Range(0.93f, 1.07f) * ((StepCount & 1) == 0 ? 1f : 0.97f) * Mathf.Lerp(0.97f, 1.03f, speed01);
                footstepSource.volume = footstepVolume;
                footstepSource.PlayOneShot(clip, baseVol * Random.Range(0.85f, 1f));
            }
            if (Footstep != null) Footstep(State);
        }

        private AudioClip PickFootstepClip()
        {
            if (footstepClips == null || footstepClips.Length == 0) return null;
            if (footstepClips.Length == 1) return footstepClips[0];
            int i = Random.Range(0, footstepClips.Length - 1);
            if (i >= _lastClip && _lastClip >= 0) i++; // 직전 소리 제외
            _lastClip = i;
            return footstepClips[i];
        }
    }
}
