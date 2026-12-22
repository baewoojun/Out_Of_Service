using System;
using System.Collections.Generic;
using UnityEngine;

// B103 한울버거: 앞이 트인 매장, 주문 카운터, 뒤쪽 주방. 메뉴판만 아직 켜져 있다
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_burger(Room r) => new() { wall = "wallP", lo = "brick", dado = 1.15f, rail = "orwood", floor = null, ceil = "ctile", H = 2.95f, winB = false };
        // 고정 스툴 (가운데). 앉는 면 .46
        static void F_StoolGeo(string m = "lRed") { k.Lathe("F_chr", Vector3.zero, 14, P(.17f, 0), P(.172f, .010f), P(.06f, .026f), P(.026f, .05f), P(.026f, .40f)); k.Lathe("dark", V(0, .395f, 0), 14, P(0, 0), P(.13f, 0), P(.15f, .018f)); k.Lathe("F_chr", V(0, .410f, 0), 16, P(.15f, 0), P(.168f, .004f), P(.168f, .022f), P(.160f, .026f)); k.LatheA(m, V(0, .434f, 0), 16, 60, new[] { P(.160f, 0), P(.166f, .012f), P(.158f, .030f), P(.11f, .040f), P(0, .042f) }); }
        static void F_Stool(Vector3 p, float yaw, float pitch = 0) => I("f_stool", p, yaw, () => { F_StoolGeo(); k.ColB(-.15f, .15f, 0, .47f, -.15f, .15f); }, pitch);
        // 둥근 고정 탁자와 스툴. miss = 빠진 스툴 (-1 없음)
        static void F_Diner(Vector3 p, float yaw, int miss = -1) => I("f_diner_" + miss, p, yaw, () =>
        {
            k.Lathe("F_chr", Vector3.zero, 18, P(.27f, 0), P(.275f, .012f), P(.10f, .034f), P(.040f, .07f), P(.040f, .66f), P(.12f, .70f)); k.Lathe("F_lam", V(0, .700f, 0), 24, P(0, 0), P(.37f, 0), P(.375f, .004f)); k.Lathe("F_chr", V(0, .702f, 0), 24, P(.375f, 0), P(.384f, .004f), P(.384f, .030f), P(.378f, .035f)); k.Lathe("F_lam", V(0, .735f, 0), 24, P(.379f, .001f), P(0, .001f)); k.ColB(-.27f, .27f, .0f, .735f, -.27f, .27f); k.ColB(-.36f, .36f, .66f, .735f, -.16f, .16f); k.ColB(-.16f, .16f, .66f, .735f, -.36f, .36f);
            for (int i = 0; i < 4; i++) if (i != miss) At(V(Mathf.Sin(i * Mathf.PI / 2) * .62f, 0, Mathf.Cos(i * Mathf.PI / 2) * .62f), 0, () => { F_StoolGeo(); k.ColB(-.15f, .15f, 0, .47f, -.15f, .15f); }); else k.Lathe("gi", V(Mathf.Sin(i * Mathf.PI / 2) * .62f, .0012f, Mathf.Cos(i * Mathf.PI / 2) * .62f), 10, P(.05f, 0), P(0, 0));
        });
        // 쟁반: 0 빈 쟁반, 1 먹고 남은 세트, 2 컵만
        static void F_BTray(Vector3 p, float yaw, int kind) => I("f_btray_" + kind, p, yaw, () =>
        {
            float w = .20f, d = .14f; k.Box("lBrown", -w, w, 0, .006f, -d, d, "001100"); foreach (int s in new[] { -1, 1 }) { k.RBox("lBrown", V(s * w, .011f, 0), V(.014f, .022f, d * 2 + .014f), .003f); k.RBox("lBrown", V(0, .011f, s * d), V(w * 2, .022f, .014f), .003f); } if (kind != 0) k.Box("cream", -w + .02f, w - .03f, .0065f, .0072f, -d + .02f, d - .015f, "000100");
            if (kind == 1) { At(V(-.09f, .008f, -.02f), 24, () => { k.RBox("F_ctrY", V(0, .030f, 0), V(.115f, .056f, .115f), .014f); k.RBox("cream", V(.0f, .006f, -.07f), V(.16f, .006f, .09f), .002f); }); At(V(.045f, .008f, .055f), -16, () => { k.Box("red", -.05f, .05f, 0, .075f, -.016f, .016f); for (int i = 0; i < 9; i++) k.Bar("yellow", V(-.040f + i * .010f, .05f, (i % 3 - 1) * .008f), V(-.044f + i * .011f, .095f + i * 5 % 4 * .009f, (i % 3 - 1) * .010f), .007f, .007f, .001f); }); for (int i = 0; i < 3; i++) At(V(.03f + i * .022f, .0105f, -.07f), i * 50 + 10, () => k.Bar("yellow", V(-.03f, 0, 0), V(.03f, 0, 0), .007f, .007f, .001f)); }
            if (kind > 0) { k.Lathe("red", V(.14f, .007f, -.03f), 12, P(0, 0), P(.030f, 0), P(.042f, .115f)); k.Lathe("white", V(.14f, .120f, -.03f), 12, P(.045f, 0), P(.045f, .008f), P(.040f, .010f), P(0, .010f)); k.Tube("white", .0035f, 5, 1, V(.14f, .12f, -.03f), V(.143f, .20f, -.025f), V(.165f, .222f, -.02f)); }
            if (kind == 2) k.RBox("cream", V(-.06f, .024f, .02f), V(.10f, .034f, .08f), .014f);
        }, 0, 0, false);
        static void F_Sauce(Vector3 p, string m) => I("f_sauce_" + m, p, 0, () => k.Lathe(m, Vector3.zero, 10, P(0, 0), P(.027f, 0), P(.029f, .008f), P(.029f, .125f), P(.016f, .140f), P(.010f, .148f), P(.004f, .185f), P(0, .185f)), 0, 0, false);
        static void F_Napkin(Vector3 p, float yaw) => I("f_napkin", p, yaw, () => { B("F_chr", -.055f, .055f, 0, .125f, -.045f, .045f, .008f); k.Box("gi", -.040f, .040f, .025f, .105f, -.0456f, -.0452f, "000010"); k.RBox("paper1", V(0, .062f, -.050f), V(.066f, .060f, .010f), .003f); }, 0, 0, false);
        // 주문 카운터 한 칸. 손님 쪽 -z, 직원 쪽 +z. 원점 = 손님 쪽 앞면 가운데
        static void F_BCtr(Vector3 p, int kind, string m) => I($"f_bctr_{kind}_{m}", p, 0, () =>
        {
            float w = 1.15f, d = .68f, h = .95f; B("dark", -w / 2, w / 2, 0, .10f, .05f, .08f, .002f); B("F_susD", -w / 2, w / 2, .02f, .10f, .042f, .050f, .002f); B(m, -w / 2 + .003f, w / 2 - .003f, .10f, h - .045f, .02f, .05f, .004f); B("F_sus", -w / 2, w / 2, .845f, .875f, .010f, .022f, .003f); B("F_ctrY", -w / 2 + .003f, w / 2 - .003f, .66f, .70f, .014f, .022f, .002f); B("F_sus", -w / 2, w / 2, h - .04f, h, 0, d, .006f); foreach (int s in new[] { -1, 1 }) k.Box("F_lam", s > 0 ? w / 2 - .018f : -w / 2, s > 0 ? w / 2 : -w / 2 + .018f, .0f, h - .04f, .05f, d - .02f, "110011"); B("F_lam", -w / 2 + .018f, w / 2 - .018f, .08f, .10f, .05f, d - .03f, .002f); B("F_lam", -w / 2 + .018f, w / 2 - .018f, .47f, .49f, .05f, d - .06f, .002f);
            if (kind == 0) { B("card", -.48f, -.05f, .10f, .40f, .20f, d - .08f); for (int i = 0; i < 3; i++) k.Lathe("cream", V(.12f + i * .13f, .10f, .40f), 10, P(0, 0), P(.048f, 0), P(.048f, .30f), P(.044f, .31f), P(0, .31f)); B("cardW", -.40f, .10f, .49f, .70f, .22f, d - .10f); } else if (kind == 1) { B("F_susD", -w / 2 + .03f, w / 2 - .03f, .52f, .86f, d - .05f, d - .03f, .004f); foreach (int s in new[] { -1, 1 }) B("F_sus", s * .27f - .07f, s * .27f + .07f, .78f, .80f, d - .03f, d, .003f); for (int i = 0; i < 3; i++) B(i == 1 ? "red" : "F_ctrY", -.45f + i * .31f, -.18f + i * .31f, .10f, .34f, .24f, d - .10f); } else { B("card", .02f, .46f, .10f, .36f, .16f, d - .08f); for (int i = 0; i < 4; i++) k.RBox("paper1", V(-.30f, .51f + i * .035f, .38f), V(.34f, .03f, .26f), .003f); }
            k.ColB(-w / 2, w / 2, 0, h, 0, d);
        });
        // 음식 나오는 높은 카운터. 안이 비어 있어 숨을 수 있다 (손님 쪽에 살창)
        static void F_Pickup(Vector3 p) => I("f_pickup", p, 0, () =>
        {
            float w = 1.40f, d = .72f, h = 1.28f; foreach (int s in new[] { -1, 1 }) { B("F_ctr", s > 0 ? w / 2 - .03f : -w / 2, s > 0 ? w / 2 : -w / 2 + .03f, 0, h - .04f, 0, d, .004f); k.ColB(s * (w / 2 - .015f) - .02f, s * (w / 2 - .015f) + .02f, 0, h, 0, d); }
            B("F_ctr", -w / 2 + .03f, w / 2 - .03f, .10f, .78f, .02f, .045f, .003f); B("F_susD", -w / 2 + .03f, w / 2 - .03f, .0f, .10f, .042f, .052f, .002f); B("F_ctr", -w / 2 + .03f, w / 2 - .03f, 1.08f, h - .04f, .02f, .045f, .003f); for (int i = 0; i < 7; i++) k.At(V(0, .80f + i * .043f, .034f), Quaternion.Euler(-32, 0, 0), () => k.Box("F_sus", -w / 2 + .03f, w / 2 - .03f, -.002f, .002f, -.016f, .016f, "001111")); B("F_sus", -w / 2 - .01f, w / 2 + .01f, h - .04f, h, -.06f, d, .006f);
            k.ColB(-w / 2, w / 2, 0, h, 0, .05f); k.ColB(-w / 2, w / 2, h - .04f, h, -.06f, d);
            foreach (int s in new[] { -1, 1 }) { k.Tube("F_sus", .014f, 8, 1, V(s * .60f, h, .36f), V(s * .60f, h + .50f, .36f)); } B("F_sus", -.66f, .66f, h + .48f, h + .54f, .24f, .48f, .006f); for (int i = 0; i < 3; i++) k.Lathe("F_susD", V(-.40f + i * .40f, h + .36f, .36f), 12, P(.085f, 0), P(.05f, .07f), P(.02f, .12f)); for (int i = 0; i < 3; i++) k.Lathe("lens", V(-.40f + i * .40f, h + .37f, .36f), 8, P(0, 0), P(.035f, .012f), P(.035f, .05f));
        });
        // 탄산 음료 기계
        static void F_Soda(Vector3 p, float yaw) => I("f_soda", p, yaw, () =>
        {
            float w = .62f, d = .52f; B("F_sus", -w / 2, w / 2, 0, .10f, -d - .08f, 0, .006f); for (int i = 0; i < 12; i++) k.Box("gi", -w / 2 + .04f, w / 2 - .04f, .1002f, .1006f, -d - .06f + i * .02f, -d - .05f + i * .02f, "000100"); B("F_susD", -w / 2 + .01f, w / 2 - .01f, .10f, .42f, -d + .20f, 0, .004f); B("dark", -w / 2, w / 2, .42f, .78f, -d - .02f, 0, .012f);
            for (int i = 0; i < 4; i++) { float x = -.225f + i * .15f; F_Cell(V(x, .62f, -d - .0212f), .12f, .24f, new[] { 0, 1, 3, 5 }[i] * 64, 896, 64, 128); B("dgrey", x - .022f, x + .022f, .34f, .42f, -d + .02f, -d + .08f, .006f); k.Bar("steel", V(x, .40f, -d + .01f), V(x, .30f, -d + .05f), .03f, .006f, .002f); }
            k.Col(V(0, .39f, -d / 2), V(w, .78f, d));
        });
        // 제빙기
        static void F_IceMk(Vector3 p, float yaw) => I("f_icemk", p, yaw, () => { float w = .70f, d = .66f; B("F_sus", -w / 2, w / 2, .12f, .92f, -d, 0, .006f); B("F_susD", -w / 2, w / 2, .93f, 1.52f, -d + .04f, 0, .006f); At(V(0, .90f, -d), 0, () => { B("F_susD", -w / 2 + .03f, w / 2 - .03f, -.34f, .02f, -.03f, 0, .006f); B("dark", -.16f, .16f, -.31f, -.28f, -.055f, -.028f, .006f); }); for (int i = 0; i < 9; i++) k.Box("gi", -.28f, .10f, 1.02f + i * .022f, 1.03f + i * .022f, -d + .0392f, -d + .0396f, "000010"); k.Box("off", .16f, .28f, 1.34f, 1.42f, -d + .0392f, -d + .0396f, "000010"); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -d + .08f, -.08f }) F_Leg("F_susD", s * (w / 2 - .07f), z, .13f, .022f); k.ColB(-w / 2, w / 2, 0, 1.52f, -d, 0); });
        // 쟁반·쓰레기 반납대
        static void F_Return(Vector3 p, float yaw) => I("f_return", p, yaw, () =>
        {
            float w = 1.10f, d = .50f, h = 1.12f; B("orwood", -w / 2, w / 2, .06f, h, -d, 0, .006f); B("dark", -w / 2 + .02f, w / 2 - .02f, 0, .06f, -d + .03f, -.02f, .002f); B("F_lam", -w / 2 - .01f, w / 2 + .01f, h, h + .03f, -d - .015f, 0, .005f); foreach (int s in new[] { -1, 1 }) { float x = s * .27f; B("F_ctr", x - .25f, x + .25f, .10f, h - .05f, -d - .014f, -d + .002f, .004f); k.Box("gi", x - .17f, x + .17f, .80f, .98f, -d - .0146f, -d - .0142f, "000010"); At(V(x, .98f, -d - .014f), 0, () => B("steel", -.165f, .165f, -.17f, 0, -.004f, .004f, .002f), 14 - s * 4); B("steel", x - .05f, x + .05f, .56f, .58f, -d - .034f, -d - .012f, .003f); }
            foreach (int s in new[] { -1, 1 }) B("orwood", s * (w / 2 - .02f) - .015f, s * (w / 2 - .02f) + .015f, h + .03f, h + .36f, -.42f, -.02f, .004f); B("orwood", -w / 2 + .03f, w / 2 - .03f, h + .33f, h + .36f, -.42f, -.02f, .004f); for (int i = 0; i < 9; i++) k.RBox("lBrown", V(-.22f, h + .042f + i * .019f, -.23f), V(.42f, .015f, .31f), .004f); k.ColB(-w / 2, w / 2, 0, h + .03f, -d, 0); k.ColB(-w / 2, w / 2, h + .03f, h + .36f, -.42f, 0);
        });
        // 버거 만드는 찬통 작업대 (재료통 8칸)
        static void F_PrepCold(Vector3 p, float yaw) => I("f_prepcold", p, yaw, () =>
        {
            float w = 1.5f, d = .75f, h = .86f; B("F_sus", -w / 2, w / 2, .12f, h - .03f, -d + .03f, 0, .005f); F_Rim("F_sus", -w / 2, w / 2, -d, 0, -w / 2 + .05f, w / 2 - .05f, -.36f, -.06f, h); F_Pit("F_susD", -w / 2 + .05f, w / 2 - .05f, h - .10f, h - .004f, -.36f, -.06f); string[] f = { "green", "red", "cream", "yellow", "F_soup", "green", "white", "walnut" }; for (int i = 0; i < 8; i++) { float x = -w / 2 + .05f + i * .175f; k.Box("F_sus", x + .170f, x + .177f, h - .10f, h + .002f, -.36f, -.06f, "110100"); if (i % 3 != 1) k.Box(f[i], x + .005f, x + .168f, h - .095f, h - .065f + i % 2 * .02f, -.35f, -.07f, "000100"); }
            B("F_lam", -w / 2 + .02f, w / 2 - .02f, h, h + .018f, -d + .02f, -.40f, .004f); foreach (int s in new[] { -1, 1 }) { B("F_sus", s * w / 4 - w / 4 + .01f, s * w / 4 + w / 4 - .01f, .15f, h - .06f, -d, -d + .03f, .005f); B("F_susD", s * .06f - .012f, s * .06f + .012f, .46f, .72f, -d - .025f, -d + .002f, .005f); foreach (float z in new[] { -d + .10f, -.08f }) F_Leg("F_susD", s * (w / 2 - .07f), z, .13f, .022f); } k.ColB(-w / 2, w / 2, 0, h, -d, 0);
        });
        // 천장에서 내려온 메뉴판 벽. 원점 = 천장, 가운데. 손님 쪽 -z
        static void F_MenuWall(float x0, float x1, float y0, float H, float z)
        {
            B("F_ctr", x0, x1, y0, H, z, z + .16f, .006f); B("F_sus", x0 - .01f, x1 + .01f, y0 - .03f, y0, z - .02f, z + .18f, .004f); B("F_ctrY", x0, x1, H - .06f, H - .03f, z - .004f, z, .001f); float c = (x0 + x1) / 2 - .9f, w = 1.34f, h = .76f, y = y0 + .04f + h / 2;
            void Panel(float x, float pw, Action img) { At(V(x, y, z), 0, () => { B("dark", -pw / 2 - .03f, pw / 2 + .03f, -h / 2 - .03f, h / 2 + .03f, -.07f, 0, .005f); img(); foreach (int s in new[] { -1, 1 }) { B("F_chr", -pw / 2 - .032f, pw / 2 + .032f, s * (h / 2 + .012f) - .012f, s * (h / 2 + .012f) + .012f, -.082f, -.066f, .003f); B("F_chr", s * (pw / 2 + .012f) - .012f, s * (pw / 2 + .012f) + .012f, -h / 2, h / 2, -.082f, -.066f, .003f); } }); }
            for (int i = 0; i < 3; i++) { int q = i; Panel(c + (i - 1) * (w + .07f), w, () => k.Img("F_menuOn", V(0, 0, -.0712f), Vector3.right, Vector3.up, w, h, q / 3f + .004f, .02f, (q + 1) / 3f - .004f, .98f)); } foreach (int s in new[] { -1, 1 }) { int q = s; Panel(c + s * (w * 1.5f + .07f + .25f), .40f, () => k.Img(q > 0 ? "posters" : "F_postOn", V(0, 0, -.0712f), Vector3.right, Vector3.up, .40f, h, .7515f, .5015f, .9985f, .9985f)); }
            k.Img("sign_burger", V(x1 - 1.35f, y0 + .42f, z - .035f), Vector3.right, Vector3.up, 2.2f, .275f); B("dark", x1 - 2.48f, x1 - .22f, y0 + .25f, y0 + .59f, z - .033f, z, .006f);
        }
        static void Kind_burger(Room r)
        {
            float W = r.W, D = r.D, H = 2.95f, cz = 5.30f, kz = cz + .75f, bz = D - TK;
            // 바닥: 매장 바둑판, 주방 벽돌타일
            float nx = 20, nz = 10, sx = (W - .2f) / nx, sz = (kz - .05f - TK) / nz; foreach (int c in new[] { 0, 1 }) k.Flat(() => { for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) if ((i + j) % 2 == c) { float x = TK + i * sx, z = TK + j * sz; k.Quad(c == 0 ? "F_ckA" : "F_ckB", V(x, 0, z), V(x, 0, z + sz), V(x + sx, 0, z + sz), V(x + sx, 0, z)); } }); float qz = kz - .05f; k.Flat(() => k.Quad("F_quarry", V(TK, 0, qz), V(TK, 0, bz), V(W - TK, 0, bz), V(W - TK, 0, qz))); k.Box("steel", TK, W - TK, 0, .004f, qz - .02f, qz + .02f, "000111"); k.Flat(() => k.Quad("vinyl", V(1.2f, .001f, -.02f), V(1.2f, .001f, TK), V(11.4f, .001f, TK), V(11.4f, .001f, -.02f)));
            // 주방 벽 흰 타일
            k.Box("F_ptile", TK, W - TK, 0, H, bz - .010f, bz, "000010"); foreach (int s in new[] { -1, 1 }) { float x = s > 0 ? W - TK - .022f : TK + .022f; k.Box("F_ptile", Mathf.Min(x, x - s * -.022f), Mathf.Max(x, x - s * -.022f), 0, H, qz, bz, s > 0 ? "100010" : "010010"); }
            float b = bz - .012f;
            // ── 카운터 ──
            F_Pickup(V(2.05f, 0, cz)); Hide("카운터 밑", V(2.05f, 0, cz + .37f), 180, V(2.05f, 0, cz + 1.35f), 1.22f); float cx0 = 2.75f; string[] cm = { "F_ctr", "F_ctr", "F_ctrY", "F_ctr", "F_ctr", "F_ctrY", "F_ctr" }; for (int i = 0; i < 7; i++) F_BCtr(V(cx0 + .575f + i * 1.15f, 0, cz), new[] { 0, 1, 2, 1, 0, 2, 0 }[i], cm[i]); float cEnd = cx0 + 7 * 1.15f;
            F_MenuWall(1.35f, cEnd, 2.04f, H, cz + .30f); float ct = .95f;
            F_Pos(V(4.5f, ct, cz + .36f), 180 + 4); F_Pos(V(7.5f, ct, cz + .36f), 180 - 6); F_Napkin(V(5.25f, ct, cz + .20f), 8); F_Napkin(V(8.5f, ct, cz + .22f), -12); F_CupStack(V(5.55f, ct, cz + .45f), 10); F_CupStack(V(5.67f, ct, cz + .47f), 7); F_CupStack(V(5.62f, ct, cz + .34f), 4); F_BTray(V(6.35f, ct, cz + .26f), 4, 0); F_BTray(V(6.35f, ct + .022f, cz + .26f), 1, 0); F_BTray(V(6.36f, ct + .044f, cz + .26f), -3, 0); F_BTray(V(3.35f, ct, cz + .30f), 12, 2); for (int i = 0; i < 4; i++) F_Sauce(V(9.0f + i * .075f, ct, cz + .40f + i % 2 * .05f), i % 2 == 0 ? "red" : "yellow"); BookPile(V(9.85f, ct, cz + .36f), 20, 3); Cup(V(10.2f, ct, cz + .30f), "red"); Sheet(V(7.02f, ct, cz + .25f), 170); Battery(V(8.12f, ct + .02f, cz + .42f)); F_BTray(V(1.75f, 1.28f, cz + .20f), 0, 0); F_Sauce(V(2.35f, 1.28f, cz + .14f), "red"); F_Napkin(V(2.52f, 1.28f, cz + .13f), 0);
            // ── 주방 뒷벽 ──
            F_Fridge4(V(.80f, 0, b), 0); F_Sink(V(2.28f, 0, b), 0, 1.5f, 2); F_WallShelf(V(2.28f, 1.62f, b), 0, 1.5f, 1); F_STable(V(3.72f, 0, b), 0, 1.2f, .75f, .85f, true, true); F_HangRail(V(3.72f, 1.78f, b - .05f), 0, 1.1f, 1); Microwave(V(3.95f, .85f, b - .03f), 0); F_Pot(V(3.45f, .225f, b - .38f), .16f, .20f); F_Pot(V(3.90f, .225f, b - .36f), .13f, .24f); F_Crate(V(3.36f, .85f, b - .34f), 88, "F_ctrY", .14f);
            F_Fryer(V(4.72f, 0, b), 0); F_Fryer(V(5.20f, 0, b), 0); F_Griddle(V(6.06f, 0, b), 0); F_PrepCold(V(7.47f, 0, b), 0); F_Hood(V(5.58f, 1.98f, b), 0, 2.36f, 1.0f, .50f, H - 2.48f); F_WallShelf(V(7.47f, 1.62f, b), 0, 1.4f, 2); k.Bar("F_sus", V(5.85f, .895f, b - .50f), V(5.98f, .90f, b - .24f), .09f, .003f, .001f); F_Pan(V(6.35f, .88f, b - .34f), 200, .13f);
            F_STable(V(9.02f, 0, b), 0, 1.5f, .75f, .85f, true, true); F_Soda(V(8.72f, .85f, b - .02f), 0); F_CupStack(V(9.20f, .85f, b - .25f), 12); F_CupStack(V(9.31f, .85f, b - .24f), 9); F_CupStack(V(9.26f, .85f, b - .36f), 12, "cream"); F_CupStack(V(9.48f, .85f, b - .30f), 5); F_WallShelf(V(9.45f, 1.70f, b), 0, .6f, 0); F_IceMk(V(10.18f, 0, b), 0); Shelf(V(11.35f, 0, b), 0, 1, 1.2f, 1.9f); for (int i = 0; i < 3; i++) F_Crate(V(8.75f + i % 2 * .62f, .225f, b - .37f), 0, i == 1 ? "blue" : "F_ctrY", .20f);
            F_Crate(V(12.02f, 0, 6.55f), 92, "blue"); F_Crate(V(12.03f, .262f, 6.56f), 88, "blue"); F_Crate(V(12.0f, .524f, 6.54f), 95, "F_ctrY"); At(V(W - TK - .024f, 1.62f, 7.6f), 90, () => { B("orwood", -.32f, .32f, -.035f, .035f, -.018f, 0, .004f); for (int i = 0; i < 4; i++) { float x = -.24f + i * .16f; k.Bar("steel", V(x, 0, -.016f), V(x, .02f, -.06f), .010f, .008f, .002f); } k.Curtain("F_ctr", V(-.26f, 0, -.045f), V(-.04f, 0, -.045f), -.82f, .0f, .07f, .022f); k.Curtain("dark", V(.06f, 0, -.045f), V(.26f, 0, -.045f), -.80f, .0f, .07f, .022f); }); F_Note(V(W - TK - .024f, 1.55f, 8.35f), 90, .36f, .18f, 512, 896, 256, 128); MopBucket(V(12.08f, 0, 8.15f), 220);
            Extinguisher(V(.30f, 0, 6.35f)); F_Bin(V(.42f, 0, 7.35f), 90, "lgrey"); F_Bin(V(10.95f, 0, 6.45f), 0, "dgrey"); 
            // ── 매장 ──
            (float x, float z, float a, int miss)[] t = { (1.25f, 1.45f, 45, -1), (3.40f, 1.45f, 45, 1), (1.25f, 3.35f, 45, -1), (3.40f, 3.35f, 45, -1), (8.55f, 1.45f, 45, -1), (10.65f, 1.45f, 45, 2), (8.55f, 3.35f, 45, -1), (10.65f, 3.35f, 45, -1) }; for (int i = 0; i < 8; i++) { F_Diner(V(t[i].x, 0, t[i].z), t[i].a, t[i].miss); F_Pend(V(t[i].x, H, t[i].z), 1.10f); }
            float tt = .7365f; void On(int i, Action a) => At(V(t[i].x, tt, t[i].z), 0, a); On(0, () => { F_BTray(V(-.08f, 0, -.12f), 8, 1); F_Sauce(V(.20f, 0, .14f), "red"); F_Sauce(V(.27f, 0, .10f), "yellow"); }); On(1, () => { F_Napkin(V(0, 0, .20f), 0); Cup(V(-.15f, 0, -.05f), "red"); }); On(2, () => { F_BTray(V(.10f, 0, .05f), 96, 2); F_BTray(V(-.16f, .001f, -.10f), 40, 0); }); On(4, () => { F_Napkin(V(.16f, 0, .18f), 30); F_BTray(V(-.05f, 0, -.10f), -14, 1); }); On(5, () => { F_Sauce(V(.02f, 0, .22f), "red"); Sheet(V(-.08f, 0, -.05f), 30, 2); }); On(7, () => { F_BTray(V(0, 0, -.08f), 172, 2); F_Sauce(V(.24f, 0, .12f), "yellow"); Cup(V(.1f, 0, .2f), "red", true); });
            F_Stool(V(5.0f, .168f, 2.15f), 62, 90); F_Stool(V(9.72f, .168f, 2.42f), 205, 90);
            /* 줄 기둥과 카운터 사이가 사람 몸 너비(0.72m)보다 좁으면 카운터 앞 줄과 카운터 뒤(숨는 곳, 건전지)로 가는 길이 끊긴다 → 1.2m 띄운다 */ Stanchion(V(4.55f, 0, 4.02f)); Stanchion(V(6.05f, 0, 4.02f)); Stanchion(V(7.45f, 0, 3.98f)); Belt("F_ctr", V(4.55f, .91f, 4.02f), V(6.05f, .91f, 4.02f)); Belt("F_ctr", V(6.05f, .91f, 4.02f), V(7.45f, .91f, 3.98f));
            F_Return(V(W - TK - .002f, 0, 4.55f), 90); F_WetSign(V(6.35f, 0, 2.75f), 14); F_BTray(V(5.55f, .0015f, 3.15f), 37, 0); Cup(V(5.95f, 0, 3.05f), "red", true); Cup(V(7.15f, 0, 1.55f), "red", true); Cup(V(2.15f, 0, 2.35f), "red", true); Cup(V(9.9f, 0, 4.35f), "cardW", true); Papers(V(6.2f, 0, 1.4f), 7, 2.2f, .9f); Papers(V(6, 0, 7.1f), 4, 3f, .5f);
            // 벽
            for (int i = 0; i < 3; i++) F_Frame(V(TK + .001f, 1.86f, 1.15f + i * .98f), 270, new[] { 3, 0, 6 }[i], .42f, .84f, "dark", i == 1 ? 2.5f : 0); F_Frame(V(W - TK - .001f, 1.86f, 1.3f), 90, 3, .42f, .84f); Clock(V(W - TK - .001f, 2.1f, 2.3f), 90, 9.6f); F_Photo(V(W - TK - .001f, 1.80f, 3.05f), 90, 1, .34f); WallFan(V(TK + .001f, 2.25f, 4.25f), 270); Plant(V(.50f, 0, .52f)); Banner(V(11.75f, 0, .55f), 12, 3);
            // 물기·얼룩
            F_Puddle(V(6.9f, .0016f, 3.0f), .85f, .50f, 3); F_Puddle(V(5.5f, .0018f, 1.9f), .42f, .28f, 8); F_Puddle(V(4.4f, .0018f, 7.0f), .60f, .34f, 12); F_Puddle(V(9.9f, .0018f, 7.15f), .45f, .38f, 21); FloorStain(V(3.0f, .0005f, 2.4f), 40, 1.7f, 1.2f, 2); FloorStain(V(9.5f, .0005f, 2.3f), 120, 1.5f, 1.3f, 3); FloorStain(V(5.6f, .0005f, 6.9f), 0, 2.6f, .9f, 2); CeilStain(V(7.2f, H, 3.2f), 1.8f); CeilStain(V(3.1f, H, 7.2f), 1.4f); WallStain(V(5.6f, 1.6f, b - .001f), 0, 2.4f, 1.0f, 0); WallStain(V(TK + .001f, 2.1f, 3.6f), 270, 1.2f, 1.3f, 0); CeilHole(V(6.3f, H, 3.3f), 1);
            // 켜진 채 남은 메뉴판 불빛
            Lit(V(5.2f, 2.30f, cz - .55f), C(1f, .46f, .16f), 1.5f, 7.5f);
        }
    }
}
