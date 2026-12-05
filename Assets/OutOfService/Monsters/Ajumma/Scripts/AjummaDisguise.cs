// AjummaDisguise.cs — 시식 코너 아줌마: 평소엔 사람처럼 서서 시식을 권하다가, 조건이 되면 괴물로 변신한다.
//
// 단계
//   1) 평소(사람): 제자리에서 플레이어 쪽을 보고, 멀면 손짓(Beckon), 가까우면 시식을 내민다(Offer). 괴물 AI 는 꺼져 있다.
//   2) 변신: Transform 동작(4초) 동안 목·몸·입·손톱이 일그러지고(모양 변형 0 → 100), 쟁반과 시식 꼬치를 떨어뜨리고, 몸이 조금 커진다.
//   3) 괴물: 토끼·거북이와 같은 괴물 AI(BunnyMonster)가 켜져서 쫓아온다. 동작은 M_Idle / M_Walk / M_Run / M_Attack / M_Scream.
//
// 변신하는 때 (셋 중 하나)
//   - 플레이어가 triggerRange 안으로 바짝 다가옴
//   - 시식을 권한 뒤 플레이어가 refuseDistance 넘게 멀어짐 (거절하고 돌아섬)
//   - 플레이어가 E 로 "시식하기"를 누름
//
// 괴물이 된 뒤에는 이 스크립트가 괴물 AI 를 게임에 이어 준다 (롯데월드의 LWMonster 와 같은 일):
//   플레이어를 목표로 잡고, 발톱이 닿으면 잡힘 처리(MarketGame.LoseCaught), 숨었는지 알려 주고, 게임이 끝나면 멈춘다.
// 크기는 이 스크립트가 맡는다 (괴물 AI 의 "시작할 때 1.6배"는 끈다. 안 그러면 사람일 때부터 커진다).
//
// 프리팹은 메뉴 Tools > Bunny Monster > 3. 아줌마 프리팹 만들기 (AjummaSetup.cs) 가 만든다.
using BunnyMonsterKit;
using UnityEngine;

namespace OutOfService
{
    [DefaultExecutionOrder(-50)]                 // 괴물 AI(BunnyMonster) 의 Awake 보다 먼저: 크기 자동 적용을 끄고 AI 를 재워야 함
    [RequireComponent(typeof(Animator))]
    public class AjummaDisguise : MonoBehaviour, IInteractable
    {
        public enum Phase { Human, Transforming, Monster }

        [Header("평소(사람) 상태")]
        [Tooltip("이 거리 안이면 플레이어 쪽을 보고 손짓한다")] public float noticeRange = 11f;
        [Tooltip("이 거리 안이면 시식을 내민다")] public float offerRange = 4.5f;
        [Tooltip("손짓·권하기 동작 사이 간격(초)")] public float gestureGap = 4.5f;
        [Tooltip("플레이어 쪽으로 몸을 돌리는 속도 (도/초)")] public float turnSpeed = 90f;

        [Header("변신하는 때")]
        [Tooltip("이 거리 안으로 다가오면 변신")] public float triggerRange = 1.7f;
        [Tooltip("시식을 권한 뒤 이 거리 넘게 멀어지면(거절) 변신")] public float refuseDistance = 7.5f;

        [Header("변신")]
        [Tooltip("Transform 동작 길이(초)")] public float transformSeconds = 4f;
        [Tooltip("괴물이 됐을 때 크기 배율 (평소 = 1)")] public float monsterScale = 1.3f;
        [Tooltip("변신이 끝나면 한 번 비명을 지른다")] public bool screamAfter = true;
        [Tooltip("변신이 시작되면 떨어뜨리는 것 (쟁반, 시식 꼬치)")] public GameObject[] dropOnTransform;
        [Tooltip("변신 도중 사라지는 것 (입 가리개)")] public GameObject[] hideMidTransform;
        [Tooltip("모양 변형(Neck·Body·Mouth·Claws)이 있는 메시")] public SkinnedMeshRenderer[] meshes;
        public BunnyMonster monster;

        public Phase Current { get; private set; }
        public bool IsMonster { get { return Current == Phase.Monster; } }

        static readonly int MonsterId = Animator.StringToHash("Monster");
        static readonly int TransformId = Animator.StringToHash("Transform");
        static readonly int BeckonId = Animator.StringToHash("Beckon");
        static readonly int OfferId = Animator.StringToHash("Offer");

        Animator anim;
        PlayerHiding hiding;
        Vector3 baseScale;
        float startedAt, nextGesture, shape;
        bool offered, midHidden;

        void Awake()
        {
            anim = GetComponent<Animator>();
            if (monster == null) monster = GetComponent<BunnyMonster>();
            if (meshes == null || meshes.Length == 0) meshes = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            baseScale = transform.localScale;
            if (monster)
            {
                monster.applyScaleOnAwake = false;     // 크기는 변신하면서 여기서 키운다
                monster.enabled = false;               // 사람인 동안은 괴물 AI 를 재운다
            }
            Current = Phase.Human;
            nextGesture = Time.time + 2f;
        }

        void Update()
        {
            var game = MarketGame.Instance;
            if (game != null && (game.finished || game.failed))
            {
                if (monster && monster.enabled && !CaughtCutscene.Playing) monster.enabled = false;   // 게임이 끝나면 멈춤
                return;
            }

            if (Current == Phase.Human) UpdateHuman();
            else if (Current == Phase.Transforming) UpdateTransforming();
            else UpdateMonster();
        }

