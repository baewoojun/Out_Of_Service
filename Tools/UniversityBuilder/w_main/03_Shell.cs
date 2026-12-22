using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 방과 복도의 껍데기: 바닥·천장·벽(문 구멍, 창)·걸레받이·형광등. 크기와 취향이 같은 방은 같은 메시를 나눠 쓴다
namespace HanulBuild
{
    public static partial class Uni
    {
        public const float TK = .10f;   // 벽 두께의 절반. 방 안쪽 벽면은 표의 선에서 10cm 안쪽
        public struct Hole { public float a, b, y0, y1, dep; public string rev; }
        // 방 껍데기 취향
        public class Style
        {
            public string wall = "plaster", lo = "plaster", floor = "vinyl", ceil = "ctile", baseb = "rubW", rail = null, win = "night", frame = "white", front = null, back = null, side = null; public float dado = 0, H = 2.75f, sill = .95f, head = 2.45f, lm = 1; public int lit = -1; public bool lights = true, fcu = true, blinds = true, winB = true;
            public string Key() => string.Join("_", wall, lo, floor, ceil, baseb, rail, win, frame, front, back, side, F1(dado), F1(H), F1(sill), F1(head), lit, lights, fcu, blinds, winB);
        }
        // 오른쪽 r, 위 u 로 보이는 네모 (p0 = 왼쪽 아래). 보이는 쪽은 Cross(u, r)
        static void QN(string m, Vector3 p0, Vector3 r, Vector3 u, float w, float h) { if (w > .001f && h > .001f) k.Quad(m, p0, p0 + u * h, p0 + u * h + r * w, p0 + r * w); }
        // 벽 한 장. o = 안에서 볼 때 왼쪽 아래, u = 오른쪽. 구멍 둘레(문·창 옆면)도 만든다
        static void WallP(Vector3 o, Vector3 u, float L, float H, string hi, string lo, float dado, List<Hole> holes, bool col = true)
        {
            var up = Vector3.up; var n = Vector3.Cross(up, u); holes = (holes ?? new List<Hole>()).OrderBy(q => q.a).ToList(); var zs = new List<(float a, float b, float y0, float y1)>(); float c = 0;
            foreach (var h in holes) { zs.Add((c, h.a, 0, H)); zs.Add((h.a, h.b, 0, h.y0)); zs.Add((h.a, h.b, h.y1, H)); c = h.b; } zs.Add((c, L, 0, H));
            void Part(string m, bool low) { foreach (var z in zs) { float y0 = low ? z.y0 : Mathf.Max(z.y0, dado), y1 = low ? Mathf.Min(z.y1, dado) : z.y1; QN(m, o + u * z.a + up * y0, u, up, z.b - z.a, y1 - y0); } }
            k.Flat(() => { if (dado > 0) Part(lo, true); Part(hi, false); });
            foreach (var h in holes)
            {
                if (h.dep > 0) { var m = h.rev ?? hi; float w = h.b - h.a, t = h.y1 - h.y0; QN(m, o + u * h.a + up * h.y0, -n, up, h.dep, t); QN(m, o + u * h.b + up * h.y0 - n * h.dep, n, up, h.dep, t); QN(m, o + u * h.a + up * h.y1 - n * h.dep, u, n, w, h.dep); if (h.y0 > .01f) QN(m, o + u * h.a + up * h.y0, u, -n, w, h.dep); }
            }
            if (!col) return; var cols = holes.Where(q => q.y0 < .05f).ToList(); c = 0; void Cb(float a, float b, float y0, float y1) { if (b - a < .01f || y1 - y0 < .01f) return; k.At(o + u * ((a + b) / 2) - n * .09f, Quaternion.LookRotation(-n, up), () => k.Col(V(0, (y0 + y1) / 2, 0), V(b - a, y1 - y0, .18f))); }
            foreach (var h in cols) { Cb(c, h.a, 0, H); Cb(h.a, h.b, h.y1, H); c = h.b; } Cb(c, L, 0, H);
        }
        // 걸레받이·몰딩 띠 (구멍 피해서). 벽 앞으로 d 만큼 나온다
        static void Band(string m, Vector3 o, Vector3 u, float L, float y0, float y1, float d, List<Hole> holes, float pad = .08f)
        {
            var n = Vector3.Cross(Vector3.up, u); float c = 0; void Seg(float a, float b) { if (b - a < .04f) return; var p = o + u * a + n * d; k.Flat(() => QN(m, p + Vector3.up * y0, u, Vector3.up, b - a, y1 - y0)); QN(m, p + Vector3.up * y1, u, -n, b - a, d); if (y0 > .02f) QN(m, o + u * a + Vector3.up * y0, u, n, b - a, d); }
            foreach (var h in (holes ?? new List<Hole>()).Where(q => q.y0 < y1 && q.y1 > y0).OrderBy(q => q.a)) { Seg(c, h.a - pad); c = h.b + pad; } Seg(c, L);
        }
        // 안에서 본 벽의 시작점과 방향 (방 좌표)
        static void SideOf(float W, float D, char s, out Vector3 o, out Vector3 u, out float L)
        {
            float t = TK; switch (s) { case 'F': o = V(W - t, 0, t); u = Vector3.left; L = W - 2 * t; break; case 'B': o = V(t, 0, D - t); u = Vector3.right; L = W - 2 * t; break; case 'L': o = V(t, 0, t); u = Vector3.forward; L = D - 2 * t; break; default: o = V(W - t, 0, D - t); u = Vector3.back; L = D - 2 * t; break; }
        }
        // 창 자리 나누기
        static List<Hole> WinHoles(float L, float y0, float y1, float maxW = 2.5f) { var l = new List<Hole>(); int n = Mathf.Max(1, Mathf.RoundToInt((L - .3f) / (maxW + .45f))); float b = L / n; for (int i = 0; i < n; i++) l.Add(new Hole { a = b * i + .24f, b = b * (i + 1) - .24f, y0 = y0, y1 = y1, dep = .13f }); return l; }
        // 창 하나: 알루미늄 틀, 미닫이 창짝, 뿌연 유리, 창턱, 가끔 내려온 롤 블라인드
        static void Window(Vector3 o, Vector3 u, Hole h, Style st, int seed)
        {
            var n = Vector3.Cross(Vector3.up, u); float w = h.b - h.a, t = h.y1 - h.y0; var rnd = new System.Random(seed); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            k.At(o + u * h.a + Vector3.up * h.y0, Quaternion.LookRotation(-n, Vector3.up), () =>   // 이제 x 오른쪽, z 바깥
            {
                float f = .05f, z0 = .05f, z1 = .12f; void B(float a, float b, float c, float d, float za, float zb, float r = .004f) => k.RB(st.frame, a, b, c, d, za, zb, r); B(0, w, 0, f, z0, z1); B(0, w, t - f, t, z0, z1); B(0, f, f, t - f, z0, z1); B(w - f, w, f, t - f, z0, z1);
                float ty = t > 1.3f ? t - .42f : t; if (ty < t) B(f, w - f, ty - .022f, ty + .022f, z0, z1); int ns = w > 2.1f ? 3 : 2; for (int i = 1; i < ns; i++) { float x = w * i / ns; B(x - .028f, x + .028f, f, ty - .02f, z0 + (i % 2) * .012f, z1 - .012f); } if (ty < t) B(w / 2 - .02f, w / 2 + .02f, ty + .02f, t - f, z0, z1);
                foreach (var y in new[] { f, ty - .05f }) B(f, w - f, y, y + .03f, z0 + .012f, z1 - .02f, .002f); float uo = R(0, .35f), uw = .62f; k.Img(st.win, V(w / 2, t / 2, .105f), Vector3.right, Vector3.up, w - .06f, t - .06f, uo, .10f, uo + uw, .98f);
                k.RB("white", -.06f, w + .06f, -.035f, 0, -.10f, .06f, .006f);
                float q = R(0, 1), dr = !st.blinds ? 0 : q < .50f ? R(.02f, .16f) : q < .88f ? R(.25f, .6f) : .97f; if (dr < .9f) LitArea(V(w / 2, t * (1 - dr) / 2, -.03f), Vector3.back, Vector3.up, w - .1f, t * (1 - dr) - .06f, st.win == "night" ? C(.50f, .66f, 1f) : C(.52f, .60f, .76f), st.win == "night" ? 1.25f : st.win == "nightN" ? .95f : .3f, 12);
                if (st.blinds) { k.Cyl2("cream", V(.03f, t + .0f, -.035f), Vector3.right, .026f, w - .06f, 10); k.Box("cloth", .04f, w - .04f, t * (1 - dr), t + .01f, -.016f, -.0145f, "000010"); k.RB("cream", .04f, w - .04f, t * (1 - dr) - .016f, t * (1 - dr) + .004f, -.024f, -.008f, .003f); k.Tube("white", .0018f, 5, 1, V(w - .07f, t - .03f, -.06f), V(w - .07f, t - .95f, -.06f)); }
            });
        }
        // 창 밑 냉난방기(팬코일)
        static void Fcu(Vector3 p, float yaw, float w) => At(p, yaw, () => { k.RBox("ivory", V(0, .33f, .12f), V(w, .62f, .24f), .012f); for (int i = 0; i < 2; i++) k.Box("dgrey", -w / 2 + .08f + i * (w / 2 - .02f), -.06f + i * (w / 2 - .02f), .641f, .6415f, .06f, .18f, "000100"); k.Box("dark", -w / 2 + .05f, w / 2 - .05f, .05f, .11f, -.0015f, -.001f, "000010"); k.ColB(-w / 2, w / 2, 0, .64f, 0, .24f); });
        // 천장에 붙인 형광등 2등용
        static void Fluor(Vector3 p, bool lit = false, float yaw = 0) => At(p, yaw, () =>
        {
            k.RBox("white", V(0, -.026f, 0), V(.30f, .052f, 1.26f), .006f); foreach (int s in new[] { -1, 1 }) { k.At(V(s * .115f, -.058f, 0), Quaternion.Euler(0, 0, s * 26), () => k.Box("white", -.05f, .05f, -.0015f, .0015f, -.60f, .60f, "001100")); k.Tube(lit ? "tubeOn" : "lens", .0135f, 8, 1, V(s * .065f, -.074f, -.585f), V(s * .065f, -.074f, .585f)); foreach (int e in new[] { -1, 1 }) k.RBox("cream", V(s * .065f, -.064f, e * .595f), V(.03f, .045f, .02f), .003f); }
        });
        // 한쪽이 떨어져 매달린 등
        static void FluorFall(Vector3 p, float yaw = 0, float ang = 34) => At(p, yaw, () => { At(V(0, -.02f, .6f), 0, () => At(V(0, 0, -.6f), 0, () => Fluor(Vector3.zero)), -ang); k.Tube("rubber", .004f, 5, 4, V(.04f, .0f, -.5f), V(.06f, -.16f, -.42f), V(.02f, -.30f, -.48f), V(.0f, -.40f, -.40f)); });

