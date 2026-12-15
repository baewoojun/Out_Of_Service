using UnityEngine;
using UnityEngine.InputSystem;

namespace OutOfService
{
    /// <summary>
    /// 입력을 한 곳에서 읽는다.
    /// 메인 프로젝트 통합본: 새 Input System 전용 프로젝트라서 예전 Input Manager 대신
    /// 설정 메뉴의 키 설정(MarketControls)을 읽는다. 설정 메뉴에 없는 키(앉기·건전지·소모품·슬롯)는 아래 필드 값을 쓴다.
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        // 예전(KeyCode) 필드와 이름이 겹치면 저장된 KeyCode 숫자가 Key 로 잘못 읽혀서 이름을 바꿈
        [Header("설정 메뉴에 없는 키")]
        // 앉기·아이템 사용은 설정 메뉴(MarketAction.Crouch / UseItem)로 옮겼다. 건전지 넣기만 여기 값을 쓴다.
        public Key reloadInputKey = Key.R;

        [Header("마우스")]
        [Tooltip("설정 메뉴 감도에 곱하는 값 (기존 플레이어와 같은 느낌 = 1)")]
        public float lookScale = 1f;
        [Tooltip("게임패드 오른쪽 스틱을 끝까지 밀었을 때 도는 빠르기 (도/초, 설정 메뉴 감도에 곱해짐)")]
        public float padLookSpeed = 170f;

        /// <summary>false 이면 모든 입력이 0/false 로 읽힌다 (메뉴·컷신·사망 시 UI 담당이 꺼주면 됨)</summary>
        public bool InputEnabled { get; set; }

        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool CrouchHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool FlashlightPressed { get; private set; }
        public bool ReloadPressed { get; private set; }
        public bool UseItemPressed { get; private set; }
        /// <summary>0~8: 숫자키 1~9로 고른 슬롯, 없으면 -1</summary>
        public int SlotSelectPressed { get; private set; }
        /// <summary>마우스 휠: +1 / -1 / 0</summary>
        public int SlotScroll { get; private set; }

        private void Awake()
        {
            InputEnabled = true;
        }

        private bool Blocked()
        {
            if (!InputEnabled || MarketSettings.InputBlocked || (Keyboard.current == null && Gamepad.current == null)) return true;
            var game = MarketGame.Instance;
            if (game != null && (game.finished || game.failed)) return true;
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                // 설정 메뉴를 닫은 뒤 등: 클릭하면 다시 커서를 잠근다
                if ((Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) || MarketControls.PadPressed(p => p.buttonSouth))
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                return true;
            }
            return false;
        }

        private void Update()
        {
            if (Blocked())
            {
                Move = Vector2.zero; Look = Vector2.zero;
                SprintHeld = CrouchHeld = JumpPressed = InteractPressed = FlashlightPressed = false;
                ReloadPressed = UseItemPressed = false;
                SlotSelectPressed = -1; SlotScroll = 0;
                return;
            }

            var kb = Keyboard.current;
            float x = (MarketControls.Held(MarketAction.Right) ? 1f : 0f) - (MarketControls.Held(MarketAction.Left) ? 1f : 0f);
            float z = (MarketControls.Held(MarketAction.Forward) ? 1f : 0f) - (MarketControls.Held(MarketAction.Backward) ? 1f : 0f);
            Move = Vector2.ClampMagnitude(new Vector2(x, z) + MarketControls.PadMove, 1f);

            Vector2 delta = Mouse.current == null ? Vector2.zero : Mouse.current.delta.ReadValue();
            float k = 0.12f * MarketControls.Sensitivity * lookScale;
            Look = new Vector2(delta.x * k, -delta.y * k * MarketControls.VerticalSign);
            // 게임패드 오른쪽 스틱: 초당 각도로 돌린다 (끝까지 밀면 padLookSpeed 도/초, 살짝 밀면 더 느리게)
            Vector2 stick = MarketControls.PadLook;
            if (stick.sqrMagnitude > 0.0001f)
            {
                float rate = padLookSpeed * stick.magnitude * MarketControls.Sensitivity * Time.unscaledDeltaTime;
                Look += new Vector2(stick.x * rate, -stick.y * rate * 0.7f * MarketControls.VerticalSign);
            }

            SprintHeld = MarketControls.Held(MarketAction.Sprint);
            CrouchHeld = MarketControls.Held(MarketAction.Crouch);
            JumpPressed = MarketControls.Pressed(MarketAction.Jump);
            InteractPressed = !PauseMenu.IsReading && MarketControls.Pressed(MarketAction.Interact);
            FlashlightPressed = MarketControls.Pressed(MarketAction.Flashlight);
            ReloadPressed = (kb != null && kb[reloadInputKey].wasPressedThisFrame) || MarketControls.PadPressed(p => p.leftShoulder);
            UseItemPressed = !PauseMenu.IsReading && MarketControls.Pressed(MarketAction.UseItem);

            SlotSelectPressed = -1;
            for (int i = 0; i < 9; i++)
            {
                if (kb != null && kb[Key.Digit1 + i].wasPressedThisFrame) { SlotSelectPressed = i; break; }
            }

            float wheel = Mouse.current == null ? 0f : Mouse.current.scroll.ReadValue().y;
            SlotScroll = wheel > 0.01f ? -1 : (wheel < -0.01f ? 1 : 0);
            if (SlotScroll == 0)
            {
                if (MarketControls.PadPressed(p => p.dpad.up)) SlotScroll = -1;
                else if (MarketControls.PadPressed(p => p.dpad.down)) SlotScroll = 1;
            }
        }
    }
}
