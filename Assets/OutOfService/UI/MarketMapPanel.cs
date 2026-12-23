using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OutOfService
{
    internal sealed class MarketMapPanel
    {
        static readonly Color Ink = new(.96f, .93f, .87f);
        static readonly Color Muted = new(.77f, .76f, .71f);
        static readonly Color Paper = new(.13f, .125f, .12f);
        static readonly Color Corridor = new(.25f, .22f, .20f);
        static readonly Color Retail = new(.36f, .20f, .19f);
        static readonly Color Service = new(.26f, .29f, .29f);
        static readonly Color Current = new(.50f, .85f, .74f);
        const float PlanWidth = 750, PlanHeight = 675;

        readonly GameObject panel;
        readonly RectTransform plan;
        readonly TMP_FontAsset font;
        readonly TextMeshProUGUI positionText;
        readonly Button[] tabs = new Button[3];
        readonly GameObject[] drawings = new GameObject[3];
        readonly RectTransform playerDot;

        internal bool IsOpen => panel.activeSelf;

        internal MarketMapPanel(Transform canvas, TMP_FontAsset font, Action close)
        {
            this.font = font;
            var dim = AddImage(canvas, "Market directory", new Color(.012f, .014f, .013f, .97f), true);
            panel = dim.gameObject;
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;

            var sheet = AddImage(panel.transform, "Directory sheet", Paper).rectTransform;
            sheet.anchorMin = sheet.anchorMax = sheet.pivot = new Vector2(.5f, .5f);
            sheet.sizeDelta = new Vector2(1240, 880);

            Place(Label(sheet, "층별 지도", 48, Ink, TextAlignmentOptions.MidlineLeft).rectTransform, 48, 27, 500, 66);

            for (int i = 0; i < tabs.Length; i++)
            {
                int floor = i;
                tabs[i] = Control(sheet, MarketDirectory.Floors[i], 48 + 122 * i, 108, 108, () => Select(floor));
            }

            plan = AddImage(sheet, "World XZ plan", Corridor).rectTransform;
            Place(plan, 48, 162, PlanWidth, PlanHeight);
            for (int i = 0; i < drawings.Length; i++) DrawFloor(i);

            var dot = AddImage(plan, "Player location", Current);
            playerDot = dot.rectTransform;
            playerDot.anchorMin = playerDot.anchorMax = new Vector2(0, 1);
            playerDot.pivot = new Vector2(.5f, .5f);
            playerDot.sizeDelta = new Vector2(13, 13);
            playerDot.localRotation = Quaternion.Euler(0, 0, 45);

            Legend(sheet, "내 위치", Current, 186);
            Legend(sheet, "공용 통로", Corridor, 235);
            Legend(sheet, "계단 · 직원 공간", Service, 284);
            Legend(sheet, "매장 · 편의시설", Retail, 333);
            positionText = Label(sheet, "", 22, Muted, TextAlignmentOptions.MidlineLeft);
            Place(positionText.rectTransform, 837, 403, 315, 44);
            var button = Control(sheet, "닫기  ·  Esc", 837, 765, 335, close);
            button.gameObject.name = "Close market map";
            panel.SetActive(false);
        }

        internal void Open()
        {
            panel.SetActive(true);
            Select(MarketDirectory.Floor(MarketPlayer.Instance.transform.position.y));
        }

        internal void Close() => panel.SetActive(false);

        internal void Select(int floor)
        {
            for (int i = 0; i < drawings.Length; i++)
            {
                tabs[i].image.color = i == floor ? new Color(.59f, .30f, .23f) : Service;
                drawings[i].SetActive(i == floor);
            }

            var p = MarketPlayer.Instance.transform.position;
            int current = MarketDirectory.Floor(p.y);
            positionText.text = "현재 층  " + MarketDirectory.Floors[current];
            playerDot.gameObject.SetActive(current == floor);
            playerDot.anchoredPosition = MapPoint(p.x, p.z);
            playerDot.SetAsLastSibling();
            if (UnityEngine.EventSystems.EventSystem.current)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(tabs[floor].gameObject);
        }

        void DrawFloor(int floor)
        {
            var drawing = new GameObject(MarketDirectory.Floors[floor] + " plan", typeof(RectTransform));
            var root = (RectTransform)drawing.transform;
            root.SetParent(plan, false);
            Place(root, 0, 0, PlanWidth, PlanHeight);
            drawings[floor] = drawing;

            if (floor == 2) Block(root, new MarketDirectory.Block("아트리움", MarketDirectory.Atrium.x,
                MarketDirectory.Atrium.y, MarketDirectory.Atrium.width, MarketDirectory.Atrium.height), new(.16f, .15f, .14f));
            foreach (var room in MarketDirectory.Rooms[floor]) Block(root, room, room.Service ? Service : Retail);
            foreach (var stair in MarketDirectory.Stairs)
                Block(root, new MarketDirectory.Block("계단", stair.Bounds.x, stair.Bounds.y, stair.Bounds.width,
                    stair.Bounds.height, true), Service);
            Block(root, MarketDirectory.Escalators, Service);
            if (floor == 1) Block(root, new MarketDirectory.Block("정문", -7, -45, 14, 6), Service);
        }

        void Block(Transform parent, MarketDirectory.Block block, Color color)
        {
            Rect r = block.Bounds;
            Vector2 corner = MapPoint(r.xMin, r.yMax);
            var fill = AddImage(parent, block.Label, color);
            float w = r.width * PlanWidth / 100f;
            float h = r.height * PlanHeight / 90f;
            Place(fill.rectTransform, corner.x + 1, -corner.y + 1, w - 2, h - 2);
            var caption = Label(fill.transform, block.Label, w < 67 ? 14 : 20, Ink, TextAlignmentOptions.Center);
            caption.textWrappingMode = TextWrappingModes.Normal;
            // 영어 이름이 칸보다 길면 글자를 줄인다 (들어가면 원래 크기 그대로)
            caption.enableAutoSizing = true;
            caption.fontSizeMin = 9;
            caption.fontSizeMax = caption.fontSize;
            Place(caption.rectTransform, 1, 0, w - 4, h - 2);
        }

        void Legend(Transform parent, string text, Color color, float y)
        {
            Place(AddImage(parent, text + " key", color).rectTransform, 837, y + 9, 18, 18);
            Place(Label(parent, text, 22, Muted, TextAlignmentOptions.MidlineLeft).rectTransform, 872, y, 300, 36);
        }

        Button Control(Transform parent, string label, float x, float y, float width, Action action)
        {
            var image = AddImage(parent, label, Service, true);
            Place(image.rectTransform, x, y, width, 42);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => action());
            Place(Label(image.transform, label, 22, Ink, TextAlignmentOptions.Center).rectTransform, 0, 0, width, 42);
            return button;
        }

        static Image AddImage(Transform parent, string name, Color color, bool raycast = false)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        TextMeshProUGUI Label(Transform parent, string text, int size, Color color, TextAlignmentOptions alignment)
        {
            var label = new GameObject(text, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(parent, false);
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.text = text;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        static Vector2 MapPoint(float x, float z) =>
            new((x + 50f) * PlanWidth / 100f, (z - 45f) * PlanHeight / 90f);
    }
}
