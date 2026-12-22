using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 계단실. 층 하나씩 따로 짓는다(그 층 바닥이 y=0). 올라가는 쪽 길(A)과 내려오는 쪽 길(B) 사이는 막힌 벽
namespace HanulBuild
{
    public static partial class Uni
    {
        public class Shaft
        {
            public string id, name; public float x0, x1, z0, z1, mid = .3f, ld = 1.4f, t = .28f; public int lo, hi; public bool aRight = true, win, open;   // open = 남쪽이 복도로 트임
            public float xi0 => x0 + Uni.TK; public float xi1 => x1 - Uni.TK; public float zi0 => open ? z0 : z0 + Uni.TK; public float zi1 => z1 - Uni.TK; public float zl => z0 + (open ? 2.0f : 1.5f); public float lane => (xi1 - xi0 - mid) / 2;
            public float Rise(int f) => Uni.FY[f + 1] - Uni.FY[f]; public int N(int f) => Mathf.RoundToInt(Rise(f) / 2 / .1625f); public float zh(int f) => zl + (N(f) - 1) * t;
            // 올라가는 길 바닥선, 내려오는(다음 층에서) 길 바닥선: 그 층 바닥 기준 높이
            public float A(int f, float z) => f >= hi ? 0 : z <= zl ? 0 : z >= zh(f) ? Rise(f) / 2 : Rise(f) / 2 * (z - zl) / (zh(f) - zl); public float B(int f, float z) => f >= hi ? Top(f) : z <= zl ? Rise(f) : z >= zh(f) ? Rise(f) / 2 : Mathf.Lerp(Rise(f), Rise(f) / 2, (z - zl) / (zh(f) - zl)); public float Top(int f) => Mathf.Min(3.3f, Uni.FY[f + 1] - Uni.FY[f] - .3f);
            public float ax0 => aRight ? xi1 - lane : xi0; public float ax1 => aRight ? xi1 : xi0 + lane; public float bx0 => aRight ? xi0 : xi1 - lane; public float bx1 => aRight ? xi0 + lane : xi1; public string block = "";   // "3" 이면 3층→4층 길이 물건으로 막힘
        }
        public static readonly Shaft[] Shafts =
        {
            new() { id = "W", name = "서쪽 계단", x0 = -67.5f, x1 = -59.5f, z0 = 14.5f, z1 = 22.5f, mid = 1.6f, t = .30f, lo = 1, hi = 6, win = true, open = true, block = "3" },
            new() { id = "E", name = "동쪽 계단", x0 = 59.5f, x1 = 67.5f, z0 = 14.5f, z1 = 22.5f, mid = 1.6f, t = .30f, lo = 1, hi = 6, aRight = false, win = true, open = true, block = "5" },
            new() { id = "TA", name = "중앙 계단", x0 = -9.2f, x1 = -4.7f, z0 = 21, z1 = 28, lo = 0, hi = 1 }, new() { id = "TB", name = "중앙 계단", x0 = -9.2f, x1 = -4.7f, z0 = 21, z1 = 28, lo = 6, hi = 9, win = true }, new() { id = "T2", name = "비상 계단", x0 = -13.5f, x1 = -9.2f, z0 = 21, z1 = 28, lo = 9, hi = 12, aRight = false, win = true },
        };
        // x 평면에 선 벽. s=+1 이면 +x 를 본다. 아래·위 선은 z 에 따라 바뀐다
        static void WallX(string m, float x, int s, float za, float zb, float ya0, float yb0, float ya1, float yb1) { if (zb - za < .01f || Mathf.Max(ya1 - ya0, yb1 - yb0) < .01f) return; ya1 = Mathf.Max(ya1, ya0 + .0005f); yb1 = Mathf.Max(yb1, yb0 + .0005f); if (s > 0) k.Quad(m, V(x, ya0, za), V(x, ya1, za), V(x, yb1, zb), V(x, yb0, zb)); else k.Quad(m, V(x, yb0, zb), V(x, yb1, zb), V(x, ya1, za), V(x, ya0, za)); }
        // 바닥선 lo(z)~위 선 hi(z) 사이 벽: 징두리는 바닥선을 따라 오른다
        static void StairWall(float x, int s, float[] zs, Func<float, float> lo, Func<float, float> hi, float dado, string mLo, string mHi, string rail)
        {
            var z = zs.Distinct().OrderBy(q => q).ToArray(); k.Flat(() => { for (int i = 0; i + 1 < z.Length; i++) { float a = z[i] + .0005f, b = z[i + 1] - .0005f; WallX(mLo, x, s, z[i], z[i + 1], lo(a), lo(b), Mathf.Min(lo(a) + dado, hi(a)), Mathf.Min(lo(b) + dado, hi(b))); } }); k.Flat(() => { for (int i = 0; i + 1 < z.Length; i++) { float a = z[i] + .0005f, b = z[i + 1] - .0005f; WallX(mHi, x, s, z[i], z[i + 1], Mathf.Min(lo(a) + dado, hi(a)), Mathf.Min(lo(b) + dado, hi(b)), hi(a), hi(b)); } });
            for (int i = 0; i + 1 < z.Length; i++) { float a = z[i] + .0005f, b = z[i + 1] - .0005f, e = .014f; if (hi(a) - lo(a) < dado + .1f || hi(b) - lo(b) < dado + .1f || b - a < .05f) continue; if (rail != null) { WallX(rail, x + s * e, s, z[i], z[i + 1], lo(a) + dado - .03f, lo(b) + dado - .03f, lo(a) + dado + .03f, lo(b) + dado + .03f); var p = V(x, lo(a) + dado + .03f, z[i]); var q = V(x, lo(b) + dado + .03f, z[i + 1]); var d = V(s * e, 0, 0); if (s > 0) k.Quad(rail, p + d, p, q, q + d); else k.Quad(rail, q + d, q, p, p + d); } }
        }
        // 계단 한 줄: (x0..x1), z 는 za 에서 zb 로 가며 오른다. 디딤판·챌판·논슬립·밑면·손잡이·경사 부딪힘
        static void Flight(float x0, float x1, float za, float zb, float y0, float y1, int n, int rails = 3)
        {
            float h = (y1 - y0) / n, dir = Mathf.Sign(zb - za), t = Mathf.Abs(zb - za) / (n - 1), w = x1 - x0; k.Flat(() => { for (int i = 0; i < n - 1; i++) { float a = za + dir * t * i, b = a + dir * t, y = y0 + h * (i + 1); if (dir > 0) k.Quad("stepT", V(x0, y, a), V(x0, y, b), V(x1, y, b), V(x1, y, a)); else k.Quad("stepT", V(x0, y, b), V(x0, y, a), V(x1, y, a), V(x1, y, b)); } });
            k.Flat(() => { for (int i = 0; i < n; i++) { float a = za + dir * t * i, y = y0 + h * i; if (dir > 0) k.Quad("tzB", V(x0, y, a), V(x0, y + h, a), V(x1, y + h, a), V(x1, y, a)); else k.Quad("tzB", V(x1, y, a), V(x1, y + h, a), V(x0, y + h, a), V(x0, y, a)); } });
            for (int i = 0; i < n; i++) { float a = za + dir * t * i, y = y0 + h * (i + 1); B("goldD", x0 + .06f, x1 - .06f, y - .012f, y + .003f, Mathf.Min(a - dir * .003f, a + dir * .04f), Mathf.Max(a - dir * .003f, a + dir * .04f), .002f); }
            float u = .20f; Vector3 p0 = V(x0, y0 - u, za), p1 = V(x0, y1 - u, zb), p2 = V(x1, y1 - u, zb), p3 = V(x1, y0 - u, za); if (dir > 0) k.Quad("ceilp", p1, p0, p3, p2); else k.Quad("ceilp", p0, p1, p2, p3);
            var m = (V(0, y0, za - dir * t) + V(0, y1, zb)) / 2; var d = V(0, y1 - y0, zb - za + dir * t); k.At(V((x0 + x1) / 2, m.y, m.z), Quaternion.LookRotation(d, Vector3.up), () => k.Col(V(0, -.12f, 0), V(w, .24f, d.magnitude)));
            foreach (int s in new[] { -1, 1 }) { if ((rails & (s < 0 ? 1 : 2)) == 0) continue; float x = s < 0 ? x0 + .065f : x1 - .065f; Vector3 a = V(x, y0 + h + .84f, za), b = V(x, y1 + .84f, zb), e = V(0, 0, dir * .28f); k.Tube("steel", .021f, 8, 1, V(x - s * -.05f, a.y, a.z - e.z), a - e, a, b, b + e, V(x - s * -.05f, b.y, b.z + e.z)); for (int i = 0; i < 4; i++) { var q = Vector3.Lerp(a, b, (i + .5f) / 4); k.Tube("steel", .007f, 5, 1, q, q + V(0, -.05f, 0), q + V(s * .065f, -.07f, 0)); } }
        }
        static void SlabF(string top, float x0, float x1, float z0, float z1, float y, bool under = true) { k.Flat(() => k.Quad(top, V(x0, y, z0), V(x0, y, z1), V(x1, y, z1), V(x1, y, z0))); if (under) k.Quad("ceilp", V(x0, y - .20f, z1), V(x0, y - .20f, z0), V(x1, y - .20f, z0), V(x1, y - .20f, z1)); k.ColB(x0, x1, y - .2f, y, z0, z1); }
        static void WallZN(string m, int s, float z, float x0, float x1, float y0, float y1) { if (x1 - x0 < .01f || y1 - y0 < .01f) return; if (s < 0) k.Quad(m, V(x0, y0, z), V(x0, y1, z), V(x1, y1, z), V(x1, y0, z)); else k.Quad(m, V(x1, y0, z), V(x1, y1, z), V(x0, y1, z), V(x0, y0, z)); }   // s=-1: -z 를 봄

