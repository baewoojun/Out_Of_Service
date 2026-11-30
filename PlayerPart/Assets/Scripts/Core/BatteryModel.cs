using System;

namespace OutOfService.Core
{
    /// <summary>
    /// 손전등 배터리 순수 로직. Charge 는 0~1.
    /// 켜져 있는 동안 drainPerSecond 만큼 감소하고, 0이 되면 자동으로 꺼진다.
    /// </summary>
    public class BatteryModel
    {
        public float Charge { get; private set; }
        public float DrainPerSecond { get; set; }
        public bool IsOn { get; private set; }
        public bool IsEmpty { get { return Charge <= 0f; } }

        public event Action<float> ChargeChanged;
        public event Action<bool> PowerChanged;

        /// <param name="secondsOfLight">완충 상태에서 켜둘 수 있는 시간(초)</param>
        public BatteryModel(float secondsOfLight, float startCharge)
        {
            if (secondsOfLight <= 0f) throw new ArgumentOutOfRangeException("secondsOfLight");
            DrainPerSecond = 1f / secondsOfLight;
            Charge = Clamp01(startCharge);
        }

        /// <returns>토글 후 켜짐 여부 (배터리가 없으면 켜지지 않음)</returns>
        public bool Toggle()
        {
            SetOn(!IsOn);
            return IsOn;
        }

        public void SetOn(bool on)
        {
            bool next = on && !IsEmpty;
            if (next == IsOn) return;
            IsOn = next;
            if (PowerChanged != null) PowerChanged(IsOn);
        }

        public void Tick(float deltaTime)
        {
            if (!IsOn || deltaTime <= 0f) return;
            Charge = Math.Max(0f, Charge - DrainPerSecond * deltaTime);
            if (ChargeChanged != null) ChargeChanged(Charge);
            if (IsEmpty) SetOn(false);
        }

        /// <summary>건전지 교체: 지정한 양만큼 충전 (보통 1 = 완충)</summary>
        public void Recharge(float amount)
        {
            if (amount <= 0f) return;
            Charge = Clamp01(Charge + amount);
            if (ChargeChanged != null) ChargeChanged(Charge);
        }

        /// <summary>충전량 직접 지정 (세이브 로드, QA 치트용). 0이면 꺼진다.</summary>
        public void SetCharge(float charge)
        {
            Charge = Clamp01(charge);
            if (ChargeChanged != null) ChargeChanged(Charge);
            if (IsEmpty) SetOn(false);
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }
}
