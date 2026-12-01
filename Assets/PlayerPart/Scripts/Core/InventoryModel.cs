using System;
using System.Collections.Generic;

namespace OutOfService.Core
{
    /// <summary>인벤토리에 넣을 수 있는 아이템 정의. Unity 쪽에서는 ItemData(ScriptableObject)가 구현한다.</summary>
    public interface IItemDefinition
    {
        string Id { get; }
        int MaxStack { get; }
    }

    public class InventorySlot
    {
        public IItemDefinition Item { get; internal set; }
        public int Count { get; internal set; }
        public bool IsEmpty { get { return Item == null || Count <= 0; } }

        internal void Clear()
        {
            Item = null;
            Count = 0;
        }
    }

    /// <summary>
    /// 고정 칸 수의 슬롯형 인벤토리 순수 로직.
    /// - Add: 같은 아이템 스택을 먼저 채우고, 남으면 빈 칸에 넣는다. 못 넣은 개수를 반환.
    /// - Remove: 개수가 모자라면 아무것도 빼지 않고 false (원자적).
    /// </summary>
    public class InventoryModel
    {
        private readonly InventorySlot[] _slots;

        public int SlotCount { get { return _slots.Length; } }
        public event Action Changed;

        public InventoryModel(int slotCount)
        {
            if (slotCount <= 0) throw new ArgumentOutOfRangeException("slotCount");
            _slots = new InventorySlot[slotCount];
            for (int i = 0; i < slotCount; i++) _slots[i] = new InventorySlot();
        }

        public InventorySlot GetSlot(int index)
        {
            return _slots[index];
        }

        public IList<InventorySlot> Slots
        {
            get { return Array.AsReadOnly(_slots); }
        }

        /// <returns>공간 부족으로 넣지 못한 개수 (0이면 전부 들어감)</returns>
        public int Add(IItemDefinition item, int amount)
        {
            if (item == null) throw new ArgumentNullException("item");
            if (amount <= 0) return 0;

            int maxStack = Math.Max(1, item.MaxStack);
            int remaining = amount;

            // 1) 기존 스택 채우기
            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                InventorySlot s = _slots[i];
                if (s.IsEmpty || s.Item.Id != item.Id) continue;
                int space = maxStack - s.Count;
                if (space <= 0) continue;
                int put = Math.Min(space, remaining);
                s.Count += put;
                remaining -= put;
            }

            // 2) 빈 칸 사용
            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                InventorySlot s = _slots[i];
                if (!s.IsEmpty) continue;
                int put = Math.Min(maxStack, remaining);
                s.Item = item;
                s.Count = put;
                remaining -= put;
            }

            if (remaining != amount) RaiseChanged();
            return remaining;
        }

        /// <summary>전부 넣을 수 있는지 미리 확인 (줍기 전에 사용)</summary>
        public bool CanAdd(IItemDefinition item, int amount)
        {
            if (item == null || amount <= 0) return amount <= 0;
            int maxStack = Math.Max(1, item.MaxStack);
            int capacity = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                InventorySlot s = _slots[i];
                if (s.IsEmpty) capacity += maxStack;
                else if (s.Item.Id == item.Id) capacity += Math.Max(0, maxStack - s.Count);
                if (capacity >= amount) return true;
            }
            return false;
        }

        public int Count(string itemId)
        {
            int total = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                InventorySlot s = _slots[i];
                if (!s.IsEmpty && s.Item.Id == itemId) total += s.Count;
            }
            return total;
        }

        public bool Has(string itemId, int amount)
        {
            return Count(itemId) >= amount;
        }

        /// <summary>뒤쪽 슬롯부터 지정 개수 제거. 모자라면 아무것도 하지 않고 false.</summary>
        public bool Remove(string itemId, int amount)
        {
            if (amount <= 0) return true;
            if (Count(itemId) < amount) return false;

            int remaining = amount;
            for (int i = _slots.Length - 1; i >= 0 && remaining > 0; i--)
            {
                InventorySlot s = _slots[i];
                if (s.IsEmpty || s.Item.Id != itemId) continue;
                int take = Math.Min(s.Count, remaining);
                s.Count -= take;
                remaining -= take;
                if (s.Count <= 0) s.Clear();
            }
            RaiseChanged();
            return true;
        }

        /// <summary>특정 슬롯에서 제거 (선택한 아이템 사용 시)</summary>
        public bool RemoveAt(int index, int amount)
        {
            if (index < 0 || index >= _slots.Length) return false;
            InventorySlot s = _slots[index];
            if (s.IsEmpty || amount <= 0 || s.Count < amount) return false;
            s.Count -= amount;
            if (s.Count <= 0) s.Clear();
            RaiseChanged();
            return true;
        }

        public void Clear()
        {
            for (int i = 0; i < _slots.Length; i++) _slots[i].Clear();
            RaiseChanged();
        }

        private void RaiseChanged()
        {
            if (Changed != null) Changed();
        }
    }
}
