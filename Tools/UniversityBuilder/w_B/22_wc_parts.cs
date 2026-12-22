using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// 화장실 도자기·수전·거울. 이름은 모두 B_ / b_wc…   (칸막이와 작은 물건은 22_wc_parts2.cs)
namespace HanulBuild
{
    public static partial class Uni
    {
        // ── 매끈한 도자기 면 ── 고리(점 개수 같음)를 이어 부드러운 면을 만든다. 아래에서 위로(바깥면), 점은 B_Rg 순서
        static MethodInfo B_mQ4, B_mBuf; static int B_loftCh = 900000;
        static void B_Loft(string m, List<Vector3[]> g, bool loop = true)
        {
            B_mQ4 ??= typeof(K2).GetMethod("Q4", BindingFlags.NonPublic | BindingFlags.Instance); B_mBuf ??= typeof(K2).GetMethod("B", BindingFlags.NonPublic | BindingFlags.Instance); var f = B_mBuf.Invoke(k, new object[] { m }); int R = g.Count, N = g[0].Length, S = loop ? N : N - 1; var nn = new Vector3[R, N]; float q = K2.Uv[m];
            for (int r = 0; r + 1 < R; r++) for (int i = 0; i < S; i++) { int j = (i + 1) % N; Vector3 a = g[r][i], b = g[r + 1][i], c = g[r + 1][j], d = g[r][j]; var n = Vector3.Cross(c - a, d - b); if (n.sqrMagnitude < 1e-16f) continue; nn[r, i] += n; nn[r + 1, i] += n; nn[r + 1, j] += n; nn[r, j] += n; }
            for (int r = 0; r < R; r++) if (loop && (g[r][0] - g[r][N / 2]).sqrMagnitude < 1e-9f) { var s = Vector3.zero; for (int i = 0; i < N; i++) s += nn[r, i]; for (int i = 0; i < N; i++) nn[r, i] = s; }
            int ch = B_loftCh++; float H = 0; for (int r = 0; r + 1 < R; r++)
            {
                float dh = Mathf.Max((g[r + 1][0] - g[r][0]).magnitude, .004f), U = 0; for (int i = 0; i < S; i++)
                {
                    int j = (i + 1) % N; Vector3 a = g[r][i], b = g[r + 1][i], c = g[r + 1][j], d = g[r][j]; float w = Mathf.Max((c - b).magnitude, (d - a).magnitude); if (Vector3.Cross(c - a, d - b).sqrMagnitude < 1e-14f) { U += w; continue; } Vector2 A = new(U, H), Bb = new(U, H + dh), C2 = new(U + w, H + dh), Dd = new(U + w, H);
                    B_mQ4.Invoke(k, new object[] { f, a, b, c, d, nn[r, i].normalized, nn[r + 1, i].normalized, nn[r + 1, j].normalized, nn[r, j].normalized, A * q, Bb * q, C2 * q, Dd * q, ch, A, Bb, C2, Dd }); U += w;
                }
                H += dh;
            }
        }
        // 네모에 가까운 타원 고리. rx 옆, zf 앞(-z), zb 뒤(+z), e = 2 타원 ~ 8 네모
        static Vector3[] B_Rg(float y, float zc, float rx, float zf, float zb, float e = 2, int n = 20) { var o = new Vector3[n]; for (int i = 0; i < n; i++) { float a = i * 6.28318f / n, c = Mathf.Cos(a), s = Mathf.Sin(a); float X = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2 / e), Z = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2 / e); o[i] = V(X * rx, y, zc + Z * (s < 0 ? zf : zb)); } return o; }
        static void B_Shape(string m, float zc, float e, int n, params (float y, float rx, float zf, float zb)[] r) => B_Loft(m, r.Select(q => B_Rg(q.y, zc, q.rx, q.zf, q.zb, e, n)).ToList());

        // ── 양변기 ── 뒷면 가운데 원점, 앞 -z, 길이 .66. lid: 0 = 뚜껑 열림, 1 = 닫힘, 2 = 시트까지 들림
        static void B_Toilet(Vector3 p, float yaw, int lid = 0, string seat = "white", bool dirty = false) => I($"b_wc_toilet_{lid}_{seat}_{dirty}", p, yaw, () =>
        {
            const float zc = -.39f; B_Shape("porc", zc, 2.3f, 20, (0, .125f, .20f, .25f), (.02f, .122f, .20f, .25f), (.05f, .108f, .18f, .24f), (.16f, .102f, .165f, .23f), (.24f, .130f, .205f, .22f), (.31f, .165f, .245f, .20f), (.365f, .183f, .262f, .20f), (.392f, .186f, .265f, .20f), (.398f, .180f, .258f, .195f), (.398f, .135f, .205f, .125f), (.385f, .128f, .198f, .118f), (.31f, .115f, .175f, .10f), (.23f, .075f, .11f, .06f), (.17f, .040f, .055f, .03f), (.16f, 0, 0, 0));
            k.Quad("b_pud", V(-.085f, .245f, zc - .10f), V(-.085f, .245f, zc + .06f), V(.085f, .245f, zc + .06f), V(.085f, .245f, zc - .10f)); if (dirty) for (int i = 0; i < 3; i++) k.Quad("b_rust", V(-.052f + i * .036f, .26f, zc + .071f), V(-.054f + i * .036f, .375f, zc + .106f), V(-.038f + i * .036f, .375f, zc + .106f), V(-.042f + i * .036f, .26f, zc + .071f));
            void Seat() => B_Shape(seat, zc, 2.2f, 20, (.400f, .120f, .188f, .112f), (.400f, .190f, .268f, .172f), (.412f, .192f, .270f, .174f), (.420f, .182f, .258f, .166f), (.420f, .132f, .200f, .122f), (.412f, .122f, .190f, .114f), (.400f, .120f, .188f, .112f)); void Lid(float y) => B_Shape(seat, zc, 2.2f, 20, (y, 0, 0, 0), (y, .186f, .264f, .176f), (y + .010f, .190f, .268f, .178f), (y + .018f, .180f, .256f, .170f), (y + .024f, .10f, .15f, .10f), (y + .025f, 0, 0, 0));
            void Up(float z, float ang, float y, Action a) => k.At(V(0, .430f, z), Quaternion.Euler(ang, 0, 0), () => k.At(V(0, -y, .205f), Quaternion.identity, a));
            if (lid == 1) { Seat(); Lid(.422f); } else if (lid == 0) { Seat(); Up(-.212f, 84, .422f, () => Lid(.422f)); } else { Up(-.238f, 82, .402f, Seat); Up(-.212f, 84, .422f, () => Lid(.422f)); }
            B(seat, -.10f, .10f, .398f, .432f, -.232f, -.198f, .008f); B("porc", -.17f, .17f, .30f, .398f, -.24f, -.02f, .018f); B("porc", -.20f, .20f, .385f, .735f, -.185f, -.012f, .022f); B("porc", -.212f, .212f, .735f, .772f, -.198f, -.004f, .012f);
            k.Cyl2("chrome", V(-.145f, .70f, -.185f), B_bk, .014f, .016f, 8); k.Bar("chrome", V(-.145f, .70f, -.204f), V(-.065f, .690f, -.206f), .012f, .010f, .003f);
            k.Cyl2("chrome", V(.26f, .16f, 0), B_bk, .020f, .05f, 8); k.Cyl("chrome", V(.26f, .145f, -.045f), .010f, .05f, 7); k.Tube("chrome", .006f, 5, 3, V(.26f, .19f, -.045f), V(.265f, .30f, -.07f), V(.21f, .33f, -.09f), V(.165f, .385f, -.095f)); B("plaster", -.135f, .135f, 0, .006f, zc - .215f, zc + .26f, .002f);
            k.ColB(-.2f, .2f, 0, .42f, -.65f, 0); k.ColB(-.21f, .21f, .42f, .77f, -.2f, 0);
        });
        // ── 화변기 ── 한 단 높은 타일 바닥(.16) 속에 묻힌다. w x dep 칸 전체
        static void B_Squat(Vector3 p, float yaw, float w, float dep, string tile) => I($"b_wc_squat_{F1(w)}_{tile}", p, yaw, () =>
        {
            float h = .16f, zc = -dep * .47f; k.Flat(() => { k.Box(tile, -w / 2, -.145f, 0, h, -dep, 0, "000110"); k.Box(tile, .145f, w / 2, 0, h, -dep, 0, "000110"); k.Box(tile, -.145f, .145f, 0, h, zc + .33f, 0, "000100"); k.Box(tile, -.145f, .145f, 0, h, -dep, zc - .34f, "000110"); }); B("ivory", -w / 2, w / 2, h - .035f, h + .004f, -dep - .012f, -dep + .02f, .004f);
            B_Shape("porc", zc, 4.5f, 24, (h - .004f, .172f, .385f, .375f), (h + .012f, .170f, .382f, .372f), (h + .018f, .156f, .366f, .356f), (h + .012f, .112f, .315f, .305f), (h - .03f, .098f, .29f, .28f), (h - .075f, .085f, .27f, .26f), (h - .09f, 0, 0, 0)); k.Quad("off", V(-.05f, h - .070f, zc + .06f), V(-.05f, h - .070f, zc + .24f), V(.05f, h - .070f, zc + .24f), V(.05f, h - .070f, zc + .06f));
            var g = new List<Vector3[]>(); for (int i = 0; i <= 6; i++) { float t = i / 6f, rr = Mathf.Sin(Mathf.Min(1, t * 1.15f + .04f) * 1.5708f); var row = new Vector3[9]; for (int j = 0; j < 9; j++) { float a = Mathf.PI * j / 8f; row[j] = V(Mathf.Cos(a) * .128f * rr, h + .010f + Mathf.Sin(a) * .135f * rr, zc + .345f - .20f * t); } g.Add(row); }
            B_Two("porc", g);
            k.Tube("chrome", .014f, 8, 2, V(0, h, -.07f), V(0, .62f, -.07f), V(0, .70f, -.05f), V(0, .72f, 0)); k.Bar("chrome", V(0, .60f, -.07f), V(.10f, .585f, -.10f), .014f, .010f, .003f); B_Disc("chrome", V(0, h, -.07f), B_up, .03f, .012f, 10); k.ColB(-w / 2, w / 2, 0, h, -dep, 0); k.ColB(-.14f, .14f, 0, h + .15f, zc + .12f, zc + .35f);
        });
        // 얇은 휜 판: 양쪽에서 다 보이게
        static void B_Two(string m, List<Vector3[]> g, string inner = null) { B_Loft(m, g, false); B_Loft(inner ?? m, g.Select(r => r.Reverse().Select(q => q + V(0, -.0015f, 0)).ToArray()).ToList(), false); }
        // ── 소변기 ── 벽에 붙는 긴 것. top = 윗높이(창 밑이면 .92). 뒷면 가운데 원점. state 0 보통 1 녹물 2 누름쇠 없음
        static void B_Urinal(Vector3 p, float yaw, float top = 1.06f, int state = 0) => I($"b_wc_urinal_{F1(top)}_{state}", p, yaw, () =>
        {
            const int N = 28; const float zc = -.165f, lip = .50f, bot = .28f; float An(int i) => i * 6.28318f / N; float Tp(float a) { float u = (1 + Mathf.Sin(a)) / 2, t = Mathf.Clamp01((u - .10f) / .62f); return lip + (top - lip) * t * t * (3 - 2 * t); }
            Vector3[] Row(float rx, float zf, float zb, Func<float, float> y) => Enumerable.Range(0, N).Select(i => { float a = An(i), c = Mathf.Cos(a), s = Mathf.Sin(a), e = .80f; return V(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * rx, y(Tp(a)), zc + Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e) * (s < 0 ? zf : zb)); }).ToArray();
            B_Loft("porc", new() { Row(0, 0, 0, t => bot), Row(.12f, .09f, .15f, t => bot + .01f), Row(.168f, .15f, .163f, t => bot + .09f), Row(.185f, .175f, .165f, t => bot + .17f), Row(.187f, .178f, .165f, t => Mathf.Max(lip - .03f, Mathf.Lerp(lip, t, .5f) - .012f)), Row(.186f, .178f, .165f, t => t - .010f), Row(.180f, .172f, .160f, t => t), Row(.160f, .150f, .135f, t => t), Row(.152f, .142f, .125f, t => t - .012f), Row(.150f, .140f, .120f, t => Mathf.Lerp(lip, t, .5f) - .02f), Row(.146f, .134f, .118f, t => lip - .035f), Row(.120f, .105f, .100f, t => lip - .10f), Row(.04f, .035f, .04f, t => lip - .135f), Row(0, 0, 0, t => lip - .135f) });
            B_Disc("chrome", V(0, lip - .134f, zc), B_up, .032f, .004f, 10); k.Cyl("chrome", V(0, .06f, -.12f), .020f, bot - .05f, 8); k.Tube("chrome", .020f, 8, 2, V(0, .09f, -.12f), V(0, .06f, -.08f), V(0, .06f, 0)); B_Disc("chrome", V(0, .06f, -.006f), B_bk, .034f, .006f, 10);
            if (state != 2) { k.Cyl("chrome", V(0, top - .008f, -.018f), .013f, .035f, 8); B_Disc("chrome", V(0, top + .027f, -.018f), B_up, .016f, .010f, 10); } if (state != 1) B_Disc(state == 0 ? "b_sky" : "b_pink", V(.045f, lip - .112f, zc - .02f), V(-.3f, 1, 0), .022f, .012f, 8);
            if (state == 1) foreach (float x in new[] { -.03f, 0f, .028f }) k.Box("b_rust", x - .006f, x + .006f, lip - .02f, top - .16f - Mathf.Abs(x) * 2, zc + .112f, zc + .116f, "000010"); k.Col(V(0, .64f, -.17f), V(.38f, .78f, .34f));
        });
        // 소변기에 검은 봉투를 씌움 (사용 금지)
        static void B_UrCover(Vector3 p, float yaw, float top = .92f) => I($"b_wc_urcover_{F1(top)}", p, yaw, () => { const int N = 26; Vector3[] R(float y, float s, int z) => Enumerable.Range(0, N).Select(i => { float a = i * 6.28318f / N, w = 1 + .045f * Mathf.Sin(i * 2.6f + z * 1.7f) + .03f * Mathf.Sin(i * 4.4f + z); return V(Mathf.Cos(a) * .215f * s * w, y + .008f * Mathf.Sin(i * 1.9f + z), Mathf.Min(-.004f, -.185f + Mathf.Sin(a) * .205f * s * w)); }).ToArray(); B_Loft("rubber", new() { R(.30f, .86f, 0), R(.36f, 1.0f, 1), R(.50f, 1.03f, 2), R(.66f, .98f, 3), R(.82f, 1.01f, 4), R(top + .01f, .92f, 5), R(top + .035f, .60f, 6), R(top + .04f, 0, 7) }); k.Tube("cream", .006f, 4, 1, Enumerable.Range(0, 13).Select(i => { float a = Mathf.PI + i * Mathf.PI / 12; return V(Mathf.Cos(a) * .224f, .40f, -.18f + Mathf.Sin(a) * .212f); }).ToArray()); }, 0, 0, false);
        // 소변기 사이 칸막이 판 (벽 앞)
        static void B_UrDiv(Vector3 p, float yaw, string m, float top = 1.25f) => I($"b_wc_urdiv_{m}_{F1(top)}", p, yaw, () => { B(m, -.012f, .012f, .45f, top, -.42f, -.01f, .006f); foreach (float y in new[] { .55f, top - .14f }) B("steel", -.022f, .022f, y, y + .05f, -.035f, 0, .003f); k.ColB(-.02f, .02f, .45f, top, -.42f, 0); });

        // ── 수전 ── 윗면에 선다(가운데). kind 0 = 한 손잡이, 1 = 목 긴 것, 2 = 옛 십자 손잡이 둘
        static void B_Faucet(Vector3 p, float yaw, int kind = 0) => I("b_wc_faucet_" + kind, p, yaw, () =>
        {
            if (kind == 2) { foreach (int s in new[] { -1, 1 }) { k.Cyl("chrome", V(s * .075f, 0, 0), .015f, .035f, 8); for (int i = 0; i < 2; i++) At(V(s * .075f, .045f, 0), 45 + i * 90, () => k.Bar("chrome", V(-.028f, 0, 0), V(.028f, 0, 0), .010f, .012f, .003f)); B_Disc(s < 0 ? "red" : "blue", V(s * .075f, .051f, 0), B_up, .009f, .004f, 7); } B("chrome", -.09f, .09f, 0, .016f, -.02f, .02f, .005f); k.Tube("chrome", .010f, 7, 2, V(0, .01f, 0), V(0, .085f, -.02f), V(0, .105f, -.07f), V(0, .085f, -.115f)); return; }
            B_Disc("chrome", Vector3.zero, B_up, .028f, .006f, 12); if (kind == 0) { k.Cyl("chrome", V(0, .004f, 0), .020f, .085f, 10); k.Bar("chrome", V(0, .055f, -.005f), V(0, .075f, -.125f), .026f, .020f, .006f); k.Cyl("chrome", V(0, .055f, -.115f), .009f, .015f, 7); k.Bar("chrome", V(0, .093f, .012f), V(0, .115f, -.065f), .022f, .010f, .004f); }
            else { k.Cyl("chrome", V(0, .004f, 0), .016f, .20f, 10); k.Tube("chrome", .011f, 7, 3, V(0, .20f, 0), V(0, .27f, -.02f), V(0, .285f, -.075f), V(0, .245f, -.125f), V(0, .225f, -.128f)); k.Bar("chrome", V(.015f, .13f, 0), V(.065f, .145f, 0), .012f, .010f, .003f); }
        }, 0, 0, false);
        // 벽걸이 세면대 + 다리(ped) 또는 배수관. 뒷면 가운데 원점, 윗면 .80
        static void B_Basin(Vector3 p, float yaw, bool ped, int fk = 0, bool rust = false, string soil = null) => I($"b_wc_basin_{ped}_{fk}_{rust}_{soil}", p, yaw, () =>
        {
            const float zc = -.235f; B_Shape("porc", zc, 3.4f, 24, (.60f, 0, 0, 0), (.605f, .07f, .08f, .10f), (.64f, .14f, .13f, .19f), (.70f, .215f, .185f, .226f), (.775f, .255f, .225f, .232f), (.795f, .258f, .228f, .233f), (.802f, .250f, .220f, .228f)); B_Loft("porc", new() { B_Rg(.802f, zc, .250f, .220f, .228f, 3.4f, 24), B_Rg(.802f, zc - .035f, .205f, .158f, .140f, 2.8f, 24), B_Rg(.790f, zc - .035f, .196f, .150f, .132f, 2.8f, 24), B_Rg(.73f, zc - .035f, .165f, .125f, .11f, 2.5f, 24), B_Rg(.68f, zc - .03f, .09f, .07f, .06f, 2, 24), B_Rg(.672f, zc - .03f, 0, 0, 0, 2, 24) });
            B_Disc("chrome", V(0, .6725f, zc - .03f), B_up, .022f, .003f, 9); B("porc", -.23f, .23f, .80f, .845f, -.03f, -.004f, .008f); B_Faucet(V(0, .802f, -.075f), 0, fk); if (rust) foreach (float x in new[] { -.02f, .006f }) k.Quad("b_rust", V(x, .690f, zc + .035f), V(x - .003f, .782f, zc + .090f), V(x + .014f, .782f, zc + .090f), V(x + .010f, .690f, zc + .035f), default, B_up);
            if (soil != null) for (int i = 0; i < 9; i++) { float a = i * 2.4f, q = .25f + .75f * (i % 4) / 3f; B_Disc(i % 3 == 0 ? "navy" : i % 3 == 1 ? soil : "yellow", V(Mathf.Cos(a) * .165f * q, .672f + .061f * q * q + .003f, zc - .035f + Mathf.Sin(a) * .115f * q), V(-Mathf.Cos(a) * q * .5f, 1, -Mathf.Sin(a) * q * .5f), .010f + .007f * (i % 3), .001f, 7); }
            if (ped) B_Shape("porc", -.17f, 2.6f, 16, (0, .10f, .10f, .12f), (.03f, .098f, .098f, .12f), (.10f, .075f, .075f, .11f), (.45f, .070f, .072f, .11f), (.62f, .10f, .095f, .12f)); else { k.Cyl("chrome", V(0, .45f, zc - .03f), .016f, .17f, 8); k.Tube("chrome", .016f, 8, 3, V(0, .46f, zc - .03f), V(0, .37f, zc - .01f), V(0, .37f, zc + .07f), V(0, .45f, zc + .09f), V(0, .46f, -.06f), V(0, .46f, 0)); B_Disc("chrome", V(0, .46f, -.002f), B_bk, .034f, .006f, 10); foreach (int s in new[] { -1, 1 }) { k.Cyl2("chrome", V(s * .12f, .48f, 0), B_bk, .012f, .04f, 7); k.Tube("chrome", .005f, 5, 2, V(s * .12f, .49f, -.035f), V(s * .10f, .58f, -.05f), V(s * .03f, .70f, -.07f)); } }
            k.Col(V(0, ped ? .42f : .68f, -.235f), V(.5f, ped ? .84f : .34f, .46f));
        });
        // 세면대 긴 상판 (뒷면 가운데 원점). n 개. style 0 = 묻힌 개수대, 1 = 얹은 사발. skirt = 앞판 재질(null = 관이 보임)
        static void B_Counter(Vector3 p, float yaw, float w, int n, string top, string skirt, int style = 0, int fk = 0, string bowl = "porc") => I($"b_wc_counter_{F1(w)}_{n}_{top}_{skirt}_{style}_{fk}_{bowl}", p, yaw, () =>
        {
            const float d = .54f, y = .82f, zc = -.30f; float st = w / n; if (style == 0) { k.Box(top, -w / 2, w / 2, y - .03f, y, zc + .15f, 0, "110100"); k.Box(top, -w / 2, w / 2, y - .03f, y, -d, zc - .15f, "110110"); for (int i = 0; i <= n; i++) { float a = i == 0 ? -w / 2 : -w / 2 + (i - .5f) * st + .22f, b = i == n ? w / 2 : -w / 2 + (i + .5f) * st - .22f; k.Box(top, a, b, y - .03f, y, zc - .15f, zc + .15f, "110100"); } } else B(top, -w / 2, w / 2, y - .03f, y, -d, 0, .005f);
            B(top, -w / 2, w / 2, y - .13f, y - .0305f, -d - .002f, -d + .022f, .005f); B(top, -w / 2, w / 2, y, y + .09f, -.022f, 0, .004f); for (int i = 0; i < n; i++) At(V(-w / 2 + (i + .5f) * st, y, 0), 0, () =>
            {
                if (style == 0) { B_Loft(bowl, new() { B_Rg(0, zc, .252f, .182f, .182f, 8, 32), B_Rg(.007f, zc, .250f, .180f, .180f, 8, 32), B_Rg(.010f, zc, .236f, .168f, .168f, 7, 32), B_Rg(.004f, zc, .212f, .142f, .142f, 5, 32), B_Rg(-.05f, zc, .195f, .128f, .128f, 4, 32), B_Rg(-.115f, zc, .165f, .105f, .105f, 3.4f, 32), B_Rg(-.135f, zc, .09f, .06f, .06f, 2, 32), B_Rg(-.138f, zc, 0, 0, 0, 2, 32) }); B_Disc("chrome", V(0, -.1375f, zc), B_up, .022f, .003f, 9); B_Faucet(V(0, 0, -.075f), 0, fk); }
                else { B_Shape(bowl, zc, 2.4f, 24, (0, .09f, .08f, .08f), (.02f, .14f, .12f, .12f), (.08f, .195f, .165f, .165f), (.130f, .212f, .180f, .180f), (.134f, .206f, .174f, .174f), (.128f, .198f, .166f, .166f), (.07f, .17f, .14f, .14f), (.03f, .10f, .08f, .08f), (.026f, 0, 0, 0)); B_Disc("chrome", V(0, .0265f, zc), B_up, .022f, .003f, 9); B_Faucet(V(0, 0, -.075f), 0, 1); }
                if (skirt == null) { k.Cyl("chrome", V(0, -.36f, zc), .016f, .22f, 8); k.Tube("chrome", .016f, 8, 3, V(0, -.36f, zc), V(0, -.44f, zc + .03f), V(0, -.44f, zc + .09f), V(0, -.36f, zc + .12f), V(0, -.35f, 0)); B_Disc("chrome", V(0, -.35f, -.002f), B_bk, .034f, .006f, 10); }
            });
            foreach (int s in new[] { -1, 1 }) if (skirt == null) { B("steel", s * (w / 2 - .06f) - .015f, s * (w / 2 - .06f) + .015f, y - .34f, y - .03f, -.03f, 0, .003f); k.Bar("steel", V(s * (w / 2 - .06f), y - .045f, -d + .06f), V(s * (w / 2 - .06f), y - .32f, -.02f), .03f, .012f, .002f); } else B(skirt, s * (w / 2 - .012f) - .012f, s * (w / 2 - .012f) + .012f, .0f, y - .03f, -d + .03f, 0, .003f);
            if (skirt != null) { int c = Mathf.Max(2, Mathf.RoundToInt(w / .5f)); B("dgrey", -w / 2 + .025f, w / 2 - .025f, 0, .09f, -d + .09f, -d + .10f, .002f); for (int i = 0; i < c; i++) { float a = -w / 2 + .026f + i * (w - .052f) / c, b = a + (w - .052f) / c - .005f; B(skirt, a, b, .095f, y - .135f, -d + .030f, -d + .048f, .003f); float hx = i % 2 == 0 ? b - .035f : a + .035f; k.Bar("steel", V(hx, .52f, -d + .018f), V(hx, .62f, -d + .018f), .012f, .010f, .003f); } }
            k.ColB(-w / 2, w / 2, skirt == null ? .55f : 0, y, -d, 0);
        });
        // 거울 (벽면 위 가운데). fr = 테 재질, null = 쇠 집게만
        static void B_Mirror(Vector3 p, float yaw, float w, float h, string fr = "steel", bool shelf = false) => I($"b_wc_mirror_{F1(w)}_{F1(h)}_{fr}_{shelf}", p, yaw, () =>
        {
            k.Box("b_mir", -w / 2, w / 2, -h / 2, h / 2, -.010f, 0, "110110"); if (fr != null) { foreach (int s in new[] { -1, 1 }) { B(fr, s * w / 2 - .012f, s * w / 2 + .012f, -h / 2 - .012f, h / 2 + .012f, -.022f, 0, .003f); B(fr, -w / 2, w / 2, s * h / 2 - .012f, s * h / 2 + .012f, -.022f, 0, .003f); } } else foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) B("chrome", a * (w / 2 - .08f) - .012f, a * (w / 2 - .08f) + .012f, b * h / 2 - .014f, b * h / 2 + .014f, -.016f, 0, .002f);
            if (shelf) { B("glassF", -w / 2 + .03f, w / 2 - .03f, -h / 2 - .075f, -h / 2 - .067f, -.12f, -.004f, .002f); foreach (int s in new[] { -1, 1 }) B("chrome", s * (w / 2 - .09f) - .010f, s * (w / 2 - .09f) + .010f, -h / 2 - .09f, -h / 2 - .060f, -.05f, 0, .003f); }
        }, 0, 0, false);
    }
}
