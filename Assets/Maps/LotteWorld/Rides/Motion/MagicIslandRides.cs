// MagicIslandRides.cs - 매직아일랜드 놀이기구 탑승 (MI34~MI42). 혜성특급(MI38)은 CometExpressRide 가 따로 맡는다.
//
//   좌석 가까이서 E → 앉음 → 잠시 뒤 한 번 운행 → 처음 자리로 돌아와 멈추면 E 로 내림 (탔던 자리로 돌아감).
//   전원(RideDirector.Active, 퓨즈를 다 모으면 켜짐)이 들어오기 전에는 움직이지 않는다. 출발 전에는 E 로 다시 내릴 수 있다.
//
//   MI34 자이로스윙   : 팔이 진자처럼 크게 흔들리고 곤돌라가 돎. 양쪽 발판은 내려감
//   MI35 쁘띠카       : 차 6대가 도로 레일을 따라 한 바퀴 (MagicIslandPathData.MI35)
//   MI36 자이로드롭   : 링이 탑 꼭대기까지 돌며 올라갔다가 뚝 떨어짐
//   MI37 판타지드림   : 다크라이드 차 10대가 레일을 따라 천천히 한 바퀴 (MI37)
//   MI39 자이로스핀   : 차가 U자 트랙을 오가며 원판이 돎. 양쪽 발판은 내려감
//   MI40 스톤익스프레스: 기차 5칸이 롤러코스터 레일을 한 바퀴 (MI40)
//   MI41 아크         : 팔 8개와 차가 가운데를 축으로 돎
//   MI42 에오스타워   : 곤돌라가 돌며 탑을 올라갔다 내려옴
//
// 소리: Sound/Resources/LotteWorldSfx/ride_*.wav (Tools/GenerateRideSfx.py 로 합성). 공통으로 안전바 철컥·출발 벨·덜컥·도착 브레이크,
//       타는 동안 속도에 맞춘 바람 소리. 놀이기구마다 체인·레일·윈치·모터·삐걱·전동차 소리를 움직임에 맞춰 크기·음 높이를 바꿔 낸다.
// 씬에 붙일 필요 없음: 매직아일랜드 씬이 열리면 이름(MI34 등)으로 찾아 자동으로 붙는다 (Bootstrap).
// 회전축·중심은 모델의 실제 위치(발판·트랙·부품 원점)로 시작할 때 정한다.
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using LotteWorld.Sound;

namespace LotteWorld.Rides
{
    // ───────────────────────── 소리 도우미 ─────────────────────────
    /// <summary>반복 소리 여러 개를 매 프레임 목표 크기·음 높이로 부드럽게 맞춤. Set 을 안 부른 프레임에는 0 으로 잦아든다</summary>
    public class RideAudio
    {
        class Loop { public AudioSource a; public float baseVol, vol, pitch = 1f; }
        readonly List<Loop> loops = new List<Loop>();
        public float fadePerSecond = 2.5f;

        /// <summary>at 에 반복 소리를 붙임. spatial=false 면 귀에 바로 (바람처럼 탄 사람만 듣는 소리)</summary>
        public int Add(Transform at, string clip, float volume = 1f, float minDist = 3f, float maxDist = 40f, bool spatial = true)
        {
            var c = LotteWorldSfx.Clip(clip);
            var a = LotteWorldSfx.Source(at.gameObject, c, true, 0f, minDist, maxDist, 90);
            if (!spatial) a.spatialBlend = 0f;
            loops.Add(new Loop { a = a, baseVol = volume });
            return loops.Count - 1;
        }

        /// <summary>이번 프레임 목표 (vol 0~1 은 Add 때 준 크기에 곱함)</summary>
        public void Set(int i, float vol, float pitch = 1f)
        {
            if (i < 0 || i >= loops.Count) return;
            loops[i].vol = Mathf.Max(loops[i].vol, Mathf.Clamp01(vol)); loops[i].pitch = pitch;
        }

        public void Tick(float dt)
        {
            foreach (var l in loops)
            {
                if (!l.a) continue;
                float target = l.vol * l.baseVol;
                l.a.volume = Mathf.MoveTowards(l.a.volume, target, fadePerSecond * dt);
                l.a.pitch = Mathf.Lerp(l.a.pitch, Mathf.Clamp(l.pitch, 0.3f, 2.5f), Mathf.Clamp01(dt * 4f));
                if (l.a.volume > 0.001f) { if (!l.a.isPlaying && l.a.clip) l.a.Play(); }
                else if (l.a.isPlaying) l.a.Stop();
                l.vol = 0f;
            }
        }

        public void StopAll() { foreach (var l in loops) if (l.a) { l.a.volume = 0f; l.a.Stop(); l.vol = 0f; } }

        /// <summary>한 번 나는 3D 소리</summary>
        public static void Shot(string clip, Vector3 pos, float volume = 1f, float pitch = 1f, float maxDist = 45f)
        {
            LotteWorldSfx.OneShot(LotteWorldSfx.Clip(clip), pos, volume, 3f, maxDist, pitch);
        }
    }

    // ───────────────────────── 공통: 앉기·운행·내리기 ─────────────────────────
    public abstract class SeatedRide : MonoBehaviour
    {
        [Header("탑승")]
        [Tooltip("좌석까지 거리 (m)")] public float interactDistance = 1.7f;
        [Tooltip("앉고 나서 출발까지 (초)")] public float dispatchDelay = 2.5f;
        [Tooltip("앉았을 때 플레이어 루트 위치 (좌석점 기준: x 옆, y 위, z 앞)")] public Vector3 seatedOffset = new Vector3(0f, -0.80f, 0.05f);   // 눈 = 좌석점 위 (y + 서 있는 눈높이 1.6)
        public bool showPrompt = true;

