using OutOfService.Core;
using UnityEngine;
using UnityEngine.Events;

namespace OutOfService
{
    /// <summary>
    /// 손전등. F = 켜기/끄기, R = 건전지 교체(인벤토리에서 1개 소모).
    /// 배터리가 적으면 깜빡이고, 0이 되면 자동으로 꺼진다.
    /// CameraPivot 자식의 Spot Light 에 붙인다.
    /// </summary>
    public class Flashlight : MonoBehaviour
    {
        public Light spotLight;
        [Tooltip("손전등 아이템. 지정하면 인벤토리에 있을 때만 사용 가능. 비우면 처음부터 소지")]
        public ItemData flashlightItem;
        public ItemData batteryItem;

        [Header("배터리")]
        [HideInInspector] public float secondsPerBattery = 180f; // 예전 값 (씬 호환용, 안 씀 → batteryLifeSeconds 사용)
        [Tooltip("완충 시 켜둘 수 있는 시간(초). 360 = 6분")] public float batteryLifeSeconds = 360f;
        [Range(0f, 1f)] public float startCharge = 1f;
        [Tooltip("건전지 1개당 충전량 (1 = 완충)")] public float rechargePerBattery = 1f;

        [Header("연출")]
        [HideInInspector] public float maxIntensity = 2.5f; // 예전 값 (씬 호환용, 안 씀 → lightBrightness 사용)

        [Header("빛 (밝기·범위·가시거리)")]
        [HideInInspector] public float beamIntensity = 6.5f; // 예전 값 (씬 호환용, 안 씀 → lightBrightness 사용)
        [HideInInspector] public float beamRange = 50f;      // 예전 값 (씬 호환용, 안 씀 → lightReach 사용)
        [HideInInspector] public float lightBrightness = 140f; // 예전 값 (씬 호환용, 안 씀 → beamBrightness)
        [HideInInspector] public float lightReach = 90f;       // 예전 값 (씬 호환용, 안 씀 → beamReach)
        [HideInInspector] public float beamAngle = 70f;        // 예전 값 (씬 호환용, 안 씀 → beamSpread)
        [HideInInspector] public float beamInnerAngle = 38f;   // 예전 값 (씬 호환용, 안 씀 → beamCore)
        // 빛 모양은 코드 값만 씀 (씬에 저장되지 않음 → 팀원이 씬을 저장해도 예전 값으로 덮이지 않음)
        // 쨍한 동그라미 대신 넓고 은은하게: 가운데가 좁고 바깥으로 길게 부드럽게 어두워짐 + 주변을 살짝 밝히는 보조광
        [System.NonSerialized] public float beamBrightness = 55f; // 완충일 때 밝기 (예전 140 → 눈부심 줄임)
        [System.NonSerialized] public float beamReach = 90f;      // 빛이 닿는 최대 거리 (m)
        [System.NonSerialized] public float beamSpread = 95f;     // 빛이 퍼지는 원뿔 각도 (도)
        [System.NonSerialized] public float beamCore = 18f;       // 가장 밝은 가운데 부분 각도 (도). 작을수록 가장자리가 부드럽게 번짐
        [System.NonSerialized] public float fillAngle = 140f;     // 보조광(주변 은은한 빛) 각도 (도)
        [System.NonSerialized] public float fillStrength = 0.22f; // 보조광 밝기 (본 빛 대비)
        [System.NonSerialized] public float fillReach = 20f;      // 보조광이 닿는 거리 (m)
        [Tooltip("이 이하로 떨어지면 깜빡임 시작")] [Range(0f, 1f)] public float flickerThreshold = 0.15f;

