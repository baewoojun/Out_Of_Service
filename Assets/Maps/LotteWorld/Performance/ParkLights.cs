// ParkLights.cs - 롯데월드 맵의 등(점광원·스포트) 관리 (런타임). 두 가지 일을 한다.
//
// 1) 퓨즈를 다 모으면 불 켜기
//    씬에서 Light 컴포넌트가 꺼져 있는 등(= 전원이 나간 등)을, 놀이기구가 켜질 때(RideDirector.ActivateAll) 같이 켠다.
//    등마다 조금씩 엇갈려서, 깜빡거리다가 켜진다. (오브젝트째 꺼 둔 등은 건드리지 않는다)
//
// 2) 멀리 있는 등 끄기 (최적화)
//    카메라에서 fadeStart 보다 멀어지면 서서히 어두워지고 offDistance 에서 완전히 꺼진다. 가까워지면 다시 켜진다.
//    서서히 바뀌어서 켜지고 꺼지는 순간이 눈에 띄지 않는다. (화면 밖의 등은 URP 가 원래 계산에서 뺀다)
//
// Map3_LotteWorld 씬(LotteWorld_Baked 가 있는 씬)이 열리면 자동으로 생긴다. 값을 바꾸고 싶으면 씬에 빈 오브젝트를 만들어 이 컴포넌트를 붙이면 된다.
using System.Collections.Generic;
using LotteWorld.Props;
using LotteWorld.Rides;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LotteWorld.Performance
{
    [DisallowMultipleComponent]
    public class ParkLights : MonoBehaviour
    {
        [Header("퓨즈를 다 모으면 불 켜기")]
        [Tooltip("꺼져 있던 등을 놀이기구가 켜질 때 같이 켬")] public bool powerOnWithRides = true;
        [Tooltip("등마다 켜지는 시간 차 최대(초)")] public float maxStagger = 5f;
        [Tooltip("깜빡거리다 다 켜질 때까지(초)")] public float warmUp = 1.5f;

        [Header("멀리 있는 등 끄기 (최적화)")]
        public bool cullByDistance = true;
        [Tooltip("이 거리(m)부터 어두워지기 시작 (등의 빛이 닿는 범위 끝에서 잰 거리)")] public float fadeStart = 55f;
        [Tooltip("이 거리(m)에서 완전히 꺼짐")] public float offDistance = 75f;

        public static ParkLights Instance { get; private set; }
        /// <summary>관리하는 등 / 지금 켜져 있는 등 / 처음에 전원이 나가 있던 등 (확인용)</summary>
        public int Total { get; private set; }
        public int Lit { get; private set; }
        public int PowerOffAtStart { get; private set; }

        class Entry
        {
            public Light light; public LightFlicker flicker;
            public Vector3 pos; public float range, baseIntensity, delay, power, noise, lastK = -1f;
            public bool startsOff;
        }

        readonly List<Entry> entries = new List<Entry>();
        Camera cam;
        float activatedAt = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; }

        // 게임을 이 씬에서 시작하든, 다른 맵에서 넘어오든 생기게
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= OnSceneLoaded; SceneManager.sceneLoaded += OnSceneLoaded; }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Instance != null) { Instance.Collect(); return; }   // 매직아일랜드처럼 나중에 덧붙여 열리는 씬의 등도 챙김
            if (!scene.IsValid()) return;
            bool lotteWorld = false, placed = false;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "LotteWorld_Baked") lotteWorld = true;
                if (root.GetComponentInChildren<ParkLights>(true) != null) placed = true;
            }
            if (!lotteWorld || placed) return;
            var go = new GameObject("LotteWorld_ParkLights (자동)");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<ParkLights>();
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        readonly HashSet<Light> known = new HashSet<Light>();
        readonly System.Random rng = new System.Random(1120);
        bool started;

        void Start() { started = true; Collect(); }

        // 열려 있는 모든 씬의 등을 모은다 (이미 모은 등은 건너뜀)
        void Collect()
        {
            if (!started) return;
            int before = entries.Count, offBefore = PowerOffAtStart;
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (l.type != LightType.Point && l.type != LightType.Spot) continue;
                if (!known.Add(l)) continue;
                if (l.GetComponentInParent<CharacterController>(true) != null) continue;   // 플레이어 손전등
                if (l.GetComponentInParent<Camera>(true) != null) continue;                // 카메라에 붙은 등
                var e = new Entry
                {
                    light = l, flicker = l.GetComponent<LightFlicker>(),
                    pos = l.transform.position, range = l.range, baseIntensity = l.intensity,
                    startsOff = !l.enabled,
                    delay = (float)rng.NextDouble() * Mathf.Max(0f, maxStagger),
                    noise = (float)rng.NextDouble() * 100f,
                };
                e.power = e.startsOff ? 0f : 1f;
                if (e.startsOff) PowerOffAtStart++;
                entries.Add(e);
            }
            Total = entries.Count;
            if (Total > before)
                Debug.Log(string.Format("[ParkLights] 등 {0}개 추가 (전체 {1}개), 그중 전원이 나간 등 {2}개 추가 (퓨즈를 다 모으면 켜짐)", Total - before, Total, PowerOffAtStart - offBefore));
        }

        void Update()
        {
            bool ridesOn = RideDirector.Active;
            if (ridesOn && activatedAt < 0f) activatedAt = Time.time;
            if (!ridesOn) activatedAt = -1f;   // Shift+F8 되돌리기: 다시 꺼짐

            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            bool hasCam = cam != null;
            Vector3 cp = hasCam ? cam.transform.position : Vector3.zero;
            float dt = Time.deltaTime, t = Time.time;
            float span = Mathf.Max(0.01f, offDistance - fadeStart);
            int lit = 0;

            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e.light == null) continue;

                // 전원: 처음부터 켜진 등은 1, 꺼져 있던 등은 놀이기구가 켜진 뒤 자기 차례에 0 → 1
                float want = 1f;
                if (e.startsOff) want = powerOnWithRides && activatedAt >= 0f && t - activatedAt >= e.delay ? 1f : 0f;
                if (e.power != want) e.power = Mathf.MoveTowards(e.power, want, dt / Mathf.Max(0.05f, warmUp));
                float k = e.power;
                // 켜지는 동안 깜빡임 (오래된 형광등처럼)
                if (k > 0f && k < 1f) k *= Mathf.PerlinNoise(t * 14f, e.noise) > 0.45f ? 1f : 0.12f;

                // 거리: 빛이 닿는 범위 끝에서 카메라까지
                if (cullByDistance && hasCam)
                {
                    float d = Vector3.Distance(cp, e.pos) - e.range;
                    k *= 1f - Mathf.Clamp01((d - fadeStart) / span);
                }

                bool on = k > 0.01f;
                if (e.light.enabled != on) e.light.enabled = on;
                if (e.flicker != null)
                {
                    if (e.flicker.enabled != on) e.flicker.enabled = on;
                    e.flicker.distanceFade = k;                     // 깜빡이는 등은 자기 스크립트가 밝기를 정하므로 배율만 넘김
                }
                else if (on && !Mathf.Approximately(k, e.lastK)) e.light.intensity = e.baseIntensity * k;
                e.lastK = k;
                if (on) lit++;
            }
            Lit = lit;
        }
    }
}
