using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OutOfService
{
    [DefaultExecutionOrder(-120)]
    public sealed partial class HomewayRoom : MonoBehaviour
    {
        const int Protocol = 0x48570101;
        enum Phase { Menu, Connecting, Lobby, Loading, Running, Result, Leaving }
        enum Op : byte { Hello, Lobby, Choice, Start, Loaded, Live, Pose, Frame, Use, Commit, Attack, Caught, End, Correct }
        const int Max = HomewayLink.Capacity;
        static HomewayRoom room;
        internal static bool Active => room;
        internal static bool Online => room && room.inMap;
        internal static bool CanAct => !Online || (room.phase == Phase.Running && room.Alive(room.me));
        internal static bool IsHunter => Online && room.Hunter(room.me);
        internal static int Shift => room.seed;
        bool inMap, previousBackground;
        HomewayLink link;
        CanvasGroup titleScreen;
        Phase phase;
        int me, members, hunters, ready, loaded, seed, result;
        bool versus, initialized;
        float deadline;
        string codeInput = "", notice = "";
        readonly float[] pending = new float[Max];
        bool Host => link != null && link.Host;
        static int Bit(int i) => 1 << i;
        bool Has(int i) => (members & Bit(i)) != 0;
        bool Hunter(int i) => (hunters & Bit(i)) != 0;
        bool Alive(int i) => Has(i) && (dead & Bit(i)) == 0;
        static int Count(int mask)
        {
            int n = 0;
            for (; mask != 0; mask &= mask - 1) ++n;
            return n;
        }
        int Survivors => members & ~hunters & ~dead;
        bool CanStart => Host && phase == Phase.Lobby && Count(members) >= 2 &&
            (ready | 1) == members && Count(Survivors) is >= 1 and <= 6 &&
            (!versus ? hunters == 0 : Count(hunters) is >= 1 and <= 2);

        internal static void Open(CanvasGroup screen)
        {
            if (room || GameFlow.IsLoading || TesterTrainer.IsOpen) return;
            room = new GameObject("홈웨이 온라인").AddComponent<HomewayRoom>();
            DontDestroyOnLoad(room.gameObject);
            room.titleScreen = screen;
            room.previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            if (screen) { screen.interactable = false; screen.blocksRaycasts = false; screen.alpha = 0; }
        }

        async void Connect(bool host, bool pvp)
        {
            if (phase != Phase.Menu) return;
            string code = codeInput.Trim().ToUpperInvariant();
            if (!host && (code.Length < 4 || code.Length > 12)) { notice = "방 코드를 확인해 주세요."; return; }
            notice = "";
            versus = pvp;
            members = host ? 1 : 0;
            hunters = ready = loaded = dead = result = 0;
            me = 0;
            phase = Phase.Connecting;
            deadline = Time.realtimeSinceStartup + 55;
            var channel = link = new HomewayLink();
            channel.Connected = Connected;
            channel.Disconnected = Disconnected;
            channel.Failure = Fail;
            channel.Received = Receive;
            try
            {
                string profile = "homeway";
#if HOMEWAY_PROFILE && !UNITY_EDITOR
                if (review) profile = host ? "homewaytest" : "homewayguest";
#endif
                await channel.Open(host, code, profile);
            }
            catch (Exception ex)
            {
                if (channel != link || !this) return;
                int reason = ex is Unity.Services.Core.RequestFailedException e ? e.ErrorCode : 0;
                Debug.LogWarning($"[Homeway] {channel.Stage} {ex.GetType().Name} {reason}");
                Fail(channel.Stage + " 실패  ·  " + (host ? "인터넷 연결을 확인해 주세요." : "코드와 방 상태를 확인해 주세요.") + "  " + reason);
            }
        }

        void Connected(int i)
        {
            if (Host)
            {
                if (inMap || (!versus && Count(members) >= 6)) { link.Drop(i); return; }
                pending[i] = Time.realtimeSinceStartup + 10;
            }
            else Send(0, Op.Hello, Protocol);
        }

        void Disconnected(int i)
        {
            if (!Host)
            {
                if (phase != Phase.Result) Fail("방장과의 연결이 종료됐습니다.");
                return;
            }
            pending[i] = 0;
            if (!Has(i)) return;
            members &= ~Bit(i);
            hunters &= members;
            ready &= members;
            loaded &= members;
            if (phase == Phase.Loading || phase == Phase.Running) RemoveActor(i);
            Roster();
            if (inMap) CheckEnd();
        }

        void CloseLink()
        {
            var old = link;
            link = null;
            old?.Dispose();
        }

        void Fail(string why)
        {
            notice = why;
            CloseLink();
            phase = inMap ? Phase.Result : Phase.Menu;
            if (inMap) { result = 3; Freeze(); }
        }

        internal static void Shutdown()
        {
            if (!room) return;
            var old = room;
            room = null;
            old.CloseLink();
            old.enabled = false;
            if (old.titleScreen)
            {
                old.titleScreen.alpha = 1;
                old.titleScreen.interactable = old.titleScreen.blocksRaycasts = true;
            }
            Application.runInBackground = old.previousBackground;
            Destroy(old.gameObject);
        }

        void OnDestroy()
        {
            CloseLink();
            if (korean) Destroy(korean);
            if (room == this) room = null;
        }
        void Leave()
        {
            if (!inMap) { Shutdown(); return; }
            CloseLink();
            phase = Phase.Leaving;
        }

        void Update()
        {
            if (phase == Phase.Leaving)
            {
                if (!GameFlow.IsLoading) GameFlow.ToTitle();
                return;
            }
            link?.Tick();
            float now = Time.realtimeSinceStartup;
            if (phase == Phase.Connecting)
            {
                if (Host && link.Bound) phase = Phase.Lobby;
                else if (now >= deadline) Fail("연결 시간이 초과됐습니다. 다시 시도해 주세요.");
            }
            if (Host)
                for (int i = 1; i < Max; i++)
                    if (pending[i] > 0 && now > pending[i]) link.Drop(i);
            if (phase == Phase.Loading)
            {
                if (!initialized && !GameFlow.IsLoading && MarketRenderPreparation.IsReady &&
                    SceneManager.GetActiveScene().name == GameFlow.FirstLevelScene)
                {
                    initialized = true;
                    try
                    {
                        InitWorld();
                        if (Host) loaded |= 1;
                        else Send(0, Op.Loaded, signature);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                        Fail("매장 정보를 불러오지 못했습니다.");
                        return;
                    }
                }
                if (Host && loaded == members)
                {
                    for (int i = 1; i < Max; i++)
                        if (Has(i) && checks[i] != signature)
                        {
                            Fail("참가자의 맵 또는 퓨즈 정보가 다릅니다. 같은 버전으로 접속해 주세요.");
                            return;
                        }
                    Broadcast(Op.Live);
                    Live();
                }
                else if (now > deadline) Fail("모든 참가자의 로딩이 끝나지 않았습니다.");
            }
            if (phase == Phase.Running) TickWorld(now);
            if (inMap && phase != Phase.Running && !GameFlow.IsLoading) Freeze();
#if HOMEWAY_PROFILE && !UNITY_EDITOR
            if (review) ReviewTick();
#endif
        }

        void Send(int i, Op op, int a = 0, int b = 0, int c = 0)
        {
            if (!link.Begin(i, (byte)op, true, out var w)) return;
            w.WriteInt(a); w.WriteInt(b); w.WriteInt(c);
            link.End(w, true);
        }

        void Broadcast(Op op, int a = 0, int b = 0, int c = 0)
        {
            for (int i = 1; i < Max; ++i) if (Has(i)) Send(i, op, a, b, c);
        }

        void Roster()
        {
            for (int i = 1; i < Max; ++i)
                if (Has(i)) Send(i, Op.Lobby, members | (hunters << 8) | (ready << 16), i, versus ? 1 : 0);
        }

        void Choose(bool hunt, bool prepared)
        {
            if (Host) SetChoice(0, hunt, false);
            else Send(0, Op.Choice, hunt ? 1 : 0, prepared ? 1 : 0);
        }

        void SetChoice(int i, bool hunt, bool prepared)
        {
            if (phase != Phase.Lobby || !Has(i)) return;
            if (hunt && (!versus || Count(hunters & ~Bit(i)) >= 2)) { Roster(); return; }
            hunters = (hunters & ~Bit(i)) | (hunt ? Bit(i) : 0);
            ready = (ready & ~Bit(i)) | (prepared ? Bit(i) : 0);
            Roster();
        }

        void Launch()
        {
            if (!CanStart) return;
            int next = UnityEngine.Random.Range(1, int.MaxValue);
            Broadcast(Op.Start, next);
            Begin(next);
        }

        void Begin(int value)
        {
            seed = value;
            phase = Phase.Loading;
            inMap = true;
            deadline = Time.realtimeSinceStartup + 150;
            GameFlow.StartGame();
        }

        void Live()
        {
            phase = Phase.Running;
            liveTime = Time.realtimeSinceStartup;
            controller.UnlockMovement(this);
            controller.UnlockLook(this);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Receive(int i, DataStreamReader r)
        {
            if (r.Length < 1) return;
            Op op = (Op)r.ReadByte();
            if (op == Op.Pose || op == Op.Frame)
            {
                if (phase != Phase.Running) return;
                if (Host && Has(i) && op == Op.Pose) ReceivePose(i, ref r);
                else if (!Host && op == Op.Frame) ReceiveFrame(ref r);
                return;
            }
            if (r.Length != 13) return;
            int a = r.ReadInt(), b = r.ReadInt(), c = r.ReadInt();
            if (Host)
            {
                if (!Has(i))
                {
                    if (op != Op.Hello || phase != Phase.Lobby || a != Protocol || (!versus && Count(members) >= 6)) { link.Drop(i); return; }
                    pending[i] = 0;
                    members |= Bit(i);
                    if (versus && Count(members & ~hunters) > 6) hunters |= Bit(i);
                    Roster();
                    return;
                }
                if (op == Op.Choice) SetChoice(i, a == 1, b == 1);
                if (op == Op.Loaded && phase == Phase.Loading) { checks[i] = a; loaded |= Bit(i); }
                if (phase != Phase.Running || !Alive(i)) return;
                if (op == Op.Use) Resolve(i, a, b);
                if (op == Op.Attack) Attack(i);
                return;
            }
            if (op == Op.Lobby && b is >= 1 and < Max && ((a & Bit(b)) != 0) && (a & 1) == 1)
            {
                if (inMap && me != b) return;
                int old = members;
                members = a & 255; hunters = (a >> 8) & members; ready = (a >> 16) & members;
                me = b; versus = c == 1;
                if (!inMap) phase = Phase.Lobby;
                else for (int k = 0; k < Max; k++) if ((old & Bit(k)) != 0 && !Has(k)) RemoveActor(k);
            }
            else if (op == Op.Start && phase == Phase.Lobby) Begin(a);
            else if (op == Op.Live && phase == Phase.Loading && initialized) Live();
            else if (op == Op.End && inMap) EndRound(a);
            else if (phase == Phase.Running)
            {
                if (op == Op.Commit) Apply(a, b, c);
                if (op == Op.Caught && a is >= 0 and < Max) Eliminate(a);
                if (op == Op.Correct) Correct(a, b, c);
            }
        }

        void CheckEnd()
        {
            if (!Host || phase == Phase.Result) return;
            if (Survivors == 0) EndRound(2);
            else if (versus && hunters == 0) EndRound(1);
            else if (Count(members) < 2 && phase == Phase.Loading) EndRound(3);
        }

        void EndRound(int outcome)
        {
            if (phase == Phase.Result) return;
            if (Host) Broadcast(Op.End, outcome);
            phase = Phase.Result;
            result = outcome;
            Freeze();
        }
    }
}
