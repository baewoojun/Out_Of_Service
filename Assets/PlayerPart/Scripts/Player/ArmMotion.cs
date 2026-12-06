using UnityEngine;

namespace OutOfService
{
    public enum WalkHand { Right, Left }

    /// <summary>
    /// 1인칭 팔 전체 움직임.
    ///  - 서 있기·걷기·앉기: 손전등 든 왼손은 항상, 오른손은 고른 슬롯에 아이템이 있을 때만 (빈 슬롯이면 화면 아래로 내림)
    ///    걸을 땐 발걸음에 맞춰 두 손이 아주 살짝 엇갈려 흔들림
    ///  - 달리기: 양팔이 발걸음 박자에 맞춰 번갈아 흔들림 (오른발이 나갈 때 왼팔이 앞으로)
    ///      · 진자처럼 호를 그림: 앞·뒤 끝에서 높고 몸 옆을 지날 때 가장 낮음
    ///      · 앞으로 올 때 팔꿈치가 더 굽고 손이 몸 가운데로 들어오며, 손목이 살짝 돌아감
    ///      · 스프링으로 따라가서 끝에서 살짝 늦게 멈추고 되돌아옴 (팔의 무게감)
    ///      · 실제 달리는 속도에 비례 (막 출발하거나 느려지면 작게)
    ///  - 숨기: 양손 (주먹 쥔 손이 보임) / 먹기: 먹는 손(오른손)은 항상 보임
    /// 팔 모델의 "RightArm" / "LeftArm" (어깨 기준 빈 오브젝트)을 움직인다. 없으면(진짜 에셋 등) 아무것도 안 함.
    /// Player 에 붙인다. 손에 든 아이템(HeldItemView)보다 먼저 계산되도록 실행 순서를 앞당김.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class ArmMotion : MonoBehaviour
    {
        public string rightArmName = "RightArm";
        public string leftArmName = "LeftArm";
        [Tooltip("걸을 때 화면에 남길 손 (기본 = 왼손, 손전등)")] public WalkHand walkVisibleHand = WalkHand.Left;

        [Header("내린 팔 (화면 밖)")]
        public Vector3 loweredOffset = new Vector3(0f, -0.3f, -0.14f);
        public float loweredPitch = 40f;
        [Tooltip("팔을 올리고 내리는 속도")] public float raiseSpeed = 5f;

        [Header("팔 간격 (평소 자세)")]
        [Tooltip("두 팔을 바깥으로 벌리는 거리 (m, 한쪽). 클수록 어깨너비에 가깝게 벌어짐")] public float armSpread = 0.06f;
        [Tooltip("벌린 팔의 손끝 방향 (도, +바깥). 손목 꺾임은 FirstPersonArmsRig 가 자동으로 풀어 줌")] public float armSpreadYaw = 0f;

        [Header("걸을 때 손 흔들림")]
        [Tooltip("발걸음마다 두 손이 앞뒤로 엇갈리는 거리 (m)")] public float walkSwing = 0.006f;
        [Tooltip("발걸음마다 손목이 끄덕이는 각도 (도)")] public float walkSwingPitch = 1.5f;

        [Header("달리기 팔 흔들기")]
        [Tooltip("발걸음 정보가 없을 때 쓰는 흔들기 속도 (라디안/초)")] public float swingFrequency = 12f;
        [Tooltip("앞뒤로 움직이는 거리")] public float swingForward = 0.05f;
        [Tooltip("앞으로 갈 때 올라오고 뒤로 갈 때 내려가는 높이")] public float swingLift = 0.035f;
        [Tooltip("진자 호: 앞·뒤 끝에서 손이 올라가는 높이 (몸 옆을 지날 때가 가장 낮음)")] public float swingArc = 0.018f;
        [Tooltip("앞으로 갈 때 손이 들리는 각도")] public float swingPitch = 12f;
        [Tooltip("앞으로 올 때 팔꿈치가 더 굽어 손끝이 더 들리는 각도 (도)")] public float swingFlex = 10f;
        [Tooltip("앞으로 올 때 손이 몸 가운데를 향하는 각도 (도)")] public float swingCross = 8f;
        [Tooltip("흔들 때 손목이 안팎으로 도는 각도 (도)")] public float swingRoll = 6f;
        [Tooltip("달릴 때 팔 전체 위치 (몸쪽으로 붙임)")] public Vector3 runOffset = new Vector3(0f, -0.035f, -0.015f);
        [Tooltip("달릴 때 양팔을 바깥으로 벌리는 거리 (m, 한쪽)")] public float runSpread = 0.075f;
        [Tooltip("달릴 때 팔꿈치가 바깥으로 벌어지는 각도 (도)")] public float runSpreadYaw = 10f;
        [Tooltip("달릴 때 손전등 든 손(walkVisibleHand)의 흔들기 크기 배수. 작을수록 손전등을 앞으로 든 채 뛰어 화면에서 안 사라짐")]
        [Range(0f, 1f)] public float visibleHandSwing = 0.3f;
        [Tooltip("앞으로 흔들 때 손이 몸 가운데 쪽으로 살짝 들어오는 거리 (실제 달리기의 대각선 스윙)")] public float swingInward = 0.025f;

        [Header("손 위치 (진짜 사람처럼 몸 가까이)")]
        [Tooltip("두 손을 몸 쪽으로 당기는 거리 (m)")] public float handPullBack = 0.06f;
        [Tooltip("두 손을 내리는 거리 (m)")] public float handLower = 0.015f;

        [Header("손전등 쥐기 (손등이 위, 손가락이 몸통을 감싸고 엄지 쪽으로 불빛)")]
        [HideInInspector] public bool flashlightFistGrip = true; // 예전 스위치 (씬 호환용, 안 씀)
        [Tooltip("실험 기능: 손전등을 손바닥을 가로질러 위에서 감싸 쥠. 현재 팔 모델에선 손이 화면 밖으로 나가 꺼 둠 (기본 = 손가락 방향으로 쥠)")]
        public bool experimentalOverhandGrip = false;
        [Tooltip("불빛이 수평에서 아래로 향하는 각도 (도)")] public float overhandLightPitch = 0f;
        [Tooltip("불빛이 몸 안쪽으로 향하는 각도 (도)")] public float overhandLightInward = 10f;
        [HideInInspector] public float overhandPalmInward = 40f; // 예전 값 (씬 호환용, 안 씀 — 손바닥 방향은 팔뚝에 맞춰 자동)
        [Tooltip("손전등 몸통이 손바닥을 가로지르며 손가락 쪽(검지 뿌리)으로 기운 각도 (도). 실제로는 새끼 아래 → 검지 뿌리로 비스듬히 쥠")]
        [Range(0f, 70f)] public float overhandBarrelDiagonal = 45f;
        [Tooltip("쥔 손 위치 보정 (m, x = 몸 안쪽, y = 위, z = 앞)")] public Vector3 overhandGripOffset = new Vector3(0.01f, 0.01f, 0f);

        [Header("손전등 정면 겨누기")]
        [Tooltip("손전등(과 든 손)이 화면 정면을 보도록 손을 최소한만 돌림")] public bool aimFlashlightForward = true;
        [Tooltip("정면에서 화면 가운데 쪽으로 기우는 각도 (도)")] public float flashlightAimInward = 3f;
        [Tooltip("정면에서 아래로 기우는 각도 (도)")] public float flashlightAimDown = 2f;
        [Tooltip("달릴 때 겨누기 세기 (0 = 달릴 땐 팔 흔들림 그대로)")] [Range(0f, 1f)] public float flashlightAimWhileRunning = 0.5f;

        [Header("달릴 때 오른팔 (실제 달리기처럼)")]
        [Tooltip("오른팔 흔들기 크기 배수 (앞뒤·위아래·팔꿈치)")] public float rightRunSwingScale = 1.5f;
        [Tooltip("뒤로 흔들 때 손이 더 내려가 화면 밖으로 빠지는 거리 (m)")] public float runBackDrop = 0.035f;
        [Tooltip("앞으로 올 때 손이 화면 가운데·위로 더 들어오는 거리 (m)")] public float runFrontRise = 0.02f;

        [Header("팔의 무게감 (스프링)")]
        [Tooltip("팔이 목표 자세를 따라가는 빠르기 (Hz). 낮을수록 묵직하게 늦게 따라옴")] public float armSpringFrequency = 6.5f;
        [Tooltip("감쇠 (1 = 튕김 없음, 낮을수록 끝에서 살짝 넘어갔다 돌아옴)")] [Range(0.2f, 1f)] public float armSpringDamping = 0.6f;

        private PlayerController _controller;
        private PlayerOutfit _outfit;
        private PlayerHiding _hiding;
        private ItemUser _itemUser;
        private HeldItemView _held;

        private GameObject _bound;
        private Transform _right, _left;
        private Vector3 _rPos, _lPos;
        private Quaternion _rRot, _lRot;
        private float _rRaise = 1f, _lRaise = 1f, _run, _phase, _speed01, _walk;
        private ArmSpring _rSpring, _lSpring;
        private bool _wasActive;

        // 손전등 주먹 쥐기
        private FirstPersonArmsRig _rig;
        private int _bindFrame;
        private float _grip;
        private float _aim;
        private float _chir = 1f, _gripSettle, _gripBad;
        private bool _chirKnown, _gripFrozen, _gripBroken;
        private Quaternion _gripG = Quaternion.identity;

        /// <summary>0~1: 손전등을 주먹으로 쥔 정도 (HeldItemView·HandPoseDriver 가 손전등 방향·손가락에 사용)</summary>
        public float FlashlightGripBlend { get { return _grip; } }

        /// <summary>0~1 달리기 흔들기 정도 (HUD·사운드 연동용)</summary>
        public float RunBlend { get { return _run; } }

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _outfit = GetComponent<PlayerOutfit>();
            _hiding = GetComponent<PlayerHiding>();
            _itemUser = GetComponent<ItemUser>();
            _held = GetComponent<HeldItemView>();
        }

