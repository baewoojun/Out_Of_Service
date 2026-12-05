// CaughtCutsceneModel.cs — 이 괴물에게 잡혔을 때 잡힘 컷신에 띄울 모델을 정한다.
// 없으면 컷신은 기본 모델(Resources/OutOfServiceCutscene/CaughtMonster, 토끼)을 띄운다.
// 컷신 모델은 겉모습만 있는 프리팹이어야 한다 (모델 + Animator, 필요하면 MonsterFormPose). 괴물 AI 가 붙은 프리팹을 넣으면
// 생성되는 순간 AI 의 Awake 가 돌아 버린다.
using UnityEngine;

namespace OutOfService
{
    public class CaughtCutsceneModel : MonoBehaviour
    {
        [Tooltip("잡힘 컷신에 띄울 겉모습 전용 프리팹")] public GameObject cutscenePrefab;
    }
}
