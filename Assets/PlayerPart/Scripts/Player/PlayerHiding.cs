using System;
using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 숨기 상태 관리. 괴물 AI 는 PlayerHiding.IsHidden 을 보고 시야 감지를 무시하면 된다.
    /// (예: 출석 부르는 교수 — 이름이 불렸을 때 IsHidden == false 면 추격)
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerHiding : MonoBehaviour
    {
        public bool IsHidden { get { return CurrentSpot != null; } }
        public HideSpot CurrentSpot { get; private set; }
        public Vector3 EntryEyePosition { get; private set; }

        /// <summary>(숨었는지, 장소)</summary>
        public event Action<bool, HideSpot> HiddenChanged;

        private PlayerController _controller;
        private Transform _cameraPivot;
        private Quaternion _savedCamRot;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _cameraPivot = _controller.cameraPivot;
        }

        public bool Enter(HideSpot spot)
        {
            if (IsHidden || spot == null || spot.hidePoint == null) return false;
            EntryEyePosition = _controller.StableEyePosition;
            CurrentSpot = spot;
            _controller.LockMovement(this);
            _controller.SetCoverCrouch(spot.crouchBehindCover);
            if (spot.lockLook) _controller.LockLook(this);
            _controller.Teleport(spot.hidePoint.position, spot.hidePoint.rotation);
            _controller.SetCollisionEnabled(false);
            if (_cameraPivot != null)
            {
                _savedCamRot = _cameraPivot.localRotation;
                _cameraPivot.localRotation = Quaternion.identity;
            }
            if (HiddenChanged != null) HiddenChanged(true, spot);
            return true;
        }

        public void Exit()
        {
            if (!IsHidden) return;
            HideSpot spot = CurrentSpot;
            CurrentSpot = null;
            _controller.SetCoverCrouch(false);
            Transform exit = spot.exitPoint != null ? spot.exitPoint : spot.transform;
            _controller.SetCollisionEnabled(true);
            _controller.Teleport(exit.position, exit.rotation);
            if (_cameraPivot != null) _cameraPivot.localRotation = _savedCamRot;
            _controller.UnlockMovement(this);
            _controller.UnlockLook(this);
            if (HiddenChanged != null) HiddenChanged(false, spot);
        }
    }
}
