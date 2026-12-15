using UnityEngine;
using UnityEngine.InputSystem;

namespace OutOfService
{
    // 기존 플레이어 자리를 지키는 연결층.
    // 이동·시점·스태미나·손전등·인벤토리·1인칭 팔·몸·사망은 플레이어 파트(Assets/PlayerPart)의 컴포넌트가 맡고,
    // 이 컴포넌트는 맵·괴물·놀이기구·컷신이 부르던 이름(MarketPlayer.Instance, TakeDamage, SetSeated, viewCamera …)을 그대로 이어 준다.
    // 마트 전용 상호작용(문·상품 들기·퓨즈 같은 MarketInteractable)도 여기서 처리한다 (플레이어 파트의 IInteractable 이 없을 때만).
    [DefaultExecutionOrder(-50)]
    public class MarketPlayer : MonoBehaviour
    {
        public static MarketPlayer Instance { get; private set; }
        public Camera viewCamera;
        public Light flashlight;
        [Tooltip("예전 플레이어용 (안 씀, 에디터 도구 호환)")] public GameObject bareHandsModel, flashlightModel, calculatorModel;
        [Tooltip("마트 상호작용(문·상품·퓨즈) 거리")] public float interactDistance = 3f;

        public float Stamina => stamina ? stamina.Normalized : 1f;
        public float Battery => torch ? torch.Charge : 0f;
        // 플레이어 파트 규칙: 한 번 맞으면 죽는다 (0 또는 3)
        public int DamageStacks => death && death.IsDead ? 3 : 0;
        public int SelectedSlot => inventory ? inventory.SelectedIndex : 0;
        // 놀이기구 좌석에 앉아 있는 동안 (RideSeats 가 SendMessage("SetSeated") 로 알려 줌): 시점만 돌리고 이동·중력·상호작용은 멈춘다.
        public bool Seated { get; private set; }

        PlayerController controller;
        PlayerInputReader input;
        PlayerStamina stamina;
        PlayerDeath death;
        PlayerInventory inventory;
        PlayerInteractor interactor;
        Flashlight torch;
        MarketProduct heldProduct;
        bool inspectLocked;

        void Awake()
        {
            Instance = this;
            controller = GetComponent<PlayerController>();
            input = GetComponent<PlayerInputReader>();
            stamina = GetComponent<PlayerStamina>();
            death = GetComponent<PlayerDeath>();
            inventory = GetComponent<PlayerInventory>();
            interactor = GetComponentInChildren<PlayerInteractor>(true);
            torch = GetComponentInChildren<Flashlight>(true);
            if (!viewCamera) viewCamera = GetComponentInChildren<Camera>(true);
            if (!flashlight && torch) flashlight = torch.spotLight;
            if (death) death.onKilledBy.AddListener(OnKilled);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void OnEnable() { MarketGame.Lost += OnGameLost; }
        void OnDisable() { MarketGame.Lost -= OnGameLost; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        // 사망 판정(물·추락)이나 잡힘 컷신 끝으로 게임이 지면 플레이어 파트 쪽도 죽은 상태로 맞춘다 (손 펴짐·쓰러짐·입력 막힘).
        void OnGameLost()
        {
            if (death && !death.IsDead) death.Kill(null);
        }

        // 플레이어 파트 쪽에서 죽음 (괴물 IDamageable, 디버그 F1 등) → 게임 패배로 넘긴다.
        void OnKilled(GameObject killer)
        {
            var game = MarketGame.Instance;
            if (game == null || game.failed) return;
            SuspendInspection();
            DropHeld();
            if (killer) game.LoseCaught(killer.transform);
            else game.Lose();
        }

        void Update()
        {
            var game = MarketGame.Instance;
            if (PauseMenu.IsOpen || PauseMenu.IsReading || MarketSettings.InputBlocked || (Keyboard.current == null && Gamepad.current == null) || (game && (game.finished || game.failed)) || (death && death.IsDead))
            {
                SetInspectLock(false);
                return;
            }

            // 상품 돌려 보기 (기본: 마우스 오른쪽): 그동안 시점을 잠그고 마우스로 상품을 돌린다.
            bool inspecting = heldProduct && MarketControls.Held(MarketAction.Inspect);
            if (heldProduct) heldProduct.SetInspecting(viewCamera, inspecting);
            SetInspectLock(inspecting);
            if (inspecting && Gamepad.current != null)
            {
                Vector2 stick = MarketControls.PadLook * (220f * Time.unscaledDeltaTime);   // 게임패드: 오른쪽 스틱으로 상품 돌리기
                if (stick.sqrMagnitude > 0f) heldProduct.RotateHeld(stick.x * MarketControls.Sensitivity, -stick.y * MarketControls.Sensitivity * MarketControls.VerticalSign);
            }
            if (inspecting && Mouse.current != null)
            {
                Vector2 mouse = Mouse.current.delta.ReadValue();
                heldProduct.RotateHeld(mouse.x * .45f * MarketControls.Sensitivity, -mouse.y * .45f * MarketControls.Sensitivity * MarketControls.VerticalSign);
            }

#if UNITY_EDITOR
            // 에디터 전용: K = 맞기(즉사), J = 잡힘 컷신 바로 보기
            if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame) TakeDamage(25f, FindAnyObjectByType<MarketThreat>()?.transform);
            if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame)
                game?.LoseCaught(FindAnyObjectByType<MarketThreat>()?.transform);
#endif
            if (Seated || input == null || !input.InteractPressed) return;
            // 플레이어 파트의 상호작용 대상(아이템 줍기·숨기·열쇠문)이 있으면 그쪽이 E 를 처리한다.
            if (interactor != null && interactor.Current != null && interactor.Current.CanInteract(interactor)) return;
            if (heldProduct != null) { DropHeld(); return; }
            if (!viewCamera) return;
            if (!Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out RaycastHit hit, interactDistance, ~0, QueryTriggerInteraction.Ignore)) return;
            if (hit.collider.transform.IsChildOf(transform)) return;
            var door = hit.collider.GetComponentInParent<MarketSwingDoor>();
            var slidingDoor = hit.collider.GetComponentInParent<MarketSlidingDoor>();
            if (door != null) { door.Toggle(); return; }
            if (slidingDoor != null) { slidingDoor.Toggle(); return; }
            var product = hit.collider.GetComponentInParent<MarketProduct>();
            if (product != null) { heldProduct = product; product.PickUp(viewCamera); return; }
            var target = hit.collider.GetComponentInParent<MarketInteractable>();
            if (target != null) target.Use();
        }

