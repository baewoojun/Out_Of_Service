// Bunny mascot monster AI (upgraded for Alien: Isolation-style dual-AI & adaptive learning).
// Supports BunnyMonster, BunnyTwin, and TurtleMonster prefabs.
// Leave "Target" empty to drive it by keyboard (WASD/arrows, Shift = run, Space = attack, R = scream).
using System.Collections.Generic;
using OutOfService;
using OutOfService.AI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace BunnyMonsterKit
{
    public enum MonsterAIState
    {
        Patrol = 0,
        InvestigateHint = 1,
        InvestigateNoise = 2,
        Chase = 3,
        Search = 4,
        Distracted = 5,
        CounterSearch = 6,
        Repelled = 7
    }

    [RequireComponent(typeof(Animator))]
    public class BunnyMonster : MonoBehaviour, IObserverControlledMonster
    {
        [Header("Target (player). Empty = keyboard test mode")]
        public Transform target;

        [Header("Scale & Body Size")]
        [Tooltip("괴물 크기 배율 (기본 1.6배 ≈ 키 3.36m). 마트·롯데월드 천장 통과 안전 범위이며 인스펙터에서 자유 조정 가능")]
        [Range(0.5f, 3.0f)] public float monsterScale = 1.6f;
        [Tooltip("시작 시 transform.localScale에 monsterScale 자동 적용")]
        public bool applyScaleOnAwake = true;

        [Header("Movement (m/s) - base values kept compatible with existing prefabs")]
        public float walkSpeed = 0.9f;
        public float runSpeed = 2.6f;
        [Tooltip("실제 추격 속도(m/s). 0 이하면 runSpeed 사용 (플레이어 걷기 2.2 / 달리기 5.5 기준 3.9~4.3 권장)")]
        public float chaseSpeed = 4.0f;
        [Tooltip("관찰자 힌트/소음 이동 속도(m/s)")]
        public float investigateSpeed = 2.3f;
        [Tooltip("전역 순찰 이동 속도(m/s)")]
        public float patrolSpeed = 1.45f;
        [Tooltip("추격 시 애니메이션 재생 속도를 이동 속도에 맞춰 발 미끄러짐 완화")]
        public bool matchAnimatorSpeed = true;
        public float turnSpeed = 320f;
        public float gravity = -20f;

        [Header("AI - Vision & Hearing")]
        public float detectRange = 14f;
        public float loseRange = 28f;
        [Tooltip("기존 프리팹의 짧은 loseRange(16m)를 보정해 추격 도중 쉽게 포기하지 않도록 보장하는 하한선")]
        public float minChaseLoseRange = 26f;
        [Range(0f, 180f)] public float viewHalfAngle = 78f;
        [Tooltip("등 뒤라도 이 거리 안에서 서서 움직이면 근접 기척 감지")]
        public float closeDetectRange = 3.2f;
        [Tooltip("앉아 있어도(Crouch) 이 거리 이내로 몸이 닿을 듯 바짝 붙으면 무조건 후방 감지")]
        public float rearContactDetectRange = 1.5f;
        [Tooltip("직접 들을 수 있는 최대 청각 반경 배수 (NoiseEvents 반경 기준)")]
        public float hearingRangeMultiplier = 1.15f;
        public LayerMask sightBlockers = ~0;
        public float attackRange = 1.6f;
        public float attackCooldown = 1.5f;

        [Header("AI - Chase Persistence (추격 중 돌아가는 오류 방지)")]
        [Tooltip("시야가 끊긴 뒤에도 마지막 목격 지점까지 추격을 유지하는 시간(초)")]
        public float chaseLoseSightSeconds = 5.5f;
        [Tooltip("플레이어가 모퉁이를 돌았을 때 이동 방향으로 앞질러 예측할 거리(m)")]
        public float cornerLeadDistance = 2.2f;
        public bool screamWhenSpotting = true;
        [Tooltip("발견 비명으로 제자리에 멈추는 시간(초). 너무 길면 플레이어가 벗어나 추격이 끊김")]
        public float screamLockSeconds = 0.75f;
        [Tooltip("비명 재사용 대기시간(초) — 발견/이탈 반복 시 멈춤 루프 방지")]
        public float screamCooldown = 14f;
        [Tooltip("이 거리 안에서 발견하면 비명 정지 없이 즉시 추격")]
        public float screamSkipDistance = 5.5f;

        [Header("AI - Map-Wide Patrol (같은 지점 배회 오류 방지)")]
        public float wanderRadius = 6f;
        [Tooltip("켜면 스폰 지점 6m만 맴돌지 않고 맵 구역/순찰 거점을 방문 이력 기반으로 넓게 배회")]
        public bool useMapWidePatrol = true;
        [Tooltip("외부 순찰 거점이 없을 때 스스로 확장 탐색할 반경(m)")]
        public float patrolRoamRadius = 28f;
        [Tooltip("다음 순찰 지점까지의 최소 이동 거리(m)")]
        public float minPatrolHopDistance = 8f;
        [Tooltip("직접 지정한 순찰 거점 (비워 두면 ObserverDirectorAI의 MapZone/랜드마크를 자동 수신)")]
        public Transform[] patrolWaypoints;

        [Header("Navigation (NavMesh 자동 감지 + 장애물 회피 폴백)")]
        [Tooltip("씬에 NavMesh가 구워져 있고 NavMeshAgent가 있으면 자동 경로 탐색 사용")]
        public bool useNavMeshIfAvailable = true;
        [Tooltip("NavMesh가 없을 때 벽/선반 회피 레이 길이(m)")]
        public float obstacleAvoidDistance = 2.1f;

        [Header("Hiding & Adaptive Learning")]
        public bool targetHidden;
        [Tooltip("현재 플레이어가 숨은 은신처 종류 이름 (학습용, LWMonster 또는 PlayerHiding이 자동 채움)")]
        public string targetHideSpotName;
        [Tooltip("If it saw the target this many seconds before it hid (and was this close), hiding fails and it still attacks")]
        public float catchHideSightSeconds = 0.7f;
        public float catchHideRange = 8f;
        [Tooltip("켜면 숨은 플레이어는 절대 들키지 않고 공격도 받지 않는다 (눈앞에서 숨어도, 은신처 학습 검사도 없음)")] public bool hidingAlwaysWorks = true;
        [Tooltip("How long it searches around the last place it saw the target before giving up")]
        public float searchSeconds = 12f;
        public float searchRadius = 7.5f;
        [Tooltip("같은 유형 은신처를 반복 사용하면 수색 중 근접 검사 후 끌어낼지 여부")]
        public bool enableHideSpotLearningCheck = true;

        [Header("Hiding - 숨으면 잠깐 뒤지다가 떠난다")]
        // 들키지 않고 숨었을 때 놓친 자리 주변을 뒤지는 시간(초). 끝나면 떠난다. 코드 값만 씀 (씬·프리팹에 저장된 예전 값으로 덮이지 않게)
        [System.NonSerialized] public float hiddenSearchSeconds = 5f;
        [Tooltip("수색 중에도 은신처에서 이 거리(m) 안으로는 들어가 서 있지 않는다 (은신처 앞 대기 방지)")]
        public float hiddenStandOffDistance = 3f;
        [Tooltip("수색을 마치고 떠날 때 은신처에서 최소 이만큼(m) 멀어진다")]
        public float hiddenLeaveDistance = 16f;
        [Tooltip("떠난 뒤 이 시간(초) 동안은 그 은신처 근처의 관찰자 힌트·소음에 다시 끌려오지 않는다")]
        public float hiddenIgnoreSeconds = 30f;
        [Tooltip("보는 앞에서 숨은 플레이어를 끌어낼 때 은신처 문·벽 너머로 닿는 추가 사거리(m)")]
        public float hiddenReachBonus = 1.0f;

        [Header("Events")]
        public UnityEvent onSpotted = new UnityEvent();
        public UnityEvent onAttackHit = new UnityEvent();
        [Tooltip("Seconds after the attack starts when the claws land")]
        public float attackHitDelay = 0.5f;

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int AttackId = Animator.StringToHash("Attack");
        static readonly int ScreamId = Animator.StringToHash("Scream");
        const float AttackLength = 1.4f;
        const float ScreamLength = 2.0f;

        Animator anim;
        CharacterController controller;
        NavMeshAgent navAgent;
        PlayerHiding targetHidingComp;
        PlayerController targetControllerComp;
        Flashlight targetFlashlightComp;

        readonly PatrolMemoryModel patrolMemory = new PatrolMemoryModel();
        readonly HiddenSearchModel hiddenSearch = new HiddenSearchModel();
        readonly List<Vector3> patrolPoints = new List<Vector3>();
        readonly System.Random patrolRng = new System.Random();

        MonsterAIState state = MonsterAIState.Patrol;
        Vector3 home;
        Vector3 roamCenter;
        Vector3 currentMoveTarget;
        int currentPatrolIndex = -1;
        bool hasPatrolTarget;
        Vector3 reliefAvoidPos;
        float reliefAvoidUntil = -99f;

        float waitUntil;
        float lockUntil;
        float nextAttack;
        float hitAt = -1f;
        float verticalSpeed;
        float nextScreamAllowedAt = -99f;
        bool lockingForScream;

        // Chase & search memory
        bool sawHide, prevHidden, reachedLastKnown;
        Vector3 lastKnown, lastKnownVelocity, prevTargetPos, searchPoint, searchCenter;
        float lastSeenAt = -99f, searchUntil, searchPointDeadline, activeSearchRadius, lookSign = 1f;
        float hideInspectTimer;

        // Hint / Noise / Gimmick memory
        DirectorHint activeHint;
        float gimmickUntil = -99f;
        Vector3 gimmickFocusPos;
        Vector3 repelDestination;

        // Obstacle steering & stuck recovery (for scenes without baked NavMesh)
        float avoidTurnSign = 1f;
        float stuckCheckTimer;
        Vector3 stuckCheckPos;
        float sidestepUntil = -99f;
        float navRepathTimer;
        bool navMeshActive;

        public MonsterAIState CurrentState { get { return state; } }
        public bool IsChasing { get { return state == MonsterAIState.Chase; } }
        /// <summary>Lost the target or searching an Observer AI hint / noise area</summary>
        public bool IsSearching
        {
            get
            {
                return state == MonsterAIState.Search
                    || state == MonsterAIState.InvestigateHint
                    || state == MonsterAIState.InvestigateNoise
                    || state == MonsterAIState.CounterSearch;
            }
        }

        // IObserverControlledMonster implementation
        public Transform MonsterTransform { get { return transform; } }
        public string MonsterName { get { return gameObject.name; } }
        public string CurrentStateName { get { return state.ToString(); } }
        public string NavigationModeName { get { return navMeshActive ? "NavMesh" : "Steering"; } }
        public bool IsActiveAndReady { get { return isActiveAndEnabled && gameObject.activeInHierarchy && target != null; } }

        float EffectiveScale { get { return Mathf.Max(0.5f, applyScaleOnAwake ? monsterScale : transform.lossyScale.y); } }
        float EffectiveAttackRange { get { return attackRange * Mathf.Lerp(1f, EffectiveScale, 0.7f); } }
        float EffectiveRearContactRange { get { return rearContactDetectRange * Mathf.Lerp(1f, EffectiveScale, 0.45f); } }
        float EffectiveChaseSpeed { get { return chaseSpeed > 0.1f ? chaseSpeed : Mathf.Max(runSpeed, 3.6f); } }
        float EffectiveLoseRange { get { return Mathf.Max(loseRange, detectRange + 12f, minChaseLoseRange); } }

        void Awake()
        {
            anim = GetComponent<Animator>();
            controller = GetComponent<CharacterController>();
            navAgent = GetComponent<NavMeshAgent>();
            if (anim != null) anim.applyRootMotion = false;

            if (applyScaleOnAwake && Mathf.Abs(monsterScale - 1f) > 0.001f)
            {
                transform.localScale = transform.localScale * monsterScale;
            }

            home = transform.position;
            roamCenter = home;
            stuckCheckPos = transform.position;
            activeSearchRadius = searchRadius;

            ConfigureNavAgent();
            InitializePatrolPoints();
            PickNextPatrolPoint();
        }

        void OnEnable()
        {
            NoiseEvents.OnNoise += HandleNoiseHeard;
            TryRegisterWithDirector();
        }

        void Start()
        {
            CacheTargetComponents();
            TryRegisterWithDirector();
        }

        void OnDisable()
        {
            NoiseEvents.OnNoise -= HandleNoiseHeard;
            if (ObserverDirectorAI.Instance != null)
            {
                ObserverDirectorAI.Instance.UnregisterMonster(this);
            }
            if (navAgent != null && navAgent.isActiveAndEnabled && navAgent.isOnNavMesh)
            {
                navAgent.isStopped = true;
                navAgent.velocity = Vector3.zero;
            }
        }

        void ConfigureNavAgent()
        {
            if (navAgent == null) return;
            navAgent.updateRotation = false;
            navAgent.autoBraking = true;
            navAgent.stoppingDistance = 0.45f * Mathf.Lerp(1f, EffectiveScale, 0.5f);
            navAgent.height = 2.0f * EffectiveScale;
            navAgent.radius = Mathf.Clamp(0.38f * EffectiveScale, 0.35f, 0.72f);
        }

        /// <summary>
        /// 실행 중에 몸 크기가 바뀌었을 때(예: 아줌마 변신) NavMeshAgent 높이·반경을 다시 맞춘다.
        /// applyScaleOnAwake 가 꺼져 있으면 실제 transform 크기를 기준으로 계산한다.
        /// </summary>
        public void RefreshBodyScale()
        {
            ConfigureNavAgent();
        }

        void TryRegisterWithDirector()
        {
            if (ObserverDirectorAI.Instance != null)
            {
                ObserverDirectorAI.Instance.RegisterMonster(this);
            }
        }

        void CacheTargetComponents()
        {
            if (target == null) return;
            targetHidingComp = target.GetComponent<PlayerHiding>();
            targetControllerComp = target.GetComponent<PlayerController>();
            targetFlashlightComp = target.GetComponentInChildren<Flashlight>(true);
            prevTargetPos = target.position;
        }

        void Update()
        {
            if (target != null && targetHidingComp == null && targetControllerComp == null)
            {
                CacheTargetComponents();
            }

            if (ObserverDirectorAI.Instance != null && isActiveAndEnabled)
            {
                // 늦게 생성된 ObserverDirectorAI와도 안전하게 연결
                ObserverDirectorAI.Instance.RegisterMonster(this);
            }

            // 숨기 상태 자동 동기화 (LWMonster가 없을 때도 동작)
            if (targetHidingComp != null)
            {
                targetHidden = targetHidingComp.IsHidden;
                if (targetHidden && targetHidingComp.CurrentSpot != null)
                {
                    targetHideSpotName = string.IsNullOrWhiteSpace(targetHidingComp.CurrentSpot.spotName)
                        ? targetHidingComp.CurrentSpot.name
                        : targetHidingComp.CurrentSpot.spotName;
                }
            }

            navMeshActive = useNavMeshIfAvailable && navAgent != null && navAgent.isActiveAndEnabled && navAgent.isOnNavMesh;

            // 플레이어 이동 속도 추적 (모퉁이 예측용)
            if (target != null && Time.deltaTime > 0.0001f)
            {
                Vector3 instVel = (target.position - prevTargetPos) / Time.deltaTime;
                instVel.y = 0f;
                if (instVel.magnitude < 14f) // 순간이동 제외
                {
                    lastKnownVelocity = Vector3.Lerp(lastKnownVelocity, instVel, Mathf.Clamp01(Time.deltaTime * 6f));
                }
                prevTargetPos = target.position;
            }

            bool isLocked = Time.time < lockUntil;
            if (isLocked)
            {
                StopMovement();
                if (target != null)
                {
                    FaceTowards(target.position);
                    // 비명 연출 도중에 플레이어가 도망가더라도 마지막 목격 정보를 계속 갱신!
                    // (기존 오류: 비명 2초 정지 동안 플레이어가 loseRange 밖으로 나가 즉시 추격 포기)
                    if (lockingForScream && !targetHidden)
                    {
                        lastKnown = target.position;
                        lastSeenAt = Time.time;
                    }
                }
            }
            else if (target != null)
            {
                lockingForScream = false;
                ThinkAI();
            }
            else
            {
                Vector3 kbVel = KeyboardTest();
                MoveWithVelocity(kbVel);
            }

            if (hitAt > 0f && Time.time >= hitAt)
            {
                hitAt = -1f;
                float hitReach = EffectiveAttackRange + 0.65f + (targetHidden && sawHide ? hiddenReachBonus : 0f);
                if (target != null && FlatDistance(target.position) <= hitReach)
                {
                    onAttackHit.Invoke();
                }
            }
        }

        // ------------------------------------------------------------------ public controls
        public void Attack()
        {
            nextAttack = Time.time + attackCooldown;
            hitAt = Time.time + attackHitDelay;
            lockingForScream = false;
            PlayLocked(AttackId, AttackLength);
        }

        public void Scream()
        {
            lockingForScream = true;
            nextScreamAllowedAt = Time.time + screamCooldown;
            PlayLocked(ScreamId, Mathf.Clamp(screamLockSeconds, 0.3f, ScreamLength));
        }

        // ------------------------------------------------------------------ Observer & Learning API
        public void SetPatrolAnchors(IReadOnlyList<Vector3> anchors)
        {
            if (!useMapWidePatrol) return;
            if (patrolWaypoints != null && patrolWaypoints.Length > 0) return; // 인스펙터 수동 거점 우선
            if (anchors == null || anchors.Count == 0) return;

            // 현재 괴물과 같은 층(또는 NavMesh로 연결 가능한) 지점 중심으로 등록
            var filtered = new List<Vector3>();
            for (int i = 0; i < anchors.Count; i++)
            {
                Vector3 p = anchors[i];
                if (!navMeshActive && Mathf.Abs(p.y - transform.position.y) > 4.0f) continue;
                filtered.Add(p);
            }
            if (filtered.Count < 2) return;

            patrolPoints.Clear();
            patrolPoints.AddRange(filtered);
            SyncPatrolMemory();
        }

        public void ReceiveDirectorHint(DirectorHint hint)
        {
            if (state == MonsterAIState.Chase || state == MonsterAIState.Repelled) return;
            // 숨은 플레이어를 두고 떠난 직후에는 그 은신처 근처 힌트로 되돌아오지 않는다
            if (hiddenSearch.ShouldIgnoreStimulus(Flat2D(hint.ApproxPosition), hint.SearchRadius, Time.time, targetHidden)) return;

            activeHint = hint;
            state = MonsterAIState.InvestigateHint;
            reachedLastKnown = false;
            searchCenter = ResolveNavigablePoint(hint.ApproxPosition, 6f);
            activeSearchRadius = Mathf.Clamp(hint.SearchRadius, 6f, 24f);
            searchPoint = searchCenter;
            searchUntil = Time.time + Mathf.Max(searchSeconds, 13f);
            searchPointDeadline = Time.time + 14f;
            waitUntil = 0f;
            hideInspectTimer = 0f;
        }

        public void ApplyGimmickStimulus(GimmickStimulus stimulus, TacticEvaluation evaluation)
        {
            // 1. 퇴치 기믹 (화염/소화기/섬광/경보 등)
            if (stimulus.IsRepel)
            {
                if (evaluation.ShouldIgnore)
                {
                    // 후반부 완전 면역: 퇴치가 더 이상 통하지 않음! 짧은 포효 후 그대로 돌파
                    if (Time.time >= nextScreamAllowedAt)
                    {
                        lockingForScream = true;
                        nextScreamAllowedAt = Time.time + 6f;
                        PlayLocked(ScreamId, 0.4f);
                    }
                    if (target != null && !targetHidden && FlatDistance(target.position) < EffectiveLoseRange)
                    {
                        EnterChase(false);
                    }
                    return;
                }

                float duration = Mathf.Max(1.2f, stimulus.BaseDuration * evaluation.Effectiveness);
                float fleeDist = Mathf.Lerp(6f, 18f, evaluation.Effectiveness);
                Vector3 away = transform.position - stimulus.Position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = -transform.forward;
                away.Normalize();

                repelDestination = ResolveNavigablePoint(transform.position + away * fleeDist, 8f);
                gimmickUntil = Time.time + duration;
                state = MonsterAIState.Repelled;
                waitUntil = 0f;
                return;
            }

            // 2. 시선 돌리기 / 유인 기믹 (물건 던지기, 소음 미끼, 라디오 등)
            if (state == MonsterAIState.Chase && evaluation.Stage >= AdaptationStage.Suspicious)
            {
                // 의심 1단계 이상부터는 추격 도중에 던진 유인 기믹에 쉽게 속지 않음
                return;
            }

            if (evaluation.ShouldIgnore)
            {
                // 완전 학습(면역): 미끼를 무시하고 던진(발신) 방향을 역추적!
                if (evaluation.ShouldCounterSearch && stimulus.HasInstigatorPosition)
                {
                    EnterCounterSearch(stimulus.InstigatorPosition, stimulus.Position);
                }
                return;
            }

            if (evaluation.ShouldCounterSearch && stimulus.HasInstigatorPosition)
            {
                // 적응 2단계: 미끼를 잠깐 훑어본 뒤 곧바로 발신 방향(플레이어 추정 방향)을 역추적
                EnterCounterSearch(stimulus.InstigatorPosition, stimulus.Position);
                return;
            }

            // 미학습(0단계) / 의심(1단계): 유인 지점으로 이동해 조사 (의심 단계면 시간이 절반 가까이 감소)
            float distractDur = Mathf.Max(2.0f, stimulus.BaseDuration * evaluation.Effectiveness);
            state = MonsterAIState.Distracted;
            gimmickFocusPos = ResolveNavigablePoint(stimulus.Position, 5f);
            searchCenter = gimmickFocusPos;
            searchPoint = gimmickFocusPos;
            gimmickUntil = Time.time + distractDur;
            searchPointDeadline = Time.time + 10f;
            reachedLastKnown = false;
            waitUntil = 0f;
        }

        public void DirectPatrolAwayFrom(Vector3 avoidPosition, float minDistance)
        {
            reliefAvoidPos = avoidPosition;
            reliefAvoidUntil = Time.time + 18f;
            if (state == MonsterAIState.Patrol)
            {
                PickNextPatrolPoint();
            }
        }

        void EnterCounterSearch(Vector3 instigatorPos, Vector3 gimmickPos)
        {
            // 정확한 좌표를 찍지 않고, 기믹에서 발신자 방향으로 오차를 섞은 지점을 역추적
            Vector3 dir = instigatorPos - gimmickPos;
            dir.y = 0f;
            float dist = dir.magnitude;
            Vector3 approxOrigin = dist > 1f
                ? gimmickPos + dir.normalized * Mathf.Min(dist, 14f)
                : instigatorPos;
            Vector2 jitter = Random.insideUnitCircle * 3.5f;
            Vector3 counterPoint = ResolveNavigablePoint(approxOrigin + new Vector3(jitter.x, 0f, jitter.y), 6f);

            state = MonsterAIState.CounterSearch;
            searchCenter = counterPoint;
            searchPoint = counterPoint;
            activeSearchRadius = 7f;
            reachedLastKnown = false;
            searchUntil = Time.time + 11f;
            searchPointDeadline = Time.time + 10f;
            waitUntil = 0f;
        }

        // ------------------------------------------------------------------ Direct Hearing
        void HandleNoiseHeard(Vector3 pos, float radius, GameObject source)
        {
            if (target == null || !isActiveAndEnabled) return;
            if (source == gameObject) return;
            int monsterLayer = LayerMask.NameToLayer("Monster");
            if (source != null && monsterLayer >= 0 && source.layer == monsterLayer) return;

            float listenRange = radius * hearingRangeMultiplier;
            float dist = FlatDistance(pos);
            if (dist > listenRange) return;

            // 같은 층 필터 (NavMesh 없을 때 다른 층 소음에 벽 비비기 방지)
            if (!navMeshActive && Mathf.Abs(pos.y - transform.position.y) > 3.2f) return;

            if (state == MonsterAIState.Chase)
            {
                // 추격 중 시야가 잠시 끊겼을 때 플레이어 발소리를 들으면 마지막 위치 갱신!
                if (source == target.gameObject || (source != null && source.transform.IsChildOf(target)))
                {
                    lastKnown = pos;
                    lastSeenAt = Time.time;
                }
                return;
            }

            if (state == MonsterAIState.Repelled) return;
            if (hiddenSearch.ShouldIgnoreStimulus(Flat2D(pos), radius * 0.5f, Time.time, targetHidden)) return;

            // 소음 발생 지점 조사 상태로 전환
            state = MonsterAIState.InvestigateNoise;
            searchCenter = ResolveNavigablePoint(pos, 5f);
            searchPoint = searchCenter;
            activeSearchRadius = Mathf.Clamp(radius * 0.6f, 4.5f, 10f);
            reachedLastKnown = false;
            searchUntil = Time.time + Mathf.Max(8f, searchSeconds * 0.85f);
            searchPointDeadline = Time.time + 10f;
            waitUntil = 0f;
        }

        // ------------------------------------------------------------------ Core FSM
        void ThinkAI()
        {
            float distance = FlatDistance(target.position);
            bool canSee = !targetHidden && CanSeeTarget();

            // 1. 숨기 진입 판정: 바로 눈앞에서 숨으면 들켜서 계속 추격
            if (targetHidden && !prevHidden)
            {
                sawHide = !hidingAlwaysWorks && (state == MonsterAIState.Chase)
                    && (Time.time - lastSeenAt <= catchHideSightSeconds)
                    && (FlatDistance(lastKnown) <= catchHideRange);
                if (state == MonsterAIState.Chase && !sawHide)
                {
                    // 놓친 자리 주변을 잠깐 뒤지다가(은신처 바로 앞에는 서지 않음) 떠난다
                    ConfigureHiddenSearch();
                    hiddenSearch.Begin(Flat2D(target.position), Time.time);
                    BeginSearch(lastKnown, searchRadius, hiddenSearchSeconds);
                    searchPoint = KeepOutOfHideSpot(searchPoint);
                }
            }
            if (!targetHidden)
            {
                sawHide = false;
                hideInspectTimer = 0f;
                hiddenSearch.Cancel();
            }
            prevHidden = targetHidden;
            bool concealed = targetHidden && !sawHide;

            // 2. 시야 및 근접·접촉 기척 감지 -> 추격 전환 (퇴치 중이 아닐 때)
            if (state != MonsterAIState.Repelled && !concealed)
            {
                bool touchAlert = distance <= EffectiveRearContactRange && HasClearLineOfSight();
                bool closeAlert = distance <= closeDetectRange && !IsPlayerQuietlyCrouching() && HasClearLineOfSight();
                bool flashlightAlert = CheckFlashlightSpotted(distance);

                if (canSee && distance <= detectRange)
                {
                    lastSeenAt = Time.time;
                    lastKnown = target.position;
                    if (state != MonsterAIState.Chase)
                    {
                        EnterChase(distance > screamSkipDistance);
                        return;
                    }
                }
                else if (state != MonsterAIState.Chase && (touchAlert || closeAlert || flashlightAlert))
                {
                    lastSeenAt = Time.time;
                    lastKnown = target.position;
                    EnterChase(!touchAlert && distance > screamSkipDistance);
                    return;
                }
            }

            // 3. 추격 중 시야가 살아있으면 마지막 위치 계속 갱신
            if (state == MonsterAIState.Chase && !concealed && (canSee || ((distance <= closeDetectRange || distance <= EffectiveRearContactRange) && HasClearLineOfSight())))
            {
                lastSeenAt = Time.time;
                lastKnown = target.position;
            }

            // 4. 현재 상태별 행동 실행
            switch (state)
            {
                case MonsterAIState.Chase:
                    TickChase(distance, canSee, concealed);
                    break;
                case MonsterAIState.Search:
                case MonsterAIState.InvestigateHint:
                case MonsterAIState.InvestigateNoise:
                case MonsterAIState.CounterSearch:
                    TickSearchOrInvestigate();
                    break;
                case MonsterAIState.Distracted:
                    TickDistracted();
                    break;
                case MonsterAIState.Repelled:
                    TickRepelled();
                    break;
                default:
                    TickPatrol();
                    break;
            }
        }

        void EnterChase(bool allowScream)
        {
            state = MonsterAIState.Chase;
            lastSeenAt = Time.time;
            lastKnown = target.position;
            hideInspectTimer = 0f;
            waitUntil = 0f;
            onSpotted.Invoke();

            if (allowScream && screamWhenSpotting && Time.time >= nextScreamAllowedAt)
            {
                Scream();
            }
        }

        void TickChase(float distance, bool canSee, bool concealed)
        {
            // 공격 사거리 도달 (커진 체격/팔 길이에 맞춰 보정).
            // 보는 앞에서 숨은 경우엔 은신처 문·벽 때문에 더 못 다가가므로 조금 더 멀리서 끌어낸다
            float reach = EffectiveAttackRange + (targetHidden && sawHide ? hiddenReachBonus : 0f);
            if (!concealed && distance <= reach)
            {
                StopMovement();
                FaceTowards(target.position);
                if (Time.time >= nextAttack) Attack();
                return;
            }

            // 시야가 보이거나 보는 앞에서 숨은 경우: 플레이어를 직접 추격
            if (!concealed && (canSee || sawHide))
            {
                MoveToward(target.position, EffectiveChaseSpeed, true);
                return;
            }

            // 시야가 끊겼거나 거리가 멀어졌을 때:
            // 기존 오류처럼 즉시 포기하고 스폰으로 돌아가지 않고,
            // 마지막 목격 지점(+도주 방향 예측)까지 끝까지 달린 뒤 Search 상태로 자연스럽게 전환!
            Vector3 predictedTarget = lastKnown;
            if (lastKnownVelocity.sqrMagnitude > 0.25f)
            {
                predictedTarget = ResolveNavigablePoint(
                    lastKnown + lastKnownVelocity.normalized * cornerLeadDistance, 4f);
            }

            float timeSinceSeen = Time.time - lastSeenAt;
            float distToLastKnown = FlatDistance(predictedTarget);
            bool arrivedLastKnown = distToLastKnown <= 1.15f;
            bool timedOut = timeSinceSeen >= chaseLoseSightSeconds && (distance > EffectiveLoseRange || arrivedLastKnown);
            bool farTimedOut = timeSinceSeen >= chaseLoseSightSeconds * 1.45f;

            if (arrivedLastKnown || timedOut || farTimedOut)
            {
                BeginSearch(predictedTarget, searchRadius, searchSeconds);
                return;
            }

            MoveToward(predictedTarget, EffectiveChaseSpeed, true);
        }

        void BeginSearch(Vector3 center, float radius, float duration)
        {
            state = MonsterAIState.Search;
            reachedLastKnown = false;
            searchCenter = ResolveNavigablePoint(center, 5f);
            searchPoint = searchCenter;
            activeSearchRadius = Mathf.Max(4f, radius);
            searchUntil = Time.time + Mathf.Max(5f, duration);
            searchPointDeadline = Time.time + 9f;
            waitUntil = 0f;
            hideInspectTimer = 0f;
        }

        void TickSearchOrInvestigate()
        {
            // 은신처 학습 검사: 플레이어가 자주 쓰는 은신처 근처를 수색 중이면 발각 가능
            if (TryAdaptiveHideSpotCheck()) return;

            if (Time.time >= searchUntil)
            {
                if (hiddenSearch.ShouldLeave(Time.time, targetHidden)) LeaveHiddenArea();
                else ReturnToPatrol();
                return;
            }

            if (Time.time < waitUntil)
            {
                StopMovement();
                transform.Rotate(0f, lookSign * 78f * Time.deltaTime, 0f);
                return;
            }

            if (FlatDistance(searchPoint) < 0.85f || Time.time >= searchPointDeadline)
            {
                reachedLastKnown = true;
                waitUntil = Time.time + Random.Range(0.9f, 1.9f);
                lookSign = Random.value < 0.5f ? -1f : 1f;
                searchPoint = PickSearchSubPoint(searchCenter, activeSearchRadius);
                searchPointDeadline = waitUntil + 6.5f;
                StopMovement();
                return;
            }

            float moveSpeed = !reachedLastKnown
                ? (state == MonsterAIState.CounterSearch ? EffectiveChaseSpeed * 0.88f : InvestigateApproachSpeed())
                : Mathf.Max(walkSpeed, patrolSpeed * 0.9f);

            MoveToward(searchPoint, moveSpeed, false);
        }

        // 관찰자의 목줄 힌트처럼 긴급도가 낮은 힌트는 순찰 걸음으로 천천히 다가온다 (Alien: Isolation식 어슬렁거림)
        float InvestigateApproachSpeed()
        {
            if (state != MonsterAIState.InvestigateHint) return investigateSpeed;
            return Mathf.Lerp(patrolSpeed, investigateSpeed, Mathf.InverseLerp(0.15f, 0.6f, activeHint.Urgency));
        }

        bool TryAdaptiveHideSpotCheck()
        {
            if (hidingAlwaysWorks || !enableHideSpotLearningCheck || !targetHidden || sawHide || target == null) return false;
            if (string.IsNullOrEmpty(targetHideSpotName)) return false;
            if (ObserverDirectorAI.Instance == null || ObserverDirectorAI.Instance.learningMemory == null) return false;

            float dist = FlatDistance(target.position);
            if (dist > 4.2f)
            {
                hideInspectTimer = Mathf.Max(0f, hideInspectTimer - Time.deltaTime);
                return false;
            }

            TacticEvaluation eval = ObserverDirectorAI.Instance.learningMemory.Evaluate(TacticCategory.HideSpot, targetHideSpotName);
            if (!eval.ShouldInspectHiding) return false;

            // 적응/면역 단계에서 은신처 바로 옆을 수색하면 의심스럽게 바라보다가 결국 끌어낸다
            if (eval.Stage == AdaptationStage.Suspicious)
            {
                // 1단계(의심): 가까이 다가와 노려보며 긴장감만 주고 아직 끌어내지는 않음
                FaceTowards(target.position);
                return false;
            }

            float requiredTime = eval.Stage == AdaptationStage.Immune ? 0.9f : 2.1f;
            FaceTowards(target.position);
            StopMovement();
            hideInspectTimer += Time.deltaTime;

            if (hideInspectTimer >= requiredTime)
            {
                hideInspectTimer = 0f;
                sawHide = true;
                lastKnown = target.position;
                lastSeenAt = Time.time;
                EnterChase(false);
                return true;
            }
            return true;
        }

        void TickDistracted()
        {
            if (Time.time >= gimmickUntil)
            {
                ReturnToPatrol();
                return;
            }

            if (FlatDistance(gimmickFocusPos) <= 1.2f || Time.time >= searchPointDeadline)
            {
                StopMovement();
                FaceTowards(gimmickFocusPos);
                transform.Rotate(0f, Mathf.Sin(Time.time * 2.5f) * 35f * Time.deltaTime, 0f);
                return;
            }

            MoveToward(gimmickFocusPos, investigateSpeed, false);
        }

        void TickRepelled()
        {
            if (Time.time >= gimmickUntil)
            {
                ReturnToPatrol();
                return;
            }

            if (FlatDistance(repelDestination) <= 1.2f)
            {
                StopMovement();
                if (target != null) FaceTowards(target.position);
                return;
            }

            MoveToward(repelDestination, EffectiveChaseSpeed * 0.95f, false);
        }

        void TickPatrol()
        {
            if (Time.time < waitUntil)
            {
                StopMovement();
                transform.Rotate(0f, lookSign * 42f * Time.deltaTime, 0f);
                return;
            }

            if (!hasPatrolTarget)
            {
                PickNextPatrolPoint();
            }

            if (FlatDistance(currentMoveTarget) < 1.1f || Time.time >= searchPointDeadline)
            {
                if (currentPatrolIndex >= 0) patrolMemory.MarkVisited(currentPatrolIndex, Time.time);
                waitUntil = Time.time + Random.Range(0.8f, 2.1f);
                lookSign = Random.value < 0.5f ? -1f : 1f;
                PickNextPatrolPoint();
                StopMovement();
                return;
            }

            MoveToward(currentMoveTarget, patrolSpeed, false);
        }

        void ReturnToPatrol()
        {
            state = MonsterAIState.Patrol;
            waitUntil = Time.time + 0.5f;
            // 수색이 끝난 위치 기준으로 탐색 중심을 갱신해 스폰 지점으로만 되돌아가지 않게 함
            roamCenter = transform.position;
            PickNextPatrolPoint();
        }

        // ------------------------------------------------------------------ Patrol Point Management
        void InitializePatrolPoints()
        {
            patrolPoints.Clear();
            if (patrolWaypoints != null && patrolWaypoints.Length > 0)
            {
                for (int i = 0; i < patrolWaypoints.Length; i++)
                {
                    if (patrolWaypoints[i] != null) patrolPoints.Add(patrolWaypoints[i].position);
                }
            }

            if (patrolPoints.Count == 0)
            {
                // 맵 전역 순찰 거점이 아직 없으면, 현재 위치 주변 넓은 반경에 8방위 탐색 거점 자동 생성
                float radius = useMapWidePatrol ? Mathf.Max(patrolRoamRadius, wanderRadius * 3f) : wanderRadius;
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * Mathf.PI * 0.25f + Random.Range(-0.2f, 0.2f);
                    float r = radius * Random.Range(0.55f, 1.0f);
                    Vector3 p = home + new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                    patrolPoints.Add(ResolveNavigablePoint(p, 6f));
                }
            }

            SyncPatrolMemory();
        }

        void SyncPatrolMemory()
        {
            var pts2D = new List<PatrolMemoryModel.Point2D>(patrolPoints.Count);
            for (int i = 0; i < patrolPoints.Count; i++)
            {
                pts2D.Add(new PatrolMemoryModel.Point2D(patrolPoints[i].x, patrolPoints[i].z));
            }
            patrolMemory.SetPoints(pts2D);
        }

        void PickNextPatrolPoint()
        {
            hasPatrolTarget = true;

            if (patrolPoints.Count == 0)
            {
                InitializePatrolPoints();
            }

            var cur = new PatrolMemoryModel.Point2D(transform.position.x, transform.position.z);
            float avoidWeight = Time.time < reliefAvoidUntil ? 2.2f : 0f;
            var avoid = new PatrolMemoryModel.Point2D(reliefAvoidPos.x, reliefAvoidPos.z);

            int idx = patrolMemory.SelectNextIndex(cur, Time.time, minPatrolHopDistance, avoid, avoidWeight, patrolRng);
            if (idx >= 0 && idx < patrolPoints.Count)
            {
                currentPatrolIndex = idx;
                Vector3 basePoint = patrolPoints[idx];
                // 매번 완전히 똑같은 좌표만 찍지 않도록 약간의 오프셋 추가
                Vector2 jitter = Random.insideUnitCircle * 2.5f;
                currentMoveTarget = ResolveNavigablePoint(basePoint + new Vector3(jitter.x, 0f, jitter.y), 5f);
                searchPointDeadline = Time.time + Mathf.Clamp(FlatDistance(currentMoveTarget) / Mathf.Max(0.5f, patrolSpeed) + 6f, 8f, 26f);
                return;
            }

            // 폴백: 넓은 탐색 반경에서 최소 거리 이상 떨어진 점 선택
            float radius = useMapWidePatrol ? patrolRoamRadius : wanderRadius;
            Vector2 dir = Random.insideUnitCircle;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
            dir.Normalize();
            float dist = Random.Range(Mathf.Min(minPatrolHopDistance, radius * 0.5f), radius);
            currentMoveTarget = ResolveNavigablePoint(roamCenter + new Vector3(dir.x * dist, 0f, dir.y * dist), 6f);
            searchPointDeadline = Time.time + 14f;
        }

        Vector3 PickSearchSubPoint(Vector3 center, float radius)
        {
            for (int attempt = 0; attempt < 5; attempt++)
            {
                Vector2 r = Random.insideUnitCircle * radius;
                Vector3 candidate = KeepOutOfHideSpot(center + new Vector3(r.x, 0f, r.y));
                if (FlatDistance(candidate) >= 2.2f)
                {
                    return ResolveNavigablePoint(candidate, 5f);
                }
            }
            return ResolveNavigablePoint(KeepOutOfHideSpot(center), 5f);
        }

        // ------------------------------------------------------------------ Hidden target: search briefly, then leave
        void ConfigureHiddenSearch()
        {
            float scale = Mathf.Lerp(1f, EffectiveScale, 0.5f);
            hiddenSearch.SearchSeconds = hiddenSearchSeconds;
            hiddenSearch.StandOffDistance = hiddenStandOffDistance * scale;
            hiddenSearch.LeaveDistance = hiddenLeaveDistance;
            hiddenSearch.IgnoreSeconds = hiddenIgnoreSeconds;
        }

        Vector3 KeepOutOfHideSpot(Vector3 point)
        {
            if (!hiddenSearch.Active) return point;
            PatrolMemoryModel.Point2D p = hiddenSearch.KeepOutOfHideSpot(Flat2D(point), Flat2D(transform.position));
            return new Vector3(p.X, point.y, p.Z);
        }

        void LeaveHiddenArea()
        {
            hiddenSearch.Leave(Time.time);
            PatrolMemoryModel.Point2D hide = hiddenSearch.HidePosition;
            reliefAvoidPos = new Vector3(hide.X, transform.position.y, hide.Z);
            reliefAvoidUntil = Time.time + hiddenIgnoreSeconds;
            ReturnToPatrol();
            waitUntil = 0f; // 은신처 앞에서 두리번거리지 않고 바로 떠난다

            // 다음 순찰 지점이 은신처와 가까우면, 은신처 반대편으로 충분히 떨어진 지점으로 바꾼다
            if (!hiddenSearch.IsFarEnough(Flat2D(currentMoveTarget)))
            {
                PatrolMemoryModel.Point2D away = hiddenSearch.LeaveTarget(Flat2D(transform.position));
                currentMoveTarget = ResolveNavigablePoint(new Vector3(away.X, transform.position.y, away.Z), 8f);
                currentPatrolIndex = -1;
                hasPatrolTarget = true;
                searchPointDeadline = Time.time + Mathf.Clamp(FlatDistance(currentMoveTarget) / Mathf.Max(0.5f, patrolSpeed) + 6f, 8f, 40f);
            }
        }

        static PatrolMemoryModel.Point2D Flat2D(Vector3 v)
        {
            return new PatrolMemoryModel.Point2D(v.x, v.z);
        }

        // ------------------------------------------------------------------ Vision & Flashlight Sensing
        bool CanSeeTarget()
        {
            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, toTarget) > viewHalfAngle)
                return false;

            return HasClearLineOfSight();
        }

        bool HasClearLineOfSight()
        {
            Vector3 eye = transform.position + Vector3.up * (1.6f * EffectiveScale);
            // 앉아 있을 때도 감지가 누락되지 않게 가슴(0.85m)과 머리(1.45m) 두 지점을 확인
            float targetChestY = (targetControllerComp != null && targetControllerComp.State == MoveState.Crouch) ? 0.65f : 1.05f;
            if (CheckLosPoint(eye, target.position + Vector3.up * targetChestY)) return true;
            if (CheckLosPoint(eye, target.position + Vector3.up * (targetChestY + 0.45f))) return true;
            return false;
        }

        bool CheckLosPoint(Vector3 eye, Vector3 targetPoint)
        {
            Vector3 diff = targetPoint - eye;
            float dist = diff.magnitude;
            if (dist < 0.05f) return true;

            int mask = sightBlockers;
            int fpLayer = LayerMask.NameToLayer("FirstPerson");
            if (fpLayer >= 0) mask &= ~(1 << fpLayer);

            RaycastHit[] hits = Physics.RaycastAll(eye, diff / dist, dist, mask, QueryTriggerInteraction.Ignore);
            float nearestBlocker = float.MaxValue;
            float targetDist = dist;

            for (int i = 0; i < hits.Length; i++)
            {
                Transform ht = hits[i].transform;
                if (ht == transform || ht.IsChildOf(transform)) continue; // 자기 콜라이더 무시
                if (ht == target || ht.IsChildOf(target))
                {
                    if (hits[i].distance < targetDist) targetDist = hits[i].distance;
                    continue;
                }
                if (hits[i].distance < nearestBlocker) nearestBlocker = hits[i].distance;
            }
            return nearestBlocker >= targetDist - 0.1f;
        }

        bool IsPlayerQuietlyCrouching()
        {
            return targetControllerComp != null && targetControllerComp.State == MoveState.Crouch;
        }

        bool CheckFlashlightSpotted(float distance)
        {
            if (targetFlashlightComp == null || !targetFlashlightComp.IsOn) return false;
            if (distance > detectRange * 1.35f) return false;
            // 플레이어가 괴물 쪽으로 손전등을 비추고 있고 시야가 트여 있으면 인식 거리 확대
            Vector3 toMonster = transform.position + Vector3.up * 1.2f - targetFlashlightComp.transform.position;
            if (Vector3.Angle(targetFlashlightComp.transform.forward, toMonster) < 26f && HasClearLineOfSight())
            {
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ Hybrid Movement (NavMesh + Steering Fallback)
        Vector3 ResolveNavigablePoint(Vector3 desired, float sampleRadius)
        {
            if (navMeshActive)
            {
                NavMeshHit hit;
                if (NavMesh.SamplePosition(desired, out hit, sampleRadius, NavMesh.AllAreas))
                {
                    return hit.position;
                }
            }
            return desired;
        }

        void MoveToward(Vector3 destination, float speed, bool urgent)
        {
            if (navMeshActive)
            {
                navAgent.isStopped = false;
                navAgent.speed = speed;
                navRepathTimer -= Time.deltaTime;
                if (navRepathTimer <= 0f || !navAgent.hasPath)
                {
                    navRepathTimer = urgent ? 0.15f : 0.35f;
                    navAgent.SetDestination(ResolveNavigablePoint(destination, 6f));
                }

                Vector3 vel = navAgent.desiredVelocity;
                vel.y = 0f;
                if (vel.sqrMagnitude > 0.01f)
                {
                    Quaternion look = Quaternion.LookRotation(vel.normalized);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * Time.deltaTime);
                }

                float horizSpeed = new Vector3(navAgent.velocity.x, 0f, navAgent.velocity.z).magnitude;
                UpdateAnimatorLocomotion(horizSpeed);
                UpdateStuckRecovery(speed);
                return;
            }

            // NavMesh가 없는 씬용 폴백: 장애물 회피 스티어링 + 막힘 탈출
            Vector3 desiredDir = DirectionTo(destination);
            if (Time.time < sidestepUntil)
            {
                Vector3 side = Quaternion.Euler(0f, avoidTurnSign * 75f, 0f) * desiredDir;
                desiredDir = side.normalized;
            }
            else
            {
                desiredDir = SteerAroundObstacles(desiredDir);
            }

            MoveWithVelocity(desiredDir * speed);
            UpdateStuckRecovery(speed);
        }

        void StopMovement()
        {
            if (navMeshActive)
            {
                navAgent.isStopped = true;
                navAgent.velocity = Vector3.zero;
            }
            else if (controller != null && controller.enabled)
            {
                verticalSpeed = controller.isGrounded ? -1f : verticalSpeed + gravity * Time.deltaTime;
                controller.Move(Vector3.up * verticalSpeed * Time.deltaTime);
            }
            UpdateAnimatorLocomotion(0f);
        }

        Vector3 SteerAroundObstacles(Vector3 desiredDir)
        {
            if (desiredDir.sqrMagnitude < 0.001f) return Vector3.zero;
            Vector3 origin = transform.position + Vector3.up * (0.95f * EffectiveScale);
            float lookDist = obstacleAvoidDistance * Mathf.Lerp(1f, EffectiveScale, 0.4f);

            if (!IsDirectionBlocked(origin, desiredDir, lookDist))
            {
                return desiredDir;
            }

            float[] testAngles =
            {
                avoidTurnSign * 30f, -avoidTurnSign * 30f,
                avoidTurnSign * 60f, -avoidTurnSign * 60f,
                avoidTurnSign * 95f, -avoidTurnSign * 95f
            };

            for (int i = 0; i < testAngles.Length; i++)
            {
                Vector3 cand = Quaternion.Euler(0f, testAngles[i], 0f) * desiredDir;
                if (!IsDirectionBlocked(origin, cand, lookDist * 0.9f))
                {
                    avoidTurnSign = testAngles[i] >= 0f ? 1f : -1f;
                    return cand.normalized;
                }
            }

            // 사방이 좁을 때는 반대 방향으로 회전
            avoidTurnSign = -avoidTurnSign;
            return (Quaternion.Euler(0f, avoidTurnSign * 120f, 0f) * desiredDir).normalized;
        }

        bool IsDirectionBlocked(Vector3 origin, Vector3 dir, float distance)
        {
            int mask = sightBlockers;
            int fpLayer = LayerMask.NameToLayer("FirstPerson");
            if (fpLayer >= 0) mask &= ~(1 << fpLayer);

            float castRadius = 0.28f * Mathf.Lerp(1f, EffectiveScale, 0.6f);
            RaycastHit[] hits = Physics.SphereCastAll(origin, castRadius, dir, distance, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Transform ht = hits[i].transform;
                if (ht == transform || ht.IsChildOf(transform)) continue;
                if (target != null && (ht == target || ht.IsChildOf(target))) continue;
                if (hits[i].normal.y > 0.65f) continue; // 바닥/완만한 경사는 장애물이 아님
                return true;
            }
            return false;
        }

        void UpdateStuckRecovery(float intendedSpeed)
        {
            if (intendedSpeed < 0.2f)
            {
                stuckCheckTimer = 0f;
                stuckCheckPos = transform.position;
                return;
            }

            stuckCheckTimer += Time.deltaTime;
            if (stuckCheckTimer < 1.25f) return;

            float moved = FlatDistance(stuckCheckPos);
            stuckCheckTimer = 0f;
            stuckCheckPos = transform.position;

            if (moved >= 0.35f) return;

            // 벽/선반에 걸렸을 때 영구 정지하지 않고 즉시 탈출 행동
            avoidTurnSign = -avoidTurnSign;
            if (state == MonsterAIState.Chase)
            {
                sidestepUntil = Time.time + 0.65f;
            }
            else if (state == MonsterAIState.Patrol)
            {
                if (currentPatrolIndex >= 0) patrolMemory.MarkVisited(currentPatrolIndex, Time.time);
                PickNextPatrolPoint();
            }
            else if (IsSearching)
            {
                searchPoint = PickSearchSubPoint(searchCenter, activeSearchRadius);
                searchPointDeadline = Time.time + 6f;
            }
        }

        // ------------------------------------------------------------------ keyboard test
        Vector3 KeyboardTest()
        {
            if (BunnyInput.AttackDown()) { Attack(); return Vector3.zero; }
            if (BunnyInput.ScreamDown()) { Scream(); return Vector3.zero; }

            Vector2 m = BunnyInput.Move();
            Vector3 dir = new Vector3(m.x, 0f, m.y);
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 f = cam.transform.forward; f.y = 0f; f.Normalize();
                Vector3 r = cam.transform.right; r.y = 0f; r.Normalize();
                dir = f * m.y + r * m.x;
            }
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            return dir * (BunnyInput.Run() ? runSpeed : walkSpeed);
        }

        // ------------------------------------------------------------------ helpers
        void PlayLocked(int trigger, float seconds)
        {
            if (anim != null)
            {
                anim.speed = 1f;
                anim.SetTrigger(trigger);
            }
            lockUntil = Time.time + seconds;
        }

        void MoveWithVelocity(Vector3 velocity)
        {
            float speed = new Vector3(velocity.x, 0f, velocity.z).magnitude;
            if (speed > 0.001f)
            {
                Quaternion look = Quaternion.LookRotation(new Vector3(velocity.x, 0f, velocity.z));
                transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * Time.deltaTime);
            }

            Vector3 step = transform.forward * speed;
            if (controller != null && controller.enabled)
            {
                verticalSpeed = controller.isGrounded ? -1f : verticalSpeed + gravity * Time.deltaTime;
                controller.Move((step + Vector3.up * verticalSpeed) * Time.deltaTime);
            }
            else
            {
                transform.position += step * Time.deltaTime;
            }

            UpdateAnimatorLocomotion(speed);
        }

        void UpdateAnimatorLocomotion(float speed)
        {
            if (anim == null) return;
            // 크기가 커지면 한 걸음 보폭도 커지므로 스케일로 나눈 속도를 블렌드 트리에 넣어 발 미끄러짐 방지
            float strideNormalizedSpeed = speed / EffectiveScale;
            anim.SetFloat(SpeedId, strideNormalizedSpeed, 0.12f, Time.deltaTime);
            if (matchAnimatorSpeed && Time.time >= lockUntil && strideNormalizedSpeed > runSpeed * 1.05f && runSpeed > 0.1f)
            {
                anim.speed = Mathf.Clamp(strideNormalizedSpeed / runSpeed, 1f, 1.45f);
            }
            else
            {
                anim.speed = 1f;
            }
        }

        void FaceTowards(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), turnSpeed * Time.deltaTime);
        }

        Vector3 DirectionTo(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            return d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.zero;
        }

        float FlatDistance(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, detectRange);
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, EffectiveAttackRange);

            if (Application.isPlaying)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(transform.position + Vector3.up, currentMoveTarget + Vector3.up);
                if (IsSearching)
                {
                    Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
                    Gizmos.DrawWireSphere(searchCenter, activeSearchRadius);
                }
            }
        }
    }
}
