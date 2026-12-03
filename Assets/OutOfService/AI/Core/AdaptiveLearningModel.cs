using System;
using System.Collections.Generic;

namespace OutOfService.AI
{
    /// <summary>
    /// 플레이어가 괴물을 쫓아내거나 시선을 돌리거나 회피하기 위해 사용하는 기믹/전술 분류.
    /// </summary>
    public enum TacticCategory
    {
        SoundDecoy = 0,     // 소음 유인 (물건 던지기, 라디오/알람, 미끼)
        LightFlash = 1,     // 빛/섬광 (손전등 눈부심, 플래시, 조명 기믹)
        RepelDevice = 2,    // 퇴치 기믹 (소화기, 화염, 경보음, 충격기 등)
        HideSpot = 3,       // 은신처 유형 (캐비닛, 매대 아래, 부스 등)
        DoorBlock = 4,      // 문 닫아 막기/따돌리기
        Custom = 5          // 추후 추가되는 커스텀 기믹
    }

    /// <summary>
    /// 괴물 AI의 기믹 학습 단계.
    /// 초반(Unlearned)에는 100% 통하지만 반복 사용할수록 의심 -> 적응(역추적) -> 완전 면역으로 진화한다.
    /// </summary>
    public enum AdaptationStage
    {
        Unlearned = 0,  // 미학습: 기믹이 정상적으로 100% 통함
        Suspicious = 1, // 의심: 효과 감소, 주변 경계 강화
        Adapted = 2,    // 적응: 거의 통하지 않으며 발신/은신 방향을 역추적 시작
        Immune = 3      // 학습 완료: 후반부 완전 무효화 (무시 또는 즉각 역추적/돌파)
    }

    /// <summary>
    /// 특정 기믹 사용 시점에 AI가 계산한 반응 평가 결과.
    /// </summary>
    public struct TacticEvaluation
    {
        public string TacticKey;
        public TacticCategory Category;
        public AdaptationStage Stage;
        public float Exposure;          // 0.0 ~ 1.0+ (1.0 이상이면 완전 학습)
        public float Effectiveness;     // 0.0 ~ 1.0 (지속시간·유인력·퇴치력 배수)
        public bool ShouldIgnore;       // true면 기믹을 완전히 무시
        public bool ShouldCounterSearch;// true면 유인 지점이 아닌 발신(플레이어 추정) 방향 역추적
        public bool ShouldInspectHiding;// HideSpot 계열에서 은신처 근접 수색/들춰보기 수행 여부
        public int UseCount;
    }

    /// <summary>
    /// 디버그/UI 표시용 학습 기록 스냅샷.
    /// </summary>
    public struct TacticMemorySnapshot
    {
        public string TacticKey;
        public TacticCategory Category;
        public string TacticId;
        public int UseCount;
        public float Exposure;
        public float Effectiveness;
        public AdaptationStage Stage;
    }

    /// <summary>
    /// 에일리언: 아이솔레이션 스타일 적응형 학습 모델 (순수 C#, 단위 테스트 가능).
    /// - 같은 기믹을 반복 사용할수록 효과가 점진적으로 감소하여 후반에는 통하지 않게 된다.
    /// - 같은 카테고리의 다른 기믹으로 바꿔 써도 전이 학습(CategoryTransferWeight)이 일부 누적된다.
    /// - 게임 진행도(퓨즈 확보율, 경과 시간)가 높을수록 학습 속도가 빨라진다.
    /// </summary>
    public class AdaptiveLearningModel
    {
        private class Entry
        {
            public TacticCategory Category;
            public string TacticId;
            public float Exposure;
            public int UseCount;
            public float LastUsedTime;
        }

        public float ExposuresToMaster { get; set; }
        public float CategoryTransferWeight { get; set; }
        public float LateGameLearningMultiplier { get; set; }
        public float DecayPerMinute { get; set; }
        public float GameProgress { get; private set; } // 0..1 (퓨즈 진행도 등)

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();
        private readonly Dictionary<TacticCategory, float> _categoryExposure = new Dictionary<TacticCategory, float>();

