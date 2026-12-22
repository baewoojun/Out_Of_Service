using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 총장실 1001 (16.2 x 8.5, 문 x=2.2). 왼쪽 = 모형·금고 없는 벽, 가운데 = 응접 소파, 오른쪽 = 총장 책상과 붙박이장
namespace HanulBuild
{
    public static partial class Uni
    {
        static void Mats_EP()
        {
            K2.Mt("e_pnl", "oak", 1.6f, 136, 86, 52, 1.9f, 0, .5f); K2.Mt("e_pnlD", "oak", 1.6f, 84, 48, 30, 2.1f, 0, .5f); K2.Mt("e_pnlL", "oak", 1.6f, 176, 122, 80, 1.2f, 0, .5f); K2.Mt("e_carP", "carpet", .9f, 50, 60, 92, .7f, 0, 1);
            K2.Mt("e_curP", "jersey", .6f, 140, 106, 60, .8f, 0, .8f); K2.Mt("e_ox", "leather", .5f, 96, 34, 28, 1.25f, 0, .6f); K2.Mt("e_bronze", "brushed", .6f, 142, 104, 58, .9f, 1, .4f);
        }
        static Style Style_president(Room r) => new() { wall = "e_pnl", floor = "e_carP", ceil = "cream", baseb = "e_pnlD", H = 3.2f, win = NightOf(r), lights = false, blinds = false };

