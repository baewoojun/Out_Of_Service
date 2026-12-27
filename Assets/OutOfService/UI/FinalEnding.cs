using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OutOfService
{
    // 마지막 맵을 탈출했을 때의 최종 엔딩.
    // 화면이 검게 잠기고 → 대학교면 엔딩 영상(EndingFilm), 아니면 에필로그 문장이 한 줄씩 떠오르고 → 크레딧이 올라간 뒤 → 타이틀로 돌아간다.
    // 프리팹 없이 코드로 만든다. 문장·크레딧은 아래 표만 고치면 된다. Space / Enter / Esc 로 건너뛰기
    // (영상은 실수로 넘기지 않게, 한 번 누르면 안내가 뜨고 안내가 떠 있을 때 한 번 더 누르면 넘어간다).
    public sealed class FinalEnding : MonoBehaviour
    {
        static readonly string[] Epilogue =
        {
            "지하 통로 끝의 철문을 밀자, 차가운 새벽 공기가 들어왔다.",
            "등 뒤에서 퍼레이드 음악이 한 번 늘어지듯 울리고는 뚝 끊겼다.",
            "놀이공원의 불빛은 더는 따라오지 않았다.",
            "아침이 되면 사람들은 이곳을 '서비스 종료'라고 부를 것이다.",
            "그 안에서 무엇이 아직 손님을 기다리고 있는지는 아무도 모른 채.",
        };

        // 대학교(마지막 맵)에서 탈출했는데 엔딩 영상을 틀 수 없을 때. 대학교 씬이 없는 빌드에서는 위의 놀이공원 문장을 쓴다.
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

        const float FilmGuard = 2.5f;   // 영상 앞부분(초)에서는 눌러도 안내만 뜬다. Space 는 점프 키라, 뛰면서 들어온 사람이 모르고 넘기지 않게

        public static bool Playing { get; private set; }
        /// <summary>엔딩이 맵 화면을 얼마나 덮었는지 (0 = 안 덮음, 1 = 다 덮음). 다친 표시처럼 엔딩 위에 그려지는 것들이 따라 사라진다</summary>
        public static float Dark { get; private set; }

        CanvasGroup group;
        TextMeshProUGUI line, credits, total;
        EndingFilm film;
        float startVolume, hintUntil;
        bool skip, filming;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { Playing = false; Dark = 0f; }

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
            Dark = 0f;
            AudioListener.volume = startVolume;
            AudioListener.pause = false;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            bool key = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                || MarketControls.PadPressed(p => p.buttonSouth) || MarketControls.PadPressed(p => p.startButton);
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            float now = Time.unscaledTime;
            if (!filming) { if (key || click) skip = true; }
            else if (key && now < hintUntil && film.Now > FilmGuard) skip = true;
            else if (key || click || (kb != null && kb.anyKey.wasPressedThisFrame)) hintUntil = now + 4f;
            if (film) film.ShowHint(filming && !skip && now < hintUntil);
        }

        IEnumerator Run()
        {
            bool university = SceneManager.GetActiveScene().name == GameFlow.UniversityScene;
            film = university ? EndingFilm.Create((RectTransform)transform, line.font) : null;

            // 1) 화면과 소리가 함께 잠긴다. 영상으로 이어질 때는 등이 나가듯 짧게
            float close = film ? 0.45f : 2.2f;
            for (float t = 0f; t < close; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))   // 영상을 읽어 오느라 한 프레임이 길어져도 뚝 끊기지 않게
            {
                float k = Mathf.SmoothStep(0f, 1f, t / close);
                group.alpha = Dark = k;
                AudioListener.volume = startVolume * (1f - k);
                Cursor.visible = false;   // MarketGame.Finish 가 커서를 다시 켠다
                yield return null;
            }
            group.alpha = Dark = 1f;
            AudioListener.volume = 0f;
            Time.timeScale = 0f;   // 뒤에서 괴물·기구가 계속 움직이지 않게
            HideWorld(film ? film.Sound : null);

            // 2) 대학교: 엔딩 영상
            bool shown = false;
            if (film)
            {
                AudioListener.volume = startVolume;   // 맵의 소리는 HideWorld 가 껐으니 영상 소리만 들린다
                skip = false;
                filming = true;
                yield return film.Run(() => skip);
                filming = false;
                shown = film.Shown;
                Destroy(film.gameObject);
            }

            // 영상이 없으면 에필로그: 한 줄씩 떠올랐다 사라진다
            if (!shown)
            {
                yield return Wait(0.8f);
                foreach (string text in university ? EpilogueUniversity : Epilogue)
                {
                    if (skip) break;
                    line.text = text;
                    yield return Fade(line, 0f, 1f, 1.1f);
                    yield return Wait(Mathf.Clamp(text.Length * 0.085f, 2.4f, 4.2f));
                    yield return Fade(line, 1f, 0f, 0.9f);
                    yield return Wait(0.35f);
                }
            }
            line.alpha = 0f;

            // 3) 크레딧이 아래에서 위로 올라간다
            skip = false;
            credits.text = string.Join("\n", Credits);
            credits.ForceMeshUpdate();
            float height = credits.preferredHeight;
            var rt = credits.rectTransform;
            float screenH = ((RectTransform)transform).rect.height;
            total.text = RunTimeText(shown);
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
            if (total.text != "") yield return Wait(3f);

            // 4) 타이틀로 (맵의 소리는 이미 껐다)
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

        // 영상은 "서비스를 다시 시작합니다." 로 끝나므로, 그 뒤에는 종료되었다는 말을 다시 쓰지 않는다
        static string RunTimeText(bool restarted)
        {
            float seconds = GameFlow.RunSeconds;
            string time = seconds <= 0f ? "" : $"총 플레이 시간  {(int)(seconds / 3600f)}:{(int)(seconds / 60f) % 60:00}:{(int)(seconds % 60f):00}";
            if (restarted) return time;
            return time == "" ? "서비스가 종료되었습니다." : "서비스가 종료되었습니다.      " + time;
        }

        // 검은 화면 뒤에서 맵을 계속 그리고 소리 내지 않게 한다. 여기서부터는 타이틀로 나갈 뿐이라 되돌리지 않는다.
        static void HideWorld(AudioSource keep)
        {
            foreach (var camera in Camera.allCameras)
            {
                camera.cullingMask = 0;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                if (camera.TryGetComponent<UniversalAdditionalCameraData>(out var data)) data.renderPostProcessing = data.renderShadows = false;
            }
            var scene = SceneManager.GetActiveScene();
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (source == keep || source.gameObject.scene != scene) continue;   // 메뉴 소리처럼 맵을 넘어 남는 것은 그대로 둔다
                source.Stop();
                source.mute = true;
            }
            AudioListener.pause = true;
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
