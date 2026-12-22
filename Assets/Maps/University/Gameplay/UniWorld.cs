// UniWorld.cs — 대학교 건물에서 "지금 보일 수 있는 공간"만 그린다 (실내 전용 맵의 속도 담당)
//
// 건물을 방·복도·계단·로비·엘리베이터 칸(Cell)으로 나누고, 칸과 칸 사이의 문과 트인 곳(Gate)을 이어 둔다.
// 매 프레임 카메라가 있는 칸에서 시작해 "열려 있고 화면에 들어오는" 통로만 따라가며, 닿지 않은 칸은 그리지 않는다.
//   - 문이 닫혀 있으면 그 너머는 그리지 않는다. 유리문은 늘 그리고, 작은 창이 난 문은 가까이(peek) 가면 안이 보이게 그린다.
//   - 한 번 보인 칸은 잠깐(keepSeconds) 더 그려 둔다. 고개를 빨리 돌려도 켜고 끄는 일이 잦지 않게.
//   - 카메라가 어느 칸에도 없으면(벽 속·컷신) 전부 그린다. 화면이 비는 일이 없게.
//   - 꺼진 칸이 비치는 자리(닫힌 문의 유리창)는 어둡게 보여야 하므로, 보는 카메라가 화면을 안개색 한 가지로 지우게 맞춰 둔다.
// 칸과 통로는 맵을 만드는 도구(Assets/Maps/University/Editor)가 채운다. 손으로 고칠 일은 없다.
// 물건을 새로 놓을 때는 그 방 오브젝트(예: "F01/103 …/Inside") 밑에 두면 같이 켜지고 꺼진다. 다른 곳에 두면 늘 그려진다.
// 움직이는 것(괴물 등)은 방 밑이 아니라 U_Gameplay 밑에 둔다. 방 밑에 둔 물체는 "처음 놓인 방"이 꺼질 때 같이 꺼지므로, 복도로 걸어 나온 괴물이 보이지 않게 된다.
//   그런 실수를 막으려고, 방 밑에 있어도 움직이는 것으로 보이는 물체는 시작할 때 칸에서 빼서 늘 그린다
//   (뼈대 메시, 그리고 길찾기 에이전트·캐릭터 컨트롤러·애니메이터·리지드바디가 달린 물체와 그 자식).
//   그런 부품 없이 스크립트로만 움직이는 것은 걸러지지 않으니, 처음부터 U_Gameplay 밑에 두는 것이 맞다.
using System;
using System.Collections.Generic;
using OutOfService;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hanul
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(900)]   // 플레이어·카메라가 다 움직인 뒤
    public sealed class UniWorld : MonoBehaviour
    {
        [Serializable]
        public sealed class Cell
        {
            public string name;
            [Tooltip("층 번호 (0 = 지하 1층)")] public int floor;
            [Tooltip("이 칸에 속한 물체들의 뿌리")] public Transform[] roots;
            [Tooltip("이 칸이 차지하는 공간 (월드 상자 여러 개)")] public Bounds[] boxes;
            [Tooltip("보일 때만 켜 둘 물체 (빛이 있는 퓨즈 등). 주울 수 있는 물건(MarketInteractable)이 든 것은 물체를 켜 둔 채 그리기와 빛만 끈다")] public GameObject[] items;
            [Tooltip("전원이 돌아왔을 때 켜질 등 자리 (월드)")] public Vector3[] lamps;
            [Tooltip("상자가 따라 움직일 물체 (엘리베이터 칸). 비우면 고정")] public Transform follow;

            [NonSerialized] public Renderer[] renderers;
            [NonSerialized] public ReflectionProbe[] probes;
            // items 를 끄는 방식에 따라 나눈 것 (Start 에서 채운다): 통째로 끄는 물체 / 켜 둔 채 그리기와 빛만 끄는 물건(주울 수 있는 퓨즈)의 렌더러와 빛
            [NonSerialized] public GameObject[] itemObjects;
            [NonSerialized] public Renderer[] itemRenderers;
            [NonSerialized] public Light[] itemLights;
            [NonSerialized] public int[] gates;
            [NonSerialized] public Vector3 followStart;
            [NonSerialized] public bool shown, itemsOff;
            [NonSerialized] public float until;
            [NonSerialized] public Vector4 seen;      // 이번 프레임에 이미 훑은 화면 범위 (xmin, ymin, xmax, ymax)
            [NonSerialized] public int frame;
        }

        [Serializable]
        public sealed class Gate
        {
            public int a, b;
            [Tooltip("통로 사각형: 가운데와 반폭·반높이 벡터 (월드)")] public Vector3 center, right, up;
            [Tooltip("0 이 아니면 사각형 대신 상자로 본다 (계단처럼 통로가 두툼한 곳). 반깊이 벡터")] public Vector3 depth;
            [Tooltip("문짝. 모두 닫힌 자세면 막힌 것으로 본다")] public Transform[] leaves;
            [Tooltip("늘 트여 있음 (트인 복도, 유리문)")] public bool always;
            [Tooltip("이 거리(m) 안이면 닫혀 있어도 연다 (문에 난 작은 창으로 안이 보이게)")] public float peek;
            [Tooltip("문짝·문틀처럼 양쪽 어디서든 보여야 하는 물체의 뿌리")] public Transform look;

            [NonSerialized] public Vector3[] closedPos;
            [NonSerialized] public Quaternion[] closedRot;
            [NonSerialized] public Renderer[] renderers;
            [NonSerialized] public bool shown;
        }

        public Cell[] cells = Array.Empty<Cell>();
        public Gate[] gates = Array.Empty<Gate>();
        [Tooltip("안 보이게 된 뒤에도 이만큼(초) 더 그린다")] public float keepSeconds = 0.8f;
        [Tooltip("끄면 전부 그린다 (확인용)")] public bool culling = true;

        public static UniWorld Instance { get; private set; }
        /// <summary>지금 그리고 있는 칸 수 (확인용)</summary>
        public int VisibleCells { get; private set; }
        /// <summary>카메라가 있는 칸 번호. 없으면 -1</summary>
        public int CameraCell { get; private set; } = -1;
        /// <summary>보이는 칸이 바뀔 때마다 1씩 는다</summary>
        public int Version { get; private set; }

        struct Step { public int cell; public Vector4 rect; }
        readonly Stack<Step> stack = new Stack<Step>(64);
        static readonly Vector4 Full = new Vector4(-1f, -1f, 1f, 1f);
        readonly Vector4[] poly = new Vector4[8], clipped = new Vector4[8];
        int frame, lastCell = -1;
        Camera backdrop;   // 지우기 색을 안개색으로 맞춰 둔 카메라

        void Awake()
        {
            Instance = this;
            var links = new List<int>[cells.Length];
            var movers = new List<Transform>();
            for (int i = 0; i < cells.Length; i++)
            {
                var c = cells[i];
                links[i] = new List<int>();
                var rs = new List<Renderer>(); var ps = new List<ReflectionProbe>();
                foreach (var t in c.roots)
                {
                    if (!t) continue;
                    // 움직이는 것(괴물, 들고 나갈 수 있는 물건)의 렌더러는 칸 목록에 넣지 않는다. 넣으면 다른 칸으로 나간 뒤에도 "처음 놓인 칸"을 따라 꺼져서,
                    // 방이 꺼진 동안 복도를 걸어오는 괴물이 보이지 않는다. 목록에 없는 것은 늘 그려진다
                    movers.Clear();
                    Movers<UnityEngine.AI.NavMeshAgent>(t, movers); Movers<CharacterController>(t, movers); Movers<Animator>(t, movers); Movers<Rigidbody>(t, movers);
                    foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                        if (!(r is SkinnedMeshRenderer) && !Under(r.transform, movers)) rs.Add(r);
                    ps.AddRange(t.GetComponentsInChildren<ReflectionProbe>(true));
                }
                c.renderers = rs.ToArray(); c.probes = ps.ToArray();
                c.shown = true; c.until = 0f; c.frame = -1;
                if (c.follow) c.followStart = c.follow.position;
            }
            for (int i = 0; i < gates.Length; i++)
            {
                var g = gates[i];
                if (g.a >= 0 && g.a < cells.Length) links[g.a].Add(i);
                if (g.b >= 0 && g.b < cells.Length) links[g.b].Add(i);
                int n = g.leaves != null ? g.leaves.Length : 0;
                g.closedPos = new Vector3[n]; g.closedRot = new Quaternion[n];
                for (int k = 0; k < n; k++)
                    if (g.leaves[k]) { g.closedPos[k] = g.leaves[k].localPosition; g.closedRot[k] = g.leaves[k].localRotation; }
                g.renderers = g.look ? g.look.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>();
                g.shown = true;
            }
            for (int i = 0; i < cells.Length; i++) cells[i].gates = links[i].ToArray();
        }

        // 뿌리 밑에서 T 가 달린 물체를 "움직이는 것"으로 적는다 (그 물체와 자식의 렌더러를 칸 목록에서 빼려고)
        static void Movers<T>(Transform root, List<Transform> list) where T : Component
        {
            foreach (var m in root.GetComponentsInChildren<T>(true)) list.Add(m.transform);
        }

        static bool Under(Transform t, List<Transform> movers)
        {
            foreach (var m in movers) if (t.IsChildOf(m)) return true;   // 자기 자신이어도 true
            return false;
        }

        void Start()
        {
            // 카메라 지우기 색은 첫 화면보다, 그리고 다른 스크립트의 첫 LateUpdate 보다 먼저 맞춘다 (거울 Mirror 는 처음 켜질 때 보는 카메라의 값을 베껴 간다).
            // MarketPlayer.Awake 가 카메라를 잡은 뒤여야 하므로 Awake 가 아니라 여기서 한다. 이때 카메라가 없으면 LateUpdate 가 나중에 맞춘다
            var cam = FindCamera();
            if (cam) Backdrop(cam);

            // items 를 끄는 방식에 따라 나눈다. 주울 수 있는 물건(퓨즈)은 물체째 꺼 두면 테스트 도구(F9)의 "퓨즈 다 모으기"와 감시 AI 가 못 찾으므로(둘 다 켜진 물체만 찾는다) 그리기와 빛만 끈다.
            // 그 밖의 것(엘리베이터 칸 조명)은 전처럼 물체째 끈다: UniElevator 가 그 빛의 enabled 를 따로 켜고 끄므로 여기서 건드리면 부딪힌다.
            // Awake 가 아니라 여기서 모으는 까닭: 퓨즈 겉모습을 바꿔 끼우는 FuseModel 이 씬이 열린 직후(Awake 뒤, Start 앞)에 돌 수 있다
            var objects = new List<GameObject>(); var rs = new List<Renderer>(); var ls = new List<Light>();
            foreach (var c in cells)
            {
                objects.Clear(); rs.Clear(); ls.Clear();
                if (c.items != null)
                    foreach (var item in c.items)
                    {
                        if (!item) continue;
                        if (!item.GetComponentInChildren<MarketInteractable>(true)) { objects.Add(item); continue; }
                        rs.AddRange(item.GetComponentsInChildren<Renderer>(true));
                        foreach (var l in item.GetComponentsInChildren<Light>(true)) if (l.enabled) ls.Add(l);   // 처음부터 꺼 둔 빛은 켜지 않게 뺀다
                    }
                c.itemObjects = objects.ToArray(); c.itemRenderers = rs.ToArray(); c.itemLights = ls.ToArray();
            }
        }

        // 이 맵에는 하늘이 없어서, 카메라가 '하늘'로 지우게 돼 있으면(플레이어 프리팹 값) 아무것도 안 그려진 자리에 카메라 배경색인 파랑이 그대로 나온다.
        // 캄캄한 복도에서 꺼진 방이 비치는 닫힌 문의 유리창이 파랗게 빛나지 않게, 먼 곳이 묻히는 안개색 한 가지로 지운다 (프리팹은 건드리지 않고 이 맵에서만)
        void Backdrop(Camera cam)
        {
            backdrop = cam;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fog ? RenderSettings.fogColor : Color.black;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>이 자리가 들어 있는 칸 번호 (없으면 -1). pad 만큼 넓혀서 본다.</summary>
        public int CellAt(Vector3 p, float pad = 0f)
        {
            if (lastCell >= 0 && lastCell < cells.Length && Inside(cells[lastCell], p, pad)) return lastCell;
            for (int i = 0; i < cells.Length; i++) if (Inside(cells[i], p, pad)) return i;
            return -1;
        }

        public bool IsShown(int cell) { return cell >= 0 && cell < cells.Length && cells[cell].shown; }

        static bool Inside(Cell c, Vector3 p, float pad)
        {
            if (c.follow) p -= c.follow.position - c.followStart;
            foreach (var b in c.boxes)
            {
                Vector3 d = p - b.center, e = b.extents;
                if (Mathf.Abs(d.x) <= e.x + pad && Mathf.Abs(d.y) <= e.y + pad && Mathf.Abs(d.z) <= e.z + pad) return true;
            }
            return false;
        }

        static Camera FindCamera()
        {
            var player = MarketPlayer.Instance;
            if (player && player.viewCamera && player.viewCamera.isActiveAndEnabled) return player.viewCamera;
            return Camera.main;
        }

        void LateUpdate()
        {
            var cam = FindCamera();
            if (!cam) return;
            if (cam != backdrop) Backdrop(cam);   // 시작할 때 카메라가 아직 없었거나, 보는 카메라가 바뀌었다
            frame++;
            float now = Time.unscaledTime;
            bool found = false;
            if (culling)
            {
                Vector3 eye = cam.transform.position;
                int home = CellAt(eye);
                CameraCell = home;
                if (home >= 0) lastCell = home;
                // 문턱(벽 두께)에 서 있을 수 있으니 조금 넓혀서 닿는 칸을 모두 출발점으로 삼는다
                for (int i = 0; i < cells.Length; i++)
                    if (i == home || Inside(cells[i], eye, 0.35f)) { Visit(i, Full); found = true; }
                if (found) Flood(cam, eye);
            }

            int shown = 0; bool changed = false;
            foreach (var c in cells)
            {
                if (!found || c.frame == frame) c.until = now + keepSeconds;
                bool on = now <= c.until;
                if (on) shown++;
                if (on != c.shown) { Set(c, on); changed = true; }
                if (c.items != null && c.items.Length > 0 && c.itemsOff == on && Time.timeSinceLevelLoad > 2f)   // 처음 2초는 켜 둔다: 퓨즈가 바닥에 자리를 잡을 시간
                {
                    c.itemsOff = !on;
                    foreach (var i in c.itemObjects) if (i) i.SetActive(on);
                    // 주울 수 있는 물건(퓨즈)은 물체를 켜 둔 채 그리기와 빛만 끈다 (까닭은 Start 에)
                    foreach (var r in c.itemRenderers) if (r) r.forceRenderingOff = !on;
                    foreach (var l in c.itemLights) if (l) l.enabled = on;
                }
            }
            foreach (var g in gates)
            {
                bool on = (g.a >= 0 && cells[g.a].shown) || (g.b >= 0 && cells[g.b].shown);
                if (on == g.shown) continue;
                g.shown = on;
                foreach (var r in g.renderers) if (r) r.forceRenderingOff = !on;
            }
            VisibleCells = shown;
            if (changed) Version++;
        }

        static void Set(Cell c, bool on)
        {
            c.shown = on;
            foreach (var r in c.renderers) if (r) r.forceRenderingOff = !on;
            foreach (var p in c.probes) if (p) p.enabled = on;
        }

        // 이 칸의 화면 범위 rect 를 새로 훑어야 하면 쌓는다
        void Visit(int i, Vector4 r)
        {
            var c = cells[i];
            if (c.frame == frame)
            {
                Vector4 s = c.seen;
                if (r.x >= s.x - 0.001f && r.y >= s.y - 0.001f && r.z <= s.z + 0.001f && r.w <= s.w + 0.001f) return;
                r = new Vector4(Mathf.Min(r.x, s.x), Mathf.Min(r.y, s.y), Mathf.Max(r.z, s.z), Mathf.Max(r.w, s.w));
            }
            c.frame = frame; c.seen = r;
            stack.Push(new Step { cell = i, rect = r });
        }

        void Flood(Camera cam, Vector3 eye)
        {
            Matrix4x4 vp = cam.projectionMatrix * cam.worldToCameraMatrix;
            int guard = 0;
            while (stack.Count > 0 && guard++ < 4000)
            {
                var s = stack.Pop();
                foreach (int gi in cells[s.cell].gates)
                {
                    var g = gates[gi];
                    int to = g.a == s.cell ? g.b : g.a;
                    if (to < 0 || to >= cells.Length || !Open(g, eye)) continue;
                    Vector4 r;
                    // 눈이 들어 있는 칸(출발 칸)에서 나가는 상자 통로(계단)는 화면에 걸리는지 따지지 않고 연다. 계단 참의 천장과 윗 계단 밑면은 위층 칸의 것인데,
                    // 통로 상자(오르내리는 길 위)를 등지고 서면 그 칸이 꺼져 머리 위가 뚫려 보였다. 바로 위·아래 칸은 늘 켜진다. 그 칸에는 화면 전체 범위를 넘기므로, 그 칸에서 나가는 통로(위·아래층 복도로 트인 곳, 다음 계단)는 계단 상자 범위가 아니라 화면 전체로 따진다 (그만큼 위·아래층 칸이 더 켜질 수 있다)
                    if (g.depth.sqrMagnitude > 0.000001f && Inside(cells[s.cell], eye, 0.35f)) r = Full;
                    else if (!ScreenRect(g, vp, eye, out r)) continue;
                    r.x = Mathf.Max(r.x, s.rect.x); r.y = Mathf.Max(r.y, s.rect.y);
                    r.z = Mathf.Min(r.z, s.rect.z); r.w = Mathf.Min(r.w, s.rect.w);
                    if (r.x >= r.z || r.y >= r.w) continue;
                    Visit(to, r);
                }
            }
            stack.Clear();
        }

        static bool Open(Gate g, Vector3 eye)
        {
            if (g.always) return true;
            if (g.peek > 0f && (eye - g.center).sqrMagnitude < g.peek * g.peek) return true;
            for (int i = 0; i < g.leaves.Length; i++)
            {
                var t = g.leaves[i];
                if (!t) continue;
                if ((t.localPosition - g.closedPos[i]).sqrMagnitude > 0.00001f) return true;
                if (Mathf.Abs(Quaternion.Dot(t.localRotation, g.closedRot[i])) < 0.99999f) return true;
            }
            return false;
        }

        // 통로가 화면에서 차지하는 범위. 화면 밖이거나 등 뒤면 false
        bool ScreenRect(Gate g, Matrix4x4 vp, Vector3 eye, out Vector4 rect)
        {
            rect = Full;
            Vector3 d = eye - g.center;
            float hw = g.right.magnitude, hh = g.up.magnitude, hd = g.depth.magnitude;
            if (hd > 0.001f) return BoxRect(g, vp, d, hw, hh, hd, out rect);
            Vector3 n = Vector3.Cross(g.right, g.up).normalized;
            // 통로 바로 앞·안: 화면 전체로 본다
            if (Mathf.Abs(Vector3.Dot(d, n)) < 0.5f && Mathf.Abs(Vector3.Dot(d, g.right) / hw) < hw + 0.3f && Mathf.Abs(Vector3.Dot(d, g.up) / hh) < hh + 0.4f) return true;

            poly[0] = Clip(vp, g.center - g.right - g.up); poly[1] = Clip(vp, g.center - g.right + g.up);
            poly[2] = Clip(vp, g.center + g.right + g.up); poly[3] = Clip(vp, g.center + g.right - g.up);
            const float near = 0.02f;
            int count = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector4 a = poly[i], b = poly[(i + 1) & 3];
                bool ia = a.w > near, ib = b.w > near;
                if (ia) clipped[count++] = a;
                if (ia != ib) clipped[count++] = Vector4.Lerp(a, b, (near - a.w) / (b.w - a.w));
            }
            if (count == 0) return false;
            float x0 = 9f, y0 = 9f, x1 = -9f, y1 = -9f;
            for (int i = 0; i < count; i++)
            {
                float x = clipped[i].x / clipped[i].w, y = clipped[i].y / clipped[i].w;
                x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
            }
            const float pad = 0.03f;   // 화면 흔들림 몫
            rect = new Vector4(Mathf.Max(-1f, x0 - pad), Mathf.Max(-1f, y0 - pad), Mathf.Min(1f, x1 + pad), Mathf.Min(1f, y1 + pad));
            return rect.x < rect.z && rect.y < rect.w;
        }

        // 상자 모양 통로: 여덟 꼭짓점이 화면에서 차지하는 범위. 일부가 등 뒤에 걸치면 화면 전체로 본다
        static bool BoxRect(Gate g, Matrix4x4 vp, Vector3 d, float hw, float hh, float hd, out Vector4 rect)
        {
            rect = Full;
            if (Mathf.Abs(Vector3.Dot(d, g.right) / hw) < hw + 0.4f && Mathf.Abs(Vector3.Dot(d, g.up) / hh) < hh + 0.4f && Mathf.Abs(Vector3.Dot(d, g.depth) / hd) < hd + 0.4f) return true;
            int behind = 0;
            float x0 = 9f, y0 = 9f, x1 = -9f, y1 = -9f;
            for (int i = 0; i < 8; i++)
            {
                Vector4 c = Clip(vp, g.center + ((i & 1) == 0 ? -g.right : g.right) + ((i & 2) == 0 ? -g.up : g.up) + ((i & 4) == 0 ? -g.depth : g.depth));
                if (c.w <= 0.02f) { behind++; continue; }
                float x = c.x / c.w, y = c.y / c.w;
                x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
            }
            if (behind == 8) return false;
            if (behind > 0) return true;
            rect = new Vector4(Mathf.Max(-1f, x0 - 0.03f), Mathf.Max(-1f, y0 - 0.03f), Mathf.Min(1f, x1 + 0.03f), Mathf.Min(1f, y1 + 0.03f));
            return rect.x < rect.z && rect.y < rect.w;
        }

        static Vector4 Clip(Matrix4x4 m, Vector3 p) { return m * new Vector4(p.x, p.y, p.z, 1f); }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.5f);
            foreach (var c in cells) foreach (var b in c.boxes) Gizmos.DrawWireCube(b.center, b.size);
            foreach (var g in gates)
            {
                Gizmos.color = g.always ? Color.green : Color.yellow;
                Vector3 a = g.center - g.right - g.up, b = g.center - g.right + g.up, c = g.center + g.right + g.up, d = g.center + g.right - g.up;
                Gizmos.DrawLine(a, b); Gizmos.DrawLine(b, c); Gizmos.DrawLine(c, d); Gizmos.DrawLine(d, a);
            }
        }
#endif
    }
}
