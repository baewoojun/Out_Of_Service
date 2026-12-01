using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OutOfService.QA
{
    /// <summary>
    /// QA 용 디버그 HUD + 치트키. Player 오브젝트에 붙인다. (정식 HUD 는 UI 담당이 별도 제작)
    /// F12 : HUD 표시 토글
    /// F1  : 즉사 테스트 (무적이면 무시)   F2 : 부활 + 스태미나 회복
    /// F3  : giveItems 지급   F4 : 무적 토글
    /// F5  : 손전등 배터리 5%로 (깜빡임/자동꺼짐 테스트)
    /// 치트는 에디터 / Development Build 에서만 동작.
    /// </summary>
    public class DebugHUD : MonoBehaviour
    {
        public bool show = true;
        public ItemData[] giveItems;

        private PlayerController _controller;
        private PlayerDeath _death;
        private PlayerStamina _stamina;
        private PlayerInventory _inventory;
        private PlayerHiding _hiding;
        private PlayerOutfit _outfit;
        private PlayerInteractor _interactor;
        private ItemUser _itemUser;
        private Flashlight _flashlight;
        private Radio _radio;

        private readonly List<string> _log = new List<string>();
        private readonly StringBuilder _sb = new StringBuilder();
        private bool _god;
        private float _lastNoiseRadius;
        private float _lastNoiseTime = -10f;

        private void Awake()
        {
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
            enabled = false; // 정식 빌드에서는 디버그 HUD 자체를 끈다
            return;
#endif
            _controller = GetComponent<PlayerController>();
            _death = GetComponent<PlayerDeath>();
            _stamina = GetComponent<PlayerStamina>();
            _inventory = GetComponent<PlayerInventory>();
            _hiding = GetComponent<PlayerHiding>();
            _outfit = GetComponent<PlayerOutfit>();
            _itemUser = GetComponent<ItemUser>();
            _interactor = GetComponentInChildren<PlayerInteractor>();
            _flashlight = GetComponentInChildren<Flashlight>();
            _radio = GetComponentInChildren<Radio>();
        }

        private void OnEnable()
        {
            HudMessage.OnMessage += AddLog;
            NoiseEvents.OnNoise += OnNoise;
        }

        private void OnDisable()
        {
            HudMessage.OnMessage -= AddLog;
            NoiseEvents.OnNoise -= OnNoise;
        }

        private void OnNoise(Vector3 pos, float radius, GameObject src)
        {
            _lastNoiseRadius = radius;
            _lastNoiseTime = Time.time;
        }

        private void AddLog(string msg)
        {
            _log.Add(Time.time.ToString("0.0") + "s  " + msg);
            if (_log.Count > 6) _log.RemoveAt(0);
        }

        private static bool Down(Key k) { return Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame; }

        private void Update()
        {
            if (Down(Key.F12)) show = !show;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_death != null)
            {
                if (Down(Key.F1)) _death.Kill(gameObject); // 즉사 테스트 (무적이면 무시)
                if (Down(Key.F2))
                {
                    _death.Respawn();
                    if (_stamina != null) _stamina.Restore(9999f);
                }
                if (Down(Key.F4)) { _god = !_god; _death.invulnerable = _god; AddLog("무적 " + (_god ? "ON" : "OFF")); }
            }
            if (Down(Key.F3) && _inventory != null && giveItems != null)
            {
                foreach (var it in giveItems) if (it != null) _inventory.Add(it, 1);
            }
            if (Down(Key.F5) && _flashlight != null)
            {
                _flashlight.Battery.SetCharge(0.05f);
            }
#endif
        }

        private void OnGUI()
        {
            if (!show) return;
            _sb.Length = 0;
            if (_death != null && _death.IsDead) _sb.AppendFormat("[사망] {0}  (F2 부활)\n", _death.Killer != null ? _death.Killer.name : "");
            if (_stamina != null) _sb.AppendFormat("ST  {0:0}/{1:0}{2}\n", _stamina.Current, _stamina.maxStamina, _stamina.IsExhausted ? "  [탈진]" : "");
            if (_controller != null) _sb.AppendFormat("상태 {0}{1}\n", _controller.State, _controller.IsMovementLocked ? " (이동잠금)" : "");
            if (_hiding != null && _hiding.IsHidden) _sb.AppendFormat("숨는 중: {0}\n", _hiding.CurrentSpot.spotName);
            if (_outfit != null)
            {
                if (_outfit.IsChanging) _sb.AppendFormat("갈아입는 중: {0} {1:0}%\n", _outfit.Pending.displayName, _outfit.Progress * 100f);
                else if (_outfit.Current != null) _sb.AppendFormat("복장 {0}\n", _outfit.Current.displayName);
            }
            if (_flashlight != null) _sb.AppendFormat("손전등 {0} {1:0}%\n", _flashlight.IsOn ? "ON" : "OFF", _flashlight.Charge * 100f);
            if (_radio != null && _radio.HasRadio)
                _sb.AppendFormat("무전 잡음 {0:0.00}{1}\n", _radio.NoiseLevel,
                    float.IsInfinity(_radio.NearestMonsterDistance) ? "" : string.Format("  (괴물 {0:0.0}m)", _radio.NearestMonsterDistance));
            if (Time.time - _lastNoiseTime < 0.5f) _sb.AppendFormat("소음 발생! r={0:0}m\n", _lastNoiseRadius);
            if (_itemUser != null && _itemUser.IsUsing) _sb.AppendFormat("사용 중: {0} {1:0}%\n", _itemUser.UsingItem.displayName, _itemUser.Progress * 100f);
            if (_god) _sb.Append("[무적]\n");

            if (_inventory != null && _inventory.Model != null)
            {
                _sb.Append("\n인벤토리\n");
                for (int i = 0; i < _inventory.Model.SlotCount; i++)
                {
                    var s = _inventory.Model.GetSlot(i);
                    string name = s.IsEmpty ? "-" : ((ItemData)s.Item).displayName + " x" + s.Count;
                    _sb.AppendFormat("{0}{1}. {2}\n", i == _inventory.SelectedIndex ? "▶" : "  ", i + 1, name);
                }
            }

            if (_log.Count > 0)
            {
                _sb.Append("\n메시지\n");
                foreach (var l in _log) _sb.Append(l).Append('\n');
            }

            GUI.Box(new Rect(10, 10, 280, 22 + 16 * CountLines(_sb)), "");
            GUI.Label(new Rect(18, 14, 270, 2000), _sb.ToString());

            if (_interactor != null && !string.IsNullOrEmpty(_interactor.CurrentPrompt))
            {
                var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
                GUI.Label(new Rect(0, Screen.height * 0.5f + 30, Screen.width, 30), _interactor.CurrentPrompt, style);
            }
            GUI.Label(new Rect(Screen.width * 0.5f - 5, Screen.height * 0.5f - 10, 20, 20), "+");
        }

        private static int CountLines(StringBuilder sb)
        {
            int n = 1;
            for (int i = 0; i < sb.Length; i++) if (sb[i] == '\n') n++;
            return n;
        }
    }
}
