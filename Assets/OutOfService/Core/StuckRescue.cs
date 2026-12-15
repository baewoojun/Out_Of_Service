using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OutOfService
{
    /// <summary>
    /// 끼임 탈출. 플레이어가 맵 틈에 끼거나 바닥 아래로 빠졌을 때 조금 전에 서 있던 곳으로 돌려보낸다.
    ///   - 땅에 서 있는 동안 1초마다 자리를 기억한다 (최근 40초).
    ///   - 일시정지 메뉴의 "끼었을 때 빠져나오기" 버튼 → 지금 자리에서 3 m 넘게 떨어진, 가장 최근에 서 있던 곳으로.
    ///     연달아 쓰지 못하게 20초 쉰다 (괴물을 피하는 용도로 쓰지 못하게).
    ///   - 기억한 가장 낮은 자리보다 30 m 넘게 아래로 떨어지면 (바닥을 뚫고 빠짐) 자동으로 돌려보낸다.
    ///     놀이공원은 LWDeathJudge 가 추락·맵 밖 사망을 맡으므로 그쪽이 먼저 처리한다.
    /// 씬에 붙일 필요 없음 (실행 때 자동 생성). 놀이기구에 앉아 있는 동안은 기억도 탈출도 하지 않는다.
    /// </summary>
    public sealed class StuckRescue : MonoBehaviour
    {
        const float RecordEvery = 1f, Cooldown = 20f, MinBack = 3f, FallBelow = 30f;
        const int Keep = 40;

        public static StuckRescue Instance { get; private set; }

        readonly List<Vector3> safe = new List<Vector3>();
        PlayerController player; MarketPlayer seat;
        float nextRecord, readyAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("[StuckRescue]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<StuckRescue>();
            SceneManager.activeSceneChanged += (a, b) => { if (Instance) Instance.Forget(); };
        }

        void Forget() { safe.Clear(); player = null; seat = null; readyAt = 0f; }

        /// <summary>지금 쓸 수 있는지 (플레이어가 있고, 돌아갈 자리가 있고, 쉬는 시간이 지났는지)</summary>
        public bool Ready => player && safe.Count > 0 && Time.unscaledTime >= readyAt && !Seated;

        bool Seated => seat && seat.Seated;

        void Update()
        {
            if (!player)
            {
                player = FindAnyObjectByType<PlayerController>();
                if (!player) return;
                seat = player.GetComponent<MarketPlayer>();
                safe.Clear();
            }
            if (Seated) return;
            Vector3 pos = player.transform.position;

            if (player.IsGrounded && Time.time >= nextRecord)
            {
                nextRecord = Time.time + RecordEvery;
                if (safe.Count == 0 || (safe[safe.Count - 1] - pos).sqrMagnitude > 0.25f)
                {
                    safe.Add(pos);
                    if (safe.Count > Keep) safe.RemoveAt(0);
                }
            }

            if (safe.Count > 0)
            {
                float lowest = float.MaxValue;
                for (int i = 0; i < safe.Count; i++) if (safe[i].y < lowest) lowest = safe[i].y;
                var game = MarketGame.Instance;
                bool playing = game == null || (!game.failed && !game.finished);
                if (playing && pos.y < lowest - FallBelow)
                {
                    Vector3 back = safe[safe.Count - 1];
                    player.Teleport(back + Vector3.up * 0.1f, player.transform.rotation);
                    HudMessage.Show("바닥 아래로 빠져서 조금 전 자리로 돌아왔다.");
                }
            }
        }

        /// <summary>일시정지 메뉴 버튼이 부른다. 돌려보냈으면 true.</summary>
        public bool Rescue()
        {
            if (!player || Seated || safe.Count == 0) return false;
            if (Time.unscaledTime < readyAt)
            {
                HudMessage.Show("조금 뒤에 다시 쓸 수 있다.");
                return false;
            }
            Vector3 pos = player.transform.position;
            Vector3 back = safe[0];
            for (int i = safe.Count - 1; i >= 0; i--)
                if ((safe[i] - pos).sqrMagnitude >= MinBack * MinBack) { back = safe[i]; break; }
            player.Teleport(back + Vector3.up * 0.1f, player.transform.rotation);
            readyAt = Time.unscaledTime + Cooldown;
            HudMessage.Show("조금 전에 서 있던 곳으로 돌아왔다.");
            return true;
        }
    }
}