        // 나무 벽 판: 벽 밑 왼쪽이 원점, +x 로 L, n 칸. 앞 = -z
        static void E_Panels(Vector3 p, float yaw, float L, int n, float top = 2.72f) => At(p, yaw, () =>
        {
            string m = "e_pnlD"; float b = L / n; for (int i = 0; i <= n; i++) { float x = i * b; k.Box(m, Mathf.Max(0, x - .035f), Mathf.Min(L, x + .035f), .10f, top, -.014f, 0, "110010"); }
            foreach (var (y, h, d) in new[] { (.10f, .07f, .014f), (.93f, .09f, .030f), (top - .06f, .06f, .014f) }) k.Box(m, 0, L, y, y + h, -d, 0, "001110"); for (int i = 0; i < n; i++) foreach (var (y0, y1) in new[] { (.24f, .86f), (1.09f, top - .13f) }) { float a = i * b + .095f, e = (i + 1) * b - .095f; k.Box("e_pnl", a, e, y0, y1, -.009f, 0, "111110"); }
        });
        // 붙박이장 한 칸(폭 w): 아래 문짝장 + 위 책장
        static void E_Built(Vector3 p, float yaw, int kind, float w) => At(p, yaw, () => { E_Cred(Vector3.zero, 0, w, .82f, "walnut", .46f, "gold"); E_Case(V(0, .82f, 0), 0, kind, w - .012f, 1.86f, "walnut"); });
        // 교표 부조: 열린 책 위로 뜨는 해 (벽면 가운데). R = 반지름
        static void E_Crest(Vector3 p, float yaw, float R = .42f) => I("e_crest", p, yaw, () =>
        {
            k.Cyl2("e_bronze", Vector3.zero, Vector3.back, R, .022f, 32); k.Cyl2("navy", V(0, 0, -.022f), Vector3.back, R * .90f, .004f, 32); k.Cyl2("e_bronze", V(0, 0, -.026f), Vector3.back, R * .84f, .003f, 32); k.Cyl2("navy", V(0, 0, -.029f), Vector3.back, R * .82f, .003f, 32);
            k.At(V(0, 0, -.034f), Quaternion.identity, () =>
            {
                for (int i = 0; i < 9; i++) { float a = (i - 4) * 21f * Mathf.Deg2Rad; var d = V(Mathf.Sin(a), Mathf.Cos(a), 0); k.Bar("gold", d * R * .34f + V(0, R * .05f, 0), d * R * (i % 2 == 0 ? .66f : .56f) + V(0, R * .05f, 0), .016f, .010f, .002f); }
                k.At(V(0, R * .05f, 0), Quaternion.Euler(-90, 0, 0), () => k.Cyl("gold", Vector3.zero, R * .25f, .012f, 20)); foreach (int s in new[] { -1, 1 }) At(V(s * R * .27f, -R * .16f, -.010f), 0, () => k.RBox("ivory", Vector3.zero, V(R * .54f, R * .34f, .018f), .004f), 0, s * 12); k.Bar("gold", V(0, -R * .42f, -.016f), V(0, R * .02f, -.016f), .012f, .012f, .002f); k.RBox("gold", V(0, -R * .60f, -.002f), V(R * .70f, .012f, .012f), .003f);
            });
        }, 0, 0, false);
        // 실내용 깃대와 늘어진 기 (바닥 가운데). 기는 +x 로 처진다
        static void E_Flag(Vector3 p, float yaw, string cell) => I("e_flag_" + cell, p, yaw, () =>
        {
            k.Lathe("gold", Vector3.zero, 16, P(0, 0), P(.17f, 0), P(.17f, .025f), P(.06f, .06f), P(.03f, .10f), P(.022f, .22f), P(0, .22f)); k.Cyl("walnut", V(0, .20f, 0), .015f, 2.12f, 8); E_Ball("gold", V(0, 2.37f, 0), .036f, .048f, .036f, 10, 6); k.Cyl("gold", V(0, 2.30f, 0), .022f, .03f, 8); const float Hs = .92f; float Dn(float u) => .16f * u + .78f * u * u * (1.35f - .45f * u);
            E_Surf("atlas_E", 16, 8, (u, v) => { float o = .058f * Mathf.Sin(u * 13.5f + v * .9f) * Mathf.Min(1, u * 4) * (.75f + .25f * Mathf.Sin(v * 4)); return V(.017f + .46f * Mathf.Pow(u, .72f) - .03f * v * u, 2.26f - Hs * (1 - v) - Dn(u) * (.96f + .08f * v), o); }, true, 1, 1, (a, b) => E_uv(cell, a * .985f + .0075f, b * .985f + .0075f));
            k.Col(V(0, 1.1f, 0), V(.3f, 2.2f, .3f));
        });
        // 바닥에 세우는 지구본 (가운데)
        static void E_Globe(Vector3 p, float yaw) => I("e_globe", p, yaw, () =>
        {
            for (int i = 0; i < 3; i++) { float a = i * 2.094f; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Tube("e_mah", .018f, 6, 3, d * .30f + V(0, .66f, 0), d * .30f + V(0, .34f, 0), d * .12f + V(0, .16f, 0), d * .27f + V(0, .016f, 0)); } k.Cyl("e_mah", V(0, .15f, 0), .13f, .022f, 14); k.Lathe("e_mah", V(0, .655f, 0), 24, P(.292f, 0), P(.36f, 0), P(.365f, .012f), P(.36f, .026f), P(.292f, .026f), P(.292f, 0)); Vector3 c = V(0, .67f, 0);
            k.At(c, Quaternion.Euler(0, 0, -23), () => { E_Surf("atlas_E", 24, 12, (u, v) => { float a = -u * 6.2832f, b = (v - .5f) * 3.1416f; return V(Mathf.Cos(b) * Mathf.Sin(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Cos(a)) * .262f; }, false, 1, 1, (a, b) => E_uv("world", a * .98f + .01f, b * .96f + .02f)); k.Cyl("gold", V(0, .258f, 0), .012f, .040f, 8); k.Cyl("gold", V(0, -.298f, 0), .012f, .040f, 8); });
            var q = new List<Vector3>(); for (int i = 0; i <= 18; i++) { float a = i / 18f * 6.2832f; q.Add(c + V(Mathf.Cos(a) * .279f, Mathf.Sin(a) * .279f, 0)); } k.Sweep("gold", K2.Circle(.007f, 5), q); k.Col(V(0, .46f, 0), V(.66f, .92f, .66f));
        });
        // 열린 채 빈 금고 (뒤 가운데 원점). 경첩 = +x
        static void E_SafeOpen(Vector3 p, float yaw) => I("e_safeopen", p, yaw, () =>
        {
            const float w = .74f, h = 1.18f, d = .64f, t = .07f; string m = "e_safe"; foreach (int s in new[] { -1, 1 }) { B(m, s > 0 ? w / 2 - t : -w / 2, s > 0 ? w / 2 : -w / 2 + t, .05f, h, -d, 0, .008f); foreach (float z in new[] { -.10f, -d + .10f }) k.Cyl("dark", V(s * (w / 2 - .09f), 0, z), .035f, .05f, 8); } B(m, -w / 2 + t, w / 2 - t, h - t, h, -d + .004f, 0, .004f); B(m, -w / 2 + t, w / 2 - t, .05f, .05f + t, -d + .004f, 0, .004f); k.Box("dgrey", -w / 2 + t, w / 2 - t, .05f + t, h - t, -.06f, -.05f, "000010"); foreach (float y in new[] { .42f, .76f }) B("steel", -w / 2 + t, w / 2 - t, y - .012f, y, -d + .14f, -.06f, .002f);
            B("cabG", -w / 2 + t, w / 2 - t, .13f, .40f, -d + .13f, -d + .15f, .003f); k.Bar("steel", V(-.05f, .28f, -d + .12f), V(.05f, .28f, -d + .12f), .012f, .012f, .002f); k.Box("khaki", -.16f, .08f, .7605f, .768f, -.42f, -.12f, "110110"); At(V(.10f, .4225f, -.30f), 20, () => k.RBox("maroon", V(0, .02f, 0), V(.16f, .04f, .11f), .004f)); k.Box("gold", -.05f, .05f, h + .0002f, h + .0012f, -.06f, -.03f, "000110");
            At(V(w / 2, 0, -d), -108, () => { B(m, -w, 0, .055f, h - .005f, -.075f, 0, .010f); B("dgrey", -w + .08f, -.08f, .14f, h - .09f, 0, .022f, .006f); for (int i = 0; i < 3; i++) k.Cyl2("chrome", V(-w + .02f, .30f + i * .29f, -.03f), Vector3.left, .020f, .045f, 8); k.Cyl2("chrome", V(-.46f, .68f, -.075f), Vector3.back, .020f, .05f, 8); for (int i = 0; i < 3; i++) { float a = i * 1.047f; var q = V(Mathf.Cos(a), Mathf.Sin(a), 0) * .095f; k.Bar("chrome", V(-.46f, .68f, -.122f) - q, V(-.46f, .68f, -.122f) + q, .014f, .014f, .004f); } k.Cyl2("chrome", V(-.24f, .72f, -.075f), Vector3.back, .050f, .020f, 16); k.Cyl2("dark", V(-.24f, .72f, -.095f), Vector3.back, .032f, .018f, 12); foreach (float y in new[] { .24f, .94f }) k.Cyl("steel", V(.012f, y, -.03f), .016f, .10f, 8); k.ColB(-w, 0, 0, h, -.08f, .02f); });
            k.Col(V(0, h / 2, -d / 2), V(w, h, d));
        });
        // 캠퍼스 모형 (가운데) 1.8 x 1.2, 아크릴 덮개
        static void E_Campus(Vector3 p, float yaw) => I("e_campus", p, yaw, () =>
        {
            const float w = 1.8f, d = 1.2f; B("walnut", -w / 2 + .10f, w / 2 - .10f, 0, .07f, -d / 2 + .10f, d / 2 - .10f); B("walnut", -w / 2 + .05f, w / 2 - .05f, .07f, .74f, -d / 2 + .05f, d / 2 - .05f, .006f); B("walnut", -w / 2, w / 2, .74f, .80f, -d / 2, d / 2, .008f); k.Box("turf", -w / 2 + .05f, w / 2 - .05f, .80f, .812f, -d / 2 + .05f, d / 2 - .05f, "110111"); const float y = .812f;
            foreach (var (x0, x1, z0, z1) in new[] { (-.85f, .85f, -.12f, -.04f), (-.10f, -.02f, -.55f, -.12f), (.42f, .50f, -.04f, .55f), (-.62f, -.55f, -.04f, .55f) }) k.Box("lgrey", x0, x1, y, y + .002f, z0, z1, "000100"); void Bd(float x, float z, float a, float b, float h, int fl) { k.Box("white", x - a / 2, x + a / 2, y, y + h, z - b / 2, z + b / 2, "110111"); for (int i = 1; i < fl; i++) { float q = y + h * i / fl; k.Box("dgrey", x - a / 2 - .0012f, x + a / 2 + .0012f, q - h / fl * .28f, q, z - b / 2 - .0012f, z + b / 2 + .0012f, "110011"); } k.Box("white", x - a / 4, x + a / 4, y + h, y + h + .014f, z - b / 4, z + b / 4, "110111"); }
            Bd(-.04f, .22f, .52f, .15f, .30f, 12); Bd(.17f, .12f, .12f, .12f, .08f, 3); Bd(-.74f, .25f, .12f, .40f, .12f, 4); Bd(.68f, .18f, .20f, .30f, .10f, 3); Bd(.66f, -.34f, .34f, .18f, .13f, 5); Bd(-.52f, -.36f, .48f, .14f, .09f, 3); Bd(.20f, -.38f, .22f, .22f, .05f, 1); k.Cyl("cyan", V(-.28f, y, .01f), .075f, .003f, 16);
            for (int i = 0; i < 26; i++) { int h = E_H("ctr" + i); float x = -.82f + h % 165 / 100f, z = -.15f + (i % 2 == 0 ? 0 : .13f) + (h / 200 % 5) * .004f; if (i > 13) { x = -.80f + (i - 14) * .145f; z = i % 2 == 0 ? .49f : -.50f; } if (Mathf.Abs(x + .06f) < .05f && z < -.1f) continue; k.Lathe(i % 5 == 2 ? "e_leafL" : "e_leaf", V(x, y, z), 6, P(.003f, 0), P(.003f, .012f), P(.020f, .020f), P(.024f, .034f), P(.013f, .052f), P(0, .056f)); }
            At(V(0, .80f, 0), 0, () => { const float a = w / 2 - .03f, b = d / 2 - .03f, h = .42f; k.Box("e_acr", -a, a, 0, h, -b, b, "110111"); foreach (int s in new[] { -1, 1 }) foreach (int q in new[] { -1, 1 }) k.Box("chrome", s * a - .004f, s * a + .004f, 0, h, q * b - .004f, q * b + .004f, "110011"); }); B("gold", -.16f, .16f, .60f, .66f, -d / 2 + .042f, -d / 2 + .051f, .002f); k.Col(V(0, .6f, 0), V(w, 1.2f, d));
        });
        // 괘종시계 (뒤 가운데)
        static void E_LongClock(Vector3 p, float yaw) => I("e_longclock", p, yaw, () =>
        {
            string m = "e_mahD"; B(m, -.27f, .27f, 0, .36f, -.32f, 0, .008f); B(m, -.22f, .22f, .36f, 1.48f, -.27f, 0, .005f); B(m, -.26f, .26f, 1.48f, 1.98f, -.31f, 0, .008f); B(m, -.30f, .30f, 1.98f, 2.04f, -.35f, 0, .010f); k.Lathe("gold", V(0, 2.04f, -.17f), 10, P(0, 0), P(.03f, 0), P(.04f, .04f), P(.012f, .08f), P(0, .12f)); B(m, -.20f, .20f, .05f, .31f, -.332f, -.318f, .004f);
            k.Box("gi", -.14f, .14f, .46f, 1.40f, -.2715f, -.2705f, "000010"); foreach (int s in new[] { -1, 1 }) { B(m, s * .155f - .020f, s * .155f + .020f, .42f, 1.44f, -.292f, -.268f, .004f); B(m, -.175f, .175f, s > 0 ? 1.40f : .42f, s > 0 ? 1.44f : .46f, -.292f, -.268f, .004f); } k.Bar("gold", V(0, 1.38f, -.278f), V(.02f, .74f, -.278f), .010f, .003f, .001f); k.Cyl2("gold", V(.021f, .70f, -.275f), Vector3.back, .062f, .008f, 16); foreach (int s in new[] { -1, 1 }) k.Cyl("gold", V(s * .075f, .86f + s * .12f, -.278f), .018f, .20f, 8);
            k.Cyl2("gold", V(0, 1.73f, -.31f), Vector3.back, .195f, .008f, 24); k.Cyl2("ivory", V(0, 1.73f, -.318f), Vector3.back, .172f, .003f, 24); k.At(V(0, 1.73f, -.322f), Quaternion.identity, () => { for (int i = 0; i < 12; i++) k.At(Vector3.zero, Quaternion.Euler(0, 0, i * 30), () => k.Box("dark", -.005f, .005f, .122f, .158f, -.001f, 0, "000010")); k.Bar("dark", Vector3.zero, V(-.066f, .060f, -.002f), .010f, .003f, .001f); k.Bar("dark", Vector3.zero, V(.0f, .135f, -.005f), .007f, .003f, .001f); k.Cyl2("gold", Vector3.zero, Vector3.back, .011f, .009f, 8); }); k.Col(V(0, 1, -.16f), V(.56f, 2.05f, .33f));
        });
        // 하얀 등받이 덮개를 씌운 응접 의자
        static void E_Club(Vector3 p, float yaw, bool cover = true, string m = "e_ox") { Sofa(p, yaw, 1, m); if (cover) I("e_antimac", p, yaw, () => E_Drape("cloth", .52f, new[] { P(.012f, .56f), P(.010f, .80f), P(-.03f, .845f), P(-.13f, .848f), P(-.235f, .83f), P(-.335f, .74f), P(-.315f, .60f) }, .006f, 6, 2, 1), 0, 0, false); }
        // 먼지막이 천을 덮은 의자 (뒤 가운데)
        static void E_Dust(Vector3 p, float yaw, int v = 0) => I("e_dust_" + v, p, yaw, () =>
        {
            float Tp(float z) => Mathf.Lerp(.62f, .88f, Mathf.SmoothStep(0, 1, (z + .02f) / .20f)); E_Surf("cloth", 32, 11, (u, t) =>
            {
                float a = u * 6.2832f, c = Mathf.Cos(a), s = Mathf.Sin(a); float q = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 7) + Mathf.Pow(Mathf.Abs(s), 7), -1 / 7f); if (t < .62f) { float g = t / .62f, f = 1 - g, w = 1 + f * (.05f + .055f * Mathf.Sin(a * 9 + v) + .02f * Mathf.Sin(a * 4 + 1)); float X = .525f * c * q * w, Z = .465f * s * q * w; return V(X, .006f + (Tp(Z) - .006f) * g, Z - .43f); }
                { float g = (1 - t) / .38f; g = Mathf.Pow(Mathf.Max(g, 0), .8f); float X = .525f * c * q * g, Z = .465f * s * q * g; return V(X, Tp(Z) + .018f * (1 - g * g) * Mathf.Sin(X * 9 + 2), Z - .43f); }
            }, false, 2.6f, 1.3f); k.Col(V(0, .42f, -.43f), V(1, .84f, .88f));
        });
        // 뚜껑 찻잔과 받침
        static void E_TCup(Vector3 p, float yaw, bool lid = true) => I("e_tcup_" + lid, p, yaw, () => { k.Lathe("porc", Vector3.zero, 12, P(0, 0), P(.035f, 0), P(.068f, .012f), P(.064f, .013f), P(.03f, .005f), P(0, .005f)); k.Lathe("porc", V(0, .006f, 0), 12, P(.022f, 0), P(.036f, .022f), P(.040f, .066f), P(.037f, .066f), P(.030f, .02f), P(0, .02f)); if (lid) k.Lathe("e_celad", V(0, .071f, 0), 12, P(.041f, 0), P(.036f, .012f), P(.008f, .018f), P(.010f, .028f), P(0, .030f)); else { k.Cyl("e_choc", V(0, .04f, 0), .034f, .001f, 10); k.Lathe("e_celad", V(.095f, 0, .02f), 12, P(.041f, 0), P(.036f, .012f), P(.008f, .018f), P(.010f, .028f), P(0, .030f)); } }, 0, 0, false);
        // 은행가 스탠드
        static void E_Bank(Vector3 p, float yaw) => I("e_bank", p, yaw, () => { k.Lathe("gold", Vector3.zero, 16, P(0, 0), P(.095f, 0), P(.095f, .012f), P(.03f, .028f), P(.011f, .04f), P(.011f, .30f), P(0, .30f)); foreach (int s in new[] { -1, 1 }) k.Tube("gold", .005f, 5, 2, V(0, .29f, 0), V(s * .10f, .30f, 0), V(s * .135f, .345f, 0)); E_Surf("e_bankG", 10, 7, (u, v) => { float a = (u - .5f) * 2.7f, x = (v - .5f); float r = .075f * Mathf.Sqrt(Mathf.Max(.02f, 1 - Mathf.Pow(Mathf.Abs(x * 2), 4) * .55f)); return V(x * .30f, .315f + Mathf.Cos(a) * r, -.01f + Mathf.Sin(a) * r); }, true); k.Cyl2("e_lampOn", V(-.10f, .335f, -.01f), Vector3.right, .012f, .20f, 8); k.Tube("gold", .0016f, 3, 1, V(.06f, .32f, -.02f), V(.06f, .20f, -.02f)); }, 0, 0, false);
        static void Mats_EQ() => K2.Mt("e_bankG", null, 1, 44, 140, 86, 1.1f, 0, 1, C(.10f, .72f, .34f, .9f));
        // 매달린 놋쇠 등. 천장 점 p
        static void E_Chand(Vector3 p) => I("e_chand", p, 0, () =>
        {
            k.Lathe("gold", V(0, -.05f, 0), 14, P(0, 0), P(.03f, 0), P(.08f, .04f), P(.08f, .05f)); k.Cyl("gold", V(0, -.42f, 0), .009f, .38f, 6); k.Lathe("gold", V(0, -.68f, 0), 12, P(0, 0), P(.02f, .02f), P(.06f, .08f), P(.03f, .16f), P(.05f, .20f), P(.02f, .27f), P(0, .27f)); for (int i = 0; i < 8; i++) At(Vector3.zero, i * 45, () => { k.Tube("gold", .008f, 5, 3, V(0, -.56f, .03f), V(0, -.66f, .20f), V(0, -.64f, .40f), V(0, -.54f, .46f)); k.Cyl("gold", V(0, -.545f, .46f), .030f, .018f, 8); k.Lathe("lens", V(0, -.53f, .46f), 10, P(.028f, 0), P(.062f, .05f), P(.066f, .09f), P(.046f, .135f), P(.052f, .15f), P(.044f, .15f), P(.04f, .13f)); });
        }, 0, 0, false);
        // 뒤집어 건 액자 (벽면 가운데): 뒤판과 끈
        static void E_BackFrame(Vector3 p, float yaw, float w, float h, float roll = 0) => I($"e_bframe_{F1(w)}", p, yaw, () => { float W = w / 2 + .04f, H = h / 2 + .04f; k.Box("card", -W + .03f, W - .03f, -H + .03f, H - .03f, -.022f, -.016f, "000010"); foreach (int s in new[] { -1, 1 }) { B("gold", s > 0 ? W - .035f : -W, s > 0 ? W : -W + .035f, -H, H, -.032f, 0); B("gold", -W, W, s > 0 ? H - .035f : -H, s > 0 ? H : -H + .035f, -.032f, 0); } k.Box("khaki", -.05f, .05f, -H + .06f, -H + .10f, -.0228f, -.0221f, "000010"); k.Tube("cream", .002f, 4, 2, V(-W + .03f, H * .5f, -.034f), V(0, H * .36f, -.036f), V(W - .03f, H * .5f, -.034f)); }, 0, roll, false);

