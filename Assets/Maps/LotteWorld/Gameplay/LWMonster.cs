// LWMonster.cs — 토끼/거북이 괴물(BunnyMonster)을 롯데월드 진행·관찰자 AI·무전기 레이어에 연결
//   - 시작할 때 플레이어(MarketPlayer)를 목표로 잡음 (목표가 비면 BunnyMonster 가 키보드 시험 모드가 되므로 그때는 꺼 둠)
//   - 발톱이 닿으면(onAttackHit) 잡힘 → 잡힘 컷신 → 사망 화면 (MarketGame.LoseCaught)
//   - appearAtFuses: 퓨즈를 이만큼 모으면 그때 나타남 (0 = 처음부터)
//   - 게임이 끝나면(탈출·사망) 멈춤
using BunnyMonsterKit;
using OutOfService;
using UnityEngine;

namespace LotteWorld.Gameplay
{
    [RequireComponent(typeof(BunnyMonster))]
    public class LWMonster : MonoBehaviour
    {
        [Tooltip("퓨즈를 이만큼 모으면 나타남 (0 = 처음부터)")] public int appearAtFuses = 0;
        [Tooltip("놀이기구에 앉아 있는 플레이어도 잡음")] public bool catchSeated = false;
        [Tooltip("무전기(Radio)가 괴물을 감지할 수 있도록 루트 레이어를 Monster로 자동 맞춤")] public bool assignMonsterLayer = true;

        BunnyMonster monster;
        PlayerHiding hiding;

        void Awake()
        {
            monster = GetComponent<BunnyMonster>();
            var player = FindAnyObjectByType<MarketPlayer>();
            if (player == null) { monster.enabled = false; enabled = false; return; }
            monster.target = player.transform;
            hiding = player.GetComponent<PlayerHiding>();
            monster.onAttackHit.AddListener(OnHit);

            if (assignMonsterLayer)
            {
                int monsterLayer = LayerMask.NameToLayer("Monster");
                if (monsterLayer >= 0) gameObject.layer = monsterLayer;
            }

            if (appearAtFuses > 0) { MarketGame.FuseCollected += OnFuse; gameObject.SetActive(false); }   // 꺼진 동안도 듣도록 Awake 에서 구독
        }

        void OnDestroy() { MarketGame.FuseCollected -= OnFuse; }

        void OnFuse(int have, int need)
        {
            if (have >= appearAtFuses && !gameObject.activeSelf) gameObject.SetActive(true);
        }

        void Update()
        {
            var game = MarketGame.Instance;
            if (game != null && (game.finished || game.failed) && monster.enabled && !CaughtCutscene.Playing) monster.enabled = false;
            // 숨는 장소(HideSpot)와 은신처 종류 이름을 전달해 학습 AI와 연동
            monster.targetHidden = hiding != null && hiding.IsHidden;
            if (monster.targetHidden && hiding.CurrentSpot != null)
            {
                monster.targetHideSpotName = string.IsNullOrWhiteSpace(hiding.CurrentSpot.spotName)
                    ? hiding.CurrentSpot.name
                    : hiding.CurrentSpot.spotName;
            }
        }

        void OnHit()
        {
            var game = MarketGame.Instance; var player = MarketPlayer.Instance;
            if (game == null || player == null || game.failed || game.finished) return;
            if (player.Seated && !catchSeated) return;
            if (hiding != null && hiding.IsHidden)
            {
                if (monster.hidingAlwaysWorks) return;   // 숨어 있으면 잡히지 않음
                hiding.Exit();   // 숨은 곳에서 끌려 나옴
            }
            game.LoseCaught(transform);
        }
    }
}
