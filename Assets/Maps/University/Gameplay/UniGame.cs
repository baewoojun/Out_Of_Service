// UniGame.cs — 대학교 맵 진행 (마트의 MarketGame·MarketPlayer 를 그대로 쓰고 대학교 것만 이어 준다)
//   시작: 1층 로비. 등 뒤의 정문 셔터가 내려와 있다.
//   퓨즈를 다 모으면: 비상 전원이 돌아와 등이 켜지고(UniPower) 엘리베이터가 움직인다(UniElevator).
//   그 뒤 정문 앞에 다가서면: 셔터가 움직이기 시작하고(LWEscapeGate) 탈출 성공. 셔터가 올라가 빛이 드는 모습부터는 엔딩 영상(EndingFilm)이 보여 준다.
// 괴물은 이 맵에 아직 없다. 씬에 놓으면 길찾기 바닥(UniNav)과 문(MarketSwingDoor)은 마트와 같은 방식으로 쓸 수 있다.
using LotteWorld.Gameplay;
using OutOfService;
using UnityEngine;

namespace Hanul
{
    [DisallowMultipleComponent]
    public sealed class UniGame : MonoBehaviour
    {
        [TextArea] public string startMessage = "통로 끝은 불 꺼진 " + GameNames.University + " 본관 로비였다. 등 뒤에서 정문 셔터가 내려왔다… 전원 퓨즈 5개를 찾아 셔터를 열어라. 퓨즈 위치는 로비 안쪽 벽의 안내도에 있다.";
        public string fuseMessage = "전원 퓨즈 {0}/{1} 확보.";
        [TextArea] public string allFusesMessage = "퓨즈 {0}/{1}. 비상 전원이 돌아왔다! 엘리베이터가 움직인다. 1층 정문으로 나가라.";
        public LWEscapeGate gate;
        public UniPower power;
        public UniElevator elevator;
        [Tooltip("손전등 세기 배수. 실내가 좁아 마트 값 그대로면 벽이 하얗게 탄다")] [Range(0.2f, 1f)] public float flashlight = 0.55f;

        [Tooltip("퓨즈를 다 모은 뒤 정문 셔터를 보고 이만큼(m) 안으로 다가서면 엔딩이 시작된다")] public float endDistance = 7.5f;

        const float LookAround = 6f;   // 전원이 돌아온 뒤 등이 켜지는 모습을 볼 틈 (초)

        bool restored, leaving;
        float leaveFrom;

        void Start()   // MarketGame.Awake 가 기본 문구를 띄운 뒤에 덮어쓴다
        {
            Flashlight.SceneDim = flashlight;
            var game = GetComponent<MarketGame>() ?? FindAnyObjectByType<MarketGame>();
            if (game == null) { Debug.LogError("[UniGame] MarketGame 이 없음"); return; }
            game.fuseMessage = fuseMessage;
            game.allFusesMessage = allFusesMessage;
            game.Show(startMessage, 9f);
            if (!GetComponent<UniCheckpoint>()) gameObject.AddComponent<UniCheckpoint>();   // 퓨즈 자동 저장 (죽어도·이어하기로 유지)
        }

        void OnEnable() { MarketGame.FuseCollected += OnFuse; }
        void OnDisable() { MarketGame.FuseCollected -= OnFuse; }
        void OnDestroy() { Flashlight.SceneDim = 1f; }

        void OnFuse(int have, int need)
        {
            if (have < need || restored) return;
            restored = true;
            if (power) power.Restore(UniCheckpoint.Restoring);
            if (elevator) elevator.PowerOn();
            if (gate) gate.pressMessage = "셔터가 내려와 있다.";   // 전원은 돌아왔으니 "비상 전원이 돌아와야 열린다" 는 이제 틀린 말
            leaveFrom = Time.time + (UniCheckpoint.Restoring ? 1.5f : LookAround);
        }

        // 셔터는 여기서 처음 움직인다. 미리 열어 두면 "셔터가 올라가며 빛이 든다"로 시작하는 엔딩 영상과 앞뒤가 안 맞는다
        void Update()
        {
            if (!restored || leaving || !gate || Time.time < leaveFrom) return;
            var game = MarketGame.Instance;
            var player = MarketPlayer.Instance;
            if (!game || !player || game.finished || game.failed) return;
            Vector3 from = player.transform.position;
            if (Mathf.Abs(gate.transform.position.y - from.y) > 2.5f) return;   // 다른 층
            Vector3 to = (gate.blocker ? gate.blocker.ClosestPoint(from) : gate.transform.position) - from;   // 가장 가까운 곳까지. 셔터 한쪽 끝에 붙어 서도 시작되게
            to.y = 0f;
            float distance = to.magnitude;
            if (distance > endDistance) return;
            var look = player.viewCamera ? player.viewCamera.transform.forward : player.transform.forward;
            look.y = 0f;
            if (distance > 0.1f && Vector3.Dot(look.normalized, to / distance) < 0.7f) return;   // 셔터를 바라볼 때만 (등지고 지나가다 갑자기 시작되지 않게)
            leaving = true;
            gate.Open();
            if (power) UniSound.At(power.breaker, player.transform.position + Vector3.up * 2f, 0.8f, 0.8f, 40f);
            game.Finish();
        }
    }
}
