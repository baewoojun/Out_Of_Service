// UniDoor.cs — 대학교의 여닫는 문
//   문짝마다 마트와 같은 MarketSwingDoor 가 붙어 있고(괴물도 그 문을 쓴다), 여기서는 "[E] 문 열기" 안내와 양문 짝 맞춤을 맡는다.
//   닫힌 문 바로 앞뒤에 괴물("Monster" 레이어의 물체)이 오면 문을 열어 준다. 길찾기 바닥은 문짝을 빼고 구워서, 그냥 두면 괴물이 닫힌 문을 뚫고 지나간다.
using OutOfService;
using UnityEngine;

namespace Hanul
{
    [DisallowMultipleComponent]
    public sealed class UniDoor : MonoBehaviour, IInteractable
    {
        [Tooltip("문짝 (외문 1, 양문 2)")] public MarketSwingDoor[] leaves;

        public bool IsOpen { get { foreach (var l in leaves) if (l && l.isOpen) return true; return false; } }

        const float ScanEvery = 0.15f;   // 괴물이 왔는지 살피는 간격 (초)
        // 문 전체가 열렸는지는 문짝이 아니라 여기 적어 둔 값으로 정한다.
        // 문짝을 보고 정하면, 밖에서 한 짝이 먼저 열린 프레임에 E 가 그 짝을 도로 닫는다 (문은 그대로인데 소리만 두 번)
        bool last;
        bool[] hold;             // 문짝마다 씬에 저장된 holdForPlayer
        int monsterLayer = -1;   // "Monster" 레이어 번호. 없으면 -1 이고 괴물을 살피지 않는다
        Vector3 reach;           // 괴물을 살피는 상자의 반크기 (문 기준 좌우·위아래·앞뒤)
        float nextScan;

        void Awake()
        {
            int n = leaves != null ? leaves.Length : 0;
            hold = new bool[n];
            float half = 0.5f;
            for (int i = 0; i < n; i++)
            {
                var l = leaves[i];
                if (!l) continue;
                hold[i] = l.holdForPlayer;
                if (l.isOpen) last = true;   // 씬에 열린 채 저장된 문
                Vector3 d = l.transform.position - transform.position; d.y = 0f;
                half = Mathf.Max(half, d.magnitude);   // 경첩은 문틀 양 끝에 있다: 문 가운데에서 경첩까지가 문 너비의 반
            }
            // 좌우는 문틀보다 조금 넓게, 앞뒤는 0.5 m 만 본다. 더 깊게 잡으면 복도(폭 3 m) 가운데를 지나가기만 하는 괴물에게도 양쪽 문이 다 열린다
            reach = new Vector3(Mathf.Min(half, 1.5f) + 0.3f, 1f, 0.5f);
            monsterLayer = LayerMask.NameToLayer("Monster");
            nextScan = Time.time + Random.value * ScanEvery;   // 문 백여 곳이 같은 프레임에 몰아서 살피지 않게 흩어 둔다
        }

        public string GetPrompt(PlayerInteractor interactor) { return IsOpen ? "[E] 문 닫기" : "[E] 문 열기"; }

        public bool CanInteract(PlayerInteractor interactor)
        {
            var g = MarketGame.Instance;
            return isActiveAndEnabled && (g == null || (!g.failed && !g.finished));
        }

        public void Interact(PlayerInteractor interactor) { Toggle(); }

        public void Toggle() { Set(!last, false); }

        // 문 전체를 한쪽으로 맞춘다. 이미 그쪽인 짝은 두고 나머지만 뒤집는다 (소리도 뒤집힌 짝에서만 난다)
        void Set(bool open, bool byMonster)
        {
            last = open;
            for (int i = 0; i < leaves.Length; i++)
            {
                var l = leaves[i];
                if (!l) continue;
                // 여는 동안에는 "플레이어에 닿으면 멈춤"을 끈다. 문은 늘 플레이어 반대쪽으로 열리니 필요 없고, 켜 두면 열리는 문을 바로 따라 들어갈 때
                // 문이 걸려 멈추며 "방화문…" 안내가 뜬다. 닫을 때는 씬에 저장된 값으로 되돌린다 (닫히는 문은 사람을 밀지 않고 기다려야 한다)
                if (hold != null && i < hold.Length) l.holdForPlayer = hold[i] && !(open && l.awayFromPlayer);
                if (l.isOpen == open) continue;
                if (!byMonster) { l.Toggle(); continue; }
                // 괴물이 연 문: 문짝이 내는 소음(8 m)을 이때만 괴물 레이어의 것으로 낸다. BunnyMonster 와 관찰자 AI 는 괴물 레이어가 낸 소음을 흘려듣는데,
                // 그대로 두면 괴물이 연 문 소리를 플레이어가 낸 소리로 알고 조사하러 온다
                var go = l.gameObject; int was = go.layer;
                go.layer = monsterLayer;
                try { l.Toggle(); } finally { go.layer = was; }
            }
        }

        void LateUpdate()
        {
            if (leaves == null) return;
            // 밖에서 문짝을 직접 뒤집었는지 본다 (MarketPlayer 의 예비 처리는 UniDoor 를 거치지 않고 광선에 맞은 문짝 하나만 뒤집는다).
            // 모든 Update 가 끝난 뒤에 보므로, 같은 프레임에 E 로 들어온 Toggle 이 먼저 처리되어 두 번 뒤집히지 않는다
            int n = 0, open = 0;
            foreach (var l in leaves) if (l) { n++; if (l.isOpen) open++; }
            if (n == 0) return;
            if (open > 0 && open < n) Set(!last, false);         // 한 짝만 바뀌었다 = 문 전체를 뒤집으려던 것. 나머지 짝을 맞춘다
            else if ((open > 0) != last) Set(open > 0, false);   // 문 전체가 바뀌었다 (외문): 적어 둔 값만 따라간다

            // 닫힌 문 앞뒤에 괴물이 와 있으면 연다. "Monster" 레이어가 없는 프로젝트에서는 아무 일도 안 한다
            if (last || monsterLayer < 0 || Time.time < nextScan) return;
            nextScan = Time.time + ScanEvery;
            if (Physics.CheckBox(transform.position + Vector3.up, reach, transform.rotation, 1 << monsterLayer, QueryTriggerInteraction.Collide)) Set(true, true);
        }
    }
}
