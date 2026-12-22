using System.Collections.Generic;
using OutOfService.AI;
using UnityEngine;
using UnityEngine.AI;

namespace OutOfService
{
    // 마트의 마네킹 괴물 AI (개선 버전):
    // - 기존 문제(제자리 앞뒤 8m 반복 순찰 + 7m를 조금만 벗어나면 즉시 돌아가는 오류 + 느린 추격 속도 2.1m/s)를 해결
    // - 관찰자 AI(ObserverDirectorAI), 소음 버스(NoiseEvents), 적응형 기믹 학습(MonsterLearningMemory)과 연동
    // - NavMesh가 있으면 NavMeshAgent로 이동하고, 없으면 장애물 회피 스티어링으로 이동
    public class MarketThreat : MonoBehaviour, IObserverControlledMonster
    {
        public enum ThreatState { Patrol, InvestigateHint, InvestigateNoise, Chase, Search, Distracted, CounterSearch, Repelled }

        [Header("크기 설정")]
        [Tooltip("괴물 크기 배율 (기본 1.6배). 마트 천장 통과 안전 범위이며 인스펙터에서 조정 가능")]
        [Range(0.5f, 3.0f)] public float monsterScale = 1.6f;
        [Tooltip("시작 시 transform.localScale에 monsterScale 자동 적용")]
        public bool applyScaleOnAwake = true;

        [Header("감지 및 추격 (기존 7m 즉시 포기 오류 개선)")]
        [Tooltip("시야 인식 거리(m)")] public float detectRange = 13f;
        [Tooltip("추격 포기 판정 거리(m) — 인식 거리보다 충분히 커야 쫓다가 돌아가지 않음")] public float loseRange = 26f;
        [Tooltip("시야가 끊겨도 마지막 목격 지점까지 추격을 유지하는 시간(초)")] public float chaseLoseSightSeconds = 5.5f;
        [Tooltip("추격 속도(m/s) — 플레이어 걷기(2.2)보다 빠르고 달리기(5.5)를 압박")] public float chaseSpeed = 3.7f;
        [Tooltip("조사/수색 이동 속도(m/s)")] public float investigateSpeed = 2.2f;
        [Tooltip("순찰 이동 속도(m/s)")] public float patrolSpeed = 1.5f;
        [Tooltip("시야 반각(도)")] [Range(20f, 180f)] public float viewHalfAngle = 80f;
        [Tooltip("같은 층으로 판정할 높이 차(m)")] public float floorTolerance = 2.4f;
        [Tooltip("근접 기척 감지 거리(m)")] public float closeDetectRange = 3.2f;
        [Tooltip("앉아 있어도 이 거리(m) 이내로 몸이 닿을 듯 붙으면 무조건 후방 감지")] public float rearContactDetectRange = 1.5f;

        [Header("수색 및 순찰")]
        [Tooltip("플레이어를 놓친 뒤 근처를 뒤지는 시간(초)")] public float searchSeconds = 10f;
        [Tooltip("뒤지는 범위(m)")] public float searchRadius = 6f;
        [Tooltip("이 거리 안에서 숨는 동작을 직접 보면 들킴")] public float catchHideDistance = 4.5f;
        [Tooltip("자체 순찰 반경(m)")] public float patrolRoamRadius = 18f;

        [Header("숨으면 잠깐 뒤지다가 떠난다")]
        // 들키지 않고 숨었을 때 놓친 자리 주변을 뒤지는 시간(초). 코드 값만 씀 (씬·프리팹에 저장된 예전 값으로 덮이지 않게)
        [System.NonSerialized] public float hiddenSearchSeconds = 5f;
        [Tooltip("수색 중에도 은신처에서 이 거리(m) 안에는 서 있지 않는다")] public float hiddenStandOffDistance = 3f;
        [Tooltip("떠날 때 은신처에서 최소 이만큼(m) 멀어진다")] public float hiddenLeaveDistance = 14f;
        [Tooltip("떠난 뒤 이 시간(초) 동안 그 은신처 근처의 힌트·소음을 무시한다")] public float hiddenIgnoreSeconds = 30f;

        ThreatState state = ThreatState.Patrol;
        Vector3 start;
        float nextHit;
        PlayerHiding hiding;
        PlayerController playerController;
        NavMeshAgent navAgent;
        bool navMeshActive;