        // ── 방 껍데기 ── r 의 크기·문·창 모양만 쓴다 (이름은 안 씀 → 같은 크기 방끼리 메시를 나눠 쓴다)
        static string ShellKey(Room r, Style st) => $"{st.Key()}|{r.W:0.00}x{r.D:0.00}|{string.Join(",", r.doors.Select(d => $"{r.ToLocal(d.at, 0, r.z0).x:0.00}:{d.w:0.00}:{d.h:0.00}:{d.style}"))}|{string.Concat(r.win.Select(r.Side))}";
        static void RoomShell(Room r, Style st)
        {
            float W = r.W, D = r.D, H = st.H, t = TK; var hs = new Dictionary<char, List<Hole>> { ['F'] = new(), ['B'] = new(), ['L'] = new(), ['R'] = new() };
            foreach (var d in r.doors) { float s = (W - t) - r.ToLocal(d.at, 0, 0).x; hs['F'].Add(new Hole { a = s - d.w / 2 - .05f, b = s + d.w / 2 + .05f, y0 = 0, y1 = d.h + .05f, dep = TK, rev = st.front ?? st.wall }); }
            if (st.winB) foreach (var w in r.win) { char c = r.Side(w); if (c == 'F') continue; SideOf(W, D, c, out _, out _, out float L); hs[c] = WinHoles(L, st.sill, Mathf.Min(st.head, H - .12f)); foreach (int i in Enumerable.Range(0, hs[c].Count)) { var h = hs[c][i]; h.rev = st.wall; hs[c][i] = h; } }
            if (st.floor != null) k.Flat(() => k.Quad(st.floor, V(t, 0, t), V(t, 0, D - t), V(W - t, 0, D - t), V(W - t, 0, t))); if (st.ceil != null) k.Flat(() => k.Quad(st.ceil, V(t, H, D - t), V(t, H, t), V(W - t, H, t), V(W - t, H, D - t))); k.ColB(0, W, -.2f, 0, 0, D); k.ColCeil(0, W, H, H + .15f, 0, D);
            foreach (char c in "FBLR")
            {
                SideOf(W, D, c, out var o, out var u, out float L); string hi = (c == 'F' ? st.front : c == 'B' ? st.back : st.side) ?? st.wall; WallP(o, u, L, H, hi, st.lo, st.dado, hs[c]); if (st.baseb != null) Band(st.baseb, o, u, L, 0, .10f, .012f, hs[c]); if (st.rail != null && st.dado > 0 && !hs[c].Any(q => q.y0 > .3f && q.y0 < st.dado + .05f)) Band(st.rail, o, u, L, st.dado - .03f, st.dado + .03f, .018f, hs[c], .075f); if (st.ceil == "ctile") Band("white", o, u, L, H - .022f, H, .022f, null);
                if (c != 'F') for (int i = 0; i < hs[c].Count; i++) { Window(o, u, hs[c][i], st, K2.Hash(c + "w" + i + F1(W) + F1(D))); if (st.fcu && i % 2 == 0) { var h = hs[c][i]; var n = Vector3.Cross(Vector3.up, u); var q = o + u * ((h.a + h.b) / 2) + n * .245f; Fcu(q, Quaternion.LookRotation(-n).eulerAngles.y, 1.2f); } }
            }
            if (st.lights)
            {
                int nx = Mathf.Max(1, Mathf.RoundToInt(W / 2.6f)), nz = Mathf.Max(1, Mathf.RoundToInt(D / 2.7f)), q = 0; for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) Fluor(V(W * (i + .5f) / nx, H, D * (j + .5f) / nz), q++ == st.lit, W >= D ? 0 : 90);
                for (int i = 0; i < Mathf.Max(1, Mathf.RoundToInt(W / 3.6f)); i++) { float x = W * (i + .5f) / Mathf.Max(1, Mathf.RoundToInt(W / 3.6f)) + .75f; Sprinkler(V(x, H, D * .36f)); if (D > 6) Sprinkler(V(x, H, D * .72f)); if (i % 2 == 0) Smoke(V(x - .4f, H, D * .5f + .4f)); } if (W > 6) { Diffuser(V(W * .25f + .6f, H - .03f, D * .5f), .55f); Diffuser(V(W * .75f - .6f, H - .03f, D * .5f), .55f); }
            }
            foreach (var d in r.doors.Take(1)) Sock(V(r.ToLocal(d.at, 0, 0).x + (d.w / 2 + .28f) * (r.ToLocal(d.at, 0, 0).x > W / 2 ? -1 : 1), 1.2f, t + .001f), 180, true); Sock(V(t + .001f, .32f, D * .45f), 270); Sock(V(W - t - .001f, .32f, D * .6f), 90);
        }
        // ── 문 ──
        static string FrameMat(Opening d) => d.style.StartsWith("wood") ? "orwood" : d.style == "wc" ? "lgrey" : "steel";
        // 문틀 (벽 선 위에 놓인다. 벽 양쪽으로 12cm 씩)
        static void Frame(Vector3 p, float yaw, Opening d) => At(p, yaw, () =>
        {
            if (d.style == "none" || d.style == "shutter") return; string m = FrameMat(d); float w = d.w, h = d.h, z = TK + .016f; foreach (int s in new[] { -1, 1 }) k.RB(m, s * (w / 2), s * (w / 2 + .085f), 0, h + .085f, -z, z, .006f); k.RB(m, -w / 2, w / 2, h, h + .085f, -z, z, .006f); foreach (int s in new[] { -1, 1 }) k.Box(m, Mathf.Min(s * (w / 2 - .014f), s * w / 2), Mathf.Max(s * (w / 2 - .014f), s * w / 2), 0, h, .024f, .052f, s < 0 ? "010011" : "100011"); k.Box(m, -w / 2, w / 2, h - .014f, h, .024f, .052f, "001011"); k.Box("steel", -w / 2, w / 2, 0, .005f, -.05f, .05f, "000111");
        });
        // 문틀을 물체 하나로 (문짝과 한 묶음으로 켜고 끈다)
        static void FrameI(Vector3 p, float yaw, Opening d) { if (d.style is "none" or "shutter") return; I($"frame_{d.style}_{F1(d.w)}_{F1(d.h)}", p, yaw, () => Frame(Vector3.zero, 0, d), 0, 0, false, "Frame", TagFrame); }
        // 문짝 하나. 경첩이 원점, +x 로 뻗는다. 두께 4cm
        static void LeafGeo(string style, float w, float h)
        {
            string m = style.StartsWith("wood") ? "doorW" : style.StartsWith("steel") ? "cabG" : style == "wc" ? "teal" : "steel"; float a0 = .004f, a1 = w - .004f, y0 = .008f, y1 = h - .004f, z0 = -.02f, z1 = .02f;
            void B(string mm, float x0, float x1, float q0, float q1, float c0, float c1, float r = .0035f) => k.RB(mm, x0, x1, q0, q1, c0, c1, r);
            void Handle(float x, float y) { foreach (int s in new[] { -1, 1 }) { float z = s < 0 ? z0 : z1; k.Cyl2("steel", V(x, y, z), V(0, 0, s), .026f, .01f, 12); k.Tube("steel", .0095f, 6, 1, V(x, y, z), V(x, y, z + s * .05f), V(x - .02f, y, z + s * .058f), V(x - .125f, y, z + s * .056f)); k.Cyl2("steel", V(x, y - .10f, z), V(0, 0, s), .018f, .008f, 10); } }
            void Win(float x0, float x1, float q0, float q1, string fm, string gl) { B(m, a0, x0, y0, y1, z0, z1); B(m, x1, a1, y0, y1, z0, z1); B(m, x0, x1, y0, q0, z0, z1); B(m, x0, x1, q1, y1, z0, z1); foreach (var z in new[] { z0 - .004f, z1 - .002f }) { B(fm, x0 - .012f, x0 + .004f, q0 - .012f, q1 + .012f, z, z + .006f, .001f); B(fm, x1 - .004f, x1 + .012f, q0 - .012f, q1 + .012f, z, z + .006f, .001f); B(fm, x0, x1, q0 - .012f, q0 + .004f, z, z + .006f, .001f); B(fm, x0, x1, q1 - .004f, q1 + .012f, z, z + .006f, .001f); } k.Box(gl, x0, x1, q0, q1, -.002f, .002f, "000011"); }
            switch (style)
            {
                case "wood": case "wood2": Win(w - .32f, w - .15f, 1.0f, 1.80f, "orwood", "glassD"); Handle(w - .07f, 1.02f); foreach (var z in new[] { z0 - .0008f, z1 }) B("steel", .05f, w - .05f, .02f, .19f, z, z + .0008f, .0002f); break;
                case "steel": case "steel2": Win(w / 2 - .13f, w / 2 + .13f, 1.35f, 1.75f, "dgrey", "glassD"); Handle(w - .07f, 1.02f); k.RBox("dgrey", V(.16f, h - .07f, z1 + .03f), V(.22f, .05f, .05f), .006f); k.Bar("dgrey", V(.2f, h - .07f, z1 + .06f), V(.02f, h - .02f, z1 + .15f), .022f, .008f); break;
                case "wc": B(m, a0, a1, .30f, y1, z0, z1); B(m, a0, .09f, y0, .30f, z0, z1); B(m, a1 - .085f, a1, y0, .30f, z0, z1); B(m, .09f, a1 - .085f, y0, .07f, z0, z1); for (int i = 0; i < 5; i++) k.At(V(w / 2, .10f + i * .043f, 0), Quaternion.Euler(32, 0, 0), () => k.Box(m, -(w / 2 - .09f), w / 2 - .09f, -.003f, .003f, -.02f, .02f, "001111")); foreach (int s in new[] { -1, 1 }) { k.Tube("steel", .011f, 6, 1, V(w - .09f, .92f, s * .02f), V(w - .09f, .92f, s * .06f), V(w - .09f, 1.28f, s * .06f), V(w - .09f, 1.28f, s * .02f)); } break;
                default: foreach (var (x0, x1, q0, q1) in new[] { (a0, .06f, y0, y1), (w - .06f, a1, y0, y1), (.06f, w - .06f, y0, .12f), (.06f, w - .06f, h - .09f, y1), (.06f, w - .06f, 1.0f, 1.05f) }) B("steel", x0, x1, q0, q1, z0, z1); k.Box("glassF", .06f, w - .06f, .12f, 1.0f, -.004f, .004f, "000011"); k.Box("glassD", .06f, w - .06f, 1.05f, h - .09f, -.004f, .004f, "000011"); foreach (int s in new[] { -1, 1 }) k.Tube("steel", .013f, 6, 1, V(w - .11f, .80f, s * .06f), V(w - .11f, 1.35f, s * .06f)); foreach (int s in new[] { -1, 1 }) foreach (var y in new[] { .86f, 1.29f }) k.Tube("steel", .007f, 6, 1, V(w - .11f, y, 0), V(w - .11f, y, s * .06f)); break;
            }
            k.ColB(0, w, 0, h, -.025f, .025f);
        }
        // 문짝을 여닫을 수 있게 놓기 (경첩마다 물체 하나)
        static void Leaves(Vector3 p, float yaw, Opening d, Action<GameObject> tag) => At(p, yaw, () =>
        {
            if (d.style == "none" || d.style == "shutter" || d.style == "auto") return; if (d.dbl == 1) { float w = d.w / 2; string key = $"leaf_{d.style}_{F1(w)}_{F1(d.h)}"; I(key, V(-d.w / 2, 0, 0), 0, () => LeafGeo(d.style, w, d.h), 0, 0, true, "Door_L", tag); I(key, V(d.w / 2, 0, 0), 180, () => LeafGeo(d.style, w, d.h), 0, 0, true, "Door_R", tag); }
            else I($"leaf_{d.style}_{F1(d.w)}_{F1(d.h)}", V(-d.w / 2, 0, 0), 0, () => LeafGeo(d.style, d.w, d.h), 0, 0, true, "Door", tag);
        });
        // 잠긴 문 통째로(문틀 + 닫힌 문짝 + 유리 뒤 어둠). 복도 쪽(-z)에서 본다
        static void LockedDoor(Vector3 p, float yaw, Opening d, Action<GameObject> tag) => I($"locked_{d.style}_{F1(d.w)}", p, yaw, () =>
        {
            if (d.style == "shutter") { Shutter(d.w, d.h, 0); return; } Frame(Vector3.zero, 0, d); if (d.dbl == 1) { At(V(-d.w / 2, 0, 0), 0, () => LeafGeo(d.style, d.w / 2, d.h)); At(V(d.w / 2, 0, 0), 180, () => LeafGeo(d.style, d.w / 2, d.h)); } else At(V(-d.w / 2, 0, 0), 0, () => LeafGeo(d.style, d.w, d.h)); k.Box("gi", -d.w / 2, d.w / 2, 0, d.h, .045f, .05f, "000010");
        }, 0, 0, true, "LockedDoor", tag);
        // 내려온 셔터 (열린 높이 up)
        static void Shutter(float w, float h, float up) { k.Box("shut", -w / 2, w / 2, up, h, -.01f, .01f, "000011"); k.RB("steel", -w / 2, w / 2, up, up + .07f, -.03f, .03f, .006f); foreach (int s in new[] { -1, 1 }) k.RB("steel", s * w / 2 - .05f, s * w / 2 + .05f, 0, h, -.06f, .06f, .006f); k.RB("lgrey", -w / 2 - .05f, w / 2 + .05f, h, h + .32f, -.16f, .16f, .01f); k.ColB(-w / 2, w / 2, up, h, -.04f, .04f); }

