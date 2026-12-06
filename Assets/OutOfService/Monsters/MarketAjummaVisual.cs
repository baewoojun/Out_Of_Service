using UnityEngine;

namespace OutOfService
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MarketThreat))]
    public sealed class MarketAjummaVisual : MonoBehaviour
    {
        public Animator animator;
        public AnimationClip attackClip;

        static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
        static readonly int Walk = Animator.StringToHash("Base Layer.Walk");
        static readonly int Run = Animator.StringToHash("Base Layer.Run");
        static readonly int Search = Animator.StringToHash("Base Layer.Search");
        static readonly int Attack = Animator.StringToHash("Base Layer.Attack");

        MarketThreat threat;
        Vector3 lastPosition;
        float attackUntil;
        int state;

        void Awake() => threat = GetComponent<MarketThreat>();

        void OnEnable()
        {
            lastPosition = transform.position;
            state = 0;
            attackUntil = 0f;
            threat.Attacked += PlayAttack;
        }

        void OnDisable() => threat.Attacked -= PlayAttack;

        void LateUpdate()
        {
            Vector3 displacement = transform.position - lastPosition;
            lastPosition = transform.position;
            if (!animator || Time.deltaTime <= 0f || Time.time < attackUntil)
                return;

            displacement.y = 0f;
            float speed = displacement.magnitude / Time.deltaTime;
            int next = speed > .25f
                ? threat.IsChasing ? Run : Walk
                : threat.IsSearching ? Search : Idle;
            if (next == state)
                return;

            state = next;
            animator.CrossFadeInFixedTime(next, .15f);
        }

        void PlayAttack()
        {
            if (!animator || !attackClip)
                return;

            const float impactOffset = .13f;
            state = Attack;
            attackUntil = Time.time + Mathf.Max(.15f, attackClip.length - impactOffset);
            animator.CrossFadeInFixedTime(Attack, .065f, 0, impactOffset);
        }
    }
}
