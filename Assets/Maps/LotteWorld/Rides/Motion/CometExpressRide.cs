// CometExpressRide.cs - 혜성특급(매직아일랜드 MI38) 탑승.
//   승강장에 서 있는 차(Comet_Car_01~13) 좌석 가까이서 E → 앉음 → 안전바가 내려오고 그 차 한 대만 출발
//   → 트랙(CometPathData, 약 627 m)을 한 바퀴: 리프트는 천천히, 낮은 곳일수록 빠르게, 굽은 곳에서 회전판이 돎
//   → 승강장 제자리로 돌아와 멈추면 안전바가 올라가고 E 로 승강장에 내림.
//   전원(RideDirector.Active, 퓨즈를 다 모으면 켜짐)이 들어오기 전에는 출발하지 않는다.
// 씬에 붙일 필요 없음: 매직아일랜드 씬이 열리면 MI38 을 찾아 자동으로 붙는다 (Bootstrap).
// 소리: 안전바 철컥 → 출발 벨·덜컥 → 체인 리프트 딸깍 → 레일 굉음·바람(속도에 맞춤) → 브레이크 치익 (RideAudio, MagicIslandRides.cs).
// 축 맞추기: 블렌더 좌표 → MI38 루트 로컬 변환을 차·경로 표시점(Comet_PathMarker_*) 위치로 자동 판별 (FlumePath 와 같은 방식).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LotteWorld.Rides
{
    [DisallowMultipleComponent]
    public class CometExpressRide : MonoBehaviour
    {
        [Header("속도 (m/s)")]
        [Tooltip("평지 기본 속도")] public float cruiseSpeed = 6f;
        [Tooltip("오르막(체인 리프트) 속도")] public float liftSpeed = 2.2f;
        [Tooltip("가장 낮은 곳 최고 속도")] public float maxSpeed = 14f;
        [Tooltip("높이 1 m 내려갈 때마다 더해지는 속도")] public float speedPerMeterDrop = 1.6f;
        [Tooltip("가속·감속 (m/s²)")] public float accel = 3.5f;
        [Tooltip("승강장 들어올 때 속도")] public float stationSpeed = 1.4f;
        [Tooltip("이만큼 남으면 승강장 속도로 줄이기 시작 (m)")] public float brakeDistance = 28f;

        [Header("탑승")]
        [Tooltip("좌석까지 거리 (m)")] public float interactDistance = 1.8f;
        [Tooltip("앉고 나서 출발까지 (초): 안전바가 내려오는 시간 포함")] public float dispatchDelay = 2.5f;
        [Tooltip("앉았을 때 플레이어 루트 위치 (좌석점 기준: x 옆, y 위, z 앞)")] public Vector3 seatedOffset = new Vector3(0f, -0.55f, 0.05f);
        [Tooltip("안전바가 열릴 때 각도 (도)")] public float lapBarOpenAngle = 70f;
        public bool showPrompt = true;

        [Header("회전판 (스피닝 코스터)")]
        [Tooltip("굽은 곳에서 회전판이 도는 세기")] public float spinGain = 1.6f;
        [Tooltip("회전판 최고 회전 속도 (도/초)")] public float maxSpinRate = 160f;

        [Tooltip("Scene 뷰에 트랙 선 그리기")] public bool drawGizmo = true;

        // ── 트랙 (MI38 루트 로컬) ──
        Vector3[] P; float[] S; float L; Vector3 upL = Vector3.up;
        bool ready;

        // ── 차 ──
        class Car
        {
            public Transform root, turntable, lapBar, seatL, seatR;
            public float home;          // 승강장 제자리 (트랙 거리)
            public float lift;          // 레일 가운데 → 차 피벗 높이
            public Quaternion q0;       // 트랙 자세 → 차 자세
            public Vector3 homePos; public Quaternion homeRot;
            public Quaternion turntable0, lapBar0;
            public Vector3 lapBarAxisLocal;   // 안전바 경첩 축 (안전바 부모 로컬)
        }
        readonly List<Car> cars = new List<Car>();

        enum State { Parked, Boarding, Running, Arrived }
        State state = State.Parked;
        readonly RideAudio sfx = new RideAudio();
        Transform sfxAt; int rollLoop = -1, chainLoop = -1, windLoop = -1; bool brakeSaid;
        Car riding; float s, v, timer, spin, spinRate, lapBarT = 1f;   // lapBarT: 1 = 열림, 0 = 닫힘
        int nearCar = -1; Transform nearSeat;

        // ── 플레이어 ──
        Transform player, oldParent; CharacterController cc; Rigidbody rb; bool rbWasKinematic;
        readonly List<Behaviour> autoOff = new List<Behaviour>();
        string hint; float hintUntil;

        // ───────────────────────── 자동으로 붙이기 ─────────────────────────

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            for (int i = 0; i < SceneManager.sceneCount; i++) Attach(SceneManager.GetSceneAt(i));
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Attach(scene); }

        static void Attach(Scene scene)
        {
            if (!scene.isLoaded) return;
            foreach (var go in scene.GetRootGameObjects())
            {
                var car = FindDeep(go.transform, "Comet_Car_01");
                if (car == null || car.parent == null) continue;
                var root = car.parent;   // FBX 루트(MI38). 차·경로 표시점이 바로 아래에 있음
                if (!root.GetComponent<CometExpressRide>()) root.gameObject.AddComponent<CometExpressRide>();
            }
        }

        // ───────────────────────── 준비 ─────────────────────────

        void Start() { Build(); }

        // 블렌더 위치를 아는 기준점 (MI38.fbx 에서 읽은 값)
        static readonly string[] RefNames = { "Comet_Car_01", "Comet_Car_13", "Comet_PathMarker_B", "Comet_PathMarker_C", "Comet_PathMarker_Up", "Comet_Car_07" };
        static readonly Vector3[] RefBlender =
        {
            new Vector3(-146.5f, 82.95f, -9.07f), new Vector3(-146.5f, 61.64f, -9.1f), new Vector3(-152.46f, 94.09f, -3.81f),
            new Vector3(-170.98f, 70.41f, -8.86f), new Vector3(-146.5f, 62.0f, -8.1f), new Vector3(-146.5f, 71.95f, -9.1f),
        };

        static Vector3 MapP(Vector3 b, int[] perm, int sign)
        {
            var o = new Vector3();
            float[] src = { (sign & 1) != 0 ? -b.x : b.x, (sign & 2) != 0 ? -b.y : b.y, (sign & 4) != 0 ? -b.z : b.z };
            for (int k = 0; k < 3; k++) o[perm[k]] = src[k];
            return o;
        }

        void Build()
        {
            ready = false;
            // 기준점: 블렌더 좌표 ↔ 루트 로컬
            var bl = new List<Vector3>(); var lo = new List<Vector3>();
            for (int i = 0; i < RefNames.Length; i++)
            {
                var t = FindDeep(transform, RefNames[i]);
                if (t) { bl.Add(RefBlender[i]); lo.Add(transform.InverseTransformPoint(t.position)); }
            }
            if (bl.Count < 4) { Debug.LogWarning("[CometExpress] 기준점(차·경로 표시점)을 못 찾음 → 탑승 끔"); enabled = false; return; }

            // 축 순서 6 × 부호 8 중, 크기·이동까지 맞췄을 때 기준점과 가장 잘 겹치는 것
            int[][] perms = { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } };
            float best = float.MaxValue; int[] bp = perms[0]; int bs = 0; float bScale = 1f; Vector3 bT = Vector3.zero;
            foreach (var pm in perms)
                for (int sg = 0; sg < 8; sg++)
                {
                    var q = new Vector3[bl.Count]; Vector3 mq = Vector3.zero, mr = Vector3.zero;
                    for (int i = 0; i < bl.Count; i++) { q[i] = MapP(bl[i], pm, sg); mq += q[i]; mr += lo[i]; }
                    mq /= bl.Count; mr /= bl.Count;
                    float num = 0f, den = 0f;
                    for (int i = 0; i < bl.Count; i++) { num += Vector3.Dot(q[i] - mq, lo[i] - mr); den += (q[i] - mq).sqrMagnitude; }
                    float sc = den > 1e-6f ? num / den : 0f;
                    if (sc <= 0f) continue;
                    Vector3 tr = mr - sc * mq; float err = 0f;
                    for (int i = 0; i < bl.Count; i++) err += (sc * q[i] + tr - lo[i]).sqrMagnitude;
                    if (err < best) { best = err; bp = pm; bs = sg; bScale = sc; bT = tr; }
                }
            float rms = Mathf.Sqrt(best / bl.Count);
            if (rms > 0.5f * Mathf.Max(1f, bScale)) { Debug.LogWarning($"[CometExpress] 축을 못 맞춤 (오차 {rms:0.00}) → 탑승 끔"); enabled = false; return; }

            var B = CometPathData.Blender; int n = B.Length / 3;
            P = new Vector3[n]; S = new float[n + 1];
            for (int i = 0; i < n; i++) P[i] = bScale * MapP(new Vector3(B[3 * i], B[3 * i + 1], B[3 * i + 2]), bp, bs) + bT;
            for (int i = 0; i < n; i++) S[i + 1] = S[i] + Vector3.Distance(P[i], P[(i + 1) % n]);
            L = S[n];
            upL = transform.InverseTransformDirection(Vector3.up).normalized;

            // 차
            cars.Clear();
            for (int i = 1; i <= 30; i++)
            {
                var r = FindDeep(transform, "Comet_Car_" + i.ToString("00"));
                if (r == null) { if (i > 13) break; continue; }
                var c = new Car
                {
                    root = r,
                    turntable = FindDeep(r, r.name + "_Turntable"),
                    lapBar = FindDeep(r, r.name + "_LapBar"),
                    seatL = FindDeep(r, r.name + "_SeatPoint_L"),
                    seatR = FindDeep(r, r.name + "_SeatPoint_R"),
                    homePos = r.position, homeRot = r.rotation,
                };
                Vector3 lp = transform.InverseTransformPoint(r.position);
                c.home = Project(lp);
                c.lift = Vector3.Dot(lp - PointAt(c.home), upL);
                c.q0 = Quaternion.Inverse(Frame(c.home)) * r.rotation;
                if (c.turntable) c.turntable0 = c.turntable.localRotation;
                if (c.lapBar)
                {
                    c.lapBar0 = c.lapBar.localRotation;
                    // 경첩 축 = 차의 옆 방향 (좌석 L→R), 안전바 부모 로컬로
                    Vector3 side = c.seatL && c.seatR ? (c.seatR.position - c.seatL.position) : r.right;
                    c.lapBarAxisLocal = c.lapBar.parent.InverseTransformDirection(side.normalized);
                    // 열리는 방향: 두 방향으로 돌려 보고 안전바 메시가 위로 올라가는 쪽
                    var bar = c.lapBar.GetComponentInChildren<Renderer>();
                    if (bar)
                    {
                        SetLapBar(c, 1f); float up1 = bar.bounds.center.y;
                        c.lapBarAxisLocal = -c.lapBarAxisLocal; SetLapBar(c, 1f); float up2 = bar.bounds.center.y;
                        if (up1 > up2) c.lapBarAxisLocal = -c.lapBarAxisLocal;
                    }
                    SetLapBar(c, 1f);   // 서 있는 차는 안전바가 열려 있음
                }
                cars.Add(c);
            }
            if (cars.Count == 0) { Debug.LogWarning("[CometExpress] 차를 못 찾음 → 탑승 끔"); enabled = false; return; }
            ready = true;
            try
            {
                sfxAt = new GameObject("~Sfx_Car").transform; sfxAt.SetParent(transform, false); sfxAt.position = cars[0].root.position;
                rollLoop = sfx.Add(sfxAt, "ride_roll_loop", 0.95f, 3f, 70f);
                chainLoop = sfx.Add(sfxAt, "ride_chain_loop", 0.9f, 3f, 50f);
                windLoop = sfx.Add(sfxAt, "ride_wind_loop", 0.75f, 1f, 5f, false);
            }
            catch (System.Exception e) { Debug.LogWarning("[CometExpress] 소리 준비 실패: " + e.Message); }
            float lowY = float.MaxValue, highY = float.MinValue;
            foreach (var p in P) { float y = transform.TransformPoint(p).y; lowY = Mathf.Min(lowY, y); highY = Mathf.Max(highY, y); }
            topY = highY; bottomY = lowY;
            Debug.Log($"[CometExpress] 트랙 {n}점, 길이 {L:0} m, 차 {cars.Count}대, 축 {bp[0]}{bp[1]}{bp[2]} 부호 {bs} 배율 {bScale:0.###}, 기준점 오차 {rms:0.00} m, 높이 {lowY:0.0}~{highY:0.0} m (세상)");
        }

        float topY, bottomY;

        // ───────────────────────── 트랙 계산 ─────────────────────────

        Vector3 PointAt(float d)
        {
            d = Mathf.Repeat(d, L); int n = P.Length;
            int lo = 0, hi = n;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (S[mid] <= d) lo = mid; else hi = mid; }
            float f = (d - S[lo]) / Mathf.Max(1e-4f, S[lo + 1] - S[lo]);
            return Vector3.Lerp(P[lo], P[(lo + 1) % n], f);
        }

        // 루트 로컬 점 → 가장 가까운 트랙 거리
        float Project(Vector3 lp)
        {
            int n = P.Length; float bestD = float.MaxValue, bestS = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = P[i], b = P[(i + 1) % n], ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(lp - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                float d = (a + ab * t - lp).sqrMagnitude;
                if (d < bestD) { bestD = d; bestS = S[i] + (S[i + 1] - S[i]) * t; }
            }
            return bestS;
        }

        Vector3 TangentL(float d) { Vector3 t = PointAt(d + 0.9f) - PointAt(d - 0.9f); return t.sqrMagnitude > 1e-6f ? t.normalized : Vector3.forward; }

        // 차 자세: 앞뒤 바퀴를 트랙에 두고 진행 방향을 봄 (위 = 세상 위)
        Quaternion Frame(float d) { return Quaternion.LookRotation(transform.TransformDirection(TangentL(d)), Vector3.up); }

        void Place(Car c, float d)
        {
            Vector3 p = PointAt(d) + upL * c.lift;
            c.root.SetPositionAndRotation(transform.TransformPoint(p), Frame(d) * c.q0);
        }

        // 수평으로 얼마나 굽었는지 (도/m, 부호 = 좌우)
        float TurnRate(float d)
        {
            Vector3 a = TangentL(d - 2f), b = TangentL(d + 2f);
            a = Vector3.ProjectOnPlane(a, upL); b = Vector3.ProjectOnPlane(b, upL);
            if (a.sqrMagnitude < 1e-6f || b.sqrMagnitude < 1e-6f) return 0f;
            return Vector3.SignedAngle(a, b, upL) / 4f;
        }

        void SetLapBar(Car c, float open)
        {
            if (!c.lapBar) return;
            c.lapBar.localRotation = Quaternion.AngleAxis(-lapBarOpenAngle * open, c.lapBarAxisLocal) * c.lapBar0;
        }

        // ───────────────────────── 매 프레임 ─────────────────────────

        void Update()
        {
            if (!ready) return;
            var p = FindPlayer();
            float dt = Time.deltaTime;

            switch (state)
            {
                case State.Parked:
                    FindNearSeat(p);
                    if (nearCar >= 0 && InteractPressed())
                    {
                        if (!RideDirector.Active) Hint("전원이 들어오지 않았다. " + OutOfService.GameNames.CometRide + "가 움직이지 않는다.");
                        else Board(p, cars[nearCar], nearSeat);
                    }
                    break;

                case State.Boarding:
                    timer += dt;
                    lapBarT = Mathf.MoveTowards(lapBarT, 0f, dt / 1.2f);
                    SetLapBar(riding, Mathf.SmoothStep(0f, 1f, lapBarT));
                    if (InteractPressed() && timer > 0.3f) { Leave(p); break; }   // 출발 전에는 내릴 수 있음
                    if (timer >= dispatchDelay)
                    {
                        state = State.Running; s = riding.home; v = 0f; spin = 0f; spinRate = 0f; brakeSaid = false;
                        RideAudio.Shot("ride_bell", riding.root.position + Vector3.up * 2.5f, 0.6f, 0.97f, 45f);
                        RideAudio.Shot("ride_start_clunk", riding.root.position, 0.8f, 1f, 45f);
                    }
                    break;

                case State.Running:
                    Run(dt);
                    break;

                case State.Arrived:
                    lapBarT = Mathf.MoveTowards(lapBarT, 1f, dt / 1.0f);
                    SetLapBar(riding, Mathf.SmoothStep(0f, 1f, lapBarT));
                    if (lapBarT >= 1f && InteractPressed()) Leave(p);
                    break;
            }
            sfx.Tick(dt);
        }

        void Run(float dt)
        {
            float end = riding.home + L;                // 한 바퀴 돌아 제자리
            float left = end - s;
            float y = transform.TransformPoint(PointAt(s)).y;
            float slope = (transform.TransformPoint(PointAt(s + 1.5f)).y - transform.TransformPoint(PointAt(s - 1.5f)).y) / 3f;

            float target;
            if (slope > 0.05f) target = liftSpeed;                                                     // 체인 리프트
            else target = Mathf.Clamp(cruiseSpeed + (topY - y) * speedPerMeterDrop, cruiseSpeed, maxSpeed); // 낮을수록 빠르게
            if (s - riding.home < 6f) target = Mathf.Min(target, stationSpeed + (s - riding.home) * 0.4f);  // 승강장 출발
            if (left < brakeDistance) target = Mathf.Min(target, Mathf.Lerp(stationSpeed * 0.35f, cruiseSpeed, left / brakeDistance));
            float a = target > v ? accel : accel * 1.6f;
            if (slope < -0.12f) a *= 2.2f;                                                             // 급강하는 빨리 붙음
            v = Mathf.MoveTowards(v, target, a * dt);
            s += Mathf.Max(0.15f, v) * dt;

            // 소리 (탄 차를 따라다님)
            if (sfxAt) sfxAt.position = riding.root.position;
            sfx.Set(rollLoop, Mathf.Clamp01(v / 8f), 0.55f + v / 16f);
            if (slope > 0.05f) sfx.Set(chainLoop, 1f, 0.9f + 0.1f * v / Mathf.Max(0.1f, liftSpeed));
            sfx.Set(windLoop, Mathf.Clamp01((v - 2.5f) / 11f), 0.8f + v / 40f);
            if (!brakeSaid && left < brakeDistance) { brakeSaid = true; RideAudio.Shot("ride_brake_hiss", riding.root.position, 0.9f, 0.9f, 45f); }

            // 회전판: 굽은 곳의 원심력으로 돌고 천천히 잦아듦. 승강장에 가까워지면 정면으로 돌아옴
            if (riding.turntable)
            {
                float push = -TurnRate(s) * v * spinGain * 10f;
                spinRate = Mathf.Clamp(spinRate + push * dt - spinRate * 0.35f * dt, -maxSpinRate, maxSpinRate);
                spin += spinRate * dt;
                if (left < brakeDistance)
                {
                    spinRate = Mathf.MoveTowards(spinRate, 0f, 90f * dt);
                    float back = Mathf.DeltaAngle(spin, 0f);
                    spin += back * Mathf.Clamp01(dt * (1.5f - left / brakeDistance) * 2f);
                }
                // 회전축 = 트랙 기준 위 (FBX 루트가 누워 있어 차 Transform 의 up 은 옆을 가리키므로 쓰지 않음)
                Vector3 axis = riding.turntable.parent.InverseTransformDirection(Frame(s) * Vector3.up);
                riding.turntable.localRotation = Quaternion.AngleAxis(spin, axis) * riding.turntable0;
            }

            if (s >= end)
            {
                s = end; v = 0f; state = State.Arrived;
                RideAudio.Shot("ride_lapbar_lock", riding.root.position, 0.6f, 0.85f, 20f);   // 안전바 풀림
                if (riding.turntable) riding.turntable.localRotation = riding.turntable0;
                Hint(OutOfService.GameNames.CometRide + "가 승강장에 멈췄다. 안전바가 올라간다.");
            }
            Place(riding, s);
        }

        void FindNearSeat(Transform p)
        {
            nearCar = -1; nearSeat = null;
            if (p == null) return;
            float k = Mathf.Abs(transform.lossyScale.y); if (k < 1e-3f) k = 1f;
            float best = interactDistance * k * interactDistance * k;
            for (int i = 0; i < cars.Count; i++)
                foreach (var seat in new[] { cars[i].seatL, cars[i].seatR })
                {
                    if (!seat) continue;
                    if (p.position.y < seat.position.y - 2.0f * k) continue;   // 아래층(트랙 바닥)에서는 못 탐
                    float d = Mathf.Min((seat.position - p.position).sqrMagnitude, (seat.position - (p.position + Vector3.up)).sqrMagnitude);
                    if (d < best) { best = d; nearCar = i; nearSeat = seat; }
                }
        }

        // ───────────────────────── 앉기·내리기 (RideSeats 와 같은 방식) ─────────────────────────

        void Board(Transform p, Car c, Transform seat)
        {
            riding = c; state = State.Boarding; timer = 0f; lapBarT = 1f;
            oldParent = p.parent;
            cc = p.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
            rb = p.GetComponent<Rigidbody>(); if (rb) { rbWasKinematic = rb.isKinematic; rb.isKinematic = true; }
            autoOff.Clear();
            foreach (var b in p.GetComponents<MonoBehaviour>())
            {
                if (!b || !b.enabled || b == this) continue;
                string n = b.GetType().Name;
                if ((n.Contains("Move") || n.Contains("Locomotion") || n.Contains("Controller")) && !n.Contains("Camera") && !n.Contains("Look")
                    && !n.Contains("Flash") && !n.Contains("Light") && !n.Contains("Audio") && !n.Contains("Health") && !n.Contains("Inventory"))
                { b.enabled = false; autoOff.Add(b); }
            }
            Vector3 fwd = Vector3.ProjectOnPlane(transform.TransformDirection(TangentL(c.home)), Vector3.up);   // 차가 가는 쪽을 봄
            var rot = Quaternion.LookRotation(fwd.sqrMagnitude > 1e-6f ? fwd.normalized : Vector3.forward, Vector3.up);
            p.SetParent(seat, true);
            p.position = seat.position + rot * seatedOffset; p.rotation = rot;
            p.SendMessage("SetSeated", true, SendMessageOptions.DontRequireReceiver);
            RideAudio.Shot("ride_lapbar_lock", seat.position, 0.8f, 1f, 20f);
            Hint("안전바가 내려온다…");
            Debug.Log("[CometExpress] 탑승: " + seat.name);
        }

        void Leave(Transform p)
        {
            if (p == null || riding == null) { state = State.Parked; return; }
            Vector3 pos = ExitPoint(riding);
            p.SetParent(oldParent, true);
            Vector3 look = riding.root.position - pos; look.y = 0f;
            p.position = pos + Vector3.up * 0.05f;
            p.rotation = Quaternion.LookRotation(look.sqrMagnitude > 1e-4f ? -look.normalized : Vector3.forward, Vector3.up);
            if (cc) cc.enabled = true;
            if (rb) rb.isKinematic = rbWasKinematic;
            foreach (var b in autoOff) if (b) b.enabled = true;
            autoOff.Clear();
            p.SendMessage("SetSeated", false, SendMessageOptions.DontRequireReceiver);
            // 차는 제자리에 그대로 (한 바퀴 돌았으면 이미 제자리)
            riding.root.SetPositionAndRotation(riding.homePos, riding.homeRot);
            if (riding.turntable) riding.turntable.localRotation = riding.turntable0;
            SetLapBar(riding, 1f);
            sfx.StopAll();
            Debug.Log("[CometExpress] 내림");
            riding = null; state = State.Parked;
        }

        // 내리는 곳: 차 양옆 중 바닥이 좌석 높이에 가까운 쪽 (승강장 바닥). 못 찾으면 좌석 옆 1.4 m
        Vector3 ExitPoint(Car c)
        {
            Vector3 side = c.seatL && c.seatR ? (c.seatR.position - c.seatL.position) : c.root.right;
            side.y = 0f; side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right;
            Vector3 seatPos = c.seatL ? c.seatL.position : c.root.position;
            Vector3 bestPos = c.root.position + side * 1.4f; float bestScore = float.MaxValue;
            foreach (float sgn in new[] { 1f, -1f })
                for (float dist = 1.2f; dist <= 2.4f; dist += 0.4f)
                {
                    Vector3 probe = c.root.position + side * sgn * dist + Vector3.up * 2.0f;
                    if (!Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.normal.y < 0.8f) continue;
                    if (hit.collider.transform.IsChildOf(c.root)) continue;
                    float score = Mathf.Abs(hit.point.y - (seatPos.y - 0.5f));
                    if (score < bestScore) { bestScore = score; bestPos = hit.point; }
                }
            return bestPos;
        }

        // ───────────────────────── 기타 ─────────────────────────

        Transform FindPlayer()
        {
            if (player) return player;
            var go = GameObject.FindWithTag("Player");
            if (go) return player = go.transform;
            if (Camera.main) return player = Camera.main.transform.root;
            return null;
        }

        static bool InteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return OutOfService.MarketControls.Pressed(OutOfService.MarketAction.Interact);   // 설정에서 바꾼 키·게임패드 X 도 됨
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.E);
#else
            return false;