        readonly PatrolMemoryModel patrolMemory = new PatrolMemoryModel();
        readonly HiddenSearchModel hiddenSearch = new HiddenSearchModel();
        bool playerHiddenNow;
        readonly List<Vector3> patrolPoints = new List<Vector3>();
        readonly System.Random patrolRng = new System.Random();
        Vector3 currentPatrolTarget;
        int currentPatrolIndex = -1;
        Vector3 reliefAvoidPos;
        float reliefAvoidUntil = -99f;

        [Tooltip("켜면 숨은 플레이어는 절대 들키지 않고 공격도 받지 않는다 (눈앞에서 숨어도, 은신처 학습 검사도 없음)")] public bool hidingAlwaysWorks = true;
        bool wasHidden, sawHide;
        Vector3 lastKnown, searchCenter, searchPoint, repelTarget;
        float lastSeenAt = -99f, searchUntil, nextSearchPoint, waitUntil, gimmickUntil = -99f;
        float activeSearchRadius;
        float hintUrgency = 1f;
        float avoidTurnSign = 1f;
        float stuckTimer;
        Vector3 stuckPos;
        float hideInspectTimer;

        public bool IsSearching
        {
            get
            {
                return state == ThreatState.Search
                    || state == ThreatState.InvestigateHint
                    || state == ThreatState.InvestigateNoise
                    || state == ThreatState.CounterSearch;
            }
        }
        public bool IsChasing { get { return state == ThreatState.Chase; } }
        internal event System.Action Attacked;

        // IObserverControlledMonster
        public Transform MonsterTransform { get { return transform; } }
        public string MonsterName { get { return gameObject.name; } }
        public string CurrentStateName { get { return state.ToString(); } }
        public string NavigationModeName { get { return navMeshActive ? "NavMesh" : "Steering"; } }
        public bool IsActiveAndReady { get { return isActiveAndEnabled && gameObject.activeInHierarchy; } }

        float EffectiveScale { get { return Mathf.Max(0.5f, applyScaleOnAwake ? monsterScale : transform.lossyScale.y); } }
        float EffectiveHitRange { get { return 1.75f * Mathf.Lerp(1f, EffectiveScale, 0.55f); } }
        float EffectiveRearContactRange { get { return rearContactDetectRange * Mathf.Lerp(1f, EffectiveScale, 0.45f); } }

        void Awake()
        {
            if (applyScaleOnAwake && Mathf.Abs(monsterScale - 1f) > 0.001f)
            {
                transform.localScale = transform.localScale * monsterScale;
            }

            start = transform.position;
            stuckPos = start;
            activeSearchRadius = searchRadius;
            navAgent = GetComponent<NavMeshAgent>();
            if (navAgent != null)
            {
                navAgent.updateRotation = false;
                navAgent.height = 2.0f * EffectiveScale;
                navAgent.radius = Mathf.Clamp(0.38f * EffectiveScale, 0.35f, 0.72f);
            }

            int monsterLayer = LayerMask.NameToLayer("Monster");
            if (monsterLayer >= 0) gameObject.layer = monsterLayer;

            BuildDefaultPatrolPoints();
            PickNextPatrolPoint();
        }

        void OnEnable()
        {
            NoiseEvents.OnNoise += HandleNoise;
            if (ObserverDirectorAI.Instance != null) ObserverDirectorAI.Instance.RegisterMonster(this);
        }

        void Start()
        {
            if (ObserverDirectorAI.Instance != null) ObserverDirectorAI.Instance.RegisterMonster(this);
        }

        void OnDisable()
        {
            NoiseEvents.OnNoise -= HandleNoise;
            if (ObserverDirectorAI.Instance != null) ObserverDirectorAI.Instance.UnregisterMonster(this);
        }

        public void SetPatrolAnchors(IReadOnlyList<Vector3> anchors)
        {
            if (anchors == null || anchors.Count == 0) return;
            var sameFloor = new List<Vector3>();
            for (int i = 0; i < anchors.Count; i++)
            {
                if (navMeshActive || Mathf.Abs(anchors[i].y - start.y) <= floorTolerance)
                {
                    sameFloor.Add(anchors[i]);
                }
            }
            if (sameFloor.Count < 2) return;
            patrolPoints.Clear();
            patrolPoints.AddRange(sameFloor);
            SyncPatrolMemory();
        }

