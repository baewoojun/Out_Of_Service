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
        [Tooltip("완충 시 켜둘 수 있는 시간(초)")] public float secondsPerBattery = 180f;
        [Range(0f, 1f)] public float startCharge = 1f;
        [Tooltip("건전지 1개당 충전량 (1 = 완충)")] public float rechargePerBattery = 1f;

        [Header("연출")]
        public float maxIntensity = 2.5f;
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

            Battery = new BatteryModel(secondsPerBattery, startCharge);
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

        private void ApplyLight()
        {
            if (spotLight == null) return;
            bool on = Battery.IsOn && HasFlashlight;
            spotLight.enabled = on;
            if (!on) return;

            float intensity = maxIntensity * Mathf.Lerp(0.4f, 1f, Battery.Charge);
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
