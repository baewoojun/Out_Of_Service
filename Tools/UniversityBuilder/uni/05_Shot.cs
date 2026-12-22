using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 시험 장면: 방 몇 개만 지어 빛을 굽고, 게임 손전등과 같은 빛으로 찍는다
namespace HanulBuild
{
    public static class Shot
    {
        public static string Out => Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/UniversityBuilder/shots/")); public const string SetDir = K2.Dir + "/Settings";
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        // ── 밤 공기: 앰비언트·안개·후처리 ──
        public static VolumeProfile Profile()
        {
            Directory.CreateDirectory(SetDir); string path = SetDir + "/UniNight.asset"; var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path); if (!p) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path); }
            T Get<T>() where T : VolumeComponent { if (!p.TryGet<T>(out var c)) { c = p.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); } c.active = true; return c; }
            var t = Get<Tonemapping>(); t.mode.Override(TonemappingMode.ACES); var ca = Get<ColorAdjustments>(); ca.postExposure.Override(.55f); ca.contrast.Override(14); ca.saturation.Override(-8); var b = Get<Bloom>(); b.threshold.Override(1.05f); b.intensity.Override(.35f); b.scatter.Override(.62f); b.highQualityFiltering.Override(false); var v = Get<Vignette>(); v.intensity.Override(.28f); v.smoothness.Override(.45f); var s = Get<SplitToning>(); s.shadows.Override(new Color(.46f, .50f, .56f)); s.highlights.Override(new Color(.54f, .51f, .47f)); var w = Get<WhiteBalance>(); w.temperature.Override(-4); EditorUtility.SetDirty(p); return p;
        }
        public static void Air()
        {
            RenderSettings.skybox = null; RenderSettings.sun = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.0035f, .0042f, .0058f); RenderSettings.ambientIntensity = 1; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = null; RenderSettings.reflectionIntensity = 1; RenderSettings.subtractiveShadowColor = Color.black; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .020f; RenderSettings.fogColor = new Color(.010f, .0125f, .0175f);
        }
        // 달빛(구움): 남쪽 높은 곳에서 북쪽 아래로. 남쪽 창마다 바닥에 창 모양이 진다
        public static Light Moon(Transform parent) { var g = new GameObject("Moon (baked)"); if (parent) g.transform.SetParent(parent, false); g.transform.rotation = Quaternion.LookRotation(new Vector3(-.30f, -.60f, .74f)); var l = g.AddComponent<Light>(); l.type = LightType.Directional; l.color = new Color(.50f, .68f, 1f); l.intensity = 1.15f; l.shadows = LightShadows.Soft; l.shadowAngle = 1.6f; l.lightmapBakeType = LightmapBakeType.Baked; l.bounceIntensity = 1.3f; g.AddComponent<UniversalAdditionalLightData>(); return l; }
        public static LightingSettings Bakery(float res, int size, int direct, int indirect, int bounces, LightingSettings.Lightmapper lm)
        {
            var s = new LightingSettings { name = "UniBake", bakedGI = true, realtimeGI = false, mixedBakeMode = MixedLightingMode.IndirectOnly, lightmapper = lm, lightmapResolution = res, lightmapPadding = 2, lightmapMaxSize = size, lightmapCompression = LightmapCompression.NormalQuality, directionalityMode = LightmapsMode.NonDirectional, directSampleCount = direct, indirectSampleCount = indirect, environmentSampleCount = 16, maxBounces = bounces, lightProbeSampleCountMultiplier = 2, ao = true, aoMaxDistance = .8f, aoExponentDirect = .0f, aoExponentIndirect = 1.15f, filteringMode = LightingSettings.FilterMode.Auto, prioritizeView = false, albedoBoost = 1.0f, indirectScale = 1.0f };
            return s;
        }
        // 빛 탐지점: 방 안에 격자로
        public static void Probes(Transform root, Bounds b, float step = 1.9f) { var g = new GameObject("LightProbes"); g.transform.SetParent(root, false); var l = new List<Vector3>(); int nx = Mathf.Max(1, Mathf.RoundToInt(b.size.x / step)), nz = Mathf.Max(1, Mathf.RoundToInt(b.size.z / step)); for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) foreach (var y in new[] { .25f, 1.2f, b.size.y - .35f }) l.Add(new Vector3(Mathf.Lerp(b.min.x + .25f, b.max.x - .25f, i / (float)nx), b.min.y + y, Mathf.Lerp(b.min.z + .25f, b.max.z - .25f, j / (float)nz))); var p = g.AddComponent<LightProbeGroup>(); p.probePositions = l.ToArray(); }
        public static ReflectionProbe Probe(Transform root, Bounds b, int res, Vector3? at = null) { var g = new GameObject("Reflection"); g.transform.SetParent(root, false); var c = at ?? new Vector3(b.center.x, b.min.y + Mathf.Min(1.6f, b.size.y * .55f), b.center.z); g.transform.position = c; var p = g.AddComponent<ReflectionProbe>(); p.mode = ReflectionProbeMode.Baked; p.boxProjection = true; p.resolution = res; p.hdr = true; p.size = b.size + Vector3.one * .3f; p.center = b.center - c; p.blendDistance = .4f; p.nearClipPlane = .05f; p.farClipPlane = 60; p.clearFlags = ReflectionProbeClearFlags.SolidColor; p.backgroundColor = Color.black; p.shadowDistance = 0; return p; }

        // ── 게임 손전등과 같은 빛 ──
        static GameObject Torch(Transform cam, float dim)
        {
            var g = new GameObject("Torch"); g.transform.SetParent(cam, false); g.transform.localPosition = new Vector3(.18f, -.16f, .10f); Light L(string n, float i, float r, float a, float inn, bool sh) { var q = new GameObject(n); q.transform.SetParent(g.transform, false); var l = q.AddComponent<Light>(); l.type = LightType.Spot; l.color = new Color(1, .95f, .85f); l.intensity = i; l.range = r; l.spotAngle = a; l.innerSpotAngle = inn; l.shadows = sh ? LightShadows.Soft : LightShadows.None; l.shadowNearPlane = .6f; l.shadowBias = .05f; l.shadowNormalBias = .4f; l.lightmapBakeType = LightmapBakeType.Realtime; q.AddComponent<UniversalAdditionalLightData>(); return l; }
            float near = 4; foreach (var h in Physics.SphereCastAll(cam.position, .12f, cam.forward, 4)) near = Mathf.Min(near, h.distance); float f = Mathf.Lerp(.12f, 1, (near / 4) * (near / 4)) * dim * .55f; L("beam", 55 * f, 90, 95, 18, true); L("fill", 55 * .22f * f, 20, 140, 0, false); return g;
        }
        public static void Take(string file, Vector3 p, Vector3 look, float fov, float torch = 1, int w = 1280, int h = 720, float ev = 0, int aa = 4)
        {
            Directory.CreateDirectory(Out); Physics.SyncTransforms(); var g = new GameObject("ShotCam"); g.transform.position = p; g.transform.LookAt(look); var c = g.AddComponent<Camera>(); c.fieldOfView = fov; c.nearClipPlane = .05f; c.farClipPlane = 120; c.allowHDR = true; c.allowMSAA = true; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; var d = g.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.renderShadows = true; GameObject t = torch > 0 ? Torch(g.transform, torch) : null;
            var vg = new GameObject("ShotVol"); var v = vg.AddComponent<Volume>(); v.isGlobal = true; v.priority = 50; v.sharedProfile = Profile(); GameObject v2 = null; if (ev != 0) { v2 = new GameObject("Ev"); var q = v2.AddComponent<Volume>(); q.isGlobal = true; q.priority = 60; var pp = ScriptableObject.CreateInstance<VolumeProfile>(); var ca = pp.Add<ColorAdjustments>(); ca.postExposure.Override(.55f + ev); q.sharedProfile = pp; }
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = aa }; rt.Create(); c.targetTexture = rt; c.Render(); c.Render(); RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(Out + file + ".png", tex.EncodeToPNG()); c.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(g); UnityEngine.Object.DestroyImmediate(vg); if (v2) UnityEngine.Object.DestroyImmediate(v2);
        }
        // 확인용: 빛을 고르게 깔고 찍기 (모양 검사)
        public static void Flat(string file, Vector3 p, Vector3 look, float fov, int w = 1280, int h = 720) { var am = RenderSettings.ambientLight; bool fog = RenderSettings.fog; RenderSettings.fog = false; var g = new GameObject("FlatSun"); g.transform.rotation = Quaternion.Euler(52, -28, 0); var l = g.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = .9f; l.shadows = LightShadows.None; g.AddComponent<UniversalAdditionalLightData>(); var g2 = new GameObject("FlatSun2"); g2.transform.rotation = Quaternion.Euler(-40, 130, 0); var l2 = g2.AddComponent<Light>(); l2.type = LightType.Directional; l2.intensity = .55f; l2.color = new Color(.85f, .92f, 1); g2.AddComponent<UniversalAdditionalLightData>(); Take(file, p, look, fov, 0, w, h, .75f); UnityEngine.Object.DestroyImmediate(g); UnityEngine.Object.DestroyImmediate(g2); RenderSettings.ambientLight = am; RenderSettings.fog = fog; }
        public static Bounds Bd(GameObject g) { var r = g.GetComponentsInChildren<Renderer>(); var b = r[0].bounds; foreach (var q in r) b.Encapsulate(q.bounds); return b; }
        static float N(string s) => float.Parse(s, CultureInfo.InvariantCulture); static Vector3 V3(string s) { var c = s.Split(','); return new Vector3(N(c[0]), N(c[1]), N(c[2])); }

        // 방 시험: ids = "103,105" / shots = "이름:x,y,z>x,y,z@화각[#flat][#dark];…" (첫 방의 방 좌표). 비우면 기본 네 장 / res = 굽는 촘촘함(텍셀/m), 0 이면 안 굽는다
        public static string Room(string ids, string shots, float res) => Run(ids, shots, res, "room");
        // 물건 늘어놓기: 이름들을 쉼표로 (비우면 공용 가구 전부). 한 줄에 n 개
        public static string Props(string which, int perRow)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Uni.Mats(); Air(); Uni.marks.Clear(); Packs.Open("Assets/_UT/Packs", false); Packs.Dir = null; var log = Uni.PropSheet(which, perRow, out float w, out float d); Flat("props_a", V(w / 2, 4.6f, -5.2f), V(w / 2, .2f, d * .42f), 62, 1600, 900); Flat("props_b", V(w * .25f, 2.1f, -2.6f), V(w * .30f, .7f, d * .35f), 62, 1600, 900); Flat("props_c", V(w * .75f, 2.1f, -2.6f), V(w * .70f, .7f, d * .35f), 62, 1600, 900); Flat("props_d", V(w * .5f, 2.6f, d * .42f), V(w * .5f, .6f, d * .8f), 70, 1600, 900); return log;
        }
        static string Run(string ids, string shots, float res, string tag)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); var log = new List<string>(); string dir = "Assets/_UT"; Directory.CreateDirectory(dir); AssetDatabase.Refresh(); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Uni.Mats(); Uni.marks.Clear(); Uni.sumTris = 0; Uni.sumInst = 0; Packs.Open(dir + "/Packs", true); Air(); log.Add($"재질 {sw.ElapsedMilliseconds}ms"); var rs = ids.Split(',').Select(Uni.R).ToList(); var roots = new List<Transform>();
            foreach (var r in rs) { long t0 = sw.ElapsedMilliseconds; long a = Uni.sumTris; int b = Uni.sumInst; var g = Uni.BuildRoom(r, null); roots.Add(g); var bd = new Bounds(new Vector3((r.x0 + r.x1) / 2, Uni.FY[r.fl] + 1.6f, (r.z0 + r.z1) / 2), new Vector3(r.x1 - r.x0 - .2f, 3.2f, r.z1 - r.z0 - .2f)); var hb = Bd(g.gameObject); bd.SetMinMax(new Vector3(bd.min.x, Uni.FY[r.fl], bd.min.z), new Vector3(bd.max.x, Mathf.Max(hb.max.y, Uni.FY[r.fl] + 2.5f), bd.max.z)); Probes(g, bd); Probe(g, bd, 128); log.Add($"{r.id} {r.name}: 삼각형 {Uni.sumTris - a:N0}, 물건 {Uni.sumInst - b}, {sw.ElapsedMilliseconds - t0}ms"); }
            if (res > 0) Moon(null); else { foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) if (l.lightmapBakeType == LightmapBakeType.Baked && l.type == LightType.Rectangle) l.enabled = false; RenderSettings.ambientLight = new Color(.020f, .026f, .040f); } log.Add(Parts()); log.Add($"메시 저장 {Packs.saved} 재사용 {Packs.reused} {Packs.bytes / 1e6:0.0}MB"); var sc = SceneManager.GetActiveScene(); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(sc, $"{dir}/{tag}.unity"); log.Add($"짓기 {sw.ElapsedMilliseconds}ms");
            if (res > 0) log.Add(Bake(res, 1024, 32, 128, 3));
            log.Add("표시 " + string.Join(", ", Uni.marks.GroupBy(m => m.type).Select(m => m.Key + " " + m.Count()))); var R0 = rs[0]; Shots(shots, R0, roots[0], log); log.Add($"끝 {sw.ElapsedMilliseconds}ms"); return string.Join("\n", log);
        }
        static string Parts() { var l = K2.Lib.Values.OrderByDescending(q => q.tris).Take(14).Select(q => $"{q.key} {q.tris}"); return "무거운 물건: " + string.Join(", ", l); }
        public static LightingSettings.Lightmapper Mapper = LightingSettings.Lightmapper.ProgressiveCPU;
        public static string Bake(float res, int size, int direct, int indirect, int bounces)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); var sc = SceneManager.GetActiveScene(); var s = Bakery(res, size, direct, indirect, bounces, Mapper); Lightmapping.SetLightingSettingsForScene(sc, s); Lightmapping.Clear(); bool ok = Lightmapping.Bake(); long b = 0; foreach (var m in LightmapSettings.lightmaps) if (m.lightmapColor) b += new FileInfo(AssetDatabase.GetAssetPath(m.lightmapColor)).Length; return $"굽기 {(ok ? "성공" : "실패")} {s.lightmapper} {sw.ElapsedMilliseconds}ms, 장수 {LightmapSettings.lightmaps.Length} {(LightmapSettings.lightmaps.Length > 0 && LightmapSettings.lightmaps[0].lightmapColor ? LightmapSettings.lightmaps[0].lightmapColor.width : 0)}px {b / 1e6:0.0}MB";
        }
        static void Shots(string shots, Room r, Transform root, List<string> log)
        {
            float W = r.W, D = r.D, dx = r.ToLocal(r.doors[0].at, 0, 0).x; if (string.IsNullOrEmpty(shots)) shots = $"{r.id}_a:{dx:0.0},1.62,{.75f}>{W * .55f:0.0},1.1,{D:0.0}@75;{r.id}_b:{W - .7f:0.0},1.62,{D - .9f:0.0}>{W * .25f:0.0},1.0,{D * .2f:0.0}@75;{r.id}_c:{.7f},1.62,{D * .5f:0.0}>{W:0.0},1.1,{D * .55f:0.0}@75;{r.id}_f:{.4f},2.55,{D - .4f:0.0}>{W * .62f:0.0},.3,{D * .3f:0.0}@88#flat";
            foreach (var s in shots.Split(';')) { var q = s.Trim(); if (q == "") continue; int i = q.IndexOf(':'); var nm = q[..i]; var rest = q[(i + 1)..].Split('#'); var pq = rest[0].Split('@'); var ab = pq[0].Split('>'); float fov = pq.Length > 1 ? N(pq[1]) : 75; Vector3 a = root.TransformPoint(V3(ab[0])), b = root.TransformPoint(V3(ab[1])); if (rest.Contains("flat")) Flat(nm, a, b, fov); else Take(nm, a, b, fov, rest.Contains("dark") ? 0 : 1); log.Add("찍음 " + nm); }
        }
        // 지금 열린 장면에서 세계 좌표로 찍기
        public static string World(string shots) { var l = new List<string>(); foreach (var s in shots.Split(';')) { var q = s.Trim(); if (q == "") continue; int i = q.IndexOf(':'); var nm = q[..i]; var rest = q[(i + 1)..].Split('#'); var pq = rest[0].Split('@'); var ab = pq[0].Split('>'); float fov = pq.Length > 1 ? N(pq[1]) : 75; if (rest.Contains("flat")) Flat(nm, V3(ab[0]), V3(ab[1]), fov); else Take(nm, V3(ab[0]), V3(ab[1]), fov, rest.Contains("dark") ? 0 : 1); l.Add(nm); } return string.Join(" ", l); }
        public static string Import() => Uni.TexImport();
    }
}
