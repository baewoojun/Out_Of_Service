using System.Collections.Generic;
using OutOfService.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OutOfService.UI
{
    /// <summary>
    /// 게임 화면 UI (HUD). 프리팹·이미지 없이 코드로 화면을 만든다 → 씬에 아무것도 안 해도 Play 하면 자동으로 붙음.
    ///
    ///  - 가운데 점 (조준) : 상호작용할 물건을 보면 커짐
    ///  - 상호작용 안내    : [E] 키 모양 + 문구 (예: [E] 박카스 줍기)
    ///  - 진행 링          : 먹기·갈아입기 진행도
    ///  - 알림              : 위쪽 가운데에 잠깐 떴다 사라짐 (HudMessage.Show)
    ///  - 왼쪽 아래        : 손전등 배터리 + 스태미나 (가득 차면 숨김)
    ///  - 아래 가운데      : 인벤토리 슬롯 (가만히 있으면 흐려짐, 바꾸면 선명)
    ///  - 숨기·탈진        : 화면 가장자리가 어두워짐
    ///  - 사망 화면        : "잡혔다" + R 다시 시작
    ///
    /// 공포 게임이라 평소엔 최대한 조용하게: 필요한 정보만, 필요할 때만 보인다.
    /// F10 = HUD 숨기기/보이기 (스크린샷용). 디버그 HUD(F12)는 처음엔 숨김.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class GameHUD : MonoBehaviour
    {
        /// <summary>false 면 Play 할 때 자동으로 붙이지 않음 (UI 담당이 직접 배치할 때)</summary>
        public static bool autoCreate = true;

        [Header("전체")]
        [Tooltip("HUD 숨기기/보이기")] public Key toggleKey = Key.F10;
        [Tooltip("사망 후 다시 시작")] public Key restartKey = Key.R;
        [Tooltip("UI 전체 크기 배수")] [Range(0.6f, 1.6f)] public float uiScale = 1f;
        [Tooltip("시작할 때 디버그 HUD(F12) 숨기기")] public bool hideDebugHudOnStart = true;

        [Header("색")]
        public Color textColor = new Color(0.93f, 0.92f, 0.88f, 1f);
        public Color dimColor = new Color(0.93f, 0.92f, 0.88f, 0.45f);
        public Color warnColor = new Color(0.86f, 0.24f, 0.2f, 1f);
        public Color panelColor = new Color(0.04f, 0.04f, 0.05f, 0.55f);

        // ── 참조 ──
        private PlayerController _pc;
        private PlayerInteractor _interactor;
        private PlayerStamina _stamina;
        private PlayerInventory _inventory;
        private PlayerHiding _hiding;
        private PlayerOutfit _outfit;
        private PlayerDeath _death;
        private ItemUser _itemUser;
        private Flashlight _flashlight;

        // ── 화면 요소 ──
        private Font _font;
        private Sprite _white, _circle, _ring, _rounded, _outline, _vignette;
        private RectTransform _root;
        private CanvasGroup _hudGroup;

        private RectTransform _dot;
        private Image _dotImg;
        private CanvasGroup _promptGroup;
        private RectTransform _keyCap;
        private Text _keyText, _promptText;
        private CanvasGroup _ringGroup;
        private Image _ringFill;
        private Text _ringLabel;

        private RectTransform _toastRoot;
        private readonly List<Toast> _toasts = new List<Toast>();

        private CanvasGroup _lightGroup;
        private Image _batteryFill, _batteryFrame, _batteryNub;
        private Text _batteryText;
        private CanvasGroup _staminaGroup;
        private Image _staminaFill;
        private Text _staminaLabel;

        private CanvasGroup _fuseGroup;
        private RectTransform _fuseIcons;
        private Text _fuseText;
        private readonly List<Image> _fuseSlots = new List<Image>();
        private int _fuseShown = -1, _fuseNeedShown = -1;
        // 퓨즈 글자를 마지막으로 만든 값 (바뀔 때만 다시 만든다)
        private int _fuseTextHave = -1, _fuseTextNeed = -1, _fuseTextRides = -2, _fuseTextRidesAll = -1, _fuseTextSlots = -1;
        private bool _fuseTextEnglish;
        private float _fusePulse;
        private Sprite _fuse, _fuseOutline;

        private CanvasGroup _hotbarGroup;
        private readonly List<Slot> _slots = new List<Slot>();
        private Text _selectedName;
        private CanvasGroup _selectedNameGroup;


        private Image _vignetteImg;
        private CanvasGroup _deathGroup;
        private Text _deathTitle, _deathSub;

        // ── 상태 ──
        private bool _visible = true;
        private float _hotbarWake = 3f, _nameWake, _staminaFullFor, _deathTime = -1f;
        private int _lastSelected = -1;
        private string _lastSignature;

        private class Slot
        {
            public RectTransform rt;
            public Image border, icon;
            public Text label, count, number;
        }

        private class Toast
        {
            public RectTransform rt;
            public CanvasGroup group;
            public float born;
            public float life;   // 떠 있는 시간 (초)
            public float height; // 줄바꿈한 높이
        }

        // ───────────────────────── 자동 생성 ─────────────────────────

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure();
        }

        private static void OnSceneLoaded(Scene s, LoadSceneMode m) { Ensure(); }

        private static void Ensure()
        {
            if (!autoCreate) return;
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null && pc.GetComponent<GameHUD>() == null) pc.gameObject.AddComponent<GameHUD>();
        }

        // ───────────────────────── 초기화 ─────────────────────────

        private void Awake()
        {
            _pc = GetComponent<PlayerController>();
            _stamina = GetComponent<PlayerStamina>();
            _inventory = GetComponent<PlayerInventory>();
            _hiding = GetComponent<PlayerHiding>();
            _outfit = GetComponent<PlayerOutfit>();
            _death = GetComponent<PlayerDeath>();
            _itemUser = GetComponent<ItemUser>();
            _interactor = GetComponentInChildren<PlayerInteractor>();
            _flashlight = GetComponentInChildren<Flashlight>();

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); // 한글은 OS 글꼴로 자동 대체됨
            MakeSprites();
            BuildCanvas();
        }

        private void Start()
        {
            if (hideDebugHudOnStart)
            {
                var dbg = GetComponent<QA.DebugHUD>();
                if (dbg != null) dbg.show = false;
            }
        }

        private void OnEnable() { HudMessage.OnTimedMessage += OnMessage; }
        private void OnDisable() { HudMessage.OnTimedMessage -= OnMessage; }

        private void OnDestroy()
        {
            if (_root != null) Destroy(_root.gameObject);
        }

        // ───────────────────────── 매 프레임 ─────────────────────────

        private void Update()
        {
            if ((Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)) _visible = !_visible;
            float dt = Time.unscaledDeltaTime;
            bool dead = _death != null && _death.IsDead;

            _root.localScale = Vector3.one * uiScale;
            _hudGroup.alpha = Mathf.MoveTowards(_hudGroup.alpha, _visible && !dead ? 1f : 0f, dt * 4f);

            UpdateCrosshairAndPrompt(dt);
            UpdateRing(dt);
            UpdateToasts();
            UpdateFlashlight(dt);
            UpdateStamina(dt);
            UpdateFuses(dt);
            UpdateHotbar(dt);
            UpdateVignette(dt, dead);
            UpdateDeath(dt, dead && MarketGame.Instance == null); // 메인 게임은 EndScreen·잡힘 컷신이 사망 화면을 맡음
        }

        private void UpdateCrosshairAndPrompt(float dt)
        {
            string prompt = _interactor != null ? _interactor.CurrentPrompt : null;
            if (string.IsNullOrEmpty(prompt)) prompt = LotteWorld.Rides.RideInput.Prompt; // 놀이기구 타기·내리기
            prompt = Loc.T(prompt);
            bool hasPrompt = !string.IsNullOrEmpty(prompt);
            bool busy = (_itemUser != null && _itemUser.IsUsing) || (_outfit != null && _outfit.IsChanging);

            // 가운데 점: 평소엔 아주 작게, 물건을 보면 커지고 선명하게, 뭔가 하는 중이면 숨김
            float targetSize = busy ? 0f : (hasPrompt ? 10f : 5f);
            float s = Mathf.Lerp(_dot.sizeDelta.x, targetSize, 1f - Mathf.Exp(-14f * dt));
            _dot.sizeDelta = new Vector2(s, s);
            _dotImg.enabled = !PauseMenu.IsMapOpen;
            Color c = textColor; c.a = hasPrompt ? 0.95f : 0.5f;
            _dotImg.color = Color.Lerp(_dotImg.color, c, 1f - Mathf.Exp(-14f * dt));

            if (hasPrompt)
            {
                string key, text;
                SplitPrompt(prompt, out key, out text);
                _keyCap.gameObject.SetActive(key != null);
                if (key != null) _keyText.text = key;
                _promptText.text = text;
                _promptText.color = key != null ? textColor : dimColor; // 키가 없으면 (예: 열쇠 부족) 흐리게
            }
            Fade(_promptGroup, hasPrompt && !busy, dt, 10f);
        }

        /// <summary>"[E] 박카스 줍기" → 키 "E" + "박카스 줍기"</summary>
        private static void SplitPrompt(string prompt, out string key, out string text)
        {
            key = null;
            text = prompt;
            if (prompt.Length > 2 && prompt[0] == '[')
            {
                int end = prompt.IndexOf(']');
                if (end > 1 && end <= 6)
                {
                    key = prompt.Substring(1, end - 1);
                    text = prompt.Substring(end + 1).Trim();
                }
            }
        }

        private void UpdateRing(float dt)
        {
            bool eating = _itemUser != null && _itemUser.IsUsing;
            bool changing = _outfit != null && _outfit.IsChanging;
            if (eating)
            {
                _ringFill.fillAmount = _itemUser.Progress;
                _ringLabel.text = _itemUser.UsingItem != null ? _itemUser.UsingItem.displayName : "";
            }
            else if (changing)
            {
                _ringFill.fillAmount = _outfit.Progress;
                _ringLabel.text = _outfit.Pending != null ? _outfit.Pending.displayName + "(으)로 갈아입는 중" : "갈아입는 중";
            }
            Fade(_ringGroup, eating || changing, dt, 10f);
        }

        private void UpdateFlashlight(float dt)
        {
            bool has = _flashlight != null && _flashlight.HasFlashlight;
            Fade(_lightGroup, has, dt, 6f);
            if (!has) return;

            float charge = Mathf.Clamp01(_flashlight.Charge);
            bool low = charge <= 0.15f;
            bool on = _flashlight.IsOn;
            _batteryFill.fillAmount = charge;
            Color fill = low ? warnColor : textColor;
            if (low) fill.a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)); // 거의 다 닳으면 깜빡임
            else fill.a = on ? 0.9f : 0.4f;
            _batteryFill.color = fill;
            Color frame = on ? textColor : dimColor;
            _batteryFrame.color = frame; _batteryNub.color = frame;
            _batteryText.text = Mathf.CeilToInt(charge * 100f) + "%";
            _batteryText.color = low ? warnColor : (on ? textColor : dimColor);
        }

        private void UpdateStamina(float dt)
        {
            if (_stamina == null || _stamina.Model == null) { _staminaGroup.alpha = 0f; return; }
            float n = Mathf.Clamp01(_stamina.Normalized);
            bool exhausted = _stamina.IsExhausted;
            _staminaFill.fillAmount = Mathf.Lerp(_staminaFill.fillAmount, n, 1f - Mathf.Exp(-12f * dt));
            Color c = exhausted ? warnColor : textColor;
            c.a = exhausted ? 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)) : 0.85f;
            _staminaFill.color = c;
            _staminaLabel.text = Loc.T(exhausted ? "숨이 차다" : "스태미나");   // 번역해서 넣는다: 한국어를 넣으면 영어에서 LocUI 가 매 프레임 다시 바꿔 글자 메시를 두 번 짓는다
            _staminaLabel.color = exhausted ? warnColor : dimColor;
            // 가득 찬 채 1.5초 지나면 숨김 (평소엔 화면을 비워 둠)
            _staminaFullFor = n >= 0.999f && !exhausted ? _staminaFullFor + dt : 0f;
            Fade(_staminaGroup, _staminaFullFor < 1.5f, dt, 4f);
        }

        private void UpdateHotbar(float dt)
        {
            if (_inventory == null || _inventory.Model == null) { _hotbarGroup.alpha = 0f; return; }
            var model = _inventory.Model;
            EnsureSlots(model.SlotCount);

            // 내용이 바뀌었는지 (아이템·개수·선택) → 바뀌면 잠깐 선명하게
            var sig = new System.Text.StringBuilder();
            sig.Append(_inventory.SelectedIndex).Append('|');
            for (int i = 0; i < model.SlotCount; i++)
            {
                var slot = model.GetSlot(i);
                sig.Append(slot.IsEmpty ? "-" : ((ItemData)slot.Item).Id + "x" + slot.Count).Append(',');
            }
            string signature = sig.ToString();
            if (signature != _lastSignature)
            {
                _lastSignature = signature;
                _hotbarWake = 3f;
                RefreshSlots(model);
            }
            if (_inventory.SelectedIndex != _lastSelected)
            {
                _lastSelected = _inventory.SelectedIndex;
                ItemData item = _inventory.SelectedItem;
                _selectedName.text = item != null ? item.displayName : "빈 손";
                _nameWake = 2f;
            }

            _hotbarWake -= dt;
            _nameWake -= dt;
            float target = _hotbarWake > 0f ? 1f : 0.45f; // 가만히 있으면 흐리게
            _hotbarGroup.alpha = Mathf.MoveTowards(_hotbarGroup.alpha, target, dt * (target > _hotbarGroup.alpha ? 8f : 1.5f));
            Fade(_selectedNameGroup, _nameWake > 0f, dt, 6f);

            for (int i = 0; i < _slots.Count; i++)
            {
                bool sel = i == _inventory.SelectedIndex;
                var s = _slots[i];
                float scale = Mathf.Lerp(s.rt.localScale.x, sel ? 1.08f : 1f, 1f - Mathf.Exp(-16f * dt));
                s.rt.localScale = new Vector3(scale, scale, 1f);
                Color b = sel ? new Color(textColor.r, textColor.g, textColor.b, 0.9f) : new Color(1f, 1f, 1f, 0.1f);
                s.border.color = Color.Lerp(s.border.color, b, 1f - Mathf.Exp(-16f * dt));
                s.number.color = sel ? textColor : dimColor;
            }
        }

        private void RefreshSlots(InventoryModel model)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                var s = _slots[i];
                var slot = model.GetSlot(i);
                ItemData item = slot.IsEmpty ? null : slot.Item as ItemData;
                Sprite iconSprite = ItemIconRenderer.Get(item); // icon 이 없으면 3D 모델로 그려서 만듦
                bool hasIcon = iconSprite != null;
                s.icon.gameObject.SetActive(hasIcon);
                if (hasIcon) s.icon.sprite = iconSprite;
                s.label.gameObject.SetActive(item != null && !hasIcon);
                if (item != null) s.label.text = item.displayName;
                s.count.text = item != null && slot.Count > 1 ? "×" + slot.Count : "";
            }
        }

        private void UpdateVignette(float dt, bool dead)
        {
            float a = 0f;
            if (_hiding != null && _hiding.IsHidden) a = 0.75f;                       // 숨으면 시야가 좁아짐
            else if (_stamina != null && _stamina.Model != null && _stamina.IsExhausted)
                a = 0.35f + 0.1f * Mathf.Sin(Time.unscaledTime * 3f);                // 탈진하면 숨쉬듯 어두워짐
            if (dead) a = 0f;
            Color c = _vignetteImg.color;
            c.a = Mathf.MoveTowards(c.a, a, dt * 1.5f);
            _vignetteImg.color = c;
        }

        private void UpdateDeath(float dt, bool dead)
        {
            if (dead && _deathTime < 0f) _deathTime = Time.unscaledTime;
            if (!dead) _deathTime = -1f;
            float t = dead ? Time.unscaledTime - _deathTime : 0f;
            _deathGroup.alpha = Mathf.MoveTowards(_deathGroup.alpha, dead ? 1f : 0f, dt * (dead ? 0.8f : 4f));
            // 제목은 먼저, 안내는 조금 뒤에
            Color tc = _deathTitle.color; tc.a = Mathf.Clamp01((t - 0.6f) / 0.8f); _deathTitle.color = tc;
            Color sc = _deathSub.color; sc.a = Mathf.Clamp01((t - 1.8f) / 0.8f) * 0.7f; _deathSub.color = sc;
            if (dead && t > 1.8f && ((Keyboard.current != null && Keyboard.current[restartKey].wasPressedThisFrame) || MarketControls.PadPressed(p => p.buttonSouth))) GameFlow.Restart();
        }

        // ───────────────────────── 알림 ─────────────────────────

        private const float ToastDefaultLife = 3.5f;
        private const float ToastMaxTextWidth = 760f; // 이보다 긴 문구는 줄바꿈

        private void OnMessage(string msg, float seconds)
        {
            if (string.IsNullOrEmpty(msg) || _toastRoot == null) return;
            msg = Loc.T(msg); // 폭을 재기 전에 번역해야 알림 크기가 맞고, 한국어가 잠깐 비치지 않음
            float life = seconds > 0f ? seconds : ToastDefaultLife;
            // 같은 문구가 연달아 오면 새로 만들지 않고 시간만 늘림
            if (_toasts.Count > 0)
            {
                Toast last = _toasts[_toasts.Count - 1];
                Text lt = last.rt.GetComponentInChildren<Text>();
                if (lt != null && lt.text == msg) { last.born = Time.unscaledTime; last.life = Mathf.Max(last.life, life); return; }
            }
            if (_toasts.Count >= 3) { Destroy(_toasts[0].rt.gameObject); _toasts.RemoveAt(0); }

            var rt = Rect("Toast", _toastRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(10f, 40f));
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = _rounded; bg.type = Image.Type.Sliced; bg.color = panelColor; bg.raycastTarget = false;
            Text t = Label(rt, msg, 21, textColor, TextAnchor.MiddleCenter);
            Stretch((RectTransform)t.transform, 22f, 0f);
            // 짧은 문구는 한 줄, 긴 문구(시작 안내 등)는 폭을 넘지 않게 줄바꿈
            float textW = Mathf.Min(t.preferredWidth, ToastMaxTextWidth);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            float textH = t.cachedTextGeneratorForLayout.GetPreferredHeight(msg, t.GetGenerationSettings(new Vector2(textW, 0f))) / Mathf.Max(0.01f, t.pixelsPerUnit);
            float h = Mathf.Max(42f, textH + 16f);
            rt.sizeDelta = new Vector2(textW + 44f, h);
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            _toasts.Add(new Toast { rt = rt, group = g, born = Time.unscaledTime, life = life, height = h });
        }

        private void UpdateToasts()
        {
            float y = 0f;
            for (int i = _toasts.Count - 1; i >= 0; i--) // 최신이 위
            {
                Toast t = _toasts[i];
                float life = t.life > 0f ? t.life : ToastDefaultLife;
                float age = Time.unscaledTime - t.born;
                if (age > life + 0.5f) { Destroy(t.rt.gameObject); _toasts.RemoveAt(i); continue; }
                float a = age < 0.2f ? age / 0.2f : (age > life ? 1f - (age - life) / 0.5f : 1f);
                t.group.alpha = a;
                Vector2 target = new Vector2(0f, -y - (1f - Mathf.Clamp01(age / 0.2f)) * 8f);
                t.rt.anchoredPosition = Vector2.Lerp(t.rt.anchoredPosition, target, 0.35f);
                y += Mathf.Max(42f, t.height) + 8f;
            }
        }

        // ───────────────────────── 화면 만들기 ─────────────────────────

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("GameHUD (Canvas)");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; // 모든 카메라(1인칭 팔 포함) 위에 그림
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _root = Rect("Root", canvasGo.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // 가장자리 어둡게 (숨기·탈진) — HUD 숨겨도 유지
            _vignetteImg = Img(Rect("Vignette", _root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), _vignette, new Color(0f, 0f, 0f, 0f));

            var hud = Rect("HUD", _root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _hudGroup = hud.gameObject.AddComponent<CanvasGroup>();
            _hudGroup.blocksRaycasts = false;

            BuildCenter(hud);
            BuildToasts(hud);
            BuildStatus(hud);
            BuildFuses(hud);
            BuildHotbar(hud);
            BuildDeath();
        }

        private void BuildCenter(RectTransform hud)
        {
            Vector2 mid = new Vector2(0.5f, 0.5f);
            _dot = Rect("Dot", hud, mid, mid, mid, Vector2.zero, new Vector2(5f, 5f));
            _dotImg = Img(_dot, _circle, new Color(1f, 1f, 1f, 0.5f));

            // [E] 안내: 점 바로 아래
            var prompt = Rect("Prompt", hud, mid, mid, new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(800f, 40f));
            _promptGroup = prompt.gameObject.AddComponent<CanvasGroup>();
            _promptGroup.alpha = 0f;
            var layout = prompt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 12f;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = false; layout.childForceExpandHeight = false;

            _keyCap = Rect("Key", prompt, mid, mid, mid, Vector2.zero, new Vector2(34f, 34f));
            var keyLe = _keyCap.gameObject.AddComponent<LayoutElement>();
            keyLe.preferredWidth = 34f; keyLe.preferredHeight = 34f;
            var keyBg = Img(_keyCap, _rounded, panelColor); keyBg.type = Image.Type.Sliced;
            var keyBorder = Img(Rect("Border", _keyCap, Vector2.zero, Vector2.one, mid, Vector2.zero, Vector2.zero), _outline, new Color(1f, 1f, 1f, 0.75f));
            keyBorder.type = Image.Type.Sliced;
            _keyText = Label(_keyCap, "E", 19, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch((RectTransform)_keyText.transform, 0f, 0f);

            _promptText = Label(prompt, "", 22, textColor, TextAnchor.MiddleLeft);
            var pLe = _promptText.gameObject.AddComponent<LayoutElement>();
            pLe.preferredHeight = 34f;

            // 진행 링 (먹기·갈아입기)
            var ring = Rect("Ring", hud, mid, mid, mid, Vector2.zero, new Vector2(56f, 56f));
            _ringGroup = ring.gameObject.AddComponent<CanvasGroup>();
            _ringGroup.alpha = 0f;
            Img(ring, _ring, new Color(1f, 1f, 1f, 0.15f));
            _ringFill = Img(Rect("Fill", ring, Vector2.zero, Vector2.one, mid, Vector2.zero, Vector2.zero), _ring, textColor);
            _ringFill.type = Image.Type.Filled;
            _ringFill.fillMethod = Image.FillMethod.Radial360;
            _ringFill.fillOrigin = (int)Image.Origin360.Top;
            _ringFill.fillClockwise = true;
            _ringFill.fillAmount = 0f;
            _ringLabel = Label(ring, "", 18, dimColor, TextAnchor.UpperCenter);
            var rl = (RectTransform)_ringLabel.transform;
            rl.anchorMin = rl.anchorMax = new Vector2(0.5f, 0f); rl.pivot = new Vector2(0.5f, 1f);
            rl.anchoredPosition = new Vector2(0f, -10f); rl.sizeDelta = new Vector2(600f, 30f);
        }

        private void BuildToasts(RectTransform hud)
        {
            _toastRoot = Rect("Toasts", hud, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(900f, 200f));
        }

        private void BuildStatus(RectTransform hud)
        {
            Vector2 bl = Vector2.zero;
            var status = Rect("Status", hud, bl, bl, bl, new Vector2(56f, 52f), new Vector2(260f, 114f));

            // 손전등: 배터리 모양 + %
            var light = Rect("Flashlight", status, bl, bl, bl, Vector2.zero, new Vector2(260f, 30f));
            _lightGroup = light.gameObject.AddComponent<CanvasGroup>();
            var bat = Rect("Battery", light, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(40f, 18f));
            _batteryFrame = Img(bat, _outline, textColor); _batteryFrame.type = Image.Type.Sliced;
            _batteryFrame.pixelsPerUnitMultiplier = 2f; // 작은 배터리 모양에 맞게 모서리를 작게
            _batteryNub = Img(Rect("Nub", bat, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2f, 0f), new Vector2(3f, 8f)), _white, textColor);
            var fillArea = Rect("Fill", bat, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8f, -8f));
            _batteryFill = Img(fillArea, _white, textColor);
            _batteryFill.type = Image.Type.Filled;
            _batteryFill.fillMethod = Image.FillMethod.Horizontal;
            _batteryText = Label(light, "100%", 20, textColor, TextAnchor.MiddleLeft);
            var bt = (RectTransform)_batteryText.transform;
            bt.anchorMin = bt.anchorMax = new Vector2(0f, 0.5f); bt.pivot = new Vector2(0f, 0.5f);
            bt.anchoredPosition = new Vector2(54f, 0f); bt.sizeDelta = new Vector2(100f, 30f);

            // 스태미나: 얇은 막대 (가득 차면 숨김). 배터리 줄(높이 30)과 겹쳐 보이지 않게 36 띄움
            var st = Rect("Stamina", status, bl, bl, bl, new Vector2(0f, 66f), new Vector2(220f, 36f));
            _staminaGroup = st.gameObject.AddComponent<CanvasGroup>();
            _staminaGroup.alpha = 0f;
            _staminaLabel = Label(st, "스태미나", 15, dimColor, TextAnchor.LowerLeft);
            var sl = (RectTransform)_staminaLabel.transform;
            sl.anchorMin = new Vector2(0f, 1f); sl.anchorMax = new Vector2(1f, 1f); sl.pivot = new Vector2(0f, 1f);
            sl.anchoredPosition = Vector2.zero; sl.sizeDelta = new Vector2(0f, 20f);
            var track = Rect("Track", st, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(0f, 5f));
            Img(track, _white, new Color(1f, 1f, 1f, 0.12f));
            _staminaFill = Img(Rect("Fill", track, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero), _white, textColor);
            _staminaFill.type = Image.Type.Filled;
            _staminaFill.fillMethod = Image.FillMethod.Horizontal;
            _staminaFill.fillAmount = 1f;
        }

        // ── 오른쪽 위: 모은 퓨즈 수 (탈출 조건) ──
        public Color fuseColor = new Color(1f, 0.72f, 0.3f, 1f);

        private void BuildFuses(RectTransform hud)
        {
            Vector2 tr = Vector2.one;
            var root = Rect("Fuses", hud, tr, tr, tr, new Vector2(-48f, -40f), new Vector2(420f, 44f));
            _fuseGroup = root.gameObject.AddComponent<CanvasGroup>();
            _fuseGroup.alpha = 0f;
            Img(Rect("Panel", root, tr, tr, tr, new Vector2(16f, 4f), new Vector2(0f, 52f)), _rounded, panelColor).type = Image.Type.Sliced;
            _fuseIcons = Rect("Icons", root, tr, tr, tr, new Vector2(0f, -6f), new Vector2(0f, 32f));
            var layout = _fuseIcons.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            _fuseText = Label(root, "", 21, textColor, TextAnchor.MiddleRight);
            var t = (RectTransform)_fuseText.transform;
            t.anchorMin = t.anchorMax = tr; t.pivot = tr;
            t.sizeDelta = new Vector2(220f, 32f);
        }

        private void UpdateFuses(float dt)
        {
            var game = MarketGame.Instance;
            bool show = game != null && !game.failed && !game.finished;
            Fade(_fuseGroup, show, dt, 5f);
            if (game == null) return;

            int need = Mathf.Max(1, game.fusesNeeded);
            int have = Mathf.Clamp(game.fuses, 0, need);
            if (need != _fuseNeedShown) RebuildFuseSlots(need);
            if (_fuseShown >= 0 && have > _fuseShown) _fusePulse = 1f; // 새로 주우면 살짝 튐
            _fuseShown = have;
            _fusePulse = Mathf.MoveTowards(_fusePulse, 0f, dt * 2.2f);

            bool all = have >= need;
            for (int i = 0; i < _fuseSlots.Count; i++)
            {
                bool got = i < have;
                var img = _fuseSlots[i];
                img.sprite = got ? _fuse : _fuseOutline;
                img.color = got ? fuseColor : dimColor;
                float pop = (got && i == have - 1) ? 1f + 0.35f * Mathf.Sin(_fusePulse * Mathf.PI) : 1f;
                img.rectTransform.localScale = Vector3.one * pop;
            }

            // 롯데월드 퀴즈 미션이 있으면 다 모은 뒤에는 출구 대신 놀이기구 가동 수를 보여 줌
            var rides = LotteWorld.Gameplay.LWRideMission.Instance;
            int ridesOn = rides == null ? -1 : rides.StartedCount, ridesAll = rides == null ? 0 : rides.Stages.Length;
            bool english = Loc.IsEnglish;
            // 글자와 판 크기는 값이 바뀔 때만 다시 만든다 (매 프레임 새 문자열을 만들고 글자 메시를 다시 짓지 않게).
            // 번역(Loc.T)을 먼저 하고 폭을 잰다: 예전에는 한국어 폭으로 판을 만든 뒤 LocUI 가 영어로 바꿔서, 영어에서는 글자가 판 밖으로 나갔다
            if (have != _fuseTextHave || need != _fuseTextNeed || ridesOn != _fuseTextRides || ridesAll != _fuseTextRidesAll
                || english != _fuseTextEnglish || _fuseSlots.Count != _fuseTextSlots)
            {
                _fuseTextHave = have; _fuseTextNeed = need; _fuseTextRides = ridesOn; _fuseTextRidesAll = ridesAll;
                _fuseTextEnglish = english; _fuseTextSlots = _fuseSlots.Count;
                string after = rides == null || ridesOn >= ridesAll ? "  ·  출구로" : "  ·  놀이기구 " + ridesOn + " / " + ridesAll;
                _fuseText.text = Loc.T(all ? "퓨즈 " + have + " / " + need + after : "퓨즈 " + have + " / " + need);
                _fuseText.color = all ? fuseColor : textColor;
                // 아이콘 왼쪽에 글자, 뒤에 반투명 판
                float iconsW = _fuseSlots.Count * 34f + Mathf.Max(0, _fuseSlots.Count - 1) * 8f;
                _fuseIcons.sizeDelta = new Vector2(iconsW, 32f);
                var t = (RectTransform)_fuseText.transform;
                t.anchoredPosition = new Vector2(-iconsW - 14f, -6f);
                float textW = _fuseText.preferredWidth;
                var panel = (RectTransform)_fuseGroup.transform.GetChild(0);
                panel.sizeDelta = new Vector2(iconsW + 14f + textW + 32f, 52f);
            }
        }

        private void RebuildFuseSlots(int need)
        {
            foreach (var s in _fuseSlots) if (s != null) Destroy(s.gameObject);
            _fuseSlots.Clear();
            int n = Mathf.Min(need, 8); // 너무 많으면 8칸까지만 (글자로 정확한 수 표시)
            for (int i = 0; i < n; i++)
            {
                var rt = Rect("Fuse" + (i + 1), _fuseIcons, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 15f));
                _fuseSlots.Add(Img(rt, _fuseOutline, dimColor));
            }
            _fuseNeedShown = need;
            _fuseShown = -1;
        }

        private void BuildHotbar(RectTransform hud)
        {
            Vector2 bc = new Vector2(0.5f, 0f);
            var bar = Rect("Hotbar", hud, bc, bc, bc, new Vector2(0f, 40f), new Vector2(600f, 70f));
            _hotbarGroup = bar.gameObject.AddComponent<CanvasGroup>();
            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 10f;
            layout.childControlWidth = false; layout.childControlHeight = false;
            layout.childForceExpandWidth = false; layout.childForceExpandHeight = false;

            var name = Rect("SelectedName", hud, bc, bc, bc, new Vector2(0f, 124f), new Vector2(600f, 30f));
            _selectedNameGroup = name.gameObject.AddComponent<CanvasGroup>();
            _selectedNameGroup.alpha = 0f;
            _selectedName = Label(name, "", 20, textColor, TextAnchor.MiddleCenter);
            Stretch((RectTransform)_selectedName.transform, 0f, 0f);
        }

        private void EnsureSlots(int count)
        {
            if (_slots.Count == count) return;
            RectTransform bar = (RectTransform)_hotbarGroup.transform;
            foreach (var s in _slots) Destroy(s.rt.gameObject);
            _slots.Clear();
            Vector2 mid = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < count; i++)
            {
                var rt = Rect("Slot" + (i + 1), bar, mid, mid, mid, Vector2.zero, new Vector2(72f, 72f));
                var bg = Img(rt, _rounded, panelColor); bg.type = Image.Type.Sliced;
                var border = Img(Rect("Border", rt, Vector2.zero, Vector2.one, mid, Vector2.zero, Vector2.zero), _outline, new Color(1f, 1f, 1f, 0.1f));
                border.type = Image.Type.Sliced;
                var icon = Img(Rect("Icon", rt, Vector2.zero, Vector2.one, mid, Vector2.zero, new Vector2(-10f, -10f)), null, Color.white);
                icon.preserveAspect = true;
                icon.gameObject.SetActive(false);
                Text label = Label(rt, "", 14, textColor, TextAnchor.MiddleCenter);
                Stretch((RectTransform)label.transform, 5f, 5f);
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 9; label.resizeTextMaxSize = 14;
                Text number = Label(rt, (i + 1).ToString(), 12, dimColor, TextAnchor.UpperLeft);
                var nr = (RectTransform)number.transform;
                nr.anchorMin = nr.anchorMax = new Vector2(0f, 1f); nr.pivot = new Vector2(0f, 1f);
                nr.anchoredPosition = new Vector2(6f, -3f); nr.sizeDelta = new Vector2(20f, 16f);
                Text cnt = Label(rt, "", 13, textColor, TextAnchor.LowerRight);
                var cr = (RectTransform)cnt.transform;
                cr.anchorMin = cr.anchorMax = new Vector2(1f, 0f); cr.pivot = new Vector2(1f, 0f);
                cr.anchoredPosition = new Vector2(-6f, 3f); cr.sizeDelta = new Vector2(40f, 18f);
                _slots.Add(new Slot { rt = rt, border = border, icon = icon, label = label, count = cnt, number = number });
            }
            _lastSignature = null;
        }

        private void BuildDeath()
        {
            var death = Rect("Death", _root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _deathGroup = death.gameObject.AddComponent<CanvasGroup>();
            _deathGroup.alpha = 0f;
            _deathGroup.blocksRaycasts = false;
            Img(death, _white, new Color(0.02f, 0f, 0f, 0.88f));
            Img(Rect("Edge", death, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), _vignette, new Color(0.35f, 0f, 0f, 0.9f));
            Vector2 mid = new Vector2(0.5f, 0.5f);
            _deathTitle = Label(Rect("Title", death, mid, mid, mid, new Vector2(0f, 30f), new Vector2(1200f, 120f)), "잡혔다", 84, new Color(0.78f, 0.12f, 0.1f, 0f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch((RectTransform)_deathTitle.transform, 0f, 0f);
            _deathSub = Label(Rect("Sub", death, mid, mid, mid, new Vector2(0f, -60f), new Vector2(1200f, 40f)), "[" + restartKey + "]  다시 시작", 22, new Color(textColor.r, textColor.g, textColor.b, 0f), TextAnchor.MiddleCenter);
            Stretch((RectTransform)_deathSub.transform, 0f, 0f);
        }

        // ───────────────────────── 도우미 ─────────────────────────

        private static void Fade(CanvasGroup g, bool show, float dt, float speed)
        {
            g.alpha = Mathf.MoveTowards(g.alpha, show ? 1f : 0f, dt * speed);
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        private static void Stretch(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(-2f * padX, -2f * padY);
        }

        private static Image Img(RectTransform rt, Sprite sprite, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private Text Label(Transform parent, string text, int size, Color color, TextAnchor align, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(400f, size + 12f);
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var shadow = go.AddComponent<Shadow>(); // 밝은 배경에서도 읽히게
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(1f, -1f);
            return t;
        }

        /// <summary>UI 에 쓸 동그라미·링·둥근 사각형·비네트를 코드로 만듦 (이미지 파일 없이)</summary>
        private void MakeSprites()
        {
            _white = Make(4, 4, (x, y) => 1f, Vector4.zero);
            _circle = Make(64, 64, (x, y) => Disc(x, y, 64, 31f), Vector4.zero);
            _ring = Make(128, 128, (x, y) => Mathf.Min(Disc(x, y, 128, 63f), 1f - Disc(x, y, 128, 57f)), Vector4.zero);
            _rounded = Make(32, 32, (x, y) => RoundRect(x, y, 32, 9f), new Vector4(12, 12, 12, 12));
            _outline = Make(32, 32, (x, y) => Mathf.Min(RoundRect(x, y, 32, 9f), 1f - RoundRectInner(x, y, 32, 9f, 2f)), new Vector4(12, 12, 12, 12));
            // 유리관 퓨즈 (양쪽 금속 캡 + 가운데 몸통): 채운 것 / 테두리만
            _fuse = Make(68, 30, (x, y) => FuseShape(x, y, 0f), Vector4.zero);
            _fuseOutline = Make(68, 30, (x, y) => Mathf.Min(FuseShape(x, y, 0f), 1f - FuseShape(x, y, 2.5f)), Vector4.zero);
            _vignette = Make(256, 256, (x, y) =>
            {
                float dx = (x + 0.5f) / 128f - 1f, dy = (y + 0.5f) / 128f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.41421f;
                return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, d));
            }, Vector4.zero);
        }

        private static float FuseShape(int x, int y, float shrink)
        {
            float px = x + 0.5f, py = y + 0.5f;
            float capL = Box(px, py, 7.5f, 15f, 7f - shrink, 13.5f - shrink);
            float capR = Box(px, py, 60.5f, 15f, 7f - shrink, 13.5f - shrink);
            float body = Box(px, py, 34f, 15f, 21f - shrink, 9.5f - shrink);
            return Mathf.Max(body, Mathf.Max(capL, capR));
        }

        private static float Box(float px, float py, float cx, float cy, float hx, float hy)
        {
            if (hx <= 0f || hy <= 0f) return 0f;
            return Mathf.Clamp01(Mathf.Min(hx - Mathf.Abs(px - cx), hy - Mathf.Abs(py - cy)) + 0.5f);
        }

        private static float Disc(int x, int y, int size, float r)
        {
            float c = size * 0.5f;
            float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
            return Mathf.Clamp01(r - d + 0.5f); // 가장자리 부드럽게
        }

        private static float RoundRect(int x, int y, int size, float r)
        {
            float px = x + 0.5f, py = y + 0.5f;
            float cx = Mathf.Clamp(px, r, size - r), cy = Mathf.Clamp(py, r, size - r);
            float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
            return Mathf.Clamp01(r - d + 0.5f);
        }

        private static float RoundRectInner(int x, int y, int size, float r, float border)
        {
            float px = x + 0.5f - border, py = y + 0.5f - border;
            float s = size - 2f * border, ri = Mathf.Max(0.5f, r - border);
            float cx = Mathf.Clamp(px, ri, s - ri), cy = Mathf.Clamp(py, ri, s - ri);
            float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
            if (px < 0f || py < 0f || px > s || py > s) return 0f;
            return Mathf.Clamp01(ri - d + 0.5f);
        }

        private static Sprite Make(int w, int h, System.Func<int, int, float> alpha, Vector4 border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x, y)) * 255f));
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}
