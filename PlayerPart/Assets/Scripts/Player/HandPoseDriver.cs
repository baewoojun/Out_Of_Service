using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 상황에 따라 손가락 자세를 정한다. Player 에 붙인다.
    ///  - 아이템/손전등을 들면 쥔 손, 빈손이면 살짝 편 손
    ///  - 아이템을 바꿔 들 때 손을 폈다가 다시 쥠
    ///  - 먹는 중: 쥐었다 풀었다 / 숨는 중: 주먹을 꽉
    ///  - 탈진하면 손가락이 떨림
    /// 팔 모델에 ProceduralHand 가 없으면(진짜 에셋 등) 아무것도 하지 않는다.
    /// </summary>
    public class HandPoseDriver : MonoBehaviour
    {
        [Tooltip("탈진했을 때 떨림")] [Range(0f, 1f)] public float exhaustedTremble = 0.25f;
        public float eatSqueezeSpeed = 7f;

        private PlayerOutfit _outfit;
        private HeldItemView _held;
        private ItemUser _itemUser;
        private PlayerHiding _hiding;
        private PlayerDeath _death;
        private PlayerStamina _stamina;

        private GameObject _boundArms;
        private ProceduralHand _right, _left;
        private float _tremble;
        private PlayerController _controller;

        private void Awake()
        {
            _outfit = GetComponent<PlayerOutfit>();
            _held = GetComponent<HeldItemView>();
            _itemUser = GetComponent<ItemUser>();
            _hiding = GetComponent<PlayerHiding>();
            _death = GetComponent<PlayerDeath>();
            _stamina = GetComponent<PlayerStamina>();
            _controller = GetComponent<PlayerController>();
        }

        private void OnEnable() { if (_held != null) _held.RightItemSwapped += OnSwapped; }
        private void OnDisable() { if (_held != null) _held.RightItemSwapped -= OnSwapped; }

        private void OnSwapped()
        {
            if (_right != null) _right.Regrab();
        }

        private void Bind()
        {
            _boundArms = _outfit != null ? _outfit.ArmsInstance : null;
            _right = _left = null;
            if (_boundArms == null) return;
            foreach (var h in _boundArms.GetComponentsInChildren<ProceduralHand>(true))
            {
                if (h.isLeft) _left = h; else _right = h;
            }
        }

        private void Update()
        {
            if (_outfit != null && _outfit.ArmsInstance != _boundArms) Bind();
            if (_right == null && _left == null) return;

            bool hidden = _hiding != null && _hiding.IsHidden;
            bool eating = _itemUser != null && _itemUser.IsUsing;
            bool dead = _death != null && _death.IsDead;

            bool sprinting = _controller != null && _controller.State == MoveState.Sprint && !_controller.IsMovementLocked;
            // 빈손으로 달릴 땐 가볍게 주먹 (실제로 뛸 때 손을 펴고 뛰지 않음)
            HandPose rightPose = hidden ? HandPose.Fist : (_held != null && _held.RightHolding ? HandPose.Grip : (sprinting ? HandPose.Fist : HandPose.Relaxed));
            HandPose leftPose = hidden ? HandPose.Fist : (_held != null && _held.LeftHolding ? HandPose.TightGrip : HandPose.Relaxed); // 손전등은 가는 손잡이라 꽉
            if (dead) rightPose = leftPose = HandPose.Open;

            float squeeze = eating ? 0.5f + 0.5f * Mathf.Sin(Time.time * eatSqueezeSpeed) : 0f;

            // 떨림: 탈진했을 때
            float target = 0f;
            if (_stamina != null && _stamina.IsExhausted && !dead) target = exhaustedTremble;
            _tremble = Mathf.MoveTowards(_tremble, target, Time.deltaTime * 2f);

            if (_right != null) { _right.Pose = rightPose; _right.Squeeze = squeeze; _right.Tremble = _tremble; }
            if (_left != null) { _left.Pose = leftPose; _left.Squeeze = 0f; _left.Tremble = _tremble; }
        }
    }
}
