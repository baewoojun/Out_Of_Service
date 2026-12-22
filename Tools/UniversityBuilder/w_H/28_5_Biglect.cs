using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 대형 강의실 두 곳. 201 = 시험이 끝나지 않은 채 멈춘 교실(왼쪽 칠판), 418 = 이삿짐을 싸다 만 교실(오른쪽 칠판)
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_biglect(Room r) => r.id == "201" ? new() { wall = "wallP", lo = "dadoC", dado = 1.0f, rail = "orwood", floor = "vinylG", ceil = "ctile", H = 3.2f, win = NightOf(r) } : new() { wall = "plaster", lo = "dadoB", dado = 1.2f, floor = "vinyl", ceil = "ctile", H = 3.2f, win = NightOf(r) };
        // 연결 책상 + 접이 의자 n 자리. 학생이 -z 를 본다. 원점 = 바닥, 책상 뒷모서리 가운데. down = 내려온 의자 비트
        static void H_Unit(Vector3 p, float yaw, int n, int down, string seat, string top, float pitch = 0) => I($"H_unit_{n}_{down}_{seat}_{top}", p, yaw, () =>
        {
            float s = .64f, L = n * s; k.RBox(top, V(0, .730f, -.19f), V(L, .025f, .38f), .005f); B("lgrey", -L / 2 + .04f, L / 2 - .04f, .33f, .70f, -.352f, -.338f, .002f); k.Box("stub", -L / 2 + .04f, L / 2 - .04f, .585f, .592f, -.335f, -.08f, "001110"); k.Box("stub", -L / 2 + .05f, L / 2 - .05f, .370f, .405f, .300f, .335f, "001111"); int legs = n > 4 ? 3 : 2; for (int i = 0; i < legs; i++)
            {
                float x = Mathf.Lerp(-L / 2 + .06f, L / 2 - .06f, i / (legs - 1f)); B("stub", x - .02f, x + .02f, .03f, .715f, -.25f, -.15f); B("stub", x - .025f, x + .025f, 0, .035f, -.36f, .42f, .006f); B("stub", x - .018f, x + .018f, .03f, .39f, .28f, .35f);
            }
            for (int i = 0; i < n; i++)
            {
                float x = -L / 2 + (i + .5f) * s; k.Bar("stub", V(x, .39f, .33f), V(x, .80f, .475f), .05f, .018f, .004f); At(V(x, .755f, .452f), 0, () => k.RBox(seat, Vector3.zero, V(.45f, .24f, .016f), .006f, 2, V(0, 0, .010f)), 16); if ((down >> i & 1) == 1) k.RBox(seat, V(x, .435f, .145f), V(.42f, .018f, .38f), .008f, 2, V(0, -.006f, 0)); else At(V(x, .425f, .305f), 0, () => k.RBox(seat, V(0, .175f, 0), V(.42f, .36f, .018f), .008f), 8); B("stub", x - .03f, x + .03f, .395f, .425f, .20f, .33f, .004f);
            }
            k.ColB(-L / 2, L / 2, .0f, .74f, -.37f, -.12f); k.ColB(-L / 2, L / 2, .6f, .74f, -.12f, 0); k.ColB(-L / 2, L / 2, 0, .86f, .30f, .48f);
        }, pitch);
        static void H_Speaker(Vector3 p, float yaw) => I("H_speaker", p, yaw, () => { B("dgrey", -.04f, .04f, -.04f, .04f, -.10f, 0); At(V(0, 0, -.2f), 0, () => { B("dark", -.14f, .14f, -.23f, .23f, -.12f, .11f, .012f); k.Cyl2("dgrey", V(0, -.07f, -.12f), Vector3.back, .10f, .006f, 14); k.Cyl2("dgrey", V(0, .13f, -.12f), Vector3.back, .045f, .006f, 10); k.Cyl2("gi", V(0, -.07f, -.126f), Vector3.back, .035f, .004f, 10); }, 14); }, 0, 0, false);
        static void H_CeilSpk(Vector3 p) => I("H_ceilspk", p, 0, () => { k.Lathe("white", Vector3.zero, 16, P(0, -.022f), P(.085f, -.018f), P(.115f, -.008f), P(.12f, 0)); for (int q = 1; q < 4; q++) { float a = q * .022f; k.Lathe("grey", V(0, -.0235f + q * .0008f, 0), 12, P(a, 0), P(a + .006f, 0)); } }, 0, 0, false);
        // 전자 교탁: 선생님이 +z, 학생 쪽 -z
        static void H_Console(Vector3 p, float yaw, bool empty) => I("H_console_" + empty, p, yaw, () =>
        {
            B("dgrey", -.62f, .62f, .03f, .90f, -.30f, -.27f); foreach (int s in new[] { -1, 1 }) B("H_dw", s * .62f - .016f, s * .62f + .016f, 0, .98f, -.32f, .34f); B("dark", -.60f, .60f, 0, .05f, -.28f, .32f); k.RBox("H_dw", V(0, .965f, .0f), V(1.30f, .03f, .70f), .007f); B("lgrey", .08f, .58f, .06f, .93f, -.25f, .30f); for (int i = 0; i < 4; i++) { B("dark", .11f, .55f, .12f + i * .20f, .28f + i * .20f, .296f, .312f, .003f); k.Box("off", .14f, .30f, .20f + i * .20f, .23f + i * .20f, .3122f, .3126f, "000001"); } B("H_dw", -.60f, .06f, .45f, .47f, -.25f, .28f);
            if (!empty) { At(V(-.22f, .98f, -.05f), 180, () => { At(Vector3.zero, 0, () => { B("dark", -.27f, .27f, .02f, .34f, -.01f, .02f, .006f); k.Box("off", -.255f, .255f, .035f, .325f, -.0106f, -.0102f, "000010"); }, 28); B("dark", -.10f, .10f, 0, .02f, -.04f, .14f); }); k.Tube("dark", .006f, 6, 4, V(.30f, .98f, -.20f), V(.30f, 1.20f, -.19f), V(.24f, 1.36f, -.06f)); k.Cyl2("dark", V(.24f, 1.36f, -.06f), V(-.4f, .3f, .9f), .012f, .05f, 8); At(V(.42f, .98f, .06f), 180, () => { B("white", -.12f, .12f, 0, .03f, -.15f, .12f, .006f); k.Bar("white", V(0, .03f, .09f), V(0, .34f, .07f), .03f, .03f); k.Bar("white", V(0, .34f, .08f), V(0, .33f, -.10f), .05f, .03f); }); }
            else { for (int i = 0; i < 3; i++) k.Tube(i == 1 ? "blue" : "rubber", .005f, 5, 4, V(-.30f + i * .1f, .98f, -.1f), V(-.28f + i * .12f, 1.02f, .1f), V(-.2f + i * .13f, .99f, .26f), V(-.2f + i * .13f, .80f, .40f)); }
            k.ColB(-.63f, .63f, 0, .98f, -.32f, -.26f); k.ColB(.06f, .63f, 0, .98f, -.3f, .33f); k.ColB(-.63f, -.6f, 0, .98f, -.3f, .33f); k.ColB(-.63f, .63f, .9f, .99f, -.35f, .35f);
        });
        // 벽 옷걸이
        static void H_CoatRail(Vector3 p, float yaw, float w) => I("H_coatrail_" + F1(w), p, yaw, () => { B("H_dw", -w / 2, w / 2, -.06f, .06f, -.022f, 0); for (int i = 0; i < (int)(w / .22f); i++) { float x = -w / 2 + .14f + i * .22f; k.Tube("chrome", .006f, 5, 2, V(x, .02f, -.02f), V(x, .01f, -.07f), V(x, .045f, -.085f)); k.Tube("chrome", .005f, 5, 1, V(x, -.02f, -.02f), V(x, -.035f, -.055f)); } }, 0, 0, false);
        static void H_BoxStack(Vector3 p, float yaw, int nx, int nz, int hi, float miss = .25f) => At(p, yaw, () => { for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { float y = 0; int n = hi - (Ch(miss) ? 1 : 0) - (Ch(miss * .5f) ? 1 : 0); for (int q = 0; q < Mathf.Max(1, n); q++) { float h = q % 2 == 0 ? .40f : .32f; Carton(V((i - (nx - 1) / 2f) * .60f, y, (j - (nz - 1) / 2f) * .46f), Rf(-4, 4), q % 3 == 1 ? .54f : .56f, h, .42f, q == n - 1 && Ch(.22f)); y += h + .002f; } } });
        static void H_Bub(Vector3 p) => I("H_bubble", p, 0, () => { k.Cyl("lens", V(0, 0, 0), .24f, 1.1f, 16); k.Cyl("card", V(0, 1.1f, 0), .05f, .004f, 10); k.Cyl("gi", V(0, 1.104f, 0), .04f, .001f, 10); k.ColB(-.2f, .2f, 0, 1.1f, -.2f, .2f); });
        // 이사 딱지 (signs 그림의 '이사 완료')
        static void H_Done(Vector3 p, float yaw, float w = .42f, float roll = 0) => At(p, yaw, () => k.Img("signs", V(0, 0, -.003f), Vector3.right, Vector3.up, w, w / 4, .002f, .127f, .498f, .248f), 0, roll);

        static void Kind_biglect(Room r)
        {
            bool exam = r.id == "201"; float W = r.W, D = r.D, H = 3.2f, Z = D - TK; float X(float d) => exam ? TK + d : W - TK - d; float yb = exam ? 270 : 90, yf = exam ? 90 : 270, S = exam ? 1 : -1; string seat = exam ? "ply" : "blue", top = exam ? "oakl" : "plyW";
            // ── 앞: 교단, 칠판 두 짝, 스크린, 전자 교탁, 스피커
            At(V(X(.85f), 0, 6.5f), yb, () => { k.RBox("orwood", V(0, .085f, 0), V(8.8f, .17f, 1.68f), .008f); B("dark", -4.4f, 4.4f, .145f, .172f, -.846f, -.82f, .003f); k.ColB(-4.4f, 4.4f, 0, .17f, -.84f, .84f); });
            for (int i = 0; i < 2; i++) { float bz = i == 0 ? 4.42f : 8.58f; Chalkboard(V(X(0), 1.68f, bz), yb, 4.0f, exam ? -1 : i == 0 ? 1 : 0); if (exam && i == (S > 0 ? 0 : 1)) At(V(X(0), 1.68f, bz), yb, () => H_Pic(V(0, 0, -.0232f), 3.94f, 1.19f, 2, 386, 510, 574)); }
            RollScreen(V(X(.14f), H - .10f, 6.5f), yb, 3.4f, exam ? 0 : 1.35f); H_Console(V(X(1.25f), .17f, 10.05f), yb, !exam); H_Speaker(V(X(0), 2.75f, 1.75f), yb); H_Speaker(V(X(0), 2.75f, 11.3f), yb); Clock(V(X(0), 2.72f, 6.5f), yb, exam ? 11.13f : 4.5f); Projector(V(X(6.2f), H, 6.5f), yb, .5f); foreach (float d in new[] { 5.0f, 10.2f, 15.6f }) foreach (float z in new[] { 3.4f, 9.6f }) H_CeilSpk(V(X(d), H, z)); AcStand(V(X(.02f), 0, Z - .55f), yb); Sock(V(X(.001f), .32f, 11.6f), yb);
            // ── 책상 줄
            (float z, int n)[] blk = { (2.95f, 5), (7.25f, 5), (11.21f, 4) }; int rows = 15, keep = exam ? 15 : 5; for (int i = 0; i < rows; i++) for (int b = 0; b < 3; b++)
            {
                if (i >= keep && b < 2) continue; if (!exam && b == 2 && i > 12) continue; float d = 4.70f + i * .95f; int dn = exam ? new[] { 21, 10, 31, 5 }[(i * 3 + b) % 4] : (i + b) % 3 == 0 ? 2 : 0; if (blk[b].n == 4) dn &= 15; H_Unit(V(X(d), 0, blk[b].z), yf, blk[b].n, dn, seat, top);
                if (!exam) { if (b == 2 && i >= keep && i % 3 != 1) H_Unit(V(X(d - .38f), 1.486f, blk[b].z), yf, blk[b].n, 0, seat, top, 180); continue; }
                // 201: 한 자리씩 띄워 놓인 시험지·답안지·펜
                At(V(X(d), .7428f, blk[b].z), yf, () => { for (int q = (i + b) % 2; q < blk[b].n; q += 2) { if (Ch(.10f)) continue; float x = -blk[b].n * .32f + (q + .5f) * .64f; bool wr = Ch(.6f); int px = wr ? 128 : 0; H_Top(V(x - .07f + Rf(-.02f, .02f), 0, -.185f + Rf(-.02f, .02f)), Rf(-7, 7), .21f, .295f, px, 736, px + 128, 916); if (Ch(.85f)) H_Top(V(x + .15f, .0004f, -.17f + Rf(-.03f, .03f)), Rf(-10, 10), .105f, .20f, 768, 736, 864, 916); if (Ch(.8f)) { int c = Ri(2); I("H_pen_" + c, V(x + Rf(-.05f, .12f), .006f, -.12f + Rf(-.08f, .05f)), Rf(20, 160), () => k.Cyl2(c == 0 ? "dark" : "blue", V(-.07f, 0, 0), Vector3.right, .0042f, .14f, 6), 0, 0, false); } if (Ch(.12f)) Bottle(V(x + .26f, 0, -.30f)); else if (Ch(.10f)) H_Tumbler(V(x + .26f, 0, -.30f), "teal"); if (Ch(.10f)) I("H_eraser", V(x + .10f, 0, -.30f), Rf(0, 360), () => { k.Box("white", -.022f, .022f, 0, .012f, -.011f, .011f, "110111"); k.Box("blue", -.012f, .023f, -.0002f, .0125f, -.0115f, .0115f, "110111"); }, 0, 0, false); } });
            }
            // ── 복도 쪽 벽: 게시판, 옷걸이, 선풍기
            H_CoatRail(V(X(6.2f), 1.75f, TK), 180, 2.2f); H_Coat(V(X(5.55f), 1.74f, TK + .05f), 180, exam ? "navy" : "khaki"); if (exam) { H_Coat(V(X(6.2f), 1.74f, TK + .05f), 180, "clothK"); H_Coat(V(X(6.95f), 1.74f, TK + .05f), 180, "maroon"); } Board(V(X(10.3f), 1.65f, TK), 180, 3.0f, 1.2f, exam); H_Sign(V(X(8.1f), 1.85f, TK), 180, 0, .7f); for (int i = 0; i < 2; i++) Poster(V(X(12.6f + i * .66f), 1.65f, TK + .001f), 180, exam ? 7 - i * 5 : 1 + i, .45f, .90f, Rf(-2, 2)); WallFan(V(X(8.1f), 2.45f, TK), 180); WallFan(V(X(14.6f), 2.45f, TK), 180); Extinguisher(V(X(4.45f), 0, TK + .18f)); Extinguisher(V(X(16.4f), 0, TK + .18f)); Bin(V(X(16.0f), 0, TK + .22f), 1);

            if (exam)
            {
                // 걷은 가방: 창가 앞쪽. 감독관 자리: 남은 시험지, 봉투
                string[] bm = { "navy", "maroon", "H_felt", "dark", "khaki", "H_must", "navy", "dgrey" }; for (int i = 0; i < 12; i++) { float d = 2.05f + i % 6 * .37f, z = Z - .50f - i / 6 * .42f; H_Bag(V(X(d + Rf(-.04f, .04f)), 0, z), 180 + Rf(-22, 22), bm[(i * 3) % 8], i == 4 ? 74 : 0); }
                At(V(X(1.25f), 1.15f, 10.05f), yb, () => { H_PaperPile(V(-.0f, 0, .24f), 4, 14); }); At(V(X(1.1f), .17f, 2.75f), yb, () => { ODesk(V(0, 0, .35f), 180, 1.2f, "oakl"); H_PaperPile(V(-.30f, .72f, .62f), 8, 18); H_PaperPile(V(-.02f, .72f, .64f), -6, 8); H_Top(V(.28f, .72f, .60f), 180, .21f, .295f, 0, 736, 128, 916); k.RBox("card", V(.02f, .735f, .88f), V(.36f, .03f, .26f), .006f); OChair(V(.05f, 0, 1.45f - .25f), 8, "clothK"); Cup(V(.46f, .72f, .72f)); });
                for (int i = 0; i < 16; i++) H_Top(V(X(Rf(4.5f, 17)), .0005f + i * .0003f, i % 2 == 0 ? 5.25f + Rf(-.4f, .4f) : i % 4 == 1 ? 9.35f + Rf(-.3f, .3f) : .85f + Rf(-.4f, .4f)), Rf(0, 360), .21f, .295f, i % 3 == 0 ? 128 : 0, 736, i % 3 == 0 ? 256 : 128, 916);
                // 뒤: 낮은 장, 여분 의자, 청소함
                CleanLocker(V(X(19.75f), 0, TK), 180); Hide("청소도구함", V(X(19.75f), 0, TK + .29f), 0, V(X(19.75f), 0, TK + 1.2f), 1.8f); for (int i = 0; i < 3; i++) ChairStack(V(X(20.2f), 0, 3.0f + i * .55f), 90 + 180, 4 + i % 2); FoldTable(V(X(20.0f), 0, 6.4f), 90, 1.8f, .6f, "oakl"); H_Crate(V(X(20.0f), .729f, 6.0f), 85, "grey", 1); Carton(V(X(20.0f), .729f, 6.8f), 94, .44f, .28f, .34f, true); H_Parcel(V(X(20.0f), 0, 6.5f), 95, 3); Lectern(V(X(20.1f), 0, 9.4f), 90, "walnut"); ChairStack(V(X(20.2f), 0, 11.2f), 270, 5); Plant(V(X(20.25f), 0, 12.3f)); At(V(X(17.9f - 1.05f - .9f), 1.5f, TK), 180, () => H_Pic(V(0, 0, -.003f), .42f, .16f, 512, 916, 768, 1012));
                Battery(V(X(1.1f + .25f), .905f, 2.75f + .45f)); Mess(V(X(19.3f), .001f, 8), .5f, 3.5f, 5);
            }
            else
            {
                // 빈 바닥: 이삿짐 더미, 수레, 뽁뽁이
                H_BoxStack(V(X(10.6f), 0, 7.9f), 90, 4, 2, 4); H_BoxStack(V(X(13.3f), 0, 7.6f), 92, 3, 2, 3, .4f); H_BoxStack(V(X(16.6f), 0, 8.1f), 88, 3, 2, 4); H_BoxStack(V(X(20.2f), 0, 5.2f), 90, 5, 1, 4); H_BoxStack(V(X(11.9f), 0, 3.6f), 4, 3, 1, 2, .5f); H_Cart(V(X(9.2f), 0, 5.1f), S * 70 + 180, "blue"); for (int i = 0; i < 3; i++) Carton(V(X(9.2f), .204f + i * .342f, 5.1f), S * 70 + i * 5, .54f, .34f, .42f, i == 2); H_Cart(V(X(14.7f), 0, 4.9f), 24, "green"); H_Dolly(V(X(18.9f), 0, TK + .02f), 180);
                for (int i = 0; i < 3; i++) for (int q = 0; q < 4 - i; q++) H_Crate(V(X(15.9f + i * .02f), q * .302f, 2.55f + i * .46f), 90 + Rf(-3, 3), i == 1 ? "grey" : "blue", q == 3 - i ? i : 0);
                H_Bub(V(X(13.6f), 0, 2.2f)); H_Bub(V(X(13.1f), 0, 2.35f));
                // 떼어 낸 물건: 화이트보드, 스크린, 교수 의자, 싸맨 교탁
                At(V(X(20.78f), .0f, 9.2f), yf, () => { At(V(0, .62f, 0), 0, () => Whiteboard(V(0, .02f, -.02f), 0, 2.4f, 1.2f), 0); }); I("H_wraplec", V(X(19.9f), 0, 2.4f), S * 60, () => { k.RBox("cardW", V(0, .55f, 0), V(.80f, 1.08f, .58f), .03f); foreach (float y in new[] { .18f, .50f, .84f }) B("yellow", -.404f, .404f, y - .02f, y + .02f, -.294f, .294f, .012f); k.ColB(-.4f, .4f, 0, 1.08f, -.3f, .3f); }); for (int i = 0; i < 4; i++) OChair(V(X(18.6f + i % 2 * .7f), 0, 10.2f + i / 2 * .75f), i * 70, "clothK"); ChairStack(V(X(17.3f), 0, 11.4f), yb, 5); ChairStack(V(X(17.3f), 0, 12.0f), yb, 4);
                H_RollCage(V(X(18.3f), 0, Z - .30f), 0, true); Hide("이삿짐 수레장", V(X(18.3f), 0, Z - .72f), 180, V(X(18.3f), 0, Z - 1.9f), 1.85f); H_Done(V(X(16.6f - .62f * S * 0), 1.0f, 7.0f), 0, .4f, -3);
                for (int i = 0; i < 6; i++) FloorStain(V(X(9.5f + i * 1.5f), .0005f, i % 2 == 0 ? 2.6f : 6.2f), 90 + Rf(-8, 8), 1.6f, 1.2f, 3); Ladder(V(X(8.1f), 0, 8.8f), 20); Mess(V(X(13), .001f, 5.6f), 4.5f, .7f, 14); Recycle(V(X(13.9f), 0, TK), 180); FoldTable(V(X(17.6f), 0, 4.6f), 78, 1.8f, .6f, "plyW"); At(V(X(17.6f), .729f, 4.6f), 78, () => { H_Toolbox(V(-.55f, 0, 0), 10, true); H_PaperPile(V(0, 0, 0), 14, 8); H_Reel(V(.5f, 0, .05f), 30); }); Battery(V(X(17.6f) + .05f, .80f, 4.45f)); Banner(V(X(3.4f), 0, 12.0f), yb + 30, 3);
            }
            for (int i = 0; i < 3; i++) { CeilStain(V(Rf(4, W - 3), H, Rf(2, D - 2)), Rf(1.2f, 2f)); FloorStain(V(Rf(4, W - 3), .0005f, Rf(.6f, 1.2f)), Rf(0, 360), 1.2f, 1.0f, 2); } CeilHole(V(X(exam ? 13.5f : 9.0f), H, exam ? 9.3f : 5.1f), exam ? 2 : 0); WallStain(V(X(0) + S * .001f, 2.3f, 12.2f), yb, 1.2f, 1.6f, 0);
        }
    }
}
