// UniAir.cs — 대학교 맵의 공기와 바닥 느낌 (이 맵에서만 쓴다. 손전등·플레이어 등 팀 공용 코드는 건드리지 않는다)
//   1) 손전등 빛줄기가 뿌옇게 보이는 공기(UniHaze)와 그 속의 먼지(UniDust)를 보는 카메라에 붙인다.
//   2) 바닥 반사(UniFloor)·비상구 번짐(UniHalo)이 보는 카메라에서만 그려지게 한다 (화장실 거울 카메라에서는 끈다).
//   3) 손전등: 화면 옆쪽의 가까운 문·벽이 하얗게 타지 않게 이 맵에서만 세기를 한 번 더 누른다 (공용 Flashlight 는 화면 한가운데만 본다).
//   4) 손: 비상구 등 옆에서 손이 통째로 초록이 되지 않게 물든 정도를 줄이고, 비춘 곳에서 되튄 따뜻한 빛을 조금 더한다.
// 낮은 품질(Low, 내장 그래픽)에서는 계산 횟수를 줄인 셰이더를 쓴다 (_UNI_LOW).
using System.Collections.Generic;
using OutOfService;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hanul
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(960)]   // 플레이어·카메라·손이 다 움직이고 UniWorld 가 칸을 정한 뒤
    public sealed class UniAir : MonoBehaviour
    {
        public Material haze, dust;
        [Tooltip("먼지 점 개수")] [Range(0, 2000)] public int motes = 700;
        [Header("손전등이 가까운 면을 하얗게 태우지 않게")]
        [Tooltip("비춘 면에 닿는 빛의 한도: 화면 가운데 (0 = 끔)")] public float hotCenter = 2f;
        [Tooltip("화면 둘레")] public float hotSide = 5f;
        [Tooltip("둘레 때문에 줄일 때 남기는 최소 비율 (문을 지날 때 확 어두워지지 않게)")] [Range(0.05f, 1f)] public float hotSideMin = 0.6f;
        [Header("손")]
        [Tooltip("둘레 빛의 물든 정도 (0 = 회색, 1 = 그대로)")] [Range(0f, 1f)] public float handTint = 0.35f;
        [Tooltip("둘레 빛 밝기 한도")] public float handAmbientLimit = 0.16f;
        [Tooltip("손전등을 켰을 때 손에 되튀는 빛")] public Color handSpill = new Color(1f, 0.80f, 0.60f);
        [Range(0f, 0.3f)] public float handSpillStrength = 0.075f;

        static readonly int BeamPos = Shader.PropertyToID("_UniBeamPos"), BeamDir = Shader.PropertyToID("_UniBeamDir"), BeamColor = Shader.PropertyToID("_UniBeamColor"), Fx = Shader.PropertyToID("_UniFx");
        const string LowKey = "_UNI_LOW";

        Camera view;
        Flashlight flash;
        FirstPersonView hands;
        MeshRenderer hazeR, dustR;
        Mesh hazeMesh, dustMesh;
        readonly List<Renderer> handParts = new List<Renderer>();
        readonly List<Renderer> scan = new List<Renderer>();
        readonly List<SphericalHarmonicsL2> shList = new List<SphericalHarmonicsL2>(1) { default };
        readonly List<Vector4> occList = new List<Vector4>(1) { Vector4.one };
        MaterialPropertyBlock block;
        readonly List<Light> torchLights = new List<Light>();
        Transform body;
        int solid = ~0;
        float hot = 1f;
        float nextScan;
        int quality = -1;

        void OnEnable()
        {
            block = new MaterialPropertyBlock();
            RenderPipelineManager.beginCameraRendering += Begin;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            Shader.SetGlobalFloat(Fx, 0f);
            Shader.DisableKeyword(LowKey);
            quality = -1;
            foreach (var r in handParts) if (r) { r.SetPropertyBlock(null); r.lightProbeUsage = LightProbeUsage.BlendProbes; }
            handParts.Clear();
            nextScan = 0f;
            if (hazeR) hazeR.enabled = false;
            if (dustR) dustR.enabled = false;
        }

        void OnDestroy()
        {
            if (hazeR) Destroy(hazeR.gameObject);
            if (dustR) Destroy(dustR.gameObject);
            if (hazeMesh) Destroy(hazeMesh);
            if (dustMesh) Destroy(dustMesh);
        }

        void Begin(ScriptableRenderContext ctx, Camera cam) { Shader.SetGlobalFloat(Fx, cam == view ? 1f : 0f); }

        void LateUpdate()
        {
            var player = MarketPlayer.Instance;
            var cam = player && player.viewCamera ? player.viewCamera : Camera.main;
            if (!cam) return;
            if (cam != view || !hazeR) Attach(cam, player);
            Quality();

            var l = flash ? flash.spotLight : null;
            bool on = l && l.isActiveAndEnabled;
            hazeR.enabled = on; dustR.enabled = on;
            if (on) Protect(l); else hot = 1f;
            if (on)
            {
                // 손은 다른 화각의 카메라가 그리므로, 화면에 보이는 손전등 앞머리에서 빛줄기가 나오게 자리를 옮긴다
                Vector3 p = cam.transform.InverseTransformPoint(l.transform.position);
                float vm = hands && hands.ViewModelCamera ? hands.ViewModelCamera.fieldOfView : cam.fieldOfView;
                float k = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(vm * 0.5f * Mathf.Deg2Rad);
                Vector3 from = cam.transform.TransformPoint(new Vector3(p.x * k, p.y * k, p.z));
                Vector3 to = l.transform.position + l.transform.forward * 9f;
                Vector4 a = from; a.w = l.intensity;
                Shader.SetGlobalVector(BeamPos, a);
                Shader.SetGlobalVector(BeamDir, (to - from).normalized);
                Shader.SetGlobalVector(BeamColor, l.color.linear);
            }
            else Shader.SetGlobalVector(BeamPos, Vector4.zero);

            Hands(cam, on);
        }

        // 가운데 한 줄과 둘레 두 겹(14도, 28도)을 쏴서, 가장 세게 받는 면이 한도를 넘지 않게 줄인다.
        // Flashlight.Update 가 매 프레임 세기를 새로 넣으므로 여기서 곱해도 쌓이지 않는다
        void Protect(Light l)
        {
            if (hotCenter <= 0f) return;
            Transform t = l.transform;
            float outer = Mathf.Cos(l.spotAngle * 0.5f * Mathf.Deg2Rad), inner = Mathf.Cos(l.innerSpotAngle * 0.5f * Mathf.Deg2Rad);
            float want = 1f;
            for (int i = 0; i < 9; i++)
            {
                float tilt = i == 0 ? 0f : i < 5 ? 14f : 28f, turn = (i - 1) * 90f + (i < 5 ? 0f : 45f);
                Vector3 dir = i == 0 ? t.forward : t.rotation * (Quaternion.Euler(0f, 0f, turn) * (Quaternion.Euler(0f, tilt, 0f) * Vector3.forward));
                if (!Physics.Raycast(t.position, dir, out var hit, 4f, solid, QueryTriggerInteraction.Ignore) || (body && hit.transform.IsChildOf(body))) continue;
                float a = Mathf.Clamp01((Mathf.Cos(tilt * Mathf.Deg2Rad) - outer) / Mathf.Max(inner - outer, 0.001f));
                float e = l.intensity * a * a * Mathf.Max(0f, -Vector3.Dot(hit.normal, dir)) / Mathf.Max(hit.distance * hit.distance, 0.04f);
                float limit = i == 0 ? hotCenter : hotSide;
                if (e > limit) want = Mathf.Min(want, i == 0 ? limit / e : Mathf.Max(hotSideMin, limit / e));
            }
            hot = Mathf.MoveTowards(hot, want, Time.deltaTime * 1.8f);
            foreach (var q in torchLights) if (q) q.intensity *= hot;
        }

        void Attach(Camera cam, MarketPlayer player)
        {
            view = cam;
            Transform root = player ? player.transform : cam.transform.root;
            body = root;
            solid = ~(LayerMask.GetMask("FirstPerson", "Ignore Raycast"));
            flash = root.GetComponentInChildren<Flashlight>(true);
            hands = root.GetComponentInChildren<FirstPersonView>(true);
            torchLights.Clear();
            if (flash && flash.spotLight) flash.spotLight.GetComponentsInChildren(true, torchLights);   // 본 빛과 보조광
            if (!hazeMesh)
            {
                hazeMesh = new Mesh { name = "UniHaze", hideFlags = HideFlags.DontSave };
                hazeMesh.vertices = new[] { new Vector3(-1, -1), new Vector3(-1, 1), new Vector3(1, 1), new Vector3(1, -1) };
                hazeMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                hazeMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f);
                dustMesh = Motes(motes);
            }
            if (!hazeR) hazeR = Part("Air haze", hazeMesh, haze);
            if (!dustR) dustR = Part("Air dust", dustMesh, dust);
            hazeR.transform.SetParent(cam.transform, false);
            dustR.transform.SetParent(cam.transform, false);
        }

        static MeshRenderer Part(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return r;
        }

        static Mesh Motes(int n)
        {
            var rnd = new System.Random(7);
            float R() { return (float)rnd.NextDouble(); }
            var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var u2 = new Vector2[n * 4]; var t = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                var seed = new Vector3(R(), R(), R()); var r = new Vector2(R(), R());
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = seed; u2[i * 4 + k] = r; uv[i * 4 + k] = new Vector2(k == 1 || k == 2 ? 1 : -1, k >= 2 ? 1 : -1); }
                int a = i * 4, b = i * 6;
                t[b] = a; t[b + 1] = a + 1; t[b + 2] = a + 2; t[b + 3] = a; t[b + 4] = a + 2; t[b + 5] = a + 3;
            }
            var m = new Mesh { name = "UniDust", hideFlags = HideFlags.DontSave };
            m.vertices = v; m.uv = uv; m.uv2 = u2; m.triangles = t;
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f);
            return m;
        }

        void Quality()
        {
            int q = QualitySettings.GetQualityLevel();
            if (q == quality) return;
            quality = q;
            bool low = QualitySettings.names[q] == "Low";
            // 재질 파일을 건드리지 않게 전체 스위치로 바꾼다 (이 맵의 셰이더만 쓰는 이름)
            if (low) Shader.EnableKeyword(LowKey); else Shader.DisableKeyword(LowKey);
        }

        void Hands(Camera cam, bool torch)
        {
            if (!hands || !hands.viewModelRoot) return;
            if (Time.unscaledTime >= nextScan)   // 옷을 갈아입거나 든 물건이 바뀌면 새로 생기는 것까지
            {
                nextScan = Time.unscaledTime + 0.5f;
                hands.viewModelRoot.GetComponentsInChildren(true, scan);
                foreach (var r in scan) if (!handParts.Contains(r)) { r.lightProbeUsage = LightProbeUsage.CustomProvided; handParts.Add(r); }
                handParts.RemoveAll(r => !r);
            }
            LightProbes.GetInterpolatedProbe(cam.transform.position, null, out var sh);
            float peak = 0.0001f;
            for (int c = 0; c < 9; c++)
            {
                float y = sh[0, c] * 0.2126f + sh[1, c] * 0.7152f + sh[2, c] * 0.0722f;
                for (int k = 0; k < 3; k++) sh[k, c] = Mathf.Lerp(y, sh[k, c], handTint);
                if (c == 0) peak = Mathf.Max(peak, y);
            }
            if (peak > handAmbientLimit) sh *= handAmbientLimit / peak;
            if (torch)
            {
                Vector3 front = cam.transform.forward * 0.8f + cam.transform.up * 0.45f + cam.transform.right * 0.35f;
                sh.AddDirectionalLight(front.normalized, handSpill.linear, handSpillStrength);
                sh.AddAmbientLight(handSpill.linear * (handSpillStrength * 0.22f));
            }
            shList[0] = sh;
            foreach (var r in handParts)
            {
                if (!r || !r.enabled) continue;
                r.GetPropertyBlock(block);
                block.CopySHCoefficientArraysFrom(shList);
                block.CopyProbeOcclusionArrayFrom(occList);
                r.SetPropertyBlock(block);
            }
        }
    }
}