        public static Transform BuildStairs(Shaft q, int f, Transform floor)
        {
            Packs.Cur = "F" + f.ToString("00"); cur = null; var root = Node($"{q.id}{f} {q.name}", floor, floor ? Vector3.zero : Vector3.up * FY[f], 0); var st = HallSt(f); Part("Shell", root, K2.Hash("stairs" + q.id + f), true, 1, () => StairShell(q, f, st)); Part("Inside", root, K2.Hash("stairsIn" + q.id + f), false, 1, () => StairDress(q, f, st)); if (q.id == "E" && f == 1) Part("Doors", root, K2.Hash("stairsGate"), false, 1, () => BayShutters(q, st.H)); return root;
        }
        static void StairShell(Shaft q, int f, Style st)
        {
            bool top = f == q.hi, bot = f == q.lo; float R = top ? q.Top(f) : q.Rise(f), zl = q.zl, zi0 = q.zi0, zi1 = q.zi1, zh = top ? zl : q.zh(f), zhB = bot ? zl : q.zh(f - 1), rB = bot ? 0 : q.Rise(f - 1); string lo = q.open ? "dadoP" : "dadoC", hi = "wallP", rail = q.open ? "orwood" : null; const float dd = 1.15f; string fm = st.floor is "tzz" or "floor" ? "tzz" : "tzz";
            SlabF(fm, q.xi0, q.xi1, zi0, zl, 0, !bot); if (!bot) WallZN("ceilp", 1, zl, q.xi0, q.xi1, -.20f, 0);   // 층 참과 그 앞면
            if (bot && !top && (q.open || f == 0)) SlabF(fm, q.bx0, q.bx1, zl, zi1, 0, false);   // 맨 아래층 계단 밑 창고 자리의 바닥. 없으면 들어간 사람이 건물 밑으로 떨어진다
            // 위·아래 층까지 벽: 이 층 공간은 아래에서 올라온 길(B 아래층)부터 다음 층 길 밑까지
            float NextA(float z) => top ? q.Top(f) : R + q.A(f + 1, z); float PrevB(float z) => bot ? 0 : q.B(f - 1, z) - rB;
            float axo = q.aRight ? q.ax1 : q.ax0, axi = q.aRight ? q.ax0 : q.ax1, bxo = q.aRight ? q.bx0 : q.bx1, bxi = q.aRight ? q.bx1 : q.bx0; int so = q.aRight ? -1 : 1; float zhN = f + 1 <= q.hi - 1 ? q.zh(f + 1) : zl;
            if (!top)
            {
                var za = new[] { zi0, zl, zh, zhN, zi1 }; StairWall(axo, so, za, z => q.A(f, z), NextA, dd, lo, hi, rail); StairWall(axi, -so, new[] { zl, zhN > zl && zhN < zh ? zhN : zl, zh }, z => q.A(f, z), NextA, dd, lo, hi, rail); Flight(q.ax0, q.ax1, zl, zh, 0, R / 2, q.N(f)); SlabF(fm, q.xi0, q.xi1, zh, zi1, R / 2); Flight(q.bx0, q.bx1, zh, zl, R / 2, R, q.N(f));
                // 참 북쪽 벽과 창
                float y0 = R / 2, y1 = f + 1 <= q.hi - 1 ? R + q.Rise(f + 1) / 2 : R + q.Top(f + 1); var hs = q.win ? WinHoles(q.xi1 - q.xi0, y0 + .95f, Mathf.Min(y0 + 2.55f, y1 - .3f), 2.5f) : new List<Hole>(); var ws = new Style { win = "nightN", wall = hi, blinds = false }; k.At(V(0, y0, 0), Quaternion.identity, () => { var h2 = hs.Select(h => { h.y0 -= y0; h.y1 -= y0; h.rev = hi; return h; }).ToList(); var o = V(q.xi0, 0, zi1); WallP(o, Vector3.right, q.xi1 - q.xi0, y1 - y0 - .2f, hi, lo, .9f, h2); if (rail != null) Band(rail, o, Vector3.right, q.xi1 - q.xi0, .87f, .93f, .014f, h2, 0); for (int i = 0; i < h2.Count; i++) Window(o, Vector3.right, h2[i], ws, K2.Hash("st" + q.id + f + i)); });
            }
            else { foreach (var (x, s) in new[] { (q.xi0, 1), (q.xi1, -1) }) StairWall(x, s, new[] { zi0, zl }, z => 0, z => R, dd, lo, hi, rail); }
            // 내려가는(B) 쪽 벽: 아래층 길 위
            var zb = new[] { zi0, zl, zhB, zh, zi1 }.Where(z => z >= zi0 - .001f).ToArray(); if (!top) { StairWall(bxo, -so, zb, PrevB, z => q.B(f, z), dd, lo, hi, rail); StairWall(bxi, so, new[] { zl, Mathf.Max(zl, Mathf.Min(zh, zhB)), bot ? zi1 : Mathf.Max(zh, zhB) }, PrevB, z => q.B(f, z), dd, lo, hi, rail); }
            // 가운데 벽 남쪽 끝(층 번호가 붙는 곳)과 북쪽 끝
            float mx0 = q.aRight ? q.bx1 : q.ax1, mx1 = q.aRight ? q.ax0 : q.bx0; if (q.mid > .05f && !(top && q.open)) { WallZN(lo, -1, zl, mx0, mx1, 0, dd); WallZN(hi, -1, zl, mx0, mx1, dd, R); k.ColB(mx0, mx1, 0, R, zl, top ? zl + .2f : zh); /* 맨 아래층은 참 밑(창고 자리)만 막는다. 참 높이까지 막으면 두 계단 줄 사이를 못 건넌다 */ if (bot && !top) k.ColB(mx0, mx1, 0, R / 2 - .2f, zh, zi1); } if (!top) { float y1 = f + 1 <= q.hi - 1 ? R + q.Rise(f + 1) / 2 : R + q.Top(f + 1); WallZN(lo, 1, zh, mx0, mx1, R / 2, R / 2 + dd); WallZN(hi, 1, zh, mx0, mx1, R / 2 + dd, y1); k.ColB(mx0, mx1, R / 2, y1, zl, zh); }
            // 맨 아래층: 계단 밑 창고 자리(북쪽 벽, A 길 밑을 막는 벽은 가운데 벽이 이어져 막는다)
            if (bot && !top) { WallZN(hi, -1, zi1 - .001f, q.bx0, q.bx1, 0, R / 2 - .2f); WallX(hi, bxi, so, zh, zi1, 0, 0, R / 2 - .2f, R / 2 - .2f); if (f > 0 && !q.open) { At(V((q.bx0 + q.bx1) / 2, 0, zl + .02f), 0, () => ShutWall(q.lane, R, "계단")); } }
            // 맨 위층: 천장과 올라가는 길 자리를 막은 벽(또는 방화 셔터)
            if (top)
            {
                k.Flat(() => k.Quad("ceilp", V(q.xi0, R, zi1), V(q.xi0, R, zi0), V(q.xi1, R, zi0), V(q.xi1, R, zi1))); k.ColCeil(q.xi0, q.xi1, R, R + .15f, zi0, zi1); bool shut = !q.open && f < 12; float x0 = q.ax0, x1 = q.ax1; if (shut) At(V((x0 + x1) / 2, 0, zl + .02f), 0, () => ShutWall(q.lane, R, "계단")); else { if (q.open) { x0 = Mathf.Min(x0, mx0); x1 = Mathf.Max(x1, mx1); } WallZN(lo, -1, zl, x0, x1, 0, dd); WallZN(hi, -1, zl, x0, x1, dd, R); if (rail != null) k.Box(rail, x0, x1, dd - .03f, dd + .03f, zl - .014f, zl, "001110"); } WallZN(hi, 1, zl + .10f, q.ax0, q.ax1, -.2f, R); k.ColB(Mathf.Min(x0, q.ax0), Mathf.Max(x1, q.ax1), 0, R, zl, zl + .12f);
            }
            // 남쪽: 문 벽 또는 복도 천장 위 막음
            if (q.open) { WallZN(hi, 1, zi0, q.xi0, q.xi1, st.H - .001f, top ? Mathf.Max(R, st.H) : R - .2f); k.ColB(q.xi0, q.xi1, st.H, R, zi0 - .1f, zi0 + .02f); }
            else { float s = q.xi1 - (q.x0 + q.x1) / 2, w = .91f, H = top ? R : R - .2f; var o = V(q.xi1, 0, zi0); var hs = new List<Hole> { new() { a = s - w, b = s + w, y0 = 0, y1 = 2.2f, dep = TK, rev = hi } }; WallP(o, Vector3.left, q.xi1 - q.xi0, H, hi, lo, dd, hs); Band("rubW", o, Vector3.left, q.xi1 - q.xi0, 0, .10f, .012f, hs); }
            // 바깥쪽 몸 벽(부딪힘)
            float yT = top ? R : R + .0f; k.ColB(q.xi0 - .18f, q.xi0, -.2f, yT, zi0, zi1 + .1f); k.ColB(q.xi1, q.xi1 + .18f, -.2f, yT, zi0, zi1 + .1f); k.ColB(q.xi0, q.xi1, -.2f, yT, zi1, zi1 + .18f);
        }
        // 내려온 방화 셔터로 막힌 길
        static void ShutWall(float w, float R, string t) { k.Box("shut", -w / 2, w / 2, .06f, 2.35f, -.012f, .012f, "000011"); k.RB("steel", -w / 2, w / 2, 0, .07f, -.03f, .03f, .006f); foreach (int s in new[] { -1, 1 }) k.RB("steel", s > 0 ? w / 2 - .07f : -w / 2, s > 0 ? w / 2 : -w / 2 + .07f, 0, 2.35f, -.05f, .05f, .006f); k.RB("lgrey", -w / 2, w / 2, 2.35f, 2.62f, -.14f, .10f, .008f); WallZN("wallP", -1, 0, -w / 2, w / 2, 2.6f, R - .001f); WallZN("wallP", 1, .02f, -w / 2, w / 2, 2.6f, R - .001f); Sig(0, 8, 4, 2, V(0, 1.52f, -.020f), 0, Mathf.Min(1.1f, w * .62f), .004f); k.ColB(-w / 2, w / 2, 0, R, -.04f, .10f); }
        static void StairDress(Shaft q, int f, Style st)
        {
            bool top = f == q.hi, bot = f == q.lo; float R = top ? q.Top(f) : q.Rise(f), zl = q.zl, mx = (q.x0 + q.x1) / 2, bc = (q.bx0 + q.bx1) / 2, ac = (q.ax0 + q.ax1) / 2; if (q.mid > 1) { if (!(top && q.open)) FloorNo(f, V(mx, 1.75f, zl - .012f), 0, 1.0f); else FloorNo(f, V(mx, 1.75f, zl - .012f), 0, 1.0f); } else FloorNo(f, V(q.aRight ? q.xi0 + .012f : q.xi1 - .012f, 1.72f, q.zi0 + .75f), q.aRight ? 270 : 90, .62f);
            if (!q.open) { Exit(V(mx, 2.42f, q.zi0 + .075f), 180, false, 1.0f); I("fluor", V(mx, R - (top ? 0 : .2f), (q.zi0 + zl) / 2), 90, () => Fluor(Vector3.zero), 0, 0, false); } else if (!top) I("fluor", V(mx, R - .2f, 15.5f), 90, () => Fluor(Vector3.zero), 0, 0, false);
            if (!top) { float zh = q.zh(f), zm = (zh + q.zi1) / 2, y = R / 2; if (q.mid > 1) { Sig(7, 2, 1, 2, V(mx, y + 1.75f, zh + .012f), 180, .55f); if (Ch(.7f)) At(V(q.xi1 - Rf(.75f, 1.0f), y, q.zi1), 0, () => MovedBox(Vector3.zero, 0, Ri(4))); /* 참 가운데(도는 자리)는 비워 둔다: 상자는 바깥 구석에만 */ if (Ch(.5f)) Plant(V(q.xi0 + .45f, y, q.zi1 - .45f)); } else if (Ch(.5f)) MopBucket(V(q.xi1 - .4f, y, q.zi1 - .35f), 60); for (int i = 0; i < 5; i++) Sheet(V(Rf(q.xi0 + .3f, q.xi1 - .3f), y + .001f * i, Rf(zh + .2f, q.zi1 - .2f)), Rf(0, 360)); if (Ch(.6f)) Cup(V(Rf(q.xi0 + .4f, q.xi1 - .4f), y, zm), "cardW", true); foreach (var x in new[] { q.xi0, q.xi1 }) WallStain(V(x, y + Rf(1.1f, 1.6f), Rf(zh + .4f, q.zi1 - .5f)), x < mx ? 270 : 90, 1.0f, .8f, Ri(4)); }
            for (int i = 0; i < 3; i++) Sheet(V(Rf(q.xi0 + .3f, q.xi1 - .3f), .001f * i, Rf(q.zi0 + .3f, zl - .2f)), Rf(0, 360));
            // 맨 아래층 계단 밑: 치워 둔 물건과 숨을 자리
            if (bot && (q.open || f == 0)) { float z1 = q.zi1, w = q.lane; if (q.open) { Shelf(V(bc, 0, z1), 0, 2, 1.2f, 1.6f); DeskPile(V(bc + (q.aRight ? .4f : -.4f), 0, zl + 2.4f), 90, 2, 2); ChairStack(V(bc + (q.aRight ? -.9f : .9f), 0, zl + 3.0f), 30, 5); Carton(V(bc + (q.aRight ? -1.1f : 1.1f), 0, zl + 1.0f), 12); float hx = bc + (q.aRight ? -.95f : .95f); Hide("계단 밑", V(hx, 0, z1 - 1.5f), 180, V(bc, 0, z1 - 2.25f), 1.7f); } else { Carton(V(q.bx0 + .35f, 0, z1 - .4f), 5); Carton(V(q.bx0 + .33f, .34f, z1 - .42f), -8); MopBucket(V(q.bx1 - .35f, 0, z1 - .5f), 120); Hide("계단 밑", V(bc + .1f, 0, z1 - 1.3f), 180, V(bc, 0, z1 - 2.9f), 1.7f); } }
            if (q.block == f.ToString()) { Barricade(ac, zl + q.t * 2, q.ax0, q.ax1, q, f, true); Barricade(bc, zl + q.t * 3, q.bx0, q.bx1, q, f, false); At(V(ac + (q.aRight ? -1.0f : 1.0f), 0, zl - .75f), 8, () => AFrame(Vector3.zero, 0, q.id == "E" ? "nogoE" : "nogo")); }
        }
        // 트인 계단 입구를 내려온 셔터 두 장으로 막는다 (1층 동쪽)
        static void BayShutters(Shaft q, float H)
        {
            float w = q.xi1 - q.xi0, hw = w / 2, z = q.z0 + .10f, top = H - .34f; At(V((q.xi0 + q.xi1) / 2, 0, z), 0, () =>
            {
                foreach (int s in new[] { -1, 1 }) At(V(s * hw / 2, 0, 0), 0, () => Shutter(hw - .12f, top, 0)); k.RB("steel", -.07f, .07f, 0, top + .32f, -.09f, .09f, .006f);
                Sig(0, 8, 4, 2, V(-hw / 2, 1.50f, -.030f), 0, 1.25f, .004f); Sig(0, 8, 4, 2, V(-hw / 2, 1.50f, .030f), 180, 1.25f, .004f); k.ColB(-hw, hw, 0, H, -.05f, .05f);
            });
        }
        // 길을 막은 책걸상 더미 (계단 위). up = 올라가는 길, 아니면 다음 층에서 내려오는 길
        static void Barricade(float xc, float z, float x0, float x1, Shaft q, int f, bool up)
        {
            float h = q.Rise(f) / 2 / q.N(f); float Y(float zz) => (up ? q.A(f, zz) : q.B(f, zz)) + h; float W = x1 - x0; for (int row = 0; row < 3; row++) { float zz = z + row * q.t * 2, y = Y(zz); for (int i = 0; i < 4; i++) { float x = x0 + .42f + i * (W - .84f) / 3; SDesk(V(x, y, zz), Rf(-14, 14)); if (Ch(.85f)) At(V(x + Rf(-.05f, .05f), y + 1.465f, zz), 0, () => SDesk(Vector3.zero, Rf(-16, 16), 180)); if (Ch(.5f)) SChair(V(x, y + 1.47f, zz + .05f), Rf(0, 360), 0, Ch(.5f) ? 0 : 70); } }
            for (int i = 0; i < 5; i++) SChair(V(Rf(x0 + .4f, x1 - .4f), Y(z - q.t * 2) + .22f, z - q.t * 1.6f), Rf(0, 360), 0, 86); SteelCab(V(xc + .3f, Y(z + q.t * 6) - .05f, z + q.t * 7), 4, false); Carton(V(x0 + .5f, Y(z + q.t * 6), z + q.t * 6), 20); /* 막는 상자는 가장 낮은 디딤판에서 3.3m 까지만: 계단은 기울어 있어서, 높은 쪽 기준으로 세우면 윗층 계단 바닥을 뚫고 올라가 그 계단 길을 막는다 */ float yb = Mathf.Min(Y(z - .1f), Y(z + q.t * 6)) - h; k.ColB(x0, x1, yb, yb + 3.3f, z - .1f, z + q.t * 6);
        }
        // 1층 가운데 홀 북쪽: 반 층 올라가는 넓은 계단과 잠긴 문
        static void HalfStair()
        {
            float z0 = 24.6f, t = .30f, x = 2.2f; int n = 8; float y = n * .165f, z1 = z0 + (n - 1) * t; Flight(-x, x, z0, z1, 0, y, n, 0); SlabF("tzz", -x, x, z1, 27.9f, y, false); foreach (int s in new[] { -1, 1 }) { float xs = s * x; k.Flat(() => { WallX("wall", xs, s, z0, z1, 0, 0, .165f, y); WallX("wall", xs, s, z1, 27.9f, 0, 0, y, y); }); k.Tube("steel", .025f, 8, 1, V(s * (x - .08f), 0, z0 - .1f), V(s * (x - .08f), .95f, z0 - .1f), V(s * (x - .08f), y + .95f, z1), V(s * (x - .08f), y + .95f, 27.85f)); for (int i = 0; i < n + 2; i++) { float zz = Mathf.Min(z0 + .1f + i * t, 27.8f), yy = Mathf.Min(y, (Mathf.Floor((zz - z0) / t) + 1) * .165f); k.Tube("steel", .009f, 5, 1, V(s * (x - .08f), yy, zz), V(s * (x - .08f), Mathf.Min(y, Mathf.Max(0, (zz - z0 + .1f) / (z1 - z0 + .1f) * y)) + .95f, zz)); } k.ColB(s > 0 ? x - .12f : -x - .0f, s > 0 ? x : -x + .12f, 0, y + 1.0f, z0, 27.9f); }
        }
    }
}