        [Header("가까이 비출 때 (얼굴이 시커멓게·옷이 하얗게 타는 것 방지)")]
        [Tooltip("빛에서 이 거리(m) 안에 있는 물체(손전등을 든 손·팔, 그림자용 몸)는 그림자를 만들지 않는다. " +
                 "너무 작으면 손 그림자가 앞을 가려 비춘 대상이 시커멓게 보인다")]
        [Range(0.1f, 2f)] public float shadowNearPlane = 0.6f;
        [Tooltip("이 거리(m)보다 가까운 물체를 비추면 밝기를 줄여 하얗게 타지 않게 한다 (사람 눈이 적응하듯). 0 = 끔")]
        public float closeDimDistance = 4f;
        [Tooltip("코앞을 비출 때 남기는 최소 밝기 비율")]
        [Range(0.02f, 1f)] public float closeDimMinFactor = 0.12f;
        /// <summary>맵 전체가 밝아졌을 때(롯데월드 전원 복구) 손전등이 화면을 하얗게 태우지 않게 줄이는 배율. 1 = 그대로</summary>
        public static float SceneDim = 1f;

        public AudioSource audioSource;
        public AudioClip toggleClip;
        public AudioClip reloadClip;

        public UnityEvent<float> onChargeChanged = new UnityEvent<float>();
        public UnityEvent<bool> onPowerChanged = new UnityEvent<bool>();

        public BatteryModel Battery { get; private set; }
        public bool IsOn { get { return Battery.IsOn; } }
        public float Charge { get { return Battery.Charge; } }

        private PlayerInputReader _input;
        private PlayerInventory _inventory;
        private float _flickerTimer;
        private float _closeFactor = 1f;
        private Light _fill;
        private Transform _playerRoot;
        private int _closeCastMask = ~0;
        private readonly RaycastHit[] _closeHits = new RaycastHit[8];

        private void Awake()
        {
            SceneDim = 1f;
            _input = GetComponentInParent<PlayerInputReader>();
            _inventory = GetComponentInParent<PlayerInventory>();
            if (spotLight == null) spotLight = GetComponent<Light>();
            var controller = GetComponentInParent<PlayerController>();
            _playerRoot = controller != null ? controller.transform : transform.root;
            int firstPerson = LayerMask.NameToLayer("FirstPerson");
            int ignoreRaycast = LayerMask.NameToLayer("Ignore Raycast");
            if (firstPerson >= 0) _closeCastMask &= ~(1 << firstPerson);
            if (ignoreRaycast >= 0) _closeCastMask &= ~(1 << ignoreRaycast);
            ApplyBeamShape();

            Battery = new BatteryModel(batteryLifeSeconds * Difficulty.BatteryLife, startCharge);   // 난이도에 따라 건전지가 오래/짧게 간다
            Battery.ChargeChanged += c => onChargeChanged.Invoke(c);
            Battery.PowerChanged += on =>
            {
                onPowerChanged.Invoke(on);
                if (!on && Battery.IsEmpty) HudMessage.Show("손전등 배터리가 다 됐다. [R] 건전지 교체");
            };
            ApplyLight();
        }

        private void Update()
        {
            if (_input != null)
            {
                if (_input.FlashlightPressed) Toggle();
                if (_input.ReloadPressed) TryReload();
            }
            if (!HasFlashlight) Battery.SetOn(false); // 손전등이 없으면 배터리도 닳지 않음
            Battery.Tick(Time.deltaTime);
            ApplyLight();
        }

        public bool HasFlashlight
        {
            get { return flashlightItem == null || (_inventory != null && _inventory.Has(flashlightItem)); }
        }

        public void Toggle()
        {
            if (!HasFlashlight) return;
            if (!Battery.IsOn && Battery.IsEmpty)
            {
                HudMessage.Show("배터리가 없다. [R] 건전지 교체");
                return;
            }
            Battery.Toggle();
            if (audioSource != null && toggleClip != null) audioSource.PlayOneShot(toggleClip);
        }

