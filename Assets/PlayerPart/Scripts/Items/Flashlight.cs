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
        [Tooltip("완충일 때 밝기 (URP 스폿라이트는 거리 제곱으로 약해지므로 큰 값이 필요)")] public float lightBrightness = 140f;
        [Tooltip("빛이 닿는 최대 거리 (m)")] public float lightReach = 90f;
        [Tooltip("빛이 퍼지는 원뿔 각도 (도)")] [Range(10f, 120f)] public float beamAngle = 70f;
        [Tooltip("가운데 가장 밝은 부분의 각도 (도). 바깥쪽으로 갈수록 부드럽게 어두워짐")] [Range(1f, 120f)] public float beamInnerAngle = 38f;
        [Tooltip("이 이하로 떨어지면 깜빡임 시작")] [Range(0f, 1f)] public float flickerThreshold = 0.15f;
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

        private void Awake()
        {
            _input = GetComponentInParent<PlayerInputReader>();
            _inventory = GetComponentInParent<PlayerInventory>();
            if (spotLight == null) spotLight = GetComponent<Light>();
            ApplyBeamShape();

            Battery = new BatteryModel(batteryLifeSeconds, startCharge);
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
            spotLight.range = lightReach;
            spotLight.spotAngle = beamAngle;
            spotLight.innerSpotAngle = Mathf.Min(beamInnerAngle, beamAngle);
        }

        private void ApplyLight()
        {
            if (spotLight == null) return;
            bool on = Battery.IsOn && HasFlashlight;
            spotLight.enabled = on;
            if (!on) return;

            float intensity = lightBrightness * Mathf.Lerp(0.4f, 1f, Battery.Charge);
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
        }
    }
}
