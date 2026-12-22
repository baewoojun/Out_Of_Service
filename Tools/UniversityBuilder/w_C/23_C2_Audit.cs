using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 606 대강당. 무대는 왼쪽(x=0), 객석은 오른쪽으로 갈수록 높아진다. 마지막 정기연주회가 끝난 그대로
namespace HanulBuild
{
    public static partial class Uni
    {
        const float cAH = 6.5f, cST = .90f, cRz0 = 1.90f, cRz1 = 14.30f, cRise = .125f, cRp = .90f;
        static Style Style_audit(Room r) => new() { wall = "C_fabD", lo = "C_trim", dado = 1.0f, rail = "C_trim", floor = "carpG", ceil = "dgrey", baseb = null, win = NightOf(r), frame = "C_brz", H = cAH, sill = .95f, head = 3.40f, lights = false, fcu = false, blinds = false };
        // 무대 앞선 (가운데가 앞으로 부푼다)
        static float C_Front(float z) { float u = (z - 8) / 6f; return 5.70f + (Mathf.Abs(u) < 1 ? .62f * (1 - u * u) : 0); }
        static float C_RowX(int i) => 8.20f + i * cRp;

        // 그랜드 피아노. 원점 = 건반 앞 가운데 바닥, 연주자는 -z 쪽에 앉는다. 뚜껑은 +x 쪽으로 열림
        static void C_Grand(Vector3 p, float yaw) => I("C_grand", p, yaw, () =>
        {
            var o = new[] { P(-.75f, .30f), P(.75f, .30f), P(.75f, .62f), P(.71f, .86f), P(.56f, 1.08f), P(.40f, 1.27f), P(.31f, 1.48f), P(.24f, 1.72f), P(.08f, 1.93f), P(-.20f, 2.04f), P(-.48f, 2.02f), P(-.68f, 1.88f), P(-.75f, 1.66f) };
            Vector2[] Ins(float d) { var c = P(-.14f, 1.05f); return o.Select(q => { var e = q - c; return c + P(e.x * (1 - d / .72f), e.y * (1 - d / .9f)); }).ToArray(); }
            C_Ext("C_piano", o, .64f, .655f); k.Sweep("C_piano", new[] { P(0, .64f), P(0, .985f), P(.022f, .985f), P(.022f, .64f) }, o.Select(q => V(q.x, 0, q.y)).ToArray(), true, 35, null, true); C_Ext("gold", Ins(.05f), .84f, .86f);
            for (int i = 0; i < 15; i++) { float x = -.62f + i * .078f; float z1 = x < -.2f ? 1.84f : Mathf.Lerp(1.72f, .72f, (x + .2f) / .70f); k.Bar("steel", V(x, .872f, .52f), V(x - .03f, .872f, z1), .006f, .004f, 0); }
            k.Box("dark", -.66f, .62f, .86f, .90f, .46f, .50f, "111111"); for (int i = 0; i < 3; i++) k.Bar("goldD", V(-.42f + i * .34f, .875f, .36f), V(-.45f + i * .26f, .875f, 1.55f - i * .30f), .035f, .02f, 0);
            // 건반 부분
            B("C_piano", -.75f, .75f, .64f, .715f, -.02f, .31f, .006f); foreach (int s in new[] { -1, 1 }) B("C_piano", s * .685f - .065f, s * .685f + .065f, .71f, .87f, -.02f, .31f, .012f); C_P("C_gloss", V(0, .7172f, .085f), Vector3.right, Vector3.forward, 1.235f, .16f, cKeys);
            k.Box("C_cush", -.62f, .62f, .716f, .7195f, .165f, .175f, "000110"); At(V(0, .80f, .215f), 0, () => B("C_piano", -.62f, .62f, -.09f, .09f, -.012f, .012f, .006f), 12); B("C_piano", -.75f, .75f, .86f, .985f, .25f, .32f, .006f);
            // 보면대와 악보
            At(V(0, .985f, .44f), 0, () => { k.RBox("C_piano", V(0, .13f, 0), V(.74f, .26f, .014f), .006f); k.Box("C_piano", -.37f, .37f, 0, .012f, -.05f, 0, "110110"); }, 16); At(V(.02f, 1.10f, .435f), 0, () => C_P("C_atlas", Vector3.zero, Vector3.right, Vector3.up, .42f, .296f, cScore), 16);
            // 앞 뚜껑(접힘)과 큰 뚜껑, 받침대
            At(V(-.75f, .995f, 0), 0, () => { C_Ext("C_piano", o.Select(q => q.y < .5f ? P(q.x + .75f, .55f) : q + P(.76f, .012f)), 0, .022f); B("C_piano", 0, 1.50f, .024f, .046f, .56f, .80f, .006f); }, 0, 36); k.Bar("C_piano", V(.52f, .96f, .98f), V(.30f, 1.74f, .98f), .022f, .022f, .004f);
            // 다리·페달
            foreach (var q in new[] { V(-.60f, 0, .42f), V(.60f, 0, .42f), V(-.34f, 0, 1.66f) }) { k.Lathe("C_piano", q + V(0, .07f, 0), 10, P(.035f, 0), P(.05f, .06f), P(.055f, .46f), P(.075f, .50f), P(.075f, .58f)); k.Cyl2("C_brass", q + V(-.016f, .035f, 0), Vector3.right, .035f, .032f, 9); }
            foreach (int s in new[] { -1, 1 }) k.Bar("C_piano", V(s * .07f, .64f, .42f), V(s * .10f, .13f, .42f), .03f, .03f, .004f); B("C_piano", -.15f, .15f, .06f, .14f, .36f, .48f, .008f); foreach (int s in new[] { -1, 0, 1 }) k.Box("C_brass", s * .07f - .016f, s * .07f + .016f, .06f, .075f, .27f, .37f, "111110");
            k.ColB(-.75f, .75f, 0, 1.0f, -.02f, 1.0f); k.ColB(-.75f, .32f, 0, 1.0f, 1.0f, 2.02f);
        });
        static void C_PianoBench(Vector3 p, float yaw) => I("C_pbench", p, yaw, () => { k.RBox("lBlack", V(0, .47f, 0), V(.76f, .08f, .36f), .025f, 2, V(0, .01f, 0)); B("C_piano", -.375f, .375f, .37f, .435f, -.175f, .175f, .005f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) B("C_piano", a * .34f - .024f, a * .34f + .024f, 0, .38f, b * .145f - .024f, b * .145f + .024f, .006f); k.ColB(-.38f, .38f, 0, .51f, -.18f, .18f); });
        // 팀파니(통북)
        static void C_Timp(Vector3 p, float yaw, float r) => I("C_timp" + F1(r), p, yaw, () =>
        {
            k.Lathe("goldD", Vector3.zero, 18, P(.06f, .24f), P(r * .55f, .30f), P(r * .88f, .46f), P(r * .99f, .74f)); k.Lathe("steel", Vector3.zero, 18, P(r * 1.0f, .735f), P(r * 1.07f, .74f), P(r * 1.07f, .785f), P(r * 1.0f, .80f)); k.Lathe("cream", Vector3.zero, 18, P(r * 1.0f, .798f), P(0, .800f));
            for (int i = 0; i < 6; i++) At(Vector3.zero, i * 60 + 20, () => { k.Tube("steel", .007f, 5, 1, V(0, .76f, r * 1.09f), V(0, .52f, r * 1.06f), V(0, .30f, r * .62f)); k.Box("steel", -.022f, .022f, .80f, .822f, r * 1.085f - .006f, r * 1.085f + .006f); });
            for (int i = 0; i < 3; i++) At(Vector3.zero, i * 120, () => { k.Bar("dark", V(0, .26f, .04f), V(0, .05f, r * 1.0f), .035f, .035f, .004f); k.Cyl2("rubber", V(-.015f, .035f, r * 1.0f), Vector3.right, .035f, .03f, 8); }); k.ColB(-r, r, 0, .8f, -r, r);
        });
        // 첼로 케이스 (벽에 기댐)
        static void C_Cello(Vector3 p, float yaw, float pitch = 0) => I("C_cello", p, yaw, () =>
        {
            var q = new[] { P(.001f, 0), P(.20f, .02f), P(.245f, .12f), P(.245f, .30f), P(.19f, .48f), P(.185f, .58f), P(.205f, .72f), P(.17f, .84f), P(.085f, .94f), P(.075f, 1.28f), P(.0f, 1.32f) }; var full = q.Concat(q.Reverse().Skip(1).Select(a => P(-a.x, a.y))).ToArray();
            k.At(Vector3.zero, Quaternion.Euler(-90, 0, 0), () => C_Ext("C_wine", full, -.03f, .10f)); k.At(Vector3.zero, Quaternion.Euler(-90, 0, 0), () => C_Ext("dark", full.Select(a => P(a.x * 1.03f, a.y * 1.004f)), .022f, .050f)); k.Tube("dark", .010f, 5, 2, V(0, .62f, -.10f), V(0, .66f, -.14f), V(0, .78f, -.14f), V(0, .82f, -.10f));
        }, pitch, 0, false);
        // 공연용 검은 짐 상자(바퀴)
        static void C_Flight(Vector3 p, float yaw, float w = 1.0f, float h = .72f, float d = .6f) => I($"C_flight_{F1(w)}_{F1(h)}", p, yaw, () =>
        {
            B("dark", -w / 2, w / 2, .11f, h, -d, 0, .004f); foreach (int s in new[] { -1, 1 }) { foreach (float y in new[] { .115f, h * .68f, h - .012f }) k.Box("steel", -w / 2 - .002f, w / 2 + .002f, y - .012f, y + .013f, s < 0 ? -d - .003f : -.02f, s < 0 ? -d + .02f : .001f, "111111"); k.Box("steel", s * w / 2 - .016f, s * w / 2 + .016f, .10f, h + .001f, -d - .0035f, -d + .016f, "110011"); k.RBox("chrome", V(s * w * .28f, h * .68f, -d - .006f), V(.07f, .09f, .012f), .003f); foreach (float z in new[] { -d + .09f, -.09f }) k.Cyl2("rubber", V(s * (w / 2 - .09f) - .018f, .045f, z), Vector3.right, .045f, .036f, 8); }
            k.Box("rubber", -.08f, .08f, h * .36f, h * .46f, -d - .004f, -d - .002f, "000010"); k.ColB(-w / 2, w / 2, 0, h, -d, 0);
        });
        // 축하 화환(3단). 앞 = -z
        static void C_Wreath(Vector3 p, float yaw, string rib = "white") => I("C_wreath_" + rib, p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 }) k.Bar("ply", V(s * .26f, 0, -.16f), V(s * .10f, 1.86f, .10f), .035f, .02f, .003f); k.Bar("ply", V(0, 0, .36f), V(0, 1.4f, .07f), .03f, .02f, .003f); k.Bar("ply", V(-.24f, .28f, -.12f), V(.24f, .28f, -.12f), .03f, .02f, .003f);
            (float y, float z, float r, int n)[] tier = { (1.58f, .03f, .24f, 15), (1.08f, -.05f, .27f, 17), (.60f, -.12f, .22f, 13) }; string[] fl = { "C_satin", "C_mustard", "C_wine", "cloth" };
            foreach (var (y, z, r, n) in tier) At(V(0, y, z), 0, () =>
            {
                k.Cyl2("C_moss", V(0, 0, .02f), Vector3.back, r * .98f, .05f, 14); for (int i = 0; i < n; i++) { float a = i * 2.4f, q = r * Mathf.Sqrt((i + .6f) / n); At(V(Mathf.Cos(a) * q, Mathf.Sin(a) * q, -.045f), 0, () => k.Lathe(fl[i * 7 % 4], Vector3.zero, 6, P(.045f, -.02f), P(.052f, .012f), P(.025f, .030f), P(0, .022f)), -80); }
                for (int i = 0; i < 9; i++) At(V(Mathf.Cos(i * .7f) * r * .96f, Mathf.Sin(i * .7f) * r * .96f, -.02f), 0, () => k.RBox("C_moss", V(0, .05f, 0), V(.05f, .15f, .006f), .002f), 14, i * 40 - 90);
            }, 10);
            foreach (int s in new[] { -1, 1 }) k.Bar(rib, V(s * .16f, 1.50f, -.06f), V(s * .25f, .34f, -.255f), .105f, .002f, 0); k.ColB(-.28f, .28f, 0, 1.8f, -.2f, .3f);
        });
        // 객석 한 줄 단 + 옆 난간
        static void C_Rake(float xe)
        {
            float Y(int i) => i * cRise; for (int i = 1; i < 10; i++)
            {
                float a = C_RowX(i) - .50f, b = i == 9 ? xe : C_RowX(i + 1) - .50f, y = Y(i); k.Box("carpG", a, b, y - cRise, y, cRz0, cRz1, "100100"); k.Box("C_trim", a, b, 0, y, cRz0, cRz1, i == 9 ? "010011" : "000011"); k.RB("C_brass", a - .004f, a + .03f, y - .012f, y + .003f, 7.48f, 8.72f, .002f); k.ColB(a, b, 0, y, cRz0, cRz1);
                foreach (float z in new[] { 7.47f, 8.73f }) k.Box("dark", a + .02f, a + .14f, y, y + .012f, z - .02f, z + .02f, "110111");
            }
            foreach (float z in new[] { cRz0 + .03f, cRz1 - .03f })
            {
                k.Tube("C_brass", .021f, 8, 1, V(C_RowX(2) - .3f, Y(2) + .45f, z), V(C_RowX(2) - .2f, Y(2) + .86f, z), V(C_RowX(9), Y(9) + .88f, z), V(xe - .03f, Y(9) + .88f, z)); k.Tube("iron", .009f, 5, 1, V(C_RowX(2) - .2f, Y(2) + .45f, z), V(C_RowX(9), Y(9) + .45f, z), V(xe - .03f, Y(9) + .45f, z));
                for (int i = 2; i < 10; i++) { float x = C_RowX(i) - .22f; k.Tube("iron", .014f, 6, 1, V(x, Y(i), z), V(x, Y(i) + .87f, z)); float a = C_RowX(i) - .5f, b = i == 9 ? xe : a + cRp; k.ColB(a, b, Y(i), Y(i) + .9f, z - .03f, z + .03f); }
            }
            // 뒤 난간과 내려가는 계단
            float yt = Y(9); foreach (var (a, b) in new[] { (cRz0 + .03f, 7.42f), (8.78f, cRz1 - .03f) }) { foreach (float h in new[] { .88f, .45f }) k.Tube(h > .5f ? "C_brass" : "iron", h > .5f ? .021f : .010f, 7, 1, V(xe - .04f, yt + h, a), V(xe - .04f, yt + h, b)); for (int i = 0; i <= 4; i++) k.Tube("iron", .014f, 6, 1, V(xe - .04f, yt, Mathf.Lerp(a, b, i / 4f)), V(xe - .04f, yt + .87f, Mathf.Lerp(a, b, i / 4f))); k.ColB(xe - .07f, xe, yt, yt + .9f, a, b); }
            for (int i = 0; i < 6; i++) { float y = yt - (i + 1) * yt / 7, x = xe + i * .27f; k.Box("carpG", x, x + .27f, 0, y, 7.45f, 8.75f, "010111"); k.RB("C_brass", x + .238f, x + .274f, y - .012f, y + .003f, 7.45f, 8.75f, .002f); k.ColB(x, x + .27f, 0, y, 7.45f, 8.75f); }
            foreach (float z in new[] { 7.42f, 8.78f }) { k.Tube("C_brass", .021f, 8, 1, V(xe - .04f, yt + .88f, z), V(xe + 1.62f, .16f + .86f, z), V(xe + 1.72f, .55f, z)); foreach (int i in new[] { 1, 3, 5 }) k.Tube("iron", .014f, 6, 1, V(xe + i * .27f + .13f, 0, z), V(xe + i * .27f + .13f, yt - (i + .5f) * yt / 7 + .80f, z)); for (int i = 0; i < 3; i++) k.ColB(xe + i * .54f, xe + (i + 1) * .54f, 0, yt + .85f - (i + .5f) * 2 * yt / 7, z - .03f, z + .03f); }
        }
        // 뒤쪽 위 조정실 (벽에서 튀어나온 상자, 유리 안에 장비)
        static void C_Control(float W)
        {
            float x0 = 19.25f, x1 = W - TK, y0 = 2.62f, y1 = 4.95f, a = 3.6f, b = 11.4f; k.Box("C_slat", x0, x1, y0, 3.36f, a, b, "100011"); k.Box("C_trim", x0, x1, y0 - .06f, y0, a - .03f, b + .03f, "101011"); k.Box("C_slat", x0, x1, 4.62f, y1, a, b, "100111"); foreach (float z in new[] { a, b }) k.Box("C_slat", x0, x1, 3.36f, 4.62f, z == a ? a : b - .12f, z == a ? a + .12f : b, "110011");
            int n = 5; for (int i = 0; i <= n; i++) { float z = Mathf.Lerp(a + .06f, b - .06f, i / (float)n); k.RB("C_trim", x0 - .02f, x0 + .10f, 3.34f, 4.64f, z - .04f, z + .04f, .006f); } foreach (float y in new[] { 3.36f, 4.62f }) k.RB("C_trim", x0 - .03f, x0 + .12f, y - .035f, y + .035f, a, b, .006f); k.Box("glassD", x0 + .04f, x0 + .05f, 3.38f, 4.60f, a + .1f, b - .1f, "110000");
            k.Box("carpG", x0 + .1f, x1, 3.0f, 3.02f, a + .1f, b - .1f, "000100"); k.Box("perf", x1 - .012f, x1 - .01f, 3.02f, 4.62f, a + .1f, b - .1f, "100000"); k.Box("ceilp", x0, x1, 4.60f, 4.61f, a, b, "001000"); for (int i = 0; i < 4; i++) FoldTable(V(x0 + .52f, 3.02f, 4.6f + i * 1.75f), 90, 1.6f, .6f);
            I("C_mixer", V(x0 + .50f, 3.75f, 5.6f), 90, () => { k.Sweep("dark", new[] { P(-.36f, 0), P(-.36f, .05f), P(.30f, .16f), P(.36f, .16f), P(.36f, 0) }, new[] { V(-.75f, 0, 0), V(.75f, 0, 0) }); for (int j = 0; j < 3; j++) C_P("C_atlas", V(-.49f + j * .49f, .111f, -.02f), Vector3.right, V(0, .11f, .66f), .46f, .46f, cCons); for (int j = 0; j < 12; j++) k.Box("white", -.68f + j * .124f, -.655f + j * .124f, .062f, .078f, -.31f + (j * 5 % 4) * .02f, -.27f + (j * 5 % 4) * .02f, "110110"); }, 0, 0, false);
            Monitor(V(x0 + .42f, 3.75f, 7.1f), 90); Monitor(V(x0 + .42f, 3.75f, 7.7f), 84); C_DeskLamp(V(x0 + .36f, 3.75f, 8.4f), 200); OChair(V(x0 + 1.15f, 3.02f, 5.8f), 100); OChair(V(x0 + 1.1f, 3.02f, 7.5f), 60);
            I("C_followspot", V(x0 + .55f, 3.02f, 11.0f), 94, () => { for (int i = 0; i < 3; i++) At(Vector3.zero, i * 120, () => k.Tube("iron", .014f, 6, 1, V(0, .75f, 0), V(0, 0, .28f))); At(V(0, .98f, 0), 0, () => { k.Cyl2("dark", V(0, 0, .42f), Vector3.back, .11f, .80f, 12); k.Cyl2("dark", V(0, 0, -.32f), Vector3.back, .135f, .12f, 12); k.Cyl2("lens", V(0, 0, -.441f), Vector3.back, .12f, .004f, 12); }, 8); k.Tube("iron", .014f, 6, 1, V(0, .72f, 0), V(0, .92f, 0)); }, 0, 0, false);
            k.Box("ledG", x1 - .02f, x1 - .013f, 4.18f, 4.20f, 9.1f, 9.14f, "100000"); foreach (float z in new[] { 4.6f, 7.5f, 10.4f }) k.Bar("iron", V(x0 + .1f, y0 - .07f, z), V(x1, y0 - .62f, z), .06f, .06f, .004f); k.ColB(x0, x1, y0, y1, a, b); for (int i = 0; i < 4; i++) Down(V(20.0f, y0 - .063f, 4.4f + i * 2.1f));
        }
        // 막 한 폭 (z 방향). x 자리에 z0~z1
        static void C_Tab(string m, float x, float z0, float z1, float y0, float y1, float fold = .16f, float dep = .06f, bool col = true) { C_Cur(m, V(x, 0, z0), V(x, 0, z1), y0, y1, fold, dep, 5); if (col) k.ColB(x - .06f, x + .06f, y0, Mathf.Min(y1, y0 + 2.2f), z0 + .05f, z1 - .05f); }
        static void C_Par(Vector3 p, float yaw, float pitch)
        {
            I("C_parclamp", p, 0, () => k.RBox("dark", V(0, -.04f, 0), V(.05f, .10f, .05f), .006f), 0, 0, false);
            I("C_par", p + V(0, -.26f, 0), yaw, () => { foreach (int s in new[] { -1, 1 }) k.Bar("dark", V(s * .125f, 0, 0), V(s * .125f, .16f, 0), .012f, .03f, .002f); k.Box("dark", -.13f, .13f, .15f, .165f, -.015f, .015f); k.Cyl2("dark", V(0, 0, .16f), Vector3.back, .105f, .30f, 12); k.Cyl2("lens", V(0, 0, -.1405f), Vector3.back, .095f, .003f, 12); foreach (int s in new[] { -1, 1 }) { k.Box("dark", s * .112f - .004f, s * .112f + .004f, -.10f, .10f, -.30f, -.12f); k.Box("dark", -.10f, .10f, s * .112f - .004f, s * .112f + .004f, -.26f, -.12f); } }, pitch, 0, false);
        }
        static void C_Stage(float W, float D)
        {
            float zb = D - TK; k.grain = 1; k.Slabs((x, y, c) => "C_stageF", V(TK, cST, zb), Vector3.back, Vector3.right, D - 2 * TK, 5.70f - TK, 2.40f, .165f, .002f, .10f, true, "dark", .002f); k.grain = 0; const int NF = 14; var fr = new List<Vector3>(); for (int i = 0; i <= NF; i++) { float z = Mathf.Lerp(2f, 14f, i / (float)NF); fr.Add(V(C_Front(z), 0, z)); }
            k.Flat(() => { for (int i = 0; i < NF; i++) k.Quad("C_stageF", V(5.70f, cST, fr[i].z), V(5.70f, cST, fr[i + 1].z), V(fr[i + 1].x, cST, fr[i + 1].z), V(fr[i].x, cST, fr[i].z), default, Vector3.up); });
            // 앞면: 나무 판, 코, 놋쇠 띠
            for (int i = -1; i <= NF; i++) { var a = i < 0 ? V(5.70f, 0, 1.86f) : fr[i]; var b = i == NF ? V(5.70f, 0, 14.06f) : fr[i + 1]; k.Quad("C_trim", V(a.x, 0, a.z), V(a.x, cST - .05f, a.z), V(b.x, cST - .05f, b.z), V(b.x, 0, b.z), default, Vector3.right); k.Bar("C_stgV", a + V(.005f, cST - .04f, 0), b + V(.005f, cST - .04f, 0), .075f, .082f, .01f); k.Bar("C_brass", a + V(.004f, .12f, 0), b + V(.004f, .12f, 0), .02f, .035f, 0); if (i >= 0 && i < NF) k.Bar("C_slat", a + V(.004f, .16f, 0), a + V(.004f, cST - .08f, 0), .05f, .03f, 0); }
            k.ColB(TK, 5.72f, 0, cST, TK, zb); for (int i = 0; i < 4; i++) { float a = 2.6f + i * .75f, x = C_Front(a) - .02f; k.ColB(5.7f, x, 0, cST, a, 16 - a); }
            // 양옆 계단
            foreach (var (z0, z1) in new[] { (.12f, 1.86f), (14.06f, 15.50f) }) { for (int i = 0; i < 4; i++) { float y = cST - (i + 1) * .18f, x = 5.70f + i * .29f; k.Box("C_stageF", x, x + .29f, 0, y, z0, z1, "010111"); k.RB("C_stgV", x + .25f, x + .30f, y - .03f, y + .004f, z0, z1, .006f); k.ColB(x, x + .29f, 0, y, z0, z1); } k.Box("C_trim", 5.69f, 5.70f, 0, cST, z0, z1, "010000"); k.RB("C_stgV", 5.66f, 5.71f, cST - .03f, cST + .004f, z0, z1, .006f); }
            k.Box("C_trim", 5.69f, 5.70f, 0, cST, 15.50f, zb, "010000");
            // 무대 테두리 벽
            float px0 = 4.35f, px1 = 4.60f; foreach (var (a, b) in new[] { (TK, 2.90f), (13.10f, zb) }) { k.Box("C_slat", px0, px1, cST, cAH, a, b, "010011"); k.Box("dark", px0 - .001f, px0, cST, cAH, a, b, "100000"); k.ColB(px0, px1, cST, 5f, a, b); for (int i = 0; i < 9; i++) { float z = Mathf.Lerp(a + .14f, b - .14f, i / 8f); k.Box("C_stgV", px1, px1 + .035f, cST + .12f, cAH - .22f, z - .05f, z + .05f, "010011"); } k.Box("C_trim", px1, px1 + .05f, cST, cST + .12f, a, b, "010111"); }
            k.Box("C_slat", px0, px1, 5.10f, cAH, 2.90f, 13.10f, "111000"); foreach (float z in new[] { 2.90f, 13.10f }) k.RB("C_brass", px0 - .02f, px1 + .07f, cST, 5.17f, z - .06f, z + .06f, .012f); k.RB("C_brass", px0 - .02f, px1 + .07f, 5.05f, 5.17f, 2.84f, 13.16f, .012f); k.RB("C_trim", px1 - .01f, px1 + .10f, cAH - .22f, cAH - .02f, TK, zb, .012f);
            C_P("C_atlas", V(px1 + .075f, 5.72f, 8), Vector3.forward, Vector3.up, 7.3f, .80f, cBanAud); k.Box("maroon", px1 + .05f, px1 + .073f, 5.32f, 6.12f, 4.35f, 11.65f, "011111");
            // 막: 왼쪽은 걷혔고 오른쪽은 반쯤 닫히다 말았다
            const float cx = 4.12f; C_Tab("C_velvet", cx, 2.55f, 4.15f, cST + .02f, 5.35f, .125f, .075f); C_Tab("C_velvet", cx, 10.55f, 13.45f, cST + .02f, 5.35f, .165f, .070f); C_Tab("C_velvet", cx + .15f, 2.8f, 13.2f, 4.32f, 5.35f, .21f, .045f, false); k.Box("C_brass", cx + .12f, cx + .18f, 4.325f, 4.35f, 2.9f, 13.1f, "110011"); k.Tube("iron", .025f, 6, 1, V(cx, 5.36f, .3f), V(cx, 5.36f, D - .3f));
            // 뒷막, 다리막, 반사판
            C_Cur("C_masking", V(.62f, 0, TK + .05f), V(.62f, 0, zb - .05f), cST + .01f, 5.9f, .24f, .05f, 4); k.ColB(TK, .68f, cST, 3, TK, zb); C_Cur("C_masking", V(.75f, 0, zb - .42f), V(4.3f, 0, zb - .42f), cST + .01f, 4.2f, .24f, .05f, 4);
            foreach (float z in new[] { 2.45f, 13.75f }) { C_Tab("C_masking", 2.35f, z - .7f, z + .7f, cST + .01f, cST + 4.6f, .17f, .05f); k.Tube("iron", .02f, 6, 1, V(2.35f, cST + 4.61f, z - .9f), V(2.35f, cST + 4.61f, z + .9f)); foreach (int s in new[] { -1, 1 }) k.Tube("steel", .005f, 4, 1, V(2.35f, cST + 4.61f, z + s * .6f), V(2.35f, cAH, z + s * .6f)); }
            for (int i = 0; i < 6; i++) { float z = 4.35f + i * 1.46f; I("C_shell", V(1.0f + (i % 2 == 0 ? 0 : .05f), cST, z), 270 + (i % 2 == 0 ? 7 : -7), () => { B("C_slat", -.69f, .69f, .16f, 3.55f, -.05f, 0, .008f); foreach (int s in new[] { -1, 0, 1 }) B("C_stgV", s * .46f - .15f, s * .46f + .15f, .30f, 3.42f, -.085f, -.045f, .012f); foreach (int s in new[] { -1, 1 }) B("dark", s * .5f - .03f, s * .5f + .03f, 0, .18f, -.20f, .16f, .004f); k.ColB(-.7f, .7f, 0, 3.4f, -.1f, .1f); }); }
            // 합창 단(3단)
            for (int j = 0; j < 3; j++) I("C_riser" + j, V(1.22f, cST, 6.3f + j * 1.85f), 0, () => { for (int i = 0; i < 3; i++) { float x0 = i * .42f, h = .60f - i * .20f; k.RB("ply", x0, x0 + .42f, h - .03f, h, .01f, 1.84f, .004f); k.Box("dark", x0 + .405f, x0 + .415f, 0, h - .03f, .03f, 1.82f, "010000"); if (j == 2) k.Box("dark", x0 + .01f, x0 + .41f, 0, h - .03f, 1.81f, 1.82f, "000001"); if (j == 0) k.Box("dark", x0 + .01f, x0 + .41f, 0, h - .03f, .02f, .03f, "000010"); k.ColB(x0, x0 + .42f, 0, h, 0, 1.85f); } });
            // ── 연주 자리 ──
            C_Grand(V(2.95f, cST, 4.35f), 6); C_PianoBench(V(2.88f, cST, 3.78f), -4); var pod = V(3.50f, cST, 8.95f); k.RBox("carpR", pod + V(0, .09f, 0), V(.90f, .18f, .95f), .012f); k.ColB(pod.x - .45f, pod.x + .45f, cST, cST + .18f, pod.z - .47f, pod.z + .47f); C_Stand(pod + V(-.28f, .18f, 0), 90, 1);
            for (int i = 0; i < 6; i++) { var q = V(2.62f + Mathf.Pow(Mathf.Abs(i - 2.3f) / 3.2f, 2) * .62f, cST, 7.15f + i * .78f); var d = (pod - q).normalized; float yw = Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg; if (i != 4) FoldChair(q, yw + Rf(-10, 10)); if (i == 0 || i == 1) C_Stand(q + d * .55f, yw, i); }
            C_Stand(V(2.95f, cST, 10.2f), 25, 1, true); for (int i = 0; i < 8; i++) At(V(Rf(2.9f, 4.9f), cST + .003f + i * .0003f, Rf(7.0f, 11.0f)), Rf(0, 360), () => C_P("C_atlas", Vector3.zero, Vector3.right, Vector3.forward, .42f, .296f, cScore)); C_Timp(V(2.98f, cST, 12.0f), 20, .34f); C_Timp(V(3.05f, cST, 12.85f), 70, .30f);
            Lectern(V(5.45f, cST, 11.55f), 90, "walnut"); I("C_bouquet", V(2.70f, cST + .575f, 3.80f), 60, () => { k.Lathe("paper1", Vector3.zero, 9, P(.02f, 0), P(.03f, .10f), P(.11f, .32f), P(.125f, .35f)); for (int i = 0; i < 11; i++) { float a = i * 2.4f, q = .095f * Mathf.Sqrt((i + .4f) / 11); k.Lathe(i % 3 == 0 ? "cloth" : i % 3 == 1 ? "C_wine" : "C_mustard", V(Mathf.Cos(a) * q, .33f + (i % 4) * .014f, Mathf.Sin(a) * q), 6, P(.022f, 0), P(.030f, .025f), P(.012f, .036f), P(0, .028f)); } k.Lathe("C_wine", V(0, .085f, 0), 9, P(.031f, 0), P(.036f, .012f), P(.031f, .024f)); }, 76, 0, false);
            // 무대에 켜 둔 외등 (극장에서 밤새 켜 두는 등)
            var gl = V(4.95f, cST, 7.3f); I("C_ghost", gl, 0, () => { k.Lathe("iron", Vector3.zero, 14, P(.17f, 0), P(.175f, .02f), P(.05f, .04f), P(.014f, .07f), P(0, .07f)); k.Tube("iron", .012f, 6, 1, V(0, .05f, 0), V(0, 1.42f, 0)); k.Lathe("dark", V(0, 1.40f, 0), 8, P(.02f, 0), P(.022f, .06f), P(0, .06f)); k.Lathe("C_lampA", V(0, 1.46f, 0), 10, P(.014f, 0), P(.034f, .05f), P(.028f, .085f), P(0, .10f)); for (int i = 0; i < 4; i++) At(V(0, 1.45f, 0), i * 45, () => k.Tube("iron", .0025f, 4, 2, V(-.022f, 0, 0), V(-.062f, .06f, 0), V(0, .145f, 0), V(.062f, .06f, 0), V(.022f, 0, 0))); k.ColB(-.1f, .1f, 0, 1.5f, -.1f, .1f); });
            Lit(gl + V(0, 1.75f, 0), C(1, .66f, .34f), 2.1f, 11); k.Tube("dark", .006f, 4, 3, gl + V(0, .008f, -.16f), V(4.6f, cST + .008f, 6.85f), V(3.95f, cST + .008f, 6.95f), V(2.2f, cST + .008f, 5.95f), V(1.45f, cST + .008f, 5.2f), V(1.2f, cST + .008f, 3.4f)); C_Wedge(V(5.85f, cST, 5.9f), 90); C_Wedge(V(5.85f, cST, 10.1f), 90);
            // ── 무대 양옆 ── 왼쪽: 걸어 둔 여벌 막 속에 숨는 틈
            C_Tab("C_masking", 3.38f, .55f, 2.28f, cST + .01f, 4.2f, .17f, .05f); C_Cur("C_masking", V(3.36f, 0, .62f), V(4.32f, 0, .62f), cST + .01f, 4.2f, .17f, .05f, 5); k.ColB(3.36f, 4.33f, cST, 3f, .58f, .66f); C_Cur("C_velvet", V(3.88f, 0, 2.32f), V(4.32f, 0, 2.32f), cST + .01f, 4.2f, .12f, .05f, 5); k.ColB(3.92f, 4.33f, cST, 3f, 2.28f, 2.36f);
            k.Tube("iron", .02f, 6, 1, V(3.38f, cST + 3.32f, .5f), V(3.38f, cST + 3.32f, 2.4f)); foreach (float z in new[] { .62f, 2.32f }) k.Tube("iron", .02f, 6, 1, V(3.34f, cST + 3.32f, z), V(4.35f, cST + 3.32f, z)); /* 여벌 막 속 틈은 피아노와 의자에 막혀 걸어갈 수 없다 → 무대 앞쪽에서 닿는 붉은 본막 자락 바로 뒤에 숨는다(막을 보고 E) */ Hide("무대 막 뒤", V(3.66f, cST, 2.95f), 80, V(4.72f, cST, 3.35f), 1.9f);
            C_Flight(V(1.45f, cST, TK + .02f), 180, 1.2f, .86f, .62f); C_Flight(V(2.62f, cST, TK + .02f), 176); C_Cello(V(1.02f, cST, 1.25f), 270, -7); C_Cello(V(1.04f, cST, 1.86f), 262, -8); Bottle(V(2.6f, cST + .721f, .45f)); Battery(V(2.27f, cST + .203f, 10.27f)); /* 무대 뒤 구석(막과 피아노에 싸인 곳)은 걸어 들어가기 어렵다 → 합창 단 맨 아랫단, 접이 의자가 하나 빠진 자리 */
            for (int i = 0; i < 5; i++) FoldChairFlat(V(1.25f + i * .10f, cST, 14.95f), 90); C_Stand(V(2.15f, cST, 15.0f), 12); C_Stand(V(2.42f, cST, 15.1f), 40); C_Stand(V(2.62f, cST, 14.9f), 4); C_Flight(V(3.55f, cST, 15.36f), 0); Ladder(V(1.45f, cST, 13.75f), 80); Carton(V(3.6f, cST + .721f, 15.06f), 8, .46f, .28f, .34f, true);
        }
        static void Kind_audit(Room r)
        {
            float W = r.W, D = r.D, zb = D - TK, xe = 18.02f; C_Stage(W, D);
            // ── 객석 ──
            C_Rake(xe); for (int i = 0; i < 10; i++) foreach (bool hi in new[] { false, true }) C_Seats(V(C_RowX(i), i * cRise, hi ? 11.50f : 4.70f), 90, 10, "C_seatR", "C_trim", (i * 2 + (hi ? 1 : 0)) switch { 3 => 48, 17 => 48, _ => 0 }, .545f);
            void Prog(Vector3 p) => At(p, Rf(0, 360), () => C_P("C_atlas", Vector3.zero, Vector3.right, Vector3.forward, .148f, .21f, cPos1)); for (int i = 0; i < 12; i++) { int rw = Ri(0, 10); Prog(V(C_RowX(rw) - .35f, rw * cRise + .003f, Ch(.5f) ? Rf(2.3f, 7.2f) : Rf(9f, 14f))); } Bottle(V(C_RowX(3) - .4f, 3 * cRise, 5.1f), true);
            // ── 벽 ──
            foreach (float x in new[] { 6.35f, 7.55f, 11.15f, 12.35f, 14.95f, 16.15f, 17.35f }) I("C_slatpan", V(x, 1.06f, TK), 180, () => { k.Box("C_trim", -.585f, .585f, 0, 1.78f, -.02f, 0, "110110"); for (int i = 0; i < 11; i++) k.Box("C_stgV", -.56f + i * .105f, -.49f + i * .105f, .02f, 1.76f, -.055f, -.02f, "110110"); }, 0, 0, false);
            C_Frame(V(13.65f, 1.86f, TK), 180, cPos1, .60f, .847f, "C_brass", .04f); k.RB("C_trim", 4.6f, W - TK, 2.92f, 3.02f, TK, TK + .10f, .010f);
            for (int i = 0; i < 7; i++) foreach (int s in new[] { -1, 1 }) { float x = 5.95f + i * 2.16f, y = s < 0 ? 4.62f : 5.12f, h = s < 0 ? 2.9f : 1.9f; I($"C_zig_{(s < 0 ? "a" : "b")}{i % 2}", V(x, y, s < 0 ? TK + .22f : zb - .22f), (s < 0 ? 180 : 0) + (i % 2 == 0 ? 6 : -6), () => { B(i % 2 == 0 ? "C_slat" : "C_fab", -1.02f, 1.02f, -h / 2, h / 2, -.05f, .05f, .012f); foreach (int q in new[] { -1, 1 }) B("C_trim", -1.03f, 1.03f, q * (h / 2) - .03f, q * (h / 2) + .03f, -.06f, .06f, .008f); B("dark", -.04f, .04f, -h * .3f, h * .3f, .05f, .20f, .004f); }, 0, 0, false); }
            foreach (float x in new[] { 8.24f, 10.40f, 13.06f, 14.24f, 17.99f }) C_Sconce(V(x, 2.35f, TK), 180);
            // 창 쪽: 두꺼운 막, 두 칸만 열려 달빛이 든다
            float bw = (W - 2 * TK) / 7, cz = zb - .42f; for (int i = 2; i < 7; i++) { float x = TK + bw * (i + .5f); bool open = i == 3 || i == 5; if (!open) C_Drape(V(x, .03f, cz), 0, bw + .06f, 3.71f, "C_velvet", .19f, .06f); else foreach (int s in new[] { -1, 1 }) C_Drape(V(x + s * (bw / 2 - .32f), .03f, cz), s * 90 + 90, .62f, 3.71f, "C_velvet", .10f, .06f); C_RadCover(V(x, 0, zb), 0, bw - .02f); }
            k.RB("C_trim", 4.6f, W - TK, 3.64f, 3.92f, cz - .14f, cz - .11f, .006f); k.Box("ceilp", 4.6f, W - TK, 3.90f, 3.92f, cz - .12f, zb, "001100");
            // ── 천장: 반사판 구름 넷, 조명 다리, 스피커 ──
            for (int i = 0; i < 4; i++)
            {
                float x = 8.5f + i * 3.15f, y = 5.50f + i * .14f; I("C_cloud", V(x, y, 8), 0, () =>
                {
                    var pr = new List<Vector2>(); for (int j = 0; j <= 7; j++) { float u = j / 7f * 2 - 1; pr.Add(P(u * 1.35f, -.26f * (1 - u * u) + .07f)); } for (int j = 7; j >= 0; j--) { float u = j / 7f * 2 - 1; pr.Add(P(u * 1.35f, -.26f * (1 - u * u) + .02f)); }
                    k.Sweep("C_slat", pr, new[] { V(0, 0, -6.2f), V(0, 0, 6.2f) }, true, 30); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -4.5f, 0, 4.5f }) k.Tube("steel", .005f, 4, 1, V(s * 1.1f, 0, z), V(s * 1.1f, 1.05f, z)); foreach (float z in new[] { -5f, -2.5f, 0, 2.5f, 5f }) { k.Cyl("dark", V(0, -.258f, z), .085f, .04f, 12); k.Cyl("lens", V(0, -.262f, z), .065f, .004f, 12); }
                }, 0, 0, false);
            }
            const float tx = 6.75f, ty = 5.35f; for (int i = 0; i < 12; i++) I("C_truss", V(tx, ty, 2.5f + i), 0, () => { const float q = .145f; foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube("steel", .022f, 6, 1, V(a * q, b * q, -.5f), V(a * q, b * q, .5f)); foreach (int a in new[] { -1, 1 }) { k.Tube("steel", .010f, 4, 1, V(a * q, -q, -.5f), V(a * q, q, 0), V(a * q, -q, .5f)); k.Tube("steel", .010f, 4, 1, V(-q, a * q, -.5f), V(q, a * q, 0), V(-q, a * q, .5f)); } }, 0, 0, false);
            foreach (float z in new[] { 2.6f, 8f, 13.4f }) foreach (int s in new[] { -1, 1 }) k.Tube("steel", .006f, 4, 1, V(tx + s * .145f, ty + .14f, z), V(tx + s * .145f, cAH, z)); for (int i = 0; i < 10; i++) C_Par(V(tx - .145f, ty - .16f, 3.1f + i * 1.09f), 90 + Rf(-14, 14), 38 + Rf(-6, 6));
            k.Tube("iron", .022f, 6, 1, V(3.2f, 5.55f, 3f), V(3.2f, 5.55f, 13f)); foreach (float z in new[] { 3.4f, 8, 12.6f }) k.Tube("steel", .005f, 4, 1, V(3.2f, 5.55f, z), V(3.2f, cAH, z)); for (int i = 0; i < 7; i++) C_Par(V(3.2f, 5.53f, 3.8f + i * 1.4f), 90 + Rf(-20, 20), 62);
            foreach (float z in new[] { 1.45f, 14.55f }) I("C_linearray", V(5.15f, 5.75f, z), 270 - (z < 8 ? -12 : 12), () => { k.Tube("steel", .008f, 4, 1, V(0, -.05f, .02f), V(0, .75f, .02f)); var p = V(0, -.15f, 0); float an = 0; for (int i = 0; i < 6; i++) { At(p, 0, () => { B("dark", -.36f, .36f, -.14f, .14f, -.20f, .24f, .010f); k.Box("rubber", -.34f, .34f, -.125f, .125f, -.2025f, -.2015f, "000010"); k.Box("dgrey", -.05f, .05f, -.12f, .12f, -.206f, -.203f, "110010"); }, an); an += 5f; p += V(0, -.285f, Mathf.Sin(an * Mathf.Deg2Rad) * .285f); } }, 0, 0, false);
            foreach (var q in new[] { V(7.6f, cAH, 4), V(7.6f, cAH, 12), V(18.4f, cAH, 4), V(18.4f, cAH, 12) }) Sprinkler(q); foreach (float z in new[] { 3.2f, 12.8f }) Diffuser(V(19.6f, cAH - .035f, z), .6f);
            // ── 뒤쪽 ──
            C_Control(W); C_Wreath(V(20.38f, 0, 5.1f), 90, "white"); C_Wreath(V(20.40f, 0, 5.95f), 84, "white"); C_Wreath(V(20.36f, 0, 10.6f), 98, "white"); C_Reception(V(20.52f, 0, 3.0f), 90); Banner(V(20.4f, 0, 1.75f), 68, 2); for (int i = 0; i < 3; i++) C_Paper(V(W - TK - .002f, 1.62f, 7.3f + i * .62f), 90, i == 1 ? cPos2 : cPos1, .42f, .593f, i - 1f); Recycle(V(20.80f, 0, 12.3f), 90);
            for (int i = 0; i < 6; i++) FoldChairFlat(V(xe + .18f + i * .085f, 0, 13.3f), 90); Carton(V(18.32f, 0, 3.1f), 94); Carton(V(18.32f, 0, 3.62f), 84, .46f, .30f, .34f, true); Carton(V(18.34f, .345f, 3.1f), 102, .42f, .28f, .34f); Extinguisher(V(20.62f, 0, .45f), 70); Bin(V(18.30f, 0, 11.9f)); I("C_rail130", V(18.34f, 0, 5.5f), 90, () => C_RailGeo(1.3f)); C_Garment(V(18.34f, 1.49f, 5.15f), 94, "C_ink", 1);
            for (int i = 0; i < 7; i++) Prog(V(Rf(18.7f, 20.0f), .003f + i * .0002f, Rf(1.4f, 6.8f))); FloorStain(V(12.3f, .0005f, 1.0f), 10, 1.3f, .8f, 2); Cup(V(6.9f, .001f, 12.4f), "cardW", true);
        }

        // ── 옷걸이 행거와 옷 ── (대기실에서도 쓴다)
        static void C_RailGeo(float w) { foreach (int s in new[] { -1, 1 }) { k.Tube("chrome", .013f, 7, 1, V(s * w / 2, .07f, 0), V(s * w / 2, 1.58f, 0)); k.Tube("chrome", .013f, 7, 1, V(s * w / 2, .08f, -.24f), V(s * w / 2, .08f, .24f)); foreach (int q in new[] { -1, 1 }) k.Cyl2("rubber", V(s * w / 2 - .012f, .032f, q * .22f), Vector3.right, .032f, .024f, 8); } k.Tube("chrome", .013f, 7, 1, V(-w / 2 - .05f, 1.58f, 0), V(w / 2 + .05f, 1.58f, 0)); k.Tube("chrome", .010f, 6, 1, V(-w / 2, .20f, 0), V(w / 2, .20f, 0)); k.ColB(-w / 2, w / 2, 0, 1.6f, -.2f, .2f); }
        // 옷걸이에 걸린 옷. p = 옷 어깨 가운데(봉보다 .09 아래), yaw = 행거와 같은 각도. kind 0 셔츠 1 긴 외투 2 긴 드레스
        static void C_Garment(Vector3 p, float yaw, string m, int kind) => I($"C_garm_{m}_{kind}", p, yaw + 90, () =>
        {
            k.Tube("steel", .003f, 4, 3, V(0, .0f, 0), V(.02f, .065f, 0), V(0, .105f, 0), V(-.016f, .085f, 0)); foreach (int s in new[] { -1, 1 }) k.Tube("walnut", .008f, 5, 1, V(0, 0, 0), V(s * .20f, -.065f, 0)); float L = kind == 0 ? .72f : kind == 1 ? 1.08f : 1.30f;
            // 몸통: 앞뒤가 납작한 통 (가로 단면을 세로로 쌓기)
            (float y, float w, float d)[] pr = kind == 2 ? new[] { (-.02f, .07f, .035f), (-.075f, .19f, .05f), (-.20f, .185f, .065f), (-.42f, .145f, .06f), (-.75f, .20f, .085f), (-L, .27f, .12f) } : kind == 1 ? new[] { (.0f, .07f, .04f), (-.06f, .205f, .06f), (-.28f, .215f, .08f), (-.62f, .21f, .08f), (-L, .235f, .095f) } : new[] { (.0f, .06f, .035f), (-.06f, .20f, .05f), (-.28f, .205f, .065f), (-L, .20f, .07f) };
            const int N = 12; Vector3 Pt((float y, float w, float d) q, int i) { float a = i * 2 * Mathf.PI / N; float f = 1 + (q.y < -.5f ? .16f : .04f) * (i % 2 == 0 ? 1 : -1); return V(Mathf.Cos(a) * q.w, q.y, Mathf.Sin(a) * q.d * f); }
            for (int j = 0; j + 1 < pr.Length; j++) for (int i = 0; i < N; i++) { float am = (i + .5f) * 2 * Mathf.PI / N; k.Quad(m, Pt(pr[j + 1], i), Pt(pr[j], i), Pt(pr[j], i + 1), Pt(pr[j + 1], i + 1), default, V(Mathf.Cos(am) * .6f, 0, Mathf.Sin(am)).normalized); }
            if (kind != 2) foreach (int s in new[] { -1, 1 }) k.Sweep(m, K2.Rect2(.085f, .10f, .035f, 1), new[] { V(s * .17f, -.07f, 0), V(s * .232f, -.16f, .0f), V(s * .255f, -.38f, -.01f), V(s * .245f, kind == 1 ? -.66f : -.58f, -.02f) }, true, 70, Vector3.forward);
            if (kind == 1) { k.Box("dark", -.002f, .002f, -L + .03f, -.12f, -.094f, -.09f, "110010"); foreach (int s in new[] { -1, 1 }) At(V(s * .045f, -.12f, -.072f), 0, () => k.RBox(m, Vector3.zero, V(.055f, .22f, .012f), .004f), -4, s * 14); for (int i = 0; i < 3; i++) k.Cyl2("dark", V(.03f, -.34f - i * .13f, -.084f), Vector3.back, .011f, .006f, 6); }
            else if (kind == 0) { foreach (int s in new[] { -1, 1 }) At(V(s * .032f, -.02f, -.045f), 0, () => k.RBox(m, Vector3.zero, V(.075f, .05f, .010f), .003f), 0, s * -28); for (int i = 0; i < 5; i++) k.Cyl2("cream", V(0, -.14f - i * .11f, -.062f), Vector3.back, .006f, .006f, 5); }
        }, 0, 0, false);
    }
}
