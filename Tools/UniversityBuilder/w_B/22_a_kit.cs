using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 그룹 B(전기·기계·창고·비품·화장실·휴게·3D·시설·우편) 공용 부품. 이름은 모두 B_ / b_
// 약속은 공용 가구와 같다: 원점 = 바닥 뒷면 가운데, 앞 = -z. (가운데) 라고 적은 것은 가운데가 원점
namespace HanulBuild
{
    public static partial class Uni
    {
        static void Mats_B()
        {
            K2.Pic("atlas_B", "atlas_B", .4f, 0, false, C(.90f, .90f, .90f)); K2.Pic("b_atlasOn", "atlas_B", .85f, 1.0f); K2.Glass("b_pud", 10, 13, 15, .42f, .985f); K2.Glass("b_orP", 226, 104, 26, .34f, .92f); K2.Glass("b_blP", 60, 130, 190, .34f, .92f); K2.Glass("b_film", 206, 214, 220, .20f, .90f); K2.Mt("b_mir", null, 1, 128, 142, 150, .94f, .55f, 0); K2.Mt("b_frost", null, 1, 92, 104, 116, .55f, 0, 0, C(.035f, .046f, .062f));
            foreach (var (n, t, sz, r, g, b, s, m, u) in new[] {
                ("b_swgr", "paint", 1.3f, 190f, 190f, 174f, .95f, 0f, 1f), ("b_epoxy", "paint", 2.4f, 66f, 98f, 82f, 1.18f, 0f, .5f), ("b_epoxyG", "paint", 2.4f, 112f, 114f, 112f, 1.12f, 0f, .5f), ("b_coil", "plaster", 1.2f, 138f, 52f, 36f, 1.0f, 0f, .3f), ("b_mach", "paint", 1.1f, 44f, 84f, 96f, 1.05f, 0f, 1f), ("b_machG", "paint", 1.1f, 72f, 104f, 78f, 1.05f, 0f, 1f),
                ("b_copper", "brushed", .5f, 206f, 118f, 68f, 1.05f, .5f, .4f), ("b_alu", "brushed", .7f, 190f, 192f, 194f, .92f, .6f, .6f), ("b_wrap", "fleece", .6f, 206f, 200f, 184f, .35f, 0f, .8f), ("b_rust", "plaster", .6f, 104f, 62f, 38f, .45f, 0f, 1f), ("b_check", "paint", .6f, 92f, 95f, 98f, .9f, .2f, .6f),
                ("b_tM", "wtile", 1.2f, 202f, 226f, 212f, 1f, 0f, .8f), ("b_tY", "wtile", 1.2f, 240f, 226f, 196f, 1f, 0f, .8f), ("b_tB", "wtile", 1.2f, 196f, 214f, 232f, 1f, 0f, .8f), ("b_tP", "wtile", 1.2f, 236f, 210f, 202f, 1f, 0f, .8f), ("b_tD", "wtile", 1.2f, 104f, 110f, 116f, 1f, 0f, .8f),
                ("b_fD", "ftile", 1.0f, 116f, 120f, 126f, 1f, 0f, .9f), ("b_fR", "ftile", 1.0f, 222f, 178f, 150f, 1f, 0f, .9f), ("b_fB", "ftile", 1.0f, 170f, 196f, 222f, 1f, 0f, .9f), ("b_sky", "paint", 1.1f, 120f, 160f, 188f, 1f, 0f, 1f), ("b_pink", "paint", 1.1f, 206f, 120f, 130f, 1f, 0f, 1f), ("b_lime", "paint", 1.1f, 160f, 190f, 60f, 1f, 0f, 1f), ("b_vio", "paint", 1.1f, 96f, 70f, 140f, 1f, 0f, 1f), ("b_sack", "jersey", .3f, 168f, 150f, 116f, .5f, 0f, 1.2f) }) K2.Mt(n, t, sz, r, g, b, s, m, u);
        }
        // ── 작은 도형 ──
        static readonly Vector3 B_bk = Vector3.back, B_up = Vector3.up;
        // 밑면 없는 짧은 원통 (c 에서 dir 쪽으로 h)
        static void B_Disc(string m, Vector3 c, Vector3 dir, float r, float h, int seg = 10) => k.At(c, Quaternion.FromToRotation(Vector3.up, dir), () => k.LatheA(m, Vector3.zero, seg, 35, new[] { P(r, 0), P(r, h), P(0, h) }, 0, 358.9f));
        // 고리 (n 쪽을 축으로)
        static void B_Ring(string m, Vector3 c, Vector3 n, float R, float r, int seg = 14, int s2 = 5) => k.At(c, Quaternion.FromToRotation(Vector3.up, n), () => { var l = new List<Vector3>(); for (int i = 0; i < seg; i++) { float a = i * 6.28318f / seg; l.Add(V(Mathf.Cos(a) * R, 0, Mathf.Sin(a) * R)); } k.Sweep(m, K2.Circle(r, s2), l, true, 80, null, true, false); });
        // 모서리를 둥글린 길
        static Vector3[] B_Bend(float R, params Vector3[] p)
        {
            var o = new List<Vector3> { p[0] }; for (int i = 1; i + 1 < p.Length; i++) { var a = p[i - 1] - p[i]; var b = p[i + 1] - p[i]; float r = Mathf.Min(R, Mathf.Min(a.magnitude, b.magnitude) * .48f); a.Normalize(); b.Normalize(); if (Vector3.Dot(a, b) < -.999f) { o.Add(p[i]); continue; } var s = p[i] + a * r; var e = p[i] + b * r; for (int j = 0; j <= 3; j++) { float t = j / 3f; o.Add((1 - t) * (1 - t) * s + 2 * t * (1 - t) * p[i] + t * t * e); } } o.Add(p[^1]); return o.ToArray();
        }
        static void B_Pipe(string m, float r, int seg, params Vector3[] p) => k.Tube(m, r, seg, 1, B_Bend(Mathf.Max(r * 2.2f, .03f), p));
        // 플랜지: 원판 두 장과 볼트
        static void B_Flange(string m, Vector3 c, Vector3 d, float r) => I($"b_flange_{m}_{F1(r * 10)}", c, 0, () => { }, 0, 0, false);   // 자리만 (아래 B_Fl 을 쓴다)
        static void B_Fl(string m, Vector3 c, Vector3 d, float r, int bolts = 6)
        {
            d.Normalize(); foreach (int s in new[] { -1, 1 }) k.At(c + d * (s * .004f), Quaternion.FromToRotation(Vector3.up, d * s), () => { k.LatheA(m, Vector3.zero, 14, 35, new[] { P(r, 0), P(r, .022f), P(r * .5f, .022f) }, 0, 358.9f); for (int i = 0; i < bolts; i++) { float a = i * 6.28318f / bolts; k.Box("iron", Mathf.Cos(a) * r * .82f - .009f, Mathf.Cos(a) * r * .82f + .009f, .022f, .034f, Mathf.Sin(a) * r * .82f - .009f, Mathf.Sin(a) * r * .82f + .009f, "110111"); } });
        }
        // 게이트 밸브 (가운데 = 관 중심). 관은 x 방향, 손잡이는 +y
        static void B_Valve(Vector3 p, Quaternion q, float r, string body = "b_mach", string wheel = "red") => k.At(p, q, () => B_ValveIn(r, body, wheel));
        static void B_ValveIn(float r, string body, string wheel)
        {
            k.RBox(body, Vector3.zero, V(r * 3.0f, r * 2.6f, r * 2.2f), r * .4f); B_Fl(body, V(-r * 1.9f, 0, 0), Vector3.right, r * 1.75f); B_Fl(body, V(r * 1.9f, 0, 0), Vector3.right, r * 1.75f); k.Cyl(body, V(0, r * 1.2f, 0), r * .72f, r * 1.1f, 10); k.Cyl(body, V(0, r * 2.2f, 0), r * .95f, r * .28f, 10); k.Cyl("steel", V(0, r * 2.4f, 0), r * .20f, r * 1.9f, 6);
            float R = r * 1.55f, y = r * 4.1f; B_Ring(wheel, V(0, y, 0), B_up, R, r * .17f, 16, 5); for (int i = 0; i < 3; i++) { float a = i * 1.0472f; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * R; k.Bar(wheel, V(0, y, 0) - d, V(0, y, 0) + d, r * .24f, r * .16f, .0005f); }
        }
        // 압력계·온도계. p = 눈금판 뒤, 앞 -z
        static void B_Dial(Vector3 p, float yaw, string id, float r = .055f) => I($"b_dial_{id}_{F1(r * 10)}", p, yaw, () => { B_Disc("iron", V(0, 0, 0), B_bk, r, .035f, 14); B_Ring("gold", V(0, 0, -.035f), B_bk, r, .005f, 14, 4); B_Pic(id, V(0, 0, -.0362f), r * 1.40f, r * 1.40f); k.Cyl("gold", V(0, -r - .035f, .018f), .009f, .04f, 6); }, 0, 0, false);
        // 물웅덩이 (바닥에서 2.5mm)
        static void B_Puddle(Vector3 c, float rx, float rz)
        {
            float a1 = Rf(0, 6), a2 = Rf(0, 6); const int N = 26; Vector3 Q(int i) { float t = i * 6.28318f / N, q = 1 + .20f * Mathf.Sin(t * 2 + a1) + .12f * Mathf.Sin(t * 5 + a2) + .05f * Mathf.Sin(t * 8 + a1); return c + V(Mathf.Cos(t) * rx * q, .0025f, Mathf.Sin(t) * rz * q); } var o = c + V(0, .0025f, 0); for (int i = 0; i < N; i += 2) k.Quad("b_pud", o, Q(i + 2), Q(i + 1), Q(i), default, Vector3.up);
        }
        // 벽 금: 가는 검은 선들. s = 크기(m)
        static void B_Crack(Vector3 p, float yaw, float s, int i) => I($"b_crack_{i % 5}_{F1(s)}", p, yaw, () =>
        {
            void Ln(Vector3 a, float an, float L, float w, int dep) { int n = Mathf.Max(2, Mathf.RoundToInt(L / (s * .12f))); for (int j = 0; j < n; j++) { an += Rf(-.55f, .55f); var b = a + V(Mathf.Cos(an), Mathf.Sin(an), 0) * (L / n); var nn = V(-Mathf.Sin(an), Mathf.Cos(an), 0) * w; float w1 = 1 - (j + 1) / (float)(n + 1); k.Quad("gi", a - nn, a + nn, b + nn * w1, b - nn * w1); a = b; w *= w1 * .35f + .65f; if (dep > 0 && Ch(.42f)) Ln(a, an + (Ch(.5f) ? 1 : -1) * Rf(.5f, 1.1f), L * .38f, w * .7f, dep - 1); } }
            k.At(V(0, 0, -.0012f), Quaternion.identity, () => { for (int j = 0; j < 2 + i % 2; j++) Ln(Vector3.zero, j * 2.6f + Rf(-.5f, .5f), s * Rf(.6f, 1.0f), .0017f, 2); });
        }, 0, 0, false);
        // 떨어진 타일 자리와 바닥의 조각. p = 벽면 위 가운데. 타일 20x30cm
        static void B_TileGone(Vector3 p, float yaw, int i, bool shards = true) => At(p, yaw, () =>
        {
            I($"b_tilegone_{i % 4}", Vector3.zero, 0, () => { int[][] f = { new[] { 1, 1, 0, 1, 1, 1 }, new[] { 0, 1, 1, 1, 0, 0 }, new[] { 1, 0, 0, 1, 1, 0 }, new[] { 1, 1, 1, 0, 1, 0 } }; for (int a = 0; a < 3; a++) for (int b = 0; b < 2; b++) { if (f[i % 4][a + b * 3] == 0) continue; float x = (a - 1.5f) * .2f, y = (b - 1) * .3f; k.Box("concD", x + .004f, x + .196f, y + .004f, y + .296f, -.0012f, 0, "000010"); for (int j = 0; j < 3; j++) k.Box("conc", x + .02f + j * .06f, x + .05f + j * .06f, y + .03f, y + .26f, -.0022f, 0, "110010"); } }, 0, 0, false);
            if (shards && p.y < 1.8f) for (int j = 0; j < 6; j++) At(V(Rf(-.32f, .32f), -p.y + .006f, Rf(-.42f, -.06f)), Rf(0, 360), () => I("b_shard_" + j % 3, Vector3.zero, 0, () => k.RBox("porc", Vector3.zero, V(.06f + .03f * (j % 3), .008f, .05f + .025f * (j % 2)), .001f), 0, 0, false));
        });
        // 천장에 매단 형광등 (p = 천장면)
        static void B_HangFl(Vector3 p, float yaw, float drop, bool lit = false) => I($"b_hangfl_{F1(drop)}_{lit}", p, yaw, () => { Fluor(V(0, -drop, 0), lit); foreach (int s in new[] { -1, 1 }) k.Box("dgrey", -.004f, .004f, -drop, 0, s * .45f - .004f, s * .45f + .004f, "110011"); }, 0, 0, false);
        // 비상조명등: 벽에 다는 배터리 상자와 전구 둘. on 이면 희미하게 켜져 있다
        static void B_Emerg(Vector3 p, float yaw, bool on, float li = .5f, float rg = 5.5f) { I($"b_emerg_{on}", p, yaw, () => { B("ivory", -.16f, .16f, -.08f, .08f, -.085f, 0, .010f); k.Box("dgrey", -.06f, .06f, -.05f, -.01f, -.0856f, -.085f, "000010"); k.Box(on ? "ledG" : "off", .09f, .105f, -.04f, -.025f, -.0858f, -.085f, "000010"); foreach (int s in new[] { -1, 1 }) At(V(s * .10f, .115f, -.05f), s * -22, () => { B_Disc("ivory", V(0, 0, .02f), B_bk, .045f, .055f, 12); B_Disc(on ? "lampOn" : "lens", V(0, 0, -.035f), B_bk, .037f, .002f, 12); k.Bar("dgrey", V(0, -.05f, 0), V(0, -.02f, 0), .02f, .02f, .002f); }, -24); }, 0, 0, false); if (on) At(p, yaw, () => Lit(V(0, .02f, -.35f), C(1f, .86f, .62f), li, rg)); }

