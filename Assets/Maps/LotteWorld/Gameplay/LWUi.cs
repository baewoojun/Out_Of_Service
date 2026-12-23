// LWUi.cs — 롯데월드 퀴즈·안내도 화면이 같이 쓰는 UI 조각 (실행 중에 uGUI 로 만듦, 글꼴은 GameHUD 와 같은 기본 글꼴)
using OutOfService;
using UnityEngine;
using UnityEngine.UI;

namespace LotteWorld.Gameplay
{
    internal static class LWUi
    {
        public static readonly Color Paper = new Color(0.13f, 0.12f, 0.10f, 0.98f);
        public static readonly Color PaperLight = new Color(0.20f, 0.18f, 0.15f, 1f);
        public static readonly Color Ink = new Color(0.95f, 0.91f, 0.82f);
        public static readonly Color Muted = new Color(0.70f, 0.66f, 0.58f);
        public static readonly Color Amber = new Color(0.95f, 0.66f, 0.22f);
        public static readonly Color Red = new Color(0.86f, 0.22f, 0.18f);
        public static readonly Color Teal = new Color(0.30f, 0.74f, 0.62f);
        public static readonly Color Blue = new Color(0.36f, 0.62f, 0.92f);

        static Font font;
        static Sprite disc;

        public static Font Font
        {
            get { if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return font; }   // 한글은 OS 글꼴로 자동 대체됨
        }

        /// <summary>화면을 덮는 캔버스 (1920x1080 기준으로 늘어남)</summary>
        public static Canvas Overlay(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        /// <summary>부모 가운데 기준 (x 오른쪽, y 위) 위치에 놓는 빈 상자</summary>
        public static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static Image Fill(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rt = Box(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>(); img.color = color; img.raycastTarget = false;
            return img;
        }

        public static Image Stretch(Transform parent, string name, Color color)
        {
            var img = Fill(parent, name, 0, 0, 0, 0, color);
            img.rectTransform.anchorMin = Vector2.zero; img.rectTransform.anchorMax = Vector2.one;
            img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
            return img;
        }

        public static Image Dot(Transform parent, string name, float x, float y, float size, Color color)
        {
            var img = Fill(parent, name, x, y, size, size, color);
            img.sprite = Disc();
            return img;
        }

        public static Text Label(Transform parent, string text, float x, float y, float w, float h, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var rt = Box(parent, "Text", x, y, w, h);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.fontSize = size; t.fontStyle = style; t.color = color; t.alignment = align; t.text = OutOfService.Loc.T(text);   // 만들 때 바로 번역 (LocUI 를 기다리면 한국어가 잠깐 비친다)
            t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static Sprite Disc()
        {
            if (disc != null) return disc;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(n * 0.5f - 1f - d)));
                }
            tex.Apply();
            disc = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return disc;
        }

        /// <summary>화면을 띄운 동안 플레이어 조작(이동·시점·E)을 막음</summary>
        public static void PlayerInput(bool on)
        {
            var player = MarketPlayer.Instance; if (player == null) return;
            var reader = player.GetComponentInChildren<PlayerInputReader>(true) ?? player.GetComponentInParent<PlayerInputReader>();
            if (reader) reader.InputEnabled = on;
        }

        /// <summary>짧은 경보음 (소리 파일 없이 만들어 씀)</summary>
        public static AudioClip Beep(float hzA, float hzB, float seconds)
        {
            const int rate = 22050; int n = Mathf.CeilToInt(rate * seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate;
                float hz = Mathf.Repeat(t, 0.3f) < 0.15f ? hzA : hzB;
                float env = Mathf.Clamp01(t * 40f) * Mathf.Clamp01((seconds - t) * 12f);
                data[i] = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * hz * t)) * 0.22f * env;
            }
            var clip = AudioClip.Create("LW_Beep", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