        public bool TryReload()
        {
            if (!HasFlashlight || batteryItem == null || _inventory == null) return false;
            if (Battery.Charge >= 0.99f) { HudMessage.Show("배터리가 충분하다."); return false; }
            if (!_inventory.Remove(batteryItem, 1)) { HudMessage.Show("건전지가 없다."); return false; }

            Battery.Recharge(rechargePerBattery);
            if (audioSource != null && reloadClip != null) audioSource.PlayOneShot(reloadClip);
            return true;
        }

        /// <summary>범위·각도를 스크립트 값으로 맞춤 (씬·프리팹에 저장된 예전 값보다 우선)</summary>
        private void ApplyBeamShape()
        {
            if (spotLight == null) return;
            spotLight.range = beamReach;
            spotLight.spotAngle = beamSpread;
            spotLight.innerSpotAngle = Mathf.Min(beamCore, beamSpread);
            spotLight.shadowNearPlane = shadowNearPlane;

            // 보조광: 본 빛 둘레를 넓고 약하게 밝혀서 빛 경계가 또렷한 동그라미로 보이지 않게 (그림자 없음)
            if (_fill == null && fillStrength > 0f)
            {
                var go = new GameObject("Flashlight Soft Fill");
                go.layer = spotLight.gameObject.layer;
                go.transform.SetParent(spotLight.transform, false);
                _fill = go.AddComponent<Light>();
                _fill.type = LightType.Spot;
                _fill.shadows = LightShadows.None;
                _fill.color = spotLight.color;
                _fill.cullingMask = spotLight.cullingMask;
                _fill.renderMode = LightRenderMode.ForcePixel;
            }
            if (_fill != null)
            {
                _fill.range = fillReach;
                _fill.spotAngle = fillAngle;
                _fill.innerSpotAngle = 0f;
            }
        }

        /// <summary>
        /// 빛 정면의 가장 가까운 물체까지 거리로 밝기 배율을 정한다. 스폿라이트 밝기는 거리 제곱으로 줄어드니
        /// 배율을 거리 제곱에 비례시키면 closeDimDistance 안쪽은 거의 같은 밝기로 보인다.
        /// </summary>
        private float CloseDimFactor()
        {
            if (closeDimDistance <= 0.01f) return 1f;
            Transform t = spotLight.transform;
            int n = Physics.SphereCastNonAlloc(t.position, 0.12f, t.forward, _closeHits, closeDimDistance, _closeCastMask, QueryTriggerInteraction.Ignore);
            float nearest = closeDimDistance;
            for (int i = 0; i < n; i++)
            {
                Transform hit = _closeHits[i].transform;
                if (hit == null || (_playerRoot != null && hit.IsChildOf(_playerRoot))) continue;
                if (_closeHits[i].distance < nearest) nearest = _closeHits[i].distance;
            }
            float k = Mathf.Clamp01(nearest / closeDimDistance);
            float target = Mathf.Lerp(closeDimMinFactor, 1f, k * k);
            // 눈이 적응하듯 부드럽게 (갑자기 번쩍이지 않게)
            _closeFactor = Mathf.MoveTowards(_closeFactor, target, Time.deltaTime * 2.5f);
            return _closeFactor;
        }

        private void ApplyLight()
        {
            if (spotLight == null) return;
            bool on = Battery.IsOn && HasFlashlight;
            spotLight.enabled = on;
            if (_fill != null) _fill.enabled = on;
            if (!on) return;

            float intensity = beamBrightness * Mathf.Lerp(0.4f, 1f, Battery.Charge) * CloseDimFactor() * SceneDim;
            if (Battery.Charge < flickerThreshold)
            {
                _flickerTimer -= Time.deltaTime;
                if (_flickerTimer <= 0f)
                {
                    _flickerTimer = Random.Range(0.03f, 0.25f);
                    spotLight.enabled = Random.value > 0.3f;
                }
            }
            spotLight.intensity = intensity;
            if (_fill != null)
            {
                _fill.enabled = spotLight.enabled; // 깜빡일 때 같이
                _fill.intensity = intensity * fillStrength;
            }
        }
    }
}
