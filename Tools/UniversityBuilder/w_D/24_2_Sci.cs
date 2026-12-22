using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 316 과학 실습실: 섬 실험대 여덟, 앞 가운데 시범대와 칠판, 오른쪽 벽 흄후드·시약장·냉동고, 왼쪽·안쪽은 창
//   이야기: 마지막 실습을 하다 만 자리 하나(푸른 용액), 깨진 플라스크, 반쯤 싼 이전 상자
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_sci(Room r) => new() { wall = "wallP", lo = "dadoP", dado = .92f, rail = "lgrey", floor = "vinylG", ceil = "ctile", win = NightOf(r) };
        // ── 유리 기구 ── (책상 위, 가운데 바닥이 원점. 부딪힘 없음)
        static void D_Beaker(Vector3 p, string liq = null, float r = .042f, bool lying = false) => I($"d_beaker_{liq}_{F1(r * 10)}", p + (lying ? V(0, r * 1.09f, 0) : Vector3.zero), Rf(0, 360), () =>
        {
            float h = r * 2.7f; k.Lathe("D_gl", Vector3.zero, 12, P(0, .001f), P(r * .9f, .001f), P(r, r * .12f), P(r, h * .94f), P(r * 1.09f, h)); k.Lathe("D_gl", Vector3.zero, 12, P(r * 1.06f, h), P(r * .96f, h * .93f), P(r * .96f, r * .12f)); if (liq != null) k.Lathe(liq, Vector3.zero, 12, P(0, .003f), P(r * .93f, .004f), P(r * .93f, h * .55f), P(0, h * .55f));
            for (int i = 0; i < 4; i++) k.Box("white", -r * .22f, r * .22f, h * (.25f + i * .14f), h * (.25f + i * .14f) + .0012f, -r - .0008f, -r - .0004f, "000010");
        }, lying ? 90 : 0, 0, false);
        static void D_Erlen(Vector3 p, string liq = null, float s = 1, bool lying = false) => I($"d_erlen_{liq}_{F1(s)}", p + (lying ? V(0, .046f * s, 0) : Vector3.zero), Rf(0, 360), () =>
        {
            k.Lathe("D_gl", Vector3.zero, 12, P(0, .001f), P(.044f * s, .001f), P(.048f * s, .010f * s), P(.045f * s, .022f * s), P(.016f * s, .100f * s), P(.0145f * s, .135f * s), P(.019f * s, .140f * s));
            if (liq != null) k.Lathe(liq, Vector3.zero, 12, P(0, .003f), P(.042f * s, .003f), P(.045f * s, .010f * s), P(.0425f * s, .022f * s), P(.031f * s, .055f * s), P(0, .055f * s));
        }, lying ? 74 : 0, 0, false);
        static void D_Reagent(Vector3 p, int i) => I("d_reagent_" + i % 5, p, Rf(0, 360), () => D_ReagentG(Vector3.zero, i % 5), 0, 0, false);
        static void D_ReagentG(Vector3 p, int i)
        {
            string m = new[] { "D_amber", "D_amber", "white", "D_gl", "ivory" }[i]; float r = i % 2 == 0 ? .038f : .032f, h = i % 2 == 0 ? .15f : .125f; k.Lathe(m, p, 9, P(0, .001f), P(r, .002f), P(r, h * .72f), P(r * .45f, h * .86f), P(r * .45f, h)); k.Cyl(new[] { "dark", "red", "blue", "dark", "green" }[i], p + V(0, h, 0), r * .55f, .022f, 8); if (i == 3) k.Cyl("cardW", p + V(0, .004f, 0), r * .92f, h * .45f, 8);
            At(p, 0, () => k.Box("paper1", -r * .62f, r * .62f, h * .18f, h * .55f, -r - .0012f, -r - .0006f, "000010"));
        }
        static void D_TubeRack(Vector3 p, float yaw) => I("d_tuberack", p, yaw, () =>
        {
            foreach (float y in new[] { .004f, .045f, .085f }) k.Box("maple", -.12f, .12f, y, y + .008f, -.03f, .03f); foreach (int s in new[] { -1, 1 }) k.Box("maple", s * .12f - .005f, s * .12f + .005f, 0, .096f, -.03f, .03f);
            for (int i = 0; i < 6; i++) { if (i == 2) continue; float x = -.095f + i * .038f; k.Lathe("D_gl", V(x, .013f, 0), 7, P(0, 0), P(.008f, .006f), P(.0085f, .128f), P(.0105f, .130f)); if (i != 4) k.Cyl(new[] { "D_liqB", "D_liqG", "D_liqB", "D_liqO", "D_liqB", "D_liqG" }[i], V(x, .018f, 0), .0072f, .03f + i * 7 % 5 * .012f, 6); }
        }, 0, 0, false);
        static void D_Burner(Vector3 p) => I("d_burner", p, Rf(-40, 40), () => { k.Lathe("iron", Vector3.zero, 12, P(0, 0), P(.045f, 0), P(.045f, .008f), P(.014f, .022f), P(.012f, .03f)); k.Cyl("chrome", V(0, .028f, 0), .0095f, .10f, 8); k.Cyl("chrome", V(0, .036f, 0), .015f, .018f, 8); k.Tube("orange", .006f, 5, 3, V(.012f, .02f, 0), V(.08f, .012f, .02f), V(.15f, .007f, -.03f), V(.24f, .007f, .05f)); }, 0, 0, false);
        static void D_WashB(Vector3 p) => I("d_washb", p, Rf(0, 360), () => { k.Lathe("glassF", Vector3.zero, 10, P(0, .001f), P(.034f, .002f), P(.034f, .12f), P(.016f, .145f)); k.Cyl("red", V(0, .143f, 0), .018f, .02f, 9); k.Tube("red", .004f, 5, 3, V(0, .16f, 0), V(0, .20f, 0), V(.035f, .205f, 0), V(.065f, .165f, 0)); }, 0, 0, false);
        // 스탠드에 물린 둥근 플라스크와 냉각관 (실험 하나가 그대로 남은 모습)
        static void D_Setup(Vector3 p, float yaw) => I("d_setup", p, yaw, () =>
        {
            B("iron", -.10f, .10f, 0, .012f, -.07f, .09f, .003f); k.Cyl("chrome", V(0, .012f, .06f), .006f, .56f, 7);
            foreach (var (y, z) in new[] { (.27f, -.02f), (.46f, -.02f) }) { k.Bar("iron", V(0, y, .06f), V(0, y, z + .018f), .010f, .010f, .002f); k.RBox("iron", V(0, y, .06f), V(.026f, .026f, .03f), .003f); var c = new List<Vector3>(); for (int i = 0; i < 8; i++) c.Add(V(Mathf.Cos(i * .785f) * .018f, y, -.02f + Mathf.Sin(i * .785f) * .018f)); k.Sweep("iron", K2.Circle(.004f, 4), c, true, 80, null, true); }
            for (int i = 0; i < 3; i++) { float a = i * 2.094f + .5f; k.Tube("iron", .004f, 4, 1, V(Mathf.Cos(a) * .075f, .0f, -.02f + Mathf.Sin(a) * .075f), V(Mathf.Cos(a) * .045f, .14f, -.02f + Mathf.Sin(a) * .045f)); }
            k.Box("lgrey", -.06f, .06f, .140f, .143f, -.08f, .04f); k.Lathe("D_gl", V(0, .144f, -.02f), 14, P(0, 0), P(.030f, .008f), P(.050f, .038f), P(.048f, .062f), P(.026f, .088f), P(.013f, .098f), P(.013f, .165f), P(.016f, .168f)); k.Lathe("D_liqB", V(0, .146f, -.02f), 12, P(0, 0), P(.028f, .007f), P(.046f, .036f), P(.0465f, .046f), P(0, .046f)); k.Cyl("rubber", V(0, .307f, -.02f), .0145f, .022f, 8); k.Cyl("D_gl", V(0, .33f, -.02f), .019f, .20f, 10); k.Cyl("D_gl", V(0, .32f, -.02f), .007f, .25f, 6);
            k.Tube("orange", .0055f, 5, 4, V(.02f, .35f, -.02f), V(.07f, .33f, .0f), V(.10f, .12f, .04f), V(.16f, .007f, .06f), V(.34f, .007f, .10f)); k.Tube("orange", .0055f, 5, 4, V(-.02f, .51f, -.02f), V(-.07f, .49f, .0f), V(-.11f, .2f, .05f), V(-.18f, .007f, .08f), V(-.30f, .007f, .02f));
        }, 0, 0, false);
        // 현미경. 눈 대는 쪽 -z
        static void D_Scope(Vector3 p, float yaw) => I("d_scope", p, yaw, () =>
        {
            B("ivory", -.075f, .075f, 0, .035f, -.11f, .10f, .010f); k.Bar("ivory", V(0, .03f, .075f), V(0, .27f, .065f), .05f, .04f, .008f); B("ivory", -.03f, .03f, .24f, .29f, -.07f, .09f, .010f); B("dark", -.07f, .07f, .128f, .140f, -.09f, .05f, .003f); B("dark", -.025f, .025f, .09f, .128f, -.04f, .01f, .005f); k.Cyl("lens", V(0, .035f, -.02f), .024f, .010f, 10); k.Cyl("chrome", V(0, .215f, -.02f), .030f, .022f, 10); foreach (var (x, z) in new[] { (0f, -.035f), (.016f, -.008f), (-.016f, -.008f) }) k.Cyl("chrome", V(x, .165f, z), .009f, .052f, 7);
            At(V(0, .29f, -.02f), 0, () => { B("ivory", -.035f, .035f, -.005f, .045f, -.035f, .035f, .010f); foreach (int s in new[] { -1, 1 }) k.Cyl2("dark", V(s * .028f, .03f, -.02f), V(0, .62f, -1), .0125f, .095f, 8); });
            foreach (int s in new[] { -1, 1 }) { k.Cyl2("dark", V(s * .028f, .075f, .07f), V(s, 0, 0), .022f, .018f, 10); k.Cyl2("chrome", V(s * .044f, .075f, .07f), V(s, 0, 0), .012f, .012f, 8); } k.Box("D_gl", -.038f, .038f, .1405f, .1415f, -.033f, -.007f, "000100");
        }, 0, 0, false);
        static void D_Balance(Vector3 p, float yaw) => I("d_balance", p, yaw, () => { B("ivory", -.10f, .10f, .0f, .06f, -.14f, .10f, .008f); k.Box("off", -.055f, .055f, .0605f, .0608f, -.125f, -.085f, "000100"); k.Cyl("chrome", V(0, .06f, .01f), .055f, .012f, 14); foreach (int s in new[] { -1, 1 }) k.Box("D_gl", s * .09f - .001f, s * .09f + .001f, .06f, .22f, -.065f, .09f, "110000"); k.Box("D_gl", -.09f, .09f, .06f, .22f, .089f, .091f, "000011"); k.Box("ivory", -.094f, .094f, .22f, .226f, -.07f, .094f); }, 0, 0, false);
        // 바닥에 깨진 플라스크
        static void D_Shard(Vector3 p) => I("d_shard", p, Rf(0, 360), () =>
        {
            for (int i = 0; i < 11; i++) { float a = i * 2.4f, q = .05f + i * .022f; At(V(Mathf.Cos(a) * q, .004f, Mathf.Sin(a) * q), i * 71, () => { float s = .012f + i * 5 % 4 * .007f; k.Quad("D_gl", V(-s, 0, -s * .6f), V(-s * .3f, .003f, s), V(s * .8f, .006f, s * .5f), V(s * .6f, .001f, -s)); k.Quad("D_gl", V(s * .6f, .001f, -s), V(s * .8f, .006f, s * .5f), V(-s * .3f, .003f, s), V(-s, 0, -s * .6f)); }, 4 + i * 2); }
            At(V(0, .047f, 0), 20, () => k.Lathe("D_gl", Vector3.zero, 12, P(0, .001f), P(.044f, .001f), P(.048f, .010f), P(.045f, .022f), P(.034f, .052f)), 92);
        }, 0, 0, false);
        static void D_Goggle(Vector3 p, float yaw) => I("d_goggle", p, yaw, () => { foreach (int s in new[] { -1, 1 }) k.RBox("glassD", V(s * .036f, .028f, 0), V(.066f, .052f, .028f), .010f); k.Box("dark", -.075f, .075f, .0f, .006f, -.016f, .03f); k.Tube("dark", .004f, 5, 3, V(-.07f, .03f, .01f), V(-.07f, .012f, .09f), V(0, .008f, .13f), V(.07f, .012f, .09f), V(.07f, .03f, .01f)); }, 0, 0, false);

        // ── 붙박이 ──
        // 실험대 서랍·문짝 앞판. x0~x1 폭, 앞면 z (바깥 -z)
        static void D_Front(string m, float x0, float x1, float z, bool drawers)
        {
            float h0 = .12f, h1 = .84f; if (drawers) { float[] y = { h0, .37f, .605f, h1 }; for (int i = 0; i < 3; i++) { B(m, x0 + .004f, x1 - .004f, y[i] + .003f, y[i + 1] - .003f, z - .016f, z + .002f, .003f); k.Box("steel", (x0 + x1) / 2 - .06f, (x0 + x1) / 2 + .06f, y[i + 1] - .058f, y[i + 1] - .046f, z - .038f, z - .014f, "111110"); } }
            else { float c = (x0 + x1) / 2; foreach (int s in new[] { -1, 1 }) { float a = s < 0 ? x0 + .004f : c + .002f, e = s < 0 ? c - .002f : x1 - .004f; B(m, a, e, h0 + .003f, h1 - .003f, z - .016f, z + .002f, .003f); k.Box("steel", c + s * .045f - .006f, c + s * .045f + .006f, .62f, .76f, z - .038f, z - .014f, "111110"); } }
        }
        // 거위목 수도꼭지 (대 위, 물 나오는 쪽 -z)
        static void D_Tap(Vector3 p, float yaw) => At(p, yaw, () => { k.Cyl("chrome", Vector3.zero, .024f, .05f, 9); k.Tube("chrome", .010f, 7, 3, V(0, .04f, 0), V(0, .26f, 0), V(0, .33f, -.05f), V(0, .32f, -.13f), V(0, .25f, -.15f)); foreach (int s in new[] { -1, 1 }) { k.Cyl("chrome", V(s * .075f, 0, 0), .014f, .055f, 8); k.Box("chrome", s * .075f - .025f, s * .075f + .025f, .055f, .067f, -.006f, .006f); } });
        // 설거지통: 윗판에 뚫린 자리 가운데 x,z 폭 w 깊이 d, 윗면 y
        static void D_Basin(float x, float z, float w, float d, float y, float h = .17f, string m = "steel") { foreach (var (a, b, c, e) in new[] { (x - w / 2, x - w / 2 + .012f, z - d / 2, z + d / 2), (x + w / 2 - .012f, x + w / 2, z - d / 2, z + d / 2), (x - w / 2, x + w / 2, z - d / 2, z - d / 2 + .012f), (x - w / 2, x + w / 2, z + d / 2 - .012f, z + d / 2) }) k.Box(m, a, b, y - h, y + .004f, c, e, "110111"); k.Box(m, x - w / 2, x + w / 2, y - h - .004f, y - h, z - d / 2, z + d / 2, "000100"); k.Cyl("dark", V(x, y - h, z), .022f, .003f, 8); }
        // 섬 실험대: 길이 3.0(x) 폭 1.4(z), 윗면 .88. 오른쪽(+x) 끝에 설거지통, 가운데 시약 선반
        static void D_LabBench(Vector3 p, float yaw) => I("d_labbench", p, yaw, () =>
        {
            float L = 1.5f, Z = .70f, y = .88f, sx = 1.16f, sw = .46f, sd = .42f; float cx = sx - sw / 2; B("cabG", -L + .05f, cx, .10f, .845f, -Z + .10f, Z - .10f, .003f); B("cabG", cx, L - .05f, .10f, .66f, -Z + .10f, Z - .10f, .003f); foreach (int s in new[] { -1, 1 }) k.Box("cabG", cx, L - .05f, .66f, .845f, s > 0 ? Z - .12f : -Z + .10f, s > 0 ? Z - .10f : -Z + .12f, "010011"); k.Box("cabG", L - .07f, L - .05f, .66f, .845f, -Z + .10f, Z - .10f, "110000");
            k.Box("dark", -L + .10f, L - .10f, 0, .10f, -Z + .16f, Z - .16f, "110011"); foreach (int s in new[] { -1, 1 }) At(Vector3.zero, s > 0 ? 180 : 0, () => { for (int i = 0; i < 4; i++) D_Front(i % 2 == 0 ? "ivory" : "cabG", -1.42f + i * .71f, -.71f + i * .71f, -Z + .10f, i % 2 == 0); });
            B("D_epoxy", -L, sx - sw / 2, y - .035f, y, -Z, Z, .006f); B("D_epoxy", sx + sw / 2, L, y - .035f, y, -Z, Z, .006f); foreach (int s in new[] { -1, 1 }) B("D_epoxy", sx - sw / 2, sx + sw / 2, y - .035f, y, s < 0 ? -Z : sd / 2, s < 0 ? -sd / 2 : Z, .002f); D_Basin(sx, 0, sw, sd, y, .20f); D_Tap(V(sx, y, sd / 2 + .06f), 0);
            // 시약 선반: 기둥 둘, 선반 둘, 아래 콘센트 띠와 가스 콕
            foreach (float x in new[] { -1.38f, .74f }) B("lgrey", x - .02f, x + .02f, y, 1.62f, -.05f, .05f, .003f); B("lgrey", -1.40f, .76f, y, y + .11f, -.06f, .06f, .004f); foreach (float yy in new[] { 1.22f, 1.50f }) { B("white", -1.40f, .76f, yy, yy + .018f, -.14f, .14f, .003f); foreach (int s in new[] { -1, 1 }) k.Tube("chrome", .004f, 5, 1, V(-1.40f, yy + .05f, s * .135f), V(.76f, yy + .05f, s * .135f)); foreach (float x in new[] { -1.38f, .74f }) foreach (int s in new[] { -1, 1 }) k.Box("lgrey", x - .006f, x + .006f, yy + .018f, yy + .056f, s * .135f - .006f, s * .135f + .006f, "110111"); } B("lgrey", -1.40f, .76f, 1.60f, 1.63f, -.05f, .05f, .003f);
            foreach (int s in new[] { -1, 1 }) At(Vector3.zero, s > 0 ? 180 : 0, () =>
            {
                foreach (float x in new[] { -.95f, -.1f }) { float q = s > 0 ? -x - .62f : x; k.Box("white", q - .06f, q + .06f, y + .03f, y + .085f, -.0625f, -.0605f, "000010"); foreach (int e in new[] { -1, 1 }) k.Box("dark", q + e * .028f - .010f, q + e * .028f + .010f, y + .048f, y + .068f, -.0635f, -.0630f, "000010"); }
                foreach (float x in new[] { -.52f, .30f }) { float q = s > 0 ? -x - .62f : x; k.Cyl("gold", V(q, y, -.16f), .016f, .05f, 8); k.Tube("gold", .007f, 6, 1, V(q, y + .042f, -.16f), V(q, y + .048f, -.235f)); k.Box("orange", q - .022f, q + .022f, y + .050f, y + .066f, -.167f, -.153f); }
            });
            k.ColB(-L, L, 0, y, -Z, Z); k.ColB(-1.4f, .76f, y, 1.63f, -.14f, .14f);
        });
        // 흄후드 (벽 앞, 폭 1.5). sash = 유리문 열린 높이
        static void D_Hood(Vector3 p, float yaw, float sash = .35f) => I("d_hood_" + F1(sash), p, yaw, () =>
        {
            float w = .75f, d = .84f, y = .88f, h = 2.32f; B("cabB", -w + .02f, w - .02f, .10f, .85f, -d + .08f, 0, .003f); k.Box("dark", -w + .06f, w - .06f, 0, .10f, -d + .14f, 0, "110010"); D_Front("ivory", -w + .03f, 0, -d + .08f, false); D_Front("yellow", 0, w - .03f, -d + .08f, false); B("D_epoxy", -w, w, y - .035f, y, -d, 0, .006f);
            foreach (int s in new[] { -1, 1 }) B("lgrey", s > 0 ? w - .09f : -w, s > 0 ? w : -w + .09f, y, h, -d + .03f, 0, .006f); B("lgrey", -w, w, 2.02f, h, -d + .03f, 0, .006f); k.Box("ivory", -w + .09f, w - .09f, y, 2.02f, -.07f, -.06f, "000010"); for (int i = 0; i < 3; i++) k.Box("gi", -w + .13f, w - .13f, .99f + i * .42f, 1.005f + i * .42f, -.0712f, -.0706f, "000010");
            float b = y + sash; k.Box("glassD", -w + .09f, w - .09f, b, Mathf.Min(2.02f, b + .80f), -d + .07f, -d + .076f, "000011"); B("steel", -w + .085f, w - .085f, b - .02f, b + .015f, -d + .045f, -d + .085f, .003f); if (b + .8f < 2.02f) B("steel", -w + .085f, w - .085f, b + .785f, b + .815f, -d + .06f, -d + .085f, .003f); B("steel", -w + .085f, w - .085f, y, y + .02f, -d + .02f, -d + .07f, .003f);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) k.Cyl2(new[] { "red", "blue", "yellow" }[i], V(s * (w - .045f), 1.02f + i * .085f, -d + .03f), Vector3.back, .020f, .022f, 8); B("white", .30f, .60f, 2.10f, 2.24f, -d + .015f, -d + .032f, .004f); k.Box("off", .33f, .47f, 2.14f, 2.20f, -d + .0145f, -d + .0148f, "000010"); k.Cyl2("red", V(.53f, 2.17f, -d + .015f), Vector3.back, .012f, .004f, 8); k.Cyl("lgrey", V(0, h, -.36f), .15f, 2.75f - h, 14); k.Cyl("steel", V(0, h, -.36f), .175f, .03f, 14);
            k.ColB(-w, w, 0, y, -d, 0); k.ColB(-w, w, b, h, -d + .03f, 0); k.ColB(-w, w, y, b, -.1f, 0);
        });
        // 유리문 시약장 (폭 .9 높이 1.92)
        static void D_GlassCab(Vector3 p, float yaw, int kind) => I("d_glasscab_" + kind, p, yaw, () =>
        {
            float w = .45f, d = .42f, h = 1.92f; B("cabG", -w, w, .04f, .86f, -d, 0, .003f); D_Front("cabG", -w + .006f, w - .006f, -d, false); foreach (int s in new[] { -1, 1 }) B("cabG", s > 0 ? w - .02f : -w, s > 0 ? w : -w + .02f, .86f, h, -d, 0, .002f); B("cabG", -w, w, h - .03f, h, -d, 0, .002f); k.Box("cabG", -w, w, .86f, h, -.005f, -.003f, "000010"); var q = new System.Random(kind * 13 + 4);
            for (int i = 0; i < 3; i++) { float y = .86f + i * .345f; if (i > 0) B("white", -w + .02f, w - .02f, y - .012f, y, -d + .04f, -.01f, .002f); for (int j = 0; j < 8; j++) { if (q.NextDouble() < .16 + kind * .10) continue; float x = -w + .075f + j * .10f; int t = q.Next(7); var c = V(x, y, -.15f - j % 2 * .11f); if (t < 5) D_ReagentG(c, t); else if (t == 5) k.Lathe("D_gl", c, 9, P(0, .001f), P(.040f, .001f), P(.044f, .01f), P(.015f, .09f), P(.014f, .125f), P(.018f, .13f)); else k.Lathe("D_gl", c, 9, P(0, .001f), P(.038f, .002f), P(.040f, .105f), P(.043f, .11f)); } }
            foreach (int s in new[] { -1, 1 }) { float a = s < 0 ? -w + .004f : .002f, e = s < 0 ? -.002f : w - .004f, z0 = -d - .016f; B("cabG", a, a + .035f, .865f, h - .004f, z0, -d, .002f); B("cabG", e - .035f, e, .865f, h - .004f, z0, -d, .002f); B("cabG", a + .035f, e - .035f, .865f, .895f, z0, -d, .002f); B("cabG", a + .035f, e - .035f, h - .04f, h - .004f, z0, -d, .002f); k.Box("glassD", a + .035f, e - .035f, .895f, h - .04f, -d - .009f, -d - .006f, "000011"); B("steel", s * .02f - .006f, s * .02f + .006f, 1.30f, 1.42f, -d - .034f, -d - .014f, .003f); }
            k.Box("yellow", -.36f, -.22f, 1.62f, 1.72f, -d - .0104f, -d - .0098f, "000010"); k.Col(V(0, h / 2, -d / 2), V(2 * w, h, d));
        });
        // 초저온 냉동고. 표시등 하나만 살아 있다
        static void D_Freezer(Vector3 p, float yaw) => I("d_freezer", p, yaw, () =>
        {
            float w = .44f, d = .82f, h = 1.96f; B("white", -w, w, .10f, h, -d + .09f, 0, .012f); B("white", -w + .004f, w - .004f, .42f, h - .20f, -d, -d + .084f, .014f); B("dgrey", -w + .01f, w - .01f, h - .19f, h - .01f, -d + .02f, -d + .092f, .006f); k.Box("off", -.20f, .06f, h - .145f, h - .055f, -d + .0192f, -d + .0196f, "000010"); k.Box("ledR", .13f, .145f, h - .106f, h - .094f, -d + .0190f, -d + .0196f, "000010"); B("dgrey", -w + .02f, w - .02f, .12f, .40f, -d + .06f, -d + .092f, .004f); for (int i = 0; i < 8; i++) k.Box("gi", -w + .06f, w - .06f, .15f + i * .03f, .162f + i * .03f, -d + .0592f, -d + .0596f, "000010");
            B("steel", w - .12f, w - .08f, .95f, 1.22f, -d - .055f, -d - .03f, .006f); foreach (float y in new[] { .97f, 1.20f }) B("steel", w - .115f, w - .085f, y - .012f, y + .012f, -d - .04f, -d, .003f); foreach (int a in new[] { -1, 1 }) foreach (float z in new[] { -.1f, -d + .18f }) k.Cyl2("rubber", V(a * (w - .08f) - .015f, .05f, z), Vector3.right, .05f, .03f, 8); D_Im("cuesheet", V(-.19f, 1.45f, -d - .0015f), Vector3.right, Vector3.up, .21f, .297f); k.Col(V(0, h / 2, -d / 2), V(2 * w, h, d));
        });
        // 비상 샤워와 눈 씻는 그릇 (벽 앞)
        static void D_EmShower(Vector3 p, float yaw) => I("d_emshower", p, yaw, () =>
        {
            k.Tube("green", .024f, 8, 1, V(0, .01f, -.14f), V(0, 2.16f, -.14f)); k.Cyl("green", V(0, 0, -.14f), .10f, .012f, 12); k.Tube("green", .020f, 8, 3, V(0, 2.14f, -.14f), V(0, 2.23f, -.18f), V(0, 2.25f, -.42f), V(0, 2.23f, -.60f), V(0, 2.14f, -.64f)); k.Lathe("yellow", V(0, 2.04f, -.64f), 16, P(0, 0), P(.12f, 0), P(.125f, .012f), P(.05f, .085f), P(.022f, .12f)); k.Tube("steel", .005f, 5, 1, V(.10f, 2.23f, -.46f), V(.10f, 1.62f, -.46f)); k.Bar("steel", V(0, 2.245f, -.46f), V(.12f, 2.23f, -.46f), .012f, .012f, .002f); k.Sweep("red", K2.Circle(.007f, 5), new List<Vector3> { V(.04f, 1.52f, -.46f), V(.16f, 1.52f, -.46f), V(.10f, 1.62f, -.46f) }, true, 80, Vector3.forward, true);
            k.Tube("green", .018f, 7, 1, V(0, .86f, -.14f), V(0, .86f, -.34f)); k.Lathe("yellow", V(0, .86f, -.40f), 16, P(0, 0), P(.05f, .004f), P(.14f, .055f), P(.15f, .07f), P(.142f, .072f), P(.05f, .02f), P(0, .016f)); foreach (int s in new[] { -1, 1 }) { k.Cyl("chrome", V(s * .04f, .875f, -.40f), .008f, .075f, 6); k.Cyl("green", V(s * .04f, .945f, -.40f), .017f, .014f, 8); } k.RBox("yellow", V(.17f, .90f, -.40f), V(.07f, .012f, .11f), .003f); k.ColB(-.12f, .12f, 0, 2.2f, -.5f, 0);
        });
        // 사람 뼈대 모형 (가운데, 앞 -z, 키 1.68, 바퀴 받침)
        static void D_Skeleton(Vector3 p, float yaw) => I("d_skeleton", p, yaw, () =>
        {
            string m = "D_bone"; void Bone(Vector3 a, Vector3 b, float r, float e) { k.Tube(m, r, 6, 1, a, b); foreach (var q in new[] { a, b }) k.RBox(m, q, V(e, e, e) * 2, e * .60f, 1); }
            for (int i = 0; i < 5; i++) At(Vector3.zero, i * 72 + 18, () => { k.Bar("dgrey", V(0, .07f, 0), V(0, .065f, -.28f), .035f, .025f, .004f); k.Cyl2("rubber", V(-.012f, .03f, -.28f), Vector3.right, .03f, .024f, 8); }); k.Cyl("chrome", V(0, .07f, .07f), .011f, .99f, 7); k.Tube("chrome", .011f, 6, 1, V(0, .07f, 0), V(0, .08f, .07f));
            // 머리뼈
            D_Sq(V(0, 1.575f, .012f), Quaternion.identity, V(.82f, 1, 1.02f), () => k.LatheA(m, Vector3.zero, 14, 60, new[] { P(0, -.075f), P(.055f, -.066f), P(.078f, -.03f), P(.088f, .012f), P(.082f, .052f), P(.052f, .086f), P(0, .098f) })); k.RBox(m, V(0, 1.515f, -.052f), V(.088f, .060f, .070f), .022f); k.RBox(m, V(0, 1.462f, -.046f), V(.084f, .030f, .078f), .013f);
            foreach (int s in new[] { -1, 1 }) { k.Bar(m, V(s * .045f, 1.465f, -.02f), V(s * .060f, 1.535f, .012f), .012f, .030f, .004f); k.Cyl2("gi", V(s * .031f, 1.560f, -.060f), V(0, 0, -1), .0185f, .0125f, 9); k.Bar(m, V(s * .048f, 1.536f, -.070f), V(s * .070f, 1.540f, .0f), .010f, .012f, .003f); } k.Box("gi", -.009f, .009f, 1.512f, 1.535f, -.0885f, -.0875f, "000010"); for (int i = 0; i < 8; i++) foreach (float y in new[] { 1.4715f, 1.4825f }) k.Box("white", -.030f + i * .0077f, -.0235f + i * .0077f, y, y + .0095f, -.0882f, -.0868f, "110010");
            // 등뼈
            for (int i = 0; i < 20; i++) { float t = i / 19f, y = Mathf.Lerp(1.02f, 1.455f, t), z = .045f + .022f * Mathf.Sin(t * 6.0f + .4f); k.RBox(m, V(0, y, z), V(.036f - .012f * t, .018f, .032f), .005f); k.Box(m, -.026f + .008f * t, .026f - .008f * t, y - .003f, y + .003f, z + .012f, z + .018f); k.Box(m, -.003f, .003f, y - .008f, y + .004f, z + .016f, z + .038f); }
            // 갈비뼈와 복장뼈, 빗장뼈, 어깨뼈
            for (int i = 0; i < 10; i++)
            {
                float t = i / 9f, y = Mathf.Lerp(1.375f, 1.135f, t), w = .075f + .058f * Mathf.Sin(Mathf.Clamp01(t * .8f + .22f) * 3.0f), dp = .060f + .030f * Mathf.Sin(Mathf.Clamp01(t * .7f + .2f) * 3.14f);
                foreach (int s in new[] { -1, 1 }) { var c = new List<Vector3>(); int n = i < 7 ? 7 : 5; for (int j = 0; j <= n; j++) { float a = j / 7f * 2.95f; c.Add(V(s * Mathf.Max(.010f, Mathf.Sin(a) * w), y - .060f * Mathf.Sin(a * .5f) * (j / 7f) + (j > 5 ? .012f * (j - 5) : 0), -.005f + Mathf.Cos(a) * dp)); } k.Sweep(m, K2.Circle(.0055f, 4), c, true, 80, null, false, false, true); }
            }
            k.RBox(m, V(0, 1.285f, -.072f), V(.026f, .155f, .010f), .004f); foreach (int s in new[] { -1, 1 }) { k.Tube(m, .0065f, 5, 3, V(s * .012f, 1.372f, -.066f), V(s * .075f, 1.390f, -.052f), V(s * .155f, 1.398f, .0f)); k.Quad(m, V(s * .06f, 1.385f, .088f), V(s * .145f, 1.395f, .06f), V(s * .085f, 1.235f, .094f), V(s * .06f, 1.385f, .088f)); k.Quad(m, V(s * .085f, 1.235f, .094f), V(s * .145f, 1.395f, .06f), V(s * .06f, 1.385f, .088f), V(s * .06f, 1.385f, .088f)); }
            // 골반
            foreach (int s in new[] { -1, 1 }) { D_Sq(V(s * .072f, .985f, .018f), Quaternion.Euler(-12, s * 34, s * -22), V(.75f, 1, .20f), () => k.LatheA(m, Vector3.zero, 10, 60, new[] { P(0, -.066f), P(.052f, -.048f), P(.078f, .0f), P(.064f, .050f), P(0, .072f) })); k.Bar(m, V(s * .075f, .935f, -.012f), V(s * .008f, .925f, -.045f), .018f, .018f, .004f); } k.RBox(m, V(0, .985f, .052f), V(.065f, .085f, .030f), .010f);
            foreach (int s in new[] { -1, 1 })
            {   // 팔, 다리
                Bone(V(s * .168f, 1.385f, .0f), V(s * .198f, 1.095f, .012f), .0095f, .019f); foreach (int q in new[] { -1, 1 }) k.Tube(m, .006f, 5, 1, V(s * .200f + q * .010f, 1.075f, .010f), V(s * .222f + q * .011f, .845f, -.025f)); k.Box(m, s * .223f - .018f, s * .223f + .018f, .81f, .84f, -.037f, -.019f); for (int f = 0; f < 4; f++) { float x = s * .226f + (f - 1.5f) * .010f; k.Tube(m, .0036f, 4, 1, V(x, .812f, -.028f), V(x, .755f, -.034f), V(x, .690f - Mathf.Abs(f - 1.4f) * .006f, -.044f)); } k.Tube(m, .0040f, 4, 1, V(s * .208f, .815f, -.034f), V(s * .196f, .775f, -.052f), V(s * .200f, .735f, -.060f));
                Bone(V(s * .105f, .930f, .005f), V(s * .085f, .525f, -.004f), .0125f, .025f); k.RBox(m, V(s * .084f, .530f, -.034f), V(.034f, .036f, .014f), .006f); k.Tube(m, .0105f, 6, 1, V(s * .080f, .500f, .0f), V(s * .078f, .135f, .012f)); k.Tube(m, .0055f, 5, 1, V(s * .104f, .485f, .010f), V(s * .100f, .135f, .018f)); k.RBox(m, V(s * .084f, .122f, .012f), V(.050f, .036f, .050f), .012f); k.RBox(m, V(s * .084f, .098f, .040f), V(.036f, .034f, .058f), .012f); for (int f = 0; f < 5; f++) k.Tube(m, .0046f, 4, 1, V(s * (.072f + f * .007f), .106f, -.010f), V(s * (.066f + f * .011f), .096f, -.075f), V(s * (.064f + f * .013f), .086f, -.138f + f * .006f));
            }
            k.ColB(-.26f, .26f, 0, 1.68f, -.2f, .2f);
        });
        // 벽 고리에 걸린 흰 가운들 (벽 앞, 폭 1.5)
        static void D_Coats(Vector3 p, float yaw) => I("d_coats", p, yaw, () => { B("orwood", -.75f, .75f, 1.66f, 1.78f, -.025f, 0, .004f); for (int i = 0; i < 6; i++) { float x = -.62f + i * .248f; k.Tube("chrome", .006f, 5, 2, V(x, 1.74f, -.02f), V(x, 1.71f, -.075f), V(x, 1.745f, -.095f)); if (i is 0 or 2 or 3 or 5) At(V(x, 1.69f, -.095f), i * 13 % 17 - 8, () => D_Garment(i == 3 ? "D_blank" : "cloth", .80f + i % 2 * .05f)); } }, 0, 0, false);
        // 창 앞 낮은 실험대 (윗면 .81)
        static void D_SideBench(Vector3 p, float yaw, float w = 1.6f) => I("d_sidebench_" + F1(w), p, yaw, () => { B("D_epoxy", -w / 2, w / 2, .775f, .81f, -.62f, 0, .006f); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -.05f, -.57f }) B("lgrey", s * (w / 2 - .04f) - .02f, s * (w / 2 - .04f) + .02f, 0, .775f, z - .02f, z + .02f, .003f); B("lgrey", -w / 2 + .05f, w / 2 - .05f, .18f, .20f, -.56f, -.06f, .003f); k.ColB(-w / 2, w / 2, 0, .81f, -.62f, 0); });
        static void D_Tank(Vector3 p, float yaw) => I("d_tank", p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 }) { k.Box("D_gl", s * .44f - .003f, s * .44f + .003f, .01f, .42f, -.18f, .18f, "110000"); k.Box("D_gl", -.44f, .44f, .01f, .42f, s * .18f - .003f, s * .18f + .003f, "000011"); foreach (float y in new[] { .005f, .425f }) { B("dark", -.45f, .45f, y - .005f, y + .012f, s * .185f - .008f, s * .185f + .008f, .002f); B("dark", s * .445f - .008f, s * .445f + .008f, y - .005f, y + .012f, -.185f, .185f, .002f); } }
            k.Box("khaki", -.43f, .43f, .004f, .045f, -.175f, .175f, "000111"); foreach (var (x, z, q) in new[] { (-.22f, .03f, .07f), (.12f, -.05f, .05f), (.26f, .07f, .06f) }) k.RBox("stone", V(x, .045f + q * .4f, z), V(q * 2, q * 1.3f, q * 1.6f), q * .4f); B("white", -.40f, .10f, .437f, .475f, -.06f, .06f, .010f); foreach (float x in new[] { -.36f, .06f }) k.Box("white", x - .01f, x + .01f, .432f, .440f, -.19f, .19f);
        }, 0, 0, false);

        static void Kind_sci(Room r)
        {
            float W = r.W, D = r.D, H = 2.75f, F = TK, RR = W - TK, BB = D - TK, ty = .881f; float[] xs = { 3.35f, 7.95f, 12.75f, 17.35f }, zs = { 5.15f, 9.15f };
            // 앞: 칠판, 시범대, 시계
            Chalkboard(V(10.5f, 1.52f, F), 180, 4.2f, 0); Clock(V(10.5f, 2.42f, F), 180, 3.35f); RollScreen(V(10.5f, H - .12f, F + .02f), 180, 2.4f); Projector(V(10.5f, H, 3.6f), 180);
            At(V(10.5f, 0, 1.95f), 180, () => I("d_demobench", Vector3.zero, 0, () =>
            {
                float L = 1.35f, sx = -1.02f, sw = .42f, sd = .36f, y = .88f; k.Box("ivory", -L + .04f, L - .04f, .10f, .845f, -.34f, .30f, "110011"); k.Box("dark", -L + .1f, L - .1f, 0, .1f, -.28f, .26f, "110011"); for (int i = 0; i < 4; i++) B("maple", -L + .06f + i * .645f, -L + .675f + i * .645f, .12f, .82f, -.358f, -.338f, .003f);
                B("D_epoxy", sx + sw / 2, L, y - .035f, y, -.42f, .38f, .006f); B("D_epoxy", -L, sx - sw / 2, y - .035f, y, -.42f, .38f, .006f); foreach (int s in new[] { -1, 1 }) B("D_epoxy", sx - sw / 2, sx + sw / 2, y - .035f, y, s < 0 ? -.42f : sd / 2, s < 0 ? -sd / 2 : .38f, .002f); D_Basin(sx, 0, sw, sd, y, .18f); D_Tap(V(sx, y, sd / 2 + .05f), 0); At(Vector3.zero, 180, () => { for (int i = 0; i < 4; i++) D_Front(i % 2 == 0 ? "cabG" : "ivory", -L + .05f + i * .645f, -L + .69f + i * .645f, -.30f, i % 2 == 1); }); k.ColB(-L, L, 0, y, -.42f, .38f);
            }));
            D_Scope(V(9.55f, ty, 1.95f), 20); D_Erlen(V(10.45f, ty, 2.16f), "D_liqO"); D_Beaker(V(10.62f, ty, 2.05f), null, .05f); D_TubeRack(V(10.95f, ty, 1.80f), 190); BookPile(V(10.02f, ty, 1.86f), 200, 3); D_Lay("paper", V(10.45f, ty, 1.80f), 186, .21f, .297f); D_Stool(V(11.0f, 0, 1.12f), 0); Bin(V(12.45f, 0, .95f), 1);
            // 섬 실험대와 걸상
            for (int j = 0; j < 2; j++) for (int i = 0; i < 4; i++)
                {
                    var c = V(xs[i], 0, zs[j]); int q = j * 4 + i; bool packed = q is 3 or 4; float S = i < 2 ? 1 : -1; D_LabBench(c, i < 2 ? 0 : 180);
                    for (int s = -1; s <= 1; s += 2) for (int n = 0; n < 3; n++) { if (q == 6 && n == 1 && s < 0) D_Stool(c + V(.38f, .165f, -1.12f), 0, "lBlack", .62f, 86); else if (!(packed && n == 1) && Ch(.86f)) D_Stool(c + V(S * (-1.05f + n * .78f) + Rf(-.06f, .06f), 0, s * (.94f + Rf(-.02f, .06f))), Rf(0, 360)); }
                    int fv = packed ? 3 : q % 2; I("d_rackfill_" + fv, c, i < 2 ? 0 : 180, () => { var e = new System.Random(fv * 7 + 3); foreach (float y in new[] { 1.239f, 1.519f }) for (int n = 0; n < 9; n++) if (e.NextDouble() < (fv == 3 ? .15 : y > 1.4f ? .45 : .68)) { var b = V(-1.25f + n * .23f + (float)e.NextDouble() * .06f, y, -.05f + (float)e.NextDouble() * .10f); if (e.NextDouble() < .8) D_ReagentG(b, e.Next(5)); else if (e.NextDouble() < .5) D_Beaker(b, null, .036f); else D_Erlen(b); } }, 0, 0, false);
                    if (packed) { D_Box(c + V(S * -.95f, ty, -.42f), Rf(-9, 9)); D_Box(c + V(S * -.35f, ty, .45f), 180 + Rf(-9, 9), .44f, .30f, .34f); D_Box(c + V(S * .25f, ty, -.44f), Rf(-7, 7), .40f, .26f, .34f); Carton(c + V(S * -1.05f, ty, .44f), Rf(0, 20), .42f, .30f, .34f, true); continue; }
                    foreach (int s in new[] { -1, 1 })   // 자리마다 남은 기구 (다섯 가지 모습)
                    {
                        if (q == 6 && s < 0) continue; int v = (q * 2 + (s + 1) / 2) % 5; I("d_station_" + v, c, s < 0 ? 0 : 180, () =>
                        {
                            if (v != 3) D_TubeRack(V(-1.05f + v * .04f, ty, -.42f), v * 9 - 14); if (v is 0 or 2 or 3) D_Burner(V(-.60f, ty, -.36f)); if (v != 1) D_Beaker(V(-.17f, ty, -.38f), v == 2 ? "D_liqG" : null, v % 2 == 0 ? .05f : .036f); if (v != 4) D_Erlen(V(.15f, ty, -.35f), v == 1 ? "D_liqB" : null, v == 0 ? 1.2f : 1); if (v is 1 or 3) D_WashB(V(.74f, ty, -.48f)); if (v is 0 or 4) D_Scope(V(.48f, ty, -.46f), v * 5 - 9); if (v is 1 or 2 or 4) D_Lay("paper", V(v * .06f - .1f, ty, -.56f), v * 7 - 16, .21f, .297f); if (v is 2 or 3) BookPile(V(.44f, ty, -.46f), v * 11, 2); if (v is 1 or 4) D_Goggle(V(-.42f, ty, -.55f), 170 + v * 9);
                        }, 0, 0, false);
                    }
                }
            // 이야기: 하다 만 실험 + 깨진 플라스크
            { var c = V(xs[2], 0, zs[1]); D_Setup(c + V(.12f, ty, -.42f), 0); D_Lay("notes", c + V(.50f, ty, -.50f), 8, .20f, .19f); BookPile(c + V(.82f, ty, -.46f), 12, 2); D_Goggle(c + V(-.28f, ty, -.52f), 160); D_TubeRack(c + V(-.62f, ty, -.42f), 6); D_Shard(c + V(.25f, 0, -1.52f)); FloorStain(c + V(.28f, .0004f, -1.50f), 40, .8f, .7f, 1); }
            // 앞벽 왼쪽: 시약장, 뼈대 / 오른쪽: 도표, 가운, 보관장
            for (int i = 0; i < 3; i++) D_GlassCab(V(3.95f + i * .91f, 0, F), 180, i % 2); D_Skeleton(V(7.35f, 0, .72f), 168); D_Wall("goggle", V(7.35f, 2.15f, F), 180, .45f, .30f); D_Wall("chart", V(13.75f, 1.62f, F), 180, 1.36f, .80f); foreach (int s in new[] { -1, 1 }) At(V(13.75f, 1.62f + s * .41f, F), 180, () => B("walnut", -.70f, .70f, -.012f, .012f, -.022f, 0, .004f)); D_Coats(V(15.35f, 0, F), 180); CleanLocker(V(16.72f, 0, F), 180, "cabB"); Hide("가운 보관장", V(16.72f, 0, F + .29f), 0, V(16.72f, 0, F + 1.25f), 1.8f);
            D_Box(V(13.5f, 0, F + .30f), 176, .50f, .36f, .38f); D_Box(V(13.52f, .36f, F + .29f), 184, .46f, .30f, .34f); Carton(V(14.15f, 0, F + .28f), 172, .44f, .32f, .36f, true);
            // 오른쪽 벽: 냉동고, 샤워, 흄후드 둘, 시약장
            D_Freezer(V(RR, 0, 3.05f), 90); D_GlassCab(V(RR, 0, 4.15f), 90, 0); D_GlassCab(V(RR, 0, 5.06f), 90, 1); D_EmShower(V(RR, 0, 6.35f), 90); D_Wall("shower", V(RR, 1.72f, 6.75f), 90, .34f, .24f); k.Cyl("steel", V(RR - .64f, .0f, 6.35f), .10f, .003f, 12); D_Hood(V(RR, 0, 8.05f), 90, .35f); D_Hood(V(RR, 0, 9.62f), 90, .62f); At(V(RR, 0, 8.05f), 90, () => { D_Beaker(V(-.3f, ty, -.38f), "D_liqO", .05f); D_Reagent(V(.1f, ty, -.30f), 0); D_Reagent(V(.2f, ty, -.34f), 1); }); At(V(RR, 0, 9.62f), 90, () => { D_Erlen(V(.25f, ty, -.42f), null, 1.4f); D_TubeRack(V(-.2f, ty, -.45f), 12); });
            D_Wall("nofood", V(RR, 1.68f, 10.85f), 90, .40f, .36f); D_GlassCab(V(RR, 0, 11.75f), 90, 0); Extinguisher(V(RR - .16f, 0, 10.85f)); D_Poster("body2", V(RR, 1.62f, 1.75f), 90, .46f, .83f, "walnut"); WallStain(V(RR - .001f, 2.0f, 7.0f), 90, 1.2f, 1.3f, 0);
            // 안쪽 창 앞: 현미경 자리, 저울, 건조대
            for (int i = 0; i < 3; i++) At(V(4.557f + i * 5.943f, 0, BB - .12f), 0, () =>
            {
                D_SideBench(Vector3.zero, 0); if (i == 0) { D_Scope(V(-.5f, .811f, -.3f), 8); D_Scope(V(0, .811f, -.28f), -12); D_Scope(V(.52f, .811f, -.32f), 30); } else if (i == 1) { D_Balance(V(-.45f, .811f, -.28f), 4); D_Balance(V(.02f, .811f, -.30f), -6); D_Lay("omr", V(.36f, .811f, -.34f), 14, .12f, .27f); Battery(V(.60f, .835f, -.30f), 30); }
                else for (int n = 0; n < 5; n++) { if (n == 3) D_Beaker(V(-.55f + n * .24f, .811f, -.30f), null, .04f, true); else if (n % 2 == 0) D_Erlen(V(-.55f + n * .24f, .811f, -.28f), null, 1.2f); else D_Beaker(V(-.55f + n * .24f, .811f, -.30f), null, .05f); } Carton(V(-.4f, .20f, -.31f), 4, .46f, .30f, .36f); Carton(V(.25f, .20f, -.31f), -5, .40f, .26f, .34f, i == 2);
            });
            // 왼쪽 창 앞: 빈 어항, 화분
            At(V(F + .12f, 0, 4.9f), 270, () => { D_SideBench(Vector3.zero, 0, 1.4f); D_Tank(V(-.15f, .811f, -.31f), 0); D_WashB(V(.5f, .811f, -.3f)); }); Plant(V(.55f, 0, 11.45f), .85f); Plant(V(.60f, 0, 10.65f), .62f);
            // 천장, 바닥 흔적
            for (int i = 0; i < 4; i++) FloorStain(V(Rf(3, 18), .0005f, new[] { 3.4f, 7.15f, 7.2f, 11.2f }[i]), Rf(0, 360), Rf(.8f, 1.6f), Rf(.8f, 1.4f), 2 + i % 2); Papers(V(9.9f, 0, 7.1f), 6, 3.4f, .5f); Papers(V(5.6f, 0, 3.1f), 4, 1.2f, .5f); D_Crumple(V(12.2f, 0, 7.2f)); CeilStain(V(6.3f, H, 7.2f), 1.7f); CeilStain(V(15.1f, H, 10.6f), 1.2f); CeilHole(V(14.7f, H, 7.5f), 1);
        }
    }
}
