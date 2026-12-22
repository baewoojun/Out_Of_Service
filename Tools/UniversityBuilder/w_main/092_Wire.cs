using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using HN = Hanul;
using OOS = OutOfService;

// 문·잠긴 문·엘리베이터를 게임 스크립트에 잇는다
namespace HanulBuild
{
    public static partial class Uni
    {
        public class Way { public Transform wrap, frame; public List<Transform> leaves = new(); public Sp a, b; public string style; public float w, h; public Transform root; }
        public static readonly List<Way> ways = new();
        static Vector3 FlatV(Vector3 v) => new(v.x, 0, v.z);
        static void NoStatic(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); }
        static GameObject SpawnAt(string key, Transform parent, Vector3 worldPos, Quaternion worldRot, string name)
        {
            var g = K2.Spawn(new K2.InstRec { key = key, p = Vector3.zero, q = Quaternion.identity, s = 1, col = false, name = name }, parent, Packs.Save); g.transform.SetPositionAndRotation(worldPos, worldRot); return g;
        }

        // 문틀 하나 = 문 하나. 문틀과 문짝을 "Doorway" 밑에 모으고, 열고 닫는 부품과 보이는 통로를 단다
        static int WireDoors()
        {
            ways.Clear(); var frames = marks.Where(m => m.type == "frame" && m.go).ToList(); var doors = marks.Where(m => m.type == "door" && m.go).ToList(); var used = new HashSet<GameObject>();
            AudioClip woodO = Clip("lw_bldg_door_open"), woodC = Clip("lw_bldg_door_close");
            foreach (var m in frames)
            {
                var ft = m.go.transform; var me = m.go.GetComponent<MeshFilter>().sharedMesh; var bd = me.bounds; float w = bd.size.x, h = bd.max.y; var nm = me.name.Split('_'); string style = nm.Length > 1 ? nm[1] : "wood"; if (style == "auto") continue;   // 자동문은 열린 채 멈춰 있다 (문짝 없음)
                var ls = doors.Where(d => !used.Contains(d.go) && d.go.transform.parent == ft.parent && Mathf.Abs(d.go.transform.position.y - ft.position.y) < .1f && FlatV(d.go.transform.position - ft.position).magnitude < w / 2 + .1f).Select(d => d.go).ToList(); foreach (var l in ls) used.Add(l);
                var wr = new GameObject("Doorway").transform; wr.SetParent(ft.parent, false); wr.SetPositionAndRotation(ft.position, ft.rotation); ft.SetParent(wr, true); foreach (var l in ls) l.transform.SetParent(wr, true);
                var way = new Way { wrap = wr, frame = ft, style = style, w = w, h = h, root = m.root, a = SpAt(ft.position + Vector3.up - ft.forward * .45f), b = SpAt(ft.position + Vector3.up + ft.forward * .45f) }; way.leaves.AddRange(ls.Select(l => l.transform)); ways.Add(way);
                foreach (var l in ls)
                {
                    var sd = l.AddComponent<OOS.MarketSwingDoor>(); sd.openAngle = l.name == "Door_R" ? 95 : -95; sd.speed = 170; sd.holdForPlayer = true; sd.awayFromPlayer = true; if (style.StartsWith("wood") || style.StartsWith("glass")) { sd.openClip = woodO; sd.closeClip = woodC; }
                    GameObjectUtility.SetStaticEditorFlags(l, GameObjectUtility.GetStaticEditorFlags(l) & StaticEditorFlags.ContributeGI);   // 구울 때는 닫힌 채로 빛을 막고, 그 밖에는 움직이는 물체
                }
                if (ls.Count > 0) { var ud = wr.gameObject.AddComponent<HN.UniDoor>(); ud.leaves = ls.Select(l => l.GetComponent<OOS.MarketSwingDoor>()).ToArray(); } else mlog.Add($"문틀에 문짝이 없음: {m.root.name} @ {ft.position.x:0.0},{ft.position.z:0.0}");
                AddGate(way.a, way.b, ft.position + Vector3.up * h / 2, ft.right * w / 2, Vector3.up * h / 2, Vector3.zero, way.leaves.ToArray(), style.StartsWith("glass"), style == "wc" ? 0 : 2.5f, wr, "문 " + m.root.name);
            }
            int lost = doors.Count(d => !used.Contains(d.go)); if (lost > 0) mlog.Add($"문틀을 못 찾은 문짝 {lost} 개");
            return ways.Count;
        }
        static int WireLocked()
        {
            int n = 0; foreach (var m in marks.Where(m => m.type == "locked" && m.go))
            {
                var c = m.go.AddComponent<HN.UniLockedDoor>(); var me = m.go.GetComponent<MeshFilter>() ? m.go.GetComponent<MeshFilter>().sharedMesh : null; if (me && me.name.StartsWith("locked_shutter")) c.message = "셔터가 내려와 있다.";
                if (!m.go.GetComponentInChildren<Collider>()) mlog.Add("잠긴 문에 부딪힘 상자가 없음: " + m.go.name + " " + m.root.name); n++;
            }
            return n;
        }

