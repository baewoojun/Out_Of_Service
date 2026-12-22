using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 그룹 C(국제회의실·대강당·예배실·신학과·교목실·대기실·회의실)가 같이 쓰는 재질과 소품. 약속은 08_Props 와 같다: 앞 = -z, 벽에 붙는 쪽이 z=0
namespace HanulBuild
{
    public static partial class Uni
    {
        static void Mats_C()
        {
            K2.Pic("C_atlas", "atlas_C", .30f, 0, false, C(.88f, .88f, .88f)); K2.Pic("C_rose", "atlas_C", .75f, .30f); K2.Pic("C_gloss", "atlas_C", .82f, 0, false, C(.9f, .9f, .9f));
            // 회의실
            K2.Mt("C_desk", "oak", 1.5f, 206, 150, 88, 1.7f, 0, .45f); K2.Mt("C_deskP", "oak", 1.5f, 190, 128, 70, 1.5f, 0, .45f); K2.Mt("C_cap", "paint", 1.2f, 70, 88, 110, .95f); K2.Mt("C_stg", "oak", 1.6f, 150, 76, 44, 1.6f, 0, .5f); K2.Mt("C_stgV", "oak", 1.6f, 226, 164, 108, 1.5f, 0, .5f); K2.Mt("C_marb", "marbled", 1.5f, 250, 250, 250, 1f); K2.Mt("C_trim", "oak", 1.2f, 122, 72, 46, 1.6f, 0, .5f); K2.Mt("C_fab", "textile", .7f, 206, 199, 180, .7f, 0, .8f); K2.Mt("C_chr", "leather", .42f, 62, 78, 90, 1.15f, 0, .7f); K2.Mt("C_chrC", "leather", .42f, 206, 196, 172, 1.1f, 0, .6f);
            K2.Mt("C_brass", "brushed", .5f, 176, 132, 62, .95f, 1, .4f); K2.Mt("C_dome", null, 1, 240, 230, 202, .7f); K2.Mt("C_fin", "paint", 1, 232, 225, 196, .6f); K2.Mt("C_carpD", "carpet", .9f, 30, 40, 66, .7f, 0, 1); K2.Mt("C_drape", "jersey", .35f, 150, 146, 136, .6f, 0, 1); K2.Mt("C_brz", "paint", 1, 60, 56, 52, .95f, .2f); K2.Mt("C_lampA", null, 1, 255, 214, 150, .4f, 0, 1, C(1, .66f, .32f, 7));
            // 예배실·강당
            K2.Mt("C_pew", "oak", 1.4f, 150, 92, 54, 1.65f, 0, .5f); K2.Mt("C_pewD", "oak", 1.4f, 112, 66, 40, 1.6f, 0, .5f); K2.Mt("C_beam", "oak", 1.6f, 104, 66, 42, 1.4f, 0, .6f); K2.Mt("C_wallC", "plaster", 2.6f, 222, 213, 196, .5f, 0, .6f); K2.Mt("C_parq", "oak", 1.1f, 146, 100, 63, 2.0f, 0, .5f); K2.Mt("C_parqB", "oak", 1.1f, 130, 87, 54, 2.0f, 0, .5f); K2.Mt("C_wax", null, 1, 238, 228, 204, .55f); K2.Mt("C_flame", null, 1, 255, 220, 150, .2f, 0, 1, C(1, .62f, .20f, 22)); K2.Mt("C_bookA", "leather", .3f, 92, 22, 26, .9f); K2.Mt("C_bookB", "leather", .3f, 30, 40, 66, .9f); K2.Mt("C_bookK", "leather", .3f, 24, 24, 26, .9f); K2.Mt("C_piano", null, 1, 12, 12, 13, .95f); K2.Mt("C_cush", "fleece", .6f, 112, 34, 38, .35f); K2.Mt("C_pipe", "brushed", .7f, 206, 204, 196, 1.2f, 1, .35f);
            K2.Mt("C_stageF", "oak", 1.5f, 96, 66, 46, 1.5f, 0, .6f); K2.Mt("C_seatR", "fleece", .5f, 124, 30, 38, .35f, 0, .6f); K2.Mt("C_velvet", "fleece", .6f, 112, 18, 28, .75f, 0, .4f); K2.Mt("C_masking", "fleece", .6f, 26, 26, 30, .4f, 0, .4f); K2.Mt("C_slat", "oak", 1.5f, 170, 112, 68, 1.5f, 0, .5f); K2.Mt("C_fabD", "textile", .7f, 96, 84, 82, .6f, 0, .8f);
            // 옷감
            K2.Mt("C_satin", "jersey", .5f, 196, 184, 160, 1.3f, 0, .5f); K2.Mt("C_wine", "jersey", .5f, 96, 22, 38, .9f, 0, .8f); K2.Mt("C_ink", "jersey", .5f, 22, 24, 34, .7f, 0, .9f); K2.Mt("C_moss", "jersey", .5f, 74, 86, 62, .7f, 0, .9f); K2.Mt("C_mustard", "fleece", .5f, 186, 140, 52, .4f); K2.Mt("C_denim", "jersey", .4f, 66, 88, 120, .6f, 0, 1); K2.Mt("C_plaid", "fleece", .5f, 132, 70, 50, .4f, 0, .8f); K2.Mt("C_pineG", "fleece", .3f, 40, 70, 46, .4f, 0, .6f);
        }

