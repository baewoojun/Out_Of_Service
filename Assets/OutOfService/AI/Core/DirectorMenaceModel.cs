using System;

namespace OutOfService.AI
{
    /// <summary>
    /// 에일리언: 아이솔레이션식 관찰자(Director) AI의 공포 페이싱 단계.
    /// - BuildUp: 긴장 고조 (플레이어 구역으로 대략적인 힌트 전송)
    /// - Peak: 근접 교전·추격·집중 수색 절정
    /// - Relief: 과도한 캠핑 방지 (잠시 힌트를 멈추고 괴물을 먼 구역으로 이완시킴)
    /// </summary>
    public enum DirectorPhase
    {
        BuildUp = 0,
        Peak = 1,
        Relief = 2
    }

    /// <summary>
    /// 관찰자 AI의 위협도(Menace) 및 힌트 발송 주기 계산 모델 (순수 C#).
    /// </summary>
    public class DirectorMenaceModel
    {
        public float Menace { get; private set; }             // 0 ~ 100
        public DirectorPhase Phase { get; private set; }
        public float SuspicionScore { get; private set; }     // 플레이어의 눈에 띄는 행동 누적치 (0 ~ 100)
        public float GameProgress { get; private set; }       // 0 ~ 1 (퓨즈 진행도)
        public float TimeSinceLastHint { get; private set; }
        public float ReliefRemaining { get; private set; }

        public float PeakThreshold { get; set; }
        public float ReliefTriggerMenace { get; set; }
        public float ReliefExitMenace { get; set; }
        public float MinReliefSeconds { get; set; }
        public float BaseHintCooldown { get; set; }
        public float LoudNoiseMinCooldown { get; set; }
        public float SuspicionTriggerThreshold { get; set; }

        // ---- 목줄(Leash): 조용히 다니는 플레이어에게도 괴물이 너무 오래 멀어지지 않게 한다 (Alien: Isolation의 관찰자 방식)
        /// <summary>가장 가까운 괴물이 이 거리(m) 안에 있으면 "압박 중"으로 본다.</summary>
        public float LeashDistance { get; set; }
        /// <summary>압박이 없는 시간이 이만큼(초) 쌓이면 괴물을 플레이어 쪽 구역으로 보낸다 (후반일수록 짧아짐).</summary>
        public float LeashIdleSeconds { get; set; }
        /// <summary>괴물이 멀리 있고 추격·근처 수색도 없는 채로 지난 시간(초). Relief 동안에는 쌓이지 않는다.</summary>
        public float TimeWithoutPressure { get; private set; }

        /// <summary>지금 진행도에서 목줄이 당겨지기까지 필요한 압박 없는 시간(초).</summary>
        public float EffectiveLeashIdleSeconds
        {
            get { return LeashIdleSeconds * (1f - GameProgress * 0.4f); }
        }

        /// <summary>BuildUp 단계에서 압박 없는 시간이 기준을 넘으면 true. 당긴 뒤에는 <see cref="ConsumeLeashPull"/>을 호출한다.</summary>
        public bool ShouldPullMonsterCloser
        {
            get { return Phase == DirectorPhase.BuildUp && LeashIdleSeconds > 0f && TimeWithoutPressure >= EffectiveLeashIdleSeconds; }
        }

        /// <summary>목줄을 당겨 힌트를 보낸 뒤 호출. 압박 타이머와 일반 힌트 쿨다운을 처음부터 다시 센다.</summary>
        public void ConsumeLeashPull()
        {
            TimeWithoutPressure = 0f;
            TimeSinceLastHint = 0f;
        }

        public bool ShouldReleaseLeash
        {
            get { return Phase == DirectorPhase.Relief; }
        }

