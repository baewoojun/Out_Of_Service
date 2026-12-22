#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System;
using System.Threading.Tasks;

namespace OutOfService
{
    // Run with -batchmode -executeMethod OutOfService.HomewayLinkCheck.Enter -checkHomewayLink (no -quit).
    internal static class HomewayLinkCheck
    {
        public static void Enter()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            EditorApplication.EnterPlaymode();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static async void Run()
        {
            if (!Application.isBatchMode || !Array.Exists(Environment.GetCommandLineArgs(), x => x == "-checkHomewayLink")) return;
            int count = Array.Exists(Environment.GetCommandLineArgs(), x => x == "-fullHomewayRoom") ? HomewayLink.Capacity - 1 : 1;
            string step = "init";
            int result = 1, echo = 0, closed = 0;
            var clients = new HomewayLink[count];
            using (var server = new HomewayLink())
            {
                try
                {
                    var until = DateTime.UtcNow.AddSeconds(65);
                    var setup = server.Open(true, null, "homewaytest");
                    while (!setup.IsCompleted && DateTime.UtcNow < until) { step = server.Stage; await Task.Yield(); }
                    if (!setup.IsCompleted) throw new TimeoutException();
                    await setup;
                    while (!server.Bound && DateTime.UtcNow < until) { server.Tick(); await Task.Yield(); }
                    if (!server.Bound) throw new TimeoutException();
                    Debug.Log("HOMEWAY host bound over DTLS");
                    server.Received += (i, r) =>
                    {
                        if (r.ReadByte() != 23 || !server.Begin(i, 24, true, out var w)) return;
                        w.WriteInt(i);
                        server.End(w, true);
                    };
                    server.Disconnected += i => closed |= 1 << i;
                    for (int j = 0; j < count; j++)
                    {
                        var client = clients[j] = new HomewayLink();
                        client.Connected += i => { if (client.Begin(i, 23, true, out var w)) client.End(w, true); };
                        client.Received += (i,r) => { if (r.ReadByte() == 24) echo |= 1 << r.ReadInt(); };
                        var join = client.Open(false, server.Code, "homewaytest");
                        while (!join.IsCompleted && DateTime.UtcNow < until)
                        {
                            step = client.Stage;
                            server.Tick();
                            foreach (var c in clients) c?.Tick();
                            await Task.Yield();
                        }
                        if (!join.IsCompleted) throw new TimeoutException();
                        await join;
                    }
                    step = "echo";
                    int expected = (2 << count) - 2;
                    while (echo != expected && DateTime.UtcNow < until)
                    {
                        server.Tick();
                        foreach (var c in clients) c.Tick();
                        await Task.Yield();
                    }
                    if (echo != expected) throw new TimeoutException();
                    Debug.Log($"HOMEWAY Relay reliable roundtrip OK peers={count} mask={echo}");
                    step = "disconnect";
                    var disconnectTime = DateTime.UtcNow;
                    until = disconnectTime.AddSeconds(6);
                    foreach (var c in clients) c.Dispose();
                    while (closed != expected && DateTime.UtcNow < until) { server.Tick(); await Task.Yield(); }
                    if (closed != expected) throw new TimeoutException();
                    Debug.Log($"HOMEWAY Relay disconnect OK mask={closed} ms={(DateTime.UtcNow - disconnectTime).TotalMilliseconds:F0}");
                    result = 0;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"HOMEWAY {step} {ex.GetType().Name} {(ex is Unity.Services.Core.RequestFailedException e ? e.ErrorCode : 0)} echo={echo} closed={closed}");
                }
                finally { foreach (var c in clients) c?.Dispose(); }
            }
            EditorApplication.Exit(result);
        }
    }
}
#endif
