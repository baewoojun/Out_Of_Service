using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 그룹 E 가구: 중역 책상, 장식장, 옷걸이, 화초, 취미 물건. 원점 = 바닥 뒤 가운데(벽 쪽), 앞 = -z. (가운데) 는 가운데가 원점
namespace HanulBuild
{
    public static partial class Uni
    {
        // ── 책상·의자 ──
        // 나무 중역 책상: 앉는 쪽 -z, 손님 쪽 판이 z=0. 깊이 d
        static void E_Exec(Vector3 p, float yaw, float w = 1.8f, string m = "walnut", float d = .85f, string hw = "gold") => I($"e_exec_{F1(w)}_{m}_{F1(d)}_{hw}", p, yaw, () =>
        {
            k.RBox(m, V(0, .722f, -d / 2), V(w, .046f, d), .010f); B(m, -w / 2 + .03f, w / 2 - .03f, .672f, .699f, -d + .03f, -.03f, .004f); float pw = Mathf.Min(.46f, w * .27f);
            foreach (int s in new[] { -1, 1 })
            {
                float a = s > 0 ? w / 2 - .05f - pw : -w / 2 + .05f, e = a + pw; B(m, a, e, .06f, .672f, -d + .07f, -.06f); B("dark", a + .01f, e - .01f, 0, .06f, -d + .09f, -.07f, .002f); float[] y = { .075f, .345f, .50f, .655f };
                for (int i = 0; i < 3; i++) { float ym = (y[i] + y[i + 1]) / 2, xm = (a + e) / 2; B(m, a + .015f, e - .015f, y[i] + .006f, y[i + 1] - .006f, -d + .054f, -d + .072f, .005f); k.Bar(hw, V(xm - .05f, ym, -d + .038f), V(xm + .05f, ym, -d + .038f), .010f, .010f, .002f); foreach (int q in new[] { -1, 1 }) k.Box(hw, xm + q * .045f - .004f, xm + q * .045f + .004f, ym - .004f, ym + .004f, -d + .038f, -d + .056f, "111100"); }
            }
            B(m, -w / 2 + .05f + pw, w / 2 - .05f - pw, .10f, .672f, -.085f, -.06f, .002f); int n = w > 1.7f ? 4 : 3; float cw = (w - .14f) / n; for (int i = 0; i < n; i++) { float x = -w / 2 + .07f + cw * i; B(m, x + .03f, x + cw - .03f, .13f, .63f, -.060f, -.048f, .005f); }
            k.ColB(-w / 2, w / 2, .6f, .745f, -d, 0); foreach (int s in new[] { -1, 1 }) k.ColB(s * w / 2, s * (w / 2 - .05f - pw), 0, .7f, -d, 0); k.ColB(-w / 2, w / 2, .1f, .7f, -.1f, -.04f);
        });
        // 등이 높은 가죽 의자 (가운데)
        static void E_Boss(Vector3 p, float yaw, string m = "lBlack", string fr = "dark") => I($"e_boss_{m}_{fr}", p, yaw, () =>
        {
            for (int i = 0; i < 5; i++) { float a = i * 72 * Mathf.Deg2Rad; var d = V(Mathf.Sin(a), 0, Mathf.Cos(a)); k.Bar(fr, V(0, .11f, 0), d * .30f + V(0, .08f, 0), .045f, .035f, .008f); k.Cyl2("rubber", d * .30f + V(0, .03f, 0) - V(d.z, 0, -d.x) * .022f, V(d.z, 0, -d.x), .030f, .044f, 8); }
            k.Cyl("dark", V(0, .09f, 0), .035f, .28f, 10); B("dark", -.13f, .13f, .36f, .39f, -.13f, .14f); k.RBox(m, V(0, .435f, -.01f), V(.54f, .10f, .54f), .035f); k.RBox(m, V(0, .485f, -.03f), V(.46f, .05f, .46f), .019f);
            At(V(0, .52f, .245f), 0, () => { k.RBox(m, V(0, .33f, 0), V(.54f, .72f, .10f), .045f); for (int i = 0; i < 3; i++) k.RBox(m, V(0, .12f + i * .185f, -.055f), V(.46f, .175f, .05f), .019f); k.RBox(m, V(0, .62f, -.055f), V(.36f, .13f, .06f), .020f); k.RBox(fr, V(0, .30f, .055f), V(.30f, .50f, .012f), .004f); }, 9);
            foreach (int s in new[] { -1, 1 }) { k.Tube(fr, .014f, 6, 2, V(s * .22f, .40f, .05f), V(s * .31f, .42f, .05f), V(s * .32f, .62f, .10f)); k.Tube(fr, .014f, 6, 1, V(s * .32f, .62f, .10f), V(s * .32f, .62f, -.18f)); k.RBox(m, V(s * .315f, .645f, -.03f), V(.075f, .04f, .32f), .018f); }
            k.Col(V(0, .6f, .04f), V(.6f, 1.2f, .6f));
        });
        // 손님 의자: 쇠파이프 틀 (가운데)
        static void E_Guest(Vector3 p, float yaw, string m = "clothG", string fr = "chrome") => I($"e_guest_{m}_{fr}", p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 })
            {
                k.Tube(fr, .0125f, 6, 2, V(s * .24f, .64f, .18f), V(s * .25f, .655f, -.12f), V(s * .25f, .62f, -.22f), V(s * .25f, .05f, -.23f), V(s * .25f, .014f, -.18f), V(s * .25f, .014f, .22f)); k.Bar(fr, V(s * .20f, .40f, -.22f), V(s * .20f, .41f, .20f), .022f, .012f, .002f); k.Bar(fr, V(s * .20f, .41f, .20f), V(s * .20f, .82f, .27f), .022f, .012f, .002f); k.Bar(fr, V(s * .20f, .60f, .225f), V(s * .245f, .64f, .18f), .014f, .014f, .002f); k.RBox("dark", V(s * .247f, .668f, .02f), V(.045f, .022f, .26f), .008f);
            }
            k.Tube(fr, .0125f, 6, 1, V(-.25f, .014f, .22f), V(.25f, .014f, .22f)); k.Tube(fr, .0125f, 6, 1, V(-.25f, .40f, -.225f), V(.25f, .40f, -.225f)); k.RBox(m, V(0, .435f, -.02f), V(.46f, .06f, .46f), .020f); At(V(0, .72f, .235f), 0, () => k.RBox(m, Vector3.zero, V(.44f, .36f, .045f), .020f), 10); k.Col(V(0, .42f, 0), V(.5f, .84f, .48f));
        });
        // 네모·둥근 탁자 (가운데)
        static void E_Table(Vector3 p, float yaw, float w = 1.6f, float d = .85f, string top = "oakl", string leg = "dgrey") => I($"e_table_{F1(w)}_{F1(d)}_{top}_{leg}", p, yaw, () =>
        {
            k.RBox(top, V(0, .712f, 0), V(w, .032f, d), .008f); B(leg, -w / 2 + .08f, w / 2 - .08f, .655f, .695f, -d / 2 + .08f, d / 2 - .08f, .003f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { B(leg, a * (w / 2 - .075f) - .024f, a * (w / 2 - .075f) + .024f, 0, .696f, b * (d / 2 - .075f) - .024f, b * (d / 2 - .075f) + .024f, .005f); k.Col(V(a * (w / 2 - .075f), .35f, b * (d / 2 - .075f)), V(.06f, .7f, .06f)); }
            k.ColB(-w / 2, w / 2, .62f, .73f, -d / 2, d / 2);
        });
        static void E_Round(Vector3 p, float r = .55f, string top = "white") => I($"e_round_{F1(r)}_{top}", p, 0, () => { k.Cyl(top, V(0, .698f, 0), r, .030f, 24); k.Cyl("steel", V(0, .02f, 0), .035f, .68f, 12); k.Lathe("steel", Vector3.zero, 20, P(r * .58f, 0), P(r * .58f, .010f), P(.05f, .028f)); k.Cyl("dgrey", V(0, .68f, 0), .12f, .018f, 12); k.ColB(-r * .8f, r * .8f, .6f, .73f, -r * .8f, r * .8f); k.Col(V(0, .35f, 0), V(.1f, .7f, .1f)); });
        // 낮은 장: 문짝 n 개
        static void E_Cred(Vector3 p, float yaw, float w = 1.6f, float h = .78f, string m = "walnut", float d = .45f, string hw = "steel") => I($"e_cred_{F1(w)}_{F1(h)}_{m}_{F1(d)}_{hw}", p, yaw, () =>
        {
            k.RBox(m, V(0, h - .014f, -d / 2), V(w, .028f, d), .006f); B(m, -w / 2 + .012f, w / 2 - .012f, .06f, h - .028f, -d + .03f, -.002f, .003f); B("dark", -w / 2 + .04f, w / 2 - .04f, 0, .06f, -d + .06f, -.02f, .002f); int n = Mathf.Max(2, Mathf.RoundToInt(w / .45f)); float c = (w - .04f) / n;
            for (int i = 0; i < n; i++) { float x = -w / 2 + .02f + i * c; B(m, x + .003f, x + c - .003f, .068f, h - .036f, -d + .010f, -d + .030f, .004f); float hx = i % 2 == 0 ? x + c - .035f : x + .035f; B(hw, hx - .006f, hx + .006f, h * .58f, h * .58f + .11f, -d - .010f, -d + .011f, .003f); }
            k.ColB(-w / 2, w / 2, 0, h, -d, 0);
        });
        // 유리 장식장. kind 0 상패·트로피 1 도자기 2 빈 장 3 모형·책
        static void E_Glz(Vector3 p, float yaw, int kind = 0, float w = .9f, float h = 1.95f, string m = "walnut") => I($"e_glz_{kind}_{F1(w)}_{F1(h)}_{m}", p, yaw, () =>
        {
            float d = .40f, t = .024f, yb = .62f; foreach (int s in new[] { -1, 1 }) B(m, s > 0 ? w / 2 - t : -w / 2, s > 0 ? w / 2 : -w / 2 + t, 0, h, -d, 0, .003f); B(m, -w / 2 - .012f, w / 2 + .012f, h, h + .03f, -d - .012f, 0, .006f); k.Box(m, -w / 2 + t, w / 2 - t, .05f, h, -.012f, -.010f, "000010"); B(m, -w / 2 + t, w / 2 - t, .04f, yb, -d + .022f, -.012f, .002f); B("dark", -w / 2 + t, w / 2 - t, 0, .045f, -d + .04f, -d + .06f, .001f);
            foreach (int s in new[] { -1, 1 })
            {
                float a = s < 0 ? -w / 2 + t + .002f : .002f, e = s < 0 ? -.002f : w / 2 - t - .002f; B(m, a, e, .055f, yb - .012f, -d + .004f, -d + .022f, .004f); B("gold", s * .04f - .005f, s * .04f + .005f, yb * .55f, yb * .55f + .10f, -d - .014f, -d + .005f, .002f);
                B(m, a, e, yb + .004f, yb + .044f, -d, -d + .018f, .002f); B(m, a, e, h - .044f, h - .004f, -d, -d + .018f, .002f); B(m, a, a + .036f, yb + .044f, h - .044f, -d, -d + .018f, .002f); B(m, e - .036f, e, yb + .044f, h - .044f, -d, -d + .018f, .002f); k.Box("glass", a + .036f, e - .036f, yb + .044f, h - .044f, -d + .008f, -d + .009f, "000010"); B("gold", s * .020f - .004f, s * .020f + .004f, 1.15f, 1.24f, -d - .012f, -d + .002f, .002f);
            }
            float st = (h - yb) / 3; for (int i = 0; i < 3; i++)
            {
                float y = yb + i * st; if (i > 0) B("glassD", -w / 2 + t, w / 2 - t, y - .008f, y, -d + .03f, -.014f, .001f); else B(m, -w / 2 + t, w / 2 - t, y, y + .002f, -d + .03f, -.014f, .0005f); y += .0025f; float q = w - .14f;
                for (int j = 0; j < 4; j++)
                {
                    float x = -w / 2 + .07f + q * (j + .5f) / 4, z = -d * .48f + (j % 2) * .04f; int g = i * 4 + j; if (kind == 2) { if (g == 5) E_Trinket(V(x, y, z), 2); continue; }
                    if (kind == 0) { if (g % 3 == 0) At(V(x, y, z), g * 9 - 30, () => E_Trophy(g % 2 == 0 ? 0 : 2, .22f + g % 4 * .025f)); else if (g % 3 == 1) E_Trinket(V(x, y, z), 2); else if (g != 5) At(V(x, y, z), g * 5 - 20, () => E_Trophy(1, .24f)); }
                    else if (kind == 1) E_Pot(V(x, y, z), g); else { if (g % 4 == 3) E_Trinket(V(x, y, z), 0); else if (g % 2 == 0) E_Lean(V(x - .06f, y, z + .02f), 3, g + 20, 6); else E_Trinket(V(x, y, z), g % 5); }
                }
            }
            k.Col(V(0, h / 2, -d / 2), V(w, h, d));
        });
        // 도자기 몇 가지 (높이 .25 안쪽)
        static void E_Pot(Vector3 p, int v) => At(p, 0, () =>
        {
            string m = v % 3 == 0 ? "porc" : v % 3 == 1 ? "e_celad" : "e_bisque"; switch (v % 4)
            {
                case 0: k.Lathe(m, Vector3.zero, 14, P(0, 0), P(.04f, 0), P(.085f, .05f), P(.10f, .11f), P(.085f, .17f), P(.045f, .20f), P(.048f, .215f), P(.040f, .215f), P(.035f, .19f)); break;
                case 1: k.Lathe(m, Vector3.zero, 12, P(0, 0), P(.035f, 0), P(.04f, .02f), P(.065f, .13f), P(.06f, .18f), P(.02f, .215f), P(.018f, .235f), P(.030f, .25f), P(.024f, .25f), P(.010f, .22f)); break;
                case 2: k.Lathe(m, Vector3.zero, 14, P(0, 0), P(.035f, 0), P(.035f, .012f), P(.085f, .065f), P(.088f, .068f), P(.080f, .066f), P(.03f, .018f), P(0, .016f)); break;
                default: k.Lathe(m, Vector3.zero, 12, P(0, 0), P(.05f, 0), P(.062f, .06f), P(.055f, .11f), P(.03f, .135f), P(.012f, .14f), P(.014f, .16f), P(0, .165f)); E_Taper(m, V(.05f, .06f, 0), V(.10f, .115f, 0), .012f, .007f, 6); break;
            }
        });

        // ── 옷걸이 ── v: 0 빈 것 1 긴 외투 2 실험 가운 3 니트와 모자
        static void E_Coat(Vector3 p, float yaw, int v = 1) => I("e_coat_" + v, p, yaw, () =>
        {
            string m = "walnut"; k.Cyl(m, V(0, .06f, 0), .020f, 1.68f, 8); k.Lathe(m, V(0, 1.74f, 0), 8, P(.020f, 0), P(.032f, .02f), P(.02f, .05f), P(0, .06f)); for (int i = 0; i < 4; i++) At(Vector3.zero, i * 90 + 45, () => k.Tube(m, .014f, 6, 2, V(0, .26f, .015f), V(0, .12f, .10f), V(0, .014f, .25f)));
            for (int i = 0; i < 6; i++) At(V(0, i % 2 == 0 ? 1.66f : 1.52f, 0), i * 60, () => { k.Tube(m, .008f, 5, 2, V(0, 0, .015f), V(0, .01f, .09f), V(0, .07f, .13f)); E_Ball(m, V(0, .075f, .132f), .013f, .013f, .013f, 6, 4); });
            if (v == 1) E_Garb(V(0, 1.69f, -.14f), 0, "e_choc", 1.06f); else if (v == 2) E_Garb(V(0, 1.69f, -.14f), 0, "cloth", .98f); else if (v == 3) { E_Garb(V(0, 1.69f, -.14f), 0, "e_sage", .66f); At(V(.10f, 1.63f, .10f), 30, () => k.Lathe("e_kh2", Vector3.zero, 14, P(.15f, 0), P(.15f, .004f), P(.088f, .012f), P(.082f, .09f), P(.05f, .105f), P(0, .10f)), 14); }
            k.Col(V(0, .9f, 0), V(.3f, 1.8f, .3f));
        });
        // 걸린 윗옷. p = 목덜미(고리). L = 길이
        static void E_Garb(Vector3 p, float yaw, string m, float L) => At(p, yaw, () =>
        {
            E_Surf(m, 18, 7, (u, v) => { float a = u * 6.2832f - 1.5708f, t = 1 - v; float w = t < .16f ? Mathf.Lerp(.055f, .205f, Mathf.Pow(t / .16f, .6f)) : Mathf.Lerp(.205f, .235f, t), d = t < .16f ? Mathf.Lerp(.045f, .075f, t / .16f) : .075f + .03f * t; float f = 1 + (.06f + .12f * t) * Mathf.Sin(a * 7 + t * 2) * Mathf.Clamp01(t * 3); return V(w * Mathf.Cos(a) * f, -t * L - .02f, d * Mathf.Sin(a) * f); }, true, 1.2f, L);
            foreach (int s in new[] { -1, 1 })
            {
                E_Surf(m, 8, 5, (u, v) => { float a = u * 6.2832f, t = 1 - v; return V(s * (.175f + .075f * t) + Mathf.Cos(a) * (.056f - .010f * t), -.085f - t * .56f, -.01f - .03f * t + Mathf.Sin(a) * (.056f - .012f * t)); }, true, .35f, .56f);
                Vector3 a0 = V(s * .012f, -.30f, -.100f), a1 = V(s * .050f, -.04f, -.062f), a2 = V(s * .10f, -.07f, -.076f), a3 = V(s * .06f, -.26f, -.108f); k.Quad(m, a0, a1, a2, a3); k.Quad(m, a3, a2, a1, a0);
            }
            for (int i = 0; i < 3; i++) k.Cyl2("dark", V(.015f, -.36f - i * .13f, -.100f - i * .004f), Vector3.back, .009f, .006f, 6);
        });

        // ── 화초 ── 화분 0 흰 1 흙 2 청자 3 검정
        static void E_PotG(int s, float r, float h) { string m = new[] { "white", "e_terra", "e_celad", "e_blk" }[s % 4]; k.Lathe(m, Vector3.zero, 14, P(0, 0), P(r * .70f, 0), P(r * .94f, h * .88f), P(r, h * .9f), P(r, h), P(r * .86f, h), P(r * .84f, h * .86f)); k.Cyl("e_soil", V(0, h * .84f, 0), r * .85f, h * .04f, 12); }
        // 고무나무: 높이 h. 일부 잎이 시들었다
        static void E_Ficus(Vector3 p, float yaw, float h = 1.5f, int pot = 0) => I($"e_ficus_{F1(h)}_{pot}", p, yaw, () =>
        {
            E_PotG(pot, .17f, .30f); for (int j = 0; j < 3; j++)
            {
                float H = h * (1 - j * .16f) - .26f, lx = (j - 1) * .10f, lz = (j % 2) * .07f - .03f, x0 = j * .03f - .03f; k.Tube("walnut", .010f, 6, 2, V(x0, .25f, 0), V(lx * .6f, .25f + H * .5f, lz * .6f), V(lx, .25f + H, lz)); int n = 9 - j;
                for (int i = 0; i < n; i++) { float t = .28f + .72f * i / (n - 1f); E_Blade(i < 2 ? "e_leafL" : "e_leaf", V(Mathf.Lerp(x0, lx, t), .25f + H * t, lz * t), i * 137.5f + j * 50, .25f - .06f * t, .115f - .02f * t, i == n - 1 ? 15 : 50 + (i < 2 ? 35 : 0), i < 2 ? 70 : 34, 4, true); }
            }
            k.Col(V(0, .4f, 0), V(.34f, .8f, .34f));
        });
        // 산세비에리아
        static void E_Snake(Vector3 p, float yaw, int pot = 0, float s = 1) => I($"e_snake_{pot}_{F1(s)}", p, yaw, () => { E_PotG(pot, .13f * s, .20f * s); for (int i = 0; i < 11; i++) { float a = i * 2.4f, r = .018f * Mathf.Sqrt(i) * s; E_Blade(i % 4 == 3 ? "e_leafL" : "e_leaf", V(Mathf.Sin(a) * r, .17f * s, Mathf.Cos(a) * r), a * 57.3f, (.48f - i * .016f) * s, .052f * s, 2 + i * .8f, 10 + i % 3 * 6, 4); } }, 0, 0, false);
        // 난초: 가는 잎과 꽃대. v 홀수 = 꽃 없이 마름
        static void E_Orchid(Vector3 p, float yaw, int v = 0, int pot = 3) => I($"e_orchid_{v}_{pot}", p, yaw, () =>
        {
            float H = .17f; string m = new[] { "white", "e_terra", "e_celad", "e_blk" }[pot % 4], fl = v % 4 == 0 ? "e_hanji" : "yellow"; k.Lathe(m, Vector3.zero, 12, P(.062f, 0), P(.048f, .012f), P(.056f, .10f), P(.078f, H - .01f), P(.082f, H), P(.070f, H), P(.064f, H - .03f)); k.Cyl("e_soil", V(0, H - .03f, 0), .066f, .008f, 10); bool dry = v % 2 == 1;
            for (int i = 0; i < 13; i++) { int h = E_H("o" + v + i); E_Blade((dry && i % 2 == 0) || i == 12 ? "e_leafL" : "e_leaf", V(Mathf.Sin(i * 2.4f) * .02f, H - .02f, Mathf.Cos(i * 2.4f) * .02f), i * 137.5f + h % 20, .30f + h % 17 * .009f, .013f, 8 + h % 14, 70 + h % 40 + (dry ? 30 : 0), 5); }
            if (!dry) for (int j = 0; j < 2; j++)
                {
                    float s = j * 2 - 1; Vector3 a = V(s * .01f, H - .02f, 0), b = V(s * .06f, .42f, -.02f), c = V(s * .14f, .54f - j * .05f, -.05f); k.Tube("e_leaf", .0022f, 4, 3, a, b, c);
                    for (int i = 0; i < 3; i++) At(Vector3.Lerp(b, c, .35f + i * .32f) + V(0, .005f, 0), i * 70 + j * 40, () => { for (int g = 0; g < 5; g++) k.At(Vector3.zero, Quaternion.Euler(0, 0, g * 72) * Quaternion.Euler(-30, 0, 0), () => { k.Quad(fl, V(-.007f, .004f, 0), V(0, .036f, 0), V(.007f, .004f, 0), V(0, 0, 0)); k.Quad(fl, V(0, 0, 0), V(.007f, .004f, 0), V(0, .036f, 0), V(-.007f, .004f, 0)); }); });
                }
        }, 0, 0, false);
        // 깔개와 술
        static void E_Rug(Vector3 p, float yaw, float w, float d) => I($"e_rug_{F1(w)}_{F1(d)}", p, yaw, () => { k.Box("carpR", -w / 2, w / 2, 0, .010f, -d / 2, d / 2, "110011"); E_Img("rug", V(0, .0102f, 0), Vector3.right, Vector3.forward, w, d); int n = Mathf.RoundToInt(d / .06f); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < n; i++) k.Box("ivory", s > 0 ? w / 2 : -w / 2 - .05f, s > 0 ? w / 2 + .05f : -w / 2, .001f, .004f, -d / 2 + (i + .25f) * d / n, -d / 2 + (i + .75f) * d / n, "000100"); }, 0, 0, false);
        // 족자
        static void E_Scroll(Vector3 p, float yaw, string cell, float w, float h, string silk = "e_sage") => I($"e_scroll_{cell}_{F1(w)}_{silk}", p, yaw, () =>
        {
            float W = w / 2 + .05f, T = h / 2 + .20f, Bt = -h / 2 - .14f; k.Box(silk, -W, W, Bt, T, -.008f, -.002f, "110010"); E_Img(cell, V(0, 0, -.0086f), Vector3.right, Vector3.up, w, h); k.Cyl2("walnut", V(-W - .025f, Bt, -.012f), Vector3.right, .012f, 2 * W + .05f, 8); foreach (int s in new[] { -1, 1 }) k.Cyl2("ivory", V(s * (W + .025f), Bt, -.012f), V(s, 0, 0), .015f, .02f, 8);
            k.Cyl2("walnut", V(-W, T, -.007f), Vector3.right, .006f, 2 * W, 6); foreach (int s in new[] { -1, 1 }) k.Bar("e_choc", V(s * W * .5f, T, -.007f), V(0, T + .07f, -.007f), .002f, .002f, .0005f); k.Cyl2("steel", V(0, T + .07f, 0), Vector3.back, .004f, .016f, 6);
        }, 0, 0, false);
        // 커피 자리 (쟁반, 폭 .5)
        static void E_Coffee(Vector3 p, float yaw, int v = 0) => I("e_coffee_" + v, p, yaw, () =>
        {
            k.RBox("walnut", V(0, .008f, 0), V(.50f, .016f, .30f), .006f); At(V(0, .016f, 0), 0, () =>
            {
                E_Kettle(V(.14f, 0, .02f), 20, v == 1 ? "white" : "steel"); k.Lathe("glass", V(-.13f, 0, .04f), 12, P(0, .001f), P(.058f, .001f), P(.062f, .05f), P(.04f, .11f), P(.042f, .13f)); k.Cyl("e_choc", V(-.13f, .003f, .04f), .056f, .022f, 10); k.Lathe("porc", V(-.13f, .13f, .04f), 12, P(.050f, 0), P(.052f, .006f), P(.028f, .008f), P(.058f, .085f), P(.054f, .085f), P(.02f, .02f));
                E_Surf("paper1", 10, 2, (u, t) => { float a = u * 6.2832f, r = .022f + .036f * t + .003f * Mathf.Sin(a * 8) * t; return V(-.13f + Mathf.Cos(a) * r, .15f + t * .085f, .04f + Mathf.Sin(a) * r); }, true); E_Mug(V(-.02f, 0, -.07f), 40, "porc"); E_Mug(V(-.12f, 0, -.09f), 160, "e_celad"); k.Cyl("maroon", V(.03f, 0, .09f), .038f, .12f, 10); k.Cyl("steel", V(.03f, .12f, .09f), .039f, .012f, 10);
            });
        }, 0, 0, false);

        // ── 취미 ──
        // 바둑판 (가운데) · 두다 만 판. tall = 의자에 앉아 두는 높이
        static void E_Go(Vector3 p, float yaw, bool tall = false) => I("e_go_" + tall, p, yaw, () =>
        {
            float H = tall ? .60f : .27f, s = .225f; B("oakl", -s, s, H - .15f, H, -s - .015f, s + .015f, .005f); E_Img("goban", V(0, H + .0008f, 0), Vector3.right, Vector3.forward, .43f, .455f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Lathe("oakl", V(a * .16f, 0, b * .17f), 8, P(0, 0), P(.022f, 0), P(.042f, (H - .15f) * .6f), P(.028f, H - .15f));
            int n = 0; for (int i = 0; i < 46; i++) { int h = E_H("go" + i * 7); int gx = (h % 17) - 8, gz = (h / 19 % 17) - 8; if (gx > 3 && gz < -2) continue; k.Lathe(n++ % 2 == 0 ? "dark" : "porc", V(gx * .0215f, H + .001f, gz * .0228f), 6, P(.0100f, .002f), P(.0065f, .0065f), P(0, .0075f)); }
            foreach (int q in new[] { -1, 1 }) At(V(q * .34f, tall ? H - .14f : 0, q * .10f), 0, () => { k.Lathe("redwood", Vector3.zero, 14, P(0, 0), P(.05f, 0), P(.072f, .045f), P(.062f, .085f), P(.055f, .085f), P(.055f, .06f)); k.Cyl(q > 0 ? "dark" : "porc", V(0, .058f, 0), .056f, .006f, 10); k.Lathe("redwood", V(q * .005f, .0f, q * .15f), 12, P(0, 0), P(.062f, 0), P(.064f, .014f), P(0, .022f)); });
            if (tall) { foreach (int q in new[] { -1, 1 }) B("oakl", q > 0 ? .235f : -.44f, q > 0 ? .44f : -.235f, H - .16f, H - .14f, -.30f, .30f, .004f); B("oakl", -.44f, .44f, H - .19f, H - .16f, -.05f, .05f, .002f); }
            k.Col(V(0, H / 2, 0), V(tall ? .88f : .46f, H, .5f));
        });
        // 골프 가방 (벽에 기대 세움)
        static void E_Golf(Vector3 p, float yaw, string m = "navy") => I("e_golf_" + m, p, yaw, () =>
        {
            At(V(0, 0, -.24f), 0, () =>
            {
                k.Lathe(m, Vector3.zero, 14, P(0, 0), P(.125f, 0), P(.13f, .03f), P(.115f, .30f), P(.12f, .78f), P(.135f, .80f), P(.135f, .87f), P(.118f, .87f), P(.115f, .80f)); k.Cyl("dark", V(0, .80f, 0), .115f, .01f, 12); k.RBox(m, V(0, .36f, -.13f), V(.20f, .42f, .09f), .03f); k.RBox("white", V(0, .34f, -.178f), V(.12f, .12f, .006f), .002f); k.RBox(m, V(.125f, .45f, 0), V(.07f, .36f, .15f), .025f); k.Tube("dark", .012f, 5, 3, V(-.12f, .80f, .0f), V(-.20f, .62f, 0), V(-.19f, .34f, 0), V(-.12f, .22f, 0));
                for (int i = 0; i < 8; i++)
                {
                    float a = i * .785f + .3f, r = i % 2 == 0 ? .075f : .035f; Vector3 t = V(Mathf.Sin(a) * r, .80f, Mathf.Cos(a) * r), e = V(Mathf.Sin(a) * r * 1.35f, 1.00f + i * 37 % 23 * .008f, Mathf.Cos(a) * r * 1.35f); k.Tube("steel", .0055f, 5, 1, t, e);
                    if (i < 3) E_Ball(new[] { "dark", "maroon", "e_navy" }[i], e + V(.02f, .01f, 0), .058f, .045f, .050f, 8, 5); else At(e, i * 50, () => k.RBox("chrome", V(.028f, .0f, 0), V(.075f, .05f, .014f), .006f), 0, 18);
                }
            }, 8); k.Col(V(0, .5f, -.18f), V(.32f, 1.0f, .34f));
        });
        // 퍼팅 매트 (가운데, x 방향) 길이 L. 공 셋
        static void E_Putt(Vector3 p, float yaw, float L = 2.6f) => I("e_putt_" + F1(L), p, yaw, () =>
        {
            float a = L / 2 - .4f, b = L / 2 - .12f; k.Box("turf", -L / 2, a, 0, .009f, -.19f, .19f, "110111"); k.Quad("turf", V(a, .009f, -.19f), V(a, .009f, .19f), V(b, .07f, .19f), V(b, .07f, -.19f)); k.Box("turf", b, L / 2, 0, .07f, -.19f, .19f, "010111"); k.Quad("dark", V(a, 0, -.19f), V(a, .009f, -.19f), V(b, .07f, -.19f), V(b, 0, -.19f)); k.Quad("dark", V(b, 0, .19f), V(b, .07f, .19f), V(a, .009f, .19f), V(a, 0, .19f));
            k.Cyl("gi", V(L / 2 - .06f, .0702f, 0), .05f, .0006f, 14); k.Box("white", -L / 2 + .30f, -L / 2 + .312f, .0092f, .0096f, -.19f, .19f, "000100"); foreach (var (x, z) in new[] { (.35f, .03f), (.62f, -.06f), (1.45f, .08f) }) E_Ball("porc", V(-L / 2 + x, .031f, z), .0213f, .0213f, .0213f, 8, 5);
        }, 0, 0, false);
        static void E_Putter(Vector3 p, float yaw, float lean) => I("e_putter" + F1(lean / 100), p, yaw, () => { k.RBox("steel", V(.03f, .012f, 0), V(.11f, .022f, .025f), .005f); k.Tube("steel", .005f, 5, 1, V(-.01f, .02f, 0), V(-.01f, .62f, 0)); k.Tube("dark", .011f, 6, 1, V(-.01f, .62f, 0), V(-.01f, .88f, 0)); }, lean, 0, false);
        // 모형 비행기 (가운데, 앞 = -z). L = 길이. 0 프로펠러 1 쌍발 여객기 2 제트 3 글라이더 4 복엽기
        static void E_PlaneG(int kind, float L, string m, string m2)
        {
            void Wing(string w, float y, float z, float span, float c0, float c1, float swp, float dih, float th = .12f, bool half = false) => E_Surf(w, 4, 8, (u, v) => { float a = half ? u : Mathf.Abs(u * 2 - 1), b = v * 6.2832f, c = Mathf.Lerp(c0, c1, a) * L; float x = half ? u : (u * 2 - 1); return V(x * span * L * (half ? 1 : .5f), y * L + a * dih * L + Mathf.Sin(b) * c * th * .5f, z * L + a * swp * L - Mathf.Cos(b) * c * .5f); }, false, span * L, (c0 + c1) * L);
            float R = kind == 1 ? .062f : kind == 2 ? .05f : kind == 3 ? .03f : .07f; var pr = kind == 3 ? new[] { P(0, -.5f), P(.008f, -.48f), P(.012f, -.05f), P(R, .20f), P(R * .9f, .38f), P(0, .5f) } : new[] { P(0, -.5f), P(.014f, -.49f), P(R * .75f, -.12f), P(R, .08f), P(R * .96f, .30f), P(R * .62f, .43f), P(0, .5f) };
            k.At(Vector3.zero, Quaternion.Euler(-90, 0, 0), () => k.Lathe(m, Vector3.zero, 10, pr.Select(q => q * L).ToArray()));
            if (kind == 4) { foreach (float y in new[] { -.03f, .13f }) Wing(m2, y, -.16f, .95f, .15f, .13f, 0, .01f); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -.20f, -.12f }) k.Bar("maple", V(s * .30f, -.03f, z) * L, V(s * .30f, .135f, z) * L, .008f * L, .014f * L, .001f); }
            else Wing(m2, kind == 1 ? -.03f : kind == 3 ? .02f : -.01f, kind == 2 ? .10f : -.06f, kind == 3 ? 1.5f : kind == 2 ? .62f : 1.02f, kind == 2 ? .40f : kind == 3 ? .11f : .21f, kind == 2 ? .10f : kind == 3 ? .05f : .10f, kind == 1 ? .20f : kind == 2 ? .16f : 0, .035f, kind == 2 ? .05f : .12f);
            Wing(m2, .015f, .42f, .34f, .11f, .07f, kind == 1 ? .06f : .01f, 0); k.At(Vector3.zero, Quaternion.Euler(0, 0, 90), () => Wing(kind == 1 ? m2 : m, 0, .41f, .20f, .13f, .07f, .06f, 0, .1f, true)); if (kind != 1) E_Ball("off", V(0, R * .75f, -.12f) * L, R * .62f * L, R * .70f * L, .10f * L, 8, 5);
            if (kind == 0 || kind == 4) { k.At(V(0, 0, -.5f * L), Quaternion.Euler(0, 0, 25), () => { k.RBox("dark", Vector3.zero, V(.025f * L, .26f * L, .01f * L), .001f); E_Ball("steel", V(0, 0, -.005f * L), .022f * L, .022f * L, .03f * L, 6, 4); }); foreach (int s in new[] { -1, 1 }) { k.Bar("steel", V(s * .04f, -.05f, -.20f) * L, V(s * .10f, -.16f, -.22f) * L, .008f * L, .008f * L, .001f); k.Cyl2("rubber", V(s * .095f, -.165f, -.22f) * L, V(s, 0, 0), .035f * L, .022f * L, 10); } }
            if (kind == 1) { foreach (int s in new[] { -1, 1 }) k.At(V(s * .20f, -.065f, -.10f) * L, Quaternion.Euler(-90, 0, 0), () => { k.Lathe("lgrey", Vector3.zero, 8, P(.018f * L, -.06f * L), P(.030f * L, .0f), P(.030f * L, .06f * L), P(.022f * L, .06f * L)); k.Cyl("dark", V(0, .05f * L, 0), .024f * L, .002f, 8); }); foreach (int s in new[] { -1, 1 }) k.Box("blue", s * (R * L + .0006f) - .001f, s * (R * L + .0006f) + .001f, -.004f * L, .010f * L, -.30f * L, .0f, s < 0 ? "100000" : "010000"); }
            if (kind == 2) k.At(V(0, 0, .49f * L), Quaternion.Euler(90, 0, 0), () => k.Lathe("iron", Vector3.zero, 10, P(.030f * L, -.02f * L), P(.026f * L, .02f * L), P(.02f * L, .02f * L), P(0, .0f)));
        }
        // 받침대에 세운 비행기
        static void E_Plane(Vector3 p, float yaw, int kind, float L, string m = "white", string m2 = "lgrey") => I($"e_plane_{kind}_{F1(L)}_{m}_{m2}", p, yaw, () => { float h = L * .38f; k.RBox("e_lac", V(0, .010f, 0), V(L * .32f, .020f, L * .20f), .004f); k.Tube("chrome", .003f + L * .003f, 6, 1, V(0, .02f, .02f), V(0, h - L * .03f, 0)); At(V(0, h, 0), 0, () => E_PlaneG(kind, L, m, m2), -8, 6); }, 0, 0, false);
        // 천장에 매단 비행기. ceil = 천장 점, drop = 내려온 길이
        static void E_PlaneH(Vector3 ceil, float yaw, int kind, float L, float drop, string m = "white", string m2 = "red", float roll = 8) => I($"e_planeh_{kind}_{F1(L)}_{F1(drop)}_{m}_{m2}", ceil, yaw, () => { At(V(0, -drop, 0), 0, () => E_PlaneG(kind, L, m, m2), -5, roll); foreach (var q in new[] { V(-.22f * L, -drop - .01f * L, -.03f * L), V(.22f * L, -drop + .05f * L, -.03f * L), V(0, -drop + .02f * L, .34f * L) }) k.Bar("white", q, V(0, -.002f, 0), .0016f, .0016f, .0003f); k.Cyl("steel", V(0, -.008f, 0), .012f, .008f, 8); }, 0, 0, false);

        // ── 잠자리·이사 ──
        // 접이식 간이침대 (가운데, x 방향 1.88 x .68). v: 0 이불 걷힌 것 1 갠 이불 2 맨 침대
        static void E_Cot(Vector3 p, float yaw, int v = 0) => I("e_cot_" + v, p, yaw, () =>
        {
            float L = 1.88f, w = .66f; foreach (int s in new[] { -1, 1 })
            {
                k.Tube("steel", .013f, 6, 1, V(-L / 2, .34f, s * w / 2), V(L / 2, .34f, s * w / 2)); k.Tube("steel", .013f, 6, 1, V(s * L / 2, .34f, -w / 2), V(s * L / 2, .34f, w / 2));
                foreach (float x in new[] { -.74f, .0f, .74f }) { k.Tube("steel", .011f, 6, 2, V(x, .34f, s * w / 2), V(x + .02f, .05f, s * (w / 2 - .02f)), V(x + .02f, .012f, s * (w / 2 - .08f))); if (s > 0) k.Tube("steel", .011f, 6, 1, V(x + .02f, .012f, -w / 2 + .08f), V(x + .02f, .012f, w / 2 - .08f)); }
            }
            k.RBox("e_olive", V(0, .36f, 0), V(L - .04f, .05f, w - .03f), .018f);
            if (v == 0)
            {
                E_Pad("e_beig", V(-.70f, .435f, .02f), .36f, .13f, .52f); float F(float a, float b) => .022f * Mathf.Sin(a * 13 + b * 5) * Mathf.Cos(b * 9 + a * 3) + .012f * Mathf.Sin(a * 29 + b * 17);
                E_Surf("e_navy", 16, 12, (a, b) => { float x = Mathf.Lerp(-.30f + .10f * Mathf.Sin(b * 4), .90f, a), q = (b - .5f) * 1.02f, e = Mathf.Abs(q) - .33f; float y = .415f + F(a, b) + (a < .12f ? .03f : 0), z = q; if (e > 0) { y = .415f - e * 1.5f + F(a, b) * .4f; z = Mathf.Sign(q) * (.350f + .02f * Mathf.Sin(a * 22)); } return V(x, y, z); }, true, 1.2f, 1);
            }
            else if (v == 1) { for (int i = 0; i < 4; i++) k.RBox(i % 2 == 0 ? "e_navy" : "e_beig", V(.66f, .41f + i * .055f, 0), V(.42f - i * .01f, .054f, .56f - i * .015f), .024f); E_Pad("e_beig", V(.66f, .67f, 0), .40f, .12f, .50f); }
            k.ColB(-L / 2, L / 2, .0f, .42f, -w / 2, w / 2);
        });
        // 손수레 (가운데). 손잡이가 +z
        static void E_Cart(Vector3 p, float yaw) => I("e_cart", p, yaw, () =>
        {
            B("e_safe", -.30f, .30f, .13f, .155f, -.45f, .45f, .006f); k.Box("dark", -.28f, .28f, .155f, .158f, -.43f, .43f, "000100"); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Cyl2("rubber", V(a * .24f - .015f, .06f, b * .36f), Vector3.right, .06f, .03f, 12); B("steel", a * .24f - .025f, a * .24f + .025f, .10f, .13f, b * .36f - .04f, b * .36f + .04f, .002f); }
            k.Tube("steel", .014f, 6, 2, V(-.27f, .14f, .44f), V(-.27f, .80f, .50f), V(-.22f, .88f, .51f), V(.22f, .88f, .51f), V(.27f, .80f, .50f), V(.27f, .14f, .44f)); k.ColB(-.3f, .3f, 0, .16f, -.45f, .45f); k.ColB(-.28f, .28f, .16f, .9f, .42f, .52f);
        });
        // 뽁뽁이 두루마리
        static void E_Wrap(Vector3 p, float yaw, bool lie = false) => I("e_wrap_" + lie, p, yaw, () =>
        {
            void G() { k.Cyl("glassF", Vector3.zero, .17f, .95f, 16); k.Cyl("e_acr", V(0, -.003f, 0), .176f, .956f, 16); k.Cyl("card", V(0, -.006f, 0), .035f, .964f, 10); }
            if (lie) { At(V(-.475f, .178f, 0), 0, G, 0, -90); E_Surf("e_bag", 1, 5, (u, v) => V((u - .5f) * .93f, .006f + .008f * Mathf.Sin(v * 9), -.62f + v * .6f), true); } else At(V(0, .007f, 0), 0, G); k.Col(lie ? V(0, .17f, 0) : V(0, .47f, 0), lie ? V(.95f, .34f, .34f) : V(.3f, .94f, .3f));
        });
        static void E_TapeGun(Vector3 p, float yaw) => I("e_tapegun", p, yaw, () => { k.RBox("red", V(0, .03f, .04f), V(.06f, .06f, .14f), .012f); k.Cyl2("khaki", V(-.026f, .055f, -.06f), Vector3.right, .055f, .052f, 14); k.Cyl2("cream", V(-.028f, .055f, -.06f), Vector3.right, .036f, .056f, 10); }, 0, 0, false);
        // 책이 든 열린 상자 (가운데)
        static void E_BookBox(Vector3 p, float yaw, int v = 0) => I("e_bookbox_" + v, p, yaw, () =>
        {
            float w = .46f, h = .32f, d = .34f; foreach (int s in new[] { -1, 1 }) { k.Box("card", s > 0 ? w / 2 - .005f : -w / 2, s > 0 ? w / 2 : -w / 2 + .005f, 0, h, -d / 2, d / 2); k.Box("card", -w / 2, w / 2, 0, h, s > 0 ? d / 2 - .005f : -d / 2, s > 0 ? d / 2 : -d / 2 + .005f); At(V(0, h, s * d / 2), 0, () => k.Box("card", -w / 2, w / 2, -.002f, .002f, Mathf.Min(0, s * .16f), Mathf.Max(0, s * .16f)), s * (26 + v * 12)); At(V(s * w / 2, h, 0), 0, () => k.Box("card", Mathf.Min(0, s * .16f), Mathf.Max(0, s * .16f), -.002f, .002f, -d / 2, d / 2), 0, -s * (38 - v * 9)); }
            k.Box("card", -w / 2, w / 2, .08f, .085f, -d / 2, d / 2, "000100"); At(V(-.215f, .085f, 0), 0, () => E_Lean(Vector3.zero, 9 + v, v * 9 + 61, 4)); k.ColB(-w / 2, w / 2, 0, h, -d / 2, d / 2);
        });
        // 벽에 기대 놓은 액자. p = 벽 밑선. cell 이 비면 뒤집힌 뒷면
        static void E_LeanFrame(Vector3 p, float yaw, string cell, float w, float h, float lean = 12) => At(p, yaw, () =>
        {
            float H = h / 2 + .03f, W = w / 2 + .03f, a = lean * Mathf.Deg2Rad; I($"e_lframe_{cell}_{F1(w)}_{F1(h)}", V(0, H * Mathf.Cos(a) + .006f, -H * Mathf.Sin(a) - .005f), 0, () =>
            {
                bool bk = string.IsNullOrEmpty(cell); if (bk) k.Box("card", -W, W, -H, H, -.012f, -.010f, "000010"); else E_Img(cell, V(0, 0, -.012f), Vector3.right, Vector3.up, w, h); foreach (int s in new[] { -1, 1 }) { B("walnut", s > 0 ? W - .03f : -W, s > 0 ? W : -W + .03f, -H, H, -.026f, 0, .003f); B("walnut", -W, W, s > 0 ? H - .03f : -H, s > 0 ? H : -H + .03f, -.026f, 0, .003f); }
                if (bk) k.Bar("cream", V(-W * .85f, H * .4f, -.028f), V(W * .85f, H * .4f, -.028f), .004f, .004f, .0008f); k.Box("card", -W, W, -H, H, 0, .001f, "000001");
            }, lean, 0, false);
        });
        // 전기 난로
        static void E_Heater(Vector3 p, float yaw, bool on = false) => I("e_heater_" + on, p, yaw, () =>
        {
            At(V(0, 0, -.12f), 0, () => { B("ivory", -.17f, .17f, .05f, .62f, -.07f, .07f, .03f); k.Box("dark", -.13f, .13f, .18f, .56f, -.0712f, -.0708f, "000010"); for (int i = 0; i < 4; i++) k.Cyl2(on ? "ledA" : "lens", V(-.12f, .24f + i * .085f, -.080f), Vector3.right, .007f, .24f, 6); for (int i = 0; i < 9; i++) k.Box("chrome", -.13f, .13f, .20f + i * .042f, .203f + i * .042f, -.094f, -.092f, "001110"); foreach (int s in new[] { -1, 1 }) { k.RBox("dgrey", V(s * .13f, .025f, 0), V(.05f, .05f, .26f), .01f); k.Box("chrome", s * .13f - .003f, s * .13f + .003f, .19f, .55f, -.095f, -.070f, "110010"); } }); k.Col(V(0, .31f, -.12f), V(.36f, .62f, .24f));
        });
        // 멀티탭과 늘어진 선
        static void E_Strip(Vector3 p, float yaw) => I("e_strip", p, yaw, () => { k.RBox("ivory", V(0, .018f, 0), V(.30f, .036f, .055f), .006f); for (int i = 0; i < 4; i++) k.Cyl("dark", V(-.11f + i * .07f, .0362f, 0), .016f, .0008f, 8); k.Box("maroon", .125f, .138f, .0362f, .0368f, -.006f, .006f, "000100"); k.Tube("ivory", .004f, 5, 4, V(-.15f, .012f, 0), V(-.30f, .005f, -.10f), V(-.52f, .005f, .04f), V(-.75f, .005f, .10f)); k.RBox("dark", V(-.04f, .055f, 0), V(.045f, .04f, .04f), .006f); k.Tube("rubber", .004f, 5, 4, V(-.04f, .07f, 0), V(-.02f, .02f, .10f), V(.12f, .005f, .22f), V(.30f, .005f, .18f)); }, 0, 0, false);
        // 컴퓨터가 떠난 자리에 남은 선 뭉치 (벽 앞)
        static void E_Wires(Vector3 p, float yaw) => I("e_wires", p, yaw, () => { string[] m = { "cyan", "rubber", "ivory", "rubber" }; for (int i = 0; i < 4; i++) { float a = i * .9f; var e = V(Mathf.Cos(a + 2) * .22f + .1f, .006f, -.22f - i * .06f); k.Tube(m[i], .0035f, 4, 4, V(i * .03f, .20f, -.01f), V(i * .05f - .03f, .06f, -.05f), V(Mathf.Cos(a) * .22f, .005f, -.18f - i * .05f), V(Mathf.Cos(a + 1) * .30f, .005f, -.34f), e); k.RBox(i % 2 == 0 ? "glassF" : "dark", e, V(.02f, .012f, .03f), .002f); } k.RBox("white", V(.04f, .22f, -.005f), V(.12f, .08f, .01f), .003f); }, 0, 0, false);
    }
}