        public void ReceiveDirectorHint(DirectorHint hint)
        {
            if (state == ThreatState.Chase || state == ThreatState.Repelled) return;
            if (hiddenSearch.ShouldIgnoreStimulus(Flat2D(hint.ApproxPosition), hint.SearchRadius, Time.time, playerHiddenNow)) return;
            if (!navMeshActive && Mathf.Abs(hint.ApproxPosition.y - transform.position.y) > floorTolerance + 1f) return;

            state = ThreatState.InvestigateHint;
            hintUrgency = hint.Urgency;
            searchCenter = new Vector3(hint.ApproxPosition.x, transform.position.y, hint.ApproxPosition.z);
            searchPoint = searchCenter;
            activeSearchRadius = Mathf.Clamp(hint.SearchRadius, 5f, 16f);
            searchUntil = Time.time + Mathf.Max(searchSeconds, 11f);
            nextSearchPoint = Time.time + 9f;
            waitUntil = 0f;
        }

        public void ApplyGimmickStimulus(GimmickStimulus stimulus, TacticEvaluation evaluation)
        {
            if (stimulus.IsRepel)
            {
                if (evaluation.ShouldIgnore) return;
                Vector3 away = transform.position - stimulus.Position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = -transform.forward;
                away.Normalize();
                repelTarget = transform.position + away * Mathf.Lerp(5f, 14f, evaluation.Effectiveness);
                gimmickUntil = Time.time + Mathf.Max(1.2f, stimulus.BaseDuration * evaluation.Effectiveness);
                state = ThreatState.Repelled;
                return;
            }

            if (state == ThreatState.Chase && evaluation.Stage >= AdaptationStage.Suspicious) return;

            if (evaluation.ShouldIgnore || evaluation.ShouldCounterSearch)
            {
                if (evaluation.ShouldCounterSearch && stimulus.HasInstigatorPosition)
                {
                    state = ThreatState.CounterSearch;
                    searchCenter = new Vector3(stimulus.InstigatorPosition.x, transform.position.y, stimulus.InstigatorPosition.z);
                    searchPoint = searchCenter;
                    activeSearchRadius = 6f;
                    searchUntil = Time.time + 9f;
                    nextSearchPoint = Time.time + 7f;
                }
                return;
            }

            state = ThreatState.Distracted;
            searchCenter = new Vector3(stimulus.Position.x, transform.position.y, stimulus.Position.z);
            searchPoint = searchCenter;
            gimmickUntil = Time.time + Mathf.Max(1.8f, stimulus.BaseDuration * evaluation.Effectiveness);
        }

        public void DirectPatrolAwayFrom(Vector3 avoidPosition, float minDistance)
        {
            reliefAvoidPos = avoidPosition;
            reliefAvoidUntil = Time.time + 16f;
            if (state == ThreatState.Patrol) PickNextPatrolPoint();
        }

        void HandleNoise(Vector3 pos, float radius, GameObject source)
        {
            if (source == gameObject) return;
            if (!navMeshActive && Mathf.Abs(pos.y - transform.position.y) > floorTolerance) return;
            if (FlatDistance(pos) > radius * 1.15f) return;

            if (state == ThreatState.Chase)
            {
                if (MarketPlayer.Instance != null && source == MarketPlayer.Instance.gameObject)
                {
                    lastKnown = new Vector3(pos.x, transform.position.y, pos.z);
                    lastSeenAt = Time.time;
                }
                return;
            }
            if (state == ThreatState.Repelled) return;
            if (hiddenSearch.ShouldIgnoreStimulus(Flat2D(pos), radius * 0.5f, Time.time, playerHiddenNow)) return;

            state = ThreatState.InvestigateNoise;
            searchCenter = new Vector3(pos.x, transform.position.y, pos.z);
            searchPoint = searchCenter;
            activeSearchRadius = Mathf.Clamp(radius * 0.6f, 4f, 9f);
            searchUntil = Time.time + searchSeconds;
            nextSearchPoint = Time.time + 7f;
        }

