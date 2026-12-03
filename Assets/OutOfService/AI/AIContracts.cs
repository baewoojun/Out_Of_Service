using System;
using System.Collections.Generic;
using UnityEngine;

namespace OutOfService.AI
{
    /// <summary>
    /// 관찰자 AI가 괴물에게 내려주는 대략적인 힌트의 종류.
    /// </summary>
    public enum HintType
    {
        LoudNoise = 0,
        Footsteps = 1,
        FlashlightBeam = 2,
        ObjectiveActivity = 3,
        SuspiciousHiding = 4,
        DoorActivity = 5,
        GimmickDistraction = 6,
        GeneralPresence = 7
    }

    /// <summary>
    /// 관찰자 AI -> 괴물 AI로 전달되는 "대략적인 구역 힌트".
    /// 플레이어의 정확한 좌표가 아니라 구역 중심/오차가 섞인 좌표와 수색 반경만 전달한다.
    /// </summary>
    [Serializable]
    public struct DirectorHint
    {
        public string ZoneName;
        public Vector3 ApproxPosition;
        public float SearchRadius;
        public HintType Type;
        public float Urgency;           // 0 ~ 1
        public string Description;      // 예: "열차 주변에서 큰 소음 감지됨"
        public float Timestamp;
        public bool HasSuspectedDirection;
        public Vector3 SuspectedSourceDirection;
    }

    /// <summary>
    /// 플레이어가 괴물의 시선을 돌리거나 쫓아내기 위해 사용한 기믹 자극 데이터.
    /// </summary>
    [Serializable]
    public struct GimmickStimulus
    {
        public Vector3 Position;            // 기믹이 작동한 위치 (예: 던진 물건 착탄점, 섬광 위치)
        public Vector3 InstigatorPosition;  // 기믹을 발동시킨 플레이어 위치 (적응 2단계 이상일 때만 대략적 역추적에 활용)
        public bool HasInstigatorPosition;
        public float EffectiveRadius;       // 괴물이 반응할 최대 반경(m)
        public float BaseDuration;          // 미학습(초반) 기준 유인/퇴치 지속 시간(초)
        public TacticCategory Category;
        public string TacticId;             // 예: "ThrownProduct", "RadioDecoy", "Flashbang", "FireExtinguisher"
        public bool IsRepel;                // true = 퇴치(물러남/경직), false = 시선 돌리기/유인
        public GameObject Source;
    }

    /// <summary>
    /// 기믹 이벤트 버스.
    /// 어떤 기믹(물건 던지기, 라디오 미끼, 섬광탄, 소화기, 문 닫기 등)이든 이 버스로 호출하면
    /// 관찰자 AI와 괴물의 학습 메모리가 자동으로 연동된다.
    /// </summary>
    public static class GimmickEvents
    {
        public static event Action<GimmickStimulus> OnGimmickTriggered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnGimmickTriggered = null;
        }

        public static void Emit(GimmickStimulus stimulus)
        {
            if (OnGimmickTriggered != null)
            {
                OnGimmickTriggered(stimulus);
            }
        }

        public static void EmitSoundDecoy(
            Vector3 position,
            float radius,
            string tacticId,
            float baseDuration = 8f,
            GameObject source = null,
            Vector3? instigatorPos = null)
        {
            Emit(new GimmickStimulus
            {
                Position = position,
                InstigatorPosition = instigatorPos.HasValue ? instigatorPos.Value : position,
                HasInstigatorPosition = instigatorPos.HasValue,
                EffectiveRadius = radius,
                BaseDuration = baseDuration,
                Category = TacticCategory.SoundDecoy,
                TacticId = tacticId,
                IsRepel = false,
                Source = source
            });
        }

        public static void EmitLightFlash(
            Vector3 position,
            float radius,
            string tacticId,
            float baseDuration = 4.5f,
            bool isRepel = true,
            GameObject source = null,
            Vector3? instigatorPos = null)
        {
            Emit(new GimmickStimulus
            {
                Position = position,
                InstigatorPosition = instigatorPos.HasValue ? instigatorPos.Value : position,
                HasInstigatorPosition = instigatorPos.HasValue,
                EffectiveRadius = radius,
                BaseDuration = baseDuration,
                Category = TacticCategory.LightFlash,
                TacticId = tacticId,
                IsRepel = isRepel,
                Source = source
            });
        }

        public static void EmitRepel(
            Vector3 position,
            float radius,
            string tacticId,
            float baseDuration = 7f,
            GameObject source = null,
            Vector3? instigatorPos = null)
        {
            Emit(new GimmickStimulus
            {
                Position = position,
                InstigatorPosition = instigatorPos.HasValue ? instigatorPos.Value : position,
                HasInstigatorPosition = instigatorPos.HasValue,
                EffectiveRadius = radius,
                BaseDuration = baseDuration,
                Category = TacticCategory.RepelDevice,
                TacticId = tacticId,
                IsRepel = true,
                Source = source
            });
        }
    }

    /// <summary>
    /// 관찰자 AI(ObserverDirectorAI)가 지휘할 수 있는 괴물 공통 인터페이스.
    /// BunnyMonster, BunnyTwin, TurtleMonster, MarketThreat 등 모든 괴물이 구현한다.
    /// </summary>
    public interface IObserverControlledMonster
    {
        Transform MonsterTransform { get; }
        string MonsterName { get; }
        string CurrentStateName { get; }
        string NavigationModeName { get; }
        bool IsActiveAndReady { get; }
        bool IsChasing { get; }
        bool IsSearching { get; }

        void ReceiveDirectorHint(DirectorHint hint);
        void ApplyGimmickStimulus(GimmickStimulus stimulus, TacticEvaluation evaluation);
        void DirectPatrolAwayFrom(Vector3 avoidPosition, float minDistance);
        void SetPatrolAnchors(IReadOnlyList<Vector3> anchors);
    }
}
