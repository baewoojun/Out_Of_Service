using UnityEngine;
using UnityEngine.Rendering;

namespace OutOfService
{
    /// <summary>
    /// 숨어 있는 동안 눈앞 유리(쇼케이스 유리, 탈의실 거울 등)에 자기 모습이 희미하게 비치는 연출.
    /// HideSpot 과 같은 오브젝트에 붙이고 glass 에 유리 표면 위치(빈 오브젝트, 파란 화살표 = 유리 면의 수직 방향)를 연결.
    ///
    /// 원리: 유리 면 기준으로 메인 카메라를 대칭 이동한 반사 카메라가 RenderTexture 에 그리고,
    /// 그 화면을 좌우 반전해서 반투명하게 덮는다. 반사 카메라가 그리는 동안에만 전신 모델을 보이게 한다.
    /// (평소 전신 모델은 그림자 전용이라 플레이어 화면에는 안 보임)
    /// </summary>
    [RequireComponent(typeof(HideSpot))]
    public class HideReflection : MonoBehaviour
    {
        public Transform glass;
        [Range(0f, 1f)] public float opacity = 0.22f;
        public float fadeSpeed = 1.5f;
        public int textureHeight = 540;
        [Tooltip("반사가 살짝 일렁이게 (0 = 없음)")] public float flicker = 0.05f;

        private HideSpot _spot;
        private PlayerHiding _hiding;
        private PlayerOutfit _outfit;
        private Camera _main;
        private Camera _reflCam;
        private RenderTexture _rt;
        private float _alpha;
        private bool _bodyShown;

        private bool Active { get { return _hiding != null && _hiding.CurrentSpot == _spot; } }

        private void Awake()
        {
            _spot = GetComponent<HideSpot>();
        }

        private void Start()
        {
            _hiding = FindFirstObjectByType<PlayerHiding>();
            if (_hiding != null) _outfit = _hiding.GetComponent<PlayerOutfit>();
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginSRP;
            RenderPipelineManager.endCameraRendering += OnEndSRP;
            Camera.onPreCull += OnPreCullBuiltin;
            Camera.onPostRender += OnPostRenderBuiltin;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginSRP;
            RenderPipelineManager.endCameraRendering -= OnEndSRP;
            Camera.onPreCull -= OnPreCullBuiltin;
            Camera.onPostRender -= OnPostRenderBuiltin;
            ShowBody(false);
            if (_reflCam != null) _reflCam.enabled = false;
        }

        private void OnDestroy()
        {
            if (_reflCam != null) Destroy(_reflCam.gameObject);
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
        }

        private void LateUpdate()
        {
            if (glass == null) return;
            if (_main == null) _main = Camera.main;
            if (_main == null) return;

            _alpha = Mathf.MoveTowards(_alpha, Active ? opacity : 0f, fadeSpeed * Time.deltaTime);
            if (_alpha <= 0.001f)
            {
                if (_reflCam != null) _reflCam.enabled = false;
                return;
            }

            EnsureCamera();
            _reflCam.enabled = true;

            Vector3 n = glass.forward.normalized;
            Vector3 camPos = _main.transform.position;
            float dist = Vector3.Dot(camPos - glass.position, n);
            Vector3 reflPos = camPos - 2f * dist * n;
            Vector3 fwd = Vector3.Reflect(_main.transform.forward, n);
            Vector3 up = Vector3.Reflect(_main.transform.up, n);
            _reflCam.transform.SetPositionAndRotation(reflPos, Quaternion.LookRotation(fwd, up));
            _reflCam.fieldOfView = _main.fieldOfView;
            // 유리 면까지는 잘라내서 유리(쇼케이스 앞면) 자체에 가려지지 않게
            _reflCam.nearClipPlane = Mathf.Max(0.01f, Mathf.Abs(dist) + 0.03f);
        }

        private void EnsureCamera()
        {
            int h = Mathf.Max(64, textureHeight);
            int w = Mathf.Max(64, Mathf.RoundToInt(h * (float)Screen.width / Mathf.Max(1, Screen.height)));
            if (_rt == null || _rt.width != w || _rt.height != h)
            {
                if (_rt != null) { _rt.Release(); Destroy(_rt); }
                _rt = new RenderTexture(w, h, 24) { name = "HideReflectionRT" };
            }
            if (_reflCam == null)
            {
                var go = new GameObject("HideReflectionCamera");
                _reflCam = go.AddComponent<Camera>();
                _reflCam.clearFlags = CameraClearFlags.SolidColor;
                _reflCam.backgroundColor = Color.black;
                _reflCam.farClipPlane = 40f;
                _reflCam.cullingMask = _main.cullingMask; // 메인 카메라와 동일 (1인칭 팔 레이어 제외)
            }
            _reflCam.targetTexture = _rt;
        }

        private void ShowBody(bool show)
        {
            if (_outfit == null || _bodyShown == show) return;
            _bodyShown = show;
            _outfit.SetMirrorView(show);
        }

        private void OnBeginSRP(ScriptableRenderContext ctx, Camera cam) { if (cam == _reflCam) ShowBody(true); }
        private void OnEndSRP(ScriptableRenderContext ctx, Camera cam) { if (cam == _reflCam) ShowBody(false); }
        private void OnPreCullBuiltin(Camera cam) { if (cam == _reflCam) ShowBody(true); }
        private void OnPostRenderBuiltin(Camera cam) { if (cam == _reflCam) ShowBody(false); }

        private void OnGUI()
        {
            if (_alpha <= 0.001f || _rt == null || Event.current.type != EventType.Repaint) return;
            float a = _alpha * (1f - flicker + flicker * Mathf.PerlinNoise(Time.time * 3f, 0.5f) * 2f);
            Color prev = GUI.color;
            GUI.color = new Color(0.85f, 0.95f, 1f, Mathf.Clamp01(a));
            // 거울상이므로 좌우 반전
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, Screen.width, Screen.height), _rt, new Rect(1f, 0f, -1f, 1f));
            GUI.color = prev;
        }

        private void OnDrawGizmosSelected()
        {
            if (glass == null) return;
            Gizmos.color = new Color(0.5f, 0.8f, 1f, 0.8f);
            Gizmos.DrawRay(glass.position, glass.forward * 0.5f);
            Gizmos.matrix = Matrix4x4.TRS(glass.position, glass.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(1.2f, 1.6f, 0.01f));
        }
    }
}