        // ── 선반과 그 위의 것 ──
        // 앵글 선반(빈 것). 윗면 높이 = B_RY(i, h, n)
        static float B_RY(int i, float h, int n) => .12f + i * (h - .14f) / (n - 1);
        static void B_Rack(Vector3 p, float yaw, float w, float h, float d, int n, string m = "lgrey", string deck = null) => I($"b_rack_{F1(w)}_{F1(h)}_{F1(d)}_{n}_{m}_{deck}", p, yaw, () =>
        {
            foreach (int a in new[] { -1, 1 }) foreach (float z in new[] { 0f, -d }) { float x = a * w / 2, zz = z == 0 ? -1 : 1; k.Box(m, Mathf.Min(x, x - a * .038f), Mathf.Max(x, x - a * .038f), 0, h, Mathf.Min(z, z + zz * .003f), Mathf.Max(z, z + zz * .003f), "110111"); k.Box(m, Mathf.Min(x, x - a * .003f), Mathf.Max(x, x - a * .003f), 0, h, Mathf.Min(z, z + zz * .038f), Mathf.Max(z, z + zz * .038f), "110111"); for (int q = 0; q < 2; q++) k.Box("gi", x - a * .019f - .004f, x - a * .019f + .004f, h * (.3f + q * .4f) - .010f, h * (.3f + q * .4f) + .010f, z == 0 ? -.0001f : -d - .0006f, z == 0 ? 0 : -d - .0004f, z == 0 ? "000000" : "000010"); }
            for (int i = 0; i < n; i++) { float y = B_RY(i, h, n); if (deck != null) { B(deck, -w / 2 + .006f, w / 2 - .006f, y - .014f, y, -d + .006f, -.006f, .002f); B(m, -w / 2 + .004f, w / 2 - .004f, y - .050f, y - .0145f, -d + .002f, -d + .022f, .002f); B(m, -w / 2 + .004f, w / 2 - .004f, y - .050f, y - .0145f, -.022f, -.002f, .002f); } else B(m, -w / 2 + .004f, w / 2 - .004f, y - .035f, y, -d + .004f, -.004f, .003f); }
            foreach (int a in new[] { -1, 1 }) { k.Bar(m, V(a * (w / 2 - .003f), .18f, -d + .03f), V(a * (w / 2 - .003f), h - .18f, -.03f), .003f, .018f, .0005f); } k.Col(V(0, h / 2, -d / 2), V(w, h, d));
        });
        // 이름표 붙은 상자 (가운데, 바닥). 이름표는 -z 면. lab < 0 이면 없음
        static void B_LBox(Vector3 p, float yaw, float w, float h, float d, int lab = -1, bool open = false, string m = "card") => I($"b_lbox_{F1(w)}_{F1(h)}_{F1(d)}_{lab}_{open}_{m}", p, yaw, () =>
        {
            if (!open) { B(m, -w / 2, w / 2, 0, h, -d / 2, d / 2, .004f); k.Box("cream", -.024f, .024f, h + .0004f, h + .0006f, -d / 2 + .003f, d / 2 - .003f, "000100"); k.Box("cream", -.024f, .024f, h - .07f, h - .002f, -d / 2 - .0006f, -d / 2 - .0004f, "000010"); }
            else { float t = .005f; k.Box(m, -w / 2, w / 2, 0, h, -d / 2, d / 2, "110011"); k.Box(m, -w / 2 + t, w / 2 - t, h * .35f, h * .35f + .001f, -d / 2 + t, d / 2 - t, "000100"); foreach (int s in new[] { -1, 1 }) { QN(m, V(s * (w / 2 - t), h * .35f, s * (d / 2 - t)), V(0, 0, -s), B_up, d - 2 * t, h * .65f); QN(m, V(-s * (w / 2 - t), h * .35f, s * (d / 2 - t)), V(s, 0, 0), B_up, w - 2 * t, h * .65f); At(V(0, h, s * d / 2), 0, () => k.Box(m, -w / 2 + .004f, w / 2 - .004f, -.002f, .002f, Mathf.Min(0, s * d * .46f), Mathf.Max(0, s * d * .46f), "111111"), s * 38); At(V(s * w / 2, h, 0), 0, () => k.Box(m, Mathf.Min(0, s * d * .40f), Mathf.Max(0, s * d * .40f), -.002f, .002f, -d / 2 + .004f, d / 2 - .004f, "111111"), 0, -s * 52); } }
            if (lab >= 0) { float lw = Mathf.Min(w * .72f, .22f); B_Pic("lb" + lab % 8, V(0, h * .48f, -d / 2 - .0012f), lw, lw * .4375f); } k.ColB(-w / 2, w / 2, 0, h, -d / 2, d / 2);
        });
        // 쌓는 플라스틱 상자 (가운데)
        static void B_Crate(Vector3 p, float yaw, string m = "blue", float w = .52f, float h = .30f, float d = .36f) => I($"b_crate_{m}_{F1(w)}_{F1(h)}", p, yaw, () => { float t = .012f; k.Box(m, -w / 2, w / 2, .004f, .012f, -d / 2, d / 2, "001100"); foreach (int s in new[] { -1, 1 }) { k.Box(m, s > 0 ? w / 2 - t : -w / 2, s > 0 ? w / 2 : -w / 2 + t, 0, h, -d / 2, d / 2); k.Box(m, -w / 2 + t, w / 2 - t, 0, h, s > 0 ? d / 2 - t : -d / 2, s > 0 ? d / 2 : -d / 2 + t); B(m, -w / 2 - .008f, w / 2 + .008f, h - .03f, h + .004f, s * d / 2 - .010f, s * d / 2 + .010f, .003f); B(m, s * w / 2 - .010f, s * w / 2 + .010f, h - .03f, h + .004f, -d / 2, d / 2, .003f); k.Box("gi", -.055f, .055f, h * .62f, h * .62f + .028f, s * (d / 2 + .0006f) - .0002f, s * (d / 2 + .0006f) + .0002f, s > 0 ? "000001" : "000010"); for (int i = 0; i < 4; i++) k.Box(m, -w * .36f + i * w * .24f - .005f, -w * .36f + i * w * .24f + .005f, .01f, h * .55f, s > 0 ? d / 2 : -d / 2 - .007f, s > 0 ? d / 2 + .007f : -d / 2, s > 0 ? "110101" : "110110"); } k.ColB(-w / 2, w / 2, 0, h, -d / 2, d / 2); });
        // 공구통 (가운데)
        static void B_ToolBox(Vector3 p, float yaw, string m = "red") => I("b_toolbox_" + m, p, yaw, () => { B(m, -.22f, .22f, 0, .14f, -.10f, .10f, .006f); At(V(0, .14f, 0), 0, () => { k.RBox(m, V(0, .022f, 0), V(.44f, .044f, .20f), .014f); }); foreach (int s in new[] { -1, 1 }) { B("steel", s * .13f - .018f, s * .13f + .018f, .115f, .165f, -.107f, -.099f, .002f); k.Bar("dark", V(s * .09f, .18f, 0), V(s * .07f, .225f, 0), .016f, .016f, .003f); } k.Bar("dark", V(-.075f, .228f, 0), V(.075f, .228f, 0), .024f, .018f, .006f); k.Box("white", -.06f, .06f, .05f, .08f, -.1006f, -.1004f, "000010"); }, 0, 0, false);
        // 감아 놓은 전선·호스 (가운데, 눕힘)
        static void B_Coil(Vector3 p, string m = "rubber", float R = .17f, int n = 3, float r = .011f, float pitch = 0) => I($"b_coil_{m}_{F1(R)}_{n}_{F1(r * 10)}", p, Rf(0, 360), () => { for (int i = 0; i < n; i++) { B_Ring(m, V(.006f * (i % 2), r + i * r * 1.75f, .005f * (i % 3)), B_up, R + (i % 2) * r * .8f, r, 16, 5); B_Ring(m, V(-.005f * (i % 2), r + i * r * 1.75f, 0), B_up, R - r * 2.1f, r, 14, 5); } B("cream", R - r * 3.6f, R + r * 2.2f, -.0f, n * r * 1.9f + r, -.012f, .012f, .002f); k.Tube(m, r, 5, 2, V(0, r, -R), V(.12f, r, -R - .03f), V(.22f, r, -R + .04f)); }, pitch, 0, false);
        // 동그란 페인트통 / 네모난 말통
        static void B_Can(Vector3 p, string m = "white", string lid = "steel", float s = 1) => k.Inst($"b_can_{m}_{lid}", p, Rf(0, 360), () => { k.Lathe("steel", Vector3.zero, 14, P(0, 0), P(.084f, 0), P(.086f, .008f), P(.084f, .016f), P(.084f, .176f), P(.087f, .184f), P(.084f, .192f)); B_Disc(lid, V(0, .186f, 0), B_up, .078f, .001f, 14); k.LatheA(m, Vector3.zero, 14, 35, new[] { P(.0846f, .03f), P(.0846f, .165f) }, 0, 358.9f); k.Tube("iron", .0022f, 4, 2, V(-.087f, .15f, 0), V(-.07f, .10f, -.066f), V(0, .075f, -.096f), V(.07f, .10f, -.066f), V(.087f, .15f, 0)); }, 0, 0, s, false);
        static void B_Tin18(Vector3 p, float yaw, string m = "white", int lab = -1) => I($"b_tin18_{m}_{lab}", p, yaw, () => { B("steel", -.12f, .12f, 0, .35f, -.12f, .12f, .006f); k.Box(m, -.1205f, .1205f, .04f, .31f, -.1205f, .1205f, "110011"); B_Disc("red", V(.06f, .35f, -.06f), B_up, .028f, .014f, 10); k.Bar("iron", V(-.05f, .362f, .03f), V(.07f, .362f, .03f), .012f, .004f, .0005f); if (lab >= 0) B_Pic("lb" + lab, V(0, .18f, -.1212f), .20f, .0875f); k.ColB(-.12f, .12f, 0, .35f, -.12f, .12f); });
        // 형광등 상자(긴 상자, 앞쪽 끝이 열려 관이 보인다). 가운데, 길이는 x
        static void B_TubeBox(Vector3 p, float yaw, bool lab = true) => I($"b_tubebox_{lab}", p, yaw, () => { float L = .62f, a = .105f; k.Box("card", -L, L, 0, .2f, -a, a, "101111"); k.Box("gi", L - .02f, L - .0195f, .004f, .196f, -a + .004f, a - .004f, "010000"); k.Box("card", L, L + .001f, 0, .2f, -a, a, "000000"); for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { if (i == 3 && j > 1) continue; B_Disc("steel", V(L - .02f, .030f + i * .046f, -.072f + j * .048f), Vector3.right, .0155f, .022f, 7); } if (lab) B_Pic("lb0", V(-.1f, .10f, -a - .0012f), .26f, .114f); k.ColB(-L, L, 0, .2f, -a, a); });
        // 맨 형광등 관 (가운데, 길이 x)
        static void B_TubeL(Vector3 p, float yaw, float pitch = 0, float roll = 0) => I("b_tubeL", p, yaw, () => { k.Tube("lens", .0155f, 7, 1, V(-.585f, 0, 0), V(.585f, 0, 0)); foreach (int s in new[] { -1, 1 }) B_Disc("steel", V(s * .57f, 0, 0), V(s, 0, 0), .0162f, .028f, 7); }, pitch, roll, false);
        // 안전모 (가운데)
        static void B_Helmet(Vector3 p, float yaw, string m = "yellow", float pitch = 0) => I("b_helmet_" + m, p, yaw, () => { k.Lathe(m, Vector3.zero, 14, P(.145f, 0), P(.148f, .006f), P(.128f, .012f), P(.126f, .05f), P(.108f, .10f), P(.07f, .135f), P(0, .148f)); k.RBox(m, V(0, .006f, -.135f), V(.20f, .010f, .09f), .004f); k.Bar(m, V(0, .07f, -.118f), V(0, .146f, .0f), .03f, .012f, .004f); k.Bar(m, V(0, .146f, .0f), V(0, .07f, .118f), .03f, .012f, .004f); k.Lathe("dark", V(0, .004f, 0), 12, P(.0f, .03f), P(.12f, .001f)); }, pitch, 0, false);
        // 클립보드 (가운데, 벽면 위 또는 pitch 90 으로 눕힘)
        static void B_Clip(Vector3 p, float yaw, string id, float pitch = 0, float roll = 0) => I("b_clip_" + id, p, yaw, () => { B("walnut", -.115f, .115f, -.16f, .16f, -.006f, 0, .002f); B_Pic(id, V(0, -.01f, -.0072f), .20f, .267f); B("steel", -.05f, .05f, .13f, .165f, -.016f, -.005f, .003f); }, pitch, roll, false);
        // 손수레 (L자, 바퀴 둘). 앞(-z) 이 발판
        static void B_HandTruck(Vector3 p, float yaw, float lean = 0) => I("b_handtruck", p, yaw, () => { foreach (int s in new[] { -1, 1 }) { k.Tube("blue", .014f, 7, 2, V(s * .17f, .06f, 0), V(s * .17f, .95f, .02f), V(s * .17f, 1.12f, .08f), V(s * .15f, 1.18f, .16f)); k.Cyl2("rubber", V(s * .20f, .125f, .08f), V(s, 0, 0), .125f, .05f, 14); B_Disc("lgrey", V(s * .25f, .125f, .08f), V(s, 0, 0), .06f, .004f, 10); } foreach (float y in new[] { .16f, .42f, .68f, .94f }) k.Bar("blue", V(-.17f, y, .005f), V(.17f, y, .005f), .03f, .010f, .002f); k.Bar("steel", V(-.2f, .125f, .08f), V(.2f, .125f, .08f), .014f, .014f, .002f); B("steel", -.21f, .21f, .015f, .025f, -.24f, .01f, .002f); k.Bar("dark", V(-.15f, 1.18f, .16f), V(.15f, 1.18f, .16f), .03f, .03f, .010f); k.ColB(-.22f, .22f, 0, 1.15f, -.05f, .16f); }, lean);
        // 평판 수레 (가운데, 손잡이는 +x 끝)
        static void B_Cart4(Vector3 p, float yaw, string m = "b_mach") => I("b_cart4_" + m, p, yaw, () => { B(m, -.45f, .45f, .16f, .20f, -.30f, .30f, .012f); k.Box("mat", -.42f, .42f, .2f, .203f, -.27f, .27f, "000100"); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { B("steel", a * .36f - .02f, a * .36f + .02f, .09f, .16f, b * .22f - .03f, b * .22f + .03f, .003f); k.Cyl2("rubber", V(a * .36f, .055f, b * .22f - .016f), Vector3.forward, .055f, .032f, 10); } k.Tube("steel", .014f, 7, 2, V(.42f, .18f, -.22f), V(.46f, .55f, -.22f), V(.50f, .92f, -.19f), V(.50f, .95f, 0), V(.50f, .92f, .19f), V(.46f, .55f, .22f), V(.42f, .18f, .22f)); k.ColB(-.45f, .45f, 0, .21f, -.3f, .3f); k.ColB(.40f, .52f, 0, .95f, -.23f, .23f); });
        // 나무 팔레트 (가운데)
        static void B_Pallet(Vector3 p, float yaw) => I("b_pallet", p, yaw, () => { foreach (float z in new[] { -.45f, 0f, .45f }) k.Box("ply", -.55f, .55f, .022f, .10f, z - .04f, z + .04f, "110011"); for (int i = 0; i < 7; i++) B("ply", -.55f + i * .163f, -.55f + i * .163f + .12f, .10f, .122f, -.5f, .5f, .002f); for (int i = 0; i < 3; i++) B("ply", -.55f + i * .49f, -.55f + i * .49f + .12f, 0, .022f, -.5f, .5f, .002f); k.ColB(-.55f, .55f, 0, .122f, -.5f, .5f); });
        // 작업대: 두꺼운 상판, 쇠다리, 아래 선반
        static void B_Bench(Vector3 p, float yaw, float w = 1.8f, float d = .65f, float h = .80f, string top = "maple") => I($"b_bench_{F1(w)}_{F1(d)}_{top}", p, yaw, () => { B(top, -w / 2, w / 2, h - .045f, h, -d, 0, .006f); foreach (int s in new[] { -1, 1 }) { foreach (float z in new[] { -.06f, -d + .06f }) B("b_mach", s * (w / 2 - .06f) - .025f, s * (w / 2 - .06f) + .025f, 0, h - .045f, z - .025f, z + .025f, .004f); foreach (float y in new[] { .16f, h - .09f }) B("b_mach", s * (w / 2 - .06f) - .02f, s * (w / 2 - .06f) + .02f, y - .025f, y + .025f, -d + .08f, -.08f, .003f); } B("b_mach", -w / 2 + .08f, w / 2 - .08f, h - .115f, h - .045f, -d + .045f, -d + .07f, .003f); B("b_mach", -w / 2 + .08f, w / 2 - .08f, h - .115f, h - .045f, -.07f, -.045f, .003f); B("ply", -w / 2 + .04f, w / 2 - .04f, .185f, .203f, -d + .05f, -.05f, .003f); k.ColB(-w / 2, w / 2, 0, h, -d, 0); });
        // 바이스 (가운데, 상판 위)
        static void B_Vise(Vector3 p, float yaw) => I("b_vise", p, yaw, () => { k.Cyl("b_mach", Vector3.zero, .065f, .025f, 12); B("b_mach", -.045f, .045f, .02f, .10f, -.04f, .09f, .010f); B("b_mach", -.06f, .06f, .085f, .15f, .02f, .06f, .006f); B("b_mach", -.06f, .06f, .085f, .15f, -.085f, -.045f, .006f); foreach (float z in new[] { .019f, -.044f }) k.Box("steel", -.058f, .058f, .108f, .148f, z - .003f, z + .003f, "110111"); B("b_mach", -.025f, .025f, .05f, .09f, -.16f, -.03f, .005f); k.Cyl2("steel", V(0, .07f, -.15f), B_bk, .012f, .07f, 7); k.Bar("steel", V(-.08f, .07f, -.205f), V(.08f, .07f, -.205f), .010f, .010f, .001f); }, 0, 0, false);
        // ── 손 연장 ── 벽걸이판에 걸거나 눕혀 놓는다. 원점 = 걸리는 위 끝, 아래로 매달림, 앞 -z
        static void B_Tool(Vector3 p, float yaw, int t, float pitch = 0, float roll = 0) => I("b_tool_" + t % 10, p, yaw, () =>
        {
            switch (t % 10)
            {
                case 0: k.Bar("orwood", V(0, -.03f, -.014f), V(0, -.30f, -.014f), .026f, .020f, .006f); B("iron", -.055f, .055f, -.035f, 0, -.03f, .002f, .006f); k.Box("iron", -.085f, -.055f, -.027f, -.012f, -.022f, -.006f); break;                        // 망치
                case 1: foreach (int s in new[] { -1, 1 }) { k.Bar(s > 0 ? "red" : "red", V(s * .010f, -.09f, -.010f), V(s * .03f, -.20f, -.010f), .014f, .012f, .004f); k.Bar("iron", V(s * .004f, -.09f, -.010f), V(s * .008f, 0, -.010f), .012f, .012f, .002f); } k.Cyl2("iron", V(0, -.085f, -.004f), B_bk, .013f, .014f, 8); break;       // 펜치
                case 2: B("chrome", -.009f, .009f, -.22f, -.03f, -.010f, -.003f, .002f); k.RBox("chrome", V(-.012f, -.012f, -.0065f), V(.013f, .035f, .010f), .002f); k.RBox("chrome", V(.012f, -.012f, -.0065f), V(.013f, .035f, .010f), .002f); B_Ring("chrome", V(0, -.228f, -.0065f), B_bk, .011f, .005f, 9, 4); break;       // 스패너
                case 3: k.Bar("yellow", V(0, 0, -.014f), V(0, -.10f, -.014f), .026f, .026f, .008f); k.Bar("chrome", V(0, -.10f, -.014f), V(0, -.22f, -.014f), .007f, .007f, .001f); break;                       // 드라이버
                case 4: k.Quad("steel", V(-.05f, -.45f, -.006f), V(-.07f, -.09f, -.006f), V(.02f, -.09f, -.006f), V(-.02f, -.45f, -.006f)); k.Quad("steel", V(-.02f, -.45f, -.004f), V(.02f, -.09f, -.004f), V(-.07f, -.09f, -.004f), V(-.05f, -.45f, -.004f)); B("orwood", -.08f, .03f, -.10f, 0, -.016f, .004f, .008f); break;      // 톱
                case 5: B("orange", -.04f, .04f, -.08f, 0, -.045f, -.005f, .012f); k.Box("yellow", .035f, .06f, -.078f, -.072f, -.033f, -.017f); break;                          // 줄자
                case 6: B("red", -.013f, .013f, -.34f, -.10f, -.02f, -.004f, .004f); B("iron", -.03f, .02f, -.10f, -.055f, -.022f, -.002f, .003f); B("iron", -.03f, .035f, -.045f, 0, -.022f, -.002f, .003f); k.Box("iron", -.012f, .004f, -.06f, -.04f, -.017f, -.007f, "110011"); break;      // 파이프 렌치
                case 7: B("b_lime", -.30f, .30f, -.055f, 0, -.026f, -.004f, .004f); foreach (float x in new[] { -.2f, 0f, .2f }) k.Box("glassD", x - .03f, x + .03f, -.042f, -.014f, -.0266f, -.0262f, "000010"); break;         // 수평기
                case 8: B("b_mach", -.03f, .03f, -.07f, .0f, -.19f, .03f, .012f); B("rubber", -.022f, .022f, -.19f, -.06f, -.03f, .02f, .010f); B("dark", -.032f, .032f, -.25f, -.19f, -.06f, .045f, .008f); k.Cyl2("steel", V(0, -.035f, -.19f), B_bk, .015f, .03f, 8); k.Cyl2("iron", V(0, -.035f, -.22f), B_bk, .004f, .08f, 5); break;      // 전동 드릴
                default: B_Ring("yellow", V(0, -.10f, -.02f), B_bk, .085f, .010f, 14, 5); B_Ring("yellow", V(0, -.10f, -.038f), B_bk, .080f, .010f, 14, 5); B("dark", -.02f, .02f, -.215f, -.175f, -.05f, -.008f, .004f); break;       // 감은 전선
            }
        }, pitch, roll, false);
        // 공구 벽걸이판 (가운데, 벽면)
        static void B_Peg(Vector3 p, float yaw, float w = 1.6f, float h = .9f, int kind = 0) => At(p, yaw, () =>
        {
            I($"b_peg_{F1(w)}_{F1(h)}", Vector3.zero, 0, () => { k.Box("perf", -w / 2, w / 2, -h / 2, h / 2, -.02f, 0, "110110"); foreach (int s in new[] { -1, 1 }) { B("lgrey", s * w / 2 - .014f, s * w / 2 + .014f, -h / 2 - .014f, h / 2 + .014f, -.03f, 0, .003f); B("lgrey", -w / 2, w / 2, s * h / 2 - .014f, s * h / 2 + .014f, -.03f, 0, .003f); } }, 0, 0, false);
            (int t, float x, float y)[] a = kind == 0 ? new[] { (0, -.70f, .36f), (0, -.54f, .36f), (6, -.40f, .38f), (2, -.28f, .34f), (2, -.22f, .34f), (2, -.16f, .34f), (2, -.10f, .34f), (1, .02f, .34f), (1, .13f, .34f), (3, .26f, .34f), (3, .32f, .34f), (3, .38f, .34f), (4, .60f, .38f), (7, -.40f, -.10f), (5, .0f, -.05f), (9, .18f, -.02f), (8, .42f, -.14f), (9, .64f, -.18f) } : new[] { (2, -.60f, .34f), (2, -.50f, .34f), (6, -.32f, .36f), (0, -.1f, .36f), (9, .12f, .34f), (3, .34f, .34f), (1, .48f, .34f), (4, -.56f, -.0f), (7, .2f, -.12f) };
            foreach (var (t, x, y) in a) if (Mathf.Abs(x) < w / 2 - .06f && (t == 4 || Ch(.86f))) { B_Tool(V(x, y * h / .9f, -.024f), 0, t, 0, Rf(-3, 3)); }
        });
        // 자판기(꺼짐). col = 몸통 색, kind 0 = 캔·병, 1 = 커피. 뒷면 가운데 원점
        static void B_Vend(Vector3 p, float yaw, string col = "blue", int kind = 0, bool note = false) => I($"b_vend_{col}_{kind}_{note}", p, yaw, () =>
        {
            float d = .74f; B("dark", -.46f, .46f, 0, .06f, -d + .05f, -.03f, .004f); B(col, -.50f, .50f, .06f, 1.83f, -d, 0, .014f); B_Pic(kind == 0 ? "vtop" : "vtop2", V(0, 1.74f, -d - .0015f), .94f, .15f);
            if (kind == 0)
            {
                B("dark", -.46f, .24f, .72f, 1.64f, -d - .010f, -d + .001f, .004f); for (int r = 0; r < 4; r++) { float y = .755f + r * .222f; k.Img("atlas_B", V(-.11f, y + .088f, -d - .0112f), Vector3.right, Vector3.up, .60f, .176f, B_Cell["cans"].u0 + (r % 2) * .02f, B_Cell["cans"].v0, B_Cell["cans"].u1, B_Cell["cans"].v1); B("steel", -.44f, .22f, y - .014f, y - .002f, -d - .034f, -d - .010f, .002f); for (int i = 0; i < 8; i++) k.Box("cream", -.392f + i * .0755f, -.355f + i * .0755f, y - .016f, y - .002f, -d - .0346f, -d - .034f, "000010"); }
                foreach (float x in new[] { -.45f, .23f }) B("chrome", x - .011f, x + .011f, .71f, 1.65f, -d - .045f, -d, .003f); foreach (float y in new[] { .715f, 1.645f }) B("chrome", -.461f, .241f, y - .011f, y + .011f, -d - .045f, -d, .003f); k.Box("glass", -.44f, .22f, .725f, 1.635f, -d - .0405f, -d - .040f, "000010");
                B("dgrey", .27f, .47f, .78f, 1.62f, -d - .014f, -d + .002f, .005f); k.Box("off", .31f, .43f, 1.52f, 1.56f, -d - .0146f, -d - .0143f, "000010"); B_Pic("keypad", V(.37f, 1.37f, -d - .0148f), .13f, .145f); k.Box("gi", .32f, .42f, 1.20f, 1.215f, -d - .0146f, -d - .0143f, "000010"); B("chrome", .345f, .395f, 1.06f, 1.11f, -d - .024f, -d - .012f, .003f); B("chrome", .32f, .42f, .85f, .93f, -d - .020f, -d - .012f, .003f); k.Box("gi", .33f, .41f, .86f, .91f, -d - .0206f, -d - .0203f, "000010");
            }
            else
            {
                B("ivory", -.44f, .44f, .86f, 1.62f, -d - .012f, -d + .002f, .006f); for (int i = 0; i < 8; i++) { float x = -.33f + (i % 4) * .22f, y = 1.40f - (i / 4) * .26f; B(i % 3 == 0 ? "maroon" : i % 3 == 1 ? "walnut" : "cream", x - .085f, x + .085f, y - .06f, y + .10f, -d - .018f, -d - .010f, .003f); k.Lathe("white", V(x, y - .03f, -d - .020f), 8, P(.018f, 0), P(.026f, .06f), P(0, .06f)); B("lgrey", x - .05f, x + .05f, y - .095f, y - .07f, -d - .020f, -d - .010f, .003f); } k.Box("off", -.06f, .06f, 1.00f, 1.04f, -d - .0126f, -d - .0123f, "000010"); k.Box("gi", .25f, .35f, .98f, .995f, -d - .0126f, -d - .0123f, "000010"); B("chrome", .27f, .33f, .90f, .95f, -d - .022f, -d - .010f, .003f); k.Box("gi", -.15f, .15f, .50f, .78f, -d - .0006f, -d - .0003f, "000010"); B("steel", -.16f, .16f, .49f, .505f, -d - .03f, -d + .01f, .002f); k.Cyl("paper1", V(0, .505f, -d - .006f), .026f, .075f, 8);
            }
            if (kind == 0) { B("dark", -.40f, .26f, .22f, .46f, -d - .006f, -d + .002f, .006f); B("dgrey", -.37f, .23f, .25f, .42f, -d - .014f, -d - .004f, .005f); } B("dgrey", -.46f, .46f, .085f, .16f, -d - .004f, -d + .002f, .002f); if (note) At(V(-.12f, 1.22f, -d - .0475f), 0, () => B_Pic("broken", Vector3.zero, .30f, .18f), 0, 3); k.Col(V(0, .92f, -d / 2), V(1.0f, 1.84f, d + .04f));
        });
    }
}
