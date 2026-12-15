// LWQuizBoard.cs — 스폰 지역 퀴즈 게시판: 놀이기구를 켜는 순서를 AI 퀴즈로 알려 줌
//   게시판 면(face)에 "첫 번째 □□□ / 두 번째 □□□ …" 를 붙이고, E 를 누르면 문제 전체를 화면에 크게 띄움 (Q 닫기)
//   문제마다 정답에서 한 글자를 모으면 그 순서에 켜야 하는 놀이기구 이름이 됨. 문제와 순서는 LWRideMission 에서 가져옴
//   이미 켠 기구는 이름이 채워져 보임. 실제로 켜는 건 놀이기구 앞에서 R (LWRideMission)
// 씬에 놓는 건 Tools > LotteWorld > Gameplay > 2 게임 놓기 (LW_Gameplay/QuizBoard). 씬에 없으면 LWGame 이 시작할 때 놓음
using System.Collections;
using System.Text;
using OutOfService;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LotteWorld.Gameplay
{
    [DisallowMultipleComponent]
    public class LWQuizBoard : MonoBehaviour, IInteractable
    {
        [Tooltip("내용을 붙일 자리. 로컬 -Z 쪽에서 보임")] public Transform face;
        [Tooltip("게시판 면 크기 (m)")] public Vector2 faceSize = new Vector2(2.0f, 1.28f);
        public string title = "AI 퀴즈  ·  놀이기구 가동 순서";
        [TextArea] public string guide = "문제의 정답에서 표시된 글자를 하나씩 모으면 놀이기구 이름이 된다. 첫 번째 기구부터 순서대로, 그 기구 앞에서 R 을 눌러 켠다. 순서가 틀리면 경보가 울린다.";

        static readonly string[] Nth = { "첫 번째", "두 번째", "세 번째", "네 번째", "다섯 번째", "여섯 번째" };
        static readonly string[] Pos = { "첫", "둘째", "셋째", "넷째", "다섯째" };

        Text faceText; float nextFace;
        Canvas overlay; RectTransform sheetBody; bool closing;

        public bool IsOpen { get { return overlay != null && overlay.gameObject.activeSelf; } }

        void Start() { if (face) BuildFace(); }
        void OnDestroy() { if (IsOpen) LWUi.PlayerInput(true); }

        // 순서 한 줄: 켠 기구는 이름, 아니면 글자 수만큼 빈칸
        static string Slots(LWRideMission.Stage s)
        {
            if (s.started) return "<color=#F2A838>" + string.Join(" ", s.rideName.ToCharArray()) + "</color>";
            var sb = new StringBuilder();
            for (int i = 0; i < s.questions.Length; i++) sb.Append(i > 0 ? " □" : "□");
            return sb.ToString();
        }

        // 게시판 면 (월드 캔버스)
        void BuildFace()
        {
            const float W = 1000f; float H = W * faceSize.y / faceSize.x;
            var go = new GameObject("QuizFace", typeof(RectTransform));
            go.transform.SetParent(face, false);
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(W, H); rt.localScale = Vector3.one * (faceSize.x / W);
            LWUi.Fill(rt, "Paper", 0, 0, W, H, new Color(0.10f, 0.095f, 0.08f));
            LWUi.Label(rt, title, 0, H * 0.5f - 42f, W - 40f, 56f, 38, LWUi.Amber, TextAnchor.MiddleCenter, FontStyle.Bold);
            faceText = LWUi.Label(rt, "", 0, -10f, W - 120f, H - 190f, 50, LWUi.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            faceText.lineSpacing = 1.25f;
            LWUi.Label(rt, "E  문제 보기", 0, -H * 0.5f + 30f, W - 40f, 40f, 26, LWUi.Muted);
        }

        void Update()
        {
            var m = LWRideMission.Instance;
            if (faceText && m != null && Time.time >= nextFace)
            {
                nextFace = Time.time + 0.5f;
                var sb = new StringBuilder();
                for (int i = 0; i < m.Stages.Length; i++)
                    sb.Append(i > 0 ? "\n" : "").Append(i < Nth.Length ? Nth[i] : (i + 1) + "번째").Append("    ").Append(Slots(m.Stages[i]));
                faceText.text = sb.ToString();
            }

            if (!IsOpen || closing) return;
            var game = MarketGame.Instance;
            if (game == null || game.failed || game.finished) { StartCoroutine(Close()); return; }
            if (PauseMenu.IsOpen) return;
            var kb = Keyboard.current;
            if ((kb != null && kb.qKey.wasPressedThisFrame) || OutOfService.MarketControls.PadPressed(p => p.buttonEast)) StartCoroutine(Close());
        }

        // ------------------------------------------------------------------ 크게 보기
        public bool CanInteract(PlayerInteractor interactor)
        {
            var g = MarketGame.Instance;
            return isActiveAndEnabled && LWRideMission.Instance != null && g != null && !g.failed && !g.finished && !IsOpen;
        }

        public string GetPrompt(PlayerInteractor interactor) { return "[E] 퀴즈 보기"; }

        public void Interact(PlayerInteractor interactor) { Open(); }

        void Open()
        {
            var m = LWRideMission.Instance; if (m == null) return;
            if (overlay == null)
            {
                overlay = LWUi.Overlay("LW_QuizBoardCanvas", 55);
                overlay.transform.SetParent(transform, false);
                LWUi.Stretch(overlay.transform, "Dim", new Color(0f, 0f, 0f, 0.80f));
                var sheet = LWUi.Fill(overlay.transform, "Sheet", 0, 0, 1760, 980, LWUi.Paper).transform;
                LWUi.Fill(sheet, "Bar", 0, 487, 1760, 6, LWUi.Amber);
                LWUi.Label(sheet, title, 0, 440, 1680, 56, 36, LWUi.Amber, TextAnchor.MiddleLeft, FontStyle.Bold);
                LWUi.Label(sheet, guide, 0, 378, 1680, 60, 22, LWUi.Muted, TextAnchor.MiddleLeft);
                sheetBody = LWUi.Box(sheet, "Body", 0, -40, 1680, 760);
                LWUi.Label(sheet, "Q  닫기", 0, -455, 1680, 40, 24, LWUi.Muted, TextAnchor.MiddleLeft);
            }
            for (int i = sheetBody.childCount - 1; i >= 0; i--) Destroy(sheetBody.GetChild(i).gameObject);

            // 두 단: 앞 절반은 왼쪽, 나머지는 오른쪽
            int half = (m.Stages.Length + 1) / 2;
            float[] y = { 380f, 380f };
            for (int i = 0; i < m.Stages.Length; i++)
            {
                var s = m.Stages[i]; int col = i < half ? 0 : 1; float x = col == 0 ? -430f : 430f;
                float h = 70f + s.questions.Length * 66f;
                LWUi.Fill(sheetBody, "Block", x, y[col] - h * 0.5f, 820, h - 12f, LWUi.PaperLight);
                LWUi.Label(sheetBody, (i < Nth.Length ? Nth[i] : (i + 1) + "번째") + " 기구      " + Slots(s) + (s.started ? "      가동됨" : ""),
                    x, y[col] - 34f, 780, 50, 30, LWUi.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                var sb = new StringBuilder();
                for (int q = 0; q < s.questions.Length; q++)
                {
                    var qu = s.questions[q];
                    sb.Append(q > 0 ? "\n" : "").Append(q + 1).Append(".  ").Append(qu.text)
                      .Append("  <color=#B3A994>→ 정답의 ").Append(qu.letter < Pos.Length ? Pos[qu.letter] : (qu.letter + 1) + "번째").Append(" 글자</color>");
                }
                var body = LWUi.Label(sheetBody, sb.ToString(), x, y[col] - 64f - (h - 76f) * 0.5f, 780, h - 76f, 21, LWUi.Ink, TextAnchor.UpperLeft);
                body.lineSpacing = 1.15f;
                y[col] -= h;
            }
            overlay.gameObject.SetActive(true);
            closing = false;
            LWUi.PlayerInput(false);
        }

        IEnumerator Close()
        {
            closing = true;
            overlay.gameObject.SetActive(false);
            yield return null;   // 닫는 키(Q)가 아이템 쓰기로 넘어가지 않게 한 프레임 뒤에 조작을 돌려줌
            LWUi.PlayerInput(true);
            closing = false;
        }
    }
}
