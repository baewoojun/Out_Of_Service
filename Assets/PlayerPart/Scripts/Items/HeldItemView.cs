using System.Collections.Generic;
using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 손에 든 아이템 모델 표시.
    ///  - 왼손: 손전등 (손전등을 가지고 있으면 항상)
    ///  - 오른손: 인벤토리에서 선택한 아이템의 heldPrefab (바나나우유, 무전기, 열쇠 …)
    ///  - 회복 아이템을 먹는 동안 오른손 아이템이 입 쪽으로 올라감
    /// 팔 모델(OutfitData.armsPrefab) 안에 "RightHandSocket" / "LeftHandSocket" 이름의 빈 오브젝트가 있으면
    /// 아이템이 그 손을 따라다닌다. 없으면 rightHandAnchor / leftHandAnchor 위치에 고정.
    /// Player 에 붙인다.
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    public class HeldItemView : MonoBehaviour
    {
        [Header("손 위치 (팔 모델에 소켓이 없을 때)")]
        public Transform rightHandAnchor;
        /// <summary>false = 아이템을 골라도 오른손에 모델을 들지 않음 (오른손 자체를 안 씀). 코드 값만 씀</summary>
        [System.NonSerialized] public bool showRightHandItem = false;
        public Transform leftHandAnchor;
        public string rightSocketName = "RightHandSocket";
        public string leftSocketName = "LeftHandSocket";

        [Header("손전등 모델 (왼손)")]
        public GameObject flashlightModelPrefab;

        [Header("먹는 동작")]
        [Tooltip("먹을 때 오른손 아이템이 이동할 위치 (손 기준 로컬 오프셋)")]
        public Vector3 eatOffset = new Vector3(-0.17f, 0.17f, -0.3f);
        public Vector3 eatRotation = new Vector3(-40f, 0f, 0f);

        private PlayerInventory _inventory;
        private ItemUser _itemUser;
        private Flashlight _flashlight;
        private PlayerOutfit _outfit;
        private FirstPersonView _view;

        // 손 소켓을 따라다니는 홀더 (ArmsAnchor 아래에 있으므로 옷이 바뀌어도 삭제되지 않음)
        private Transform _rightHolder;
        private Transform _leftHolder;
        private Transform _rightSocket;
        private Transform _leftSocket;

        private readonly Dictionary<ItemData, GameObject> _cache = new Dictionary<ItemData, GameObject>();
        private GameObject _currentRight;
        private ItemData _shown;
        private GameObject _flashlightModel;
        private float _eatBlend;

        /// <summary>오른손에 아이템을 들고 있는지 (손가락 자세용)</summary>
        public bool RightHolding { get { return _currentRight != null && _currentRight.activeSelf; } }
        /// <summary>왼손에 손전등을 들고 있는지</summary>
        public bool LeftHolding { get { return _flashlightModel != null && _flashlightModel.activeSelf; } }
        /// <summary>지금 오른손에 보이는 아이템 모델 (없으면 null) — 거울 속 몸이 복제해서 듦</summary>
        public GameObject RightModel { get { return RightHolding ? _currentRight : null; } }
        /// <summary>지금 왼손에 보이는 손전등 모델 (없으면 null)</summary>
        public GameObject LeftModel { get { return LeftHolding ? _flashlightModel : null; } }

        /// <summary>오른손 아이템이 바뀜 (손을 폈다가 다시 쥐는 동작용)</summary>
        public event System.Action RightItemSwapped;

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
            _itemUser = GetComponent<ItemUser>();
            _outfit = GetComponent<PlayerOutfit>();
            _flashlight = GetComponentInChildren<Flashlight>();
            _view = GetComponentInChildren<FirstPersonView>();

            _rightHolder = MakeHolder("RightHeld", rightHandAnchor);
            _leftHolder = MakeHolder("LeftHeld", leftHandAnchor);
        }

        private Transform MakeHolder(string holderName, Transform anchor)
        {
            var t = new GameObject(holderName).transform;
            Transform parent = anchor != null ? anchor.parent : transform;
            t.SetParent(parent, false);
            if (anchor != null) t.SetPositionAndRotation(anchor.position, anchor.rotation);
            return t;
        }

        private void OnEnable()
        {
            _inventory.onChanged.AddListener(Refresh);
            _inventory.onSelectedChanged.AddListener(OnSelected);
            if (_outfit != null) _outfit.onOutfitChanged.AddListener(OnOutfitChanged);
        }

        private void OnDisable()
        {
            _inventory.onChanged.RemoveListener(Refresh);
            _inventory.onSelectedChanged.RemoveListener(OnSelected);
            if (_outfit != null) _outfit.onOutfitChanged.RemoveListener(OnOutfitChanged);
        }

        private void Start()
        {
            FindSockets();
            Refresh();
        }

        private void OnSelected(int _) { Refresh(); }

        private void OnOutfitChanged(OutfitData _)
        {
            FindSockets();
        }

        private void FindSockets()
        {
            GameObject arms = _outfit != null ? _outfit.ArmsInstance : null;
            _rightSocket = arms != null ? FindDeep(arms.transform, rightSocketName) : null;
            _leftSocket = arms != null ? FindDeep(arms.transform, leftSocketName) : null;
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

        /// <summary>선택 슬롯/인벤토리가 바뀔 때 오른손 모델 갱신</summary>
        public void Refresh()
        {
            ItemData selected = _inventory.SelectedItem;
            if (selected != _shown || _currentRight == null)
            {
                bool changed = selected != _shown;
                if (_currentRight != null) _currentRight.SetActive(false);
                _currentRight = null;
                _shown = selected;

                if (showRightHandItem && selected != null && selected.heldPrefab != null)
                {
                    GameObject go;
                    if (!_cache.TryGetValue(selected, out go) || go == null)
                    {
                        go = Instantiate(selected.heldPrefab, _rightHolder, false);
                        PrepareModel(go);
                        _cache[selected] = go;
                    }
                    go.SetActive(true);
                    _currentRight = go;
                }
                if (changed && _currentRight != null && RightItemSwapped != null) RightItemSwapped();
            }

            UpdateFlashlightModel();
            if (_view != null) _view.RefreshLayers();
        }

        private void UpdateFlashlightModel()
        {
            bool has = _flashlight != null && _flashlight.HasFlashlight;
            if (has && _flashlightModel == null && flashlightModelPrefab != null)
            {
                _flashlightModel = Instantiate(flashlightModelPrefab, _leftHolder, false);
                PrepareModel(_flashlightModel);
            }
            if (_flashlightModel != null && _flashlightModel.activeSelf != has) _flashlightModel.SetActive(has);
        }

        private static void PrepareModel(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void LateUpdate()
        {
            // 손 소켓 따라가기
            Follow(_rightHolder, _rightSocket, rightHandAnchor);
            Follow(_leftHolder, _leftSocket, leftHandAnchor);
            FistGripFlashlight();

            // 먹는 동작: 오른손 아이템을 입 쪽으로
            bool eating = _itemUser != null && _itemUser.IsUsing;
            _eatBlend = Mathf.MoveTowards(_eatBlend, eating ? 1f : 0f, Time.deltaTime * 4f);
            if (_currentRight != null && _shown != null && _shown.heldPrefab != null)
            {
                Transform p = _shown.heldPrefab.transform;
                float w = Mathf.SmoothStep(0f, 1f, _eatBlend);
                _currentRight.transform.localPosition = Vector3.Lerp(p.localPosition, p.localPosition + eatOffset, w);
                _currentRight.transform.localRotation = Quaternion.Slerp(p.localRotation, p.localRotation * Quaternion.Euler(eatRotation), w);
            }

            // 손전등 아이템을 줍거나 잃었을 때
            UpdateFlashlightModel();

            // 손전등 빛이 손에 든 손전등 앞(LightPoint)에서 나가도록 위치만 맞춤 (방향은 시선 그대로)
            if (_flashlightModel != null && _flashlightModel.activeInHierarchy && _flashlight != null && _flashlight.spotLight != null)
            {
                if (_lightPoint == null) _lightPoint = FindDeep(_flashlightModel.transform, "LightPoint");
                if (_lightPoint != null) _flashlight.spotLight.transform.position = _lightPoint.position;
            }
        }

        private Transform _lightPoint;

        [Header("손전등 쥐기 (ArmMotion.flashlightFistGrip)")]
        [Tooltip("손바닥 가운데에 올 손전등 위치 (손전등 모델 기준, 렌즈 방향 +Z). 0 = 모델 원점(손잡이 가운데). z 를 키우면 렌즈가 덜 튀어나옴")]
        public Vector3 handleGripPoint = new Vector3(0f, 0f, 0.0f);
        private ArmMotion _armMotion;
        /// <summary>에디터에서 손전등 쥐기 계산값을 1초마다 콘솔에 출력 (문제 확인용)</summary>
        public static bool GripDebug = false;
        private float _lastGripLog;

        /// <summary>
        /// 손전등을 손바닥을 가로질러 위에서 감싸 쥠: 렌즈(+Z)는 엄지 쪽(앞)으로, 꼬리는 새끼손가락 쪽(뒤)으로 나옴.
        /// 실제 손뼈(엄지·새끼 뿌리) 위치로 방향을 정하므로 팔 모델이 바뀌어도 맞음.
        /// 팔 자세가 바뀌는 동안(FlashlightGripBlend) 원래 쥐는 법과 부드럽게 섞음.
        /// </summary>
        private void FistGripFlashlight()
        {
            if (_flashlightModel == null || !_flashlightModel.activeInHierarchy) return;
            if (_armMotion == null) _armMotion = GetComponent<ArmMotion>();
            float w = _armMotion != null ? _armMotion.FlashlightGripBlend : 0f;
            Transform t = _flashlightModel.transform;
            Transform prefabT = flashlightModelPrefab != null ? flashlightModelPrefab.transform : null;
            Vector3 basePos = prefabT != null ? prefabT.localPosition : Vector3.zero;
            Quaternion baseRot = prefabT != null ? prefabT.localRotation : Quaternion.identity;
            t.localPosition = basePos;
            t.localRotation = baseRot;
            if (w <= 0f || _leftSocket == null) return;

            GameObject arms = _outfit != null ? _outfit.ArmsInstance : null;
            FirstPersonArmsRig rig = arms != null ? arms.GetComponent<FirstPersonArmsRig>() : null;
            if (rig == null || rig.left == null || rig.left.handPivot == null || rig.left.fingers == null || rig.left.fingers.Length < 13) return;
            Transform pinky = rig.left.fingers[9], thumb = rig.left.fingers[12];
            if (pinky == null || thumb == null) return;

            Transform hp = rig.left.handPivot;
            Vector3 palm = (hp.TransformPoint(Vector3.left) - hp.position).normalized;
            float diagonal = _armMotion != null ? _armMotion.overhandBarrelDiagonal : 20f;
            float chir = _armMotion != null ? _armMotion.GripChirality : 0f;
            Vector3 toThumb = ArmMotion.BarrelDirection(hp, thumb, pinky, diagonal, chir); // ArmMotion 과 같은 방향·같은 엄지 판단
            if (toThumb.sqrMagnitude < 1e-6f) return;
            palm = Vector3.ProjectOnPlane(palm, toThumb).normalized;
            Quaternion fistRot = Quaternion.LookRotation(toThumb, -palm); // 렌즈 = 엄지 쪽, 위 = 손등 쪽
            Vector3 fistPos = _leftSocket.position - fistRot * handleGripPoint;

            float k = Mathf.SmoothStep(0f, 1f, w);
            t.SetPositionAndRotation(Vector3.Lerp(t.position, fistPos, k), Quaternion.Slerp(t.rotation, fistRot, k));
#if UNITY_EDITOR
            if (GripDebug && Time.unscaledTime - _lastGripLog > 1f)
            {
                _lastGripLog = Time.unscaledTime;
                Transform cam = Camera.main != null ? Camera.main.transform : null;
                System.Func<Vector3, string> C = v => cam != null ? cam.InverseTransformDirection(v).ToString("F2") : v.ToString("F2");
                System.Func<Vector3, string> P = v => cam != null ? cam.InverseTransformPoint(v).ToString("F3") : v.ToString("F3");
                Transform lowerArm = rig.left.lower, handBone = rig.left.hand;
                Debug.Log("[GripDebug] w=" + w.ToString("F2")
                    + " lens(cam)=" + C(t.forward) + " toThumb=" + C(toThumb) + " palm=" + C(palm)
                    + " knuckles=" + C(hp.TransformPoint(Vector3.forward) - hp.position)
                    + " socket=" + P(_leftSocket.position) + " flashPos=" + P(t.position)
                    + " handBone=" + (handBone != null ? P(handBone.position) : "-")
                    + " elbow=" + (lowerArm != null ? P(lowerArm.position) : "-")
                    + " shoulder=" + (rig.left.upper != null ? P(rig.left.upper.position) : "-")
                    + " thumb=" + P(thumb.position) + " pinky=" + P(pinky.position));
            }
#endif
        }

        private static void Follow(Transform holder, Transform socket, Transform fallback)
        {
            if (holder == null) return;
            Transform target = socket != null ? socket : fallback;
            if (target == null) return;
            holder.SetPositionAndRotation(target.position, target.rotation);
        }
    }
}
