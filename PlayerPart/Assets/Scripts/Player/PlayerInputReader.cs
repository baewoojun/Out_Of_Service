using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 입력을 한 곳에서 읽는다. 나중에 새 Input System 으로 바꿀 때 이 파일만 고치면 된다.
    /// (Project Settings > Player > Active Input Handling 이 "Input Manager (Old)" 또는 "Both" 여야 함)
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        [Header("키 설정")]
        public KeyCode sprintKey = KeyCode.LeftShift;
        public KeyCode crouchKey = KeyCode.LeftControl;
        public KeyCode jumpKey = KeyCode.Space;
        public KeyCode interactKey = KeyCode.E;
        public KeyCode flashlightKey = KeyCode.F;
        public KeyCode reloadBatteryKey = KeyCode.R;
        public KeyCode useItemKey = KeyCode.Q;

        [Header("마우스")]
        public float mouseSensitivity = 2f;
        public bool invertY;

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

        private void Update()
        {
            if (!InputEnabled)
            {
                Move = Vector2.zero; Look = Vector2.zero;
                SprintHeld = CrouchHeld = JumpPressed = InteractPressed = FlashlightPressed = false;
                ReloadPressed = UseItemPressed = false;
                SlotSelectPressed = -1; SlotScroll = 0;
                return;
            }

            Move = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
            float y = Input.GetAxis("Mouse Y") * (invertY ? 1f : -1f);
            Look = new Vector2(Input.GetAxis("Mouse X"), y) * mouseSensitivity;

            SprintHeld = Input.GetKey(sprintKey);
            CrouchHeld = Input.GetKey(crouchKey);
            JumpPressed = Input.GetKeyDown(jumpKey);
            InteractPressed = Input.GetKeyDown(interactKey);
            FlashlightPressed = Input.GetKeyDown(flashlightKey);
            ReloadPressed = Input.GetKeyDown(reloadBatteryKey);
            UseItemPressed = Input.GetKeyDown(useItemKey);

            SlotSelectPressed = -1;
            for (int i = 0; i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { SlotSelectPressed = i; break; }
            }

            float wheel = Input.mouseScrollDelta.y;
            SlotScroll = wheel > 0.01f ? -1 : (wheel < -0.01f ? 1 : 0);
        }
    }
}