        // ── 그림판 ── 그룹 그림에서 (x, y, 폭, 높이) 픽셀 칸 하나
        static void C_Pic(string m, Vector3 c, Vector3 r, Vector3 up, float w, float h, int x, int y, int pw, int ph) { const float e = .6f; k.Img(m, c, r, up, w, h, (x + e) / 1024f, 1 - (y + ph - e) / 1024f, (x + pw - e) / 1024f, 1 - (y + e) / 1024f); }
        // 벽 그림(앞 = -z)
        static void C_Pic(string m, Vector3 c, float w, float h, int x, int y, int pw, int ph) => C_Pic(m, c, Vector3.right, Vector3.up, w, h, x, y, pw, ph);
        static readonly int[][] C_Cell = { new[] { 0, 0, 1024, 112 }, new[] { 0, 112, 1024, 112 }, new[] { 0, 224, 1024, 112 }, new[] { 0, 336, 1024, 48 }, new[] { 0, 384, 320, 448 }, new[] { 320, 384, 288, 216 }, new[] { 608, 384, 288, 216 }, new[] { 896, 384, 128, 216 }, new[] { 320, 600, 232, 232 }, new[] { 552, 600, 336, 232 }, new[] { 888, 600, 136, 192 }, new[] { 480, 832, 136, 192 }, new[] { 272, 832, 208, 104 }, new[] { 0, 832, 272, 192 }, new[] { 616, 832, 144, 192 }, new[] { 760, 832, 264, 192 }, new[] { 272, 936, 104, 44 }, new[] { 376, 936, 104, 44 }, new[] { 272, 980, 104, 44 }, new[] { 376, 980, 104, 44 } };
        const int cBanConf = 0, cBanAud = 1, cBanChap = 2, cKeys = 3, cMap = 4, cLand1 = 5, cLand2 = 6, cHymn = 7, cRoseC = 8, cWb = 9, cPos1 = 10, cPos2 = 11, cCons = 12, cScore = 13, cCal = 14, cTree = 15, cName = 16;
        static void C_P(string m, Vector3 c, Vector3 r, Vector3 up, float w, float h, int i) { var q = C_Cell[i]; C_Pic(m, c, r, up, w, h, q[0], q[1], q[2], q[3]); }
        // 액자: p = 벽면 위 가운데
        static void C_Frame(Vector3 p, float yaw, int cell, float w, float h, string m = "walnut", float mat = .04f, float roll = 0) => I($"C_frame_{cell}_{F1(w)}_{F1(h)}_{m}", p, yaw, () =>
        {
            float W = w / 2 + mat, Hh = h / 2 + mat; k.Box("paper1", -W, W, -Hh, Hh, -.012f, 0, "000010"); C_P("C_gloss", V(0, 0, -.0128f), Vector3.right, Vector3.up, w, h, cell); foreach (int s in new[] { -1, 1 }) { B(m, s * (W + .014f) - .018f, s * (W + .014f) + .018f, -Hh - .032f, Hh + .032f, -.030f, 0, .006f); B(m, -W + .004f, W - .004f, s * (Hh + .014f) - .018f, s * (Hh + .014f) + .018f, -.030f, 0, .006f); }
        }, 0, roll, false);
        // 벽에 테이프로 붙인 포스터·달력
        static void C_Paper(Vector3 p, float yaw, int cell, float w, float h, float roll = 0) => At(p, yaw, () => { C_P("C_atlas", V(0, 0, -.003f), Vector3.right, Vector3.up, w, h, cell); foreach (int s in new[] { -1, 1 }) At(V(s * w * .46f, h * .48f, -.0036f), 0, () => k.Box("cream", -.02f, .02f, -.011f, .011f, -.0004f, 0, "000010"), 0, s * -38); }, 0, roll);

