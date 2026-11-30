using OutOfService.Core;
using UnityEngine;
using UnityEngine.Events;

namespace OutOfService
{
    /// <summary>
    /// 플레이어 인벤토리 (슬롯형, 기본 6칸). 숫자키/마우스 휠로 슬롯 선택.
    /// HUD 담당은 onChanged / onSelectedChanged 를 구독해서 Slots 를 그리면 된다.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public class PlayerInventory : MonoBehaviour
    {
        [Min(1)] public int slotCount = 4;

        [Tooltip("시작 시 지급할 아이템 (테스트용으로도 사용)")]
        public ItemData[] startingItems;

        public UnityEvent onChanged = new UnityEvent();
        public UnityEvent<int> onSelectedChanged = new UnityEvent<int>();
        /// <summary>새 아이템을 얻었을 때 (아이템, 개수) — 획득 알림 UI 용</summary>
        public UnityEvent<ItemData, int> onItemAdded = new UnityEvent<ItemData, int>();

        public InventoryModel Model { get; private set; }
        public int SelectedIndex { get; private set; }
        public InventorySlot SelectedSlot { get { return Model.GetSlot(SelectedIndex); } }
        public ItemData SelectedItem { get { return SelectedSlot.IsEmpty ? null : SelectedSlot.Item as ItemData; } }

        private PlayerInputReader _input;

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            Model = new InventoryModel(slotCount);
            Model.Changed += () => onChanged.Invoke();
        }

        private void Start()
        {
            if (startingItems == null) return;
            foreach (var item in startingItems)
                if (item != null) Add(item, 1, false);
        }

        private void Update()
        {
            if (_input.SlotSelectPressed >= 0 && _input.SlotSelectPressed < slotCount)
                Select(_input.SlotSelectPressed);
            else if (_input.SlotScroll != 0)
                Select((SelectedIndex + _input.SlotScroll + slotCount) % slotCount);
        }

        public void Select(int index)
        {
            if (index < 0 || index >= slotCount || index == SelectedIndex) return;
            SelectedIndex = index;
            onSelectedChanged.Invoke(index);
        }

        /// <summary>전부 들어가면 true. 일부만 들어가는 경우는 없도록 미리 CanAdd 로 검사한다.</summary>
        public bool Add(ItemData item, int amount = 1, bool notify = true)
        {
            if (item == null || amount <= 0) return false;
            if (!Model.CanAdd(item, amount))
            {
                if (notify) HudMessage.Show("인벤토리가 가득 찼다.");
                return false;
            }
            Model.Add(item, amount);
            if (notify) onItemAdded.Invoke(item, amount);
            return true;
        }

        public bool CanAdd(ItemData item, int amount = 1) { return Model.CanAdd(item, amount); }
        public int Count(ItemData item) { return item == null ? 0 : Model.Count(item.Id); }
        public bool Has(ItemData item, int amount = 1) { return item != null && Model.Has(item.Id, amount); }
        public bool Remove(ItemData item, int amount = 1) { return item != null && Model.Remove(item.Id, amount); }
        public bool RemoveFromSlot(int index, int amount = 1) { return Model.RemoveAt(index, amount); }
    }
}