        private void Bind(GameObject arms)
        {
            _bound = arms;
            _right = arms != null ? FindDeep(arms.transform, rightArmName) : null;
            _left = arms != null ? FindDeep(arms.transform, leftArmName) : null;
            if (_right != null) { _rPos = _right.localPosition; _rRot = _right.localRotation; }
            if (_left != null) { _lPos = _left.localPosition; _lRot = _left.localRotation; }
            _rSpring = default(ArmSpring);
            _lSpring = default(ArmSpring);
            _rig = arms != null ? arms.GetComponent<FirstPersonArmsRig>() : null;
            _bindFrame = Time.frameCount;
            _chirKnown = false; _gripFrozen = false; _gripBroken = false; _gripSettle = 0f; _gripBad = 0f;
            _gripG = Quaternion.identity;
        }

        private void LateUpdate()
        {
            GameObject arms = _outfit != null ? _outfit.ArmsInstance : null;
            if (arms != _bound) Bind(arms);
            if (_right == null && _left == null) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool locked = _controller != null && _controller.IsMovementLocked;
            bool sprint = _controller != null && _controller.State == MoveState.Sprint && !locked;
            bool hidden = _hiding != null && _hiding.IsHidden;
            bool eating = _itemUser != null && _itemUser.IsUsing;
            bool both = sprint || hidden;

            // 오른손: 아이템을 들고 있을 때(또는 먹는 중·숨은 자세)만 화면에 보임.
            //  빈손이면 걷기·달리기 중에도 화면 밖으로 내려 둠 → 화면엔 '무엇을 들고 있는지'만 보임
            bool rightHasItem = _held != null && _held.RightHolding;
            float rTarget = (hidden || eating || rightHasItem) ? 1f : 0f;
            float lTarget = (both || walkVisibleHand == WalkHand.Left) ? 1f : 0f;
            _rRaise = Mathf.MoveTowards(_rRaise, rTarget, raiseSpeed * dt);
            _lRaise = Mathf.MoveTowards(_lRaise, lTarget, raiseSpeed * dt);
            _run = Mathf.MoveTowards(_run, sprint ? 1f : 0f, 4f * dt);

            // 실제 속도: 달리기 흔들기 크기 (출발·감속 중엔 작게), 걷기 흔들림 크기
            float speed = _controller != null ? _controller.HorizontalVelocity.magnitude : 0f;
            float sprintSpeed = _controller != null ? Mathf.Max(0.1f, _controller.sprintSpeed) : 5.5f;
            float walkSpeed = _controller != null ? Mathf.Max(0.1f, _controller.walkSpeed) : 2.2f;
            bool grounded = _controller == null || _controller.IsGrounded;
            _speed01 = Mathf.Lerp(_speed01, Mathf.Clamp01(Mathf.InverseLerp(walkSpeed * 0.6f, sprintSpeed, speed)), 1f - Mathf.Exp(-8f * dt));
            _walk = Mathf.Lerp(_walk, grounded && !sprint && !locked ? Mathf.Clamp01(speed / walkSpeed) : 0f, 1f - Mathf.Exp(-8f * dt));

            AdvancePhase(dt, sprintSpeed, speed);

            float runAmt = _run * Mathf.Lerp(0.35f, 1f, _speed01);
            float rSwing = walkVisibleHand == WalkHand.Right ? visibleHandSwing : rightRunSwingScale;
            float lSwing = walkVisibleHand == WalkHand.Left ? visibleHandSwing : 1f;

            // 목표 흔들림 → 스프링으로 따라감 (무게감)
            Vector3 rp, re, lp, le;
            SwingTarget(_phase, 1f, rSwing, runAmt, out rp, out re);
            SwingTarget(_phase + Mathf.PI, -1f, lSwing, runAmt, out lp, out le); // 반대 박자
            float omega = 2f * Mathf.PI * armSpringFrequency;
            _rSpring.Step(rp, re, omega, armSpringDamping, dt);
            _lSpring.Step(lp, le, omega, armSpringDamping, dt);

            if (_right != null) Apply(_right, _rPos, _rRot, Smooth(_rRaise), _run, 1f, _rSpring.pos, _rSpring.euler);
            if (_left != null)
            {
                Apply(_left, _lPos, _lRot, Smooth(_lRaise), _run, -1f, _lSpring.pos, _lSpring.euler);
                // 손전등 쥐기 (안정 버전):
                //  1) 엄지가 어느 쪽인지는 쥐기 전(평소 자세)에 한 번만 판단해 고정
                //  2) 쥐는 자세(카메라 기준 회전)는 처음 잠깐만 팔뚝에 맞춰 다듬고 고정 → 매 프레임 되먹임 없음
                //  3) 손이 손전등에서 떨어지거나 손목이 심하게 꺾이면 자동으로 예전 쥐는 법으로 돌아감
                bool ready = GripReady();
                if (ready && !_chirKnown && _grip <= 0.001f) MeasureChirality();
                bool wantGrip = experimentalOverhandGrip && walkVisibleHand == WalkHand.Left && _held != null && _held.LeftHolding
                                && !hidden && ready && _chirKnown && !_gripBroken;
                _grip = Mathf.MoveTowards(_grip, wantGrip ? 1f : 0f, dt * 4f);
                if (_grip <= 0f) { _gripFrozen = false; _gripSettle = 0f; _gripG = Quaternion.identity; }
                if (_grip > 0f && ready)
                {
                    if (!_gripFrozen)
                    {
                        UpdateGripEstimate();
                        _gripSettle += dt;
                        if (_grip >= 1f && _gripSettle > 0.6f) _gripFrozen = true;
                    }
                    ApplyGripRotation(Smooth(_grip));
                    CheckGripHealth(dt);
                }
                if (_rig != null) _rig.LeftRelaxScale = 1f - Smooth(_grip);

                // 손전등 정면 겨누기 (IK 마지막 단계에서 적용)
                if (_rig != null)
                {
                    GameObject lm = _held != null ? _held.LeftModel : null;
                    bool aim = aimFlashlightForward && lm != null && !hidden && _grip <= 0f && _left.parent != null;
                    _aim = Mathf.MoveTowards(_aim, aim ? 1f : 0f, dt * 3f);
                    _rig.LeftAimWeight = Smooth(_aim) * Mathf.Lerp(1f, flashlightAimWhileRunning, _run);
                    if (lm != null && _left.parent != null)
                    {
                        Transform basis = _left.parent;
                        _rig.LeftAimLocal = lm.transform.localRotation * Vector3.forward; // 손에 든 위치(소켓) 기준 렌즈 방향
                        _rig.LeftAimWorld = Quaternion.AngleAxis(flashlightAimInward, basis.up)
                                            * (Quaternion.AngleAxis(flashlightAimDown, basis.right) * basis.forward);
                    }
                }
            }
        }