        // ── 타원 도구 ── 각도 t 는 +x 에서 +z 쪽으로(라디안), o = 바깥으로
        static Vector3 C_Nm(float a, float b, float t) => V(Mathf.Cos(t) / a, 0, Mathf.Sin(t) / b).normalized;
        static Vector3 C_El(Vector3 c, float a, float b, float t, float o = 0) { var n = C_Nm(a, b, t); return c + V(a * Mathf.Cos(t) + n.x * o, 0, b * Mathf.Sin(t) + n.z * o); }
        static List<Vector3> C_Arc(Vector3 c, float a, float b, float t0, float t1, int n, float o = 0, bool loop = false) { var l = new List<Vector3>(); for (int i = 0; i <= n - (loop ? 1 : 0); i++) l.Add(C_El(c, a, b, Mathf.Lerp(t0, t1, i / (float)n), o)); return l; }
        // 둘레를 같은 간격으로 n 자리
        static List<float> C_Even(float a, float b, float t0, float t1, float o, int n) { const int N = 360; var L = new float[N + 1]; var q = C_El(Vector3.zero, a, b, t0, o); for (int i = 1; i <= N; i++) { var p = C_El(Vector3.zero, a, b, Mathf.Lerp(t0, t1, i / (float)N), o); L[i] = L[i - 1] + (p - q).magnitude; q = p; } var r = new List<float>(); int j = 0; for (int i = 0; i < n; i++) { float s = L[N] * (i + .5f) / n; while (j < N && L[j + 1] < s) j++; r.Add(Mathf.Lerp(t0, t1, (j + (s - L[j]) / Mathf.Max(1e-5f, L[j + 1] - L[j])) / N)); } return r; }
        // 네모 천장에서 타원을 도려낸 면 (아래를 본다)
        static void C_CeilOval(string m, float y, float x0, float x1, float z0, float z1, Vector3 c, float a, float b, int N) => k.Flat(() =>
        {
            Vector3 Out(float t) { float dx = a * Mathf.Cos(t), dz = b * Mathf.Sin(t); float sx = dx > 1e-5f ? (x1 - c.x) / dx : dx < -1e-5f ? (x0 - c.x) / dx : 1e9f, sz = dz > 1e-5f ? (z1 - c.z) / dz : dz < -1e-5f ? (z0 - c.z) / dz : 1e9f; float s = Mathf.Min(sx, sz); return V(c.x + dx * s, y, c.z + dz * s); }
            var an = Enumerable.Range(0, N).Select(i => 2 * Mathf.PI * i / N).Concat(new[] { (x1, z1), (x0, z1), (x0, z0), (x1, z0) }.Select(q => { float t = Mathf.Atan2((q.Item2 - c.z) / b, (q.Item1 - c.x) / a); return t < 0 ? t + 2 * Mathf.PI : t; })).OrderBy(q => q).ToArray();
            for (int i = 0; i < an.Length; i++) { float t0 = an[i], t1 = i + 1 < an.Length ? an[i + 1] : an[0] + 2 * Mathf.PI; if (t1 - t0 < 1e-4f) continue; Vector3 In(float t) => V(c.x + a * Mathf.Cos(t), y, c.z + b * Mathf.Sin(t)); k.Quad(m, In(t0), Out(t0), Out(t1), In(t1), default, Vector3.down); }
        });
        // 타원 접시 천장: (크기 비율, 높이) 를 바깥에서 안쪽으로
        static void C_Dish(string m, Vector3 c, float a, float b, int N, params Vector2[] pr) => k.Flat(() => { for (int j = 0; j + 1 < pr.Length; j++) for (int i = 0; i < N; i++) { float t0 = 2 * Mathf.PI * i / N, t1 = 2 * Mathf.PI * (i + 1) / N; Vector3 Q(float t, Vector2 p) => V(c.x + a * p.x * Mathf.Cos(t), p.y, c.z + b * p.x * Mathf.Sin(t)); if (pr[j + 1].x < .001f) k.Quad(m, Q(t0, pr[j + 1]), Q(t0, pr[j]), Q(t1, pr[j]), Q(t1, pr[j]), default, Vector3.down); else k.Quad(m, Q(t0, pr[j + 1]), Q(t0, pr[j]), Q(t1, pr[j]), Q(t1, pr[j + 1]), default, Vector3.down); } });
        // 위에서 본 모양(x, z 반시계)을 y0~y1 로 세우기
        static void C_Ext(string m, IEnumerable<Vector2> xz, float y0, float y1, float ang = 35) => k.Sweep(m, xz.Select(p => P(-p.x, p.y)).ToArray(), new[] { V(0, y0, 0), V(0, y1, 0) }, true, ang, Vector3.forward);

