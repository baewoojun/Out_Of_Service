using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OutOfService
{
    internal sealed class LoadingScreen : MonoBehaviour
    {
        static readonly Color Ink = new Color32(237, 234, 221, 255);
        static readonly Color Muted = new Color32(165, 178, 176, 255);
        static readonly Color Red = new Color32(205, 68, 56, 255);
        static readonly Color Frame = new Color32(67, 82, 83, 255);
        static readonly Color Background = new Color32(10, 16, 18, 255);

        CanvasGroup group;
        TMP_FontAsset font;
        TMP_Text status, percent;
        RectTransform fill;
        Image signal;
        Texture2D scanlines;
        int shownPercent = -1;

        internal static LoadingScreen Create(string destination)
        {
            var root = new GameObject("Loading Screen", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            var screen = root.AddComponent<LoadingScreen>();
            screen.Build(destination);
            return screen;
        }

        void Build(string destination)
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            group = GetComponent<CanvasGroup>();
            group.interactable = false;

            var title = Resources.Load<GameObject>("OutOfServiceUI/TitleMenu");
            font = title ? title.GetComponent<TitleMenu>().MenuFont : TMP_Settings.defaultFontAsset;
            var backdrop = Block(transform, "Backdrop", new Rect(), Background);
            // Place() pins both anchors to the top-left corner; stretch over the whole canvas
            // so the previous scene's UI (death screen, title menu) cannot show through.
            backdrop.rectTransform.anchorMin = Vector2.zero;
            backdrop.rectTransform.anchorMax = Vector2.one;
            backdrop.rectTransform.offsetMin = backdrop.rectTransform.offsetMax = Vector2.zero;
            backdrop.raycastTarget = true;

            var layout = Place(transform, "Layout", new Rect(0, 0, 1920, 1080));
            layout.anchorMin = layout.anchorMax = new Vector2(.5f, .5f);
            layout.pivot = new Vector2(.5f, .5f);
            layout.anchoredPosition = Vector2.zero;

            Block(layout, "Header Accent", new Rect(96, 94, 4, 25), Red);
            Label(layout, "Security Console", "시설 보안 시스템", new Rect(117, 85, 500, 42), 24, Muted, spacing: 8);
            Block(layout, "Header Rule", new Rect(96, 151, 1728, 1), Frame);

            Label(layout, "English Title", "OUT OF SERVICE", new Rect(96, 328, 650, 42), 23, Red, spacing: 18);
            Label(layout, "Title", "서비스 종료", new Rect(88, 373, 700, 145), 112, Ink, FontStyles.Bold);
            string location = destination switch
            {
                GameFlow.FirstLevelScene => "이마켓  /  야간 재고정리",
                GameFlow.LotteWorldScene => "롯데월드  /  어드벤처 · 매직아일랜드",
                GameFlow.MagicIslandScene => "롯데월드  /  매직아일랜드",
                GameFlow.TitleScene => "타이틀 화면",
                _ => "게임 화면",
            };
            Label(layout, "Destination", location, new Rect(96, 532, 680, 54), 32, Muted);

            status = Label(layout, "Loading Status", "", new Rect(96, 704, 580, 42), 26, Muted);
            percent = Label(layout, "Percentage", "", new Rect(90, 746, 460, 105), 82, Ink, FontStyles.Bold);
            var track = Block(layout, "Progress Track", new Rect(96, 869, 580, 5), Frame);
            fill = Block(track.transform, "Progress Fill", new Rect(), Red).rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.up;

            BuildMonitor(layout, destination == GameFlow.LotteWorldScene || destination == GameFlow.MagicIslandScene);
            SetProgress(0, "구역 불러오는 중");
        }

        void BuildMonitor(Transform layout, bool park)
        {
            var frame = Block(layout, "Monitor Frame", new Rect(775, 214, 1049, 660), Frame);
            var window = Block(frame.transform, "Monitor", new Rect(2, 2, 1045, 656), Color.black);
            var footage = Resources.Load<Texture2D>(park ? "OutOfServiceUI/LoadingPark" : "OutOfServiceUI/LoadingMarket");
            if (footage)
            {
                var picture = Place(window.transform, "Camera Image", new Rect(0, 0, 1045, 656)).gameObject.AddComponent<RawImage>();
                picture.texture = footage;
                picture.raycastTarget = false;
                // Crop the park capture above the gameplay HUD and frame the carousel.
                float height = park ? .70f : 1f;
                float width = Mathf.Min(1f, height * footage.height / footage.width * (1045f / 656f));
                picture.uvRect = new Rect((1f - width) * .5f, 1f - height, width, height);
            }

            scanlines = new Texture2D(1, 4, TextureFormat.RGBA32, false)
            {
                name = "Monitor Scanlines",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
            };
            scanlines.SetPixels32(new Color32[] { new Color32(0, 0, 0, 46), Color.clear, Color.clear, Color.clear });
            scanlines.Apply(false, true);
            var lines = Place(window.transform, "Scanlines", new Rect(0, 0, 1045, 656)).gameObject.AddComponent<RawImage>();
            lines.texture = scanlines;
            lines.uvRect = new Rect(0, 0, 1, 164);
            lines.raycastTarget = false;

            var indicator = Block(window.transform, "Camera Label", new Rect(22, 22, 176, 46), new Color32(9, 14, 16, 235));
            signal = Block(indicator.transform, "Camera Signal", new Rect(14, 18, 10, 10), Red);
            Label(indicator.transform, "Camera Channel", park ? "CCTV 02" : "CCTV 01", new Rect(37, 0, 126, 46), 22, Ink, spacing: 9);
        }

        internal void SetProgress(float progress, string message)
        {
            progress = Mathf.Clamp01(progress);
            int whole = Mathf.FloorToInt(progress * 100f);
            if (shownPercent != whole)
            {
                shownPercent = whole;
                percent.SetText("{0}%", whole);
            }
            if (status.text != message) status.text = message;
            fill.anchorMax = new Vector2(progress, 1f);
        }

        internal IEnumerator Reveal()
        {
            SetProgress(1, "로딩 완료");
            yield return new WaitForSecondsRealtime(.12f);
            while (group.alpha > 0f)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime / .18f);
                yield return null;
            }
        }

        void Update()
        {
            float pulse = .8f + .2f * Mathf.Sin(Time.unscaledTime * 2f);
            signal.color = new Color(Red.r, Red.g, Red.b, pulse);
        }

        void OnDestroy()
        {
            if (scanlines) Destroy(scanlines);
        }

        static RectTransform Place(Transform parent, string name, Rect bounds)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(bounds.x, -bounds.y);
            rect.sizeDelta = bounds.size;
            return rect;
        }

        static Image Block(Transform parent, string name, Rect bounds, Color color)
        {
            var image = Place(parent, name, bounds).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        TMP_Text Label(Transform parent, string name, string label, Rect bounds, float size, Color color,
            FontStyles style = FontStyles.Normal, float spacing = 0f)
        {
            var text = Place(parent, name, bounds).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.characterSpacing = spacing;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = label;
            return text;
        }
    }
}
