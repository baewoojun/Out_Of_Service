// LWDeathJudge.cs — 롯데월드 사망 판정 (플레이어 루트에 붙음)
//   물:   발이 수면(WaterSurface)보다 drownDepth 넘게 잠긴 채 drownSeconds 지나면 사망 (얕은 분수·물가 걷기는 괜찮음)
//   추락: 공중에 뜬 동안 가장 높았던 곳에서 fallDeathHeight 넘게 떨어져 땅에 닿으면 사망 (계단·에스컬레이터는 땅에 붙어 있어서 안 걸림)
//   맵 밖: killY 아래로 빠지면 사망
// 놀이기구에 앉아 있는 동안(MarketPlayer.Seated, CharacterController 꺼짐)은 판정 안 함.
// 괴물에게 잡히는 건 LWMonster.cs.
using LotteWorld.Sound;
using OutOfService;
using UnityEngine;

namespace LotteWorld.Gameplay
{
    [DisallowMultipleComponent]
    public class LWDeathJudge : MonoBehaviour
    {
        [Header("물")]
        public float drownDepth = 1.1f;
        public float drownSeconds = 1.2f;
        [Tooltip("발이 수면보다 이만큼 아래면 (머리까지 잠김) 바로 사망. 바닥 없는 호수에서 가라앉는 경우")] public float headDepth = 1.7f;
        public string drownMessage = "물에 빠졌다.";
        [Header("추락")]
        public float fallDeathHeight = 7f;
        [Tooltip("떨어지는 속도가 이보다 빨랐을 때만 추락사 (m/s). 긴 계단·비탈을 걸어 내려가며 살짝살짝 뜨는 건 이보다 훨씬 느려서 안 걸림 (자유낙하 7 m ≈ 11.7 m/s)")]
        public float fallDeathSpeed = 9f;
        public string fallMessage = "높은 곳에서 떨어졌다.";
        [Header("맵 밖")]
        public float killY = -60f;

        CharacterController cc; MarketPlayer player;
        bool airborne; float peakY, fallSpeed, underwater, lastWater = -99f;
        Vector3 lastPos;

        void Awake() { cc = GetComponent<CharacterController>(); player = GetComponent<MarketPlayer>(); lastPos = transform.position; }

        Vector3 Feet()
        {
            if (cc) return transform.TransformPoint(cc.center) - Vector3.up * (cc.height * 0.5f * transform.lossyScale.y);
            return transform.position;
        }

        void Update()
        {
            var game = MarketGame.Instance;
            Vector3 pos = transform.position;
            float vy = Time.deltaTime > 0f ? (pos.y - lastPos.y) / Time.deltaTime : 0f;
            bool teleported = (pos - lastPos).sqrMagnitude > 25f;   // 한 프레임에 5 m 넘게 = 순간이동(내리기·리스폰) → 추락으로 안 침
            lastPos = pos;
            if (game == null || game.failed || game.finished) return;
            bool seated = (player && player.Seated) || (cc && !cc.enabled);
            if (seated || teleported) { airborne = false; underwater = 0f; return; }

            if (pos.y < killY) { Die(fallMessage); return; }

            // 추락
            bool grounded = cc ? cc.isGrounded : true;
            if (!grounded)
            {
                if (!airborne) { airborne = true; peakY = pos.y; fallSpeed = 0f; }
                peakY = Mathf.Max(peakY, pos.y);
                fallSpeed = Mathf.Max(fallSpeed, -vy);
            }
            else if (airborne)
            {
                airborne = false;
                fallSpeed = Mathf.Max(fallSpeed, -vy);
                // 높이만 보면 긴 계단을 내려갈 때(계단마다 살짝 떠서 내려옴) 쌓인 높이로 죽었음 → 실제로 빠르게 떨어졌을 때만
                if (peakY - pos.y > fallDeathHeight && fallSpeed > fallDeathSpeed) { Die(fallMessage); return; }
            }

            // 물: 머리까지 잠기면(headDepth) 바로, 허리 넘게(drownDepth) 잠긴 채 drownSeconds 지나면 사망
            Vector3 feet = Feet();
            if (WaterSurface.Query(feet, 3f, 4f, out float surface) && surface - feet.y > drownDepth)
            {
                lastWater = Time.time;
                underwater += Time.deltaTime;
                if (underwater >= drownSeconds || surface - feet.y > headDepth) { Die(drownMessage); return; }
            }
            else underwater = 0f;
        }

        void Die(string reason)
        {
            var game = MarketGame.Instance; if (game == null) return;
            if (reason == fallMessage && Time.time - lastWater < 3f) reason = drownMessage;   // 물에 빠져 가라앉다 떨어진 것
            game.Show(reason, 6f);
            game.Lose();
        }
    }
}