        // 주름 커튼(양면). 공용 k.Curtain 은 법선이 뒤집혀 손전등에 까맣게 보여서 따로 만든다
        static void C_Cur(string m, Vector3 a, Vector3 b, float y0, float y1, float fold, float depth, int sub = 5)
        {
            var d = b - a; float L = d.magnitude, ph = Rf(0, 6); d /= L; var s = Vector3.Cross(Vector3.up, d); int n = Mathf.Max(2, Mathf.RoundToInt(L / fold * sub)); var w = new List<Vector2>(); for (int i = 0; i <= n; i++) { float x = L * i / n; var q = a + d * x + s * (Mathf.Sin(x / fold * 6.283f + Mathf.Sin(x * 1.7f + ph) * .7f) * depth * (.86f + .22f * Mathf.Sin(x * 5.1f + ph * 2))); w.Add(P(-q.x, q.z)); }
            var path = new[] { V(0, y0, 0), V(0, y1, 0) }; k.Sweep(m, w, path, false, 80, Vector3.forward, false, false); w.Reverse(); k.Sweep(m, w, path, false, 80, Vector3.forward, false, false);
        }
        // ── 천 ── 늘어진 주름 커튼 (가운데 원점, x 방향, 바닥부터 h 까지)
        static void C_Drape(Vector3 p, float yaw, float w, float h, string m = "C_drape", float fold = .11f, float dep = .045f) => I($"C_drape_{m}_{F1(w)}_{F1(h)}_{F1(fold)}", p, yaw, () => C_Cur(m, V(-w / 2, 0, 0), V(w / 2, 0, 0), 0, h, fold, dep, 5), 0, 0, false);
        // 깃대와 늘어진 기
        static void C_Flag(Vector3 p, float yaw, string m, string m2) => I($"C_flag_{m}_{m2}", p, yaw, () =>
        {
            k.Lathe("C_brass", Vector3.zero, 16, P(.19f, 0), P(.195f, .02f), P(.12f, .04f), P(.04f, .07f), P(.028f, .16f), P(.0f, .16f)); k.Tube("C_trim", .013f, 7, 1, V(0, .1f, 0), V(0, 2.42f, 0)); k.Lathe("C_brass", V(0, 2.40f, 0), 10, P(.018f, 0), P(.03f, .03f), P(.012f, .06f), P(.034f, .11f), P(0, .20f)); C_Cur(m, V(.0f, 0, -.01f), V(.30f, 0, .04f), 1.18f, 2.34f, .072f, .032f, 5); C_Cur(m2, V(-.03f, 0, -.055f), V(.17f, 0, -.05f), 1.34f, 2.32f, .062f, .022f, 5); k.ColB(-.1f, .2f, 0, 2.3f, -.1f, .1f);
        });

