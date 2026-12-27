using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace OutOfService
{
    public class MarketGame : MonoBehaviour
    {
        public static MarketGame Instance { get; private set; }
        public int fuses;
        [Tooltip("탈출에 필요한 퓨즈 수")] public int fusesNeeded = 3;
        [Tooltip("퓨즈를 주웠을 때 문구. {0} = 모은 수, {1} = 필요한 수")] public string fuseMessage = "전원 퓨즈 {0}/{1} 확보. 정문으로 돌아가라.";
        [Tooltip("필요한 수를 다 모았을 때 문구 (비우면 fuseMessage)")] public string allFusesMessage = "";
        public bool HasAllFuses => fuses >= fusesNeeded;
        public bool finished;
        public bool failed;
        public string message = "출구를 열 방법을 찾아라.";
        float messageUntil;
        GUIStyle titleStyle, bodyStyle, slotStyle;
        public bool showHud = false;
        Texture2D bloodVignette;
        Texture2D barTexture;
        float damageFlash;
        int damageStacks;

        void Awake()
        {
            useGUILayout = false;   // OnGUI 에 GUILayout 을 쓰지 않는다: 매 프레임 레이아웃 단계를 건너뛴다
            Instance = this;
            Show(message, 7f);
            CreateBloodTexture();
            barTexture = Texture2D.whiteTexture;
        }

        void Update()
        {
            damageFlash = Mathf.MoveTowards(damageFlash, 0f, Time.deltaTime * 0.38f);
            if (!GameFlow.IsLoading && MarketRenderPreparation.IsReady) ForwardMessage();   // 로딩 화면 뒤에서 문구가 지나가 버리지 않게
            if (failed && !CaughtCutscene.Playing && MarketControls.Pressed(MarketAction.Restart))
                GameFlow.Restart();   // 빌드 목록에 없는 맵(롯데월드)도 다시 열리게 경로로 연다
        }

        public void ShowDamage(int stacks)
        {
            damageStacks = Mathf.Clamp(stacks, 0, 3);
            damageFlash = Mathf.Min(0.8f, damageFlash + 0.46f);
        }

        // 사망·탈출 화면(EndScreen)이 이 두 이벤트를 받는다.
        public static event System.Action Lost;
        public static event System.Action Finished;
        // 퓨즈를 주울 때마다 (모은 수, 필요한 수). 롯데월드는 다 모으면 놀이기구·탈출로를 켠다.
        public static event System.Action<int, int> FuseCollected;

        public void Lose()
        {
            if (failed) return;
            failed = true;
            MarketPlayer.Instance?.LeaveSeatNow();
            RaiseLost();
        }

        // 괴물에게 잡혀 죽었을 때: 잡힘 컷신을 보여 준 뒤 사망 화면으로 넘어간다.
        public void LoseCaught(Transform caughtBy)
        {
            if (failed) return;
            failed = true;
            MarketPlayer.Instance?.LeaveSeatNow();   // 놀이기구에 앉은 채면 먼저 내린다: 컷신 카메라가 움직이는 좌석에 끌려가지 않게
            if (!CaughtCutscene.Play(MarketPlayer.Instance, caughtBy, RaiseLost)) RaiseLost();
        }

        void RaiseLost()
        {
            if (GameFlow.TryDemoSkipMartDeath()) return;   // 시연용: 마트에서 죽으면 바로 롯데월드 (GameFlow.DemoMartDeathGoesToLotteWorld)
            Lost?.Invoke();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Show(string text, float seconds = 3f)
        {
            message = text;
            messageUntil = Time.time + seconds;
            // 옛 OnGUI HUD 는 꺼져 있다 (showHud = false). 그때는 새 HUD(GameHUD) 알림으로 띄운다.
            // 바로 보내지 않고 Update 에서 보낸다: Awake 때는 GameHUD 가 아직 없고, 같은 프레임에 덮어쓴 문구(롯데월드 시작 안내 등)는 마지막 것만 띄우기 위해.
            messageDirty = true;
            messageSeconds = seconds;
        }

        bool messageDirty;
        float messageSeconds;

        void ForwardMessage()
        {
            if (!messageDirty || showHud) return;
            messageDirty = false;
            if (!string.IsNullOrEmpty(message)) HudMessage.Show(message, messageSeconds);   // 로딩이 길었어도 정해진 시간만큼 보여 줌
        }

        public void CollectFuse()
        {
            fuses++;
            string text = HasAllFuses && !string.IsNullOrEmpty(allFusesMessage) ? allFusesMessage : fuseMessage;
            Show(string.Format(text, fuses, fusesNeeded), 5f);
            FuseCollected?.Invoke(fuses, fusesNeeded);
        }

        public void Finish()
        {
            if (finished) return;
            finished = true;
            Finished?.Invoke();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnGUI()
        {
            if (GameFlow.IsLoading || !MarketRenderPreparation.IsReady || FinalEnding.Dark >= 1f) return;   // OnGUI 는 엔딩 화면보다 위에 그려진다
            if (!showHud)
            {
                if (bloodVignette != null && (damageFlash > 0f || damageStacks > 0))
                {
                    Color previous = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(damageStacks * 0.19f + damageFlash) * (1f - FinalEnding.Dark));
                    GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), bloodVignette, ScaleMode.StretchToFill, true);
                    GUI.color = previous;
                }
                return;
            }
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
                bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = Color.white } };
                slotStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            }
            MarketPlayer player = MarketPlayer.Instance;
            float hudWidth = Mathf.Min(310, Screen.width - 32);
            GUI.Box(new Rect(16, 16, hudWidth, 72), "");
            GUI.Label(new Rect(29, 20, hudWidth - 26, 30), "영업 종료", titleStyle);
            GUI.Label(new Rect(29, 52, hudWidth - 26, 25), $"퓨즈 {fuses}/{fusesNeeded}", bodyStyle);
            float barWidth = Mathf.Min(180, Screen.width * 0.18f);
            GUI.Box(new Rect(16, Screen.height - 101, barWidth + 32, 65), "");
            GUI.Label(new Rect(27, Screen.height - 96, barWidth, 23), "스태미나", bodyStyle);
            if (player != null)
            {
                DrawBar(new Rect(27, Screen.height - 67, barWidth, 14), player.Stamina, new Color(0.45f, 0.72f, 0.65f));
            }
            float inventoryWidth = Mathf.Min(318, Screen.width - 32);
            float inventoryX = (Screen.width - inventoryWidth) / 2f;
            GUI.Box(new Rect(inventoryX, Screen.height - 130, inventoryWidth, 120), "");
            GUI.Label(new Rect(inventoryX + 12, Screen.height - 123, inventoryWidth - 24, 22), "손전등 배터리", bodyStyle);
            if (player != null)
                DrawBar(new Rect(inventoryX + 12, Screen.height - 98, inventoryWidth - 24, 12), player.Battery, new Color(0.82f, 0.72f, 0.32f));
            string[] slots = { "1  맨손", "2  손전등", "3  계산기" };
            for (int i = 0; i < 3; i++)
            {
                Rect slot = new Rect(inventoryX + 8 + i * ((inventoryWidth - 16) / 3f), Screen.height - 70, (inventoryWidth - 22) / 3f, 53);
                Color previous = GUI.color;
                GUI.color = player != null && player.SelectedSlot == i
                    ? new Color(0.38f, 0.28f, 0.12f, 0.96f)
                    : new Color(0.08f, 0.1f, 0.12f, 0.94f);
                GUI.DrawTexture(slot, barTexture);
                GUI.color = previous;
                GUI.Label(slot, slots[i], slotStyle);
            }
            if (Time.time < messageUntil)
            {
                float messageWidth = Mathf.Min(500, Screen.width - 32);
                GUI.Box(new Rect((Screen.width - messageWidth) / 2f, Screen.height - 190, messageWidth, 55), "");
                GUI.Label(new Rect((Screen.width - messageWidth) / 2f + 15, Screen.height - 178, messageWidth - 30, 35), message, bodyStyle);
            }
            if (bloodVignette != null && (damageFlash > 0f || damageStacks > 0))
            {
                Color previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(damageStacks * 0.19f + damageFlash) * (1f - FinalEnding.Dark));
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), bloodVignette, ScaleMode.StretchToFill, true);
                GUI.color = previous;
            }
            if (CaughtCutscene.Playing)
            {
                // 잡힘 컷신 중에는 HUD 를 그리지 않는다.
            }
            else if (EndScreen.Instance && (failed || finished))
            {
                // 새 사망·탈출 화면이 대신 보여 준다.
            }
            else if (failed)
            {
                GUI.Box(new Rect(Screen.width / 2 - 230, Screen.height / 2 - 65, 460, 130), "");
                GUI.Label(new Rect(Screen.width / 2 - 190, Screen.height / 2 - 40, 420, 40), "사망", titleStyle);
                GUI.Label(new Rect(Screen.width / 2 - 190, Screen.height / 2 + 5, 420, 35), "R을 눌러 다시 시작", bodyStyle);
            }
            else if (finished)
            {
                GUI.Box(new Rect(Screen.width / 2 - 230, Screen.height / 2 - 65, 460, 130), "");
                GUI.Label(new Rect(Screen.width / 2 - 190, Screen.height / 2 - 40, 420, 40), "탈출 성공", titleStyle);
                GUI.Label(new Rect(Screen.width / 2 - 190, Screen.height / 2 + 5, 420, 35), "Esc로 커서를 사용할 수 있다.", bodyStyle);
            }
            else
            {
                GUI.Label(new Rect(Screen.width / 2 - 5, Screen.height / 2 - 12, 20, 25), "+", titleStyle);
            }