        /// <summary>
        /// 흔들기 위상: 발걸음 두 번에 팔 한 번 왕복 (π × 걸음 수). 발 박자를 기준으로 하되
        /// 갑자기 튀지 않게 "기본 속도 + 박자 보정" 으로 부드럽게 따라감 (공중에서도 자연스럽게 계속 흔듦)
        /// </summary>
        private void AdvancePhase(float dt, float sprintSpeed, float speed)
        {
            bool active = _run > 0.01f || _walk > 0.01f;
            float baseOmega;
            if (_controller != null)
                baseOmega = Mathf.Lerp(Mathf.PI / Mathf.Max(0.1f, _controller.walkStepInterval),
                                       Mathf.PI / Mathf.Max(0.1f, _controller.sprintStepInterval), _run);
            else
                baseOmega = swingFrequency * Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(speed / sprintSpeed));

            if (_controller != null && _controller.StepCount > 0 && _controller.IsGrounded && active)
            {
                float target = Mathf.PI * (_controller.StepCount + _controller.StepPhase);
                float err = Mathf.DeltaAngle(_phase * Mathf.Rad2Deg, target * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                if (!_wasActive) _phase = target; // 움직이기 시작: 박자에 바로 맞춤 (아직 흔들림이 0 이라 안 보임)
                else _phase += (baseOmega + Mathf.Clamp(err * 6f, -6f, 6f)) * dt;
            }
            else if (active) _phase += baseOmega * dt; // 공중 등: 같은 빠르기로 계속
            _wasActive = active;
            if (_phase > 1000f) _phase -= 2f * Mathf.PI * 150f; // 큰 수 정밀도 방지
        }