        public AdaptiveLearningModel(
            float exposuresToMaster = 4.0f,
            float categoryTransferWeight = 0.35f,
            float lateGameLearningMultiplier = 1.8f,
            float decayPerMinute = 0f)
        {
            ExposuresToMaster = exposuresToMaster > 0.5f ? exposuresToMaster : 0.5f;
            CategoryTransferWeight = Clamp01(categoryTransferWeight);
            LateGameLearningMultiplier = lateGameLearningMultiplier >= 1f ? lateGameLearningMultiplier : 1f;
            DecayPerMinute = decayPerMinute >= 0f ? decayPerMinute : 0f;
        }

        public void SetGameProgress(float progress01)
        {
            GameProgress = Clamp01(progress01);
        }

        public void Reset()
        {
            _entries.Clear();
            _categoryExposure.Clear();
            GameProgress = 0f;
        }

        /// <summary>
        /// 시간 경과에 따른 완만한 망각(기본값 DecayPerMinute = 0 이면 영구 학습 유지).
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (DecayPerMinute <= 0f || deltaTime <= 0f) return;
            float drop = (DecayPerMinute / 60f) * deltaTime;

            var keys = new List<string>(_entries.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                Entry e = _entries[keys[i]];
                // 이미 완전 면역에 도달한 전술은 쉽게 잊지 않도록 감쇠를 20%로 낮춤
                float mult = e.Exposure >= 1f ? 0.2f : 1f;
                e.Exposure = Math.Max(0f, e.Exposure - drop * mult);
            }

            var cats = new List<TacticCategory>(_categoryExposure.Keys);
            for (int i = 0; i < cats.Count; i++)
            {
                TacticCategory c = cats[i];
                _categoryExposure[c] = Math.Max(0f, _categoryExposure[c] - drop * 0.5f);
            }
        }

        /// <summary>
        /// 현재 학습 상태만 조회 (학습도를 올리지 않음).
        /// </summary>
        public TacticEvaluation Evaluate(TacticCategory category, string tacticId)
        {
            string normalizedId = NormalizeId(tacticId);
            string key = BuildKey(category, normalizedId);
            Entry entry;
            _entries.TryGetValue(key, out entry);

            float specific = entry != null ? entry.Exposure : 0f;
            float catExp;
            _categoryExposure.TryGetValue(category, out catExp);
            int count = entry != null ? entry.UseCount : 0;

            return BuildEvaluation(key, category, specific, catExp, count);
        }

        /// <summary>
        /// 플레이어가 기믹을 사용했음을 기록하고, "이번 사용"의 효력과 학습 결과를 반환한다.
        /// 첫 사용은 아직 학습 전 상태를 평가하므로 초반에는 기믹이 확실히 통하고,
        /// 반복할수록 빠르게 저항력이 쌓여 후반에는 무력화된다.
        /// </summary>
        public TacticEvaluation RecordEncounter(
            TacticCategory category,
            string tacticId,
            float intensity = 1f,
            float currentTime = 0f)
        {
            string normalizedId = NormalizeId(tacticId);
            string key = BuildKey(category, normalizedId);

            Entry entry;
            if (!_entries.TryGetValue(key, out entry))
            {
                entry = new Entry
                {
                    Category = category,
                    TacticId = normalizedId,
                    Exposure = 0f,
                    UseCount = 0,
                    LastUsedTime = currentTime
                };
                _entries[key] = entry;
            }

            float catExp;
            _categoryExposure.TryGetValue(category, out catExp);

            // 이번 시도의 효과는 "현재까지 학습된 지식" 기준으로 판정
            // 단, 같은 기믹을 짧은 시간(25초 이내)에 연속 남발하면 즉석 내성 페널티를 부여
            float spamPenalty = (entry.UseCount > 0 && currentTime > 0f && (currentTime - entry.LastUsedTime) < 25f)
                ? 0.14f
                : 0f;

            TacticEvaluation evaluation = BuildEvaluation(
                key,
                category,
                entry.Exposure + spamPenalty,
                catExp,
                entry.UseCount + 1);

            // 사용 직후 학습도 누적 (후반 진행도일수록 학습 속도가 빨라짐)
            float clampedIntensity = intensity > 0.1f ? intensity : 0.1f;
            float progressScale = 1f + GameProgress * (LateGameLearningMultiplier - 1f);
            float gain = (clampedIntensity / ExposuresToMaster) * progressScale;

            entry.Exposure = Math.Min(1.5f, entry.Exposure + gain);
            entry.UseCount++;
            entry.LastUsedTime = currentTime;

            float newCatExp = Math.Min(1.5f, catExp + gain * CategoryTransferWeight);
            _categoryExposure[category] = newCatExp;

            return evaluation;
        }

