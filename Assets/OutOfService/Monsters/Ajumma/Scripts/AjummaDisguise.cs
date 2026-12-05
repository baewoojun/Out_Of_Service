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
// 잡으면 게임 오버로 넘기는 연결은 같은 오브젝트의 LWMonster 가 맡는다 (토끼·거북이와 같음).
// 프리팹은 메뉴 Tools > Out Of Service > Monsters > 아줌마 1. 프리팹 만들기 (AjummaSetup.cs) 가 만든다.
using BunnyMonsterKit;
using UnityEngine;

namespace OutOfService
{
    // BunnyMonster 의 Awake(크기 1.6배 적용)보다 먼저 돌아야 크기가 두 번 곱해지지 않는다
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(Animator))]
    public class AjummaDisguise : MonoBehaviour, IInteractable
    {
        public enum Phase { Human, Transforming, Monster }

        [Header("평소(사람) 상태")]
        [Tooltip("이 거리 안이면 플레이어 쪽을 보고 손짓한다")] public float noticeRange = 11f;
        [Tooltip("이 거리 안이면 시식을 내민다")] public float offerRange = 4.5f;
        [Tooltip("손짓·권하기 동작 사이 간격(초)")] public float gestureGap = 4.5f;
        [Tooltip("플레이어 쪽으로 몸을 돌리는 속도 (도/초)")] public float turnSpeed = 90f;
        [Tooltip("같은 층으로 볼 높이 차(m)")] public float sameFloorHeight = 2.2f;

        [Header("변신하는 때")]
        [Tooltip("이 거리 안으로 다가오면 변신")] public float triggerRange = 1.7f;
        [Tooltip("시식을 권한 뒤 이 거리 넘게 멀어지면(거절) 변신")] public float refuseDistance = 7.5f;

        [Header("변신")]
        [Tooltip("Transform 동작 길이(초)")] public float transformSeconds = 4f;
        [Tooltip("괴물이 됐을 때 크기 배율 (평소 = 1). 괴물 AI 의 monsterScale 대신 이 값을 쓴다")] public float monsterScale = 1.3f;
        [Tooltip("변신이 끝나면 한 번 비명을 지른다")] public bool screamAfter = true;
        [Tooltip("변신이 시작되면 떨어뜨리는 것 (쟁반, 시식 꼬치)")] public GameObject[] dropOnTransform;
        [Tooltip("변신 도중 사라지는 것 (입 가리개)")] public GameObject[] hideMidTransform;
        [Tooltip("모양 변형이 있는 메시 (비우면 자식에서 자동으로 찾음)")] public SkinnedMeshRenderer[] meshes;
        [Tooltip("변신 때 움직일 모양 변형 이름. 표정 등 다른 셰이프는 건드리지 않는다")] public string[] transformShapes = { "Neck", "Body", "Mouth", "Claws" };
        [Tooltip("변신 문구 (비우면 안 띄움)")] public string transformMessage = "시식 코너 아주머니의 목이 이상한 각도로 꺾인다…";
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
        int[][] shapeIndices;

        void Awake()
        {
            anim = GetComponent<Animator>();
            if (monster == null) monster = GetComponent<BunnyMonster>();
            if (meshes == null || meshes.Length == 0) meshes = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            shapeIndices = BlendShapeIndices.Resolve(meshes, transformShapes);
            baseScale = transform.localScale;

            if (monster)
            {
                // 크기는 이 스크립트가 변신하면서 키운다. 괴물 AI 는 실제 크기(lossyScale)를 보고 사거리·시야 높이를 맞춘다.
                monster.applyScaleOnAwake = false;
                monster.enabled = false;      // 사람인 동안은 괴물 AI 를 재운다
            }
            Current = Phase.Human;
            nextGesture = Time.time + 2f;
        }

        void Update()
        {
            var game = MarketGame.Instance;
            if (game != null && (game.finished || game.failed)) return;

            if (Current == Phase.Human) UpdateHuman();
            else if (Current == Phase.Transforming) UpdateTransforming();
        }

        void UpdateHuman()
        {
            var player = MarketPlayer.Instance;
            if (player == null) return;
            if (hiding == null) hiding = player.GetComponent<PlayerHiding>();
            if (hiding != null && hiding.IsHidden) return;           // 숨어 있으면 못 본 척

            Vector3 to = player.transform.position - transform.position;
            if (Mathf.Abs(to.y) >= sameFloorHeight) return;
            to.y = 0f;
            float dist = to.magnitude;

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
            anim.ResetTrigger(BeckonId);
            anim.ResetTrigger(OfferId);
            anim.SetBool(MonsterId, true);
            anim.SetTrigger(TransformId);

            DropHeldProps();

            int monsterLayer = LayerMask.NameToLayer("Monster");     // 무전기는 변신한 뒤부터 잡는다
            if (monsterLayer >= 0) gameObject.layer = monsterLayer;
            NoiseEvents.Emit(transform.position, 6f, gameObject);
            if (MarketGame.Instance && !string.IsNullOrEmpty(transformMessage)) MarketGame.Instance.Show(transformMessage, 3.5f);
        }

        void DropHeldProps()
        {
            if (dropOnTransform == null) return;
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
                var rb = go.GetComponent<Rigidbody>();
                if (rb == null) rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.3f;
                rb.AddForce((transform.forward * 0.6f + Vector3.up * 0.4f) * 0.4f, ForceMode.Impulse);
                Destroy(go, 40f);
            }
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
            WakeMonster();
        }

        void WakeMonster()
        {
            if (!monster) return;
            // LWMonster 가 없을 때도 쫓아오도록 목표를 직접 넣는다 (목표가 비면 BunnyMonster 는 키보드 시험 모드가 된다)
            if (monster.target == null && MarketPlayer.Instance != null) monster.target = MarketPlayer.Instance.transform;
            monster.RefreshBodyScale();
            monster.enabled = true;
            if (screamAfter) monster.Scream();
        }

        // 동작(애니메이션)이 모양 변형 값을 0 으로 덮어쓰므로, 그 뒤(LateUpdate)에 다시 넣는다
        void LateUpdate()
        {
            if (Current == Phase.Human) return;   // 사람일 때는 동작이 정한 값을 그대로 둔다
            BlendShapeIndices.Apply(meshes, shapeIndices, shape * 100f);
        }

        // ---- E 로 시식하기
        public string GetPrompt(PlayerInteractor interactor) { return Current == Phase.Human ? "[E] 시식하기" : null; }
        public bool CanInteract(PlayerInteractor interactor) { return Current == Phase.Human; }
        public void Interact(PlayerInteractor interactor) { BeginTransform(); }
    }
}
