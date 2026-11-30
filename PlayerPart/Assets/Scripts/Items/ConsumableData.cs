using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 먹고 마시는 소모품 (체력이 없으므로 스태미나 회복용). 예: 박카스 = stamina 100, useTime 0.8
    /// </summary>
    [CreateAssetMenu(menuName = "OutOfService/Consumable", fileName = "Consumable_")]
    public class ConsumableData : ItemData
    {
        [Header("효과")]
        public float staminaAmount;

        [Header("사용")]
        [Tooltip("섭취에 걸리는 시간(초)")] public float useTime = 1f;
        [Tooltip("섭취 중 이동 가능 여부")] public bool canMoveWhileUsing = true;
        [Tooltip("섭취 시 발생하는 소음 반경 (컵라면 후루룩 등). 0 = 없음")] public float useNoiseRadius;
        public AudioClip useClip;

        protected override void OnValidate()
        {
            base.OnValidate();
            type = ItemType.Consumable;
            if (useTime < 0f) useTime = 0f;
        }
    }
}
