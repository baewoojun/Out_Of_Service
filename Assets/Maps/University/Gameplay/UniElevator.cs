// UniElevator.cs — 대학교 엘리베이터 (남쪽 한 대. 북쪽 한 대는 "운행 중지" 로 닫혀 있다)
//   - 비상 전원이 돌아오기 전에는 단추를 눌러도 움직이지 않는다. UniGame 이 퓨즈를 다 모으면 PowerOn 을 부른다.
//   - 창이 없는 칸이라 층을 지나가는 모습은 보이지 않는다. 그래서 문이 닫힌 채 모터 소리·불빛·층 숫자만 돌리다가,
//     도착하는 순간 칸과 안에 탄 플레이어를 그 층으로 한꺼번에 옮긴다 (움직이는 바닥 위에서 떨리거나 끼는 일이 없다).
//   - 문이 닫히는 동안 문턱에 사람이 있으면 다시 열린다.
//   - 문이 닫힌 칸 안에서 단추를 누르지 않고 서 있으면 조금 뒤 문이 다시 열린다 (괴물이 못 들어오는 숨는 곳이 되지 않게).
using System;
using System.Collections.Generic;
using OutOfService;
using UnityEngine;

namespace Hanul
{
    [DisallowMultipleComponent]
    public sealed class UniElevator : MonoBehaviour
    {
        [Serializable]
        public sealed class Stop
        {
            [Tooltip("단추 안내에 쓰는 이름 (지하 1층, 1층 …)")] public string label;
            [Tooltip("층 바닥 높이 (월드 y)")] public float y;
            [Tooltip("복도 쪽 문짝. 로컬 X 로 벌어진다")] public Transform left, right;
            [Tooltip("문 위 층 숫자판")] public Renderer sign;
        }

        public Stop[] stops = Array.Empty<Stop>();
        [Header("칸")]
        public Transform car;
        public Transform carLeft, carRight;
        public Renderer carSign;
        public Light carLight;
        public Renderer carLamp;
        public Material lampOff, lampOn;
        [Tooltip("칸 안 (칸 기준)")] public Bounds inside;
        [Tooltip("문턱 (칸 기준)")] public Bounds doorway;
        [Header("움직임")]
        [Tooltip("문짝이 벌어지는 거리 (m)")] public float slide = 0.53f;
        public float doorSeconds = 1.7f;
        [Tooltip("문을 열어 두는 시간 (초)")] public float holdSeconds = 7f;
        public float secondsPerFloor = 1.15f;
        [Tooltip("문이 닫힌 칸 안에서 단추를 안 누르고 서 있으면 이 시간 뒤 문이 다시 열린다 (초). 0 이하면 다시 열지 않는다")] public float idleOpenSeconds = 10f;
        [Header("소리")]
        public AudioClip motorLoop;
        public AudioClip startClip, bellClip, doorOpenClip, doorCloseClip;

        enum Phase { Closed, Opening, Open, Closing, Moving }
        Phase phase = Phase.Closed;
        readonly List<int> queue = new List<int>();
        int floor, from, target;
        float door, timer, travel, shownFloor = -1f, lightBase;
        float idle;   // 문이 닫힌 칸 안에서 단추를 안 누르고 서 있던 시간 (초)
        MarketPlayer capsuleOwner; CharacterController capsule;   // 문턱 판정에 쓰는 플레이어 몸통. 플레이어가 바뀔 때만 다시 찾는다
        Vector3 leftClosed, rightClosed;
        Vector3[] hallLeft, hallRight;
        AudioSource motor;
        MaterialPropertyBlock block;
        static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        public bool Powered { get; private set; }
        public int Floor { get { return floor; } }
        public bool IsMoving { get { return phase == Phase.Moving; } }
        public bool DoorsOpen { get { return phase == Phase.Open; } }
        /// <summary>이 층을 부른 상태인지 (단추 불)</summary>
        public bool Requested(int i) { return queue.Contains(i) || (phase == Phase.Moving && target == i); }
        public event Action Changed;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            if (carLeft) leftClosed = carLeft.localPosition;
            if (carRight) rightClosed = carRight.localPosition;
            hallLeft = new Vector3[stops.Length]; hallRight = new Vector3[stops.Length];
            for (int i = 0; i < stops.Length; i++)
            {
                if (stops[i].left) hallLeft[i] = stops[i].left.localPosition;
                if (stops[i].right) hallRight[i] = stops[i].right.localPosition;
                if (car && Mathf.Abs(stops[i].y - car.position.y) < 0.2f) floor = i;
            }
            if (carLight) { lightBase = carLight.intensity; carLight.enabled = false; }
            ShowNumber(-1);
            motor = gameObject.AddComponent<AudioSource>();
            motor.clip = motorLoop; motor.loop = true; motor.playOnAwake = false; motor.spatialBlend = 1f; motor.dopplerLevel = 0f;
            motor.rolloffMode = AudioRolloffMode.Linear; motor.minDistance = 2f; motor.maxDistance = 26f; motor.volume = 0f;
            FindRescueForget();   // 미리 찾아 둔다: 이름이 바뀌었으면 엘리베이터를 타기 전, 맵을 열 때 경고가 보인다
        }