        // ── 앉는 것 ──
        // 높은 등받이 회전의자(주름 잡힌 가죽). 앞 = -z
        static void C_Exec(Vector3 p, float yaw, string m = "C_chr") => I("C_exec_" + m, p, yaw, () =>
        {
            k.RBox(m, V(0, .475f, -.02f), V(.56f, .15f, .54f), .05f); At(V(0, .86f, .265f), 0, () =>
            {
                const float W = .57f, Hh = .70f, Dd = .13f, Bg = .026f; k.RBox(m, Vector3.zero, V(W, Hh, Dd), .055f, 2, V(0, 0, Bg), 2); float Z(float a, float b) => Dd / 2 + Bg * (1 - 4 * a * a / W / W) * (1 - 4 * b * b / Hh / Hh) - .003f;
                foreach (int s in new[] { -1, 1 }) { for (int i = -2; i <= 2; i++) { Vector3 Q(float a, float b) => V(a, b, s * Z(a, b)); k.Tube(m, .0085f, 5, 1, Q(i * .030f, -.01f), Q(i * .066f, .13f), Q(i * .098f, .26f - Mathf.Abs(i) * .016f)); } k.Tube(m, .0075f, 5, 1, V(-.24f, -.04f, s * Z(.24f, .04f)), V(0, -.06f, s * Z(0, .06f)), V(.24f, -.04f, s * Z(.24f, .04f))); }
            }, 11);
            foreach (int s in new[] { -1, 1 }) { k.Sweep("rubber", K2.Rect2(.05f, .032f, .012f, 1), new[] { V(s * .30f, .72f, .25f), V(s * .327f, .715f, .02f), V(s * .33f, .69f, -.14f), V(s * .322f, .58f, -.205f), V(s * .30f, .46f, -.14f) }); k.RBox(m, V(s * .326f, .735f, .0f), V(.055f, .026f, .25f), .011f); }
            k.Cyl("dark", V(0, .12f, 0), .029f, .30f, 8); k.Box("dark", -.1f, .1f, .37f, .40f, -.12f, .12f, "111011"); for (int i = 0; i < 5; i++) At(Vector3.zero, i * 72 + 18, () => { k.Bar("dark", V(0, .115f, .02f), V(0, .08f, .30f), .05f, .032f, .01f); k.Cyl2("rubber", V(-.022f, .029f, .30f), Vector3.right, .029f, .044f, 7); }); k.ColB(-.27f, .27f, 0, .56f, -.27f, .27f); k.ColB(-.27f, .27f, .56f, 1.2f, .20f, .36f);
        });
        // 책상 마이크(목이 -z 쪽으로 굽는다). p = 책상 윗면
        static void C_Mic(Vector3 p, float yaw, bool on = false) => I("C_mic" + (on ? "on" : ""), p, yaw, () => { At(V(0, .02f, 0), 0, () => { k.RBox("dark", Vector3.zero, V(.125f, .034f, .165f), .008f); k.Box("plg", .015f, .045f, .017f, .020f, -.032f, -.008f, "110111"); k.Box(on ? "ledR" : "off", -.042f, -.028f, .017f, .0195f, -.024f, -.016f, "110111"); }, 9); k.Tube("dark", .0045f, 5, 3, V(.02f, .035f, .05f), V(.02f, .16f, .075f), V(.01f, .27f, .02f), V(0, .30f, -.10f)); k.Cyl2("dark", V(0, .302f, -.085f), V(0, -.1f, -1), .009f, .062f, 7); if (on) k.Cyl2("ledR", V(0, .3f, -.098f), V(0, -.1f, -1), .0098f, .006f, 8); }, 0, 0, false);
        // 명패 (양쪽 다 보임). i = 0 좌장 1 발표자 2 토론자 3 통역
        static void C_Name(Vector3 p, float yaw, int i, float pitch = 0) => I("C_name" + i, p, yaw, () => { foreach (int s in new[] { -1, 1 }) k.At(V(0, .040f, s * .0195f), Quaternion.Euler(27, s < 0 ? 0 : 180, 0), () => { C_P("C_atlas", V(0, 0, -.0015f), Vector3.right, Vector3.up, .20f, .0846f, cName + i); k.Box("glassD", -.104f, .104f, -.044f, .044f, -.0026f, -.0024f, "000010"); k.Box("cardW", -.104f, .104f, -.044f, .044f, 0, .0002f, "000001"); }); k.Box("cardW", -.104f, .104f, 0, .002f, -.042f, .042f, "111111"); }, pitch, 0, false);

