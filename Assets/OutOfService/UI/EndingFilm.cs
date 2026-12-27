using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace OutOfService
{
    // 마지막 맵(대학교)을 빠져나온 뒤의 엔딩 영상. FinalEnding 이 부른다.
    //   탈출해서 며칠 뒤 평소의 마트로 돌아온 줄 알았는데, 불이 깜빡이고 모든 것이 다시 시작된다.
    //   - 그림은 Resources/Ending/UniversityFilm, 소리는 Resources/Ending/UniversityFilmSound. 둘은 0초가 같다.
    //   - 영상에는 글이 없다. 자막·"며칠 뒤"·마지막 문장은 아래 표(Lines)의 시각에 맞춰 여기서 그린다.
    //     그래서 문장을 고칠 때 영상을 다시 만들지 않아도 되고, 영어(LocTable)로도 나온다.
    //   - 그림은 스스로 실제 시간에 맞춰 흐른다. 글과 그림은 소리에 맞춘다 (조금 어긋나면 그림을 눈에 안 띄게 빠르거나 느리게 돌린다).
    //   - 영상 파일이 없거나 틀 수 없는 컴퓨터에서는 Shown 이 false 로 끝나고, FinalEnding 이 글로 된 엔딩을 보여 준다.
    internal sealed class EndingFilm : MonoBehaviour
    {
        const string PicturePath = "Ending/UniversityFilm", SoundPath = "Ending/UniversityFilmSound";
        // 글꼴 파일(NotoSansKR.ttf) 안에 든 보통·중간 굵기. 메뉴가 쓰는 'NotoSansKR SDF' 는 가장 가는 굵기라 밝은 장면 위에서 안 읽힌다
        // 중간 굵기의 재질에는 글자 둘레에 번지는 그림자가 들어 있다 (밝은 바닥 위의 자막·안내용)
        const string RegularFont = "Ending/FilmFontRegular", MediumFont = "Ending/FilmFontMedium";
        const float Length = 69f;                     // 영상 길이 (초)
        const float Width = 1920f, Height = 1080f;    // 아래 자리·크기는 모두 이 화면 기준

        enum Kind { Day, Subtitle, Goal, Fuses, Ended, Restart, Under }

        // 화면에 뜨는 글: 시작·끝 시각(초), 켜지고 꺼지는 데 걸리는 시간, 글, 말하는 사람
        sealed class Line
        {
            public readonly Kind kind; public readonly float from, to, fadeIn, fadeOut; public readonly string text, who; public readonly float[] steps;
            public Line(Kind kind, float from, float to, float fadeIn, float fadeOut, string text, string who = null, float[] steps = null)
            { this.kind = kind; this.from = from; this.to = to; this.fadeIn = fadeIn; this.fadeOut = fadeOut; this.text = text; this.who = who; this.steps = steps; }
        }

        static readonly Line[] Lines =
        {
            new Line(Kind.Day,       7.75f,  9.70f, 0.50f, 0.45f, "며칠 뒤"),
            new Line(Kind.Subtitle, 15.00f, 17.70f, 0.20f, 0.30f, "왕만두 시식하고 가세요~", "점원"),
            new Line(Kind.Subtitle, 23.50f, 26.00f, 0.20f, 0.30f, "감사합니다. 또 오세요.", "점원"),
            // '|' 로 나눈 토막이 steps 의 시각마다 하나씩 더 나온다 (영어 번역도 토막 수가 같아야 한다)
            new Line(Kind.Subtitle, 39.42f, 41.30f, 0f,    0f,    "어디| 가요...| 손님...|?", null, new[] { 39.62f, 40.00f, 40.72f }),
            new Line(Kind.Fuses,    55.70f, 59.40f, 0.60f, 0f,    "퓨즈 0 / 3"),
            new Line(Kind.Goal,     56.00f, 59.40f, 0.25f, 0f,    "출구를 열 방법을 찾아라."),
            new Line(Kind.Ended,    60.00f, 61.95f, 0.35f, 0f,    "서비스가 종료되었습니다."),
            new Line(Kind.Restart,  62.20f, 63.95f, 0f,    0f,    "서비스를 다시 시작합니다."),
            new Line(Kind.Under,    65.30f, 68.80f, 0.90f, 0.90f, "서비스 종료"),   // 'OUT OF SERVICE' 제목 아래. 영어에서는 같은 말이라 뺀다
        };

        // 문장이 바뀌는 순간(61.95~62.2초)에는 고장 난 화면처럼 두 문장이 번갈아 튄다. -1 = 빈 화면
        const float GlitchFrom = 61.95f, GlitchTo = 62.2f;
        static readonly int[] Glitch = { -1, 0, 1, -1, 0, -1, 1, -1 };

        /// <summary>영상이 화면에 나온 적이 있는지. false 로 끝났으면 틀지 못한 것</summary>
        public bool Shown { get; private set; }
        /// <summary>지금 영상 속 시각 (초)</summary>
        public float Now { get; private set; }
        /// <summary>영상 소리. 맵의 소리를 끌 때 이것은 남겨 둔다</summary>
        public AudioSource Sound { get; private set; }

        VideoPlayer player;
        RenderTexture screen;
        RawImage picture;
        CanvasGroup group;
        RectTransform stage;
        TextMeshProUGUI day, subtitle, ended, restart, under, hint;
        Text goal, fuses;
        Image goalPanel, endedGlow, restartGlow;
        readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();   // 코드로 만든 그림 (끝나면 지운다)
        bool failed, chasing, away;
        bool front = true;     // 게임 창이 앞에 있는지
        long lastFrame = -1;   // 지금 화면에 있는 장면 번호
        float still;           // 그 장면이 머문 시간
        readonly StringBuilder text = new StringBuilder();

        /// <summary>영상 파일이 게임에 들어 있으면 만들어 두고, 없으면 null</summary>
        public static EndingFilm Create(RectTransform canvas, TMP_FontAsset font)
        {
            var clip = Resources.Load<VideoClip>(PicturePath);
            if (!clip) return null;
            var go = new GameObject("Film", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var film = go.AddComponent<EndingFilm>();
            TMP_FontAsset regular = Resources.Load<TMP_FontAsset>(RegularFont), medium = Resources.Load<TMP_FontAsset>(MediumFont);
            film.Build(clip, regular ? regular : font, medium ? medium : font);
            return film;
        }

        void Build(VideoClip clip, TMP_FontAsset regular, TMP_FontAsset medium)
        {
            stage = (RectTransform)transform;
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(Width, Height);
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = group.interactable = false;

            screen = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32) { name = "Ending film" };
            var active = RenderTexture.active;
            RenderTexture.active = screen;
            GL.Clear(false, true, Color.black);
            RenderTexture.active = active;
            picture = Node("Picture", 0f, 0f, Width, Height).AddComponent<RawImage>();
            picture.texture = screen;
            picture.raycastTarget = false;

            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.source = VideoSource.VideoClip;
            player.clip = clip;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = screen;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.isLooping = false;
            player.skipOnDrop = true;
            player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;   // 엔딩 동안 게임 시간은 멈춰 있다
            player.errorReceived += (_, message) => { failed = true; Debug.LogWarning("[EndingFilm] 영상을 틀지 못함: " + message); };
            player.Prepare();   // 화면이 잠기는 동안 미리 준비한다

            Sound = gameObject.AddComponent<AudioSource>();
            Sound.clip = Resources.Load<AudioClip>(SoundPath);
            Sound.playOnAwake = false;
            Sound.loop = false;
            Sound.spatialBlend = 0f;
            Sound.priority = 0;
            Sound.ignoreListenerPause = true;   // 맵의 소리는 멈춰 두고 영상 소리만 들리게
            Sound.bypassEffects = Sound.bypassListenerEffects = Sound.bypassReverbZones = true;

            day = Label("Day", regular, 52f, new Color(0.10f, 0.10f, 0.11f), 0f, 27f);
            subtitle = Label("Subtitle", medium, 40f, new Color(0.97f, 0.97f, 0.95f), -415f, 0f);
            subtitle.alignment = TextAlignmentOptions.Baseline;
            endedGlow = Glow("Ended glow", new Color32(23, 22, 19, 255));
            ended = Label("Ended", regular, 50f, new Color(0.86f, 0.85f, 0.80f), 0f, 6f);
            restartGlow = Glow("Restart glow", new Color32(35, 26, 17, 255));
            restart = Label("Restart", regular, 50f, new Color(0.90f, 0.87f, 0.80f), 0f, 6f);
            under = Label("Under", regular, 44f, new Color(0.80f, 0.78f, 0.72f), -104f, 77f);
            hint = Label("Hint", medium, 26f, new Color(0.95f, 0.94f, 0.90f, 0f), -396f, 0f);
            hint.alignment = TextAlignmentOptions.BottomRight;
            hint.text = Loc.T("Space  건너뛰기");

            // 다시 시작된 게임의 화면 표시 두 줄 (GameHUD 와 같은 글꼴·색·자리). 나머지 그림은 영상에 들어 있다
            goalPanel = Sliced("Goal", 32, 11, (x, y) => new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * RoundedCorner(x, y))));
            goalPanel.rectTransform.anchoredPosition = new Vector2(0f, 447f);
            goal = HudLabel("Goal text", 0f, 447f, TextAnchor.MiddleCenter);
            fuses = HudLabel("Fuses", 780f - 200f, 478f, TextAnchor.MiddleRight);

            foreach (var line in Lines) Write(line);
            Draw(-1f);
        }

        void OnDestroy()
        {
            if (player) player.Stop();
            foreach (var thing in made) if (thing) Destroy(thing);
            if (screen) { screen.Release(); Destroy(screen); }
        }

        /// <summary>영상을 처음부터 끝까지 보여 준다. skip 이 true 가 되면 짧게 어두워지며 끝난다</summary>
        public IEnumerator Run(Func<bool> skip)
        {
            Fit();
            for (float t = 0f; !player.isPrepared && !failed && t < 10f; t += Step()) yield return null;
            if (player.isPrepared && !failed)
            {
                player.Play();
                for (float t = 0f; player.frame < 0 && !failed && t < 5f; t += Step()) yield return null;
            }
            if (failed || player.frame < 0)
            {
                Debug.LogWarning("[EndingFilm] 영상 준비가 안 되어 글 엔딩으로 넘어감");
                player.Stop();
                yield break;
            }

            Shown = true;
            Now = (float)player.time;   // 첫 장면이 나오기까지 영상 시계가 조금 먼저 가 있을 수 있다
            Hear();
            bool listen = Sound.clip;   // 소리를 기준 시계로 쓰는지
            float heard = -1f, stuck = 0f, silent = 0f, opened = 0f;
            int back = 0;
            while (Now < Length && !failed && !skip())
            {
                if (away)
                {
                    // 돌아온 첫 프레임에는 나가 있던 시간이 한꺼번에 들어올 수 있어, 두 프레임을 보낸 뒤에 잇는다
                    back = front || Application.isFocused ? back + 1 : 0;
                    if (back > 2)
                    {
                        back = 0;
                        away = false;
                        player.Play();
                        Now = (float)player.time;
                        Hear();
                    }
                    yield return null;
                    continue;
                }
                float dt = Step();
                Now += dt;
                if (listen && Sound.isPlaying)
                {
                    // 소리 위치는 0.02초쯤씩 끊겨 늘어나므로 그 사이는 시간으로 메우고, 크게 다르면 소리를 따른다
                    float at = Sound.time;
                    stuck = at == heard ? stuck + dt : 0f;
                    heard = at;
                    if (stuck > 1f) listen = false;   // 소리 장치가 멈춤 → 시간만으로 이어 간다
                    else Now = Mathf.Abs(at - Now) > 0.12f ? at : Mathf.MoveTowards(Now, at, 0.003f);
                }
                else if (listen && Now < Sound.clip.length - 1f && (silent += dt) > 0.5f)
                {
                    silent = 0f;   // 이어폰을 꽂거나 빼면 소리 장치가 바뀌며 소리가 끊긴다 → 지금 자리에서 다시 튼다
                    Now = (float)player.time;
                    Hear();
                }
                Follow(dt);
                Fit();
                opened += dt;
                group.alpha = Mathf.Clamp01(opened / 0.4f);
                Draw(Now);
                // 영상으로 만들 때 빨강과 파랑이 2% 세게 들어가 되돌린다. 새하얀 화면(며칠 뒤)은 그대로 둔다
                float k = 1f - 0.02f * (1f - Smooth(4.6f, 5.6f, Now) + Smooth(9.9f, 10.4f, Now));
                picture.color = new Color(k, 1f, k);
                yield return null;
            }

            float volume = Sound.volume, alpha = group.alpha;
            for (float t = 0f; t < 0.4f && Now < Length; t += Step())
            {
                group.alpha = alpha * (1f - t / 0.4f);
                Sound.volume = volume * (1f - t / 0.4f);
                yield return null;
            }
            group.alpha = 0f;
            Sound.Stop();
            player.Stop();
        }

        /// <summary>오른쪽 아래의 건너뛰기 안내를 서서히 켜거나 끈다 (FinalEnding 이 매 프레임 부른다)</summary>
        public void ShowHint(bool on) => Alpha(hint, Mathf.MoveTowards(hint.color.a, on ? 1f : 0f, Time.unscaledDeltaTime * 5f));

        // 소리를 지금 자리(Now)부터 튼다
        void Hear()
        {
            if (!Sound.clip) return;
            Sound.Stop();
            Sound.timeSamples = Mathf.Clamp((int)(Now * Sound.clip.frequency), 0, Sound.clip.samples - 1);
            Sound.Play();
        }

        // 그림이 소리와 0.1초 넘게 어긋난 채로 흐르면 거의 맞을 때까지 그림을 조금 빠르거나 느리게 돌린다.
        // 컴퓨터가 잠깐 멈췄던 직후에는 그림이 다음 기준 장면에서 스스로 맞춘다(그동안 장면 번호가 안 바뀐다). 그때는 건드리지 않는다.
        // player.time 을 바꿔 자리를 옮기는 방법은 쓰지 않는다 (편집기 시험에서 그 순간 프로그램이 멈췄다)
        void Follow(float dt)
        {
            still = player.frame == lastFrame ? still + dt : 0f;
            lastFrame = player.frame;
            if (still > 0.2f || !player.canSetPlaybackSpeed) return;
            float off = (float)player.time - Now;
            chasing = Mathf.Abs(off) > (chasing ? 0.03f : 0.1f);
            float speed = !chasing ? 1f : off > 0f ? 0.9f : 1.1f;
            if (player.playbackSpeed != speed) player.playbackSpeed = speed;
        }

        // 다른 창으로 나가 있는 동안에는 그림과 소리를 함께 멈춘다 (한쪽만 앞서가지 않게)
        void OnApplicationFocus(bool focused)
        {
            front = focused;
            if (focused || away || !Shown || Application.runInBackground) return;
            away = true;   // 다시 잇는 것은 Run 이 한다
            player.Pause();
            Sound.Pause();
        }

        // 화면 비율이 16:9 가 아니면 위아래나 양옆을 검게 남긴다
        void Fit()
        {
            var size = ((RectTransform)stage.parent).rect.size;
            float k = Mathf.Min(size.x / Width, size.y / Height);
            if (k > 0f) stage.localScale = new Vector3(k, k, 1f);
        }

        // 창을 벗어났다 돌아온 프레임은 길 수 있으니, 그 한 프레임에 연출이 통째로 넘어가지 않게 막는다
        static float Step() => Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        static float Smooth(float from, float to, float now) => to <= from ? (now >= from ? 1f : 0f) : Mathf.SmoothStep(0f, 1f, (now - from) / (to - from));

        // ── 글 ──

        Graphic Of(Kind kind) => kind switch
        {
            Kind.Day => day, Kind.Subtitle => subtitle, Kind.Goal => goal, Kind.Fuses => fuses, Kind.Ended => ended, Kind.Restart => restart, _ => under,
        };

        // 한 번 정해지면 안 바뀌는 글은 미리 넣어 둔다 (자막은 그때그때 바뀐다)
        void Write(Line line)
        {
            if (line.kind == Kind.Subtitle) return;
            string words = Loc.T(line.text);
            if (Of(line.kind) is TMP_Text tmp) tmp.text = words;
            else ((Text)Of(line.kind)).text = words;
            if (line.kind == Kind.Goal) goalPanel.rectTransform.sizeDelta = new Vector2(goal.preferredWidth + 44f, 42f);
            if (line.kind == Kind.Ended) endedGlow.rectTransform.sizeDelta = new Vector2(ended.preferredWidth + 130f, 150f);
            if (line.kind == Kind.Restart) restartGlow.rectTransform.sizeDelta = new Vector2(restart.preferredWidth + 130f, 150f);
        }

        void Draw(float now)
        {
            int frame = (int)(now * 30f);
            float subtitleAlpha = 0f;
            foreach (var line in Lines)
            {
                bool on = now >= line.from && now < line.to;
                float a = on ? Smooth(line.from, line.from + line.fadeIn, now) * (line.fadeOut > 0f ? 1f - Smooth(line.to - line.fadeOut, line.to, now) : 1f) : 0f;
                switch (line.kind)
                {
                    case Kind.Subtitle:
                        if (!on) continue;
                        subtitleAlpha = a;
                        string words = Speech(line, now);
                        if (subtitle.text != words) subtitle.text = words;
                        continue;
                    case Kind.Fuses: if (now > 57.05f && now < 57.28f) a *= 0.55f; break;   // 불이 끊기는 순간 화면 표시도 같이 흐려진다
                    case Kind.Ended: if (frame % 7 == 0) a *= 0.94f; break;
                    case Kind.Restart: a *= 1f - 0.35f * Mathf.Exp(-(now - line.from) * 5f) * (frame % 2) - (frame % 9 == 0 ? 0.05f : 0f); break;
                    case Kind.Under: if (Loc.IsEnglish) a = 0f; break;
                }
                Alpha(Of(line.kind), a);
                if (line.kind == Kind.Goal) goalPanel.color = new Color(0.04f, 0.04f, 0.05f, 0.55f * a);
            }
            Alpha(subtitle, subtitleAlpha);

            float x = 0f;
            if (now >= GlitchFrom && now < GlitchTo)
            {
                int j = (int)((now - GlitchFrom) * 30f), which = Glitch[j % Glitch.Length];
                float a = 0.55f + 0.4f * (j % 2);
                Alpha(ended, which == 0 ? a : 0f);
                Alpha(restart, which == 1 ? a : 0f);
                x = (j * 37 % 29) - 14f;
            }
            Alpha(endedGlow, ended.color.a);
            Alpha(restartGlow, restart.color.a);
            ended.rectTransform.anchoredPosition = restart.rectTransform.anchoredPosition = new Vector2(x, 0f);
        }

        static void Alpha(Graphic graphic, float a)
        {
            var c = graphic.color;
            if (Mathf.Approximately(c.a, a)) return;
            c.a = a;
            graphic.color = c;
        }

        // 자막 한 줄. 아직 안 나온 토막은 자리만 차지하게 투명하게 둔다 (글이 늘어날 때 앞부분이 밀리지 않게)
        string Speech(Line line, float now)
        {
            text.Clear();
            if (line.who != null) text.Append("<size=74%><color=#FACC6B>").Append(Loc.T(line.who)).Append("</color></size><space=26>");
            else text.Append("<size=110%><color=#F2EDE6>");   // 누가 하는지 알 수 없는 말
            string words = Loc.T(line.text);
            if (line.steps == null) return text.Append(words).ToString();
            int shown = 1;
            foreach (float step in line.steps) if (now >= step) shown++;
            int part = 1;
            foreach (char c in words)
            {
                if (c != '|') { text.Append(c); continue; }
                if (part++ == shown) text.Append("<alpha=#00>");
            }
            return text.ToString();
        }

        // ── 만들기 ──

        GameObject Node(string name, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return go;
        }

        TextMeshProUGUI Label(string name, TMP_FontAsset font, float size, Color color, float y, float spacing)
        {
            var tmp = Node(name, 0f, y, 1760f, 200f).AddComponent<TextMeshProUGUI>();
            if (font) { tmp.font = font; tmp.fontSharedMaterial = font.material; }
            tmp.fontSize = size;
            tmp.characterSpacing = spacing;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            return tmp;
        }

        Text HudLabel(string name, float x, float y, TextAnchor anchor)
        {
            var label = Node(name, x, y, 400f, 33f).AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 21;
            label.color = new Color(0.93f, 0.92f, 0.88f);
            label.alignment = anchor;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            var drop = label.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0f, 0f, 0f, 0.6f);
            drop.effectDistance = new Vector2(1f, -1f);
            return label;
        }

        // 검은 화면의 문장 뒤에 옅게 번지는 빛. 색이 아주 어두워 꼭짓점 색으로는 뭉개지므로 그림에 바로 칠한다
        Image Glow(string name, Color32 color)
        {
            return Sliced(name, 150, 74, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y);
                float a = 0.9f * Mathf.Exp(-d * d / 530f) + 0.1f * Mathf.Exp(-d * d / 2000f);
                return new Color32(color.r, color.g, color.b, (byte)Mathf.RoundToInt(255f * a * (1f - Smooth(55f, 74f, d))));
            });
        }

        // 모서리 9 의 둥근 판 (GameHUD 의 안내 판과 같은 모양)
        static float RoundedCorner(float x, float y)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x) - 7f), dy = Mathf.Max(0f, Mathf.Abs(y) - 7f);
            return Mathf.Clamp01(9.5f - Mathf.Sqrt(dx * dx + dy * dy));
        }

        // 가운데만 늘어나는 네모 그림을 코드로 그린다. paint 는 그림 가운데에서 잰 자리(픽셀)를 받아 색을 준다
        Image Sliced(string name, int size, int border, Func<float, float, Color32> paint)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Ending " + name, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = paint(x + 0.5f - size / 2f, y + 0.5f - size / 2f);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            made.Add(sprite);
            made.Add(texture);
            var image = Node(name, 0f, 0f, size, size).AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }
    }
}
