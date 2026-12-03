using System;
using System.Collections.Generic;
using UnityEngine;

namespace OutOfService.AI
{
    /// <summary>
    /// 괴물의 기믹 학습 기억을 관리하는 컴포넌트.
    /// ObserverDirectorAI에 붙이면 맵 전체 괴물이 학습을 공유하고,
    /// 개별 괴물에 붙이면 개체별 학습으로 동작한다.
    /// </summary>
    public class MonsterLearningMemory : MonoBehaviour
    {
        [Header("학습 곡선 설정")]
        [Tooltip("초반 기준으로 같은 기믹이 완전 면역(0%)에 도달하기까지 필요한 대략적 사용 횟수")]
        public float exposuresToMaster = 4.0f;

        [Tooltip("같은 계열의 다른 기믹으로 바꿔 써도 전이되는 학습 비율 (0~1)")]
        [Range(0f, 1f)]
        public float categoryTransferWeight = 0.35f;

        [Tooltip("후반부(퓨즈 대부분 확보 시) 학습 속도 배수")]
        [Range(1f, 3f)]
        public float lateGameLearningMultiplier = 1.8f;

        [Tooltip("시간 경과 시 분당 망각 속도 (0 = 한 번 학습한 기믹은 후반까지 계속 안 통함)")]
        [Min(0f)]
        public float decayPerMinute = 0f;

        [Tooltip("학습 단계가 상승할 때 Console에 로그 출력")]
        public bool logAdaptationEvents = true;

        public AdaptiveLearningModel Model { get; private set; }

        /// <summary>학습 단계가 변했거나 기믹이 기록될 때 발생 (평가결과, 안내 문구)</summary>
        public event Action<TacticEvaluation, string> OnTacticAdapted;

        private readonly Dictionary<string, AdaptationStage> _lastNotifiedStages = new Dictionary<string, AdaptationStage>();

        private void Awake()
        {
            EnsureModel();
        }

        private void EnsureModel()
        {
            if (Model == null)
            {
                Model = new AdaptiveLearningModel(
                    exposuresToMaster,
                    categoryTransferWeight,
                    lateGameLearningMultiplier,
                    decayPerMinute);
            }
        }

        private void Update()
        {
            EnsureModel();
            Model.ExposuresToMaster = Mathf.Max(0.5f, exposuresToMaster);
            Model.CategoryTransferWeight = categoryTransferWeight;
            Model.LateGameLearningMultiplier = lateGameLearningMultiplier;
            Model.DecayPerMinute = decayPerMinute;
            Model.Tick(Time.deltaTime);
        }

        public void SetGameProgress(float progress01)
        {
            EnsureModel();
            Model.SetGameProgress(progress01);
        }

        public void ResetMemory()
        {
            EnsureModel();
            Model.Reset();
            _lastNotifiedStages.Clear();
        }

        public TacticEvaluation Evaluate(TacticCategory category, string tacticId)
        {
            EnsureModel();
            return Model.Evaluate(category, tacticId);
        }

        public TacticEvaluation RecordUse(TacticCategory category, string tacticId, float intensity = 1f)
        {
            EnsureModel();
            string key = AdaptiveLearningModel.BuildKey(category, tacticId);

            AdaptationStage prevStage;
            if (!_lastNotifiedStages.TryGetValue(key, out prevStage))
            {
                prevStage = AdaptationStage.Unlearned;
            }

            TacticEvaluation eval = Model.RecordEncounter(category, tacticId, intensity, Time.time);
            // 사용 후 누적된 다음 상태도 체크해서 단계가 올랐으면 이벤트 발행
            TacticEvaluation afterEval = Model.Evaluate(category, tacticId);

            if (afterEval.Stage > prevStage)
            {
                _lastNotifiedStages[key] = afterEval.Stage;
                string msg = string.Format(
                    "[AI 학습] {0}({1}) → {2} (다음 효과 {3:0}%)",
                    CategoryToKorean(category),
                    string.IsNullOrEmpty(tacticId) ? "기본" : tacticId,
                    AdaptiveLearningModel.StageToKorean(afterEval.Stage),
                    afterEval.Effectiveness * 100f);
                if (logAdaptationEvents) Debug.Log(msg);
                if (OnTacticAdapted != null) OnTacticAdapted(afterEval, msg);
            }

            return eval;
        }

        public List<TacticMemorySnapshot> GetSnapshots()
        {
            EnsureModel();
            return Model.GetSnapshots();
        }

        public static string CategoryToKorean(TacticCategory category)
        {
            switch (category)
            {
                case TacticCategory.SoundDecoy: return "소음 유인";
                case TacticCategory.LightFlash: return "빛/섬광";
                case TacticCategory.RepelDevice: return "퇴치 기믹";
                case TacticCategory.HideSpot: return "은신처";
                case TacticCategory.DoorBlock: return "문 차단";
                default: return "기타 기믹";
            }
        }
    }
}
