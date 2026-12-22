using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 406 컴퓨터실: 왼쪽 벽이 앞(칠판·전자교탁), 책상 네 줄에 일곱 자리씩, 접이식 칸막이 너머는 서버장과 거둬들인 컴퓨터
//   이야기: 전산팀이 뒷줄부터 컴퓨터를 떼어 가는 중. 서버 한 대만 아직 켜져 있다
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_computer(Room r) => new() { wall = "wallP", lo = "dadoB", dado = .95f, rail = "lgrey", floor = "vinylB", ceil = "ctile", win = NightOf(r) };
        // 컴퓨터 책상 n 자리 (한 자리 .75, 깊이 .66). 가운데가 원점, 앉는 쪽 -z. 뒤쪽에 전선함과 낮은 가림판
        static void D_PcDesk(Vector3 p, float yaw, int n) => I("d_pcdesk_" + n, p, yaw, () =>
        {
            float w = n * .375f; B("plyW", -w, w, .694f, .72f, -.33f, .30f, .005f); k.Box("dgrey", -w, w, .697f, .717f, -.3312f, -.3306f, "000010"); B("lgrey", -w, w, .62f, .80f, .30f, .36f, .004f); k.Box("dark", -w + .03f, w - .03f, .8002f, .8006f, .322f, .338f, "000100"); B("lgrey", -w + .03f, w - .03f, .26f, .62f, .315f, .330f, .002f);
            for (int i = 0; i <= n; i += 1) { float x = -w + i * .75f; if (i > 0 && i < n && i % 2 == 1) continue; x = Mathf.Clamp(x, -w + .016f, w - .016f); B("lgrey", x - .014f, x + .014f, .03f, .694f, -.27f, .315f, .003f); B("dgrey", x - .020f, x + .020f, 0, .03f, -.30f, .36f, .003f); k.ColB(x - .02f, x + .02f, 0, .7f, -.3f, .36f); }
            for (int i = 0; i < n; i++) { float x = -w + (i + .5f) * .75f; k.Cyl("dark", V(x + .05f, .7205f, .255f), .028f, .003f, 10); k.Box("white", x - .30f, x - .19f, .735f, .785f, .2994f, .2998f, "000010"); foreach (int s in new[] { -1, 1 }) k.Box("off", x - .245f + s * .025f - .010f, x - .245f + s * .025f + .010f, .75f, .77f, .2990f, .2993f, "000010"); }
            k.ColB(-w, w, .66f, .72f, -.33f, .36f); k.ColB(-w, w, .26f, .80f, .30f, .36f);
        });
        // 자리 하나에 놓인 컴퓨터. 원점 = 책상 가운데 바닥. v: 0 온전 1 자판을 밀어 둠 2 떼어 간 자리 3 묶어 둔 자리 4 헤드셋 5 화면만 남음
        static void D_PcKit(Vector3 p, float yaw, int v) => I("d_pckit_" + v, p, yaw, () =>
        {
            float y = .7205f; void Hanger() { foreach (int s in new[] { -1, 1 }) B("dgrey", .23f + s * .112f - .004f, .23f + s * .112f + .004f, .19f, .694f, -.16f, .16f, .002f); B("dgrey", .118f, .342f, .186f, .194f, -.16f, .16f, .002f); }
            void Pc(Vector3 q, float a, float pitch = 0) => At(q, a, () => { B("dark", -.09f, .09f, 0, .40f, -.20f, .20f, .005f); k.Box("dgrey", -.082f, .082f, .008f, .392f, -.2035f, -.2005f, "111110"); k.Box("steel", -.07f, .07f, .33f, .355f, -.2042f, -.2038f, "000010"); k.Cyl2("steel", V(0, .28f, -.203f), Vector3.back, .011f, .004f, 8); for (int i = 0; i < 4; i++) k.Box("off", -.055f, .055f, .05f + i * .022f, .06f + i * .022f, -.2042f, -.2038f, "000010"); D_Im("asset", V(.035f, .20f, -.2046f), Vector3.right, Vector3.up, .06f, .042f); }, pitch);
            Hanger(); if (v is 0 or 1 or 4) Pc(V(.23f, .194f, .0f), 0);
            if (v is 0 or 1 or 4 or 5) { Monitor(V(-.06f, y, .10f), v == 1 ? 9 : v == 4 ? -6 : v == 5 ? 24 : 2); if (v != 5) { k.Tube("rubber", .004f, 4, 3, V(-.04f, y + .16f, .15f), V(0, y + .05f, .22f), V(.05f, y + .003f, .255f)); } }
            if (v is 0 or 4) { Keyboard(V(-.10f, y, -.17f), 3); k.Tube("rubber", .0025f, 4, 3, V(-.06f, y + .008f, -.10f), V(.14f, y + .004f, .06f), V(.06f, y + .004f, .25f)); } if (v == 1) { At(V(-.10f, y, -.02f), -4, () => Keyboard(Vector3.zero, 0)); D_Lay("paper", V(.02f, y, -.21f), 12, .148f, .21f); }
            if (v == 4) { k.Sweep("dark", K2.Circle(.009f, 5), Enumerable.Range(0, 11).Select(i => { float a = (i / 10f) * Mathf.PI; return V(-.06f + Mathf.Cos(a) * .085f, y + .398f + Mathf.Sin(a) * .060f, .10f); }).ToList()); foreach (int s in new[] { -1, 1 }) k.RBox("lBlack", V(-.06f + s * .085f, y + .385f, .10f), V(.034f, .082f, .070f), .015f); }
            if (v is 2 or 5) { if (v == 2) { k.Box("dgrey", -.18f, .06f, y - .0003f, y + .0006f, .02f, .20f, "000100"); k.Box("plyW", -.172f, .052f, y + .0007f, y + .0009f, .028f, .192f, "000100"); } foreach (var (a, e, m) in new[] { (V(.12f, y + .012f, .02f), V(.17f, y + .007f, -.10f), "rubber"), (V(-.10f, y + .014f, .12f), V(-.21f, y + .007f, -.02f), "blue"), (V(.05f, y + .010f, .10f), V(-.03f, y + .007f, -.06f), "rubber") }) { k.Tube(m, .0035f, 5, 4, V(.05f, y + .004f, .255f), a, e); k.RBox("dark", e + V(0, .002f, -.015f), V(.032f, .014f, .038f), .004f); } }
            if (v == 3) { k.RBox("dark", V(-.08f, y + .034f, .04f), V(.54f, .030f, .33f), .008f); B("dark", -.20f, .04f, y, y + .02f, -.04f, .14f, .004f); k.RBox("dark", V(-.08f, y + .058f, .04f), V(.22f, .018f, .16f), .006f); Keyboard(V(-.10f, y + .068f, .02f), 6); foreach (float x in new[] { -.22f, .10f }) k.Box("cream", x - .012f, x + .012f, y + .012f, y + .080f, -.128f, .208f, "110011"); D_Im("retn", V(-.24f, y + .0495f, -.08f), Vector3.right, Vector3.forward, .12f, .0825f); Pc(V(.28f, y, .05f), 7); k.At(V(.28f, y + .4008f, .05f), Quaternion.Euler(0, 7, 0), () => D_Im("retn", Vector3.zero, Vector3.right, Vector3.forward, .12f, .0825f)); }
            if (v is 0 or 1 or 4) k.Box("ledG", .29f, .293f, .476f, .479f, -.2046f, -.2043f, "000000");
        }, 0, 0, false);
        // 전자교탁 (앞 = 학생 쪽 -z)
        static void D_EDesk(Vector3 p, float yaw) => I("d_edesk", p, yaw, () =>
        {
            float w = .62f; B("lgrey", -w, w, .06f, .86f, -.34f, -.31f); foreach (int s in new[] { -1, 1 }) B("lgrey", s * w - (s > 0 ? .025f : 0), s * w + (s > 0 ? 0 : .025f), .02f, .94f, -.34f, .30f); B("dgrey", -w - .004f, w + .004f, 0, .05f, -.345f, .30f); B("walnut", -w + .10f, w - .10f, .20f, .74f, -.348f, -.338f, .003f); k.Box("steel", -w, w, .80f, .815f, -.3412f, -.3404f, "000010");
            B("walnut", -w - .02f, w + .02f, .94f, .965f, -.36f, -.10f); B("walnut", -w - .02f, -w + .10f, .94f, .965f, -.10f, .32f); B("walnut", .12f, w + .02f, .94f, .965f, -.10f, .32f); At(V(-.20f, .905f, .10f), 180, () => { B("dark", -.32f, .32f, -.02f, .02f, -.21f, .20f, .004f); k.Box("off", -.28f, .28f, .0203f, .0206f, -.165f, .165f, "000100"); }, 14);
            k.Box("gi", -w + .1f, .12f, .86f, .861f, -.1f, .30f, "000100"); B("lgrey", -w + .03f, w - .03f, .10f, .12f, -.30f, .26f, .002f); B("lgrey", .14f, .16f, .12f, .94f, -.30f, .26f, .002f); for (int i = 0; i < 3; i++) { B("dark", .18f, w - .04f, .15f + i * .19f, .30f + i * .19f, -.24f, .25f, .004f); for (int j = 0; j < 5; j++) k.Cyl2("steel", V(.23f + j * .05f, .20f + i * .19f, .25f), Vector3.forward, .010f, .008f, 6); } B("walnut", -w + .03f, .13f, .12f, .86f, .255f, .272f, .003f); B("steel", -.02f, .0f, .48f, .60f, .272f, .292f, .003f);
            Keyboard(V(.32f, .966f, .12f), 180); k.Cyl("dark", V(.50f, .965f, -.18f), .045f, .018f, 10); k.Tube("dark", .005f, 5, 4, V(.50f, .98f, -.18f), V(.49f, 1.14f, -.17f), V(.42f, 1.27f, -.06f)); k.Cyl2("dark", V(.42f, 1.27f, -.06f), V(-.4f, .5f, .6f), .011f, .05f, 7); k.ColB(-w, w, 0, .97f, -.35f, .32f);
        });
        // 접이식 칸막이 한 주름 (z 방향 길이 .26, 높이 h). 원점 = 바닥, 주름 시작
        static void D_Fold(Vector3 p, float yaw, float h, int n) => I($"d_fold_{n}_{F1(h)}", p, yaw, () =>
        {
            float L = .26f, a = .17f; for (int i = 0; i < n; i++) { var p0 = V(-a, 0, i * L); var p1 = V(a, 0, (i + .5f) * L); var p2 = V(-a, 0, (i + 1) * L); foreach (var (q, e) in new[] { (p0, p1), (p1, p2) }) k.At((q + e) / 2, Quaternion.LookRotation((e - q).normalized, Vector3.up), () => { float l = (e - q).magnitude / 2; k.Box("D_fold", -.008f, .008f, .04f, h - .01f, -l + .010f, l - .010f, "110000"); k.Box("D_fold", -.010f, .010f, .02f, .10f, -l + .010f, l - .010f, "110100"); k.Box("D_fold", -.010f, .010f, h - .07f, h - .005f, -l + .010f, l - .010f, "111100"); }); foreach (var q in new[] { p1, p2 }) { k.Box("lgrey", q.x - .011f, q.x + .011f, .02f, h, q.z - .011f, q.z + .011f, "110111"); k.Cyl("dark", V(q.x, h, q.z), .006f, .045f, 5); } } k.ColB(-a - .01f, a + .01f, 0, h, 0, n * L);
        });
        // 빈 서버장 (숨는 곳). 폭 .80 깊이 .90, 안이 비고 앞은 살창문. 뒷면 가운데가 원점
        static void D_HollowRack(Vector3 p, float yaw) => I("d_hollowrack", p, yaw, () =>
        {
            float w = .40f, d = .90f, h = 2.02f; foreach (int s in new[] { -1, 1 }) { B("dark", s * w - (s > 0 ? .012f : 0), s * w + (s > 0 ? 0 : .012f), .04f, h, -d + .03f, 0, .003f); foreach (float z in new[] { -.10f, -d + .10f }) { B("steel", s * (w - .035f) - .016f, s * (w - .035f) + .016f, .06f, h - .04f, z - .012f, z + .012f, .002f); for (int i = 0; i < 16; i++) k.Box("gi", s * (w - .035f) - .005f, s * (w - .035f) + .005f, .16f + i * .11f, .17f + i * .11f, z - .0126f, z - .0122f, "000010"); } k.Col(V(s * (w - .006f), h / 2, -d / 2), V(.02f, h, d)); }
            B("dark", -w, w, h - .02f, h, -d + .03f, 0, .003f); B("dark", -w, w, .02f, .045f, -d + .03f, 0, .003f); k.Box("dgrey", -w + .01f, w - .01f, .045f, h - .02f, -.014f, -.010f, "000011"); for (int i = 0; i < 3; i++) k.Tube(i == 1 ? "blue" : "rubber", .006f, 5, 4, V(.26f + i * .03f, h - .02f, -.06f), V(.30f, 1.3f, -.05f - i * .012f), V(.24f + i * .04f, .72f + i * .1f, -.07f));
            foreach (int s in new[] { -1, 1 }) B("dgrey", s * (w - .022f) - .020f, s * (w - .022f) + .020f, .05f, h - .02f, -d, -d + .024f, .004f); foreach (float y in new[] { .05f, 1.0f, h - .09f }) B("dgrey", -w + .04f, w - .04f, y, y + .06f, -d, -d + .024f, .003f); for (int i = 0; i < 44; i++) { float y = .135f + i * .0405f; if (y > .97f && y < 1.07f || y > h - .11f) continue; k.At(V(0, y, -d + .012f), Quaternion.Euler(-28, 0, 0), () => k.Box("dgrey", -w + .04f, w - .04f, -.0016f, .0016f, -.014f, .014f, "001111")); }
            B("steel", w - .030f, w - .012f, 1.05f, 1.20f, -d - .018f, -d, .004f); k.Col(V(0, h / 2, -.01f), V(2 * w, h, .03f)); k.Col(V(0, h / 2, -d + .012f), V(2 * w, h, .03f));
        });
        // 사다리꼴 전선 길(케이블 트레이) 1 m. x 방향
        static void D_Tray(Vector3 p, float yaw) => I("d_ctray", p, yaw, () => { foreach (int s in new[] { -1, 1 }) k.Box("steel", -.5f, .5f, 0, .06f, s * .14f - .004f, s * .14f + .004f); for (int i = 0; i < 4; i++) k.Box("steel", -.385f + i * .25f, -.365f + i * .25f, .006f, .018f, -.137f, .137f, "111100"); foreach (int s in new[] { -1, 1 }) k.Box("steel", s * .4f - .004f, s * .4f + .004f, .06f, .36f, s * .14f - .004f, s * .14f + .004f, "110011"); for (int i = 0; i < 4; i++) k.Cyl2(i == 2 ? "blue" : "rubber", V(-.5f, .030f, -.075f + i * .045f), Vector3.right, .013f + i % 2 * .005f, 1, 6); }, 0, 0, false);
        // 손수레 (판 수레). 손잡이가 +z 쪽
        static void D_Platform(Vector3 p, float yaw) => I("d_platform", p, yaw, () => { B("blue", -.30f, .30f, .145f, .175f, -.46f, .46f, .010f); B("dgrey", -.28f, .28f, .12f, .145f, -.43f, .43f, .003f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Cyl2("rubber", V(a * .22f - .016f, .055f, b * .36f), Vector3.right, .055f, .032f, 10); B("steel", a * .22f - .026f, a * .22f + .026f, .105f, .125f, b * .36f - .04f, b * .36f + .04f, .002f); } k.Tube("chrome", .014f, 6, 3, V(-.25f, .16f, .44f), V(-.25f, .80f, .50f), V(-.18f, .88f, .51f), V(.18f, .88f, .51f), V(.25f, .80f, .50f), V(.25f, .16f, .44f)); k.ColB(-.3f, .3f, 0, .2f, -.46f, .46f); k.ColB(-.26f, .26f, .2f, .9f, .43f, .53f); });
        // 화면을 눕혀 쌓은 무더기 n 장
        static void D_MonPile(Vector3 p, float yaw, int n) => I("d_monpile_" + n, p, yaw, () => { for (int i = 0; i < n; i++) At(V((i * 5 % 3 - 1) * .008f, i * .036f, (i * 3 % 4 - 1.5f) * .006f), (i * 37 % 9) - 4, () => { k.RBox("dark", V(0, .012f, 0), V(.54f, .024f, .33f), .006f); if (i < n - 1) B("cream", -.20f, .20f, .024f, .036f, -.11f, .11f, .002f); else { k.RBox("dgrey", V(0, .030f, 0), V(.20f, .016f, .16f), .005f); D_Im("retn", V(-.17f, .0252f, -.09f), Vector3.right, Vector3.forward, .12f, .0825f); } }); }, 0, 0, false);

        // 실습실 의자 (팔걸이 없음, 앞 -z). 삼각형을 아낀 모양
        static void D_LChair(Vector3 p, float yaw, string m = "clothB", float roll = 0) => I("d_lchair_" + m, p, yaw, () =>
        {
            for (int i = 0; i < 5; i++) { float a = (i * 72 + 12) * Mathf.Deg2Rad; var d = V(Mathf.Sin(a), 0, Mathf.Cos(a)); var s = V(d.z, 0, -d.x); k.Tube("dark", .017f, 5, 1, V(0, .115f, 0), d * .265f + V(0, .070f, 0)); foreach (int e in new[] { -1, 1 }) k.Tube("rubber", .027f, 8, 1, d * .268f + V(0, .027f, 0) + s * (e * .009f), d * .268f + V(0, .027f, 0) + s * (e * .024f)); }
            k.Tube("dark", .032f, 8, 1, V(0, .085f, 0), V(0, .235f, 0)); k.Tube("chrome", .015f, 7, 1, V(0, .235f, 0), V(0, .40f, 0)); k.Box("dark", -.10f, .10f, .385f, .412f, -.12f, .13f); k.Tube("dark", .007f, 5, 1, V(.08f, .395f, -.03f), V(.27f, .385f, -.03f)); k.RBox("dark", V(0, .420f, -.01f), V(.44f, .022f, .43f), .006f); k.RBox(m, V(0, .455f, -.01f), V(.46f, .060f, .45f), .026f);
            k.Tube("dark", .013f, 6, 3, V(0, .40f, .10f), V(0, .42f, .25f), V(0, .52f, .275f), V(0, .76f, .262f)); At(V(0, .79f, .235f), 0, () => { k.RBox(m, Vector3.zero, V(.41f, .36f, .050f), .022f); k.RBox("dark", V(0, 0, .030f), V(.37f, .31f, .018f), .006f); }, 7); k.Col(V(0, .48f, .03f), V(.46f, .96f, .50f));
        }, 0, roll);
        static void Mats_D5() { K2.Mt("D_fold", "leather", .6f, 186, 178, 158, .9f, 0, .35f); }
        static void Kind_computer(Room r)
        {
            float W = r.W, D = r.D, H = 2.75f, F = TK, R = W - TK, BB = D - TK; float[] xs = { 4.35f, 5.95f, 7.55f, 9.15f };
            // 앞벽(왼쪽): 칠판, 말려 내려온 스크린, 전자교탁
            Whiteboard(V(F, 1.50f, 4.75f), 270, 3.6f, 1.2f); D_Wall("code", V(F + .0195f, 1.53f, 4.15f), 270, 2.3f, .86f, 0, "D_ink"); RollScreen(V(F + .05f, H - .10f, 6.35f), 270, 2.2f, 1.02f); Projector(V(3.35f, H, 6.35f), 90, .30f); D_EDesk(V(2.35f, 0, 7.15f), 270); D_LChair(V(1.45f, 0, 7.45f), 235); Clock(V(F, 2.36f, 3.0f), 270, 3.35f); WallFan(V(F, 2.15f, 2.15f), 270); D_Wall("nofood", V(F, 1.55f, 2.15f), 270, .42f, .375f); AcStand(V(F + .02f, 0, 8.45f), 270);
            foreach (float z in new[] { 2.62f, 7.72f }) At(V(F, 2.28f, z), 270, () => I("d_wallspk", Vector3.zero, 0, () => { B("dark", -.09f, .09f, -.15f, .15f, -.20f, -.03f, .008f); B("dgrey", -.03f, .03f, -.03f, .03f, -.04f, 0, .002f); k.Cyl2("gi", V(0, -.05f, -.201f), Vector3.back, .062f, .002f, 12); k.Cyl2("gi", V(0, .08f, -.201f), Vector3.back, .026f, .002f, 10); }, 8, 0, false)); Bin(V(.36f, 0, 1.55f), 0);
            // 책상 네 줄 (복도 쪽 넷, 창 쪽 셋). 뒷줄일수록 많이 떼어 갔다
            int[][] kit = { new[] { 0, 1, 0, 4, 0, 1, 0 }, new[] { 1, 0, 2, 0, 4, 0, 1 }, new[] { 0, 5, 3, 2, 1, 2, 0 }, new[] { 2, 3, 2, 2, 3, 2, 5 } }; int[][] ch = { new[] { 1, 1, 2, 1, 1, 3, 1 }, new[] { 1, 1, 0, 2, 1, 1, 1 }, new[] { 3, 1, 1, 0, 2, 0, 1 }, new[] { 0, 1, 2, 0, 0, 1, 0 } };
            for (int i = 0; i < 4; i++)
            {
                D_PcDesk(V(xs[i], 0, 3.12f), 270, 4); D_PcDesk(V(xs[i], 0, 6.905f), 270, 3); for (int j = 0; j < 7; j++) { float z = j < 4 ? 1.62f + (j + .5f) * .75f : 5.78f + (j - 3.5f) * .75f; D_PcKit(V(xs[i], 0, z), 270, kit[i][j]); int c = ch[i][j]; if (c > 0) D_LChair(V(xs[i] + (c == 1 ? .50f : c == 2 ? .66f : .60f), 0, z + (c == 3 ? .10f : Rf(-.05f, .05f))), c == 1 ? 90 + Rf(-6, 6) : c == 2 ? 55 : 128, "clothB"); }
                At(V(xs[i] - .33f, 0, 0), 0, () => I("d_raceway", Vector3.zero, 0, () => { k.RBox("lgrey", V(0, .006f, 3.86f), V(.085f, .018f, 7.4f), .006f); k.Box("lgrey", -.03f, .03f, .015f, .36f, .10f, .125f, "110111"); }, 0, 0, false));
            }
            // 벽 전선 몰딩
            B("white", 2.95f, 13.45f, .36f, .42f, F, F + .028f, .004f); foreach (float x in new[] { 4.9f, 6.5f, 8.1f, 12.9f }) Sock(V(x, .52f, F + .001f), 180);
            Board(V(7.2f, 1.55f, F), 180, 2.4f, 1.1f); D_Poster("seats", V(4.15f, 1.55f, F), 180, .72f, .52f, "steel"); Poster(V(5.25f, 1.55f, F), 180, 3, .50f, .72f); D_Wall("nofood", V(9.15f, 1.60f, F), 180, .42f, .375f); Extinguisher(V(3.15f, 0, F + .13f), 180); Sheet(V(6.4f, .001f, .9f), 30);
            // 접이식 칸막이: 창 쪽으로 밀어 두고 반쯤 나왔다
            float px = 11.0f; B("steel", px - .05f, px + .05f, H - .07f, H, F, BB, .004f); k.Box("gi", px - .012f, px + .012f, H - .0706f, H - .0702f, F, BB, "001000"); D_Fold(V(px, 0, 8.60f), 180, H - .115f, 9); k.Box("steel", px - .02f, px + .02f, 0, .004f, F, BB, "111100"); At(V(px + .17f, 0, 6.245f), 0, () => { B("dgrey", -.022f, .022f, .02f, H - .07f, -.020f, .016f, .004f); B("chrome", -.05f, .05f, .95f, 1.13f, -.036f, -.018f, .006f); }); B("steel", px - .03f, px + .03f, 0, H - .07f, F, F + .05f, .004f);
            // 오른쪽 벽: 서버장 둘, 빈 서버장, 전선 길
            D_Rack(V(R - .03f, 0, 8.30f), 90, 16); D_Rack(V(R - .03f, 0, 7.68f), 90, 3); D_HollowRack(V(R - .01f, 0, 6.90f), 90); Hide("빈 서버장", V(R - .46f, 0, 6.90f), 270, V(R - 1.65f, 0, 6.80f), 1.9f); for (int i = 0; i < 8; i++) D_Tray(V(R - .36f, 2.33f, .62f + i * 1.0f), 90);
            foreach (var (z, n) in new[] { (8.30f, 4), (7.68f, 3) }) for (int i = 0; i < n; i++) k.Tube(i == 1 ? "blue" : "rubber", .010f, 5, 3, V(R - .42f + i * .05f, 2.36f, z - .06f + i * .03f), V(R - .40f + i * .04f, 2.14f, z - .04f + i * .02f), V(R - .38f + i * .03f, 1.91f, z)); Lit(V(R - 1.05f, 1.2f, 8.1f), C(.20f, 1f, .45f), .13f, 3.0f);
            // 복사기와 프린터대
            At(V(R - .34f, 0, 2.45f), 90, () => { FoldTable(Vector3.zero, 0, 1.5f, .6f, "plyW"); Printer(V(-.42f, .73f, .20f), 4); Printer(V(.10f, .73f, .20f), -3); for (int i = 0; i < 3; i++) At(V(.52f, .73f + i * .052f, .04f), i * 5 - 4, () => k.RBox(i == 1 ? "white" : "blue", V(0, .026f, 0), V(.215f, .050f, .30f), .003f)); for (int i = 0; i < 3; i++) Carton(V(-.48f + i * .40f, 0, .05f), i * 4 - 4, .36f, .26f, .30f, i == 2); });
            Copier(V(R, 0, 3.85f), 90); Bin(V(R - .25f, 0, 4.48f), 1); Poster(V(R, 1.62f, 2.15f), 90, 5, .42f, .60f); At(V(R, 1.52f, 3.10f), 90, () => I("d_keybox", Vector3.zero, 0, () => { B("lgrey", -.20f, .20f, -.26f, .26f, -.07f, 0, .006f); k.Box("dgrey", -.185f, .185f, -.245f, .245f, -.0708f, -.0704f, "000010"); B("lgrey", -.180f, .180f, -.24f, .24f, -.078f, -.070f, .003f); k.Cyl2("steel", V(.15f, 0, -.078f), Vector3.back, .012f, .010f, 7); k.Box("white", -.08f, .08f, .12f, .18f, -.0786f, -.0782f, "000010"); }, 0, 0, false)); D_Wall("cuesheet", V(R, 1.50f, 3.85f), 90, .23f, .33f, 1);
            D_PcDesk(V(12.05f, 0, 4.05f), 262, 2); At(V(12.05f, 0, 4.05f), 262, () => { D_PcKit(V(-.375f, 0, 0), 0, 3); D_PcKit(V(.375f, 0, 0), 0, 5); });
            // 가운데: 거둬들인 컴퓨터를 쌓은 탁자
            At(V(13.35f, 0, 5.55f), 90, () => { FoldTable(Vector3.zero, 0, 1.8f, .7f); D_MonPile(V(-.56f, .730f, .02f), 3, 6); D_MonPile(V(.04f, .730f, .03f), -5, 4); At(V(.60f, .730f, 0), 0, () => { Carton(Vector3.zero, 6, .44f, .26f, .34f, true); Keyboard(V(-.02f, .20f, .02f), 84); }); D_Lay("cuesheet", V(.30f, .7305f, -.26f), 8, .16f, .22f); k.Cyl2("blue", V(.40f, .736f, -.30f), V(1, 0, .4f), .0045f, .14f, 6); });
            At(V(13.35f, 0, 5.55f), 90, () => { for (int i = 0; i < 6; i++) Tower(V(-.62f + i * .235f, 0, .21f), i * 7 % 5 - 2); }); D_LChair(V(14.15f, 0, 6.35f), 100, "clothB");
            // 손수레와 상자, 창 앞에 줄 세운 본체
            D_Platform(V(14.75f, 0, 4.75f), 205); At(V(14.75f, .176f, 4.75f), 205, () => { D_Box(V(0, 0, -.18f), 3, .50f, .36f, .42f); D_Box(V(.02f, .36f, -.16f), -5, .46f, .32f, .38f); Carton(V(-.01f, 0, .22f), 2, .46f, .30f, .32f); });
            for (int i = 0; i < 7; i++) Tower(V(11.62f + i * .225f, 0, 8.52f), i * 11 % 7 - 3); for (int i = 0; i < 3; i++) Tower(V(11.70f + i * .24f, .421f, 8.50f), i * 5 - 5); D_Box(V(13.55f, 0, 8.28f), 8, .52f, .38f, .42f); D_Box(V(13.57f, .38f, 8.30f), -4, .46f, .34f, .38f); D_Box(V(14.15f, 0, 8.25f), -11, .46f, .34f, .38f); D_Coil(V(14.12f, .341f, 8.25f), 30); D_Coil(V(12.15f, 0, 7.75f), 100); D_Coil(V(12.5f, 0, 7.9f), 20);
            SteelCab(V(11.95f, 0, F), 180, true); SteelCab(V(12.85f, 0, F), 180); Carton(V(12.85f, 1.831f, F + .22f), 4, .44f, .26f, .34f); ChairStackD(V(10.35f, 0, 8.15f));
            // 천장: 무선 공유기, 흔적
            I("d_ap", V(7.0f, H, 4.9f), 0, () => { k.LatheA("white", Vector3.zero, 14, 50, new[] { P(0, -.034f), P(.085f, -.032f), P(.100f, -.018f), P(.100f, 0) }, 0, 358.9f); k.Box("ledG", -.004f, .004f, -.0352f, -.0345f, .04f, .048f, "001000"); }, 0, 0, false);
            for (int i = 0; i < 5; i++) D_Cable(.005f, V(xs[3] + .4f + i * .25f, .006f, 4.7f + i * .22f), V(xs[3] + .75f + i * .2f, .006f, 5.1f + i * .1f), V(xs[3] + .5f + i * .28f, .006f, 5.5f - i * .12f)); Papers(V(12.6f, 0, 3.2f), 6, 1.0f, .8f); Papers(V(3.2f, 0, 4.9f), 3, .5f, .8f); D_Crumple(V(5.2f, 0, 5.3f)); D_Crumple(V(.72f, 0, 1.72f)); Cup(V(xs[1] + .1f, .7205f, 5.72f + .18f), "cardW"); Bottle(V(8.2f, 0, 5.1f), true); CeilStain(V(8.6f, H, 7.4f), 1.4f); CeilHole(V(14.1f, H, 7.2f), 3); FloorStain(V(3.0f, .0005f, 2.4f), 40, 1.6f, 1.2f, 2); FloorStain(V(12.9f, .0005f, 7.3f), 200, 2.0f, 1.3f, 3); FloorStain(V(8.0f, .0005f, 5.2f), 90, 1.8f, 1.0f, 2); Battery(V(2.52f, .968f, 6.72f));
        }
        static void ChairStackD(Vector3 p) { for (int i = 0; i < 3; i++) D_LChair(p + V(i % 2 * .05f, 0, -i * .62f), 200 + i * 47, "clothB"); }
    }
}
