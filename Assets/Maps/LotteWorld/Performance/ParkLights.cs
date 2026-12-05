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

        [Header("전원이 들어오면 더 밝게 (야간 개장 느낌)")]
        [Tooltip("전원이 들어온 뒤 등 세기 배율 (1 = 그대로)")] public float poweredIntensity = 1f;
        [Tooltip("전원이 들어온 뒤 빛이 닿는 거리 배율 (1 = 그대로)")] public float poweredRange = 1.5f;
        [Tooltip("더 밝아지는 데 걸리는 시간(초)")] public float boostSeconds = 3f;
        [Tooltip("꺼져 있던 등이 켜질 때 전구도 빛나게 함")] public bool lightBulbs = true;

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
            public float boost;
            public bool startsOff, bulbLit;
        }

        // 전구·등갓 재질 (이름에 이 낱말이 들어간 것). 밤 설정(LotteWorldNight)이 꺼 둔 것과 같은 목록
        static readonly string[] BulbMatKeys = { "GlobeOn", "GlobeOff", "BulbOn", "BulbOff", "LampGlow", "LampOn", "LightW", "LightR" };
        static readonly Color BulbEmission = new Color(4f, 3.2f, 1.8f);
        static readonly Color BulbColor = new Color(1f, 0.82f, 0.55f);
        MaterialPropertyBlock block;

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

        void Awake()
        {
            Instance = this;
            // 천장 조명·주변광까지 밝아지는 연출은 ParkPowerOn 이 맡는다
            if (FindAnyObjectByType<ParkPowerOn>(FindObjectsInactive.Include) == null) gameObject.AddComponent<ParkPowerOn>();
        }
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
                if (l.GetComponentInParent<ParkPowerOn>(true) != null) continue;           // 전원이 들어올 때 새로 다는 천장 등 (ParkPowerOn 이 관리)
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

                // 전원이 들어온 뒤에는 자기 차례부터 더 밝고 멀리 비춘다
                float wantBoost = powerOnWithRides && activatedAt >= 0f && t - activatedAt >= e.delay ? 1f : 0f;
                if (e.boost != wantBoost) e.boost = Mathf.MoveTowards(e.boost, wantBoost, dt / Mathf.Max(0.05f, boostSeconds));
                float range = e.range * Mathf.Lerp(1f, poweredRange, e.boost);
                if (!Mathf.Approximately(e.light.range, range)) e.light.range = range;
                if (lightBulbs && e.startsOff && e.bulbLit != (e.power >= 1f)) { e.bulbLit = e.power >= 1f; SetBulb(e.light, e.bulbLit); }

                // 거리: 빛이 닿는 범위 끝에서 카메라까지
                if (cullByDistance && hasCam)
                {
                    float d = Vector3.Distance(cp, e.pos) - range;
                    k *= 1f - Mathf.Clamp01((d - fadeStart) / span);
                }
                bool visible = k > 0.01f;
                k *= Mathf.Lerp(1f, poweredIntensity, e.boost);

                bool on = visible;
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

        // 등 옆의 전구·등갓을 빛나게 / 꺼지게 (밤 설정이 편집 때 하던 것과 같은 방식)
        void SetBulb(Light light, bool on)
        {
            if (block == null) block = new MaterialPropertyBlock();
            Transform root = light.transform.parent != null ? light.transform.parent : light.transform;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                bool hit = false;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    for (int i = 0; i < BulbMatKeys.Length && !hit; i++)
                        hit = m.name.IndexOf(BulbMatKeys[i], System.StringComparison.OrdinalIgnoreCase) >= 0;
                    if (hit) break;
                }
                if (!hit) continue;
                // 등들이 한 부모 아래 모여 있어도 이 등 바로 옆의 전구만 켠다
                if ((r.bounds.center - light.transform.position).sqrMagnitude > 9f) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_EmissionColor", on ? BulbEmission : Color.black);
                if (on) block.SetColor("_BaseColor", BulbColor);
                r.SetPropertyBlock(block);
            }
        }
    }
}