        // 극장식 접이 의자 n 개 (한 줄). 원점 = 줄 가운데 바닥, 앞 = -z. down = 내려온 자리(비트)
        static void C_Seats(Vector3 p, float yaw, int n, string m, string wd = "C_trim", int down = 0, float pit = .56f) => I($"C_seats_{n}_{m}_{wd}_{down}_{F1(pit)}", p, yaw, () =>
        {
            float L = n * pit; for (int i = 0; i <= n; i++) { float x = -L / 2 + i * pit; bool end = i == 0 || i == n; k.RBox(end ? wd : "dark", V(x, .34f, .03f), V(end ? .045f : .035f, .46f, end ? .44f : .30f), .008f); k.RBox(wd, V(x, .605f, -.01f), V(.065f, .032f, .40f), .010f); k.Box("dark", x - .035f, x + .035f, 0, .11f, -.06f, .16f, "110111"); }
            for (int i = 0; i < n; i++)
            {
                float x = -L / 2 + (i + .5f) * pit; At(V(x, .42f, .205f), 0, () => { k.RBox(m, V(0, .285f, -.015f), V(pit - .075f, .62f, .085f), .020f); k.RBox(wd, V(0, .235f, .038f), V(pit - .085f, .60f, .018f), .006f); k.Box("C_brass", -.022f, .022f, .46f, .485f, .0475f, .048f, "000001"); }, 13);
                At(V(x, .435f, .15f), 0, () => { k.RBox(m, V(0, .0f, -.215f), V(pit - .085f, .095f, .42f), .020f); k.Box(wd, -pit / 2 + .055f, pit / 2 - .055f, -.056f, -.0476f, -.40f, -.03f, "111011"); }, ((down >> i) & 1) == 1 ? 4 : 68);
            }
            k.ColB(-L / 2, L / 2, 0, .64f, -.02f, .30f); k.ColB(-L / 2, L / 2, .5f, 1.06f, .20f, .38f);
        });

