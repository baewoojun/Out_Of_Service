using OutOfService.Core;
using UnityEngine;

namespace OutOfService
{
    public enum ItemType
    {
        Key,        // 계산대 마감키, 퓨즈, 강의실 열쇠, 마스터키 …
        Consumable, // 바나나우유, 삼각김밥, 컵라면, 박카스
        Battery,    // 손전등 건전지
        Tool,       // 손전등, 무전기 (소지 여부만 확인)
        Misc
    }

    /// <summary>
    /// 아이템 정의 에셋. Project 창 우클릭 > Create > OutOfService > Item 으로 생성.
    /// id 는 팀 전체에서 겹치지 않게 (예: key_emart_register, battery_aa).
    /// </summary>
    [CreateAssetMenu(menuName = "OutOfService/Item", fileName = "Item_")]
    public class ItemData : ScriptableObject, IItemDefinition
    {
        [SerializeField] private string id = "item_id";
        public string displayName = "아이템";
        [TextArea] public string description;
        public Sprite icon;
        public ItemType type = ItemType.Misc;
        [Min(1)] [SerializeField] private int maxStack = 1;
        [Tooltip("인벤토리에서 선택했을 때 오른손에 드는 모델 (콜라이더 없이, 위치·회전은 프리팹 루트 값 사용)")]
        public GameObject heldPrefab;

        public string Id { get { return id; } }
        public int MaxStack { get { return maxStack; } }

        protected virtual void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id)) id = name;
            if (maxStack < 1) maxStack = 1;
        }
    }
}
