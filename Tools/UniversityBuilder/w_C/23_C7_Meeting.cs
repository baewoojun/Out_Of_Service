using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 603 임원 회의실(마지막 이사회가 열린 방), 705 대학원 세미나실(이삿짐 싸다 만 연구실 회의실), 1003 평범한 회의실(ㄷ자 탁자, 치워 둔 의자와 칸막이)
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_meeting(Room r) => r.num == "603"
            ? new() { wall = "C_wallC", lo = "C_pewD", dado = 1.0f, rail = "C_trim", floor = "C_carpD", baseb = "C_trim", win = NightOf(r), fcu = false, blinds = false }
            : r.num == "705" ? new() { wall = "C_meetW7", lo = "C_meetW7", floor = "vinylB", winB = false }
            : new() { wall = "C_meetW10", lo = "C_meetL10", dado = .95f, rail = "lgrey", floor = "carpG", winB = false };
        static void Mats_C7()
        {
            K2.Mt("C_meetW7", "plaster", 2.4f, 200, 204, 204, .6f, 0, .5f); K2.Mt("C_meetW10", "plaster", 2.4f, 214, 204, 184, .6f, 0, .5f); K2.Mt("C_meetL10", "paint", 1.5f, 128, 140, 128, .8f, 0, .5f); K2.Mt("C_meetS", "textile", .4f, 44, 58, 92, .5f, 0, 1); K2.Mt("C_meetCur", "fleece", .6f, 62, 72, 92, .5f, 0, .5f); K2.Mt("C_meetY", null, 1, 236, 214, 96, .5f);
        }
        static void Kind_meeting(Room r) { if (r.num == "603") C_MeetBoard(r); else if (r.num == "705") C_MeetGrad(r); else C_MeetPlain(r); }

        // ── 소품 ──
        // 벽 인터폰. p = 벽면 위 가운데
        static void C_Intercom(Vector3 p, float yaw) => I("C_intercom", p, yaw, () =>
        {
            k.RBox("ivory", V(0, 0, -.02f), V(.21f, .25f, .04f), .010f); k.RBox("lgrey", V(-.056f, 0, -.056f), V(.054f, .215f, .034f), .014f); k.Box("off", .0f, .085f, .035f, .095f, -.0408f, -.0404f, "000010");
            for (int i = 0; i < 12; i++) k.Box("dgrey", .002f + (i % 3) * .029f, .024f + (i % 3) * .029f, -.088f + (i / 3) * .027f, -.069f + (i / 3) * .027f, -.0440f, -.040f, "111110"); k.Box("dgrey", .0f, .085f, .104f, .108f, -.0408f, -.0404f, "000010");
            k.Tube("lgrey", .004f, 5, 3, V(-.056f, -.108f, -.052f), V(-.075f, -.22f, -.05f), V(-.02f, -.30f, -.04f), V(.035f, -.22f, -.03f), V(.025f, -.128f, -.022f));
        }, 0, 0, false);
        // 포개 쌓는 회의 의자. 원점 = 바닥 가운데, 앞 = -z
        static void C_MChair(Vector3 p, float yaw, string m = "C_meetS") => I("C_mchair_" + m, p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 }) { k.Tube("chrome", .011f, 6, 1, V(s * .235f, .0f, -.22f), V(s * .225f, .43f, -.19f)); k.Tube("chrome", .011f, 6, 1, V(s * .235f, .0f, .23f), V(s * .225f, .43f, .17f), V(s * .215f, .62f, .20f), V(s * .205f, .87f, .245f)); k.Tube("chrome", .010f, 6, 1, V(s * .225f, .42f, -.19f), V(s * .225f, .42f, .17f)); }
            k.RBox(m, V(0, .455f, -.01f), V(.42f, .055f, .42f), .022f); k.Box("dark", -.19f, .19f, .418f, .428f, -.19f, .17f, "111011"); At(V(0, .70f, .226f), 0, () => { k.RBox(m, V(0, 0, -.012f), V(.41f, .30f, .04f), .018f); k.RBox("dark", V(0, 0, .012f), V(.40f, .29f, .014f), .006f); }, 10); k.Col(V(0, .43f, 0), V(.46f, .86f, .46f));
        });
        // 회의 탁자 한 대. 원점 = 바닥 가운데, 앉는 쪽 = -z, 반대쪽에 가림판
        static void C_MTable(Vector3 p, float yaw, float w = 1.5f, float d = .6f, string top = "oakl") => I($"C_mtable_{F1(w)}_{F1(d)}_{top}", p, yaw, () =>
        {
            k.RBox(top, V(0, .706f, 0), V(w, .028f, d), .005f); foreach (int s in new[] { -1, 1 }) { float x = s * (w / 2 - .07f); B("dgrey", x - .02f, x + .02f, .03f, .692f, -.03f, .03f, .004f); B("dgrey", x - .025f, x + .025f, 0, .03f, -d / 2 + .03f, d / 2 - .03f, .006f); B("dgrey", x - .02f, x + .02f, .664f, .692f, -d / 2 + .06f, d / 2 - .06f, .003f); }
            B("lgrey", -w / 2 + .09f, w / 2 - .09f, .34f, .68f, d / 2 - .085f, d / 2 - .07f, .003f); k.ColB(-w / 2, w / 2, 0, .72f, -d / 2, d / 2);
        });
        // 노트북. 쓰는 사람 쪽 = -z
        static void C_Laptop(Vector3 p, float yaw, bool open = true) => I("C_laptop" + open, p, yaw, () =>
        {
            B("lgrey", -.16f, .16f, 0, .014f, -.11f, .11f, .004f); if (open) { k.Box("dgrey", -.14f, .14f, .0142f, .0146f, -.085f, .03f, "000100"); k.Box("dgrey", -.045f, .045f, .0142f, .0146f, .045f, .095f, "000100"); At(V(0, .014f, .112f), 0, () => { B("lgrey", -.16f, .16f, 0, .215f, -.004f, .005f, .003f); k.Box("off", -.148f, .148f, .012f, .203f, -.0046f, -.0042f, "000010"); }, 18); } else B("lgrey", -.16f, .16f, .0145f, .024f, -.11f, .11f, .004f);
        }, 0, 0, false);
        // 바퀴 달린 화면 받침. 원점 = 바닥 가운데, 화면 = -z
        static void C_TvCart(Vector3 p, float yaw) => I("C_tvcart", p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 }) { B("dgrey", s * .36f - .03f, s * .36f + .03f, .06f, .10f, -.32f, .32f, .01f); foreach (float z in new[] { -.29f, .29f }) k.Cyl("rubber", V(s * .36f, 0, z), .028f, .06f, 8); B("dgrey", s * .20f - .025f, s * .20f + .025f, .10f, 1.72f, -.02f, .03f, .006f); }
            B("dgrey", -.39f, .39f, .06f, .10f, -.03f, .03f, .01f); B("dgrey", -.34f, .34f, .60f, .62f, -.26f, .06f, .006f); B("dgrey", -.27f, .27f, 1.14f, 1.46f, -.034f, -.02f, .003f); Tv(V(0, 1.30f, -.078f), 0, 1.22f, .69f, "off", false); B("dark", -.17f, .17f, .62f, .67f, -.22f, -.02f, .006f); k.Box("off", -.05f, .0f, .64f, .655f, -.2204f, -.2202f, "000010"); k.ColB(-.62f, .62f, 0, 1.7f, -.32f, .32f);
        });
        // 배 모양 회의 탁자. 원점 = 바닥 가운데, 긴 쪽 = x, 반 길이 a
        static float C_BoatW(float x, float a) { float u = x / a; return .56f + .22f * (1 - u * u); }
        static void C_BoatTable(Vector3 p, float yaw, float a = 2.2f) => I("C_boat_" + F1(a), p, yaw, () =>
        {
            List<Vector2> O(float sx, float dw) { var o = new List<Vector2>(); const int n = 12; for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(-a, a, i / (float)n); o.Add(P(x * sx, -(C_BoatW(x, a) - dw))); } for (int i = n; i >= 0; i--) { float x = Mathf.Lerp(-a, a, i / (float)n); o.Add(P(x * sx, C_BoatW(x, a) - dw)); } return o; }
            C_Ext("C_deskP", O(1, 0), .708f, .75f); C_Ext("C_pewD", O(.985f, .03f), .66f, .708f);
            foreach (int s in new[] { -1, 1 }) { B("C_pewD", s * 1.25f - .28f, s * 1.25f + .28f, .04f, .66f, -.19f, .19f, .012f); B("C_pewD", s * 1.25f - .40f, s * 1.25f + .40f, 0, .04f, -.29f, .29f, .008f); }
            B("C_pewD", -.97f, .97f, .30f, .62f, -.02f, .02f, .004f); foreach (float x in new[] { -.95f, .95f }) { k.Box("C_brz", x - .15f, x + .15f, .7502f, .7516f, -.065f, .065f, "110111"); k.Box("dark", x - .10f, x + .10f, .7516f, .7519f, -.012f, .012f, "000100"); }
            k.ColB(-a, a, 0, .75f, -.62f, .62f);
        });
        // 열쇠 꾸러미
        static void C_Keys(Vector3 p, float yaw) => I("C_keys", p, yaw, () => { var q = new List<Vector3>(); for (int i = 0; i < 8; i++) { float t = i * Mathf.PI / 4; q.Add(V(Mathf.Cos(t) * .015f, .003f, Mathf.Sin(t) * .015f)); } k.Sweep("steel", K2.Circle(.0014f, 4), q, true, 80, Vector3.up, true); for (int i = 0; i < 3; i++) At(V(.012f, .002f + i * .0012f, 0), i * 38 - 30, () => { k.Box("C_brass", .0f, .022f, 0, .002f, -.011f, .011f, "111111"); k.Box("C_brass", .022f, .058f, 0, .002f, -.004f, .004f, "111111"); }); k.Box("C_meetY", -.05f, -.012f, .001f, .004f, -.012f, .012f, "111111"); }, 0, 0, false);
        // 의사봉과 받침
        static void C_Gavel(Vector3 p, float yaw) => I("C_gavel", p, yaw, () => { k.Lathe("C_pewD", Vector3.zero, 12, P(0, 0), P(.055f, 0), P(.06f, .008f), P(.052f, .022f), P(0, .022f)); k.Cyl2("C_pewD", V(.02f, .050f, -.02f), V(1, 0, .3f), .028f, .085f, 10); k.Cyl2("C_pewD", V(.06f, .050f, -.008f), V(-.3f, -.06f, 1), .009f, .23f, 7); }, 0, 0, false);
        // 덮고 자던 담요(2인 소파 위). 원점 = 소파 원점
        static void C_Blanket(Vector3 p, float yaw, string m = "C_knit") => I("C_blanket_" + m, p, yaw, () => k.Sweep(m, K2.Rect2(.92f, .028f, .012f, 1), new[] { V(0, .05f, -.90f), V(0, .12f, -.872f), V(0, .40f, -.862f), V(0, .468f, -.825f), V(0, .476f, -.60f), V(0, .486f, -.37f), V(0, .56f, -.318f), V(0, .68f, -.30f) }, true, 35, Vector3.forward, false, true, true), 0, 0, false);

        // ── 603 임원 회의실 ── 9.0 × 8.5, 문 x=6.8
        static void C_MeetBoard(Room r)
        {
            float W = r.W, D = r.D, H = 2.75f, xr = W - TK, zb = D - TK, tx = 4.25f, tz = 4.35f; const float a = 2.2f; const string cur = "C_meetCur";
            C_BoatTable(V(tx, 0, tz), 0, a);
            float[] cx = { -1.72f, -.86f, 0, .86f, 1.72f }, pn = { .36f, .42f, .36f, .66f, .38f }, yn = { 4, -7, 0, 24, -3 }, ps = { .38f, .36f, 1.05f, .37f, .44f }, ys = { -5, 3, 158, 0, 9 };
            for (int i = 0; i < 5; i++) { C_Exec(V(tx + cx[i], 0, tz - C_BoatW(cx[i], a) - pn[i]), 180 + yn[i]); C_Exec(V(tx + cx[i], 0, tz + C_BoatW(cx[i], a) + ps[i]), ys[i]); }
            C_Exec(V(tx + a + .78f, 0, tz - .22f), 90 - 38, "C_chrC");
            At(V(tx, .752f, tz), 0, () =>
            {
                for (int i = 0; i < 5; i++) foreach (int s in new[] { -1, 1 }) { float z = s * (C_BoatW(cx[i], a) - .21f); if (i == 3 && s < 0) { Sheet(V(cx[i] + .06f, 0, z + .05f), 31); continue; } Sheet(V(cx[i], 0, z), s < 0 ? 180 + (i * 5 - 9) : i * 4 - 7, 1); if ((i + (s > 0 ? 1 : 0)) % 2 == 0) k.Cyl2("dark", V(cx[i] + .17f, .006f, z), V(.2f, 0, 1), .0045f, .14f, 6); if ((i * 3 + s) % 4 != 0) Bottle(V(cx[i] - .22f, 0, z + s * -.07f)); }
                C_Name(V(a - .34f, 0, 0), 90, 0); Sheet(V(a - .62f, 0, .02f), 268, 1); Sheet(V(a - .60f, .0009f, .04f), 262, 2); C_Gavel(V(a - .40f, 0, -.26f), 200); C_Mug(V(a - .52f, 0, .30f), 40); C_Tray(V(0, 0, 0), 4); Binders(V(-.60f, 0, .04f), 84, 4); BookPile(V(.55f, 0, -.03f), 12, 3); Cup(V(cx[3] - .1f, 0, -.34f), "cardW", true); I("C_confphone", V(-1.5f, 0, 0), 30, () => { k.Lathe("dark", Vector3.zero, 3, P(0, 0), P(.15f, 0), P(.15f, .012f), P(.05f, .038f), P(0, .04f)); k.Cyl("dgrey", V(0, .04f, 0), .045f, .004f, 12); k.Box("off", -.02f, .02f, .0442f, .0446f, -.012f, .012f, "000100"); }, 0, 0, false);
            });
            C_Crump(V(tx + cx[3] + .1f, .752f, tz - .42f)); C_Crump(V(tx + .95f, 0, tz - 1.62f), .9f); C_Crump(V(tx + 1.4f, 0, tz - 1.85f));
            // 왼쪽 벽: 큰 화면과 낮은 장, 반쯤 빈 책장, 싸다 만 상자
            Tv(V(TK + .09f, 1.56f, tz), 270, 1.9f, 1.07f, "off"); C_Sideboard(V(TK, 0, tz), 270, 2.2f, .62f, "C_pewD", "C_pew"); At(V(TK, .621f, tz), 270, () => { k.RBox("dark", V(-.55f, .012f, -.22f), V(.05f, .022f, .17f), .006f); BookPile(V(.62f, 0, -.22f), 80, 3); C_Poin(V(-.88f, 0, -.21f), 0, true); });
            Bookcase(V(TK, 0, 1.70f), 270, 1, 1.0f, 1.95f, "C_pewD"); Bookcase(V(TK, 0, 2.715f), 270, 2, 1.0f, 1.95f, "C_pewD"); C_PackedBox(V(.92f, 0, 2.0f), 76, 0); Carton(V(.88f, 0, 2.66f), 96, .46f, .30f, .36f);
            C_Frame(V(TK, 1.62f, 6.55f), 270, cTree, .84f, .61f, "C_pew", .06f); Carton(V(.50f, 0, 6.28f), 82, .50f, .36f, .40f); Carton(V(.48f, .361f, 6.31f), 97, .44f, .30f, .36f, true); C_PackedBox(V(.58f, 0, 5.74f), 262, 1);
            // 오른쪽 벽(좌장 뒤): 큰 액자, 깃대 둘, 벽등
            C_Frame(V(xr, 1.68f, tz), 90, cLand2, 1.24f, .93f, "C_pew", .07f); C_Flag(V(xr - .34f, 0, tz - 1.22f), 70, "white", "C_wine"); C_Flag(V(xr - .34f, 0, tz + 1.22f), 110, "navy", "C_satin"); foreach (int s in new[] { -1, 1 }) C_Sconce(V(xr, 2.05f, tz + s * 2.0f), 90);
            AcStand(V(xr, 0, .82f), 90); Plant(V(xr - .45f, 0, 6.95f), .95f); Bin(V(xr - .35f, 0, 1.55f), 0);
            // 문 벽: 찻장, 외투 걸이, 인터폰
            C_Sideboard(V(3.5f, 0, TK), 180, 2.4f, .82f, "C_pewD", "C_pew"); At(V(3.5f, .821f, TK), 180, () => { C_Kettle(V(-.92f, 0, -.21f), 50); C_Mug(V(-.62f, 0, -.16f), 10); C_Mug(V(-.50f, 0, -.24f), 150); C_Mug(V(-.38f, 0, -.15f), 80); C_Tray(V(.12f, 0, -.21f), 0); Bottle(V(.48f, 0, -.16f)); Bottle(V(.56f, 0, -.24f)); C_Tissue(V(.84f, 0, -.20f), 6); });
            C_Frame(V(3.5f, 1.66f, TK), 180, cLand1, .84f, .63f, "C_pew", .06f); Clock(V(5.25f, 2.25f, TK), 180, 9.67f); C_Intercom(V(5.95f, 1.38f, TK), 180); Sock(V(5.70f, 1.25f, TK + .001f), 180, true);
            I("C_rail110", V(1.12f, 0, TK + .36f), 0, () => C_RailGeo(1.0f)); C_Garment(V(.88f, 1.49f, TK + .36f), 3, "C_ink", 1); C_Hanger(V(1.14f, 1.49f, TK + .36f), -4); C_Hanger(V(1.30f, 1.49f, TK + .36f), 6);
            // 창 벽: 커튼 상자와 두꺼운 커튼(왼쪽 구석이 숨는 곳), 나무 덮개
            k.Box("C_pewD", TK, xr, 2.52f, H, zb - .80f, zb - .77f, "001010"); k.Box("C_pewD", TK, xr, 2.52f, 2.55f, zb - .77f, zb - .60f, "001101");
            C_Cur(cur, V(TK + .02f, 0, zb - .68f), V(.55f, 0, zb - .68f), .02f, 2.60f, .11f, .04f); C_Cur(cur, V(.74f, 0, zb - .68f), V(1.24f, 0, zb - .68f), .02f, 2.60f, .11f, .04f); C_Cur(cur, V(1.26f, 0, zb - .66f), V(1.26f, 0, zb - .03f), .02f, 2.60f, .11f, .035f); C_Cur(cur, V(xr - .95f, 0, zb - .68f), V(xr - .03f, 0, zb - .68f), .02f, 2.60f, .075f, .05f);
            Hide("커튼 뒤", V(.65f, 0, zb - .33f), 180, V(.80f, 0, zb - 1.42f), 2.4f);
            for (int i = 0; i < 3; i++) C_RadCover(V(2.45f + i * 2.12f, 0, zb), 0, 2.08f, .80f, .30f, "C_pewD"); At(V(0, .801f, zb - .15f), 0, () => { C_Poin(V(2.1f, 0, 0), 20, true); BookPile(V(4.9f, 0, 0), 84, 3); Bottle(V(5.6f, 0, .02f)); Carton(V(6.7f, 0, -.01f), 3, .40f, .24f, .26f); });
            Papers(V(4.4f, .001f, 6.6f), 3, .5f, .3f); Papers(V(6.2f, .001f, 2.2f), 2, .3f, .3f); FloorStain(V(2.6f, .0005f, 6.4f), 30, 1.0f, .8f, 3); CeilStain(V(5.6f, H, 6.3f), 1.4f); CeilStain(V(2.2f, H, 2.6f), 1.0f, 2); CeilHole(V(7.5f, H, 6.6f), 1);
        }

        // ── 705 대학원 세미나실 ── 8.8 × 6.5, 문 x=2.2, 창 없음
        static void C_MeetGrad(Room r)
        {
            float W = r.W, D = r.D, H = 2.75f, xr = W - TK, zb = D - TK, tx = 4.7f, tz = 3.25f;
            FoldTable(V(tx - .9f, 0, tz - .3f), 0, 1.8f, .6f, "oakl"); FoldTable(V(tx + .905f, 0, tz - .3f), 0, 1.8f, .6f, "oakl"); FoldTable(V(tx - .9f, 0, tz + .305f), 0, 1.8f, .6f, "oakl"); FoldTable(V(tx + .91f, 0, tz + .31f), 1.5f, 1.8f, .6f, "oakl");
            OChair(V(3.45f, 0, 2.18f), 180 + 14, "clothK"); FoldChair(V(4.65f, 0, 2.22f), 174, "lBlack"); OChair(V(5.85f, 0, 1.98f), 180 + 38, "clothB"); OChair(V(3.6f, 0, 4.36f), -9, "clothK"); SChair(V(4.85f, 0, 4.30f), 8); OChair(V(6.0f, 0, 4.52f), 32, "clothB"); OChair(V(2.42f, 0, 3.2f), 270 - 12, "lBlack");
            At(V(tx, .730f, tz), 0, () =>
            {
                C_Laptop(V(-1.22f, 0, -.34f), 8, true); C_Laptop(V(1.25f, 0, .30f), 172, false); Papers(V(-.2f, .0005f, 0), 9, 1.2f, .38f); Carton(V(.22f, 0, .06f), 22, .33f, .045f, .33f); BookPile(V(-.62f, 0, .30f), 14, 4); Binders(V(1.52f, 0, -.20f), 96, 3);
                Cup(V(-.95f, 0, .12f)); Cup(V(.62f, 0, -.22f)); Cup(V(.72f, 0, -.30f)); Cup(V(-.15f, 0, -.36f), "cardW", true); Cup(V(1.05f, 0, -.05f)); Bottle(V(-1.55f, 0, .10f)); Bottle(V(.50f, 0, .34f), true); C_Mug(V(-.40f, 0, -.28f), 70); C_Mug(V(1.62f, 0, .32f), 200, "C_armA"); C_Keys(V(.86f, 0, .30f), 40); C_Headset(V(-1.52f, 0, .34f), 30); foreach (int i in new[] { 0, 1, 2 }) k.Cyl2(new[] { "dark", "red", "blue" }[i], V(.05f + i * .03f, .007f, .36f + i * .02f), V(1, 0, .15f * i), .007f, .13f, 6);
            });
            C_Crump(V(tx - .7f, .730f, tz + .05f)); C_Crump(V(tx + 1.3f, .730f, tz + .1f), .9f); C_Crump(V(5.3f, 0, 4.9f)); C_Crump(V(3.1f, 0, 4.7f), .9f);
            // 맞은편 벽: 화이트보드(이전 일정), 낮잠 소파, 사물함
            Whiteboard(V(4.6f, 1.45f, zb), 0, 3.6f, 1.2f); At(V(4.6f, 1.45f, zb), 0, () => { C_P("C_atlas", V(-.86f, .0f, -.0192f), Vector3.right, Vector3.up, 1.56f, 1.077f, cWb); string[] sm = { "C_meetY", "C_dryP", "C_meetY", "cyan", "C_meetY", "C_dryP" }; for (int i = 0; i < 6; i++) At(V(.55f + (i % 3) * .34f + (i / 3) * .08f, .30f - (i / 3) * .42f, -.0194f), 0, () => k.Box(sm[i], -.038f, .038f, -.038f, .038f, -.0006f, 0, "000010"), 0, (i * 37) % 13 - 6); });
            Sofa(V(1.30f, 0, zb), 0, 2, "lGrey"); C_Blanket(V(1.12f, 0, zb), 0); k.At(V(1.82f, .52f, zb - .40f), Quaternion.Euler(-24, 12, 8), () => k.RBox("C_armA", Vector3.zero, V(.40f, .11f, .36f), .05f)); C_Shoes(V(1.55f, 0, zb - 1.12f), 200, "C_bookK");
            SteelCab(V(6.90f, 0, zb), 0, true); CleanLocker(V(8.16f, 0, zb), 0); Hide("사물함", V(8.16f, 0, zb - .29f), 180, V(7.95f, 0, zb - 1.5f), 1.85f);
            // 오른쪽 벽: 내린 화면, 인쇄기 탁자, 책장
            RollScreen(V(xr, 2.56f, 3.0f), 90, 2.2f, 1.25f); Projector(V(5.6f, H, 3.0f), 270); FoldTable(V(xr - .33f, 0, 2.2f), 90, 1.2f, .6f, "oakl"); Printer(V(xr - .06f, .730f, 2.42f), 90); At(V(xr - .33f, 0, 2.2f), 90, () => { for (int i = 0; i < 3; i++) k.RBox("paper1", V(-.38f, .756f + i * .052f, .02f + i * .01f), V(.22f, .05f, .30f), .004f); Carton(V(-.25f, 0, .05f), 5, .44f, .30f, .36f); Carton(V(.28f, 0, .02f), -6, .40f, .26f, .34f, true); });
            Bookcase(V(xr, 0, 4.68f), 90, 0, .9f, 1.95f, "oakl"); Plant(V(xr - .42f, 0, .52f), .9f);
            // 왼쪽 벽: 간식 자리
            Fridge(V(TK, 0, 1.95f), 270, 1.45f); FoldTable(V(TK + .33f, 0, 3.08f), 90, 1.2f, .6f, "oakl"); Microwave(V(TK + .03f, .730f, 2.80f), 270); At(V(TK + .33f, .730f, 3.08f), 270, () => { C_Kettle(V(.22f, 0, .05f), 30); C_Mug(V(.40f, 0, -.12f), 100); Cup(V(.05f, 0, -.18f), "red"); Cup(V(.14f, 0, -.22f), "red"); Cup(V(.48f, 0, .12f)); C_Tissue(V(-.05f, 0, -.16f), 80); });
            Recycle(V(TK, 0, 4.42f), 270); Bin(V(TK + .28f, 0, 5.30f), 1);
            // 문 벽: 게시판, 반쯤 빈 책장, 이삿짐
            Board(V(.92f, 1.52f, TK), 180, 1.2f, .9f); Carton(V(.48f, 0, .40f), 4, .50f, .36f, .40f); Carton(V(.50f, .361f, .42f), -8, .44f, .30f, .36f); Carton(V(1.06f, 0, .36f), 88, .44f, .30f, .36f, true);
            Sock(V(2.95f, 1.25f, TK + .001f), 180, true); C_Intercom(V(3.18f, 1.38f, TK), 180); Clock(V(3.3f, 2.25f, TK), 180, 2.3f); Bookcase(V(4.05f, 0, TK), 180, 1, .9f, 1.95f, "oakl"); Bookcase(V(4.97f, 0, TK), 180, 2, .9f, 1.95f, "oakl");
            C_PackedBox(V(5.85f, 0, .40f), 186, 0); C_PackedBox(V(6.48f, 0, .44f), 172, 2); Carton(V(7.25f, 0, .40f), 5, .50f, .36f, .40f); Carton(V(7.27f, .361f, .42f), -9, .44f, .30f, .36f); Carton(V(7.86f, 0, .46f), 74, .48f, .34f, .38f); C_Paper(V(6.2f, 1.58f, TK), 180, cCal, .36f, .48f, -1.2f); C_Paper(V(6.9f, 1.55f, TK), 180, cPos2, .34f, .48f, 1.5f);
            Papers(V(3.4f, .001f, 5.0f), 5, .7f, .5f); Papers(V(6.4f, .001f, 1.5f), 3, .4f, .3f); FloorStain(V(6.6f, .0005f, 4.7f), 40, 1.0f, .8f, 1); FloorStain(V(1.4f, .0005f, 3.6f), 10, .8f, .6f, 2); CeilStain(V(3.0f, H, 2.0f), 1.3f); CeilStain(V(6.8f, H, 5.0f), 1.1f, 2); CeilHole(V(2.7f, H, 4.5f), 3);
        }

        // ── 1003 평범한 회의실 ── 8.8 × 6.5, 문 x=2.2, 창 없음
        static void C_MeetPlain(Room r)
        {
            float W = r.W, D = r.D, H = 2.75f, xr = W - TK, zb = D - TK, tx = 5.4f, tz = 3.4f;
            for (int i = 0; i < 3; i++) { C_MTable(V(tx - 1.5f + i * 1.503f, 0, tz - .9f), 0); C_MTable(V(tx - 1.5f + i * 1.503f, 0, tz + .9f), 180); } C_MTable(V(tx - 2.555f, 0, tz), 90, 1.2f);
            foreach (var (x, dz, y) in new[] { (-1.75f, .40f, 5f), (-.72f, .37f, -6f), (.42f, .52f, 16f), (1.62f, .38f, -4f) }) C_MChair(V(tx + x, 0, tz - 1.2f - dz), 180 + y);
            foreach (var (x, dz, y) in new[] { (-1.55f, .38f, 4f), (-.25f, .44f, -12f), (1.3f, .40f, 7f) }) C_MChair(V(tx + x, 0, tz + 1.2f + dz), y); C_MChair(V(tx - 2.855f - .40f, 0, tz + .05f), 270 - 8);
            for (int s = 0; s < 2; s++) for (int j = 0; j < (s == 0 ? 5 : 3); j++) C_MChair(V(4.05f + s * .62f, j * .125f, .40f + j * .034f), 180 + s * 3);
            At(V(tx, .722f, tz - .9f), 0, () => { foreach (float x in new[] { -1.75f, -.72f, .42f, 1.62f }) Sheet(V(x + .03f, 0, -.10f), 180 + (x * 9) % 7); Cup(V(-1.48f, 0, .08f)); Cup(V(-.40f, 0, .12f)); Cup(V(.78f, 0, -.02f), "cardW", true); Bottle(V(-1.0f, 0, .14f)); Bottle(V(1.30f, 0, .10f)); C_Tissue(V(.05f, 0, .14f), 4); k.Cyl2("dark", V(-.56f, .006f, -.10f), V(1, 0, .3f), .0045f, .14f, 6); k.Cyl2("blue", V(1.84f, .006f, -.05f), V(.2f, 0, 1), .0045f, .14f, 6); });
            At(V(tx, .722f, tz + .9f), 0, () => { C_Laptop(V(-1.55f, 0, .08f), 184, false); Sheet(V(-.25f, 0, .10f), 6); Sheet(V(-.22f, .0009f, .08f), 14); Binders(V(.55f, 0, -.05f), 5, 4); BookPile(V(1.3f, 0, .06f), 80, 2); Cup(V(1.62f, 0, -.10f)); Cup(V(-.62f, 0, -.06f)); k.RBox("dark", V(1.95f, .012f, .0f), V(.05f, .022f, .17f), .006f); });
            At(V(tx - 2.555f, .722f, tz), 90, () => { Phone(V(.30f, 0, .05f), 180); Sheet(V(-.10f, 0, -.08f), 184); k.Cyl2("red", V(.08f, .006f, -.12f), V(1, 0, .2f), .0045f, .14f, 6); });
            Battery(V(tx + 1.05f, .726f, tz + .86f)); /* 복도 쪽 줄은 의자 더미와 상자에 막혀 손이 닿지 않는다 → 창 쪽 통로에서 닿는 줄에 둔다 */ Papers(V(tx + .2f, .001f, tz), 3, .6f, .3f); C_Crump(V(tx - .8f, 0, tz + .2f));
            // 오른쪽 벽: 화이트보드, 달력, 화면 받침
            Whiteboard(V(xr, 1.45f, tz), 90, 3.0f, 1.2f); At(V(xr, 1.45f, tz), 90, () => { string[] mg = { "red", "blue", "C_meetY", "green" }; foreach (var (x, y, ro, j) in new[] { (-1.18f, .14f, 2f, 0), (-.93f, .10f, -3f, 1), (1.12f, .22f, 1.5f, 2) }) At(V(x, y, -.0192f), 0, () => { k.Box("paper1", -.105f, .105f, -.1485f, .1485f, -.0006f, 0, "000010"); for (int i = 0; i < 6; i++) k.Box("dgrey", -.085f, .085f - (i % 3) * .03f, .085f - i * .035f, .091f - i * .035f, -.0009f, -.0006f, "000010"); k.Cyl2(mg[j], V(0, .125f, -.0006f), Vector3.back, .014f, .007f, 8); }, 0, ro); for (int i = 0; i < 4; i++) k.Cyl2(mg[i], V(1.30f + (i % 2) * .05f, -.38f - (i / 2) * .05f, -.0186f), Vector3.back, .014f, .007f, 8); }); C_Paper(V(xr, 1.52f, tz + 1.98f), 90, cCal, .42f, .56f, .8f); C_TvCart(V(8.12f, 0, 1.02f), 90 - 32);
            // 맞은편 벽: 게시판, 캐비닛, 칸막이로 가린 구석
            Board(V(4.9f, 1.52f, zb), 0, 2.4f, 1.1f, false); At(V(4.9f, 1.52f, zb), 0, () => { C_P("C_atlas", V(-.86f, .08f, -.0196f), Vector3.right, Vector3.up, .36f, .50f, cPos1); foreach (var (x, y, w, h, ro) in new[] { (-.30f, .16f, .21f, .297f, 3f), (-.02f, .10f, .21f, .297f, -4f), (.36f, .18f, .297f, .21f, 2f), (.78f, .05f, .21f, .297f, -2f), (.30f, -.22f, .15f, .10f, 8f) }) At(V(x, y, -.0196f), 0, () => { k.Box("paper1", -w / 2, w / 2, -h / 2, h / 2, -.0006f, 0, "000010"); k.Box("red", -.008f, .008f, h / 2 - .028f, h / 2 - .012f, -.004f, -.0006f, "111110"); for (int i = 0; i < 5; i++) k.Box("dgrey", -w / 2 + .02f, w / 2 - .02f - (i % 3) * .02f, h / 2 - .07f - i * .035f, h / 2 - .064f - i * .035f, -.0009f, -.0006f, "000010"); }, 0, ro); });
            Clock(V(7.0f, 2.25f, zb), 0, 11.92f); SteelCab(V(8.18f, 0, zb), 0); FileCab(V(7.44f, 0, zb), 0, 1); Carton(V(8.15f, 1.832f, zb - .22f), 6, .44f, .26f, .32f);
            Partition(V(.64f, 0, zb - .92f), 0, 1.0f, 1.8f, "clothB"); Partition(V(1.36f, 0, zb - .47f), 90, .86f, 1.8f, "clothB"); Partition(V(2.12f, 0, zb - .05f), 0, 1.2f, 1.2f, "clothB"); Partition(V(2.20f, 0, zb - .11f), 2, 1.2f, 1.2f, "clothB");
            Hide("칸막이 뒤", V(.70f, 0, zb - .46f), 130, V(1.30f, 0, zb - 1.55f), 1.8f);
            // 왼쪽 벽: 물·차 자리
            AcStand(V(.55f, 0, TK), 180); Cooler(V(TK + .20f, 0, 1.72f), 270); FoldTable(V(TK + .33f, 0, 2.78f), 90, 1.2f, .6f, "oakl"); At(V(TK + .33f, .730f, 2.78f), 270, () => { C_Kettle(V(-.30f, 0, .04f), 20); for (int i = 0; i < 5; i++) Cup(V(.02f + (i % 3) * .085f, 0, -.10f + (i / 3) * .10f)); C_Tray(V(.36f, 0, .12f), 90); Carton(V(-.36f, 0, -.16f), 10, .22f, .10f, .14f, true); });
            Recycle(V(TK, 0, 4.22f), 270); C_Paper(V(TK, 1.56f, 2.78f), 270, cPos2, .34f, .48f, 1.2f);
            // 문 벽: 포개 둔 의자, 상자, 게시판, 인터폰
            Sock(V(2.95f, 1.25f, TK + .001f), 180, true); C_Intercom(V(3.18f, 1.38f, TK), 180); Board(V(6.4f, 1.52f, TK), 180, 1.8f, 1.0f); Carton(V(5.75f, 0, .36f), 4, .50f, .36f, .40f); Carton(V(5.77f, .361f, .37f), -7, .46f, .30f, .36f); Carton(V(6.38f, 0, .38f), 12, .44f, .30f, .36f, true); Bin(V(7.05f, 0, .34f), 2);
            FloorStain(V(tx, .0005f, tz + .1f), 20, 1.1f, .8f, 2); FloorStain(V(1.4f, .0005f, 3.3f), 70, .9f, .7f, 3); CeilStain(V(6.6f, H, 2.0f), 1.3f); CeilStain(V(2.4f, H, 4.8f), 1.1f, 2); CeilHole(V(6.9f, H, 5.3f), 2);
        }
    }
}
