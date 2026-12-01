using System;

namespace OutOfService.Core
{
    /// <summary>
    /// 시간이 걸리는 행동(컵라면 섭취 등)의 진행도 로직.
    /// Start → 매 프레임 Tick → 완료 시 Completed, 도중에 Cancel 가능(피격 시 등).
    /// </summary>
    public class TimedActionModel
    {
        public float Duration { get; private set; }
        public float Elapsed { get; private set; }
        public bool IsRunning { get; private set; }
        public float Progress { get { return Duration <= 0f ? 1f : Math.Min(1f, Elapsed / Duration); } }

        public event Action Completed;
        public event Action Canceled;

        public void Start(float duration)
        {
            Duration = Math.Max(0f, duration);
            Elapsed = 0f;
            IsRunning = true;
            if (Duration <= 0f) Finish();
        }

        /// <returns>이번 Tick 에서 완료되었는지</returns>
        public bool Tick(float deltaTime)
        {
            if (!IsRunning) return false;
            Elapsed += Math.Max(0f, deltaTime);
            if (Elapsed >= Duration)
            {
                Finish();
                return true;
            }
            return false;
        }

        public void Cancel()
        {
            if (!IsRunning) return;
            IsRunning = false;
            if (Canceled != null) Canceled();
        }

        private void Finish()
        {
            IsRunning = false;
            Elapsed = Duration;
            if (Completed != null) Completed();
        }
    }
}
