using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 102 계단강의실: 문 벽(z=0)에 칠판·교단, 창 쪽으로 갈수록 높아지는 단. 양옆 통로와 맨 뒤 마루로 한 바퀴 돌 수 있다
namespace HanulBuild
{
    public static partial class Uni
    {
        const float A_SZ = 3.75f, A_SP = 1.15f, A_SH = .32f, A_SX0 = 1.40f, A_SX1 = 9.50f;   // 첫 줄 z, 줄 간격, 한 단 높이, 책상 줄 왼쪽·오른쪽 끝
        static Style Style_step(Room r) => new() { wall = "wallP", floor = "a_turf", ceil = "conc", back = "btile", H = 4.8f, sill = 2.95f, head = 4.35f, win = NightOf(r), frame = "a_brz", fcu = false, lights = false, baseb = null };
        static string A_Wd(int x, int y) => ((x * 7 + y * 13 + x * y * 3) % 7) switch { 0 or 3 => "a_mapL", 1 or 4 or 6 => "a_mapM", _ => "a_mapD" };

        // 접이 좌석. 앞 = -z, 원점 = 바닥 기둥 자리. kind 0 접힘, 1 내려옴
        static void A_SSeat(Vector3 p, int kind, string m = "a_cOr") => I($"A_sseat_{kind}_{m}", p, 0, () =>
        {
            B("a_brz", -.035f, .035f, 0, .46f, -.02f, .05f, .006f); B("a_brz", -.09f, .09f, 0, .012f, -.06f, .09f, .003f); B("a_brz", -.20f, .20f, .40f, .435f, -.01f, .03f, .004f);
            At(V(0, .46f, .045f), 0, () => { k.RBox("a_mapM", V(0, .21f, .012f), V(.50f, .46f, .016f), .007f); k.RBox(m, V(0, .235f, -.006f), V(.42f, .32f, .030f), .013f); }, 9);
            At(V(0, .445f, -.005f), 0, () => { k.RBox("a_mapM", V(0, -.012f, -.21f), V(.47f, .016f, .42f), .007f); k.RBox(m, V(0, .012f, -.21f), V(.43f, .042f, .38f), .016f); }, kind == 0 ? 78 : 0);
            foreach (int s in new[] { -1, 1 }) B("a_brz", s * .255f - .012f, s * .255f + .012f, .40f, .50f, -.04f, .06f, .005f);
        }, 0, 0, false);

        // 7명 앉는 고정 책상. 원점 = 앞판 바닥 가운데, 앉는 쪽이 +z
        static void A_SDesk(Vector3 p, float w) => I("A_sdesk_" + F1(w), p, 0, () =>
        {
            float h = w / 2; k.RBox("a_mapL", V(0, .722f, .19f), V(w - .004f, .028f, .42f), .006f); k.Box("a_brz", -h + .01f, h - .01f, .735f, .7368f, .015f, .030f, "001111"); k.Box("a_mapM", -h, h, .10f, .708f, 0, .018f, "110011"); k.Box("a_slatB", -h, h, .40f, .406f, -.001f, 0, "000010"); B("a_mapM", -h + .02f, h - .02f, .555f, .569f, .06f, .33f, .002f);
            for (int i = 0; i < 4; i++) { float x = Mathf.Lerp(-h + .03f, h - .03f, i / 3f); B("a_brz", x - .015f, x + .015f, .02f, .708f, .03f, .30f, .004f); B("a_brz", x - .03f, x + .03f, 0, .02f, .0f, .38f, .004f); }
            foreach (float x in new[] { -h * .57f, 0f, h * .57f }) { k.RBox("dark", V(x, .7375f, .062f), V(.13f, .006f, .05f), .002f); foreach (int s in new[] { -1, 1 }) k.Box("plg", x + s * .03f - .018f, x + s * .03f + .018f, .7406f, .7409f, .046f, .078f, "000100"); }
            k.ColB(-h, h, 0, .74f, -.02f, .40f);
        });
        // 줄 끝 옆판과 줄 이름
        static void A_SEnd(Vector3 p, int s, int row) { k.RBox("a_mapD", p + V(0, .39f, .19f), V(.030f, .78f, .46f), .008f); A_Pic("step" + Mathf.Min(row, 7), p + V(s * .0155f, .58f, .19f), .15f, .094f, s < 0 ? Vector3.back : Vector3.forward); }