        void Update()
        {
            MarketPlayer player = MarketPlayer.Instance;
            if (MarketSettings.IsOpen || player == null || MarketGame.Instance == null || MarketGame.Instance.finished || MarketGame.Instance.failed) return;
            if (ObserverDirectorAI.Instance != null) ObserverDirectorAI.Instance.RegisterMonster(this);
            if (hiding == null) hiding = player.GetComponent<PlayerHiding>();
            if (playerController == null) playerController = player.GetComponent<PlayerController>();

            navMeshActive = navAgent != null && navAgent.isActiveAndEnabled && navAgent.isOnNavMesh;
            bool hidden = hiding != null && hiding.IsHidden;
            playerHiddenNow = hidden;

            Vector3 flatTarget = new Vector3(player.transform.position.x, transform.position.y, player.transform.position.z);
            float distance = FlatDistance(flatTarget);
            bool sameFloor = navMeshActive || Mathf.Abs(player.transform.position.y - transform.position.y) < floorTolerance;

            if (hidden && !wasHidden)
            {
                var entry = hiding.EntryEyePosition;
                sawHide = !hidingAlwaysWorks && state == ThreatState.Chase && sameFloor && FlatDistance(entry) < catchHideDistance &&
                    WithinView(entry) && (HasLos(player.transform, entry) || HasLos(player.transform, entry - Vector3.up * .42f));
                if (state == ThreatState.Chase && !sawHide)
                {
                    hiddenSearch.SearchSeconds = hiddenSearchSeconds;
                    hiddenSearch.StandOffDistance = hiddenStandOffDistance * Mathf.Lerp(1f, EffectiveScale, 0.5f);
                    hiddenSearch.LeaveDistance = hiddenLeaveDistance;
                    hiddenSearch.IgnoreSeconds = hiddenIgnoreSeconds;
                    hiddenSearch.Begin(Flat2D(player.transform.position), Time.time);
                    BeginSearch(lastKnown);
                    searchUntil = Time.time + hiddenSearchSeconds;
                    searchPoint = KeepOutOfHideSpot(searchPoint);
                }
            }
            if (!hidden)
            {
                hiddenSearch.Cancel();
                sawHide = false;
                hideInspectTimer = 0f;
            }
            wasHidden = hidden;
            bool concealed = hidden && !sawHide;

            bool crouched = playerController != null && playerController.State == MoveState.Crouch;
            bool canSee = sameFloor && !concealed && distance <= detectRange && CanSee(player.transform);
            bool touchAlert = sameFloor && !concealed && distance <= EffectiveRearContactRange && HasLos(player.transform);
            bool closeAlert = sameFloor && !concealed && !crouched && distance <= closeDetectRange && HasLos(player.transform);

            if (state != ThreatState.Repelled && (canSee || touchAlert || closeAlert))
            {
                state = ThreatState.Chase;
                lastKnown = flatTarget;
                lastSeenAt = Time.time;
            }
            else if (state == ThreatState.Chase && !concealed && sameFloor && (canSee || sawHide || touchAlert))
            {
                lastKnown = flatTarget;
                lastSeenAt = Time.time;
            }

            switch (state)
            {
                case ThreatState.Chase:
                    TickChase(player, flatTarget, distance, hidden, concealed, canSee, sameFloor);
                    break;
                case ThreatState.Search:
                case ThreatState.InvestigateHint:
                case ThreatState.InvestigateNoise:
                case ThreatState.CounterSearch:
                    TickSearch(player, hidden);
                    break;
                case ThreatState.Distracted:
                    if (Time.time >= gimmickUntil) state = ThreatState.Patrol;
                    else if (FlatDistance(searchPoint) > 1.0f) MoveToward(searchPoint, investigateSpeed);
                    break;
                case ThreatState.Repelled:
                    if (Time.time >= gimmickUntil) state = ThreatState.Patrol;
                    else if (FlatDistance(repelTarget) > 1.0f) MoveToward(repelTarget, chaseSpeed * 0.9f);
                    break;
                default:
                    TickPatrol();
                    break;
            }
        }

