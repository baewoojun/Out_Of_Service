using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OutOfService
{
    // 타이틀 화면. 제목은 고장 난 간판처럼 가끔 깜빡이고,
    // 아래 줄에서는 마감 방송이 한 글자씩 끝없이 반복된다.
    public sealed class TitleMenu : MonoBehaviour
    {
        static string Broadcast => Loc.T(BroadcastKo);
        const string BroadcastKo = "고객 여러분, 오늘도 저희 매장을 찾아주셔서 감사합니다. 영업이 모두 종료되었습니다…";
        const string Glitch = "■□▒░▓#%&?";

        [SerializeField] CanvasGroup screen;
        [SerializeField] UnityEngine.UI.Image blackout;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text broadcast;
        [SerializeField] UnityEngine.UI.RawImage grain;
        [SerializeField] UnityEngine.UI.Button startButton;
        [SerializeField] UnityEngine.UI.Button controlsButton;
        [SerializeField] UnityEngine.UI.Button quitButton;
        [SerializeField] CanvasGroup controlsPanel;
        [SerializeField] TMP_Text controlsBody;
        [SerializeField] UnityEngine.UI.Button controlsCloseButton;
        internal TMP_FontAsset MenuFont => title.font;

        [Header("배경 음악 (Resources/Title/TitleTheme)")]
        [SerializeField, Range(0f, 1f)] float musicVolume = 0.6f;
        AudioSource music;

        float flickerUntil, nextFlicker, broadcastClock, leaving = -1f;
        bool continueLotteWorld, continueUniversity;
        bool controlsOpen;
        Texture2D grainTexture;
        Color32[] grainPixels;
        readonly StringBuilder builder = new StringBuilder();
        readonly System.Random random = new System.Random();
        float nextGrain;

        void Awake()
        {
            ApplyFrameCap();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            startButton.onClick.AddListener(StartGame);
            MarketMenuActions.AddAfter(startButton, "Homeway Online", "홈웨이 멀티플레이", () =>
            {
                if (leaving < 0f && !controlsOpen) HomewayRoom.Open(screen);
            });
            if (MarketCheckpoint.CanContinue)
                MarketMenuActions.AddAfter(startButton, "Continue Market", "저장한 마트 이어하기", () =>
                {
                    if (leaving < 0f && GameFlow.PrepareMarketContinue()) StartGame();
                });
            // 롯데월드까지 갔으면 거기서 이어하기 (주운 퓨즈 유지, 서쪽 성문부터)
            if (LotteWorld.Gameplay.LWCheckpoint.CanContinue)
                MarketMenuActions.AddAfter(startButton, "Continue LotteWorld", GameNames.Park + " 이어하기", () =>
                {
                    if (leaving >= 0f) return;
                    continueLotteWorld = true;
                    StartGame();
                });
            // 대학교까지 갔으면 거기서 이어하기 (주운 퓨즈 유지, 마지막으로 주운 퓨즈 방 앞부터)
            if (Hanul.UniCheckpoint.CanContinue)
                MarketMenuActions.AddAfter(startButton, "Continue University", GameNames.University + " 이어하기", () =>
                {
                    if (leaving >= 0f) return;
                    continueUniversity = true;
                    StartGame();
                });
            controlsButton.onClick.AddListener(() => SetControls(true));
            controlsCloseButton.onClick.AddListener(() => SetControls(false));
            quitButton.onClick.AddListener(GameFlow.Quit);
            SetControls(false);
            blackout.color = Color.black;
            nextFlicker = 2.5f;
            if (grain) CreateGrain();
            StartMusic();
        }

        // 타이틀 음악: 화면이 밝아질 때 같이 커지고, 게임 시작을 누르면 화면과 함께 잦아든다. 계속 반복 재생.
        void StartMusic()
        {
            var clip = Resources.Load<AudioClip>("Title/TitleTheme");
            if (clip == null) return;
            music = gameObject.AddComponent<AudioSource>();
            music.clip = clip;
            music.loop = true;
            music.playOnAwake = false;
            music.spatialBlend = 0f;
            music.ignoreListenerPause = true;
            music.volume = 0f;
            music.Play();
        }

        void Start()
        {
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }

        void OnDestroy()
        {
            if (grainTexture) Destroy(grainTexture);
        }

        void Update()
        {
            float now = Time.unscaledTime;

            // 처음에는 검은 화면에서 서서히 밝아지고, 시작을 누르면 다시 어두워진다.
            float black = leaving >= 0f
                ? Mathf.Clamp01((now - leaving) / 1.1f)
                : 1f - Mathf.Clamp01((Time.timeSinceLevelLoad - 0.3f) / 2.2f);
            blackout.color = new Color(0f, 0f, 0f, black);
            if (music) music.volume = musicVolume * (1f - black);
            if (leaving >= 0f && now - leaving > 1.25f)
            {
                leaving = float.MaxValue;
                if (continueUniversity) GameFlow.ContinueUniversity();
                else if (continueLotteWorld) GameFlow.ContinueLotteWorld();
                else GameFlow.StartGame();
            }

            // 간판 깜빡임: 몇 초에 한 번, 짧게 두세 번 꺼졌다 켜진다.
            if (now > nextFlicker)
            {
                flickerUntil = now + Random.Range(0.12f, 0.35f);
                nextFlicker = now + Random.Range(2.5f, 6.5f);
            }
            float lit = now < flickerUntil ? (Mathf.PerlinNoise(now * 40f, 0f) > 0.5f ? 1f : 0.18f) : 1f;
            title.alpha = lit;

            UpdateBroadcast();
            if (grain) UpdateGrain();

            if (controlsOpen && UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                SetControls(false);
        }

        void StartGame()
        {
            if (leaving >= 0f) return;
            leaving = Time.unscaledTime;
            screen.interactable = false;
        }

        void SetControls(bool show)
        {
            controlsOpen = show;
            controlsPanel.alpha = show ? 1f : 0f;
            controlsPanel.interactable = show;
            controlsPanel.blocksRaycasts = show;
            controlsPanel.gameObject.SetActive(show);
            if (show && controlsBody) controlsBody.text = ControlsText();
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(show ? controlsCloseButton.gameObject : controlsButton.gameObject);
        }

        void UpdateBroadcast()
        {
            // 한 글자씩 찍히고 → 잠시 멈췄다가 → 꺼지고 → 처음부터 다시.
            broadcastClock += Time.unscaledDeltaTime;
            float typing = Broadcast.Length / 14f;
            float cycle = typing + 3.2f + 1.4f;
            float t = broadcastClock % cycle;
            int count = Mathf.Clamp(Mathf.FloorToInt(t * 14f), 0, Broadcast.Length);
            bool off = t > typing + 3.2f;

            builder.Clear();
            if (!off)
            {
                for (int i = 0; i < count; i++)
                {
                    char c = Broadcast[i];
                    builder.Append(c != ' ' && random.NextDouble() < 0.006 ? Glitch[random.Next(Glitch.Length)] : c);
                }
                if (count < Broadcast.Length && (int)(Time.unscaledTime * 3f) % 2 == 0) builder.Append('_');
            }
            broadcast.SetText(builder);
        }

        void CreateGrain()
        {
            const int size = 128;
            grainTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            grainPixels = new Color32[size * size];
            grain.texture = grainTexture;
            UpdateGrain();
        }

        void UpdateGrain()
        {
            // 초당 20번 (예전에는 3프레임마다라 FPS 가 높을수록 텍스처를 더 자주 다시 만들었다)
            if (Time.unscaledTime < nextGrain && grainPixels[0].a != 0) return;
            nextGrain = Time.unscaledTime + .05f;
            for (int i = 0; i < grainPixels.Length; i++)
            {
                // Linear 색 공간이라 아주 작은 값도 눈에 잘 보인다. 알파를 낮게 유지할 것.
                byte v = (byte)random.Next(256);
                grainPixels[i] = new Color32(v, v, v, (byte)(1 + random.Next(v > 220 ? 7 : 3)));
            }
            grainTexture.SetPixels32(grainPixels);
            grainTexture.Apply(false);
            grain.uvRect = new Rect((float)random.NextDouble(), (float)random.NextDouble(), Screen.width / 256f, Screen.height / 256f);
        }

        // 타이틀과 그 뒤 로딩 화면도 게임 설정의 프레임 제한·수직 동기화를 따른다.
        // 예전에는 게임 설정이 맵 안에서만 적용되어 타이틀이 제한 없이 수백 FPS 로 돌며 노트북을 데웠다.
        static void ApplyFrameCap()
        {
            var data = MarketSettingsStore.Load(Path.Combine(Application.persistentDataPath, "market-settings-v1.json"), out _);
            data.Validate();
            QualitySettings.vSyncCount = data.vSync ? 1 : 0;
            Application.targetFrameRate = data.vSync || data.frameLimit == 0 ? -1 : data.frameLimit;
        }

        static string ControlsText()
        {
            // 게임 안 설정에서 키를 바꿨다면 바꾼 키를 보여 준다.
            string path = Path.Combine(Application.persistentDataPath, "market-settings-v1.json");
            var data = MarketSettingsStore.Load(path, out _);
            data.Validate();
            string[] names = { "앞으로", "뒤로", "왼쪽", "오른쪽", "달리기", "점프", "상호작용 · 집기", "손전등 켜기 / 끄기", "맨손", "손전등 들기", "물품 돌려보기 (누르고 유지)", "실패 후 다시 시작", "앉기 (누르고 유지)", "아이템 사용" };
            var text = new StringBuilder();
            for (int i = 0; i < names.Length; i++) names[i] = Loc.T(names[i]);
            text.Append("<color=#9DA39C>").Append(Loc.T("이동")).Append("</color>    ")
                .Append(Loc.T(data.bindings[0].Display)).Append(' ').Append(Loc.T(data.bindings[2].Display)).Append(' ')
                .Append(Loc.T(data.bindings[1].Display)).Append(' ').Append(Loc.T(data.bindings[3].Display)).Append('\n');
            for (int i = 4; i < names.Length; i++)
                text.Append("<color=#9DA39C>").Append(names[i]).Append("</color>    ").Append(Loc.T(data.bindings[i].Display)).Append('\n');
            text.Append("<color=#9DA39C>").Append(Loc.T("일시정지")).Append("</color>    Esc\n\n");
            text.Append("<size=80%><color=#7A807A>").Append(Loc.T("키는 게임 중 Esc → 설정에서 바꿀 수 있습니다.")).Append("</color></size>");
            return text.ToString();
        }
    }
}