        // 빈백
        static void A_Bean(Vector3 p, float yaw, string m = "a_bag", float s = 1) => I($"A_bean_{m}_{F1(s)}", p, yaw, () => { k.RBox(m, V(0, .165f * s, 0), V(.80f, .38f, .68f) * s, .165f * s, 3, V(.02f, .05f, .03f), 5); foreach (int e in new[] { -1, 1 }) At(V(e * .33f * s, .285f * s, .19f * s), e * 28, () => k.RBox(m, V(0, .03f, 0), V(.15f, .11f, .065f) * s, .028f * s), -16, -e * 42); k.RBox(m, V(0, .345f * s, .0f), V(.46f, .07f, .34f) * s, .034f * s, 2); k.Col(V(0, .16f * s, 0), V(.78f, .32f, .56f) * s); });
        // 등받이 없는 둥근 의자
        static void A_Stool(Vector3 p, string m = "a_cOr", float h = .45f, float roll = 0) => I($"A_stool_{m}_{F1(h)}", p, 0, () =>
        {
            k.Lathe(m, V(0, h - .06f, 0), 18, P(.0f, 0), P(.165f, 0), P(.178f, .015f), P(.178f, .042f), P(.160f, .06f), P(0, .064f)); k.Cyl("a_brz", V(0, h - .075f, 0), .15f, .015f, 14);
            for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, 45 + i * 90, 0); k.Tube("a_brz", .0105f, 6, 1, q * V(0, h - .07f, .12f), q * V(0, .006f, .19f)); Vector3 a = q * V(0, h * .38f, .165f), b = Quaternion.Euler(0, 90, 0) * a; k.Tube("a_brz", .007f, 5, 1, a, b); } k.Col(V(0, h / 2, 0), V(.34f, h, .34f));
        }, 0, roll);
        // 마이크 대
        static void A_Mic(Vector3 p, float yaw) => I("A_mic", p, yaw, () => { k.Lathe("dark", Vector3.zero, 16, P(0, 0), P(.13f, 0), P(.13f, .012f), P(.03f, .028f), P(.014f, .05f)); k.Tube("dark", .009f, 7, 1, V(0, .03f, 0), V(0, .82f, 0)); k.Tube("steel", .006f, 6, 1, V(0, .80f, 0), V(0, 1.38f, 0)); k.Cyl("dark", V(0, .78f, 0), .016f, .06f, 8); At(V(0, 1.39f, 0), 0, () => { k.Lathe("dark", V(0, -.10f, 0), 10, P(0, 0), P(.011f, 0), P(.016f, .13f)); k.Lathe("iron", V(0, .03f, 0), 12, P(.016f, 0), P(.026f, .018f), P(.026f, .035f), P(.014f, .058f), P(0, .062f)); k.RBox("dark", V(0, -.01f, 0), V(.036f, .05f, .036f), .008f); }, 38); k.Tube("rubber", .0035f, 5, 4, V(0, 1.30f, .07f), V(.04f, .9f, .05f), V(.02f, .3f, .03f), V(.10f, .016f, .16f), V(.28f, .012f, .26f), V(.45f, .012f, .30f)); });
        // 꽃다발(말라 가는). 바닥 원점, 눕힘
        static void A_Bouquet(Vector3 p, float yaw) => I("A_bouquet", p, yaw, () => { At(V(0, .024f, -.20f), 0, () => { k.Lathe("card", Vector3.zero, 12, P(.016f, 0), P(.030f, .12f), P(.070f, .32f), P(.098f, .37f)); k.Lathe("a_leaf", V(0, .355f, 0), 12, P(.092f, 0), P(.085f, .04f), P(0, .07f)); k.Lathe("clothR", V(0, .10f, 0), 10, P(.038f, 0), P(.042f, .012f), P(.041f, .028f)); string[] m = { "a_cOr", "a_cYe", "maroon", "a_cWh", "a_cOr", "maroon", "a_cYe" }; for (int i = 0; i < 7; i++) { float a = i * 60 * Mathf.Deg2Rad, r = i == 6 ? 0 : .078f; At(V(Mathf.Cos(a) * r, .425f + (i % 2) * .022f + (i == 6 ? .02f : 0), Mathf.Sin(a) * r), i * 33, () => { k.RBox(m[i], Vector3.zero, V(.082f, .052f, .082f), .024f); k.RBox(m[i], V(0, .022f, 0), V(.052f, .038f, .052f), .016f); }, (i % 3 - 1) * 16); } for (int i = 0; i < 7; i++) At(V(0, .37f, 0), i * 51, () => A_Leaf(V(0, 0, .07f), .032f, .15f, -38 - i % 3 * 14, .5f)); }, 80); }, 0, 0, false);

        // 천장 흡음 구름판 + 조명 홈. 가운데 원점, 아래 = -y
        static void A_Cloud(Vector3 p, float w, float d, float pitch, float top) => I($"A_cloud_{F1(w)}_{F1(top)}", p, 0, () =>
        {
            float g = .075f; foreach (int s in new[] { -1, 1 }) { float a = s * g, b = s * d / 2; B("a_wallW", -w / 2, w / 2, 0, .05f, Mathf.Min(a, b), Mathf.Max(a, b), .008f); B("a_mapM", -w / 2, w / 2, -.012f, .065f, b - .012f, b + .012f, .004f); } foreach (int s in new[] { -1, 1 }) B("a_mapM", s * w / 2 - .012f, s * w / 2 + .012f, -.012f, .065f, -d / 2, d / 2, .004f);
            k.Box("dark", -w / 2, w / 2, .05f, .13f, -g - .02f, g + .02f, "111111"); k.Box("lens", -w / 2 + .06f, w / 2 - .06f, .035f, .04f, -g + .012f, g - .012f, "001000"); for (int i = 1; i < 6; i++) k.Box("plg", -w / 2 + w * i / 6f - .006f, -w / 2 + w * i / 6f + .006f, .030f, .048f, -g, g, "111011");
            for (int i = 0; i < 7; i++) foreach (int s in new[] { -1, 1 }) if (i > 0 && i < 6) k.Box("a_slatB", -w / 2 + w * i / 6f - .003f, -w / 2 + w * i / 6f + .003f, -.0006f, 0, s < 0 ? -d / 2 + .02f : g + .01f, s < 0 ? -g - .01f : d / 2 - .02f, "001000");
            foreach (int a in new[] { -1, 0, 1 }) foreach (int s in new[] { -1, 1 }) { k.Tube("steel", .003f, 4, 1, V(a * (w / 2 - .4f), .05f, s * d * .34f), V(a * (w / 2 - .4f), top, s * d * .34f)); k.Cyl("steel", V(a * (w / 2 - .4f), .05f, s * d * .34f), .012f, .02f, 6); }
        }, pitch);

        // 세로 살 벽 한 폭(살 12개)
        static void A_Slats(Vector3 p, float yaw, float h) => I("A_slats_" + F1(h), p, yaw, () => { const float w = 1.104f; k.Box("a_slatB", -w / 2, w / 2, 0, h, -.006f, 0, "000010"); for (int i = 0; i < 12; i++) { float x = -w / 2 + .046f + i * .092f; k.Box("a_slat", x - .023f, x + .023f, 0, h, -.052f, -.006f, "110110"); } B("white", -w / 2, w / 2, h, h + .035f, -.06f, 0, .004f); });
        // 흡음 천판
        static void A_Acou(Vector3 p, float yaw, string m, float w, float h) => I($"A_acou_{m}_{F1(w)}_{F1(h)}", p, yaw, () => k.RBox(m, V(0, 0, -.022f), V(w, h, .044f), .010f), 0, 0, false);

        // 교단 옆 방송 장비가 든 교사용 탁자. 원점 = 바닥 가운데, 학생 쪽 = +z, 서는 쪽 = -z. 안이 비어 웅크릴 수 있다
        static void A_Console(Vector3 p) => At(p, 0, () =>
        {
            float w = 1.74f, h = 1.24f, z0 = -.42f, z1 = .42f; B("a_mapD", -w / 2 - .02f, w / 2 + .02f, h, h + .03f, z0 - .02f, z1 + .03f, .007f);
            foreach (int s in new[] { -1, 1 }) B("a_mapM", s * w / 2 - (s > 0 ? .025f : 0), s * w / 2 + (s > 0 ? 0 : .025f), 0, h, z0, z1, .005f); B("a_mapM", .40f, .422f, 0, h, z0, z1 - .02f, .004f);
            // 학생 쪽 앞판: 사이사이 틈
            float y = .05f; foreach (float q in new[] { .30f, .20f, .20f, .214f, .12f }) { B("a_mapL", -w / 2 + .025f, w / 2 - .025f, y, y + q, z1 - .022f, z1, .004f); y += q + (q > .21f ? .09f : .022f); } B("dark", -w / 2 + .02f, w / 2 - .02f, 0, .05f, z1 - .05f, z1 - .03f);
            // 오른쪽 장비 칸
            B("dark", .425f, .84f, .06f, 1.20f, z0 + .04f, z1 - .06f, .006f); for (int i = 0; i < 6; i++) { float b = .12f + i * .17f; k.RBox(i % 2 == 0 ? "dgrey" : "plg", V(.632f, b + .07f, z0 + .034f), V(.38f, .135f, .012f), .003f); if (i % 2 == 0) { k.Box("off", .50f, .62f, b + .05f, b + .09f, z0 + .0275f, z0 + .028f, "000010"); k.Cyl2("iron", V(.75f, b + .07f, z0 + .028f), Vector3.back, .022f, .018f, 10); } else for (int j = 0; j < 8; j++) k.Box("dark", .48f + j * .038f, .50f + j * .038f, b + .04f, b + .10f, z0 + .0275f, z0 + .028f, "000010"); } k.Box("ledA", .792f, .798f, .195f, .201f, z0 + .0268f, z0 + .0278f, "110110");
            // 윗면
            float t = h + .03f; Monitor(V(-.42f, t, .18f), 0); Keyboard(V(-.42f, t, -.14f), 0); A_Pic("memo", V(.11f, t + .0016f, -.22f), .16f, .085f, Quaternion.Euler(0, 9, 0) * Vector3.right, Quaternion.Euler(0, 9, 0) * Vector3.forward);
            I("A_mixer", V(.50f, t, .04f), 0, () => { k.RBox("dgrey", V(0, .035f, 0), V(.46f, .06f, .36f), .010f); for (int i = 0; i < 8; i++) { float x = -.19f + i * .054f; k.Box("dark", x - .003f, x + .003f, .065f, .0655f, -.16f, -.03f, "000100"); k.RBox(i == 7 ? "red" : "lgrey", V(x, .071f, -.13f + (i * 5 % 4) * .025f), V(.016f, .012f, .026f), .003f); for (int j = 0; j < 3; j++) k.Cyl(new[] { "blue", "lgrey", "orange" }[j], V(x, .065f, .02f + j * .045f), .009f, .014f, 7); } }, 0, 0, false);
            foreach (float a in new[] { -30f, 18f }) At(V(a < 0 ? .16f : .09f, t + .022f, .25f), a, () => { k.Cyl2("dark", V(-.10f, 0, 0), Vector3.right, .017f, .17f, 9); k.Cyl2("iron", V(.07f, 0, 0), Vector3.right, .024f, .045f, 9); });
            k.Tube("rubber", .005f, 5, 4, V(.55f, t + .03f, .22f), V(.62f, t + .02f, .30f), V(.80f, t + .012f, .32f), V(.93f, t - .10f, .30f), V(.94f, .3f, .28f), V(.98f, .008f, .34f), V(1.3f, .006f, .60f));
            k.ColB(-w / 2, w / 2, h, h + .03f, z0, z1); k.ColB(-w / 2, w / 2, 0, h, z1 - .03f, z1); k.ColB(-w / 2, -w / 2 + .03f, 0, h, z0, z1); k.ColB(.40f, w / 2, 0, h, z0, z1);
        });

        static void Kind_step(Room r)
        {
            float W = r.W, D = r.D, H = 4.8f, L = TK, R = W - TK, zb = D - TK; int N = 6; float Zk(int i) => A_SZ + i * A_SP; float Top = N * A_SH;
            // ── 단 ──
            k.grain = 1; for (int i = 1; i <= N; i++)
            {
                float z = Zk(i), y = i * A_SH, ze = i < N ? z + A_SP + .02f : zb; int q = i; k.Slabs((a, b, c) => A_Wd(a + q * 3, b + q), V(L, y, z + .012f), Vector3.right, Vector3.forward, R - L, ze - z - .012f, 1.35f, .16f, .0014f, .10f, true, "a_slatB", .0018f);
                k.Slabs((a, b, c) => A_Wd(a + q * 5, b + q + 2), V(L, y - A_SH, z), Vector3.right, Vector3.up, R - L, A_SH - .028f, 1.8f, .146f, .0012f, .06f, true, "a_slatB", .0016f); B("a_mapD", L, R, y - .028f, y + .0008f, z - .010f, z + .016f, .005f); k.ColB(L, R, y - A_SH, y, z, zb);
                // 통로 반 계단과 끝선
                foreach (var (a, b) in new[] { (L, A_SX0 - .06f), (A_SX1 + .06f, R - .052f) }) { float yy = y - A_SH / 2; B("a_mapL", a, b, y - A_SH, yy, z - .33f, z, .006f); k.ColB(a, b, y - A_SH, yy, z - .33f, z); foreach (var (u, v) in new[] { (yy, z - .33f), (y, z) }) { k.Box("rubber", a + .04f, b - .04f, u + .0012f, u + .0035f, v + .012f, v + .052f, "111110"); k.Box("a_line", a + .05f, b - .05f, u + .0036f, u + .0040f, v + .024f, v + .038f, "000100"); } }
            }
            k.grain = 0;
            // ── 책상과 좌석 ──
            float bw = (A_SX1 - A_SX0) / 2; string[] cm = { "a_cOr", "a_cNv", "a_cNv", "a_cTe" };
            for (int i = 0; i < N; i++)
            {
                float z = Zk(i) + .06f, y = i * A_SH; for (int j = 0; j < 2; j++) A_SDesk(V(A_SX0 + bw * (j + .5f), y, z), bw); A_SEnd(V(A_SX0 - .018f, y, z), -1, i); A_SEnd(V(A_SX1 + .018f, y, z), 1, i);
                for (int j = 0; j < 14; j++) { if (i == 3 && (j == 9 || j == 10) || i == 1 && j == 2) { B("a_brz", A_SX0 + (j + .5f) * bw / 7 - .09f, A_SX0 + (j + .5f) * bw / 7 + .09f, y, y + .012f, z + .86f, z + 1.0f, .003f); continue; } A_SSeat(V(A_SX0 + (j + .5f) * bw / 7, y, z + .90f), Ch(.17f) ? 1 : 0, "a_cNv"); }
                // 송별의 밤에 쓰고 남은 종이, 컵
                for (int j = 0; j < 14; j++) { float x = A_SX0 + (j + .5f) * bw / 7; if (Ch(.36f)) Sheet(V(x + Rf(-.08f, .08f), y + .7372f, z + .21f + Rf(-.03f, .03f)), Rf(-24, 24), 1 + Ri(3)); else if (Ch(.10f)) Cup(V(x + .1f, y + .7365f, z + .24f), Ch(.5f) ? "cardW" : "red"); }
            }
            // 뗀 좌석 두 개는 맨 뒤에
            A_Laptop(V(3.1f, 2 * A_SH + .7368f, Zk(2) + .28f), 178, false); BookPile(V(7.6f, 4 * A_SH + .7368f, Zk(4) + .27f), 12, 3); A_Mug(V(5.0f, .7368f, Zk(0) + .30f), 40, "a_cTe"); At(V(8.4f, A_SH + .52f, Zk(1) + .95f), 0, () => { k.RBox("a_scarf", V(0, .42f, .17f), V(.20f, .022f, .12f), .008f); k.RBox("a_scarf", V(0, .22f, .115f), V(.19f, .40f, .016f), .006f); k.RBox("a_scarf", V(.02f, .26f, .232f), V(.18f, .30f, .016f), .006f); });

            // ── 앞벽: 나무판, 칠판, 스크린, 스피커 ──
            float fx = 8.34f; k.grain = 1; k.Slabs((a, b, c) => A_Wd(a, b * 2), V(fx, .0f, TK + .030f), Vector3.left, Vector3.up, fx - L, 3.96f, 1.373f, .99f, .007f, .05f, false, "a_slatB", .004f); k.grain = 0; B("a_brz", L, fx + .02f, 3.96f, 3.99f, TK, TK + .05f, .004f); B("a_brz", fx, fx + .02f, 0, 3.96f, TK, TK + .05f, .004f);
            float bx = 4.55f; Chalkboard(V(bx, 1.82f, TK + .032f), 180, 4.8f, 1); RollScreen(V(bx, 3.72f, TK + .032f), 180, 3.6f, 1.02f); foreach (float x in new[] { 1.25f, 7.72f }) I("A_spk", V(x, 3.0f, TK + .034f), 180, () => { k.RBox("dgrey", V(0, .0f, -.03f), V(.08f, .30f, .05f), .01f); At(V(0, 0, -.16f), 0, () => { k.RBox("dark", Vector3.zero, V(.26f, .62f, .22f), .02f); for (int i = 0; i < 2; i++) k.At(V(0, -.13f + i * .25f, -.111f), Quaternion.Euler(-90, 0, 0), () => k.Lathe("plg", Vector3.zero, 18, P(.10f, 0), P(.096f, .004f), P(.05f, -.004f), P(.03f, .003f), P(0, .006f))); }, -14); });
            Clock(V(9.4f, 2.78f, TK + .002f), 180); A_Note(V(8.02f, 2.28f, TK + .036f), 180, "quiet", .50f, .16f, 0, false);
            AcStand(V(8.05f, 0, TK + .05f), 180);
            // ── 교단 ──
            float s0 = 2.20f, s1 = 7.35f, sz = 2.15f; k.grain = 1; k.Slabs((a, b, c) => A_Wd(a + 2, b), V(s0, .15f, TK + .05f), Vector3.right, Vector3.forward, s1 - s0, sz - TK - .05f, 1.35f, .16f, .0014f, .10f, true, "a_slatB", .0018f); k.grain = 0; B("a_mapD", s0 - .01f, s1 + .01f, 0, .152f, sz - .02f, sz + .012f, .006f); foreach (float x in new[] { s0, s1 }) B("a_mapD", x - .012f, x + .012f, 0, .152f, TK + .05f, sz, .006f); k.ColB(s0, s1, 0, .15f, TK, sz); k.Box("a_line", s0 + .1f, s1 - .1f, .1525f, .1529f, sz - .045f, sz - .032f, "000100");
            Lectern(V(6.45f, .15f, 1.25f), 180, "walnut"); A_Note(V(6.45f, .80f, 1.5195f), 180, "post", .20f, .085f, 3); A_Console(V(1.12f, 0, 1.40f)); OChair(V(2.62f, .15f, .78f), 205, "clothK"); Hide("교탁 밑", V(.80f, 0, 1.38f), 0, V(.95f, 0, .55f), 1.24f); Battery(V(1.22f, 1.272f, 1.30f), 30);
            A_Stool(V(4.25f, .15f, 1.35f), "a_cOr", .62f); A_Stool(V(3.45f, .15f, 1.52f), "a_cTe", .62f); A_Mic(V(3.86f, .15f, 1.78f), 180); A_Bouquet(V(4.25f, .776f, 1.35f), 60); A_Bouquet(V(5.35f, .152f, 1.80f), 118);
            // 앞 바닥
            for (int i = 0; i < 12; i++) Sheet(V(Rf(2.2f, 8.0f), .001f + i * .0004f, Rf(2.45f, 3.5f)), Rf(0, 360)); A_Cush(V(5.9f, .002f, 2.9f), 24, "a_cYe"); Extinguisher(V(8.46f, 0, .30f) + V(-.02f, 0, .28f)); Bin(V(10.66f, 0, .42f), 0); At(V(R - .004f, 1.62f, .46f), 90, () => Poster(Vector3.zero, 0, 2, .42f, .60f));
            // 오른쪽 통로 앞: 철수하다 만 상자
            Carton(V(10.52f, 0, 2.35f), 84, .50f, .36f, .38f); Carton(V(10.54f, .362f, 2.33f), 97, .44f, .30f, .34f, true); A_Pic("boxlab", V(10.3295f, .20f, 2.37f), .22f, .12f, Quaternion.Euler(0, 84, 0) * Vector3.right);

            // ── 오른쪽 세로 살 벽 ──
            for (int i = 0; i < 11; i++) A_Slats(V(R, 0, .76f + .552f + i * 1.104f), 90, 4.28f); k.Box("a_slat", R - .05f, R, 0, 4.315f, .735f, .758f, "101111");
            // ── 왼쪽 흡음판 벽 ──
            k.grain = 1; k.Slabs((a, b, c) => A_Wd(a * 2, b), V(L + .022f, 0, TK), Vector3.forward, Vector3.up, zb - TK, 1.0f, 1.28f, .98f, .006f, .05f, false, "a_slatB", .004f); k.grain = 0; B("a_brz", L, L + .034f, .985f, 1.01f, TK, zb, .004f);
            string[] am = { "a_feltG", "a_felt", "a_feltG", "a_felt", "a_feltO", "a_feltG", "a_felt" }; for (int i = 0; i < 12; i++) for (int j = 0; j < 3; j++) if (!(i == 7 && j == 1)) A_Acou(V(L, 1.56f + j * 1.065f, TK + .06f + .52f + i * 1.058f), 270, am[(i * 3 + j * 5 + i * j) % 7], 1.04f, 1.045f);
            At(V(1.02f, Top + .517f, zb - .128f), 0, () => A_Acou(V(0, 0, 0), 0, "a_feltG", 1.04f, 1.045f), 11);   // 떨어진 한 장은 맨 뒤 벽에 기대 두었다
            // ── 벽 손잡이 ──
            foreach (int s in new[] { -1, 1 }) { float x = s < 0 ? L + .115f : R - .13f, zs = Zk(1) - .45f, ze2 = Zk(N) + .05f, y0 = .86f, sl = A_SH / A_SP; float Y(float z) => y0 + (z - zs) * sl + .08f; k.Tube("a_brz", .019f, 8, 1, V(x, Y(zs), zs - .30f), V(x, Y(zs), zs), V(x, Y(ze2), ze2), V(x, Y(ze2), ze2 + .35f)); for (int i = 0; i < 7; i++) { float z = Mathf.Lerp(zs + .1f, ze2 - .1f, i / 6f); k.Tube("a_brz", .008f, 6, 1, V(x, Y(z) - .015f, z), V(x - s * .0f, Y(z) - .07f, z), V(s < 0 ? L + .02f : R - .05f, Y(z) - .075f, z)); k.Cyl2("a_brz", V(s < 0 ? L + .045f : R - .054f, Y(z) - .075f, z), V(-s, 0, 0), .026f, .006f, 10); } }

            // ── 맨 뒤 마루 ── 난간, 빈백, 촬영 삼각대, 상자
            for (int i = 0; i < 4; i++) I("A_srail", V(A_SX0 + bw / 2 * (i + .5f), Top, Zk(N) + .06f), 0, () => { float w = 2.025f; B("a_brz", -w / 2, w / 2, .93f, .965f, -.022f, .022f, .005f); B("a_brz", -w / 2, w / 2, .08f, .105f, -.012f, .012f, .003f); foreach (float x in new[] { -w / 2 + .02f, w / 2 - .02f }) { B("a_brz", x - .02f, x + .02f, 0, .93f, -.016f, .016f, .004f); } for (int j = 1; j < 17; j++) { float x = -w / 2 + j * w / 17f; k.Box("a_brz", x - .006f, x + .006f, .105f, .93f, -.006f, .006f, "110011"); } k.ColB(-w / 2, w / 2, 0, .965f, -.03f, .03f); });
            float by = Top + .001f, bz = zb - .42f; A_Bean(V(2.35f, by, bz), 8); A_Bean(V(3.35f, by, bz + .04f), -12); A_Bean(V(5.15f, by, bz - .02f), 4, "a_cBr"); A_Bean(V(6.2f, by, bz - .12f), -24); A_Bean(V(3.0f, by + .30f, bz + .07f), 22, "a_cBr", .86f);
            I("A_tripod", V(5.45f, by, Zk(N) + .62f), 0, () => { for (int i = 0; i < 3; i++) { var q = Quaternion.Euler(0, i * 120 + 60, 0); k.Tube("dark", .013f, 6, 1, V(0, .98f, 0), q * V(0, .45f, .21f)); k.Tube("steel", .008f, 6, 1, q * V(0, .48f, .20f), q * V(0, .012f, .38f)); k.Tube("dark", .006f, 5, 1, V(0, .55f, 0), q * V(0, .55f, .175f)); } k.Tube("dark", .014f, 8, 1, V(0, .50f, 0), V(0, 1.16f, 0)); k.RBox("dark", V(0, 1.19f, 0), V(.07f, .06f, .09f), .01f); At(V(0, 1.275f, 0), 0, () => { k.RBox("dark", V(0, 0, 0), V(.085f, .10f, .20f), .016f); k.Cyl2("dark", V(0, .005f, -.10f), Vector3.back, .034f, .05f, 12); k.Cyl2("off", V(0, .005f, -.151f), Vector3.back, .026f, .002f, 12); k.RBox("off", V(.085f, .0f, .02f), V(.008f, .06f, .09f), .002f); k.RBox("dark", V(.066f, 0, .02f), V(.03f, .02f, .02f), .004f); k.RBox("dark", V(0, .065f, .0f), V(.025f, .03f, .12f), .008f); }, 12); k.Tube("dark", .008f, 6, 1, V(.02f, 1.17f, .03f), V(.10f, 1.02f, .30f)); k.Col(V(0, .6f, 0), V(.4f, 1.2f, .4f)); });
            Carton(V(8.1f, by, zb - .30f), 6, .56f, .40f, .40f); Carton(V(8.68f, by, zb - .33f), -9, .48f, .34f, .36f, true); Carton(V(8.12f, by + .402f, zb - .30f), -4, .48f, .34f, .36f); ChairStack(V(9.35f, by, zb - .36f), 0, 5); for (int i = 0; i < 2; i++) At(V(7.25f + i * .07f, by + .0f, zb - .32f + i * .02f), 10 + i * 14, () => { k.RBox("a_mapM", V(0, .24f, .0f), V(.47f, .016f, .42f), .007f); }, 78);
            A_Pic("boxlab", V(8.1f, by + .22f, zb - .5025f), .24f, .13f, Quaternion.Euler(0, 6, 0) * Vector3.right);
            for (int i = 0; i < 6; i++) Sheet(V(Rf(1.6f, 9.2f), by + .001f + i * .0004f, Rf(Zk(N) + .3f, Zk(N) + 1.1f)), Rf(0, 360));
            // 뒷벽: 현수막, 환기구
            k.Img("banner", V(5.05f, 2.50f, zb - .016f), Vector3.right, Vector3.up, 3.9f, .74f); foreach (int s in new[] { -1, 1 }) foreach (int u in new[] { -1, 1 }) { k.Tube("white", .003f, 4, 1, V(5.05f + s * 1.93f, 2.50f + u * .35f, zb - .016f), V(5.05f + s * 2.08f, 2.50f + u * .40f, zb - .01f)); k.Cyl2("steel", V(5.05f + s * 2.08f, 2.50f + u * .40f, zb), Vector3.back, .008f, .02f, 6); }
            foreach (float x in new[] { .62f, 1.10f, 10.1f }) I("A_grille", V(x, 2.58f, zb), 0, () => { B("white", -.17f, .17f, -.17f, .17f, -.024f, 0, .006f); for (int i = 0; i < 8; i++) k.Box("plg", -.125f, .125f, -.12f + i * .033f, -.106f + i * .033f, -.0262f, -.024f, "001110"); }, 0, 0, false);
            // ── 천장: 보, 구름판과 조명 홈, 덕트, 프로젝터 ──
            foreach (float z in new[] { 4.35f, 8.65f }) k.Box("conc", L, R, H - .30f, H, z - .17f, z + .17f, "001011"); for (int i = 0; i < 5; i++) A_Cloud(V(5.6f, 3.86f + i * .10f, 2.05f + i * 2.12f), 8.6f, 1.58f, 0, H - 3.86f - i * .10f);
            k.Cyl2("lgrey", V(.62f, 4.52f, TK), Vector3.forward, .17f, zb - TK, 16); for (int i = 0; i < 8; i++) { float z = .9f + i * 1.62f; k.Cyl2("iron", V(.62f, 4.52f, z), Vector3.forward, .178f, .03f, 16); k.Tube("steel", .004f, 4, 1, V(.62f, 4.69f, z + .1f), V(.62f, H, z + .1f)); if (i % 2 == 0) At(V(.62f, 4.35f, z + .7f), 0, () => { k.Cyl("steel", V(0, -.06f, 0), .075f, .08f, 12); k.Lathe("white", V(0, -.09f, 0), 14, P(0, 0), P(.07f, .004f), P(.12f, .03f)); }); }
            Projector(V(bx, H, 5.17f), 0, 1.02f); Smoke(V(2.2f, H, 3.1f)); Sprinkler(V(8.4f, H, 5.2f)); Sprinkler(V(3.0f, H, 9.5f)); Cctv(V(10.6f, H, 12.5f)); CeilStain(V(9.9f, H - .004f, 6.4f), 1.4f);
        }
    }
}
