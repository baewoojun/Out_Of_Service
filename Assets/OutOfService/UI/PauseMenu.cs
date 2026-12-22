using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace OutOfService
{
    // Esc 일시정지 메뉴. 이 메뉴가 씬에 있으면 Esc 는 여기서 받고,
    // 기존 설정 화면(MarketSettings)은 '설정' 버튼으로만 연다.
    [DefaultExecutionOrder(-150)]
    public sealed class PauseMenu : MonoBehaviour
    {
        public static PauseMenu Instance { get; private set; }
        public static bool IsOpen => Instance && Instance.open;
        internal static bool IsMapOpen => Instance && (Instance.map?.IsOpen ?? false);

        [SerializeField] CanvasGroup group;
        [SerializeField] TMP_Text objective;
        [SerializeField] UnityEngine.UI.Button resumeButton;
        [SerializeField] UnityEngine.UI.Button settingsButton;
        [SerializeField] UnityEngine.UI.Button restartButton;
        [SerializeField] UnityEngine.UI.Button titleButton;
        [SerializeField] UnityEngine.UI.Button quitButton;

        bool open, inSettings;
        MarketMapPanel map;
        MarketClueReader clue;
        public static bool IsReading => Instance && (Instance.clue?.IsOpen ?? false);
        UnityEngine.UI.Button mapButton;
        PlayerInputReader input;
        bool previousInput;
        float previousTimeScale = 1f;
        bool previousAudioPause;
        float fade;

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            resumeButton.onClick.AddListener(Resume);
            settingsButton.onClick.AddListener(OpenSettings);
            restartButton.onClick.AddListener(() => { Close(false); GameFlow.Restart(); });
            titleButton.onClick.AddListener(() => { Close(false); GameFlow.ToTitle(); });
            quitButton.onClick.AddListener(GameFlow.Quit);
            SetVisible(0f);
        }

        void Start()
        {
            if (HomewayRoom.Online)
            {
                restartButton.gameObject.SetActive(false);
                mapButton = MarketMenuActions.AddAfter(resumeButton, "Market map", "층별 지도", OpenMapFromPause);
                return;
            }
            // 틈에 끼었을 때: 조금 전에 서 있던 곳으로 (StuckRescue). 모든 맵에서 쓴다.
            MarketMenuActions.AddAfter(settingsButton, "Unstuck", "끼었을 때 빠져나오기", () => { Close(true); if (StuckRescue.Instance) StuckRescue.Instance.Rescue(); });
            if (!MarketCheckpoint.Instance) return;
            mapButton = MarketMenuActions.AddAfter(resumeButton, "Market map", "층별 지도", OpenMapFromPause);
            MarketMenuActions.AddAfter(mapButton, "Save market", "마트 진행 저장", SaveMarket);
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            if (open) Close(false);
            Instance = null;
        }

        void Update()
        {
            fade = Mathf.MoveTowards(fade, open && !inSettings && !(map?.IsOpen ?? false) ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            SetVisible(fade);

            if (inSettings)
            {
                // 설정 화면을 닫으면(Esc 또는 '게임으로 돌아가기') 일시정지 메뉴로 돌아온다.
                if (!MarketSettings.IsOpen)
                {
                    inSettings = false;
                    ShowCursor();
                    SetVisible(fade);
                    Select(settingsButton);
                }
                return;
            }

            var keyboard = Keyboard.current;
            var game = MarketGame.Instance;
            bool playing = game && !game.finished && !game.failed && !CaughtCutscene.Playing;
            if (clue?.IsOpen ?? false)
            {
                clue.Tick(keyboard, playing);
                return;
            }
            bool padStart = MarketControls.PadPressed(p => p.startButton);
            if (keyboard == null && !padStart) return;
            if (!open && playing && keyboard != null && keyboard.nKey.wasPressedThisFrame && MarketFusePuzzle.CluesEnabled && MarketFusePuzzle.Instance &&
                MarketRenderPreparation.IsReady && !MarketSettings.InputBlocked)
            {
                CreateClueReader();
                clue?.OpenJournal();
                return;
            }
            bool escape = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || padStart;   // 게임패드 Start = 일시정지
            if (map?.IsOpen ?? false)
            {
                if (escape) CloseMap();
                return;
            }
            if (!escape || (HomewayRoom.Online && !HomewayRoom.CanAct)) return;
            if (open) { Resume(); return; }
            if (MarketSettings.InputBlocked || !MarketRenderPreparation.IsReady) return;
            if (MarketGame.Instance && (MarketGame.Instance.failed || MarketGame.Instance.finished)) return;
            Pause();
        }

        public void Pause()
        {
            if (open || inSettings) return;
            if (MarketGame.Instance && (MarketGame.Instance.failed || MarketGame.Instance.finished)) return;
            open = true;
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            var player = MarketPlayer.Instance;
            input = player ? player.GetComponent<PlayerInputReader>() : null;
            if (input)
            {
                previousInput = input.InputEnabled;
                input.InputEnabled = false;
            }
            if (!HomewayRoom.Online)
            {
                Time.timeScale = 0f;
                AudioListener.pause = true;
            }
            MarketPlayer.Instance?.SuspendInspection();
            ShowCursor();

            settingsButton.gameObject.SetActive(MarketSettings.Instance);
            titleButton.gameObject.SetActive(GameFlow.HasTitle);
            if (objective) objective.text = ObjectiveText();
            SetVisible(fade);
            Select(resumeButton);
        }

        public void Resume() => Close(true);

        void Close(bool lockCursor)
        {
            if (!open) return;
            map?.Close();
            open = false;
            if (input) input.InputEnabled = previousInput;
            inSettings = false;
            if (MarketSettings.IsOpen) MarketSettings.Instance.Close();
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            if (lockCursor)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void CreateClueReader()
        {
            if (objective) clue ??= new MarketClueReader(transform, objective.font);
        }

        internal void ReadMarketClue(int floor, int document)
        {
            if (open || !MarketPlayer.Instance) return;
            CreateClueReader();
            clue?.Open(floor, document);
        }

        internal void OpenMapFromPause()
        {
            if (!open || !MarketCheckpoint.Instance || !MarketPlayer.Instance || !objective) return;
            map ??= new MarketMapPanel(transform, objective.font, CloseMap);
            map.Open();
            SetVisible(0);
        }

        void CloseMap()
        {
            if (!(map?.IsOpen ?? false)) return;
            map.Close();
            SetVisible(fade);
            Select(mapButton);
        }

        void SaveMarket()
        {
            if (!open || !MarketCheckpoint.Instance) return;
            MarketCheckpoint.Instance.TrySave(out string message);
            if (objective) objective.text = message;
        }

        void OpenSettings()
        {
            if (!MarketSettings.Instance) return;
            inSettings = true;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            MarketSettings.Instance.Open();
        }

        static string ObjectiveText()
        {
            var game = MarketGame.Instance;
            if (!game) return "";
            return game.HasAllFuses
                ? MarketFusePuzzle.Instance && !MarketFusePuzzle.Instance.Installed ? "목표  ·  정문 배전반에 퓨즈를 장착한다" : "목표  ·  정문으로 돌아가 셔터를 연다"
                : $"목표  ·  전원 퓨즈를 찾는다  ({game.fuses}/{game.fusesNeeded})";
        }

        void SetVisible(float alpha)
        {
            group.alpha = alpha;
            bool pausePage = open && !inSettings && !(map?.IsOpen ?? false);
            bool visible = alpha > 0.001f || pausePage;
            group.blocksRaycasts = pausePage;
            group.interactable = pausePage;
            if (group.gameObject != gameObject && group.gameObject.activeSelf != visible) group.gameObject.SetActive(visible);
        }

        static void ShowCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        static void Select(UnityEngine.UI.Button button)
        {
            if (EventSystem.current && button && button.gameObject.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
