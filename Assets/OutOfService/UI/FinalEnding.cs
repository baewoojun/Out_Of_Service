using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OutOfService
{
    // 마지막 맵(롯데월드)을 탈출했을 때의 최종 엔딩.
    // 화면이 검게 잠기고 → 에필로그 문장이 한 줄씩 떠오르고 → 크레딧이 올라간 뒤 → 타이틀로 돌아간다.
    // 프리팹 없이 코드로 만든다. 문장·크레딧은 아래 표만 고치면 된다. Space / Enter / Esc 로 건너뛰기.
    public sealed class FinalEnding : MonoBehaviour
    {
        static readonly string[] Epilogue =
        {
            "지하 통로 끝의 철문을 밀자, 차가운 새벽 공기가 들어왔다.",
            "등 뒤에서 퍼레이드 음악이 한 번 늘어지듯 울리고는 뚝 끊겼다.",
            "마트의 마감 방송도, 놀이공원의 불빛도 더는 따라오지 않았다.",
            "아침이 되면 사람들은 이곳을 '서비스 종료'라고 부를 것이다.",
            "그 안에서 무엇이 아직 손님을 기다리고 있는지는 아무도 모른 채.",
        };

        // 대학교(마지막 맵)에서 탈출했을 때. 대학교 씬이 없는 빌드에서는 위의 놀이공원 문장을 쓴다.
        static readonly string[] EpilogueUniversity =
        {
            "정문 셔터 밑으로 빠져나오자, 차가운 새벽 공기가 들어왔다.",
            "등 뒤에서 수업 종이 한 번 늘어지듯 울리고는 뚝 끊겼다.",
            "돌아본 본관에는 불 켜진 창이 하나도 없었다.",
            "아침이 되면 사람들은 이곳을 '서비스 종료'라고 부를 것이다.",
            "그 안에서 무엇이 아직 다음 사람을 기다리고 있는지는 아무도 모른 채.",
        };

        static readonly string[] Credits =
        {
            "<size=120%><b>OUT OF SERVICE</b></size>",
            "",
            "",
            "<size=80%>기획 · 개발</size>",
            "OUT OF SERVICE 팀",
            "",
            "<size=80%>맵</size>",
            "홈웨이 마트",
            GameNames.Park + " " + GameNames.Indoor + " · " + GameNames.Outdoor,
            GameNames.University + " 본관",
            "",
            "<size=80%>괴물</size>",
            "시식 코너 아줌마 · 토끼 · 거북이 · 마네킹",
            "",
            "",
            "플레이해 주셔서 감사합니다.",
        };

        public static bool Playing { get; private set; }

        CanvasGroup group;
        TextMeshProUGUI line, credits, total, skipHint;
        float startVolume;
        bool skip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { Playing = false; }

        /// <summary>최종 엔딩을 튼다. 이미 틀고 있으면 아무것도 안 함.</summary>
        public static void Play()
        {
            if (Playing) return;
            Playing = true;
            var go = new GameObject("Final Ending");
            go.AddComponent<FinalEnding>();
        }

        void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20000;   // HUD·사망 화면 위, 로딩 화면 아래
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var back = new GameObject("Black", typeof(RectTransform)).AddComponent<Image>();
            back.transform.SetParent(transform, false);
            Stretch(back.rectTransform);
            back.color = Color.black;

            var font = LoadingScreen.FindFont();
            line = Label("Line", font, 38, new Color(0.86f, 0.85f, 0.80f));
            credits = Label("Credits", font, 40, new Color(0.86f, 0.85f, 0.80f));
            credits.alignment = TextAlignmentOptions.Top;
            total = Label("Total", font, 26, new Color(0.62f, 0.60f, 0.55f));
            skipHint = Label("Skip", font, 22, new Color(0.5f, 0.5f, 0.46f));
            skipHint.text = "Space  건너뛰기";
            skipHint.alignment = TextAlignmentOptions.BottomRight;
            skipHint.rectTransform.offsetMin = new Vector2(0, 48); skipHint.rectTransform.offsetMax = new Vector2(-64, 0);
            total.alignment = TextAlignmentOptions.Bottom;
            total.rectTransform.offsetMin = new Vector2(0, 110);

            startVolume = AudioListener.volume;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
            StartCoroutine(Run());
        }

        void OnDestroy()
        {
            Playing = false;
            AudioListener.volume = startVolume;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) skip = true;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) skip = true;
            if (MarketControls.PadPressed(p => p.buttonSouth) || MarketControls.PadPressed(p => p.startButton)) skip = true;
        }

        IEnumerator Run()
        {
            // 1) 화면과 소리가 함께 잠긴다
            for (float t = 0f; t < 2.2f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 2.2f);
                group.alpha = k;
                AudioListener.volume = startVolume * (1f - k);
                yield return null;
            }
            group.alpha = 1f;
            AudioListener.volume = 0f;
            Time.timeScale = 0f;   // 뒤에서 괴물·기구가 계속 움직이지 않게
            yield return Wait(0.8f);

            // 2) 에필로그: 한 줄씩 떠올랐다 사라진다
            foreach (string text in UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameFlow.UniversityScene ? EpilogueUniversity : Epilogue)
            {
                if (skip) break;
                line.text = text;
                yield return Fade(line, 0f, 1f, 1.1f);
                yield return Wait(Mathf.Clamp(text.Length * 0.085f, 2.4f, 4.2f));
                yield return Fade(line, 1f, 0f, 0.9f);
                yield return Wait(0.35f);
            }
            line.alpha = 0f;

            // 3) 크레딧이 아래에서 위로 올라간다
            skip = false;
            credits.text = string.Join("\n", Credits);
            credits.ForceMeshUpdate();
            float height = credits.preferredHeight;
            var rt = credits.rectTransform;
            float screenH = ((RectTransform)transform).rect.height;
            total.text = RunTimeText();
            total.alpha = 0f;
            credits.alpha = 1f;
            // 글 맨 윗줄이 화면 아래 끝에서 출발해, 마지막 줄이 화면 위로 빠져나갈 때까지
            float from = -screenH, to = height;
            float duration = Mathf.Max(14f, (to - from) / 70f);
            for (float t = 0f; t < duration && !skip; t += Time.unscaledDeltaTime)
            {
                rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(from, to, t / duration));
                total.alpha = Mathf.Clamp01((t - duration + 4f) / 1.5f);
                yield return null;
            }
            credits.alpha = 0f;
            total.alpha = 1f;
            skip = false;
            yield return Wait(3f);

            // 4) 타이틀로
            Time.timeScale = 1f;
            AudioListener.volume = startVolume;
            if (GameFlow.HasTitle) GameFlow.ToTitle();
            else GameFlow.Quit();
        }

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !skip; t += Time.unscaledDeltaTime) yield return null;
        }

        IEnumerator Fade(TMP_Text text, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds && !skip; t += Time.unscaledDeltaTime)
            {
                text.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            text.alpha = to;
        }

        static string RunTimeText()
        {
            float seconds = GameFlow.RunSeconds;
            if (seconds <= 0f) return "서비스가 종료되었습니다.";
            return $"서비스가 종료되었습니다.      총 플레이 시간  {(int)(seconds / 3600f)}:{(int)(seconds / 60f) % 60:00}:{(int)(seconds % 60f):00}";
        }

        TextMeshProUGUI Label(string name, TMP_FontAsset font, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font) { tmp.font = font; tmp.fontSharedMaterial = font.material; }
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            tmp.alpha = 0f;
            Stretch(tmp.rectTransform);
            tmp.rectTransform.offsetMin = new Vector2(240, 0);
            tmp.rectTransform.offsetMax = new Vector2(-240, 0);
            return tmp;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
