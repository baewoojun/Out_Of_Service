using UnityEngine;
using UnityEngine.Events;

namespace OutOfService
{
    /// <summary>
    /// 옷을 얻어 갈아입는 장소 (직원 탈의실 사물함, 행거, 분실물 보관함 …).
    /// E 를 누르면 changeDuration 초 동안 갈아입고, 외형이 바뀐다.
    /// swapLeavesPrevious 가 켜져 있으면 벗은 옷이 사물함에 남아 다시 바꿔 입을 수 있다.
    /// </summary>
    public class OutfitLocker : MonoBehaviour, IInteractable
    {
        public string lockerName = "직원 사물함";
        public OutfitData outfit;
        [Tooltip("갈아입는 시간(초). 이동 불가, 맞으면 취소")] public float changeDuration = 2f;
        [Tooltip("벗은 옷을 사물함에 남길지 (끄면 한 번 입으면 빈 사물함)")] public bool swapLeavesPrevious = true;
        [Tooltip("사물함 안에 걸린 옷 모양 (옷이 있을 때만 보임, 선택)")] public GameObject displayObject;

        [Tooltip("갈아입기 완료 시 (새 옷) — 스토리 진행, 컷신 트리거 등")]
        public UnityEvent<OutfitData> onChanged = new UnityEvent<OutfitData>();

        private void Start()
        {
            RefreshDisplay();
        }

        public string GetPrompt(PlayerInteractor interactor)
        {
            var po = interactor.Outfit;
            if (po != null && po.IsChanging) return "갈아입는 중… " + Mathf.RoundToInt(po.Progress * 100f) + "%";
            if (outfit == null) return lockerName + " (비어 있음)";
            return "[E] " + outfit.displayName + "(으)로 갈아입기";
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            var po = interactor.Outfit;
            if (po == null) return false;
            if (po.IsChanging) return true; // 진행률 표시용 (Interact 는 무시됨)
            return outfit != null && po.Current != outfit;
        }

        public void Interact(PlayerInteractor interactor)
        {
            var po = interactor.Outfit;
            if (po == null || po.IsChanging || outfit == null) return;

            OutfitData taking = outfit;
            po.BeginChange(taking, changeDuration, previous =>
            {
                outfit = swapLeavesPrevious ? previous : null;
                RefreshDisplay();
                onChanged.Invoke(taking);
            });
        }

        private void RefreshDisplay()
        {
            if (displayObject != null) displayObject.SetActive(outfit != null);
        }
    }
}
