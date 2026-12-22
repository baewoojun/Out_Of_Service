using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 자료실 804·904, 문서고 1104. 바퀴 손잡이로 미는 이동식 서가(모빌랙)와 문서 상자
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_archive(Room r) => r.num == "904" ? new() { wall = "wallP", lo = "dadoC", dado = .95f, rail = "walnut", floor = "woodfl", win = NightOf(r), winB = false } : r.num == "1104" ? new() { wall = "wallP", lo = "dadoP", dado = 1.2f, floor = "vinylG", win = NightOf(r), winB = false } : new() { wall = "wallP", lo = "dadoB", dado = 1.0f, rail = "lgrey", floor = "vinylB", win = NightOf(r), winB = false };
        static void Mats_G_arc() { K2.Mt("g_sheetc", "jersey", .6f, 196, 192, 180, .4f, 0, .8f).SetFloat("_Cull", 0); K2.Mt("g_blackc", "fleece", .5f, 26, 26, 30, .3f, 0, .8f).SetFloat("_Cull", 0); K2.Mt("g_bp", "fleece", .9f, 40, 74, 132, .4f, 0, .3f); K2.Mt("g_shred", "fleece", .12f, 214, 212, 204, .3f, 0, 1.6f); K2.Mt("g_bag", null, 1, 206, 214, 218, .72f); }
        const float g_BW = 1.15f; static readonly float[] g_RY = { .16f, .555f, .95f, 1.345f, 1.74f };
        // ── 모빌랙 ── 가운데. 길이 x (n 칸), +x 끝에 바퀴 손잡이. dbl = 양면(깊이 .80), 아니면 한 면(.42, 앞 -z)
        static void G_RackFr(Vector3 p, float yaw, int n, bool dbl, string m, string pan) => I($"g_rackfr_{n}_{dbl}_{m}_{pan}", p, yaw, () =>
        {
            float L = n * g_BW, D = dbl ? .80f : .42f, h = D / 2, H = 2.13f; B("dgrey", -L / 2 - .02f, L / 2 + .02f, .028f, .125f, -h + .015f, h - .015f, .004f); foreach (int s in new[] { -1, 1 }) k.Box("rubber", -L / 2, L / 2, .05f, .10f, s * h - (s > 0 ? .016f : .004f), s * h + (s > 0 ? .004f : .016f), s > 0 ? "001101" : "001110");
            if (dbl) k.Box(m, -L / 2, L / 2, .125f, H, -.004f, .004f, "000011"); else k.Box(m, -L / 2, L / 2, .125f, H, h - .008f, h, "000011");
            for (int i = 1; i < n; i++) { float x = -L / 2 + i * g_BW; k.Box(m, x - .011f, x + .011f, .125f, H, -h + .012f, dbl ? h - .012f : h - .01f, dbl ? "110011" : "110010"); for (int q = 0; q < 9; q++) k.Box("gi", x - .004f, x + .004f, .28f + q * .21f, .30f + q * .21f, -h + .0115f, -h + .0116f, "000010"); }
            foreach (float y in g_RY) k.Box(m, -L / 2, L / 2, y - .03f, y, -h + .006f, h - (dbl ? .006f : .008f), dbl ? "001111" : "001110"); k.Box(m, -L / 2, L / 2, H - .04f, H, -h + .006f, h - .006f, "001111");
            foreach (int s in new[] { -1, 1 }) { float x = s * (L / 2 + .012f); B(pan, x - .014f, x + .014f, .03f, H + .03f, -h - .006f, h + .006f, .004f); } float e = L / 2 + .026f;
            // 손잡이 쪽 판의 장식 띠와 바퀴
            foreach (float y in new[] { .34f, 1.50f }) k.Box("steel", e, e + .004f, y, y + .012f, -h + .03f, h - .03f, "011111"); At(V(e, 1.02f, 0), 270, () =>
            {
                k.Cyl2("dgrey", V(0, 0, .002f), Vector3.back, .062f, .03f, 16); k.Cyl2("chrome", V(0, 0, -.028f), Vector3.back, .026f, .052f, 12); float R = dbl ? .175f : .145f; var c = new Vector3[21]; for (int i = 0; i < 21; i++) { float a = i * Mathf.PI / 10; c[i] = V(Mathf.Cos(a) * R, Mathf.Sin(a) * R, -.066f); } k.Tube("dark", .0115f, 6, 1, c); for (int i = 0; i < 3; i++) { float a = (i * 120 + 35) * Mathf.Deg2Rad; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0); k.Bar("chrome", V(0, 0, -.066f), d * R + V(0, 0, -.066f), .016f, .010f, .003f); k.Cyl2("dark", d * R + V(0, 0, -.072f), Vector3.back, .013f, .055f, 8); }
                B("red", -.018f, .018f, -.33f, -.30f, -.016f, 0, .003f); k.Cyl2("chrome", V(0, -.40f, 0), Vector3.back, .012f, .010f, 8);
            });
            k.Col(V(0, H / 2, 0), V(L + .08f, H + .06f, D + .01f));
        });
        // 랙 한 칸 한 면의 내용. 원점 = 칸 가운데 바닥, 뒤판이 z=0, 앞 -z. kind 0 상자 1 듬성한 상자 2 철 3 책 4 거의 빈 칸 5 도면통 6 필름함
        static void G_Bay(Vector3 p, float yaw, int kind) => I("g_bay_" + kind, p, yaw, () =>
        {
            var q = new System.Random(kind * 57 + 11); float R(float a, float b) => a + (float)q.NextDouble() * (b - a); int lab = kind * 5; float hw = g_BW / 2 - .02f;
            void Bx(float x, float y, float z, string m, float yw = 0, bool lid = true) => At(V(x, y, z), yw, () =>
            {
                float w = .352f, h = .262f, d = .33f; k.Box(m, -w / 2, w / 2, 0, lid ? h - .06f : h, -d, 0, "110010"); if (lid) k.Box(m, -w / 2 - .004f, w / 2 + .004f, h - .062f, h, -d - .004f, 0, "111110");
                else { k.Box("gi", -w / 2 + .006f, w / 2 - .006f, h - .05f, h - .049f, -d + .006f, -.006f, "000100"); for (int i = 0; i < 6; i++) At(V(0, h - .05f, -.05f - i * .045f), 0, () => k.Box(i % 2 == 0 ? "card" : "paper1", -w / 2 + .012f, w / 2 - .012f, 0, .072f, -.004f, .004f, "110111"), -8 - i * 3); }
                G_Pic("bx" + (lab++ * 7 % 16), V(0, .098f, -d - .0012f), .215f, .079f); k.Box("gi", -.034f, .034f, .168f, .188f, -d - .0010f, -d - .0008f, "000010");
            });
            void Fold(float x0, float x1, float y)
            {
                float x = x0; int c = q.Next(5); string[] m = { "navy", "dgrey", "maroon", "g_oliveD", "cream", "teal" };
                while (x < x1 - .05f) { float t = R(.04f, .066f), h = R(.295f, .318f), z = -R(.30f, .335f); string mm = m[(c + q.Next(2)) % 6]; k.Box(mm, x, x + t - .002f, y, y + h, z, -.03f, "110110"); k.Box("paper1", x + .008f, x + t - .010f, y + .15f, y + .26f, z - .0012f, z - .0008f, "000010"); k.Box("gi", x + t / 2 - .008f, x + t / 2 + .006f, y + .05f, y + .066f, z - .0012f, z - .0008f, "000010"); x += t; }
            }
            for (int i = 0; i < 5; i++)
            {
                float y = g_RY[i] + .0015f;
                if (kind == 0) { for (int j = 0; j < 3; j++) Bx((j - 1) * .372f + R(-.004f, .004f), y, -.015f - R(0, .02f), i == 3 ? "g_boxB" : "g_box", R(-1.2f, 1.2f)); }
                else if (kind == 1)
                {
                    for (int j = 0; j < 3; j++) { int z = i * 3 + j; if (z is 4 or 7 or 8 or 14) continue; Bx((j - 1) * .372f, y, -.015f - R(0, .015f), z % 4 == 1 ? "g_box" : "g_boxB", z == 3 ? 7 : R(-2, 2), z != 10); }
                    if (i == 2) At(V(.25f, y, -.18f), 12, () => { for (int s = 0; s < 4; s++) B(s % 2 == 0 ? "card" : "paper1", -.15f, .15f + s * .004f, s * .016f, s * .016f + .015f, -.11f, .11f, .001f); });
                }
                else if (kind == 2)
                {
                    if (i == 3) { Fold(-hw, .02f, y); k.Box("navy", .26f, .52f, y, y + .06f, -.33f, -.03f, "110110"); k.Box("maroon", .27f, .51f, y + .06f, y + .115f, -.325f, -.04f, "110110"); } else Fold(-hw, hw - R(0, .2f), y);
                }
                else if (kind == 3)
                {
                    BookRow(-hw, i == 1 ? .18f : hw - R(0, .1f), y, -.30f + R(0, .02f), i % 4, R(0, 1)); if (i == 1) for (int s = 0; s < 4; s++) k.Box(new[] { "maroon", "navy", "cream", "green" }[s], .25f + s * .006f, .50f - s * .004f, y + s * .042f, y + .04f + s * .042f, -.29f, -.08f, "110110");
                }
                else if (kind == 4)
                {
                    if (i == 0) { Bx(-.36f, y, -.02f, "g_box", 4); Bx(.12f, y, -.015f, "g_box", -14, false); }
                    if (i == 2) { At(V(-.40f, y, -.05f), 0, () => k.Box("navy", -.03f, .03f, 0, .31f, -.28f, 0, "110110"), 0, -9); k.Box("steel", -.31f, -.306f, y, y + .16f, -.22f, -.08f, "110111"); }
                    if (i == 3) k.Img("papers", V(.2f, y + .001f, -.17f), V(1, 0, .3f), V(-.3f, 0, 1), .21f, .297f, 0, 0, .5f, .5f); if (i == 1) k.Box("paper1", .1f, .32f, y, y + .03f, -.32f, -.04f, "110110");
                }
                else if (kind == 5)
                {
                    if (i is 1 or 3) { for (int a = 0; a < 2; a++) { int n = 7 - a; for (int j = 0; j < n; j++) { var c = V(-.44f + a * .065f + j * .13f, y + .062f + a * .112f, -.35f + R(0, .03f)); string tm = (j + i + a) % 3 == 0 ? "card" : (j + a) % 3 == 1 ? "cream" : "g_box"; k.At(c, Quaternion.FromToRotation(Vector3.up, Vector3.back), () => { k.Lathe(tm, Vector3.zero, 10, P(.06f, -.30f), P(.06f, 0), P(.030f, 0)); k.Lathe("gi", V(0, -.012f, 0), 10, P(.031f, 0), P(0, .0002f)); }); } } }
                    else if (i == 0) { Bx(-.37f, y, -.02f, "g_box"); Bx(.02f, y, -.02f, "g_box", 3); } else if (i == 2) Fold(-hw, .30f, y); else Bx(.36f, y, -.02f, "g_boxB", -5);
                }
                else
                {
                    int rows = i == 4 ? 1 : 2; for (int a = 0; a < rows; a++) for (int j = 0; j < 9; j++) { if ((i * 5 + a * 3 + j) % 11 == 3) continue; if (a == 1 && (i * 5 + j) % 11 == 3) continue; float x = -.485f + j * .1215f, z = -.30f + R(-.006f, .012f); k.Box((i + j / 3) % 2 == 0 ? "g_boxB" : "cream", x - .057f, x + .057f, y + a * .122f, y + a * .122f + .119f, z, -.05f, "110110"); k.Box("paper1", x - .035f, x + .035f, y + a * .122f + .045f, y + a * .122f + .09f, z - .0012f, z - .0008f, "000010"); }
                }
            }
        }, 0, 0, false);
        // 랙 하나: 틀 + 칸 + 글자판. a = 앞면(-z) 칸들의 종류, b = 뒷면
        static void G_Rack(Vector3 p, float yaw, string m, string pan, int letter, int[] a, int[] b = null) => At(p, yaw, () =>
        {
            int n = a.Length; float L = n * g_BW; G_RackFr(Vector3.zero, 0, n, b != null, m, pan); for (int i = 0; i < n; i++) { float x = -L / 2 + (i + .5f) * g_BW; if (a[i] >= 0) G_Bay(V(x, 0, b != null ? -.006f : .20f), 0, a[i]); if (b != null && b[i] >= 0) G_Bay(V(x, 0, .006f), 180, b[i]); }
            G_Pic("rk" + letter, V(L / 2 + .0275f, 1.72f, 0), .23f, .23f, V(0, 0, 1), Vector3.up);
        });
        // 바닥에 박힌 레일
        static void G_Rails(float x0, float x1, params float[] zs) { foreach (float z in zs) { k.Box("iron", x0, x1, .0005f, .006f, z - .035f, z + .035f, "110111"); k.Box("steel", x0, x1, .006f, .012f, z - .010f, z + .010f, "110111"); } }
        static void G_RailsZ(float z0, float z1, params float[] xs) { foreach (float x in xs) { k.Box("iron", x - .035f, x + .035f, .0005f, .006f, z0, z1, "110111"); k.Box("steel", x - .010f, x + .010f, .006f, .012f, z0, z1, "110111"); } }
        // 문서 보존 상자 (가운데 바닥). 앞에 이름표
        static void G_DocBox(Vector3 p, float yaw, int lab, bool open = false, string m = "g_box") => I($"g_docbox_{lab % 16}_{open}_{m}", p, yaw, () =>
        {
            float w = .40f, h = .30f, d = .36f; B(m, -w / 2, w / 2, 0, h - (open ? 0 : .05f), -d / 2, d / 2, .003f); if (!open) B(m, -w / 2 - .005f, w / 2 + .005f, h - .07f, h, -d / 2 - .005f, d / 2 + .005f, .003f);
            else { k.Box("gi", -w / 2 + .01f, w / 2 - .01f, h, h + .0008f, -d / 2 + .01f, d / 2 - .01f, "000100"); for (int i = 0; i < 8; i++) At(V(0, h - .03f, -.13f + i * .036f), 0, () => k.Box(i % 3 == 0 ? "card" : i % 3 == 1 ? "paper1" : "cream", -w / 2 + .02f, w / 2 - .02f, 0, .055f + i % 3 * .01f, -.004f, .004f, "110111"), 6 + i * 2); }
            G_Pic("bx" + lab % 16, V(0, .105f, -d / 2 - .0012f), .25f, .092f); B("dgrey", -.045f, .045f, .185f, .210f, -d / 2 - .002f, -d / 2 + .004f, .001f); k.Col(V(0, h / 2, 0), V(w, h, d));
        });
        // 상자 벽 (벽 앞, 앞 -z). nx 칸 x ny 단. 위 줄은 가끔 빠진다
        static void G_BoxWall(Vector3 p, float yaw, int nx, int ny, int seed) => I($"g_boxwall_{nx}_{ny}_{seed}", p, yaw, () =>
        {
            var q = new System.Random(seed * 41 + 3); float w = .408f, h = .302f, d = .36f; for (int i = 0; i < nx; i++)
            {
                int top = ny - (nx > 1 && q.Next(4) == 0 ? 1 : 0); for (int j = 0; j < top; j++)
                {
                    float x = (i - (nx - 1) / 2f) * w, y = j * h, z = -.03f - (float)q.NextDouble() * .03f; int lab = q.Next(16); string m = q.Next(5) == 0 ? "g_boxB" : q.Next(7) == 0 ? "card" : "g_box";
                    At(V(x, y, z - d / 2), ((float)q.NextDouble() - .5f) * 2.4f, () => { k.Box(m, -.2f, .2f, 0, h - .07f, -d / 2, d / 2, "110011"); k.Box(m, -.203f, .203f, h - .072f, h - .0015f, -d / 2 - .004f, d / 2 + .004f, "111111"); G_Pic("bx" + lab, V(0, .105f, -d / 2 - .0012f), .25f, .092f); k.Box("dgrey", -.045f, .045f, .180f, .204f, -d / 2 - .0012f, -d / 2 - .0008f, "000010"); });
                }
            }
            k.Col(V(0, ny * h / 2, -.23f), V(nx * w, ny * h, .42f));
        });
        // ── 마이크로필름 열람기 (책상 위, 가운데). 화면이 -z ──
        static void G_FilmReader(Vector3 p, float yaw, bool on) => I("g_filmr_" + on, p, yaw, () =>
        {
            B("ivory", -.27f, .27f, .015f, .10f, -.30f, .26f, .012f); foreach (int a in new[] { -1, 1 }) foreach (float z in new[] { -.25f, .21f }) k.Cyl("rubber", V(a * .22f, 0, z), .02f, .017f, 8); B("dgrey", -.16f, .16f, .10f, .122f, -.27f, -.06f, .004f); k.Box("glassD", -.12f, .12f, .122f, .128f, -.25f, -.08f, "111111");
            foreach (int s in new[] { -1, 1 }) { k.Cyl2("iron", V(s * .215f, .165f, -.20f), Vector3.back, .062f, .012f, 16); k.Cyl2("dark", V(s * .215f, .165f, -.188f), Vector3.back, .045f, .012f, 14); k.Cyl2("iron", V(s * .215f, .165f, -.168f), Vector3.back, .062f, .006f, 16); k.Cyl2("chrome", V(s * .215f, .165f, -.16f), Vector3.back, .009f, .07f, 8); k.Box("off", s > 0 ? .12f : -.20f, s > 0 ? .20f : -.12f, .130f, .1315f, -.196f, -.174f, "001100"); }
            B("ivory", -.20f, .20f, .10f, .36f, .02f, .25f, .012f); B("dgrey", -.035f, .035f, .20f, .30f, -.19f, -.13f, .01f); k.Cyl("chrome", V(0, .165f, -.16f), .028f, .04f, 12); B("ivory", -.05f, .05f, .27f, .33f, -.18f, .05f, .008f);
            // 갓 씌운 화면
            At(V(0, .36f, .10f), 0, () =>
            {
                B("ivory", -.26f, .26f, 0, .46f, -.06f, .15f, .014f); G_Pic("film", V(0, .235f, -.0612f), .40f, .40f, null, null, on); B("ivory", -.262f, .262f, .452f, .472f, -.27f, -.05f, .006f);
                foreach (int s in new[] { -1, 1 }) foreach (var (x, m) in new[] { (s * .252f, "dgrey"), (s * .262f, "ivory") }) { k.Quad(m, V(x, .02f, -.06f), V(x, .455f, -.06f), V(x, .455f, -.26f), V(x, .02f, -.12f)); k.Quad(m, V(x, .02f, -.12f), V(x, .455f, -.26f), V(x, .455f, -.06f), V(x, .02f, -.06f)); }
            }, 4);
            for (int i = 0; i < 3; i++) k.Cyl2("dark", V(-.06f + i * .06f, .057f, -.30f), Vector3.back, .014f, .014f, 10); k.Box(on ? "ledG" : "off", .17f, .185f, .05f, .065f, -.3008f, -.3004f, "000010"); k.Col(V(0, .42f, 0), V(.54f, .84f, .56f));
        });
        // 목록 카드함 (벽 앞). 작은 서랍 5 x 7
        static void G_CardCat(Vector3 p, float yaw, string m = "oakl") => I("g_cardcat_" + m, p, yaw, () =>
        {
            float w = .92f, d = .44f, y0 = .42f, dh = .125f, dw = .172f; B(m, -w / 2, w / 2, y0 - .03f, y0 + 7 * dh + .035f, -d, 0, .005f); foreach (int a in new[] { -1, 1 }) foreach (float z in new[] { -d + .04f, -.04f }) B(m, a * (w / 2 - .05f) - .025f, a * (w / 2 - .05f) + .025f, 0, y0 - .03f, z - .025f, z + .025f, .004f); B(m, -w / 2 + .06f, w / 2 - .06f, .12f, .15f, -d + .03f, -d + .05f, .002f);
            for (int j = 0; j < 7; j++) for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * dw, y = y0 + .005f + j * dh; bool o = i == 3 && j == 5; float z = -d - (o ? .20f : .014f); k.Box("walnut", x - dw / 2 + .004f, x + dw / 2 - .004f, y + .004f, y + dh - .004f, z, o ? z + .014f : -d + .001f, "111111");
                if (o) { k.Box("walnut", x - .075f, x + .075f, y + .01f, y + .07f, z + .012f, -d, "111000"); k.Box("paper1", x - .065f, x + .065f, y + .02f, y + .095f, z + .03f, -d, "110110"); k.Box("cream", x - .06f, x + .0f, y + .095f, y + .108f, z + .09f, z + .092f, "110111"); }
                k.Box("goldD", x - .042f, x + .042f, y + .062f, y + .098f, z - .003f, z, "111110"); k.Box("paper1", x - .036f, x + .036f, y + .067f, y + .093f, z - .0036f, z - .0032f, "000010"); k.Box("goldD", x - .014f, x + .014f, y + .030f, y + .042f, z - .018f, z, "111110");
            }
            k.Col(V(0, .68f, -d / 2), V(w, 1.36f, d));
        });
        // 북트럭 (가운데). 길이 x, 앞뒤로 책. fill 0 책, 1 상자
        static void G_Truck(Vector3 p, float yaw, int fill) => I("g_truck_" + fill, p, yaw, () =>
        {
            float w = .86f; foreach (int s in new[] { -1, 1 }) { B("g_rackB", s * w / 2 - .014f, s * w / 2 + .014f, .12f, 1.02f, -.21f, .21f, .005f); k.Tube("chrome", .011f, 6, 1, V(s * (w / 2 + .005f), .93f, -.15f), V(s * (w / 2 + .06f), .97f, -.15f), V(s * (w / 2 + .06f), .97f, .15f), V(s * (w / 2 + .005f), .93f, .15f)); foreach (int z in new[] { -1, 1 }) { k.Cyl2("rubber", V(s * (w / 2 - .06f) - .012f, .05f, z * .15f), Vector3.right, .05f, .024f, 12); k.Bar("steel", V(s * (w / 2 - .06f), .05f, z * .15f), V(s * (w / 2 - .06f), .125f, z * .15f), .035f, .02f, .002f); } }
            for (int i = 0; i < 3; i++)
            {
                float y = .15f + i * .31f; B("g_rackB", -w / 2, w / 2, y - .025f, y, -.20f, .20f, .003f);
                if (fill == 0) { if (i < 2) foreach (int s in new[] { 0, 1 }) At(V(0, y, 0), s * 180, () => BookRow(-.40f, i == 0 ? .38f : .12f, .001f, -.18f, i + s, s * .4f + i * .2f)); else { for (int j = 0; j < 4; j++) k.Box(new[] { "maroon", "navy", "cream", "g_oliveD" }[j], -.30f + j * .006f, -.06f, y + j * .036f, y + .035f + j * .036f, -.13f, .09f, "110111"); k.Box("paper1", .08f, .29f, y, y + .02f, -.14f, .15f, "110111"); } }
                else { if (i == 0) foreach (float x in new[] { -.205f, .205f }) { k.Box("g_box", x - .195f, x + .195f, y, y + .25f, -.17f, .17f, "110111"); G_Pic(x < 0 ? "bx15" : "bx8", V(x, y + .1f, -.1712f), .24f, .088f); } if (i == 2) { k.Box("g_boxB", -.36f, .02f, y, y + .27f, -.17f, .17f, "110111"); G_Pic("bx4", V(-.17f, y + .1f, -.1712f), .24f, .088f); } }
            }
            k.Col(V(0, .5f, 0), V(w + .06f, 1.0f, .44f));
        });
        // 바퀴 달린 작업 사다리 (가운데). 오르는 쪽 -z
        static void G_RollStep(Vector3 p, float yaw, string m = "yellow") => I("g_rollstep_" + m, p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 }) { k.Bar(m, V(s * .25f, .06f, -.46f), V(s * .25f, 1.0f, .16f), .03f, .05f, .004f); k.Bar(m, V(s * .25f, .06f, .38f), V(s * .25f, 1.0f, .20f), .03f, .04f, .004f); k.Bar(m, V(s * .25f, .075f, -.44f), V(s * .25f, .075f, .38f), .025f, .03f, .003f); k.Tube(m, .015f, 7, 3, V(s * .25f, .30f, -.30f), V(s * .25f, 1.05f, -.12f), V(s * .25f, 1.62f, .04f), V(s * .25f, 1.78f, .16f), V(s * .25f, 1.74f, .34f), V(s * .25f, 1.0f, .34f)); foreach (float z in new[] { -.42f, .35f }) k.Cyl2("rubber", V(s * .25f - .014f, .035f, z), Vector3.right, .035f, .028f, 10); }
            for (int i = 0; i < 4; i++) { float y = .25f + i * .25f, t = (y - .06f) / .94f, z = -.46f + t * .62f; bool top = i == 3; B("iron", -.24f, .24f, y - .022f, y, top ? -.08f : z - .07f, top ? .36f : z + .11f, .003f); for (int q = 0; q < 3; q++) k.Box("rubber", -.21f, .21f, y, y + .002f, (top ? -.04f : z - .05f) + q * .05f, (top ? -.015f : z - .025f) + q * .05f, "000100"); }
            k.Tube(m, .013f, 7, 1, V(-.25f, 1.40f, .34f), V(.25f, 1.40f, .34f)); k.ColB(-.27f, .27f, 0, 1.0f, -.30f, .38f); k.ColB(-.27f, .27f, 1.0f, 1.75f, .05f, .38f);
        });
        // 제습기 (벽 앞). 아직 돌고 있다
        static void G_Dehum(Vector3 p, float yaw, bool on = true) => I("g_dehum_" + on, p, yaw, () =>
        {
            B("white", -.19f, .19f, .03f, .60f, -.27f, 0, .016f); B("lgrey", -.192f, .192f, .03f, .24f, -.274f, -.02f, .01f); k.Box("glassD", -.10f, .10f, .07f, .20f, -.2748f, -.2744f, "000010"); for (int i = 0; i < 8; i++) k.Box("dgrey", -.15f, .15f, .29f + i * .024f, .302f + i * .024f, -.2706f, -.2702f, "000010");
            At(V(0, .60f, -.19f), 0, () => { B("dark", -.12f, .12f, -.002f, .008f, -.05f, .04f, .002f); if (on) { for (int i = 0; i < 2; i++) k.Box("ledG", -.035f + i * .038f, -.010f + i * .038f, .0085f, .0088f, -.025f, .015f, "000100"); k.Box("ledA", .07f, .082f, .0085f, .0088f, -.01f, .0f, "000100"); } });
            k.Tube("glassF", .011f, 6, 4, V(.19f, .12f, -.08f), V(.27f, .06f, -.12f), V(.30f, .012f, -.30f), V(.34f, .20f, -.42f), V(.36f, .27f, -.44f), V(.36f, .16f, -.46f)); k.Lathe("blue", V(.40f, 0, -.48f), 14, P(0, .004f), P(.105f, .004f), P(.13f, .24f), P(.138f, .25f), P(.124f, .25f), P(.10f, .02f)); k.Cyl("glassD", V(.40f, .13f, -.48f), .108f, .002f, 14); k.Col(V(0, .3f, -.135f), V(.38f, .6f, .27f));
        });
        // 도면함 (벽 앞). 얕은 서랍 8칸
        static void G_FlatFile(Vector3 p, float yaw, int open = 5) => I("g_flatfile_" + open, p, yaw, () =>
        {
            float w = 1.16f, d = .82f, h = .94f; B("g_rackG", -w / 2, w / 2, .09f, h, -d, 0, .005f); B("dgrey", -w / 2 + .03f, w / 2 - .03f, 0, .09f, -d + .04f, -.02f, .002f);
            for (int i = 0; i < 8; i++)
            {
                float y = .10f + i * .103f, z = i == open ? -d - .26f : -d - .014f; B("g_rackG", -w / 2 + .012f, w / 2 - .012f, y + .004f, y + .099f, z, z + .016f, .002f); foreach (int s in new[] { -1, 1 }) B("steel", s * .34f - .05f, s * .34f + .05f, y + .03f, y + .045f, z - .016f, z, .002f); k.Box("paper1", -.06f, .06f, y + .03f, y + .07f, z - .0012f, z - .0008f, "000010");
                if (i == open) { k.Box("g_rackG", -w / 2 + .02f, w / 2 - .02f, y + .01f, y + .07f, z + .01f, -d, "111000"); k.Box("cream", -w / 2 + .03f, w / 2 - .03f, y + .071f, y + .074f, z + .03f, -d, "110110"); }
            }
            k.Col(V(0, h / 2, -d / 2), V(w, h, d + .02f));
        });
        // 펼친 건축 도면 (책상 위, 가운데). 파란 종이에 흰 선
        static void G_Blue(Vector3 p, float yaw, float s = 1) => k.Inst("g_blue", p, yaw, () => k.Flat(() =>
        {
            float w = .84f, h = .58f; k.Box("g_bp", -w / 2, w / 2, 0, .0015f, -h / 2, h / 2, "110111"); void Ln(float x0, float z0, float x1, float z1, float t = .0022f) => k.Box("paper1", Mathf.Min(x0, x1) - t / 2, Mathf.Max(x0, x1) + t / 2, .0015f, .0025f, Mathf.Min(z0, z1) - t / 2, Mathf.Max(z0, z1) + t / 2, "000100"); foreach (int q in new[] { -1, 1 }) { Ln(-.40f, q * .27f, .40f, q * .27f, .001f); Ln(q * .40f, -.27f, q * .40f, .27f, .001f); }
            Ln(-.34f, .20f, .22f, .20f, .005f); Ln(-.34f, -.12f, .22f, -.12f, .005f); Ln(-.34f, -.12f, -.34f, .20f, .005f); Ln(.22f, -.12f, .22f, .20f, .005f); Ln(-.34f, .07f, .22f, .07f); Ln(-.34f, .01f, .22f, .01f); for (int i = 1; i < 6; i++) { float x = -.34f + i * .0933f; Ln(x, .07f, x, .20f); if (i != 3) Ln(x, -.12f, x, .01f); }
            for (int i = 0; i < 6; i++) Ln(-.06f + i * .012f, -.10f, -.06f + i * .012f, -.02f, .001f); Ln(-.34f, -.17f, .22f, -.17f, .001f); for (int i = 0; i < 7; i++) Ln(-.34f + i * .0933f, -.18f, -.34f + i * .0933f, -.16f, .001f); for (int i = 0; i < 4; i++) Ln(.27f, -.24f + i * .03f, .38f, -.24f + i * .03f, .001f); Ln(.27f, -.15f, .38f, -.15f); k.Tube("g_bp", .018f, 8, 1, V(-w / 2 - .004f, .019f, -h / 2), V(-w / 2 - .004f, .019f, h / 2));
        }), 0, 0, s, false);
        static void G_Hygro(Vector3 p, float yaw) => I("g_hygro", p, yaw, () => { B("white", -.07f, .07f, -.055f, .055f, -.022f, 0, .005f); k.Box("g_sage", -.055f, .055f, -.015f, .04f, -.0225f, -.0222f, "000010"); for (int i = 0; i < 4; i++) k.Box("dark", -.045f + i * .024f, -.030f + i * .024f, -.004f, .030f, -.0229f, -.0227f, "000010"); k.Cyl2("red", V(.04f, -.036f, -.022f), Vector3.back, .006f, .004f, 8); }, 0, 0, false);
        // 열람 책상 (가운데)
        static void G_ReadTable(Vector3 p, float yaw, float w = 1.6f, float d = .8f) => I($"g_readt_{F1(w)}_{F1(d)}", p, yaw, () =>
        {
            k.RBox("walnut", V(0, .735f, 0), V(w, .035f, d), .006f); B("walnut", -w / 2 + .06f, w / 2 - .06f, .63f, .72f, -d / 2 + .05f, -d / 2 + .07f, .003f); B("walnut", -w / 2 + .06f, w / 2 - .06f, .63f, .72f, d / 2 - .07f, d / 2 - .05f, .003f); foreach (int a in new[] { -1, 1 }) { foreach (int b in new[] { -1, 1 }) B("walnut", a * (w / 2 - .06f) - .03f, a * (w / 2 - .06f) + .03f, 0, .72f, b * (d / 2 - .06f) - .03f, b * (d / 2 - .06f) + .03f, .005f); B("walnut", a * (w / 2 - .06f) - .015f, a * (w / 2 - .06f) + .015f, .12f, .16f, -d / 2 + .08f, d / 2 - .08f, .003f); }
            k.ColB(-w / 2, w / 2, .62f, .755f, -d / 2, d / 2); foreach (int a in new[] { -1, 1 }) k.ColB(a * (w / 2 - .06f) - .03f, a * (w / 2 - .06f) + .03f, 0, .7f, -d / 2 + .03f, d / 2 - .03f);
        });
        // 녹색 갓 책상등
        static void G_Banker(Vector3 p, float yaw) => I("g_banker", p, yaw, () =>
        {
            k.Lathe("goldD", Vector3.zero, 16, P(0, 0), P(.085f, 0), P(.085f, .012f), P(.03f, .028f), P(.010f, .05f), P(.009f, .30f), P(0, .305f)); k.Bar("goldD", V(0, .30f, 0), V(0, .33f, -.05f), .012f, .012f, .003f); int n = 7;
            for (int i = 0; i < n; i++) { float a = -80 + i * 160f / n, b = a + 160f / n; Vector3 Q(float t, float x) => V(x, .30f + Mathf.Cos(t * Mathf.Deg2Rad) * .055f, -.05f + Mathf.Sin(t * Mathf.Deg2Rad) * .075f); k.Quad("green", Q(b, -.13f), Q(b, .13f), Q(a, .13f), Q(a, -.13f)); k.Quad("cream", Q(a, -.13f), Q(a, .13f), Q(b, .13f), Q(b, -.13f)); }
            k.Cyl2("lens", V(-.09f, .315f, -.05f), Vector3.right, .014f, .18f, 8); k.Tube("goldD", .0015f, 4, 1, V(.05f, .30f, -.03f), V(.05f, .20f, -.03f));
        }, 0, 0, false);
        // 나무 열람 의자 (가운데). 앞 -z
        static void G_WChair(Vector3 p, float yaw, float pitch = 0) => I("g_wchair", p, yaw, () =>
        {
            k.RBox("walnut", V(0, .445f, 0), V(.43f, .028f, .42f), .010f, 1); k.RBox("lBrown", V(0, .468f, -.005f), V(.38f, .035f, .37f), .014f, 1); foreach (int s in new[] { -1, 1 }) { k.Bar("walnut", V(s * .185f, 0, -.175f), V(s * .18f, .44f, -.17f), .034f, .034f, .005f); k.Bar("walnut", V(s * .185f, 0, .20f), V(s * .18f, .46f, .18f), .034f, .034f, .005f); k.Bar("walnut", V(s * .18f, .44f, .18f), V(s * .175f, .88f, .245f), .034f, .028f, .005f); k.Bar("walnut", V(s * .183f, .20f, -.17f), V(s * .183f, .20f, .19f), .016f, .022f, .003f); }
            for (int i = 0; i < 3; i++) k.Bar("walnut", V(-.17f, .60f + i * .11f, .205f + i * .016f), V(.17f, .60f + i * .11f, .205f + i * .016f), .012f, i == 2 ? .075f : .045f, .004f); k.ColB(-.21f, .21f, 0, .46f, -.2f, .2f); k.ColB(-.2f, .2f, .46f, .88f, .17f, .26f);
        }, pitch, 0);

        static void Kind_archive(Room r) { if (r.num == "904") G_Arc904(r); else if (r.num == "1104") G_Arc1104(r); else G_Arc804(r); }
        // 804: 학위논문 자료실. 먼지막이 천이 걸린 틈, 켜 둔 채 간 열람기
        static void G_Arc804(Room r)
        {
            float W = r.W, D = r.D, H = 2.75f, b = D - TK, e = W - TK, cz = 3.42f;
            G_Rails(3.22f, e - .01f, 2.1f, cz, 4.75f); string m = "ivory", pn = "g_rackB"; G_Rack(V(8.485f, 0, cz), 90, m, pn, 5, new[] { 2, 0, 1 }); G_Rack(V(6.68f, 0, cz), 90, m, pn, 4, new[] { 0, 3, 2 }, new[] { 3, 0, 6 }); G_Rack(V(5.22f, 0, cz), 90, m, pn, 3, new[] { 5, 0, 3 }, new[] { 0, 1, 2 }); G_Rack(V(3.41f, 0, cz), 270, m, pn, 2, new[] { 3, 4, 3 });
            // 두 랙 사이 틈: 앞은 먼지막이 천, 뒤는 상자 기둥
            k.Curtain("g_sheetc", V(5.60f, 0, 1.60f), V(6.12f, 0, 1.60f), .16f, 2.17f, .13f, .026f); k.Box("g_sheetc", 5.56f, 6.16f, 2.166f, 2.175f, 1.57f, 2.9f, "110111"); G_BoxWall(V(5.95f, 0, 5.12f), 0, 1, 7, 2); Hide("서가 사이 먼지막이 천 뒤", V(5.95f, 0, 2.35f), 180, V(5.95f, 0, 1.0f), 1.9f);
            // 랙 D 의 등판: 게시물, 습도계
            At(V(3.195f, 1.50f, cz), 90, () => { G_Pic("oldph", V(-.75f, .12f, -.004f), .52f, .42f); G_Pic("news", V(-.1f, .1f, -.004f), .36f, .36f, V(1, .03f, 0), V(-.03f, 1, 0)); G_Pic("move", V(.62f, .08f, -.004f), .32f, .43f); G_Hygro(V(1.2f, .06f, 0), 0); });
            // 왼쪽: 열람기 책상 두 개, 카드함
            G_ReadTable(V(TK + .42f, 0, 2.50f), 90, 1.5f, .8f); G_FilmReader(V(TK + .40f, .753f, 2.72f), 270, true); G_WChair(V(1.32f, 0, 2.58f), 118); G_DocBox(V(TK + .34f, .753f, 2.02f), 285, 13, true); Lit(V(1.0f, 1.35f, 2.72f), C(.45f, .95f, .72f), .5f, 2.2f); G_Mug(V(.72f, .753f, 2.28f)); Sheet(V(.74f, .753f, 2.98f), 80);
            G_ReadTable(V(TK + .42f, 0, 4.35f), 90, 1.5f, .8f); G_Banker(V(TK + .22f, .753f, 4.35f), 270); BookPile(V(.50f, .753f, 4.80f), 12, 8); G_Stack(V(.62f, .753f, 4.25f), 96); BookPile(V(.42f, .753f, 3.86f), 70, 3); G_WChair(V(1.18f, 0, 4.38f), 92); Clock(V(TK, 2.12f, 3.45f), 270, 4.6f); G_Frame("artL", V(TK, 1.72f, 4.45f), 270, .9f, .68f);
            G_CardCat(V(.72f, 0, b), 0); G_CardCat(V(1.66f, 0, b), 0); G_Plant(V(.50f, 1.33f, b - .22f), 2); BookPile(V(1.5f, 1.33f, b - .2f), 10, 5); G_Cartons(V(2.55f, 0, b - .24f), 3, 2, .50f, .34f, .40f, true); Cooler(V(.34f, 0, .95f), 270); Bin(V(.30f, 0, 1.48f), 0);
            // 뒤 통로와 문 벽
            Ladder(V(8.42f, 0, 5.72f), 90); G_Truck(V(4.4f, 0, b - .25f), 0, 0); Bookcase(V(3.75f, 0, TK), 180, 1, .8f, 1.95f, "oakl"); Bookcase(V(4.56f, 0, TK), 180, 2, .8f, 1.95f, "oakl"); Board(V(6.15f, 1.55f, TK), 180, 1.6f, .9f); SteelCab(V(7.65f, 0, TK), 180); G_Dehum(V(7.0f, 0, b), 0); Extinguisher(V(3.15f, 0, .28f));
            Papers(V(4.2f, 0, 3.0f), 7, .4f, 1.2f); Papers(V(2.0f, 0, 3.6f), 5, .7f, 1.2f); Papers(V(7.7f, 0, 3.6f), 4, .35f, 1f); G_DocBox(V(7.35f, 0, 4.1f), 100, 3, true); FloorStain(V(2.0f, .0005f, 4.6f), 30, 1.4f, 1.2f, 2); CeilStain(V(1.9f, H, 3.6f), 1.5f); WallStain(V(5.2f, 1.9f, b - .001f), 0, 1.2f, 1.3f, 0); Battery(V(1.45f, 1.345f, b - .16f));
        }
        // 904: 나무 랙이 가로로 선 조용한 자료실. 검은 커튼을 친 열람 칸
        static void G_Arc904(Room r)
        {
            float W = r.W, D = r.D, H = 2.75f, b = D - TK, e = W - TK, cx = 5.45f;
            G_RailsZ(1.96f, b, 4.1f, 5.45f, 6.8f); string m = "cream", pn = "oakl"; G_Rack(V(cx, 0, b - .22f), 0, m, pn, 2, new[] { 3, 3, 2 }); G_Rack(V(cx, 0, 4.36f), 180, m, pn, 1, new[] { 3, 6, 3 }, new[] { 2, 3, 4 }); G_Rack(V(cx, 0, 2.36f), 180, m, pn, 0, new[] { 3, 1, 3 }, new[] { 5, 3, 2 });
            // 열람 칸 (왼쪽 안): 판벽 두 장 + 검은 커튼
            float bx = 1.95f, bz = 4.55f; At(V(bx, 0, (bz + b) / 2), 90, () => { float L = b - bz; B("oakl", -L / 2, L / 2, 0, 2.08f, -.018f, .018f, .004f); B("walnut", -L / 2, L / 2, 2.08f, 2.12f, -.026f, .026f, .004f); k.ColB(-L / 2, L / 2, 0, 2.1f, -.03f, .03f); }); B("oakl", .10f, .72f, 0, 2.08f, bz - .018f, bz + .018f, .004f); B("walnut", .10f, bx - .028f, 2.08f, 2.12f, bz - .028f, bz + .028f, .004f); B("oakl", bx - .10f, bx - .02f, 0, 2.08f, bz - .018f, bz + .018f, .003f); k.ColB(.1f, .72f, 0, 2.1f, bz - .03f, bz + .03f);
            k.Tube("chrome", .010f, 6, 1, V(.72f, 2.04f, bz + .06f), V(bx - .03f, 2.04f, bz + .06f)); k.Curtain("g_blackc", V(.70f, 0, bz + .06f), V(1.50f, 0, bz + .06f), .06f, 2.035f, .11f, .030f); G_Pic("bx13", V(.41f, 1.62f, bz - .0195f), .36f, .132f);
            G_ReadTable(V(1.02f, 0, b - .38f), 0, 1.6f, .72f); G_FilmReader(V(.72f, .753f, b - .34f), 0, true); Lit(V(.9f, 1.5f, b - .95f), C(.45f, .95f, .72f), .6f, 2.2f); G_DocBox(V(1.50f, .753f, b - .36f), 8, 13, true); G_WChair(V(.52f, 0, 5.28f), 205); Hide("열람 칸 검은 커튼 뒤", V(1.30f, 0, 5.02f), 180, V(1.25f, 0, 3.75f), 1.95f);
            // 왼쪽 앞: 큰 열람 책상과 의자 넷
            G_ReadTable(V(1.10f, 0, 2.75f), 90, 1.8f, .9f); foreach (float z in new[] { 2.35f, 3.15f }) G_Banker(V(1.10f, .753f, z), z < 3 ? 90 : 270); G_WChair(V(1.82f, 0, 2.35f), 84); G_WChair(V(1.98f, 0, 3.22f), 130); G_WChair(V(.42f, 0, 2.35f), 270); G_WChair(V(.42f, 0, 3.15f), 262); BookPile(V(1.34f, .753f, 2.62f), 70, 6); BookPile(V(.86f, .753f, 3.46f), 10, 3); Sheet(V(1.36f, .753f, 3.05f), 92); G_Pens(V(1.10f, .753f, 2.76f)); G_Stack(V(.88f, .753f, 2.06f), 88, .03f); Cup(V(1.40f, .753f, 3.5f));
            G_Frame("oldph", V(TK, 1.75f, 2.75f), 270, 1.05f, .85f); G_Frame("artW", V(TK, 1.72f, 1.35f), 270, .9f, .48f); Sofa(V(TK + .02f, 0, 1.12f), 270, 1, "lBrown"); G_Plant(V(.40f, 0, 4.12f), 0, .9f);
            // 문 벽: 카드함, 장, 진열
            G_CardCat(V(3.62f, 0, TK), 180); G_CardCat(V(4.56f, 0, TK), 180); G_DeskFrame("ph3", V(3.45f, 1.33f, TK + .2f), 170, .22f, .17f); G_Trophy(V(3.80f, 1.33f, TK + .2f), 0, 1.1f); BookPile(V(4.6f, 1.33f, TK + .22f), 200, 5); Bookcase(V(5.48f, 0, TK), 180, 0, .8f, 1.95f, "oakl"); Bookcase(V(6.29f, 0, TK), 180, 2, .8f, 1.95f, "oakl"); G_LowCab(V(7.40f, 0, TK), 180, 1.2f, "oakl"); G_DeskFrame("news", V(7.15f, .75f, TK + .16f), 176, .30f, .30f); Binders(V(7.66f, .75f, TK + .06f), 180, 4); G_Frame("artL", V(7.40f, 1.72f, TK), 180, .9f, .68f);
            // 오른쪽 벽 통로
            for (int i = 0; i < 2; i++) FileCab(V(e, 0, 1.4f + i * .48f), 90, i == 1 ? 1 : -1); Bookcase(V(e, 0, 2.70f), 90, 1, .8f, 1.95f, "oakl"); Ladder(V(8.42f, 0, 3.55f), 0); G_Dehum(V(e, 0, 4.55f), 90); G_Cartons(V(8.42f, 0, 5.98f), 90, 3); Clock(V(e, 2.12f, 4.2f), 90, 4.6f); G_Hygro(V(e, 1.5f, 4.95f), 90);
            Papers(V(5.3f, 0, 3.3f), 6, 1.2f, .35f); Papers(V(5.6f, 0, 5.3f), 5, 1.3f, .35f); Papers(V(3.0f, 0, 3.2f), 4, .4f, 1.2f); G_DocBox(V(6.2f, 0, 5.02f), 176, 4, true); CeilHole(V(2.7f, H, 3.9f), 1); CeilStain(V(6.3f, H, 3.2f), 1.5f); FloorStain(V(3.0f, .0005f, 2.4f), 40, 1.3f, 1.4f, 3);
        }
        // 1104: 문서고. 상자를 벽처럼 쌓아 옮길 차례를 기다린다. 폐기할 것은 따로
        static void G_Arc1104(Room r)
        {
            float W = r.W, D = r.D, H = 2.75f, b = D - TK, e = W - TK, cz = 2.80f;
            G_Rails(4.15f, e - .01f, 1.95f, 3.65f); string m = "g_rack", pn = "g_rackG"; G_Rack(V(8.485f, 0, cz), 90, m, pn, 7, new[] { 0, 0 }); G_Rack(V(6.68f, 0, cz), 90, m, pn, 6, new[] { 0, 2 }, new[] { 2, 0 }); G_Rack(V(4.66f, 0, cz), 90, m, pn, 5, new[] { 1, 0 }, new[] { 4, 5 });
            // 안쪽 벽: 상자 벽과 그 끝의 틈
            G_BoxWall(V(5.10f, 0, b), 0, 6, 7, 1); G_BoxWall(V(3.66f, 0, b), 0, 1, 5, 3); G_BoxWall(V(7.08f, 0, b - .42f), 270, 2, 7, 4); G_BoxWall(V(8.275f, 0, 5.68f), 0, 2, 6, 5); Hide("상자 벽 끝 틈", V(8.02f, 0, 6.05f), 180, V(7.75f, 0, 4.75f), 1.85f);
            // 왼쪽: 도면함과 펼친 도면, 작업대
            G_FlatFile(V(TK, 0, 5.75f), 270); G_FlatFile(V(TK, 0, 4.55f), 270, -1); G_Blue(V(.50f, .942f, 5.72f), 264); BookPile(V(.34f, .944f, 6.12f), 20, 2); Cup(V(.80f, .946f, 5.38f)); for (int i = 0; i < 5; i++) { bool bp = i % 2 == 0; I("g_roll_bp" + bp, V(.22f + i % 3 * .085f, .982f + (i > 2 ? .07f : 0), 4.2f + (i > 2 ? .04f : 0)), i * 3 - 4, () => k.Cyl2(bp ? "g_bp" : "cream", Vector3.zero, Vector3.forward, .04f, .68f, 10), 0, 0, false); } G_Frame("oldph", V(TK, 1.75f, 5.1f), 270, .8f, .65f);
            G_ReadTable(V(TK + .42f, 0, 2.75f), 90, 1.7f, .8f); Monitor(V(.36f, .753f, 3.1f), 270); Keyboard(V(.66f, .753f, 3.1f), 270); G_Stack(V(.50f, .753f, 2.45f), 80, .09f); G_DocBox(V(.42f, .753f, 2.08f), 262, 8, true); OChair(V(1.22f, 0, 2.95f), 70, "clothG"); G_Cork(V(TK, 1.62f, 2.75f), 270, 1.5f, .8f, ("memoB", -.52f, .02f, .30f, .30f, -2), ("form", -.12f, .06f, .24f, .33f, 2), ("cal", .30f, .08f, .30f, .30f, 0), ("memo", .58f, -.12f, .16f, .32f, 4)); Clock(V(TK, 2.28f, 2.75f), 270, 7.15f); Tower(V(.12f, 0, 3.42f), 270);
            // 폐기 예정 무더기와 북트럭, 이동 사다리
            G_Truck(V(2.35f, 0, 4.95f), 24, 1); At(V(2.1f, 0, b), 0, () => { G_DocBox(V(-.42f, 0, -.26f), 3, 15); G_DocBox(V(.02f, 0, -.24f), -4, 15); G_DocBox(V(.46f, 0, -.27f), 6, 15); G_DocBox(V(-.20f, .302f, -.25f), -5, 15); G_DocBox(V(.26f, .302f, -.25f), 8, 11, true); }); G_RollStep(V(7.62f, 0, 3.35f), 0); G_DocBox(V(7.50f, 0, 1.75f), 140, 6, true);
            // 문 벽
            SteelCab(V(3.62f, 0, TK), 180); SteelCab(V(4.52f, 0, TK), 180, true); FileCab(V(5.24f, 0, TK), 180, 2); FileCab(V(5.72f, 0, TK), 180); G_DocBox(V(5.5f, 1.32f, TK + .30f), 184, 2); G_Dehum(V(6.45f, 0, TK), 180); Sock(V(7.2f, .32f, TK), 180); G_Hygro(V(6.45f, 1.5f, TK), 180); Extinguisher(V(3.0f, 0, .24f)); G_Cartons(V(8.40f, 0, .45f), 90, 4);
            Papers(V(2.6f, 0, 3.3f), 8, 1.0f, 1.2f); Papers(V(5.7f, 0, 3.0f), 6, .4f, 1f); Papers(V(6.2f, 0, 4.9f), 6, 1.4f, .5f); FloorStain(V(2.6f, .0005f, 2.7f), 30, 1.6f, 1.3f, 2); FloorStain(V(6.0f, .0005f, 4.7f), 110, 1.5f, 1.3f, 3); CeilStain(V(5.8f, H, 5.0f), 1.9f); WallStain(V(TK + .001f, 1.2f, 3.95f), 270, .9f, 1.8f, 0); CeilHole(V(3.3f, H, 3.3f), 2); Battery(V(.72f, .76f, 2.28f));
        }
    }
}
