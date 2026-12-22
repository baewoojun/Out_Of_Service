using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 101 글로벌 라운지: 왼쪽 앞 커피 바, 왼쪽 벽 세계 지도와 시계, 오른쪽 창가 높은 탁자, 안쪽 오른편은 비닐을 씌워 이사 준비
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_lounge(Room r) => new() { wall = "a_wallW", floor = "a_loF", ceil = "conc", side = "a_wallW", H = 4.2f, sill = .95f, head = 3.25f, win = NightOf(r), frame = "a_brz", lights = false, baseb = "rubW" };

        // 유리 갓 등. p = 갓 아래 가운데, top = 천장까지
        static void A_Pend(Vector3 p, float top) => I("A_pend_" + F1(top), p, 0, () =>
        {
            k.Lathe("a_shade", Vector3.zero, 12, P(.205f, 0), P(.200f, .04f), P(.165f, .16f), P(.095f, .30f)); k.Lathe("steel", Vector3.zero, 12, P(.200f, -.004f), P(.209f, .0f), P(.206f, .010f)); k.Lathe("dgrey", V(0, .295f, 0), 10, P(.098f, 0), P(.098f, .02f), P(.055f, .12f), P(.014f, .15f)); k.Lathe("lens", V(0, .13f, 0), 10, P(0, 0), P(.036f, .015f), P(.048f, .05f), P(.020f, .14f)); k.Tube("dark", .0035f, 4, 1, V(0, .44f, 0), V(0, top, 0)); k.Cyl("dgrey", V(0, top - .03f, 0), .05f, .03f, 12);
        }, 0, 0, false);
        // 전기 레일과 작은 등 세 개 (길이 2.4)
        static void A_Track(Vector3 p, float yaw, float top) => I("A_track_" + F1(top), p, yaw, () =>
        {
            B("dark", -1.2f, 1.2f, -.015f, .02f, -.018f, .018f, .003f); foreach (float x in new[] { -.9f, .9f }) k.Tube("dark", .004f, 4, 1, V(x, .02f, 0), V(x, top, 0));
            foreach (float x in new[] { -.8f, .05f, .85f }) { k.Cyl("dark", V(x, -.075f, 0), .006f, .06f, 6); At(V(x, -.10f, 0), x > 0 ? 150 : 15, () => { k.Cyl2("dark", V(0, 0, .05f), Vector3.back, .036f, .14f, 12); k.Cyl2("lens", V(0, 0, -.0905f), Vector3.back, .029f, .002f, 10); }, -38); }
        }, 0, 0, false);
        // 천장형 냉난방기
        static void A_Cass(Vector3 p, float top) => I("A_cass_" + F1(top), p, 0, () => { k.RBox("lgrey", V(0, .13f, 0), V(.80f, .24f, .80f), .02f); k.RBox("white", V(0, -.006f, 0), V(.95f, .035f, .95f), .014f); k.Box("dgrey", -.25f, .25f, -.0245f, -.024f, -.25f, .25f, "001000"); for (int i = 0; i < 9; i++) k.Box("white", -.25f, .25f, -.031f, -.0246f, -.236f + i * .055f, -.218f + i * .055f, "001011"); for (int i = 0; i < 4; i++) At(Vector3.zero, i * 90, () => k.Box("dark", -.30f, .30f, -.0246f, -.024f, -.40f, -.345f, "001000")); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube("steel", .005f, 4, 1, V(a * .36f, .24f, b * .36f), V(a * .36f, top, b * .36f)); }, 0, 0, false);

        // 만국기 줄 (고정 메시)
        static void A_Flags(Vector3 a, Vector3 b, float sag, int from)
        {
            int n = Mathf.RoundToInt((b - a).magnitude / .40f); Vector3 Q(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)); var pts = new List<Vector3>(); for (int i = 0; i <= 12; i++) pts.Add(Q(i / 12f)); k.Sweep("cream", K2.Circle(.003f, 4), pts, true, 80); foreach (var e in new[] { a, b }) k.RBox("steel", e, V(.02f, .02f, .02f), .004f);
            for (int i = 0; i < n; i++) { float t = (i + .5f) / n; var p = Q(t); var d = (Q(t + .01f) - Q(t - .01f)).normalized; var f = (Vector3.Cross(Vector3.up, d).normalized * Rf(-.35f, .35f) + Vector3.down).normalized; var c = p + f * .088f; string id = "f" + (from + i * 5) % 16; A_Pic(id, c, .255f, .168f, d, -f); A_Pic(id, c - Vector3.Cross(-f, d) * .0012f, .255f, .168f, -d, -f); }
        }
        // 통나무 다리 1인 의자(천). 가운데 원점, 앞 = -z
        static void A_Arm(Vector3 p, float yaw, string m) => I("A_arm_" + m, p, yaw, () =>
        {
            k.RBox(m, V(0, .37f, -.01f), V(.56f, .16f, .60f), .05f, 2); At(V(0, .40f, .28f), 0, () => k.RBox(m, V(0, .22f, 0), V(.60f, .50f, .13f), .055f, 2), 12); foreach (int s in new[] { -1, 1 }) { k.RBox(m, V(s * .315f, .42f, .0f), V(.10f, .34f, .60f), .045f, 2); foreach (int z in new[] { -1, 1 }) k.Tube("a_mapM", .016f, 7, 1, V(s * .25f, .29f, z * .22f), V(s * .31f, .0f, z * .29f)); } k.ColB(-.36f, .36f, 0, .5f, -.32f, .36f);
        });
        // 둥근 탁자
        static void A_Round(Vector3 p, float r, string top = "white", float h = .72f) => I($"A_round_{F1(r)}_{top}_{F1(h)}", p, 0, () => { k.Lathe(top, V(0, h - .028f, 0), 20, P(0, 0), P(r - .02f, .002f), P(r, .014f), P(r, .022f), P(r - .006f, .028f), P(0, .028f)); k.Cyl("white", V(0, .02f, 0), .034f, h - .05f, 12); k.Lathe("white", Vector3.zero, 16, P(r * .56f, 0), P(r * .56f, .006f), P(r * .44f, .018f), P(.04f, .03f)); k.Cyl("dgrey", V(0, h - .05f, 0), .10f, .022f, 12); k.Col(V(0, h / 2, 0), V(r * 1.5f, h, r * 1.5f)); });
        // 바 의자 (앉는 면 .72)
        static void A_BarSt(Vector3 p, float yaw, string m = "a_cOr") => I("A_barst_" + m, p, yaw, () =>
        {
            k.RBox("a_mapM", V(0, .715f, 0), V(.38f, .022f, .36f), .010f, 2); k.RBox(m, V(0, .735f, 0), V(.34f, .030f, .32f), .013f); At(V(0, .72f, .175f), 0, () => k.RBox("a_mapM", V(0, .15f, 0), V(.36f, .15f, .014f), .006f), 8); var t = new[] { V(-.155f, .70f, -.14f), V(.155f, .70f, -.14f), V(.155f, .70f, .14f), V(-.155f, .70f, .14f) }; Vector3 F(int i, float y) { var a = t[i % 4]; var b = V(a.x * 1.42f, .006f, a.z * 1.50f); return Vector3.Lerp(b, a, y / .70f); }
            for (int i = 0; i < 4; i++) { k.Tube("a_brz", .0105f, 6, 1, F(i, .70f), F(i, 0)); k.Tube("a_brz", .008f, 5, 1, F(i, .26f), F(i + 1, .26f)); } foreach (int s in new[] { -1, 1 }) k.Tube("a_brz", .009f, 6, 1, V(s * .13f, .70f, .15f), V(s * .13f, .92f, .195f)); k.Col(V(0, .38f, 0), V(.38f, .76f, .38f));
        });
        // 잡지꽂이 (벽 앞). 잡지 여덟 권
        static void A_MagRack(Vector3 p, float yaw) => I("A_magrack", p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 }) B("a_mapM", s * .47f - .012f, s * .47f + .012f, 0, 1.62f, -.34f, -.01f, .005f); B("a_mapM", -.46f, .46f, .04f, 1.60f, -.03f, -.012f, .003f); int q = 0;
            for (int i = 0; i < 4; i++) { float y = .16f + i * .37f, z = -.31f + i * .062f; B("a_mapL", -.46f, .46f, y - .012f, y + .006f, z - .015f, -.03f, .003f); B("a_mapL", -.46f, .46f, y + .006f, y + .045f, z - .015f, z - .003f, .003f); for (int j = 0; j < 3; j++) { if (i == 0 && j == 1 || i == 2 && j == 2) continue; int id = q++ % 8; At(V(-.30f + j * .30f, y + .008f, z + .012f), 0, () => { A_Pic("mag" + id, V(0, .145f, -.0065f), .21f, .288f); k.Box("paper1", -.105f, .105f, 0, .289f, -.006f, .002f, "110100"); }, 16); } } k.ColB(-.48f, .48f, 0, 1.6f, -.34f, 0);
        });
        // 커피 기계
        static void A_Espresso(Vector3 p, float yaw) => I("A_espresso", p, yaw, () =>
        {
            k.RBox("steel", V(0, .28f, -.26f), V(.66f, .30f, .46f), .018f); B("dark", -.33f, .33f, 0, .045f, -.50f, -.03f, .008f); B("steel", -.31f, .31f, .045f, .14f, -.16f, -.04f, .006f); k.Box("dgrey", -.29f, .29f, .0455f, .052f, -.47f, -.18f, "110111"); for (int i = 0; i < 12; i++) k.Box("steel", -.28f + i * .048f, -.262f + i * .048f, .052f, .0535f, -.46f, -.19f, "000100"); B("dark", -.31f, .31f, .33f, .40f, -.496f, -.488f, .003f);
            foreach (float x in new[] { -.15f, .15f }) { k.Cyl("chrome", V(x, .105f, -.36f), .038f, .035f, 12); k.Cyl("dark", V(x, .078f, -.36f), .034f, .028f, 12); k.Tube("dark", .013f, 7, 1, V(x, .092f, -.39f), V(x, .085f, -.56f)); foreach (float j in new[] { -.06f, -.02f, .02f, .06f }) k.Cyl2("lgrey", V(x + j, .365f, -.496f), Vector3.back, .011f, .004f, 8); } k.Cyl2("off", V(0, .365f, -.496f), Vector3.back, .026f, .003f, 14);
            foreach (int s in new[] { -1, 1 }) k.Tube("chrome", .006f, 6, 3, V(s * .29f, .20f, -.48f), V(s * .31f, .18f, -.54f), V(s * .30f, .07f, -.54f)); for (int i = 0; i < 8; i++) At(V(-.24f + (i % 4) * .16f, .431f, -.34f + (i / 4) * .14f), i * 50, () => k.Lathe("porc", Vector3.zero, 10, P(.018f, .054f), P(.030f, .05f), P(.038f, 0))); B("steel", -.32f, .32f, .455f, .462f, -.492f, -.484f, .002f);
        }, 0, 0, false);
        // 지구본
        static void A_Globe(Vector3 p) => I("A_globe", p, 30, () => { k.Lathe("walnut", Vector3.zero, 14, P(0, 0), P(.09f, 0), P(.085f, .018f), P(.02f, .03f), P(.014f, .07f)); At(V(0, .21f, 0), 0, () => { var pr = new Vector2[9]; for (int i = 0; i < 9; i++) { float a = (i / 8f - .5f) * Mathf.PI; pr[i] = P(Mathf.Cos(a) * .125f, Mathf.Sin(a) * .125f); } k.LatheA("a_cNv", Vector3.zero, 18, 80, pr); var rg = new List<Vector3>(); for (int i = 0; i <= 12; i++) { float a = (-90 + i * 15) * Mathf.Deg2Rad; rg.Add(V(Mathf.Cos(a) * .14f, Mathf.Sin(a) * .14f, 0)); } k.Sweep("goldD", K2.Rect2(.012f, .005f, .0015f, 1), rg, true, 60); foreach (var (a, b, s) in new[] { (20f, 30f, .07f), (80f, 10f, .05f), (150f, 40f, .08f), (210f, -15f, .05f), (285f, 45f, .06f), (330f, -20f, .05f) }) k.At(Quaternion.Euler(-b, a, 0) * V(0, 0, .1215f), Quaternion.Euler(-b, a, 0), () => k.RBox("a_cGr", Vector3.zero, V(s, s * .7f, .010f), .0045f)); }, 0, 23); }, 0, 0, false);
        // 벽시계 + 도시 이름판
        static void A_City(Vector3 p, float yaw, int i, float hour) { Clock(p, yaw, hour); At(p + V(0, -.27f, 0), yaw, () => { k.RBox("dark", V(0, 0, -.006f), V(.44f, .10f, .012f), .003f); A_Pic("city" + i, V(0, 0, -.0125f), .43f, .092f); }); }
        // 보드게임 상자. 앞 그림
        static void A_Game(Vector3 p, float yaw, int i, bool flat = true) => I($"A_game_{i}_{flat}", p, yaw, () => { string[] m = { "green", "red", "navy", "orange", "maroon", "cyan", "a_cOr", "dgrey" }; if (flat) { k.RBox(m[i], V(0, .032f, .135f), V(.29f, .064f, .27f), .003f); A_Pic("bs" + i, V(0, .032f, -.0008f), .27f, .050f); } else { k.RBox(m[i], V(0, .135f, .032f), V(.27f, .27f, .064f), .003f); A_Pic("bg" + i, V(0, .135f, -.0008f), .25f, .25f); } }, 0, 0, false);

        // 전통 의상 옷장 (벽 앞). 왼쪽 문은 살창으로 닫힘, 오른쪽 문은 열림. 안에 설 수 있다
        static void A_Wardrobe(Vector3 p, float yaw) => I("A_wardrobe", p, yaw, () =>
        {
            float w = 1.16f, d = .66f, h = 2.08f; foreach (int s in new[] { -1, 1 }) B("a_mapM", s * w / 2 - .011f, s * w / 2 + .011f, 0, h, -d, 0, .004f); B("a_mapD", -w / 2 + .01f, w / 2 - .01f, .06f, h, -.016f, 0, .002f); B("a_mapL", -w / 2 - .02f, w / 2 + .02f, h, h + .03f, -d - .02f, 0, .005f); B("a_mapM", -w / 2 + .01f, w / 2 - .01f, 0, .06f, -d + .03f, 0, .003f);
            void Door() { float a = .555f; B("a_mapL", .004f, .06f, .07f, h - .005f, -.02f, 0, .003f); B("a_mapL", a - .056f, a, .07f, h - .005f, -.02f, 0, .003f); foreach (var (y0, y1) in new[] { (.07f, .14f), (1.02f, 1.10f), (h - .08f, h - .005f) }) B("a_mapL", .06f, a - .056f, y0, y1, -.02f, 0, .002f); k.Box("a_mapM", .06f, a - .056f, .14f, 1.02f, -.014f, -.006f, "000011"); for (int i = 0; i < 11; i++) At(V(a / 2, 1.14f + i * .080f, -.010f), 0, () => k.Box("a_mapM", -a / 2 + .06f, a / 2 - .056f, -.026f, .026f, -.003f, .003f, "001111"), 24); k.Tube("steel", .007f, 6, 1, V(a - .028f, .98f, -.02f), V(a - .028f, .98f, -.05f), V(a - .028f, 1.18f, -.05f), V(a - .028f, 1.18f, -.02f)); k.ColB(0, a, .07f, h, -.02f, 0); }
            At(V(-w / 2 + .012f, 0, -d), 0, Door); At(V(w / 2 - .012f, 0, -d - .0f), -78, () => { At(V(0, 0, .02f), 180, Door); });
            k.Tube("steel", .012f, 8, 1, V(-w / 2, 1.90f, -d * .48f), V(w / 2, 1.90f, -d * .48f));
            (string m, string n, float x)[] g = { ("a_cOr", "cream", .49f), ("a_cNv", "a_scarf", .425f), ("a_cTe", "white", .36f), ("a_cYe", "maroon", .295f) }; foreach (var (m, n, x) in g) { k.Tube("steel", .003f, 4, 2, V(x, 1.91f, -d * .48f), V(x, 1.86f, -d * .48f), V(x, 1.82f, -d * .48f)); k.Bar("a_mapD", V(x, 1.81f, -d * .48f - .20f), V(x, 1.81f, -d * .48f + .20f), .018f, .014f); k.RBox(m, V(x, 1.60f, -d * .48f), V(.045f, .40f, .46f), .016f); k.RBox(n, V(x, .98f, -d * .48f), V(.052f, .88f, .50f), .018f); k.RBox("white", V(x, 1.76f, -d * .48f - .17f), V(.048f, .10f, .05f), .01f); }
            k.ColB(-w / 2, w / 2, 0, h, -.02f, 0); foreach (int s in new[] { -1, 1 }) k.ColB(s * w / 2 - .012f, s * w / 2 + .012f, 0, h, -d, 0); k.RBox("card", V(-.2f, h + .03f + .09f, -.32f), V(.46f, .18f, .36f), .004f); k.RBox("a_cYe", V(.28f, h + .03f + .05f, -.30f), V(.34f, .10f, .30f), .03f);
        });

        // 바퀴 달린 나무 운반판
        static void A_Dolly(Vector3 p, float yaw) => I("A_dolly", p, yaw, () => { B("plyW", -.38f, .38f, .11f, .145f, -.27f, .27f, .006f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Cyl2("rubber", V(a * .30f - .014f, .045f, b * .20f), Vector3.right, .045f, .028f, 10); k.RBox("iron", V(a * .30f, .088f, b * .20f), V(.06f, .045f, .07f), .006f); } k.ColB(-.38f, .38f, 0, .145f, -.27f, .27f); });
        // 비닐을 씌운 덩어리: 치수만 받는다 (이사 준비)
        static void A_Wrap(string key, Vector3 p, float yaw, float w, float d, float h0, float h1, float bd) => I("A_wrap_" + key, p, yaw, () =>
        {
            k.RBox("a_vinyl", V(0, h0 / 2 + .02f, -d / 2), V(w, h0, d), .045f, 2, V(.01f, .012f, .01f), 3); if (h1 > h0) k.RBox("a_vinyl", V(0, (h0 + h1) / 2 + .01f, -bd / 2), V(w - .02f, h1 - h0 + .06f, bd), .05f, 2, V(.01f, .01f, .01f), 3); foreach (float x in new[] { -w * .31f, w * .31f }) { k.Box("a_tape", x - .024f, x + .024f, .03f, h0 + .034f, -d - .014f, -d - .0135f, "000010"); k.Box("a_tape", x - .024f, x + .024f, h0 + .0345f, h0 + .035f, -d - .0135f, -bd, "000100"); } k.Box("a_tape", -w / 2 - .012f, w / 2 + .012f, h0 * .55f - .024f, h0 * .55f + .024f, -d - .0155f, -d - .015f, "000010");
        }, 0, 0, false);

        static void Kind_lounge(Room r)
        {
            float W = r.W, D = r.D, H = 4.2f, L = TK, R = W - TK, zb = D - TK;
            // ── 왼쪽 벽: 청록 벽, 큰 지도, 세계 시계 다섯 ──
            k.Flat(() => k.Quad("a_wallT", V(L + .002f, .10f, 3.72f), V(L + .002f, 3.95f, 3.72f), V(L + .002f, 3.95f, zb), V(L + .002f, .10f, zb))); B("a_mapM", L, L + .02f, 3.94f, 3.97f, 3.70f, zb, .004f); B("a_mapM", L, L + .02f, 0, 3.97f, 3.70f, 3.73f, .004f);
            float mz = 9.15f; At(V(L + .002f, 2.18f, mz), 270, () => { k.RBox("a_mapM", V(0, 0, -.012f), V(4.76f, 2.12f, .024f), .006f); A_Pic("map", V(0, 0, -.0250f), 4.66f, 2.02f); string[] pin = { "red", "yellow", "blue", "green", "orange" }; for (int i = 0; i < 16; i++) { float x = Rf(-1, 1) > .2f ? Rf(-2.1f, -1.0f) : Rf(-.9f, -.2f), y = Rf(-.2f, .75f); k.Cyl2(pin[i % 5], V(x, y, -.0252f), Vector3.back, .010f, .016f, 7); } });
            float[] hr = { 3.35f, 1.35f, 2.35f, 6.35f, 1.35f }; for (int i = 0; i < 5; i++) A_City(V(L + .002f, 3.66f, mz - 1.9f + i * .95f), 270, i, hr[i]);
            // TV 와 낮은 장
            Tv(V(L + .10f, 1.72f, 5.05f), 270, 1.66f, .935f, "off"); At(V(L, 0, 5.05f), 270, () => { B("a_mapM", -1.0f, 1.0f, .10f, .46f, -.40f, -.01f, .008f); foreach (float x in new[] { -.335f, .335f }) k.Box("a_slatB", x - .003f, x + .003f, .12f, .44f, -.4006f, -.40f, "000010"); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -.36f, -.06f }) k.Cyl("a_brz", V(s * .9f, 0, z), .018f, .10f, 8); k.RBox("dark", V(0, .495f, -.22f), V(.95f, .06f, .09f), .012f); k.RBox("dark", V(-.72f, .485f, -.24f), V(.28f, .045f, .22f), .008f); k.ColB(-1, 1, 0, .46f, -.40f, 0); }); A_Globe(V(L + .20f, .46f, 5.80f));

            // ── 소파 조 1: TV 앞 ──
            Sofa(V(3.50f, 0, 5.05f), 90, 3, "lNavy"); LowTable(V(1.72f, 0, 5.05f), 90, 1.2f, "a_mapM"); A_Pillow(V(3.02f, .45f, 4.50f), 90, "a_cYe", 14); A_Pillow(V(3.02f, .45f, 5.62f), 78, "a_cOr", 14); A_Game(V(1.70f, .43f, 4.80f), 70, 3); A_Mug(V(1.62f, .43f, 5.35f), 20, "a_cTe"); Cup(V(1.86f, .43f, 5.45f)); for (int i = 0; i < 9; i++) At(V(1.72f + Rf(-.16f, .16f), .4305f + i * .0008f, 5.10f + Rf(-.14f, .14f)), Rf(0, 360), () => k.Box(new[] { "a_cYe", "cream", "a_cTe" }[i % 3], -.028f, .028f, 0, .0006f, -.04f, .04f, "000100"));
            // ── 소파 조 2: 지도 앞, 붉은 양탄자 ──
            k.Box("a_soil", .62f, 3.74f, 0, .008f, 7.64f, 10.66f, "110011"); A_Pic("rug", V(2.18f, .0085f, 9.15f), 3.12f, 3.02f, Vector3.right, Vector3.forward, "a_rug"); Sofa(V(L + .10f, .008f, 9.15f), 270, 3, "lOrange"); A_Round(V(1.92f, .008f, 9.15f), .46f, "a_mapL", .42f); A_Arm(V(3.12f, .008f, 8.45f), 104, "a_cTe"); A_Arm(V(3.10f, .008f, 9.85f), 72, "a_cYe"); A_Pillow(V(.62f, .46f, 8.55f), 275, "a_cWh", 14); A_Pillow(V(.64f, .46f, 8.95f), 262, "a_cTe", 18); BookPile(V(1.80f, .43f, 9.32f), 25, 3); A_Mug(V(2.10f, .43f, 8.96f), 120, "a_cOr"); A_Mug(V(2.05f, .43f, 9.38f), 10); A_Pic("mag6", V(1.74f, .4312f, 8.92f), .19f, .26f, Quaternion.Euler(0, 62, 0) * Vector3.right, Quaternion.Euler(0, 62, 0) * Vector3.forward);
            A_MagRack(V(L, 0, 12.18f), 270); A_Plant(V(.48f, 0, 6.92f), 30, 0, "white"); A_Plant(V(.50f, 0, 11.40f), 200, 1, "a_terra");

            // ── 커피 바: 왼쪽 앞 ──
            At(V(1.62f, 0, TK), 180, () =>   // 뒤 조리대 (문 벽에 붙음)
            {
                float a = -1.52f, b = 1.52f; B("a_slat", a, b, .08f, .86f, -.58f, 0, .004f); B("dark", a + .02f, b - .02f, 0, .08f, -.53f, 0, .002f); B("a_mapD", a, b, .86f, .90f, -.62f, 0, .006f); for (int i = 0; i < 5; i++) { float x = a + .304f + i * .608f; if (i < 4) k.Box("a_slatB", x + .302f, x + .306f, .10f, .85f, -.5806f, -.58f, "000010"); B("a_brz", x - .07f, x + .07f, .77f, .782f, -.602f, -.582f, .003f); } k.Box("wtile", a, b, .90f, 1.50f, -.012f, 0, "110110");
                foreach (float y in new[] { 1.62f, 2.02f }) { B("a_mapM", a + .1f, 1.05f, y - .03f, y, -.26f, 0, .005f); for (int i = 0; i < 4; i++) k.Bar("a_brz", V(a + .25f + i * .70f, y - .04f, -.01f), V(a + .25f + i * .70f, y - .04f, -.24f), .016f, .014f); }
                for (int i = 0; i < 9; i++) { if (i == 3 || i == 6) continue; A_Mug(V(a + .28f + i * .13f, 1.62f, -.13f), 60 + i * 25, i % 3 == 0 ? "a_cTe" : i % 3 == 1 ? "porc" : "a_cYe"); } for (int i = 0; i < 4; i++) I("A_jar" + i % 2, V(.12f + i * .17f, 1.62f, -.13f), 0, () => { k.Cyl("glass", Vector3.zero, .055f, .16f, 12); k.Cyl(i % 2 == 0 ? "lBrown" : "cream", V(0, .006f, 0), .050f, .10f, 10); k.Cyl("a_mapD", V(0, .16f, 0), .057f, .022f, 12); }, 0, 0, false);
                for (int i = 0; i < 4; i++) Carton(V(a + .36f + i * .50f + (i > 1 ? .12f : 0), 2.02f, -.14f), 0, .34f, .20f, .22f); A_Plant(V(.88f, 2.02f, -.14f) + V(0, -.0f, 0), 0, 2, "a_terra");
                A_Espresso(V(-.78f, .90f, -.02f), 0); I("A_grinder", V(-.22f, .90f, -.26f), 0, () => { B("dark", -.09f, .09f, 0, .30f, -.12f, .12f, .02f); k.Lathe("glassF", V(0, .30f, 0), 14, P(.05f, 0), P(.085f, .16f), P(.085f, .18f)); k.Cyl("dark", V(0, .48f, 0), .09f, .02f, 14); B("dark", -.04f, .04f, .16f, .20f, -.20f, -.11f, .008f); }, 0, 0, false); Microwave(V(1.16f, .90f, -.30f), 0); B("steel", .22f, .74f, .901f, .905f, -.50f, -.12f, .001f); k.Box("gi", .26f, .70f, .9052f, .9056f, -.46f, -.18f, "000100"); k.Tube("chrome", .011f, 8, 3, V(.48f, .90f, -.09f), V(.48f, 1.14f, -.09f), V(.48f, 1.18f, -.16f), V(.48f, 1.12f, -.22f));
                k.ColB(a, b, 0, .90f, -.62f, 0); A_Pic("menu", V(1.26f, 1.92f, -.018f), .52f, .64f); k.RBox("a_mapD", V(1.26f, 1.92f, -.008f), V(.56f, .68f, .016f), .004f);
            });
            At(V(1.42f, 0, 2.50f), 180, () =>   // 앞 카운터 (앞 = 손님 쪽 +z)
            {
                float a = -1.32f, b = 1.32f; B("a_mapD", a - .02f, b + .02f, 1.06f, 1.10f, -.34f, .28f, .007f); k.Box("a_slatB", a, b, .06f, 1.06f, -.052f, -.03f, "110011"); for (int i = 0; i < 33; i++) { float x = a + .04f + i * .080f; k.Box(i % 2 == 0 ? "a_mapL" : "a_mapM", x - .024f, x + .024f, .06f, 1.06f, -.078f, -.052f, "110010"); } B("dark", a, b, 0, .06f, -.04f, .0f, .002f); foreach (float x in new[] { a, 0, b }) B("a_mapM", x - .012f, x + .012f, .0f, 1.06f, -.03f, .26f, .004f); B("a_mapM", a, b, .50f, .52f, -.03f, .24f, .003f); B("a_mapM", a, b, .08f, .10f, -.03f, .24f, .003f); k.Tube("steel", .016f, 8, 1, V(a + .1f, .20f, -.17f), V(b - .1f, .20f, -.17f)); foreach (float x in new[] { a + .25f, 0, b - .25f }) k.Tube("steel", .010f, 6, 1, V(x, .20f, -.17f), V(x, .20f, -.05f));
                Carton(V(-.62f, .10f, .12f), 4, .50f, .30f, .22f); Carton(V(.55f, .10f, .12f), -3, .44f, .26f, .22f); for (int i = 0; i < 4; i++) Cup(V(.3f + i * .11f, .52f, .10f), "cardW"); k.ColB(a, b, 0, 1.10f, -.10f, .27f);
                I("A_tipjar", V(-1.02f, 1.10f, -.06f), 0, () => { k.Cyl("glass", Vector3.zero, .06f, .15f, 12); for (int i = 0; i < 6; i++) k.Cyl("goldD", V((i % 3 - 1) * .018f, .006f + i * .004f, (i % 2) * .02f - .01f), .013f, .003f, 8); }, 0, 0, false); A_Mug(V(.35f, 1.10f, -.16f), 200, "a_cTe"); A_Mug(V(.62f, 1.10f, -.02f), 80); BookPile(V(-.62f, 1.10f, -.04f), 30, 2);
            }); A_BarSt(V(.72f, 0, 3.02f), 6, "a_cOr"); A_BarSt(V(1.42f, 0, 3.05f), -14, "a_cTe"); A_BarSt(V(2.12f, 0, 3.00f), 20, "a_cOr"); Bin(V(2.95f, 0, .98f), 2);
            for (int i = 0; i < 3; i++) A_Pend(V(.62f + i * .80f, 2.15f, 2.50f), H - 2.15f);

            // ── 앞벽 오른쪽: 게시판, 옷장, 화분 ──
            At(V(7.22f, 1.62f, TK), 180, () => { k.RBox("orwood", V(0, 0, -.012f), V(2.12f, .93f, .024f), .006f); A_Pic("lang", V(0, 0, -.0248f), 2.02f, .84f); }); At(V(7.22f, 0, TK), 180, () => { B("a_mapL", -.9f, .9f, .78f, .805f, -.36f, 0, .005f); foreach (int s in new[] { -1, 1 }) { B("a_brz", s * .84f - .012f, s * .84f + .012f, 0, .78f, -.34f, -.31f, .003f); B("a_brz", s * .84f - .012f, s * .84f + .012f, .75f, .78f, -.34f, -.0f, .003f); } k.ColB(-.9f, .9f, 0, .8f, -.36f, 0); A_Pic("post", V(.55f, .8066f, -.19f), .30f, .13f, Vector3.right, Vector3.forward); BookPile(V(-.62f, .805f, -.19f), 8, 4); k.RBox("a_cYe", V(.02f, .83f, -.18f), V(.24f, .05f, .17f), .01f); for (int i = 0; i < 5; i++) k.Cyl2(new[] { "red", "blue", "green", "dark", "orange" }[i], V(-.30f + i * .032f, .812f, -.22f), V(.2f, 0, 1), .006f, .13f, 6); });
            A_Wardrobe(V(9.18f, 0, TK), 180); Hide("옷장", V(9.47f, 0, TK + .33f), 0, V(9.40f, 0, 1.45f), 1.88f); A_Plant(V(3.72f, 0, .48f), 60, 0, "a_terra"); A_Plant(V(6.35f, .0f, .62f) + V(-.02f, 0, -.12f), 10, 1, "white");

            // ── 오른쪽 창가: 높은 긴 탁자와 바 의자 ──
            At(V(9.16f, 0, 4.85f), 90, () => I("A_hightab", Vector3.zero, 0, () => { B("a_mapD", -1.6f, 1.6f, 1.00f, 1.045f, -.27f, .27f, .008f); foreach (int s in new[] { -1, 1 }) { foreach (float z in new[] { -.21f, .21f }) B("a_brz", s * 1.45f - .022f, s * 1.45f + .022f, 0, 1.0f, z - .022f, z + .022f, .004f); B("a_brz", s * 1.45f - .022f, s * 1.45f + .022f, .02f, .05f, -.21f, .21f, .003f); } B("a_brz", -1.45f, 1.45f, .18f, .215f, .19f, .225f, .004f); B("a_brz", -1.45f, 1.45f, .93f, .97f, -.015f, .015f, .003f); k.ColB(-1.6f, 1.6f, 0, 1.05f, -.27f, .27f); })); for (int i = 0; i < 4; i++) A_BarSt(V(8.62f - (i == 2 ? .22f : 0), 0, 3.70f + i * .78f), 270 + (i == 2 ? 38 : i * 7 - 8), i % 2 == 0 ? "a_cTe" : "a_cOr"); A_Laptop(V(9.12f, 1.045f, 4.45f), 272); A_Mug(V(9.10f, 1.045f, 4.05f), 60); BookPile(V(9.22f, 1.045f, 5.35f), 85, 3); Cup(V(9.05f, 1.045f, 5.9f), "red"); for (int i = 0; i < 3; i++) A_Pend(V(9.1f, 2.2f, 3.85f + i * 1.0f), H - 2.2f); Battery(V(9.20f, 1.045f, 4.95f), 20);

            // ── 가운데 오른쪽: 둥근 탁자 두 개 ──
            A_Round(V(6.95f, 0, 3.05f), .45f); Chair(V(6.22f, 0, 2.95f), 264, "lLime"); Chair(V(7.10f, 0, 3.84f), 8, "lOrange"); Chair(V(7.55f, 0, 2.48f), 122, "white"); A_Game(V(6.88f, .72f, 2.86f), 15, 0); A_Game(V(6.90f, .784f, 2.88f), -4, 5); Cup(V(7.12f, .72f, 3.24f));
            A_Round(V(6.85f, 0, 6.35f), .45f); Chair(V(6.05f, 0, 6.55f), 284, "lOrange"); Chair(V(7.05f, 0, 7.13f), 14, "lNavy"); Chair(V(6.98f, 0, 5.52f), 188, "lLime"); for (int i = 0; i < 3; i++) Sheet(V(6.8f + i * .07f, .7215f + i * .0004f, 6.3f + i * .06f), i * 40 + 10, 1 + i); A_Mug(V(7.08f, .72f, 6.18f), 10, "a_cYe");

            // ── 안쪽 창 밑: 보드게임 선반, 지구본 ──
            At(V(4.98f, 0, zb), 0, () =>
            {
                float w = 2.9f, h = .86f, d = .36f; foreach (float y in new[] { .06f, .45f, h - .025f }) B("a_mapL", -w / 2, w / 2, y, y + .025f, -d, -.01f, .004f); for (int i = 0; i < 6; i++) { float x = -w / 2 + .0125f + i * (w - .025f) / 5; B("a_mapM", x - .0125f, x + .0125f, 0, h - .02f, -d + .005f, -.01f, .004f); } k.Box("a_mapD", -w / 2, w / 2, .06f, h - .02f, -.02f, -.012f, "000010"); k.ColB(-w / 2, w / 2, 0, h, -d, 0);
                int q = 0; for (int c = 0; c < 5; c++) for (int row = 0; row < 2; row++) { float x = -w / 2 + .30f + c * .575f, y = row == 0 ? .085f : .475f; int n = (c * 3 + row * 2) % 5; if (c == 3 && row == 1) { for (int i = 0; i < 2; i++) A_Game(V(x - .12f + i * .24f, y, -d + .05f + i * .05f), i * 12 - 6, (q++ * 3) % 8, false); continue; } for (int i = 0; i < n; i++) A_Game(V(x + (i % 2) * .02f - .06f, y + i * .0645f, -d + .03f), (i * 5 % 7) - 3, (q++ * 3 + c) % 8); if (n < 3) A_Game(V(x + .14f, y + n * .0645f, -d + .04f), 5, (q++ * 5 + 1) % 8); }
                A_Plant(V(-1.18f, h, -.18f), 0, 2, "white"); A_Plant(V(1.22f, h, -.18f), 90, 2, "a_terra"); A_Game(V(.1f, h, -.33f), -8, 6); A_Globe(V(-.55f, h, -.18f));
            });
            // ── 안쪽 오른편: 비닐 씌운 가구와 상자 ──
            Sofa(V(9.72f, 0, 8.95f), 90, 3, "lNavy"); A_Wrap("sofa", V(9.74f, 0, 8.95f), 90, 2.30f, .92f, .50f, .87f, .34f); Sofa(V(8.35f, 0, zb - .28f), 0, 2, "lNavy"); A_Wrap("sofa2", V(8.35f, 0, zb - .25f), 0, 1.68f, .92f, .50f, .87f, .34f);
            A_Round(V(7.35f, 0, 9.75f), .45f); At(V(7.35f, .752f, 9.75f), 24, () => I("A_tabtop", Vector3.zero, 0, () => { k.Lathe("white", V(0, 0, 0), 20, P(0, 0), P(.43f, .002f), P(.45f, .014f), P(.45f, .022f), P(0, .028f)); k.Cyl("dgrey", V(0, .028f, 0), .10f, .02f, 12); k.Cyl("white", V(0, .048f, 0), .034f, .60f, 12); k.Lathe("white", V(0, .63f, 0), 16, P(.04f, 0), P(.20f, .012f), P(.25f, .024f), P(.25f, .030f), P(0, .032f)); })); k.Box("card", 6.95f, 7.75f, .722f, .750f, 9.40f, 10.10f, "110111");
            Carton(V(9.35f, 0, 10.75f), 4, .56f, .40f, .40f); Carton(V(9.38f, .402f, 10.74f), -6, .50f, .36f, .38f); Carton(V(9.36f, .764f, 10.75f), 8, .44f, .30f, .34f, true); Carton(V(9.40f, 0, 11.38f), 88, .50f, .36f, .38f); Carton(V(9.42f, .362f, 11.38f), 80, .48f, .34f, .36f); A_Pic("boxlab", V(9.35f, .22f, 10.5455f) + V(0, 0, .0f), .26f, .13f, Quaternion.Euler(0, 4, 0) * Vector3.right); for (int i = 0; i < 3; i++) Chair(V(6.55f + i * .02f, i * .0f, 11.0f + i * .62f), 80 + i * 13, i == 1 ? "white" : "lNavy");
            At(V(8.64f, .095f, 8.95f), 0, () => I("A_rugroll", Vector3.zero, 90, () => { k.Cyl2("maroon", V(-1.1f, 0, 0), Vector3.right, .094f, 2.2f, 14); foreach (float x in new[] { -.7f, .7f }) k.Cyl2("a_tape", V(x - .025f, 0, 0), Vector3.right, .0955f, .05f, 14); k.Cyl2("a_soil", V(-1.104f, 0, 0), Vector3.right, .05f, 2.208f, 10); })); A_Case(V(5.62f, 0, 11.6f), 200, "a_cOr"); A_Case(V(5.12f, 0, 11.45f), 168, "a_cartB", false); A_Dolly(V(7.95f, 0, 10.95f), 12); Carton(V(7.95f, .15f, 10.95f), 14, .56f, .40f, .40f); Carton(V(7.93f, .552f, 10.94f), 4, .48f, .34f, .36f);
            // 앞벽: 커피 바 쪽은 주황 벽, 게시판 위는 천으로 싼 동그란 흡음판
            k.Flat(() => k.Quad("a_wallO", V(3.36f, .10f, L + .0015f), V(3.36f, H, L + .0015f), V(L, H, L + .0015f), V(L, .10f, L + .0015f))); B("a_mapM", 3.35f, 3.375f, .10f, H, L, L + .015f, .003f);
            foreach (var (x, y, q, m) in new[] { (6.45f, 2.95f, .42f, "a_felt"), (7.32f, 3.38f, .34f, "a_feltO"), (7.55f, 2.66f, .26f, "a_feltG"), (8.28f, 3.12f, .46f, "a_cTe"), (9.18f, 3.45f, .30f, "a_cYe"), (9.20f, 2.72f, .24f, "a_felt"), (5.55f, 3.42f, .40f, "a_feltG"), (4.55f, 3.10f, .30f, "a_cYe"), (4.02f, 3.62f, .24f, "a_feltO") }) k.Cyl2(m, V(x, y, L), Vector3.forward, q, .045f, 20);

            // ── 천장: 보, 레일, 유리 등, 만국기, 덕트 ──
            foreach (float z in new[] { 4.30f, 8.65f }) k.Box("conc", L, R, H - .38f, H, z - .18f, z + .18f, "001011"); foreach (float z in new[] { 2.1f, 6.5f, 10.8f }) { A_Track(V(3.1f, 3.52f, z), 0, H - 3.52f); A_Track(V(6.9f, 3.52f, z), 0, H - 3.52f); } A_Cass(V(5.0f, 3.62f, 5.35f), H - 3.62f); A_Cass(V(5.0f, 3.62f, 10.0f), H - 3.62f); foreach (var q in new[] { V(2.0f, 2.62f, 9.15f), V(6.95f, 2.62f, 3.05f), V(6.85f, 2.62f, 6.35f), V(7.35f, 2.62f, 9.75f) }) A_Pend(q, H - q.y);
            A_Flags(V(L + .02f, 3.42f, 3.60f), V(R - .02f, 3.46f, 2.6f), .42f, 0); A_Flags(V(L + .02f, 3.40f, 6.2f), V(R - .02f, 3.46f, 6.95f), .46f, 3); A_Flags(V(L + .02f, 3.42f, 12.2f), V(R - .02f, 3.46f, 10.3f), .50f, 7);
            foreach (float z in new[] { 1.5f, 7.6f }) { Sprinkler(V(3.4f, H, z)); Sprinkler(V(7.2f, H, z + .4f)); } Smoke(V(5.6f, H, 7.2f)); Cctv(V(9.5f, H, .6f)); for (int i = 0; i < 7; i++) Sheet(V(Rf(4.1f, 6.0f), .001f + i * .0004f, Rf(2.6f, 10.5f)), Rf(0, 360)); CeilStain(V(8.6f, H - .004f, 11.6f), 1.5f);
        }
    }
}
