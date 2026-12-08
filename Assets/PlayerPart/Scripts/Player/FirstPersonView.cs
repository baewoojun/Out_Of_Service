using UnityEngine;
using UnityEngine.Rendering;
#if true // OOS_URP (이 프로젝트는 URP)
using UnityEngine.Rendering.Universal;
#endif

namespace OutOfService
{
    /// <summary>
    /// 1인칭 팔·손에 든 아이템(뷰모델)을 전용 카메라로 따로 그린다.
    ///  - 벽에 바짝 붙어도 팔이 벽 속으로 파묻혀 보이지 않음
    ///  - 메인 카메라 FOV 와 상관없이 팔이 자연스러운 크기로 보임
    ///  - 걷기/달리기 흔들림(bob), 마우스 움직임 흔들림(sway)
    ///
    /// 사용법: CameraPivot 에 붙이고 viewModelRoot 에 ArmsAnchor 연결.
    /// 프로젝트에 "FirstPerson" 레이어가 있어야 한다 (QA 테스트 씬 만들기 메뉴가 자동 생성).
    /// URP 면 카메라 스택(Overlay), Built-in 이면 깊이만 지우는 두 번째 카메라를 쓴다.
    /// </summary>
    public class FirstPersonView : MonoBehaviour
    {
        public Camera mainCamera;
        [Tooltip("팔·아이템 모델의 부모 (ArmsAnchor). 아래 전부 FirstPerson 레이어로 바뀜")]
        public Transform viewModelRoot;
        public string layerName = "FirstPerson";
        public float viewModelFov = 55f;
        [Tooltip("팔·손 전체 위치 보정 (m). 위로 올리면 작은 Game 창·확대 배율에서도 손이 잘리지 않음")]
        public Vector3 viewModelOffset = new Vector3(0f, 0.05f, 0.01f);

        [Header("흔들림")]
        public float bobAmount = 0.012f;
        public float walkBobSpeed = 9f;
        public float sprintBobSpeed = 14f;
        public float crouchBobSpeed = 6f;
        public float swayAmount = 0.015f;
        public float swaySmooth = 8f;
        [Tooltip("점프·착지 때 팔이 위아래로 출렁이는 정도")] public float jumpKick = 0.004f;

        [Header("숨쉬기 (가만히 서 있을 때)")]
        [Tooltip("평소 숨 쉴 때 팔이 오르내리는 높이 (m)")] public float breathAmount = 0.0035f;
        [Tooltip("평소 숨 빠르기 (초당 횟수). 0.25 = 4초에 한 번")] public float breathRate = 0.25f;
        [Tooltip("숨이 찰 때(스태미나 낮음·탈진) 숨 크기 배수")] public float tiredBreathScale = 3f;
        [Tooltip("숨이 찰 때 숨 빠르기 (초당 횟수)")] public float tiredBreathRate = 0.75f;
        [Tooltip("손이 아주 천천히 떠도는 정도 (m) — 손을 완벽히 고정하는 사람은 없음")] public float idleDrift = 0.0025f;

        public Camera ViewModelCamera { get; private set; }
        public int Layer { get; private set; }

        private PlayerController _controller;
        private PlayerInputReader _input;
        private PlayerStamina _stamina;
        private float _breathPhase, _breathTired, _still;
        private Vector3 _basePos;
        private float _bobTime;
        private float _bobWeight;          // 0~1: 걷기 흔들림이 켜진 정도 (출발·정지 때 서서히)
        private float _bobAmount, _bobLateral = 1f;
        private Vector3 _sway;
        private float _air;      // 공중에서 팔이 뒤처지는 높이
        private float _land;     // 착지 충격 (팔이 아래로 눌림)
        private float _landVel;

