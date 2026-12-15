using OutOfService.Core;
using UnityEngine;
using UnityEngine.Events;

namespace OutOfService
{
    /// <summary>스태미나 컴포넌트. 실제 소모/회복은 PlayerController 가 Tick 으로 구동한다.</summary>
    public class PlayerStamina : MonoBehaviour
    {
        // 총량·달리기 시간은 코드 값만 씀 (씬/프리팹에 저장되지 않음 → 팀원이 씬을 저장해도 예전 값으로 덮이지 않음)
        [System.NonSerialized] public float staminaMax = 300f;   // 스태미나 총량 (원래 150 의 2배)
        [System.NonSerialized] public float sprintSeconds = 14f; // 꽉 찬 상태에서 끝까지 달릴 수 있는 시간 (초)
        [HideInInspector] public float staminaTotal = 150f;         // 예전 값 (씬 호환용, 안 씀)
        [HideInInspector] public float sprintDrainPerSecond = 10f;  // 예전 값 (씬 호환용, 안 씀)
        [HideInInspector] public float maxStamina = 100f;     // 예전 값 (씬 호환용). 실행 때 staminaTotal 로 바뀜
        [HideInInspector] public float drainPerSecond = 20f;  // 예전 값 (씬 호환용). 실행 때 sprintDrainPerSecond 로 바뀜
        [System.NonSerialized] public float regenSeconds = 10f;  // 0 에서 꽉 찰 때까지 회복 시간 (초)
        [HideInInspector] public float regenPerSecond = 15f;        // 예전 값 (씬 호환용). 실행 때 staminaMax ÷ regenSeconds 로 바뀜
        [Tooltip("달리기를 멈춘 뒤 회복 시작까지 대기(초)")] public float regenDelay = 1f;
        [System.NonSerialized] public float sprintAgainAt = 0.3f; // 다 써서 지친 뒤, 총량의 이 비율(30%)을 넘게 회복해야 다시 달릴 수 있음
        [HideInInspector] public float minToSprintAgain = 30f;     // 예전 값 (씬 호환용). 실행 때 staminaMax × sprintAgainAt 으로 바뀜

        [Header("HUD 연동용 이벤트 (current, max)")]
        public UnityEvent<float, float> onStaminaChanged = new UnityEvent<float, float>();
        public UnityEvent<bool> onExhaustedChanged = new UnityEvent<bool>();

        public StaminaModel Model { get; private set; }
        public float Current { get { return Model.Current; } }
        public float Normalized { get { return Model.Normalized; } }
        public bool IsExhausted { get { return Model.IsExhausted; } }

        private void Awake()
        {
            maxStamina = staminaMax;            // 다른 스크립트(아이템·디버그)가 읽는 값도 새 총량으로
            drainPerSecond = staminaMax / Mathf.Max(0.5f, sprintSeconds * Difficulty.SprintTime);   // 난이도에 따라 달릴 수 있는 시간이 달라진다
            regenPerSecond = staminaMax / Mathf.Max(0.5f, regenSeconds);
            minToSprintAgain = staminaMax * Mathf.Clamp01(sprintAgainAt);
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
