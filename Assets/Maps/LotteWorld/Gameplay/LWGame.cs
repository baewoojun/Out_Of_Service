// LWGame.cs — 롯데월드 맵 진행 연결 (마켓 맵의 MarketGame·MarketPlayer 를 그대로 쓰고 롯데월드 것만 이어 줌)
//   - 퓨즈(= 탈출 열쇠)를 필요한 수만큼 모으면: 놀이기구 일제히 켜기(RideDirector.ActivateAll) + 탈출로(A11 지하 계단) 열기
//   - 시작할 때 MarketGame 문구를 롯데월드 것으로 바꾸고, 서쪽 성문을 엶 (LWStartGate)
// 씬에 놓는 건 메뉴 Tools > LotteWorld > Gameplay > 1~4 (LWGameplaySetup.cs)
using LotteWorld.Rides;
using OutOfService;
using UnityEngine;

namespace LotteWorld.Gameplay
{
    [DisallowMultipleComponent]
    public class LWGame : MonoBehaviour
    {
        [TextArea] public string startMessage = "마트를 빠져나왔더니 롯데월드 어드벤처 서쪽 성문 안이다. 육중한 문이 저절로 열린다… 전원 퓨즈 3개를 찾아 지하 통로로 빠져나가라.";
        public string fuseMessage = "전원 퓨즈 {0}/{1} 확보.";
        [TextArea] public string allFusesMessage = "퓨즈 {0}/{1}. 놀이기구가 저절로 움직이기 시작했다… 지하 통로 셔터가 열린다!";
        public LWEscapeGate escapeGate;
        [Tooltip("다 모으면 놀이기구를 켬")] public bool activateRides = true;
        [Tooltip("시작할 때 서쪽 성문이 열림 (LWStartGate)")] public bool openStartGate = true;

        void Start()   // MarketGame.Awake 가 기본 문구를 띄운 뒤에 덮어씀
        {
            var game = GetComponent<MarketGame>() ?? FindAnyObjectByType<MarketGame>();
            if (game == null) { Debug.LogError("[LWGame] MarketGame 이 없음"); return; }
            game.fuseMessage = fuseMessage;
            game.allFusesMessage = allFusesMessage;
            game.Show(startMessage, 8f);
            if (openStartGate && !FindAnyObjectByType<LWStartGate>()) gameObject.AddComponent<LWStartGate>();   // 서쪽 성문이 열리면서 시작
        }

        void OnEnable() { MarketGame.FuseCollected += OnFuse; }
        void OnDisable() { MarketGame.FuseCollected -= OnFuse; }

        void OnFuse(int have, int need)
        {
            if (have < need) return;
            if (activateRides) RideDirector.ActivateAll();
            if (escapeGate) escapeGate.Open();
        }
    }
}
