// ParkBgm.cs - 퓨즈를 다 모아 놀이기구가 켜지면 나오는 퍼레이드 BGM (뒤틀린 회전목마 왈츠 + 악대). LotteWorldSfx.cs 가 롯데월드 씬에 자동으로 만듦.
//
// 흐름: 퓨즈를 필요한 수만큼 모으면(MarketGame.FuseCollected) 또는 놀이기구가 켜지면(RideDirector.Activated, 테스트 F7)
//       startDelay 뒤에 시작해서 끊김 없이 반복. 그 전에는 조용하다. 다른 음악이 나오면 스스로 비켜 준다.
//   - 괴물에게 쫓기는 동안 (MonsterMusic 의 추격 BGM) → chaseVolume 까지 줄어듦 (기본 0 = 완전히 비켜 줌)
//   - 공원 스피커 테마송 (ParkTheme.PlayNow 로 직접 틀었을 때) → themeVolume 까지 줄어듦
//   - 잡힘 컷신 · 게임 종료                          → 꺼짐
// 예전에는 이 순간에 망가진 테마송(ParkTheme)이 자동으로 나왔는데, 지금은 이 BGM 이 대신한다 (ParkTheme.autoPlay 를 켜면 예전처럼).
// 소리 파일: Resources/LotteWorldSfx/park_bgm_waltz.ogg (116초). Tools/MakeParkWaltzBgm.py 로 다시 만듦.
// 끄기: ParkBgm.Enabled = false.   크기: 인스펙터 volume 또는 ParkBgm.SetVolume(0.3f).   직접 시작/정지: ParkBgm.PlayNow() / ParkBgm.StopAll()
using LotteWorld.Rides;
using OutOfService;
using UnityEngine;

namespace LotteWorld.Sound
{
    public class ParkBgm : MonoBehaviour
    {
        public static bool Enabled = true;

        [Range(0, 1)] public float volume = 0.55f;
        [Tooltip("공원 스피커 테마송(ParkTheme)이 나오는 동안의 크기")] [Range(0, 1)] public float themeVolume = 0.1f;
        [Tooltip("추격 BGM 이 나오는 동안의 크기 (0 = 완전히 비켜 줌)")] [Range(0, 1)] public float chaseVolume = 0f;
        [Tooltip("퓨즈를 다 모으고 BGM 이 나오기까지 (초). 놀이기구가 덜컥 켜지는 소리 뒤에 나오게")] public float startDelay = 2.5f;
        [Tooltip("처음 올라오는 시간 (초)")] public float fadeInSeconds = 1.2f;
        [Tooltip("비켜 주고 돌아오는 시간 (초)")] public float fadeSeconds = 2.5f;
        [Tooltip("켜지면 퓨즈를 기다리지 않고 씬이 열리자마자 시작")] public bool playFromStart = false;

        static ParkBgm instance;
        AudioSource src;
        float startAt = -1f;            // < 0 = 아직 시작 신호가 없음

        void Awake()
        {
            instance = this;
            src = gameObject.AddComponent<AudioSource>();
            src.clip = LotteWorldSfx.Clip("park_bgm_waltz");
            src.playOnAwake = false; src.loop = true;
            src.spatialBlend = 0f;                     // 공원 전체에 울리는 음악: 어디서나 같은 크기
            src.priority = 8;
            src.volume = 0f;
        }

        void OnEnable() { MarketGame.FuseCollected += OnFuse; RideDirector.Activated += Begin; }
        void OnDisable() { MarketGame.FuseCollected -= OnFuse; RideDirector.Activated -= Begin; }
        void Start() { if (RideDirector.Active || playFromStart) Begin(); }     // 이미 켜진 상태로 씬이 열린 경우 (체크포인트)

        void OnFuse(int have, int need) { if (have >= need) Begin(); }

        void Begin() { if (startAt < 0f) startAt = Time.unscaledTime + startDelay; }

        void Update()
        {
            if (!src.clip || startAt < 0f) return;
            float target = Enabled ? volume : 0f;
            target = Mathf.Lerp(target, Mathf.Min(target, chaseVolume), MonsterMusic.ChaseLevel);
            if (ParkTheme.IsPlaying) target = Mathf.Min(target, themeVolume);
            MarketGame game = MarketGame.Instance;
            if (CaughtCutscene.Playing || (game != null && (game.finished || game.failed))) target = 0f;

            bool first = !src.isPlaying;
            if (first)
            {
                if (target <= 0f || Time.unscaledTime < startAt) return;
                src.time = 0f;                         // 오르골이 태엽 감기듯 시작하는 곡 첫머리부터
                src.Play();
            }
            float seconds = src.volume < target && src.time < fadeInSeconds + 0.5f ? fadeInSeconds : fadeSeconds;
            src.volume = Mathf.MoveTowards(src.volume, target, Mathf.Max(0.05f, volume) * Time.unscaledDeltaTime / Mathf.Max(0.05f, seconds));
        }

        public static void SetVolume(float v) { if (instance) instance.volume = Mathf.Clamp01(v); }

        public static void PlayNow() { if (instance) instance.startAt = Time.unscaledTime; }

        public static void StopAll()
        {
            if (!instance) return;
            instance.src.Stop();
            instance.src.volume = 0f;
            instance.startAt = -1f;
        }
    }
}
