// LWHideSpotVisual.cs — 숨는 소품의 겉모습 동작 (청소도구 캐비닛 문, 사진 부스 커튼)
//   플레이어가 이 소품의 숨는 장소(HideSpot)에 들어가 있으면 "숨은 모습"으로, 아니면 "평소 모습"으로 바꾼다.
//   - doors: 문 경첩 오브젝트. 평소 각도(idleYaw) ↔ 숨었을 때 각도(hiddenYaw) 사이를 부드럽게 돈다 (로컬 Y, 도)
//   - showWhenHidden / hideWhenHidden: 숨었을 때 켜고 끄는 오브젝트 (닫힌 커튼 / 반쯤 걷힌 커튼)
// 프리팹은 LWHidePropsBuilder 가 만든다.
using OutOfService;
using UnityEngine;

namespace LotteWorld.Gameplay
{
    [DisallowMultipleComponent]
    public class LWHideSpotVisual : MonoBehaviour
    {
        public HideSpot spot;
        public Transform[] doors;
        public float[] idleYaw;
        public float[] hiddenYaw;
        [Tooltip("문이 도는 속도 (도/초)")] public float doorSpeed = 240f;
        public GameObject showWhenHidden, hideWhenHidden;

        PlayerHiding hiding;
        float nextFind;
        bool hidden;

        void OnEnable() { hidden = false; Toggle(); }

        void Update()
        {
            if (hiding == null && Time.time >= nextFind) { nextFind = Time.time + 1f; hiding = FindAnyObjectByType<PlayerHiding>(); }
            bool now = hiding != null && spot != null && hiding.CurrentSpot == spot;
            if (now != hidden) { hidden = now; Toggle(); }
            if (doors == null) return;
            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i] == null) continue;
                float target = hidden ? (hiddenYaw != null && i < hiddenYaw.Length ? hiddenYaw[i] : 0f) : (idleYaw != null && i < idleYaw.Length ? idleYaw[i] : 0f);
                var want = Quaternion.Euler(0f, target, 0f);
                doors[i].localRotation = Quaternion.RotateTowards(doors[i].localRotation, want, doorSpeed * Time.deltaTime);
            }
        }

        void Toggle()
        {
            if (showWhenHidden) showWhenHidden.SetActive(hidden);
            if (hideWhenHidden) hideWhenHidden.SetActive(!hidden);
        }
    }
}