        /// <summary>한쪽 팔의 목표 흔들림 (위치 오프셋, 오일러 각 x=끄덕 y=안팎 z=손목 돌림)</summary>
        private void SwingTarget(float phase, float side, float swingScale, float runAmt, out Vector3 pos, out Vector3 euler)
        {
            float s = Mathf.Sin(phase) * swingScale;
            float front = Mathf.Max(0f, s);
            // 진자 호: 위아래 = 앞으로 갈수록 위 + 양 끝에서 살짝 더 높음, 앞으로 올 땐 몸 가운데로
            float back = Mathf.Max(0f, -s);
            // 앞: 위·가운데로 더 들어옴 / 뒤: 더 내려가 화면 밖으로 (실제 달리기의 팔 궤적)
            Vector3 run = new Vector3(-side * front * (swingInward + runFrontRise * 0.5f),
                                      s * swingLift + s * s * swingArc + front * runFrontRise - back * runBackDrop,
                                      s * swingForward);
            Vector3 runRot = new Vector3(-s * swingPitch - front * swingFlex, -side * front * swingCross, side * s * swingRoll);

            // 걷기: 발걸음마다 두 손이 아주 살짝 엇갈림 (달리기와 같은 위상 → 걷다가 뛰어도 이어짐)
            float w = Mathf.Sin(phase) * _walk;
            Vector3 walk = new Vector3(0f, 0f, w * walkSwing);
            Vector3 walkRot = new Vector3(-w * walkSwingPitch, 0f, 0f);

            pos = run * runAmt + walk;
            euler = runRot * runAmt + walkRot;
        }