        /// <summary>비상 전원이 돌아왔다: 숫자판과 칸 안 불이 켜지고 단추가 듣는다.</summary>
        public void PowerOn()
        {
            if (Powered) return;
            Powered = true;
            if (carLight) carLight.enabled = true;
            if (carLamp && lampOn) Swap(carLamp, lampOff, lampOn);
            ShowNumber(floor);
            Changed?.Invoke();
        }

        // UniPower 가 등이 깜빡일 때마다 부른다. r.sharedMaterials 는 읽을 때마다 배열을 새로 만들므로, 목록 하나를 돌려 써서 메모리를 새로 잡지 않는다
        static readonly List<Material> swapBuffer = new List<Material>(8);

        internal static void Swap(Renderer r, Material a, Material b)
        {
            r.GetSharedMaterials(swapBuffer); bool hit = false;
            for (int i = 0; i < swapBuffer.Count; i++) if (swapBuffer[i] == a) { swapBuffer[i] = b; hit = true; }
            if (hit) r.SetSharedMaterials(swapBuffer);
            swapBuffer.Clear();   // 재질을 붙들어 두지 않는다 (잡아 둔 자리는 남아서 다음에도 새로 잡지 않는다)
        }

        /// <summary>층을 부르거나 고른다.</summary>
        public void Request(int i)
        {
            if (!Powered) { HudMessage.Show("엘리베이터에 전원이 들어오지 않는다.", 2.5f); return; }
            if (i < 0 || i >= stops.Length) return;
            if (i == floor && phase != Phase.Moving)
            {
                if (phase == Phase.Closed || phase == Phase.Closing) OpenDoors();
                else timer = 0f;
                return;
            }
            // 열리는 중(Opening)에 눌러도 곧 닫는다: 다 열렸을 때 timer 를 0 으로 되돌리지 않으므로 여기서 당긴 값이 그대로 남는다.
            // 이미 불이 켜진 단추를 다시 눌러도 당긴다 (문턱에 걸려 문이 다시 열리면 처음부터 다시 기다리므로, 다시 눌러 재촉할 수 있게).
            if (phase == Phase.Open || phase == Phase.Opening) timer = Mathf.Max(timer, holdSeconds - 1.2f);   // 누르면 곧 닫는다
            if (Requested(i)) return;
            queue.Add(i);
            Changed?.Invoke();
        }

        void OpenDoors()
        {
            phase = Phase.Opening; timer = 0f;
            Play(doorOpenClip, 0.8f);
        }

        Vector3 Local(Vector3 world) { return car.InverseTransformPoint(world); }

        bool PlayerIn(Bounds b)
        {
            var p = MarketPlayer.Instance;
            return p && car && b.Contains(Local(p.transform.position + Vector3.up * 0.5f));
        }