        // 괴물이 된 뒤: 플레이어가 숨었는지 괴물 AI 에 알려 준다 (게임이 끝났으면 위에서 이미 빠져나감)
        void UpdateMonster()
        {
            if (monster == null || !monster.enabled) return;
            monster.targetHidden = hiding != null && hiding.IsHidden;
            if (monster.targetHidden && hiding.CurrentSpot != null)
                monster.targetHideSpotName = string.IsNullOrWhiteSpace(hiding.CurrentSpot.spotName) ? hiding.CurrentSpot.name : hiding.CurrentSpot.spotName;
        }

        void OnHit()
        {
            var game = MarketGame.Instance; var player = MarketPlayer.Instance;
            if (game == null || player == null || game.failed || game.finished) return;
            if (player.Seated) return;
            if (hiding != null && hiding.IsHidden) hiding.Exit();    // 숨은 곳에서 끌려 나옴
            game.LoseCaught(transform);
        }

        void UpdateHuman()
        {
            var player = MarketPlayer.Instance;
            if (player == null) return;
            if (hiding == null) hiding = player.GetComponent<PlayerHiding>();
            if (hiding != null && hiding.IsHidden) return;           // 숨어 있으면 못 본 척

            Vector3 to = player.transform.position - transform.position;
            bool sameFloor = Mathf.Abs(to.y) < 2.2f;
            to.y = 0f;
            float dist = to.magnitude;
            if (!sameFloor) return;

            if (dist < noticeRange && dist > 0.2f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), turnSpeed * Time.deltaTime);

            if (Time.time >= nextGesture && dist < noticeRange)
            {
                nextGesture = Time.time + gestureGap + Random.Range(0f, 1.5f);
                if (dist < offerRange) { anim.SetTrigger(OfferId); offered = true; }
                else anim.SetTrigger(BeckonId);
            }

            if (dist < triggerRange || (offered && dist > refuseDistance)) BeginTransform();
        }

        /// <summary>지금 변신을 시작한다 (이미 변신했으면 무시)</summary>
        public void BeginTransform()
        {
            if (Current != Phase.Human) return;
            Current = Phase.Transforming;
            startedAt = Time.time;
            anim.ResetTrigger(BeckonId); anim.ResetTrigger(OfferId);
            anim.SetBool(MonsterId, true);
            anim.SetTrigger(TransformId);

            // 들고 있던 것을 떨어뜨린다
            if (dropOnTransform != null)
                foreach (var go in dropOnTransform)
                {
                    if (go == null) continue;
                    go.transform.SetParent(null, true);
                    var mf = go.GetComponent<MeshFilter>();
                    if (mf && mf.sharedMesh && go.GetComponent<Collider>() == null)
                    {
                        var box = go.AddComponent<BoxCollider>();
                        box.size = Vector3.Max(mf.sharedMesh.bounds.size, Vector3.one * 0.03f);
                        box.center = mf.sharedMesh.bounds.center;
                    }
                    var rb = go.GetComponent<Rigidbody>(); if (rb == null) rb = go.AddComponent<Rigidbody>();
                    rb.mass = 0.3f;
                    rb.AddForce((transform.forward * 0.6f + Vector3.up * 0.4f) * 0.4f, ForceMode.Impulse);
                    Destroy(go, 40f);
                }

            int monsterLayer = LayerMask.NameToLayer("Monster");     // 무전기는 변신한 뒤부터 잡는다
            if (monsterLayer >= 0) gameObject.layer = monsterLayer;
            NoiseEvents.Emit(transform.position, 6f, gameObject);
            if (MarketGame.Instance) MarketGame.Instance.Show("시식 코너 아주머니의 목이 이상한 각도로 꺾인다…", 3.5f);
        }

        void UpdateTransforming()
        {
            float p = Mathf.Clamp01((Time.time - startedAt) / Mathf.Max(0.1f, transformSeconds));
            shape = p * p * (3f - 2f * p);                           // 모양 변형은 LateUpdate 에서 적용
            transform.localScale = baseScale * Mathf.Lerp(1f, monsterScale, shape);

            if (!midHidden && p > 0.4f)
            {
                midHidden = true;
                if (hideMidTransform != null) foreach (var go in hideMidTransform) if (go) go.SetActive(false);
            }

            if (p < 1f) return;
            Current = Phase.Monster;
            shape = 1f;
            transform.localScale = baseScale * monsterScale;
            if (monster)
            {
                var player = MarketPlayer.Instance;
                if (player == null) return;                          // 목표가 없으면 괴물 AI 가 키보드 시험 모드가 되므로 켜지 않는다
                if (hiding == null) hiding = player.GetComponent<PlayerHiding>();
                monster.target = player.transform;
                monster.onAttackHit.AddListener(OnHit);
                monster.enabled = true;
                if (screamAfter) monster.Scream();
            }
        }

        // 동작(애니메이션)이 모양 변형 값을 0 으로 덮어쓰므로, 그 뒤(LateUpdate)에 다시 넣는다
        void LateUpdate()
        {
            if (meshes == null) return;
            float w = Current == Phase.Human ? 0f : shape * 100f;
            foreach (var smr in meshes)
            {
                if (smr == null || smr.sharedMesh == null) continue;
                int n = smr.sharedMesh.blendShapeCount;
                for (int i = 0; i < n; i++) smr.SetBlendShapeWeight(i, w);
            }
        }

        // ---- E 로 시식하기
        public string GetPrompt(PlayerInteractor interactor) { return Current == Phase.Human ? "[E] 시식하기" : null; }
        public bool CanInteract(PlayerInteractor interactor) { return Current == Phase.Human; }
        public void Interact(PlayerInteractor interactor) { BeginTransform(); }
    }
}
