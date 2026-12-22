using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using HN = Hanul;
using OOS = OutOfService;
using LWG = LotteWorld.Gameplay;

// 모든 층을 한 장면으로 조립한다: 층 → 공간(방·복도·계단·로비) → 보이는 칸(Cell)과 통로(Gate)
namespace HanulBuild
{
    public static partial class Uni
    {
        public class Sp
        {
            public string id, type, label; public int f, cell = -1; public Transform root, game, follow; public List<Bounds> boxes = new(); public Room room; public HallDef hall; public Shaft shaft; public long tris; public int insts; public long ms;
            public List<GameObject> items = new(); public List<Transform> extra = new();
            public Transform Game { get { if (!game) { game = Node("Game", root, Vector3.zero, 0); } return game; } }
        }
        public static readonly List<Sp> sps = new();
        static readonly List<HN.UniWorld.Gate> mgates = new(); static readonly List<string> mlog = new();
        public const string MapDir = "Assets/Maps/University", MapScene = MapDir + "/Map4_University.unity", SfxDir = "Assets/Maps/LotteWorld/Sound/Resources/LotteWorldSfx/";
        public static Transform mapRoot, gameRoot; static Transform[] floorT;
        public static readonly string[] FloorKo = { "지하 1층", "1층", "2층", "3층", "4층", "5층", "6층", "7층", "8층", "9층", "10층", "11층", "12층" };
        static Bounds Bx(float x0, float y0, float z0, float x1, float y1, float z1) { var b = new Bounds(); b.SetMinMax(V(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Min(z0, z1)), V(Mathf.Max(x0, x1), Mathf.Max(y0, y1), Mathf.Max(z0, z1))); return b; }
        static bool InBox(Bounds b, Vector3 p, float pad) { var d = p - b.center; var e = b.extents; return Mathf.Abs(d.x) <= e.x + pad && Mathf.Abs(d.y) <= e.y + pad && Mathf.Abs(d.z) <= e.z + pad; }
        public static Sp SpAt(Vector3 p, float pad = 0) => sps.FirstOrDefault(s => s.boxes.Any(b => InBox(b, p, pad)));
        public static Sp SpOf(string id) => sps.FirstOrDefault(s => s.id == id);
        static AudioClip Clip(string n) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + n + ".wav") ?? AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + n + ".ogg") ?? AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + n + ".mp3"); if (!c) mlog.Add("소리 없음: " + n); return c; }

        static int FloorOfId(string q)
        {
            if (q == "L") return 1; if (q.StartsWith("S:")) { var t = q[2..]; var sh = Shafts.First(x => t.StartsWith(x.id) && int.TryParse(t[x.id.Length..], out _)); return int.Parse(t[sh.id.Length..]); }
            var h = Halls.FirstOrDefault(x => x.id == q); return h != null ? h.fl : R(q).fl;
        }
        // only: 비우면 전부. "F1,F3" = 그 층 전부, "halls" = 방 빼고, 그 밖에는 공간 이름
        public static List<string> MapIds(string only)
        {
            var all = new List<string> { "L" }; all.AddRange(Halls.Select(h => h.id)); foreach (var q in Shafts) for (int f = q.lo; f <= q.hi; f++) all.Add($"S:{q.id}{f}"); int nr = all.Count; all.AddRange(Rooms.Where(r => r.Open).Select(r => r.id));
            if (string.IsNullOrEmpty(only)) return all; var want = only.Split(',').Select(s => s.Trim()).Where(s => s != "").ToList(); bool halls = want.Contains("halls");
            return all.Where((id, i) => want.Contains(id) || want.Contains("F" + FloorOfId(id)) || halls && i < nr).ToList();
        }
        static List<Bounds> StairBoxes(Shaft q, int f)
        {
            var o = new List<Bounds>(); float y = FY[f];
            if (f == q.hi) o.Add(Bx(q.xi0, y, q.zi0, q.xi1, y + q.Top(f), q.zl)); else o.Add(Bx(q.xi0, y, q.zi0, q.xi1, FY[f + 1], q.zi1));
            // 아래층에서 올라오는 계단 위쪽 절반과, 위층으로 가는 계단 위쪽 절반은 두 칸에 걸친다 (눈높이가 층 바닥을 넘는 구간)
            if (f > q.lo) o.Add(Bx(q.bx0, FY[f - 1] + q.Rise(f - 1) / 2 - .1f, q.zl, q.bx1, y + 2.6f, q.zi1));
            if (f < q.hi) o.Add(Bx(q.bx0, y + q.Rise(f) / 2 - .1f, q.zl, q.bx1, FY[f + 1] + 2.6f, q.zi1));
            return o;
        }
        static Sp MakeSp(string q)
        {
            var s = new Sp { id = q };
            if (q == "L") { s.type = "lobby"; s.f = 1; s.label = "로비"; s.root = BuildLobby(floorT[1]); s.boxes.Add(Bx(-13.4f, 0, 0, 13.4f, 8.7f, 17.4f)); s.boxes.Add(Bx(-4.6f, 0, -3.15f, 4.6f, 3.0f, .1f)); return s; }
            if (q.StartsWith("S:")) { var t = q[2..]; var sh = Shafts.First(x => t.StartsWith(x.id) && int.TryParse(t[x.id.Length..], out _)); int f = int.Parse(t[sh.id.Length..]); s.type = "stair"; s.f = f; s.shaft = sh; s.label = sh.name; s.root = BuildStairs(sh, f, floorT[f]); s.boxes.AddRange(StairBoxes(sh, f)); return s; }
            var h = Halls.FirstOrDefault(x => x.id == q);
            if (h != null) { s.type = "hall"; s.f = h.fl; s.hall = h; s.label = h.name; s.root = BuildHall(h, floorT[h.fl]); foreach (var r in Rects(Inset(h.poly, TK))) s.boxes.Add(Bx(r.x0, FY[h.fl], r.z0, r.x1, FY[h.fl] + h.st.H, r.z1)); return s; }
            var rm = R(q); s.type = "room"; s.f = rm.fl; s.room = rm; s.label = rm.name; s.root = BuildRoom(rm, floorT[rm.fl]); float top = FY[rm.fl] + 2.8f; var sh2 = s.root.Find("Shell/Shell"); if (sh2) top = Mathf.Clamp(sh2.GetComponent<Renderer>().bounds.max.y, FY[rm.fl] + 2.5f, FY[rm.fl + 1] - .05f);
            s.boxes.Add(Bx(rm.x0 + .1f, FY[rm.fl], rm.z0 + .1f, rm.x1 - .1f, top, rm.z1 - .1f)); return s;
        }

        // ── 통로 ──
        static void AddGate(Sp a, Sp b, Vector3 c, Vector3 right, Vector3 up, Vector3 depth, Transform[] leaves, bool always, float peek, Transform look, string what)
        {
            if (a == null || b == null || a == b) { mlog.Add($"통로 버림({what}): {(a?.id ?? "없음")} ↔ {(b?.id ?? "없음")} @ {c.x:0.0},{c.y:0.0},{c.z:0.0}"); return; }
            foreach (var g in mgates) if (((g.a == a.cell && g.b == b.cell) || (g.a == b.cell && g.b == a.cell)) && (g.center - c).sqrMagnitude < .6f) return;   // 같은 통로를 양쪽에서 적은 것
            mgates.Add(new HN.UniWorld.Gate { a = a.cell, b = b.cell, center = c, right = right, up = up, depth = depth, leaves = leaves ?? new Transform[0], always = always, peek = peek, look = look });
        }
        static void MapGates()
        {
            // 1층 동쪽 계단: 셔터로 막혀 있다 (열리지 않는 통로. 셔터는 양쪽에서 보인다)
            var e1 = SpOf("E1"); var se1 = SpOf("S:E1"); if (e1 != null && se1 != null) { var q = se1.shaft; float H = e1.hall.st.H; AddGate(e1, se1, V((q.x0 + q.x1) / 2, FY[1] + H / 2, q.z0), V((q.x1 - q.x0) / 2, 0, 0), V(0, H / 2, 0), Vector3.zero, null, false, 0, se1.root.Find("Doors"), "셔터"); }
            // 복도끼리 트인 곳
            foreach (var s in sps.Where(s => s.hall != null).ToList()) foreach (var p in s.hall.pass)
                {
                    if (Mathf.Abs(p.x0 - 9.2f) < .01f && Mathf.Abs(p.x1 - 9.2f) < .01f) continue;   // 엘리베이터 문은 따로
                    float y0 = FY[s.f] + p.y0, y1 = FY[s.f] + p.h; bool px = Mathf.Abs(p.x1 - p.x0) < .001f; Vector3 c = V((p.x0 + p.x1) / 2, (y0 + y1) / 2, (p.z0 + p.z1) / 2), n = px ? Vector3.right : Vector3.forward, r = px ? V(0, 0, Mathf.Abs(p.z1 - p.z0) / 2) : V(Mathf.Abs(p.x1 - p.x0) / 2, 0, 0);
                    var t = V(c.x, FY[s.f] + Mathf.Max(1.0f, p.y0 + .3f), c.z); var a = SpAt(t - n * .45f); var b = SpAt(t + n * .45f); if (a == null || b == null) { if (p.y0 < .5f) mlog.Add($"트인 곳 한쪽이 비어 있음: {s.id} @ {c.x:0.0},{c.z:0.0} ({(a ?? b)?.id})"); continue; }
                    AddGate(a, b, c, r, V(0, (y1 - y0) / 2, 0), Vector3.zero, null, true, 0, null, "트인 곳 " + s.id);
                }
            // 계단: 층과 층 사이 (오르내리는 길 위쪽 절반이 통로)
            foreach (var q in Shafts) for (int f = q.lo; f < q.hi; f++)
                {
                    var a = SpOf($"S:{q.id}{f}"); var b = SpOf($"S:{q.id}{f + 1}"); if (a == null || b == null) continue; float y0 = FY[f] + q.Rise(f) / 2, y1 = FY[f + 1] + 2.6f, z0 = q.zl, z1 = q.zh(f);
                    AddGate(a, b, V((q.bx0 + q.bx1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V((q.bx1 - q.bx0) / 2, 0, 0), V(0, (y1 - y0) / 2, 0), V(0, 0, (z1 - z0) / 2), null, true, 0, null, "계단");
                }
            // 문짝 없이 트인 방 입구 (매장, 자동문)
            foreach (var s in sps.Where(s => s.room != null).ToList()) foreach (var d in s.room.doors) if (d.style is "none" or "auto")
                    {
                        var r = s.room; float z = d.wall == 'N' ? r.z1 : r.z0; var t = V(d.at, FY[r.fl] + 1, z); AddGate(SpAt(t + Vector3.back * .45f), SpAt(t + Vector3.forward * .45f), V(d.at, FY[r.fl] + d.h / 2, z), V(d.w / 2, 0, 0), V(0, d.h / 2, 0), Vector3.zero, null, true, 0, null, "입구 " + r.id);
                    }
        }

        // ── 한 장면으로 ──
        public static string MapBuild(string only, string opt)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); mlog.Clear(); opt ??= ""; if (EditorApplication.isPlaying) return "플레이 중에는 못 함";
            TexImport(); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Mats(); marks.Clear(); sumTris = 0; sumInst = 0; sps.Clear(); mgates.Clear();
            Packs.Lod = false; Packs.Float = true; Packs.Open(MapDir + "/Meshes", true); Shot.Air();
            mapRoot = new GameObject("U_Map").transform; gameRoot = new GameObject("U_Gameplay").transform; floorT = new Transform[13]; for (int f = 0; f < 13; f++) floorT[f] = Node($"F{f:00} {FloorKo[f]}", mapRoot, Vector3.up * FY[f], 0);
            var ids = MapIds(only); int fail = 0;
            foreach (var id in ids)
            {
                long t0 = sw.ElapsedMilliseconds, a = sumTris; int n = sumInst; Sp s = null;
                try { s = MakeSp(id); } catch (Exception e) { fail++; mlog.Add($"!! {id} 짓다 실패: {e.GetBaseException().Message}"); var bad = floorT[FloorOfId(id)]; continue; }
                s.cell = sps.Count; s.tris = sumTris - a; s.insts = sumInst - n; s.ms = sw.ElapsedMilliseconds - t0; sps.Add(s);
            }
            long tBuild = sw.ElapsedMilliseconds; Physics.SyncTransforms();
            MapGates(); int nd = WireDoors(); int nl = WireLocked(); var ev = MapElevator(); if (!opt.Contains("nogame")) MapGame(ev); if (!opt.Contains("noprobe")) MapProbes(); MapWorld();
            AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), MapScene);
            var o = new List<string> { $"공간 {sps.Count}/{ids.Count} (실패 {fail}), 삼각형 {sumTris:N0}, 물건 {sumInst:N0}, 메시 {Packs.saved} 재사용 {Packs.reused} {Packs.bytes / 1e6:0.0}MB", $"통로 {mgates.Count} (문 {nd}, 잠긴 문 {nl}), 표시 " + string.Join(", ", marks.GroupBy(m => m.type).Select(m => m.Key + " " + m.Count())), $"짓기 {tBuild / 1000}s, 전체 {sw.ElapsedMilliseconds / 1000}s, 장면 {new FileInfo(MapScene).Length / 1e6:0.0}MB" };
            o.Add("무거운 공간: " + string.Join(", ", sps.OrderByDescending(s => s.tris).Take(12).Select(s => $"{s.id} {s.tris / 1000}k/{s.insts}"))); o.AddRange(mlog.Take(60)); if (mlog.Count > 60) o.Add($"… 그 밖에 {mlog.Count - 60}줄"); return string.Join("\n", o);
        }
        // 칸과 통로를 UniWorld 에 적는다
        static void MapWorld()
        {
            var w = Node("World", gameRoot, Vector3.zero, 0).gameObject.AddComponent<HN.UniWorld>();
            w.cells = sps.Select(s => new HN.UniWorld.Cell { name = s.id + " " + s.label, floor = s.f, roots = new[] { s.root.Find("Shell"), s.root.Find("Inside"), s.game }.Concat(s.extra).Where(t => t).ToArray(), boxes = s.boxes.ToArray(), items = s.items.ToArray(), lamps = new Vector3[0], follow = s.follow }).ToArray(); w.gates = mgates.ToArray();
            var pw = UnityEngine.Object.FindAnyObjectByType<HN.UniPower>(); if (pw) MapLamps(pw);
        }
    }
}
