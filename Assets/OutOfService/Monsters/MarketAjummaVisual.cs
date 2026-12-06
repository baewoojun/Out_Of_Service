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

        void Awake()
        {
            threat = GetComponent<MarketThreat>();
            // 위에서 오는 빛에 얼굴이 시커멓게 묻히지 않도록 얼굴 보조광 (쫓아올 때는 어둡게)
            var faceFill = GetComponent<FaceFillLight>();
            if (faceFill == null) faceFill = gameObject.AddComponent<FaceFillLight>();
            faceFill.isMonster = () => threat != null && threat.IsChasing;
        }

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
