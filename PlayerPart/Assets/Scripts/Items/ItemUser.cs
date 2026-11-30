using OutOfService.Core;
using UnityEngine;
using UnityEngine.Events;

namespace OutOfService
{
    /// <summary>
    /// 선택한 슬롯의 소모품(박카스 등)을 Q 키로 사용. 사용 시간 동안 진행바(Progress) 표시,
    /// 다 먹으면 아이템 1개 소모 + 효과 적용. 도중에 슬롯을 바꾸거나 죽으면 취소(소모 안 됨).
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    public class ItemUser : MonoBehaviour
    {
        public AudioSource audioSource;

        [Header("HUD 연동")]
        public UnityEvent<ConsumableData> onUseStarted = new UnityEvent<ConsumableData>();
        public UnityEvent<ConsumableData> onUseCompleted = new UnityEvent<ConsumableData>();
        public UnityEvent onUseCanceled = new UnityEvent();

        public bool IsUsing { get { return _action.IsRunning; } }
        /// <summary>0~1, HUD 진행바용</summary>
        public float Progress { get { return _action.Progress; } }
        public ConsumableData UsingItem { get; private set; }

        private readonly TimedActionModel _action = new TimedActionModel();
        private PlayerInventory _inventory;
        private PlayerInputReader _input;
        private PlayerDeath _death;
        private PlayerStamina _stamina;
        private PlayerController _controller;
        private PlayerHiding _hiding;
        private int _usingSlot = -1;

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
            _input = GetComponent<PlayerInputReader>();
            _death = GetComponent<PlayerDeath>();
            _stamina = GetComponent<PlayerStamina>();
            _controller = GetComponent<PlayerController>();
            _hiding = GetComponent<PlayerHiding>();

            _action.Completed += OnCompleted;
            _action.Canceled += OnCanceled;
        }

        private void OnEnable()
        {
            if (_death != null) _death.onDied.AddListener(Cancel);
            if (_inventory != null) _inventory.onSelectedChanged.AddListener(OnSlotChanged);
        }

        private void OnDisable()
        {
            if (_death != null) _death.onDied.RemoveListener(Cancel);
            if (_inventory != null) _inventory.onSelectedChanged.RemoveListener(OnSlotChanged);
            Cancel();
        }

        private void Update()
        {
            if (_action.IsRunning)
            {
                _action.Tick(Time.deltaTime);
                return;
            }
            if (_input.UseItemPressed) TryUseSelected();
        }

        public bool TryUseSelected()
        {
            if (_action.IsRunning) return false;
            if (_death != null && _death.IsDead) return false;
            var outfit = GetComponent<PlayerOutfit>();
            if (outfit != null && outfit.IsChanging) return false; // 갈아입는 중에는 못 먹음

            var item = _inventory.SelectedItem as ConsumableData;
            if (item == null)
            {
                if (_inventory.SelectedItem != null) HudMessage.Show(_inventory.SelectedItem.displayName + "은(는) 여기서 사용할 수 없다.");
                return false;
            }

            bool needStamina = item.staminaAmount > 0f && _stamina != null && _stamina.Current < _stamina.maxStamina;
            if (!needStamina)
            {
                HudMessage.Show("지금은 필요 없다.");
                return false;
            }

            UsingItem = item;
            _usingSlot = _inventory.SelectedIndex;
            if (!item.canMoveWhileUsing && _controller != null) _controller.LockMovement(this);
            if (audioSource != null && item.useClip != null) audioSource.PlayOneShot(item.useClip);
            if (item.useNoiseRadius > 0f) NoiseEvents.Emit(transform.position, item.useNoiseRadius, gameObject);

            onUseStarted.Invoke(item);
            _action.Start(item.useTime); // useTime 0 이면 즉시 Completed
            return true;
        }

        public void Cancel()
        {
            _action.Cancel();
        }

        private void OnSlotChanged(int _)
        {
            if (_action.IsRunning) Cancel();
        }

        private void OnCompleted()
        {
            var item = UsingItem;
            if (item != null && _inventory.RemoveFromSlot(_usingSlot, 1))
            {
                if (item.staminaAmount > 0f && _stamina != null) _stamina.Restore(item.staminaAmount);
                onUseCompleted.Invoke(item);
            }
            EndUse();
        }

        private void OnCanceled()
        {
            onUseCanceled.Invoke();
            EndUse();
        }

        private void EndUse()
        {
            if (_controller != null) _controller.UnlockMovement(this);
            UsingItem = null;
            _usingSlot = -1;
        }
    }
}