        private static float Smooth(float t) { return t * t * (3f - 2f * t); }

        /// <param name="side">오른팔 +1, 왼팔 -1</param>
        private void Apply(Transform arm, Vector3 restPos, Quaternion restRot, float raise, float run, float side, Vector3 swingPos, Vector3 swingEuler)
        {
            float swingScale = side > 0f ? (walkVisibleHand == WalkHand.Right ? visibleHandSwing : 1f)
                                         : (walkVisibleHand == WalkHand.Left ? visibleHandSwing : 1f);
            float spread = Mathf.Lerp(armSpread, runSpread * Mathf.Lerp(0.4f, 1f, swingScale), run); // 작게 흔드는 손은 덜 벌려 화면 안쪽에
            Vector3 basePos = new Vector3(side * spread, -handLower, -handPullBack) + runOffset * run;
            arm.localPosition = restPos + basePos + swingPos + loweredOffset * (1f - raise);
            // 바깥으로 벌리는 회전은 부모 기준 (좌우 반전된 왼팔도 바깥쪽으로)
            float yaw = side * Mathf.Lerp(armSpreadYaw, runSpreadYaw, run) + swingEuler.y;
            arm.localRotation = Quaternion.Euler(0f, yaw, swingEuler.z) * restRot
                                * Quaternion.Euler(loweredPitch * (1f - raise) + swingEuler.x, 0f, 0f);
        }