#endif
        }

        void Hint(string text)
        {
            hint = text; hintUntil = Time.time + 3f;
            OutOfService.HudMessage.Show(text);
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r) return r; }
            return null;
        }

        void OnGUI()
        {
            if (!showPrompt || !ready) return;
            string msg = null;
            if (state == State.Parked && nearCar >= 0) msg = RideDirector.Active ? "E : " + OutOfService.GameNames.CometRide + " 탑승" : "E : " + OutOfService.GameNames.CometRide + " (전원 꺼짐)";
            else if (state == State.Boarding) msg = "E : 내리기 (출발 전)";
            else if (state == State.Arrived && lapBarT >= 1f) msg = "E : 내리기";
            if (msg == null) return;
            var st = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(Screen.width / 2 - 170, Screen.height * 0.62f, 340, 40), OutOfService.Loc.T(msg), st);
        }

        void OnDrawGizmosSelected()
        {
            if (!drawGizmo || P == null) return;
            Gizmos.color = new Color(1f, 0.35f, 0.1f);
            for (int i = 0; i < P.Length; i++) Gizmos.DrawLine(transform.TransformPoint(P[i]), transform.TransformPoint(P[(i + 1) % P.Length]));
        }

        /// <summary>디버그: 지금 상태</summary>
        public string Status => state + (riding != null ? $" {riding.root.name} {s - riding.home:0}/{L:0} m {v:0.0} m/s" : "");
    }
}
