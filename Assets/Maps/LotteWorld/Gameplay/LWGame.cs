// LWGame.cs — 롯데월드 맵 진행 연결 (마켓 맵의 MarketGame·MarketPlayer 를 그대로 쓰고 롯데월드 것만 이어 줌)
//   - 퓨즈(= 탈출 열쇠)를 필요한 수만큼 모으면: 놀이기구 일제히 켜기(RideDirector.ActivateAll) + 탈출로(A11 지하 계단) 열기
//   - 시작할 때 MarketGame 문구를 롯데월드 것으로 바꾸고, 서쪽 성문을 엶 (LWStartGate)
//   - 씬에 퀴즈 미션(LWRideMission)이 있으면 퓨즈로는 기구 전원만 들어오고, 기구(앞에서 R → 퀴즈)·탈출로는 미션이 엶
// 씬에 놓는 건 메뉴 Tools > LotteWorld > Gameplay > 1~4 (LWGameplaySetup.cs)
using LotteWorld.Rides;
using OutOfService;
using UnityEngine;

namespace LotteWorld.Gameplay
{
    [DisallowMultipleComponent]
    public class LWGame : MonoBehaviour
    {
        [TextArea] public string startMessage = "마트를 빠져나왔더니 " + OutOfService.GameNames.Park + " " + OutOfService.GameNames.Indoor + " 서쪽 성문 안이다. 육중한 문이 저절로 열린다… 전원 퓨즈 3개를 찾아 지하 통로로 빠져나가라. 퓨즈 위치는 옆 게시판에 있다.";
        public string fuseMessage = "전원 퓨즈 {0}/{1} 확보.";
        [TextArea] public string allFusesMessage = "퓨즈 {0}/{1}. 놀이기구가 저절로 움직이기 시작했다… 지하 통로 셔터가 열린다!";
        public LWEscapeGate escapeGate;
        [Tooltip("다 모으면 놀이기구를 켬")] public bool activateRides = true;
        [Tooltip("시작할 때 서쪽 성문이 열림 (LWStartGate)")] public bool openStartGate = true;
        [Tooltip("씬에 퀴즈 미션(LWRideMission)이 없으면 시작할 때 게시판과 함께 자동으로 놓음")] public bool autoBuildMission = true;

        [Tooltip("켜면 놀이기구 퀴즈(LWRideMission)를 풀어야 탈출로가 열림. 끄면 퓨즈만 다 모으면 됨")] public bool useQuiz = false;
        [TextArea] public string noQuizBoardMemo = "비상 전원 퓨즈 3개를 모두 모으면 놀이기구가 움직이고 지하 통로 셔터가 열린다.\n\n실내관에 1개, 다리 건너 매직월드에 2개가 있다.";

        LWRideMission mission;

        void Start()   // MarketGame.Awake 가 기본 문구를 띄운 뒤에 덮어씀
        {
            var game = GetComponent<MarketGame>() ?? FindAnyObjectByType<MarketGame>();
            if (game == null) { Debug.LogError("[LWGame] MarketGame 이 없음"); return; }
            game.fuseMessage = fuseMessage;
            mission = GetComponent<LWRideMission>() ?? FindAnyObjectByType<LWRideMission>();
            if (mission == null && autoBuildMission) mission = BuildMission();
            if (!useQuiz) RemoveQuiz();
            game.allFusesMessage = mission ? mission.powerMessage : allFusesMessage;   // 퀴즈 미션이 있으면 퓨즈로는 기구 전원만 들어옴
            game.Show(startMessage, 8f);
            if (openStartGate && !FindAnyObjectByType<LWStartGate>()) gameObject.AddComponent<LWStartGate>();   // 서쪽 성문이 열리면서 시작
            if (!GetComponent<LWCheckpoint>()) gameObject.AddComponent<LWCheckpoint>();   // 퓨즈 자동 저장 (죽어도·이어하기로 유지)
        }

        // 씬에 퀴즈 미션이 안 놓여 있으면 지금 만듦: 미션 + 스폰 옆 게시판 (LWRideMissionBuilder)
        LWRideMission BuildMission()
        {
            var spawnGo = GameObject.Find("Spawn_WestGate");
            var player = MarketPlayer.Instance;
            if (spawnGo == null && player == null) return null;
            Transform spawn;
            if (spawnGo != null) spawn = spawnGo.transform;
            else
            {
                // 스폰 표시가 없으면 플레이어 발밑을 스폰으로 봄
                spawn = new GameObject("Spawn_Auto").transform;
                Vector3 p = player.transform.position;
                if (Physics.Raycast(p, Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore)) p = hit.point;
                spawn.SetPositionAndRotation(p, Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f));
            }
            var log = new System.Collections.Generic.List<string>();
            LWRideMissionBuilder.Build(transform.parent ? transform.parent : transform, gameObject, escapeGate, spawn, log);
            Debug.Log("[LWGame] 퀴즈 미션을 자동으로 놓음:\n  " + string.Join("\n  ", log));
            return GetComponent<LWRideMission>();
        }

        // 퀴즈를 뺌: 미션과 퀴즈 게시판을 치우고 퓨즈 안내도만 남김. 퓨즈를 다 모으면 기구·탈출로가 바로 열림
        void RemoveQuiz()
        {
            foreach (var m in FindObjectsByType<LWRideMission>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { m.enabled = false; Destroy(m); }   // 끄고 지움: 지워지기 전에 Start 가 돌아 셔터 문구를 바꾸지 않게
            if (escapeGate) escapeGate.lockedMessage = "지하 통로 셔터가 내려져 있다. 전원 퓨즈 {0}/{1}";   // 미션이 먼저 돌아 "놀이기구 n/m" 을 붙였을 수 있음
            foreach (var b in FindObjectsByType<LWQuizBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            foreach (var b in FindObjectsByType<LWFuseBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None)) b.memo = noQuizBoardMemo;
            mission = null;
        }

        void OnEnable() { MarketGame.FuseCollected += OnFuse; }
        void OnDisable() { MarketGame.FuseCollected -= OnFuse; }

        void OnFuse(int have, int need)
        {
            if (have < need) return;
            if (mission && mission.isActiveAndEnabled) { mission.OnPowerRestored(); return; }   // 기구·탈출로는 퀴즈 미션(LWRideMission)이 순서대로 엶
            if (activateRides) RideDirector.ActivateAll();
            if (escapeGate) escapeGate.Open();
        }
    }
}