        // 문턱은 가운데 점 하나가 아니라 몸통으로 본다. 가운데 점만 보면 문 바로 앞뒤(상자 밖)에 선 몸을 문짝이 뚫고 닫힌다.
        // 그래서 문턱 상자를 문을 지나가는 쪽(칸 기준 x)으로 몸통 반지름만큼 넓혀서 본다. 칸에 탔는지(inside)는 그대로 가운데 점으로 본다.
        bool PlayerInDoorway()
        {
            var p = MarketPlayer.Instance;
            if (!p || !car) return false;
            if (p != capsuleOwner) { capsuleOwner = p; capsule = p.GetComponent<CharacterController>(); }
            var wide = doorway; wide.Expand(new Vector3((capsule ? capsule.radius : 0.35f) * 2f, 0f, 0f));   // Expand 는 크기에 더한다: 양쪽으로 반지름만큼이면 2배
            return wide.Contains(Local(p.transform.position + Vector3.up * 0.5f));
        }

        void Update()
        {
            if (!Powered || !car) return;
            float dt = Time.deltaTime;
            switch (phase)
            {
                case Phase.Closed:
                    // 문이 닫힌 칸 안은 괴물이 들어오지도 보지도 못한다. 단추를 안 누르고 서 있으면 문을 다시 열어, 끝없이 안전한 숨는 곳이 되지 않게 한다
                    if (queue.Count > 0) Depart();
                    else if (idleOpenSeconds > 0f && PlayerIn(inside)) { idle += dt; if (idle >= idleOpenSeconds) OpenDoors(); }
                    else idle = 0f;
                    break;
                case Phase.Opening:
                    door = Mathf.Min(1f, door + dt / doorSeconds); MoveDoors();
                    // timer 는 여기서 0 으로 되돌리지 않는다 (OpenDoors 가 이미 0 으로 했다). 되돌리면 열리는 중에 누른 단추의 '곧 닫기'가 지워진다
                    if (door >= 1f) phase = Phase.Open;
                    break;
                case Phase.Open:
                    timer += dt;
                    if (PlayerInDoorway()) timer = Mathf.Min(timer, holdSeconds - 1.2f);
                    if (timer >= holdSeconds) { phase = Phase.Closing; Play(doorCloseClip, 0.8f); }
                    break;
                case Phase.Closing:
                    if (PlayerInDoorway()) { OpenDoors(); break; }
                    door = Mathf.Max(0f, door - dt / doorSeconds); MoveDoors();
                    if (door <= 0f) { phase = Phase.Closed; idle = 0f; }   // 닫힌 순간부터 새로 센다
                    break;
                case Phase.Moving:
                    timer += dt;
                    float t = Mathf.Clamp01(timer / travel), k = Mathf.SmoothStep(0f, 1f, t);
                    float at = Mathf.Lerp(from, target, k);
                    if (Mathf.RoundToInt(at) != (int)shownFloor) ShowNumber(Mathf.RoundToInt(at));
                    bool riding = PlayerIn(inside);
                    float y = riding ? car.position.y : Mathf.Lerp(stops[from].y, stops[target].y, k);
                    motor.transform.position = new Vector3(car.position.x, y + 1.2f, car.position.z);
                    motor.volume = Mathf.MoveTowards(motor.volume, t > 0.94f ? 0.1f : riding ? 0.5f : 0.7f, dt * 0.9f);
                    motor.pitch = Mathf.Lerp(0.82f, 1.06f, Mathf.Sin(Mathf.PI * t));
                    if (carLight) carLight.intensity = lightBase * (0.82f + 0.18f * Mathf.PerlinNoise(Time.time * 9f, 3.1f));
                    if (t >= 1f) Arrive();
                    break;
            }
        }

        void Depart()
        {
            from = floor; target = queue[0]; queue.RemoveAt(0);
            if (target == from) { OpenDoors(); return; }
            travel = 1.6f + secondsPerFloor * Mathf.Abs(target - from);
            timer = 0f; phase = Phase.Moving;
            if (startClip) UniSound.At(startClip, car.position + Vector3.up * 2f, 0.5f);
            if (motorLoop) { motor.volume = 0f; motor.Play(); }
        }

