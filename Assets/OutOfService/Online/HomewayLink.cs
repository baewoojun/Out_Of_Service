using System;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace OutOfService
{
    // Peer numbers are assigned by the host's transport. A client has exactly one peer (0).
    internal sealed class HomewayLink : IDisposable
    {
        internal const int Capacity = 8;
        internal bool Host { get; private set; }
        internal string Code { get; private set; }
        internal string Stage { get; private set; }
        internal bool Bound => driver.IsCreated &&
            driver.GetRelayConnectionStatus() == RelayConnectionStatus.Established;
        internal Action<int> Connected, Disconnected;
        internal Action<int, DataStreamReader> Received;
        internal Action<string> Failure;
        readonly NetworkConnection[] peers = new NetworkConnection[Capacity];
        NetworkDriver driver;
        NetworkPipeline ordered, motion;
        bool disposed, fault;
        static Task initializing, signing;

        internal async Task Open(bool host, string code, string profile = "homeway")
        {
            Host = host;
            Stage = "Unity 서비스 연결";
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                if (initializing == null || initializing.IsCompleted)
                    initializing = UnityServices.InitializeAsync(new InitializationOptions().SetProfile(profile));
                await initializing;
            }
            if (disposed) return;
            Stage = "익명 로그인";
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                if (signing == null || signing.IsCompleted)
                    signing = AuthenticationService.Instance.SignInAnonymouslyAsync();
                await signing;
            }
            if (disposed) return;
            Stage = host ? "Relay 방 생성" : "방 코드 확인";
            RelayServerData data;
            if (host)
            {
                var allocation = await RelayService.Instance.CreateAllocationAsync(Capacity - 1);
                if (disposed) return;
                data = allocation.ToRelayServerData("dtls");
                Code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            }
            else
            {
                Code = code;
                var allocation = await RelayService.Instance.JoinAllocationAsync(code);
                if (disposed) return;
                data = allocation.ToRelayServerData("dtls");
            }
            if (disposed) return;
            Stage = "Relay 보안 연결";
            var settings = new NetworkSettings(Allocator.Temp);
            try
            {
                settings.WithRelayParameters(ref data);
                StartDriver(ref settings);
            }
            finally { settings.Dispose(); }
        }

        void StartDriver(ref NetworkSettings settings)
        {
            settings.WithNetworkConfigParameters(disconnectTimeoutMS: 45000, heartbeatTimeoutMS: 750);
            driver = NetworkDriver.Create(settings);
            ordered = driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            motion = driver.CreatePipeline(typeof(UnreliableSequencedPipelineStage));
            if (Host)
            {
                if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0 || driver.Listen() != 0)
                    throw new InvalidOperationException("Could not start host");
            }
            else
            {
                peers[0] = driver.Connect();
                if (!peers[0].IsCreated) throw new InvalidOperationException("Could not connect");
            }
        }

        internal bool Has(int i) => peers[i].IsCreated;

        internal void Tick()
        {
            if (!driver.IsCreated || disposed) return;
            driver.ScheduleUpdate().Complete();
            if (fault || driver.GetRelayConnectionStatus() == RelayConnectionStatus.AllocationInvalid)
            {
                Failure?.Invoke("중계 연결이 끊겼습니다. 새 방으로 다시 접속해 주세요.");
                return;
            }
            if (Host)
            {
                NetworkConnection conn;
                while ((conn = driver.Accept()).IsCreated)
                {
                    int slot = Array.FindIndex(peers, 1, p => !p.IsCreated);
                    if (slot < 0) { driver.Disconnect(conn); continue; }
                    peers[slot] = conn;
                    Connected?.Invoke(slot);
                    if (disposed) return;
                }
            }
            for (int i = 0; i < peers.Length; ++i)
            {
                while (peers[i].IsCreated && !disposed)
                {
                    var type = driver.PopEventForConnection(peers[i], out var data);
                    if (type == NetworkEvent.Type.Empty) break;
                    if (type == NetworkEvent.Type.Connect) Connected?.Invoke(i);
                    if (type == NetworkEvent.Type.Data) Received?.Invoke(i, data);
                    if (type == NetworkEvent.Type.Disconnect)
                    {
                        peers[i] = default;
                        Disconnected?.Invoke(i);
                    }
                }
            }
        }

        internal void Drop(int i)
        {
            if (!Has(i)) return;
            driver.Disconnect(peers[i]);
            peers[i] = default;
            Disconnected?.Invoke(i);
        }

        internal bool Begin(int peer, byte kind, bool reliable, out DataStreamWriter writer)
        {
            writer = default;
            if (disposed || !Has(peer)) return false;
            if (driver.BeginSend(reliable ? ordered : motion, peers[peer], out writer) != 0)
            {
                if (reliable) fault = true;
                return false;
            }
            writer.WriteByte(kind);
            return true;
        }

        internal void End(DataStreamWriter writer, bool reliable)
        {
            if (writer.HasFailedWrites)
            {
                driver.AbortSend(writer);
                fault |= reliable;
            }
            else if (driver.EndSend(writer) < 0 && reliable) fault = true;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (!driver.IsCreated) return;
            foreach (var p in peers) if (p.IsCreated) driver.Disconnect(p);
            // Disconnect control packets are built in the transport update, not by send-only flush.
            driver.ScheduleUpdate().Complete();
            driver.Dispose();
        }
    }
}
