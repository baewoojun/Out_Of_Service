using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 숨을 수 있는 장소 (냉장 쇼케이스, 매대 아래, 탈의실, 사물함 …).
    /// 콜라이더가 있는 오브젝트에 붙이고, 자식으로 HidePoint / ExitPoint 빈 오브젝트를 만들어 연결.
    /// </summary>
    public class HideSpot : MonoBehaviour, IInteractable
    {
        public string spotName = "매대 아래";
        [Tooltip("숨었을 때 플레이어(발 위치)가 놓일 곳. 방향 = 바라볼 방향")]
        public Transform hidePoint;
        [Tooltip("나올 때 위치. 비우면 이 오브젝트 위치")]
        public Transform exitPoint;
        [Tooltip("숨은 동안 시점 회전을 막을지 (좁은 틈으로만 보게)")]
        public bool lockLook;
        [Tooltip("낮은 매대나 카운터 뒤에서 몸을 낮춰 숨기")]
        public bool crouchBehindCover;

        public AudioSource sfx;
        public AudioClip enterClip;
        public AudioClip exitClip;

        public string GetPrompt(PlayerInteractor interactor)
        {
            bool hidden = interactor.Hiding != null && interactor.Hiding.CurrentSpot == this;
            return hidden ? "[E] 나오기" : "[E] " + spotName + "에 숨기";
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (interactor.Hiding == null) return false;
            return !interactor.Hiding.IsHidden || interactor.Hiding.CurrentSpot == this;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (interactor.Hiding.CurrentSpot == this)
            {
                interactor.Hiding.Exit();
                Play(exitClip);
            }
            else if (interactor.Hiding.Enter(this))
            {
                Play(enterClip);
            }
        }

        private void Play(AudioClip clip)
        {
            if (sfx != null && clip != null) sfx.PlayOneShot(clip);
        }

        private void OnDrawGizmos()
        {
            if (hidePoint != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(hidePoint.position, 0.2f);
                Gizmos.DrawRay(hidePoint.position, hidePoint.forward * 0.5f);
            }
            if (exitPoint != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(exitPoint.position, 0.2f);
            }
        }
    }
}