        void Arrive()
        {
            Vector3 d = Vector3.up * (stops[target].y - car.position.y);
            var player = MarketPlayer.Instance;
            bool riding = PlayerIn(inside);
            car.position += d;
            if (riding && player)
            {
                var body = player.GetComponent<PlayerController>();
                if (body) body.Teleport(player.transform.position + d, player.transform.rotation);
                else player.transform.position += d;
                // 끼임 탈출(StuckRescue)이 기억해 둔 자리는 모두 떠나온 층 것이다. 그대로 두면 30 m 넘게 내려왔을 때 '바닥 아래로 빠졌다'고 보고
                // 떠나온 층의 빈 승강로로 되돌리고, '끼었을 때 빠져나오기'도 그 자리로 보낸다. 그래서 탄 채 옮겼으면 방향·거리와 상관없이 비운다.
                ForgetRescueSpots();
            }
            Physics.SyncTransforms();
            floor = target;
            motor.Stop(); motor.volume = 0f;
            if (carLight) carLight.intensity = lightBase;
            ShowNumber(floor);
            Play(bellClip, 0.55f);
            OpenDoors();
            Changed?.Invoke();
        }

        // StuckRescue 에는 기억을 비우는 공개 함수가 없어, private 인 Forget() 을 이름으로 찾아 부른다 (StuckRescue 는 남의 코드라 고치지 않는다).
        // 한 번만 찾아 두고(static), 저쪽에서 이름이 바뀌어 못 찾으면 이 버그가 소리 없이 되돌아오지 않게 경고를 한 번 남긴다.
        static System.Reflection.MethodInfo rescueForget;
        static bool rescueForgetLooked;

        static System.Reflection.MethodInfo FindRescueForget()
        {
            if (rescueForgetLooked) return rescueForget;
            rescueForgetLooked = true;
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            rescueForget = typeof(StuckRescue).GetMethod("Forget", any, null, System.Type.EmptyTypes, null);
            if (rescueForget == null) Debug.LogWarning("[UniElevator] StuckRescue.Forget() 을 찾지 못함: 엘리베이터를 탄 뒤 끼임 탈출이 떠나온 층의 빈 승강로로 되돌릴 수 있다. StuckRescue 쪽 함수 이름이 바뀌었는지 확인할 것");
            return rescueForget;
        }

        static void ForgetRescueSpots()
        {
            var rescue = StuckRescue.Instance; var forget = FindRescueForget();
            if (!rescue || forget == null) return;
            // 남의 함수를 이름으로 부르는 것이라, 저쪽에서 예외가 나도 도착 처리가 중간에 끊기지 않게 한다 (끊기면 문이 안 열려 칸에 갇힌다)
            try { forget.Invoke(rescue, null); }
            catch (Exception e) { Debug.LogWarning("[UniElevator] StuckRescue.Forget() 호출 실패: " + e); }
        }

        void MoveDoors()
        {
            float k = Mathf.SmoothStep(0f, 1f, door) * slide;
            Slide(carLeft, carRight, leftClosed, rightClosed, k);
            var s = stops[floor];
            Slide(s.left, s.right, hallLeft[floor], hallRight[floor], k);
        }

        // 두 문짝이 서로 멀어지는 쪽으로 민다 (문짝이 어느 쪽을 보고 놓였든 맞는다. 두 짝은 같은 부모 밑에 있어야 한다)
        static void Slide(Transform left, Transform right, Vector3 leftClosed, Vector3 rightClosed, float k)
        {
            if (!left || !right) return;
            Vector3 apart = (leftClosed - rightClosed).normalized;
            left.localPosition = leftClosed + apart * k;
            right.localPosition = rightClosed - apart * k;
        }

        void Play(AudioClip clip, float volume) { UniSound.At(clip, car.position + Vector3.up * 1.6f, volume); }

        // 숫자 그림 한 장(8 x 2 칸: B1, 1 … 12)에서 칸을 고른다. -1 이면 꺼짐
        void ShowNumber(int i)
        {
            shownFloor = i;
            Number(carSign, i);
            foreach (var s in stops) Number(s.sign, i);
        }

        void Number(Renderer r, int i)
        {
            if (!r) return;
            r.enabled = i >= 0;
            if (i >= 0) Cell(r, block, i);
        }

        internal static void Cell(Renderer r, MaterialPropertyBlock b, int i)
        {
            r.GetPropertyBlock(b);
            b.SetVector(BaseMapSt, new Vector4(0.125f, 0.5f, (i % 8) * 0.125f, i < 8 ? 0.5f : 0f));
            r.SetPropertyBlock(b);
        }
    }
}