        protected abstract string RideName { get; }
        protected abstract bool IsSeat(Transform t);
        /// <summary>부품을 찾고 처음 자세를 기억. false 면 탑승을 끈다</summary>
        protected abstract bool Setup();
        /// <summary>운행 중 매 프레임. 운행이 끝났으면 true</summary>
        protected abstract bool Run(float elapsed, float dt);
        /// <summary>처음 자세로 되돌림</summary>
        protected abstract void ResetPose();
        /// <summary>앉았을 때 바라볼 방향 (세상). 기본: 놀이기구 가운데에서 바깥쪽</summary>
        protected virtual Vector3 SeatForward(Transform seat)
        {
            Vector3 f = seat.position - center; f.y = 0f;
            return f.sqrMagnitude > 1e-4f ? f.normalized : transform.forward;
        }

        protected Vector3 center;   // 바깥쪽을 정할 때 쓰는 가운데 (세상)
        protected readonly RideAudio sfx = new RideAudio();
        /// <summary>반복 소리를 붙이는 곳 (Setup 뒤에 불림)</summary>
        protected virtual void SetupSounds() { }
        /// <summary>지금 앉아 있는 좌석 (없으면 null)</summary>
        protected Transform Seat => seat;
        /// <summary>앉은 좌석이 움직이는 속도 (m/s, 부드럽게)</summary>
        protected float RiderSpeed { get; private set; }
        /// <summary>바깥에 둘 소리 자리 (놀이기구 루트는 멀리 있을 수 있어서 실제 위치에 빈 오브젝트를 만듦)</summary>
        protected Transform Anchor(string name, Vector3 world)
        {
            var go = new GameObject("~Sfx_" + name); go.transform.SetParent(transform, false); go.transform.position = world;
            return go.transform;
        }
        int windLoop = -1; Vector3 lastSeatPos;
        readonly List<Transform> seats = new List<Transform>();
        enum State { Idle, Boarding, Running, Arrived }
        State state = State.Idle;
        float timer, elapsed; Transform nearSeat, seat;
        bool ready;

        Transform player, oldParent; CharacterController cc; Rigidbody rb; bool rbWasKinematic;
        Vector3 exitPos; Quaternion exitRot;
        readonly List<Behaviour> autoOff = new List<Behaviour>();

        protected virtual void Start()
        {
            center = transform.position;
            if (!Setup()) { Debug.LogWarning($"[MagicIslandRides] {RideName}: 부품을 못 찾아 탑승을 끔"); enabled = false; return; }
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t != transform && IsSeat(t)) seats.Add(t);
            if (seats.Count == 0) { Debug.LogWarning($"[MagicIslandRides] {RideName}: 좌석을 못 찾아 탑승을 끔"); enabled = false; return; }
            ready = true;
            try
            {
                SetupSounds();
                windLoop = sfx.Add(transform, "ride_wind_loop", 0.5f, 1f, 5f, false);
            }
            catch (Exception e) { Debug.LogWarning($"[MagicIslandRides] {RideName}: 소리 준비 실패 {e.Message}"); }
            Debug.Log($"[MagicIslandRides] {RideName} 준비: 좌석 {seats.Count}");
        }

        protected virtual void Update()
        {
            if (!ready) return;
            var p = FindPlayer();
            float dt = Time.deltaTime;
            switch (state)
            {
                case State.Idle:
                    nearSeat = Near(p);
                    if (nearSeat && !RideInput.CanBoard(transform)) nearSeat = null;   // 조준한 물건·문이 있으면 E 는 그쪽
                    if (nearSeat && RideInput.Pressed)
                    {
                        if (!RideDirector.Active) Hint($"전원이 들어오지 않았다. {RideInput.IGa(RideName)} 움직이지 않는다.");
                        else Board(p, nearSeat);
                    }
                    break;
                case State.Boarding:
                    timer += dt;
                    if (RideInput.Pressed && timer > 0.3f) { Leave(p); break; }
                    if (timer >= dispatchDelay)
                    {
                        state = State.Running; elapsed = 0f; RiderSpeed = 0f; lastSeatPos = seat.position;
                        RideAudio.Shot("ride_bell", seat.position + Vector3.up * 2f, 0.35f, 0.97f, 40f);
                        RideAudio.Shot("ride_start_clunk", seat.position, 0.8f, 1f, 40f);
                    }
                    break;
                case State.Running:
                    elapsed += dt;
                    bool end = Run(elapsed, dt);
                    if (dt > 1e-5f)
                    {
                        RiderSpeed = Mathf.Lerp(RiderSpeed, Vector3.Distance(seat.position, lastSeatPos) / dt, Mathf.Clamp01(dt * 6f));
                        lastSeatPos = seat.position;
                    }
                    sfx.Set(windLoop, Mathf.Clamp01((RiderSpeed - 2.5f) / 14f), 0.8f + RiderSpeed / 45f);
                    if (end)
                    {
                        RideAudio.Shot("ride_brake_hiss", seat.position, 0.9f, 1f, 35f);
                        ResetPose(); state = State.Arrived; RiderSpeed = 0f; Hint($"{RideInput.IGa(RideName)} 멈췄다.");
                    }
                    break;
                case State.Arrived:
                    if (RideInput.Pressed) Leave(p);
                    break;
            }
            ShowPrompt();
            if (dt > 0f) sfx.Tick(dt);   // 일시정지 중에는 소리도 그대로 멈춰 둔다
        }