        void TickChase(MarketPlayer player, Vector3 flatTarget, float distance, bool hidden, bool concealed, bool canSee, bool sameFloor)
        {
            if (!sameFloor)
            {
                BeginSearch(lastKnown);
                return;
            }

            float heightDifference = Mathf.Abs(player.transform.position.y - transform.position.y);
            if (!concealed && heightDifference <= floorTolerance && distance < EffectiveHitRange && Time.time >= nextHit &&
                (canSee || HasLos(player.transform)))
            {
                nextHit = Time.time + 2f;
                if (hidden && hiding != null) hiding.Exit();
                Attacked?.Invoke();
                player.TakeDamage(18f, transform);
                MarketGame.Instance.Show("무언가가 바로 뒤에 있다!", 2f);
                return;
            }

            if (!concealed && (canSee || sawHide))
            {
                MoveToward(flatTarget, chaseSpeed);
                return;
            }

            // 시야가 끊겨도 마지막 목격 지점까지 추격한 뒤 수색으로 전환 (기존 7m 즉시 포기 해결)
            float sinceSeen = Time.time - lastSeenAt;
            bool reachedLast = FlatDistance(lastKnown) < 1.1f;
            if (reachedLast || (sinceSeen >= chaseLoseSightSeconds && distance > loseRange) || sinceSeen >= chaseLoseSightSeconds * 1.4f)
            {
                BeginSearch(lastKnown);
                return;
            }

            MoveToward(lastKnown, chaseSpeed);
        }

        void BeginSearch(Vector3 center)
        {
            state = ThreatState.Search;
            searchCenter = new Vector3(center.x, transform.position.y, center.z);
            searchPoint = searchCenter;
            activeSearchRadius = searchRadius;
            searchUntil = Time.time + searchSeconds;
            nextSearchPoint = Time.time + 5f;
            waitUntil = 0f;
            hideInspectTimer = 0f;
        }

        void TickSearch(MarketPlayer player, bool hidden)
        {
            // 은신처 학습 검사
            if (!hidingAlwaysWorks && hidden && !sawHide && hiding != null && hiding.CurrentSpot != null && ObserverDirectorAI.Instance != null && ObserverDirectorAI.Instance.learningMemory != null)
            {
                if (FlatDistance(player.transform.position) <= 4.0f)
                {
                    string spotKey = string.IsNullOrWhiteSpace(hiding.CurrentSpot.spotName) ? hiding.CurrentSpot.name : hiding.CurrentSpot.spotName;
                    TacticEvaluation ev = ObserverDirectorAI.Instance.learningMemory.Evaluate(TacticCategory.HideSpot, spotKey);
                    if (ev.Stage >= AdaptationStage.Adapted)
                    {
                        FaceTowards(player.transform.position);
                        hideInspectTimer += Time.deltaTime;
                        float need = ev.Stage == AdaptationStage.Immune ? 1.0f : 2.2f;
                        if (hideInspectTimer >= need)
                        {
                            sawHide = true;
                            state = ThreatState.Chase;
                            lastKnown = new Vector3(player.transform.position.x, transform.position.y, player.transform.position.z);
                            lastSeenAt = Time.time;
                            return;
                        }
                        return;
                    }
                }
            }

            if (Time.time >= searchUntil)
            {
                bool leave = hiddenSearch.ShouldLeave(Time.time, hidden);
                if (leave)
                {
                    // 숨은 플레이어를 두고 떠난다: 은신처 반대편을 순찰하고, 한동안 그 근처 힌트·소음을 무시한다
                    hiddenSearch.Leave(Time.time);
                    reliefAvoidPos = new Vector3(hiddenSearch.HidePosition.X, transform.position.y, hiddenSearch.HidePosition.Z);
                    reliefAvoidUntil = Time.time + hiddenIgnoreSeconds;
                }
                state = ThreatState.Patrol;
                PickNextPatrolPoint();
                if (leave && !hiddenSearch.IsFarEnough(Flat2D(currentPatrolTarget)))
                {
                    PatrolMemoryModel.Point2D away = hiddenSearch.LeaveTarget(Flat2D(transform.position));
                    currentPatrolTarget = new Vector3(away.X, transform.position.y, away.Z);
                    currentPatrolIndex = -1;
                    nextSearchPoint = Time.time + 20f;
                }
                return;
            }

            if (Time.time < waitUntil)
            {
                transform.Rotate(0f, 65f * Time.deltaTime, 0f);
                return;
            }

            if (FlatDistance(searchPoint) < 0.7f || Time.time >= nextSearchPoint)
            {
                waitUntil = Time.time + Random.Range(0.8f, 1.6f);
                Vector2 r = Random.insideUnitCircle * activeSearchRadius;
                searchPoint = KeepOutOfHideSpot(searchCenter + new Vector3(r.x, 0f, r.y));
                nextSearchPoint = waitUntil + 4.5f;
                return;
            }

            // 관찰자의 목줄 힌트처럼 긴급도가 낮은 힌트는 순찰 걸음으로 천천히 다가온다
            float speed = state == ThreatState.InvestigateHint
                ? Mathf.Lerp(patrolSpeed, investigateSpeed, Mathf.InverseLerp(0.15f, 0.6f, hintUrgency))
                : investigateSpeed;
            MoveToward(searchPoint, speed);
        }

