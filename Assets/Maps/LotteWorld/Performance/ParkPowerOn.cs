// ParkPowerOn.cs - 퓨즈를 다 모아 전원이 돌아오면 공원 전체가 환해지는 연출 (런타임, '야간 개장' 느낌)
//
// 낮이 되는 게 아니라 조명으로 밝아진다. 하늘·달빛은 그대로 두고 아래 네 가지만 바꾼다.
//   1) 천장 조명 패널(재질 이름에 CeilLight)을 환하게 켠다
//   2) 천장 아래에 아래로 비추는 등을 새로 달아 바닥·건물을 비춘다 (씬에 저장되지 않음)
//   3) 주변광을 따뜻한 색으로 올리고 안개를 걷는다
//   4) 화면 보정을 푼다. 밤 화면은 볼륨(LW_ParkD 등)이 노출을 낮추고 대비를 높이고 채도를 빼 두어서,
//      이걸 그대로 두면 등을 켜도 어둡다. 우선순위가 높은 볼륨을 하나 만들어 켜진 정도만큼 덮는다 (기존 볼륨·프로필은 안 건드림)
// 가로등·전구가 더 밝아지는 것은 ParkLights 가 한다 (poweredIntensity / poweredRange).
//
// 놀이기구가 켜질 때(RideDirector.Active) 같이 시작하고, Shift+F7 로 되돌리면 다시 어두워진다.
// ParkLights 가 생길 때 같이 붙는다. 값을 바꾸고 싶으면 씬의 ParkLights 오브젝트에 이 컴포넌트를 직접 붙이고 고치면 된다.
using System.Collections.Generic;
using LotteWorld.Rides;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LotteWorld.Performance
{
    [DisallowMultipleComponent]
    public class ParkPowerOn : MonoBehaviour
    {
        [Header("켜지는 속도")]
        [Tooltip("다 밝아질 때까지(초)")] public float rampSeconds = 6f;
        [Tooltip("처음에 깜빡거리는 시간(초)")] public float flickerSeconds = 1.6f;

        [Header("주변광·안개 (다 켜졌을 때)")]
        public Color ambientSky = new Color(0.60f, 0.52f, 0.42f);
        public Color ambientEquator = new Color(0.50f, 0.43f, 0.34f);
        public Color ambientGround = new Color(0.24f, 0.20f, 0.15f);
        [Tooltip("안개 짙기 배율 (1 = 그대로)")] public float fogDensityScale = 0.3f;
        public Color fogColor = new Color(0.09f, 0.075f, 0.055f);

        [Header("화면 보정 (다 켜졌을 때. 밤 화면은 노출 -1, 대비 +35, 채도 -70)")]
        [Tooltip("화면 노출 (EV)")] public float poweredExposure = 1f;
        [Tooltip("대비")] public float poweredContrast = 10f;
        [Tooltip("채도")] public float poweredSaturation = -15f;
        [Tooltip("화면 가장자리 어둡기")] public float poweredVignette = 0.25f;
        [Tooltip("다 켜졌을 때 손전등 밝기 배율. 노출이 밤(-1)에서 +1 로 4배 올라가므로 그만큼 줄이지 않으면 비춘 곳이 하얗게 탄다")]
        [Range(0.02f, 1f)] public float poweredFlashlight = 0.15f;

        [Header("천장")]
        [Tooltip("천장 조명 패널이 내는 빛")] public Color ceilingEmission = new Color(5f, 4.4f, 3.6f);
        [Tooltip("천장 등 색")] public Color ceilingLightColor = new Color(1f, 0.9f, 0.74f);
        [Tooltip("천장 등 사이 간격(m)")] public float ceilingLightSpacing = 24f;
        [Tooltip("천장 등 최대 개수 (넘으면 간격을 넓힘)")] public int maxCeilingLights = 36;
        [Tooltip("바닥에 닿는 밝기. 등 세기는 천장 높이에 맞춰 자동으로 정해짐")] public float floorBrightness = 1.5f;
        [Tooltip("패널에서 이만큼 아래에 등을 닮(m)")] public float ceilingLightDrop = 1.2f;

        /// <summary>새로 단 천장 등 개수 (확인용)</summary>
        public int CeilingLights { get { return ceilLights.Count; } }
        /// <summary>지금 밝기 0~1 (확인용)</summary>
        public float Level { get; private set; }

        class PanelSwap { public Renderer renderer; public Material[] original, lit; }

        readonly List<PanelSwap> panels = new List<PanelSwap>();
        readonly List<Light> ceilLights = new List<Light>();
        readonly List<float> ceilIntensity = new List<float>();
        readonly List<float> ceilDelay = new List<float>();
        readonly HashSet<Renderer> seenPanels = new HashSet<Renderer>();
        Material litPanel;
        Color panelBaseEmission;
        Transform lightRoot;

        bool captured, panelsSwapped;
        Color nightSky, nightEquator, nightGround, nightFlat, nightFogColor;
        float nightFogDensity, nightAmbientIntensity;
        AmbientMode nightMode;
        Volume powerVolume;
        ColorAdjustments grade;
        Vignette vignette;

        float progress, lastShown = -1f;

        void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
        void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
        void OnSceneLoaded(Scene s, LoadSceneMode m) { CollectCeiling(); }   // 나중에 덧붙여 열리는 씬의 천장도 챙김

        void Start()
        {
            lightRoot = new GameObject("천장 등 (전원이 들어오면 켜짐)").transform;
            lightRoot.SetParent(transform, false);
            CollectCeiling();
        }

        void OnDestroy()
        {
            Apply(0f);
            if (litPanel != null) Destroy(litPanel);
            if (powerVolume != null && powerVolume.profile != null) Destroy(powerVolume.profile);
        }

        void Update()
        {
            float want = RideDirector.Active ? 1f : 0f;
            if (progress != want) progress = Mathf.MoveTowards(progress, want, Time.deltaTime / Mathf.Max(0.1f, rampSeconds));

            // 처음에는 오래된 전등처럼 몇 번 깜빡이다가, 그 뒤로 부드럽게 끝까지 밝아진다.
            float shown = Mathf.SmoothStep(0f, 1f, progress);
            if (want > 0f && progress < 1f)
            {
                float t = progress * rampSeconds;
                if (t < flickerSeconds) shown = Mathf.PerlinNoise(Time.time * 16f, 3.7f) > 0.5f ? 0.22f * (t / Mathf.Max(0.01f, flickerSeconds)) + 0.05f : 0f;
            }
            if (!Mathf.Approximately(shown, lastShown)) Apply(shown);
        }

        void Apply(float k)
        {
            lastShown = k;
            Level = k;
            OutOfService.Flashlight.SceneDim = Mathf.Lerp(1f, poweredFlashlight, k);
            if (k > 0f && !captured) Capture();
            if (!captured) return;

            // 주변광·안개
            switch (nightMode)
            {
                case AmbientMode.Trilight:
                    RenderSettings.ambientSkyColor = Color.Lerp(nightSky, ambientSky, k);
                    RenderSettings.ambientEquatorColor = Color.Lerp(nightEquator, ambientEquator, k);
                    RenderSettings.ambientGroundColor = Color.Lerp(nightGround, ambientGround, k);
                    break;
                case AmbientMode.Flat:
                    RenderSettings.ambientLight = Color.Lerp(nightFlat, ambientEquator, k);
                    break;
                default:
                    RenderSettings.ambientIntensity = Mathf.Lerp(nightAmbientIntensity, nightAmbientIntensity * 4f, k);
                    break;
            }
            RenderSettings.fogDensity = Mathf.Lerp(nightFogDensity, nightFogDensity * fogDensityScale, k);
            RenderSettings.fogColor = Color.Lerp(nightFogColor, fogColor, k);

            // 화면 보정: 볼륨 세기(weight)가 곧 켜진 정도라서, 밤 화면에서 아래 값으로 부드럽게 넘어간다
            if (powerVolume != null)
            {
                grade.postExposure.value = poweredExposure;
                grade.contrast.value = poweredContrast;
                grade.saturation.value = poweredSaturation;
                vignette.intensity.value = poweredVignette;
                powerVolume.weight = k;
                if (powerVolume.enabled != (k > 0f)) powerVolume.enabled = k > 0f;
            }

            // 천장 패널
            if (litPanel != null)
            {
                bool swap = k > 0f;
                if (swap != panelsSwapped)
                {
                    panelsSwapped = swap;
                    foreach (var p in panels)
                        if (p.renderer != null) p.renderer.sharedMaterials = swap ? p.lit : p.original;
                }
                litPanel.SetColor("_EmissionColor", Color.Lerp(panelBaseEmission, ceilingEmission, k));
            }

            // 천장 등: 가운데부터 바깥으로 조금씩 늦게 켜진다
            for (int i = 0; i < ceilLights.Count; i++)
            {
                var l = ceilLights[i];
                if (l == null) continue;
                float own = Mathf.Clamp01((k - ceilDelay[i]) / Mathf.Max(0.01f, 1f - ceilDelay[i]));
                bool on = own > 0.01f;
                if (l.enabled != on) l.enabled = on;
                if (on) l.intensity = ceilIntensity[i] * own;
            }
        }

        // 밤 상태 값을 기억해 둔다 (되돌릴 때 씀)
        void Capture()
        {
            captured = true;
            nightMode = RenderSettings.ambientMode;
            nightSky = RenderSettings.ambientSkyColor;
            nightEquator = RenderSettings.ambientEquatorColor;
            nightGround = RenderSettings.ambientGroundColor;
            nightFlat = RenderSettings.ambientLight;
            nightAmbientIntensity = RenderSettings.ambientIntensity;
            nightFogColor = RenderSettings.fogColor;
            nightFogDensity = RenderSettings.fogDensity;

            var go = new GameObject("LW_PowerOnVolume (전원이 들어오면 켜짐)");
            go.transform.SetParent(transform, false);
            powerVolume = go.AddComponent<Volume>();
            powerVolume.isGlobal = true;
            powerVolume.priority = 1000f;   // 밤 볼륨들보다 위
            powerVolume.weight = 0f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            grade = profile.Add<ColorAdjustments>(false);
            grade.postExposure.Override(poweredExposure);
            grade.contrast.Override(poweredContrast);
            grade.saturation.Override(poweredSaturation);
            vignette = profile.Add<Vignette>(false);
            vignette.intensity.Override(poweredVignette);
            powerVolume.profile = profile;
        }

        // 천장 조명 패널을 찾아 켜진 재질을 준비하고, 그 아래에 등을 단다.
        void CollectCeiling()
        {
            if (lightRoot == null) return;
            var points = new List<Vector3>();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (seenPanels.Contains(r)) continue;
                var mats = r.sharedMaterials;
                int slot = -1;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i] != litPanel && mats[i].name.IndexOf("CeilLight", System.StringComparison.OrdinalIgnoreCase) >= 0) { slot = i; break; }
                if (slot < 0) continue;
                seenPanels.Add(r);

                if (litPanel == null)
                {
                    litPanel = new Material(mats[slot]) { name = "LW_Shell_CeilLight (전원 켜짐)" };
                    litPanel.EnableKeyword("_EMISSION");
                    litPanel.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    panelBaseEmission = mats[slot].HasProperty("_EmissionColor") && mats[slot].IsKeywordEnabled("_EMISSION") ? mats[slot].GetColor("_EmissionColor") : Color.black;
                    litPanel.SetColor("_EmissionColor", panelBaseEmission);
                }
                var lit = (Material[])mats.Clone();
                for (int i = 0; i < lit.Length; i++)
                    if (lit[i] != null && lit[i].name.IndexOf("CeilLight", System.StringComparison.OrdinalIgnoreCase) >= 0) lit[i] = litPanel;
                panels.Add(new PanelSwap { renderer = r, original = mats, lit = lit });
                if (panelsSwapped) r.sharedMaterials = lit;

                AddPanelPoints(r, mats, points);
            }
            if (points.Count > 0) PlaceLights(points);
        }

        // 패널이 실제로 있는 자리(메시의 꼭짓점)를 모은다. 메시를 읽을 수 없으면 렌더러 범위를 격자로 채운다.
        void AddPanelPoints(MeshRenderer r, Material[] mats, List<Vector3> points)
        {
            var filter = r.GetComponent<MeshFilter>();
            var mesh = filter != null ? filter.sharedMesh : null;
            if (mesh != null && mesh.isReadable)
            {
                var verts = mesh.vertices;
                var tris = new List<int>();
                var used = new HashSet<int>();
                for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
                {
                    if (mats[s] == null || mats[s].name.IndexOf("CeilLight", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                    mesh.GetTriangles(tris, s);
                    foreach (int i in tris) if (used.Add(i)) points.Add(r.transform.TransformPoint(verts[i]));
                }
                return;
            }
            var b = r.bounds;
            float y = b.size.y < 8f ? b.min.y : b.center.y;
            float step = Mathf.Max(4f, ceilingLightSpacing * 0.5f);
            for (float x = b.min.x + step * 0.5f; x < b.max.x; x += step)
                for (float z = b.min.z + step * 0.5f; z < b.max.z; z += step)
                    points.Add(new Vector3(x, y, z));
            Debug.LogWarning("[ParkPowerOn] " + r.name + " 의 메시를 읽을 수 없어 범위 전체에 고르게 등을 답니다 (패널이 없는 자리에도 달릴 수 있음).");
        }

        void PlaceLights(List<Vector3> points)
        {
            // 간격 격자로 묶어서 칸마다 등 하나. 너무 많으면 간격을 넓힌다.
            float spacing = Mathf.Max(6f, ceilingLightSpacing);
            Dictionary<Vector2Int, Vector4> cells;
            int budget = Mathf.Max(1, maxCeilingLights - ceilLights.Count);
            while (true)
            {
                cells = new Dictionary<Vector2Int, Vector4>();
                foreach (var p in points)
                {
                    var key = new Vector2Int(Mathf.FloorToInt(p.x / spacing), Mathf.FloorToInt(p.z / spacing));
                    cells.TryGetValue(key, out var acc);
                    acc.x += p.x; acc.z += p.z; acc.w += 1f;
                    acc.y = acc.w <= 1f ? p.y : Mathf.Min(acc.y, p.y);
                    cells[key] = acc;
                }
                if (cells.Count <= budget || spacing > 200f) break;
                spacing *= 1.25f;
            }

            Vector3 center = Vector3.zero;
            foreach (var c in cells.Values) center += new Vector3(c.x / c.w, 0f, c.z / c.w);
            center /= cells.Count;
            float far = 1f;
            foreach (var c in cells.Values) far = Mathf.Max(far, Vector2.Distance(new Vector2(c.x / c.w, c.z / c.w), new Vector2(center.x, center.z)));

            foreach (var c in cells.Values)
            {
                var pos = new Vector3(c.x / c.w, c.y - ceilingLightDrop, c.z / c.w);
                // 바닥까지 높이에 맞춰 세기를 정한다 (멀수록 약해지는 만큼 세게)
                float h = Physics.Raycast(pos, Vector3.down, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore) ? Mathf.Clamp(hit.distance, 4f, 45f) : 14f;

                var go = new GameObject("CeilingLight");
                go.transform.SetParent(lightRoot, false);
                go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.down));
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = 130f;
                l.innerSpotAngle = 85f;
                l.color = ceilingLightColor;
                l.range = Mathf.Clamp(h * 2.2f, 16f, 100f);
                l.shadows = LightShadows.None;
                l.enabled = false;
                ceilLights.Add(l);
                ceilIntensity.Add(floorBrightness * h * h);
                ceilDelay.Add(0.3f + 0.45f * Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(center.x, center.z)) / far);
            }
            float sum = 0f;
            foreach (float v in ceilIntensity) sum += Mathf.Sqrt(v / Mathf.Max(0.001f, floorBrightness));
            Debug.Log(string.Format("[ParkPowerOn] 천장 패널 {0}곳, 천장 등 {1}개 준비 (간격 {2:0}m, 바닥까지 평균 {3:0}m). 퓨즈를 다 모으면 켜짐", panels.Count, ceilLights.Count, spacing, sum / Mathf.Max(1, ceilIntensity.Count)));
            lastShown = -1f;   // 이미 켜진 뒤에 추가됐으면 바로 반영
        }
    }
}
