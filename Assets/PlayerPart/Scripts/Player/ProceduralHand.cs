using UnityEngine;

namespace OutOfService
{
    /// <summary>Grip = 병·컵처럼 굵은 물건, TightGrip = 손전등처럼 가는 손잡이</summary>
    public enum HandPose { Open, Relaxed, Grip, Fist, TightGrip }

    /// <summary>
    /// 관절로 된 손가락을 코드로 굽힌다 (애니메이션 파일 없이).
    /// 팔 모델의 각 팔(RightArm / LeftArm)에 붙어 있고, 아래 이름의 관절을 찾아 쓴다:
    ///   F0~F3 = 검지~새끼, T = 엄지 / 각 _J1(뿌리) _J2(가운데) _J3(끝)
    /// 관절의 로컬 Y 축 회전(-각도)이 손바닥 쪽으로 굽히는 방향.
    ///
    /// 외부(HandPoseDriver)에서 Pose / Squeeze / Tremble 을 정해 주면 부드럽게 따라간다.
    /// </summary>
    public class ProceduralHand : MonoBehaviour
    {
        public bool isLeft;
        [Tooltip("자세가 바뀌는 속도")] public float poseSpeed = 12f;
        [Tooltip("가만히 있을 때 손가락 꼼지락 크기(도)")] public float fidgetDegrees = 3f;

        /// <summary>목표 자세</summary>
        public HandPose Pose = HandPose.Grip;
        /// <summary>0~1: 꽉 쥐는 정도 추가 (먹을 때 쥐었다 폈다)</summary>
        [Range(0f, 1f)] public float Squeeze;
        /// <summary>0~1: 떨림 (탈진)</summary>
        [Range(0f, 1f)] public float Tremble;

        // [손가락 0~3, 엄지 4][관절 0~2] 자세별 각도 (도)
        private static readonly float[][] OpenA = { new[] { 5f, 5f, 3f }, new[] { 4f, 4f, 3f }, new[] { 6f, 5f, 3f }, new[] { 8f, 6f, 4f }, new[] { -22f, 0f, 0f } };
        private static readonly float[][] RelaxA = { new[] { 16f, 24f, 14f }, new[] { 20f, 28f, 16f }, new[] { 24f, 32f, 18f }, new[] { 28f, 36f, 20f }, new[] { -8f, 10f, 10f } };
        private static readonly float[][] GripA = { new[] { 29f, 52f, 50f }, new[] { 30f, 54f, 50f }, new[] { 31f, 56f, 50f }, new[] { 33f, 58f, 50f }, new[] { 0f, 22f, 25f } };
        private static readonly float[][] TightA = { new[] { 52f, 78f, 58f }, new[] { 55f, 80f, 58f }, new[] { 58f, 82f, 60f }, new[] { 62f, 85f, 62f }, new[] { 27f, 34f, 26f } }; // 엄지가 손전등 몸통을 눌러 감쌈
        private static readonly float[][] FistA = { new[] { 78f, 95f, 70f }, new[] { 80f, 97f, 70f }, new[] { 82f, 98f, 70f }, new[] { 84f, 100f, 72f }, new[] { 22f, 45f, 40f } };

        private readonly Transform[,] _joints = new Transform[5, 3];
        // 진짜 손(Mixamo 뼈대, FirstPersonArmsRig): 관절마다 굽히는 축과 펴진 자세
        private bool _rigged;
        private readonly Vector3[,] _axes = new Vector3[5, 3];
        private readonly Quaternion[,] _rest = new Quaternion[5, 3];
        private readonly float[,] _current = new float[5, 3];
        private bool _found;
        private float _seed;
        private float _regrabUntil = -1f;

        public bool HasJoints { get { Find(); return _found; } }

        private void Awake()
        {
            Find();
            _seed = isLeft ? 37.1f : 11.3f;
            SnapTo(Pose);
        }

        private void Find()
        {
            if (_found) return;
            string[] names = { "F0", "F1", "F2", "F3", "T" };
            bool all = true;
            for (int f = 0; f < 5; f++)
                for (int j = 0; j < 3; j++)
                {
                    _joints[f, j] = FindDeep(transform, names[f] + "_J" + (j + 1));
                    if (_joints[f, j] == null) all = false;
                }
            _found = all;
            if (_found) return;

            // 절차적 손가락이 없으면 진짜 팔(Mixamo)의 손가락 뼈 사용
            var rig = GetComponentInParent<FirstPersonArmsRig>();
            if (rig == null) return;
            all = true;
            for (int f = 0; f < 5; f++)
                for (int j = 0; j < 3; j++)
                {
                    Transform t; Vector3 axis; Quaternion rest;
                    if (!rig.GetFinger(isLeft, f, j, out t, out axis, out rest)) { all = false; continue; }
                    _joints[f, j] = t; _axes[f, j] = axis; _rest[f, j] = rest;
                }
            _found = _rigged = all;
        }

        /// <summary>잠깐 손을 폈다가 다시 쥠 (아이템을 바꿔 들 때)</summary>
        public void Regrab(float openTime = 0.12f)
        {
            _regrabUntil = Time.time + openTime;
        }

        /// <summary>즉시 해당 자세로 (에디터 미리보기, 시작 시)</summary>
        public void SnapTo(HandPose pose)
        {
            Find();
            if (!_found) return;
            float[][] a = Table(pose);
            for (int f = 0; f < 5; f++)
                for (int j = 0; j < 3; j++) _current[f, j] = a[f][j];
            Apply(0f);
        }

        private static float[][] Table(HandPose p)
        {
            switch (p)
            {
                case HandPose.Open: return OpenA;
                case HandPose.Relaxed: return RelaxA;
                case HandPose.Fist: return FistA;
                case HandPose.TightGrip: return TightA;
                default: return GripA;
            }
        }

        private void LateUpdate()
        {
            if (!_found) return;
            HandPose target = Time.time < _regrabUntil ? HandPose.Open : Pose;
            float[][] a = Table(target);
            float[][] fist = FistA;
            float k = 1f - Mathf.Exp(-poseSpeed * Time.deltaTime);

            for (int f = 0; f < 5; f++)
            {
                for (int j = 0; j < 3; j++)
                {
                    float goal = a[f][j];
                    if (Squeeze > 0f) goal = Mathf.Lerp(goal, fist[f][j], Squeeze * 0.35f);
                    _current[f, j] = Mathf.Lerp(_current[f, j], goal, k);
                }
            }
            Apply(Time.time);
        }

        private void Apply(float t)
        {
            for (int f = 0; f < 5; f++)
            {
                for (int j = 0; j < 3; j++)
                {
                    float angle = _current[f, j];
                    if (t > 0f)
                    {
                        // 미세한 꼼지락 (손가락마다 다른 느린 노이즈)
                        angle += (Mathf.PerlinNoise(_seed + f * 3.7f, t * 0.35f + j) - 0.5f) * 2f * fidgetDegrees * (j == 0 ? 0.6f : 1f);
                        // 떨림 (빠른 노이즈)
                        if (Tremble > 0f)
                            angle += (Mathf.PerlinNoise(_seed + f * 5.3f + j * 1.7f, t * 18f) - 0.5f) * 2f * 9f * Tremble;
                    }
                    _joints[f, j].localRotation = _rigged
                        ? _rest[f, j] * Quaternion.AngleAxis(angle, _axes[f, j])
                        : Quaternion.Euler(0f, -angle, 0f);
                }
            }
        }

        private static Transform FindDeep(Transform root, string childName)
        {
            if (root.name == childName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), childName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