        // ── 복도·홀 ── 다각형(위에서 볼 때 반시계, 표의 선 기준)으로 짓는다. 세계 좌표 x,z / 높이는 층 바닥 기준
        public class Pass { public float x0, x1, z0, z1, h = 2.6f, y0 = 0; public string rev = null; public bool full; }   // 다른 홀로 트인 곳 (벽 선 위의 구간)
        static Vector2[] Inset(Vector2[] p, float t) { int n = p.Length; var o = new Vector2[n]; for (int i = 0; i < n; i++) { Vector2 a = (p[i] - p[(i + n - 1) % n]).normalized, b = (p[(i + 1) % n] - p[i]).normalized; o[i] = p[i] + t * (new Vector2(-a.y, a.x) + new Vector2(-b.y, b.x)); } return o; }
        static List<(float x0, float x1, float z0, float z1)> Rects(Vector2[] p)
        {
            var zs = p.Select(q => q.y).Distinct().OrderBy(q => q).ToList(); var o = new List<(float, float, float, float)>();
            for (int i = 0; i + 1 < zs.Count; i++) { if (zs[i + 1] - zs[i] < .001f) continue; float m = (zs[i] + zs[i + 1]) / 2; var xs = new List<float>(); for (int j = 0; j < p.Length; j++) { var a = p[j]; var b = p[(j + 1) % p.Length]; if (Mathf.Abs(a.x - b.x) < .001f && Mathf.Min(a.y, b.y) < m && Mathf.Max(a.y, b.y) > m) xs.Add(a.x); } xs.Sort(); for (int j = 0; j + 1 < xs.Count; j += 2) o.Add((xs[j], xs[j + 1], zs[i], zs[i + 1])); }
            return o;
        }
        static void HallShell(Vector2[] poly, Style st, List<(Opening d, Room r)> doors, List<Pass> passes, Func<Vector3, Vector3, float, bool> skipBand = null, Dictionary<int, List<Hole>> wins = null)
        {
            var p = Inset(poly, TK); int n = p.Length; float H = st.H; var rs = Rects(p); if (st.floor != null) k.Flat(() => { foreach (var r in rs) k.Quad(st.floor, V(r.x0, 0, r.z0), V(r.x0, 0, r.z1), V(r.x1, 0, r.z1), V(r.x1, 0, r.z0)); }); if (st.ceil != null) k.Flat(() => { foreach (var r in rs) k.Quad(st.ceil, V(r.x0, H, r.z1), V(r.x0, H, r.z0), V(r.x1, H, r.z0), V(r.x1, H, r.z1)); });
            foreach (var r in Rects(poly)) { k.ColB(r.x0, r.x1, -.2f, 0, r.z0, r.z1); k.ColCeil(r.x0, r.x1, H, H + .15f, r.z0, r.z1); }
            for (int i = 0; i < n; i++)
            {
                Vector3 a = V(p[i].x, 0, p[i].y), b = V(p[(i + 1) % n].x, 0, p[(i + 1) % n].y); float L = (b - a).magnitude; if (L < .01f) continue; var o = b; var u = (a - b) / L; var nn = Vector3.Cross(Vector3.up, u); var hs = new List<Hole>(); Vector3 pa = V(poly[i].x, 0, poly[i].y), pb = V(poly[(i + 1) % n].x, 0, poly[(i + 1) % n].y);
                bool On(Vector3 q) { var d = q - pa; var e = (pb - pa).normalized; float s = Vector3.Dot(d, e); return s > -.01f && s < (pb - pa).magnitude + .01f && (d - e * s).magnitude < .02f; }
                foreach (var (d, r) in doors) { var q = d.wall == 'N' ? V(d.at, 0, r.z1) : d.wall == 'S' ? V(d.at, 0, r.z0) : d.wall == 'E' ? V(r.x1, 0, d.at) : V(r.x0, 0, d.at); if (!On(q)) continue; float s = Vector3.Dot(q - o, u); hs.Add(new Hole { a = s - d.w / 2 - .05f, b = s + d.w / 2 + .05f, y0 = 0, y1 = d.h + .05f, dep = TK, rev = st.wall }); }
                foreach (var g in passes) { Vector3 c0 = V(g.x0, 0, g.z0), c1 = V(g.x1, 0, g.z1); if (!On((c0 + c1) / 2) || !On(c0) && !On(c1) && false) continue; if (!On(V((g.x0 + g.x1) / 2, 0, (g.z0 + g.z1) / 2))) continue; float s0 = Vector3.Dot(c0 - o, u), s1 = Vector3.Dot(c1 - o, u); float lo = Mathf.Max(0, Mathf.Min(s0, s1)), hi = Mathf.Min(L, Mathf.Max(s0, s1)); if (hi - lo < .05f) continue; hs.Add(new Hole { a = lo, b = hi, y0 = g.y0, y1 = Mathf.Min(g.h, H), dep = TK, rev = g.rev ?? st.wall }); }
                List<Hole> wl = null; if (wins != null && wins.TryGetValue(i, out wl)) hs.AddRange(wl); WallP(o, u, L, H, st.wall, st.lo, st.dado, hs); if (st.baseb != null) Band(st.baseb, o, u, L, 0, .10f, .012f, hs); if (st.rail != null) Band(st.rail, o, u, L, st.dado - .045f, st.dado + .045f, .022f, hs, .075f); if (st.ceil == "ctile") Band("white", o, u, L, H - .022f, H, .022f, hs.Where(h => h.y1 > H - .03f).ToList(), 0); if (wl != null) for (int j = 0; j < wl.Count; j++) Window(o, u, wl[j], st, K2.Hash("h" + i + "_" + j));
            }
        }
    }
}
