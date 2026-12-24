using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 복도·홀·엘리베이터 앞. 좌표는 세계 x,z 그대로, 높이는 그 층 바닥 기준
namespace HanulBuild
{
    public static partial class Uni
    {
        // 벽 한 면. 안에서 볼 때 왼쪽 아래가 o, 오른쪽이 u, 홀 안쪽이 n
        public class Seg
        {
            public int i; public Vector3 o, u, n; public float L, yaw; public readonly List<(float a, float b, float y0, float y1)> used = new();
            public Vector3 P(float s, float y = 0, float d = 0) => o + u * s + Vector3.up * y + n * d; public float S(Vector3 p) => Vector3.Dot(p - o, u);
            public bool Free(float a, float b, float y0 = 0, float y1 = 2.6f) => a > .05f && b < L - .05f && !used.Any(q => q.a < b && q.b > a && q.y0 < y1 && q.y1 > y0); public void Use(float a, float b, float y0 = 0, float y1 = 2.6f) => used.Add((a, b, y0, y1));
            // [a,b] 안에서 비어 있는 구간들
            public List<(float a, float b)> Gaps(float a, float b, float y0 = 0, float y1 = 2.6f) { var o = new List<(float, float)>(); float c = Mathf.Max(a, .06f); b = Mathf.Min(b, L - .06f); foreach (var q in used.Where(q => q.y0 < y1 && q.y1 > y0 && q.b > a && q.a < b).OrderBy(q => q.a)) { if (q.a > c + .01f) o.Add((c, q.a)); c = Mathf.Max(c, q.b); } if (b > c + .01f) o.Add((c, b)); return o; }
        }
        public class HallDef { public string id, name; public int fl; public Vector2[] poly; public Style st; public List<Pass> pass = new(); public Func<Seg, bool> win; public Func<Seg, string> winMat; public Action<HallDef, List<Seg>, Dresser> dress; public int Seed => K2.Hash("hall" + id); }
        static Vector2[] Pl(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(q => { var c = q.Split(','); return new Vector2(float.Parse(c[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(c[1], System.Globalization.CultureInfo.InvariantCulture)); }).ToArray();
        static Vector2[] MirX(Vector2[] p) => p.Select(q => new Vector2(-q.x, q.y)).Reverse().ToArray();
        const string PWing = "-67.5,8.5 -13.5,8.5 -13.5,11.5 -59.5,11.5 -59.5,14.5 -67.5,14.5", PTower = "-13.5,8.5 13.5,8.5 13.5,11.5 4.7,11.5 4.7,18 9.2,18 9.2,24.3 4.7,24.3 4.7,28 -4.7,28 -4.7,21 -13.5,21 -13.5,18 -4.7,18 -4.7,11.5 -13.5,11.5", PCore = "-4.7,17.5 4.7,17.5 4.7,18 9.2,18 9.2,24.3 4.7,24.3 4.7,28 -4.7,28 -4.7,21 -13.5,21 -13.5,18 -4.7,18",
            PB1 = "-46.5,3.5 -38.5,3.5 -38.5,8.5 -13.5,8.5 -13.5,11.5 -38.5,11.5 -38.5,20.5 -46.5,20.5", PSky = "-13.5,8.5 13.5,8.5 13.5,18 9.2,18 9.2,24.3 4.7,24.3 4.7,28 -4.7,28 -4.7,21 -13.5,21", PFoyer = "-67.5,11.5 -46.5,11.5 -46.5,22.5 -50,22.5 -50,16.5 -59.5,16.5 -59.5,14.5 -67.5,14.5", PGlass = "-46.5,12.1 -13.5,12.1 -13.5,15.9 -46.5,15.9", PTop = "-13.5,16 13.5,16 13.5,18 9.2,18 9.2,24.3 7,24.3 7,20.4 -3.4,20.4 -3.4,21 -13.5,21";

        static void Mats_halls()
        {
            K2.Mt("frostS", "textile", .4f, 120, 134, 146, .85f, 0, .25f, C(.34f, .52f, 1f, .030f)); K2.Mt("frostN", "textile", .4f, 96, 106, 114, .85f, 0, .25f, C(.34f, .46f, .8f, .008f)); foreach (var m in new[] { "frostS", "frostN" }) K2.Mats[m].globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            K2.Mt("dadoM", "paint", 1.5f, 120, 62, 56, .95f, 0, .5f); K2.Mt("dadoG", "paint", 1.5f, 92, 118, 104, .95f, 0, .5f); K2.Mt("hallO", "oak", 1.6f, 168, 118, 76, 1.9f, 0, .5f); K2.Mt("stepT", "terrazzo", .95f, 208, 204, 196, .95f, 0, .5f);
        }
        // ── 문 목록 (방 + 계단실) ──
        static bool TOpen(int f) => f <= 1 || f >= 6 && f <= 9; static bool T2Open(int f) => f >= 9;
        static List<(Opening d, Room r, bool locked)> DoorsOf(int f)
        {
            var o = new List<(Opening, Room, bool)>(); foreach (var r in Rooms.Where(q => q.fl == f && q.state != 'h')) foreach (var d in r.doors) o.Add((d, r, r.state == 'l'));
            Opening S(float x) => new() { wall = 'S', at = x, style = "steel2", dbl = 1, w = 1.72f, h = 2.15f }; if (f <= 11) o.Add((S(-6.95f), new Room { id = "T", num = "", name = "중앙 계단", kind = "stair", fl = f, x0 = -9.2f, x1 = -4.7f, z0 = 21, z1 = 28, state = 's', plate = -1 }, !TOpen(f))); if (f >= 1) o.Add((S(-11.35f), new Room { id = "T2", num = "", name = "비상 계단", kind = "stair", fl = f, x0 = -13.5f, x1 = -9.2f, z0 = 21, z1 = 28, state = 's', plate = -1 }, !T2Open(f))); return o;
        }
        static Vector3 DoorPos(Opening d, Room r) => d.wall == 'N' ? V(d.at, 0, r.z1) : d.wall == 'S' ? V(d.at, 0, r.z0) : d.wall == 'E' ? V(r.x1, 0, d.at) : V(r.x0, 0, d.at);

        // ── 벽·바닥·천장 ──
        static List<Seg> HallWalls(HallDef h, List<(Seg s, float at, Opening d, Room r, bool locked)> found)
        {
            var st = h.st; var poly = h.poly; var p = Inset(poly, TK); int n = p.Length; float H = st.H; var rs = Rects(p); var segs = new List<Seg>(); var doors = DoorsOf(h.fl);
            if (st.floor != null) { if (st.floor is "tzz" or "floor" or "oldtile") foreach (var r in rs) HallFloor(st, r.x0, r.x1, r.z0, r.z1); else k.Flat(() => { foreach (var r in rs) k.Quad(st.floor, V(r.x0, 0, r.z0), V(r.x0, 0, r.z1), V(r.x1, 0, r.z1), V(r.x1, 0, r.z0)); }); }
            if (st.ceil != null) k.Flat(() => { foreach (var r in rs) k.Quad(st.ceil, V(r.x0, H, r.z1), V(r.x0, H, r.z0), V(r.x1, H, r.z0), V(r.x1, H, r.z1)); }); foreach (var r in Rects(poly)) { k.ColB(r.x0, r.x1, -.2f, 0, r.z0, r.z1); k.ColCeil(r.x0, r.x1, H, H + .15f, r.z0, r.z1); }
            for (int i = 0; i < n; i++)
            {
                Vector3 a = V(p[i].x, 0, p[i].y), b = V(p[(i + 1) % n].x, 0, p[(i + 1) % n].y); float L = (b - a).magnitude; if (L < .01f) continue; var o = b; var u = (a - b) / L; var nn = Vector3.Cross(Vector3.up, u); var sg = new Seg { i = i, o = o, u = u, n = nn, L = L, yaw = Quaternion.LookRotation(-nn).eulerAngles.y }; segs.Add(sg); var hs = new List<Hole>(); Vector3 pa = V(poly[i].x, 0, poly[i].y), pb = V(poly[(i + 1) % n].x, 0, poly[(i + 1) % n].y); var e = (pb - pa).normalized;
                bool On(Vector3 q) { var d = q - pa; float s = Vector3.Dot(d, e); return s > -.01f && s < (pb - pa).magnitude + .01f && (d - e * s).magnitude < .02f; }
                foreach (var (d, r, lk) in doors) { var q = DoorPos(d, r); if (!On(q)) continue; float s = sg.S(q), w = d.w / 2 + .05f; hs.Add(new Hole { a = s - w, b = s + w, y0 = 0, y1 = d.h + .05f, dep = TK, rev = st.wall }); sg.Use(s - w - .10f, s + w + .10f); found.Add((sg, s, d, r, lk)); k.Quad("darkst", sg.P(s - w, 0, 0), sg.P(s - w, 0, -2 * TK), sg.P(s + w, 0, -2 * TK), sg.P(s + w, 0, 0)); }
                foreach (var g in h.pass) { Vector3 c0 = V(g.x0, 0, g.z0), c1 = V(g.x1, 0, g.z1); if (!On((c0 + c1) / 2)) continue; float s0 = sg.S(c0), s1 = sg.S(c1), lo = Mathf.Max(0, Mathf.Min(s0, s1)), hi = Mathf.Min(L, Mathf.Max(s0, s1)); if (hi - lo < .05f) continue; hs.Add(new Hole { a = lo, b = hi, y0 = g.y0, y1 = Mathf.Min(g.h, H), dep = g.full ? 0 : TK, rev = g.rev ?? st.wall }); if (g.full) { float ty = Mathf.Min(g.h, H); foreach (int sd in new[] { 0, 1 }) { var oo = sd == 0 ? sg.P(lo) : sg.P(hi, 0, -TK); var uu = sd == 0 ? -nn : nn; k.Flat(() => { QN(st.dado > 0 ? st.lo : st.wall, oo, uu, Vector3.up, TK, st.dado); QN(st.wall, oo + Vector3.up * st.dado, uu, Vector3.up, TK, ty - st.dado); }); if (st.baseb != null) Band(st.baseb, oo, uu, TK, 0, .10f, .012f, null); if (st.rail != null && st.dado > 0) Band(st.rail, oo, uu, TK, st.dado - .045f, st.dado + .045f, .022f, null); } if (ty < H - .01f) QN(st.wall, sg.P(lo, ty, -TK), u, nn, hi - lo, TK); } sg.Use(lo - .08f, hi + .08f); if (g.y0 < .01f) k.Quad(g.full ? st.floor ?? "darkst" : "darkst", sg.P(lo), sg.P(lo, 0, -TK), sg.P(hi, 0, -TK), sg.P(hi)); }
                List<Hole> wl = null; if (h.win != null && h.win(sg)) { wl = WinHoles(L, st.sill, Mathf.Min(st.head, H - .1f), 2.6f); hs.AddRange(wl.Select(q => { q.rev = st.wall; return q; })); foreach (var w in wl) sg.Use(w.a - .05f, w.b + .05f, .7f, 2.6f); }
                WallP(o, u, L, H, st.wall, st.lo, st.dado, hs); if (st.baseb != null) Band(st.baseb, o, u, L, 0, .10f, .012f, hs); if (st.rail != null && st.dado > 0) Band(st.rail, o, u, L, st.dado - .045f, st.dado + .045f, .022f, hs, .075f); if (st.ceil == "ctile") Band("white", o, u, L, H - .022f, H, .022f, hs.Where(q => q.y1 > H - .03f).ToList(), 0); if (wl != null) { var ow = st.win; st.win = h.winMat?.Invoke(sg) ?? ow; for (int j = 0; j < wl.Count; j++) Window(o, u, wl[j], st, K2.Hash(h.id + i + "_" + j)); st.win = ow; }
            }
            return segs;
        }
        // 테라조 바닥: 황동 줄눈, 긴 쪽 가장자리에 짙은 띠
        static void HallFloor(Style st, float x0, float x1, float z0, float z1)
        {
            float w = x1 - x0, d = z1 - z0; string m = st.floor, gr = m == "oldtile" ? "grout" : "goldD"; bool alongX = w > d * 2 && d < 3.4f, alongZ = d > w * 2 && w < 3.4f; float b = .16f;
            void S(string mm, float a0, float a1, float c0, float c1, float su, float sw) { if (a1 - a0 < .03f || c1 - c0 < .03f) return; su = (a1 - a0) / Mathf.Max(1, Mathf.Round((a1 - a0) / su)); sw = (c1 - c0) / Mathf.Max(1, Mathf.Round((c1 - c0) / sw)); k.Slabs((x, y, c) => mm, V(a0, 0, c0), Vector3.right, Vector3.forward, a1 - a0, c1 - c0, su, sw, .0045f, .05f, false, gr, .0012f); }
            if (m == "oldtile") { k.Flat(() => k.Quad(m, V(x0, 0, z0), V(x0, 0, z1), V(x1, 0, z1), V(x1, 0, z0))); return; } string bm = m == "floor" ? "band" : "tzB"; if (alongX) { S(m, x0, x1, z0 + b, z1 - b, .95f, 2.6f); S(bm, x0, x1, z0, z0 + b, .95f, b); S(bm, x0, x1, z1 - b, z1, .95f, b); } else if (alongZ) { S(m, x0 + b, x1 - b, z0, z1, 2.6f, .95f); S(bm, x0, x0 + b, z0, z1, b, .95f); S(bm, x1 - b, x1, z0, z1, b, .95f); } else S(m, x0, x1, z0, z1, 1.25f, .95f);
        }
        // ── 안내판 ── 칸(c,r)에서 가로 cw 칸, 세로 rh 칸
        static void Sig(int c, int r, int cw, int rh, Vector3 p, float yaw, float w, float th = .012f) => At(p, yaw, () => { float h = w * rh / (2f * cw), e = .0006f; if (th > 0) k.RBox("steel", V(0, 0, th / 2), V(w + .02f, h + .02f, th), .002f); k.Img("signs", V(0, 0, -.0012f), Vector3.right, Vector3.up, w, h, c / 8f + e, 1 - (r + rh) / 16f + e, (c + cw) / 8f - e, 1 - r / 16f - e); });
        static void FloorNo(int f, Vector3 p, float yaw, float w) => Sig(f % 8, f / 8 * 2, 1, 2, p, yaw, w);
        static void Evac(Vector3 p, float yaw, int f, float w = .84f) => At(p, yaw, () => { float h = w / 2, e = .001f; k.RBox("steel", V(0, 0, .006f), V(w + .05f, h + .05f, .02f), .004f); int c = f % 2, r = f / 2; k.Img("maps", V(0, 0, -.0052f), Vector3.right, Vector3.up, w, h, c * .5f + e, 1 - (r + 1) / 7f + e, c * .5f + .5f - e, 1 - r / 7f - e); });
        // 벽에서 튀어나온 양면 표지 (5 화장실, 6 엘리베이터, 7 계단)
        static void FlagSign(Vector3 p, float yaw, int c) => I("flagsign" + c, p, yaw, () => { k.RBox("steel", V(0, 0, -.01f), V(.05f, .34f, .02f), .003f); foreach (int s in new[] { -1, 1 }) At(V(0, 0, -.19f), s * 90, () => { k.Img("signs", V(0, 0, -.0065f), Vector3.right, Vector3.up, .32f, .32f, c / 8f + .001f, 1 - 4 / 16f + .001f, (c + 1) / 8f - .001f, 1 - 2 / 16f - .001f); }); k.RBox("steel", V(0, 0, -.19f), V(.011f, .335f, .335f), .002f); });
        // 매단 안내판: 앞·뒤 그림 칸
        static void HangSign(Vector3 p, float yaw, (int c, int r) a, (int c, int r) b, float w = 1.5f) => I($"hangsign_{a.c}{a.r}_{b.c}{b.r}", p, yaw, () => { float h = w / 8; k.RBox("navy", Vector3.zero, V(w + .04f, h + .05f, .045f), .006f); Sig(a.c, a.r, 4, 1, V(0, 0, -.0235f), 0, w, 0); Sig(b.c, b.r, 4, 1, V(0, 0, .0235f), 180, w, 0); foreach (int s in new[] { -1, 1 }) k.Tube("steel", .006f, 6, 1, V(s * w * .42f, h / 2, 0), V(s * w * .42f, .9f, 0)); });

        // ── 복도 소품 ──
        static void Bench(Vector3 p, float yaw, float w = 1.8f, string m = "oakl") => I($"bench_{m}_{F1(w)}", p, yaw, () => { foreach (int s in new[] { -1, 1 }) { float x = s * (w / 2 - .22f); k.Tube("iron", .016f, 6, 1, V(x, .01f, -.07f), V(x, .42f, -.07f), V(x, .42f, -.42f), V(x, .01f, -.42f)); k.Tube("iron", .014f, 6, 1, V(x, .42f, -.07f), V(x, .86f, -.02f)); } for (int i = 0; i < 4; i++) B(m, -w / 2, w / 2, .435f, .46f, -.46f + i * .103f, -.375f + i * .103f); foreach (var y in new[] { .62f, .76f }) At(V(0, y, -.035f), 0, () => B(m, -w / 2, w / 2, -.045f, .045f, -.012f, .012f), 8); k.ColB(-w / 2, w / 2, 0, .46f, -.47f, 0); k.ColB(-w / 2, w / 2, .46f, .82f, -.06f, 0); });
        static void Pil(Seg s, float at, Style st) { float H = st.H; At(s.P(at), s.yaw, () => { float d = st.dado; k.RB(st.wall, -.24f, .24f, d, H, -.11f, .02f, .010f); if (d > 0) { k.RB(st.lo, -.24f, .24f, 0, d, -.11f, .02f, .010f); if (st.rail != null) k.RB(st.rail, -.262f, .262f, d - .045f, d + .045f, -.132f, .02f, .006f); } if (st.baseb != null) k.RB(st.baseb, -.25f, .25f, 0, .10f, -.122f, .02f, .004f); k.ColB(-.24f, .24f, 0, H, -.11f, .02f); }); s.Use(at - .28f, at + .28f); }
        // 강의실 쪽 높은 창(뿌연 유리)
        static void Cler(Vector3 p, float yaw, float w, bool south) => I($"cler_{F1(w)}_{(south ? "S" : "N")}", p, yaw, () => { string f = "orwood"; foreach (var (y0, y1) in new[] { (1.62f, 1.665f), (2.295f, 2.34f) }) B(f, -w / 2, w / 2, y0, y1, -.022f, .01f); int n = Mathf.Max(2, Mathf.RoundToInt(w / .82f)); for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(-w / 2 + .022f, w / 2 - .022f, i / (float)n); B(f, x - .022f, x + .022f, 1.665f, 2.295f, -.018f, .01f); } k.Box(south ? "frostS" : "frostN", -w / 2, w / 2, 1.665f, 2.295f, -.005f, -.004f, "000010"); });
        // 철제 자판기 (kind 0 음료, 1 과자). 꺼짐
        static void Vending(Vector3 p, float yaw, int kind, bool on = false) => I($"vending{kind}{(on ? "on" : "")}", p, yaw, () =>
        {
            string m = kind == 0 ? "blue" : kind == 1 ? "red" : "cream"; k.RBox(m, V(0, .93f, -.36f), V(.98f, 1.82f, .72f), .02f); k.RBox("dark", V(0, .03f, -.36f), V(.9f, .06f, .62f), .004f); k.Box("dark", -.44f, .20f, .66f, 1.72f, -.7225f, -.7205f, "000010"); k.Img("goods", V(-.12f, 1.19f, -.7235f), Vector3.right, Vector3.up, .60f, 1.0f, kind * .02f, .02f, .55f + kind * .02f, .98f); k.Box("glass", -.44f, .20f, .66f, 1.72f, -.740f, -.738f, "000010"); foreach (var (a, b, c, d) in new[] { (-.46f, -.43f, .64f, 1.74f), (.19f, .22f, .64f, 1.74f), (-.46f, .22f, .62f, .655f), (-.46f, .22f, 1.715f, 1.75f) }) B("steel", a, b, c, d, -.745f, -.715f, .003f);
            B("dgrey", .25f, .45f, .95f, 1.62f, -.728f, -.715f, .003f); k.Box(on ? "ledG" : "off", .28f, .42f, 1.50f, 1.57f, -.7295f, -.7285f, "000010"); for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) B("lgrey", .285f + j * .047f, .322f + j * .047f, 1.24f + i * .05f, 1.278f + i * .05f, -.733f, -.727f, .002f); B("steel", .30f, .40f, 1.05f, 1.15f, -.735f, -.727f, .003f); B("dark", -.40f, .16f, .22f, .46f, -.724f, -.70f, .004f); B(m, -.38f, .14f, .24f, .44f, -.729f, -.722f, .004f); k.ColB(-.49f, .49f, 0, 1.84f, -.73f, 0);
        });
        // ── 엘리베이터 앞 ── real = 나중에 움직이는 문. 멈춘 승강기는 벽이 뚫려 있지 않으므로 문짝을 벽면 앞에 세운다 (안쪽에 두면 벽에 묻힌다)
        static void ElevFront(Vector3 p, float yaw, int f, bool real) => At(p, yaw, () =>
        {
            I("elevframe", V(0, 0, 0), 0, () => { foreach (int s in new[] { -1, 1 }) { B("steel", s > 0 ? .55f : -.70f, s > 0 ? .70f : -.55f, 0, 2.25f, -.022f, .10f, .005f); } B("steel", -.55f, .55f, 2.10f, 2.25f, -.022f, .10f, .005f); k.Box("steel", -.55f, .55f, 0, .004f, -.02f, .2f, "000100"); B("steel", .86f, 1.00f, .98f, 1.34f, -.014f, .004f, .003f); foreach (int s in new[] { -1, 1 }) { k.Cyl2("dgrey", V(.93f, 1.16f + s * .065f, -.014f), Vector3.back, .022f, .006f, 14); k.Cyl2("white", V(.93f, 1.16f + s * .065f, -.020f), Vector3.back, .016f, .002f, 12); } B("dark", -.17f, .17f, 2.31f, 2.45f, -.03f, .004f, .004f); }, 0, 0, false);
            FloorNo(f, V(-1.0f, 1.62f, -.012f), 0, .30f); for (int s = -1; s <= 1; s += 2) I("elevleaf", V(s * .275f, 0, real ? .085f : -.008f), s < 0 ? 0 : 180, () => { B("lgrey", -.275f, .274f, .006f, 2.10f, -.016f, .016f, .003f); foreach (int q in new[] { -1, 1 }) k.Box("steel", -.22f, .21f, .30f, 1.95f, q < 0 ? -.0172f : .0162f, q < 0 ? -.0162f : .0172f, q < 0 ? "000010" : "000001"); k.ColB(-.275f, .275f, 0, 2.1f, -.03f, .03f); }, 0, 0, true, real ? (s < 0 ? "Elev_L" : "Elev_R") : "ElevLeaf", real ? TagElev : null); if (!real) k.Box("gi", -.55f, .55f, 0, 2.1f, .12f, .121f, "000010");
        });
        static void TagElev(GameObject g) => marks.Add(new Mark { type = "elev", go = g, root = curRoot });

        // ── 물건 놓을 자리 고르기 ──
        public class Dresser
        {
            public HallDef h; public List<Seg> S; public List<(float x0, float x1, float z0, float z1)> R; public List<Vector4> blocks = new();
            public Dresser(HallDef h, List<Seg> s) { this.h = h; S = s; R = Rects(Inset(h.poly, TK)); }
            // 벽에 폭 w, 높이 y0~y1 물건. 성공하면 draw(벽면 바닥점, yaw)
            public readonly List<(Vector3 p, float w, Seg s)> bulk = new(); bool Clear(Seg s, float a, float w) { var p = s.P(a); return !bulk.Any(b => b.s != s && (b.p - p).magnitude < 3.4f && Mathf.Abs(Vector3.Dot(b.p - p, s.u)) < (b.w + w) / 2 + .5f); }
            public bool Wall(float w, float y0, float y1, Action<Vector3, float> draw, Func<Seg, float, bool> ok = null, float pad = .06f, bool big = false) { var l = S.Where(s => s.L > w + .2f).ToList(); if (l.Count == 0) return false; float sum = l.Sum(s => s.L); for (int t = 0; t < 60; t++) { float q = Rf(0, sum); Seg s = l[^1]; foreach (var c in l) { if (q < c.L) { s = c; break; } q -= c.L; } float a = Rf(w / 2 + .06f, s.L - w / 2 - .06f); if (!s.Free(a - w / 2 - pad, a + w / 2 + pad, y0, y1) || ok != null && !ok(s, a) || big && !Clear(s, a, w)) continue; s.Use(a - w / 2 - pad, a + w / 2 + pad, y0, y1); if (big) bulk.Add((s.P(a), w, s)); draw(s.P(a), s.yaw); return true; } return false; }
            // 지정한 세계 자리(가장 가까운 벽)에 놓기
            public bool WallAt(float x, float z, float w, float y0, float y1, Action<Vector3, float> draw, float slide = 1.5f) { var c = V(x, 0, z); Seg best = null; float bd = 9; foreach (var s in S) { float a = Mathf.Clamp(s.S(c), w / 2, Mathf.Max(w / 2, s.L - w / 2)); float d = (s.P(a) - c).magnitude; if (d < bd) { bd = d; best = s; } } if (best == null) return false; float at = best.S(c); for (float k = 0; k <= slide; k += .1f) foreach (int q in new[] { 1, -1 }) { float a = at + k * q; if (!best.Free(a - w / 2, a + w / 2, y0, y1)) continue; best.Use(a - w / 2, a + w / 2, y0, y1); if (y0 < .3f && w > .45f) bulk.Add((best.P(a), w, best)); draw(best.P(a), best.yaw); return true; } return false; }
            public Vector3 Floor(float m = .4f) { float sum = R.Sum(r => (r.x1 - r.x0) * (r.z1 - r.z0)), q = Rf(0, sum); var c = R[0]; foreach (var r in R) { float a = (r.x1 - r.x0) * (r.z1 - r.z0); if (q < a) { c = r; break; } q -= a; } return V(Rf(Mathf.Min(c.x0 + m, c.x1 - .05f), Mathf.Max(c.x1 - m, c.x0 + .05f)), 0, Rf(Mathf.Min(c.z0 + m, c.z1 - .05f), Mathf.Max(c.z1 - m, c.z0 + .05f))); }
        }
        // 기본 꾸밈: 기둥, 높은 창, 문패, 잠긴 문, 등, 천장 기기
        static Dresser HallBase(HallDef h, List<Seg> S, List<(Seg s, float at, Opening d, Room r, bool locked)> ds, bool pil = true)
        {
            var st = h.st; var D = new Dresser(h, S); float H = st.H;
            Elevs(h, S); foreach (var (s, at, d, r, lk) in ds)
            {
                var q = s.P(at, 0, -TK); if (r.kind == "stair") { if (lk) { LockedDoor(q, s.yaw, d, TagLocked); } else doorLater.Add(() => { FrameI(q, s.yaw, d); Leaves(q, s.yaw, d, TagDoor); }); FlagSign(s.P(at + d.w / 2 + .30f, 2.28f), s.yaw, 7); s.Use(at + d.w / 2, at + d.w / 2 + .5f, 2.0f, 2.6f); if (!lk) Exit(s.P(at, 2.40f, .075f), s.yaw, false, 1.3f); else Sig(4, 12, 4, 2, s.P(at, 1.55f, -.055f), s.yaw, .40f, .004f); continue; }
                if (lk) LockedDoor(q, s.yaw, d, TagLocked); if (d.plate >= 0 && d.style is not ("none" or "shutter" or "auto")) { Plate(s.P(at + d.w / 2 + .40f, 1.60f, .006f), s.yaw, d.plate); s.Use(at + d.w / 2, at + d.w / 2 + .62f, 1.4f, 1.8f); } if (d.style == "wc") { FlagSign(s.P(at + d.w / 2 + .30f, 2.28f), s.yaw, 5); s.Use(at + d.w / 2, at + d.w / 2 + .5f, 2.0f, 2.6f); }
            }
            foreach (var s in S.Where(s => Mathf.Abs(s.u.x) > .9f))
            {
                float wz = s.P(0, 0, -TK).z; bool south = s.n.z > 0; var rs = Rooms.Where(r => r.fl == h.fl && r.state != 'h' && Mathf.Abs((south ? r.z1 : r.z0) - wz) < .02f).ToList(); if (pil) foreach (var x in rs.SelectMany(r => new[] { r.x0, r.x1 }).Distinct()) { float a = s.S(V(x, 0, wz)); if (a > .5f && a < s.L - .5f && s.Free(a - .30f, a + .30f)) Pil(s, a, st); }
                foreach (var r in rs.Where(r => r.kind is "lecture" or "biglect" or "computer" or "sci" or "arch" or "nurse" or "step")) { float a = s.S(V(r.x0, 0, wz)), b = s.S(V(r.x1, 0, wz)); if (a > b) (a, b) = (b, a); int c = 0; foreach (var g in s.Gaps(a, b, 1.5f, 2.45f).OrderByDescending(g => g.b - g.a)) { float w = Mathf.Min(3.30f, g.b - g.a - .5f); if (w < 2.2f || c++ > 1) break; w = w > 3.2f ? 3.30f : 2.46f; float m = (g.a + g.b) / 2; Cler(s.P(m), s.yaw, w, south); s.Use(m - w / 2 - .05f, m + w / 2 + .05f, 1.5f, 2.45f); } }
            }
            if (st.lights) foreach (var r in D.R) { float w = r.x1 - r.x0, d = r.z1 - r.z0; if (w < 1.4f || d < 1.4f) continue; int nx = Mathf.Max(1, Mathf.RoundToInt(w / 3.6f)), nz = Mathf.Max(1, Mathf.RoundToInt(d / 3.3f)); for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { var q = V(Mathf.Lerp(r.x0, r.x1, (i + .5f) / nx), H, Mathf.Lerp(r.z0, r.z1, (j + .5f) / nz)); if (Ch(.05f)) { if (Ch(.5f)) I("fluorfall", q, w > d ? 90 : 0, () => FluorFall(Vector3.zero), 0, 0, false); } else I("fluor", q, w > d ? 90 : 0, () => Fluor(Vector3.zero), 0, 0, false); if ((i + j) % 2 == 0) I("sprinkler", q + (w > d ? V(1.1f, 0, .5f) : V(.5f, 0, 1.1f)), 0, () => Sprinkler(Vector3.zero), 0, 0, false); else I("smoke", q + (w > d ? V(1.2f, 0, -.5f) : V(-.5f, 0, 1.2f)), 0, () => Smoke(Vector3.zero), 0, 0, false); if (i % 3 == 1) I("diffuser", q + (w > d ? V(1.8f, -.03f, 0) : V(0, -.03f, 1.6f)), 0, () => Diffuser(Vector3.zero, .55f), 0, 0, false); } }
            return D;
        }
        // 쓰던 흔적: 얼룩, 빠진 천장판, 종이
        static void HallWear(Dresser D, float k1 = 1)
        {
            float area = D.R.Sum(r => (r.x1 - r.x0) * (r.z1 - r.z0)), wl = D.S.Sum(s => s.L), H = D.h.st.H; int n = Mathf.RoundToInt(wl / 9 * k1); for (int i = 0; i < n; i++) { var s = D.S[Ri(D.S.Count)]; if (s.L < 1.6f) continue; int t = new[] { 0, 2, 3, 2 }[Ri(4)]; float w = t == 0 ? Rf(.5f, 1.1f) : Rf(.7f, 1.5f), a = Rf(w / 2 + .1f, s.L - w / 2 - .1f), h = t == 0 ? Rf(.9f, 1.5f) : Rf(.5f, .9f), y = t == 0 ? H - h / 2 - .03f : t == 3 ? Rf(.45f, .8f) : Rf(.3f, .7f); if (!s.Free(a - w / 2, a + w / 2, y - h / 2, y + h / 2)) continue; WallStain(s.P(a, y), s.yaw, w, h, t); }
            for (int i = 0; i < Mathf.RoundToInt(area / 34 * k1); i++) { var p = D.Floor(.7f); FloorStain(p, Rf(0, 360), Rf(.8f, 1.8f), Rf(.6f, 1.4f), Ri(2, 4)); } if (D.h.st.ceil == "ctile") { for (int i = 0; i < Mathf.RoundToInt(area / 30 * k1); i++) { var p = D.Floor(.7f); CeilStain(V(p.x, H, p.z), Rf(.7f, 1.5f)); } for (int i = 0; i < Mathf.RoundToInt(area / 55 * k1); i++) { var p = D.Floor(.8f); CeilHole(V(p.x, H, p.z), Ri(3)); } }
            for (int i = 0; i < Mathf.RoundToInt(area / 14 * k1); i++) { var p = D.Floor(.35f); if (Ch(.25f)) Papers(p, Ri(4, 9), .7f, .5f); else Sheet(p + V(0, .001f * (i % 5), 0), Rf(0, 360)); }
        }
        static void MovedBox(Vector3 p, float yaw, int v) => At(p, yaw, () => { switch (v % 4) { case 0: Carton(V(-.26f, 0, -.24f), Rf(-6, 6)); Carton(V(.28f, 0, -.25f), Rf(-6, 6)); Carton(V(-.02f, .34f, -.25f), Rf(-14, 14)); break; case 1: Carton(V(0, 0, -.24f), Rf(-8, 8), .5f, .36f, .40f, true); Carton(V(.50f, 0, -.22f), Rf(-5, 5)); break; case 2: Carton(V(-.1f, 0, -.24f), Rf(-5, 5)); Carton(V(-.08f, .34f, -.24f), Rf(-9, 9)); Carton(V(-.11f, .68f, -.23f), Rf(-12, 12)); break; default: Carton(V(-.27f, 0, -.26f), Rf(-6, 6), .56f, .40f, .42f); Carton(V(.30f, 0, -.24f), Rf(-10, 10), .5f, .36f, .40f, true); BookPile(V(-.27f, .40f, -.26f), Rf(0, 90)); break; } });

        // ── 층별 취향 ──
        static Style HallSt(int f) => f switch
        {
            0 => new() { wall = "wallP", lo = "btile", dado = 1.15f, rail = "dgrey", floor = "tzz", H = 2.7f, baseb = "rubW" },
            1 => new() { wall = "wallP", lo = "wall", dado = 1.10f, rail = "gold", floor = "floor", H = 3.1f, baseb = "darkst" },
            2 => new() { wall = "wallP", lo = "dadoB", dado = 1.10f, rail = "orwood", floor = "tzz", H = 2.75f },
            3 => new() { wall = "wallP", lo = "dadoP", dado = 1.10f, rail = "orwood", floor = "tzz", H = 2.64f },
            4 => new() { wall = "wallP", lo = "dadoC", dado = 1.10f, rail = "walnut", floor = "tzz", H = 2.64f },
            5 => new() { wall = "wallP", lo = "dadoG", dado = 1.10f, rail = "orwood", floor = "tzz", H = 2.64f },
            6 => new() { wall = "wallP", lo = "hallO", dado = 1.10f, rail = "walnut", floor = "floor", H = 3.1f, baseb = "darkst", win = "nightN", sill = .5f, head = 2.8f, blinds = false },
            7 => new() { wall = "wallP", lo = "dadoB", dado = 1.10f, rail = "walnut", floor = "vinylB", H = 2.64f },
            8 => new() { wall = "wallP", lo = "dadoC", dado = 1.00f, rail = "lgrey", floor = "carpG", H = 2.64f },
            9 => new() { wall = "wallP", lo = "dadoP", dado = 1.00f, rail = "lgrey", floor = "carpB", H = 2.64f },
            10 => new() { wall = "wallP", lo = "redwood", dado = 1.20f, rail = "walnut", floor = "carpR", H = 2.8f, baseb = "walnut" },
            11 => new() { wall = "wallP", lo = "dadoM", dado = 1.00f, rail = "walnut", floor = "carpG", H = 2.64f },
            _ => new() { wall = "white", lo = "hallO", dado = 1.10f, rail = "walnut", floor = "woodfl", ceil = "ceilp", H = 3.2f, baseb = "walnut", blinds = false },
        };
        static Pass PX(float x, float z0, float z1, float h, bool full = false) => new() { x0 = x, x1 = x, z0 = z0, z1 = z1, h = h, full = full }; static Pass PZ(float z, float x0, float x1, float h, bool full = false) => new() { x0 = x0, x1 = x1, z0 = z, z1 = z, h = h, full = full };
        static List<HallDef> halls; public static List<HallDef> Halls => halls ??= MakeHalls();
        static List<HallDef> MakeHalls()
        {
            var o = new List<HallDef>(); HallDef A(string id, string name, int f, Vector2[] p, Style st, params Pass[] ps) { st.win = st.win == "night" ? "nightN" : st.win; var h = new HallDef { id = id, name = name, fl = f, poly = p, st = st }; h.pass.AddRange(ps); if (id[0] is 'T' or 'C' || id == "B1T") h.pass.Add(new Pass { x0 = 9.2f, x1 = 9.2f, z0 = 19.35f, z1 = 20.45f, h = 2.1f, rev = "steel" }); o.Add(h); return h; }
            foreach (int s in new[] { -1, 1 }) for (int f = 1; f <= 5; f++) { var st = HallSt(f); bool lobby = f <= 2; A((s < 0 ? "W" : "E") + f, (s < 0 ? "서쪽" : "동쪽") + " 복도", f, s < 0 ? Pl(PWing) : MirX(Pl(PWing)), st, PX(s * 13.5f, f == 1 ? 8.7f : 8.85f, f == 1 ? 11.3f : 11.15f, f == 1 ? 2.6f : 2.3f), PZ(14.5f, s * 59.5f, s * 67.5f, st.H, true)); }
            A("B1W", "지하 상가", 0, Pl(PB1), HallSt(0), PX(-13.5f, 8.85f, 11.15f, 2.3f)); A("B1T", "지하 중앙", 0, Pl(PTower), HallSt(0), PX(-13.5f, 8.85f, 11.15f, 2.3f));
            for (int f = 1; f <= 2; f++) { var st = HallSt(f); if (f == 1) st.H = 3.75f; st.sill = .9f; var c = A("C" + f, "중앙 홀", f, Pl(PCore), st, PZ(17.5f, -4.5f, 4.5f, f == 1 ? 3.75f : 2.6f, true)); if (f == 1) c.pass.Add(new Pass { x0 = -2.1f, x1 = 2.1f, z0 = 28, z1 = 28, y0 = 1.32f, h = 3.48f, rev = "wall" }); }
            for (int f = 3; f <= 5; f++) A("T" + f, "중앙 홀", f, Pl(PTower), HallSt(f), PX(-13.5f, 8.85f, 11.15f, 2.3f), PX(13.5f, 8.85f, 11.15f, 2.3f)).win = s => s.P(0, 0, -TK).z > 27.9f && s.n.z < 0;
            foreach (int s in new[] { -1, 1 }) { A(s < 0 ? "W6" : "E6", "6층 로비", 6, s < 0 ? Pl(PFoyer) : MirX(Pl(PFoyer)), HallSt(6), PX(s * 46.5f, 12.25f, 15.75f, 2.5f), PZ(14.5f, s * 59.5f, s * 67.5f, 3.1f, true)).win = g => g.n.z < -.9f && g.P(0, 0, -TK).z > 22.4f; var gs = HallSt(6); gs.sill = .14f; gs.head = 2.96f; gs.lo = gs.wall; gs.dado = 0; gs.rail = null; var g6 = A(s < 0 ? "G6W" : "G6E", "유리 복도", 6, s < 0 ? Pl(PGlass) : MirX(Pl(PGlass)), gs, PX(s * 46.5f, 12.25f, 15.75f, 2.5f), PX(s * 13.5f, 12.25f, 15.75f, 2.5f)); g6.win = g => Mathf.Abs(g.n.z) > .9f; g6.winMat = g => g.n.z > 0 ? "night" : "nightN"; }
            A("T6", "하늘 로비", 6, Pl(PSky), HallSt(6), PX(-13.5f, 12.25f, 15.75f, 2.5f), PX(13.5f, 12.25f, 15.75f, 2.5f)).win = s => s.P(0, 0, -TK).z > 27.9f && s.n.z < 0;
            for (int f = 7; f <= 11; f++) A("T" + f, "중앙 홀", f, Pl(PTower), HallSt(f)).win = s => s.P(0, 0, -TK).z > 27.9f && s.n.z < 0 || Mathf.Abs(s.n.x) > .9f && Mathf.Abs(Mathf.Abs(s.P(0, 0, -TK).x) - 13.5f) < .02f && s.P(s.L / 2).z < 12;
            A("T12", "예배실 앞 홀", 12, Pl(PTop), HallSt(12)).win = s => Mathf.Abs(s.n.x) > .9f && Mathf.Abs(Mathf.Abs(s.P(0, 0, -TK).x) - 13.5f) < .02f; return o;
        }
        static readonly List<Action> doorLater = new();   // 계단 문: 복도와 계단 양쪽에서 보이므로 따로 묶는다
        public static Transform BuildHall(HallDef h, Transform floor)
        {
            Packs.Cur = "F" + h.fl.ToString("00"); var root = Node(h.id + " " + h.name, floor, floor ? Vector3.zero : Vector3.up * FY[h.fl], 0); var found = new List<(Seg, float, Opening, Room, bool)>(); List<Seg> S = null; cur = null;
            Part("Shell", root, h.Seed, true, 1, () => { S = HallWalls(h, found); }); Part("Inside", root, h.Seed + 1, false, 1, () => { var D = HallBase(h, S, found, h.fl != 12 && !h.id.StartsWith("G6")); (h.dress ?? DressOf(h))(h, S, D); HallWear(D, h.fl >= 10 ? .5f : 1); }); if (doorLater.Count > 0) Part("Doors", root, h.Seed + 2, false, 1, () => { foreach (var a in doorLater) a(); }); doorLater.Clear(); return root;
        }
        // 엘리베이터 두 대: 남쪽 것만 나중에 움직인다
        static void Elevs(HallDef h, List<Seg> S)
        {
            foreach (var s in S.Where(s => s.n.x < -.9f && Mathf.Abs(s.P(0, 0, -TK).x - 9.2f) < .02f && s.L > 5))
            {
                foreach (var (z, real) in new[] { (19.9f, true), (22.6f, false) }) { float a = s.S(V(0, 0, z)); ElevFront(s.P(a), s.yaw, h.fl, real); s.Use(a - 1.2f, a + 1.06f); if (!real) Sig(4, 8, 4, 2, s.P(a - .275f, 1.50f, .0265f), s.yaw, .46f, .002f); }
                Evac(s.P(s.S(V(0, 0, 21.28f)), 1.62f), s.yaw, h.fl, .62f);
            }
        }
    }
}
