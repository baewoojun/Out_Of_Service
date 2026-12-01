using UnityEngine;
using UnityEngine.Events;

namespace OutOfService
{
    /// <summary>
    /// 탈출 키 아이템이 필요한 잠금 장치 (출구 문, 하역장 셔터, 정문 등).
    /// 예) 이마트 출구: requiredKey = 계산대 마감키, requiredCount = 3
    ///     홈플러스 셔터: requiredKey = 퓨즈, requiredCount = 1
    /// 열리면 onUnlocked 이벤트 → 맵 담당이 문 애니메이션/다음 맵 로드를 연결.
    /// </summary>
    public class KeyLock : MonoBehaviour, IInteractable
    {
        public string lockName = "출구";
        public ItemData requiredKey;
        [Min(1)] public int requiredCount = 1;
        [Tooltip("열 때 키를 인벤토리에서 제거할지")] public bool consumeKeys = true;
        [Tooltip("열린 뒤 비활성화할 오브젝트 (간단한 문 처리용, 선택)")] public GameObject disableOnUnlock;

        public AudioSource sfx;
        public AudioClip lockedClip;
        public AudioClip unlockClip;

        public UnityEvent onUnlocked = new UnityEvent();

        public bool IsUnlocked { get; private set; }

        public string GetPrompt(PlayerInteractor interactor)
        {
            int have = interactor.Inventory != null ? interactor.Inventory.Count(requiredKey) : 0;
            string keyName = requiredKey != null ? requiredKey.displayName : "열쇠";
            if (have >= requiredCount) return "[E] " + lockName + " 열기";
            return lockName + " — " + keyName + " " + have + "/" + requiredCount;
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return !IsUnlocked && requiredKey != null;
        }

        public void Interact(PlayerInteractor interactor)
        {
            var inv = interactor.Inventory;
            if (inv == null || !inv.Has(requiredKey, requiredCount))
            {
                HudMessage.Show(requiredKey.displayName + "이(가) 더 필요하다.");
                if (sfx != null && lockedClip != null) sfx.PlayOneShot(lockedClip);
                return;
            }

            if (consumeKeys) inv.Remove(requiredKey, requiredCount);
            IsUnlocked = true;
            if (sfx != null && unlockClip != null) sfx.PlayOneShot(unlockClip);
            if (disableOnUnlock != null) disableOnUnlock.SetActive(false);
            onUnlocked.Invoke();
        }
    }
}
