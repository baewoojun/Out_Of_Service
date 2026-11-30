using System;

namespace OutOfService.Core
{
    /// <summary>
    /// 스태미나 순수 로직.
    /// - 달리는 동안 drainPerSecond 만큼 감소
    /// - 달리기를 멈추면 regenDelay 초 후부터 regenPerSecond 만큼 회복
    /// - 0까지 떨어지면 "탈진" 상태가 되어 minToSprintAgain 이상 회복될 때까지 달릴 수 없음
    /// </summary>
    public class StaminaModel
    {
        public float Max { get; private set; }
        public float Current { get; private set; }
        public float DrainPerSecond { get; set; }
        public float RegenPerSecond { get; set; }
        public float RegenDelay { get; set; }
        public float MinToSprintAgain { get; set; }

        public bool IsExhausted { get; private set; }
        public float Normalized { get { return Current / Max; } }
        public bool CanSprint { get { return !IsExhausted && Current > 0f; } }

        public event Action<float, float> Changed;
        public event Action<bool> ExhaustedChanged;

        private float _regenTimer;

        public StaminaModel(float max, float drainPerSecond, float regenPerSecond, float regenDelay, float minToSprintAgain)
        {
            if (max <= 0f) throw new ArgumentOutOfRangeException("max");
            Max = max;
            Current = max;
            DrainPerSecond = drainPerSecond;
            RegenPerSecond = regenPerSecond;
            RegenDelay = regenDelay;
            MinToSprintAgain = Math.Min(minToSprintAgain, max);
        }

        /// <summary>
        /// 매 프레임 호출.
        /// </summary>
        /// <param name="wantsToSprint">플레이어가 달리기 키를 누르고 실제로 이동 중인지</param>
        /// <returns>이번 프레임에 실제로 달릴 수 있는지</returns>
        public bool Tick(float deltaTime, bool wantsToSprint)
        {
            if (deltaTime <= 0f) return wantsToSprint && CanSprint;

            float before = Current;
            bool sprinting = wantsToSprint && CanSprint;

            if (sprinting)
            {
                Current = Math.Max(0f, Current - DrainPerSecond * deltaTime);
                _regenTimer = 0f;
                if (Current <= 0f) SetExhausted(true);
            }
            else
            {
                _regenTimer += deltaTime;
                if (_regenTimer >= RegenDelay)
                {
                    Current = Math.Min(Max, Current + RegenPerSecond * deltaTime);
                }
                if (IsExhausted && Current >= MinToSprintAgain) SetExhausted(false);
            }

            if (Current != before && Changed != null) Changed(Current, Max);
            return sprinting;
        }

        /// <summary>
        /// 한 번에 쓰는 행동(점프 등). 탈진 중이거나 모자라면 실패하고 아무것도 안 줄어듦.
        /// 쓰면 회복 대기 시간이 처음부터 다시 시작.
        /// </summary>
        public bool TrySpend(float amount)
        {
            if (amount < 0f) amount = 0f;
            if (IsExhausted || Current < amount) return false;
            if (amount <= 0f) return true;
            Current = Math.Max(0f, Current - amount);
            _regenTimer = 0f;
            if (Current <= 0f) SetExhausted(true);
            if (Changed != null) Changed(Current, Max);
            return true;
        }

        /// <summary>박카스 등 즉시 회복. 회복량 반환.</summary>
        public float Restore(float amount)
        {
            if (amount <= 0f) return 0f;
            float before = Current;
            Current = Math.Min(Max, Current + amount);
            if (IsExhausted && Current >= MinToSprintAgain) SetExhausted(false);
            if (Current != before && Changed != null) Changed(Current, Max);
            return Current - before;
        }

        private void SetExhausted(bool value)
        {
            if (IsExhausted == value) return;
            IsExhausted = value;
            if (ExhaustedChanged != null) ExhaustedChanged(value);
        }
    }
}
