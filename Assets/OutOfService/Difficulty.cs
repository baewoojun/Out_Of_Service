using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 난이도 (쉬움 / 보통 / 어려움). 설정 메뉴(소리 · 기타 탭)에서 고른다. 보통 = 씬·프리팹에 적힌 원래 값 그대로.
    ///
    ///                     쉬움     보통    어려움
    ///   괴물 추격 속도    ×0.90    ×1     ×1.08     (괴물이 플레이어 달리기를 넘어서지 않는 범위)
    ///   괴물 시야·기척    ×0.85    ×1     ×1.15
    ///   놓친 뒤 쫓는 시간 ×0.75    ×1     ×1.30     (시야가 끊긴 뒤 계속 쫓는 시간)
    ///   주변 수색 시간    ×0.70    ×1     ×1.40     (놓친 뒤·숨은 뒤 근처를 뒤지는 시간)
    ///   달릴 수 있는 시간 ×1.25    ×1     ×0.85
    ///   손전등 건전지     ×1.35    ×1     ×0.80
    ///
    /// 괴물 값은 바꾸는 즉시 적용된다 (DifficultyApplier 가 원래 값을 기억해 두고 곱한다).
    /// 달리기·건전지는 플레이어가 만들어질 때 정해지므로 맵을 다시 시작하거나 다음 맵부터 적용된다.
    /// </summary>
    public static class Difficulty
    {
        public const int Easy = 0, Normal = 1, Hard = 2;
        static int cached = -1;

        public static int Level
        {
            get
            {
                var live = MarketSettings.Instance;
                if (live != null && live.Current != null) return Mathf.Clamp(live.Current.difficulty, Easy, Hard);
                if (cached < 0)
                    cached = Mathf.Clamp(MarketSettingsStore.Load(Path.Combine(Application.persistentDataPath, "market-settings-v1.json"), out _).difficulty, Easy, Hard);
                return cached;
            }
        }

        static float Pick(float easy, float hard) { int l = Level; return l == Easy ? easy : l == Hard ? hard : 1f; }

        public static float MonsterSpeed => Pick(0.90f, 1.08f);
        public static float MonsterSense => Pick(0.85f, 1.15f);
        public static float MonsterPersist => Pick(0.75f, 1.30f);
        public static float MonsterSearch => Pick(0.70f, 1.40f);
        public static float SprintTime => Pick(1.25f, 0.85f);
        public static float BatteryLife => Pick(1.35f, 0.80f);
    }

    /// <summary>괴물들에게 난이도를 적용한다. 씬에 붙일 필요 없음 (실행 때 자동 생성). 나중에 생긴 괴물도 1초 안에 적용된다.</summary>
    public sealed class DifficultyApplier : MonoBehaviour
    {
        // 괴물마다 원래 값 (보통 난이도 값). 난이도를 바꿔도 여기서 다시 곱하므로 값이 쌓이지 않는다.
        readonly Dictionary<Object, float[]> originals = new Dictionary<Object, float[]>();
        int applied = -1; float nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<DifficultyApplier>() != null) return;
            var go = new GameObject("[Difficulty]");
            DontDestroyOnLoad(go);
            go.AddComponent<DifficultyApplier>();
        }

        void Update()
        {
            if (Time.unscaledTime < nextScan && applied == Difficulty.Level) return;
            nextScan = Time.unscaledTime + 1f;
            bool changed = applied != Difficulty.Level;
            applied = Difficulty.Level;
            float speed = Difficulty.MonsterSpeed, sense = Difficulty.MonsterSense, persist = Difficulty.MonsterPersist, search = Difficulty.MonsterSearch;

            foreach (var m in FindObjectsByType<MarketThreat>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bool fresh = !originals.TryGetValue(m, out var o);
                if (fresh) originals[m] = o = new[] { m.chaseSpeed, m.detectRange, m.closeDetectRange, m.chaseLoseSightSeconds, m.searchSeconds, m.hiddenSearchSeconds };
                if (!fresh && !changed) continue;
                m.chaseSpeed = o[0] * speed; m.detectRange = o[1] * sense; m.closeDetectRange = o[2] * sense;
                m.chaseLoseSightSeconds = o[3] * persist; m.searchSeconds = o[4] * search; m.hiddenSearchSeconds = o[5] * search;
            }
            foreach (var m in FindObjectsByType<BunnyMonsterKit.BunnyMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bool fresh = !originals.TryGetValue(m, out var o);
                if (fresh) originals[m] = o = new[] { m.chaseSpeed, m.detectRange, m.closeDetectRange, m.chaseLoseSightSeconds, m.searchSeconds, m.hiddenSearchSeconds };
                if (!fresh && !changed) continue;
                m.chaseSpeed = o[0] * speed; m.detectRange = o[1] * sense; m.closeDetectRange = o[2] * sense;
                m.chaseLoseSightSeconds = o[3] * persist; m.searchSeconds = o[4] * search; m.hiddenSearchSeconds = o[5] * search;
            }
            foreach (var m in FindObjectsByType<MannequinMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bool fresh = !originals.TryGetValue(m, out var o);
                if (fresh) originals[m] = o = new[] { m.chaseSpeed, m.senseRange, m.loseSightSeconds, m.searchSeconds, m.hiddenSearchSeconds };
                if (!fresh && !changed) continue;
                m.chaseSpeed = o[0] * speed; m.senseRange = o[1] * sense;
                m.loseSightSeconds = o[2] * persist; m.searchSeconds = o[3] * search; m.hiddenSearchSeconds = o[4] * search;
            }
            if (originals.Count > 64)   // 씬이 바뀌어 사라진 괴물 정리
            {
                var dead = new List<Object>();
                foreach (var k in originals.Keys) if (k == null) dead.Add(k);
                foreach (var k in dead) originals.Remove(k);
            }
        }
    }
}
