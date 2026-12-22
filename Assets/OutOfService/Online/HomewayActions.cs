using System;
using System.Collections.Generic;
using UnityEngine;
using K = OutOfService.MarketInteractable.Kind;

namespace OutOfService
{
    public sealed partial class HomewayRoom
    {
        readonly List<Component> fixtures = new();
        readonly Dictionary<Component, int> ids = new();
        readonly float[] useAt = new float[Max];
        readonly RaycastHit[] obstructions = new RaycastHit[24];
        readonly Vector3[] goals = new Vector3[Bots];
        readonly float[] memory = new float[Bots], rethink = new float[Bots];

        static string StableKey(Component item)
        {
            var p = item.transform.position;
            // Independent of scene load order, instance IDs and current culture.
            string key = item.GetType().Name + "/" + (item is MarketInteractable m ? m.kind.ToString() : "") +
                "/" + Mathf.RoundToInt(p.x * 100) + "/" + Mathf.RoundToInt(p.y * 100) + "/" + Mathf.RoundToInt(p.z * 100);
            for (var t = item.transform; t != null; t = t.parent) key += "/" + t.name;
            return key;
        }

        void BindFixtures()
        {
            var map = new SortedDictionary<string,Component>(StringComparer.Ordinal);
            int fuses = 0, panels = 0, exits = 0;
            foreach (var m in FindObjectsByType<MarketInteractable>())
            {
                if (m.kind == K.Fuse) ++fuses;
                else if (m.kind == K.Exit) ++exits;
                else if (m.kind == K.Install) ++panels;
                else continue;
                map.Add(StableKey(m), m);
            }
            foreach (var d in FindObjectsByType<MarketSwingDoor>()) map.Add(StableKey(d), d);
            foreach (var d in FindObjectsByType<MarketSlidingDoor>()) map.Add(StableKey(d), d);
            if (fuses != MarketGame.Instance.fusesNeeded || panels < 1 || exits < 1)
                throw new InvalidOperationException($"Homeway objectives missing {fuses}/{panels}/{exits}");
            signature = Protocol;
            foreach (var pair in map)
            {
                ids.Add(pair.Value, fixtures.Count);
                fixtures.Add(pair.Value);
                foreach (char c in pair.Key) signature = unchecked(31 * signature + c);
            }
        }

        // Each solo door normally reopens on local contact. In a room only the host
        // decides, checking the remote character capsules as well as local physics.
        internal static bool AllowLocalDoorSafety => !Online || room.Host;

        internal static bool Occupied(Vector3 centre, Vector3 half, Quaternion rotation)
        {
            if (!Online || !room.Host || room.phase != Phase.Running) return false;
            var inverse = Quaternion.Inverse(rotation);
            for (int i = 1; i < Max; i++)
            {
                if (!room.Alive(i) || room.actors[i].Concealed) continue;
                var p = inverse * (room.actors[i].p + Vector3.up * .88f - centre);
                if (Mathf.Abs(p.y) < Mathf.Abs(half.y) + .88f && Mathf.Abs(p.x) < Mathf.Abs(half.x) + .3f &&
                    Mathf.Abs(p.z) < Mathf.Abs(half.z) + .3f) return true;
            }
            return false;
        }

        internal static void SafetyOpen(MarketSlidingDoor door)
        {
            door.SetOpen(true);
            if (Online && room.Host && room.phase == Phase.Running && room.ids.TryGetValue(door, out int id))
                room.Broadcast(Op.Commit, id, 1, 1);
        }

        internal static void Request(Component item)
        {
            if (!Online || !CanAct || !room.ids.TryGetValue(item, out int id)) return;
            int desired = item is MarketSwingDoor d && d.isOpen || item is MarketSlidingDoor s && s.isOpen ? 0 : 1;
            if (room.Host) { room.SampleMe(); room.Resolve(room.me, id, desired); }
            else room.Send(0, Op.Use, id, desired);
        }

        bool Visible(Vector3 eye, Vector3 point, Transform target = null)
        {
            var v = point - eye;
            if (v.sqrMagnitude < .001f) return true;
            int n = Physics.RaycastNonAlloc(eye, v.normalized, obstructions, v.magnitude - .04f, ~0, QueryTriggerInteraction.Ignore);
            if (n == obstructions.Length) return false;
            for (int i = 0; i < n; ++i)
            {
                var t = obstructions[i].transform;
                if (t.IsChildOf(player.transform) || (target && t.IsChildOf(target))) continue;
                return false;
            }
            return true;
        }

        bool Reach(int i, Component item)
        {
            Vector3 eye = actors[i].p + Vector3.up * ((actors[i].flags & Low) == 0 ? 1.5f : .92f);
            foreach (var c in item.GetComponentsInChildren<Collider>())
            {
                if (!c.enabled) continue;
                Vector3 point = c.bounds.ClosestPoint(eye);
                if ((point - eye).sqrMagnitude <= 3.5f*3.5f && Visible(eye, point, item.transform)) return true;
            }
            var p = item.transform.position;
            return (p - eye).sqrMagnitude <= 3.5f*3.5f && Visible(eye, p, item.transform);
        }

