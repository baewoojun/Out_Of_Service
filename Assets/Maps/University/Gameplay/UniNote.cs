// UniNote.cs — 대학교에 남은 종이 (안내문, 메모). E 로 펼쳐 읽고 E 나 Q 로 덮는다.
using System.Collections;
using LotteWorld.Gameplay;
using OutOfService;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hanul
{
    [DisallowMultipleComponent]
    public sealed class UniNote : MonoBehaviour, IInteractable
    {
        public string title;
        [TextArea(4, 14)] public string body;
        [Tooltip("맨 아래 작은 글 (부서, 날짜)")] public string sign;

        static Canvas sheet;
        static Text titleText, bodyText, signText;
        static UniNote open;
        bool closing;
        float openedAt;

        public static bool AnyOpen { get { return open != null; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { sheet = null; open = null; }

        public string GetPrompt(PlayerInteractor interactor) { return open == this ? "" : "[E] 메모 읽기"; }

        public bool CanInteract(PlayerInteractor interactor)
        {
            var g = MarketGame.Instance;
            // 펼쳐 읽는 동안에도 이 메모는 대상으로 남긴다 (HideSpot 이 숨은 동안 그러듯이. 안내 문구만 비운다).
            // 거짓이 되면 MarketPlayer(순서 -50, 지난 프레임의 E 를 봄)가 대상이 없는 줄 알고 다음 프레임에 광선으로 메모 뒤 문짝을 직접 연다
            return isActiveAndEnabled && (open == null || (open == this && !closing)) && (g == null || (!g.failed && !g.finished));
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!sheet) Build();
            titleText.text = Loc.T(title); bodyText.text = Loc.T(body); signText.text = Loc.T(sign);
            sheet.gameObject.SetActive(true);
            open = this; closing = false; openedAt = Time.unscaledTime;
            LWUi.PlayerInput(false);
        }

        static void Build()
        {
            sheet = LWUi.Overlay("UniNoteCanvas", 56);
            LWUi.Stretch(sheet.transform, "Dim", new Color(0f, 0f, 0f, 0.72f));
            var shade = LWUi.Fill(sheet.transform, "Shade", 10, -12, 820, 900, new Color(0f, 0f, 0f, 0.5f));
            shade.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -0.8f);
            var paper = LWUi.Fill(sheet.transform, "Paper", 0, 0, 820, 900, new Color(0.86f, 0.83f, 0.74f)).transform;
            paper.localRotation = Quaternion.Euler(0f, 0f, -0.8f);
            var ink = new Color(0.13f, 0.13f, 0.15f); var pale = new Color(0.36f, 0.34f, 0.31f);
            titleText = LWUi.Label(paper, "", 0, 368, 700, 80, 36, ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            LWUi.Fill(paper, "Line", 0, 318, 700, 3, new Color(0.13f, 0.13f, 0.15f, 0.7f));
            bodyText = LWUi.Label(paper, "", 0, -10, 700, 610, 27, ink, TextAnchor.UpperLeft);
            bodyText.lineSpacing = 1.25f;
            signText = LWUi.Label(paper, "", 0, -372, 700, 50, 22, pale, TextAnchor.MiddleRight);
            LWUi.Label(sheet.transform, "E  덮기", 0, -495, 500, 40, 24, LWUi.Muted);
        }

        void OnDestroy() { if (open == this) { open = null; LWUi.PlayerInput(true); } }

        void Update()
        {
            if (open != this || closing) return;
            var g = MarketGame.Instance;
            if (g != null && (g.failed || g.finished)) { StartCoroutine(Close()); return; }
            if (PauseMenu.IsOpen || Time.unscaledTime - openedAt < 0.2f) return;
            var kb = Keyboard.current;
            if ((kb != null && (kb.eKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame)) || MarketControls.PadPressed(p => p.buttonEast) || MarketControls.PadPressed(p => p.buttonWest)) StartCoroutine(Close());
        }

        IEnumerator Close()
        {
            closing = true;
            sheet.gameObject.SetActive(false);
            yield return null;   // 닫는 키가 다시 읽기로 이어지지 않게 한 프레임 뒤에 조작을 돌려준다
            // 그 한 프레임 사이에 Esc 로 일시정지가 열렸으면 닫힐 때까지 기다린다. 일시정지 메뉴는 열릴 때의 "조작 꺼짐"을 적어 두었다가 닫힐 때 그대로 되돌리므로,
            // 여기서 먼저 켜면 '계속하기'를 누르는 순간 다시 꺼져서 조작이 잠긴 채 남는다 (메모만 읽은 상태면 풀 방법이 없다)
            while (PauseMenu.IsOpen) yield return null;
            LWUi.PlayerInput(true);
            open = null; closing = false;
        }
    }
}