        static void Kind_president(Room r)
        {
            float W = r.W, D = r.D, H = 3.2f;
            // ── 벽 판, 처마 몰딩, 천장 보 ──
            E_Panels(V(1.22f, 0, TK), 180, 1.12f, 1); E_Panels(V(W - TK, 0, TK), 180, W - TK - 3.20f, 16); E_Panels(V(TK, 0, TK), 270, D - .2f, 10); E_Panels(V(W - TK, 0, D - TK), 90, D - .2f, 10);
            foreach (var (a, b, c, d) in new[] { (TK, W - TK, TK, TK + .10f), (TK, W - TK, D - TK - .10f, D - TK), (TK, TK + .10f, TK + .10f, D - TK - .10f), (W - TK - .10f, W - TK, TK + .10f, D - TK - .10f) }) { B("e_pnlD", a, b, H - .16f, H - .002f, c, d, .012f); } foreach (float z in new[] { 2.25f, 6.55f }) B("e_pnlD", TK + .10f, W - TK - .10f, H - .13f, H - .002f, z - .09f, z + .09f, .010f);
            foreach (float x in new[] { 4.35f, 12.15f }) { B("e_pnlD", x - .09f, x + .09f, H - .129f, H - .002f, 2.34f, 6.46f, .010f); foreach (var (a, b) in new[] { (TK + .10f, 2.16f), (6.64f, D - TK - .10f) }) B("e_pnlD", x - .09f, x + .09f, H - .129f, H - .002f, a, b, .010f); }
            for (int i = 0; i < 6; i++) foreach (float z in new[] { 1.2f, 7.45f }) I("e_down", V(1.5f + i * 2.65f, H, z), 0, () => { k.Lathe("gold", V(0, -.010f, 0), 14, P(.052f, .010f), P(.056f, 0), P(.075f, 0), P(.078f, .010f)); k.Cyl("lens", V(0, -.004f, 0), .054f, .003f, 12); }, 0, 0, false);
            E_Chand(V(8.25f, H, 4.4f)); Diffuser(V(2.6f, H - .03f, 4.4f), .55f); Diffuser(V(14.0f, H - .03f, 4.4f), .55f); foreach (float x in new[] { 3.2f, 8.2f, 13.2f }) Sprinkler(V(x, H, 3.0f)); Smoke(V(5.6f, H, 4.4f)); CeilStain(V(11.1f, H, 5.4f), 1.2f);
            // ── 창: 가림판과 무거운 커튼 ──
            B("e_pnlD", .21f, W - .21f, 2.64f, 2.84f, D - .36f, D - TK - .001f, .010f); B("gold", .21f, W - .21f, 2.655f, 2.675f, D - .366f, D - .356f, .003f); void Cur(float x, float w) => I("e_cur_" + F1(w), V(x, 0, D - .275f), 0, () => { k.Curtain("e_curP", V(-w / 2, 0, 0), V(w / 2, 0, 0), .02f, 2.70f, .115f, .034f); }, 0, 0, false); foreach (int i in new[] { 1, 2, 3, 4 }) Cur(i * 3.24f, 1.10f); Cur(.42f, .60f); Cur(W - .42f, .60f);

            // ── 오른쪽: 붙박이장과 교표 ──
            const float bw = 1.15f; float[] bz = { 1.825f, 2.975f, 5.825f, 6.975f }; int[] bk = { 1, 0, 3, 4 }; for (int i = 0; i < 4; i++) E_Built(V(W - TK, 0, bz[i]), 90, bk[i], bw); E_Cred(V(W - TK, 0, 4.4f), 90, 1.69f, .82f, "walnut", .46f, "gold");
            At(V(W - TK, 0, 4.4f), 90, () =>
            {
                foreach (float x in new[] { -3.18f, -.875f, .875f, 3.18f }) B("e_pnlD", x - .035f, x + .035f, 0, 2.72f, -.48f, 0, .006f); B("e_pnlD", -3.26f, 3.26f, 2.69f, 2.86f, -.50f, 0, .012f); k.Box("walnut", -.84f, .84f, .82f, 2.69f, -.08f, -.07f, "000010"); foreach (int s in new[] { -1, 1 }) { B("gold", s * .74f - .008f, s * .74f + .008f, .96f, 2.56f, -.088f, -.078f, .002f); B("gold", -.74f, .74f, 1.76f + s * .80f - .008f, 1.76f + s * .80f + .008f, -.088f, -.078f, .002f); } E_Crest(V(0, 1.80f, -.08f), 0);
                At(V(0, .82f, -.25f), 0, () => { E_Plane(V(-.62f, 0, 0), 120, 1, .30f, "white", "navy"); I("e_gift0", V(-.22f, 0, 0), 0, () => E_Pot(Vector3.zero, 1), 0, 0, false); I("e_gift1", V(.20f, 0, .02f), 0, () => E_Pot(Vector3.zero, 0), 0, 0, false); I("e_gift2", V(.60f, 0, 0), -12, () => E_Trophy(2, .30f), 0, 0, false); });
            });
            E_Pile(V(W - .30f, 2.862f, 2.6f), 92, 6, 41); Carton(V(W - .35f, 2.862f - 2.862f, 7.98f), 88, .48f, .34f, .36f); E_BookBox(V(14.95f, 0, 7.15f), 96, 1); E_Pile(V(15.12f, 0, 6.55f), 30, 12, 42); E_Boxes(V(14.1f, 0, 7.75f), 4, 1);
            E_SafeOpen(V(W - TK - .02f, 0, .68f), 90); Papers(V(14.75f, .001f, .95f), 6, .5f, .4f);
            E_Flag(V(15.26f, 0, 5.74f), 84, "flag"); E_Flag(V(15.26f, 0, 3.52f), 96, "school");
            // ── 총장 책상 ── 하나 남은 불
            At(V(12.65f, 0, 4.4f), 270, () =>
            {
                E_Exec(Vector3.zero, 0, 2.3f, "e_mah", 1.0f); const float y = .745f; E_Boss(V(.18f, 0, -1.48f), 156, "lBlack", "e_mahD"); I("e_blot", V(0, y, -.70f), 0, () => { k.RBox("e_blk", V(0, .002f, 0), V(.72f, .004f, .46f), .0015f); foreach (int s in new[] { -1, 1 }) B("e_ox", s * .33f - .03f, s * .33f + .03f, .004f, .007f, -.23f, .23f, .001f); }, 0, 0, false);
                E_Bank(V(-.72f, y, -.50f), 0); Lit(V(-.72f, y + .27f, -.56f), C(1f, .74f, .40f), 1.5f, 5.5f); I("e_bigplate", V(0, y, -.13f), 180, () => { k.RBox("e_lac", V(0, .055f, 0), V(.62f, .11f, .075f), .008f); foreach (int s in new[] { -1, 1 }) k.Cyl2("gold", V(s * .24f, .055f, -.0375f), Vector3.back, .022f, .003f, 12); k.Box("gold", -.17f, .17f, .030f, .080f, -.0380f, -.0376f, "000010"); k.Box("e_lac", -.16f, .16f, .034f, .076f, -.0386f, -.0382f, "000010"); }, 0, 0, false);
                Phone(V(.80f, y, -.62f), -12); Phone(V(1.00f, y, -.60f), -16); E_PenG2(V(-.44f, y, -.30f), 2); E_Set(V(.78f, y, -.24f), 0, 2); Monitor(V(.42f, y, -.26f), -24);
                // 인주와 빈 도장 상자, 서명만 남은 서류
                I("e_sealbox", V(-.46f, y, -.78f), 14, () => { k.RBox("e_mahD", V(0, .018f, 0), V(.16f, .036f, .12f), .004f); k.Box("maroon", -.068f, .068f, .0362f, .0366f, -.048f, .048f, "000100"); k.Box("e_mahD", -.030f, .030f, .0368f, .0374f, -.030f, .030f, "000100"); At(V(0, .034f, .06f), 0, () => B("e_mahD", -.08f, .08f, 0, .12f, 0, .012f, .003f), 14); k.Cyl("porc", V(.15f, 0, -.02f), .038f, .022f, 12); k.Cyl("red", V(.15f, .022f, -.02f), .031f, .002f, 12); }, 0, 0, false);
                Sheet(V(.02f, y + .005f, -.70f), 4, 1); I("e_fpen", V(.15f, y + .0085f, -.74f), 62, () => { k.Tube("e_lac", .0055f, 6, 1, V(-.065f, .005f, 0), V(.045f, .005f, 0)); E_Taper("gold", V(.045f, .005f, 0), V(.070f, .003f, 0), .005f, .0005f, 6); }, 0, 0, false); E_News(V(-.92f, y, -.80f), 12); E_TCup(V(.46f, y, -.82f), 30, false);
                I("e_facedown", V(-.95f, y, -.26f), 24, () => { k.RBox("gold", V(0, .010f, 0), V(.21f, .020f, .27f), .004f); k.Box("card", -.09f, .09f, .0202f, .0206f, -.12f, .12f, "000100"); At(V(0, .021f, .02f), 0, () => k.RBox("card", V(0, .003f, -.05f), V(.06f, .004f, .15f), .001f), -14); }, 0, 0, false);
            });
            Battery(V(13.28f, .75f, 5.20f)); Bin(V(13.95f, 0, 5.72f), 2); E_Guest(V(12.0f, 0, 3.35f), 250, "e_ox", "gold"); E_Guest(V(11.95f, 0, 5.45f), 292, "e_ox", "gold"); E_Globe(V(12.75f, 0, 6.85f), 35);

            // ── 응접: 한 줄로 마주 놓은 1인 소파 ──
            E_Rug(V(8.25f, 0, 4.4f), 0, 6.1f, 3.95f); float[] sx = { 6.2f, 7.28f, 8.36f, 9.44f }; for (int i = 0; i < 4; i++) { if (i == 0) E_Dust(V(sx[i], .0f, 2.62f), 180, 0); else E_Club(V(sx[i], 0, 2.62f), 180); if (i == 1) E_Dust(V(sx[i], 0, 6.18f), 2, 1); else if (i == 0) E_Club(V(5.98f, 0, 6.28f), 14); else E_Club(V(sx[i], 0, 6.18f), 0); } E_Club(V(11.22f, 0, 4.4f), 90);
            for (int i = 0; i < 3; i++) { float x = 6.72f + i * 1.18f; LowTable(V(x, 0, 4.4f), 0, 1.16f, "e_mah"); I("e_ttop", V(x, .4285f, 4.4f), 0, () => k.RBox("glassD", V(0, .003f, 0), V(1.12f, .006f, .56f), .002f), 0, 0, false); } const float ty = .4355f;
            foreach (var (x, z, l) in new[] { (7.25f, 4.22f, true), (8.34f, 4.20f, true), (8.40f, 4.60f, false), (9.42f, 4.22f, true), (9.40f, 4.60f, true), (6.35f, 4.60f, false) }) E_TCup(V(x, ty, z), x * 70, l); E_News(V(6.62f, ty, 4.34f), 12); E_Stack(V(7.55f, ty, 4.52f), 94, 1);
            // 축하 난: 분홍 리본
            At(V(7.90f, ty, 4.40f), 0, () => { E_Orchid(Vector3.zero, 20, 1, 0); I("e_ribbon", V(0, 0, 0), 0, () => { foreach (int s in new[] { -1, 1 }) E_Surf(s < 0 ? "e_rose" : "ivory", 1, 8, (u, v) => { float t = 1 - v; return V(s * (.06f + .07f * t) + (u - .5f) * .045f, Mathf.Max(.004f, .15f - .22f * t) + .001f * s, -.085f - .10f * t - .012f * Mathf.Sin(t * 8)); }, true); E_Ball("e_rose", V(0, .15f, -.085f), .035f, .022f, .020f, 7, 4); }, 0, 0, false); }); E_Orchid(V(9.10f, ty, 4.40f), 80, 2, 2);

            // ── 앞벽: 역대 총장 초상 자리 ── 칸마다 하나. 거의 떼어 냈고 둘은 벽을 보고 있다
            float pb = (W - TK - 3.20f) / 16; float px(int i) => W - TK - pb * (i + .5f); for (int i = 0; i < 8; i++)
            {
                int g = 14 - i; float x = px(g), y = 1.78f; if (i == 3 || i == 7) E_BackFrame(V(x, y, TK + .010f), 180, .50f, .66f, i == 7 ? 3.5f : 0); else { E_Ghost(V(x, y, TK + .0095f), 180, .56f, .72f, "e_pnlL"); }
                I("e_brass", V(x, 1.30f, TK + .009f), 180, () => { k.RBox("gold", V(0, 0, -.003f), V(.20f, .045f, .006f), .0015f); k.Box("e_bronze", -.07f, .07f, -.004f, .004f, -.0066f, -.0062f, "000010"); }, 0, 0, false); if (i % 2 == 0) I("e_plight", V(x, 2.36f, TK + .009f), 180, () => { k.Tube("gold", .006f, 5, 2, V(0, 0, 0), V(0, .04f, -.08f), V(0, .0f, -.15f)); k.Cyl2("gold", V(-.14f, 0, -.15f), Vector3.right, .016f, .28f, 8); }, 0, 0, false);
            }
            E_LeanFrame(V(px(9), 0, TK + .03f), 180, "", .50f, .66f, 11); E_LeanFrame(V(px(9) + .12f, 0, TK + .20f), 180, "", .50f, .66f, 13); Ladder(V(px(7) + .05f, 0, .95f), 178); Carton(V(px(6) + .05f, 0, 1.10f), 12, .56f, .30f, .40f, true);
            E_Cred(V(4.95f, 0, TK + .014f), 180, 2.0f, .78f, "walnut", .42f, "gold"); E_Coffee(V(4.35f, .78f, .33f), 180); E_TCup(V(4.75f, .78f, .28f), 0); E_TCup(V(4.90f, .78f, .36f), 60); E_TCup(V(5.06f, .78f, .28f), 110); E_Snake(V(5.62f, .78f, .33f), 0, 2, .85f);
            E_Glz(V(11.15f, 0, TK + .014f), 180, 0, 1.05f, 2.02f); E_Glz(V(12.24f, 0, TK + .014f), 180, 1, 1.05f, 2.02f); E_Glz(V(13.33f, 0, TK + .014f), 180, 2, 1.05f, 2.02f);

            // ── 왼쪽: 옷장, 큰 산수화, 캠퍼스 모형, 괘종시계 ──
            E_LongClock(V(.66f, 0, TK + .014f), 180); E_WardHide(V(TK + .014f, 0, 2.15f), 270); E_Frame(V(TK + .010f, 1.80f, 5.15f), 270, "ink", 2.30f, 1.04f, "gold", .07f); E_Cred(V(TK + .014f, 0, 5.15f), 270, 2.4f, .74f, "walnut", .42f, "gold"); I("e_gift3", V(.36f, .74f, 4.35f), 20, () => E_Pot(Vector3.zero, 2), 0, 0, false); I("e_gift1", V(.34f, .74f, 5.15f), 270, () => E_Pot(Vector3.zero, 0), 0, 0, false); I("e_gift4", V(.36f, .74f, 5.95f), 40, () => E_Pot(Vector3.zero, 3), 0, 0, false);
            E_Campus(V(2.75f, 0, 6.15f), 0); E_Ficus(V(.68f, 0, 7.25f), 20, 1.75f, 3); E_Ficus(V(15.62f, 0, 7.98f - .0f), 110, 1.2f, 3); E_Coat(V(.50f, 0, 3.25f), 60, 1); E_Umb(V(.30f, 0, 3.62f), 250, "e_navy", 7); E_Snake(V(8.1f, .642f, 8.28f), 30, 3, .8f);
            Papers(V(11.9f, .011f, 2.0f), 5, .7f, .4f); Papers(V(4.4f, .001f, 3.6f), 3, .4f, .5f); E_Slippers(V(14.55f, 0, 5.05f), 250, "e_choc");
        }
    }
}