        void Resolve(int i, int id, int desired)
        {
            if (!Alive(i) || actors[i].Concealed || id < 0 || id >= fixtures.Count ||
                Time.realtimeSinceStartup < useAt[i] || desired is < 0 or > 1) return;
            var item = fixtures[id];
            if (!item || !item.gameObject.activeInHierarchy || !Reach(i, item)) return;
            useAt[i] = Time.realtimeSinceStartup + .16f;
            int sign = 1;
            if (item is MarketInteractable obj)
            {
                if (Hunter(i)) return;
                var game = MarketGame.Instance;
                if (obj.kind == K.Exit)
                {
                    if (game.HasAllFuses && MarketFusePuzzle.Instance.Installed) EndRound(1);
                    else Feedback(i, -1);
                    return;
                }
                if (obj.kind == K.Install && !game.HasAllFuses) { Feedback(i, -2); return; }
                if (obj.kind == K.Fuse && obj.Collected) return;
            }
            else if (item is MarketSwingDoor door)
                sign = door.OpeningDirection(actors[i].p);
            Apply(id, desired, sign);
            Broadcast(Op.Commit, id, desired, sign);
        }

        void Feedback(int i, int code)
        {
            if (i == me) Apply(code, 0, 0);
            else Send(i, Op.Commit, code);
        }

        void Apply(int id, int desired, int sign)
        {
            if (id < 0)
            {
                HudMessage.Show(id == -1 ? "퓨즈를 모두 모아 정문 옆 배전반에 장착하세요." : "팀이 아직 퓨즈를 다 모으지 못했습니다.");
                return;
            }
            if (id >= fixtures.Count) return;
            if (fixtures[id] is MarketInteractable obj && obj.kind is K.Fuse or K.Install) obj.Use();
            if (fixtures[id] is MarketSwingDoor door && door.isOpen != (desired == 1)) door.ToggleFrom(sign < 0 ? -1 : 1);
            if (fixtures[id] is MarketSlidingDoor slide && slide.isOpen != (desired == 1)) slide.Toggle();
        }

        int Target(int from, float radius, bool aim)
        {
            int best = -1;
            Vector3 origin = actors[from].p, forward = Quaternion.Euler(0, actors[from].yaw, 0) * Vector3.forward;
            for (int i = 0; i < Max; i++)
            {
                if (!Alive(i) || Hunter(i) || actors[i].Concealed) continue;
                var d = actors[i].p - origin;
                if (Mathf.Abs(d.y) > 1.35f || d.magnitude > radius) continue;
                if (aim && Vector3.Dot(forward, d.normalized) < .5f) continue;
                if (!Visible(origin + Vector3.up * 1.15f, actors[i].p + Vector3.up * ((actors[i].flags & Low) != 0 ? .72f : 1.12f))) continue;
                radius = d.magnitude;
                best = i;
            }
            return best;
        }

        void Attack(int i)
        {
            float now = Time.realtimeSinceStartup;
            if (i < Max && !Hunter(i) || now < nextHit[i] || now < liveTime + 4f) return;
            nextHit[i] = now + 1.4f;
            int victim = Target(i, i >= Max ? 1.4f : 1.95f, i < Max);
            if (victim >= 0) Eliminate(victim);
        }

        void StepBots(float now)
        {
            for (int j = 0; j < Bots && phase == Phase.Running; j++)
            {
                int k = Max + j;
                var root = bodies[k].Root;
                var ai = bodies[k].Pursuer;
                if (now > rethink[j])
                {
                    rethink[j] = now + .18f;
                    int target = Target(k, 21, false);
                    if (target >= 0)
                    {
                        goals[j] = actors[target].p;
                        memory[j] = now + 5f;
                        if ((goals[j] - root.position).sqrMagnitude < 2f) Attack(k);
                    }
                    else if (now > memory[j])
                    {
                        int nearest = -1;
                        float distance = float.MaxValue;
                        int assignedFloor = -1;
                        for (int i = 0; i < Max; ++i)
                        {
                            if (!Alive(i) || Hunter(i) || actors[i].Concealed) continue;
                            int floor = MarketDirectory.Floor(actors[i].p.y);
                            float score = (actors[i].p - root.position).magnitude;
                            if (floor == MarketDirectory.Floor(actors[Max+1-j].p.y)) score += 80;
                            if (score >= distance) continue;
                            nearest = i; assignedFloor = floor; distance = score;
                        }
                        if (nearest < 0) continue;
                        // This scene has no cross-floor NavMesh. Move an unobserved idle pursuer
                        // to a vacant, checked point on an occupied floor, never beside a player.
                        if (assignedFloor != MarketDirectory.Floor(root.position.y) && SafeToMove(root.position))
                        {
                            var dest = actors[nearest].p;
                            var point = FindFloor(new Vector3(dest.x > 0 ? -12 : 12, 5*(assignedFloor-1), dest.z > 0 ? -12 : 12), root.position);
                            if (SafeToMove(point)) root.position = point;
                        }
                        goals[j] = actors[nearest].p;
                    }
                }
                bool chase = memory[j] > now;
                var before = root.position;
                ai.RoomStep(goals[j] + Vector3.up * .9f, chase, now > liveTime + 4f);
                var position = ai.transform.position - Vector3.up * .9f;
                var rotation = ai.transform.rotation;
                if (MarketExterior.IsOutside(position) ||
                    !Physics.Raycast(position + Vector3.up * .35f, Vector3.down, .65f, ~0, QueryTriggerInteraction.Ignore)) position = before;
                root.SetPositionAndRotation(position, rotation);
                ai.transform.SetLocalPositionAndRotation(Vector3.up * .9f, Quaternion.identity);
                actors[k] = new Pose { p = position, yaw = rotation.eulerAngles.y, flags = chase ? Pursuit : (byte)0 };
            }
        }

        bool SafeToMove(Vector3 p)
        {
            for (int i = 0; i < Max; i++)
            {
                if (!Alive(i) || Hunter(i) || Mathf.Abs(actors[i].p.y - p.y) > 3) continue;
                if ((actors[i].p - p).sqrMagnitude < 144 || Visible(actors[i].p + Vector3.up * 1.55f, p + Vector3.up)) return false;
            }
            return true;
        }
    }
}
