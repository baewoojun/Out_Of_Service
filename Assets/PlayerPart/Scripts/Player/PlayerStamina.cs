using OutOfService.Core;
using UnityEngine;
using UnityEngine.Events;

namespace OutOfService
{
    /// <summary>스태미나 컴포넌트. 실제 소모/회복은 PlayerController 가 Tick 으로 구동한다.</summary>
    public class PlayerStamina : MonoBehaviour
    {
        [Tooltip("스태미나 총량")] public float staminaTotal = 150f;
        [Tooltip("달릴 때 초당 소모량 (150 ÷ 15 = 끝까지 10초 달림)")] public float sprintDrainPerSecond = 15f;
        [HideInInspector] public float maxStamina = 100f;     // 예전 값 (씬 호환용). 실행 때 staminaTotal 로 바뀜
        [HideInInspector] public float drainPerSecond = 20f;  // 예전 값 (씬 호환용). 실행 때 sprintDrainPerSecond 로 바뀜
        [Tooltip("쉬는 동안 초당 회복량")] public float regenPerSecond = 15f;
        [Tooltip("달리기를 멈춘 뒤 회복 시작까지 대기(초)")] public float regenDelay = 1f;
        [Tooltip("탈진 후 다시 달리려면 필요한 양")] public float minToSprintAgain = 30f;

        [Header("HUD 연동용 이벤트 (current, max)")]
        public UnityEvent<float, float> onStaminaChanged = new UnityEvent<float, float>();
        public UnityEvent<bool> onExhaustedChanged = new UnityEvent<bool>();

        public StaminaModel Model { get; private set; }
        public float Current { get { return Model.Current; } }
        public float Normalized { get { return Model.Normalized; } }
        public bool IsExhausted { get { return Model.IsExhausted; } }

        private void Awake()
        {
            maxStamina = staminaTotal;          // 다른 스크립트(아이템·디버그)가 읽는 값도 새 총량으로
            drainPerSecond = sprintDrainPerSecond;
            Model = new StaminaModel(maxStamina, drainPerSecond, regenPerSecond, regenDelay, minToSprintAgain);
            Model.Changed += (c, m) => onStaminaChanged.Invoke(c, m);
            Model.ExhaustedChanged += e => onExhaustedChanged.Invoke(e);
        }

        public bool Tick(float dt, bool wantsToSprint) { return Model.Tick(dt, wantsToSprint); }
        public float Restore(float amount) { return Model.Restore(amount); }
        /// <summary>점프 등 한 번에 쓰기. 모자라거나 탈진이면 false</summary>
        public bool TrySpend(float amount) { return Model.TrySpend(amount); }
    }
}