        public List<TacticMemorySnapshot> GetSnapshots()
        {
            var list = new List<TacticMemorySnapshot>(_entries.Count);
            foreach (KeyValuePair<string, Entry> kv in _entries)
            {
                Entry e = kv.Value;
                float catExp;
                _categoryExposure.TryGetValue(e.Category, out catExp);
                TacticEvaluation ev = BuildEvaluation(kv.Key, e.Category, e.Exposure, catExp, e.UseCount);
                list.Add(new TacticMemorySnapshot
                {
                    TacticKey = kv.Key,
                    Category = e.Category,
                    TacticId = e.TacticId,
                    UseCount = e.UseCount,
                    Exposure = ev.Exposure,
                    Effectiveness = ev.Effectiveness,
                    Stage = ev.Stage
                });
            }
            list.Sort((a, b) => b.Exposure.CompareTo(a.Exposure));
            return list;
        }

        private TacticEvaluation BuildEvaluation(
            string key,
            TacticCategory category,
            float specificExposure,
            float categoryExposure,
            int useCount)
        {
            // 개별 기믹 학습도 + 동종 카테고리 전이 학습도 + 후반부 경계심 가산
            float lateGameBaseline = GameProgress >= 0.65f ? (GameProgress - 0.65f) * 0.45f : 0f;
            float combined = specificExposure + categoryExposure * 0.55f + (useCount > 0 ? lateGameBaseline : 0f);
            if (combined < 0f) combined = 0f;

            AdaptationStage stage;
            float effectiveness;

            if (combined < 0.24f)
            {
                stage = AdaptationStage.Unlearned;
                effectiveness = 1f;
            }
            else if (combined < 0.58f)
            {
                stage = AdaptationStage.Suspicious;
                float t = (combined - 0.24f) / 0.34f;
                effectiveness = Lerp(0.75f, 0.45f, t);
            }
            else if (combined < 0.86f)
            {
                stage = AdaptationStage.Adapted;
                float t = (combined - 0.58f) / 0.28f;
                effectiveness = Lerp(0.35f, 0.12f, t);
            }
            else
            {
                stage = AdaptationStage.Immune;
                effectiveness = 0f;
            }

            return new TacticEvaluation
            {
                TacticKey = key,
                Category = category,
                Stage = stage,
                Exposure = combined,
                Effectiveness = effectiveness,
                ShouldIgnore = stage == AdaptationStage.Immune || effectiveness <= 0.05f,
                ShouldCounterSearch = stage >= AdaptationStage.Adapted &&
                    (category == TacticCategory.SoundDecoy || category == TacticCategory.LightFlash || category == TacticCategory.RepelDevice),
                ShouldInspectHiding = category == TacticCategory.HideSpot && stage >= AdaptationStage.Suspicious,
                UseCount = useCount
            };
        }

        public static string BuildKey(TacticCategory category, string tacticId)
        {
            return category.ToString() + ":" + NormalizeId(tacticId);
        }

        public static string StageToKorean(AdaptationStage stage)
        {
            switch (stage)
            {
                case AdaptationStage.Unlearned: return "미학습";
                case AdaptationStage.Suspicious: return "의심";
                case AdaptationStage.Adapted: return "적응(역추적)";
                case AdaptationStage.Immune: return "면역(무효화)";
                default: return stage.ToString();
            }
        }

        private static string NormalizeId(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return "Default";
            return id.Trim();
        }

        private static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Clamp01(t);
        }
    }
}
