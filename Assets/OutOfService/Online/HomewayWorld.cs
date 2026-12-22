using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OutOfService
{
    public sealed partial class HomewayRoom
    {
        const int Bots = 2;
        const int Slots = Max + Bots;
        const byte Hidden = 1, Low = 2, Pursuit = 4, Lamp = 8;
        const float Tick = 1f / 20;
        int dead, signature;
        float liveTime, sendAt;
        readonly int[] checks = new int[Max];
        readonly float[] lastPose = new float[Max], travel = new float[Max], nextHit = new float[Slots];
        readonly Pose[] actors = new Pose[Slots];
        readonly HomewayAvatar[] bodies = new HomewayAvatar[Slots];
        MarketPlayer player;
        PlayerController controller;
        PlayerHiding hiding;
        PlayerInputReader input;
        HideSpot[] cover;
        MarketThreat template;
        int ActorLimit => versus ? Max : Slots;

        struct Pose
        {
            internal Vector3 p;
            internal float yaw;
            internal byte flags;
            internal bool Concealed => (flags & Hidden) != 0;
            internal void Write(ref DataStreamWriter w)
            {
                w.WriteFloat(p.x); w.WriteFloat(p.y); w.WriteFloat(p.z);
                w.WriteFloat(yaw); w.WriteByte(flags);
            }
            internal static Pose Read(ref DataStreamReader r) => new Pose {
                p = new Vector3(r.ReadFloat(), r.ReadFloat(), r.ReadFloat()),
                yaw = r.ReadFloat(), flags = r.ReadByte()
            };
            internal bool Valid => float.IsFinite(p.sqrMagnitude) && float.IsFinite(yaw)
                && Mathf.Abs(yaw) < 720 && !MarketExterior.IsOutside(p);
        }

        void InitWorld()
        {
            player = MarketPlayer.Instance;
            controller = player.GetComponent<PlayerController>();
            hiding = player.GetComponent<PlayerHiding>();
            input = player.GetComponent<PlayerInputReader>();
            cover = FindObjectsByType<HideSpot>();
            BindFixtures();
            // Use the market's original animated character, never a second independently ticking solo AI.
            foreach (var t in FindObjectsByType<MarketThreat>(FindObjectsInactive.Include))
            {
                if (!template && t.GetComponent<MarketAjummaVisual>()) template = t;
                t.enabled = false;
                t.gameObject.SetActive(false);
            }
            foreach (var t in FindObjectsByType<MannequinMonster>()) t.gameObject.SetActive(false);
            foreach (var t in FindObjectsByType<BunnyMonsterKit.BunnyMonster>()) t.gameObject.SetActive(false);
            foreach (var t in FindObjectsByType<BunnyMonsterKit.AjummaSampler>()) t.gameObject.SetActive(false);
            foreach (var t in FindObjectsByType<DebugTeleport>()) t.enabled = false;
            if (!template) throw new InvalidOperationException("Market pursuer missing");
            var outfit = player.GetComponent<PlayerOutfit>();
            var suit = outfit.Current ? outfit.Current : outfit.startingOutfit;
            var prefab = suit.bodyPrefab.GetComponentInChildren<Animator>(true);
            if (!prefab) throw new InvalidOperationException("Player rig missing");
            var start = player.transform.position;
            for (int i = 0; i < ActorLimit; i++)
            {
                if (i < Max && !Has(i)) continue;
                bool monster = i >= Max || Hunter(i);
                int k = i >= Max ? i - Max : Count(hunters & (Bit(i) - 1));
                Vector3 at = monster ? new Vector3(k == 0 ? -16 : 18, 0, 8) : start + new Vector3(i % 3 * 1.1f, 0, i / 3 * 1.2f);
                actors[i].p = FindFloor(at, start);
#if HOMEWAY_PROFILE && !UNITY_EDITOR
                if (review && i == 1) ReviewSpawn(ref actors[i].p);
#endif
                actors[i].yaw = monster ? 180 : player.transform.eulerAngles.y;
                if (i == me)
                {
                    controller.Teleport(actors[i].p, Quaternion.Euler(0, actors[i].yaw, 0));
                    if (monster)
                    {
                        controller.walkSpeed = 3.7f;
                        controller.sprintSpeed = 6.1f;
                    }
                }
                else bodies[i] = new HomewayAvatar(i, monster, prefab, template, actors[i].p);
                if (i < Max) travel[i] = 2.5f;
            }
            Physics.SyncTransforms();
        }

        Vector3 FindFloor(Vector3 near, Vector3 fallback)
        {
            for (int d = 0; d <= 8; d++)
                for (int x = -d; x <= d; x++)
                    for (int z = -d; z <= d; z++)
                        if ((Mathf.Abs(x) == d || Mathf.Abs(z) == d) &&
                            MarketCheckpoint.StandingSpot(player, near + new Vector3(x, 0, z), out var p))
                            return p;
            return fallback;
        }

        void RemoveActor(int i)
        {
            bodies[i]?.Remove();
            bodies[i] = null;
        }

        void Freeze()
        {
            if (controller) { controller.LockMovement(this); controller.LockLook(this); }
            if (phase == Phase.Result || (dead & Bit(me)) != 0)
            {
                if (PauseMenu.IsOpen) PauseMenu.Instance.Resume();
                if (input) input.InputEnabled = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        void SampleMe()
        {
            actors[me] = new Pose
            {
                p = player.transform.position, yaw = player.transform.eulerAngles.y,
                flags = (byte)((hiding && hiding.IsHidden ? Hidden : 0) |
                    (controller.State == MoveState.Crouch ? Low : 0) |
                    (player.flashlight && player.flashlight.enabled ? Lamp : 0))
            };
        }

        void TickWorld(float now)
        {
            if (!player) { Fail("매장 연결을 종료했습니다."); return; }
            if (!Alive(me)) Freeze();
            else SampleMe();
            if (Alive(me) && Hunter(me) && !MarketSettings.InputBlocked &&
                Mouse.current?.leftButton.wasPressedThisFrame == true && now >= nextHit[me])
            {
                if (Host) Attack(me);
                else { Send(0, Op.Attack); nextHit[me] = now + 1.4f; }
            }
            if (Host && !versus) StepBots(now);
            if (now >= sendAt && phase == Phase.Running)
            {
                sendAt = now + Tick;
                if (Host)
                {
                    for (int i = 1; i < Max; ++i)
                    {
                        if (!Has(i) || !link.Begin(i, (byte)Op.Frame, false, out var w)) continue;
                        for (int k = 0; k < ActorLimit; k++) actors[k].Write(ref w);
                        link.End(w, false);
                    }
                }
                else if (Alive(me) && link.Begin(0, (byte)Op.Pose, false, out var w))
                {
                    actors[me].Write(ref w);
                    link.End(w, false);
                }
            }
            for (int i = 0; i < ActorLimit; ++i)
            {
                if (bodies[i] == null || (Host && i >= Max)) continue;
                var s = actors[i];
                if (i >= Max) bodies[i].Pursuer.RoomStep(s.p, (s.flags & Pursuit) != 0, false);
                bodies[i].Display(s.p, s.yaw, (s.flags & Low) != 0, (s.flags & Lamp) != 0,
                    s.Concealed || !Alive(i) && i < Max);
            }
        }

        void ReceivePose(int i, ref DataStreamReader r)
        {
            if (!Alive(i) || r.Length != 18) return;
            var next = Pose.Read(ref r);
            if (!next.Valid || (next.flags & ~(Hidden | Low | Lamp)) != 0) return;
            float now = Time.realtimeSinceStartup;
            float dt = Mathf.Clamp(now - lastPose[i], 0f, .6f);
            lastPose[i] = now;
            // Burst credit covers jitter without granting extra speed per packet.
            travel[i] = Mathf.Min(5f, travel[i] + dt * (Hunter(i) ? 7.2f : 6.7f));
            Vector3 delta = next.p - actors[i].p;
            float cost = new Vector2(delta.x, delta.z).magnitude;
            bool hiddenChange = actors[i].Concealed != next.Concealed;
            bool legal = !next.Concealed || (!Hunter(i) && AtCover(next.p));
            if (legal && ((cost <= travel[i] + .01f && Mathf.Abs(delta.y) <= 2f + dt * 12f) ||
                (hiddenChange && delta.sqrMagnitude < 25f)))
            {
                travel[i] = Mathf.Max(0f, travel[i] - cost);
                actors[i] = next;
            }
            else
            {
                var v = actors[i].p;
                Send(i, Op.Correct, Mathf.RoundToInt(v.x*100), Mathf.RoundToInt(v.y*100), Mathf.RoundToInt(v.z*100));
            }
        }

        bool AtCover(Vector3 p)
        {
            foreach (var s in cover)
                if (s && s.hidePoint && (s.hidePoint.position - p).sqrMagnitude < .16f) return true;
            return false;
        }

        void Correct(int x, int y, int z)
        {
            Vector3 p = new Vector3(x, y, z) * .01f;
            if (MarketExterior.IsOutside(p) || !Alive(me)) return;
            if (hiding && hiding.IsHidden) hiding.Exit();
            controller.Teleport(p, player.transform.rotation);
        }

        void ReceiveFrame(ref DataStreamReader r)
        {
            if (r.Length != 1 + 17 * ActorLimit) return;
            for (int i = 0; i < ActorLimit; ++i)
            {
                var s = Pose.Read(ref r);
                if (i != me && s.Valid) actors[i] = s;
            }
        }

        void Eliminate(int i)
        {
            if (!Alive(i) || Hunter(i)) return;
            dead |= Bit(i);
            if (me == i)
            {
                if (hiding && hiding.IsHidden) hiding.Exit();
                player.DropHeld();
                Freeze();
            }
            HudMessage.Show($"생존자 {i + 1}번이 붙잡혔습니다.");
            if (Host)
            {
                Broadcast(Op.Caught, i);
                CheckEnd();
            }
        }
    }
}
