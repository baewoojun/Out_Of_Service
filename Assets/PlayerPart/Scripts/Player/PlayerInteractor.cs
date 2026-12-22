using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 카메라 정면으로 레이를 쏴서 IInteractable 을 찾고, E 키로 상호작용.
    /// HUD 담당은 CurrentPrompt 를 읽어 화면 중앙에 띄우면 된다.
    /// 카메라(CameraPivot)에 붙인다.
    /// </summary>
    [DefaultExecutionOrder(100)]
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

        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private PlayerInputReader _input;
        private MarketPlayer _market;
        private Transform _playerRoot;

        private void Awake()
        {
            Controller = GetComponentInParent<PlayerController>();
            Inventory = GetComponentInParent<PlayerInventory>();
            Death = GetComponentInParent<PlayerDeath>();
            Stamina = GetComponentInParent<PlayerStamina>();
            Hiding = GetComponentInParent<PlayerHiding>();
            Outfit = GetComponentInParent<PlayerOutfit>();
            _input = GetComponentInParent<PlayerInputReader>();
            _market = GetComponentInParent<MarketPlayer>();
            _playerRoot = Controller ? Controller.transform : transform.root;
        }

        private void Update()
        {
            Current = null;
            CurrentPrompt = null;
            var game = MarketGame.Instance;
            if (!HomewayRoom.CanAct || MarketSettings.InputBlocked || PauseMenu.IsReading || !MarketRenderPreparation.IsReady ||
                (_market && (!_market.isActiveAndEnabled || _market.SeatInputBusy)) ||
                (Death && Death.IsDead) || (game && (game.failed || game.finished))) return;

            Collider surface = null;
            if (Hiding != null && Hiding.IsHidden)
            {
                Current = Hiding.CurrentSpot;
            }
            else
            {
                Current = FindTarget(out surface);
            }

            bool pressed = _input != null && _input.InteractPressed;
            if (Current != null && !HomewayRoom.IsHunter && Current.CanInteract(this))
            {
                CurrentPrompt = WithInteractKey(Current.GetPrompt(this));
                if (pressed) { LastInteractFrame = Time.frameCount; Current.Interact(this); }
                return;
            }

            if (!_market || (Hiding && Hiding.IsHidden)) return;
            if (_market.HoldingProduct)
            {
                CurrentPrompt = WithInteractKey("[E] 상품 놓기");
                if (pressed) { LastInteractFrame = Time.frameCount; _market.DropHeld(); }
                return;
            }

            if (!surface) return;
            var door = surface.GetComponentInParent<MarketSwingDoor>();
            if (door && door.isActiveAndEnabled)
            {
                CurrentPrompt = WithInteractKey(door.isOpen ? "[E] 닫기" : "[E] 열기");
                if (pressed) { LastInteractFrame = Time.frameCount; if (HomewayRoom.Online) HomewayRoom.Request(door); else door.Toggle(); }
                return;
            }
            var sliding = surface.GetComponentInParent<MarketSlidingDoor>();
            if (sliding && sliding.isActiveAndEnabled)
            {
                CurrentPrompt = WithInteractKey(sliding.isOpen ? "[E] 닫기" : "[E] 열기");
                if (pressed) { LastInteractFrame = Time.frameCount; if (HomewayRoom.Online) HomewayRoom.Request(sliding); else sliding.Toggle(); }
                return;
            }
            if (HomewayRoom.IsHunter) return;
            var product = surface.GetComponentInParent<MarketProduct>();
            if (!product || !product.isActiveAndEnabled) return;
            CurrentPrompt = WithInteractKey("[E] 상품 들기");
            if (pressed) { LastInteractFrame = Time.frameCount; _market.PickUp(product); }
        }

        public IInteractable FindTarget() => FindTarget(out _);

        private IInteractable FindTarget(out Collider surface)
        {
            var view = _market && _market.viewCamera ? _market.viewCamera.transform : transform;
            float reach = _market ? Mathf.Max(interactDistance, _market.interactDistance) : interactDistance;
            int count = Physics.RaycastNonAlloc(view.position, view.forward, _hits, reach, interactMask, QueryTriggerInteraction.Collide);
            var hits = _hits;
            // RaycastNonAlloc does not keep the closest hits when the buffer fills.
            if (count == hits.Length)
            {
                hits = Physics.RaycastAll(view.position, view.forward, reach, interactMask, QueryTriggerInteraction.Collide);
                count = hits.Length;
            }

            surface = null;
            IInteractable target = null;
            float closestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                var collider = hit.collider;
                if (hit.distance > closestDistance || collider.transform.IsChildOf(_playerRoot)) continue;
                if (hit.distance == closestDistance && surface && collider.isTrigger) continue;

                var candidate = collider.GetComponentInParent<IInteractable>();
                bool atMarketReach = _market && !_market.HoldingProduct && candidate is MarketInteractable;
                bool usable = candidate != null && hit.distance <= (atMarketReach ? reach : interactDistance) &&
                    candidate.CanInteract(this);
                if (collider.isTrigger && !usable) continue;
                // A solid wall still blocks objects and interactable triggers behind it.
                closestDistance = hit.distance;
                target = usable ? candidate : null;
                surface = !collider.isTrigger && _market && hit.distance <= _market.interactDistance ? collider : null;
            }
            return target;
        }

        private static string WithInteractKey(string prompt)
        {
            if (string.IsNullOrEmpty(prompt) || !prompt.StartsWith("[E]", System.StringComparison.Ordinal))
                return prompt;
            return $"[{MarketControls.Label(MarketAction.Interact)}]{prompt.Substring(3)}";
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(transform.position, transform.forward * interactDistance);
        }
    }
}
