using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OutOfService.AI
{
    /// <summary>
    /// 에일리언: 아이솔레이션 스타일 관찰자(Director) AI.
    /// - 맵 전체를 내려다보며 플레이어의 눈에 띄는 행동(큰 소음, 달리기, 퓨즈 확보, 장시간 손전등, 한 곳 체류, 반복 은신)을 감시한다.
    /// - 괴물에게 플레이어의 "정확한 좌표"를 넘기지 않고, "열차 주변에서 큰 소음 감지됨" 수준의 대략적인 구역 힌트만 내려준다.
    /// - 위협도(Menace) 게이지로 긴장 고조(BuildUp) -> 절정(Peak) -> 이완(Relief) 리듬을 조절한다.
    /// - MonsterLearningMemory와 함께 동작하여, 플레이어가 괴물을 쫓아내거나 시선을 돌리는 기믹을 반복할수록 후반부에 무효화한다.
    /// </summary>
    [DefaultExecutionOrder(-30)]
    public class ObserverDirectorAI : MonoBehaviour
    {
        public static ObserverDirectorAI Instance { get; private set; }

        [Header("자동 생성 설정")]
        [Tooltip("씬에 ObserverDirectorAI가 없어도 MarketGame이 있는 플레이 씬에서 자동으로 생성")]
        public static bool AutoBootstrapEnabled = true;

        [Header("관찰 대상 (비워 두면 자동 탐색)")]
        public Transform playerTransform;
        public MonsterLearningMemory learningMemory;

        [Header("힌트 생성 설정 (정확한 좌표 노출 방지)")]
        [Tooltip("힌트 좌표에 섞을 최소 오차(m)")]
        public float minHintJitter = 4f;
        [Tooltip("힌트 좌표에 섞을 최대 오차(m)")]
        public float maxHintJitter = 8.5f;
        [Tooltip("괴물에게 주는 최소 수색 반경(m)")]
        public float minSearchRadius = 9f;
        [Tooltip("괴물에게 주는 최대 수색 반경(m)")]
        public float maxSearchRadius = 20f;
        [Tooltip("이 반경(m) 이상의 소음은 '큰 소음'으로 판정해 즉시 힌트 후보가 됨")]
        public float loudNoiseThreshold = 7f;

        [Header("눈에 띄는 행동 감지")]
        [Tooltip("손전등을 켠 채 노출 상태로 이 시간(초) 이상 있으면 관찰자 의심도 상승")]
        public float flashlightExposureSeconds = 12f;
        [Tooltip("한 구역(반경 6m)에 이 시간(초) 이상 머무르면 인기척 의심도 상승")]
        public float campingThresholdSeconds = 26f;
        [Tooltip("은신처에 숨어서 이 시간(초) 이상 버티면 관찰자가 그 근처를 의심한다. 숨은 직후엔 괴물이 떠나도록 일반 캠핑보다 길게")]
        public float hiddenCampingThresholdSeconds = 60f;
        [Tooltip("은신처 학습이 누적되는 괴물 근접 거리(m)")]
        public float hideLearnMonsterRange = 26f;
        [Tooltip("플레이어가 숨은 상태에서 괴물이 얼마나 멀어져야 Relief 이완이 자연스럽게 적용되는지(m)")]
        public float reliefPushAwayDistance = 28f;

        [Header("페이싱 (위협도 게이지)")]
        public float baseHintCooldown = 18f;
        public float loudNoiseMinCooldown = 5f;
        public float minReliefSeconds = 16f;

        [Header("목줄 (조용히 다녀도 괴물이 너무 멀어지지 않게)")]
        [Tooltip("가장 가까운 괴물이 이 거리(m) 안에 있으면 압박 중으로 본다")]
        public float leashDistance = 30f;
        [Tooltip("압박 없이 이 시간(초)이 지나면 괴물을 플레이어가 있는 구역 쪽으로 보낸다. 퓨즈 진행도에 따라 최대 40% 짧아짐. 0 = 끔")]
        public float leashIdleSeconds = 40f;
        [Range(0f, 1f)]
        [Tooltip("목줄 힌트의 긴급도. 낮을수록 수색 반경이 넓고 괴물이 천천히 걸어온다")]
        public float leashUrgency = 0.15f;

        [Header("디버그 로그")]
        public bool logHints = true;

        public DirectorMenaceModel MenaceModel { get; private set; }
        public DirectorHint LastHint { get; private set; }
        public bool HasLastHint { get; private set; }
        public string CurrentPlayerZoneName { get; private set; }
        public IReadOnlyList<IObserverControlledMonster> Monsters { get { return _monsters; } }
        public IReadOnlyList<string> RecentHintLogs { get { return _hintLogs; } }

        public event Action<DirectorHint, IObserverControlledMonster> OnHintDispatched;

        private readonly List<IObserverControlledMonster> _monsters = new List<IObserverControlledMonster>();
        private readonly List<Vector3> _scenePatrolAnchors = new List<Vector3>();
        private readonly List<string> _hintLogs = new List<string>();

        private PlayerHiding _playerHiding;
        private Flashlight _playerFlashlight;
        private Vector3 _campAnchor;
        private float _campTimer;
        private float _flashlightTimer;
        private float _anchorRefreshTimer;
        private float _reliefOrderCooldown;
        private bool _wasReliefPhase;
        private Vector3 _lastConspicuousPos;
        private HintType _lastConspicuousType = HintType.GeneralPresence;
        private bool _hasConspicuousPos;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitBootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryBootstrapForActiveScene();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TryBootstrapForActiveScene();
        }

        private static void TryBootstrapForActiveScene()
        {
            if (!AutoBootstrapEnabled) return;
            if (Instance != null) return;
            // 타이틀/리뷰 전용 씬이 아닌 실제 게임플레이 씬(MarketGame 존재)에서만 자동 생성
            MarketGame game = FindAnyObjectByType<MarketGame>();
            if (game == null) return;

            var go = new GameObject("[ObserverDirectorAI]");
            go.AddComponent<ObserverDirectorAI>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (learningMemory == null)
            {
                learningMemory = GetComponent<MonsterLearningMemory>();
                if (learningMemory == null) learningMemory = gameObject.AddComponent<MonsterLearningMemory>();
            }

            MenaceModel = new DirectorMenaceModel(
                peakThreshold: 55f,
                reliefTriggerMenace: 92f,
                reliefExitMenace: 28f,
                minReliefSeconds: minReliefSeconds,
                baseHintCooldown: baseHintCooldown,
                loudNoiseMinCooldown: loudNoiseMinCooldown,
                suspicionTriggerThreshold: 35f);

            CurrentPlayerZoneName = "맵 중앙 구역";
        }

        private void OnEnable()
        {
            NoiseEvents.OnNoise += HandleNoise;
            GimmickEvents.OnGimmickTriggered += HandleGimmick;
            MarketGame.FuseCollected += HandleFuseCollected;
        }

        private void OnDisable()
        {
            NoiseEvents.OnNoise -= HandleNoise;
            GimmickEvents.OnGimmickTriggered -= HandleGimmick;
            MarketGame.FuseCollected -= HandleFuseCollected;
            UnsubscribePlayerHiding();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            ResolvePlayer();
            DiscoverExistingMonsters();
            RebuildPatrolAnchors();
            SyncGameProgress();
        }

        public void RegisterMonster(IObserverControlledMonster monster)
        {
            if (monster == null) return;
            // 괴물은 늦게 생긴 관찰자 AI와도 연결되도록 매 프레임 등록을 시도한다.
            // 이미 등록된 괴물에게 순찰 거점을 다시 보내면 방문 기록이 지워지므로 처음 등록할 때만 보낸다.
            if (_monsters.Contains(monster)) return;
            _monsters.Add(monster);
            if (_scenePatrolAnchors.Count > 0)
            {
                monster.SetPatrolAnchors(_scenePatrolAnchors);
            }
        }

        public void UnregisterMonster(IObserverControlledMonster monster)
        {
            _monsters.Remove(monster);
        }

        private void DiscoverExistingMonsters()
        {
            MonoBehaviour[] all = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                IObserverControlledMonster m = all[i] as IObserverControlledMonster;
                if (m != null) RegisterMonster(m);
            }
        }

        private void ResolvePlayer()
        {
            if (playerTransform == null)
            {
                if (MarketPlayer.Instance != null)
                {
                    playerTransform = MarketPlayer.Instance.transform;
                }
                else
                {
                    PlayerController pc = FindAnyObjectByType<PlayerController>();
                    if (pc != null) playerTransform = pc.transform;
                    else
                    {
                        GameObject tagged = GameObject.FindGameObjectWithTag("Player");
                        if (tagged != null) playerTransform = tagged.transform;
                    }
                }
            }

            if (playerTransform != null)
            {
                PlayerHiding hiding = playerTransform.GetComponent<PlayerHiding>();
                if (hiding != _playerHiding)
                {
                    UnsubscribePlayerHiding();
                    _playerHiding = hiding;
                    if (_playerHiding != null) _playerHiding.HiddenChanged += HandlePlayerHiddenChanged;
                }
                if (_playerFlashlight == null)
                {
                    _playerFlashlight = playerTransform.GetComponentInChildren<Flashlight>(true);
                }
                if (_campTimer <= 0f)
                {
                    _campAnchor = playerTransform.position;
                }
            }
        }

        private void UnsubscribePlayerHiding()
        {
            if (_playerHiding != null)
            {
                _playerHiding.HiddenChanged -= HandlePlayerHiddenChanged;
                _playerHiding = null;
            }
        }

        private void Update()
        {
            MarketGame game = MarketGame.Instance;
            if (MarketSettings.IsOpen || (game != null && (game.finished || game.failed))) return;

            if (playerTransform == null) ResolvePlayer();
            if (playerTransform == null) return;

            CleanupDeadMonsters();

            _anchorRefreshTimer -= Time.deltaTime;
            if (_anchorRefreshTimer <= 0f)
            {
                _anchorRefreshTimer = 6f;
                if (_scenePatrolAnchors.Count < 4) RebuildPatrolAnchors();
            }

            // 플레이어 현재 구역 이름 갱신
            CurrentPlayerZoneName = DescribeZoneAt(playerTransform.position);

            // 괴물 근접/추격/수색 상태 집계
            float nearestDist = float.PositiveInfinity;
            bool anyChasing = false;
            bool anySearching = false;
            Vector3 pPos = playerTransform.position;

            for (int i = 0; i < _monsters.Count; i++)
            {
                IObserverControlledMonster m = _monsters[i];
                if (m == null || !m.IsActiveAndReady || m.MonsterTransform == null) continue;
                float d = FlatDistance(m.MonsterTransform.position, pPos);
                if (d < nearestDist) nearestDist = d;
                if (m.IsChasing) anyChasing = true;
                if (m.IsSearching) anySearching = true;
            }

            bool hidden = _playerHiding != null && _playerHiding.IsHidden;

            // 눈에 띄는 행동(손전등 장시간 점등 / 한 곳 오래 머무름) 감시
            MonitorPassivePlayerActivity(pPos, hidden, anyChasing);

            // 위협도 게이지 & 페이싱 갱신
            MenaceModel.BaseHintCooldown = baseHintCooldown;
            MenaceModel.LoudNoiseMinCooldown = loudNoiseMinCooldown;
            MenaceModel.MinReliefSeconds = minReliefSeconds;
            MenaceModel.LeashDistance = leashDistance;
            MenaceModel.LeashIdleSeconds = leashIdleSeconds;
            MenaceModel.Tick(Time.deltaTime, nearestDist, anyChasing, anySearching, hidden);

            // Relief(이완) 단계 진입 시, 괴물이 플레이어 근처에서 과도하게 캠핑하지 않도록 먼 구역으로 유도
            if (MenaceModel.ShouldReleaseLeash)
            {
                _reliefOrderCooldown -= Time.deltaTime;
                if (!_wasReliefPhase || _reliefOrderCooldown <= 0f)
                {
                    _reliefOrderCooldown = 8f;
                    PushMonstersAwayFromPlayer(pPos);
                }
            }
            _wasReliefPhase = MenaceModel.ShouldReleaseLeash;

            // 목줄: 플레이어가 조용히 다녀서 아무 힌트가 없어도, 괴물이 오래 멀리 있으면 플레이어가 있는 구역 쪽으로 천천히 보낸다.
            // 정확한 좌표가 아니라 넓은 반경의 흐린 힌트라서 "괴물이 언젠가는 이쪽으로 온다"는 압박만 준다.
            if (!anyChasing && MenaceModel.ShouldPullMonsterCloser)
            {
                if (DispatchZoneHint(pPos, HintType.GeneralPresence, leashUrgency, false))
                {
                    MenaceModel.ConsumeLeashPull();
                }
            }

            // 누적된 의심도가 충분하면 주기적 구역 힌트 발송
            if (_hasConspicuousPos && MenaceModel.ShouldDispatchHint(false, anyChasing))
            {
                DispatchZoneHint(_lastConspicuousPos, _lastConspicuousType, 0.45f, false);
                _hasConspicuousPos = false;
            }
        }

        private void MonitorPassivePlayerActivity(Vector3 pPos, bool hidden, bool anyChasing)
        {
            if (anyChasing) return;

            // 1. 어두운 맵에서 손전등을 오래 켜고 돌아다님
            bool lightOn = _playerFlashlight != null && _playerFlashlight.IsOn && !hidden;
            if (lightOn)
            {
                _flashlightTimer += Time.deltaTime;
                if (_flashlightTimer >= flashlightExposureSeconds)
                {
                    MenaceModel.AddConspicuousActivity(3.2f * Time.deltaTime);
                    _lastConspicuousPos = pPos;
                    _lastConspicuousType = HintType.FlashlightBeam;
                    _hasConspicuousPos = true;
                }
            }
            else
            {
                _flashlightTimer = Mathf.Max(0f, _flashlightTimer - Time.deltaTime * 2f);
            }

            // 2. 한 자리에 너무 오래 숨어 있거나 머무름 (캠핑 방지 — 에일리언 특유의 압박)
            if (FlatDistance(pPos, _campAnchor) < 6f)
            {
                _campTimer += Time.deltaTime;
                if (_campTimer >= (hidden ? hiddenCampingThresholdSeconds : campingThresholdSeconds))
                {
                    MenaceModel.AddConspicuousActivity((hidden ? 2.2f : 3.0f) * Time.deltaTime);
                    _lastConspicuousPos = pPos;
                    _lastConspicuousType = hidden ? HintType.SuspiciousHiding : HintType.GeneralPresence;
                    _hasConspicuousPos = true;
                }
            }
            else
            {
                _campAnchor = pPos;
                _campTimer = 0f;
            }
        }

        private void HandleNoise(Vector3 pos, float radius, GameObject source)
        {
            if (IsMonsterSource(source)) return;

            bool isLoud = radius >= loudNoiseThreshold;
            float activity = isLoud ? Mathf.Clamp(radius * 2.6f, 18f, 45f) : Mathf.Clamp(radius * 1.1f, 2f, 10f);
            MenaceModel.AddConspicuousActivity(activity);

            _lastConspicuousPos = pos;
            _lastConspicuousType = isLoud ? HintType.LoudNoise : HintType.Footsteps;
            _hasConspicuousPos = true;

            if (isLoud && MenaceModel.ShouldDispatchHint(true, AnyMonsterChasing()))
            {
                float urgency = Mathf.Clamp01(Mathf.InverseLerp(loudNoiseThreshold, 18f, radius));
                DispatchZoneHint(pos, HintType.LoudNoise, Mathf.Max(0.65f, urgency), false);
            }
        }

        private void HandleFuseCollected(int have, int need)
        {
            SyncGameProgress(have, need);
            if (playerTransform == null) ResolvePlayer();
            if (playerTransform == null) return;

            // 퓨즈를 확보하면 전원 변동이 발생해 관찰자 AI가 해당 구역 힌트를 강하게 포착
            MenaceModel.AddConspicuousActivity(45f);
            DispatchZoneHint(playerTransform.position, HintType.ObjectiveActivity, 0.9f, true);
        }

        private void HandlePlayerHiddenChanged(bool hidden, HideSpot spot)
        {
            if (!hidden || spot == null || learningMemory == null) return;

            // 괴물이 근처(수색/추격/배회)에 있을 때 같은 은신처 유형을 반복 사용하면 학습 누적
            bool monsterNearby = false;
            Vector3 spotPos = spot.transform.position;
            for (int i = 0; i < _monsters.Count; i++)
            {
                IObserverControlledMonster m = _monsters[i];
                if (m == null || !m.IsActiveAndReady || m.MonsterTransform == null) continue;
                if (m.IsChasing || m.IsSearching || FlatDistance(m.MonsterTransform.position, spotPos) <= hideLearnMonsterRange)
                {
                    monsterNearby = true;
                    break;
                }
            }

            if (monsterNearby)
            {
                string spotKey = string.IsNullOrWhiteSpace(spot.spotName) ? spot.name : spot.spotName;
                learningMemory.RecordUse(TacticCategory.HideSpot, spotKey, 0.9f);
            }
        }

        private void HandleGimmick(GimmickStimulus stimulus)
        {
            if (learningMemory == null) return;

            // 괴물이 영향 반경 내에 하나라도 있을 때만 실제 "학습 경험"으로 기록
            var affected = new List<IObserverControlledMonster>();
            for (int i = 0; i < _monsters.Count; i++)
            {
                IObserverControlledMonster m = _monsters[i];
                if (m == null || !m.IsActiveAndReady || m.MonsterTransform == null) continue;
                float dist = FlatDistance(m.MonsterTransform.position, stimulus.Position);
                if (dist <= stimulus.EffectiveRadius)
                {
                    affected.Add(m);
                }
            }

            if (affected.Count == 0)
            {
                // 영향 반경 밖에 괴물이 있더라도 시끄러운 유인 기믹이면 관찰자 AI가 대략적 힌트로 중계
                if (!stimulus.IsRepel && stimulus.EffectiveRadius >= loudNoiseThreshold && MenaceModel.ShouldDispatchHint(true, AnyMonsterChasing()))
                {
                    DispatchZoneHint(stimulus.Position, HintType.GimmickDistraction, 0.7f, false);
                }
                return;
            }

            // 학습 평가 및 누적 (초반 100% -> 반복 시 의심 -> 적응(역추적) -> 후반 완전 면역)
            TacticEvaluation eval = learningMemory.RecordUse(stimulus.Category, stimulus.TacticId, 1f);

            for (int i = 0; i < affected.Count; i++)
            {
                affected[i].ApplyGimmickStimulus(stimulus, eval);
            }

            // 이미 적응(2단계 이상)한 유인 기믹을 사용했다면 관찰자 AI도 발신자 구역에 의심도를 추가
            if (eval.ShouldCounterSearch && stimulus.HasInstigatorPosition)
            {
                MenaceModel.AddConspicuousActivity(25f);
            }
        }

        /// <summary>
        /// 테스트/외부 스크립트에서 강제로 구역 힌트를 발송할 때 사용.
        /// </summary>
        public bool ForceDispatchHintAt(Vector3 worldPos, HintType type = HintType.LoudNoise, float urgency = 0.85f)
        {
            return DispatchZoneHint(worldPos, type, urgency, true);
        }

        private bool DispatchZoneHint(Vector3 eventPos, HintType type, float urgency, bool force)
        {
            IObserverControlledMonster recipient = SelectBestMonsterForHint(eventPos);
            if (recipient == null) return false;

            float zoneDist;
            MapZone zone = MapZone.FindZoneFor(eventPos, out zoneDist);
            bool useZone = zone != null && (zone.Contains(eventPos) || zoneDist <= zone.EffectiveRadius * 1.4f);

            string zoneName = useZone ? zone.zoneName : DescribeFallbackZone(eventPos);
            Vector3 fuzzyPos = useZone
                ? zone.GetFuzzyHintPoint(eventPos, minHintJitter, maxHintJitter)
                : MakeJitteredPoint(eventPos, minHintJitter, maxHintJitter);

            float searchRadius = force
                ? Mathf.Lerp(maxSearchRadius, minSearchRadius, Mathf.Clamp01(urgency))
                : MenaceModel.ConsumeHintDispatch(urgency, minSearchRadius, maxSearchRadius);

            if (force)
            {
                MenaceModel.ConsumeHintDispatch(urgency, minSearchRadius, maxSearchRadius);
            }

            string desc = FormatHintDescription(zoneName, type);

            var hint = new DirectorHint
            {
                ZoneName = zoneName,
                ApproxPosition = fuzzyPos,
                SearchRadius = searchRadius,
                Type = type,
                Urgency = Mathf.Clamp01(urgency),
                Description = desc,
                Timestamp = Time.time,
                HasSuspectedDirection = false,
                SuspectedSourceDirection = Vector3.zero
            };

            LastHint = hint;
            HasLastHint = true;
            recipient.ReceiveDirectorHint(hint);

            string logLine = string.Format("[{0:0.0}s] {1} → {2} (반경 {3:0}m)", Time.time, desc, recipient.MonsterName, searchRadius);
            _hintLogs.Add(logLine);
            if (_hintLogs.Count > 8) _hintLogs.RemoveAt(0);
            if (logHints) Debug.Log("[ObserverAI] " + logLine);

            if (OnHintDispatched != null) OnHintDispatched(hint, recipient);
            return true;
        }

        private IObserverControlledMonster SelectBestMonsterForHint(Vector3 eventPos)
        {
            IObserverControlledMonster best = null;
            float bestScore = float.PositiveInfinity;

            for (int i = 0; i < _monsters.Count; i++)
            {
                IObserverControlledMonster m = _monsters[i];
                if (m == null || !m.IsActiveAndReady || m.MonsterTransform == null) continue;
                if (m.IsChasing) continue;

                float dist = FlatDistance(m.MonsterTransform.position, eventPos);
                // 이미 다른 곳을 수색 중인 괴물보다 순찰 중인 괴물을 우선 선택
                float busyPenalty = m.IsSearching ? 18f : 0f;
                float score = dist + busyPenalty;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = m;
                }
            }
            return best;
        }

        private void PushMonstersAwayFromPlayer(Vector3 playerPos)
        {
            for (int i = 0; i < _monsters.Count; i++)
            {
                IObserverControlledMonster m = _monsters[i];
                if (m == null || !m.IsActiveAndReady || m.IsChasing) continue;
                m.DirectPatrolAwayFrom(playerPos, reliefPushAwayDistance);
            }
        }

        /// <summary>
        /// 씬의 MapZone 및 주요 오브젝트(퓨즈, 숨는 곳, 문, 괴물 시작점)에서 맵 전역 순찰 거점을 수집해 괴물에게 공유한다.
        /// 덕분에 씬에 MapZone을 수동으로 배치하지 않아도 괴물이 한 곳만 배회하지 않고 맵 전체를 돌아다닌다.
        /// </summary>
        public void RebuildPatrolAnchors()
        {
            _scenePatrolAnchors.Clear();

            // 1순위: 디자이너가 배치한 MapZone 거점
            for (int i = 0; i < MapZone.All.Count; i++)
            {
                MapZone z = MapZone.All[i];
                if (z != null && z.isActiveAndEnabled) z.CollectPatrolPoints(_scenePatrolAnchors);
            }

            // 2순위: 씬의 기존 주요 지점(퓨즈, 출구, 은신처, 문) 자동 수집
            if (_scenePatrolAnchors.Count < 8)
            {
                MarketInteractable[] interactables = FindObjectsByType<MarketInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < interactables.Length; i++)
                {
                    AddAnchorIfSpaced(interactables[i].transform.position, 8f);
                }

                HideSpot[] hides = FindObjectsByType<HideSpot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < hides.Length; i++)
                {
                    Vector3 pos = hides[i].exitPoint != null ? hides[i].exitPoint.position : hides[i].transform.position;
                    AddAnchorIfSpaced(pos, 10f);
                }

                MarketSwingDoor[] doors = FindObjectsByType<MarketSwingDoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < doors.Length; i++)
                {
                    AddAnchorIfSpaced(doors[i].transform.position, 10f);
                }
            }

            // 3순위: 등록된 괴물 초기 위치들도 순찰 네트워크에 편입
            for (int i = 0; i < _monsters.Count; i++)
            {
                if (_monsters[i] != null && _monsters[i].MonsterTransform != null)
                {
                    AddAnchorIfSpaced(_monsters[i].MonsterTransform.position, 10f);
                }
            }

            for (int i = 0; i < _monsters.Count; i++)
            {
                if (_monsters[i] != null) _monsters[i].SetPatrolAnchors(_scenePatrolAnchors);
            }
        }

        private void AddAnchorIfSpaced(Vector3 point, float minSpacing)
        {
            float sqr = minSpacing * minSpacing;
            for (int i = 0; i < _scenePatrolAnchors.Count; i++)
            {
                Vector3 d = _scenePatrolAnchors[i] - point;
                if (Mathf.Abs(d.y) < 2.5f && (d.x * d.x + d.z * d.z) < sqr) return;
            }
            _scenePatrolAnchors.Add(point);
        }

        private void SyncGameProgress()
        {
            MarketGame game = MarketGame.Instance;
            if (game != null && game.fusesNeeded > 0)
            {
                SyncGameProgress(game.fuses, game.fusesNeeded);
            }
        }

        private void SyncGameProgress(int have, int need)
        {
            float p = need > 0 ? Mathf.Clamp01((float)have / need) : 0f;
            if (MenaceModel != null) MenaceModel.SetGameProgress(p);
            if (learningMemory != null) learningMemory.SetGameProgress(p);
        }

        public string DescribeZoneAt(Vector3 worldPos)
        {
            float dist;
            MapZone zone = MapZone.FindZoneFor(worldPos, out dist);
            if (zone != null && (zone.Contains(worldPos) || dist <= zone.EffectiveRadius * 1.4f))
            {
                return zone.zoneName;
            }
            return DescribeFallbackZone(worldPos);
        }

        private static string DescribeFallbackZone(Vector3 worldPos)
        {
            string floor = worldPos.y < -1.5f ? "지하 " : (worldPos.y > 4.2f ? "2층 " : "1층 ");
            string ns = worldPos.z > 18f ? "북쪽" : (worldPos.z < -18f ? "남쪽" : "");
            string ew = worldPos.x > 18f ? "동쪽" : (worldPos.x < -18f ? "서쪽" : "");
            string dir = (ns + ew).Length > 0 ? (ns + ew + " 구역") : "중앙 구역";
            return floor + dir;
        }

        private static Vector3 MakeJitteredPoint(Vector3 origin, float minR, float maxR)
        {
            Vector2 d = UnityEngine.Random.insideUnitCircle;
            if (d.sqrMagnitude < 0.001f) d = Vector2.right;
            d.Normalize();
            float r = UnityEngine.Random.Range(minR, maxR);
            return origin + new Vector3(d.x * r, 0f, d.y * r);
        }

        private static string FormatHintDescription(string zoneName, HintType type)
        {
            switch (type)
            {
                case HintType.LoudNoise: return zoneName + "에서 큰 소음 감지됨";
                case HintType.Footsteps: return zoneName + " 부근에서 발소리 포착됨";
                case HintType.FlashlightBeam: return zoneName + "에서 손전등 불빛 감지됨";
                case HintType.ObjectiveActivity: return zoneName + "에서 전원 이상(퓨즈) 감지됨";
                case HintType.SuspiciousHiding: return zoneName + " 은신처 부근 인기척 감지됨";
                case HintType.DoorActivity: return zoneName + "에서 문 여닫는 소리 감지됨";
                case HintType.GimmickDistraction: return zoneName + "에서 수상한 장치 소음 감지됨";
                default: return zoneName + " 주변에서 움직임 감지됨";
            }
        }

        private bool AnyMonsterChasing()
        {
            for (int i = 0; i < _monsters.Count; i++)
            {
                if (_monsters[i] != null && _monsters[i].IsActiveAndReady && _monsters[i].IsChasing) return true;
            }
            return false;
        }

        private void CleanupDeadMonsters()
        {
            for (int i = _monsters.Count - 1; i >= 0; i--)
            {
                UnityEngine.Object obj = _monsters[i] as UnityEngine.Object;
                if (obj == null) _monsters.RemoveAt(i);
            }
        }

        private static bool IsMonsterSource(GameObject source)
        {
            if (source == null) return false;
            int monsterLayer = LayerMask.NameToLayer("Monster");
            if (monsterLayer >= 0 && source.layer == monsterLayer) return true;
            return source.GetComponentInParent<IObserverControlledMonster>() != null;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            Vector3 d = a - b;
            d.y = 0f;
            return d.magnitude;
        }
    }
}
