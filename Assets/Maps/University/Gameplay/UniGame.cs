// UniGame.cs — 대학교 맵 진행 (마트의 MarketGame·MarketPlayer 를 그대로 쓰고 대학교 것만 이어 준다)
//   시작: 1층 로비. 등 뒤의 정문 셔터가 내려와 있다.
//   퓨즈를 다 모으면: 비상 전원이 돌아와 등이 켜지고(UniPower) 엘리베이터가 움직이고(UniElevator) 정문 셔터가 열린다(LWEscapeGate).
//   정문 밖 바람막이 칸에 들어서면 탈출 성공 (LWEscapeGate 의 exitBox).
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

        bool restored;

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
            if (gate) gate.Open();
        }
    }
}
