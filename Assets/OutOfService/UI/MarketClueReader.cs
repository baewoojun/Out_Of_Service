using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OutOfService
{
    internal sealed class MarketClueReader
    {
        readonly GameObject page;
        readonly TextMeshProUGUI heading, body, footer;
        bool print, enlarged;
        int selected;
        internal bool IsOpen => page.activeSelf;

        internal MarketClueReader(Transform canvas, TMP_FontAsset font)
        {
            var backdrop = new GameObject("Market notebook", typeof(RectTransform), typeof(Image));
            page = backdrop;
            var rect = (RectTransform)backdrop.transform;
            rect.SetParent(canvas, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(686, 600);
            rect.anchoredPosition = new Vector2(-501, -12);
            backdrop.GetComponent<Image>().color = new Color(.91f, .87f, .76f, .98f);
            heading = Text("Heading", font, 38, 37, 35, 612, 62);
            heading.fontStyle = FontStyles.Bold;
            body = Text("Document", font, 30, 37, 121, 612, 360);
            body.lineSpacing = 10;
            footer = Text("Controls", font, 21, 37, 495, 612, 76);
            page.SetActive(false);
        }

        TextMeshProUGUI Text(string name, TMP_FontAsset font, int size, int x, int y, int w, int h)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            item.transform.SetParent(page.transform, false);
            var label = item.GetComponent<TextMeshProUGUI>();
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            label.font = font;
            label.fontSize = size;
            label.color = new Color(.09f, .085f, .075f);
            label.raycastTarget = false;
            return label;
        }

        internal void Open(int floor, int document)
        {
            selected = floor * 2 + document;
            if (!IsOpen)
            {
                MarketPlayer.Instance.SuspendInspection();
                page.SetActive(true);
            }
            Refresh();
        }

        internal void OpenJournal()
        {
            for (int i = 0; i < 6; i++)
                if (MarketFusePuzzle.Instance.Seen(i / 2, i % 2))
                {
                    Open(i / 2, i % 2);
                    return;
                }
            HudMessage.Show("기록을 조사하면 메모장에 보관된다.");
        }

        internal void Tick(Keyboard keyboard, bool canRead)
        {
            if (!canRead || keyboard?.escapeKey.wasPressedThisFrame == true ||
                keyboard?.nKey.wasPressedThisFrame == true || MovementRequested())
            {
                Close();
                return;
            }
            if (keyboard == null) return;
            if (keyboard.leftArrowKey.wasPressedThisFrame) Turn(-1);
            if (keyboard.rightArrowKey.wasPressedThisFrame) Turn(1);
            if (keyboard.gKey.wasPressedThisFrame) { print = !print; Refresh(); }
            if (keyboard.zKey.wasPressedThisFrame) { enlarged = !enlarged; Refresh(); }
        }

        static bool MovementRequested() =>
            MarketControls.Held(MarketAction.Forward) || MarketControls.Held(MarketAction.Backward) ||
            MarketControls.Held(MarketAction.Left) || MarketControls.Held(MarketAction.Right) ||
            MarketControls.Held(MarketAction.Sprint) || MarketControls.Pressed(MarketAction.Jump);

        void Turn(int direction)
        {
            for (int offset = 1; offset <= 6; offset++)
            {
                int next = (selected + 6 + offset * direction) % 6;
                if (!MarketFusePuzzle.Instance.Seen(next / 2, next % 2)) continue;
                selected = next;
                Refresh();
                return;
            }
        }

        void Refresh()
        {
            var puzzle = MarketFusePuzzle.Instance;
            int floor = selected / 2;
            bool handwritten = selected % 2 == 0 && !print;
            heading.text = MarketDirectory.Floors[floor] + "  " + puzzle.DocumentTitle(selected % 2);
            body.text = puzzle.Document(floor, selected % 2);
            body.fontStyle = handwritten ? FontStyles.Bold | FontStyles.Italic : FontStyles.Normal;
            body.fontSize = enlarged ? 35 : 30;
            footer.text = "← →  발견 기록    G  인쇄체 전환    Z  확대\n이동 입력 / Esc / N  닫기";
        }

        internal void Close()
        {
            if (!IsOpen) return;
            page.SetActive(false);
        }
    }
}
