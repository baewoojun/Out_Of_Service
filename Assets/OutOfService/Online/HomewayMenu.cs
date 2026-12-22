using UnityEngine;

namespace OutOfService
{
    public sealed partial class HomewayRoom
    {
        GUIStyle label, headline, button, field;
        static readonly Color ink = new(.95f,.94f,.88f);
        static readonly Color red = new(.63f,.135f,.12f);
        static readonly Color slate = new(.16f,.205f,.215f);
        static readonly Color paper = new(.048f,.062f,.07f,.985f);
        Font korean;
        void Styles()
        {
            if (label != null) return;
            korean = Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Arial"}, 24);
            label = new GUIStyle(GUI.skin.label) { font = korean, fontSize = 17, alignment = TextAnchor.MiddleLeft, normal = {textColor = ink} };
            headline = new GUIStyle(label) { fontSize = 32, fontStyle = FontStyle.Bold };
            button = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
            field = new GUIStyle(GUI.skin.textField) { font = korean, fontSize = 22, alignment = TextAnchor.MiddleCenter,
                normal = {textColor = Color.white, background = null}, focused = {textColor = Color.white, background = null} };
        }

        static void Fill(Rect r, Color c)
        {
            var saved = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = saved;
        }

        void Line(int x, int y, string message, int width = 650) => GUI.Label(new Rect(x,y,width,36), message, label);

        bool Press(int x, int y, int width, string message, bool primary = false, bool enabled = true)
        {
            var r = new Rect(x,y,width,48);
            Color tone = primary ? red : slate;
            if (enabled && r.Contains(Event.current.mousePosition)) tone = Color.Lerp(tone, ink, .15f);
            Fill(r, enabled ? tone : new Color(.1f,.11f,.12f));
            GUI.enabled = enabled;
            bool pressed = GUI.Button(r, message, button);
            GUI.enabled = true;
            return pressed;
        }

        void OnGUI()
        {
            if (GameFlow.IsLoading || phase == Phase.Leaving || PauseMenu.IsOpen || MarketSettings.IsOpen) return;
            Styles();
            var matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1440f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1440 * scale)/2, (Screen.height - 900 * scale)/2), Quaternion.identity, Vector3.one * scale);
            GUI.depth = -200;
            try
            {
                if (phase == Phase.Running)
                {
                    Fill(new Rect(28,26,480,52), new Color(.025f,.04f,.055f,.78f));
                    string task = !Alive(me) ? "탈락  ·  팀의 결과 대기" : Hunter(me) ?
                        (Time.realtimeSinceStartup < liveTime + 4f ? "준비 중  ·  잠시 후 공격 가능" :
                        Time.realtimeSinceStartup < nextHit[me] ? "공격 회복 중" : "추격자  ·  왼쪽 클릭으로 붙잡기") :
                        MarketFusePuzzle.Instance.Installed ? "정문으로 탈출" : $"전원 퓨즈  {MarketGame.Instance.fuses}/3";
                    Line(44,34,$"{me+1}번   /   생존 {Count(Survivors)}명    ·    {task}");
                    if (!Alive(me) && Press(28,88,180,"방 나가기")) Leave();
                    return;
                }
                GUI.BeginGroup(new Rect(340, 132, 760, 636));
                Fill(new Rect(0,0,760,636),paper);
                Fill(new Rect(0,0,760,5),red);
                Line(44,25,"OUT OF SERVICE     /     HOMEWAY                                    ONLINE");
                string title = phase switch { Phase.Menu => "홈웨이  ·  멀티플레이", Phase.Connecting => "온라인 연결 중",
                    Phase.Lobby => versus ? "대전  /  참가 대기" : "협동  /  참가 대기", Phase.Loading => "매장 입장 대기",
                    _ => result == 1 ? "생존자 승리" : result == 2 ? "괴물 승리" : "연결 종료" };
                GUI.Label(new Rect(44,70,650,60), title, headline);
                Fill(new Rect(44,145,672,1),slate);
                if (phase == Phase.Menu)
                {
                    Line(44,167,"방 만들기    /    방장이 나가면 방이 종료됩니다.");
                    if (Press(44,220,326,"협동 방 만들기",true)) Connect(true,false);
                    if (Press(390,220,326,"대전 방 만들기",true)) Connect(true,true);
                    Line(44,280,"생존자 2~6명  ·  AI 괴물 2명");
                    Line(390,280,"생존자 1~6명  ·  괴물 1~2명",330);
                    Line(44,350,"초대받은 방 코드");
                    Fill(new Rect(44,396,435,52),slate);
                    codeInput = GUI.TextField(new Rect(52,398,419,48), codeInput, 12, field);
                    if (Press(496,398,220,"코드로 참가")) Connect(false,false);
                    Line(44,470,notice);
                }
                else if (phase == Phase.Lobby)
                {
                    Line(44,165,$"방 코드    {link.Code}      /     {Count(members)}명");
                    if (Press(536,157,180,"코드 복사")) GUIUtility.systemCopyBuffer = link.Code;
                    int row = 0;
                    for (int i = 0; i < Max; i++)
                    {
                        if (!Has(i)) continue;
                        int y = 210 + 30 * row++;
                        Line(44,y,$"{i+1}번   {(i == me ? "나" : "")}");
                        Line(245,y,Hunter(i) ? "괴물" : "생존자");
                        Line(545,y,i == 0 ? "방장" : (ready & Bit(i)) == 0 ? "대기 중" : "준비 완료");
                    }
                    if (versus && Press(44,460,286,Hunter(me) ? "생존자로 변경" : "괴물로 변경",false,
                        Hunter(me) || Count(hunters) < 2)) Choose(!Hunter(me),false);
                    if (Host)
                    {
                        if (Press(430,460,286,"게임 시작",true,CanStart)) Launch();
                    }
                    else if (Press(430,460,286,(ready & Bit(me)) == 0 ? "준비 완료" : "준비 취소",true))
                        Choose(Hunter(me),(ready & Bit(me)) == 0);
                    Line(320,551,versus ? "각 팀 1명 이상  ·  전원 준비 후 시작" : "생존자 2~6명  ·  전원 준비 후 시작",400);
                }
                else if (phase == Phase.Connecting) Line(44,195, link?.Stage + " 중…");
                else if (phase == Phase.Loading) Line(44,195, "모든 참가자가 매장에 들어올 때까지 기다려 주세요.");
                else Line(44,195,result == 1 ? "정문 탈출에 성공했거나 모든 괴물이 떠났습니다." :
                    result == 2 ? "남아 있는 생존자가 없습니다." : notice);
                if (Press(44,545,225, inMap || link == null ? "타이틀로" : "방 나가기"))
                {
                    if (inMap || link == null) Leave();
                    else { CloseLink(); phase = Phase.Menu; notice = ""; }
                }
                GUI.EndGroup();
            }
            finally { GUI.matrix = matrix; }
        }
    }
}
