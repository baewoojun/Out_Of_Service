using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 옷(외형) 정의. Project 창 우클릭 > Create > OutOfService > Outfit.
    /// 1인칭이라 화면에 보이는 건 armsPrefab(팔·손), bodyPrefab 은 그림자/반사용 전신 모델(선택).
    /// 예) 캐주얼(시작 복장), 마트 근무복, 더러워진 근무복, 찢어진 근무복 …
    /// </summary>
    [CreateAssetMenu(menuName = "OutOfService/Outfit", fileName = "Outfit_")]
    public class OutfitData : ScriptableObject
    {
        public string id = "outfit_id";
        public string displayName = "옷";
        [TextArea] public string description;

        [Tooltip("1인칭 팔 모델. CameraPivot 아래 armsAnchor 에 생성됨")]
        public GameObject armsPrefab;
        [Tooltip("전신 모델 (그림자·거울용, 선택). Player 아래 bodyAnchor 에 생성됨")]
        public GameObject bodyPrefab;

        [Tooltip("갈아입을 때 재생할 소리 (지퍼, 옷 스치는 소리)")]
        public AudioClip changeClip;
    }
}
