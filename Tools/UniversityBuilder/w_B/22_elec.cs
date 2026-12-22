using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// B107 전기실: 배전반 두 줄, 변압기 철망 구역, 열린 분전함과 작업대(퓨즈)
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_elec(Room r) => new() { wall = "wallP", lo = "dadoP", dado = 1.25f, rail = "dgrey", floor = "b_epoxy", ceil = "conc", H = 3.3f, lights = false, fcu = false, winB = false };

        // 네모 계기
        static void B_Meter(string id, float x, float y, float z, float s = .062f) { B("dark", x - s, x + s, y - s, y + s, z - .014f, z, .004f); B_Pic(id, V(x, y, z - .0152f), s * 1.8f, s * 1.8f); }
        static void B_Lamp(string m, float x, float y, float z, float r = .015f) { B_Disc("steel", V(x, y, z), B_bk, r * 1.35f, .006f, 10); B_Disc(m, V(x, y, z - .006f), B_bk, r, .010f, 8); }
        static void B_Knob(float x, float y, float z, float a = 0) { B_Disc("dark", V(x, y, z), B_bk, .022f, .012f, 10); At(V(x, y, z - .012f), 0, () => B("lgrey", -.006f, .006f, -.02f, .02f, -.016f, 0, .003f), 0, a); }
        // 배전용 차단기 하나 (가운데, 앞 -z)
        static void B_Mccb(float x, float y, float z, bool on, float w = .10f, float h = .15f) { B("dark", x - w / 2, x + w / 2, y - h / 2, y + h / 2, z - .045f, z, .004f); k.Box("dgrey", x - w * .28f, x + w * .28f, y - h * .20f, y + h * .20f, z - .0456f, z - .045f, "000010"); B("ivory", x - w * .14f, x + w * .14f, on ? y - .002f : y - h * .17f, on ? y + h * .17f : y + .002f, z - .064f, z - .044f, .003f); k.Box("cream", x - w * .38f, x + w * .38f, y + h * .28f, y + h * .40f, z - .0456f, z - .045f, "000010"); }
        // 배전반 한 면. kind 0 계기반, 1 차단기 여덟, 2 큰 차단기 창, 3 콘덴서(환풍). lit = 켜진 표시등. 원점 = 바닥 뒷면 가운데
        static void B_Swgr(Vector3 p, float yaw, int kind, float w, int np, int lit = 0)
        {
            I($"b_swgr_{kind}_{F1(w)}_{lit}", p, yaw, () =>
            {
                float h = 2.1f, d = .85f, z = -d; string m = "b_swgr"; B("dgrey", -w / 2 + .004f, w / 2 - .004f, 0, .10f, -d + .045f, 0, .003f); B(m, -w / 2 + .0015f, w / 2 - .0015f, .10f, h, -d + .02f, 0, .004f); float ys = kind == 1 ? 1.62f : kind == 2 ? 1.36f : 1.48f;
                B(m, -w / 2 + .012f, w / 2 - .012f, .13f, ys - .006f, z, -d + .022f, .005f); B(m, -w / 2 + .012f, w / 2 - .012f, ys + .006f, h - .018f, z, -d + .022f, .005f);
                float hx = w / 2 - .065f; foreach (var y in new[] { .86f, (ys + h) / 2 - .05f }) { B("dark", hx - .016f, hx + .016f, y - .07f, y + .07f, z - .010f, z, .004f); B("chrome", hx - .009f, hx + .009f, y - .055f, y + .025f, z - .026f, z - .008f, .004f); B_Disc("chrome", V(hx, y + .048f, z - .010f), B_bk, .008f, .003f, 7); }
                foreach (float y in new[] { .30f, 1.15f, ys + .07f, h - .10f }) k.Cyl("steel", V(-w / 2 + .012f, y, z - .002f), .007f, .07f, 6);
                for (int i = 0; i < 7; i++) { k.Box("gi", -w * .28f, w * .28f, .20f + i * .026f, .210f + i * .026f, z - .0006f, z - .0003f, "000010"); k.Quad(m, V(-w * .29f, .208f + i * .026f, z - .011f), V(-w * .29f, .222f + i * .026f, z - .0005f), V(w * .29f, .222f + i * .026f, z - .0005f), V(w * .29f, .208f + i * .026f, z - .011f)); }
                string L(int i, string on, string off) => (lit >> i & 1) == 1 ? on : off;
                if (kind == 0 || kind == 3) { for (int i = 0; i < 3; i++) B_Meter(i == 0 ? "g_v" : "g_a", (i - 1) * .165f - .06f, 1.80f, z); for (int i = 0; i < 3; i++) B_Lamp(L(i, i == 0 ? "ledR" : i == 1 ? "ledA" : "ledG", i == 0 ? "red" : i == 1 ? "yellow" : "green"), -.225f + i * .07f, 1.62f, z); B_Knob(.06f, 1.62f, z, 30); B_Knob(.14f, 1.62f, z, -40); }
                if (kind == 0) { B("dgrey", -.17f, .17f, .98f, 1.30f, z - .012f, z, .005f); k.Box("glassD", -.145f, .145f, 1.005f, 1.275f, z - .0126f, z - .0123f, "000010"); k.Box("off", -.145f, .145f, 1.005f, 1.275f, z - .0122f, z - .0120f, "000010"); B("red", -.03f, .03f, .62f, .68f, z - .05f, z, .008f); k.Bar("red", V(0, .65f, z - .06f), V(.0f, .80f, z - .075f), .03f, .018f, .006f); k.Bar("steel", V(0, .65f, z), V(0, .65f, z - .065f), .03f, .03f, .004f); }
                if (kind == 1) { k.Box("dgrey", -w / 2 + .06f, w / 2 - .12f, .48f, 1.56f, z - .0012f, z - .0008f, "000010"); for (int i = 0; i < 8; i++) B_Mccb(-.185f + (i % 2) * .25f, 1.43f - i / 2 * .27f, z, i != 5 && i != 2, .15f, .20f); B_Meter("g_v", -.14f, 1.87f, z); B_Meter("g_a", .02f, 1.87f, z); for (int i = 0; i < 4; i++) B_Lamp(L(i, i % 2 == 0 ? "ledR" : "ledG", i % 2 == 0 ? "red" : "green"), -.18f + i * .07f, 1.73f, z, .012f); }
                if (kind == 2) { B_Meter("g_v", -.20f, 1.88f, z); B_Meter("g_a", -.05f, 1.88f, z); B_Meter("g_a", .10f, 1.88f, z); for (int i = 0; i < 2; i++) { B_Lamp(L(i, i == 0 ? "ledR" : "ledG", i == 0 ? "red" : "green"), -.20f + i * .08f, 1.70f, z, .018f); } B_Knob(.02f, 1.70f, z, 45); B("dark", -.26f, .22f, 1.40f, 1.62f, z - .012f, z, .004f); for (int i = 0; i < 3; i++) B("grey", -.24f + i * .15f, -.11f + i * .15f, 1.42f, 1.60f, z - .020f, z - .010f, .004f); B("dark", -.23f, .23f, .70f, 1.22f, z - .035f, z, .010f); B("grey", -.20f, .20f, .74f, 1.18f, z - .05f, z - .03f, .008f); k.Box("off", -.15f, .02f, 1.04f, 1.14f, z - .0506f, z - .0503f, "000010"); B("green", -.15f, -.08f, .92f, .98f, z - .058f, z - .048f, .004f); B("red", -.05f, .02f, .92f, .98f, z - .058f, z - .048f, .004f); B_Disc("dark", V(.11f, .90f, z - .05f), B_bk, .04f, .012f, 10); }
                if (kind == 3) { for (int i = 0; i < 2; i++) { float y = 1.12f - i * .40f; k.Box("gi", -.13f, .13f, y - .13f, y + .13f, z - .0008f, z - .0005f, "000010"); for (int j = 0; j < 4; j++) B_Ring("lgrey", V(0, y, z - .006f), B_bk, .03f + j * .032f, .003f, 12, 3); foreach (int s in new[] { -1, 1 }) k.Bar("lgrey", V(-.12f * s, y - .12f, z - .004f), V(.12f * s, y + .12f, z - .004f), .006f, .004f, .0005f); } }
                B(m, -w * .3f, w * .3f, h, h + .05f, -d * .75f, -d * .25f, .004f); k.ColB(-w / 2, w / 2, 0, h, -d - .03f, 0);
            });
            At(p, yaw, () => { B("white", -.14f, .14f, 1.985f, 2.045f, -.854f, -.849f, .001f); B_Pic("np" + np, V(0, 2.015f, -.8553f), .26f, .0465f); });
        }
        // 속이 빈 예비반: 앞문에 살창, 서서 숨는다
        static void B_SwHide(Vector3 p, float yaw, float w = .9f)
        {
            I("b_swhide", p, yaw, () =>
            {
                float h = 2.1f, d = .85f; string m = "b_swgr"; foreach (int s in new[] { -1, 1 }) B(m, s > 0 ? w / 2 - .02f : -w / 2 + .002f, s > 0 ? w / 2 - .002f : -w / 2 + .02f, .02f, h, -d + .02f, 0, .003f); B(m, -w / 2 + .002f, w / 2 - .002f, h - .02f, h, -d + .02f, 0, .003f); k.Box("dgrey", -w / 2 + .02f, w / 2 - .02f, .02f, h - .02f, -.012f, -.010f, "000010"); B("dgrey", -w / 2, w / 2, 0, .03f, -d + .04f, 0, .002f);
                // 안쪽: 떼어 낸 자리의 레일과 남은 전선
                foreach (float y in new[] { .55f, 1.15f, 1.75f }) B("steel", -w / 2 + .02f, w / 2 - .02f, y - .015f, y + .015f, -.035f, -.012f, .002f); for (int i = 0; i < 4; i++) k.Tube(new[] { "red", "dark", "blue", "yellow" }[i], .006f, 5, 3, V(-.30f + i * .03f, h - .02f, -.05f), V(-.31f + i * .035f, 1.6f, -.045f), V(-.28f + i * .05f, 1.2f - i * .07f, -.06f));
                float z = -d; B(m, -w / 2 + .012f, w / 2 - .012f, .05f, 1.36f, z, z + .02f, .004f); B(m, -w / 2 + .012f, w / 2 - .012f, 1.72f, h - .012f, z, z + .02f, .004f); foreach (int s in new[] { -1, 1 }) B(m, s > 0 ? w / 2 - .16f : -w / 2 + .012f, s > 0 ? w / 2 - .012f : -w / 2 + .16f, 1.36f, 1.72f, z, z + .02f, .003f); for (int i = 0; i < 9; i++) k.At(V(0, 1.38f + i * .040f, z + .01f), Quaternion.Euler(-35, 0, 0), () => k.Box(m, -w / 2 + .16f, w / 2 - .16f, -.002f, .002f, -.018f, .018f, "001111"));
                B("dark", w / 2 - .08f, w / 2 - .05f, .80f, .95f, z - .010f, z, .004f); B("chrome", w / 2 - .074f, w / 2 - .056f, .82f, .90f, z - .026f, z - .008f, .004f); for (int i = 0; i < 7; i++) k.Box("gi", -.25f, .25f, .20f + i * .026f, .210f + i * .026f, z - .0006f, z - .0003f, "000010"); B_Disc("gi", V(-.12f, 1.88f, z + .0002f), B_bk, .045f, .0006f, 14); B_Disc("gi", V(.02f, 1.88f, z + .0002f), B_bk, .045f, .0006f, 14);   // 계기를 떼어 낸 구멍
                foreach (int s in new[] { -1, 1 }) k.Col(V(s * (w / 2 - .01f), h / 2, -d / 2), V(.03f, h, d)); k.Col(V(0, h / 2, -.01f), V(w, h, .03f)); k.Col(V(0, h / 2, -d), V(w, h, .03f));
            });
            At(p, yaw, () => { B("white", -.14f, .14f, 1.985f, 2.045f, -.854f, -.849f, .001f); B_Pic("np7", V(0, 2.015f, -.8553f), .26f, .0465f); });
        }
        // 사다리형 케이블 트레이 (a→b, 수평). w 폭, n 전선 수, hang = 천장까지 높이
        static void B_Tray(Vector3 a, Vector3 b, float w, int n, float hang, string key = "")
        {
            float L = (b - a).magnitude; At(a, Quaternion.LookRotation((b - a).normalized).eulerAngles.y, () => I($"b_tray_{F1(L)}_{F1(w)}_{n}_{F1(hang)}{key}", Vector3.zero, 0, () =>
            {
                foreach (int s in new[] { -1, 1 }) { k.Box("b_alu", s * w / 2 - .004f, s * w / 2 + .004f, 0, .09f, 0, L); foreach (float y in new[] { 0f, .086f }) k.Box("b_alu", Mathf.Min(s * w / 2, s * w / 2 - s * .02f), Mathf.Max(s * w / 2, s * w / 2 - s * .02f), y, y + .004f, 0, L, "111100"); }
                for (float z = .12f; z < L; z += .30f) k.Box("b_alu", -w / 2 + .004f, w / 2 - .004f, .006f, .022f, z - .014f, z + .014f, "001111");
                string[] c = { "rubber", "dark", "rubber", "dgrey", "rubber", "orange", "dark", "rubber", "blue" }; int seg = Mathf.Max(2, Mathf.RoundToInt(L / 1.1f)); for (int i = 0; i < n; i++) { float r = .011f + (i * 7 % 4) * .004f, x0 = -w / 2 + .045f + (w - .09f) * i / Mathf.Max(1, n - 1); var q = new Vector3[seg + 1]; for (int j = 0; j <= seg; j++) q[j] = V(x0 + .016f * Mathf.Sin(j * 2.1f + i * 1.7f), .022f + r + (i % 3 == 1 ? .012f : 0), L * j / seg); k.Tube(c[i % 9], r, 6, 1, q); }
                if (hang > 0) for (float z = .35f; z < L; z += 1.5f) { foreach (int s in new[] { -1, 1 }) k.Box("steel", s * (w / 2 + .02f) - .005f, s * (w / 2 + .02f) + .005f, -.04f, hang, z - .005f, z + .005f, "110011"); B("steel", -w / 2 - .04f, w / 2 + .04f, -.045f, -.005f, z - .02f, z + .02f, .003f); }
            }, 0, 0, false));
        }
        // 내려오는 전선 다발: 위(a) 에서 아래(b) 로
        static void B_Drop(Vector3 a, Vector3 b, int n, float spread, Vector3 side)
        {
            string[] c = { "rubber", "dark", "dgrey", "rubber", "orange" }; for (int i = 0; i < n; i++) { float t = (i - (n - 1) / 2f) * spread; var o = side * t; k.Tube(c[i % 5], .012f + (i % 3) * .003f, 6, 1, B_Bend(.14f, a + o, V(b.x, a.y, b.z) + o + V(0, .02f * (i % 2), 0), b + o)); }
        }
        // 마름모 철망 한 칸 (가운데 아래가 원점, x 방향)
        static void B_Mesh(Vector3 p, float yaw, float w, float h = 1.95f, bool door = false) => I($"b_mesh_{F1(w)}_{F1(h)}_{door}", p, yaw, () =>
        {
            float y0 = .10f, f = .022f; foreach (int s in new[] { -1, 1 }) B("yellow", s * (w / 2 - f) - f, s * (w / 2 - f) + f, door ? y0 - .04f : 0, h, -f, f, .004f); foreach (float y in new[] { y0, h * .52f, h - f }) B("yellow", -w / 2 + f, w / 2 - f, y - f, y + f, -f * .8f, f * .8f, .003f);
            float W = w - 4 * f, H = h - y0 - 2 * f, st = .075f; float bx = -W / 2, by = y0 + f; void Ln(float c, int s) { float x0 = Mathf.Max(0, s > 0 ? c - H : c - H), x1 = Mathf.Min(W, c); if (x1 - x0 < .02f) return; float yA = c - x0, yB = c - x1; Vector3 A = V(bx + (s > 0 ? x0 : W - x0), by + yA, s * .0015f), E = V(bx + (s > 0 ? x1 : W - x1), by + yB, s * .0015f), n = Vector3.Cross((E - A).normalized, Vector3.forward) * .0017f; k.Quad("steel", A - n, A + n, E + n, E - n); k.Quad("steel", E - n, E + n, A + n, A - n); }
            for (float c = st / 2; c < W + H; c += st) { Ln(c, 1); Ln(c, -1); } if (door) { B("dark", w / 2 - .06f, w / 2 + .03f, .98f, 1.03f, -.04f, .03f, .004f); B("gold", w / 2 - .035f, w / 2 + .005f, .90f, .955f, -.062f, -.038f, .005f); k.Tube("steel", .004f, 5, 2, V(w / 2 - .028f, .95f, -.05f), V(w / 2 - .026f, .985f, -.05f), V(w / 2 - .004f, .985f, -.05f), V(w / 2 - .002f, .95f, -.05f)); }
            k.ColB(-w / 2, w / 2, 0, h, -.03f, .03f);
        });
        // 몰드 변압기 (가운데). 세 코일, 철심, 구리 부스바
        static void B_Trafo(Vector3 p, float yaw) => I("b_trafo", p, yaw, () =>
        {
            B("dgrey", -.82f, .82f, .06f, .14f, -.30f, -.22f, .004f); B("dgrey", -.82f, .82f, .06f, .14f, .22f, .30f, .004f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Cyl2("iron", V(a * .68f, .06f, b * .26f - .02f), Vector3.forward, .06f, .04f, 10);
            foreach (var (y0, y1) in new[] { (.16f, .36f), (1.36f, 1.56f) }) { B("dgrey", -.80f, .80f, y0, y1, -.12f, .12f, .004f); foreach (int s in new[] { -1, 1 }) B("b_mach", -.82f, .82f, y0 + .04f, y1 - .04f, s * .155f - .02f, s * .155f + .02f, .004f); foreach (float x in new[] { -.7f, -.27f, .27f, .7f }) foreach (int s in new[] { -1, 1 }) B_Disc("steel", V(x, (y0 + y1) / 2, s * .175f), V(0, 0, s), .02f, .016f, 6); }
            for (int i = 0; i < 3; i++) { float x = (i - 1) * .54f; k.LatheA("b_coil", V(x, 0, 0), 18, 30, new[] { P(.14f, .40f), P(.235f, .40f), P(.25f, .425f), P(.25f, 1.295f), P(.235f, 1.32f), P(.14f, 1.32f) }); k.Cyl("gi", V(x, .36f, 0), .13f, 1.0f, 12); k.Lathe("cream", V(x, 0, 0), 14, P(.14f, .37f), P(.17f, .37f), P(.17f, .40f)); for (int j = 0; j < 4; j++) { float y = .50f + j * .22f; B("b_coil", x - .045f, x + .045f, y, y + .06f, -.285f, -.23f, .008f); B_Disc("b_copper", V(x, y + .03f, -.285f), B_bk, .014f, .016f, 6); } k.Bar("b_copper", V(x, .53f, -.30f), V(x, 1.22f, -.30f), .035f, .006f, .001f); k.Lathe("porc", V(x, 1.56f, -.08f), 10, P(.045f, 0), P(.045f, .03f), P(.03f, .04f), P(.045f, .06f), P(.03f, .08f), P(.045f, .10f), P(.02f, .13f), P(0, .13f)); k.Box("b_copper", x - .03f, x + .03f, 1.69f, 1.70f, -.30f, .0f); k.Box("b_copper", x - .03f, x + .03f, 1.22f, 1.70f, -.306f, -.298f); k.Box("b_copper", x - .025f, x + .025f, 1.50f + i * .0f, 2.0f + i * .06f, .145f, .153f); }
            for (int i = 0; i < 3; i++) k.Box("b_copper", -.62f, .62f, 1.98f + i * .06f, 1.99f + i * .06f, .10f, .16f); k.Box("white", -.14f, .14f, 1.40f, 1.50f, -.1762f, -.1758f, "000010"); k.Tube("yellow", .010f, 5, 2, V(.80f, .25f, 0), V(.88f, .12f, .05f), V(.90f, .0f, .1f)); k.ColB(-.84f, .84f, 0, 2.0f, -.32f, .30f);
        });
        // 나무 전선 드럼 (가운데, 세워서 굴러가는 축 = x)
        static void B_Drum(Vector3 p, float yaw, float R = .42f) => I("b_drum_" + F1(R), p, yaw, () => { At(V(0, R, 0), 0, () => { foreach (int s in new[] { -1, 1 }) { k.Cyl2("ply", V(s * .22f - .02f, 0, 0), Vector3.right, R, .04f, 18); for (int i = 0; i < 4; i++) { float a = i * .785f; k.Bar("ply", V(s * .25f, -Mathf.Sin(a) * R * .9f, -Mathf.Cos(a) * R * .9f), V(s * .25f, Mathf.Sin(a) * R * .9f, Mathf.Cos(a) * R * .9f), .07f, .018f, .002f); break; } B_Disc("gi", V(s * .2605f, 0, 0), V(s, 0, 0), .035f, .001f, 8); } for (int i = 0; i < 6; i++) B_Ring("rubber", V(-.165f + i * .066f, 0, 0), Vector3.right, R * .62f, .034f, 18, 6); k.Cyl2("ply", V(-.2f, 0, 0), Vector3.right, R * .55f, .4f, 12); }); if (R > .3f) k.Tube("rubber", .03f, 6, 2, V(.1f, R * 1.62f, 0), V(.12f, R * 1.3f, -R * .9f), V(.16f, .10f, -R * 1.15f), V(.3f, .031f, -R * 1.5f), V(.62f, .031f, -R * 1.35f)); foreach (int s in new[] { -1, 1 }) B("ply", -.2f, .2f, 0, .05f, s * .24f - .04f, s * .24f + .04f, .003f); k.ColB(-.26f, .26f, 0, R * 2, -R, R); });
        // 멀티미터 (가운데, 눕힘)
        static void B_Multi(Vector3 p, float yaw) => I("b_multi", p, yaw, () => { B("yellow", -.045f, .045f, 0, .035f, -.085f, .085f, .010f); k.Box("off", -.03f, .03f, .0352f, .0354f, .025f, .065f, "000100"); k.Cyl("dark", V(0, .034f, -.02f), .022f, .008f, 10); foreach (int s in new[] { -1, 1 }) { var c = s < 0 ? "red" : "dark"; k.Tube(c, .0035f, 5, 3, V(s * .02f, .03f, -.08f), V(s * .05f, .004f, -.14f), V(s * .16f + .05f, .004f, -.10f), V(s * .10f + .16f, .004f, .02f)); k.Bar(c, V(s * .10f + .16f, .007f, .02f), V(s * .10f + .19f, .007f, .13f), .012f, .012f, .004f); } }, 0, 0, false);
        // 열린 분전함 (벽면 위 가운데). 빈 퓨즈 소켓 하나
        static void B_OpenDb(Vector3 p, float yaw) => I("b_opendb", p, yaw, () =>
        {
            float w = .80f, h = 1.0f, d = .20f, t = .012f; string m = "b_swgr"; foreach (int s in new[] { -1, 1 }) { B(m, s > 0 ? w / 2 - t : -w / 2, s > 0 ? w / 2 : -w / 2 + t, -h / 2, h / 2, -d, 0, .002f); B(m, -w / 2, w / 2, s > 0 ? h / 2 - t : -h / 2, s > 0 ? h / 2 : -h / 2 + t, -d, 0, .002f); } k.Box("lgrey", -w / 2 + t, w / 2 - t, -h / 2 + t, h / 2 - t, -.014f, -.012f, "000010");
            // 주 차단기, 부스바, 분기 차단기 두 줄
            B_Mccb(-.14f, .36f, -.014f, false, .16f, .20f); for (int i = 0; i < 3; i++) k.Box("b_copper", -.19f + i * .038f, -.172f + i * .038f, -.36f, .25f, -.052f - i * .006f, -.045f - i * .006f); for (int j = 0; j < 8; j++) foreach (int s in new[] { -1, 1 }) { float y = .20f - j * .070f, x = -.143f + s * .13f; B("dark", x - .055f, x + .055f, y - .029f, y + .029f, -.075f, -.014f, .003f); B("ivory", x + s * .02f - .012f, x + s * .02f + .012f, y - .009f, y + .009f, -.090f, -.074f, .002f); k.Box(j == 3 && s > 0 ? "red" : "white", x - s * .045f - .008f, x - s * .045f + .008f, y - .018f, y + .018f, -.0756f, -.0752f, "000010"); string c = new[] { "red", "dark", "blue", "yellow" }[j % 4]; float ox = s < 0 ? -.34f - j * .004f : .075f + j * .004f; k.Tube(c, .0042f, 4, 1, V(x + s * .055f, y, -.045f), V(ox, y - .012f, -.045f), V(ox, -.47f, -.04f)); }
            // 오른쪽: 퓨즈 소켓 셋 (가운데가 비었다)
            B("ivory", .14f, .35f, -.14f, .34f, -.034f, -.012f, .004f); for (int i = 0; i < 3; i++) { float y = .25f - i * .15f; B("porc", .155f, .335f, y - .05f, y + .05f, -.058f, -.032f, .006f); foreach (int s in new[] { -1, 1 }) { B("b_copper", .245f + s * .066f - .010f, .245f + s * .066f + .010f, y - .026f, y + .026f, -.088f, -.056f, .002f); } if (i != 1) { k.Cyl2("cream", V(.175f, y, -.085f), Vector3.right, .020f, .14f, 10); foreach (int s in new[] { -1, 1 }) B_Disc("b_copper", V(.245f + s * .052f, y, -.085f), V(s, 0, 0), .0215f, .022f, 10); } else k.Box("gi", .20f, .29f, y - .02f, y + .02f, -.0586f, -.0583f, "000010"); B_Disc(i == 1 ? "ledR" : "green", V(.165f, y + .064f, -.034f), B_bk, .007f, .006f, 8); }
            B("grey", .15f, .34f, -.42f, -.20f, -.06f, -.012f, .004f); for (int i = 0; i < 8; i++) { B("steel", .165f + i * .021f, .178f + i * .021f, -.33f, -.29f, -.07f, -.058f, .002f); k.Tube(new[] { "red", "dark", "blue", "yellow" }[i % 4], .004f, 4, 1, V(.172f + i * .021f, -.33f, -.064f), V(.172f + i * .021f, -.39f, -.075f), V(.10f + i * .010f, -.47f, -.05f)); }
            // 열린 문짝: 안쪽에 결선도
            At(V(-w / 2, 0, -d), 112, () => { B(m, .0f, w - .004f, -h / 2, h / 2, -.016f, 0, .003f); k.Box("paper1", .14f, .64f, -.02f, .34f, .0004f, .0008f, "000001"); k.Img("atlas_B", V(.39f, .16f, .0014f), Vector3.left, Vector3.up, .48f, .24f, B_Cell["mimic"].u0, B_Cell["mimic"].v0, B_Cell["mimic"].u1, B_Cell["mimic"].v1); B("dark", w - .07f, w - .04f, -.06f, .06f, -.028f, -.015f, .003f); B_Pic("danger", V(w * .5f, .18f, -.0168f), .20f, .20f); });
            foreach (float x in new[] { -.3f, -.2f, -.1f, .24f }) { k.Cyl("b_alu", V(x, h / 2, -.06f), .018f, .95f, 8); k.Cyl("iron", V(x, h / 2, -.06f), .026f, .022f, 8); }
            k.ColB(-w / 2, w / 2, -h / 2, h / 2, -d, 0);
        });
        // 무늬 철판 덮개 (가운데)
        static void B_Plate(Vector3 p, float yaw, float pitch = 0, float w = .654f, float d = .48f) => I($"b_plate_{F1(w)}_{F1(d)}", p, yaw, () => { B("b_check", -w / 2, w / 2, 0, .006f, -d / 2, d / 2, .002f); int nx = Mathf.RoundToInt(w / .07f), nz = Mathf.RoundToInt(d / .07f); for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { var c = V(-w / 2 + (i + .5f) * w / nx, .0074f, -d / 2 + (j + .5f) * d / nz); int s = (i + j) % 2 == 0 ? 1 : -1; Vector3 a = V(.020f, 0, .020f * s), n = V(-.0045f * s, 0, .0045f); k.Quad("b_alu", c - a - n, c - a + n, c + a + n, c + a - n, default, Vector3.up); k.Quad("b_alu", c + a - n, c + a + n, c - a + n, c - a - n, default, Vector3.up); } foreach (int s in new[] { -1, 1 }) k.Box("gi", s * w * .37f - .02f, s * w * .37f + .02f, .0076f, .0078f, -.008f, .008f, "000100"); }, pitch, 0, false);
        static void B_KeyBox(Vector3 p, float yaw) => I("b_keybox", p, yaw, () => { B("b_mach", -.22f, .22f, -.25f, .25f, -.08f, 0, .006f); B("b_mach", -.21f, .21f, -.24f, .24f, -.09f, -.078f, .004f); B_Pic("keys", V(0, .15f, -.0912f), .34f, .068f); B_Disc("chrome", V(.17f, -.03f, -.09f), B_bk, .012f, .006f, 8); }, 0, 0, false);

        static void Kind_elec(Room r)
        {
            float W = r.W, D = r.D, H = 3.3f;
            // 보와 매단 등
            foreach (float z in new[] { 2.9f, 5.7f }) k.Box("conc", TK, W - TK, H - .28f, H, z - .16f, z + .16f, "001011"); foreach (float x in new[] { 2.4f, 5.9f }) foreach (float z in new[] { 1.5f, 4.3f }) B_HangFl(V(x, H, z), 90, .36f); B_HangFl(V(5.9f, H, 7.1f), 90, .36f);
            // 왼쪽 줄: 저압반 여섯 면
            (int kd, int np, int lit)[] a = { (2, 6, 1), (1, 2, 1), (1, 3, 0), (1, 8, 0), (1, 9, 4), (1, 10, 0) }; for (int i = 0; i < 6; i++) B_Swgr(V(TK + .02f, 0, .97f + i * .8f), 270, a[i].kd, .8f, a[i].np, a[i].lit);
            // 안쪽 줄: 수전반·콘덴서반·비상전원과 빈 예비반
            (int kd, int np, int lit)[] b = { (0, 0, 1), (0, 1, 0), (3, 5, 0), (2, 4, 2) }; for (int i = 0; i < 4; i++) B_Swgr(V(4.72f + i * .9f, 0, D - TK - .02f), 0, b[i].kd, .9f, b[i].np, b[i].lit); B_SwHide(V(8.33f, 0, D - TK - .02f), 0); Hide("빈 배전반", V(8.33f, 0, D - TK - .46f), 180, V(8.2f, 0, D - 2.15f), 1.95f);
            // 변압기 철망 구역
            float cz = 5.62f, cx = 4.16f; for (int i = 0; i < 3; i++) B_Mesh(V(.10f + .66f + i * 1.33f, 0, cz), 0, 1.32f, 1.95f, i == 1); for (int i = 0; i < 2; i++) B_Mesh(V(cx, 0, cz + .68f + i * 1.33f), 90, 1.32f); B_Trafo(V(1.15f, 0, 7.25f), 0); B_Trafo(V(3.05f, 0, 7.25f), 0); k.Box("conc", TK, cx - .05f, 0, .05f, cz + .55f, D - TK, "010110"); B_Pic("danger", V(1.1f, 1.45f, cz - .026f), .34f, .34f); k.Box("yellow", .93f, 1.27f, 1.28f, 1.62f, cz - .0255f, cz + .004f, "111101"); At(V(3.3f, 1.36f, cz - .026f), 0, () => { k.Box("white", -.15f, .15f, -.15f, .15f, .0005f, .004f, "111101"); B_Pic("stop", Vector3.zero, .30f, .30f); }, 0, -4);
            // 천장 트레이와 내려오는 전선
            float ty = 2.62f; B_Tray(V(.62f, ty, .35f), V(.62f, ty, 8.2f), .42f, 9, H - ty); B_Tray(V(.85f, ty + .14f, 6.62f), V(8.75f, ty + .14f, 6.62f), .40f, 8, H - ty - .14f); B_Tray(V(8.55f, ty, 6.35f), V(8.55f, ty, 2.0f), .30f, 6, H - ty);
            for (int i = 0; i < 6; i++) B_Drop(V(.62f, ty + .05f, .97f + i * .8f), V(.40f, 2.14f, .97f + i * .8f), 3 + i % 2, .045f, Vector3.forward); for (int i = 0; i < 4; i++) B_Drop(V(4.72f + i * .9f, ty + .20f, 6.62f), V(4.72f + i * .9f, 2.14f, D - .55f), 4, .045f, Vector3.right);
            foreach (float x in new[] { 1.15f, 3.05f }) for (int i = 0; i < 3; i++) k.Tube(i == 1 ? "red" : "rubber", .020f, 7, 1, B_Bend(.2f, V(x - .54f + i * .54f, 1.70f, 7.17f), V(x - .54f + i * .54f, 2.30f, 7.10f), V(x - .25f + i * .12f, ty + .02f, 6.80f), V(x - .20f + i * .12f, ty + .20f, 6.62f)));
            k.Tube("rubber", .010f, 5, 4, V(8.5f, ty + .02f, 5.6f), V(8.46f, 2.2f, 5.64f), V(8.40f, 1.75f, 5.55f), V(8.47f, 1.55f, 5.60f)); for (int i = 0; i < 3; i++) k.Tube(new[] { "red", "b_copper", "blue" }[i], .003f, 4, 1, V(8.47f, 1.55f, 5.60f), V(8.46f + i * .02f, 1.48f, 5.59f + i * .015f));
            // 오른쪽 벽: 열린 분전함, 작업대, 공구판, 공구 선반
            float bz = 3.95f; B_OpenDb(V(W - TK, 1.62f, bz + .25f), 90); B_Bench(V(W - TK - .02f, 0, bz), 90, 2.2f, .62f, .80f); B_Emerg(V(W - TK, 2.36f, bz - .62f), 90, true, .85f, 6.5f); B_Peg(V(W - TK, 1.52f, bz - .80f), 90, .74f, .9f, 1); WallStain(V(W - TK - .001f, 1.0f, 5.9f), 90, 1.2f, 1.8f, 0);
            At(V(W - TK - .33f, .80f, bz), 90, () => { B_ToolBox(V(-.80f, 0, -.02f), 8, "red"); B_Multi(V(.30f, 0, -.08f), -14); B_Clip(V(.72f, .0075f, .0f), -12, "check_e", 90); B_Tool(V(-.40f, .030f, .12f), 70, 3, 90); B_Tool(V(-.42f, .016f, -.12f), 100, 1, 90); B_Can(V(.95f, 0, .12f), "b_lime"); k.RBox("cream", V(-.15f, .018f, .16f), V(.22f, .036f, .10f), .004f); B_Coil(V(.60f, .0f, .18f), "red", .07f, 2, .005f); }); Fuse(V(W - TK - .40f, .80f, bz + .05f), 90); B_Crate(V(W - TK - .33f, .203f, bz - .45f), 90, "blue"); B_LBox(V(W - TK - .33f, .203f, bz + .5f), 90, .40f, .28f, .34f, 6);
            B_Rack(V(W - TK - .02f, 0, 1.98f), 90, 1.25f, 1.9f, .42f, 4); At(V(W - TK - .23f, 0, 1.98f), 90, () => { for (int i = 0; i < 4; i++) { float y = B_RY(i, 1.9f, 4); if (i == 0) { B_Drum(V(-.34f, y, 0), 90, .17f); B_Tin18(V(.15f, y, 0), 8, "b_mach"); B_Tin18(V(.44f, y, .02f), -6, "white"); } if (i == 1) { B_Crate(V(-.30f, y, 0), 0, "yellow", .52f, .26f, .36f); B_LBox(V(.27f, y, 0), 4, .44f, .28f, .32f, 6, true); } if (i == 2) { B_TubeBox(V(0, y, 0), 180); B_Coil(V(-.2f, y + .2f, .0f), "orange", .13f, 3, .008f); } if (i == 3) { B_LBox(V(-.36f, y, 0), -5, .38f, .24f, .3f, 4); B_Helmet(V(.06f, y, 0), 30, "white"); B_Helmet(V(.38f, y, .0f), -20, "yellow"); } } });
            At(V(W - TK, 1.55f, 6.25f), 90, () => { B("dark", -.52f, .52f, -.28f, .28f, -.02f, 0, .004f); B_Pic("mimic", V(0, 0, -.0212f), 1.0f, .5f); });
            // 문 쪽 벽: 점검 책상
            ODesk(V(3.35f, 0, TK + .01f), 180, 1.2f, "oakl"); OChair(V(3.15f, 0, 1.28f), 28, "lBlack"); At(V(3.35f, .72f, TK + .36f), 180, () => { Phone(V(-.40f, 0, .12f), 6); Binders(V(.36f, 0, .30f), 0, 4); B_Clip(V(-.02f, .0075f, -.06f), 8, "check_e", 90); Cup(V(.22f, 0, -.16f)); }); B_Pic("cal", V(3.75f, 1.55f, TK + .006f), .36f, .36f, Vector3.left); B_KeyBox(V(3.05f, 1.55f, TK), 180); B_Clip(V(5.45f, 1.42f, TK + .001f), 180, "check_e"); B_Pic("duty", V(2.52f, 1.50f, TK + .004f), .42f, .28f, Vector3.left); Extinguisher(V(4.45f, 0, TK + .14f), 180); Extinguisher(V(4.68f, 0, TK + .15f), 150); B_Pic("danger", V(8.35f, 1.65f, TK + .004f), .38f, .38f, Vector3.left);
            for (int i = 0; i < 2; i++) { B("dgrey", 1.28f + i * .22f, 1.31f + i * .22f, 1.60f, 1.66f, TK, TK + .05f, .003f); } At(V(1.4f, 1.60f, TK + .09f), 180, () => { B_Helmet(V(.11f, -.06f, -.02f), 0, "yellow", -70); B_Helmet(V(-.22f, -.06f, -.02f), 0, "white", -70); });
            // 바닥: 고무판, 노란 선, 덮개판
            void Mat(float x0, float x1, float z0, float z1) { B("mat", x0, x1, 0, .008f, z0, z1, .003f); foreach (int s in new[] { 0, 1 }) { k.Box("yellow", x0 + .02f, x1 - .02f, .008f, .0088f, s == 0 ? z0 + .02f : z1 - .06f, s == 0 ? z0 + .06f : z1 - .02f, "000100"); k.Box("yellow", s == 0 ? x0 + .02f : x1 - .06f, s == 0 ? x0 + .06f : x1 - .02f, .008f, .0088f, z0 + .06f, z1 - .06f, "000100"); } } Mat(1.02f, 1.92f, .62f, 5.3f); Mat(4.32f, 8.78f, 6.52f, 7.40f);
            for (int i = 0; i < 9; i++) { float x = 2.1f + i * .66f; bool off = i == 4; B_Plate(V(x + .33f, off ? .010f : 0, 2.35f), off ? 9 : 0, off ? -1.5f : 0); }
            // 가운데: 사다리, 전선 드럼, 손수레, 상자
            Ladder(V(5.2f, 0, 4.75f), 62); B_Drum(V(3.0f, 0, 4.35f), 28); B_HandTruck(V(2.55f, 0, 5.22f), 8, 0); B_Coil(V(3.75f, 0, 4.95f), "rubber", .22f, 4, .014f); B_LBox(V(5.15f, 0, .42f), 172, .46f, .34f, .36f, 6, true); B_Crate(V(6.35f, 0, 4.9f), 24, "yellow"); B_Tool(V(6.02f, .010f, 4.55f), 40, 2, 90); Extinguisher(V(4.36f, 0, 5.40f));
            for (int i = 0; i < 2; i++) FloorStain(V(Rf(3, 7), .0005f, Rf(2.6f, 5)), Rf(0, 360), 1.4f, 1.2f, 2 + i); WallStain(V(2.2f, 2.3f, TK + .001f), 180, 1.6f, 1.6f, 0); CeilStain(V(6.9f, H, 3.8f), 1.5f); Papers(V(4.0f, .001f, 1.7f), 4, .8f);
        }
    }
}
