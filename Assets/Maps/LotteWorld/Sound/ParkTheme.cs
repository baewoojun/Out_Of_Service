// ParkTheme.cs - 망가진 롯데월드 테마송을 공원 스피커로 트는 관리자. LotteWorldSfx.cs 가 롯데월드 씬에 자동으로 만듦.
//
// 흐름: 놀이기구가 켜지면(RideDirector.ActivateAll, 테스트 F7) firstDelay 뒤에 한 번 크게 틀고,
//       그 뒤로는 끝날 때마다 gapMin~gapMax 초 쉬었다가 조금 작게 다시 틂.
// 2026-12-06: 놀이기구가 켜질 때는 퍼레이드 BGM(ParkBgm)이 대신 나온다. 그래서 자동 재생은 꺼 둠 (autoPlay = false).
//             예전처럼 자동으로 틀려면 인스펙터 autoPlay 를 켜거나 씬이 열리기 전에 ParkTheme.AutoPlayDefault = true.
//             PlayNow() 로 직접 트는 것은 그대로 되고, 그동안 퍼레이드 BGM 은 작아진다.
// 팀원이 원하는 순간에 틀고 싶으면:  LotteWorld.Sound.ParkTheme.PlayNow();   그만:  ParkTheme.StopAll();
// 버전: 인스펙터 version (플레이 중에도 바꾸면 바로 바뀜) 또는 코드  ParkTheme.SetVersion(ParkTheme.Version.V1);
// 소리 파일: Resources/LotteWorldSfx/park_theme_creepy.wav (V1), park_theme_creepy_v2.wav (V2), park_theme_creepy_v3.wav (V3), park_theme_creepy_v4.wav (V4)
//            Tools/MakeCreepyTheme.py --preset v1|v2|v3|v4 로 다시 만듦
using LotteWorld.Rides;
using UnityEngine;

namespace LotteWorld.Sound
{
    public class ParkTheme : MonoBehaviour
    {
        public enum Version { V1 = 1, V2 = 2, V3 = 3, V4 = 4 }
        [Tooltip("V1 = 낡은 스피커 (97초) / V2 = 더 무서운 판: 판 튐·구멍·심장 박동·마지막 메아리 (143초) / V3 = V2 를 남자 목소리처럼 (143초) / V4 = 더 낮고 더 늘어진 남자 목소리, 30~41초 뭉개짐 길게 (157초)")]
        public Version version = Version.V4;
        /// <summary>씬이 열리기 전에 바꾸면 그 버전으로 시작 (기본 V4)</summary>
        public static Version DefaultVersion = Version.V4;
        [Tooltip("놀이기구가 켜지고 노래가 나오기까지 (초). 덜컥 소리 뒤에 나오게")] public float firstDelay = 2.5f;
        [Range(0, 1)] public float firstVolume = 0.75f;
        [Range(0, 1)] public float repeatVolume = 0.45f;
        public float gapMin = 25f, gapMax = 45f;
        [Tooltip("켜지면 놀이기구를 기다리지 않고 바로 반복 재생")] public bool playWithoutRides = false;
        [Tooltip("놀이기구가 켜질 때 자동으로 재생. 꺼져 있으면 PlayNow() 로 직접 틀 때만 나온다 (그 순간의 음악은 ParkBgm 이 맡음)")] public bool autoPlay = false;
        /// <summary>씬이 열리기 전에 바꾸면 그 값으로 시작 (기본 false)</summary>
        public static bool AutoPlayDefault = false;

        static ParkTheme instance;
        AudioSource src;
        float nextPlay = -1f;
        bool firstDone;

        void Awake()
        {
            instance = this;
            src = gameObject.AddComponent<AudioSource>();
            version = DefaultVersion;
            autoPlay = AutoPlayDefault;
            src.clip = ClipFor(version);
            src.playOnAwake = false; src.loop = false;
            src.spatialBlend = 0f;                     // 공원 전체 스피커: 어디서나 같은 크기
            src.priority = 0;                          // 다른 소리가 많아도 끊기지 않게
        }

        void OnEnable() { RideDirector.Activated += OnRides; }
        void OnDisable() { RideDirector.Activated -= OnRides; }
        void Start() { if (RideDirector.Active || playWithoutRides) OnRides(); }

        void OnRides() { if ((autoPlay || playWithoutRides) && nextPlay < 0f) nextPlay = Time.time + firstDelay; }

        static AudioClip ClipFor(Version v) { return LotteWorldSfx.Clip(v == Version.V1 ? "park_theme_creepy" : v == Version.V2 ? "park_theme_creepy_v2" : v == Version.V3 ? "park_theme_creepy_v3" : "park_theme_creepy_v4"); }

        /// <summary>재생 중이면 처음부터 새 버전으로 다시 틂</summary>
        public static void SetVersion(Version v)
        {
            DefaultVersion = v;
            if (!instance) return;
            instance.version = v;
            bool was = instance.src.isPlaying;
            instance.src.Stop();
            instance.src.clip = ClipFor(v);
            if (was) instance.src.Play();
        }

        void OnValidate() { if (Application.isPlaying && src && src.clip != ClipFor(version)) SetVersion(version); }

        void Update()
        {
            if (nextPlay < 0f || src.isPlaying || Time.time < nextPlay || !src.clip) return;
            src.volume = firstDone ? repeatVolume : firstVolume;
            src.Play();
            firstDone = true;
            nextPlay = Time.time + src.clip.length + Random.Range(gapMin, gapMax);
        }

        /// <summary>지금 테마송이 나오는 중인지 (배경 BGM 이 비켜 줄 때 봄)</summary>
        public static bool IsPlaying { get { return instance && instance.src && instance.src.isPlaying; } }

        public static void PlayNow()
        {
            if (!instance) return;
            instance.src.Stop();
            instance.nextPlay = Time.time;
        }

        public static void StopAll()
        {
            if (!instance) return;
            instance.src.Stop();
            instance.nextPlay = -1f;
        }
    }
}
