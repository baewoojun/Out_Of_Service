using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace OutOfService.AI
{
    /// <summary>
    /// 이중 AI(관찰자 AI + 괴물 AI + 기믹 학습 기억) 실시간 확인 및 테스트용 디버그 오버레이.
    /// 게임 중 F10 키로 열고 닫는다 (에디터 / Development Build 전용).
    /// </summary>
    public class AlienAIDebugOverlay : MonoBehaviour
    {
        public bool visible = false;

        private GUIStyle _titleStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _btnStyle;
        private Vector2 _scroll;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindAnyObjectByType<AlienAIDebugOverlay>() != null) return;
            var go = new GameObject("[AlienAI Debug Overlay]");
            DontDestroyOnLoad(go);
            go.AddComponent<AlienAIDebugOverlay>();
        }
#endif

        private void Awake()
        {
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
            enabled = false;
#endif
        }

        private void Update()
        {
            if (TogglePressed())
            {
                visible = !visible;
            }
        }

        private static bool TogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f10Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F10);
#endif
        }

        private void OnGUI()
        {
            if (!visible) return;
            ObserverDirectorAI director = ObserverDirectorAI.Instance;
            if (director == null) return;

            EnsureStyles();

            float w = 410f;
            float h = Mathf.Min(600f, Screen.height - 32f);
            Rect panel = new Rect(Screen.width - w - 16f, 16f, w, h);

            Color prev = GUI.color;
            GUI.color = new Color(0.05f, 0.06f, 0.08f, 0.86f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = prev;

            GUILayout.BeginArea(new Rect(panel.x + 12f, panel.y + 10f, w - 24f, h - 20f));
            GUILayout.Label("Alien 이중 AI 모니터 (F10 토글)", _titleStyle);
            _scroll = GUILayout.BeginScrollView(_scroll);

            // 1. 관찰자 AI 상태
            DirectorMenaceModel menace = director.MenaceModel;
            GUILayout.Label("■ 관찰자 AI (Observer Director)", _headerStyle);
            GUILayout.Label(string.Format("플레이어 구역: {0}", director.CurrentPlayerZoneName), _bodyStyle);
            if (menace != null)
            {
                GUILayout.Label(string.Format(
                    "페이싱: {0}  |  위협도: {1:0}/100  |  의심도: {2:0}/100",
                    PhaseToKorean(menace.Phase), menace.Menace, menace.SuspicionScore), _bodyStyle);
                DrawBar(menace.Menace / 100f, menace.Phase == DirectorPhase.Relief
                    ? new Color(0.25f, 0.7f, 0.9f)
                    : (menace.Phase == DirectorPhase.Peak ? new Color(0.95f, 0.28f, 0.22f) : new Color(0.95f, 0.72f, 0.2f)));
                if (menace.LeashIdleSeconds > 0f)
                {
                    GUILayout.Label(string.Format(
                        "목줄: 압박 없음 {0:0}s / {1:0}s (괴물 {2:0}m 밖)",
                        menace.TimeWithoutPressure, menace.EffectiveLeashIdleSeconds, menace.LeashDistance), _bodyStyle);
                }
            }

            if (director.HasLastHint)
            {
                GUILayout.Label("최근 힌트: " + director.LastHint.Description, _bodyStyle);
            }
            else
            {
                GUILayout.Label("최근 힌트: (없음)", _bodyStyle);
            }

            // 2. 괴물 AI 목록
            GUILayout.Space(8f);
            GUILayout.Label("■ 괴물 AI (Micro Agents)", _headerStyle);
            IReadOnlyList<IObserverControlledMonster> monsters = director.Monsters;
            if (monsters.Count == 0)
            {
                GUILayout.Label("등록된 괴물 없음", _bodyStyle);
            }
            else
            {
                Vector3 pPos = director.playerTransform != null ? director.playerTransform.position : Vector3.zero;
                for (int i = 0; i < monsters.Count; i++)
                {
                    IObserverControlledMonster m = monsters[i];
                    if (m == null || m.MonsterTransform == null) continue;
                    float d = director.playerTransform != null
                        ? Vector3.Distance(new Vector3(m.MonsterTransform.position.x, 0f, m.MonsterTransform.position.z),
                                           new Vector3(pPos.x, 0f, pPos.z))
                        : 0f;
                    GUILayout.Label(string.Format(
                        "- {0}: [{1}] ({2}, {3:0.1}m)",
                        m.MonsterName, m.CurrentStateName, m.NavigationModeName, d), _bodyStyle);
                }
            }

            // 3. 적응형 기믹 학습 현황
            GUILayout.Space(8f);
            GUILayout.Label("■ 기믹 학습 기억 (Adaptive Learning)", _headerStyle);
            if (director.learningMemory != null)
            {
                List<TacticMemorySnapshot> snaps = director.learningMemory.GetSnapshots();
                if (snaps.Count == 0)
                {
                    GUILayout.Label("아직 학습된 기믹 없음 (초반: 모든 기믹 100% 효과)", _bodyStyle);
                }
                else
                {
                    for (int i = 0; i < snaps.Count; i++)
                    {
                        TacticMemorySnapshot s = snaps[i];
                        GUILayout.Label(string.Format(
                            "- {0} ({1}회): {2} | 효과 {3:0}%",
                            s.TacticKey,
                            s.UseCount,
                            AdaptiveLearningModel.StageToKorean(s.Stage),
                            s.Effectiveness * 100f), _bodyStyle);
                    }
                }
            }

            // 4. 최근 힌트 로그
            if (director.RecentHintLogs.Count > 0)
            {
                GUILayout.Space(8f);
                GUILayout.Label("■ 최근 힌트 로그", _headerStyle);
                for (int i = director.RecentHintLogs.Count - 1; i >= 0; i--)
                {
                    GUILayout.Label(director.RecentHintLogs[i], _bodyStyle);
                }
            }

            // 5. 원클릭 시뮬레이션 테스트 버튼
            GUILayout.Space(10f);
            GUILayout.Label("■ 빠른 테스트 (학습/힌트 확인)", _headerStyle);
            if (director.playerTransform != null)
            {
                if (GUILayout.Button("플레이어 구역에 힌트 강제 발송", _btnStyle))
                {
                    director.ForceDispatchHintAt(director.playerTransform.position, HintType.LoudNoise, 0.85f);
                }
                if (GUILayout.Button("소음 유인 기믹 1회 시뮬레이션 (반복 시 면역 확인)", _btnStyle))
                {
                    Vector3 p = director.playerTransform.position;
                    Vector3 decoyPos = p + director.playerTransform.forward * 6f;
                    GimmickEvents.EmitSoundDecoy(decoyPos, 28f, "TestSoundDecoy", 7f, gameObject, p);
                }
                if (GUILayout.Button("퇴치 기믹 1회 시뮬레이션 (반복 시 돌파 확인)", _btnStyle))
                {
                    Vector3 p = director.playerTransform.position;
                    GimmickEvents.EmitRepel(p, 25f, "TestRepelDevice", 6f, gameObject, p);
                }
                if (director.learningMemory != null && GUILayout.Button("학습 기억 초기화", _btnStyle))
                {
                    director.learningMemory.ResetMemory();
                }
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;
            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.45f, 0.92f, 1f) } };
            _headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.4f) } };
            _bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = Color.white } };
            _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fixedHeight = 26 };
        }

        private static void DrawBar(float ratio01, Color fill)
        {
            Rect r = GUILayoutUtility.GetRect(10f, 12f, GUILayout.ExpandWidth(true));
            Color prev = GUI.color;
            GUI.color = new Color(0.15f, 0.17f, 0.2f, 1f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, (r.width - 2f) * Mathf.Clamp01(ratio01), r.height - 2f), Texture2D.whiteTexture);
            GUI.color = prev;
        }

        private static string PhaseToKorean(DirectorPhase p)
        {
            switch (p)
            {
                case DirectorPhase.BuildUp: return "긴장 고조(BuildUp)";
                case DirectorPhase.Peak: return "절정(Peak)";
                case DirectorPhase.Relief: return "이완/후퇴(Relief)";
                default: return p.ToString();
            }
        }
    }
}
