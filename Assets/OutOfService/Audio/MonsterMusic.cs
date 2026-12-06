// MonsterMusic.cs - 괴물을 마주쳤을 때 효과음과 쫓길 때 BGM 을 자동으로 튼다 (런타임). 씬 파일은 건드리지 않음.
//
// 소리 파일: Audio/Resources/MonsterBgm/ 에 아래 이름으로 넣기만 하면 된다 (wav / ogg / mp3, 확장자는 상관없음).
//   chase_<괴물>      쫓기는 동안 반복되는 BGM          예) chase_ajumma, chase_bunny, chase_turtle
//   encounter_<괴물>  괴물이 플레이어를 발견한 순간 한 번  예) encounter_ajumma
//   <괴물> = bunny(토끼) / turtle(거북이) / ajumma(시식 아줌마) / mannequin(마네킹).
//   괴물별 파일이 없으면 묶음 이름을 찾는다: 토끼·거북이 → chase_mascot / encounter_mascot.
//   그것도 없으면 chase / encounter (모든 괴물 공통). 아무것도 없으면 조용히 넘어간다.
//
// 동작:
//   - 발견(추격 시작) 순간 encounter 를 한 번 틀고, chase 가 fadeIn 초에 걸쳐 올라온다.
//   - 추격이 끝나도 holdAfterChase 초는 유지하다가 fadeOut 초에 걸쳐 사라진다 (놓쳤다 다시 들키는 짧은 틈에 끊기지 않게).
//   - 같은 괴물이 encounterCooldown 초 안에 다시 발견하면 encounter 는 다시 틀지 않는다.
//   - 시식 아줌마는 변신이 시작되는 순간을 발견으로 친다 (웃음소리 → 변신하는 동안 BGM 이 올라옴).
//   - 잡힘 컷신·게임 종료 때는 빠르게 꺼진다 (컷신이 자기 소리를 낸다).
// 끄기: MonsterMusic.Enabled = false (씬이 열리기 전에).  직접 틀기: MonsterMusic.PlayEncounter("ajumma");
using System.Collections.Generic;
using BunnyMonsterKit;
using UnityEngine;

namespace OutOfService
{
    public sealed class MonsterMusic : MonoBehaviour
    {
        public static bool Enabled = true;
        const string Folder = "MonsterBgm/";

        [Range(0f, 1f)] public float chaseVolume = 0.7f;
        [Range(0f, 1f)] public float encounterVolume = 1f;
        [Tooltip("추격 BGM 이 올라오는 시간 (초)")] public float fadeIn = 0.6f;
        [Tooltip("추격이 끝난 뒤 BGM 이 사라지는 시간 (초)")] public float fadeOut = 3.5f;
        [Tooltip("추격이 끝나도 이만큼은 BGM 을 유지 (초)")] public float holdAfterChase = 4f;
        [Tooltip("같은 괴물이 이 시간 안에 다시 발견하면 조우 효과음을 다시 틀지 않음 (초)")] public float encounterCooldown = 10f;

        static MonsterMusic instance;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        readonly AudioSource[] loops = new AudioSource[2];      // 곡이 바뀔 때 서로 겹쳐 넘어가도록 두 개
        int active;
        AudioSource shots;
        BunnyMonster[] monsters = new BunnyMonster[0];
        AjummaSampler[] ajummas = new AjummaSampler[0];
        MarketThreat[] threats = new MarketThreat[0];
        MannequinMonster[] mannequins = new MannequinMonster[0];
        readonly Dictionary<EntityId, float> lastSeenChasing = new Dictionary<EntityId, float>();
        float nextScan, lastChaseTime = -999f;
        string currentKind = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; cache.Clear(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Enabled || instance != null) return;
            var go = new GameObject("MonsterMusic");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MonsterMusic>();
        }

        void Awake()
        {
            for (int i = 0; i < loops.Length; i++)
            {
                loops[i] = NewSource();
                loops[i].loop = true;
                loops[i].volume = 0f;
            }
            shots = NewSource();
        }

