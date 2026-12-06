// LWRideMission.cs — 퀴즈로 놀이기구를 순서대로 켜는 미션 (AI소프트웨어학과: AI 용어 퀴즈)
//   1) 퓨즈를 다 모으면 놀이기구에 전원이 들어옴 (기구는 아직 멈춰 있음)
//   2) 퀴즈는 스폰의 퀴즈 게시판(LWQuizBoard)이 알려 줌: 순서마다 문제 몇 개, 정답에서 한 글자씩 모으면 그 순서에 켤 기구 이름
//        예) 해상도·과적합·선형 → 해·적·선
//   3) 놀이기구 가까이 가서 R 을 누르면 가동. 게시판 순서(rideOrder)대로만 켜짐
//      순서가 틀리면 경보가 울려 괴물이 그 자리로 오고, 잠깐 잠김
//   4) 다 켜면 나머지 기구·조명이 켜지고(RideDirector.ActivateAll) 탈출 셔터가 열림
// 기구 자리는 시작할 때 기구 루트(rideOrder 이름)의 렌더러 범위로 잼 (useDistance 안이면 R 안내가 뜸)
// 씬에 놓는 건 Tools > LotteWorld > Gameplay > 2 게임 놓기 (LW_Gameplay/Game 에 붙음). 씬에 없으면 LWGame 이 시작할 때 붙임
// 문제는 아래 Bank() 에서 고침 (오답 보기는 지금 안 씀)
using System.Collections.Generic;
using BunnyMonsterKit;
using LotteWorld.Rides;
using OutOfService;
using OutOfService.AI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LotteWorld.Gameplay
{
    [DisallowMultipleComponent]
    public class LWRideMission : MonoBehaviour
    {
        public class Question
        {
            public string text, answer; public int letter; public string[] wrong;
            public Question(string text, string answer, int letter, params string[] wrong) { this.text = text; this.answer = answer; this.letter = letter; this.wrong = wrong; }
        }

        public class Stage
        {
            public string key, rideName; public Question[] questions; public int solved; public bool started;
            public Bounds box;   // 기구가 차지하는 범위 (시작할 때 잼)
            public bool Complete { get { return solved >= questions.Length; } }
        }

        public static LWRideMission Instance { get; private set; }

        [Tooltip("켜야 하는 순서 (기구 루트 이름). 퀴즈 게시판에 이 순서로 문제가 나옴")]
        public string[] rideOrder = { "PirateShip_A07", "Flume_A08", "Basket_A09", "Carousel_A13" };
        public LWEscapeGate escapeGate;
        [Tooltip("기구에서 이 거리(m) 안이면 R 로 조작")] public float useDistance = 4f;
        [Tooltip("순서를 틀린 뒤 잠기는 시간(초)")] public float wrongLockSeconds = 8f;
        [Tooltip("틀렸을 때 경보를 듣고 괴물이 오는 범위(m). 0 이면 안 옴")] public float alarmRadius = 90f;
        [TextArea] public string powerMessage = "퓨즈 {0}/{1}. 놀이기구에 전원이 들어왔다. 퀴즈 게시판의 순서대로 기구 앞에서 R 을 눌러 가동하자.";
        [TextArea] public string finishMessage = "모든 놀이기구가 움직인다… 지하 통로 셔터가 열린다!";

        public Stage[] Stages { get; private set; }
        public bool Powered { get { var g = MarketGame.Instance; return g != null && g.HasAllFuses; } }
        public int StartedCount { get { int n = 0; foreach (var s in Stages) if (s.started) n++; return n; } }

        // 문제: (문제, 정답, 정답에서 가져올 글자 위치, 오답 3개)
        static Dictionary<string, Stage> Bank()
        {
            return new Dictionary<string, Stage>
            {
                { "PirateShip_A07", new Stage { rideName = "해적선", questions = new[] {
                    new Question("사진이 얼마나 선명한지를 나타내는 말. AI 로 흐린 사진의 ○○○를 높일 수 있다.", "해상도", 0, "채도", "명암비", "주사율"),
                    new Question("문제집 답만 달달 외워서 새 문제는 못 푸는 AI 의 상태는?", "과적합", 1, "일반화", "정규화", "양자화"),
                    new Question("데이터를 직선 하나로 설명하는 가장 단순한 예측 방법은 \"○○ 회귀\" 다.", "선형", 0, "곡선", "원형", "계단") } } },
                { "Flume_A08", new Stage { rideName = "후룸라이드", questions = new[] {
                    new Question("데이터를 학습 전에 다듬는 건 전처리, AI 가 낸 결과를 마지막에 다듬는 건?", "후처리", 0, "재처리", "선처리", "병렬 처리"),
                    new Question("집 안을 스스로 돌아다니며 청소하는 로봇청소기의 대표 이름은?", "룸바", 0, "알렉사", "아이보", "페퍼"),
                    new Question("AI 에게 \"이 사진은 고양이\" 라고 정답을 붙여 주는 작업은 ○○링이다.", "라벨", 0, "샘플", "모델", "필터"),
                    new Question("얼굴 인식이나 사물 인식은 AI 가 ○○○를 보고 판단하는 기술이다.", "이미지", 0, "소리", "냄새", "온도"),
                    new Question("AI 로 스스로 날아다니며 촬영과 배달을 하는 무인 비행기는?", "드론", 0, "로켓", "헬기", "위성") } } },
                { "Basket_A09", new Stage { rideName = "바구니", questions = new[] {
                    new Question("2016년 알파고가 이세돌 9단과 겨룬 종목은?", "바둑", 0, "체스", "장기", "오목"),
                    new Question("AI \"제미나이(Gemini)\" 를 만든 회사는?", "구글", 0, "애플", "삼성", "테슬라"),
                    new Question("\"○○야, 노래 틀어 줘\" 라고 부르는 KT 의 AI 스피커 이름은?", "지니", 1, "시리", "빅스비", "알렉사") } } },
                { "Carousel_A13", new Stage { rideName = "회전목마", questions = new[] {
                    new Question("내일 기온이나 집값처럼 숫자를 맞히는 문제는 분류가 아니라 ○○다.", "회귀", 0, "군집", "생성", "번역"),
                    new Question("AI 에게 먹이기 전에 데이터를 깨끗하게 다듬는 준비 작업은?", "전처리", 0, "후처리", "재학습", "추론"),
                    new Question("음성 인식은 AI 가 사람의 ○○○를 알아듣는 기술이다.", "목소리", 0, "발자국", "표정", "손글씨"),
                    new Question("알파고를 만든 회사 이름은 \"딥○○○\" 다.", "딥마인드", 1, "딥러닝", "딥블루", "딥페이크") } } },
            };
        }

        void Awake() { Instance = this; BuildStages(); }

        /// <summary>켜는 순서를 바꿈. 진행은 처음부터</summary>
        public void SetOrder(string[] order) { rideOrder = order; BuildStages(); }

        void BuildStages()
        {
            var bank = Bank(); var list = new List<Stage>();
            foreach (var key in rideOrder)
            {
                Stage s;
                if (!bank.TryGetValue(key, out s)) { Debug.LogWarning("[LWRideMission] 문제가 없는 기구: " + key); continue; }
                s.key = key; list.Add(s);
            }
            Stages = list.ToArray();
        }

        void Start() { LocateRides(); UpdateGateText(); }

        // 기구 자리 재기. 씬에 없는 기구는 미션에서 뺌 (안 그러면 끝낼 수 없음)
        void LocateRides()
        {
            var list = new List<Stage>();
            foreach (var s in Stages)
            {
                var go = LWRideMissionBuilder.FindRide(s.key);
                var rs = go ? go.GetComponentsInChildren<Renderer>() : new Renderer[0];
                if (rs.Length == 0) { Debug.LogWarning("[LWRideMission] 기구를 못 찾음 (미션에서 빠짐): " + s.key); continue; }
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                s.box = b; list.Add(s);
            }
            Stages = list.ToArray();
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>LWGame 이 퓨즈를 다 모았을 때 부름</summary>
        public void OnPowerRestored() { UpdateGateText(); }

        void UpdateGateText()
        {
            if (escapeGate) escapeGate.lockedMessage = "지하 통로 셔터가 내려져 있다. 퓨즈 {0}/{1} · 놀이기구 " + StartedCount + "/" + Stages.Length + " 가동";
        }

        // ------------------------------------------------------------------ 기구 앞에서 R
        Stage near;   // 지금 R 로 조작할 수 있는 기구 (없으면 null)

        // 아직 안 켠 기구 중 useDistance 안에서 가장 가까운 것. 범위가 겹치면 중심이 가까운 쪽
        Stage Nearest(Vector3 p)
        {
            Stage best = null; float bestScore = float.MaxValue;
            foreach (var s in Stages)
            {
                if (s.started) continue;
                Vector3 edge = s.box.ClosestPoint(p) - p, mid = s.box.center - p; edge.y = 0f; mid.y = 0f;
                float d = edge.magnitude;
                if (d > useDistance) continue;
                float score = d + mid.magnitude * 0.001f;
                if (score < bestScore) { bestScore = score; best = s; }
            }
            return best;
        }

        /// <summary>지금 켜야 하는 기구 (다 켰으면 null)</summary>
        public Stage NextStage { get { foreach (var s in Stages) if (!s.started) return s; return null; } }

        void Use(Stage s, Vector3 where)
        {
            var game = MarketGame.Instance;
            if (game == null || game.failed || game.finished || s.started) return;
            if (!Powered) { Say(string.Format("{0}에 전원이 없다. 전원 퓨즈 {1}/{2}", s.rideName, game.fuses, game.fusesNeeded)); return; }
            if (Time.time < lockUntil) { Say("보안 잠금 중… " + Mathf.CeilToInt(lockUntil - Time.time) + "초"); return; }
            if (s == NextStage) { StartRide(s); return; }
            // 순서가 틀림: 경보 → 괴물이 이 자리로, 잠깐 잠김
            lockUntil = Time.time + wrongLockSeconds;
            Beep(alarmClip ?? (alarmClip = LWUi.Beep(880f, 660f, 1.5f)), 0.8f);
            Alarm(where);
            Say("순서가 틀렸다! 경보가 울린다… 퀴즈 게시판을 다시 확인하자.", 5f);
        }

        void OnGUI()
        {
            if (near == null) return;
            var game = MarketGame.Instance; if (game == null) return;
            string msg = Powered ? "R : " + near.rideName + " 가동" : near.rideName + " · 전원 없음 (퓨즈 " + game.fuses + "/" + game.fusesNeeded + ")";
            var st = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(Screen.width / 2 - 250, Screen.height * 0.67f, 500, 40), msg, st);   // 탑승 안내(E : 탑승) 바로 아래
        }

        void StartRide(Stage s)
        {
            s.started = true;
            Beep(okClip ?? (okClip = LWUi.Beep(990f, 1320f, 0.3f)), 0.5f);
            RideDirector.ActivateRide(s.key);
            UpdateGateText();
            if (StartedCount < Stages.Length)
            {
                Say(s.rideName + " 가동 (" + StartedCount + "/" + Stages.Length + "). 다음 놀이기구로 가자.", 5f);
                return;
            }
            RideDirector.ActivateAll();   // 나머지 기구(열기구·풍차) + 공원 조명
            if (escapeGate) escapeGate.Open();
            Say(finishMessage, 7f);
        }

        static void Say(string text, float seconds = 3.5f)
        {
            if (MarketGame.Instance) MarketGame.Instance.Show(text, seconds);
            HudMessage.Show(text);
        }

        // ------------------------------------------------------------------ 경보·입력
        float lockUntil;
        AudioSource beep; AudioClip alarmClip, okClip;

        void Beep(AudioClip clip, float volume)
        {
            if (beep == null) { beep = gameObject.AddComponent<AudioSource>(); beep.playOnAwake = false; beep.spatialBlend = 0f; }
            beep.PlayOneShot(clip, volume);
        }

        void Alarm(Vector3 where)
        {
            if (alarmRadius <= 0f) return;
            foreach (var m in FindObjectsByType<BunnyMonster>(FindObjectsSortMode.None))
            {
                if (!m.isActiveAndEnabled || (m.transform.position - where).sqrMagnitude > alarmRadius * alarmRadius) continue;
                m.ReceiveDirectorHint(new DirectorHint
                {
                    ZoneName = "RideQuiz", ApproxPosition = where, SearchRadius = 8f, Type = HintType.LoudNoise,
                    Urgency = 1f, Description = "놀이기구 경보", Timestamp = Time.time
                });
            }
        }

        void Update()
        {
            // 기구 가까이서 R → 가동 (게시판 순서대로)
            near = null;
            var game = MarketGame.Instance; var player = MarketPlayer.Instance; var kb = Keyboard.current;
            if (game == null || game.failed || game.finished || player == null || PauseMenu.IsOpen) return;
            near = Nearest(player.transform.position);
            if (near != null && kb != null && kb.rKey.wasPressedThisFrame) Use(near, player.transform.position);
        }
    }
}
