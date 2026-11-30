using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OutOfService
{
    /// <summary>
    /// 1인칭 "진짜 몸" (Mixamo 같은 Humanoid 전신 모델용). 몸 프리팹 루트에 붙인다.
    ///  - 화면용 몸: 머리·팔을 접어서 숨김 → 고개를 숙이면 내 몸통·다리·발이 보임 (팔·손은 1인칭 팔 모델이 담당)
    ///  - 그림자용 몸: 같은 모델을 하나 더 만들어 그림자만 드리움 (머리·팔까지 있는 온전한 그림자)
    ///  - 매 프레임 몸을 카메라 바로 뒤·아래에 맞춤 → 달리기로 몸이 기울거나 앉아도 카메라가 몸 속에 파묻히지 않음
    /// PlayerOutfit 이 그림자용 몸을 ShadowRenderers 로 가져가고, 거울(Mirror)·유리 반사(HideReflection)가 그리는 동안엔
    /// SetMirrorMode 로 그림자용 몸(머리·팔 있음)을 보이게 하고 화면용 몸은 숨긴다.
    /// 거울이 반사를 그리는 동안엔 그림자용 몸의 팔이 1인칭 진짜 팔(FirstPersonArmsRig) 자세를 따라 하고,
    /// 손에 든 아이템(손전등·음식 등)도 복제해 그 손에 쥐어 줌 → 거울 속 내가 1인칭과 같은 물건을 같은 자세로 듦.
    /// </summary>
    [DefaultExecutionOrder(50)] // 1인칭 팔 IK(-45)·손가락(0) 계산 뒤
    public class FirstPersonBody : MonoBehaviour
    {
        [Tooltip("머리 숨기기 (카메라 안에 머리가 보이지 않게)")] public bool hideHead = true;
        [Tooltip("팔 숨기기 (팔·손은 1인칭 팔 모델이 그림)")] public bool hideArms = true;
        [Tooltip("그림자 전용 온전한 몸 만들기")] public bool shadowProxy = true;
        [Tooltip("카메라가 목보다 이만큼 앞에 있게 (m). 크면 내려다볼 때 몸이 덜 보임")] public float backOffset = 0.14f;
        [Tooltip("머리 뼈에서 눈까지 높이 (m)")] public float eyeAboveHead = 0.09f;
        [Tooltip("카메라 높이에 맞추려고 몸을 최대 얼마나 내릴지 (m)")] public float maxSink = 0.3f;
        public float followSpeed = 14f;
        [Tooltip("비우면 플레이어 카메라(PlayerController.cameraPivot)")] public Transform eye;
        [Tooltip("그림자·거울 속 몸의 팔이 1인칭 팔 자세를 따라 함")] public bool copyFirstPersonArms = true;
        [Tooltip("고개를 숙이고 들 때 거울 속 팔이 따라 움직이는 정도 (0 = 안 따라감, 1 = 1인칭 팔과 똑같이)")] [Range(0f, 1f)] public float armPitchFollow = 0.35f;
        [Tooltip("평소 거울 속 팔이 1인칭 자세를 따라 하는 정도. 높을수록 손에 든 물건이 분명히 보임 (먹기 등 아이템 사용 중엔 항상 1)")]
        [Range(0f, 1f)] public float carryFollow = 0.9f;
        [Tooltip("평소엔 팔 전체를 이만큼 더 내려 (도) 팔꿈치를 굽힌 채 허리 앞에 물건을 든 자세로. 먹을 땐 0")]
        [Range(0f, 45f)] public float carryDrop = 22f;
        private ItemUser _itemUser;
        private float _useBlend;
        [Tooltip("발 아래 바닥을 찾는 최대 거리 (m). Skin Width 보다 조금 크게")] public float groundProbe = 0.15f;
        private float _ground;

        private Animator _anim;
        private Transform _model;
        private Transform _head, _lArm, _rArm;
        private GameObject _proxy;
        private readonly List<Animator> _animators = new List<Animator>();
        private Renderer[] _shadowRenderers = new Renderer[0];
        private PlayerDeath _death;
        private PlayerController _pc;
        private Transform _lFoot, _rFoot;
        private readonly bool[] _footDown = new bool[2];
        private readonly float[] _footLow = { float.MaxValue, float.MaxValue };
        [Tooltip("발이 이 높이(m, 가장 낮을 때 기준) 안으로 내려오면 '디뎠다'")] public float footContactHeight = 0.03f;
        private Vector3 _offset;
        private Renderer[] _visible = new Renderer[0];
        private PlayerOutfit _outfit;
        private PlayerHiding _hiding;
        private float _armWeight;
        private readonly float[] _sideW = new float[2];
        private float _drop;
        [Tooltip("거울 속에서 물건 든 팔을 1인칭 자세보다 얼마나 내릴지 (도). 1인칭 팔은 화면에 보이려고 가슴 높이로 들려 있음")]
        [Range(0f, 45f)] public float mirrorArmDrop = 28f;
        private HeldItemView _held;
        private readonly GameObject[] _itemSrc = new GameObject[2];
        private readonly GameObject[] _itemClone = new GameObject[2];
        private readonly List<Renderer> _itemRenderers = new List<Renderer>();
        private bool _mirrorMode;
        private readonly Transform[] _pR = new Transform[18], _pL = new Transform[18]; // 그림자용 몸: 위팔·아래팔·손 + 손가락 15

        /// <summary>몸 애니메이터 전부 (화면용 + 그림자용). PlayerBodyAnimator 가 같은 값을 넣어 동기화</summary>
        public List<Animator> Animators { get { Init(); return _animators; } }
        /// <summary>그림자·반사용 (머리·팔 있는 온전한 몸)</summary>
        public Renderer[] ShadowRenderers { get { Init(); return _shadowRenderers; } }

        private bool _init;

        private void Awake() { Init(); }

        private void Init()
        {
            if (_init) return;
            _init = true;
            _anim = GetComponentInChildren<Animator>();
            if (_anim == null || !_anim.isHuman) { enabled = false; return; }
            _model = _anim.transform;
            _head = _anim.GetBoneTransform(HumanBodyBones.Head);
            _lArm = _anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _rArm = _anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _lFoot = _anim.GetBoneTransform(HumanBodyBones.LeftFoot);
            _rFoot = _anim.GetBoneTransform(HumanBodyBones.RightFoot);
            _animators.Add(_anim);

            Renderer[] visible = _model.GetComponentsInChildren<Renderer>(true);
            _visible = visible;
            if (shadowProxy && Application.isPlaying)
            {
                _proxy = Instantiate(_model.gameObject, transform, false);
                _proxy.name = "ShadowProxy";
                _proxy.transform.localPosition = _model.localPosition;
                _proxy.transform.localRotation = _model.localRotation;
                Animator pa = _proxy.GetComponent<Animator>();
                if (pa != null) { _animators.Add(pa); MapArm(pa, false, _pR); MapArm(pa, true, _pL); }
                _shadowRenderers = _proxy.GetComponentsInChildren<Renderer>(true);
                foreach (var r in visible) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else
            {
                _shadowRenderers = visible;
            }

            _death = GetComponentInParent<PlayerDeath>();
            _pc = GetComponentInParent<PlayerController>();
            _outfit = GetComponentInParent<PlayerOutfit>();
            _hiding = GetComponentInParent<PlayerHiding>();
            _held = GetComponentInParent<HeldItemView>();
            _itemUser = GetComponentInParent<ItemUser>();
            if (eye == null)
            {
                var pc = GetComponentInParent<PlayerController>();
                if (pc != null) eye = pc.cameraPivot;
            }
            Mask();
        }

        private void Mask()
        {
            Vector3 tiny = Vector3.one * 0.0001f;
            if (hideHead && _head != null) _head.localScale = tiny;
            if (hideArms && _lArm != null) _lArm.localScale = tiny;
            if (hideArms && _rArm != null) _rArm.localScale = tiny;
        }

        private void LateUpdate()
        {
            if (_model == null) return;
            Mask(); // 애니메이터가 크기를 건드리지 않지만, 혹시 몰라 매 프레임
            if (eye == null || _head == null) return;
            if (_death != null && _death.IsDead) return; // 쓰러지는 동안은 그 자리에

            DetectFootsteps();
            Align(Time.deltaTime);
            CopyArms(Time.deltaTime);
        }

        /// <summary>거울·반사 카메라가 그리는 동안: 머리·팔 있는 몸을 보이고, 머리 없는 화면용 몸은 숨김</summary>
        public void SetMirrorMode(bool on)
        {
            Init();
            if (_proxy == null) return;
            foreach (var r in _visible) if (r != null) r.forceRenderingOff = on;
            foreach (var r in _shadowRenderers) if (r != null) r.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
            _mirrorMode = on;
            ApplyItemVisibility();
        }

        // 복제 아이템: 거울(반사 카메라)에만 보이고 평소 화면·그림자에는 안 나옴 (손전등 빛을 가리지 않게)
        private void ApplyItemVisibility()
        {
            bool show = _mirrorMode && _armWeight > 0.5f;
            foreach (var r in _itemRenderers)
                if (r != null)
                {
                    r.forceRenderingOff = !show;
                    r.shadowCastingMode = show ? ShadowCastingMode.On : ShadowCastingMode.Off;
                }
        }

        /// <summary>1인칭 손에 든 아이템을 거울 속 몸의 손에 같은 위치·방향으로 복제</summary>
        private void MirrorHeldItems(FirstPersonArmsRig rig)
        {
            if (_held == null || rig == null) return;
            SyncItem(0, _held.RightModel, rig.right.hand, _pR[2]);
            SyncItem(1, _held.LeftModel, rig.left.hand, _pL[2]);
        }

        private void SyncItem(int i, GameObject src, Transform fpHand, Transform proxyHand)
        {
            if (src != _itemSrc[i])
            {
                if (_itemClone[i] != null) Destroy(_itemClone[i]);
                _itemClone[i] = null;
                _itemSrc[i] = src;
                if (src != null) _itemClone[i] = MakeClone(src);
                _itemRenderers.Clear();
                foreach (var c in _itemClone) if (c != null) _itemRenderers.AddRange(c.GetComponentsInChildren<Renderer>(true));
                ApplyItemVisibility();
            }
            GameObject clone = _itemClone[i];
            if (clone == null || fpHand == null || proxyHand == null) return;
            if (clone.activeSelf != src.activeInHierarchy) clone.SetActive(src.activeInHierarchy);
            // 1인칭 손 기준 아이템 위치·방향 → 거울 속 몸의 손 기준으로 옮김 (먹는 동작도 그대로 따라감)
            Quaternion inv = Quaternion.Inverse(fpHand.rotation);
            Vector3 relPos = inv * (src.transform.position - fpHand.position);
            Quaternion relRot = inv * src.transform.rotation;
            clone.transform.SetPositionAndRotation(proxyHand.position + proxyHand.rotation * relPos, proxyHand.rotation * relRot);
            clone.transform.localScale = src.transform.lossyScale;
        }

        private GameObject MakeClone(GameObject src)
        {
            var clone = Instantiate(src);
            clone.name = src.name + " (Mirror)";
            clone.transform.SetParent(null, true);
            int layer = _proxy != null ? _proxy.layer : gameObject.layer; // 1인칭 전용 레이어 → 몸과 같은 레이어 (반사 카메라에 보이게)
            foreach (var t in clone.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            foreach (var c in clone.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var l in clone.GetComponentsInChildren<Light>(true)) Destroy(l);
            foreach (var a in clone.GetComponentsInChildren<AudioSource>(true)) Destroy(a);
            foreach (var m in clone.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(m);
            return clone;
        }

        private void OnDestroy()
        {
            foreach (var c in _itemClone) if (c != null) Destroy(c);
        }

        private static readonly HumanBodyBones[] RightBones =
        {
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal,
            HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal,
            HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal,
            HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal,
            HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal,
        };
        private static readonly HumanBodyBones[] LeftBones =
        {
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal,
            HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal,
            HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal,
            HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal,
            HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal,
        };

        private static void MapArm(Animator a, bool left, Transform[] into)
        {
            HumanBodyBones[] b = left ? LeftBones : RightBones;
            for (int i = 0; i < b.Length; i++) into[i] = a.GetBoneTransform(b[i]);
        }

        /// <summary>그림자용 몸 팔 = 1인칭 팔 자세 (고개 숙임은 일부만 따라감). 숨기·사망 중엔 원래 애니메이션</summary>
        private void CopyArms(float dt)
        {
            if (_proxy == null || !copyFirstPersonArms) return;
            GameObject arms = _outfit != null ? _outfit.ArmsInstance : null;
            FirstPersonArmsRig rig = arms != null ? arms.GetComponent<FirstPersonArmsRig>() : null;
            // 거울이 반사를 그릴 때만 (평소 그림자는 원래 걷기 애니메이션 팔 — 들어 올린 팔이 손전등 빛을 가리지 않게)
            bool want = rig != null && Mirror.AnyActive && !(_hiding != null && _hiding.IsHidden);
            _armWeight = Mathf.MoveTowards(_armWeight, want ? 1f : 0f, 4f * dt);
            ApplyItemVisibility();
            if (_armWeight <= 0f || rig == null) return;

            // 손마다: 물건을 든 손만 1인칭 자세를 따라 하고, 빈손은 원래 애니메이션(편하게 내린 팔)
            bool holdR = _held == null || _held.RightHolding;
            bool holdL = _held == null || _held.LeftHolding;
            _sideW[0] = Mathf.MoveTowards(_sideW[0], holdR ? 1f : 0f, 3f * dt);
            _sideW[1] = Mathf.MoveTowards(_sideW[1], holdL ? 1f : 0f, 3f * dt);

            Vector3 flat = Vector3.ProjectOnPlane(eye.forward, Vector3.up);
            float pitch = flat.sqrMagnitude > 1e-4f ? Vector3.SignedAngle(flat, eye.forward, eye.right) : 0f;
            Quaternion undoPitch = Quaternion.AngleAxis(-pitch * (1f - armPitchFollow), eye.right);
            // 1인칭 팔은 화면에 보이려고 가슴 높이로 들려 있음 → 거울 속에선 어깨 기준으로 내려서 허리 높이에 편하게 듦
            // (달릴 때는 팔을 흔들어야 하니 덜 내림)
            bool sprint = _pc != null && _pc.State == MoveState.Sprint;
            // 평소: 팔꿈치를 굽힌 채 팔 전체를 내려 허리 앞에 물건을 든 자세 (한쪽 팔만 가슴 높이로 드는 어색함 없이, 물건은 잘 보이게)
            float carry = mirrorArmDrop + carryDrop * (1f - _useBlend);
            _drop = Mathf.MoveTowards(_drop, sprint ? mirrorArmDrop * 0.3f : carry, 60f * dt);
            Quaternion drop = Quaternion.AngleAxis(_drop, transform.right);
            // 평소엔 팔을 편하게 내린 애니메이션 자세에 가깝게 (한쪽 팔만 가슴 높이로 들고 있는 어색함 제거).
            // 먹기 등 아이템을 쓰는 동안엔 1인칭 동작을 그대로 따라 함
            bool usingItem = _itemUser != null && _itemUser.IsUsing;
            _useBlend = Mathf.MoveTowards(_useBlend, usingItem ? 1f : 0f, 3f * dt);
            float followR = Mathf.Lerp(carryFollow, 1f, _useBlend); // 먹는 손 = 오른손
            CopySide(rig.right, _pR, drop * undoPitch, _armWeight * _sideW[0] * followR);
            CopySide(rig.left, _pL, drop * undoPitch, _armWeight * _sideW[1] * carryFollow);
            MirrorHeldItems(rig);
        }

        private void CopySide(FirstPersonArmsRig.Side s, Transform[] p, Quaternion offset, float w)
        {
            if (s == null || s.upper == null || p[0] == null || w <= 0f) return;
            Transform[] src = { s.upper, s.lower, s.hand };
            for (int i = 0; i < 3; i++)
                if (p[i] != null && src[i] != null)
                    p[i].rotation = Quaternion.Slerp(p[i].rotation, offset * src[i].rotation, w);
            for (int i = 0; i < 15; i++)
            {
                Transform f = s.fingers != null && i < s.fingers.Length ? s.fingers[i] : null;
                if (f != null && p[3 + i] != null) p[3 + i].localRotation = Quaternion.Slerp(p[3 + i].localRotation, f.localRotation, w);
            }
        }

        /// <summary>발이 내려와 땅에 닿는 순간 → 발소리 (애니메이션 박자 그대로)</summary>
        private void DetectFootsteps()
        {
            if (_pc == null || _lFoot == null || _rFoot == null) return;
            Transform[] feet = { _lFoot, _rFoot };
            for (int i = 0; i < 2; i++)
            {
                float y = _model.InverseTransformPoint(feet[i].position).y;
                // 가장 낮은 높이를 천천히 따라감 (앉기·자세가 바뀌어도 기준이 맞게)
                _footLow[i] = y < _footLow[i] ? y : Mathf.MoveTowards(_footLow[i], y, 0.05f * Time.deltaTime);
                bool down = y < _footLow[i] + footContactHeight;
                bool up = y > _footLow[i] + footContactHeight * 2.5f;
                if (down && !_footDown[i]) { _footDown[i] = true; _pc.NotifyFootContact(); }
                else if (up) _footDown[i] = false;
            }
        }

        /// <summary>
        /// 플레이어 위치(캡슐 바닥)에서 실제 바닥까지 높이 (로컬, 보통 -Skin Width). 공중이면 0.
        /// 계단·경사에서는 바닥이 위에 있을 수도 있지만 몸을 띄우지는 않으므로 0 이하로만.
        /// </summary>
        private float GroundOffset(Transform parent)
        {
            if (_pc != null && !_pc.IsGrounded) { _ground = Mathf.MoveTowards(_ground, 0f, Time.deltaTime); return _ground; }
            int mask = ~0;
            int fp = LayerMask.NameToLayer("FirstPerson");
            if (fp >= 0) mask &= ~(1 << fp);
            RaycastHit hit;
            Vector3 origin = parent.position + Vector3.up * 0.3f;
            float target = 0f;
            if (Physics.Raycast(origin, Vector3.down, out hit, 0.3f + groundProbe, mask, QueryTriggerInteraction.Ignore))
                target = Mathf.Clamp(parent.InverseTransformPoint(hit.point).y, -groundProbe, 0f);
            // 계단 모서리에서 값이 튀지 않게 살짝 부드럽게
            _ground = Mathf.Lerp(_ground, target, 1f - Mathf.Exp(-20f * Time.deltaTime));
            return _ground;
        }

        /// <summary>눈(카메라)이 목 바로 앞에 오도록 몸 전체 위치를 맞춤</summary>
        public void Align(float dt)
        {
            if (eye == null || _head == null) return;
            Transform parent = transform.parent != null ? transform.parent : transform;
            Vector3 fwd = Vector3.ProjectOnPlane(parent.forward, Vector3.up).normalized;
            // 카메라 흔들림(CameraMotion)을 뺀 원래 눈 위치에 맞춤 → 흔들림이 몸을 끌고 다니지 않음
            Vector3 eyePos = (_pc != null && eye == _pc.cameraPivot) ? _pc.StableEyePosition : eye.position;
            Vector3 target = eyePos - fwd * backOffset;
            Vector3 headEye = _head.position + Vector3.up * eyeAboveHead;
            Vector3 deltaWorld = target - headEye;

            // 현재 오프셋을 뺀 "원래" 기준으로 목표 오프셋 계산
            Vector3 deltaLocal = parent.InverseTransformVector(deltaWorld);
            Vector3 goal = _offset + deltaLocal;
            // 발이 실제 바닥에 닿게: CharacterController 는 Skin Width(≈8cm)만큼 떠 있으므로 그만큼 내림.
            // 그보다 위로는 절대 안 올림 (떠 보이지 않게), 눈높이를 맞추려고 내려가는 건 maxSink 까지
            float ground = GroundOffset(parent);
            goal.y = Mathf.Clamp(goal.y, ground - maxSink, ground);
            goal.x = Mathf.Clamp(goal.x, -0.3f, 0.3f);
            goal.z = Mathf.Clamp(goal.z, -0.4f, 0.3f);
            float k = dt <= 0f ? 1f : 1f - Mathf.Exp(-followSpeed * dt);
            _offset = Vector3.Lerp(_offset, goal, k);
            transform.localPosition = _offset;
        }
    }
}
