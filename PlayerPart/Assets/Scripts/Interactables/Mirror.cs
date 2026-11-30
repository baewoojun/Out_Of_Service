using UnityEngine;
using UnityEngine.Rendering;

namespace OutOfService
{
    /// <summary>
    /// 진짜 거울 (평면 반사). 거울 면(Quad 등)에 붙인다. transform.forward = 거울 면에서 방 쪽(보는 사람 쪽) 방향.
    ///  - 거울 면 기준으로 메인 카메라를 대칭 이동한 반사 카메라가 RenderTexture 에 그리고,
    ///    "OutOfService/Mirror" 셰이더가 표면 각 점을 그 카메라로 투영해 읽는다 → 보는 각도에 맞는 진짜 거울상.
    ///  - 반사 카메라가 그리는 동안만 플레이어 전신(머리·팔 있는 몸)을 보이게 함 (PlayerOutfit.SetMirrorView).
    ///  - 가까이서 거울을 보고 있을 때만 그림 (성능).
    /// 재질은 "OutOfService/Mirror" 셰이더 (양면).
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class Mirror : MonoBehaviour
    {
        [Tooltip("반사 해상도 (화면 대비 비율)")] [Range(0.25f, 1f)] public float resolutionScale = 0.6f;
        [Tooltip("이 거리(m)보다 멀면 반사를 그리지 않음")] public float maxDistance = 14f;
        public float farClip = 30f;
        [Tooltip("거울 앞면에서 이만큼 띄워서 자름 (거울 틀이 비치는 것 방지)")] public float clipOffset = 0.02f;

        private Renderer _renderer;
        private Camera _main;
        private Camera _reflCam;
        private RenderTexture _rt;
        private PlayerOutfit _outfit;
        private MaterialPropertyBlock _mpb;
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int MirrorVPId = Shader.PropertyToID("_MirrorVP");

        public Camera ReflectionCamera { get { return _reflCam; } }

        private static int _activeFrame = -10;
        /// <summary>이번(또는 직전) 프레임에 반사를 그리는 거울이 하나라도 있는지. 거울 속 몸이 팔 자세·든 아이템을 맞출지 판단</summary>
        public static bool AnyActive { get { return Time.frameCount - _activeFrame <= 1; } }

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _mpb = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBegin;
            RenderPipelineManager.endCameraRendering += OnEnd;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBegin;
            RenderPipelineManager.endCameraRendering -= OnEnd;
            if (_reflCam != null) _reflCam.enabled = false;
        }

        private void OnDestroy()
        {
            if (_reflCam != null) Destroy(_reflCam.gameObject);
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
        }

        private void LateUpdate()
        {
            if (_main == null) _main = Camera.main;
            if (_main == null) return;
            if (_outfit == null) _outfit = FindFirstObjectByType<PlayerOutfit>();

            Vector3 n = transform.forward;
            Vector3 toCam = _main.transform.position - transform.position;
            bool inFront = Vector3.Dot(toCam, n) > 0.02f;
            bool near = toCam.sqrMagnitude < maxDistance * maxDistance;
            bool looking = Vector3.Dot(_main.transform.forward, -toCam.normalized) > -0.2f; // 대략 거울 쪽을 봄
            bool active = inFront && near && looking;
            if (!active)
            {
                if (_reflCam != null) _reflCam.enabled = false;
                return;
            }
            UpdateCamera(_main);
            _reflCam.enabled = true;
            _activeFrame = Time.frameCount;
        }

        /// <summary>반사 카메라 위치·투영 계산 (에디터 미리보기에서도 호출)</summary>
        public void UpdateCamera(Camera viewer)
        {
            _main = viewer;
            if (_renderer == null) Awake();
            EnsureCamera(viewer);

            Vector3 n = transform.forward.normalized;
            Vector3 p = transform.position;
            Vector3 camPos = viewer.transform.position;
            float dist = Vector3.Dot(camPos - p, n);
            Vector3 reflPos = camPos - 2f * dist * n;
            Vector3 fwd = Vector3.Reflect(viewer.transform.forward, n);
            Vector3 up = Vector3.Reflect(viewer.transform.up, n);
            _reflCam.transform.SetPositionAndRotation(reflPos, Quaternion.LookRotation(fwd, up));
            _reflCam.fieldOfView = viewer.fieldOfView;
            _reflCam.aspect = viewer.aspect;
            _reflCam.nearClipPlane = 0.05f;
            _reflCam.farClipPlane = farClip;
            _reflCam.ResetProjectionMatrix();

            // 거울 면 뒤쪽(실제로는 거울 너머 벽 안)은 잘라냄: 비스듬한 근평면
            Matrix4x4 view = _reflCam.worldToCameraMatrix;
            Vector3 cp = view.MultiplyPoint(p + n * clipOffset);
            Vector3 cn = view.MultiplyVector(n).normalized;
            Vector4 clipPlane = new Vector4(cn.x, cn.y, cn.z, -Vector3.Dot(cp, cn));
            _reflCam.projectionMatrix = _reflCam.CalculateObliqueMatrix(clipPlane);

            // 표면에서 읽을 위치 = 반사 카메라 투영 (x·y 는 비스듬한 근평면과 무관)
            Matrix4x4 vp = _reflCam.projectionMatrix * view;
            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetTexture(MainTexId, _rt);
            _mpb.SetMatrix(MirrorVPId, vp);
            _renderer.SetPropertyBlock(_mpb);
        }

        private void EnsureCamera(Camera viewer)
        {
            int w = Mathf.Max(64, Mathf.RoundToInt(Screen.width * resolutionScale));
            int h = Mathf.Max(64, Mathf.RoundToInt(Screen.height * resolutionScale));
            if (_rt == null || _rt.width != w || _rt.height != h)
            {
                if (_rt != null) { _rt.Release(); DestroyImmediateSafe(_rt); }
                _rt = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR) { name = "MirrorRT", antiAliasing = 2 };
            }
            if (_reflCam == null)
            {
                var go = new GameObject("MirrorCamera_" + name) { hideFlags = HideFlags.DontSave };
                _reflCam = go.AddComponent<Camera>();
                _reflCam.enabled = false;
                _reflCam.depth = viewer.depth - 1f; // 메인 카메라보다 먼저 그림
                _reflCam.clearFlags = viewer.clearFlags;
                _reflCam.backgroundColor = viewer.backgroundColor;
                _reflCam.allowHDR = true;
                _reflCam.allowMSAA = true;
            }
            _reflCam.cullingMask = viewer.cullingMask; // 1인칭 팔 레이어는 메인처럼 제외 (거울엔 몸이 팔까지 그려짐)
            _reflCam.targetTexture = _rt;
        }

        private static void DestroyImmediateSafe(Object o)
        {
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        private void OnBegin(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam != _reflCam || cam == null) return;
            if (_outfit != null) _outfit.SetMirrorView(true);
        }

        private void OnEnd(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam != _reflCam || cam == null) return;
            if (_outfit != null) _outfit.SetMirrorView(false);
        }

        /// <summary>에디터 미리보기: 반사 카메라를 지금 한 번 그림</summary>
        public void RenderNow(Camera viewer)
        {
            UpdateCamera(viewer);
            var req = new RenderPipeline.StandardRequest();
            if (RenderPipeline.SupportsRenderRequest(_reflCam, req))
            {
                req.destination = _rt;
                RenderPipeline.SubmitRenderRequest(_reflCam, req);
            }
            else _reflCam.Render();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.6f, 0.85f, 1f);
            Gizmos.DrawRay(transform.position, transform.forward * 0.5f);
        }
    }
}