        private bool GripReady()
        {
            if (_left == null || _rig == null || Time.frameCount <= _bindFrame + 1) return false; // IK 가 한 번은 돌아야 손뼈 위치가 맞음
            var side = _rig.left;
            return side != null && side.handPivot != null && side.socket != null && side.fingers != null && side.fingers.Length >= 13
                   && side.fingers[9] != null && side.fingers[12] != null && _left.parent != null;
        }

        /// <summary>엄지 방향 부호 (+1/-1). 쥐기 전 평소 자세에서 한 번만 잼. HeldItemView 도 같은 값을 씀</summary>
        public float GripChirality { get { return _chirKnown ? _chir : 0f; } }

        private void MeasureChirality()
        {
            var side = _rig.left;
            Transform hp = side.handPivot;
            Vector3 fingers = (hp.TransformPoint(Vector3.forward) - hp.position).normalized;
            Vector3 palm = Vector3.ProjectOnPlane(hp.TransformPoint(Vector3.left) - hp.position, fingers).normalized;
            float dot = Vector3.Dot(Vector3.Cross(fingers, palm), side.fingers[12].position - side.fingers[9].position);
            if (Mathf.Abs(dot) < 1e-5f) return; // 판단이 애매하면 다음 프레임에
            _chir = dot > 0f ? 1f : -1f;
            _chirKnown = true;
        }