        private void Awake()
        {
            if (mainCamera == null) mainCamera = GetComponent<Camera>();
            _controller = GetComponentInParent<PlayerController>();
            if (_controller != null) _controller.Landed += v => _land = -Mathf.Clamp(v * 0.006f, 0.015f, 0.05f);
            _input = GetComponentInParent<PlayerInputReader>();
            _stamina = GetComponentInParent<PlayerStamina>();
            if (viewModelRoot != null) _basePos = viewModelRoot.localPosition;

            Layer = LayerMask.NameToLayer(layerName);
            if (Layer < 0 || mainCamera == null)
            {
                Debug.LogWarning("[FirstPersonView] '" + layerName + "' 레이어가 없어 팔을 일반 카메라로 그립니다. (Project Settings > Tags and Layers 에 추가)");
                return;
            }
            CreateViewModelCamera();
            RefreshLayers();
        }

        private void Start()
        {
            RefreshLayers();
            var outfit = GetComponentInParent<PlayerOutfit>();
            if (outfit != null) outfit.onOutfitChanged.AddListener(_ => RefreshLayers());
        }

        private void CreateViewModelCamera()
        {
            var go = new GameObject("ViewModelCamera");
            go.transform.SetParent(mainCamera.transform, false);
            Camera cam = go.AddComponent<Camera>();
            cam.cullingMask = 1 << Layer;
            cam.fieldOfView = viewModelFov;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 3f;
            cam.allowHDR = mainCamera.allowHDR;
            ViewModelCamera = cam;

            mainCamera.cullingMask &= ~(1 << Layer);

            bool stacked = false;
#if true // OOS_URP (이 프로젝트는 URP)
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)
            {
                var vmData = cam.GetUniversalAdditionalCameraData();
                vmData.renderType = CameraRenderType.Overlay;
                vmData.renderShadows = false;
                var mainData = mainCamera.GetUniversalAdditionalCameraData();
                if (!mainData.cameraStack.Contains(cam)) mainData.cameraStack.Add(cam);
                stacked = true;
            }
#endif
            if (!stacked)
            {
                cam.clearFlags = CameraClearFlags.Depth;
                cam.depth = mainCamera.depth + 1f;
            }
        }

        /// <summary>팔/아이템 모델이 새로 생기면 호출 (PlayerOutfit, HeldItemView 가 자동 호출)</summary>
        public void RefreshLayers()
        {
            if (Layer < 0 || viewModelRoot == null) return;
            SetLayerRecursive(viewModelRoot, Layer);
        }

        private static void SetLayerRecursive(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursive(t.GetChild(i), layer);
        }

        /// <summary>
        /// 숨쉬기: 들숨에 팔이 살짝 올라가고 날숨에 내려옴 (들숨이 조금 짧음). 손은 아주 천천히 떠돎.
        /// 달린 뒤 숨이 차면 크고 빠르게 헐떡이다가 스태미나가 차면서 차분해짐. 걸을 땐 걷기 흔들림에 묻혀 작게.
        /// </summary>
        private Vector3 Breath(float dt)
        {
            float tiredTarget = 0f;
            if (_stamina != null)
                tiredTarget = _stamina.IsExhausted ? 1f : Mathf.Clamp01((0.6f - _stamina.Normalized) / 0.6f);
            _breathTired = Mathf.MoveTowards(_breathTired, tiredTarget, dt * 0.5f);

            bool moving = _controller != null && _controller.State != MoveState.Idle && _controller.State != MoveState.Crouch;
            _still = Mathf.MoveTowards(_still, moving ? 0.3f : 1f, dt * 2f);

            float rate = Mathf.Lerp(breathRate, tiredBreathRate, _breathTired);
            _breathPhase += dt * rate;
            float p = _breathPhase - Mathf.Floor(_breathPhase);
            // 들숨 40% (올라감) · 날숨 60% (내려감)
            float wave = p < 0.4f ? Mathf.SmoothStep(0f, 1f, p / 0.4f) : Mathf.SmoothStep(1f, 0f, (p - 0.4f) / 0.6f);
            float amount = breathAmount * Mathf.Lerp(1f, tiredBreathScale, _breathTired) * _still;

            float t = Time.time * 0.13f;
            Vector3 drift = new Vector3(Mathf.PerlinNoise(t, 3.1f) - 0.5f, Mathf.PerlinNoise(7.7f, t) - 0.5f, 0f) * 2f * idleDrift * _still;
            return new Vector3(0f, (wave - 0.5f) * amount, -wave * amount * 0.4f) + drift; // 들숨에 살짝 몸 쪽으로
        }

