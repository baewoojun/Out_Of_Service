using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 1202 신학과. 마지막 세미나가 끝난 그대로: 자리마다 성경이 펼쳐져 있고, 가운데 초는 다 녹았다. 왼쪽 책장은 이미 반쯤 쌌다
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_theology(Room r) => new() { wall = "C_wallC", lo = "C_wallC", floor = "woodfl", ceil = "C_wallC", baseb = "C_pewD", win = NightOf(r), frame = "C_brz", H = 2.95f, lights = false, fcu = false, blinds = false };

        // 오래된 책 한 줄(낱권). x0~x1, 선반 윗면 y, 앞면 z(앞 = -z). 씨앗이 같으면 같은 줄
        static void C_OldBooks(float x0, float x1, float y, float z, int seed, float hmax = .27f, float fill = 1f)
        {
            string[] ms = { "C_bookM", "C_bookB", "C_bookT", "lBrown", "C_bookG", "C_bookK", "C_bookA", "C_bookO", "C_bookT", "cream" }; var q = new System.Random(seed); double N() => q.NextDouble(); float x = x0, xe = x0 + (x1 - x0) * fill; int set = 0; string m = ms[0]; float h = .2f, t = .03f;
            while (x < xe - .03f)
            {
                if (set-- <= 0) { set = N() < .35 ? 4 + q.Next(5) : q.Next(2); m = ms[q.Next(ms.Length)]; h = hmax * (.66f + .34f * (float)N()); t = .020f + .030f * (float)N(); } float w = Mathf.Min(t, xe - x), dz = (float)N() * .012f; if (w < .012f) break;
                k.Box(m, x + .0006f, x + w - .0006f, y, y + h, z + dz, z + .15f, "110110"); if (t > .030f) foreach (float v in new[] { .16f, .80f }) k.Box("C_brass", x + .0012f, x + w - .0012f, y + h * v, y + h * v + .005f, z + dz - .0006f, z + dz, "000010"); else if (set % 2 == 0) k.Box("cream", x + .004f, x + w - .004f, y + h * .62f, y + h * .78f, z + dz - .0006f, z + dz, "000010"); x += w;
            }
            if (fill < 1 && fill > .3f) { float w = .026f; At(V(x + .004f, y, z + .004f), 0, () => k.Box("C_bookA", 0, w, 0, hmax * .82f, 0, .15f, "110110"), 0, 14); }
        }
        // 붙박이 책장 한 칸 (아래 여닫이 수납, 위 선반 4단). kind 0~3, 4 = 거의 비움. 원점 = 뒷면 가운데, 깊이 .36
        static void C_WallCase(Vector3 p, float yaw, int kind, float w = 1.0f, float h = 2.62f) => I($"C_wcase_{kind}_{F1(w)}_{F1(h)}", p, yaw, () =>
        {
            const float d = .36f, b = .74f; string m = "C_pewD"; foreach (int s in new[] { -1, 1 }) { B(m, s * (w / 2 - .02f) - .02f, s * (w / 2 - .02f) + .02f, 0, h - .12f, -d + .04f, 0, .003f); B("C_pew", s * (w / 2 - .026f) - .026f, s * (w / 2 - .026f) + .026f, b, h - .12f, -d + .02f, -d + .045f, .006f); }
            k.Box(m, -w / 2 + .04f, w / 2 - .04f, b, h - .12f, -.014f, -.012f, "000010"); B(m, -w / 2, w / 2, 0, .09f, -d - .03f, 0, .006f); B("C_pew", -w / 2, w / 2, b - .035f, b, -d - .05f, 0, .010f); k.Box(m, -w / 2 + .04f, w / 2 - .04f, .09f, b - .035f, -d - .005f, -d + .01f, "000010");
            foreach (int s in new[] { -1, 1 }) { float c = s * w / 4; B(m, c - w / 4 + .012f, c + w / 4 - .006f, .10f, b - .045f, -d - .028f, -d - .004f, .004f); B("C_pew", c - w / 4 + .07f, c + w / 4 - .064f, .165f, b - .11f, -d - .036f, -d - .026f, .008f); k.Cyl2("C_brass", V(s * .045f, .46f, -d - .028f), Vector3.back, .010f, .022f, 8); }
            B("C_pew", -w / 2, w / 2, h - .13f, h - .05f, -d - .01f, 0, .006f); B("C_pew", -w / 2, w / 2, h - .05f, h, -d - .05f, 0, .016f);
            float sh = (h - .13f - b) / 4; for (int i = 1; i < 4; i++) B(m, -w / 2 + .035f, w / 2 - .035f, b + i * sh - .024f, b + i * sh, -d + .035f, 0, .003f);
            for (int i = 0; i < 4; i++) { float y = b + i * sh, hm = Mathf.Min(.31f, sh - .075f), z = -d + .075f, a = -w / 2 + .06f, e = w / 2 - .06f; int c = (kind * 5 + i * 3) % 7; if (kind == 4) { if (i == 0) C_OldBooks(a, e, y, z, 91, hm, .45f); else if (i == 2) At(V(.12f, y, -.18f), 12, () => { C_BookFlat("C_bookK", 0, .045f, .20f, .27f); C_BookFlat("lBrown", .045f, .035f, .17f, .24f); }); continue; }
                if (c == 2) { C_OldBooks(a, 0, y, z, kind * 17 + i, hm); At(V(.22f, y, -.17f), 0, () => { float yy = 0; for (int j = 0; j < 5; j++) { float t = .028f + (j * 7 % 4) * .008f; int jj = j; float y1 = yy; At(V(0, 0, 0), (j * 31 % 13) - 6, () => C_BookFlat(new[] { "C_bookB", "lBrown", "C_bookK", "C_bookA", "walnut" }[jj], y1, t, .25f - jj * .012f, .19f)); yy += t; } }); } else C_OldBooks(a, e, y, z, kind * 17 + i, hm, c == 4 ? .72f : 1); }
            k.Col(V(0, h / 2, -d / 2), V(w, h, d));
        });
        static void C_BookFlat(string m, float y, float t, float w, float d) { k.Box(m, -w / 2, w / 2, y, y + t, -d / 2, d / 2, "110110"); k.Box("paper1", -w / 2 + .005f, w / 2 + .0005f, y + .004f, y + t - .004f, -d / 2 - .0006f, -d / 2, "000010"); }
        // 책장 앞 구르는 사다리. 원점 = 바닥, 위쪽이 +z 벽(레일 z=0)에 기댄다
        static void C_LibLadder(Vector3 p, float yaw) => I("C_libladder", p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 }) { k.Bar("C_pew", V(s * .21f, .05f, -.56f), V(s * .21f, 2.36f, -.02f), .030f, .065f, .006f); k.Cyl2("rubber", V(s * .21f - .014f, .045f, -.575f), Vector3.right, .045f, .028f, 12); k.Bar("C_brass", V(s * .21f, 2.30f, -.04f), V(s * .21f, 2.33f, .05f), .018f, .03f, .004f); }
            for (int i = 0; i < 7; i++) { float t = .12f + i * .125f; B("C_pew", -.20f, .20f, .05f + 2.31f * t - .012f, .05f + 2.31f * t + .012f, -.56f + .54f * t - .05f, -.56f + .54f * t + .05f, .005f); } k.Col(V(0, .6f, -.42f), V(.46f, 1.2f, .30f));
        });
        // 오래된 나무 의자(가죽 앉는 면, 세로 살 등받이). 앞 = -z
        static void C_OldChair(Vector3 p, float yaw, float pitch = 0) => I("C_oldchair", p, yaw, () =>
        {
            const string m = "C_pewD"; foreach (int s in new[] { -1, 1 }) { k.Lathe(m, V(s * .19f, 0, -.18f), 7, P(0, 0), P(.014f, 0), P(.018f, .10f), P(.024f, .13f), P(.016f, .16f), P(.023f, .34f), P(.022f, .42f)); k.Tube(m, .019f, 6, 3, V(s * .18f, 0, .23f), V(s * .18f, .42f, .19f), V(s * .185f, .70f, .22f), V(s * .19f, .95f, .30f)); k.Bar(m, V(s * .19f, .18f, -.18f), V(s * .18f, .18f, .21f), .016f, .022f); }
            B(m, -.215f, .215f, .395f, .445f, -.215f, .215f, .008f); k.RBox("lBrown", V(0, .458f, -.005f), V(.40f, .035f, .39f), .014f); k.Bar(m, V(-.18f, .24f, -.18f), V(.18f, .24f, -.18f), .016f, .024f); At(V(0, .86f, .262f), 0, () => { B(m, -.20f, .20f, .03f, .115f, -.013f, .013f, .008f); B(m, -.185f, .185f, -.28f, -.245f, -.030f, -.008f, .005f); for (int i = 0; i < 5; i++) k.Bar(m, V(-.12f + i * .06f, -.25f, -.02f), V(-.12f + i * .06f, .04f, 0), .026f, .010f, .003f); }, 11);
            k.ColB(-.21f, .21f, 0, .47f, -.21f, .21f); k.ColB(-.2f, .2f, .47f, .95f, .18f, .30f);
        }, pitch);
        // 긴 세미나 탁자 (가운데)
        static void C_SemTable(Vector3 p, float yaw, float w = 4.2f, float d = 1.15f) => I($"C_semtable_{F1(w)}", p, yaw, () =>
        {
            const string m = "C_pewD"; B("C_pew", -w / 2, w / 2, .705f, .75f, -d / 2, d / 2, .014f); foreach (int s in new[] { -1, 1 }) B(m, -w / 2 + .14f, w / 2 - .14f, .60f, .705f, s * (d / 2 - .10f) - .014f, s * (d / 2 - .10f) + .014f, .004f); foreach (int s in new[] { -1, 1 }) B(m, s * (w / 2 - .14f) - .014f, s * (w / 2 - .14f) + .014f, .60f, .705f, -d / 2 + .1f, d / 2 - .1f, .004f);
            foreach (float x in new[] { -w / 2 + .17f, 0, w / 2 - .17f }) foreach (int s in new[] { -1, 1 }) { float z = s * (d / 2 - .13f); B(m, x - .05f, x + .05f, .54f, .705f, z - .05f, z + .05f, .008f); k.Lathe(m, V(x, 0, z), 10, P(0, 0), P(.030f, 0), P(.036f, .03f), P(.028f, .07f), P(.036f, .10f), P(.026f, .13f), P(.044f, .34f), P(.050f, .44f), P(.032f, .50f), P(.044f, .54f)); } k.ColB(-w / 2, w / 2, .60f, .75f, -d / 2, d / 2); foreach (float x in new[] { -w / 2 + .17f, 0, w / 2 - .17f }) k.ColB(x - .05f, x + .05f, 0, .7f, -d / 2 + .08f, d / 2 - .08f);
        });
        // 양쪽 서랍 큰 책상. 앉는 쪽 = -z, 원점 = 앞판(z=0) 가운데
        static void C_OldDesk(Vector3 p, float yaw, float w = 1.7f) => I($"C_olddesk_{F1(w)}", p, yaw, () =>
        {
            const float d = .85f; const string m = "C_pewD"; B("C_pew", -w / 2, w / 2, .715f, .755f, -d, 0, .012f); k.Box("C_grnL", -w / 2 + .10f, w / 2 - .10f, .755f, .7562f, -d + .08f, -.08f, "000100"); foreach (int s in new[] { -1, 1 }) { float x = s * (w / 2 - .25f); B(m, x - .21f, x + .21f, .06f, .715f, -d + .06f, -.05f, .005f); B(m, x - .225f, x + .225f, 0, .07f, -d + .045f, -.035f, .006f); for (int i = 0; i < 3; i++) { B("C_pew", x - .185f, x + .185f, .095f + i * .205f, .285f + i * .205f, -d + .042f, -d + .062f, .006f); foreach (int q in new[] { -1, 1 }) k.Cyl2("C_brass", V(x + q * .08f, .19f + i * .205f, -d + .042f), Vector3.back, .010f, .018f, 7); } }
            B(m, -w / 2 + .46f, w / 2 - .46f, .30f, .715f, -.08f, -.055f, .004f); B("C_pew", -w / 2 + .46f, w / 2 - .46f, .60f, .70f, -d + .06f, -d + .08f, .005f); for (int i = 0; i < 3; i++) { float x = (i - 1) * (w - .2f) / 3; B("C_pew", x - .22f, x + .22f, .14f, .64f, -.052f, -.036f, .008f); } k.ColB(-w / 2, w / 2, .6f, .755f, -d, 0); foreach (int s in new[] { -1, 1 }) k.ColB(s * (w / 2 - .25f) - .22f, s * (w / 2 - .25f) + .22f, 0, .7f, -d + .04f, -.03f); k.ColB(-w / 2 + .4f, w / 2 - .4f, .3f, .7f, -.1f, -.04f);
        });
        // 늘어뜨린 갓등(꺼짐). p = 천장
        static void C_Pendant(Vector3 p, float drop = .95f) => I("C_pendant_" + F1(drop), p, 0, () => { k.Lathe("C_brass", V(0, -.035f, 0), 10, P(0, 0), P(.02f, 0), P(.055f, .03f), P(.055f, .035f)); k.Cyl("C_brass", V(0, -drop, 0), .007f, drop - .03f, 6); k.LatheA("C_grn", V(0, -drop - .13f, 0), 16, 50, new[] { P(.185f, 0), P(.165f, .05f), P(.10f, .10f), P(.035f, .13f), P(.018f, .17f) }); k.LatheA("cream", V(0, -drop - .13f, 0), 16, 50, new[] { P(.03f, .122f), P(.096f, .096f), P(.160f, .047f), P(.183f, 0) }); k.Lathe("lens", V(0, -drop - .13f, 0), 10, P(0, .012f), P(.032f, .026f), P(.038f, .055f), P(.018f, .10f)); }, 0, 0, false);
        // 녹아내린 초 세 자루 받침
        static void C_MeltTray(Vector3 p, float yaw) => I("C_melttray", p, yaw, () => { k.Lathe("C_brass", Vector3.zero, 18, P(0, 0), P(.17f, 0), P(.20f, .018f), P(.19f, .022f), P(.165f, .008f), P(0, .008f)); int i = 0; foreach (var (x, z, h) in new[] { (-.06f, .03f, .05f), (.065f, .045f, .09f), (.01f, -.065f, .032f) }) { k.Lathe("C_wax", V(x, .008f, z), 10, P(.062f, 0), P(.050f, .006f), P(.030f, .012f), P(.028f, h), P(.018f, h + .003f), P(0, h - .006f)); k.Box("dark", x - .0012f, x + .0012f, h, h + .016f, z - .0012f, z + .0012f, "110011"); k.Tube("C_wax", .007f, 5, 2, V(x + .027f, h * .9f, z), V(x + .034f, h * .5f, z + .004f), V(x + .038f, .012f, z + .006f)); i++; } }, 0, 0, false);
        // 벽 십자가
        static void C_Cross(Vector3 p, float yaw, float h = .52f, string m = "C_pewD") => I("C_wcross_" + F1(h) + m, p, yaw, () => { B(m, -.028f, .028f, -h * .6f, h * .4f, -.032f, -.004f, .004f); B(m, -h * .28f, h * .28f, .02f, .075f, -.034f, -.006f, .004f); }, 0, 0, false);
        // 지구의 같은 큰 물건: 받침 있는 옛 지구본
        static void C_Globe(Vector3 p, float yaw) => I("C_globe", p, yaw, () => { k.Lathe("C_pewD", Vector3.zero, 12, P(0, 0), P(.19f, 0), P(.20f, .03f), P(.08f, .06f), P(.035f, .12f), P(.045f, .40f), P(.028f, .46f), P(.05f, .56f), P(0, .57f)); var q = new List<Vector3>(); for (int i = 0; i <= 12; i++) { float a = (-90 + i * 15) * Mathf.Deg2Rad; q.Add(V(Mathf.Cos(a) * .215f, .80f + Mathf.Sin(a) * .215f, 0)); } k.Sweep("C_brass", K2.Rect2(.012f, .026f, .003f, 1), q); At(V(0, .80f, 0), 0, () => { var pr = Enumerable.Range(0, 11).Select(i => { float a = (-90 + i * 18) * Mathf.Deg2Rad; return P(Mathf.Max(0, Mathf.Cos(a)) * .185f, Mathf.Sin(a) * .185f); }).ToArray(); k.LatheA("C_globeM", Vector3.zero, 18, 60, pr); k.Cyl("C_brass", V(0, -.215f, 0), .006f, .43f, 6); k.Lathe("C_brass", V(0, -.006f, 0), 18, P(.1855f, 0), P(.1885f, .006f), P(.1855f, .012f)); }, 0, 23); k.ColB(-.15f, .15f, 0, 1.0f, -.15f, .15f); });
        static void Mats_C4() { K2.Mt("C_globeM", "plaster", .5f, 204, 170, 108, 1.1f, 0, .4f); K2.Mt("C_grn", null, 1, 22, 74, 50, .85f); K2.Mt("C_grnL", "leather", .5f, 34, 72, 54, .7f, 0, .5f); K2.Mt("C_bookT", "leather", .3f, 168, 128, 82, .8f); K2.Mt("C_bookM", "leather", .3f, 138, 52, 46, .8f); K2.Mt("C_bookO", "leather", .3f, 88, 96, 66, .8f); K2.Mt("C_bookG", "leather", .3f, 96, 110, 122, .8f); K2.Mt("C_rug", "carpet", .7f, 96, 34, 34, .6f, 0, 1.1f); K2.Mt("C_rugB", "carpet", .7f, 168, 140, 96, .6f, 0, 1.1f); }
        // 테두리 있는 깔개 (가운데)
        static void C_Rug(Vector3 p, float yaw, float w, float d, string m = "C_rug", string m2 = "C_rugB") => At(p, yaw, () => k.Flat(() => { B(m, -w / 2, w / 2, 0, .010f, -d / 2, d / 2, .003f); void Ring(float o, float t) { float a = w / 2 - o, b = d / 2 - o, y = .0112f; foreach (int s in new[] { -1, 1 }) { k.Box(m2, -a, a, .0105f, y, Mathf.Min(s * b, s * (b - t)), Mathf.Max(s * b, s * (b - t)), "000100"); k.Box(m2, Mathf.Min(s * a, s * (a - t)), Mathf.Max(s * a, s * (a - t)), .0105f, y, -b + t, b - t, "000100"); } } Ring(.10f, .07f); Ring(.24f, .02f); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < Mathf.RoundToInt(d / .05f); i++) { float z = -d / 2 + (i + .5f) * .05f; k.Box("C_wax", Mathf.Min(s * w / 2, s * (w / 2 + .06f)), Mathf.Max(s * w / 2, s * (w / 2 + .06f)), .002f, .003f, z - .010f, z + .010f, "000100"); } }));

        static void Kind_theology(Room r)
        {
            float W = r.W, D = r.D, H = 2.95f, xr = W - TK, zb = D - TK;
            // 천장 들보와 몰딩
            for (int i = 0; i < 4; i++) { float x = 1.3f + i * 2.6f; B("C_beam", x - .07f, x + .07f, H - .16f, H, TK, zb, .006f); } foreach (float z in new[] { TK + .04f, zb - .04f }) B("C_beam", TK, xr, H - .12f, H, z - .04f, z + .04f, .006f);
            // 문 벽(오른쪽 7m): 붙박이 책장과 구르는 사다리
            float x0 = 3.22f; int[] kd = { 0, 2, 1, 3, 0, 1, 2 }; for (int i = 0; i < 7; i++) C_WallCase(V(x0 + .5f + i, 0, TK), 180, kd[i]); k.Tube("C_brass", .012f, 7, 1, V(x0 + .05f, 2.36f, TK + .46f), V(x0 + 6.95f, 2.36f, TK + .46f)); for (int i = 0; i < 5; i++) k.Bar("C_brass", V(x0 + .1f + i * 1.7f, 2.36f, TK + .35f), V(x0 + .1f + i * 1.7f, 2.36f, TK + .46f), .014f, .02f, .003f); C_LibLadder(V(x0 + 5.1f, 0, TK + .50f), 180);
            // 왼쪽 벽: 반쯤 비운 책장, 그 앞의 책 상자
            for (int i = 0; i < 4; i++) C_WallCase(V(TK, 0, 1.62f + .5f + i), 270, new[] { 1, 4, 4, 3 }[i]); C_Cross(V(TK, 1.75f, .85f), 270); Carton(V(.92f, 0, 2.92f), 84, .50f, .34f, .38f, true); At(V(.92f, 0, 2.92f), 84, () => { for (int i = 0; i < 9; i++) { float x = -.21f + i * .047f; k.Box(new[] { "C_bookA", "C_bookK", "lBrown", "C_bookB" }[i % 4], x, x + .042f, .22f, .375f + (i * 7 % 5) * .008f, -.10f, .12f, "111110"); } }); Carton(V(.86f, 0, 3.72f), 95, .50f, .34f, .38f); Carton(V(.88f, .341f, 3.70f), 83, .42f, .28f, .34f); BookPile(V(1.28f, 0, 3.30f), 20, 6); C_Book(V(1.22f, 0, 2.46f), 40, "C_bookA", .16f, .23f, .045f); C_Book(V(1.23f, .045f, 2.47f), 12, "C_bookK", .14f, .20f, .035f);
            // 가운데: 깔개, 세미나 탁자, 여덟 자리
            float tx = 4.45f, tz = 3.62f; C_Rug(V(tx, 0, tz), 0, 4.8f, 2.5f); C_SemTable(V(tx, .011f, tz), 0, 3.8f); const float ty = .762f; C_MeltTray(V(tx - .1f, ty, tz), 20); string[] bm = { "C_bookK", "C_bookA", "C_bookB", "C_bookK" };
            for (int i = 0; i < 8; i++) { int s = i % 2 == 0 ? -1 : 1; int c = i / 2; float x = tx - 1.38f + c * .92f, yw = s < 0 ? 180 : 0; bool moved = i == 5, shut = i == 2; C_OldChair(V(x + Rf(-.04f, .04f), .011f, tz + s * (moved ? 1.12f : Rf(.70f, .80f))), yw + (moved ? 38 : Rf(-7, 7))); At(V(x, ty, tz + s * .33f), yw, () => { if (shut) { C_Book(V(0, 0, 0), 8, "C_bookA", .17f, .24f, .05f); k.Box("carpR", .02f, .028f, .0f, .001f, -.19f, -.12f, "000100"); } else C_Open(V(0, 0, .03f), 180 + Rf(-6, 6), bm[(i * 3 + c) % 4], 1.12f); if (i % 3 == 0) Cup(V(.27f, 0, .04f), "porc"); if (i % 3 != 1) Sheet(V(-.28f, i * .0002f, .02f), Rf(-14, 14)); if (i == 3 || i == 6) { k.Cyl2("dark", V(-.22f, .008f, .10f), V(1, 0, .5f), .0045f, .14f, 6); } if (i == 4) { k.RBox("steel", V(.25f, .006f, -.02f), V(.13f, .008f, .05f), .002f); } }); }
            C_Open(V(tx + 1.70f, ty, tz - .02f), 90, "C_bookK", 1.2f); C_OldChair(V(tx + 2.34f, .011f, tz + .02f), 90 + 6); for (int i = 0; i < 3; i++) C_Pendant(V(tx - 1.4f + i * 1.4f, H, tz), 1.02f);
            // 오른쪽: 교수 책상, 성지 지도
            float dz = 3.0f; C_OldDesk(V(xr - 1.95f, 0, dz), 270); At(V(xr - 1.95f, .757f, dz), 270, () => { C_DeskLamp(V(-.62f, 0, -.22f), 200); C_Open(V(.0f, 0, -.50f), 180, "lBrown", 1.35f); BookPile(V(.58f, 0, -.28f), 8, 5); C_Book(V(.60f, .145f, -.28f), -14, "C_bookK", .16f, .23f, .05f); Phone(V(-.62f, 0, -.60f), 180 + 14); Sheet(V(.34f, 0, -.62f), 190); Sheet(V(.30f, .0008f, -.58f), 170); Cup(V(-.34f, 0, -.30f), "porc"); C_DeskCandle(V(.26f, 0, -.16f)); });
            C_Exec(V(xr - .70f, 0, dz - .10f), 90 - 16, "lBrown"); C_Frame(V(xr, 1.62f, dz), 90, cMap, .92f, 1.288f, "C_pewD", .05f); C_Frame(V(xr, 1.66f, dz - 1.28f), 90, cTree, .52f, .378f, "C_pewD", .05f);
            C_Globe(V(xr - .42f, 0, dz - 1.55f), 30);
            // 창 쪽 구석의 가운 옷장(숨는 곳), 창 밑
            C_Closet(V(xr, 0, zb - .74f), 90, "C_pewD"); Hide("가운 옷장", V(xr - .33f, 0, zb - .74f), 270, V(xr - 1.35f, 0, zb - .74f), 1.9f);
            for (int i = 0; i < 3; i++) C_RadCover(V(2.05f + i * 2.55f, 0, zb), 0, 2.4f, .80f, .30f, "C_pewD"); At(V(0, .801f, zb - .15f), 0, () => { BookPile(V(1.2f, 0, 0), 92, 5); C_Book(V(2.5f, 0, .01f), 85, "C_bookB", .17f, .24f, .05f); C_DeskCandle(V(3.6f, 0, 0)); C_DeskCandle(V(3.78f, 0, .02f)); Cup(V(6.9f, 0, 0), "porc"); Binders(V(5.2f, 0, .12f), 0, 5); });
            // 흔적
            Papers(V(1.9f, .001f, 4.6f), 6, .6f, .7f); WallStain(V(1.15f, 2.1f, TK + .001f), 180, .9f, 1.2f, 0); FloorStain(V(1.7f, .0005f, 5.1f), 30, 1.1f, .9f, 3); CeilStain(V(8.1f, H, 4.6f), 1.5f); WallStain(V(xr - .001f, 1.2f, 4.3f), 90, .9f, 1.3f, 2); Clock(V(1.0f, 2.25f, TK), 180, 4.7f); C_Paper(V(1.0f, 1.45f, TK), 180, cCal, .27f, .36f, 1.5f); Battery(V(xr - 1.52f, .758f, dz + .12f));
        }
        // 놋쇠 촛대 하나와 타다 남은 초
        static void C_DeskCandle(Vector3 p) => I("C_deskcandle", p, 0, () => { k.Lathe("C_brass", Vector3.zero, 12, P(0, 0), P(.055f, 0), P(.058f, .008f), P(.020f, .022f), P(.012f, .05f), P(.020f, .08f), P(.011f, .11f), P(.014f, .16f), P(.034f, .175f), P(.036f, .182f), P(0, .180f)); C_Candle(V(0, .18f, 0), .085f, false); }, 0, 0, false);
    }
}