        AudioSource NewSource()
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;        // 음악: 어디서나 같은 크기
            s.priority = 0;             // 다른 소리가 많아도 끊기지 않게
            return s;
        }

        // ------------------------------------------------------------------ 파일 찾기
        static AudioClip Load(string name)
        {
            AudioClip clip;
            if (cache.TryGetValue(name, out clip)) return clip;
            clip = Resources.Load<AudioClip>(Folder + name);
            cache[name] = clip;         // 없는 것도 기억해서 매번 찾지 않는다
            return clip;
        }

        static string GroupOf(string kind) { return kind == "bunny" || kind == "turtle" ? "mascot" : ""; }

        /// <summary>type = "chase" 또는 "encounter". 괴물 이름 → 묶음 이름 → 공통 순서로 찾는다.</summary>
        public static AudioClip Pick(string type, string kind)
        {
            AudioClip clip = string.IsNullOrEmpty(kind) ? null : Load(type + "_" + kind);
            string group = GroupOf(kind);
            if (clip == null && group.Length > 0) clip = Load(type + "_" + group);
            if (clip == null) clip = Load(type);
            return clip;
        }

        static string KindOf(Component monster)
        {
            if (monster.GetComponent<AjummaSampler>() != null) return "ajumma";
            if (monster is MannequinMonster) return "mannequin";
            string n = monster.name.ToLowerInvariant();
            if (n.Contains("ajumma")) return "ajumma";
            if (n.Contains("turtle")) return "turtle";
            if (n.Contains("bunny") || n.Contains("twin")) return "bunny";
            return "";
        }

        /// <summary>추격 BGM 이 얼마나 올라와 있는지 0~1 (배경 BGM 이 그만큼 비켜 준다).</summary>
        public static float ChaseLevel
        {
            get
            {
                if (instance == null || instance.chaseVolume <= 0f) return 0f;
                float v = 0f;
                foreach (AudioSource s in instance.loops) if (s != null && s.isPlaying) v = Mathf.Max(v, s.volume);
                return Mathf.Clamp01(v / instance.chaseVolume);
            }
        }

        public static void PlayEncounter(string kind)
        {
            if (instance == null) return;
            AudioClip clip = Pick("encounter", kind);
            if (clip != null) instance.shots.PlayOneShot(clip, instance.encounterVolume);
        }

        // ------------------------------------------------------------------ 매 프레임
        void Update()
        {
            float now = Time.unscaledTime;
            if (now >= nextScan)
            {
                nextScan = now + 1f;
                monsters = FindObjectsByType<BunnyMonster>();
                ajummas = FindObjectsByType<AjummaSampler>();
                threats = FindObjectsByType<MarketThreat>();
                mannequins = FindObjectsByType<MannequinMonster>();
            }

            MarketGame game = MarketGame.Instance;
            bool over = CaughtCutscene.Playing || (game != null && (game.finished || game.failed));

            if (!over)
            {
                foreach (BunnyMonster m in monsters)
                    if (m != null && m.isActiveAndEnabled && m.IsChasing) Chasing(m, now);
                foreach (AjummaSampler a in ajummas)
                    if (a != null && a.isActiveAndEnabled && a.CurrentPhase == AjummaSampler.Phase.Transforming) Chasing(a, now);
                foreach (MarketThreat t in threats)
                    if (t != null && t.isActiveAndEnabled && t.IsChasing) Chasing(t, now);
                foreach (MannequinMonster q in mannequins)
                    if (q != null && q.isActiveAndEnabled && q.IsChasing) Chasing(q, now);
            }

            else lastChaseTime = -999f;             // 다시 시작했을 때 지난 추격의 BGM 이 이어지지 않게

            bool wanted = !over && now - lastChaseTime < holdAfterChase;
            AudioClip clip = wanted ? Pick("chase", currentKind) : null;

            // 다른 곡으로 바뀌면 (토끼에게 쫓기다 아줌마에게 쫓기기 시작) 다른 소스로 넘어간다
            if (clip != null && loops[active].clip != clip)
            {
                if (loops[active].isPlaying) active = 1 - active;
                loops[active].clip = clip;
                loops[active].volume = 0f;
                loops[active].Play();
            }
            else if (clip != null && !loops[active].isPlaying) loops[active].Play();

            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < loops.Length; i++)
            {
                AudioSource s = loops[i];
                bool on = i == active && clip != null;
                float seconds = on ? fadeIn : (over ? 0.5f : fadeOut);
                s.volume = Mathf.MoveTowards(s.volume, on ? chaseVolume : 0f, chaseVolume * dt / Mathf.Max(0.01f, seconds));
                if (!on && s.isPlaying && s.volume <= 0.0001f) s.Stop();
            }
        }

        void Chasing(Component monster, float now)
        {
            EntityId id = monster.gameObject.GetEntityId();
            float last;
            bool fresh = !lastSeenChasing.TryGetValue(id, out last) || now - last > encounterCooldown;
            lastSeenChasing[id] = now;
            string kind = KindOf(monster);
            if (fresh)
            {
                AudioClip clip = Pick("encounter", kind);
                if (clip != null) shots.PlayOneShot(clip, encounterVolume);
                currentKind = kind;                 // 방금 발견한 괴물의 곡으로
            }
            else if (now - lastChaseTime >= holdAfterChase) currentKind = kind;
            lastChaseTime = now;
        }
    }
}
