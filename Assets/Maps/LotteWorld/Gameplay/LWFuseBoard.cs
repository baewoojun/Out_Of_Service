// LWFuseBoard.cs — 스폰 지역 게시판: 어드벤처 안내도에 퓨즈 위치를 표시
//   게시판 면(face)에 약도를 그려 붙이고, E 를 누르면 화면에 크게 띄움 (Q 닫기)
//   약도는 실행할 때 씬에서 읽어 그림: 놀이기구(rideKeys 이름으로 찾아 크기대로), 퓨즈(MarketInteractable Fuse), 지하 통로(LWEscapeGate), 현재 위치
//   야외(매직아일랜드)에 퓨즈가 있으면 왼쪽 칸에 섬 지도를 따로 그림 (한 장에 그리면 멀어서 전부 작아짐)
//   → 퓨즈나 기구를 옮겨도 지도가 따라감. 크게 띄운 지도에는 주운 퓨즈가 흐리게, 내 위치가 점으로 나옴
// 씬에 놓는 건 Tools > LotteWorld > Gameplay > 2 게임 놓기 (LW_Gameplay/FuseBoard)
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LotteWorld.Rides;
using OutOfService;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LotteWorld.Gameplay
{
    [DisallowMultipleComponent]
    public class LWFuseBoard : MonoBehaviour, IInteractable
    {
        [Tooltip("지도를 붙일 자리. 로컬 -Z 쪽에서 보임")] public Transform face;
        [Tooltip("게시판 면 크기 (m)")] public Vector2 faceSize = new Vector2(2.0f, 1.28f);
        [Tooltip("지도에 그릴 놀이기구 (루트 이름)")] public string[] rideKeys = { "PirateShip_A07", "Flume_A08", "Basket_A09", "Carousel_A13" };
        public string[] rideNames = { "해적선", "후룸라이드", "바구니", "회전목마" };
        public string title = OutOfService.GameNames.Park + " 안내도  ·  비상 전원 퓨즈 위치";
        [TextArea] public string memo = "비상 전원 퓨즈를 모두 모으면 놀이기구에 전원이 들어온다.\n\n놀이기구는 옆 퀴즈 게시판의 순서대로, 기구 앞에서 R 을 눌러 켠다.\n\n전부 켜지면 지하 통로 셔터가 열린다.";

        struct Mark { public string label; public Bounds box; }

        readonly List<Mark> rides = new List<Mark>();
        MarketInteractable[] fuses = new MarketInteractable[0];
        Vector3[] fusePos = new Vector3[0];
        LWEscapeGate gate;
        Bounds world;

        // 야외 구역. 게시판이 만들어질 때 섬 씬은 아직 안 열려 있어서 위치를 적어 둔다 (월드 x, z, 크기)
        const float OutdoorZ = 122f;   // 다리 입구. 이보다 북쪽이면 야외 칸에 그림
        static readonly Bounds Island = Area(-254f, -38f, 118f, 312f);
        static readonly Mark[] IslandMarks =
        {
            new Mark { label = "성", box = Area(-145f, -91f, 222f, 268f) },
            new Mark { label = OutOfService.GameNames.DropTower, box = Area(-190f, -161f, 276f, 308f) },
            new Mark { label = OutOfService.GameNames.CometRide, box = Area(-246f, -184f, 180f, 232f) },
        };
        static readonly Bounds BridgeMark = Area(-80f, -50f, 130f, 190f);
        static Bounds Area(float x0, float x1, float z0, float z1) { var b = new Bounds(); b.SetMinMax(new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z1)); return b; }

        // 지도 한 칸: 월드 범위를 칸 크기에 맞춤
        struct Pane
        {
            public Bounds area; public Vector2 at, size; public float scale;
            public Pane(Bounds area, float x, float y, float w, float h)
            {
                this.area = area; at = new Vector2(x, y); size = new Vector2(w, h);
                scale = Mathf.Min(w / Mathf.Max(1f, area.size.x), h / Mathf.Max(1f, area.size.z));
            }
            public Vector2 Point(Vector3 p)
            {
                float x = (p.x - area.center.x) * scale, y = (p.z - area.center.z) * scale;
                return at + new Vector2(Mathf.Clamp(x, -size.x * 0.5f, size.x * 0.5f), Mathf.Clamp(y, -size.y * 0.5f, size.y * 0.5f));
            }
        }
        Pane indoor, outdoor; bool split;
        Canvas overlay; RectTransform overlayMap, playerDot;
        bool closing;

        public bool IsOpen { get { return overlay != null && overlay.gameObject.activeSelf; } }

        void Start()
        {
            Scan();
            if (face) BuildFace();
        }

        void OnDestroy() { if (IsOpen) LWUi.PlayerInput(true); }

        // 씬에서 지도에 그릴 것들을 읽음
        void Scan()
        {
            var roots = FindObjectsByType<RideRoot>(FindObjectsSortMode.None);
            for (int i = 0; i < rideKeys.Length; i++)
            {
                string key = rideKeys[i];
                GameObject go = null;
                foreach (var r in roots) if (r.name.Contains(key) || (r.rideName != null && r.rideName.Contains(key))) { go = r.gameObject; break; }
                if (go == null) go = GameObject.Find(key);
                if (go == null) continue;
                var rs = go.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                rides.Add(new Mark { label = i < rideNames.Length ? rideNames[i] : key, box = b });
            }
            fuses = FindObjectsByType<MarketInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(f => f.kind == MarketInteractable.Kind.Fuse).OrderBy(f => f.name).ToArray();
            fusePos = fuses.Select(f => f.transform.position).ToArray();
            gate = FindAnyObjectByType<LWEscapeGate>();

            world = new Bounds(transform.position, Vector3.zero);
            foreach (var m in rides) world.Encapsulate(m.box);
            foreach (var p in fusePos) { if (Outside(p)) split = true; else world.Encapsulate(p); }
            if (gate) world.Encapsulate(gate.transform.position);
            world.Expand(new Vector3(world.size.x * 0.12f + 10f, 0f, world.size.z * 0.12f + 10f));
        }

        // 지도 그리기. w x h 칸 안에 맞춤. live = 주운 퓨즈 표시
        void DrawMap(Transform parent, float w, float h, float k, bool live)
        {
            if (split)
            {
                // 왼쪽 = 야외, 오른쪽 = 실내. 칸 위에 구역 이름
                const float gap = 14f; float head = 38f * k, left = Mathf.Round((w - gap) * 0.40f), right = w - gap - left, mh = h - head, my = -head * 0.5f;
                outdoor = new Pane(Island, (left - w) * 0.5f, my, left, mh);
                indoor = new Pane(world, (w - right) * 0.5f, my, right, mh);
                DrawPane(parent, outdoor, OutOfService.GameNames.Outdoor, head, k);
                DrawPane(parent, indoor, OutOfService.GameNames.Indoor, head, k);
                Vector2 b = outdoor.Point(BridgeMark.center);
                LWUi.Fill(parent, "Bridge", b.x, b.y, 64f * k, 32f * k, new Color(0.12f, 0.42f, 0.36f));
                LWUi.Label(parent, "다리", b.x, b.y, 110f * k, 30f * k, Mathf.RoundToInt(19 * k), LWUi.Ink);
                Vector2 e = indoor.Point(new Vector3(-52f, 0f, 1000f)) - new Vector2(0f, 18f * k);   // 실내에서 다리로 나가는 쪽 (북쪽 끝)
                LWUi.Fill(parent, "ToBridge", e.x, e.y, 64f * k, 32f * k, new Color(0.12f, 0.42f, 0.36f));
                LWUi.Label(parent, "다리", e.x, e.y, 110f * k, 30f * k, Mathf.RoundToInt(19 * k), LWUi.Ink);
                foreach (var m in IslandMarks) DrawRide(parent, m, outdoor, k);
            }
            else
            {
                indoor = new Pane(world, 0f, 0f, w, h);
                LWUi.Fill(parent, "Ground", 0, 0, w, h, LWUi.PaperLight);
            }
            foreach (var m in rides) DrawRide(parent, m, indoor, k);
            if (gate)
            {
                Vector2 c = MapPoint(gate.transform.position);
                LWUi.Fill(parent, "Gate", c.x, c.y, 96f * k, 34f * k, new Color(0.12f, 0.42f, 0.36f));
                LWUi.Label(parent, "지하 통로", c.x, c.y, 120f * k, 30f * k, Mathf.RoundToInt(19 * k), LWUi.Ink);
            }
            for (int i = 0; i < fusePos.Length; i++)
            {
                Vector2 c = MapPoint(fusePos[i]);
                bool got = live && fuses[i] != null && fuses[i].Collected;
                LWUi.Dot(parent, "FuseRing", c.x, c.y, 46f * k, got ? new Color(0.4f, 0.38f, 0.35f) : LWUi.Red);
                LWUi.Label(parent, got ? "회수" : (i + 1).ToString(), c.x, c.y, 60f * k, 30f * k, Mathf.RoundToInt((got ? 15 : 22) * k), LWUi.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            Vector2 here = MapPoint(transform.position);
            LWUi.Dot(parent, "Board", here.x, here.y, 22f * k, LWUi.Blue);
            LWUi.Label(parent, live ? "게시판" : "현재 위치", here.x, here.y - 24f * k, 140f * k, 26f * k, Mathf.RoundToInt(17 * k), LWUi.Blue);
        }

        static bool Outside(Vector3 p) { return p.z > OutdoorZ; }
        Vector2 MapPoint(Vector3 p) { return split && Outside(p) ? outdoor.Point(p) : indoor.Point(p); }

        static void DrawPane(Transform parent, Pane pane, string name, float head, float k)
        {
            LWUi.Fill(parent, "Ground", pane.at.x, pane.at.y, pane.size.x, pane.size.y, LWUi.PaperLight);
            LWUi.Label(parent, name, pane.at.x, pane.at.y + (pane.size.y + head) * 0.5f, pane.size.x, head, Mathf.RoundToInt(23 * k), LWUi.Amber, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        static void DrawRide(Transform parent, Mark m, Pane pane, float k)
        {
            Vector2 c = pane.Point(m.box.center);
            float bw = Mathf.Max(m.box.size.x * pane.scale, 70f * k), bh = Mathf.Max(m.box.size.z * pane.scale, 36f * k);
            LWUi.Fill(parent, m.label, c.x, c.y, bw, bh, new Color(0.34f, 0.29f, 0.44f, 0.95f));
            LWUi.Label(parent, m.label, c.x, c.y, bw + 80f * k, 30f * k, Mathf.RoundToInt(21 * k), LWUi.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // 게시판 면에 붙는 지도 (월드 캔버스)
        void BuildFace()
        {
            const float W = 1000f; float H = W * faceSize.y / faceSize.x;
            var go = new GameObject("MapFace", typeof(RectTransform));
            go.transform.SetParent(face, false);
            var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(W, H); rt.localScale = Vector3.one * (faceSize.x / W);
            rt.localPosition = Vector3.zero; rt.localRotation = Quaternion.identity;
            LWUi.Fill(rt, "Paper", 0, 0, W, H, new Color(0.10f, 0.095f, 0.08f));
            LWUi.Label(rt, title, 0, H * 0.5f - 38f, W - 40f, 50f, 30, LWUi.Amber, TextAnchor.MiddleCenter, FontStyle.Bold);
            var map = LWUi.Box(rt, "Map", 0, -20f, W - 50f, H - 130f);
            DrawMap(map, W - 50f, H - 130f, 1f, false);
            LWUi.Label(rt, "빨간 동그라미 = 퓨즈      E  크게 보기", 0, -H * 0.5f + 26f, W - 40f, 36f, 21, LWUi.Muted);
        }

        // ------------------------------------------------------------------ 크게 보기
        public bool CanInteract(PlayerInteractor interactor)
        {
            var g = MarketGame.Instance;
            return isActiveAndEnabled && g != null && !g.failed && !g.finished && !IsOpen;
        }

        public string GetPrompt(PlayerInteractor interactor) { return "[E] 안내도 보기"; }

        public void Interact(PlayerInteractor interactor) { Open(); }

        void Open()
        {
            if (overlay == null)
            {
                overlay = LWUi.Overlay("LW_FuseMapCanvas", 55);
                overlay.transform.SetParent(transform, false);
                LWUi.Stretch(overlay.transform, "Dim", new Color(0f, 0f, 0f, 0.78f));
                var sheet = LWUi.Fill(overlay.transform, "Sheet", 0, 0, 1560, 900, LWUi.Paper).transform;
                LWUi.Label(sheet, title, 0, 400, 1480, 60, 36, LWUi.Amber, TextAnchor.MiddleLeft, FontStyle.Bold);
                overlayMap = LWUi.Box(sheet, "Map", -220, -30, 1040, 740);
                float x = 560;
                Legend(sheet, x, 300, LWUi.Red, "퓨즈 (번호는 표시용)");
                Legend(sheet, x, 250, new Color(0.4f, 0.38f, 0.35f), "이미 주운 퓨즈");
                Legend(sheet, x, 200, LWUi.Teal, "내 위치");
                Legend(sheet, x, 150, LWUi.Blue, "이 게시판");
                LWUi.Label(sheet, memo, x, -90, 380, 360, 23, LWUi.Ink, TextAnchor.UpperLeft);
                LWUi.Label(sheet, "Q  닫기", x, -400, 380, 40, 24, LWUi.Muted, TextAnchor.MiddleLeft);
            }
            for (int i = overlayMap.childCount - 1; i >= 0; i--) Destroy(overlayMap.GetChild(i).gameObject);
            DrawMap(overlayMap, 1040, 740, 1.15f, true);
            playerDot = LWUi.Dot(overlayMap, "Player", 0, 0, 20f, LWUi.Teal).rectTransform;
            overlay.gameObject.SetActive(true);
            closing = false;
            LWUi.PlayerInput(false);
        }

        static void Legend(Transform sheet, float x, float y, Color color, string text)
        {
            LWUi.Dot(sheet, "Key", x - 172, y, 24, color);
            LWUi.Label(sheet, text, x + 20, y, 340, 34, 23, LWUi.Muted, TextAnchor.MiddleLeft);
        }

        IEnumerator Close()
        {
            closing = true;
            overlay.gameObject.SetActive(false);
            yield return null;   // 닫는 키(Q)가 아이템 쓰기로 넘어가지 않게 한 프레임 뒤에 조작을 돌려줌
            LWUi.PlayerInput(true);
            closing = false;
        }

        void Update()
        {
            if (!IsOpen || closing) return;
            var game = MarketGame.Instance; var player = MarketPlayer.Instance;
            if (game == null || game.failed || game.finished) { StartCoroutine(Close()); return; }
            if (player && playerDot) { playerDot.anchoredPosition = MapPoint(player.transform.position); playerDot.SetAsLastSibling(); }
            if (PauseMenu.IsOpen) return;
            var kb = Keyboard.current;
            if ((kb != null && kb.qKey.wasPressedThisFrame) || OutOfService.MarketControls.PadPressed(p => p.buttonEast)) StartCoroutine(Close());
        }
    }
}