        public DirectorMenaceModel(
            float peakThreshold = 55f,
            float reliefTriggerMenace = 92f,
            float reliefExitMenace = 28f,
            float minReliefSeconds = 16f,
            float baseHintCooldown = 18f,
            float loudNoiseMinCooldown = 5f,
            float suspicionTriggerThreshold = 35f,
            float leashDistance = 30f,
            float leashIdleSeconds = 40f)
        {
            LeashDistance = leashDistance;
            LeashIdleSeconds = leashIdleSeconds;
            PeakThreshold = peakThreshold;
            ReliefTriggerMenace = reliefTriggerMenace;
            ReliefExitMenace = reliefExitMenace;
            MinReliefSeconds = minReliefSeconds;
            BaseHintCooldown = baseHintCooldown;
            LoudNoiseMinCooldown = loudNoiseMinCooldown;
            SuspicionTriggerThreshold = suspicionTriggerThreshold;
            Phase = DirectorPhase.BuildUp;
            TimeSinceLastHint = baseHintCooldown;
        }

        public void SetGameProgress(float progress01)
        {
            GameProgress = Clamp01(progress01);
        }

        public void Reset()
        {
            Menace = 0f;
            SuspicionScore = 0f;
            Phase = DirectorPhase.BuildUp;
            TimeSinceLastHint = BaseHintCooldown;
            ReliefRemaining = 0f;
            TimeWithoutPressure = 0f;
        }

        /// <summary>
        /// 플레이어가 눈에 띄는 행동(큰 소음, 달리기, 문, 퓨즈 확보, 손전등 등)을 했을 때 의심도 누적.
        /// </summary>
        public void AddConspicuousActivity(float amount)
        {
            if (amount <= 0f) return;
            // 후반부에는 관찰자 AI가 더 민감하게 반응
            float mult = 1f + GameProgress * 0.45f;
            SuspicionScore = Math.Min(100f, SuspicionScore + amount * mult);
        }

        /// <summary>
        /// 매 프레임 갱신.
        /// </summary>
        /// <param name="deltaTime">경과 시간</param>
        /// <param name="nearestMonsterDist">가장 가까운 괴물과 플레이어 사이 거리(m)</param>
        /// <param name="anyMonsterChasing">추격 중인 괴물이 있는지</param>
        /// <param name="anyMonsterSearching">수색 중인 괴물이 있는지</param>
        /// <param name="playerHidden">플레이어가 숨어 있는지</param>
        public void Tick(
            float deltaTime,
            float nearestMonsterDist,
            bool anyMonsterChasing,
            bool anyMonsterSearching,
            bool playerHidden)
        {
            if (deltaTime <= 0f) return;

            TimeSinceLastHint += deltaTime;
            SuspicionScore = Math.Max(0f, SuspicionScore - 4.5f * deltaTime);

            // 1. 위협도(Menace) 증감
            float menaceDelta = 0f;
            if (anyMonsterChasing)
            {
                menaceDelta += 22f;
            }
            else if (nearestMonsterDist < 12f)
            {
                float prox = 1f - Clamp01(nearestMonsterDist / 12f);
                menaceDelta += (6f + 14f * prox) * (playerHidden ? 1.25f : 1f);
            }
            else if (anyMonsterSearching && nearestMonsterDist < 22f)
            {
                menaceDelta += 5.5f;
            }
            else
            {
                // 괴물이 멀리 떨어져 있으면 위협도가 천천히 식음
                float coolRate = Phase == DirectorPhase.Relief ? 6.5f : 4.2f;
                menaceDelta -= coolRate;
            }

            Menace = Clamp(Menace + menaceDelta * deltaTime, 0f, 100f);

            // 목줄 타이머: 괴물이 가까이 있거나, 쫓거나, 근처를 뒤지면 압박 중. Relief(이완)는 일부러 멀리 보낸 것이므로 세지 않는다.
            // 숨어 있는 동안도 세지 않는다: 숨으면 괴물이 떠나는 것이 규칙이라, 목줄이 괴물을 은신처로 되돌려 보내면 안 된다.
            bool underPressure = anyMonsterChasing
                || nearestMonsterDist <= LeashDistance
                || (anyMonsterSearching && nearestMonsterDist < LeashDistance * 1.5f);
            if (underPressure) TimeWithoutPressure = 0f;
            else if (Phase != DirectorPhase.Relief && !playerHidden) TimeWithoutPressure += deltaTime;

            // 2. 페이싱 상태 전이 (BuildUp <-> Peak -> Relief -> BuildUp)
            if (Phase == DirectorPhase.Relief)
            {
                ReliefRemaining = Math.Max(0f, ReliefRemaining - deltaTime);
                // 이완 중이라도 플레이어가 직접 발각돼 추격당하면 Peak로 전환
                if (anyMonsterChasing)
                {
                    Phase = DirectorPhase.Peak;
                    ReliefRemaining = 0f;
                }
                else if (ReliefRemaining <= 0f && Menace <= ReliefExitMenace)
                {
                    Phase = DirectorPhase.BuildUp;
                }
            }
            else if (Phase == DirectorPhase.Peak)
            {
                // 추격이 끝나고 위협도가 최대치에 도달했다면 잠시 이완 단계 진입 (에일리언 특유의 완급 조절)
                if (!anyMonsterChasing && Menace >= ReliefTriggerMenace)
                {
                    Phase = DirectorPhase.Relief;
                    ReliefRemaining = MinReliefSeconds * (1f - GameProgress * 0.3f);
                }
                else if (!anyMonsterChasing && Menace < PeakThreshold * 0.65f)
                {
                    Phase = DirectorPhase.BuildUp;
                }
            }
            else // BuildUp
            {
                if (anyMonsterChasing || Menace >= PeakThreshold)
                {
                    Phase = DirectorPhase.Peak;
                }
            }
        }