        private void LateUpdate()
        {
            if (viewModelRoot == null) return;
            float dt = Time.deltaTime;

            // 걷기 흔들림
            Vector3 bob = Vector3.zero;
            if (_controller != null)
            {
                bool walking = _controller.IsGrounded && _controller.State != MoveState.Idle && !_controller.IsMovementLocked;
                bool sprint = _controller.State == MoveState.Sprint;
                // 달릴 때는 크게, 좌우 흔들림은 거의 없애고 위아래만 (팔은 ArmMotion 이 앞뒤로 흔듦)
                float amountTarget = sprint ? bobAmount * 1.8f : bobAmount;
                float lateralTarget = sprint ? 0.1f : 1f;
                if (walking)
                {
                    // 발걸음 박자에 맞춤: 발이 닿는 순간 가장 낮고, 걸음 중간에 가장 높음. 좌우는 두 걸음에 한 번
                    float stepTime = Mathf.PI * (_controller.StepCount + _controller.StepPhase);
                    if (_bobWeight < 0.01f || Mathf.Abs(_bobTime - stepTime) > 4f)
                    {
                        // 흔들림이 아직 안 보일 때(막 출발)나 박자가 한 걸음 넘게 어긋났을 때만 바로 맞춤
                        _bobTime = stepTime;
                        if (_bobWeight < 0.01f) { _bobAmount = amountTarget; _bobLateral = lateralTarget; }
                    }
                    else _bobTime = Mathf.Lerp(_bobTime, stepTime, 1f - Mathf.Exp(-20f * dt));
                    // 걷기 ↔ 달리기: 크기가 한 번에 바뀌지 않게
                    float k = 1f - Mathf.Exp(-10f * dt);
                    _bobAmount = Mathf.Lerp(_bobAmount, amountTarget, k);
                    _bobLateral = Mathf.Lerp(_bobLateral, lateralTarget, k);
                }
                // 출발·정지: 흔들림을 서서히 키우고 줄임. 멈추면 박자(_bobTime)는 그 자리에 두고 크기만 줄여 손이 툭 끊기지 않음
                _bobWeight = Mathf.MoveTowards(_bobWeight, walking ? 1f : 0f, dt / 0.2f);
                float w = _bobWeight * _bobWeight * (3f - 2f * _bobWeight);
                bob = new Vector3(Mathf.Cos(_bobTime) * _bobAmount * _bobLateral, Mathf.Abs(Mathf.Sin(_bobTime)) * _bobAmount, 0f) * w;
            }

            // 시점 흔들림 (마우스 반대 방향으로 살짝 끌림)
            Vector2 look = _input != null ? _input.Look : Vector2.zero;
            Vector3 targetSway = new Vector3(-look.x, look.y, 0f) * swayAmount;
            targetSway = Vector3.ClampMagnitude(targetSway, swayAmount * 3f);
            _sway = Vector3.Lerp(_sway, targetSway, swaySmooth * dt);

            // 점프: 올라갈 때 팔이 살짝 처지고, 떨어질 때 살짝 들림 / 착지: 아래로 눌렸다가 스프링처럼 복귀
            float airTarget = 0f;
            if (_controller != null && !_controller.IsGrounded)
                airTarget = Mathf.Clamp(-_controller.VerticalVelocity * jumpKick, -0.025f, 0.025f);
            _air = Mathf.Lerp(_air, airTarget, 10f * dt);
            _land = Mathf.SmoothDamp(_land, 0f, ref _landVel, 0.12f);

            viewModelRoot.localPosition = _basePos + viewModelOffset + bob + _sway + new Vector3(0f, _air + _land, 0f) + Breath(dt);
        }
    }
}