        // ── 엘리베이터: 칸 하나를 짓고, 층마다 문·숫자판·부르는 단추를 잇는다 ──
        public const float EvX = 9.2f, EvZ = 19.9f;
        static HN.UniElevator MapElevator()
        {
            var fronts = marks.Where(m => m.type == "elev" && m.go).ToList(); if (fronts.Count == 0) return null;
            const int f0 = 1; const float W = 2.15f, D = .95f, H = 2.3f, fx = .16f;
            var root = Node("EV 엘리베이터 칸", mapRoot, V(EvX, FY[f0], EvZ), 0); Packs.Cur = "F01"; GameObject carL = null, carR = null, lampGo = null, signGo = null; var btn = new GameObject[13];
            Part("Car", root, K2.Hash("evcar"), false, 0, () =>
            {
                // 바닥·천장·벽 (안쪽 면만)
                k.Box("dgrey", -.10f, W, -.03f, 0, -D, D, "000100"); k.Box("white", fx, W, H, H + .03f, -D, D, "001000"); k.Box("steel", W, W + .03f, 0, H, -D, D, "100000"); k.Box("steel", fx, W, 0, H, -D - .03f, -D, "000001"); k.Box("steel", fx, W, 0, H, D, D + .03f, "000010");
                foreach (int s in new[] { -1, 1 }) k.RB("steel", .10f, fx, 0, H, s < 0 ? -D : .55f, s < 0 ? -.55f : D, .003f); k.RB("steel", .10f, fx, 2.10f, H, -.55f, .55f, .003f);
                // 아래 띠, 거울, 손잡이
                k.Box("dgrey", W - .004f, W - .002f, 0, .12f, -D, D, "100000"); foreach (int s in new[] { -1, 1 }) k.Box("dgrey", fx, W, 0, .12f, s < 0 ? -D : D - .004f, s < 0 ? -D + .004f : D, s < 0 ? "000001" : "000010");
                k.Box("mirror", W - .010f, W - .003f, 1.02f, 2.06f, -.62f, .62f, "100000"); k.RB("steel", W - .014f, W - .002f, .99f, 1.02f, -.65f, .65f, .002f); k.RB("steel", W - .014f, W - .002f, 2.06f, 2.09f, -.65f, .65f, .002f);
                k.Tube("chrome", .016f, 8, 1, V(W - .07f, .92f, -D + .22f), V(W - .07f, .92f, D - .22f)); foreach (int s in new[] { -1, 1 }) { k.Tube("chrome", .016f, 8, 1, V(fx + .40f, .92f, s * (D - .07f)), V(W - .28f, .92f, s * (D - .07f))); foreach (var x in new[] { fx + .46f, W - .34f }) k.Tube("chrome", .010f, 6, 1, V(x, .92f, s * (D - .07f)), V(x, .92f, s * D)); }
                foreach (var z in new[] { -D + .28f, D - .28f }) k.Tube("chrome", .010f, 6, 1, V(W - .07f, .92f, z), V(W, .92f, z));
                // 단추판
                k.RB("steel", fx, fx + .010f, .92f, 1.56f, .60f, .88f, .003f);
                for (int i = 0; i < 13; i++) { int q = i; I("ev_btn", V(fx + .0125f, 1.02f + (i / 2) * .068f, .69f + (i % 2) * .10f), 0, () => { k.RB("lgrey", -.003f, 0, -.021f, .021f, -.036f, .036f, .002f); k.Img("evbtn", V(.0006f, 0, 0), Vector3.forward, Vector3.up, .056f, .028f); }, 0, 0, false, "Btn_" + (i == 0 ? "B1" : i.ToString()), g => btn[q] = g); }
                // 문짝 둘 (북쪽이 왼짝), 문 위 숫자판, 천장 등
                I("ev_leaf", V(.06f, 0, .275f), 0, () => { k.RB("lgrey", -.016f, .016f, .006f, 2.10f, -.275f, .274f, .003f); k.Box("steel", .0162f, .0172f, .30f, 1.95f, -.22f, .21f, "010000"); k.Box("steel", -.0172f, -.0162f, .30f, 1.95f, -.22f, .21f, "100000"); k.ColB(-.03f, .03f, 0, 2.1f, -.275f, .275f); }, 0, 0, true, "Car_L", g => carL = g);
                I("ev_leaf", V(.06f, 0, -.275f), 180, () => { }, 0, 0, true, "Car_R", g => carR = g);
                I("ev_sign", V(fx + .003f, 2.20f, 0), 0, () => k.Img("evnum", Vector3.zero, Vector3.forward, Vector3.up, .24f, .12f), 0, 0, false, "CarSign", g => signGo = g);
                I("ev_lamp", V((fx + W) / 2, H - .003f, 0), 0, () => { k.Box("lamp", -.42f, .42f, -.014f, 0, -.28f, .28f, "001000"); foreach (int s in new[] { -1, 1 }) { k.RB("white", -.45f, .45f, -.022f, 0, s < 0 ? -.31f : .28f, s < 0 ? -.28f : .31f, .003f); k.RB("white", s < 0 ? -.45f : .42f, s < 0 ? -.42f : .45f, -.022f, 0, -.28f, .28f, .003f); } }, 0, 0, false, "CarLamp", g => lampGo = g);
                // 부딪힘
                k.ColB(-.12f, W, -.2f, 0, -D, D); k.ColB(W, W + .1f, 0, H, -D, D); k.ColB(fx, W, 0, H, -D - .1f, -D); k.ColB(fx, W, 0, H, D, D + .1f); k.ColB(.08f, fx, 0, H, -D, -.55f); k.ColB(.08f, fx, 0, H, .55f, D); k.ColB(.08f, fx, 2.1f, H, -.55f, .55f); k.ColB(0, W, H, H + .1f, -D, D);
            });
            var car = root.Find("Car"); NoStatic(car.gameObject); foreach (var r in car.GetComponentsInChildren<MeshRenderer>(true)) { r.receiveGI = ReceiveGI.LightProbes; r.lightProbeUsage = LightProbeUsage.BlendProbes; }
            var click = Clip("light_click_2");
            var lg = Node("CarLight", car, V((fx + W) / 2, H - .28f, 0), 0); var li = Node("Light", lg, Vector3.zero, 0).gameObject.AddComponent<Light>(); li.type = LightType.Point; li.color = C(1, .96f, .88f); li.intensity = 2.4f; li.range = 3.4f; li.shadows = LightShadows.None; li.lightmapBakeType = LightmapBakeType.Realtime; li.gameObject.AddComponent<UniversalAdditionalLightData>();
            var cs = new Sp { id = "EV", type = "car", label = "엘리베이터 칸", f = f0, root = root, follow = root, cell = sps.Count }; cs.boxes.Add(Bx(EvX, FY[f0], EvZ - D - .05f, EvX + W + .1f, FY[f0] + H + .1f, EvZ + D + .05f)); cs.extra.Add(car); cs.items.Add(lg.gameObject); sps.Add(cs);

            var ev = Node("Elevator", gameRoot, V(EvX + 1, FY[f0] + 1.2f, EvZ), 0).gameObject.AddComponent<HN.UniElevator>(); ev.stops = new HN.UniElevator.Stop[13];
            ev.car = root; ev.carLeft = carL.transform; ev.carRight = carR.transform; ev.carSign = signGo.GetComponent<Renderer>(); ev.carLight = li; ev.carLamp = lampGo.GetComponent<Renderer>(); ev.lampOff = K2.Mats["lamp"]; ev.lampOn = K2.Mats["lampOn"];
            ev.inside = new Bounds(V((fx + W) / 2, 1.15f, 0), V(W - fx, 2.3f, D * 2 - .06f)); ev.doorway = new Bounds(V(.02f, 1.0f, 0), V(.56f, 2.0f, 1.1f));
            ev.motorLoop = Clip("ride_motor_loop"); ev.startClip = Clip("ride_start_clunk"); ev.bellClip = Clip("ride_bell"); ev.doorOpenClip = Clip("ride_brake_hiss"); ev.doorCloseClip = Clip("ride_lapbar_lock");
            for (int i = 0; i < 13; i++) { var bc = btn[i].AddComponent<BoxCollider>(); bc.center = V(.004f, 0, 0); bc.size = V(.03f, .05f, .08f); var ub = btn[i].AddComponent<HN.UniElevatorButton>(); ub.elevator = ev; ub.floor = i; ub.inCar = true; ub.face = btn[i].GetComponent<Renderer>(); ub.click = click; }
            for (int f = 0; f < 13; f++)
            {
                var st = new HN.UniElevator.Stop { label = FloorKo[f], y = FY[f] }; ev.stops[f] = st; var hall = sps.FirstOrDefault(s => s.type == "hall" && s.f == f && fronts.Any(m => m.root == s.root)); if (hall == null) { if (sps.Any(s => s.type == "hall" && s.f == f)) mlog.Add($"엘리베이터: {FloorKo[f]}에 문이 없음"); continue; }
                foreach (var m in fronts.Where(m => m.root == hall.root)) { if (m.go.name == "Elev_L") st.left = m.go.transform; else if (m.go.name == "Elev_R") st.right = m.go.transform; NoStatic(m.go); }
                var par = hall.root.Find("Inside/Props") ?? hall.root.Find("Inside") ?? hall.root;
                var sg = SpawnAt("ev_sign", par, V(EvX - TK - .033f, FY[f] + 2.38f, EvZ), Quaternion.Euler(0, 180, 0), "ElevSign"); NoStatic(sg); st.sign = sg.GetComponent<Renderer>();
                var cb = new GameObject("ElevCall"); cb.transform.SetParent(par, false); cb.transform.position = V(EvX - TK - .03f, FY[f] + 1.16f, EvZ - .93f); var cc = cb.AddComponent<BoxCollider>(); cc.size = V(.08f, .30f, .16f); var hb = cb.AddComponent<HN.UniElevatorButton>(); hb.elevator = ev; hb.floor = f; hb.inCar = false; hb.click = click;
                if (st.left && st.right) AddGate(hall, cs, V(EvX, FY[f] + 1.05f, EvZ), V(0, 0, .55f), V(0, 1.05f, 0), Vector3.zero, new[] { st.left, st.right }, false, 0, null, "엘리베이터 " + FloorKo[f]); else mlog.Add($"엘리베이터: {FloorKo[f]} 문짝을 못 찾음");
            }
            return ev;
        }
    }
}
