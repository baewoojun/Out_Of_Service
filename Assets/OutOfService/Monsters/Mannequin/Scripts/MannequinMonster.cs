using UnityEngine;
using UnityEngine.AI;

namespace OutOfService
{
    // 마네킹 괴물: 플레이어가 보고 있는 동안은 진열 마네킹처럼 굳어 있고, 시선이 떨어지면 빠르게 달려온다.
    //   - 보는 순간: 그 프레임에 이동 · 회전 · 애니메이션이 모두 멈춘다 (달리던 자세 그대로).
    //   - 안 보는 동안: resumeDelay 뒤에 다시 달린다. attackRange 안까지 오면 잡는다 (즉사 → 잡힘 컷신).
    //   - 플레이어가 안 들키고 숨으면: 마지막으로 본 자리 근처를 (안 볼 때만) 옮겨 다니다가 제자리로 돌아가 다시 진열 자세.
    //   - alive 를 끄면 절대 움직이지 않는 진짜 마네킹 (여러 개 세워 두고 일부만 살아 있게 하는 용도).
    // "보고 있다" = 몸의 점(머리 · 몸통 · 손 · 발 …) 중 하나라도 화면 안에 있고, 카메라에서 그 점까지 가리는 것이 없다.
    // 이동은 NavMesh 가 구워져 있으면 NavMeshAgent, 없으면 CharacterController + 장애물 회피 (팀 괴물 AI 와 같은 방식).
    // 플레이어의 시점 회전(Update) 뒤에 판정하도록 실행 순서를 늦춘다 → 같은 프레임의 카메라로 멈춘다.
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public sealed class MannequinMonster : MonoBehaviour, ICaughtCutsceneActor
    {
        public enum State { Dormant, Hunting, Searching, Returning, Caught }
        public enum DisplayPose { Random, Standing, HandOnHip, Beckoning, HeadTwisted }

        [Header("기본")]
        [Tooltip("끄면 절대 움직이지 않는 진열 마네킹 (살아 있는 것과 겉모습이 같다)")] public bool alive = true;
        [Tooltip("서 있는 자세. Random = 시작할 때 하나 고름")] public DisplayPose pose = DisplayPose.Random;
        public Animator animator;
        [Tooltip("비워 두면 MarketPlayer 를 쓴다")] public Transform target;
        [Tooltip("비워 두면 플레이어 카메라 (MarketPlayer.viewCamera → Camera.main)")] public Camera observer;

        [Header("시선 판정 (보고 있으면 멈춘다)")]
        [Tooltip("이 거리보다 멀면 화면에 있어도 본 것으로 치지 않는다 (m)")] public float observeDistance = 45f;
        [Tooltip("화면 가장자리 바깥 여유 (0.05 = 화면의 5%). 화면에 들어오기 직전에 이미 멈춰 있게 한다")]
        [Range(0f, 0.2f)] public float viewportMargin = 0.05f;
        [Tooltip("시선이 떨어진 뒤 다시 움직이기까지 (초). 잠깐 곁눈질한 정도로는 안 움직인다")] public float resumeDelay = 0.12f;
        [Tooltip("시선을 가리는 레이어 (유리처럼 비쳐 보이는 것은 빼 준다)")] public LayerMask sightBlockers = ~0;
        [Tooltip("시선 판정에 쓰는 몸의 점. 비워 두면 뼈에서 자동으로 찾는다")] public Transform[] sightPoints;

        [Header("깨어남 · 추격")]
        [Tooltip("켜면 플레이어 화면에 한 번이라도 들어오는 순간 깨어난다 (거리와 상관없이 observeDistance 안이면). 끄면 wakeRange 안으로 다가와야 깨어난다")]
        public bool wakeOnSight = true;
        [Tooltip("켜면 한 번 깨어난 뒤에는 벽 뒤로 가도 플레이어 위치를 알고 계속 쫓아온다 (숨으면 놓친다). 보고 있지 않은 동안에는 언제나 움직인다")]
        public bool relentless = true;
        [Tooltip("wakeOnSight 가 꺼져 있을 때: 플레이어가 이 거리 안에 들어오고 사이에 벽이 없으면 깨어난다 (m)")] public float wakeRange = 10f;
        [Tooltip("깨어난 뒤 첫걸음을 떼기까지 (초)")] public float wakeDelay = 0.6f;
        [Tooltip("추격 속도 (m/s). 플레이어 달리기는 5.5")] public float chaseSpeed = 6.5f;
        [Tooltip("가속 (m/s²). 클수록 시선이 떨어지자마자 튀어나온다")] public float acceleration = 34f;
        [Tooltip("회전 속도 (도/초)")] public float turnSpeed = 900f;
        [Tooltip("이 거리 안에서 안 보고 있으면 잡힌다 (m)")] public float attackRange = 1.25f;
        [Tooltip("같은 층으로 치는 높이 차 (m)")] public float floorTolerance = 2.4f;
        [Tooltip("벽 뒤로 사라져도 이 시간 동안은 계속 쫓는다 (초)")] public float loseSightSeconds = 6f;
        [Tooltip("벽 너머라도 이 거리 안이면 기척으로 안다 (m)")] public float senseRange = 5f;
        [Tooltip("이보다 멀어지면 포기 (m)")] public float giveUpDistance = 90f;

        [Header("놓쳤을 때")]
        [Tooltip("켜면 다른 마트 괴물과 동일하게 은신에 성공하면 수색 후 돌아간다")]
        public bool hidingAlwaysWorks = true;
        [Tooltip("숨는 것을 이 거리 안에서 봤으면 끌어낸다 (m)")] public float catchHideDistance = 3.5f;
        [Tooltip("마지막으로 본 자리 근처를 옮겨 다니는 시간 (초)")] public float searchSeconds = 10f;
        // 플레이어가 안 들키고 숨었을 때 찾는 시간 (초). 끝나면 제자리로 돌아간다. 코드 값만 씀
        [System.NonSerialized] public float hiddenSearchSeconds = 5f;
        [Tooltip("옮겨 다니는 반경 (m)")] public float searchRadius = 4.5f;
        [Tooltip("제자리로 돌아가는 속도 (m/s)")] public float returnSpeed = 3.4f;
        [Tooltip("돌아간 뒤 다시 깨어날 수 있기까지 (초)")] public float rewakeDelay = 5f;

        [Header("소리")]
        [Tooltip("달릴 때 플라스틱 발이 바닥을 치는 소리 (코드로 합성)")] public bool footsteps = true;
        [Range(0f, 1f)] public float footstepVolume = 1f;
        [Tooltip("소리가 들리는 최대 거리 (m)")] public float soundDistance = 45f;
        [Tooltip("움직이기 시작할 때·굳을 때 나는 관절 꺾이는 소리")] public bool jointSounds = true;
        [Tooltip("이만큼 움직일 때마다 한 번 (m)")] public float stepLength = 1.6f;

        // 달리기 클립의 제자리 보폭 속도 (m/s, 16프레임에 약 3.4m)
        const float NativeRunSpeed = 6.4f;

        static readonly int RunState = Animator.StringToHash("Run");
        static readonly int[] PoseStates =
        {
            Animator.StringToHash("Idle"), Animator.StringToHash("Idle2"),
            Animator.StringToHash("Idle3"), Animator.StringToHash("Wrong")
        };

        public State CurrentState { get { return state; } }
        /// <summary>지금 플레이어가 보고 있는가 (보고 있으면 굳어 있다).</summary>
        public bool IsObserved { get { return observed; } }
        /// <summary>추격 중 (추격 BGM · 조우 효과음 판정용).</summary>
        public bool IsChasing { get { return state == State.Hunting; } }

        State state = State.Dormant;
        CharacterController body;
        NavMeshAgent agent;
        bool navActive;
        PlayerHiding hiding;
        AudioSource voice;
        static AudioClip[] stepClips, jointClips;
        float nextJointAt;

        Vector3 home;
        Quaternion homeRotation;
        int poseIndex;

        bool observed;
        float unobservedFor = 999f;
        bool running;
        float currentSpeed, verticalSpeed, stepMeter;
        float repathTimer, senseTimer;
        bool hasLos;
        float lastLosTime = -999f;
        Vector3 lastKnown;
        bool wasHidden, sawHide;
        float wakeAt, canWakeAt, searchUntil, waitUntil, returnDeadline;
        Vector3 searchCenter, searchPoint;
        float avoidSign = 1f, sidestepUntil, stuckTimer;
        Vector3 stuckPos;

        void Awake()
        {
            if (!animator) animator = GetComponentInChildren<Animator>();
            body = GetComponent<CharacterController>();
            agent = GetComponent<NavMeshAgent>();
            home = transform.position;
            homeRotation = transform.rotation;
            stuckPos = home;
            if (animator)
            {
                animator.applyRootMotion = false;
                // 화면 밖에서도 뼈가 움직여야 시선 판정 점이 실제 자세를 따라간다 (뼈 15개라 부담 없음)
                if (alive) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            int monsterLayer = LayerMask.NameToLayer("Monster");
            if (monsterLayer >= 0) gameObject.layer = monsterLayer;

            if (alive && (sightPoints == null || sightPoints.Length == 0)) sightPoints = FindSightPoints();
            poseIndex = pose == DisplayPose.Random ? Random.Range(0, 3) : (int)pose - 1;
        }

        void Start()
        {
            ShowPose();
            if (!alive)
            {
                // 진열 마네킹: 자세만 잡고 애니메이터도 끈다 (여러 개 세워도 비용이 없다)
                if (animator) { animator.Update(0f); animator.enabled = false; }
                if (agent != null) agent.enabled = false;
                enabled = false;
                return;
            }

            // NavMesh 가 구워진 씬이면 에이전트를 붙인다 (없는 씬에서는 붙이지 않는다: 경고만 나온다).
            // 에이전트는 켜지는 순간 몸을 NavMesh 위로 끌어내리므로 (단상 위에 세워 둔 경우) 실제로 걷기 시작할 때만 켠다.
            NavMeshHit hit;
            if (agent == null && NavMesh.SamplePosition(transform.position, out hit, 1.5f, NavMesh.AllAreas))
                agent = gameObject.AddComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.enabled = false;
                Place(home, homeRotation);
                agent.updateRotation = false;
                agent.autoBraking = false;
                agent.radius = 0.3f;
                agent.height = 1.8f;
                agent.stoppingDistance = 0.2f;
                agent.angularSpeed = 0f;
                agent.acceleration = acceleration;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            }

            if (footsteps)
            {
                voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 1f;
                voice.rolloffMode = AudioRolloffMode.Linear;
                voice.minDistance = 4f;
                voice.maxDistance = Mathf.Max(10f, soundDistance);
                voice.dopplerLevel = 0f;
                if (stepClips == null || stepClips[0] == null) stepClips = new[] { MakeStep(1450f, 11), MakeStep(1230f, 23) };
                if (jointClips == null || jointClips[0] == null) jointClips = new[] { MakeJoint(31), MakeJoint(47), MakeJoint(59) };
            }
        }

        void OnDisable()
        {
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
        }

        // ------------------------------------------------------------------ 매 프레임
        void Update()
        {
            if (!alive || state == State.Caught) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;                               // 일시정지

            MarketGame game = MarketGame.Instance;
            if (CaughtCutscene.Playing || (game != null && (game.finished || game.failed)))
            {
                Halt();                                         // 다른 괴물에게 잡혔거나 게임이 끝났다: 그대로 굳는다
                return;
            }

            Transform player = target ? target : (MarketPlayer.Instance ? MarketPlayer.Instance.transform : null);
            if (!player) return;
            Camera cam = observer ? observer : (MarketPlayer.Instance && MarketPlayer.Instance.viewCamera ? MarketPlayer.Instance.viewCamera : Camera.main);
            if (hiding == null) hiding = player.GetComponent<PlayerHiding>();

            // ---- 1. 시선: 보고 있으면 이 프레임에 바로 굳는다.
            observed = state != State.Dormant && Observed(cam, player);
            if (observed)
            {
                unobservedFor = 0f;
                Halt();
            }
            else unobservedFor += dt;
            bool free = !observed && unobservedFor >= resumeDelay;

            // ---- 2. 감각 (시선과 달리 조금 늦어도 되므로 0.15초마다)
            Vector3 playerPos = player.position;
            Vector3 flat = playerPos - transform.position;
            float dy = Mathf.Abs(flat.y);
            flat.y = 0f;
            float distance = flat.magnitude;

            bool hidden = hiding != null && hiding.IsHidden;
            if (hidden != wasHidden)
            {
                sawHide = false;
                if (hidden && !hidingAlwaysWorks && state == State.Hunting)
                {
                    Vector3 entry = hiding.EntryEyePosition;
                    Vector3 head = HeadPosition();
                    sawHide = Mathf.Abs(entry.y - head.y) <= floorTolerance &&
                        FlatDistance(entry) <= catchHideDistance && !SightBlocked(head, entry, player);
                }
                // Drop the cached line of sight when entry or exit teleports the player.
                hasLos = false;
                senseTimer = 0f;
            }
            wasHidden = hidden;
            bool concealed = hidden && !sawHide;

            senseTimer -= dt;
            if (senseTimer <= 0f)
            {
                senseTimer = 0.15f;
                Vector3 eye = cam ? cam.transform.position : playerPos + Vector3.up * 1.5f;
                // 잠든 마네킹은 플레이어가 가까이 왔을 때만 확인한다 (여러 개 세워 둬도 레이캐스트가 늘지 않게)
                bool inRange = state != State.Dormant || distance <= wakeRange;
                hasLos = inRange && !concealed && dy <= floorTolerance && !SightBlocked(HeadPosition(), eye, player);
                if (hasLos) lastLosTime = Time.time;
            }
            bool sensed = !concealed && ((relentless && state == State.Hunting) || (dy <= floorTolerance && (hasLos || distance <= senseRange)));
            if (sensed) lastKnown = playerPos;

            // ---- 3. 상태
            switch (state)
            {
                case State.Dormant:
                    if (concealed || Time.time < canWakeAt) break;
                    // 화면에 한 번 들어오면 가동 (그 순간에는 보고 있으니 굳어 있다가, 시야에서 벗어나면 움직인다)
                    if (wakeOnSight ? Observed(cam, player) : (hasLos && distance <= wakeRange)) Wake();
                    break;

                case State.Hunting:
                    if (concealed || distance > giveUpDistance || (!sensed && Time.time - lastLosTime > loseSightSeconds))
                    {
                        BeginSearch(lastKnown);
                        if (concealed) searchUntil = Time.time + hiddenSearchSeconds;   // 숨었으면 잠깐만 찾고 떠난다
                        break;
                    }
                    if (!free || Time.time < wakeAt) break;
                    bool known = sensed || sawHide;
                    if (known && distance <= attackRange && dy <= floorTolerance)
                    {
                        // 벽 너머로는 못 잡는다 (숨는 것을 본 경우는 은신처 문을 열고 끌어낸다)
                        Vector3 chest = playerPos + Vector3.up * 1.0f;
                        if (sawHide || !SightBlocked(HeadPosition(), chest, player)) { Catch(player); break; }
                    }
                    if (!known && FlatDistance(lastKnown) < 0.8f) { BeginSearch(lastKnown); break; }
                    Travel(known ? playerPos : lastKnown, chaseSpeed, dt);
                    break;

                case State.Searching:
                    if (!concealed && ((hasLos && distance <= wakeRange) || (wakeOnSight && observed))) { state = State.Hunting; lastLosTime = Time.time; break; }
                    if (Time.time >= searchUntil) { state = State.Returning; returnDeadline = Time.time + 25f; break; }
                    if (!free) break;
                    if (FlatDistance(searchPoint) > 0.6f)
                    {
                        if (Time.time >= waitUntil) Travel(searchPoint, returnSpeed, dt);
                    }
                    else
                    {
                        // 도착: 아무 자세로나 서 있다가 (돌아보면 아까와 다른 자리 · 다른 자세) 다음 자리로
                        if (running) Stand(Random.Range(0, PoseStates.Length));
                        waitUntil = Time.time + Random.Range(1.5f, 3f);
                        Vector2 r = Random.insideUnitCircle * searchRadius;
                        searchPoint = Navigable(searchCenter + new Vector3(r.x, 0f, r.y));
                    }
                    break;

                case State.Returning:
                    if (!concealed && ((hasLos && distance <= wakeRange) || (wakeOnSight && observed))) { state = State.Hunting; lastLosTime = Time.time; break; }
                    if (!free) break;
                    // 길이 막혀 못 돌아가고 있으면, 원래 자리가 화면에 없을 때 그냥 가 있는다
                    bool giveUpWalking = Time.time >= returnDeadline && !InView(cam, home + Vector3.up);
                    if (FlatDistance(home) > 0.35f && !giveUpWalking) Travel(home, returnSpeed, dt);
                    else
                    {
                        // 제자리: 원래 위치 · 방향 · 자세로 돌아가 다시 진열 마네킹
                        Stand(poseIndex);
                        if (agent != null) agent.enabled = false;
                        Place(home, homeRotation);
                        state = State.Dormant;
                        canWakeAt = Time.time + rewakeDelay;
                    }
                    break;
            }
        }

        void Wake()
        {
            state = State.Hunting;
            wakeAt = Time.time + wakeDelay;
            lastLosTime = Time.time;
            unobservedFor = 0f;
        }

        void BeginSearch(Vector3 center)
        {
            state = State.Searching;
            searchCenter = center;
            searchPoint = Navigable(center);
            searchUntil = Time.time + searchSeconds;
            waitUntil = 0f;
        }

        void Catch(Transform player)
        {
            state = State.Caught;
            running = false;
            if (agent != null) agent.enabled = false;           // 컷신이 위치를 직접 옮긴다
            if (animator) animator.speed = 1f;                  // 컷신의 Scream · Attack 이 재생되도록
            if (hiding != null && hiding.IsHidden) hiding.Exit();

            // 플레이어 파트 규칙: 한 번 잡히면 끝. source 가 이 괴물이므로 잡힘 컷신에 본인이 나온다.
            if (MarketPlayer.Instance != null && (player == MarketPlayer.Instance.transform || !target))
            {
                MarketPlayer.Instance.TakeDamage(100f, transform);
                return;
            }
            IDamageable victim = player.GetComponentInParent<IDamageable>();
            if (victim != null) victim.TakeDamage(100f, gameObject);
        }

        // ------------------------------------------------------------------ 시선 판정
        bool Observed(Camera cam, Transform player)
        {
            if (!cam || !cam.isActiveAndEnabled) return false;
            Vector3 eye = cam.transform.position;
            if ((transform.position - eye).sqrMagnitude > observeDistance * observeDistance) return false;
            float near = cam.nearClipPlane;
            float lo = -viewportMargin, hi = 1f + viewportMargin;
            for (int i = 0; i < sightPoints.Length; i++)
            {
                Transform t = sightPoints[i];
                if (!t) continue;
                Vector3 p = t.position;
                Vector3 v = cam.WorldToViewportPoint(p);
                if (v.z < near || v.x < lo || v.x > hi || v.y < lo || v.y > hi) continue;
                if (!SightBlocked(eye, p, player)) return true;
            }
            return false;
        }

        // from → to 사이를 가리는 것이 있는가. 자기 몸과 플레이어 몸은 지나간다.
        bool SightBlocked(Vector3 from, Vector3 to, Transform player)
        {
            Vector3 dir = to - from;
            float length = dir.magnitude;
            if (length < 0.05f) return false;
            dir /= length;
            float done = 0f;
            for (int i = 0; i < 6; i++)
            {
                float remain = length - done - 0.03f;
                if (remain <= 0f) return false;
                RaycastHit hit;
                if (!Physics.Raycast(from + dir * done, dir, out hit, remain, sightBlockers, QueryTriggerInteraction.Ignore)) return false;
                Transform ht = hit.collider.transform;
                if (ht.IsChildOf(transform) || (player && ht.IsChildOf(player)))
                {
                    done += hit.distance + 0.02f;
                    continue;
                }
                return true;
            }
            return true;
        }

        Vector3 HeadPosition()
        {
            return transform.position + Vector3.up * (1.62f * transform.lossyScale.y);
        }

        Transform[] FindSightPoints()
        {
            string[] names =
            {
                "Head", "Spine", "Hips", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm",
                "LeftLeg", "RightLeg", "LeftFoot", "RightFoot"
            };
            var found = new System.Collections.Generic.List<Transform>();
            Transform[] all = GetComponentsInChildren<Transform>(true);
            foreach (string n in names)
            {
                foreach (Transform t in all)
                {
                    if (t.name != n) continue;
                    if (n == "Head")
                    {
                        // 머리 뼈는 목에 있다: 얼굴 높이에 점을 하나 더 둔다
                        var face = new GameObject("SightPoint_Face").transform;
                        face.SetParent(t, false);
                        face.position = t.position + Vector3.up * (0.16f * transform.lossyScale.y);
                        found.Add(face);
                    }
                    found.Add(t);
                    break;
                }
            }
            if (found.Count == 0) found.Add(transform);
            return found.ToArray();
        }

        // ------------------------------------------------------------------ 이동
        void Halt()
        {
            if (currentSpeed > 0.5f) PlayJoint();               // 달리다 굳는 순간: 관절이 "딱" 하고 멎는다
            currentSpeed = 0f;
            if (animator) animator.speed = 0f;
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
        }

        void Travel(Vector3 destination, float speed, float dt)
        {
            if (!running)
            {
                running = true;
                if (animator) animator.CrossFadeInFixedTime(RunState, 0.06f);
            }
            if (currentSpeed < 0.3f) PlayJoint();               // 굳어 있다가 다시 움직이는 순간

            if (agent != null && !agent.enabled) agent.enabled = true;
            navActive = agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;
            if (navActive)
            {
                agent.isStopped = false;
                agent.speed = speed;
                agent.acceleration = acceleration;
                repathTimer -= dt;
                if (repathTimer <= 0f || !agent.hasPath)
                {
                    repathTimer = 0.15f;
                    agent.SetDestination(Navigable(destination));
                }
                Vector3 v = agent.desiredVelocity;
                v.y = 0f;
                if (v.sqrMagnitude > 0.01f) Face(v, dt);
                Vector3 actual = agent.velocity;
                actual.y = 0f;
                currentSpeed = actual.magnitude;
            }
            else
            {
                Vector3 dir = destination - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.0004f) return;
                dir.Normalize();
                if (Time.time < sidestepUntil) dir = Quaternion.Euler(0f, avoidSign * 80f, 0f) * dir;
                else dir = Steer(dir);
                Face(dir, dt);

                currentSpeed = Mathf.MoveTowards(currentSpeed, speed, acceleration * dt);
                Vector3 step = dir * (currentSpeed * dt);
                if (body != null && body.enabled)
                {
                    verticalSpeed = body.isGrounded ? -2f : verticalSpeed + Physics.gravity.y * dt;
                    body.Move(step + Vector3.up * (verticalSpeed * dt));
                }
                else transform.position += step;

                // 1.2초 동안 거의 못 갔으면 옆으로 비켜 본다
                stuckTimer += dt;
                if (stuckTimer >= 1.2f)
                {
                    if (FlatDistance(stuckPos) < 0.3f)
                    {
                        avoidSign = -avoidSign;
                        sidestepUntil = Time.time + 0.6f;
                    }
                    stuckTimer = 0f;
                    stuckPos = transform.position;
                }
            }

            // 발이 미끄러지지 않게 달리기 클립 속도를 실제 속도에 맞춘다
            if (animator) animator.speed = Mathf.Clamp(currentSpeed / NativeRunSpeed, 0.45f, 1.3f);

            stepMeter += currentSpeed * dt;
            if (stepMeter >= stepLength)
            {
                stepMeter = 0f;
                if (voice != null && stepClips != null)
                {
                    voice.pitch = Random.Range(0.9f, 1.15f);
                    voice.PlayOneShot(stepClips[Random.Range(0, stepClips.Length)], footstepVolume);
                }
            }
        }