        /// <summary>
        /// 지금 관찰자 AI가 괴물에게 구역 힌트를 내려야 하는지 판단.
        /// </summary>
        /// <param name="isImmediateLoudEvent">매우 큰 소음(달리기, 착지, 퓨즈, 큰 기믹 등)인지</param>
        /// <param name="anyMonsterChasing">이미 추격 중인 괴물이 있으면 중복 힌트 불필요</param>
        public bool ShouldDispatchHint(bool isImmediateLoudEvent, bool anyMonsterChasing)
        {
            if (anyMonsterChasing) return false;

            // 후반부로 갈수록 기본 힌트 주기가 짧아짐 (예: 18초 -> 11초)
            float effectiveCooldown = BaseHintCooldown * (1f - GameProgress * 0.38f);

            // Relief(이완) 단계에서는 일반적인 소소한 힌트는 차단하지만,
            // 플레이어가 대놓고 엄청난 소음을 낸 경우에만 최소 쿨다운 이후 반응
            if (Phase == DirectorPhase.Relief)
            {
                return isImmediateLoudEvent && SuspicionScore >= 75f && TimeSinceLastHint >= LoudNoiseMinCooldown * 1.6f;
            }

            if (isImmediateLoudEvent)
            {
                return TimeSinceLastHint >= LoudNoiseMinCooldown;
            }

            return TimeSinceLastHint >= effectiveCooldown && SuspicionScore >= SuspicionTriggerThreshold;
        }

        /// <summary>
        /// 힌트를 실제로 발송했을 때 호출하여 타이머·의심도를 정리하고 권장 수색 반경(m)을 돌려준다.
        /// (정확한 좌표가 아닌 '대략적인 구역 반경'을 결정)
        /// </summary>
        public float ConsumeHintDispatch(float urgency01, float minRadius = 9f, float maxRadius = 20f)
        {
            TimeSinceLastHint = 0f;
            SuspicionScore = Math.Max(0f, SuspicionScore * 0.35f);
            float u = Clamp01(urgency01);
            // 행동이 크고 눈에 띌수록(=urgency 높을수록) 힌트 반경이 좁아지지만, 최소 minRadius는 유지해 치팅 느낌 방지
            float lateTighten = GameProgress * 2.5f;
            float radius = maxRadius - (maxRadius - minRadius) * u - lateTighten;
            return Clamp(radius, minRadius, maxRadius);
        }

        private static float Clamp01(float v)
        {
            return Clamp(v, 0f, 1f);
        }

        private static float Clamp(float v, float min, float max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