        /// <summary>
        /// 쥐는 자세 목표 (팔 모델 부모 = 카메라 기준 회전 _gripG):
        ///  - 렌즈는 화면 앞쪽 (overhandLightInward·overhandLightPitch)
        ///  - 손전등은 손바닥을 비스듬히 가로지름 (overhandBarrelDiagonal): 손가락 뼈 = 렌즈·sin d + q·cos d
        ///  - 손 돌림(q)은 손목이 가장 덜 꺾이도록 실제 팔뚝 방향에 맞춤 → 손등이 보이고 손전등이 팔뚝을 이어감
        /// 고정 전까지 조금씩만 따라가서(되먹임이 튀지 않게) 0.6초 뒤 고정.
        /// </summary>
        private void UpdateGripEstimate()
        {
            var side = _rig.left;
            Transform hp = side.handPivot;
            Transform basis = _left.parent;
            // 지금(쥐기 적용 전) 손 목표 방향, 카메라 기준
            Vector3 fingers = basis.InverseTransformDirection(hp.TransformPoint(Vector3.forward) - hp.position).normalized;
            Vector3 palm = Vector3.ProjectOnPlane(basis.InverseTransformDirection(hp.TransformPoint(Vector3.left) - hp.position), fingers).normalized;
            if (palm.sqrMagnitude < 1e-6f) return;

            Vector3 lens = Quaternion.AngleAxis(overhandLightInward, Vector3.up) * (Quaternion.AngleAxis(overhandLightPitch, Vector3.right) * Vector3.forward);
            Vector3 forearm = side.hand != null && side.lower != null
                ? basis.InverseTransformDirection(side.hand.position - side.lower.position) : Vector3.up;
            Vector3 q = Vector3.ProjectOnPlane(forearm, lens);
            if (q.sqrMagnitude < 1e-6f) q = Vector3.ProjectOnPlane(Vector3.up, lens);
            q.Normalize();
            float d = overhandBarrelDiagonal * Mathf.Deg2Rad;
            Vector3 fingersT = (Mathf.Sin(d) * lens + Mathf.Cos(d) * q).normalized;
            Vector3 palmT = (_chir * Vector3.Cross(lens, q)).normalized;
            if (fingersT.sqrMagnitude < 1e-6f || palmT.sqrMagnitude < 1e-6f) return;

            Quaternion target = Quaternion.LookRotation(fingersT, -palmT) * Quaternion.Inverse(Quaternion.LookRotation(fingers, -palm));
            _gripG = _gripSettle <= 0f ? target : Quaternion.Slerp(_gripG, target, 0.25f);
        }

        /// <summary>왼손 목표를 손바닥 가운데(소켓)를 축으로 _gripG 만큼 돌림 (흔들림은 이미 들어간 상태 그대로 위에 얹음)</summary>
        private void ApplyGripRotation(float w)
        {
            Transform basis = _left.parent;
            Transform sock = _rig.left.socket;
            Quaternion local = Quaternion.Slerp(Quaternion.identity, _gripG, w);
            Quaternion world = basis.rotation * local * Quaternion.Inverse(basis.rotation);
            float ang; Vector3 axis;
            world.ToAngleAxis(out ang, out axis);
            if (ang > 180f) ang -= 360f;
            if (axis.sqrMagnitude > 1e-6f && !float.IsNaN(axis.x) && !float.IsInfinity(axis.x) && Mathf.Abs(ang) > 0.01f)
                _left.RotateAround(sock.position, axis, ang);
            _left.position += basis.TransformVector(overhandGripOffset) * w;
        }

        /// <summary>
        /// 안전장치: 손(손목)이 손전등에서 너무 멀거나 손목이 심하게 꺾인 상태가 이어지면
        /// 이 자세를 포기하고 예전 쥐는 법으로 부드럽게 돌아감 (캐릭터가 망가져 보이는 일이 없게)
        /// </summary>
        private void CheckGripHealth(float dt)
        {
            var side = _rig.left;
            if (side.hand == null || side.lower == null || _grip < 1f) { _gripBad = 0f; return; }
            float reach = Vector3.Distance(side.hand.position, side.socket.position);
            Vector3 forearm = (side.hand.position - side.lower.position).normalized;
            Vector3 fingers = (side.hand.rotation * side.handFwdL).normalized;
            float bend = Vector3.Angle(forearm, fingers);
            bool bad = reach > 0.15f || bend > 70f;
            _gripBad = bad ? _gripBad + dt : 0f;
            if (_gripBad > 0.3f)
            {
                _gripBroken = true;
                Debug.LogWarning("[ArmMotion] 손전등 쥐기 자세가 이 팔 모델에 맞지 않아 기본 쥐는 법으로 돌아갑니다 (손목 " + bend.ToString("0") + "°, 손-손전등 " + reach.ToString("0.00") + "m)");
            }
        }