        Vector3 KeepOutOfHideSpot(Vector3 point)
        {
            if (!hiddenSearch.Active) return point;
            PatrolMemoryModel.Point2D p = hiddenSearch.KeepOutOfHideSpot(Flat2D(point), Flat2D(transform.position));
            return new Vector3(p.X, point.y, p.Z);
        }

        static PatrolMemoryModel.Point2D Flat2D(Vector3 v)
        {
            return new PatrolMemoryModel.Point2D(v.x, v.z);
        }

        void TickPatrol()
        {
            if (Time.time < waitUntil) return;
            if (FlatDistance(currentPatrolTarget) < 1.0f || Time.time >= nextSearchPoint)
            {
                if (currentPatrolIndex >= 0) patrolMemory.MarkVisited(currentPatrolIndex, Time.time);
                waitUntil = Time.time + Random.Range(0.8f, 1.8f);
                PickNextPatrolPoint();
                return;
            }
            MoveToward(currentPatrolTarget, patrolSpeed);
        }

        void BuildDefaultPatrolPoints()
        {
            patrolPoints.Clear();
            for (int i = 0; i < 6; i++)
            {
                float ang = i * (Mathf.PI * 2f / 6f);
                patrolPoints.Add(start + new Vector3(Mathf.Cos(ang) * patrolRoamRadius * 0.75f, 0f, Mathf.Sin(ang) * patrolRoamRadius * 0.75f));
            }
            SyncPatrolMemory();
        }

        void SyncPatrolMemory()
        {
            var pts = new List<PatrolMemoryModel.Point2D>(patrolPoints.Count);
            for (int i = 0; i < patrolPoints.Count; i++)
                pts.Add(new PatrolMemoryModel.Point2D(patrolPoints[i].x, patrolPoints[i].z));
            patrolMemory.SetPoints(pts);
        }

        void PickNextPatrolPoint()
        {
            var cur = new PatrolMemoryModel.Point2D(transform.position.x, transform.position.z);
            float avoidW = Time.time < reliefAvoidUntil ? 2.0f : 0f;
            var avoid = new PatrolMemoryModel.Point2D(reliefAvoidPos.x, reliefAvoidPos.z);
            int idx = patrolMemory.SelectNextIndex(cur, Time.time, 7f, avoid, avoidW, patrolRng);
            if (idx >= 0 && idx < patrolPoints.Count)
            {
                currentPatrolIndex = idx;
                Vector3 p = patrolPoints[idx];
                currentPatrolTarget = new Vector3(p.x, transform.position.y, p.z);
            }
            else
            {
                currentPatrolTarget = start;
            }
            nextSearchPoint = Time.time + 14f;
        }

        bool CanSee(Transform target) => WithinView(target.position) && HasLos(target);

        bool WithinView(Vector3 position)
        {
            Vector3 to = position - transform.position;
            to.y = 0f;
            return to.sqrMagnitude <= 0.01f || Vector3.Angle(transform.forward, to) <= viewHalfAngle;
        }

        bool HasLos(Transform target)
        {
            var point = hiding != null && hiding.CurrentSpot is { crouchBehindCover: true } && playerController != null
                ? playerController.StableEyePosition
                : target.position + Vector3.up;
            return HasLos(target, point);
        }

