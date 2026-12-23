// 시식 코너 아줌마 — 모델 하나가 플레이어 눈앞에서 변신한 뒤 쫓아온다.
//   1) 손님을 부르고(Beckon) 가까이 오면 이쑤시개 시식을 권한다(Offer).
//   2) 받으면([E]) 그 자리에서 죽는다 (acceptKills. 끄면 웃고 넘어간다). 거절하거나([X]) 권하는 중에 등을 돌리고 가 버리면
//      웃음이 굳고, 쟁반을 떨어뜨리고, 목이 뱀처럼 늘어나고, 입이 귀까지 찢어지고(마스크가 튕겨 나감),
//      손톱이 자라고, 긴 팔다리로 엎드린 뒤 플레이어를 쫓는다.
//   3) 추격은 팀의 괴물 AI(BunnyMonster: 순찰·수색·관찰자 AI·숨기 학습)를 그대로 쓴다. 변신이 끝나면 켠다.
//      발톱이 닿으면 MarketGame.LoseCaught → 잡힘 컷신(아줌마 본인이 나온다) → 사망 화면.
// 변신 = Transform 애니메이션(뼈) + 블렌드셰이프 4개(Neck, Mouth, Body, Claws)를 같은 시간표로 올리기
//        + 괴물 텍스처 세트로 머티리얼 교체. 시간표는 Blender 리그(aj3_rig.py)의 SCHEDULE 과 같다.
// 프리팹·머티리얼·애니메이터는 Editor/AjummaSetup.cs 가 자동으로 만든다 (메뉴: Out Of Service ▸ Monsters ▸ Ajumma).
using System.Collections;
using OutOfService;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace BunnyMonsterKit
{
    [RequireComponent(typeof(Animator))]
    public class AjummaSampler : MonoBehaviour, IInteractable, ICaughtCutsceneActor
    {
        public enum Phase { Waiting, Beckoning, Offering, Accepted, Refusing, Transforming, Hunting }

        [Header("연결 (AjummaSetup 이 채운다)")]
        public Animator animator;
        [Tooltip("스킨 메시들 (피부·눈·입안·머리카락·옷). 블렌드셰이프는 이름으로 찾는다")]
        public SkinnedMeshRenderer[] renderers;
        [Tooltip("renderers 와 같은 순서: 사람 모습 머티리얼")] public Material[] humanMaterials;
        [Tooltip("renderers 와 같은 순서: 괴물 모습 머티리얼")] public Material[] monsterMaterials;
        [Tooltip("추격 AI. 변신이 끝날 때까지 꺼 둔다")] public BunnyMonster monster;
        [Tooltip("손·머리 뼈에 붙은 소품: 변신 중에 떨어진다")] public Transform tray, sample, mouthGuard;
        [Tooltip("비우면 MarketPlayer.Instance (없으면 메인 카메라)")] public Transform player;
        [Tooltip("시식대 테이블 (없어도 됨). 변신 중에 앞으로 엎어지고, 아줌마는 그 뒤로 테이블에 막히지 않는다")] public Transform table;
        public bool flipTable = true;

        [Header("거리 (m)")]
        public float noticeRange = 7f;
        public float offerRange = 2.6f;
        [Tooltip("권하는 중에 이보다 멀어지면 거절로 친다")] public float leaveRange = 4.2f;
        [Tooltip("받은 뒤 다시 부르기까지 (초)")] public float acceptCooldown = 1.5f;
        [Tooltip("켜면 시식을 받아먹는 순간 바로 죽는다 (괴물 모습으로 바뀌며 잡힘 컷신 → 사망 화면). 끄면 웃고 넘어간다")] public bool acceptKills = true;

        [Header("입력")]
        [Tooltip("독립 데모에서 시식 받기. 본편에서는 플레이어 상호작용 키를 사용한다")] public Key acceptKey = Key.E;
        [Tooltip("거절. Q 는 게임에서 아이템 사용 키라 X 를 쓴다")] public Key refuseKey = Key.X;

        [Header("대사")]
        public string[] beckonLines = { "손님~ 이리 와 봐요~", "왕만두 시식하고 가세요~", "방금 구운 거예요, 맛 좀 봐요~" };
        public string[] offerLines = { "하나 드셔 보세요~ 맛있어요~", "아이고, 맛만 봐요 맛만~", "오늘 행사 상품이에요, 하나 드셔 봐~" };
        public string acceptLine = "맛있죠? 호호...";
        public string[] refuseLines = { "...안 먹어?", "왜... 안 먹어...?", "내가... 정성껏... 구웠는데에에..." };
        public string walkAwayLine = "어디 가요... 손님...?";
        public string promptText = "[E] 받는다     [X] 거절한다";
        public string interactPrompt = "[E] 시식 받기";

        [Header("변신")]
        public float lineSeconds = 1.4f;
        [Tooltip("Transform 클립 길이와 같아야 한다 (120프레임, 30fps)")] public float transformSeconds = 4.0f;
        [Tooltip("변신하는 동안 깜빡일 조명 (없어도 됨)")] public Light flickerLight;
        public float cameraShake = 0.12f;
        [Tooltip("엎드려 기는 동안의 캡슐 (사람일 때 캡슐은 ResetToNormal 이 되돌린다)")]
        public float crawlHeight = 1.1f, crawlRadius = 0.5f, crawlCenterY = 0.56f;

        [Tooltip("플레이어와 높이 차이가 이보다 크면 다른 층으로 보고 반응하지 않는다 (m)")] public float sameFloorHeight = 2.5f;

        public UnityEvent onAccepted = new UnityEvent();
        public UnityEvent onRefused = new UnityEvent();
        public UnityEvent onTransformed = new UnityEvent();
        [Tooltip("MarketGame 이 없는 씬(테스트)에서 플레이어를 잡았을 때")] public UnityEvent onCaught = new UnityEvent();

        public Phase CurrentPhase { get; private set; }
        public bool IsMonster { get { return CurrentPhase >= Phase.Transforming; } }

        // Transform 클립의 블렌드셰이프 시간표 (프레임, 30fps)
        const float ClipFrames = 120f;
        static readonly string[] ShapeNames = { "Neck", "Mouth", "Body", "Claws", "Blink", "Smile", "Talk" };
        const int Neck = 0, Mouth = 1, Body = 2, Claws = 3, Blink = 4, Smile = 5, Talk = 6;
        static readonly Vector2[] ShapeFrames = { new Vector2(54, 84), new Vector2(66, 82), new Vector2(84, 108), new Vector2(92, 106) };
        const float TrayDropFrame = 30f, GuardPopFrame = 70f, MaterialSwapFrame = 66f, TableFlipFrame = 86f;

        static readonly int OfferId = Animator.StringToHash("Offer");
        static readonly int BeckonId = Animator.StringToHash("Beckon");
        static readonly int TransformId = Animator.StringToHash("Transform");
        static readonly int SearchId = Animator.StringToHash("Search");
        static readonly int SpeedId = Animator.StringToHash("Speed");

        struct PropState { public Transform t, parent; public Vector3 pos; public Quaternion rot; }

        readonly float[] shapeW = new float[ShapeNames.Length];
        int[][] shapeIndex;                    // [renderer][shape] (-1 = 그 메시에는 없는 셰이프)
        PropState[] props;
        CharacterController cc;
        float ccHeight, ccRadius; Vector3 ccCenter;
        Vector3 homePos; Quaternion homeRot;
        Vector3 tablePos; Quaternion tableRot;
        int humanLayer;
        PlayerHiding hiding;
        Transform headBone;
        Vector3 faceAxisLocal;
        float lookWeight;
        bool shaking, caught;
        string bubble = "";
        float bubbleUntil, nextLine, cooldownUntil, nextBlink, blinkStart = -10f, smileTarget;
        int lineIndex;
        GUIStyle bubbleStyle, promptStyle;

        void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (monster == null) monster = GetComponent<BunnyMonster>();
            cc = GetComponent<CharacterController>();
            if (cc != null) { ccHeight = cc.height; ccRadius = cc.radius; ccCenter = cc.center; }
            humanLayer = gameObject.layer;

            // 위(정수리 쪽)에서 오는 빛에 얼굴이 모자·머리 그림자로 시커멓게 묻히지 않도록 얼굴 보조광을 단다. 괴물이 되면 어두워진다.
            var faceFill = GetComponent<OutOfService.FaceFillLight>();
            if (faceFill == null) faceFill = gameObject.AddComponent<OutOfService.FaceFillLight>();
            faceFill.isMonster = () => IsMonster;

            shapeIndex = new int[renderers.Length][];
            for (int r = 0; r < renderers.Length; r++)
            {
                shapeIndex[r] = new int[ShapeNames.Length];
                Mesh m = renderers[r] != null ? renderers[r].sharedMesh : null;
                for (int s = 0; s < ShapeNames.Length; s++) shapeIndex[r][s] = m != null ? FindShape(m, ShapeNames[s]) : -1;
            }

            Transform[] list = { tray, sample, mouthGuard };
            props = new PropState[list.Length];
            for (int i = 0; i < list.Length; i++)
                if (list[i] != null) props[i] = new PropState { t = list[i], parent = list[i].parent, pos = list[i].localPosition, rot = list[i].localRotation };

            // 추격 AI 는 변신이 끝난 뒤에만 돈다. (꺼져 있어도 Awake 는 이미 돌았으므로 여기서 꺼도 된다)
            if (monster != null)
            {
                monster.enabled = false;
                monster.onAttackHit.AddListener(OnAttackHit);
            }
        }

        void Start()
        {
            ResolvePlayer();
            // 제자리는 Start 에서 잡는다 (Instantiate 직후에 위치를 옮기는 코드가 있어도 맞도록)
            homePos = transform.position; homeRot = transform.rotation;
            if (table != null) { tablePos = table.localPosition; tableRot = table.localRotation; }
            headBone = FindDeep(transform, "Head");
            if (headBone != null) faceAxisLocal = headBone.InverseTransformDirection(transform.forward);
            ResetToNormal();
        }

        void OnDestroy()
        {
            if (monster != null) monster.onAttackHit.RemoveListener(OnAttackHit);
        }

        bool ResolvePlayer()
        {
            if (player == null)
            {
                if (MarketPlayer.Instance != null) player = MarketPlayer.Instance.transform;
                else if (Camera.main != null) player = Camera.main.transform;
            }
            if (player != null && hiding == null) hiding = player.GetComponentInParent<PlayerHiding>();
            return player != null;
        }

        bool PlayerHidden { get { return hiding != null && hiding.IsHidden; } }

        static bool GameOver
        {
            get { MarketGame g = MarketGame.Instance; return g != null && (g.finished || g.failed); }
        }

        void Update()
        {
            if (!ResolvePlayer()) return;

            if (CurrentPhase == Phase.Hunting) { UpdateHunt(); return; }
            if (GameOver) { SetAnim(false, false); return; }

            float d = Vector3.Distance(Flat(player.position), Flat(transform.position));
            // 다른 층(위·아래)에 있는 플레이어는 없는 것으로 본다 (평면 거리만 재면 위층에서 지나가도 반응함)
            if (Mathf.Abs(player.position.y - transform.position.y) > sameFloorHeight) d = float.MaxValue;
            switch (CurrentPhase)
            {
                case Phase.Waiting:
                    SetAnim(false, false);
                    smileTarget = 0.3f;
                    if (d < noticeRange && !PlayerHidden && Time.time >= cooldownUntil) CurrentPhase = Phase.Beckoning;
                    break;
                case Phase.Beckoning:
                    SetAnim(false, true);
                    smileTarget = 0.55f;
                    if (Time.time >= nextLine) Say(beckonLines[lineIndex++ % beckonLines.Length], 2.6f, 3.4f);
                    if (d < offerRange) { CurrentPhase = Phase.Offering; nextLine = 0f; }
                    else if (d > noticeRange + 1.5f || PlayerHidden) CurrentPhase = Phase.Waiting;
                    break;
                case Phase.Offering:
                    SetAnim(true, false);
                    smileTarget = 0.8f;
                    if (Time.time >= nextLine) Say(offerLines[lineIndex++ % offerLines.Length], 3.0f, 3.6f);
                    if (d > leaveRange || PlayerHidden) StartCoroutine(Refuse(true));
                    else if (KeyDown(refuseKey)) StartCoroutine(Refuse(false));
                    else if (MarketPlayer.Instance == null && KeyDown(acceptKey) && FacingMe()) Accept();
                    break;
                case Phase.Accepted:
                    SetAnim(false, false);
                    smileTarget = 0.7f;
                    if (Time.time >= cooldownUntil) CurrentPhase = Phase.Waiting;
                    break;
            }
        }

        // ------------------------------------------------------------------ 게임 상호작용 (조준 + E, HUD 문구)
        public string GetPrompt(PlayerInteractor interactor) { return interactPrompt; }
        public bool CanInteract(PlayerInteractor interactor)
        {
            return isActiveAndEnabled && CurrentPhase == Phase.Offering && !GameOver && !PlayerHidden;
        }
        public void Interact(PlayerInteractor interactor) { Accept(); }

        // ------------------------------------------------------------------ 바깥에서 부를 수 있는 것
        public void Accept()
        {
            if (CurrentPhase != Phase.Offering) return;
            onAccepted.Invoke();
            if (acceptKills && !GameOver) { KillByEating(); return; }
            CurrentPhase = Phase.Accepted;
            cooldownUntil = Time.time + acceptCooldown;
            Say(acceptLine, Mathf.Min(3f, acceptCooldown), 0f);
        }

        // 받아먹으면 즉사: 변신 연출을 기다리지 않고 그 자리에서 괴물 모습이 되어 덮친다.
        void KillByEating()
        {
            StopAllCoroutines();
            bubble = "";
            for (int s = 0; s < 4; s++) shapeW[s] = 1f;
            smileTarget = 0f;
            ApplyShapes();
            SetMaterials(monsterMaterials);
            Drop(tray, Vector3.zero); Drop(sample, Vector3.zero);
            Drop(mouthGuard, transform.forward * 1.2f + Vector3.up * 0.8f);
            FlipTable();
            shaking = false;
            CurrentPhase = Phase.Hunting;
            caught = true;
            if (monster != null) monster.enabled = false;             // 컷신이 직접 움직인다
            if (animator != null) { animator.speed = 1f; animator.SetBool(SearchId, false); }

            MarketGame game = MarketGame.Instance; MarketPlayer mp = MarketPlayer.Instance;
            if (game == null || mp == null) { onCaught.Invoke(); return; }       // 테스트 씬
            if (hiding != null && hiding.IsHidden) hiding.Exit();
            if (cc != null) cc.enabled = false;
            game.LoseCaught(transform);
        }

        /// <summary>대사 없이 바로 화나게 한다 (연출·디버그용).</summary>
        public void ForceRefuse()
        {
            if (CurrentPhase < Phase.Refusing) StartCoroutine(Refuse(false));
        }

        /// <summary>시식 코너의 친절한 사람 모습으로 되돌린다 (리스폰·체크포인트 복구).</summary>
        public void ResetToNormal()
        {
            StopAllCoroutines();
            caught = false;
            if (monster != null) monster.enabled = false;
            if (cc != null)
            {
                cc.enabled = false;                                   // 켜진 캡슐은 순간이동을 막는다
                transform.SetPositionAndRotation(homePos, homeRot);
                cc.height = ccHeight; cc.radius = ccRadius; cc.center = ccCenter;
                cc.enabled = true;
            }
            else transform.SetPositionAndRotation(homePos, homeRot);

            gameObject.layer = humanLayer;
            if (table != null)
            {
                Rigidbody trb = table.GetComponent<Rigidbody>();
                if (trb != null) Destroy(trb);
                table.localPosition = tablePos; table.localRotation = tableRot;
                Collider tcol = table.GetComponent<Collider>();
                if (cc != null && tcol != null) Physics.IgnoreCollision(cc, tcol, false);
            }

            for (int i = 0; i < shapeW.Length; i++) shapeW[i] = 0f;
            smileTarget = 0.3f;
            ApplyShapes();
            SetMaterials(humanMaterials);
            foreach (PropState p in props)
            {
                if (p.t == null) continue;
                Rigidbody rb = p.t.GetComponent<Rigidbody>();
                if (rb != null) Destroy(rb);
                Collider col = p.t.GetComponent<Collider>();
                if (col != null) Destroy(col);
                p.t.SetParent(p.parent, false);
                p.t.localPosition = p.pos; p.t.localRotation = p.rot;
                p.t.gameObject.SetActive(true);
            }
            if (animator != null && animator.isActiveAndEnabled)
            {
                animator.speed = 1f;
                animator.Rebind();
                animator.Update(0f);
            }
            CurrentPhase = Phase.Waiting; bubble = ""; shaking = false;
            if (flickerLight != null) flickerLight.enabled = true;
        }

        // ------------------------------------------------------------------ 거절 → 변신 → 추격
        IEnumerator Refuse(bool walkedAway)
        {
            CurrentPhase = Phase.Refusing;
            onRefused.Invoke();
            SetAnim(false, false);
            smileTarget = 0.8f;                                       // 웃는 얼굴 그대로 굳는다
            if (walkedAway) { Say(walkAwayLine, lineSeconds, 0f); yield return new WaitForSeconds(lineSeconds); }
            for (int i = 0; i < refuseLines.Length; i++)
            {
                Say(refuseLines[i], lineSeconds, 0f);
                smileTarget = Mathf.Lerp(0.8f, 0f, (i + 1f) / refuseLines.Length);
                yield return new WaitForSeconds(lineSeconds);
            }

            CurrentPhase = Phase.Transforming;
            bubble = "";
            smileTarget = 0f;
            animator.SetTrigger(TransformId);
            shaking = true;
            bool trayDropped = false, guardPopped = false, swapped = false, tableFlipped = false;
            float t0 = Time.time;
            while (true)
            {
                float f = (Time.time - t0) / transformSeconds * ClipFrames;      // 클립 프레임
                if (f >= ClipFrames) break;
                for (int s = 0; s < 4; s++) shapeW[s] = Sched(s, f);
                if (!trayDropped && f >= TrayDropFrame) { trayDropped = true; Drop(tray, Vector3.zero); Drop(sample, Vector3.zero); }
                if (!guardPopped && f >= GuardPopFrame) { guardPopped = true; Drop(mouthGuard, transform.forward * 1.2f + Vector3.up * 0.8f); }
                if (!swapped && f >= MaterialSwapFrame) { swapped = true; SetMaterials(monsterMaterials); }
                if (!tableFlipped && f >= TableFlipFrame) { tableFlipped = true; FlipTable(); }
                if (flickerLight != null) flickerLight.enabled = f < 50f ? Random.value > 0.08f : Random.value > 0.4f;
                FaceFlat(player.position, 140f);                      // 끝났을 때 플레이어를 보고 있도록
                yield return null;
            }
            for (int s = 0; s < 4; s++) shapeW[s] = 1f;
            if (!swapped) SetMaterials(monsterMaterials);
            if (!tableFlipped) FlipTable();
            shaking = false;
            if (flickerLight != null) flickerLight.enabled = true;
            if (cc != null) { cc.height = crawlHeight; cc.radius = crawlRadius; cc.center = new Vector3(0f, crawlCenterY, 0f); }

            CurrentPhase = Phase.Hunting;
            int monsterLayer = LayerMask.NameToLayer("Monster");      // 무전기(Radio)가 괴물을 감지하는 레이어
            if (monsterLayer >= 0) gameObject.layer = monsterLayer;
            if (monster != null && !GameOver)
            {
                monster.target = player;
                monster.enabled = true;
            }
            onTransformed.Invoke();
        }

        void UpdateHunt()
        {
            if (monster == null) return;
            // 게임이 끝나면(탈출·사망) 멈춘다. 잡힘 컷신 동안은 컷신이 위치·애니메이션을 잡는다.
            if ((GameOver || caught) && monster.enabled) monster.enabled = false;
            if (monster.enabled && animator != null)
                animator.SetBool(SearchId, monster.IsSearching && animator.GetFloat(SpeedId) < 0.12f);
        }

        void OnAttackHit()
        {
            if (caught || CurrentPhase != Phase.Hunting) return;
            MarketGame game = MarketGame.Instance; MarketPlayer mp = MarketPlayer.Instance;
            if (game == null || mp == null) { caught = true; onCaught.Invoke(); return; }      // 테스트 씬
            if (game.failed || game.finished || mp.Seated) return;
            if (hiding != null && hiding.IsHidden && monster.hidingAlwaysWorks) return;   // 숨어 있으면 잡히지 않음
            caught = true;
            if (hiding != null && hiding.IsHidden) hiding.Exit();     // 숨은 곳에서 끌려 나옴
            monster.enabled = false;                                  // 컷신이 직접 움직인다
            if (animator != null) { animator.speed = 1f; animator.SetBool(SearchId, false); }
            if (cc != null) cc.enabled = false;
            game.LoseCaught(transform);
        }

        static float Sched(int i, float f)
        {
            float t = Mathf.Clamp01((f - ShapeFrames[i].x) / (ShapeFrames[i].y - ShapeFrames[i].x));
            return t * t * (3f - 2f * t);
        }

        // 클립에도 블렌드셰이프 커브(0)가 들어 있어서, Animator 가 돈 뒤(LateUpdate)에 매 프레임 다시 넣는다.
        void ApplyShapes()
        {
            for (int r = 0; r < renderers.Length; r++)
            {
                if (renderers[r] == null) continue;
                for (int s = 0; s < shapeW.Length; s++)
                    if (shapeIndex[r][s] >= 0) renderers[r].SetBlendShapeWeight(shapeIndex[r][s], shapeW[s] * 100f);
            }
        }

        void SetMaterials(Material[] mats)
        {
            if (mats == null) return;
            for (int r = 0; r < renderers.Length && r < mats.Length; r++)
                if (renderers[r] != null && mats[r] != null) renderers[r].sharedMaterial = mats[r];
        }

        // 엎드리며 덮치는 순간 테이블이 앞으로 엎어진다. 그 뒤로는 테이블이 아줌마의 길을 막지 않는다.
        void FlipTable()
        {
            if (table == null) return;
            Collider col = table.GetComponent<Collider>();
            if (cc != null && col != null) Physics.IgnoreCollision(cc, col, true);
            if (!flipTable || col == null) return;
            Rigidbody rb = table.GetComponent<Rigidbody>();
            if (rb == null) rb = table.gameObject.AddComponent<Rigidbody>();
            rb.mass = 20f;
            rb.AddForce(transform.forward * 2.4f + Vector3.up * 2.6f, ForceMode.VelocityChange);
            rb.AddTorque(transform.right * 3f, ForceMode.VelocityChange);
        }

        // 소품을 손에서 떼어 물리에 맡긴다 ("툭")
        void Drop(Transform t, Vector3 push)
        {
            if (t == null) return;
            t.SetParent(null, true);
            if (t.GetComponent<Collider>() == null)
            {
                MeshFilter mf = t.GetComponent<MeshFilter>();
                BoxCollider box = t.gameObject.AddComponent<BoxCollider>();
                if (mf != null && mf.sharedMesh != null) { box.center = mf.sharedMesh.bounds.center; box.size = mf.sharedMesh.bounds.size; }
            }
            Rigidbody rb = t.GetComponent<Rigidbody>();
            if (rb == null) rb = t.gameObject.AddComponent<Rigidbody>();
            rb.mass = 0.3f;
            rb.AddForce(push, ForceMode.VelocityChange);
            rb.AddTorque(Random.insideUnitSphere * 2f, ForceMode.VelocityChange);
        }

        // ------------------------------------------------------------------ 표정·시선·말풍선
        void SetAnim(bool offer, bool beckon)
        {
            if (animator == null || !animator.isActiveAndEnabled) return;
            animator.SetBool(OfferId, offer);
            animator.SetBool(BeckonId, beckon);
        }

        void Say(string line, float seconds, float gap)
        {
            bubble = line; bubbleUntil = Time.time + seconds; nextLine = Time.time + seconds + gap;
        }

        void UpdateFace()
        {
            if (IsMonster)
            {
                shapeW[Blink] = 0f; shapeW[Talk] = 0f;
                shapeW[Smile] = Mathf.MoveTowards(shapeW[Smile], 0f, Time.deltaTime * 2f);
                return;
            }
            // 눈 깜빡임: 2.5~5초마다 0.16초
            if (Time.time >= nextBlink) { blinkStart = Time.time; nextBlink = Time.time + Random.Range(2.5f, 5f); }
            float b = (Time.time - blinkStart) / 0.16f;
            shapeW[Blink] = CurrentPhase == Phase.Refusing ? 0f : (b < 1f ? Mathf.Sin(b * Mathf.PI) : 0f);   // 화나기 시작하면 깜빡이지 않는다
            shapeW[Smile] = Mathf.MoveTowards(shapeW[Smile], smileTarget, Time.deltaTime * 1.5f);
            // 대사가 떠 있는 동안 입을 움직인다
            bool talking = !string.IsNullOrEmpty(bubble) && Time.time <= bubbleUntil;
            float talk = talking ? Mathf.Clamp01(0.35f + 0.65f * Mathf.PerlinNoise(Time.time * 9f, 0.37f)) * Mathf.Abs(Mathf.Sin(Time.time * 11f)) : 0f;
            shapeW[Talk] = Mathf.MoveTowards(shapeW[Talk], talk, Time.deltaTime * 8f);
        }

        void LateUpdate()
        {
            UpdateFace();
            ApplyShapes();

            // 손님을 따라가는 시선: 부르고 권하는 동안 머리가 플레이어 쪽으로 돈다
            bool look = CurrentPhase == Phase.Beckoning || CurrentPhase == Phase.Offering || CurrentPhase == Phase.Refusing;
            lookWeight = Mathf.MoveTowards(lookWeight, look ? 1f : 0f, Time.deltaTime * 2f);
            if (headBone != null && player != null && lookWeight > 0.001f)
            {
                Vector3 face = headBone.TransformDirection(faceAxisLocal);
                Vector3 to = PlayerEye() - headBone.position;
                Quaternion delta = Quaternion.FromToRotation(face, to.normalized);
                float ang; Vector3 axis; delta.ToAngleAxis(out ang, out axis);
                if (ang > 180f) ang -= 360f;
                ang = Mathf.Clamp(ang, -70f, 70f) * lookWeight;
                headBone.rotation = Quaternion.AngleAxis(ang, axis) * headBone.rotation;
            }
            if (shaking && !CaughtCutscene.Playing)
            {
                Camera cam = ViewCamera();
                if (cam != null) cam.transform.position += Random.insideUnitSphere * cameraShake * 0.5f * MarketSettings.ShakeScale;
            }
        }

        void OnGUI()
        {
            if (string.IsNullOrEmpty(bubble) || GameOver) return;
            Camera cam = ViewCamera();
            if (cam == null) return;
            bool showPrompt = CurrentPhase == Phase.Offering;
            if (Time.time > bubbleUntil && !showPrompt) return;
            Vector3 anchor = headBone != null ? headBone.position + Vector3.up * 0.32f : transform.position + Vector3.up * 1.9f;
            Vector3 sp = cam.WorldToScreenPoint(anchor);
            if (sp.z < 0f) return;
            if (bubbleStyle == null)
            {
                bubbleStyle = new GUIStyle(GUI.skin.box) { fontSize = 18, wordWrap = true, alignment = TextAnchor.MiddleCenter };
                promptStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
                promptStyle.normal.textColor = Color.yellow;
            }
            bubbleStyle.normal.textColor = CurrentPhase >= Phase.Refusing ? new Color(0.85f, 0.1f, 0.1f) : Color.white;
            float w = 300f, h = 54f;
            if (Time.time <= bubbleUntil) GUI.Box(new Rect(sp.x - w * 0.5f, Screen.height - sp.y - h, w, h), bubble, bubbleStyle);
            if (showPrompt)
            {
                string prompt = MarketPlayer.Instance == null ? promptText : $"[{refuseKey}] 거절하기";
                GUI.Label(new Rect(sp.x - w * 0.5f, Screen.height - sp.y + 4f, w, 26f), prompt, promptStyle);
            }
        }

        // ------------------------------------------------------------------ 도우미
        static bool KeyDown(Key key)
        {
            if (key == Key.None || Keyboard.current == null || MarketSettings.InputBlocked || PauseMenu.IsReading) return false;
            return Keyboard.current[key].wasPressedThisFrame;
        }

        // [E] 는 다른 물건을 집을 때도 쓰므로, 아줌마 쪽을 보고 있을 때만 받은 것으로 친다
        bool FacingMe()
        {
            Camera cam = ViewCamera();
            if (cam == null) return true;
            Vector3 to = (headBone != null ? headBone.position : transform.position + Vector3.up * 1.4f) - cam.transform.position;
            return Vector3.Dot(cam.transform.forward, to.normalized) > 0.6f;
        }

        Camera ViewCamera()
        {
            MarketPlayer mp = MarketPlayer.Instance;
            if (mp != null && mp.viewCamera != null) return mp.viewCamera;
            return Camera.main;
        }

        Vector3 PlayerEye()
        {
            Camera cam = ViewCamera();
            if (cam != null) return cam.transform.position;
            return player.position + Vector3.up * 1.5f;
        }

        void FaceFlat(Vector3 point, float degPerSec)
        {
            Vector3 d = Flat(point) - Flat(transform.position);
            if (d.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), degPerSec * Time.deltaTime);
        }

        static int FindShape(Mesh m, string name)
        {
            for (int i = 0; i < m.blendShapeCount; i++)
            {
                string n = m.GetBlendShapeName(i);
                if (n == name || n.EndsWith("." + name)) return i;
            }
            return -1;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                Transform r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
