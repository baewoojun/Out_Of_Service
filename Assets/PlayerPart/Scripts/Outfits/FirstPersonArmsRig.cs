using System;
using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 1인칭 "진짜 팔" (Mixamo 캐릭터의 팔 메시 + 뼈대). 팔 모델 프리팹 루트에 붙는다.
    ///  - RightArm / LeftArm (빈 오브젝트, ArmMotion 이 움직임) 안의 손 소켓을 목표로
    ///    어깨-팔꿈치-손목을 2관절 IK 로 맞춘다 → 아이템을 쥔 손이 항상 소켓 위치에.
    ///  - 손가락 관절은 ProceduralHand 가 이 컴포넌트에서 받아 굽힌다 (쥐기·떨림 등 그대로).
    /// 애니메이터 없이 매 프레임 계산 (팔은 원래 T자 자세에서 시작).
    /// 에디터 자동 생성: OutOfService > 플레이어 캐릭터 설정.
    /// </summary>
    [DefaultExecutionOrder(-45)] // ArmMotion(-50) 이 팔 위치를 정한 다음
    public class FirstPersonArmsRig : MonoBehaviour
    {
        [Serializable]
        public class Side
        {
            [Tooltip("ArmMotion 이 움직이는 빈 오브젝트 (RightArm / LeftArm)")] public Transform frame;
            [Tooltip("손 방향 기준 (frame 아래 'Hand': +Z 손가락 방향, -X 손바닥 쪽)")] public Transform handPivot;
            [Tooltip("아이템이 놓이는 곳 = 손바닥 가운데가 갈 곳")] public Transform socket;
            public Transform upper, lower, hand;
            [Tooltip("검지·중지·약지·새끼·엄지 × 관절 3개 (15개)")] public Transform[] fingers = new Transform[15];

            // 초기(T자) 자세에서 계산
            [NonSerialized] public bool ready;
            [NonSerialized] public Quaternion upperBind, lowerBind, handBind;
            [NonSerialized] public Vector3 upperAxisL, upperBendL, lowerAxisL, lowerUpL, handFwdL, handPalmL, handUpL, gripL;
            [NonSerialized] public float lenA, lenB;
            [NonSerialized] public Vector3 palmBindW;
        }

        public Side right = new Side();
        public Side left = new Side();
        [Tooltip("팔꿈치가 향할 방향 (카메라 기준, 오른팔. 왼팔은 좌우 반전)")] public Vector3 elbowHint = new Vector3(0.45f, -0.6f, -0.1f);
        [Tooltip("손바닥 가운데가 손목뼈에서 손바닥 쪽으로 떨어진 거리 (m)")] public float palmDepth = 0.03f;

        [Header("자연스러운 손목")]
        [Tooltip("손목이 팔뚝 방향에서 이 각도(도)까지는 그대로 둠. 넘으면 손(과 든 물건)을 팔뚝 쪽으로 돌려 꺾임을 풀어 줌")]
        [Range(0f, 45f)] public float wristFreeAngle = 12f;
        [Tooltip("넘친 꺾임을 얼마나 풀지 (0 = 안 풂, 1 = 허용 각도까지 완전히)")]
        [Range(0f, 1f)] public float wristRelax = 0.85f;

        /// <summary>
        /// 손마다 손목 펴기 보정을 얼마나 적용할지 (0~1, 기본 1). 손전등을 위에서 감싸 쥘 때처럼
        /// 손바닥 뼈가 팔뚝과 일직선이 아닌 게 자연스러운 자세에선 ArmMotion 이 0 으로 낮춤.
        /// </summary>
        public float RightRelaxScale { get; set; } = 1f;
        public float LeftRelaxScale { get; set; } = 1f;

        [Header("손에 든 물건 겨누기 (손전등 정면)")]
        [Tooltip("겨누기로 손목이 이 각도(도)보다 더 꺾이게 되면 그만큼 덜 겨눔")] [Range(10f, 80f)] public float aimMaxWristBend = 45f;

        /// <summary>
        /// 왼손 물건 겨누기: 소켓 기준 물건 앞방향(LeftAimLocal)이 월드 방향 LeftAimWorld 를 보도록,
        /// 손목 펴기가 끝난 뒤 손 전체를 소켓(손바닥 가운데)을 축으로 최소한만 돌림. LeftAimWeight 0 이면 안 함.
        /// ArmMotion 이 매 프레임 채움 (되먹임 없음: 소켓·물건 방향은 이번 프레임 목표에서 바로 계산).
        /// </summary>
        public Vector3 LeftAimLocal { get; set; }
        public Vector3 LeftAimWorld { get; set; }
        public float LeftAimWeight { get; set; }

        /// <summary>마지막 계산에서 손목이 팔뚝에서 꺾인 각도 (도, 디버그용)</summary>
        public float RightWristBend { get; private set; }
        public float LeftWristBend { get; private set; }

        private bool _init;

        private void Awake() { Init(); }

        public void Init()
        {
            if (_init) return;
            _init = true;
            Bind(right, false);
            Bind(left, true);
        }

        private void Bind(Side s, bool isLeft)
        {
            if (s.upper == null || s.lower == null || s.hand == null) return;
            s.upperBind = s.upper.localRotation;
            s.lowerBind = s.lower.localRotation;
            s.handBind = s.hand.localRotation;
            s.lenA = Vector3.Distance(s.upper.position, s.lower.position);
            s.lenB = Vector3.Distance(s.lower.position, s.hand.position);

            Vector3 fwdW = HandForward(s);
            // 손바닥 방향: (검지뿌리 - 새끼뿌리) 와 손가락 방향의 외적. 왼손은 반대
            Vector3 across = (s.fingers[0] != null && s.fingers[3] != null) ? s.fingers[0].position - s.fingers[3].position : Vector3.forward;
            Vector3 palmW = Vector3.Cross(fwdW, across).normalized;
            if (isLeft) palmW = -palmW;
            palmW = Vector3.ProjectOnPlane(palmW, fwdW).normalized;
            s.palmBindW = palmW;

            Quaternion iu = Quaternion.Inverse(s.upper.rotation), il = Quaternion.Inverse(s.lower.rotation), ih = Quaternion.Inverse(s.hand.rotation);
            s.upperAxisL = iu * (s.lower.position - s.upper.position).normalized;
            // 팔꿈치는 몸 앞쪽으로 굽음 (T자 자세에서 팔뚝이 앞으로 옴)
            s.upperBendL = iu * Vector3.ProjectOnPlane(transform.forward, s.lower.position - s.upper.position).normalized;
            s.lowerAxisL = il * (s.hand.position - s.lower.position).normalized;
            s.lowerUpL = il * Vector3.ProjectOnPlane(-palmW, s.hand.position - s.lower.position).normalized;
            s.handFwdL = ih * fwdW;
            s.handPalmL = ih * palmW;
            s.handUpL = ih * -palmW;
            Vector3 mid = s.fingers[1] != null ? s.fingers[1].position : s.hand.position + fwdW * 0.09f;
            Vector3 grip = Vector3.Lerp(s.hand.position, mid, 0.6f) + palmW * 0.03f;
            s.gripL = ih * (grip - s.hand.position);
            s.ready = true;
        }

        private static Vector3 HandForward(Side s)
        {
            Vector3 mid = s.fingers[1] != null ? s.fingers[1].position : s.hand.position + (s.hand.position - s.lower.position);
            return (mid - s.hand.position).normalized;
        }

        /// <summary>손가락 관절과, 각 관절이 손바닥 쪽으로 굽는 회전축(관절 로컬). ProceduralHand 가 사용.</summary>
        public bool GetFinger(bool isLeft, int finger, int joint, out Transform t, out Vector3 axisL, out Quaternion rest)
        {
            Init();
            Side s = isLeft ? left : right;
            t = s.fingers[finger * 3 + joint];
            axisL = Vector3.right; rest = Quaternion.identity;
            if (t == null || !s.ready) return false;
            rest = t.localRotation;
            Transform next = joint < 2 ? s.fingers[finger * 3 + joint + 1] : null;
            Vector3 dir = next != null ? next.position - t.position : t.position - t.parent.position;
            Vector3 palm = s.palmBindW;
            if (finger == 4) palm = Vector3.Lerp(palm, (s.fingers[3] != null ? s.fingers[3].position : s.hand.position) - t.position, 0.5f).normalized; // 엄지는 새끼 쪽으로 감쌈
            Vector3 axisW = Vector3.Cross(dir.normalized, palm).normalized;
            axisL = Quaternion.Inverse(t.rotation) * axisW;
            return true;
        }

        private void LateUpdate() { Solve(); }

        /// <summary>두 팔 IK 계산 (에디터 미리보기에서도 호출)</summary>
        public void Solve()
        {
            Init();
            SolveWithRelaxedWrist(right, false);
            SolveWithRelaxedWrist(left, true);
        }

        /// <summary>
        /// 1) 원래대로 IK 를 풀고  2) 손목이 팔뚝에서 너무 꺾였으면 손 목표(손·소켓·든 물건 전체)를
        /// 손바닥 가운데(소켓)를 축으로 팔뚝 쪽으로 돌린 뒤  3) 한 번 더 풂.
        /// 소켓을 축으로 돌리므로 물건은 손바닥에 그대로 붙어 있고, 손목만 곧게 펴짐.
        /// </summary>
        private void SolveWithRelaxedWrist(Side s, bool isLeft)
        {
            SolveSide(s, isLeft);
            if (!s.ready || s.socket == null || s.handPivot == null || s.frame == null) return;
            float bend = WristBend(s, out Vector3 axis, out float angle);
            float excess = Mathf.Max(0f, bend - wristFreeAngle) * wristRelax * Mathf.Clamp01(isLeft ? LeftRelaxScale : RightRelaxScale);
            if (excess > 0.1f && axis.sqrMagnitude > 1e-6f)
            {
                s.frame.RotateAround(s.socket.position, axis, excess);
                SolveSide(s, isLeft);
                bend = WristBend(s, out axis, out angle);
            }
            if (isLeft && LeftAimWeight > 0f) bend = Aim(s, isLeft, bend);
            if (isLeft) LeftWristBend = bend; else RightWristBend = bend;
        }

        /// <summary>물건이 목표 방향을 보도록 손 전체를 소켓 축으로 돌리고 다시 풂. 손목이 너무 꺾이면 덜 돌림</summary>
        private float Aim(Side s, bool isLeft, float bendBefore)
        {
            if (LeftAimLocal.sqrMagnitude < 1e-6f || LeftAimWorld.sqrMagnitude < 1e-6f) return bendBefore;
            Vector3 itemFwd = (s.socket.rotation * LeftAimLocal).normalized;
            Quaternion full = Quaternion.FromToRotation(itemFwd, LeftAimWorld.normalized); // 최소 회전 (손이 쓸데없이 비틀리지 않음)
            float w = Mathf.Clamp01(LeftAimWeight);
            // 두 번까지: 손목이 허용보다 꺾이면 반만큼 덜 돌려서 다시
            for (int attempt = 0; attempt < 2; attempt++)
            {
                Quaternion q = Quaternion.Slerp(Quaternion.identity, full, w);
                float ang; Vector3 axis;
                q.ToAngleAxis(out ang, out axis);
                if (ang > 180f) ang -= 360f;
                if (axis.sqrMagnitude < 1e-6f || float.IsNaN(axis.x) || Mathf.Abs(ang) < 0.05f) return bendBefore;
                Vector3 pivot = s.socket.position;
                s.frame.RotateAround(pivot, axis, ang);
                SolveSide(s, isLeft);
                float bend = WristBend(s, out Vector3 _, out float __);
                if (bend <= Mathf.Max(aimMaxWristBend, bendBefore) || attempt == 1) return bend;
                // 너무 꺾임 → 되돌리고 반만 겨눔
                s.frame.RotateAround(pivot, axis, -ang);
                w *= 0.5f;
            }
            SolveSide(s, isLeft);
            return WristBend(s, out Vector3 _a, out float _b);
        }

        /// <summary>손가락 방향이 팔뚝(팔꿈치→손목) 방향에서 벗어난 각도와, 펴 주는 회전축</summary>
        private static float WristBend(Side s, out Vector3 axis, out float angle)
        {
            Vector3 forearm = (s.hand.position - s.lower.position).normalized;
            Vector3 fingers = (s.hand.rotation * s.handFwdL).normalized;
            angle = Vector3.Angle(fingers, forearm);
            axis = Vector3.Cross(fingers, forearm).normalized; // 손가락 방향 → 팔뚝 방향으로 돌리는 축
            return angle;
        }

        private void SolveSide(Side s, bool isLeft)
        {
            if (!s.ready || s.socket == null || s.handPivot == null) return;
            // 매번 T자 자세에서 시작 (비틀림이 쌓이지 않게)
            s.upper.localRotation = s.upperBind;
            s.lower.localRotation = s.lowerBind;
            s.hand.localRotation = s.handBind;

            // 목표 손 방향: Hand 기준 +Z = 손가락, -X = 손바닥 (왼팔은 좌우 반전된 오브젝트라 점으로 계산)
            Transform hp = s.handPivot;
            Vector3 fwdW = (hp.TransformPoint(Vector3.forward) - hp.position).normalized;
            Vector3 palmW = (hp.TransformPoint(Vector3.left) - hp.position).normalized;
            Quaternion handRot = Quaternion.LookRotation(fwdW, -palmW) * Quaternion.Inverse(Quaternion.LookRotation(s.handFwdL, s.handUpL));

            // 손바닥 가운데가 소켓에 오도록 손목 목표 위치
            Vector3 wrist = s.socket.position - handRot * s.gripL;

            Vector3 a = s.upper.position;
            Vector3 toT = wrist - a;
            float d = Mathf.Clamp(toT.magnitude, 0.05f, (s.lenA + s.lenB) * 0.999f);
            Vector3 axis = toT.normalized;
            Vector3 hintL = elbowHint; if (isLeft) hintL.x = -hintL.x;
            Vector3 hintW = transform.TransformPoint(hintL);
            Vector3 bend = Vector3.ProjectOnPlane(hintW - a, axis);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.ProjectOnPlane(-transform.up, axis);
            bend.Normalize();
            float x = (s.lenA * s.lenA - s.lenB * s.lenB + d * d) / (2f * d);
            float h = Mathf.Sqrt(Mathf.Max(0f, s.lenA * s.lenA - x * x));
            Vector3 elbow = a + axis * x + bend * h;
            Vector3 handPos = a + axis * d;

            // 위팔: 팔꿈치를 향하고, 굽는 쪽(손바닥 쪽)이 손 방향으로
            Vector3 upAxisW = (elbow - a).normalized;
            Vector3 upBendW = Vector3.ProjectOnPlane(handPos - elbow, upAxisW);
            if (upBendW.sqrMagnitude < 1e-6f) upBendW = Vector3.ProjectOnPlane(transform.forward, upAxisW);
            s.upper.rotation = Quaternion.LookRotation(upAxisW, upBendW.normalized) * Quaternion.Inverse(Quaternion.LookRotation(s.upperAxisL, s.upperBendL));

            // 아래팔: 손목을 향하고, 비틀림은 손과 맞춤 (손목이 꼬이지 않게)
            Vector3 loAxisW = (handPos - s.lower.position).normalized;
            Vector3 loUpW = Vector3.ProjectOnPlane(handRot * s.handUpL, loAxisW);
            if (loUpW.sqrMagnitude < 1e-6f) loUpW = upBendW;
            s.lower.rotation = Quaternion.LookRotation(loAxisW, loUpW.normalized) * Quaternion.Inverse(Quaternion.LookRotation(s.lowerAxisL, s.lowerUpL));

            s.hand.rotation = handRot;
        }
    }
}
