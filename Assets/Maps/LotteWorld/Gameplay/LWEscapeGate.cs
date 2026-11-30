// LWEscapeGate.cs — 어드벤처 지하 계단(A11) 탈출로
//   잠김: 계단 입구를 셔터 + 막는 콜라이더로 막음. 입구 앞(promptBox)에 오면 "퓨즈 n/3" 안내
//   열림(LWGame 이 퓨즈를 다 모으면 Open): 셔터가 위로 말려 올라가고 막는 콜라이더가 꺼짐
//   계단 아래(exitBox)에 들어서면 탈출 성공 (MarketGame.Finish → 탈출 화면)
// 상자들은 이 오브젝트 기준 로컬 좌표. 씬 뷰에서 선택하면 노랑(안내)·초록(탈출) 상자로 보임.
using OutOfService;
using UnityEngine;

namespace LotteWorld.Gameplay
{
    [DisallowMultipleComponent]
    public class LWEscapeGate : MonoBehaviour
    {
        [Header("셔터")]
        public Transform shutter;
        public Collider blocker;
        public float openHeight = 3.2f;
        public float openSeconds = 3f;
        public AudioSource openSound;

        [Header("구역 (로컬)")]
        public Bounds promptBox = new Bounds(new Vector3(0f, 1f, -2f), new Vector3(5f, 3f, 3f));
        public Bounds exitBox = new Bounds(new Vector3(0f, -5f, 8f), new Vector3(5f, 3f, 4f));

        [Header("문구")]
        public string lockedMessage = "지하 통로 셔터가 내려져 있다. 전원 퓨즈 {0}/{1}";
        public string openMessage = "셔터가 열렸다. 계단 아래로 내려가라.";

        public bool IsOpen { get; private set; }
        float openT, nextPrompt;
        Vector3 shutterClosed;

        void Awake() { if (shutter) shutterClosed = shutter.localPosition; }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            if (blocker) blocker.enabled = false;
            if (openSound) openSound.Play();
        }

        bool Inside(Bounds b, Vector3 world) { return b.Contains(transform.InverseTransformPoint(world)); }

        void Update()
        {
            if (IsOpen && shutter && openT < 1f)
            {
                openT = Mathf.Min(1f, openT + Time.deltaTime / Mathf.Max(0.1f, openSeconds));
                shutter.localPosition = shutterClosed + Vector3.up * openHeight * Mathf.SmoothStep(0f, 1f, openT);
                if (openT >= 1f) shutter.gameObject.SetActive(false);
            }

            var game = MarketGame.Instance; var player = MarketPlayer.Instance;
            if (game == null || player == null || game.finished || game.failed) return;
            Vector3 p = player.transform.position;
            if (Inside(promptBox, p) && Time.time >= nextPrompt)
            {
                nextPrompt = Time.time + 4f;
                game.Show(IsOpen ? openMessage : string.Format(lockedMessage, game.fuses, game.fusesNeeded), 3.5f);
            }
            if (IsOpen && Inside(exitBox, p)) game.Finish();
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.85f, 0.1f, 0.35f); Gizmos.DrawCube(promptBox.center, promptBox.size);
            Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.35f); Gizmos.DrawCube(exitBox.center, exitBox.size);
        }
    }
}