        // ── 세우는 것 ──
        // 나무 살문 옷장(사람이 들어가는 크기). 원점 = 뒷면 가운데, 안 깊이 .58. Hide 는 따로
        static void C_Closet(Vector3 p, float yaw, string m = "C_trim", float w = 1.2f, float h = 2.14f, float d = .66f) => I($"C_closet_{m}_{F1(w)}_{F1(h)}", p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 }) B(m, s > 0 ? w / 2 - .03f : -w / 2, s > 0 ? w / 2 : -w / 2 + .03f, 0, h, -d + .03f, 0); B(m, -w / 2 - .03f, w / 2 + .03f, h, h + .05f, -d - .02f, 0, .01f); B(m, -w / 2 + .03f, w / 2 - .03f, 0, .06f, -d + .04f, 0); k.Box(m, -w / 2, w / 2, .06f, h, -.012f, -.010f, "000010"); k.Tube("steel", .013f, 7, 1, V(-w / 2 + .03f, h - .12f, -d * .48f), V(w / 2 - .03f, h - .12f, -d * .48f));
            foreach (int s in new[] { -1, 1 }) { float a = s < 0 ? -w / 2 + .006f : .003f, e = s < 0 ? -.003f : w / 2 - .006f; B(m, a, a + .07f, .065f, h - .006f, -d, -d + .026f); B(m, e - .07f, e, .065f, h - .006f, -d, -d + .026f); B(m, a + .07f, e - .07f, .065f, .16f, -d, -d + .026f); B(m, a + .07f, e - .07f, h - .10f, h - .006f, -d, -d + .026f); B(m, a + .07f, e - .07f, 1.02f, 1.10f, -d, -d + .026f); B(m, a + .06f, e - .06f, .15f, 1.03f, -d + .008f, -d + .020f, .002f); for (int i = 0; i < 23; i++) k.At(V((a + e) / 2, 1.125f + i * .0405f, -d + .013f), Quaternion.Euler(-38, 0, 0), () => k.Box(m, -(e - a) / 2 + .065f, (e - a) / 2 - .065f, -.0025f, .0025f, -.017f, .017f, "001111")); k.Cyl2("C_brass", V(s * .04f, 1.06f, -d), Vector3.back, .013f, .03f, 9); }
            foreach (int s in new[] { -1, 1 }) k.Col(V(s * (w / 2 - .015f), h / 2, -d / 2), V(.03f, h, d)); k.Col(V(0, h / 2, -.01f), V(w, h, .03f)); k.Col(V(0, h / 2, -d + .01f), V(w, h, .03f));
        });
        // 보면대. up = 세운 것
        static void C_Stand(Vector3 p, float yaw, int kind = 0, bool fallen = false) => I($"C_mstand_{kind}", fallen ? p + V(0, .02f, 0) : p, yaw, () =>
        {
            for (int i = 0; i < 3; i++) { float a = i * 120 * Mathf.Deg2Rad; k.Tube("dark", .008f, 5, 1, V(0, .30f, 0), V(Mathf.Sin(a) * .26f, .012f, Mathf.Cos(a) * .26f)); } k.Tube("dark", .011f, 6, 1, V(0, .20f, 0), V(0, 1.08f, 0)); k.Cyl("dark", V(0, .62f, 0), .018f, .05f, 7); At(V(0, 1.16f, -.02f), 0, () => { k.RBox("dark", Vector3.zero, V(.48f, .32f, .008f), .002f); k.Box("dark", -.24f, .24f, -.165f, -.155f, -.055f, 0, "111111"); if (kind == 1) C_P("C_atlas", V(0, .0f, -.0075f), Vector3.right, Vector3.up, .40f, .282f, cScore); }, 24);
        }, fallen ? 90 : 0, 0, false);
        // 책 한 권 (눕힌 것). p = 놓인 면
        static void C_Book(Vector3 p, float yaw, string m, float w = .13f, float d = .19f, float t = .03f) => I($"C_book_{m}_{F1(w)}_{F1(t)}", p, yaw, () => { k.RBox(m, V(0, t / 2, 0), V(w, t, d), .003f); k.Box("paper1", w / 2 - .004f, w / 2 + .0006f, .004f, t - .004f, -d / 2 + .004f, d / 2 - .004f, "010000"); k.Box("paper1", -w / 2 + .01f, w / 2 - .004f, .004f, t - .004f, -d / 2 - .0006f, d / 2 + .0006f, "000011"); }, 0, 0, false);
        // 펼친 책(성경·악보). p = 놓인 면
        static void C_Open(Vector3 p, float yaw, string m = "C_bookK", float s = 1, bool score = false, float pitch = 0) => I($"C_open_{m}_{F1(s)}_{score}", p, yaw, () => { float w = .15f * s, d = .22f * s; k.Box(m, -w - .006f, w + .006f, 0, .004f, -d / 2 - .006f, d / 2 + .006f, "111111"); foreach (int q in new[] { -1, 1 }) { var a = V(0, .012f, 0); Vector3 Pt(float u, float z) => V(q * u * w, .006f + .016f * s * Mathf.Sin(Mathf.Min(1, u * 1.25f) * 2.6f) * (1.25f - u), z * d / 2); for (int i = 0; i < 4; i++) { float u0 = i / 4f, u1 = (i + 1) / 4f; var A = Pt(u0, -1); var Bq = Pt(u0, 1); var Cq = Pt(u1, 1); var Dq = Pt(u1, -1); if (q < 0) { (A, Dq) = (Dq, A); (Bq, Cq) = (Cq, Bq); (u0, u1) = (1 - u1, 1 - u0); } else { } float U(float u) => score ? ((q < 0 ? 0 : 136) + 136 * u) / 1024f : (q < 0 ? 0 : .5f) + .5f * u; float v0 = score ? 1 - 1023f / 1024 : .502f, v1 = score ? 1 - 833f / 1024 : .998f; k.RawQuad(score ? "C_atlas" : "papers", A, Bq, Cq, Dq, P(U(u0), v0), P(U(u0), v1), P(U(u1), v1), P(U(u1), v0)); } k.Box("paper1", Mathf.Min(0, q * w), Mathf.Max(0, q * w), .004f, .007f, -d / 2, d / 2, "110011"); } }, pitch, 0, false);
        // 창 밑 나무 라디에이터 덮개 (뒷면 원점, 폭 w)
        static void C_RadCover(Vector3 p, float yaw, float w, float h = .80f, float d = .34f, string m = "C_trim") => I($"C_rad_{F1(w)}_{F1(h)}_{m}", p, yaw, () =>
        {
            B(m, -w / 2, w / 2, h - .035f, h, -d, 0, .006f); foreach (int s in new[] { -1, 1 }) k.Box(m, s > 0 ? w / 2 - .05f : -w / 2, s > 0 ? w / 2 : -w / 2 + .05f, 0, h - .035f, -d + .02f, 0, "110010"); k.Box(m, -w / 2 + .05f, w / 2 - .05f, 0, .12f, -d + .022f, -d + .03f, "001110"); k.Box(m, -w / 2 + .05f, w / 2 - .05f, h - .13f, h - .035f, -d + .022f, -d + .03f, "001010"); k.Box("gi", -w / 2 + .05f, w / 2 - .05f, .12f, h - .13f, -d + .06f, -d + .061f, "000010");
            int n = Mathf.RoundToInt((w - .1f) / .085f); for (int i = 0; i < n; i++) { float x = -w / 2 + .05f + (i + .5f) * (w - .1f) / n; k.Box(m, x - .018f, x + .018f, .12f, h - .13f, -d + .026f, -d + .045f, "110010"); } for (int i = 0; i < Mathf.RoundToInt(w / .3f); i++) { float x = -w / 2 + .15f + i * .3f; if (x + .11f < w / 2) k.Box("gi", x - .1f, x + .1f, h, h + .0006f, -d * .62f, -d * .38f, "000100"); } k.ColB(-w / 2, w / 2, 0, h, -d, 0);
        });
        // 상자 속 물건이 보이는 이삿짐: 공용 Carton(열림) 위에 얹는 덮개용 책 더미
        static void C_PackedBox(Vector3 p, float yaw, int kind) { Carton(p, yaw, .50f, .34f, .38f, true); At(p, yaw, () => { if (kind == 0) BookPile(V(-.10f, .341f, 0), 4, 3); else if (kind == 1) { C_Frame(V(0, .42f, -.04f), 0, cTree, .30f, .218f, "walnut", .03f, 4); } else Binders(V(.02f, .28f, .12f), 0, 5); }); }
        // 벽등(꺼짐). p = 벽면
        static void C_Sconce(Vector3 p, float yaw) => I("C_sconce", p, yaw, () => { k.RBox("C_brass", V(0, -.10f, -.015f), V(.10f, .22f, .03f), .008f); k.Tube("C_brass", .009f, 6, 2, V(0, -.16f, -.02f), V(0, -.20f, -.10f), V(0, -.14f, -.14f)); k.Lathe("C_brass", V(0, -.16f, -.14f), 12, P(0, 0), P(.03f, .005f), P(.05f, .04f)); k.Lathe("C_dome", V(0, -.12f, -.14f), 14, P(.05f, 0), P(.095f, .05f), P(.115f, .14f), P(.105f, .145f), P(.06f, .04f)); }, 0, 0, false);
        // 책상 등(목 굽은 것). on = 켜짐
        static void C_DeskLamp(Vector3 p, float yaw, bool on = false) => I("C_desklamp" + (on ? "on" : ""), p, yaw, () => { k.Lathe("dark", Vector3.zero, 14, P(.085f, 0), P(.09f, .012f), P(.03f, .028f), P(0, .03f)); k.Tube("C_brass", .006f, 6, 3, V(0, .02f, .03f), V(0, .22f, .075f), V(0, .37f, .02f), V(0, .36f, -.09f)); At(V(0, .36f, -.10f), 0, () => { k.Lathe("C_grn", Vector3.zero, 14, P(.085f, -.055f), P(.07f, -.01f), P(.03f, .025f), P(0, .03f)); k.Lathe(on ? "C_lampA" : "lens", V(0, -.03f, 0), 10, P(0, -.02f), P(.03f, -.008f), P(.028f, .02f)); k.Lathe("cream", Vector3.zero, 14, P(.026f, .02f), P(.066f, -.012f), P(.083f, -.054f)); }, 14); }, 0, 0, false);
        // 물컵·물병 놓은 쟁반
        static void C_Tray(Vector3 p, float yaw) => I("C_tray", p, yaw, () => { k.RBox("steel", V(0, .008f, 0), V(.36f, .014f, .26f), .005f); for (int i = 0; i < 5; i++) At(V(-.11f + i % 3 * .10f, .015f, -.05f + i / 3 * .11f), 0, () => k.Lathe("glass", Vector3.zero, 10, P(0, .002f), P(.028f, .002f), P(.034f, .10f), P(.031f, .10f), P(.026f, .008f), P(0, .008f))); }, 0, 0, false);
        // 헤드폰
        static void C_Headset(Vector3 p, float yaw) => I("C_headset", p, yaw, () => { var q = new List<Vector3>(); for (int i = 0; i <= 8; i++) { float a = i / 8f * Mathf.PI; q.Add(V(Mathf.Cos(a) * .085f, .03f, Mathf.Sin(a) * .105f)); } k.Sweep("dark", K2.Rect2(.012f, .022f, .003f, 1), q); foreach (int s in new[] { -1, 1 }) { k.Cyl2("dark", V(s * .072f, .035f, -.012f), V(s, 0, 0), .035f, .030f, 12); k.Cyl2("lBlack", V(s * .058f, .035f, -.012f), V(s, 0, 0), .032f, .016f, 12); } }, 0, 0, false);
    }
}
