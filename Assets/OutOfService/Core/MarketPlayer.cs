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
        /// <summary>앉아 있거나 이번·지난 프레임에 타거나 내렸음. 그동안 줍기·문 열기를 막아 E 한 번에 두 가지가 되지 않게 한다 (입력이 한 프레임 늦게 들어올 수 있어 한 프레임 더 본다).</summary>
        public bool SeatInputBusy => Seated || Time.frameCount - seatChangedFrame <= 1;
        int seatChangedFrame = -10;
        System.Action leaveSeat;   // 앉아 있는 놀이기구가 알려 준, 바로 내리게 하는 방법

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
            if (SeatInputBusy || input == null || !input.InteractPressed) return;
            // 플레이어 파트의 상호작용 대상(아이템 줍기·숨기·열쇠문)이 있으면 그쪽이 E 를 처리한다.
            if (interactor != null && interactor.Current != null && interactor.Current.CanInteract(interactor)) return;
            if (heldProduct != null) { DropHeld(); return; }
            if (!AimHit(out RaycastHit hit)) return;
            var door = hit.collider.GetComponentInParent<MarketSwingDoor>();
            var slidingDoor = hit.collider.GetComponentInParent<MarketSlidingDoor>();
            if (door != null) { door.Toggle(); return; }
            if (slidingDoor != null) { slidingDoor.Toggle(); return; }
            var product = hit.collider.GetComponentInParent<MarketProduct>();
            if (product != null) { heldProduct = product; product.PickUp(viewCamera); return; }
            var target = hit.collider.GetComponentInParent<MarketInteractable>();
            if (target != null) target.Use();
        }

        bool AimHit(out RaycastHit hit)
        {
            hit = default;
            return viewCamera
                && Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out hit, interactDistance, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.transform.IsChildOf(transform);
        }

        /// <summary>지금 E 로 놀이기구에 타도 되는지. 조준한 물건·문·숨는 곳이 있으면 그쪽이 먼저라 false.
        /// ride = 타려는 놀이기구 (그 놀이기구에 달린 문은 무시하고 탑승을 먼저 한다).</summary>
        public bool CanTakeSeat(Transform ride)
        {
            if (SeatInputBusy || (death && death.IsDead)) return false;
            if (controller && controller.IsMovementLocked) return false;   // 숨기·갈아입기 등
            if (interactor)
            {
                if (Time.frameCount - interactor.LastInteractFrame <= 1) return false;   // 방금 E 를 줍기에 썼음
                var target = interactor.FindTarget();
                if (target != null && target.CanInteract(interactor)) return false;
            }
            if (!AimHit(out RaycastHit hit)) return true;
            var col = hit.collider;
            if (col.GetComponentInParent<MarketProduct>()) return false;
            var item = col.GetComponentInParent<MarketInteractable>();
            if (item && item.CanInteract(interactor)) return false;
            return (ride && col.transform.IsChildOf(ride)) || !(col.GetComponentInParent<MarketSwingDoor>() || col.GetComponentInParent<MarketSlidingDoor>());
        }

        /// <summary>놀이기구가 앉힌 직후 부른다: 게임이 끝날 때 바로 내리게 하는 방법.</summary>
        public void SetSeatExit(System.Action leave) { leaveSeat = leave; }

        /// <summary>운행 중이라도 바로 내린다 (잡힘 컷신·사망 직전. 움직이는 좌석에 붙은 채로 컷신이 나오지 않게).</summary>
        public void LeaveSeatNow()
        {
            var leave = leaveSeat;
            leaveSeat = null;
            if (Seated) leave?.Invoke();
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
            seatChangedFrame = Time.frameCount;
            if (seated) DropHeld(); else leaveSeat = null;
            if (controller == null) return;
            if (seated)
            {
                controller.LockMovement(this);
                if (!controller.enabled && !(death && death.IsDead)) controller.enabled = true;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                controller.UnlockMovement(this);
                // 죽어서 내려진 경우: 좌석이 되살린 이동 스크립트를 다시 끈다 (켜 두면 사망 화면에서 커서가 잠긴다)
                if (death && death.IsDead) controller.enabled = false;
            }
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
