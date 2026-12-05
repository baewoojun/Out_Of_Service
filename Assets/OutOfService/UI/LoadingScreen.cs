using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OutOfService
{
    // 맵 로딩 화면 ('마감 방송' 시안, Review/LoadingScreenConcepts.html 의 A).
    // GameFlow 가 맵을 열 때 띄운다. 씬에 넣어 둘 필요 없이 실행 중에 스스로 만들어지고,
    // 씬이 다 열리면 걷힌 뒤 사라진다. 로딩률은 실제 씬 로딩 진행 값(같이 여는 씬 포함)이다.
    public sealed class LoadingScreen : MonoBehaviour
    {
        // 맵별 표시 이름과 방송 문구. 표에 없는 씬은 이름 없이 퍼센트만 보인다.
        static readonly Dictionary<string, (string place, string line)> Places = new Dictionary<string, (string, string)>
        {
            { "MarketPrototype_v7", ("지하 1층 마트", "고객 여러분, 오늘도 저희 매장을 찾아주셔서 감사합니다. 영업이 모두 종료되었습니다…") },
            { "MarketOnly", ("지하 1층 마트", "고객 여러분, 오늘도 저희 매장을 찾아주셔서 감사합니다. 영업이 모두 종료되었습니다…") },
            { "Map3_LotteWorld", ("롯데월드 어드벤처", "잠시 후 서쪽 성문이 열립니다. 일행의 손을 놓지 마시고, 뒤를 돌아보지 마십시오…") },
        };

        static readonly Color Ink = new Color(0.94f, 0.93f, 0.88f);
        static readonly Color Muted = new Color(0.56f, 0.59f, 0.56f);
        static readonly Color Warm = new Color(0.82f, 0.73f, 0.50f);
        static readonly Color Blood = new Color(0.72f, 0.16f, 0.12f);

        const float FadeIn = 0.35f, FadeOut = 0.6f, MainWeight = 2f;

        public static bool Busy { get; private set; }

        CanvasGroup group;
        RectTransform fill;
        TMP_Text percent, typed;
        string line = "";
        float typeClock;
        int shownPercent = -1;
        readonly StringBuilder builder = new StringBuilder();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Busy = false;

        // scene 을 열고(기존 씬은 닫힘) companions 를 그 위에 더 연다. 이미 로딩 중이면 무시한다.
        public static void Run(string scene, string[] companions)
        {
            if (Busy) return;
            Busy = true;
            var go = new GameObject("LoadingScreen");
            DontDestroyOnLoad(go);
            var screen = go.AddComponent<LoadingScreen>();
            screen.Build(Path.GetFileNameWithoutExtension(scene));
            screen.StartCoroutine(screen.Load(scene, companions));
        }

        IEnumerator Load(string scene, string[] companions)
        {
            // 지금 화면(타이틀의 검은 화면, 탈출 화면)을 먼저 덮는다.
            // 덮는 동안은 프레임이 느려도 제 시간에 끝나게 실제 시간으로 잰다.
            for (float t = 0f; t < FadeIn; t += Mathf.Min(Time.unscaledDeltaTime, 0.2f))
            {
                group.alpha = t / FadeIn;
                Tick(0f);
                yield return null;
            }
            group.alpha = 1f;

            // 씬들을 한꺼번에 걸어 두면 순서대로 열린다. 로딩률은 전부 합쳐서 하나로 계산한다.
            var ops = new List<AsyncOperation>();
            var weights = new List<float>();
            ops.Add(GameFlow.LoadOneAsync(scene, LoadSceneMode.Single));
            weights.Add(MainWeight);
            if (companions != null)
                foreach (string c in companions)
                {
                    ops.Add(GameFlow.LoadOneAsync(c, LoadSceneMode.Additive));
                    weights.Add(1f);
                }

            float shown = 0f;
            while (true)
            {
                float sum = 0f, total = 0f;
                bool done = true;
                for (int i = 0; i < ops.Count; i++)
                {
                    total += weights[i];
                    if (ops[i] == null) { sum += weights[i]; continue; }   // 못 여는 씬: 오류는 이미 기록됨
                    sum += weights[i] * (ops[i].isDone ? 1f : ops[i].progress);
                    done &= ops[i].isDone;
                }
                // 숫자가 순간이동하지 않게 조금 따라가며 보여 준다. 다 열렸으면 100% 까지 채우고 끝낸다.
                shown = Mathf.MoveTowards(shown, done ? 1f : sum / total, Step() * (done ? 3f : 1.5f));
                Tick(shown);
                if (done && shown >= 1f) break;
                yield return null;
            }

            // 새 맵의 시작 연출(롯데월드 성문은 1.5초 뒤 움직임)을 가리지 않게 바로 걷는다.
            for (float t = 0f; t < FadeOut; t += Step())
            {
                group.alpha = 1f - t / FadeOut;
                Tick(1f);
                yield return null;
            }
            Busy = false;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            Busy = false;
        }

        // 씬이 열리는 프레임은 길게 멈추므로, 그 한 프레임에 연출이 통째로 넘어가지 않게 막는다.
        static float Step() => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        void Tick(float progress)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            int p = Mathf.Clamp(Mathf.FloorToInt(progress * 100f + 0.001f), 0, 100);
            if (p != shownPercent)
            {
                shownPercent = p;
                percent.text = p + "<size=38%><color=#8F968F> %</color></size>";
            }

            // 방송 문구: 한 글자씩 찍히고 → 잠시 멈췄다가 → 꺼지고 → 처음부터 (타이틀 화면과 같은 박자).
            if (line.Length == 0) return;
            typeClock += Step();
            float typing = line.Length / 14f;
            float t = typeClock % (typing + 3.2f + 1.4f);
            int count = Mathf.Clamp(Mathf.FloorToInt(t * 14f), 0, line.Length);
            builder.Clear();
            if (t <= typing + 3.2f)
            {
                builder.Append(line, 0, count);
                if (count < line.Length && (int)(Time.unscaledTime * 3f) % 2 == 0) builder.Append('_');
            }
            typed.SetText(builder);
        }

        // ── 화면 만들기 (1920×1080 기준, 다른 메뉴 화면과 같은 캔버스 설정) ──

        void Build(string sceneName)
        {
            Places.TryGetValue(sceneName, out var info);
            line = info.line ?? "";
            var font = FindFont();

            gameObject.layer = LayerMask.NameToLayer("UI");
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;   // 다른 화면·HUD 보다 위
            var scaler = gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var zero = Vector2.zero;
            var one = Vector2.one;
            var topLeft = new Vector2(0, 1);
            var bottomRight = new Vector2(1, 0);

            // 바탕은 아래 화면의 버튼을 못 누르게 클릭을 막는다.
            Box("Background", transform, new Color(0.010f, 0.014f, 0.016f), zero, one, new Vector2(0.5f, 0.5f), zero, zero).raycastTarget = true;
            Box("Edge", transform, new Color(Blood.r, Blood.g, Blood.b, 0.55f), zero, topLeft, zero, zero, new Vector2(10, 0));

            Label("Brand", transform, font, "OUT OF SERVICE", 28, Muted, topLeft, topLeft, topLeft, new Vector2(96, -112), new Vector2(1200, 44)).characterSpacing = 70;
            if (!string.IsNullOrEmpty(info.place))
            {
                Label("Next", transform, font, "다음 구역", 30, Muted, topLeft, topLeft, topLeft, new Vector2(96, -356), new Vector2(600, 44)).characterSpacing = 12;
                var place = Label("Place", transform, font, info.place, 134, Ink, topLeft, topLeft, topLeft, new Vector2(90, -400), new Vector2(1700, 190));
                place.fontStyle = FontStyles.Bold;
                place.characterSpacing = 4;
            }

            percent = Label("Percent", transform, font, "", 116, Ink, bottomRight, bottomRight, bottomRight, new Vector2(-96, 186), new Vector2(700, 150));
            percent.fontStyle = FontStyles.Bold;
            percent.alignment = TextAlignmentOptions.BottomRight;

            var track = Box("Track", transform, new Color(0.105f, 0.12f, 0.125f), zero, bottomRight, zero, new Vector2(0, 154), new Vector2(0, 5));
            fill = Box("Fill", track.transform, Warm, zero, new Vector2(0, 1), zero, zero, zero).rectTransform;

            var strip = Box("Strip", transform, new Color(0, 0, 0, 0.55f), zero, bottomRight, zero, zero, new Vector2(0, 154));
            var left = new Vector2(0, 0.5f);
            var speaker = Label("Speaker", strip.transform, font, line.Length > 0 ? "●  매장 방송" : "●  불러오는 중", 24, Blood, left, left, left, new Vector2(96, 0), new Vector2(300, 44));
            speaker.fontStyle = FontStyles.Bold;
            speaker.characterSpacing = 6;
            speaker.alignment = TextAlignmentOptions.MidlineLeft;
            typed = Label("Broadcast", strip.transform, font, "", 28, new Color(0.80f, 0.80f, 0.74f), left, left, left, new Vector2(340, 0), new Vector2(1480, 48));
            typed.alignment = TextAlignmentOptions.MidlineLeft;

            Tick(0f);
        }

        // 한글 글꼴은 이미 있는 메뉴 프리팹에서 빌려 온다 (프리팹은 Resources/OutOfServiceUI).
        static TMP_FontAsset FindFont()
        {
            foreach (string name in new[] { "EndScreen", "PauseMenu", "TitleMenu" })
            {
                var prefab = Resources.Load<GameObject>("OutOfServiceUI/" + name);
                var text = prefab ? prefab.GetComponentInChildren<TMP_Text>(true) : null;
                if (text && text.font) return text.font;
            }
            return TMP_Settings.defaultFontAsset;
        }

        static UnityEngine.UI.Image Box(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var image = Node(name, parent, anchorMin, anchorMax, pivot, position, size).AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static TextMeshProUGUI Label(string name, Transform parent, TMP_FontAsset font, string text, float size, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 box)
        {
            var tmp = Node(name, parent, anchorMin, anchorMax, pivot, position, box).AddComponent<TextMeshProUGUI>();
            if (font) { tmp.font = font; tmp.fontSharedMaterial = font.material; }
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            return tmp;
        }

        static GameObject Node(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return go;
        }
    }
}
