using UnityEngine;
using UnityEngine.Events;

namespace OutOfService
{
    /// <summary>
    /// 바닥/진열대에 놓인 줍기 가능한 아이템. 콜라이더가 있는 오브젝트에 붙이고 item 을 연결.
    /// 맵 담당은 프리팹으로 만들어 배치만 하면 된다.
    /// </summary>
    public class ItemPickup : MonoBehaviour, IInteractable
    {
        public ItemData item;
        [Min(1)] public int amount = 1;
        public AudioClip pickupClip;
        [Tooltip("획득 시 호출 (목표 진행, 컷신 트리거 등)")]
        public UnityEvent onPickedUp = new UnityEvent();

        public string GetPrompt(PlayerInteractor interactor)
        {
            if (item == null) return null;
            string countText = amount > 1 ? " x" + amount : "";
            return "[E] " + item.displayName + countText + " 줍기";
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return item != null && interactor.Inventory != null;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!interactor.Inventory.Add(item, amount)) return; // 가득 참 → 메시지는 Inventory 가 띄움

            if (pickupClip != null) AudioSource.PlayClipAtPoint(pickupClip, transform.position);
            onPickedUp.Invoke();
            Destroy(gameObject);
        }
    }
}
