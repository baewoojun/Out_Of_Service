using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OutOfService
{
    /// <summary>
    /// 화면의 글자(UGUI Text · TextMeshPro)를 지금 언어로 바꿔 준다. 영어일 때만 일한다.
    /// 메뉴·HUD·결과 화면은 프리팹과 코드 여러 곳에서 한국어로 글자를 넣으므로, 그 자리마다 고치는 대신
    /// 화면에 그려지기 직전(LateUpdate)에 한국어가 남은 글자를 찾아 번역표(Loc.T)로 바꾼다.
    ///   - 글자 목록은 0.5초마다 다시 모은다 (새로 생긴 화면 포함, 꺼진 것도 포함).
    ///   - 매 프레임 바뀌는 글자(퓨즈 수 등)도 같은 프레임 안에 바뀌므로 한국어가 깜빡이지 않는다.
    ///   - 한 글자씩 찍히는 문구(사망·탈출 화면의 부제 등)는 통째로 맞지 않으므로 그 코드에서 미리 Loc.T 를 부른다.
    /// 씬에 붙일 필요 없음 (실행 때 자동 생성). 한국어로 되돌리면 이미 바뀐 글자는 그 화면이 다시 만들어질 때 돌아온다.
    /// </summary>
    public sealed class LocUI : MonoBehaviour
    {
        const float RescanSeconds = 0.5f;

        readonly List<TMP_Text> tmp = new List<TMP_Text>();
        readonly List<Text> ugui = new List<Text>();
        float nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<LocUI>() != null) return;
            var go = new GameObject("[Language]");
            DontDestroyOnLoad(go);
            go.AddComponent<LocUI>();
        }

        void LateUpdate()
        {
            if (!Loc.IsEnglish) return;
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + RescanSeconds;
                tmp.Clear(); ugui.Clear();
                tmp.AddRange(FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None));
                ugui.AddRange(FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            }
            for (int i = 0; i < tmp.Count; i++)
            {
                var t = tmp[i]; if (t == null) continue;
                string s = t.text;
                if (string.IsNullOrEmpty(s) || !Loc.HasKorean(s)) continue;
                string e = Loc.T(s);
                if (!ReferenceEquals(e, s) && e != s) t.text = e;
            }
            for (int i = 0; i < ugui.Count; i++)
            {
                var t = ugui[i]; if (t == null) continue;
                string s = t.text;
                if (string.IsNullOrEmpty(s) || !Loc.HasKorean(s)) continue;
                string e = Loc.T(s);
                if (!ReferenceEquals(e, s) && e != s) t.text = e;
            }
        }
    }
}
