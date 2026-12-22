using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 211 창의·융합공간의 교구·가구. 앞은 -z
namespace HanulBuild
{
    public static partial class Uni
    {
        static void Mats_H6() { K2.Mt("H_fire", "jersey", .5f, 204, 92, 52, .6f, 0, 1f); K2.Mt("H_teal", "jersey", .5f, 38, 120, 122, .6f, 0, 1f); K2.Mt("H_sun", "jersey", .5f, 222, 172, 60, .6f, 0, 1f); K2.Mt("H_rug", "carpet", .9f, 64, 92, 104, .7f, 0, 1.1f); K2.Mt("H_ring", "carpet", .9f, 198, 150, 74, .7f, 0, 1.1f); }
        // 양면 종이 한 장, 펜 선
        static void H_2s(string m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { k.Quad(m, a, b, c, d); k.Quad(m, d, c, b, a); }
        static void H_Ink(string m, float w, params Vector2[] q) { for (int i = 0; i + 1 < q.Length; i++) { Vector2 a = q[i], b = q[i + 1], d = (b - a).normalized * w * .4f, r = new Vector2(d.y, -d.x) / .8f; a -= d; b += d; Vector3 z(Vector2 p) => V(p.x, p.y, 0); k.Quad(m, z(a - r), z(b - r), z(b + r), z(a + r)); } }
        static void H_InkO(string m, float w, float x, float y, float rx, float ry, int n = 14) { var q = new Vector2[n + 1]; for (int i = 0; i <= n; i++) { float a = i * 6.4f / n; q[i] = P(x + Mathf.Cos(a) * rx * (1 + i * .003f), y + Mathf.Sin(a) * ry); } H_Ink(m, w, q); }
        static void H_InkB(string m, float w, float x0, float x1, float y0, float y1) => H_Ink(m, w, P(x0, y0), P(x0 + .01f, y1), P(x1, y1 - .01f), P(x1 - .005f, y0 + .008f), P(x0 - .02f, y0));
        static void H_Scrib(string m, float x, float y, float L, int n, float gap = .05f) { for (int i = 0; i < n; i++) { float e = L * (i == n - 1 ? .6f : .9f + i % 2 * .1f); var q = new List<Vector2>(); for (int j = 0; j <= 7; j++) q.Add(P(x + e * j / 7f, y - i * gap + (j % 2 == 0 ? 0 : .012f + (i * 3 + j) % 3 * .004f))); H_Ink(m, .007f, q.ToArray()); } }
        // 바퀴 달린 접이 탁자 1.5 x .75 (가운데). fold = 상판을 세워 겹쳐 둠
        static void H_Flip(Vector3 p, float yaw, string top = "plyW", bool fold = false) => I($"H_flip_{top}_{fold}", p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * .60f; k.Bar("lgrey", V(x, .085f, -.30f), V(x, .085f, .30f), .05f, .035f, .008f); B("lgrey", x - .025f, x + .025f, .09f, .70f, -.035f, .035f, .006f);
                foreach (int q in new[] { -1, 1 }) { k.Cyl2("rubber", V(x - .014f, .033f, q * .28f), Vector3.right, .033f, .028f, 10); B("dgrey", x - .02f, x + .02f, .045f, .075f, q * .28f - .02f, q * .28f + .02f, .002f); }
            }
            k.Bar("lgrey", V(-.6f, .60f, 0), V(.6f, .60f, 0), .03f, .05f, .004f);
            if (!fold) { k.RBox(top, V(0, .7225f, 0), V(1.5f, .025f, .75f), .006f); k.ColB(-.75f, .75f, .62f, .735f, -.375f, .375f); } else { At(V(0, .74f, -.05f), 0, () => k.RBox(top, V(0, .08f, 0), V(1.5f, .75f, .025f), .006f), 6); k.ColB(-.75f, .75f, 0, 1.2f, -.12f, .06f); }
            foreach (int s in new[] { -1, 1 }) k.ColB(s * .6f - .03f, s * .6f + .03f, 0, .7f, -.32f, .32f);
        });
        // 색 플라스틱 의자
        static void H_Shell(Vector3 p, float yaw, string m, float pitch = 0, float roll = 0) => I("H_shell_" + m, p, yaw, () =>
        {
            k.RBox(m, V(0, .445f, -.01f), V(.43f, .022f, .42f), .009f, 2, V(0, -.018f, 0)); At(V(0, .64f, .215f), 0, () => k.RBox(m, Vector3.zero, V(.42f, .34f, .018f), .008f, 2, V(0, 0, .028f)), 12); k.Bar(m, V(0, .44f, .185f), V(0, .50f, .195f), .34f, .016f, .004f);
            foreach (int s in new[] { -1, 1 }) foreach (int q in new[] { -1, 1 }) k.Tube("steel", .010f, 6, 1, V(s * .14f, .435f, q * .12f), V(s * .215f, 0, q * .215f));
            k.ColB(-.21f, .21f, 0, .46f, -.2f, .22f); k.ColB(-.2f, .2f, .46f, .8f, .18f, .26f);
        }, pitch, roll);
        // 빈백: 앉는 몸통 + 기운 등받이. 앞 = -z
        static void H_Bean(Vector3 p, float yaw, string m) => I("H_bean_" + m, p, yaw, () =>
        {
            // 바닥에 퍼진 몸통은 눌린 앉을 자리, 뒤는 봉긋한 등. 둘이 깊게 겹쳐 한 덩어리로 보인다
            var o = k.M; void Blob(Vector3 c, float sx, float sz, float shear, params Vector2[] pr) { var sh = Matrix4x4.Scale(V(sx, 1, sz)); sh.m21 = shear; k.M = o * Matrix4x4.Translate(c) * sh; k.LatheA(m, Vector3.zero, 18, 80, pr); k.M = o; }
            Blob(V(0, 0, -.05f), 1.04f, 1, 0, P(.40f, 0), P(.49f, .05f), P(.515f, .13f), P(.49f, .21f), P(.40f, .275f), P(.26f, .30f), P(.01f, .29f)); Blob(V(0, .02f, .10f), 1.12f, .86f, .30f, P(.42f, 0), P(.445f, .10f), P(.43f, .24f), P(.375f, .38f), P(.28f, .50f), P(.17f, .575f), P(.07f, .60f), P(.01f, .602f));
            k.Tube("dark", .011f, 5, 3, V(-.05f, .612f, .28f), V(-.04f, .665f, .31f), V(.04f, .665f, .31f), V(.05f, .612f, .28f)); for (int i = 0; i < 3; i++) { float a = (212 + i * 58) * Mathf.Deg2Rad; Vector3 q(float rr, float y) => V(Mathf.Cos(a) * rr * 1.04f, y, Mathf.Sin(a) * rr - .05f); k.Tube("dark", .0025f, 3, 3, q(.492f, .05f), q(.517f, .13f), q(.492f, .212f), q(.402f, .277f)); }
            k.ColB(-.4f, .4f, 0, .34f, -.45f, .4f); k.ColB(-.3f, .3f, .34f, .7f, .1f, .5f);
        });
        // 로봇 팔: 팔이 -z 로 뻗는다. s = 크기, a1·a2·a3 = 세운 자세에서 앞으로 기운 각도
        static void H_Arm(Vector3 p, float yaw, float s, string m, float a1, float a2, float a3, float hold = 0) => I($"H_arm_{F1(s)}_{m}_{a1}_{a2}_{a3}_{hold}", p, yaw, () =>
        {
            Vector3 d(float a) => V(0, Mathf.Cos(a * Mathf.Deg2Rad), -Mathf.Sin(a * Mathf.Deg2Rad)); void J(Vector3 c, float r, float w, string mm) { k.Cyl2(mm, c - V(w / 2, 0, 0), Vector3.right, r, w, 14); k.Cyl2("dark", c - V(w / 2 + .006f * s, 0, 0), Vector3.right, r * .62f, w + .012f * s, 10); }
            k.Cyl("dark", Vector3.zero, .15f * s, .03f * s, 16); k.Lathe(m, V(0, .03f * s, 0), 16, P(.125f * s, 0), P(.12f * s, .10f * s), P(.09f * s, .13f * s), P(.01f * s, .13f * s)); k.Cyl("dark", V(0, .158f * s, 0), .085f * s, .018f * s, 14); B(m, -.075f * s, .075f * s, .176f * s, .33f * s, -.07f * s, .09f * s, .02f * s);
            Vector3 q0 = V(0, .33f * s, 0), q1 = q0 + d(a1) * .44f * s, q2 = q1 + d(a2) * .36f * s, q3 = q2 + d(a3) * .10f * s; J(q0, .075f * s, .17f * s, m); k.Bar(m, q0, q1, .10f * s, .085f * s, .02f * s); J(q1, .062f * s, .15f * s, m); k.Bar(m, q1 + d(a2) * .03f * s, q2, .075f * s, .07f * s, .016f * s); J(q2, .045f * s, .11f * s, "dark"); k.Bar("steel", q2, q3, .05f * s, .05f * s, .008f * s);
            var e = d(a3); foreach (int f in new[] { -1, 1 }) { k.Bar("dark", q3 + V(f * .008f * s, 0, 0), q3 + V(f * .05f * s, 0, 0) + e * .03f * s, .03f * s, .02f * s, .003f * s); k.Bar("dark", q3 + V(f * .045f * s, 0, 0) + e * .02f * s, q3 + V(f * .035f * s, 0, 0) + e * .13f * s, .022f * s, .016f * s, .003f * s); }
            if (hold > 0) k.RBox("red", q3 + e * .115f * s, V(.052f * s, .06f * s, .06f * s), .003f);
            var off = V(.10f * s, 0, 0); k.Tube("rubber", .010f * s, 6, 3, V(.06f * s, .24f * s, .09f * s), q0 + off + V(0, .02f * s, .06f * s), (q0 + q1) / 2 + off + V(0, 0, .04f * s), q1 + off * .9f + V(0, .03f * s, .03f * s), (q1 + q2) / 2 + off * .6f + V(0, .05f * s, 0), q2 + off * .5f);
            k.Box("ledA", -.02f * s, .02f * s, .29f * s, .30f * s, -.0712f * s, -.0708f * s, "000010"); k.ColB(-.15f * s, .15f * s, 0, .5f * s, -.15f * s, .15f * s);
        });
        // 레이저 커터: 원점 = 뒷면 가운데
        static void H_Laser(Vector3 p, float yaw, float H) => I("H_laser", p, yaw, () =>
        {
            float w = 1.40f, d = .92f; foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -.12f, -d + .12f }) { k.Cyl2("rubber", V(s * .58f - .02f, .04f, z), Vector3.right, .04f, .04f, 10); B("dgrey", s * .58f - .03f, s * .58f + .03f, .07f, .12f, z - .03f, z + .03f, .003f); }
            B("lgrey", -w / 2, w / 2, .12f, .86f, -d, -.02f, .012f); B("dgrey", -.46f, .46f, .20f, .74f, -d - .012f, -d + .004f, .004f); B("steel", -.10f, .10f, .68f, .70f, -d - .03f, -d - .010f, .003f); for (int i = 0; i < 9; i++) k.Box("gi", -w / 2 - .0006f, -w / 2, .30f, .50f, -.70f + i * .035f, -.685f + i * .035f, "100000");
            foreach (int s in new[] { -1, 1 }) B("lgrey", s * (w / 2 - .035f) - .035f, s * (w / 2 - .035f) + .035f, .86f, 1.02f, -d, -.02f, .006f); B("lgrey", -w / 2 + .07f, w / 2 - .07f, .86f, 1.02f, -d, -d + .07f, .006f); B("lgrey", -w / 2 + .07f, w / 2 - .07f, .86f, 1.06f, -.20f, -.02f, .006f);
            k.Box("dark", -w / 2 + .07f, w / 2 - .07f, .862f, .866f, -d + .07f, -.20f, "000100"); for (int i = 0; i < 14; i++) k.Box("dgrey", -w / 2 + .10f + i * .09f, -w / 2 + .105f + i * .09f, .866f, .870f, -d + .08f, -.21f, "110100");
            k.RBox("ply", V(-.12f, .874f, -.52f), V(.72f, .006f, .48f), .001f); H_CutArt(V(-.12f, .8775f, -.52f)); B("steel", -w / 2 + .08f, w / 2 - .08f, .955f, .975f, -.43f, -.40f, .003f); B("dark", .16f, .25f, .91f, .985f, -.46f, -.37f, .006f); k.Cyl("goldD", V(.205f, .885f, -.415f), .010f, .03f, 8); k.Box("H_glass", -w / 2 + .05f, w / 2 - .05f, 1.022f, 1.027f, -d + .04f, -.19f, "110111"); B("red", -.12f, .12f, 1.02f, 1.045f, -d + .015f, -d + .055f, .006f);
            At(V(w / 2 - .20f, 1.062f, -.11f), 0, () => { B("dark", -.16f, .16f, 0, .03f, -.075f, .075f, .006f); k.Box("off", -.14f, .02f, .0301f, .0304f, -.055f, .055f, "000100"); for (int i = 0; i < 6; i++) k.Box("ivory", .045f + i % 2 * .04f, .075f + i % 2 * .04f, .03f, .034f, -.05f + i / 2 * .036f, -.025f + i / 2 * .036f, "110111"); }, -8); k.Cyl2("yellow", V(.55f, .78f, -d), Vector3.back, .042f, .012f, 12); k.Cyl2("red", V(.55f, .78f, -d - .012f), Vector3.back, .028f, .028f, 12);
            H_Pic(V(0, .52f, -d - .0128f), .52f, .13f, 768, 256, 1024, 320);
            var pr = new List<Vector2>(); float y0 = 1.06f, L = H - y0; int n = 26; for (int i = 0; i <= n * 2; i++) pr.Add(P(i % 2 == 0 ? .070f : .078f, L * i / (n * 2))); k.LatheA("refl", V(-.40f, y0, -.11f), 12, 80, pr.ToArray()); k.Cyl("steel", V(-.40f, y0 - .002f, -.11f), .095f, .03f, 14); k.Cyl("steel", V(-.40f, H - .03f, -.11f), .11f, .03f, 14); k.ColB(-w / 2, w / 2, 0, 1.04f, -d, 0);
        });
        static void H_CutArt(Vector3 c) => At(c, 0, () =>
        {
            void L(float x0, float z0, float x1, float z1) { var a = V(x0, 0, z0); var b = V(x1, 0, z1); var d = (b - a).normalized * .0016f; var r = V(d.z, 0, -d.x); k.Quad("gi", a - r, b - r, b + r, a + r); }
            for (int g = 0; g < 4; g++) { float x = -.27f + g * .18f; for (int i = 0; i < 10; i++) { float a = i * .62832f, b = a + .62832f; L(x + Mathf.Cos(a) * .07f, .10f + Mathf.Sin(a) * .07f, x + Mathf.Cos(b) * .07f, .10f + Mathf.Sin(b) * .07f); } if (g == 3) continue; L(x - .07f, -.18f, x - .07f, -.02f); L(x - .07f, -.02f, x + .07f, -.02f); L(x + .07f, -.02f, x + .07f, -.18f); L(x + .07f, -.18f, x - .07f, -.18f); L(x - .03f, -.10f, x + .03f, -.10f); }
            k.Box("gi", .20f, .34f, 0, .0006f, -.18f, -.02f, "000100");
        });
        // 납땜 자리: 인두 받침, 연기 흡입기, 기판
        static void H_Solder(Vector3 p, float yaw) => I("H_solder", p, yaw, () =>
        {
            k.Box("H_teal", -.32f, .30f, 0, .004f, -.24f, .14f); At(V(-.20f, .004f, .06f), 0, () => { B("dark", -.06f, .06f, 0, .10f, -.07f, .07f, .008f); k.Box("off", -.045f, .02f, .05f, .085f, -.0706f, -.0702f, "000010"); k.Cyl2("steel", V(.035f, .035f, -.07f), Vector3.back, .012f, .012f, 8); });
            At(V(-.03f, .004f, .06f), 0, () => { B("iron", -.04f, .04f, 0, .012f, -.05f, .05f, .003f); for (int i = 0; i < 7; i++) { float t = i / 6f; k.At(V(0, .05f + t * .05f, -.02f + t * .09f), Quaternion.Euler(-60, 0, 0), () => k.Lathe("steel", Vector3.zero, 9, P(.017f + t * .004f, 0), P(.017f + t * .004f, .0035f))); } k.Tube("dark", .008f, 6, 1, V(0, .085f, .035f), V(0, .165f, .17f)); k.Tube("blue", .010f, 6, 1, V(0, .13f, .115f), V(0, .165f, .172f)); });
            k.Tube("rubber", .004f, 4, 4, V(-.03f, .17f, .23f), V(-.06f, .10f, .22f), V(-.14f, .03f, .20f), V(-.20f, .05f, .13f));
            At(V(.06f, .004f, -.12f), 12, () => { B("green", -.06f, .06f, 0, .003f, -.045f, .045f, .0005f); for (int i = 0; i < 5; i++) B(i == 2 ? "steel" : "dark", -.05f + i * .021f, -.037f + i * .021f, .003f, .009f, -.03f + i % 2 * .03f, -.005f + i % 2 * .03f, .001f); for (int i = 0; i < 3; i++) k.Cyl("H_skyb", V(-.04f + i * .04f, .003f, .03f), .006f, .014f, 7); });
            At(V(-.17f, .004f, -.15f), -30, () => { B("green", -.035f, .035f, 0, .003f, -.025f, .025f, .0005f); B("dark", -.012f, .012f, .003f, .007f, -.01f, .01f, .001f); }); for (int i = 0; i < 3; i++) k.Tube(i == 0 ? "red" : i == 1 ? "dark" : "yellow", .0018f, 3, 3, V(.10f, .008f, -.10f), V(.16f + i * .02f, .03f, -.06f + i * .02f), V(.24f, .010f, -.14f + i * .05f));
            At(V(.22f, .004f, .05f), 0, () => { B("lgrey", -.075f, .075f, 0, .155f, -.05f, .05f, .01f); k.Cyl2("gi", V(0, .078f, -.05f), Vector3.back, .058f, .001f, 14); for (int i = 0; i < 3; i++) B("dark", -.06f, .06f, .045f + i * .032f, .049f + i * .032f, -.055f, -.0515f, .0005f); });
        }, 0, 0, false);
        static void H_Scope(Vector3 p, float yaw) => I("H_scope", p, yaw, () => { B("ivory", -.17f, .17f, .015f, .18f, -.07f, .07f, .01f); B("dark", -.155f, .03f, .035f, .165f, -.0745f, -.066f, .003f); k.Box("off", -.145f, .02f, .045f, .155f, -.0750f, -.0746f, "000010"); for (int i = 0; i < 8; i++) k.Cyl2(i % 3 == 0 ? "dgrey" : "cream", V(.055f + i % 3 * .038f, .145f - i / 3 * .045f, -.07f), Vector3.back, .011f, .014f, 8); for (int i = 0; i < 2; i++) k.Cyl2("steel", V(-.10f + i * .06f, .022f, -.07f), Vector3.back, .006f, .012f, 6); k.Tube("dark", .003f, 4, 4, V(-.10f, .022f, -.08f), V(-.12f, .004f, -.16f), V(-.02f, .004f, -.20f), V(.08f, .004f, -.17f)); foreach (int s in new[] { -1, 1 }) B("dark", s * .13f - .015f, s * .13f + .015f, 0, .016f, -.06f, .06f, .002f); }, 0, 0, false);
        static void H_MagLamp(Vector3 p, float yaw) => I("H_maglamp", p, yaw, () => { B("dark", -.025f, .025f, -.06f, .03f, -.02f, .03f, .004f); k.Bar("dgrey", V(0, .03f, 0), V(0, .40f, .12f), .018f, .018f); k.Bar("dgrey", V(0, .40f, .12f), V(.02f, .50f, -.26f), .016f, .016f); k.At(V(.02f, .46f, -.34f), Quaternion.Euler(-12, 0, 0), () => { k.Lathe("white", Vector3.zero, 18, P(.062f, 0), P(.10f, .004f), P(.105f, .02f), P(.09f, .034f), P(.062f, .034f), P(.062f, 0)); k.Cyl("H_glass", V(0, .014f, 0), .062f, .004f, 14); }); }, 0, 0, false);
        static void H_Meter(Vector3 p, float yaw) => I("H_meter", p, yaw, () => { B("yellow", -.042f, .042f, 0, .032f, -.085f, .085f, .008f); k.Box("off", -.032f, .032f, .0322f, .0325f, .03f, .07f, "000100"); k.Cyl("dark", V(0, .032f, -.015f), .022f, .006f, 10); k.Tube("red", .003f, 4, 4, V(.015f, .02f, -.085f), V(.05f, .004f, -.14f), V(.14f, .004f, -.10f), V(.18f, .006f, .02f)); k.Tube("dark", .003f, 4, 4, V(-.015f, .02f, -.085f), V(0, .004f, -.17f), V(.12f, .004f, -.17f), V(.21f, .006f, -.04f)); }, 0, 0, false);
        // 계단식 관람석: 원점 = 벽 쪽 앞 끝 바닥, -x 로 내려오고 +z 로 7m. 셋째 단 밑 앞쪽은 비어 있다(숨는 곳)
        static void H_Bleach(Vector3 p) => I("H_bleacher", p, 0, () =>
        {
            float D = 7.0f, t = .84f, h = .42f, hz = 1.75f; string m = "ply", f = "plyW"; for (int i = 0; i < 3; i++)
            {
                float x1 = -(2 - i) * t - .04f, x0 = -(3 - i) * t - .04f, y = (i + 1) * h; int n = 7; for (int j = 0; j < n; j++)
                {
                    float a = D * j / n, b = D * (j + 1) / n; for (int q = 0; q < 2; q++) k.RBox(m, V(Mathf.Lerp(x0, x1, .25f + q * .5f) - (q == 0 ? .01f : 0), y - .0125f, (a + b) / 2), V(t / 2 + (q == 0 ? .02f : 0) - .003f, .025f, b - a - .003f), .003f);
                    if (i == 2 && j < 2) continue; k.Box(f, x0, x0 + .015f, i == 0 ? .03f : y - h, y - .025f, a + .0015f, b - .0015f, "100011");
                }
                if (i == 0) k.Box("dark", x0 + .03f, x0 + .04f, 0, .035f, 0, D, "100000");
            }
            for (int i = 0; i < 2; i++) { float x0 = -(3 - i) * t - .04f; B(f, x0 + .004f, x0 + t, 0, (i + 1) * h - .026f, 0, .018f, .002f); }
            float xs = -t - .04f; B(f, xs, xs + .03f, 0, 3 * h - .026f, 0, .06f, .003f); B(f, -.03f, 0, 0, 3 * h - .026f, 0, .06f, .003f); B(f, xs + .03f, -.03f, 3 * h - .09f, 3 * h - .026f, 0, .04f, .003f);
            // 살창(안에서 밖이 보인다), 안쪽 벽
            B(f, xs, xs + .02f, 2 * h, 2 * h + .05f, .06f, 2, .002f); B(f, xs, xs + .02f, 3 * h - .075f, 3 * h - .026f, .06f, 2, .002f); for (int i = 0; i < 13; i++) B(m, xs, xs + .02f, 2 * h + .05f, 3 * h - .075f, .09f + i * .15f, .145f + i * .15f, .002f); k.Box("plyW", xs + .03f, xs + .035f, 0, 2 * h - .03f, .02f, 2, "010000"); k.Box("plyW", xs + .02f, 0, 0, 3 * h - .03f, 2, 2.02f, "000010");
            // 가운데 디딤 계단
            for (int i = 0; i < 3; i++) { float x0 = -(3 - i) * t - .04f; B(m, x0 - .30f, x0 - .012f, i * h + .001f, i * h + .21f, 3.35f, 4.35f, .006f); k.Box("rubber", x0 - .298f, x0 - .268f, i * h + .2105f, i * h + .2125f, 3.37f, 4.33f, "100100"); k.Box("rubber", x0, x0 + .03f, i * h + h + .0002f, i * h + h + .0022f, 3.37f, 4.33f, "100100"); k.ColB(x0 - .3f, x0, i * h, i * h + .21f, 3.35f, 4.35f); }
            k.ColB(-3 * t - .04f, -2 * t - .04f, 0, h, 0, D); k.ColB(-2 * t - .04f, xs, 0, 2 * h, 0, D); k.ColB(xs, 0, 0, 3 * h, 2, D); k.ColB(xs, 0, 3 * h - .03f, 3 * h, 0, 2); k.ColB(xs, xs + .03f, 0, 3 * h, 0, 2);
        });
        // 블록 벽: 원점 = 벽면 아래 가운데. 픽셀 로봇과 전구
        static void H_BlockWall(Vector3 p, float yaw) => I("H_blockwall", p, yaw, () =>
        {
            string[] R = { ".....................", "....y......yyyy......", "....k.....yywyyy.....", ".bbbbbbb..yyyyyy.....", ".bwwbwwb..yyyyyy...oo", ".bwkbwkb...yyyy...ooo", ".bbbbbbb...yyyy....oo", ".bkkkkkb....ww.......", "..bbbbb.....kk...g...", "oobbrbboo........gg..", "o.bbbbb.o..rr...ggg.y", "..kk.kk...rrrrbbgggyy" };
            float g = .16f; int nx = 21, ny = 12; float W = nx * g, H0 = ny * g; B("H_dw", -W / 2 - .04f, W / 2 + .04f, -.04f, 0, -.09f, 0); B("H_dw", -W / 2 - .04f, W / 2 + .04f, H0, H0 + .04f, -.05f, 0); foreach (int s in new[] { -1, 1 }) B("H_dw", s * (W / 2 + .02f) - .02f, s * (W / 2 + .02f) + .02f, 0, H0, -.05f, 0); k.Box("lgrey", -W / 2, W / 2, 0, H0, -.012f, 0, "000010");
            string M(char c) => c switch { 'y' => "yellow", 'b' => "blue", 'w' => "white", 'k' => "dark", 'o' => "orange", 'r' => "red", 'g' => "green", _ => "lgrey" };
            for (int j = 0; j < ny; j++) for (int i = 0; i < nx;)
                {
                    char c = R[j][i]; int e = i + 1; int mx = 2 + (i * 3 + j) % 3; while (e < nx && R[j][e] == c && e - i < mx && c != '.') e++; float y0 = (ny - 1 - j) * g, z = -.012f; if (c != '.') { z = -.062f; k.Box(M(c), -W / 2 + i * g + .0012f, -W / 2 + e * g - .0012f, y0 + .0012f, y0 + g - .0012f, z, -.012f, "111110"); }
                    for (int q = i; q < e; q++) if (c != '.' || (q + j) % 2 == 0) k.At(V(-W / 2 + (q + .5f) * g, y0 + g / 2, z + .001f), Quaternion.Euler(-90, 0, 0), () => k.Lathe(M(c), Vector3.zero, 7, P(.046f, 0), P(.046f, .020f), P(.001f, .020f))); i = e;
                }
        }, 0, 0, false);
        // 종이 모빌: 천장 고리에 매단 막대와 종이학
        static void H_Crane(Vector3 c, float yaw, string m, float s) => At(c, yaw, () =>
        {
            Vector3 f = V(0, 0, -.05f) * s, b = V(0, 0, .05f) * s, u = V(0, .035f, 0) * s; foreach (int q in new[] { -1, 1 }) { H_2s(m, f, V(q * .12f, .05f, -.018f) * s, V(q * .12f, .05f, .012f) * s, b); H_2s(m, f + V(0, -.004f, 0), u, b, V(q * .028f, -.035f, 0) * s); }
            H_2s(m, V(0, 0, -.045f) * s, V(0, .085f, -.10f) * s, V(0, .075f, -.125f) * s, V(0, -.02f, -.02f) * s); H_2s(m, V(0, 0, .045f) * s, V(0, .08f, .115f) * s, V(0, .07f, .125f) * s, V(0, -.02f, .02f) * s);
        });
        static void H_Mobile(Vector3 p, float yaw, int v) => I("H_mobile_" + v, p, yaw, () =>
        {
            k.Cyl("white", V(0, -.02f, 0), .02f, .02f, 8); k.Tube("white", .0015f, 3, 1, V(0, -.02f, 0), V(0, -.35f, 0)); k.Cyl2("maple", V(-.55f, -.35f, 0), Vector3.right, .005f, 1.1f, 5); k.Cyl2("maple", V(0, -.362f, -.42f), Vector3.forward, .005f, .84f, 5); string[] c = { "cardW", "H_pinkb", "cyan", "yellow", "orange", "cream", "teal" };
            for (int i = 0; i < 9; i++) { float a = i < 5 ? -.52f + i * .26f : 0, b = i < 5 ? 0 : new[] { -.40f, -.2f, .2f, .40f }[i - 5], L = .16f + (i * 5 + v * 3) % 7 * .075f; k.Tube("white", .0012f, 3, 1, V(a, -.35f, b), V(a, -.35f - L, b)); H_Crane(V(a, -.38f - L, b), i * 77 + v * 40, c[(i + v * 2) % 7], 1 + i % 3 * .2f); }
        }, 0, 0, false);
        // 이동식 화이트보드(양면)와 TV 거치대
        static void H_RollBoard(Vector3 p, float yaw) => I("H_rollboard", p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 }) { B("lgrey", s * .86f - .02f, s * .86f + .02f, .08f, 1.94f, -.02f, .02f, .004f); k.Bar("lgrey", V(s * .86f, .075f, -.28f), V(s * .86f, .075f, .28f), .04f, .035f, .004f); foreach (int q in new[] { -1, 1 }) k.Cyl2("rubber", V(s * .86f - .013f, .032f, q * .26f), Vector3.right, .032f, .026f, 10); }
            k.Box("porc", -.84f, .84f, .86f, 1.90f, -.012f, .012f, "000011"); foreach (float y in new[] { .86f, 1.90f }) B("steel", -.84f, .84f, y - .014f, y + .014f, -.018f, .018f, .002f); B("steel", -.5f, .5f, .825f, .835f, -.07f, -.018f, .002f); k.Bar("lgrey", V(-.86f, .30f, 0), V(.86f, .30f, 0), .025f, .035f); foreach (var (x, c) in new[] { (-.3f, "blue"), (-.12f, "red"), (.2f, "dark") }) k.Cyl2(c, V(x, .843f, -.045f), V(1, 0, .1f), .008f, .13f, 6);
            At(V(0, 0, -.0126f), 0, () => { H_InkO("blue", .010f, -.45f, 1.50f, .17f, .20f); H_InkO("blue", .008f, -.51f, 1.54f, .025f, .03f, 8); H_InkO("blue", .008f, -.39f, 1.54f, .025f, .03f, 8); H_Ink("blue", .008f, P(-.52f, 1.42f), P(-.45f, 1.39f), P(-.38f, 1.42f)); H_InkB("blue", .010f, -.60f, -.30f, 1.0f, 1.28f); H_Ink("dark", .007f, P(-.27f, 1.52f), P(-.08f, 1.62f)); H_Ink("dark", .007f, P(-.27f, 1.15f), P(-.08f, 1.15f)); H_Scrib("dark", -.05f, 1.64f, .34f, 2); H_Scrib("dark", -.05f, 1.17f, .30f, 2); H_Scrib("red", .40f, 1.74f, .30f, 4); H_InkB("red", .009f, .35f, .76f, 1.50f, 1.81f); H_Ink("green", .009f, P(.36f, 1.0f), P(.46f, 1.12f), P(.54f, 1.06f), P(.66f, 1.28f), P(.74f, 1.24f)); H_Ink("dark", .007f, P(.34f, 1.36f), P(.34f, .97f), P(.78f, .97f)); });
            H_Note(V(.08f, 1.40f, -.0126f), 0, 2, 5, .085f); H_Note(V(.20f, 1.42f, -.0126f), 0, 0, -4, .085f); k.ColB(-.88f, .88f, 0, 1.92f, -.06f, .06f);
        });
        static void H_TvCart(Vector3 p, float yaw) => I("H_tvcart", p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 }) { k.Bar("dark", V(s * .42f, .08f, -.34f), V(s * .42f, .08f, .30f), .05f, .04f, .006f); foreach (float z in new[] { -.31f, .27f }) k.Cyl2("rubber", V(s * .42f - .016f, .034f, z), Vector3.right, .034f, .032f, 10); B("dark", s * .16f - .025f, s * .16f + .025f, .08f, 1.75f, .03f, .07f, .005f); }
            k.Bar("dark", V(-.42f, .08f, .05f), V(.42f, .08f, .05f), .06f, .04f, .006f); B("dgrey", -.26f, .26f, .78f, .80f, -.20f, .10f, .004f); B("dark", -.72f, .72f, 1.02f, 1.86f, -.04f, .03f, .008f); k.Box("off", -.70f, .70f, 1.045f, 1.84f, -.0406f, -.0402f, "000010"); k.Tube("rubber", .006f, 5, 4, V(.1f, 1.2f, .05f), V(.12f, .6f, .10f), V(.14f, .12f, .12f), V(.3f, .012f, .35f), V(.8f, .008f, .5f)); k.ColB(-.45f, .45f, 0, .3f, -.36f, .32f); k.ColB(-.72f, .72f, .75f, 1.87f, -.06f, .08f); k.ColB(-.2f, .2f, 0, 1, -.05f, .1f);
        });
        // 천장 전원 릴
        static void H_CReel(Vector3 p, float yaw) => I("H_creel", p, yaw, () => { B("steel", -.05f, .05f, -.03f, 0, -.05f, .05f, .003f); k.Cyl2("yellow", V(0, -.16f, -.06f), Vector3.forward, .13f, .12f, 16); k.Cyl2("dark", V(0, -.16f, -.066f), Vector3.forward, .05f, .132f, 10); k.Bar("steel", V(0, -.02f, .075f), V(0, -.16f, .075f), .04f, .006f); k.Tube("orange", .007f, 5, 2, V(.11f, -.22f, 0), V(.09f, -.6f, .01f), V(.10f, -1.08f, 0)); B("yellow", .05f, .15f, -1.24f, -1.08f, -.05f, .05f, .01f); for (int i = 0; i < 2; i++) k.Cyl2("dark", V(.10f, -1.13f - i * .06f, -.05f), Vector3.back, .020f, .002f, 10); }, 0, 0, false);
        // 순찰 로봇 '한울이': 눈만 켜져 있다
        static void H_Patrol(Vector3 p, float yaw) => I("H_patrol", p, yaw, () =>
        {
            B("dark", -.30f, .30f, 0, .035f, -.10f, .34f, .01f); B("lgrey", -.14f, .14f, .03f, .42f, .25f, .34f, .02f); k.Box("ledG", -.02f, .02f, .36f, .366f, .2494f, .2498f, "000010"); At(V(0, .035f, 0), 0, () =>
            {
                foreach (int s in new[] { -1, 1 }) { k.Cyl2("rubber", V(s * .185f - .03f, .09f, .02f), Vector3.right, .09f, .06f, 14); k.Cyl2("orange", V(s * .185f - .032f, .09f, .02f), Vector3.right, .05f, .064f, 10); }
                k.LatheA("white", V(0, .06f, 0), 18, 50, new[] { P(.12f, 0), P(.19f, .04f), P(.205f, .14f), P(.195f, .36f), P(.165f, .50f), P(.13f, .54f) }); k.Cyl("dark", V(0, .60f, 0), .13f, .035f, 14); k.LatheA("dark", V(0, .20f, 0), 18, 50, new[] { P(.2075f, 0), P(.2075f, .035f) }); B("dark", -.10f, .10f, .34f, .46f, -.205f, -.10f, .012f); k.Box("off", -.085f, .085f, .352f, .448f, -.2056f, -.2052f, "000010");
                At(V(0, .635f, 0), 0, () => { k.RBox("white", V(0, .11f, 0), V(.34f, .22f, .25f), .06f); k.RBox("off", V(0, .11f, -.118f), V(.27f, .145f, .02f), .009f); foreach (int s in new[] { -1, 1 }) { k.Cyl2("ledG", V(s * .062f, .115f, -.1282f), Vector3.back, .017f, .001f, 12); k.Cyl2("orange", V(s * .172f - .012f, .11f, 0), Vector3.right, .05f, .024f, 12); } k.Tube("steel", .004f, 5, 1, V(.06f, .21f, .04f), V(.065f, .34f, .05f)); k.Cyl("red", V(.065f, .335f, .05f), .012f, .02f, 8); }, 4, 5);
                k.Bar("orange", V(-.15f, .56f, -.145f), V(.12f, .24f, -.212f), .05f, .006f, .002f);
            }); k.Tube("rubber", .006f, 5, 4, V(0, .05f, .34f), V(.05f, .008f, .50f), V(.30f, .008f, .70f), V(.2f, .008f, 1.1f), V(.35f, .008f, 1.5f)); k.ColB(-.25f, .25f, 0, .92f, -.22f, .34f);
        });
        static void H_Head(Vector3 p, float yaw, float pitch = 0, float roll = 0) => I("H_bothead", p, yaw, () => { k.RBox("white", V(0, .11f, 0), V(.34f, .22f, .25f), .06f); k.RBox("off", V(0, .11f, -.118f), V(.27f, .145f, .02f), .009f); foreach (int s in new[] { -1, 1 }) { k.Cyl2("dgrey", V(s * .062f, .115f, -.1282f), Vector3.back, .017f, .001f, 12); k.Cyl2("orange", V(s * .172f - .012f, .11f, 0), Vector3.right, .05f, .024f, 12); } k.Tube("red", .0025f, 3, 3, V(.02f, .01f, .02f), V(.05f, -.03f, .14f), V(.16f, .0f, .20f)); }, pitch, roll, false);
        // 판재 꽂이: 원점 = 뒷면 가운데
        static void H_SheetRack(Vector3 p, float yaw) => I("H_sheetrack", p, yaw, () =>
        {
            float w = 1.5f, d = .62f; B("H_dw", -w / 2, w / 2, .04f, .10f, -d, 0); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -.04f, -d + .04f }) B("lgrey", s * (w / 2 - .02f) - .02f, s * (w / 2 - .02f) + .02f, 0, 1.12f, z - .02f, z + .02f, .003f); foreach (float y in new[] { .55f, 1.10f }) { B("lgrey", -w / 2, w / 2, y - .02f, y + .02f, -.06f, -.02f, .003f); B("lgrey", -w / 2, w / 2, y - .02f, y + .02f, -d + .02f, -d + .06f, .003f); }
            string[] m = { "ply", "H_dw", "plyW", "H_skyb", "orange", "card", "cardW", "dark", "oakl" }; for (int i = 0; i < 16; i++) { float x = -w / 2 + .07f + i * .088f, h = new[] { 1.52f, 1.22f, .84f, 1.40f, .64f }[(i * 3) % 5], t = i % 4 == 0 ? .018f : .006f; if (i % 7 == 4) continue; At(V(x, .10f, -d / 2), 0, () => k.Box(m[(i * 4) % 9], -t / 2, t / 2, 0, h, -.24f, .22f + i % 3 * .01f, "110111"), 0, (i * 7 % 5 - 2) * .7f); }
            k.ColB(-w / 2, w / 2, 0, 1.4f, -d, 0);
        });
        // 칸칸 낮은 장 + 색 통
        static void H_Cubby(Vector3 p, float yaw, int v) => I("H_cubby_" + v, p, yaw, () =>
        {
            float w = 2.16f, h = .84f, d = .42f, g = w / 5; B("plyW", -w / 2, w / 2, h - .03f, h, -d, 0); B("plyW", -w / 2, w / 2, .03f, .06f, -d, 0); B("dark", -w / 2 + .02f, w / 2 - .02f, 0, .03f, -d + .03f, -.02f, .002f); k.Box("plyW", -w / 2, w / 2, .06f, h - .03f, -.012f, -.010f, "000010"); B("plyW", -w / 2, w / 2, .425f, .445f, -d + .01f, -.01f, .002f);
            for (int i = 0; i <= 5; i++) B("plyW", -w / 2 + i * g - (i == 0 ? 0 : i == 5 ? .02f : .01f), -w / 2 + i * g + (i == 0 ? .02f : i == 5 ? 0 : .01f), .06f, h - .03f, -d + .002f, 0, .002f); string[] c = { "H_fire", "H_teal", "H_sun", "lgrey" };
            for (int j = 0; j < 2; j++) for (int i = 0; i < 5; i++)
                {
                    int q = (i * 3 + j * 5 + v * 2) % 7; float x = -w / 2 + (i + .5f) * g, y = j == 0 ? .06f : .445f; if (q < 4) { k.RBox(c[q], V(x, y + .14f, -.215f), V(.36f, .28f, .37f), .009f); k.Box("gi", x - .045f, x + .045f, y + .19f, y + .22f, -.4006f, -.4001f, "000010"); }
                    else if (q == 4) { for (int n = 0; n < 4; n++) B(n % 2 == 0 ? "card" : "cream", x - .16f, x + .14f, y + n * .032f, y + n * .032f + .028f, -.36f, -.06f, .002f); }
                    else if (q == 5) BookRow(x - .19f, x + .10f, y, -.33f, (i + v) % 4, i * .3f);
                }
            k.ColB(-w / 2, w / 2, 0, h, -d, 0);
        });
        // 종이 모형: 캠퍼스 / 드론 / 바퀴 로봇 / 블록
        static void H_CampusModel(Vector3 p, float yaw) => I("H_campus", p, yaw, () =>
        {
            B("plyW", -.42f, .42f, 0, .02f, -.29f, .29f, .003f); k.Box("turf", -.40f, .40f, .02f, .0215f, -.27f, .27f, "110111"); k.Box("card", -.40f, .40f, .0216f, .0222f, -.03f, .04f, "000100"); k.Box("card", -.06f, 0, .0217f, .0225f, -.27f, .27f, "000100");
            void Bd(float x, float z, float w, float d, int n) { k.RBox("cardW", V(x, .0216f + n * .015f, z), V(w, n * .03f, d), .001f); for (int i = 0; i < n; i++) k.Box("dgrey", x - w / 2 + .008f, x + w / 2 - .008f, .032f + i * .03f, .044f + i * .03f, z - d / 2 - .0006f, z - d / 2 - .0001f, "000010"); }
            Bd(.20f, .15f, .30f, .12f, 8); Bd(-.22f, .16f, .20f, .14f, 3); Bd(-.24f, -.16f, .24f, .12f, 4); Bd(.16f, -.15f, .16f, .16f, 2); for (int i = 0; i < 9; i++) { float x = -.36f + i * .09f; if (Mathf.Abs(x + .03f) < .05f) continue; k.Cyl("maple", V(x, .021f, -.055f), .002f, .02f, 4); k.Lathe("green", V(x, .038f, -.055f), 6, P(.004f, 0), P(.016f, .008f), P(.012f, .026f), P(.001f, .034f)); }
        }, 0, 0, false);
        static void H_Drone(Vector3 p, float yaw) => I("H_drone", p, yaw, () => { B("dark", -.05f, .05f, .05f, .09f, -.08f, .08f, .012f); B("orange", -.03f, .03f, .09f, .105f, -.05f, .05f, .005f); foreach (int s in new[] { -1, 1 }) foreach (int q in new[] { -1, 1 }) { var e = V(s * .16f, .075f, q * .16f); k.Bar("dark", V(s * .03f, .07f, q * .05f), e, .018f, .012f); k.Cyl("steel", e + V(0, -.01f, 0), .014f, .035f, 8); At(e + V(0, .028f, 0), s * 40 + q * 25, () => k.Box(q > 0 ? "lgrey" : "orange", -.09f, .09f, 0, .002f, -.008f, .008f)); k.Tube("dark", .004f, 4, 1, e + V(0, -.01f, 0), e + V(0, -.075f, 0)); } }, 0, 0, false);
        static void H_Rover(Vector3 p, float yaw) => I("H_rover", p, yaw, () =>
        {
            B("H_skyb", -.07f, .07f, .05f, .062f, -.12f, .12f, .003f); B("H_skyb", -.07f, .07f, .11f, .12f, -.10f, .10f, .003f); foreach (int s in new[] { -1, 1 }) foreach (int q in new[] { -1, 1 }) { k.Cyl2("yellow", V(s * .088f - .013f, .034f, q * .08f), Vector3.right, .034f, .026f, 10); k.Cyl("goldD", V(s * .055f, .06f, q * .08f), .004f, .052f, 5); }
            B("green", -.045f, .03f, .064f, .072f, -.05f, .05f, .001f); B("dark", -.03f, .03f, .064f, .085f, .055f, .10f, .003f); k.Tube("red", .002f, 3, 3, V(0, .08f, .06f), V(.05f, .14f, .02f), V(.02f, .12f, -.06f)); k.Tube("dark", .002f, 3, 3, V(.01f, .08f, .06f), V(-.06f, .15f, .02f), V(-.02f, .12f, -.06f)); B("white", -.03f, .03f, .12f, .15f, -.10f, -.085f, .002f); foreach (int s in new[] { -1, 1 }) k.Cyl2("steel", V(s * .014f, .135f, -.10f), Vector3.back, .009f, .01f, 8);
        }, 0, 0, false);
        static void H_Blocks(Vector3 p, float r, int n) { string[] m = { "red", "blue", "yellow", "green", "orange", "white" }; for (int i = 0; i < n; i++) { int c = Ri(6); At(p + V(Rf(-r, r), 0, Rf(-r, r)), Rf(0, 360), () => { k.Box(m[c], -.032f, .032f, 0, .038f, -.016f, .016f, "110111"); for (int q = 0; q < 2; q++) k.Lathe(m[c], V(-.016f + q * .032f, .038f, 0), 6, P(.009f, 0), P(.009f, .007f), P(.001f, .007f)); }); } }
    }
}