        void SetInspectLock(bool on)
        {
            if (on == inspectLocked || controller == null) return;
            inspectLocked = on;
            if (on) controller.LockLook(this); else controller.UnlockLook(this);
        }

        void DropHeld()
        {
            if (heldProduct == null) return;
            heldProduct.Drop(viewCamera);
            heldProduct = null;
        }

        // RideSeats 가 부른다. 좌석은 CharacterController 를 끄고 이름에 Controller 가 든 컴포넌트를 꺼 두므로,
        // 시점은 살리도록 PlayerController 를 다시 켜고 이동만 잠근다 (CharacterController 가 꺼져 있으면 이동·중력이 적용되지 않음).
        public void SetSeated(bool seated)
        {
            Seated = seated;
            if (seated) DropHeld();
            if (controller == null) return;
            if (seated)
            {
                controller.LockMovement(this);
                if (!controller.enabled && !(death && death.IsDead)) controller.enabled = true;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else controller.UnlockMovement(this);
        }

        public void SuspendInspection()
        {
            if (heldProduct && viewCamera) heldProduct.SetInspecting(viewCamera, false);
            SetInspectLock(false);
        }

        /// <summary>건전지를 주웠을 때: 플레이어 파트 인벤토리에 건전지 아이템으로 넣음 ([R] 로 교체).
        /// 인벤토리가 가득 차면 false (줍지 않음). 인벤토리·건전지 아이템이 없는 예전 구성이면 바로 충전.</summary>
        public bool StoreBattery()
        {
            var inv = GetComponentInParent<PlayerInventory>();
            if (inv == null) inv = GetComponentInChildren<PlayerInventory>(true);
            if (torch && torch.batteryItem && inv)
            {
                if (!inv.Add(torch.batteryItem, 1)) return false; // 가득 참 → "인벤토리가 가득 찼다."
                HudMessage.Show("건전지를 주웠다.  [R] 손전등 건전지 교체");
                return true;
            }
            Recharge(.6f);
            return true;
        }

        public void Recharge(float amount)
        {
            if (torch) torch.Battery.Recharge(amount);
            MarketGame.Instance?.Show("건전지를 교체했다.");
            HudMessage.Show("건전지를 교체했다.");
        }

        // 플레이어 파트 규칙: 어떤 공격이든 즉사. source = 때린 괴물이면 잡힘 컷신이 나온다.
        public void TakeDamage(float amount, Transform source = null)
        {
            if (amount <= 0) return;
            MarketGame.Instance?.ShowDamage(3);
            if (death) death.Kill(source ? source.gameObject : null);
            else if (source) MarketGame.Instance?.LoseCaught(source);
            else MarketGame.Instance?.Lose();
        }
    }
}