        // 멈춰 서서 진열 자세를 잡는다 (안 보는 동안에만 불린다)
        void Stand(int index)
        {
            running = false;
            currentSpeed = 0f;
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
            if (!animator) return;
            animator.speed = 1f;
            animator.CrossFadeInFixedTime(PoseStates[Mathf.Clamp(index, 0, PoseStates.Length - 1)], 0.12f);
        }

        void ShowPose()
        {
            if (!animator) return;
            animator.speed = 1f;
            animator.Play(PoseStates[Mathf.Clamp(poseIndex, 0, PoseStates.Length - 1)], 0, 0f);
        }

        // 몸을 직접 옮긴다 (CharacterController 가 켜져 있으면 위치 대입이 무시될 수 있어 잠깐 끈다)
        void Place(Vector3 position, Quaternion rotation)
        {
            bool had = body != null && body.enabled;
            if (had) body.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (had) body.enabled = true;
        }

        static bool InView(Camera cam, Vector3 point)
        {
            if (!cam) return false;
            Vector3 v = cam.WorldToViewportPoint(point);
            return v.z > 0f && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f;
        }

        void Face(Vector3 direction, float dt)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * dt);
        }

        Vector3 Navigable(Vector3 point)
        {
            NavMeshHit hit;
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh && NavMesh.SamplePosition(point, out hit, 4f, NavMesh.AllAreas))
                return hit.position;
            return point;
        }

        // NavMesh 가 없을 때: 앞이 막혔으면 좌우로 비켜 갈 방향을 찾는다
        Vector3 Steer(Vector3 dir)
        {
            Vector3 origin = transform.position + Vector3.up * (0.9f * transform.lossyScale.y);
            const float look = 1.3f;
            if (!Blocked(origin, dir, look)) return dir;
            float[] angles = { avoidSign * 35f, -avoidSign * 35f, avoidSign * 70f, -avoidSign * 70f, avoidSign * 105f, -avoidSign * 105f };
            for (int i = 0; i < angles.Length; i++)
            {
                Vector3 candidate = Quaternion.Euler(0f, angles[i], 0f) * dir;
                if (Blocked(origin, candidate, look * 0.9f)) continue;
                avoidSign = angles[i] >= 0f ? 1f : -1f;
                return candidate.normalized;
            }
            return dir;
        }

        bool Blocked(Vector3 origin, Vector3 dir, float distance)
        {
            RaycastHit hit;
            if (!Physics.SphereCast(origin, 0.25f, dir, out hit, distance, sightBlockers, QueryTriggerInteraction.Ignore)) return false;
            Transform ht = hit.collider.transform;
            if (ht.IsChildOf(transform)) return false;
            if (MarketPlayer.Instance != null && ht.IsChildOf(MarketPlayer.Instance.transform)) return false;
            if (target && ht.IsChildOf(target)) return false;
            return hit.normal.y < 0.65f;                        // 바닥 · 완만한 경사는 장애물이 아니다
        }

        float FlatDistance(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        // ------------------------------------------------------------------ 발소리: 속이 빈 플라스틱이 바닥을 치는 짧은 소리
        void PlayJoint()
        {
            if (!jointSounds || voice == null || jointClips == null || Time.time < nextJointAt) return;
            nextJointAt = Time.time + 0.25f;
            voice.pitch = Random.Range(0.85f, 1.2f);
            voice.PlayOneShot(jointClips[Random.Range(0, jointClips.Length)], 1f);
        }

        // 플라스틱 관절이 꺾이는 소리: 짧은 "딱" 두세 번 + 끼익 하는 마찰음 (코드로 합성)
        static AudioClip MakeJoint(int seed)
        {
            const int rate = 44100;
            var data = new float[(int)(rate * 0.34f)];
            var rng = new System.Random(seed);
            int cracks = 2 + rng.Next(2);
            for (int c = 0; c < cracks; c++)
            {
                int start = (int)(rate * (0.01f + c * (0.07f + (float)rng.NextDouble() * 0.04f)));
                float tone = 1900f + (float)rng.NextDouble() * 1400f;
                float low = 0f;
                for (int i = start; i < data.Length; i++)
                {
                    float x = (i - start) / (float)rate;
                    if (x > 0.09f) break;
                    float noise = (float)rng.NextDouble() * 2f - 1f;
                    low += (noise - low) * 0.6f;
                    data[i] += (low * Mathf.Exp(-x * 190f) + Mathf.Sin(2f * Mathf.PI * tone * x) * Mathf.Exp(-x * 110f) * 0.7f) * 0.95f;
                }
            }
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)rate;
                float sweep = 520f + 380f * Mathf.Sin(x * 21f);
                phase += 2f * Mathf.PI * sweep / rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(x / 0.34f));
                data[i] = Mathf.Clamp(data[i] + Mathf.Sign(Mathf.Sin(phase)) * 0.16f * env, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("MannequinJoint", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeStep(float tone, int seed)
        {
            const int rate = 44100;
            var data = new float[(int)(rate * 0.11f)];
            var rng = new System.Random(seed);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)rate;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                low += (noise - low) * 0.35f;
                float click = low * Mathf.Exp(-x * 120f) * 0.9f;
                float shell = Mathf.Sin(2f * Mathf.PI * tone * x) * Mathf.Exp(-x * 70f) * 0.5f;
                float hollow = Mathf.Sin(2f * Mathf.PI * tone * 0.43f * x) * Mathf.Exp(-x * 42f) * 0.55f;
                data[i] = Mathf.Clamp((click + shell + hollow) * 1.5f * Mathf.Clamp01(x * 2500f), -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("MannequinStep", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, wakeRange);
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
