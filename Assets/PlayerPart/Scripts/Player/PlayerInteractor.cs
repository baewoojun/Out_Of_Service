using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 카메라 정면으로 레이를 쏴서 IInteractable 을 찾고, E 키로 상호작용.
    /// HUD 담당은 CurrentPrompt 를 읽어 화면 중앙에 띄우면 된다.
    /// 카메라(CameraPivot)에 붙인다.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public float interactDistance = 2.2f;
        public LayerMask interactMask = ~0;

        public PlayerController Controller { get; private set; }
        public PlayerInventory Inventory { get; private set; }
        public PlayerDeath Death { get; private set; }
        public PlayerStamina Stamina { get; private set; }
        public PlayerHiding Hiding { get; private set; }
        public PlayerOutfit Outfit { get; private set; }

        public IInteractable Current { get; private set; }
        public string CurrentPrompt { get; private set; }
        /// <summary>마지막으로 E 상호작용을 한 프레임 (놀이기구 탑승과 겹치지 않게)</summary>
        public int LastInteractFrame { get; private set; } = -10;

        private PlayerInputReader _input;

        private void Awake()
        {
            Controller = GetComponentInParent<PlayerController>();
            Inventory = GetComponentInParent<PlayerInventory>();
            Death = GetComponentInParent<PlayerDeath>();
            Stamina = GetComponentInParent<PlayerStamina>();
            Hiding = GetComponentInParent<PlayerHiding>();
            Outfit = GetComponentInParent<PlayerOutfit>();
            _input = GetComponentInParent<PlayerInputReader>();
        }

        private void Update()
        {
            if (Death != null && Death.IsDead)
            {
                Current = null;
                CurrentPrompt = null;
                return;
            }

            // 놀이기구에 앉아 있거나 방금 타고 내렸으면 E 는 탑승·내리기에만 쓴다
            if (MarketPlayer.Instance && MarketPlayer.Instance.SeatInputBusy)
            {
                Current = null;
                CurrentPrompt = null;
                return;
            }

            // 숨어 있는 동안에는 숨은 장소와만 상호작용 (E 로 나오기)
            if (Hiding != null && Hiding.IsHidden)
            {
                Current = Hiding.CurrentSpot;
            }
            else
            {
                Current = FindTarget();
            }

            CurrentPrompt = (Current != null && Current.CanInteract(this)) ? Current.GetPrompt(this) : null;

            if (_input != null && _input.InteractPressed && Current != null && Current.CanInteract(this))
            {
                LastInteractFrame = Time.frameCount;
                Current.Interact(this);
            }
        }

        /// <summary>지금 조준한 상호작용 대상 (없으면 null)</summary>
        public IInteractable FindTarget()
        {
            RaycastHit hit;
            if (Physics.Raycast(transform.position, transform.forward, out hit, interactDistance, interactMask, QueryTriggerInteraction.Collide))
            {
                return hit.collider.GetComponentInParent<IInteractable>();
            }
            return null;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(transform.position, transform.forward * interactDistance);
        }
    }
}
