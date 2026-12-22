using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 107 공부방: 칸막이 책상 14자리. 자리마다 두고 간 것이 다르다. 9번 자리 스탠드가 아직 켜져 있다
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_study(Room r) => new() { wall = "wallP", floor = "carpG", ceil = "ctile", baseb = "walnut", win = NightOf(r) };
        // 독서실 책상: 원점 = 바닥, 뒷면(벽 쪽) 가운데. 앉는 쪽 -z. 폭 w. high = 위 선반까지 있는 것. side 판은 양쪽 (이웃과 겹치지 않게 왼쪽 판만, last 면 오른쪽도)
        static void H_Carrel(Vector3 p, float yaw, float w, bool high, bool last) => I($"H_carrel_{F1(w)}_{high}_{last}", p, yaw, () =>
        {
            string m = high ? "maple" : "oakl"; float d = .62f, h = .73f, t = high ? 1.36f : 1.13f; k.Box(m, -w / 2, w / 2, h - .028f, h, -d, -.018f, "001101"); B(m, -w / 2, w / 2, h - .029f, h + .001f, -d - .004f, -d + .012f, .004f); k.Box(m, -w / 2, w / 2, .06f, t, -.018f, 0, "000111"); void Side(float x) { B(m, x - .011f, x + .011f, 0, t, -d * (high ? .80f : .72f), -.0f, .003f); B(m, x - .011f, x + .011f, 0, h - .03f, -d + .02f, -d * .7f, .003f); } Side(-w / 2); if (last) Side(w / 2);
            if (high) { B(m, -w / 2 + .012f, w / 2 - .012f, 1.14f, 1.16f, -.26f, -.018f, .003f); k.Box("lgrey", -w * .36f, w * .36f, 1.128f, 1.139f, -.22f, -.18f, "111010"); k.Box("lamp", -w * .35f, w * .35f, 1.1265f, 1.128f, -.215f, -.185f, "001000"); } else k.Box("H_felt", -w / 2 + .012f, w / 2 - .012f, h + .02f, t - .03f, -.0205f, -.0185f, "000010");
            B("white", w * .5f - .14f, w * .5f - .05f, h + .05f, h + .11f, -.028f, -.018f, .002f); foreach (int s in new[] { -1, 1 }) k.Box("dark", w * .5f - .095f + s * .018f - .004f, w * .5f - .095f + s * .018f + .004f, h + .07f, h + .09f, -.0285f, -.028f, "000010");
            k.ColB(-w / 2, w / 2, h - .05f, h, -d, 0); k.ColB(-w / 2, w / 2, 0, t, -.03f, 0); k.ColB(-w / 2 - .011f, -w / 2 + .011f, 0, t, -d, 0); if (last) k.ColB(w / 2 - .011f, w / 2 + .011f, 0, t, -d, 0);
        });
        static void H_Blanket(Vector3 p, float yaw, string m) => I("H_blanket_" + m, p, yaw, () => { k.RBox(m, V(0, .505f, -.02f), V(.46f, .035f, .42f), .014f, 2, V(0, .008f, 0)); k.Curtain(m, V(-.25f, 0, -.22f), V(.10f, 0, -.245f), .16f, .51f, .09f, .014f, 4); k.RBox(m, V(.06f, .53f, .06f), V(.28f, .03f, .24f), .013f); }, 0, 0, false);
        static void H_BackCoat(Vector3 p, float yaw, string m) => I("H_backcoat_" + m, p, yaw, () => { k.RBox(m, V(0, 1.045f, .235f), V(.46f, .05f, .12f), .022f); k.RBox(m, V(0, .78f, .315f), V(.45f, .52f, .035f), .016f, 2, V(0, 0, .01f)); foreach (int s in new[] { -1, 1 }) k.Bar(m, V(s * .22f, 1.03f, .27f), V(s * .255f, .52f, .29f), .075f, .085f, .028f); }, 0, 0, false);
        static void H_Laptop(Vector3 p, float yaw, bool open = true, string m = "lgrey") => I($"H_laptop_{open}_{m}", p, yaw, () => { B(m, -.16f, .16f, 0, .014f, -.11f, .11f, .004f); if (open) { k.Box("dark", -.145f, .145f, .0142f, .0148f, -.02f, .09f, "000100"); k.Box("dgrey", -.04f, .04f, .0142f, .0146f, -.095f, -.035f, "000100"); At(V(0, .012f, .11f), 0, () => { B(m, -.16f, .16f, 0, .215f, -.002f, .006f, .003f); k.Box("off", -.152f, .152f, .012f, .207f, -.0026f, -.0022f, "000010"); }, 16); } else B(m, -.16f, .16f, .0145f, .022f, -.11f, .11f, .003f); }, 0, 0, false);
        // 자리마다 남은 것. 원점 = 책상 윗면 가운데, 앉는 쪽 -z. 의자 자리는 부르는 쪽에서
        static void H_Seat(int s, float w)
        {
            float b = -.06f; switch (s)
            {
                case 0: BookPile(V(-.22f, 0, .10f), 4, 6); H_OpenBook(V(.05f, 0, -.16f), 3, "navy"); H_Pens(V(.30f, 0, .14f)); H_Note(V(-.10f, .20f, .235f), 0, 0, -4); H_Note(V(-.01f, .22f, .235f), 0, 2, 3); H_Stand(V(.30f, 0, .02f), -25); break;
                case 1: H_Laptop(V(0, 0, -.06f), -5); Cup(V(.27f, 0, .05f)); Cup(V(.33f, 0, .14f)); Sheet(V(-.28f, 0, -.12f), 12, 3); Sheet(V(-.26f, .001f, -.10f), -6, 0); break;
                case 2: for (int i = 0; i < 6; i++) I("H_can_" + i % 2, V(-.30f + i * .072f, 0, .15f - i % 2 * .05f), i * 50, () => { k.Lathe(i % 2 == 0 ? "blue" : "red", Vector3.zero, 10, P(.022f, 0), P(.026f, .006f), P(.026f, .125f), P(.021f, .133f), P(0, .131f)); k.Cyl("steel", V(0, .131f, 0), .020f, .002f, 10); }, 0, 0, false); H_OpenBook(V(.08f, 0, -.17f), -8, "maroon"); H_Note(V(.0f, .19f, .235f), 0, 1, 2); break;
                case 3: Carton(V(-.10f, 0, .0f), 6, .40f, .26f, .30f, true); BookPile(V(.26f, 0, -.04f), 14, 8); break;
                case 4: H_Stand(V(-.28f, 0, .04f), 24, "dark"); BookPile(V(.22f, 0, .08f), -8, 3); H_PaperPile(V(-.02f, 0, -.14f), 6, 9); H_Tumbler(V(.36f, 0, -.10f), "H_mint"); for (int i = 0; i < 4; i++) H_Note(V(-.22f + i * .10f, .17f + i % 2 * .09f, .235f), 0, i, i * 5 - 8); break;
                case 5: Papers(V(0, 0, -.05f), 5, .14f, .10f); I("H_calc", V(.28f, 0, -.12f), 14, () => { B("dark", -.04f, .04f, 0, .014f, -.075f, .075f, .004f); k.Box("H_mint", -.03f, .03f, .0142f, .0146f, .035f, .062f, "000100"); for (int i = 0; i < 16; i++) k.Box("lgrey", -.030f + i % 4 * .016f, -.018f + i % 4 * .016f, .0142f, .017f, -.065f + i / 4 * .022f, -.050f + i / 4 * .022f, "110111"); }, 0, 0, false); Bottle(V(-.32f, 0, .12f)); break;
                case 6: H_Note(V(.04f, .19f, .235f), 0, 1, -3, .09f); break;
                case 7: BookRowBox(V(-.1f, 0, .10f)); H_OpenBook(V(.02f, 0, -.18f), 2, "green"); H_Pens(V(.32f, 0, .10f)); break;
                case 8: H_Stand(V(.27f, 0, .05f), -22); Bottle(V(-.30f, 0, .10f), false, "glassD"); Sheet(V(0, 0, -.14f), 4, 2); H_Note(V(-.15f, .18f, .235f), 0, 3, 4); break;
                default: Sheet(V(.05f, 0, -.08f), 20 + s * 9, s % 4); if (s % 2 == 0) Cup(V(.25f, 0, .1f), "red", true); break;
            }
        }
        static void BookRowBox(Vector3 p) => I("H_bookrow", p, 0, () => { BookRow(-.22f, .20f, 0, -.04f, 1, .2f); foreach (int s in new[] { -1, 1 }) k.Box("lgrey", s * .222f - .0015f, s * .222f + .0015f, 0, .16f, -.05f, .11f); }, 0, 0, false);
        static void Kind_study(Room r)
        {
            float W = r.W, D = r.D, H = 2.75f, R = W - TK, L = TK, Z = D - TK; string[] ch = { "clothK", "clothB" };
            // ── 문 벽 쪽 여섯 자리 (칸막이 높은 것, 벽을 봄)
            float w1 = .98f; for (int i = 0; i < 6; i++)
            {
                float x = 1.05f + i * w1; H_Carrel(V(x, 0, TK), 180, w1, true, i == 0); int s = new[] { 0, 4, 6, 2, 7, 3 }[i]; At(V(x, .732f, TK + .30f), 180, () => H_Seat(s, w1)); At(V(x, 0, TK), 180, () => { H_Num(V(.0f, 1.275f, -.0186f), .10f, .05f, 6 - i); });
                float cz = TK + Rf(.82f, 1.02f), yw = Rf(-14, 14); if (i == 2) { cz = TK + .62f; yw = 0; } OChair(V(x + Rf(-.05f, .05f), 0, cz), yw, ch[0]); if (s == 4) H_Blanket(V(x, 0, cz), yw, "H_pinkb"); if (s == 0) H_BackCoat(V(x, 0, cz), yw, "khaki"); if (s == 2) H_Bag(V(x + .34f, 0, TK + .36f), 170, "navy"); if (s == 7) H_Blanket(V(x, 0, cz), yw, "H_bluef"); At(V(x, 1.16f, TK), 180, () => { if (i % 3 == 0) BookPile(V(-.2f, 0, -.16f), 90, 3); if (i == 3) { H_Tumbler(V(.2f, 0, -.14f), "teal"); } if (i == 5) Carton(V(0, 0, -.145f), 0, .34f, .16f, .20f); });
            }
            // ── 창 쪽 여덟 자리 (낮은 칸막이, 창을 봄)
            float w2 = .96f; for (int i = 0; i < 8; i++)
            {
                float x = .75f + i * w2, zb = Z - .27f; H_Carrel(V(x, 0, zb), 0, w2, false, i == 7); int s = new[] { 1, 9, 5, 8, 0, 10, 4, 11 }[i]; At(V(x, .732f, zb - .30f), 0, () => H_Seat(s, w2)); At(V(x, 0, zb), 0, () => H_Num(V(-.36f, 1.06f, -.0210f), .08f, .04f, 7 + i)); float cz = zb - Rf(.80f, 1.05f), yw = 180 + Rf(-16, 16); if (i == 5) { cz = zb - 1.15f; yw = 120; } OChair(V(x + Rf(-.05f, .05f), 0, cz), yw, ch[1]); if (s == 8) H_Blanket(V(x, 0, cz), yw, "H_must"); if (s == 5) H_BackCoat(V(x, 0, cz), yw, "navy"); if (i == 6) H_Blanket(V(x, 0, cz), yw, "H_mint"); if (i == 0) H_Bag(V(x + .30f, 0, zb - .34f), 10, "maroon");
                if (s == 8) { At(V(x, .732f, zb - .30f), 0, () => At(V(.27f, 0, .05f), -22, () => { k.At(V(0, .43f, -.07f), Quaternion.Euler(8, 0, 0), () => k.Box("lampOn", -.134f, .134f, -.0128f, -.0122f, -.025f, .025f, "001000")); LitSpot(V(0, .41f, -.07f), V(0, -1, -.15f), C(1f, .86f, .62f), 2.2f, 2.6f, 130); })); Lit(V(x, 1.05f, zb - .45f), C(1f, .84f, .60f), .30f, 3.2f); }
            }
            // ── 왼쪽 벽 사물함, 오른쪽 벽 안내·공기청정기
            Lockers(V(L, 0, 2.45f), 270, 4, "cabG"); H_Bag(V(L + .22f, 1.82f, 2.2f), 250, "H_felt"); Carton(V(L + .21f, 1.82f, 2.78f), 92, .36f, .20f, .30f); H_Sign(V(L, 2.25f, 2.45f), 270, 0, .9f);
            CleanLocker(V(R, 0, 2.55f), 90, "cabB"); Hide("보관함", V(R - .29f, 0, 2.55f), 270, V(R - 1.15f, 0, 2.55f), 1.8f); Bookcase(V(R, 0, 1.55f), 90, 1, .85f, 1.95f, "walnut"); I("H_purifier", V(R, 0, 3.45f), 90, () => { B("white", -.19f, .19f, .02f, .86f, -.34f, -.02f, .03f); B("lgrey", -.17f, .17f, 0, .03f, -.32f, -.04f); for (int i = 0; i < 14; i++) k.Box("dgrey", -.15f, .15f, .12f + i * .030f, .130f + i * .030f, -.3406f, -.3402f, "000010"); k.Box("off", -.06f, .06f, .70f, .75f, -.3408f, -.3402f, "000010"); for (int i = 0; i < 9; i++) k.Box("gi", -.15f + i * .034f, -.135f + i * .034f, .8602f, .8606f, -.28f, -.08f, "000100"); k.ColB(-.19f, .19f, 0, .86f, -.34f, 0); });
            AcStand(V(R, 0, Z - .45f), 90); At(V(R, 1.62f, 3.45f), 90, () => { H_Pic(V(0, 0, -.006f), .80f, .30f, 512, 916, 768, 1012); H_Frame(.81f, .31f, "steel", .02f, .012f); }); Cooler(V(9.35f, 0, TK + .20f), 180); Bin(V(8.85f, 0, TK + .20f), 0); Clock(V(L, 1.62f, 4.05f), 270, 1.1f); Battery(V(.75f + 5 * w2 + .12f, .735f, Z - .27f - .20f)); H_Stand(V(.75f + 5 * w2 - .25f, .732f, Z - .27f - .22f), 20, "dark"); Poster(V(6.62f + .36f, 1.6f, TK + .001f), 180, 7, .38f, .76f);
            I("H_slipper", V(5.85f, 0, 1.32f), 30, () => { foreach (int s in new[] { -1, 1 }) { B("navy", s * .06f - .045f, s * .06f + .045f, 0, .018f, -.13f, .13f, .008f); At(V(s * .06f, .03f, -.05f), 0, () => k.RBox("grey", V(0, .010f, 0), V(.095f, .035f, .10f), .015f)); } }, 0, 0, false); I("H_umbrella", V(R - .12f, 0, .55f), 20, () => { k.Lathe("navy", V(0, .05f, 0), 8, P(.004f, 0), P(.018f, .06f), P(.028f, .50f), P(.020f, .56f)); k.Cyl("chrome", Vector3.zero, .004f, .7f, 6); k.Tube("dark", .009f, 6, 3, V(0, .60f, 0), V(0, .78f, 0), V(.03f, .82f, 0), V(.06f, .78f, 0)); }, 0, 8, false);
            Mess(V(4.2f, .001f, 2.4f), 3.0f, .45f, 7); FloorStain(V(3.4f, .0005f, 2.4f), 10, 1.3f, 1.0f, 2); CeilStain(V(2.4f, H, 2.0f), 1.3f); CeilStain(V(8.6f, H, 3.4f), 1.0f); WallStain(V(R - .001f, 1.9f, .75f), 90, .9f, 1.3f, 0);
        }
    }
}
