// UniBoard.cs — 대학교 건물 단면 안내도: 층, 지나갈 수 있는 계단, 막힌 계단, 퓨즈 위치, 내 위치
//   로비 안내 데스크에서 E 로 처음 본다. 한 번 본 뒤에는 어디서나 M 키로 다시 펼칠 수 있다 (Q 나 M 으로 닫는다).
//   퓨즈는 씬에 놓인 것(MarketInteractable Fuse)을 읽어 그리므로, 옮겨도 안내도가 따라간다.
using System;
using System.Collections;
using System.Collections.Generic;
using LotteWorld.Gameplay;
using OutOfService;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hanul
{
    [DisallowMultipleComponent]
    public sealed class UniBoard : MonoBehaviour, IInteractable
    {
        [Serializable]
        public struct Stair
        {
            public string name;
            [Tooltip("건물 안 가로 자리 (월드 x)")] public float x;
            [Tooltip("이어진 층 (0 = 지하 1층)")] public int low, high;
            [Tooltip("막혀 있으면 빨간 가위표")] public bool blocked;
        }

        [Serializable]
        public struct FusePlace { public Transform fuse; public string room; }

        public string title = GameNames.University + " 본관 안내도  ·  비상 전원 퓨즈 위치";
        [Tooltip("층 바닥 높이 (월드 y). 0 = 지하 1층")] public float[] floorY = Array.Empty<float>();
        public Stair[] stairs = Array.Empty<Stair>();
        public FusePlace[] fuses = Array.Empty<FusePlace>();
        public UniElevator elevator;
        [TextArea] public string memo = "퓨즈 5개를 모두 모으면 비상 전원이 돌아온다.\n\n전원이 돌아오면 엘리베이터가 움직이고 정문 셔터가 열린다.";

        const float W = 1000f, Row = 54f, Half = 67.5f, Tower = 13.5f;
        Canvas overlay;
        RectTransform map, player;
        bool closing, read;
        public bool IsOpen { get { return overlay != null && overlay.gameObject.activeSelf; } }

        /// <summary>이어하기로 들어왔을 때: 이미 본 것으로 친다</summary>
        public void MarkRead() { read = true; }

        static bool Ended { get { var g = MarketGame.Instance; return g == null || g.failed || g.finished; } }

        public string GetPrompt(PlayerInteractor interactor) { return "[E] 안내도 보기"; }
        public bool CanInteract(PlayerInteractor interactor) { return isActiveAndEnabled && !Ended && !IsOpen; }
        public void Interact(PlayerInteractor interactor) { Open(); }

        float X(float x) { return x / Half * (W * 0.5f); }
        float Y(int f) { return -floorY.Length * Row * 0.5f + (f + 0.5f) * Row; }

        int FloorOf(float y)
        {
            int f = 0;
            // 바닥보다 0.9 m 아래까지는 그 층으로 친다. 낮은 가구에 숨으면 눈높이를 맞추느라 몸(발 위치)이 바닥보다 최대 0.77 m 내려가서,
            // 여유가 0.6 이면 그 상태에서 편 안내도에 "내 위치"가 아래층 값으로 잡힌다
            for (int i = 0; i < floorY.Length; i++) if (y > floorY[i] - 0.9f) f = i;
            return f;
        }

        Vector2 Point(Vector3 p)
        {
            int f = FloorOf(p.y);
            float next = f + 1 < floorY.Length ? floorY[f + 1] : floorY[f] + 3.9f;
            return new Vector2(Mathf.Clamp(X(p.x), -W * 0.5f, W * 0.5f), Y(f) + Mathf.Clamp01((p.y - floorY[f]) / (next - floorY[f])) * Row);
        }

        void Build()
        {
            overlay = LWUi.Overlay("UniBoardCanvas", 55);
            overlay.transform.SetParent(transform, false);
            LWUi.Stretch(overlay.transform, "Dim", new Color(0f, 0f, 0f, 0.8f));
            var sheet = LWUi.Fill(overlay.transform, "Sheet", 0, 0, 1620, 940, LWUi.Paper).transform;
            LWUi.Label(sheet, title, 0, 420, 1520, 60, 36, LWUi.Amber, TextAnchor.MiddleLeft, FontStyle.Bold);
            map = LWUi.Box(sheet, "Map", -215, -28, W + 110f, floorY.Length * Row);
            const float x = 572;
            Key(sheet, x, 348, LWUi.Red, "퓨즈"); Key(sheet, x + 130, 348, new Color(0.4f, 0.38f, 0.35f), "주운 퓨즈");
            Key(sheet, x, 308, LWUi.Teal, "내 위치"); Key(sheet, x + 130, 308, new Color(0.24f, 0.55f, 0.36f), "계단");
            LWUi.Label(sheet, memo, x + 20, -200, 400, 260, 22, LWUi.Ink, TextAnchor.UpperLeft);
            LWUi.Label(sheet, "M  다시 보기      Q  닫기", x + 20, -415, 400, 40, 23, LWUi.Muted, TextAnchor.MiddleLeft);
            for (int i = 0; i < fuses.Length; i++) rows.Add(LWUi.Box(sheet, "Fuse row", x + 20, 232 - i * 58, 400, 54));
        }

        readonly List<RectTransform> rows = new List<RectTransform>();

        static void Key(Transform sheet, float x, float y, Color color, string text)
        {
            LWUi.Dot(sheet, "Key", x - 168, y, 22, color);
            LWUi.Label(sheet, text, x - 88, y, 130, 32, 21, LWUi.Muted, TextAnchor.MiddleLeft);
        }

        static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject); }

        void Draw()
        {
            Clear(map);
            var floorColor = new Color(0.22f, 0.20f, 0.17f); var line = new Color(0.36f, 0.33f, 0.28f);
            for (int f = 0; f < floorY.Length; f++)
            {
                float x0 = f == 0 ? -46.5f : f <= 6 ? -Half : -Tower, x1 = f == 0 ? Tower : f <= 6 ? Half : Tower, y = Y(f);
                LWUi.Fill(map, "Floor", (X(x0) + X(x1)) * 0.5f, y, X(x1) - X(x0), Row - 6f, floorColor);
                LWUi.Fill(map, "Slab", (X(x0) + X(x1)) * 0.5f, y - Row * 0.5f + 1.5f, X(x1) - X(x0), 3f, line);
                LWUi.Label(map, f == 0 ? "B1" : f + "F", -W * 0.5f - 34f, y, 60, 30, 21, f == 1 ? LWUi.Amber : LWUi.Muted, TextAnchor.MiddleRight, FontStyle.Bold);
            }
            var green = new Color(0.24f, 0.55f, 0.36f);
            foreach (var s in stairs)
            {
                float a = Y(s.low), b = Y(s.high), x = X(s.x);
                if (!s.blocked) { LWUi.Fill(map, "Stair", x, (a + b) * 0.5f, 16f, b - a + 22f, green); for (int f = s.low; f <= s.high; f++) LWUi.Dot(map, "Landing", x, Y(f), 24f, green); }
                else
                {
                    LWUi.Fill(map, "Blocked", x, (a + b) * 0.5f, 5f, b - a - 24f, new Color(0.5f, 0.2f, 0.18f));
                    foreach (int r in new[] { 45, -45 }) LWUi.Fill(map, "Cross", x, (a + b) * 0.5f, 26f, 6f, LWUi.Red).rectTransform.localRotation = Quaternion.Euler(0f, 0f, r);
                }
            }
            if (elevator)
            {
                float x = X(11.3f), a = Y(0), b = Y(floorY.Length - 1);
                LWUi.Fill(map, "Elevator", x, (a + b) * 0.5f, 22f, b - a + 30f, elevator.Powered ? new Color(0.62f, 0.50f, 0.22f) : new Color(0.30f, 0.29f, 0.28f));
                LWUi.Fill(map, "Car", x, Y(elevator.Floor), 18f, 34f, elevator.Powered ? LWUi.Amber : new Color(0.45f, 0.43f, 0.40f));
                LWUi.Label(map, elevator.Powered ? "엘리베이터" : "엘리베이터 (전원 꺼짐)", x + 130f, b, 220, 28, 18, LWUi.Muted, TextAnchor.MiddleLeft);
            }
            Vector2 gate = new Vector2(X(0f), Y(1));
            LWUi.Label(map, "정문", gate.x, gate.y, 80, 26, 19, LWUi.Amber, TextAnchor.MiddleCenter, FontStyle.Bold);
            for (int i = 0; i < fuses.Length; i++)
            {
                var t = fuses[i].fuse; var item = t ? t.GetComponentInChildren<MarketInteractable>(true) : null;
                bool got = item && item.Collected;
                Color c = got ? new Color(0.4f, 0.38f, 0.35f) : LWUi.Red;
                if (t) { Vector2 p = new Vector2(X(t.position.x), Y(FloorOf(t.position.y))); LWUi.Dot(map, "Fuse", p.x, p.y, 36f, c); LWUi.Label(map, (i + 1).ToString(), p.x, p.y, 40, 30, 20, LWUi.Ink, TextAnchor.MiddleCenter, FontStyle.Bold); }
                Clear(rows[i]);
                LWUi.Dot(rows[i], "Dot", -182f, 0f, 34f, c);
                LWUi.Label(rows[i], (i + 1).ToString(), -182f, 0f, 40, 30, 19, LWUi.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                int f = t ? FloorOf(t.position.y) : 0;
                LWUi.Label(rows[i], f == 0 ? "지하 1층" : f + "층", -108f, 0f, 92, 34, 20, LWUi.Muted, TextAnchor.MiddleLeft);
                LWUi.Label(rows[i], fuses[i].room, 64f, 0f, 250, 34, 22, got ? LWUi.Muted : LWUi.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            player = LWUi.Dot(map, "Player", 0, 0, 22f, LWUi.Teal).rectTransform;
        }

        void Open()
        {
            if (floorY.Length == 0) return;
            if (overlay == null) Build();
            Draw();
            overlay.gameObject.SetActive(true);
            read = true; closing = false;
            LWUi.PlayerInput(false);
        }

        IEnumerator Close()
        {
            closing = true;
            overlay.gameObject.SetActive(false);
            yield return null;   // 닫는 키가 아이템 쓰기로 넘어가지 않게 한 프레임 뒤에 조작을 돌려준다
            // 그 한 프레임 사이에 Esc 로 일시정지가 열렸으면 닫힐 때까지 기다린다. 일시정지 메뉴는 열릴 때의 "조작 꺼짐"을 적어 두었다가 닫힐 때 그대로 되돌리므로,
            // 여기서 먼저 켜면 '계속하기'를 누르는 순간 다시 꺼져서 조작이 잠긴 채 남는다
            while (PauseMenu.IsOpen) yield return null;
            LWUi.PlayerInput(true);
            closing = false;
        }

        void OnDestroy() { if (IsOpen) LWUi.PlayerInput(true); }

        void Update()
        {
            var kb = Keyboard.current;
            if (!IsOpen)
            {
                if (read && !closing && kb != null && kb.mKey.wasPressedThisFrame && !Ended && !PauseMenu.IsOpen && !UniNote.AnyOpen && !GameFlow.IsLoading && !CaughtCutscene.Playing) Open();
                return;
            }
            if (closing) return;
            if (Ended) { StartCoroutine(Close()); return; }
            var p = MarketPlayer.Instance;
            if (p && player) player.anchoredPosition = Point(p.transform.position);
            if (PauseMenu.IsOpen) return;
            if ((kb != null && (kb.qKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame)) || MarketControls.PadPressed(q => q.buttonEast)) StartCoroutine(Close());
        }
    }
}
