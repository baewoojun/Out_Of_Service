#if HOMEWAY_PROFILE && !UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace OutOfService
{
    public sealed partial class HomewayRoom
    {
        // Two real Windows players, two anonymous profiles, no mock transport or simulated host replies.
        bool review, reviewHost, reviewPvp, wroteCode;
        string exchange;
        bool testPickup, testHide, observedHide;
        HideSpot testSpot;
        MarketInteractable testFuse;
        int step, previous = -1;
        float started, later;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void PlayerReview()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-homewayOnlineCheck");
            if (index < 0 || index + 2 >= args.Length || !Guid.TryParseExact(args[index+2],"N",out var id)) return;
            var menu = FindAnyObjectByType<TitleMenu>();
            if (!menu) { Debug.LogError("CHECK no TitleMenu"); Application.Quit(2); return; }
            var button = Array.Find(menu.GetComponentsInChildren<Button>(true), x => x.name == "Homeway Online");
            if (!button) { Debug.LogError("CHECK missing button"); Application.Quit(2); return; }
            button.onClick.Invoke();
            room.review = true;
            room.reviewHost = args[index+1].StartsWith("host");
            room.testPickup = args[index+1].EndsWith("pickup");
            room.testHide = args[index+1].EndsWith("hide");
            room.reviewPvp = args[index+1].EndsWith("pvp") || room.testHide;
            room.started = Time.realtimeSinceStartup;
            room.exchange = Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Logs/room-" + id.ToString("N")));
            Debug.Log($"CHECK title OK {Screen.width}x{Screen.height} host={room.reviewHost} pvp={room.reviewPvp}");
        }

        void ReviewSpawn(ref Vector3 point)
        {
            if (testPickup)
            {
                foreach (var item in fixtures)
                    if (item is MarketInteractable f && f.kind == MarketInteractable.Kind.Fuse && Mathf.Abs(f.transform.position.y) < 1)
                        testFuse = f;
                var p = testFuse.transform.position;
                p.y = .02f;
                point = FindFloor(p, p);
            }
            if (testHide)
            {
                Array.Sort(cover, (a,b) => string.CompareOrdinal(StableKey(a), StableKey(b)));
                foreach (var spot in cover)
                {
                    if (!spot.hidePoint || !spot.exitPoint || !spot.crouchBehindCover ||
                        Vector3.Distance(spot.hidePoint.position, spot.exitPoint.position) > 3) continue;
                    if (!MarketCheckpoint.StandingSpot(player,spot.exitPoint.position,out var at)) continue;
                    testSpot = spot;
                    point = at;
                    break;
                }
                if (!testSpot) throw new InvalidOperationException("No cover found");
            }
        }

        void ReviewCover(float now)
        {
            if (!Host)
            {
                if (step == 1 && now > liveTime + 1)
                {
                    bool entered = hiding.Enter(testSpot);
                    Debug.Log($"CHECK entered={entered} at={testSpot.hidePoint.position}");
                    step++;
                }
                if (step == 2 && now > liveTime + 8)
                {
                    hiding.Exit();
                    Debug.Log($"CHECK exited={!hiding.IsHidden}");
                    step++;
                }
                return;
            }
            if (now < liveTime + 3) return;
            var target = actors[1].p;
            controller.Teleport(target - Vector3.forward * .7f, Quaternion.identity);
            SampleMe();
            if (now < liveTime + 5) return;
            if (actors[1].Concealed && !observedHide)
            {
                observedHide = true;
                Attack(me);
                Debug.Log($"CHECK hidden={actors[1].Concealed} aliveAfterStrike={Alive(1)}");
            }
            if (now > liveTime + 9 && observedHide && !actors[1].Concealed)
            {
                Debug.Log("CHECK visible again");
                Attack(me);
            }
        }

        void ReviewTick()
        {
            float now = Time.realtimeSinceStartup;
            if ((int)phase != previous)
            {
                Debug.Log($"CHECK {phase} host={reviewHost} t={now - started:F1} {notice}");
                previous = (int)phase;
            }
            if (now - started > 145 || (phase == Phase.Menu && notice != ""))
            {
                Debug.LogError($"CHECK timeout {phase} step={step} {notice}");
                Application.Quit(2);
                return;
            }
            if (phase == Phase.Menu)
            {
                if (!reviewHost)
                {
                    if (!File.Exists(exchange)) return;
                    codeInput = File.ReadAllText(exchange);
                    if (codeInput.Length < 4) return;
                    File.Delete(exchange);
                }
                Connect(reviewHost,reviewPvp);
                return;
            }
            if (phase == Phase.Lobby)
            {
                if (Host && testHide && !Hunter(0)) Choose(true, false);
                if (Host && !wroteCode) { File.WriteAllText(exchange + ".part", link.Code); File.Move(exchange + ".part", exchange); wroteCode = true; }
                if (!Host && now > later && (ready & Bit(me)) == 0)
                {
                    Choose(versus && !testHide, true);
                    later = now + 1;
                }
                if (Host && CanStart) Launch();
            }
            if (phase == Phase.Result)
            {
                if (step != 99)
                {
                    Debug.Log($"CHECK outcome={result} dead={dead} fuses={MarketGame.Instance?.fuses} installed={MarketFusePuzzle.Instance?.Installed} {notice}");
                    step = 99;
                    later = now + (reviewHost ? 2.2f : 1.2f);
                }
                if (now > later) Application.Quit(result == (reviewPvp ? 2 : 1) ? 0 : 2);
                return;
            }
            if (phase != Phase.Running || now < later) return;
            later = now + .65f;
            if (step == 0)
            {
                Debug.Log($"CHECK ready me={me} roles={hunters} fixtures={fixtures.Count} signature={signature} peer={bodies[1-me].Root.name} start={actors[me].p}");
                step++;
            }
            if (testHide) { ReviewCover(now); return; }
            if (testPickup && MarketGame.Instance.fuses == 0)
            {
                if (now < liveTime + 1f || Host) return;
                if (step > 2)
                {
                    var p = testFuse.transform.position;
                    p.y = .02f;
                    controller.Teleport(p + Quaternion.Euler(0,step*45,0) * Vector3.forward * .58f, Quaternion.identity);
                }
                testFuse.Interact(null);
                testFuse.Interact(null);
                Debug.Log($"CHECK client duplicate pickup pos={player.transform.position} target={testFuse.transform.position}");
                step++;
                return;
            }
            if (versus)
            {
                if (now < liveTime + 1.5f) return;
                if (Host)
                {
                    var nearest = actors[1].p;
                    var forward = Quaternion.Euler(0, actors[1].yaw, 0) * Vector3.forward;
                    controller.Teleport(nearest + forward * 1.05f, Quaternion.identity);
                }
                else if (now > liveTime + 5)
                {
                    Debug.Log($"CHECK remote strike hunter={actors[me].p} target={actors[0].p}");
                    Send(0, Op.Attack);
                }
                return;
            }
            if (!Host)
            {
                Debug.Log($"CHECK guest fuses={MarketGame.Instance.fuses} panel={MarketFusePuzzle.Instance.Installed} doors={fixtures.FindAll(f => f is MarketSwingDoor d && d.isOpen).Count}");
                return;
            }
            if (now - liveTime < 2f) return;
            if (step == 1)
            {
                var door = fixtures.Find(f => f is MarketSwingDoor d && !d.isOpen);
                if (door)
                {
                    var t = door.transform;
                    controller.Teleport(t.position + t.forward * .55f, t.rotation);
                    Request(door);
                    Debug.Log("CHECK swing=" + ((MarketSwingDoor)door).isOpen);
                }
                step++;
                return;
            }
            var game = MarketGame.Instance;
            var kind = !game.HasAllFuses ? MarketInteractable.Kind.Fuse :
                !MarketFusePuzzle.Instance.Installed ? MarketInteractable.Kind.Install : MarketInteractable.Kind.Exit;
            var obj = (MarketInteractable)fixtures.Find(x => x is MarketInteractable m && m.kind == kind && !m.Collected);
            if (!obj) { Debug.LogError("CHECK missing objective"); Application.Quit(2); return; }
            var at = obj.transform.position;
            at.y = Mathf.Round(at.y / 5f) * 5f + .02f;
            at += Quaternion.Euler(0,step * 45f,0) * Vector3.forward * .7f;
            controller.Teleport(at,Quaternion.identity);
            obj.Interact(null);
            obj.Interact(null);
            Debug.Log($"CHECK objective={kind} at={at} fuses={game.fuses} panel={MarketFusePuzzle.Instance.Installed} AI={actors[Max].p}");
            step++;
        }
    }
}
#endif