        /// <summary>
        /// 손전등 몸통 방향 (렌즈 쪽, 월드): 손바닥을 정확히 가로지르는 축(손가락 방향·손바닥 방향 둘 다에 수직)을
        /// 엄지 쪽으로 잡고, 손가락 쪽으로 diagonal 만큼 기울임.
        /// (엄지·새끼 관절 위치는 "어느 쪽이 엄지인지" 부호를 정하는 데만 씀 — 엄지 관절은 손목 가까이 있어 그대로 쓰면 방향이 틀어짐)
        /// </summary>
        public static Vector3 BarrelDirection(Transform handPivot, Transform thumb, Transform pinky, float diagonal, float chirality = 0f)
        {
            Vector3 fingers = (handPivot.TransformPoint(Vector3.forward) - handPivot.position).normalized;
            Vector3 palm = (handPivot.TransformPoint(Vector3.left) - handPivot.position).normalized;
            palm = Vector3.ProjectOnPlane(palm, fingers).normalized;
            Vector3 across = Vector3.Cross(fingers, palm).normalized;
            if (chirality != 0f) across *= chirality;                                         // 고정된 엄지 방향 (안정적)
            else if (Vector3.Dot(across, thumb.position - pinky.position) < 0f) across = -across; // 엄지 쪽으로
            float a = diagonal * Mathf.Deg2Rad;
            return (across * Mathf.Cos(a) + fingers * Mathf.Sin(a)).normalized;
        }

        /// <summary>에디터 미리보기용: 팔 모델 인스턴스에 지정한 상태를 바로 적용 (스프링 없이)</summary>
        public void ApplyPreview(GameObject arms, float rightRaise, float leftRaise, float run, float phase)
        {
            Bind(arms);
            Vector3 rp, re, lp, le;
            float savedWalk = _walk; _walk = 0f;
            SwingTarget(phase, 1f, walkVisibleHand == WalkHand.Right ? visibleHandSwing : 1f, run, out rp, out re);
            SwingTarget(phase + Mathf.PI, -1f, walkVisibleHand == WalkHand.Left ? visibleHandSwing : 1f, run, out lp, out le);
            _walk = savedWalk;
            if (_right != null) Apply(_right, _rPos, _rRot, rightRaise, run, 1f, rp, re);
            if (_left != null) Apply(_left, _lPos, _lRot, leftRaise, run, -1f, lp, le);
        }

        private static Transform FindDeep(Transform root, string childName)
        {
            if (root.name == childName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), childName);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>위치 3축 + 각도 3축 스프링 (프레임 속도와 상관없이 안정적)</summary>
        private struct ArmSpring
        {
            public Vector3 pos, posVel, euler, eulerVel;

            public void Step(Vector3 targetPos, Vector3 targetEuler, float omega, float zeta, float dt)
            {
                for (int i = 0; i < 3; i++)
                {
                    float p = pos[i], pv = posVel[i];
                    Solve(ref p, ref pv, targetPos[i], omega, zeta, dt);
                    pos[i] = p; posVel[i] = pv;
                    float e = euler[i], ev = eulerVel[i];
                    Solve(ref e, ref ev, targetEuler[i], omega, zeta, dt);
                    euler[i] = e; eulerVel[i] = ev;
                }
            }

            private static void Solve(ref float x, ref float v, float target, float omega, float zeta, float dt)
            {
                float f = 1f + 2f * dt * zeta * omega;
                float oo = omega * omega;
                float hoo = dt * oo;
                float hhoo = dt * hoo;
                float detInv = 1f / (f + hhoo);
                float detX = f * x + dt * v + hhoo * target;
                float detV = v + hoo * (target - x);
                x = detX * detInv;
                v = detV * detInv;
            }
        }
    }
}