#if UNITY_EDITOR
            if (!finished && !failed && GUI.Button(new Rect(Screen.width - 142, Screen.height - 38, 128, 26), "피해 효과 테스트"))
                MarketPlayer.Instance?.TakeDamage(25f);
#endif
        }

        void DrawBar(Rect rect, float fraction, Color fill)
        {
            Color previous = GUI.color;
            GUI.color = new Color(0.05f, 0.06f, 0.07f, 0.9f);
            GUI.DrawTexture(rect, barTexture);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(rect.x + 2, rect.y + 2, (rect.width - 4) * Mathf.Clamp01(fraction), rect.height - 4), barTexture);
            GUI.color = previous;
        }

        void CreateBloodTexture()
        {
            const int size = 256;
            bloodVignette = new Texture2D(size, size, TextureFormat.RGBA32, false);
            bloodVignette.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float edge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    float noise = Mathf.PerlinNoise(x * 0.085f, y * 0.085f) * 0.12f;
                    float alpha = Mathf.SmoothStep(0f, 0.84f, Mathf.Clamp01((edge - 0.43f + noise) / 0.57f));
                    bloodVignette.SetPixel(x, y, new Color(0.42f, 0.015f, 0.02f, alpha));
                }
            bloodVignette.Apply();
        }
    }
}
