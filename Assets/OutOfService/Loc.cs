using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 언어 지원 (한국어 / 영어). 게임 문구는 코드·씬에 한국어로 적혀 있고, 화면에 내보내는 길목에서 Loc.T(한국어) 로 바꾼다.
    ///   - 한국어일 때는 받은 문구를 그대로 돌려준다.
    ///   - 영어일 때는 번역표(LocTable)에서 찾는다: 통째로 같은 문구 → 숫자·이름이 끼는 문구(패턴) → 없으면 한국어 그대로.
    ///   - "[E] 줍기" 같은 안내는 앞의 키 표시를 떼고 찾는다.
    /// 번역이 빠진 문구는 에디터·개발 빌드에서 (저장 폴더)/untranslated.txt 에 한 번씩 적힌다 → 번역표에 채워 넣으면 됨.
    /// 언어는 설정 메뉴(소리 · 기타 탭)에서 고른다. 처음 실행은 PC 언어를 따른다 (한국어가 아니면 영어).
    /// </summary>
    public static class Loc
    {
        public const int Auto = -1, Korean = 0, English = 1;

        static int cached = int.MinValue;
        static readonly HashSet<string> missing = new HashSet<string>();
        static readonly Dictionary<string, string> memo = new Dictionary<string, string>();

        /// <summary>지금 영어로 보여 주는지</summary>
        public static bool IsEnglish
        {
            get
            {
                int lang = Setting;
                if (lang == Auto) return Application.systemLanguage != SystemLanguage.Korean;
                return lang == English;
            }
        }

        static int Setting
        {
            get
            {
                var live = MarketSettings.Instance;
                if (live != null && live.Current != null) return live.Current.language;
                if (cached == int.MinValue)
                {
                    // 타이틀 화면처럼 설정 관리자가 아직 없을 때: 저장된 설정 파일에서 읽는다
                    string path = Path.Combine(Application.persistentDataPath, "market-settings-v1.json");
                    cached = MarketSettingsStore.Load(path, out _).language;
                }
                return cached;
            }
        }

        /// <summary>설정을 저장·적용한 뒤 부른다 (타이틀에서 읽어 둔 값을 버림)</summary>
        public static void Refresh() { cached = int.MinValue; memo.Clear(); }

        /// <summary>한국어 문구를 지금 언어로</summary>
        public static string T(string ko)
        {
            if (string.IsNullOrEmpty(ko) || !IsEnglish || !HasKorean(ko)) return ko;
            if (memo.TryGetValue(ko, out var done)) return done;
            string result = Translate(ko);
            if (memo.Count > 4000) memo.Clear();   // 시간·숫자가 계속 바뀌는 문구가 쌓이지 않게
            memo[ko] = result;
            return result;
        }

        static string Translate(string ko)
        {
            if (LocTable.Exact.TryGetValue(ko, out var hit)) return hit;

            // "[E] 전원 퓨즈 줍기" → 키 표시는 두고 뒤만 번역
            if (ko.Length > 3 && ko[0] == '[')
            {
                int close = ko.IndexOf("] ", System.StringComparison.Ordinal);
                if (close > 0 && close < 24)
                {
                    string rest = ko.Substring(close + 2);
                    string translated = Translate(rest);
                    if (!ReferenceEquals(translated, rest)) return ko.Substring(0, close + 2) + translated;
                    return ko;
                }
            }

            foreach (var p in LocTable.Patterns)
            {
                var m = p.regex.Match(ko);
                if (!m.Success) continue;
                // 패턴 안에 낀 이름(놀이기구·장소 등)도 번역표에 있으면 바꾼다
                return p.regex.Replace(ko, mm =>
                {
                    string s = p.english;
                    for (int g = mm.Groups.Count - 1; g >= 1; g--)
                    {
                        string v = mm.Groups[g].Value;
                        if (HasKorean(v) && LocTable.Exact.TryGetValue(v, out var name)) v = name;
                        s = s.Replace("$" + g, v);
                    }
                    return s;
                });
            }

            // 여러 줄 문구: 줄마다 따로 찾는다
            if (ko.IndexOf('\n') >= 0)
            {
                var lines = ko.Split('\n'); bool any = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    if (!HasKorean(lines[i])) continue;
                    string t = Translate(lines[i]);
                    if (!ReferenceEquals(t, lines[i])) { lines[i] = t; any = true; }
                }
                if (any) return string.Join("\n", lines);
            }

            Report(ko);
            return ko;
        }

        public static bool HasKorean(string s)
        {
            for (int i = 0; i < s.Length; i++) { char c = s[i]; if (c >= '가' && c <= '힣') return true; }
            return false;
        }

        static void Report(string ko)
        {
            if (!(Application.isEditor || Debug.isDebugBuild)) return;
            if (!missing.Add(ko) || missing.Count > 2000) return;
            try { File.AppendAllText(Path.Combine(Application.persistentDataPath, "untranslated.txt"), ko.Replace("\n", "\\n") + "\n"); }
            catch { /* 기록 실패는 무시 */ }
        }

        internal struct Pattern
        {
            public Regex regex; public string english;
            public Pattern(string ko, string en) { regex = new Regex(ko, RegexOptions.CultureInvariant); english = en; }
        }
    }
}
