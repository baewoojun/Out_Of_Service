using System;
using OutOfService.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace OutOfService
{
    /// <summary>
    /// 플레이어 외형(옷) 관리. 시작은 startingOutfit(캐주얼), OutfitLocker 등에서 BeginChange 로 갈아입는다.
    /// 갈아입는 동안은 이동 불가, 죽으면 취소된다.
    /// 다른 팀원은 Current / onOutfitChanged 로 "근무복을 입었는지" 판단 가능
    /// (예: 셀프계산대 괴물이 직원 복장이면 경보를 늦게 울림 등).
    /// </summary>
    public class PlayerOutfit : MonoBehaviour
    {
        [Tooltip("1인칭 팔이 붙을 위치 (CameraPivot 의 자식)")]
        public Transform armsAnchor;
        [Tooltip("전신 모델이 붙을 위치 (Player 의 자식, 발 위치)")]
        public Transform bodyAnchor;
        public OutfitData startingOutfit;
        [Tooltip("전신 모델은 화면에 안 보이고 그림자만 드리우게 (1인칭에서 몸 안쪽이 보이는 문제 방지)")]
        public bool bodyShadowsOnly = true;
        public AudioSource audioSource;

        [Header("이벤트")]
        public UnityEvent<OutfitData> onOutfitChanged = new UnityEvent<OutfitData>();
        public UnityEvent<OutfitData> onChangeStarted = new UnityEvent<OutfitData>();
        public UnityEvent onChangeCanceled = new UnityEvent();

        public OutfitData Current { get; private set; }
        public bool IsChanging { get { return _action.IsRunning; } }
        /// <summary>갈아입기 진행도 0~1 (HUD 진행바용)</summary>
        public float Progress { get { return _action.Progress; } }
        public OutfitData Pending { get; private set; }

        private readonly TimedActionModel _action = new TimedActionModel();
        private PlayerController _controller;
        private PlayerDeath _death;
        private GameObject _armsInstance;
        private GameObject _bodyInstance;
        private Renderer[] _bodyRenderers = new Renderer[0];
        private Action<OutfitData> _onCompleted;

        /// <summary>현재 생성된 1인칭 팔 모델 (손 소켓 찾기용)</summary>
        public GameObject ArmsInstance { get { return _armsInstance; } }
        /// <summary>현재 생성된 전신 모델 (애니메이터 구동용)</summary>
        public GameObject BodyInstance { get { return _bodyInstance; } }

        /// <summary>
        /// 전신 모델 그림자 모드 일시 변경. 거울/유리 반사 카메라가 렌더링하는 동안만 On 으로 바꿔
        /// 반사에는 몸이 보이고 플레이어 화면에는 안 보이게 한다.
        /// </summary>
        public void SetBodyShadowMode(ShadowCastingMode mode)
        {
            for (int i = 0; i < _bodyRenderers.Length; i++)
                if (_bodyRenderers[i] != null) _bodyRenderers[i].shadowCastingMode = mode;
        }

        /// <summary>
        /// 거울·유리 반사 카메라가 그리는 동안 true. 진짜 몸(FirstPersonBody)이면 머리·팔 있는 몸으로 바꿔 보여 주고,
        /// 아니면 전신 모델 그림자 모드를 On 으로.
        /// </summary>
        public void SetMirrorView(bool on)
        {
            FirstPersonBody fp = _bodyInstance != null ? _bodyInstance.GetComponent<FirstPersonBody>() : null;
            if (fp != null && fp.enabled) { fp.SetMirrorMode(on); return; }
            SetBodyShadowMode(on ? ShadowCastingMode.On : DefaultBodyMode);
        }

        public ShadowCastingMode DefaultBodyMode
        {
            get { return bodyShadowsOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On; }
        }

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _death = GetComponent<PlayerDeath>();
            _action.Completed += OnChangeCompleted;
            _action.Canceled += OnChangeCanceled;
        }

        private void OnEnable()
        {
            if (_death != null) _death.onDied.AddListener(OnDied);
        }

        private void OnDisable()
        {
            if (_death != null) _death.onDied.RemoveListener(OnDied);
            _action.Cancel();
        }

        private void Start()
        {
            if (Current == null && startingOutfit != null) Equip(startingOutfit);
        }

        private void Update()
        {
            if (_action.IsRunning) _action.Tick(Time.deltaTime);
        }

        /// <summary>
        /// 시간을 들여 갈아입기 시작. 완료되면 onCompleted(이전 옷) 호출.
        /// </summary>
        public bool BeginChange(OutfitData outfit, float duration, Action<OutfitData> onCompleted)
        {
            if (outfit == null || outfit == Current || IsChanging) return false;
            var itemUser = GetComponent<ItemUser>();
            if (itemUser != null && itemUser.IsUsing) return false;

            Pending = outfit;
            _onCompleted = onCompleted;
            if (_controller != null) _controller.LockMovement(this);
            if (audioSource != null && outfit.changeClip != null) audioSource.PlayOneShot(outfit.changeClip);
            onChangeStarted.Invoke(outfit);
            _action.Start(duration);
            return true;
        }

        /// <summary>즉시 갈아입기 (시작 복장, 컷신, 세이브 로드용)</summary>
        public void Equip(OutfitData outfit)
        {
            if (outfit == null) return;
            if (_armsInstance != null) Destroy(_armsInstance);
            if (_bodyInstance != null) Destroy(_bodyInstance);

            _armsInstance = Spawn(outfit.armsPrefab, armsAnchor);
            _bodyInstance = Spawn(outfit.bodyPrefab, bodyAnchor);
            if (_armsInstance != null)
            {
                // 1인칭 팔은 그림자를 만들지 않음 (손전등 빛을 가리거나 바닥에 이상한 그림자가 생기는 것 방지)
                foreach (var r in _armsInstance.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }
            // 진짜 몸(FirstPersonBody)이면 화면용 몸은 그대로 보이고, 그림자·반사는 그림자용 몸이 담당
            FirstPersonBody fpBody = _bodyInstance != null ? _bodyInstance.GetComponent<FirstPersonBody>() : null;
            if (fpBody != null && fpBody.enabled) _bodyRenderers = fpBody.ShadowRenderers;
            else _bodyRenderers = _bodyInstance != null ? _bodyInstance.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            SetBodyShadowMode(DefaultBodyMode);

            Current = outfit;
            onOutfitChanged.Invoke(outfit);
        }

        public void CancelChange()
        {
            _action.Cancel();
        }

        private GameObject Spawn(GameObject prefab, Transform anchor)
        {
            if (prefab == null || anchor == null) return null;
            GameObject go = Instantiate(prefab, anchor, false);
            // 옷 모델에 콜라이더가 있으면 상호작용 레이·이동을 막으므로 끈다
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            return go;
        }

        private void OnDied()
        {
            if (IsChanging) _action.Cancel();
        }

        private void OnChangeCompleted()
        {
            OutfitData previous = Current;
            OutfitData next = Pending;
            Action<OutfitData> callback = _onCompleted;
            EndChange();
            Equip(next);
            HudMessage.Show(next.displayName + "(으)로 갈아입었다.");
            if (callback != null) callback(previous);
        }

        private void OnChangeCanceled()
        {
            EndChange();
            onChangeCanceled.Invoke();
        }

        private void EndChange()
        {
            if (_controller != null) _controller.UnlockMovement(this);
            Pending = null;
            _onCompleted = null;
        }
    }
}
