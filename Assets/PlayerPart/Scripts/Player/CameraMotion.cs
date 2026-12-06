using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 1인칭 카메라(머리) 움직임. PlayerController 가 매 프레임 Tick 을 불러 결과를 카메라에 더한다.
    /// Player 에 붙인다 (없으면 PlayerController 가 자동으로 붙임).
    ///
    ///  - 걸음 흔들림: 발이 닿을 때 머리가 가장 낮고, 디딘 발 쪽으로 몸이 살짝 쏠림 (발소리 박자와 일치)
    ///  - 발 디딤 충격: 걸음마다 아주 살짝 눌림 (달리면 더 묵직하게)
    ///  - 옆걸음 기울기: 옆으로 갈 때 그쪽으로 고개가 살짝 기욺
    ///  - 가속 기울기: 출발할 때 앞으로, 멈출 때 뒤로 살짝 쏠림 (관성)
    ///  - 점프·착지: 스프링으로 무릎이 굽었다 펴지는 느낌, 높이 떨어질수록 크게
    ///  - 계단 부드럽게: 계단을 오르내릴 때 카메라가 뚝뚝 끊기지 않음
    ///  - 달리기 시야각: 달릴 때 시야가 살짝 넓어져 속도감
    ///  - 숨쉬기: 가만히 있어도 미세하게 살아 있고, 숨이 차면 크게 헐떡임
    ///
    /// 모든 움직임은 실제 속도에 비례하고 스프링으로 이어지므로 상태가 바뀌어도 튀지 않는다.
    /// intensity 를 낮추면 전체가 약해짐 (멀미 옵션으로 설정 메뉴에 연결하면 됨).
    /// </summary>
    public class CameraMotion : MonoBehaviour
    {
        [Tooltip("전체 강도 (0 = 흔들림 없음, 1 = 기본). 멀미 옵션용")] [Range(0f, 1.5f)] public float intensity = 1f;
        [Tooltip("움직일 때 화면 흔들림 켜기 (걸음 흔들림·기울기·착지 출렁임·숨쉬기·달리기 시야각). 끄면 화면이 전혀 흔들리지 않음")] public bool screenShake = false;

        [Header("걸음 흔들림 (걷기 기준)")]
        [Tooltip("위아래 (m)")] public float bobHeight = 0.018f;
        [Tooltip("좌우 (m)")] public float bobSide = 0.01f;
        [Tooltip("끄덕임 (도)")] public float bobPitch = 0.35f;
        [Tooltip("좌우 기울기 (도)")] public float bobRoll = 0.45f;
        [Tooltip("달릴 때 배수")] public float sprintBobScale = 1.7f;
        [Tooltip("앉아서 걸을 때 배수")] public float crouchBobScale = 0.6f;

        [Header("발 디딤 충격 (m)")]
        public float walkStepImpact = 0.005f;
        public float sprintStepImpact = 0.012f;
        public float crouchStepImpact = 0.002f;

        [Header("기울기")]
        [Tooltip("걷는 속도로 옆걸음할 때 기울기 (도)")] public float strafeRoll = 1.4f;
        [Tooltip("가속 1 m/s² 당 앞뒤 쏠림 (도)")] public float accelPitch = 0.12f;
        [Tooltip("가속 쏠림 최대 (도)")] public float maxAccelPitch = 1.5f;

        [Header("점프·착지")]
        [Tooltip("착지 때 무릎 굽힘 최대 (m)")] public float maxLandDrop = 0.14f;
        [Tooltip("착지 때 고개 숙임 최대 (도)")] public float maxLandPitch = 4.5f;
        [Tooltip("점프 때 고개 들림 (도)")] public float jumpPitch = 1.2f;
        [Tooltip("스프링 진동수 (Hz). 클수록 빠르게 복귀")] public float springFrequency = 3.2f;
        [Tooltip("스프링 감쇠 (1 = 튕김 없음, 작을수록 출렁)")] [Range(0.2f, 1f)] public float springDamping = 0.6f;

        [Header("계단")]
        [Tooltip("계단 높이 변화를 흡수하는 시간 (초)")] public float stairSmoothTime = 0.09f;

        [Header("시야각")]
        [Tooltip("전력 질주 때 시야각 증가 (도)")] public float sprintFovBoost = 6f;
        [Tooltip("시야각 바뀌는 시간 (초)")] public float fovSmoothTime = 0.35f;

        [Header("숨쉬기·손떨림")]
        [Tooltip("평소 숨 쉴 때 고개 오르내림 (도)")] public float breathPitch = 0.12f;
        [Tooltip("숨이 찰 때 배수")] public float tiredBreathScale = 5f;
        [Tooltip("가만히 있을 때 시선이 미세하게 떠도는 정도 (도)")] public float idleSway = 0.1f;

        private float _bobPhase, _speedBlend, _sprintBlend, _crouchBlend, _groundBlend = 1f;
        private float _roll, _accelTilt;
        private Vector3 _prevWorldVel, _accelSmoothed;
        private Spring _drop, _pitchKick, _rollKick;
        private float _stair, _lastY;
        private bool _hasLastY, _wasGrounded;
        private float _breathPhase, _tired;
        private Camera _cam;
        private float _baseFov = -1f, _fovVel;
        private PlayerController _bound;
        private PlayerStamina _stamina;

        /// <summary>순간이동 등으로 흔들림을 즉시 0 으로</summary>
        public void ResetMotion()
        {
            _drop = default(Spring); _pitchKick = default(Spring); _rollKick = default(Spring);
            _stair = 0f; _hasLastY = false; _accelSmoothed = Vector3.zero; _accelTilt = 0f;
            if (_bound != null) _prevWorldVel = _bound.HorizontalVelocity;
        }

        private void Bind(PlayerController pc)
        {
            if (_bound != null)
            {
                _bound.Landed -= OnLanded;
                _bound.Jumped -= OnJumped;
                _bound.Footstep -= OnFootstep;
            }
            _bound = pc;
            if (pc == null) return;
            pc.Landed += OnLanded;
            pc.Jumped += OnJumped;
            pc.Footstep += OnFootstep;
            _stamina = pc.GetComponent<PlayerStamina>();
            _cam = pc.cameraPivot != null ? pc.cameraPivot.GetComponent<Camera>() : null;
            if (_cam != null) _baseFov = _cam.fieldOfView;
        }

        private void OnDestroy() { Bind(null); }

        private void OnDisable()
        {
            if (_cam != null && _baseFov > 0f) _cam.fieldOfView = _baseFov;
        }

        private void OnLanded(float fallSpeed)
        {
            float k = Mathf.Clamp01((fallSpeed - 1f) / 11f); // 1 m/s → 0, 12 m/s(약 3.6m 낙하) → 최대
            float omega = 2f * Mathf.PI * springFrequency;
            // 스프링에 속도를 주면 최대 변위 ≈ v / ω
            _drop.velocity -= Mathf.Lerp(0.02f, maxLandDrop, k) * omega * intensity;
            _pitchKick.velocity += Mathf.Lerp(0.6f, maxLandPitch, k) * omega * intensity;
            _rollKick.velocity += Random.Range(-1f, 1f) * Mathf.Lerp(0.2f, 1.5f, k) * omega * intensity; // 착지는 완벽히 대칭이 아님
        }

        private void OnJumped()
        {
            float omega = 2f * Mathf.PI * springFrequency;
            _pitchKick.velocity -= jumpPitch * omega * intensity;
            _drop.velocity += 0.015f * omega * intensity; // 발을 차고 올라가는 느낌
        }

        private void OnFootstep(MoveState state)
        {
            float impact = state == MoveState.Sprint ? sprintStepImpact : state == MoveState.Crouch ? crouchStepImpact : walkStepImpact;
            float omega = 2f * Mathf.PI * springFrequency * 2f; // 발 디딤은 짧고 빠르게
            _drop.velocity -= impact * omega * intensity;
        }

        /// <summary>PlayerController 가 매 프레임 호출. 카메라 원래 위치·회전에 더할 값을 돌려줌</summary>
        public void Tick(PlayerController pc, float dt, out Vector3 posOffset, out Quaternion rotOffset)
        {
            if (pc != _bound) Bind(pc);
            float omega = 2f * Mathf.PI * springFrequency;

            // ── 속도·상태 블렌드 (모두 부드럽게 이어짐) ──
            Vector3 localVel = pc.LocalVelocity;
            float planar = new Vector2(localVel.x, localVel.z).magnitude;
            bool grounded = pc.IsGrounded && !pc.IsMovementLocked;
            bool crouch = pc.State == MoveState.Crouch;
            float refSpeed = crouch ? pc.crouchSpeed : pc.walkSpeed;
            _speedBlend = Damp(_speedBlend, Mathf.Clamp01(planar / Mathf.Max(0.1f, refSpeed)), 0.12f, dt);
            _sprintBlend = Damp(_sprintBlend, Mathf.Clamp01(Mathf.InverseLerp(pc.walkSpeed, pc.sprintSpeed, planar)), 0.2f, dt);
            _crouchBlend = Damp(_crouchBlend, crouch ? 1f : 0f, 0.15f, dt);
            _groundBlend = Damp(_groundBlend, grounded ? 1f : 0f, grounded ? 0.08f : 0.05f, dt);

            // ── 걸음 흔들림: 발소리 박자에 맞춘 위상 ──
            float target = Mathf.PI * (pc.StepCount + pc.StepPhase);
            if (Mathf.Abs(_bobPhase - target) > 1.5f) _bobPhase = target;
            else _bobPhase = Mathf.Lerp(_bobPhase, target, 1f - Mathf.Exp(-18f * dt));
            float amp = _speedBlend * _groundBlend * Mathf.Lerp(1f, sprintBobScale, _sprintBlend) * Mathf.Lerp(1f, crouchBobScale, _crouchBlend);
            float s = Mathf.Abs(Mathf.Sin(_bobPhase)) - 0.637f; // |sin| 평균을 빼서 멈출 때 높이가 튀지 않게
            float c = Mathf.Cos(_bobPhase);
            Vector3 bobPos = new Vector3(c * bobSide, s * bobHeight, 0f) * amp;
            float bobP = -s * bobPitch * amp;  // 발 닿을 때 살짝 끄덕
            float bobR = -c * bobRoll * amp;   // 디딘 발 쪽으로 기욺

            // ── 옆걸음 기울기 ──
            float lateral = Mathf.Clamp(localVel.x / Mathf.Max(0.1f, pc.walkSpeed), -1.5f, 1.5f);
            _roll = Damp(_roll, -lateral * strafeRoll * _groundBlend, 0.15f, dt);

            // ── 가속 쏠림 (관성) ──
            // 월드 기준으로 계산 후 몸 기준으로 바꿈 (마우스로 돌기만 해도 가속으로 잡히지 않게)
            Vector3 worldVel = pc.HorizontalVelocity;
            Vector3 accel = pc.transform.InverseTransformDirection((worldVel - _prevWorldVel) / Mathf.Max(0.0001f, dt));
            _prevWorldVel = worldVel;
            if (accel.magnitude > 60f) accel = Vector3.zero; // 순간이동·벽 충돌 순간은 무시
            _accelSmoothed = Vector3.Lerp(_accelSmoothed, accel, 1f - Mathf.Exp(-dt / 0.08f));
            _accelTilt = Damp(_accelTilt, Mathf.Clamp(_accelSmoothed.z * accelPitch, -maxAccelPitch, maxAccelPitch) * _groundBlend, 0.1f, dt);

            // ── 스프링 (착지·점프·발 디딤) ──
            _drop.Step(0f, omega, springDamping, dt);
            _pitchKick.Step(0f, omega, springDamping, dt);
            _rollKick.Step(0f, omega * 0.8f, springDamping, dt);
            _drop.value = Mathf.Clamp(_drop.value, -0.25f, 0.08f);

            // ── 계단 부드럽게: 땅에 붙은 채 높이가 바뀌면 그만큼 카메라가 잠깐 뒤따라옴 ──
            float y = pc.transform.position.y;
            if (_hasLastY && grounded && _wasGrounded && !pc.IsJumping)
                _stair = Mathf.Clamp(_stair - (y - _lastY), -0.4f, 0.4f);
            _stair = Mathf.Lerp(_stair, 0f, 1f - Mathf.Exp(-dt / Mathf.Max(0.01f, stairSmoothTime)));
            _lastY = y; _hasLastY = true; _wasGrounded = grounded;

            // ── 숨쉬기·미세한 떨림 ──
            float tiredTarget = 0f;
            if (_stamina != null)
                tiredTarget = _stamina.IsExhausted ? 1f : Mathf.Clamp01((0.5f - _stamina.Normalized) / 0.5f);
            _tired = Mathf.MoveTowards(_tired, tiredTarget, dt * 0.4f);
            _breathPhase += dt * Mathf.Lerp(0.25f, 0.8f, _tired);
            float bp = _breathPhase - Mathf.Floor(_breathPhase);
            float breath = bp < 0.4f ? Mathf.SmoothStep(0f, 1f, bp / 0.4f) : Mathf.SmoothStep(1f, 0f, (bp - 0.4f) / 0.6f); // 들숨 짧고 날숨 길게
            float stillness = 1f - _speedBlend * 0.7f;
            float breathP = -(breath - 0.5f) * breathPitch * Mathf.Lerp(1f, tiredBreathScale, _tired) * stillness;
            float t = Time.time * 0.25f;
            float swayP = (Mathf.PerlinNoise(t, 1.7f) - 0.5f) * 2f * idleSway * stillness;
            float swayY = (Mathf.PerlinNoise(4.3f, t) - 0.5f) * 2f * idleSway * stillness;

            // ── 합치기 ──
            float k = screenShake ? intensity : 0f;
            float kick = screenShake ? 1f : 0f; // 착지·점프 출렁임도 흔들림 끄면 없음
            posOffset = (bobPos + new Vector3(0f, _drop.value, 0f)) * k + new Vector3(0f, _stair, 0f); // 계단 보정은 흔들림이 아니라 끊김 방지라 유지
            float pitch = (bobP + _accelTilt + breathP + swayP) * k + _pitchKick.value * kick;
            float roll = (bobR + _roll) * k + _rollKick.value * kick;
            rotOffset = Quaternion.Euler(pitch, swayY * k, roll);

            // ── 달리기 시야각 ──
            if (_cam != null && _baseFov > 0f)
            {
                float fovTarget = _baseFov + sprintFovBoost * _sprintBlend * Mathf.Min(1f, k);
                _cam.fieldOfView = Mathf.SmoothDamp(_cam.fieldOfView, fovTarget, ref _fovVel, fovSmoothTime, Mathf.Infinity, dt);
            }
        }

        private static float Damp(float current, float target, float smoothTime, float dt)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-dt / Mathf.Max(0.0001f, smoothTime)));
        }

        /// <summary>프레임 속도와 상관없이 안정적인 감쇠 스프링 (암시적 오일러)</summary>
        private struct Spring
        {
            public float value, velocity;

            public void Step(float target, float omega, float damping, float dt)
            {
                float f = 1f + 2f * dt * damping * omega;
                float oo = omega * omega;
                float hoo = dt * oo;
                float hhoo = dt * hoo;
                float detInv = 1f / (f + hhoo);
                float detX = f * value + dt * velocity + hhoo * target;
                float detV = velocity + hoo * (target - value);
                value = detX * detInv;
                velocity = detV * detInv;
            }
        }
    }
}