        bool HasLos(Transform target, Vector3 dst)
        {
            Vector3 eye = transform.position + Vector3.up * (1.55f * EffectiveScale);
            Vector3 diff = dst - eye;
            float dist = diff.magnitude;
            if (dist < 0.05f) return true;
            RaycastHit[] hits = Physics.RaycastAll(eye, diff / dist, dist, ~0, QueryTriggerInteraction.Ignore);
            float blocker = float.MaxValue;
            float targetDist = dist;
            for (int i = 0; i < hits.Length; i++)
            {
                Transform ht = hits[i].transform;
                if (ht == transform || ht.IsChildOf(transform)) continue;
                if (ht == target || ht.IsChildOf(target)) { if (hits[i].distance < targetDist) targetDist = hits[i].distance; continue; }
                if (hits[i].distance < blocker) blocker = hits[i].distance;
            }
            return blocker >= targetDist - 0.1f;
        }

        // Only the room host advances a shared pursuer. Clients replay its pose.
        internal void RoomStep(Vector3 destination, bool chasing, bool simulate)
        {
            state = chasing ? ThreatState.Chase : ThreatState.Patrol;
            if (simulate) MoveToward(destination, chasing ? chaseSpeed : patrolSpeed);
        }

        void MoveToward(Vector3 destination, float speed)
        {
            if (navMeshActive)
            {
                navAgent.isStopped = false;
                navAgent.speed = speed;
                NavMeshHit hit;
                if (NavMesh.SamplePosition(destination, out hit, 5f, NavMesh.AllAreas))
                    navAgent.SetDestination(hit.position);
                Vector3 v = navAgent.desiredVelocity;
                v.y = 0f;
                if (v.sqrMagnitude > 0.01f) FaceTowards(transform.position + v);
                return;
            }

            Vector3 dir = destination - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            dir.Normalize();

            // 간단한 전방 장애물 회피 (선반 관통/끼임 방지)
            Vector3 origin = transform.position + Vector3.up * (0.9f * EffectiveScale);
            float avoidDist = 1.6f * Mathf.Lerp(1f, EffectiveScale, 0.4f);
            if (IsBlocked(origin, dir, avoidDist))
            {
                float[] angles = { avoidTurnSign * 35f, -avoidTurnSign * 35f, avoidTurnSign * 75f, -avoidTurnSign * 75f };
                Vector3 clearDirection = Vector3.zero;
                for (int i = 0; i < angles.Length; i++)
                {
                    Vector3 cand = Quaternion.Euler(0f, angles[i], 0f) * dir;
                    if (!IsBlocked(origin, cand, avoidDist * 0.88f))
                    {
                        avoidTurnSign = angles[i] >= 0f ? 1f : -1f;
                        clearDirection = cand;
                        break;
                    }
                }
                dir = clearDirection;
            }

            if (dir.sqrMagnitude > 0f)
            {
                transform.position += dir * speed * Time.deltaTime;
                FaceTowards(transform.position + dir);
            }

            stuckTimer += Time.deltaTime;
            if (stuckTimer >= 1.4f)
            {
                if (FlatDistance(stuckPos) < 0.35f)
                {
                    avoidTurnSign = -avoidTurnSign;
                    if (state == ThreatState.Patrol) PickNextPatrolPoint();
                }
                stuckTimer = 0f;
                stuckPos = transform.position;
            }
        }

        bool IsBlocked(Vector3 origin, Vector3 dir, float dist)
        {
            RaycastHit[] hits = Physics.SphereCastAll(origin, 0.3f, dir, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Transform ht = hits[i].transform;
                if (ht == transform || ht.IsChildOf(transform)) continue;
                if (MarketPlayer.Instance != null && (ht == MarketPlayer.Instance.transform || ht.IsChildOf(MarketPlayer.Instance.transform))) continue;
                if (hits[i].normal.y > 0.65f) continue;
                return true;
            }
            return false;
        }

        void FaceTowards(Vector3 worldPos)
        {
            Vector3 d = worldPos - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 260f * Time.deltaTime);
        }

        float FlatDistance(Vector3 p)
        {
            Vector3 d = p - transform.position;
            d.y = 0f;
            return d.magnitude;
        }
    }
}