        Transform Near(Transform p)
        {
            if (p == null) return null;
            Transform best = null; float bd = interactDistance * interactDistance;
            foreach (var s in seats)
            {
                if (p.position.y < s.position.y - 2.2f) continue;
                float d = Mathf.Min((s.position - p.position).sqrMagnitude, (s.position - (p.position + Vector3.up)).sqrMagnitude);
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        void Board(Transform p, Transform s)
        {
            seat = s; state = State.Boarding; timer = 0f;
            exitPos = p.position; exitRot = p.rotation; oldParent = p.parent;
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
            var rot = Quaternion.LookRotation(SeatForward(s), Vector3.up);
            p.SetParent(s, true);
            p.position = s.position + rot * seatedOffset; p.rotation = rot;
            p.SendMessage("SetSeated", true, SendMessageOptions.DontRequireReceiver);
            if (OutOfService.MarketPlayer.Instance) OutOfService.MarketPlayer.Instance.SetSeatExit(() => Leave(p));
            RideAudio.Shot("ride_lapbar_lock", s.position, 0.8f, UnityEngine.Random.Range(0.95f, 1.05f), 20f);
            Debug.Log($"[MagicIslandRides] {RideName} 탑승: {s.name}");
        }

        void Leave(Transform p)
        {
            if (p != null)
            {
                p.SetParent(oldParent, true);
                p.SetPositionAndRotation(exitPos + Vector3.up * 0.05f, exitRot);
                if (cc) cc.enabled = true;
                if (rb) rb.isKinematic = rbWasKinematic;
                foreach (var b in autoOff) if (b) b.enabled = true;
                autoOff.Clear();
                p.SendMessage("SetSeated", false, SendMessageOptions.DontRequireReceiver);
            }
            ResetPose();
            if (state == State.Arrived) RideAudio.Shot("ride_lapbar_lock", seat ? seat.position : center, 0.6f, 0.85f, 20f);
            sfx.StopAll();
            seat = null; state = State.Idle;
            Debug.Log($"[MagicIslandRides] {RideName} 내림");
        }

        Transform FindPlayer()
        {
            if (player) return player;
            var go = GameObject.FindWithTag("Player");
            if (go) return player = go.transform;
            if (Camera.main) return player = Camera.main.transform.root;
            return null;
        }

        protected static void Hint(string text) { OutOfService.HudMessage.Show(text); }

        // 안내는 게임 HUD 가 그린다 (GameHUD)
        void ShowPrompt()
        {
            if (!showPrompt) return;
            if (state == State.Idle && nearSeat) RideInput.ShowPrompt(RideDirector.Active ? $"[E] {RideName} 탑승" : $"[E] {RideName} (전원 꺼짐)");
            else if (state == State.Boarding) RideInput.ShowPrompt("[E] 내리기 (출발 전)");
            else if (state == State.Arrived) RideInput.ShowPrompt("[E] 내리기");
        }

        /// <summary>디버그: 지금 상태</summary>
        public string Status => state.ToString();

        // ── 도움 함수 ──
        protected static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r) return r; }
            return null;
        }

        protected static List<Transform> FindAll(Transform root, string pattern)
        {
            var re = new Regex(pattern); var list = new List<Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t != root && re.IsMatch(t.name)) list.Add(t);
            return list;
        }

        protected static Vector3 BoundsCenter(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return t.position;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b.center;
        }

        // 0 → 1 → 0 : 운행 앞뒤 ramp 만큼 서서히
        protected static float Envelope(float t, float ramp) { return Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, Mathf.Min(t, 1f - t) / Mathf.Max(1e-3f, ramp))); }

        protected struct Rest { public Transform t; public Vector3 pos; public Quaternion rot; public Quaternion localRot; }
        protected static Rest Keep(Transform t) { return new Rest { t = t, pos = t.position, rot = t.rotation, localRot = t.localRotation }; }
        protected static void Restore(Rest r) { if (r.t) { r.t.SetPositionAndRotation(r.pos, r.rot); } }
        // 처음 자세를 pivot 을 지나는 axis 둘레로 angle 만큼 돌린 자리
        protected static void RotateFromRest(Rest r, Vector3 pivot, Vector3 axis, float angle)
        {
            var q = Quaternion.AngleAxis(angle, axis);
            r.t.SetPositionAndRotation(pivot + q * (r.pos - pivot), q * r.rot);
        }
    }

    // ───────────────────────── 진자 + 회전 (자이로스윙·자이로스핀) ─────────────────────────
    public class PendulumSpinRide : SeatedRide
    {
        public string rideName = "놀이기구";
        public string swingerName, spinnerName;
        public string[] deckNames = Array.Empty<string>();
        [Tooltip("진자 중심 = 흔들리는 부품 원점에서 위로 이만큼 (m). 0 이면 원점 그대로")] public float pivotAbove = 0f;
        [Tooltip("최대 흔들림 각도 (도)")] public float maxAngle = 90f;
        [Tooltip("한 번 왕복 시간 (초)")] public float period = 7f;
        [Tooltip("회전 속도 (도/초)")] public float spinRate = 40f;
        public float cycleSeconds = 50f;
        [Tooltip("발판이 내려가는 깊이 (m)")] public float deckDrop = 2.5f;
        public string seatPattern = "SeatPoint";

        Rest swinger, spinner; readonly List<Rest> decks = new List<Rest>();
        Vector3 pivot, axis, spinAxisLocal; float spin;
        int creakLoop = -1, motorLoop = -1; bool deckDownSaid, deckUpSaid; float lastAngle;

        protected override void SetupSounds()
        {
            creakLoop = sfx.Add(swinger.t, "ride_swing_creak_loop", 0.9f, 4f, 45f);
            motorLoop = sfx.Add(spinner.t ? spinner.t : swinger.t, "ride_motor_loop", 0.55f, 3f, 35f);
            deckDownSaid = deckUpSaid = false;
        }

        protected override string RideName => rideName;
        protected override bool IsSeat(Transform t) { return t.name.StartsWith(seatPattern); }

        protected override bool Setup()
        {
            var sw = FindDeep(transform, swingerName); if (sw == null) return false;
            swinger = Keep(sw);
            var sp = string.IsNullOrEmpty(spinnerName) ? null : FindDeep(transform, spinnerName);
            if (sp) { spinner = Keep(sp); spinAxisLocal = sp.parent.InverseTransformDirection(Vector3.up); }
            pivot = sw.position + Vector3.up * pivotAbove;
            // 흔들리는 방향 = 두 발판을 잇는 방향 (발판 사이로 내려가며 흔들림) 또는 그와 직각
            Vector3 dir = Vector3.zero;
            foreach (var n in deckNames) { var d = FindDeep(transform, n); if (d) decks.Add(Keep(d)); }
            if (decks.Count >= 2) { dir = BoundsCenter(decks[0].t) - BoundsCenter(decks[1].t); dir.y = 0f; }
            if (dir.sqrMagnitude < 1e-4f) dir = sw.right;
            dir.Normalize();
            axis = swingAcrossDecks ? Vector3.Cross(Vector3.up, dir).normalized : dir;
            center = sp ? sp.position : sw.position;
            return true;
        }

        [Tooltip("true: 발판 사이를 오가며 흔들림 (자이로스윙). false: 발판과 나란한 축으로 흔들림 (자이로스핀: 발판이 트랙 양옆)")] public bool swingAcrossDecks = true;

        protected override bool Run(float elapsed, float dt)
        {
            float t = elapsed / cycleSeconds;
            float env = Envelope(t, 0.3f);
            float angle = maxAngle * env * Mathf.Sin(2f * Mathf.PI * elapsed / period);
            RotateFromRest(swinger, pivot, axis, angle);
            if (spinner.t)
            {
                spin += spinRate * env * dt;
                spinner.t.localRotation = Quaternion.AngleAxis(spin, spinAxisLocal) * spinner.localRot;
            }
            float drop = deckDrop * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, Mathf.Min(t, 1f - t) / 0.06f));
            foreach (var d in decks) d.t.position = d.pos + Vector3.down * drop;
            center = spinner.t ? spinner.t.position : swinger.t.position;
            // 소리: 발판 내려갈 때·올라올 때 공기 빠지는 소리, 흔들림 속도만큼 삐걱, 회전 모터
            if (!deckDownSaid && decks.Count > 0) { deckDownSaid = true; foreach (var d in decks) RideAudio.Shot("ride_brake_hiss", BoundsCenter(d.t), 0.7f, 0.7f, 35f); }
            if (!deckUpSaid && t > 0.94f && decks.Count > 0) { deckUpSaid = true; foreach (var d in decks) RideAudio.Shot("ride_brake_hiss", BoundsCenter(d.t), 0.7f, 0.65f, 35f); }
            float swingSpeed = dt > 1e-5f ? Mathf.Abs(angle - lastAngle) / dt : 0f; lastAngle = angle;
            sfx.Set(creakLoop, 0.25f + 0.75f * Mathf.Clamp01(swingSpeed / 60f) * env, (0.85f + 0.15f * env) * 7.5f / Mathf.Max(1f, period));   // 소리 파일이 7.5초에 한 번 왕복이라 흔들리는 박자에 맞춤
            sfx.Set(motorLoop, env, 0.6f + 0.5f * env);
            if (t >= 1f) { deckDownSaid = deckUpSaid = false; lastAngle = 0f; }
            return t >= 1f;
        }

        protected override void ResetPose()
        {
            Restore(swinger); spin = 0f;
            if (spinner.t) spinner.t.localRotation = spinner.localRot;
            foreach (var d in decks) Restore(d);
            center = spinner.t ? spinner.t.position : swinger.t.position;
        }
    }

    // ───────────────────────── 올라갔다 내려오기 + 회전 (자이로드롭·에오스타워) ─────────────────────────
    public class LiftSpinRide : SeatedRide
    {
        public string rideName = "놀이기구";
        public string moverName;
        public string seatPattern = "SeatPoint";
        [Tooltip("올라가는 높이 (m)")] public float height = 10f;
        [Tooltip("올라가는 시간 (초)")] public float riseSeconds = 30f;
        [Tooltip("꼭대기에서 머무는 시간 (초)")] public float holdSeconds = 4f;
        [Tooltip("내려오는 시간 (초). 짧으면 뚝 떨어짐")] public float fallSeconds = 3f;
        [Tooltip("true: 중력대로 떨어지다 브레이크로 일정하게 멈춤. 최고 속도 = 2 × height ÷ fallSeconds")] public bool freeFall = false;
        [Tooltip("회전 속도 (도/초)")] public float spinRate = 15f;

        Rest mover; float spin;
        int winchLoop = -1, motorLoop = -1; bool releaseSaid, brakeSaid;

        protected override string RideName => rideName;
        protected override bool IsSeat(Transform t) { return t.name.StartsWith(seatPattern); }

        protected override void SetupSounds()
        {
            winchLoop = sfx.Add(mover.t, "ride_winch_loop", freeFall ? 0.8f : 0.55f, 4f, 60f);
            motorLoop = sfx.Add(mover.t, "ride_motor_loop", 0.35f, 3f, 30f);
        }

        protected override bool Setup()
        {
            var m = FindDeep(transform, moverName); if (m == null) return false;
            mover = Keep(m); center = m.position;
            return true;
        }

        protected override bool Run(float elapsed, float dt)
        {
            float total = riseSeconds + holdSeconds + fallSeconds + 1.5f;
            float h;
            if (elapsed < riseSeconds) h = Mathf.SmoothStep(0f, 1f, elapsed / riseSeconds);
            else if (elapsed < riseSeconds + holdSeconds) h = 1f;
            else if (elapsed < riseSeconds + holdSeconds + fallSeconds)
            {
                float f = (elapsed - riseSeconds - holdSeconds) / fallSeconds;
                h = freeFall ? DropHeight(elapsed - riseSeconds - holdSeconds) : 1f - Mathf.SmoothStep(0f, 1f, f);
            }
            else h = 0f;
            h = Mathf.Max(0f, h);
            float spinEnv = elapsed < riseSeconds + holdSeconds ? Mathf.Min(1f, elapsed / 3f) : Mathf.Max(0f, 1f - (elapsed - riseSeconds - holdSeconds) / Mathf.Max(0.5f, fallSeconds));
            spin += spinRate * spinEnv * dt;
            var q = Quaternion.AngleAxis(spin, Vector3.up);
            mover.t.SetPositionAndRotation(mover.pos + Vector3.up * height * h, q * mover.rot);
            center = mover.t.position;
            // 소리: 올라갈 때 윈치 (높을수록 음이 올라감), 꼭대기에서 조용히 → 자이로드롭은 '철컹' 풀림 + 바닥 브레이크
            float fallAt = riseSeconds + holdSeconds;
            if (elapsed < riseSeconds) sfx.Set(winchLoop, 1f, 0.75f + 0.45f * h);
            else if (elapsed < fallAt) sfx.Set(winchLoop, 0.15f, 0.7f);
            else if (!freeFall && elapsed < fallAt + fallSeconds) sfx.Set(winchLoop, 0.8f, 1.1f - 0.4f * (1f - h));
            sfx.Set(motorLoop, spinEnv, 0.7f + 0.3f * spinEnv);
            if (freeFall && !releaseSaid && elapsed >= fallAt) { releaseSaid = true; RideAudio.Shot("ride_drop_release", mover.t.position, 1f, 1f, 80f); }
            if (freeFall && !brakeSaid && elapsed >= fallAt + BrakeAt) { brakeSaid = true; RideAudio.Shot("ride_brake_hiss", mover.pos, 1f, 0.8f, 70f); }
            if (elapsed >= total) releaseSaid = brakeSaid = false;
            return elapsed >= total;
        }

        // 자유낙하: 중력으로 빨라지다가 BrakeAt 부터 같은 세기로 줄어 바닥에서 딱 0 (속도가 튀는 곳이 없음)
        float DropTopSpeed => 2f * height / Mathf.Max(0.1f, fallSeconds);
        float BrakeAt => Mathf.Min(DropTopSpeed / 9.81f, fallSeconds * 0.8f);

        /// <summary>떨어지기 시작하고 t 초 뒤 높이 (1 = 꼭대기, 0 = 바닥)</summary>
        float DropHeight(float t)
        {
            float b = BrakeAt, v = DropTopSpeed, rest = fallSeconds - b;
            if (t < b) return 1f - 0.5f * v * t * t / b / height;
            float left = Mathf.Max(0f, fallSeconds - t);
            return 0.5f * v * left * left / rest / height;
        }

        protected override void ResetPose() { Restore(mover); spin = 0f; center = mover.pos; }
    }

    // ───────────────────────── 가운데를 축으로 돌기 (아크) ─────────────────────────
    public class OrbitRide : SeatedRide
    {
        public string rideName = "놀이기구";
        [Tooltip("같이 도는 부품 이름 (정규식)")] public string partsPattern = @"^Arc_(Arm|Car)_\d+$";
        [Tooltip("가운데를 정하는 부품 이름 (정규식)")] public string centerPattern = @"^Arc_Car_\d+$";
        public string seatPattern = "SeatPoint";
        [Tooltip("회전 속도 (도/초)")] public float spinRate = 45f;
        [Tooltip("차가 오르내리는 높이 (m)")] public float wave = 0.6f;
        public float cycleSeconds = 40f;

        readonly List<Rest> parts = new List<Rest>(); Vector3 hub; float angle;
        int motorLoop = -1, creakLoop = -1;

        protected override void SetupSounds()
        {
            var at = Anchor("Hub", hub);
            motorLoop = sfx.Add(at, "ride_motor_loop", 0.7f, 4f, 40f);
            creakLoop = sfx.Add(at, "ride_creak_loop", 0.35f, 3f, 30f);
        }

        protected override string RideName => rideName;
        protected override bool IsSeat(Transform t) { return Regex.IsMatch(t.name, seatPattern); }

        protected override bool Setup()
        {
            foreach (var t in FindAll(transform, partsPattern)) parts.Add(Keep(t));
            var cs = FindAll(transform, centerPattern);
            if (parts.Count == 0 || cs.Count == 0) return false;
            hub = Vector3.zero; foreach (var c in cs) hub += c.position; hub /= cs.Count;
            center = hub;
            return true;
        }

        protected override bool Run(float elapsed, float dt)
        {
            float t = elapsed / cycleSeconds, env = Envelope(t, 0.25f);
            angle += spinRate * env * dt;
            var q = Quaternion.AngleAxis(angle, Vector3.up);
            foreach (var p in parts)
            {
                bool car = p.t.name.Contains("_Car_");
                float y = car ? wave * env * Mathf.Sin(Mathf.Deg2Rad * angle * 2f + p.pos.x) : 0f;
                p.t.SetPositionAndRotation(hub + q * (p.pos - hub) + Vector3.up * y, q * p.rot);
            }
            sfx.Set(motorLoop, env, 0.6f + 0.5f * env);
            sfx.Set(creakLoop, env, 0.9f + 0.2f * env);
            return t >= 1f;
        }

        protected override void ResetPose() { foreach (var p in parts) Restore(p); angle = 0f; }
    }

    // ───────────────────────── 트랙 따라 달리기 (쁘띠카·판타지드림·스톤익스프레스) ─────────────────────────
    public class TrackTrainRide : SeatedRide
    {
        public string rideName = "놀이기구";
        [Tooltip("MagicIslandPathData 의 이름 (MI35, MI37, MI40)")] public string pathName;
        [Tooltip("차 이름 (정규식)")] public string carPattern;
        public string seatPattern = "Seat";
        [Tooltip("평지 속도 (m/s)")] public float cruiseSpeed = 2.5f;
        [Tooltip("true: 오르막은 느리게, 낮을수록 빠르게 (롤러코스터)")] public bool coaster = false;
        public float liftSpeed = 2f, maxSpeed = 11f, speedPerMeterDrop = 1.4f, accel = 3f;
        [Tooltip("이만큼 남으면 멈출 준비 (m)")] public float brakeDistance = 15f;
        [Tooltip("탄 차에서 같이 나는 음악 (비우면 없음). 판타지드림 = 오르골")] public string musicClip = "";
        [Range(0, 1)] public float musicVolume = 0.3f;
        public float musicPitch = 1f;

        class Car { public Transform t; public float home, lift; public Quaternion q0; public Vector3 pos; public Quaternion rot; }
        readonly List<Car> cars = new List<Car>();
        Vector3[] P; float[] S; float L; Vector3 upL; float travelled, v, topY;
        Transform space;   // 경로 좌표계 (놀이기구 루트)
        Transform follow; int rollLoop = -1, chainLoop = -1, cartLoop = -1, musicLoop = -1; bool brakeSaid;

        protected override void SetupSounds()
        {
            // 소리는 탄 차를 따라다니는 빈 오브젝트에서 남
            follow = Anchor("Car", cars[0].t.position);
            if (coaster)
            {
                rollLoop = sfx.Add(follow, "ride_roll_loop", 0.9f, 3f, 60f);
                chainLoop = sfx.Add(follow, "ride_chain_loop", 0.9f, 3f, 45f);
            }
            else cartLoop = sfx.Add(follow, "ride_cart_loop", 0.6f, 2f, 25f);
            if (!string.IsNullOrEmpty(musicClip)) musicLoop = sfx.Add(follow, musicClip, musicVolume, 2f, 15f);
        }

        protected override string RideName => rideName;
        protected override bool IsSeat(Transform t) { return Regex.IsMatch(t.name, seatPattern); }

        protected override bool Setup()
        {
            float[] B; string[] refNames; Vector3[] refBl;
            switch (pathName)
            {
                case "MI35": B = MagicIslandPathData.MI35; refNames = MagicIslandPathData.MI35_RefNames; refBl = MagicIslandPathData.MI35_RefBlender; break;
                case "MI37": B = MagicIslandPathData.MI37; refNames = MagicIslandPathData.MI37_RefNames; refBl = MagicIslandPathData.MI37_RefBlender; break;
                case "MI40": B = MagicIslandPathData.MI40; refNames = MagicIslandPathData.MI40_RefNames; refBl = MagicIslandPathData.MI40_RefBlender; break;
                default: return false;
            }
            space = transform;
            if (!TrackMath.Fit(space, refNames, refBl, B, out P, out float rms)) { Debug.LogWarning($"[MagicIslandRides] {rideName}: 축을 못 맞춤 (오차 {rms:0.00})"); return false; }
            int n = P.Length; S = new float[n + 1];
            for (int i = 0; i < n; i++) S[i + 1] = S[i] + Vector3.Distance(P[i], P[(i + 1) % n]);
            L = S[n];
            upL = space.InverseTransformDirection(Vector3.up).normalized;
            topY = float.MinValue; foreach (var p in P) topY = Mathf.Max(topY, space.TransformPoint(p).y);
            foreach (var t in FindAll(transform, carPattern))
            {
                Vector3 lp = space.InverseTransformPoint(t.position);
                var c = new Car { t = t, pos = t.position, rot = t.rotation };
                c.home = TrackMath.Project(P, S, lp);
                c.lift = Vector3.Dot(lp - TrackMath.PointAt(P, S, L, c.home), upL);
                c.q0 = Quaternion.Inverse(Frame(c.home)) * t.rotation;
                cars.Add(c);
            }
            if (cars.Count == 0) return false;
            Debug.Log($"[MagicIslandRides] {rideName}: 트랙 {n}점 {L:0} m, 차 {cars.Count}대, 기준점 오차 {rms:0.00} m");
            return true;
        }

        Vector3 TangentL(float d) { var t = TrackMath.PointAt(P, S, L, d + 0.9f) - TrackMath.PointAt(P, S, L, d - 0.9f); return t.sqrMagnitude > 1e-6f ? t.normalized : Vector3.forward; }
        Quaternion Frame(float d) { return Quaternion.LookRotation(space.TransformDirection(TangentL(d)), Vector3.up); }

        protected override Vector3 SeatForward(Transform seat)
        {
            // 앉은 차가 가는 쪽
            foreach (var c in cars) if (seat.IsChildOf(c.t)) { var f = space.TransformDirection(TangentL(c.home)); f.y = 0f; if (f.sqrMagnitude > 1e-4f) return f.normalized; }
            return base.SeatForward(seat);
        }

        protected override bool Run(float elapsed, float dt)
        {
            float left = L - travelled;
            float target = cruiseSpeed; bool lifting = false;
            if (coaster)
            {
                // 맨 앞 차 기준 기울기·높이
                float d = cars[0].home + travelled;
                float y = space.TransformPoint(TrackMath.PointAt(P, S, L, d)).y;
                float slope = (space.TransformPoint(TrackMath.PointAt(P, S, L, d + 1.5f)).y - space.TransformPoint(TrackMath.PointAt(P, S, L, d - 1.5f)).y) / 3f;
                lifting = slope > 0.05f;
                target = lifting ? liftSpeed : Mathf.Clamp(cruiseSpeed + (topY - y) * speedPerMeterDrop, cruiseSpeed, maxSpeed);
            }
            if (travelled < 5f) target = Mathf.Min(target, 0.8f + travelled * 0.5f);
            if (left < brakeDistance) target = Mathf.Min(target, Mathf.Lerp(0.35f, cruiseSpeed, left / brakeDistance));
            v = Mathf.MoveTowards(v, target, accel * dt);
            travelled = Mathf.Min(L, travelled + Mathf.Max(0.15f, v) * dt);
            foreach (var c in cars)
            {
                float d = c.home + travelled;
                c.t.SetPositionAndRotation(space.TransformPoint(TrackMath.PointAt(P, S, L, d) + upL * c.lift), Frame(d) * c.q0);
            }
            if (follow && Seat) follow.position = Seat.position;
            if (coaster)
            {
                sfx.Set(rollLoop, Mathf.Clamp01(v / 7f), 0.55f + v / 14f);
                if (lifting) sfx.Set(chainLoop, 1f, 0.9f + 0.1f * v / Mathf.Max(0.1f, liftSpeed));
                if (!brakeSaid && left < brakeDistance) { brakeSaid = true; RideAudio.Shot("ride_brake_hiss", follow.position, 0.9f, 0.9f, 40f); }
            }
            else sfx.Set(cartLoop, Mathf.Clamp01(0.3f + v / Mathf.Max(0.1f, cruiseSpeed) * 0.7f), 0.8f + 0.25f * v / Mathf.Max(0.1f, cruiseSpeed));
            sfx.Set(musicLoop, 1f, musicPitch);
            if (travelled >= L) brakeSaid = false;
            return travelled >= L;
        }

        protected override void ResetPose()
        {
            foreach (var c in cars) c.t.SetPositionAndRotation(c.pos, c.rot);
            travelled = 0f; v = 0f;
        }
    }

    // ───────────────────────── 트랙 계산 (CometExpressRide 와 같은 방식) ─────────────────────────
    public static class TrackMath
    {
        static Vector3 MapP(Vector3 b, int[] perm, int sign)
        {
            var o = new Vector3();
            float[] src = { (sign & 1) != 0 ? -b.x : b.x, (sign & 2) != 0 ? -b.y : b.y, (sign & 4) != 0 ? -b.z : b.z };
            for (int k = 0; k < 3; k++) o[perm[k]] = src[k];
            return o;
        }

        /// <summary>기준점(블렌더 위치를 아는 자식)으로 블렌더 좌표 → space 로컬 변환을 찾아 경로를 옮김</summary>
        public static bool Fit(Transform space, string[] refNames, Vector3[] refBl, float[] B, out Vector3[] P, out float rms)
        {
            P = null; rms = float.MaxValue;
            var bl = new List<Vector3>(); var lo = new List<Vector3>();
            var all = space.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < refNames.Length; i++)
                foreach (var t in all) if (t.name == refNames[i]) { bl.Add(refBl[i]); lo.Add(space.InverseTransformPoint(t.position)); break; }
            if (bl.Count < 3) return false;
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
                    float sc = den > 1e-6f ? num / den : 0f; if (sc <= 0f) continue;
                    Vector3 tr = mr - sc * mq; float err = 0f;
                    for (int i = 0; i < bl.Count; i++) err += (sc * q[i] + tr - lo[i]).sqrMagnitude;
                    if (err < best) { best = err; bp = pm; bs = sg; bScale = sc; bT = tr; }
                }
            rms = Mathf.Sqrt(best / bl.Count);
            if (rms > 0.5f * Mathf.Max(1f, bScale)) return false;
            int n = B.Length / 3; P = new Vector3[n];
            for (int i = 0; i < n; i++) P[i] = bScale * MapP(new Vector3(B[3 * i], B[3 * i + 1], B[3 * i + 2]), bp, bs) + bT;
            return true;
        }

        public static Vector3 PointAt(Vector3[] P, float[] S, float L, float d)
        {
            d = Mathf.Repeat(d, L); int n = P.Length, lo = 0, hi = n;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (S[mid] <= d) lo = mid; else hi = mid; }
            float f = (d - S[lo]) / Mathf.Max(1e-4f, S[lo + 1] - S[lo]);
            return Vector3.Lerp(P[lo], P[(lo + 1) % n], f);
        }

        public static float Project(Vector3[] P, float[] S, Vector3 lp)
        {
            int n = P.Length; float bd = float.MaxValue, bs = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = P[i], b = P[(i + 1) % n], ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(lp - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                float d = (a + ab * t - lp).sqrMagnitude;
                if (d < bd) { bd = d; bs = S[i] + (S[i + 1] - S[i]) * t; }
            }
            return bs;
        }
    }

    // ───────────────────────── 자동으로 붙이기 ─────────────────────────
    public static class MagicIslandRidesBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            for (int i = 0; i < SceneManager.sceneCount; i++) Attach(SceneManager.GetSceneAt(i));
        }

        static void OnLoaded(Scene s, LoadSceneMode m) { Attach(s); }

        // 놀이기구 루트 이름 → 그 아래 꼭 있어야 하는 부품 (같은 이름의 다른 오브젝트와 헷갈리지 않게)
        static readonly (string root, string mustHave)[] Rides =
        {
            ("MI34", "Swing_Arm"), ("MI35", "PetitCar_0_0"), ("MI36", "Gyro_Ring_Pivot"), ("MI37", "FDCar_0_0"),
            ("MI39", "Gyro_Bogie"), ("MI40", "Train_01_Car_1"), ("MI41", "Arc_Car_1"), ("MI42", "Eos_Gondola"),
        };

        public static void Attach(Scene scene)
        {
            if (!scene.isLoaded) return;
            foreach (var go in scene.GetRootGameObjects())
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    foreach (var (root, must) in Rides)
                        if (t.name == root && !t.GetComponent<SeatedRide>() && HasChild(t, must)) Configure(t, root);
        }

        static bool HasChild(Transform t, string name)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == name) return true;
            return false;
        }

        public static SeatedRide Configure(Transform t, string id)
        {
            var go = t.gameObject;
            switch (id)
            {
                case "MI34":
                {
                    var r = go.AddComponent<PendulumSpinRide>();
                    r.rideName = OutOfService.GameNames.GiantSwing; r.swingerName = "Swing_Arm"; r.spinnerName = "Gondola"; r.seatPattern = "GS_SeatPoint_";
                    r.deckNames = new[] { "Deck_Floor_N", "Deck_Floor_S" }; r.swingAcrossDecks = true;
                    r.maxAngle = 95f; r.period = 10f; r.spinRate = 30f; r.cycleSeconds = 60f; r.deckDrop = 2.2f;   // 실제: 양쪽 합쳐 190도, 분당 5바퀴
                    r.seatedOffset = new Vector3(0f, -0.75f, 0.15f);
                    return r;
                }
                case "MI39":
                {
                    var r = go.AddComponent<PendulumSpinRide>();
                    r.rideName = OutOfService.GameNames.SpinDisc; r.swingerName = "Gyro_Bogie"; r.spinnerName = "Gyro_Disc"; r.seatPattern = "Gyro_SeatPoint_";
                    r.deckNames = new[] { "Deck_Drop_N", "Deck_Drop_S" }; r.swingAcrossDecks = false;   // 발판이 트랙 양옆 → 발판을 잇는 축으로 흔들림
                    r.pivotAbove = 16.43f;   // U자 트랙 원호 중심 (레일 메시로 맞춤: 반지름 약 16.1~16.4 m)
                    r.maxAngle = 68f; r.period = 8.6f; r.spinRate = 40f; r.cycleSeconds = 52f; r.deckDrop = 3.0f;
                    r.seatedOffset = new Vector3(0f, -0.82f, 0.05f);
                    return r;
                }
                case "MI36":
                {
                    var r = go.AddComponent<LiftSpinRide>();
                    r.rideName = OutOfService.GameNames.DropTower; r.moverName = "Gyro_Ring_Pivot"; r.seatPattern = "Gyro_SeatPoint_";
                    r.height = 62f; r.riseSeconds = 38f; r.holdSeconds = 5f; r.fallSeconds = 4.75f; r.freeFall = true; r.spinRate = 9f;   // 최고 26 m/s (실제 시속 94 km)
                    r.seatedOffset = new Vector3(0f, -0.78f, 0.12f);
                    return r;
                }
                case "MI42":
                {
                    var r = go.AddComponent<LiftSpinRide>();
                    r.rideName = "에오스타워"; r.moverName = "Eos_Gondola"; r.seatPattern = "Eos_SeatPoint_";
                    r.height = 8f; r.riseSeconds = 12f; r.holdSeconds = 4f; r.fallSeconds = 10f; r.freeFall = false; r.spinRate = 12f;
                    r.seatedOffset = new Vector3(0f, -0.75f, 0.12f);
                    return r;
                }
                case "MI41":
                {
                    var r = go.AddComponent<OrbitRide>();
                    r.rideName = "아크"; r.seatPattern = @"^Arc_SeatPoint_\d+_[FR]$"; r.spinRate = 48f; r.wave = 0.5f; r.cycleSeconds = 40f;
                    r.seatedOffset = new Vector3(0f, -0.80f, 0f);
                    return r;
                }
                case "MI35":
                {
                    var r = go.AddComponent<TrackTrainRide>();
                    r.rideName = OutOfService.GameNames.KidsCar; r.pathName = "MI35"; r.carPattern = @"^PetitCar_\d+_\d+$"; r.seatPattern = @"^PetitCar_\d+_\d+_Seat_\d+$";
                    r.cruiseSpeed = 2.4f;
                    r.seatedOffset = new Vector3(0f, -0.82f, 0.05f);
                    return r;
                }
                case "MI37":
                {
                    var r = go.AddComponent<TrackTrainRide>();
                    r.rideName = OutOfService.GameNames.DreamTrain; r.pathName = "MI37"; r.carPattern = @"^FDCar_\d+_\d+$"; r.seatPattern = @"^FDCar_\d+_\d+_Seat_\d+$";
                    r.cruiseSpeed = 1.8f; r.brakeDistance = 8f;
                    r.seatedOffset = new Vector3(0f, -0.82f, 0.05f);
                    r.musicClip = "carousel_music_loop"; r.musicVolume = 0.2f; r.musicPitch = 0.78f;   // 느리게 늘어진 오르골
                    return r;
                }
                case "MI40":
                {
                    var r = go.AddComponent<TrackTrainRide>();
                    r.rideName = "스톤익스프레스"; r.pathName = "MI40"; r.carPattern = @"^Train_01_Car_\d+$"; r.seatPattern = @"^Seat_Car\d+_R\d+_[LR]$";
                    r.coaster = true; r.cruiseSpeed = 5f; r.liftSpeed = 2.2f; r.maxSpeed = 11f; r.speedPerMeterDrop = 1.3f; r.brakeDistance = 18f;
                    r.seatedOffset = new Vector3(0f, -0.65f, 0f);   // 앞 차체가 높아 조금 더 높게
                    return r;
                }
            }
            return null;
        }
    }
}
