using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 310·511·B108 비품실 (8.8×6.5, 창 없음, 문 x=2.2). 세 곳이 다르다
//   310 교구 창고: 강의 기자재를 새 건물로 옮기려고 상자에 담다 만 곳. 가운데 분류 탁자와 짐수레
//   511 미화 비품실: 휴지·세제 선반, 청소 수레, 걸레 개수대. 오른쪽 구석은 미화원 쉼터(평상, 찻상, 걸어 둔 조끼)
//   B108 전산 폐기물: 팔레트에 쌓은 빈 본체, 브라운관 화면, 자판 더미. 작업대에서 하드디스크를 뚫다 말았다
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_supply(Room r) => r.id == "511" ? new() { wall = "wallP", lo = "wtile", dado = 1.25f, rail = "lgrey", floor = "ftile", ceil = "ctile" }
            : r.id == "B108" ? new() { wall = "conc", lo = "conc", floor = "D_suFloor", ceil = "plaster", baseb = null }
            : new() { wall = "wallP", lo = "dadoC", dado = .95f, rail = "oakl", floor = "vinyl", ceil = "ctile" };
        static void Mats_D8() { K2.Mt("D_suFloor", "paint", 2.2f, 96, 100, 98, 1.05f, 0, .5f); K2.Mt("D_suWrap", null, 1, 232, 236, 240, .9f); K2.Mt("D_suPink", "leather", .5f, 226, 96, 122, 1.0f, 0, .2f); K2.Mt("D_suVest", "jersey", .4f, 58, 112, 96, .5f, 0, 1); K2.Mt("D_suSea", null, 1, 52, 108, 168, .85f); K2.Mt("D_suBag", null, 1, 60, 96, 170, .92f); K2.Mt("D_suPcb", null, 1, 34, 96, 58, .7f); }

        // ── 선반 ── 앵글 선반 한 칸: 폭 1.2, 깊이 .5, 높이 2.0, 단 4개(윗면 y = .15 .72 1.29 1.86). 뒷면 가운데가 원점, 앞 -z
        static readonly float[] D_SuY = { .15f, .72f, 1.29f, 1.86f };
        static void D_SuRack(Vector3 p, float yaw, int v = 0) => I("d_su_rack_" + v, p, yaw, () =>
        {
            const float w = 1.2f, d = .5f, h = 2.0f; string m = v == 2 ? "blue" : v == 1 ? "lgrey" : "ivory", mb = v == 2 ? "orange" : m, md = v == 2 ? "plyW" : m;
            foreach (int a in new[] { -1, 1 }) foreach (float z in new[] { -.022f, -d + .022f }) k.Box(m, a * (w / 2 - .02f) - .02f, a * (w / 2 - .02f) + .02f, 0, h, z - .02f, z + .02f, "110111");
            foreach (float y in D_SuY) { k.Box(md, -w / 2 + .04f, w / 2 - .04f, y - .016f, y, -d + .006f, -.006f, "001100"); foreach (float z in new[] { -.012f, -d + .012f }) k.Box(mb, -w / 2 + .04f, w / 2 - .04f, y - .058f, y - .001f, z - .011f, z + .011f, "001111"); foreach (int a in new[] { -1, 1 }) k.Box(mb, a * (w / 2 - .012f) - .010f, a * (w / 2 - .012f) + .010f, y - .058f, y - .001f, -d + .04f, -.04f, "110100"); }
            foreach (int a in new[] { -1, 1 }) k.Bar(m, V(a * (w / 2 - .005f), .22f, -d + .04f), V(a * (w / 2 - .005f), .68f, -.04f), .003f, .024f, .0008f);
            k.Col(V(0, h / 2, -d / 2), V(w, h, d));
        });
        // 상자 하나 (가운데 바닥이 x,y,z). 선반 짐 안에서 쓴다
        static void D_SuCtn(float x, float y, float z, float w, float h, float d, float yaw = 0, bool lab = false, string m = "card") => At(V(x, y, z), yaw, () => { k.RBox(m, V(0, h / 2, 0), V(w, h, d), .004f); k.Box("cream", -.025f, .025f, h, h + .001f, -d / 2, d / 2, "000100"); k.Box("cream", -.025f, .025f, h - .07f, h, -d / 2 - .001f, -d / 2, "000010"); if (lab) D_Im("label", V(w * .16f, h * .46f, -d / 2 - .0026f), Vector3.right, Vector3.up, .15f, .112f); });
        // 빈 컴퓨터 본체 (가운데 바닥이 원점, 앞 -z, .18×.40×.42). v: 짝수 검정, 홀수 누런 흰색 / 2·3 은 옆판이 떨어져 속이 보임
        static void D_SuPc(Vector3 p, float yaw, int v = 0, float pitch = 0, float roll = 0) => I("d_su_pc_" + v % 4, p, yaw, () =>
        {
            bool bk = v % 2 == 0, op = v % 4 >= 2; string m = bk ? "dark" : "D_bone", mb = bk ? "dgrey" : "ivory";
            B(m, -.09f, .09f, 0, .40f, -.20f, .21f, .005f); k.RBox(mb, V(0, .20f, -.208f), V(.176f, .39f, .022f), .006f); for (int i = 0; i < 2; i++) k.Box(bk ? "dark" : "D_bone", -.072f, .072f, .295f + i * .045f, .332f + i * .045f, -.2202f, -.2196f, "000010"); k.Box("steel", -.072f, .072f, .245f, .262f, -.2202f, -.2196f, "000010"); k.Cyl2("steel", V(.045f, .205f, -.219f), Vector3.back, .012f, .004f, 8); for (int i = 0; i < 4; i++) k.Box("gi", -.06f, .06f, .04f + i * .02f, .05f + i * .02f, -.2202f, -.2196f, "000010"); D_Im("asset", V(-.04f, .205f, -.2204f), Vector3.right, Vector3.up, .06f, .042f);
            k.Box("steel", -.085f, .085f, .01f, .39f, .2102f, .2106f, "000001"); k.Box("gi", -.07f, .02f, .30f, .38f, .2108f, .2110f, "000001");
            if (op) { k.Box("gi", -.0906f, -.0902f, .015f, .385f, -.185f, .195f, "100000"); k.Box("D_suPcb", -.0912f, -.0908f, .06f, .30f, -.06f, .18f, "100000"); k.Box("steel", -.0916f, -.0912f, .30f, .38f, .05f, .19f, "100000"); k.Box("steel", -.0916f, -.0912f, .03f, .15f, -.17f, -.07f, "100000"); k.Box("ivory", -.0916f, -.0912f, .15f, .21f, -.02f, .08f, "100000"); }
        }, pitch, roll, false);
        // 브라운관 화면 (받침 가운데가 원점, 앞 -z, 깊이 -.21 ~ +.19)
        static void D_SuCrt(Vector3 p, float yaw, float pitch = 0) => I("d_su_crt", p, yaw, () =>
        {
            k.RBox("D_bone", V(0, .215f, -.17f), V(.40f, .36f, .08f), .012f); k.Box("off", -.162f, .162f, .085f, .345f, -.2106f, -.2102f, "000010"); k.RBox("D_bone", V(0, .215f, -.03f), V(.35f, .31f, .22f), .012f); k.RBox("D_bone", V(0, .20f, .12f), V(.25f, .23f, .14f), .012f); k.Cyl("D_bone", V(0, 0, -.06f), .12f, .035f, 10); k.Box("ivory", -.03f, .03f, .045f, .058f, -.2106f, -.2102f, "000010"); k.Box("gi", -.10f, .10f, .372f, .3725f, -.10f, .06f, "000100");
        }, pitch, 0, false);
        // 선반 한 단에 올린 짐. 원점 = 선반 뒷면 가운데의 윗면. 폭 ±.54, 깊이 -.46 ~ -.04, 높이 .5 까지
        static void D_SuLoad(string kind, Vector3 p, float yaw = 0) => I("d_su_ld_" + kind, p, yaw, () =>
        {
            switch (kind)
            {
                case "box3": D_SuCtn(-.28f, 0, -.25f, .46f, .32f, .38f, 3); D_SuCtn(.27f, 0, -.24f, .42f, .26f, .36f, -4); D_SuCtn(.26f, .26f, -.25f, .34f, .18f, .28f, 8); break;
                case "box2": D_SuCtn(-.24f, 0, -.25f, .52f, .40f, .40f, -2, true); D_SuCtn(.31f, 0, -.26f, .40f, .30f, .34f, 5); break;
                case "box1": D_SuCtn(.22f, 0, -.24f, .44f, .28f, .36f, -9); break;
                case "boxL": D_SuCtn(-.02f, 0, -.25f, .96f, .22f, .40f, 1, true); D_SuCtn(-.22f, .22f, -.25f, .40f, .20f, .32f, -5); break;
                case "bins": foreach (var (x, m) in new[] { (-.27f, "blue"), (.27f, "ivory") }) { k.RBox(m, V(x, .14f, -.25f), V(.46f, .28f, .38f), .012f); k.RBox("lgrey", V(x, .29f, -.25f), V(.48f, .026f, .40f), .008f); k.Box("white", x - .09f, x + .09f, .15f, .21f, -.4412f, -.4408f, "000010"); } break;
                case "ream": for (int i = 0; i < 5; i++) { float x = i < 3 ? -.34f + i * .34f : -.17f + (i - 3) * .34f, y = i < 3 ? 0 : .245f; k.RBox("white", V(x, y + .122f, -.25f), V(.31f, .244f, .38f), .004f); k.Box("blue", x - .156f, x + .156f, y + .07f, y + .15f, -.4406f, -.4402f, "000010"); } break;
                // 310 교구
                case "chalk": for (int i = 0; i < 4; i++) for (int j = 0; j < 4 - i % 2; j++) { float x = -.42f + i * .175f, y = j * .062f; k.Box("cardW", x - .08f, x + .08f, y, y + .06f, -.30f, -.10f, "110110"); k.Box("green", x - .0805f, x + .0805f, y + .012f, y + .034f, -.3004f, -.30f, "000010"); } for (int i = 0; i < 5; i++) { k.RBox("navy", V(.36f + (i % 2) * .008f, .012f + i * .046f, -.22f), V(.15f, .022f, .06f), .004f); k.RBox("clothB", V(.36f + (i % 2) * .008f, .034f + i * .046f, -.22f), V(.146f, .022f, .056f), .006f); } break;
                case "globe": k.Lathe("walnut", V(-.26f, 0, -.25f), 10, P(0, 0), P(.11f, 0), P(.11f, .014f), P(.02f, .03f), P(.014f, .09f), P(0, .09f)); k.At(V(-.26f, .255f, -.25f), Quaternion.Euler(0, 0, 20), () => { k.Lathe("D_suSea", V(0, -.16f, 0), 12, P(0, 0), P(.062f, .012f), P(.115f, .05f), P(.15f, .105f), P(.16f, .16f), P(.15f, .215f), P(.115f, .27f), P(.062f, .308f), P(0, .32f)); k.Cyl("gold", V(0, -.175f, 0), .008f, .35f, 5); }); k.Tube("gold", .006f, 5, 4, V(-.26f, .08f, -.25f), V(-.46f, .12f, -.25f), V(-.44f, .34f, -.25f), V(-.32f, .425f, -.25f)); for (int i = 0; i < 4; i++) k.Cyl2(i == 2 ? "D_vellum" : "paper1", V(-.02f, .034f + (i / 3) * .058f, -.36f + (i % 3) * .07f + (i / 3) * .035f), Vector3.right, .032f, .52f, 7); break;
                case "ohp": At(V(-.24f, 0, -.25f), 8, () => { B("ivory", -.19f, .19f, 0, .24f, -.19f, .19f, .012f); k.Box("glassF", -.145f, .145f, .2402f, .2406f, -.145f, .145f, "000100"); k.Box("dgrey", -.19f, .19f, .06f, .10f, -.1912f, -.1908f, "000010"); k.Bar("dgrey", V(.165f, .24f, .165f), V(.165f, .47f, .165f), .028f, .028f); k.RBox("dgrey", V(.07f, .455f, .07f), V(.16f, .07f, .13f), .008f); k.Bar("dgrey", V(.165f, .44f, .165f), V(.08f, .45f, .08f), .02f, .02f); }); D_SuCtn(.30f, 0, -.25f, .36f, .26f, .34f, -3); k.RBox("dark", V(.30f, .30f, -.25f), V(.30f, .07f, .24f), .01f); break;
                case "case": foreach (var (x, a) in new[] { (-.36f, 4f), (-.14f, -3f) }) At(V(x, 0, -.25f), a, () => { k.RBox("dark", V(0, .17f, 0), V(.17f, .34f, .42f), .012f); k.Box("steel", -.087f, .087f, .168f, .172f, -.211f, .211f, "110011"); foreach (float z in new[] { -.12f, .12f }) k.Box("steel", -.02f, .02f, .15f, .19f, -.2125f, -.212f, "000010"); k.Tube("dgrey", .007f, 5, 2, V(0, .34f, -.06f), V(0, .37f, -.04f), V(0, .37f, .04f), V(0, .34f, .06f)); }); k.Cyl2("clothK", V(.04f, .065f, -.14f), Vector3.right, .062f, .48f, 8); k.Cyl2("clothK", V(.06f, .065f, -.30f), Vector3.right, .062f, .44f, 8); k.Cyl2("clothB", V(.05f, .168f, -.22f), Vector3.right, .055f, .46f, 8); break;
                case "spk": foreach (var (x, a) in new[] { (-.36f, 6f), (-.06f, -4f) }) At(V(x, 0, -.24f), a, () => { k.RBox("dark", V(0, .19f, 0), V(.24f, .38f, .24f), .01f); k.At(V(0, .14f, -.1205f), Quaternion.Euler(-90, 0, 0), () => k.Cyl("dgrey", Vector3.zero, .085f, .003f, 12)); k.At(V(0, .29f, -.1205f), Quaternion.Euler(-90, 0, 0), () => k.Cyl("dgrey", Vector3.zero, .035f, .003f, 8)); }); D_Coil(V(.32f, 0, -.24f), 20); k.Lathe("dark", V(.32f, .056f, -.24f), 10, P(0, 0), P(.10f, 0), P(.10f, .02f), P(.014f, .03f), P(.014f, .10f), P(0, .10f)); break;
                case "binder": Binders(V(-.22f, 0, -.10f), 0, 9); BookPile(V(.33f, 0, -.25f), 10, 5); break;
                // 511 미화
                case "tp": foreach (float x in new[] { -.27f, .27f }) { k.RBox("D_suWrap", V(x, .20f, -.25f), V(.50f, .40f, .40f), .02f, 1); for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) k.At(V(x - .16f + i * .16f, .105f + j * .19f, -.4515f), Quaternion.Euler(-90, 0, 0), () => { k.Cyl("white", Vector3.zero, .072f, .002f, 10); k.Cyl("card", V(0, .0021f, 0), .022f, .0006f, 6); }); k.Box("cyan", x - .2505f, x + .2505f, .18f, .22f, -.4506f, -.05f, "110010"); } break;
                case "jug": for (int i = 0; i < 5; i++) { float x = -.42f + i * .205f, z = -.26f + (i % 2) * .03f; string m = new[] { "blue", "white", "blue", "orange", "white" }[i]; k.RBox(m, V(x, .13f, z), V(.17f, .26f, .13f), .02f, 1); k.Cyl(m, V(x - .035f, .255f, z), .026f, .03f, 7); k.Cyl(m == "white" ? "green" : "red", V(x - .035f, .285f, z), .028f, .028f, 7); k.Box("paper1", x - .06f, x + .06f, .06f, .18f, z - .0658f, z - .0654f, "000010"); } for (int i = 0; i < 3; i++) { float x = -.30f + i * .26f; k.Cyl("white", V(x, 0, -.11f), .034f, .17f, 7); k.Cyl("white", V(x, .17f, -.11f), .014f, .03f, 5); k.RBox(i == 1 ? "red" : "green", V(x, .215f, -.125f), V(.03f, .035f, .09f), .006f); } break;
                case "rag": for (int s = 0; s < 3; s++) for (int i = 0; i < 5 - s; i++) k.RBox(new[] { "yellow", "cyan", "orange" }[(s + i / 3) % 3], V(-.36f + s * .28f + (i % 2) * .006f, .014f + i * .028f, -.25f + (i % 3) * .004f), V(.24f, .026f, .30f), .008f, 1); for (int i = 0; i < 3; i++) { k.Box("cardW", .34f, .50f, i * .072f, i * .072f + .07f, -.36f, -.12f, "110110"); k.Box("cyan", .34f, .50f, i * .072f + .02f, i * .072f + .05f, -.3604f, -.36f, "000010"); } break;
                case "bags": for (int j = 0; j < 2; j++) for (int i = 0; i < 6 - j; i++) k.Cyl2(new[] { "D_suBag", "white", "D_suBag", "dark", "white", "D_suBag" }[(i + j * 2) % 6], V(-.40f + i * .16f + j * .08f, .075f + j * .132f, -.43f), Vector3.forward, .075f, .36f, 8); break;
                case "bucket": foreach (var (x, m, n) in new[] { (-.30f, "blue", 3), (.08f, "red", 2) }) for (int i = 0; i < n; i++) k.Lathe(m, V(x, i * .055f, -.25f), 10, P(0, .004f), P(.105f, .004f), P(.112f, .012f), P(.142f, .25f), P(.150f, .256f), P(.150f, .266f), P(.136f, .266f), P(.108f, .02f), P(0, .02f)); At(V(.38f, 0, -.22f), 12, () => { k.RBox("green", V(0, .03f, 0), V(.07f, .03f, .18f), .008f); k.Box("khaki", -.03f, .03f, 0, .02f, -.085f, .085f, "110011"); k.RBox("yellow", V(.11f, .02f, .02f), V(.08f, .04f, .13f), .012f, 1); }); break;
                case "can": for (int i = 0; i < 3; i++) { float x = -.34f + i * .30f; At(V(x, 0, -.25f), (i - 1) * 5, () => { k.RBox(i == 1 ? "ivory" : "steel", V(0, .175f, 0), V(.24f, .35f, .24f), .008f); k.Cyl("dgrey", V(.07f, .35f, -.07f), .022f, .02f, 7); k.Tube("steel", .004f, 4, 2, V(-.06f, .35f, 0), V(-.04f, .385f, 0), V(.04f, .385f, 0), V(.06f, .35f, 0)); k.Box(i == 1 ? "blue" : "orange", -.1205f, .1205f, .10f, .25f, -.1205f, -.12f, "000010"); }); } break;
                // B108 전산
                case "pc3": D_SuPc(V(-.36f, 0, -.25f), 3, 0); D_SuPc(V(-.14f, 0, -.26f), -2, 1); D_SuPc(V(.08f, 0, -.25f), 2, 0); D_SuPc(V(.33f, 0, -.24f), -6, 3); break;
                case "pc2": D_SuPc(V(-.34f, 0, -.25f), -3, 1); D_SuPc(V(-.11f, 0, -.25f), 4, 1); At(V(.26f, .09f, -.25f), 90, () => D_SuPc(V(0, 0, 0), 0, 0, 0, 90)); break;
                case "pcl": for (int i = 0; i < 2; i++) At(V(-.22f + i * .02f, .09f + i * .182f, -.25f), 90 + i * 4, () => D_SuPc(Vector3.zero, 0, i, 0, 90)); D_SuPc(V(.36f, 0, -.25f), 5, 2); break;
                case "crt": D_SuCrt(V(-.27f, 0, -.26f), 5); D_SuCrt(V(.26f, 0, -.26f), -7); break;
                case "kb": for (int i = 0; i < 8; i++) At(V(-.26f + (i * 5 % 3 - 1) * .008f, i * .032f, -.25f), (i * 37 % 9) - 4, () => { B(i % 3 == 1 ? "D_bone" : "dark", -.22f, .22f, 0, .03f, -.075f, .075f, .004f); k.Box(i % 3 == 1 ? "ivory" : "dgrey", -.205f, .205f, .0302f, .0306f, -.06f, .06f, "000100"); }); At(V(.30f, 0, -.25f), -6, () => { foreach (int s in new[] { -1, 1 }) { k.Box("card", s * .17f - .002f, s * .17f + .002f, 0, .16f, -.15f, .15f); k.Box("card", -.17f, .17f, 0, .16f, s * .15f - .002f, s * .15f + .002f); } k.Box("card", -.17f, .17f, 0, .004f, -.15f, .15f, "000100"); for (int i = 0; i < 6; i++) { float x = -.10f + (i % 3) * .10f, z = -.06f + (i / 3) * .12f; k.RBox(i % 2 == 0 ? "dark" : "D_bone", V(x, .09f + (i % 2) * .02f, z), V(.06f, .034f, .10f), .012f, 1); } k.Tube("rubber", .003f, 4, 3, V(-.10f, .12f, -.02f), V(-.02f, .20f, .0f), V(.10f, .17f, .04f), V(.19f, .10f, .10f), V(.20f, .0f, .13f)); }); break;
                case "cable": At(V(-.25f, 0, -.25f), 3, () => { foreach (int s in new[] { -1, 1 }) { k.Box("blue", s * .24f - .006f, s * .24f + .006f, 0, .26f, -.19f, .19f); k.Box("blue", -.24f, .24f, 0, .26f, s * .19f - .006f, s * .19f + .006f); } k.Box("blue", -.24f, .24f, 0, .01f, -.19f, .19f, "000100"); k.Box("rubber", -.23f, .23f, .19f, .192f, -.18f, .18f, "000100"); for (int i = 0; i < 6; i++) { float a = i * 1.1f; k.Tube(i == 2 ? "blue" : i == 4 ? "ivory" : "rubber", .006f, 5, 4, V(Mathf.Cos(a) * .16f, .19f, Mathf.Sin(a) * .12f), V(Mathf.Cos(a + .8f) * .12f, .30f + (i % 3) * .03f, Mathf.Sin(a + .8f) * .10f), V(Mathf.Cos(a + 2f) * .17f, .20f, Mathf.Sin(a + 2f) * .13f)); } k.Tube("rubber", .006f, 5, 4, V(.10f, .20f, -.10f), V(.20f, .30f, -.19f), V(.24f, .16f, -.24f), V(.22f, .02f, -.23f)); }); for (int i = 0; i < 3; i++) At(V(.30f, i * .042f, -.24f), i * 9 - 8, () => { B("ivory", -.03f, .03f, 0, .04f, -.19f, .19f, .006f); for (int j = 0; j < 5; j++) k.Box("gi", -.016f, .016f, .0402f, .0404f, -.15f + j * .066f, -.11f + j * .066f, "000100"); }); break;
                case "hdd": for (int s = 0; s < 3; s++) for (int i = 0; i < 6 - s * 2; i++) At(V(-.40f + s * .14f, i * .027f, -.24f), (i * 53 % 11) - 5, () => { k.Box("steel", -.05f, .05f, 0, .026f, -.073f, .073f, "110111"); k.Box("white", -.035f, .035f, .0262f, .0264f, -.04f, .03f, "000100"); }); for (int i = 0; i < 3; i++) At(V(.24f, i * .046f, -.25f), i * 3 - 2, () => { B("dark", -.22f, .22f, 0, .044f, -.13f, .13f, .003f); for (int j = 0; j < 12; j++) k.Box("gi", -.19f + j * .028f, -.172f + j * .028f, .012f, .030f, -.1306f, -.1302f, "000010"); k.Box("steel", .16f, .20f, .012f, .030f, -.1306f, -.1302f, "000010"); }); break;
                case "prn": Printer(V(-.26f, 0, -.07f), 4); for (int i = 0; i < 4; i++) { float x = .30f + (i % 2) * .01f; k.Box("cardW", x - .19f, x + .19f, i * .092f, i * .092f + .09f, -.31f, -.19f, "110110"); k.Box("navy", x - .19f, x - .08f, i * .092f + .004f, i * .092f + .086f, -.3104f, -.31f, "000010"); } break;
                case "lcd": D_MonPile(V(-.24f, 0, -.25f), 3, 6); Monitor(V(.30f, 0, -.22f), -8); break;
            }
        }, 0, 0, false);
        // 선반 한 칸과 네 단의 짐 ("-" 는 빈 단)
        static void D_SuBay(Vector3 p, float yaw, int v, string a, string b, string c, string d) => At(p, yaw, () => { D_SuRack(Vector3.zero, 0, v); var s = new[] { a, b, c, d }; for (int i = 0; i < 4; i++) if (s[i] != "-") D_SuLoad(s[i], V(0, D_SuY[i], 0)); });

        // ── 큰 물건 ──
        // 형광등 상자 (1.26 길이, x 방향으로 누움, 바닥 가운데가 원점). open = +x 끝이 뜯겨 등 끝이 보임
        static void D_SuTubeBox(Vector3 p, float yaw, bool open = false) => I("d_su_tube_" + open, p, yaw, () =>
        {
            k.RBox("cardW", V(0, .085f, 0), V(1.26f, .17f, .17f), .004f); k.Box("teal", -.46f, .30f, .055f, .115f, -.0856f, -.0852f, "000010"); k.Box("teal", -.46f, .30f, .1702f, .1706f, -.03f, .03f, "000100"); k.Box("orange", .34f, .44f, .055f, .115f, -.0856f, -.0852f, "000010");
            if (open) { k.Box("gi", .6302f, .6306f, .012f, .158f, -.073f, .073f, "010000"); for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) if (i + j != 4) k.Cyl2("white", V(.622f, .036f + j * .049f, -.049f + i * .049f), Vector3.right, .018f, .016f, 6); k.At(V(.63f, .168f, 0), Quaternion.Euler(0, 0, 50), () => k.Box("cardW", 0, .15f, -.002f, .002f, -.083f, .083f)); }
        }, 0, 0, false);
        // 벽에 기대 세운 형광등 상자. p = 바닥에 닿는 자리, 뒤(+z)로 기댄다
        static void D_SuTubeStand(Vector3 p, float yaw, float lean = 7, bool open = false) => At(p, yaw, () => k.At(Vector3.zero, Quaternion.Euler(lean, 0, 0), () => k.At(V(0, .63f, 0), Quaternion.Euler(0, 0, 90), () => D_SuTubeBox(V(0, -.085f, 0), 0, open))));
        // 낱개 형광등 (길이 1.2, x 방향)
        static void D_SuLamp(Vector3 p, float yaw, float pitch = 0, float roll = 0) => I("d_su_lamp", p, yaw, () => { k.Cyl2("white", V(-.59f, 0, 0), Vector3.right, .016f, 1.18f, 6); foreach (int s in new[] { -1, 1 }) k.Cyl2("steel", V(s > 0 ? .59f : -.60f, 0, 0), Vector3.right, .0165f, .012f, 6); }, pitch, roll, false);
        // 나무 팔레트 1.1×1.1×.14
        static void D_SuPallet(Vector3 p, float yaw) => I("d_su_pallet", p, yaw, () => { for (int i = 0; i < 7; i++) k.Box("ply", -.55f, .55f, .118f, .14f, -.55f + i * .167f, -.45f + i * .167f, "111111"); foreach (float x in new[] { -.50f, 0, .50f }) { k.Box("ply", x - .05f, x + .05f, .022f, .118f, -.55f, .55f, "110011"); } for (int i = 0; i < 3; i++) k.Box("ply", -.55f, .55f, 0, .022f, -.55f + i * .50f, -.45f + i * .50f, "110111"); k.ColB(-.55f, .55f, 0, .14f, -.55f, .55f); });
        // 청소 수레 (손잡이 +z, 노란 자루가 앞 -z). 가운데 바닥이 원점
        static void D_SuJCart(Vector3 p, float yaw) => I("d_su_jcart", p, yaw, () =>
        {
            B("lgrey", -.26f, .26f, .15f, .19f, -.56f, .46f, .012f); foreach (int a in new[] { -1, 1 }) foreach (float z in new[] { -.46f, .38f }) { k.Cyl2("rubber", V(a * .20f - .014f, .05f, z), Vector3.right, .05f, .028f, 9); k.Box("steel", a * .20f - .02f, a * .20f + .02f, .10f, .15f, z - .03f, z + .03f, "110011"); }
            foreach (int a in new[] { -1, 1 }) foreach (float z in new[] { -.08f, .44f }) k.Box("lgrey", a * .245f - .015f, a * .245f + .015f, .19f, 1.0f, z - .015f, z + .015f, "110011"); foreach (float y in new[] { .56f, .96f }) { B("lgrey", -.26f, .26f, y, y + .025f, -.095f, .455f, .006f); foreach (int a in new[] { -1, 1 }) k.Box("lgrey", a * .255f - .005f, a * .255f + .005f, y + .025f, y + .075f, -.095f, .455f, "110111"); k.Box("lgrey", -.26f, .26f, y + .025f, y + .075f, -.095f, -.085f, "001111"); }
            k.Tube("lgrey", .014f, 6, 2, V(-.22f, .98f, .45f), V(-.22f, 1.03f, .56f), V(.22f, 1.03f, .56f), V(.22f, .98f, .45f));
            // 자루와 테
            k.RBox("yellow", V(0, .55f, -.33f), V(.44f, .70f, .40f), .05f, 2); k.Box("gi", -.17f, .17f, .9005f, .901f, -.48f, -.18f, "000100"); k.Tube("steel", .009f, 5, 1, V(-.22f, .91f, -.085f), V(-.22f, .91f, -.53f), V(.22f, .91f, -.53f), V(.22f, .91f, -.085f)); foreach (int a in new[] { -1, 1 }) k.Bar("steel", V(a * .22f, .19f, -.53f), V(a * .22f, .91f, -.53f), .016f, .016f);
            // 실린 것: 분무기, 휴지, 통, 빗자루
            for (int i = 0; i < 3; i++) { float x = -.15f + i * .15f; k.Cyl(i == 1 ? "blue" : "white", V(x, .985f, .30f), .034f, .17f, 7); k.RBox(i == 1 ? "white" : "red", V(x, 1.19f, .285f), V(.03f, .04f, .09f), .006f); } for (int i = 0; i < 4; i++) k.Cyl("white", V(-.15f + (i % 2) * .13f, .985f + (i / 2) * .10f, .08f), .058f, .098f, 8); k.RBox("yellow", V(.14f, 1.0f, .08f), V(.16f, .03f, .20f), .008f, 1); k.RBox("D_suPink", V(.15f, 1.026f, .08f), V(.11f, .022f, .24f), .008f, 1);
            k.Lathe("blue", V(-.02f, .585f, .18f), 10, P(0, .004f), P(.125f, .004f), P(.16f, .26f), P(.17f, .268f), P(.155f, .268f), P(.122f, .02f), P(0, .02f)); k.RBox("D_suWrap", V(0, .29f, .20f), V(.42f, .20f, .40f), .02f, 1); k.Box("cyan", -.2105f, .2105f, .27f, .31f, .0f, .40f, "110000");
            k.Tube("maple", .012f, 6, 1, V(.20f, .20f, -.60f), V(.21f, 1.46f, -.63f)); B("green", .05f, .35f, .19f, .24f, -.635f, -.585f, .006f); k.Box("khaki", .06f, .34f, .195f, .30f, -.628f, -.592f, "110011"); k.ColB(-.27f, .27f, 0, 1.0f, -.56f, .47f);
        });
        // 바닥 광택기 (손잡이 +z)
        static void D_SuPolisher(Vector3 p, float yaw) => I("d_su_polisher", p, yaw, () =>
        {
            k.Cyl("dark", V(0, .004f, 0), .205f, .03f, 12); k.Lathe("dgrey", Vector3.zero, 12, P(.21f, .03f), P(.225f, .04f), P(.225f, .08f), P(.215f, .09f)); k.Lathe("lgrey", Vector3.zero, 12, P(.215f, .09f), P(.20f, .12f), P(.125f, .15f), P(.115f, .30f), P(.095f, .33f), P(0, .335f)); k.Box("orange", -.05f, .05f, .20f, .25f, -.118f, -.112f, "000010");
            foreach (int a in new[] { -1, 1 }) k.Cyl2("rubber", V(a * .14f - .012f, .05f, .22f), Vector3.right, .05f, .024f, 8); B("dgrey", -.16f, .16f, .04f, .10f, .16f, .26f, .006f); k.Tube("chrome", .016f, 6, 1, V(0, .10f, .20f), V(0, 1.0f, .50f)); k.RBox("dgrey", V(0, 1.0f, .50f), V(.16f, .12f, .09f), .01f); k.Cyl2("dark", V(-.22f, 1.05f, .515f), Vector3.right, .017f, .44f, 6);
            foreach (float t in new[] { .45f, .75f }) k.Bar("dgrey", V(0, .10f + .9f * t, .20f + .30f * t + .02f), V(0, .10f + .9f * t - .02f, .20f + .30f * t + .08f), .02f, .012f); for (int i = 0; i < 4; i++) k.Tube("orange", .006f, 5, 3, V(-.02f + i * .012f, .50f, .40f + i * .004f), V(-.03f + i * .012f, .64f, .51f), V(-.02f + i * .012f, .78f, .50f + i * .004f)); k.Tube("orange", .006f, 5, 4, V(0, .52f, .40f), V(.10f, .20f, .44f), V(.16f, .01f, .40f), V(.30f, .008f, .30f));
            k.ColB(-.22f, .22f, 0, .34f, -.22f, .26f); k.ColB(-.2f, .2f, .3f, 1.08f, .3f, .55f);
        });
        // 걸레 개수대 (뒷면 가운데가 원점, 앞 -z). 낮은 턱, 벽 수도꼭지와 호스
        static void D_SuMopSink(Vector3 p, float yaw) => I("d_su_mopsink", p, yaw, () =>
        {
            float w = .42f, d = .72f, h = .30f; k.Box("wtile", -w, w, 0, h, -d, -d + .09f, "110110"); foreach (int a in new[] { -1, 1 }) k.Box("wtile", a > 0 ? w - .09f : -w, a > 0 ? w : -w + .09f, 0, h, -d + .09f, 0, a > 0 ? "110000" : "110000"); k.Box("lgrey", -w, w, h, h + .012f, -d, -d + .09f, "111111"); foreach (int a in new[] { -1, 1 }) k.Box("lgrey", a > 0 ? w - .09f : -w, a > 0 ? w : -w + .09f, h, h + .012f, -d + .09f, 0, "110111"); k.Box("concD", -w + .09f, w - .09f, 0, .05f, -d + .09f, 0, "000100"); k.Cyl("steel", V(0, .05f, -.34f), .045f, .004f, 8); k.Box("gi", -.03f, .03f, .0542f, .0546f, -.37f, -.31f, "000100");
            k.Cyl2("chrome", V(0, .82f, 0), Vector3.back, .022f, .05f, 7); k.Tube("chrome", .013f, 6, 3, V(0, .82f, -.05f), V(0, .83f, -.15f), V(0, .78f, -.20f), V(0, .72f, -.20f)); k.Bar("chrome", V(-.05f, .87f, -.07f), V(.05f, .87f, -.07f), .016f, .012f); k.Cyl("chrome", V(0, .83f, -.07f), .009f, .04f, 5);
            k.Tube("green", .011f, 6, 4, V(0, .72f, -.20f), V(.02f, .40f, -.22f), V(.10f, .12f, -.30f), V(.0f, .075f, -.46f), V(-.16f, .07f, -.40f), V(-.14f, .068f, -.22f), V(.04f, .066f, -.18f)); k.ColB(-w, w, 0, h, -d, 0);
        });
        // 대걸레·빗자루 걸이 (벽 레일 가운데가 원점, 높이 1.6 에 단다)
        static void D_SuMopRack(Vector3 p, float yaw) => I("d_su_moprack", p, yaw, () =>
        {
            B("steel", -.80f, .80f, -.025f, .025f, -.02f, 0, .003f); for (int i = 0; i < 5; i++) { float x = -.64f + i * .32f; k.RBox("dgrey", V(x, 0, -.04f), V(.06f, .04f, .05f), .008f); }
            foreach (float x in new[] { -.64f, -.32f }) { k.Tube("maple", .012f, 6, 1, V(x, .16f, -.045f), V(x, -1.12f, -.06f)); k.RBox(x < -.5f ? "blue" : "green", V(x, -1.14f, -.06f), V(.20f, .05f, .05f), .01f); for (int i = 0; i < 9; i++) { float q = x - .09f + i * .0225f; k.Tube(x < -.5f ? "cloth" : "clothB", .010f, 4, 2, V(q, -1.16f, -.06f), V(q + (i % 3 - 1) * .012f, -1.32f, -.05f - (i % 2) * .02f), V(q + (i % 3 - 1) * .02f, -1.47f + (i % 4) * .012f, -.06f)); } }
            k.Tube("maple", .012f, 6, 1, V(0, .20f, -.045f), V(0, -1.20f, -.07f)); B("green", -.15f, .15f, -1.26f, -1.20f, -.095f, -.045f, .008f); k.Box("khaki", -.14f, .14f, -1.46f, -1.26f, -.088f, -.052f, "110011");
            k.Tube("steel", .010f, 6, 1, V(.32f, .14f, -.045f), V(.32f, -1.10f, -.06f)); B("dark", .09f, .55f, -1.14f, -1.10f, -.075f, -.045f, .004f); k.Box("rubber", .09f, .55f, -1.18f, -1.14f, -.064f, -.056f, "110011");
            k.Tube("lgrey", .010f, 6, 1, V(.64f, .10f, -.045f), V(.64f, -.62f, -.05f)); k.At(V(.64f, -.62f, -.05f), Quaternion.Euler(8, 0, 0), () => { k.Box("blue", -.14f, .14f, -.30f, 0, -.004f, .004f); foreach (int a in new[] { -1, 1 }) k.Box("blue", a * .14f - .004f, a * .14f + .004f, -.30f, -.02f, -.07f, 0, "110011"); k.Box("blue", -.14f, .14f, -.008f, 0, -.07f, 0, "001111"); });
        }, 0, 0, false);
        // 고무장갑 한 짝 (손목 끝이 원점, 아래로 늘어짐)
        static void D_SuGlove(Vector3 p, float yaw) => I("d_su_glove", p, yaw, () => { k.RBox("D_suPink", V(0, -.09f, 0), V(.085f, .18f, .022f), .008f, 1); k.RBox("D_suPink", V(0, -.235f, 0), V(.10f, .11f, .026f), .01f, 1); for (int i = 0; i < 4; i++) k.RBox("D_suPink", V(-.038f + i * .0255f, -.32f - (i == 1 || i == 2 ? .012f : 0), 0), V(.021f, .075f, .020f), .008f, 1); k.At(V(.058f, -.24f, 0), Quaternion.Euler(0, 0, 28), () => k.RBox("D_suPink", V(0, -.03f, 0), V(.022f, .07f, .020f), .008f, 1)); k.Box("lgrey", -.012f, .012f, -.02f, .025f, -.014f, .014f); }, 0, 0, false);
        // 미화원 쉼터: 낮은 평상(폭 x 1.0, 길이 z 1.9), 장판, 방석, 개어 둔 담요, 찻상. 평상 가운데 바닥이 원점, 올라서는 쪽 -x
        static void D_SuRest(Vector3 p, float yaw) => I("d_su_rest", p, yaw, () =>
        {
            float w = .50f, l = .95f, h = .30f; B("ply", -w, w, h - .04f, h, -l, l, .004f); foreach (float z in new[] { -l + .05f, 0, l - .05f }) foreach (int a in new[] { -1, 1 }) k.Box("ply", a * (w - .06f) - .035f, a * (w - .06f) + .035f, 0, h - .04f, z - .035f, z + .035f, "110011"); foreach (int a in new[] { -1, 1 }) k.Box("ply", a * (w - .06f) - .012f, a * (w - .06f) + .012f, h - .12f, h - .04f, -l + .085f, l - .085f, "110000"); k.Box("oakl", -w + .01f, w - .01f, h, h + .004f, -l + .01f, l - .01f, "110111");
            k.RBox("clothR", V(.10f, h + .034f, -.50f), V(.44f, .06f, .44f), .025f, 2); for (int i = 0; i < 3; i++) k.RBox(i == 1 ? "D_plaid" : "D_blank", V(.16f, h + .035f + i * .062f, .62f + (i % 2) * .01f), V(.50f, .06f, .40f), .025f, 2); k.RBox("D_cream2", V(.16f, h + .225f, .62f), V(.36f, .08f, .26f), .035f, 2);
            At(V(.05f, h + .004f, .06f), 8, () => { k.RBox("walnut", V(0, .215f, 0), V(.48f, .02f, .34f), .006f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Box("walnut", a * .20f - .012f, a * .20f + .012f, 0, .205f, b * .13f - .012f, b * .13f + .012f, "110011"); k.Lathe("steel", V(-.12f, .225f, .04f), 9, P(0, 0), P(.045f, 0), P(.047f, .20f), P(.036f, .23f), P(.024f, .25f), P(0, .25f)); k.Cyl("dark", V(-.12f, .475f, .04f), .026f, .022f, 7); k.RBox("yellow", V(.13f, .26f, .08f), V(.12f, .07f, .09f), .004f); k.Box("red", .0698f, .1902f, .24f, .28f, .0348f, .035f, "000010"); });
            Cup(V(.02f, h + .229f, -.02f), "cardW"); Cup(V(.15f, h + .229f, -.06f), "cardW"); k.ColB(-w, w, 0, h, -l, l);
        });
        // 영상 수레: 바퀴 달린 철제 2단 수레에 브라운관 텔레비전과 재생기 (앞 -z)
        static void D_SuAvCart(Vector3 p, float yaw) => I("d_su_avcart", p, yaw, () =>
        {
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Box("dgrey", a * .33f - .015f, a * .33f + .015f, .08f, 1.10f, b * .23f - .015f, b * .23f + .015f, "110011"); k.Cyl2("rubber", V(a * .33f - .012f, .04f, b * .23f), Vector3.right, .04f, .024f, 8); } foreach (float y in new[] { .16f, .62f, 1.10f }) B("dgrey", -.36f, .36f, y - .02f, y, -.26f, .26f, .004f);
            At(V(0, 1.10f, .0f), 0, () => { k.RBox("dark", V(0, .26f, -.16f), V(.62f, .50f, .10f), .014f); k.Box("off", -.25f, .25f, .08f, .46f, -.2106f, -.2102f, "000010"); k.RBox("dark", V(0, .26f, .02f), V(.56f, .44f, .28f), .014f); k.RBox("dark", V(0, .24f, .19f), V(.38f, .32f, .12f), .014f); k.Box("dgrey", .26f, .29f, .06f, .46f, -.2106f, -.2102f, "000010"); });
            B("dgrey", -.22f, .22f, .62f, .71f, -.20f, .14f, .004f); k.Box("off", -.19f, .02f, .65f, .68f, -.2006f, -.2002f, "000010"); B("dark", -.21f, .21f, .71f, .77f, -.18f, .12f, .004f); k.Tube("rubber", .005f, 5, 4, V(.1f, 1.2f, .25f), V(.2f, .9f, .30f), V(.12f, .7f, .2f), V(.2f, .5f, .28f), V(.28f, .18f, .2f)); D_Coil(V(0, .16f, 0), 30); k.ColB(-.36f, .36f, 0, 1.62f, -.26f, .26f);
        });
        // 삼각대 영사막 (접어서 세워 둠). 바닥 가운데가 원점
        static void D_SuScreen(Vector3 p, float yaw, float lean = 0) => I("d_su_screen", p, yaw, () => { k.Cyl("dark", V(0, .30f, 0), .042f, 1.62f, 6); k.Cyl("steel", V(0, .02f, .05f), .012f, 1.5f, 5); foreach (float a in new[] { 0f, 2.1f, 4.2f }) k.Bar("steel", V(Mathf.Cos(a) * .03f, .56f, .05f + Mathf.Sin(a) * .03f), V(Mathf.Cos(a) * .10f, 0, .05f + Mathf.Sin(a) * .10f), .014f, .014f); k.RBox("dgrey", V(0, 1.10f, .05f), V(.05f, .08f, .05f), .008f); k.Tube("dgrey", .006f, 5, 2, V(0, 1.86f, .0f), V(0, 1.90f, -.045f), V(0, 1.95f, -.045f), V(0, 1.96f, 0)); }, lean, 0, false);
        // 칠판용 큰 삼각자·T자·컴퍼스 (벽에 건다. 원점 = 못 자리)
        static void D_SuTools(Vector3 p, float yaw) => I("d_su_tools", p, yaw, () =>
        {
            Vector3 a = V(-.55f, -.62f, -.012f), b = V(-.05f, -.62f, -.012f), c = V(-.55f, .08f, -.012f); k.Bar("maple", a, b, .012f, .06f); k.Bar("maple", a + V(0, -.03f, 0), c, .012f, .06f); k.Bar("maple", b, c, .012f, .06f); k.RBox("walnut", V(-.44f, -.42f, -.035f), V(.035f, .10f, .035f), .008f);
            k.Bar("maple", V(.12f, .12f, -.012f), V(.12f, -.86f, -.012f), .010f, .07f); k.Bar("maple", V(-.02f, .10f, -.022f), V(.42f, .10f, -.022f), .014f, .06f);
            k.Bar("maple", V(.62f, .08f, -.014f), V(.52f, -.58f, -.014f), .016f, .034f); k.Bar("maple", V(.62f, .08f, -.014f), V(.73f, -.56f, -.014f), .016f, .034f); k.Cyl2("steel", V(.62f, .08f, -.028f), Vector3.back, .022f, .012f, 8); k.Cyl2("white", V(.735f, -.62f, -.014f), V(.16f, 1, 0), .008f, .07f, 5); k.Cyl2("rubber", V(.515f, -.605f, -.014f), V(-.15f, 1, 0), .012f, .03f, 6);
            foreach (float x in new[] { -.55f, .12f, .62f }) k.Cyl2("steel", V(x, .10f, 0), Vector3.back, .006f, .03f, 5);
        }, 0, 0, false);
        // 묶은 쓰레기 봉투 (바닥 가운데가 원점)
        static void D_SuGBag(Vector3 p, float yaw, string m) => I("d_su_gbag_" + m, p, yaw, () => { k.At(Vector3.zero, Quaternion.Euler(0, 0, 5), () => { k.Lathe(m, Vector3.zero, 7, P(0, 0), P(.20f, .008f), P(.265f, .09f), P(.255f, .22f), P(.17f, .33f), P(.06f, .385f), P(.028f, .40f)); k.Lathe(m, V(0, .40f, 0), 5, P(.028f, 0), P(.022f, .03f), P(.06f, .085f), P(0, .07f)); }); }, 0, 0, false);
        // 팔레트에 올린 큰 골판지 통: 자판·전선·마우스를 쏟아 담았다. 팔레트 가운데 바닥이 원점, 딱지는 -z 쪽
        static void D_SuGaylord(Vector3 p, float yaw) => I("d_su_gaylord", p, yaw, () =>
        {
            D_SuPallet(Vector3.zero, 0); const float y0 = .14f, w = .50f, h = .78f, t = y0 + h;
            foreach (int s in new[] { -1, 1 }) { k.Box("card", s * w - .004f, s * w + .004f, y0, t, -w, w); k.Box("card", -w + .004f, w - .004f, y0, t, s * w - .004f, s * w + .004f, "001111"); }
            foreach (int s in new[] { -1, 1 }) { k.At(V(s * w, t, 0), Quaternion.Euler(0, 0, -s * (s > 0 ? 66 : 82)), () => k.Box("card", s > 0 ? 0 : -.30f, s > 0 ? .30f : 0, -.003f, .003f, -w + .01f, w - .01f)); k.At(V(0, t, s * w), Quaternion.Euler(s > 0 ? 72 : 18, 0, 0), () => k.Box("card", -w + .01f, w - .01f, -.003f, .003f, s > 0 ? 0 : -.30f, s > 0 ? .30f : 0)); }
            k.Box("rubber", -w + .005f, w - .005f, t - .26f, t - .22f, -w + .005f, w - .005f, "000100");
            for (int i = 0; i < 9; i++) { bool lt = i % 3 == 1; At(V(-.24f + (i % 3) * .24f + (i / 3) * .02f, t - .21f + (i * 7 % 4) * .035f, -.28f + (i / 3) * .27f + (i % 2) * .03f), i * 47 % 70 - 35, () => { B(lt ? "D_bone" : "dark", -.22f, .22f, 0, .03f, -.075f, .075f, .004f); k.Box(lt ? "ivory" : "dgrey", -.205f, .205f, .0302f, .0306f, -.06f, .06f, "000100"); }, i * 13 % 24 - 12, i * 29 % 30 - 15); }
            for (int i = 0; i < 5; i++) k.RBox(i % 2 == 0 ? "dark" : "D_bone", V(-.33f + i * .17f, t - .10f + (i % 2) * .03f, .36f - (i % 3) * .30f), V(.06f, .034f, .10f), .012f, 1);
            k.Tube("rubber", .006f, 5, 4, V(-.30f, t - .12f, -.10f), V(-.10f, t + .02f, -.30f), V(.20f, t - .06f, -.36f), V(.38f, t + .01f, -.50f), V(.44f, t - .30f, -.525f), V(.40f, t - .52f, -.515f));
            k.Tube("ivory", .005f, 5, 4, V(.10f, t - .12f, .30f), V(.30f, t + .03f, .10f), V(.20f, t - .04f, -.14f), V(-.05f, t - .11f, -.05f)); k.Tube("blue", .005f, 5, 4, V(-.36f, t - .14f, .34f), V(-.20f, t - .02f, .12f), V(.02f, t - .08f, .34f), V(.26f, t - .12f, .40f));
            D_Im("label", V(.08f, y0 + .46f, -w - .0046f), Vector3.right, Vector3.up, .30f, .224f); k.ColB(-.52f, .52f, 0, t, -.52f, .52f);
        });
        // 본체 더미: 바닥에 가로세로로 쌓은 빈 본체 (cols × rows, 높이 lv 단). 가운데 바닥이 원점
        static void D_SuPcHeap(Vector3 p, float yaw, int cols, int lv, int seed) => At(p, yaw, () => { int q = seed; for (int j = 0; j < lv; j++) for (int i = 0; i < cols - (j > 1 ? 1 : 0); i++) { q = q * 31 + 7; int v = Mathf.Abs(q) % 4; float x = (i - (cols - 1) / 2f) * .44f + (j % 2) * .05f + (j > 1 ? .22f : 0); At(V(x, .09f + j * .182f, (Mathf.Abs(q / 7) % 5 - 2) * .012f), 90 + (Mathf.Abs(q / 3) % 9 - 4), () => D_SuPc(Vector3.zero, 0, v == 3 && j < lv - 1 ? 1 : v, 0, 90)); } k.ColB(-cols * .22f, cols * .22f, 0, lv * .182f, -.22f, .22f); });

        static void Kind_supply(Room r)
        {
            float W = r.W, D = r.D, L = .10f, R = W - .10f, F = .10f, Bk = D - .10f; string id = r.id; int kind = id == "310" ? 0 : id == "511" ? 1 : id == "B108" ? 2 : Mathf.Abs(r.Seed) % 3;
            Sock(V(1.45f, 1.2f, F), 180, true); Sock(V(R, .3f, 4.6f), 90);
            if (kind == 0) D_Supply310(r, W, D, L, R, F, Bk); else if (kind == 1) D_Supply511(r, W, D, L, R, F, Bk); else D_SupplyB108(r, W, D, L, R, F, Bk);
        }

        // ── 310 교구 창고 ──
        static void D_Supply310(Room r, float W, float D, float L, float R, float F, float Bk)
        {
            // 왼쪽 벽 선반 네 칸
            D_SuBay(V(L, 0, 1.3f), 270, 0, "ream", "chalk", "box3", "-"); D_SuBay(V(L, 0, 2.5f), 270, 0, "box2", "binder", "globe", "box1"); D_SuBay(V(L, 0, 3.7f), 270, 0, "bins", "ohp", "-", "boxL"); D_SuBay(V(L, 0, 4.9f), 270, 0, "box3", "spk", "case", "-");
            // 뒷벽 선반 네 칸
            D_SuBay(V(1.3f, 0, Bk), 0, 0, "box2", "case", "binder", "box1"); D_SuBay(V(2.5f, 0, Bk), 0, 0, "ream", "ream", "chalk", "-"); D_SuBay(V(3.7f, 0, Bk), 0, 0, "bins", "globe", "box3", "boxL"); D_SuBay(V(4.9f, 0, Bk), 0, 0, "box1", "-", "ohp", "-");
            for (int i = 0; i < 3; i++) D_SuTubeBox(V(2.0f + i * .05f, 2.0f + (i / 2) * .171f, Bk - .16f - (i % 2) * .18f), i * 2 - 1, false);
            // 가운데 섬 선반 (등을 맞댄 두 줄)
            float ix = 3.65f; D_SuBay(V(ix, 0, 2.5f), 90, 0, "box3", "spk", "box2", "-"); D_SuBay(V(ix, 0, 3.7f), 90, 0, "ream", "binder", "-", "box1"); D_SuBay(V(ix, 0, 2.5f), 270, 0, "bins", "chalk", "globe", "-"); D_SuBay(V(ix, 0, 3.7f), 270, 0, "box2", "-", "case", "boxL");
            // 오른쪽 벽: 선반 두 칸, 그 뒤로 교탁과 의자 더미
            D_SuBay(V(R, 0, 1.5f), 90, 0, "box3", "ohp", "binder", "box1"); D_SuBay(V(R, 0, 2.7f), 90, 0, "bins", "box2", "-", "-");
            Lectern(V(R - .42f, 0, 3.85f), 90); Lectern(V(R - .50f, 0, 4.70f), 84, "oakl"); ChairStack(V(R - .45f, 0, 5.75f), 250, 5); DeskPile(V(6.75f, 0, Bk - .42f), 0, 2, 2); ChairStack(V(5.85f, 0, Bk - .40f), 185, 4);
            // 문 벽: 큰 삼각자, 영사막, 영상 수레, 사물함(숨는 곳)
            D_SuTools(V(3.72f, 1.95f, F), 180); D_SuScreen(V(3.25f, 0, F + .16f), 180, -4); D_SuScreen(V(3.48f, 0, F + .20f), 170, -5); D_RollBin(V(4.1f, 0, F + .30f), 1);
            CleanLocker(V(5.15f, 0, F), 180, "cabB"); Hide("빈 보관함", V(5.15f, 0, F + .29f), 0, V(5.15f, 0, F + 1.35f), 1.85f);
            D_SuAvCart(V(6.35f, 0, F + .42f), 172); D_SuTubeStand(V(7.35f, 0, F + .22f), 180, 6, true); D_SuTubeStand(V(7.56f, 0, F + .20f), 176, 5); Ladder(V(8.15f, 0, F + .55f), 90);
            Extinguisher(V(L + .16f, 0, F + .18f)); D_Wall("todo", V(1.05f, 1.5f, F), 180, .26f, 1.05f);
            // 가운데: 분류 탁자와 짐수레 (옮기다 만 상자)
            At(V(6.2f, 0, 3.1f), 90, () => { FoldTable(Vector3.zero, 0, 1.8f, .7f); D_Box(V(-.55f, .730f, .02f), 4, .46f, .30f, .36f); Carton(V(.05f, .730f, -.03f), -6, .44f, .28f, .34f, true); D_Lay("paper", V(.62f, .730f, -.10f), 12, .21f, .297f); D_Lay("cuesheet", V(.50f, .731f, .14f), -20, .21f, .297f); k.Cyl2("khaki", V(.80f, .758f, .16f), Vector3.right, .052f, .05f, 10); k.RBox("dark", V(.30f, .742f, .22f), V(.15f, .022f, .06f), .006f); BookPile(V(.05f, 1.012f, -.03f), 15, 3); });
            D_Platform(V(5.15f, 0, 4.65f), 200); At(V(5.15f, .176f, 4.65f), 200, () => { D_Box(V(0, 0, -.18f), 3, .50f, .36f, .42f); D_Box(V(.02f, .36f, -.16f), -5, .46f, .32f, .38f); Carton(V(-.02f, 0, .25f), 4, .44f, .30f, .34f); });
            D_Box(V(6.95f, 0, 4.05f), 12, .50f, .36f, .40f); D_Box(V(7.0f, .36f, 4.02f), -8, .44f, .30f, .36f); Carton(V(7.45f, 0, 3.6f), 30, .48f, .34f, .36f, true); k.Cyl2("khaki", V(7.25f, .027f, 4.5f), Vector3.up, .052f, .05f, 10);
            FoldChair(V(5.45f, 0, 2.9f), 80); OChair(V(6.9f, 0, 2.7f), 250);
            Papers(V(5.3f, 0, 3.6f), 5, .8f, .6f); FloorStain(V(2.4f, .0005f, 3.2f), 30, 1.4f, 1.0f, 2); CeilStain(V(6.6f, 2.749f, 5.2f), 1.3f, 1);
        }

        // ── 511 미화 비품실 ──
        static void D_Supply511(Room r, float W, float D, float L, float R, float F, float Bk)
        {
            // 왼쪽 벽: 청소도구함(숨는 곳)과 선반 세 칸
            CleanLocker(V(L, 0, 1.0f), 270); Hide("청소도구함", V(L + .29f, 0, 1.0f), 90, V(L + 1.35f, 0, 1.35f), 1.85f);
            D_SuBay(V(L, 0, 2.3f), 270, 1, "tp", "tp", "tp", "tp"); D_SuBay(V(L, 0, 3.5f), 270, 1, "can", "jug", "rag", "tp"); D_SuBay(V(L, 0, 4.7f), 270, 1, "bucket", "bags", "jug", "-");
            // 뒷벽 선반 세 칸
            D_SuBay(V(1.3f, 0, Bk), 0, 1, "can", "rag", "bags", "box1"); D_SuBay(V(2.5f, 0, Bk), 0, 1, "tp", "jug", "box3", "-"); D_SuBay(V(3.7f, 0, Bk), 0, 1, "box2", "bucket", "tp", "boxL");
            for (int i = 0; i < 2; i++) D_SuTubeBox(V(3.1f, 2.0f + i * .171f, Bk - .25f), i * 3 - 1, false);
            // 가운데 섬 선반
            float ix = 3.65f; D_SuBay(V(ix, 0, 2.5f), 90, 1, "jug", "tp", "rag", "-"); D_SuBay(V(ix, 0, 3.7f), 90, 1, "box3", "bags", "tp", "box1"); D_SuBay(V(ix, 0, 2.5f), 270, 1, "tp", "box2", "-", "-"); D_SuBay(V(ix, 0, 3.7f), 270, 1, "can", "jug", "bucket", "-");
            // 문 벽: 청소 수레, 광택기, 접어 둔 표지판, 사다리, 형광등
            D_SuJCart(V(4.35f, 0, F + .62f), 96); D_SuPolisher(V(5.75f, 0, F + .50f), 200); AFrame(V(6.75f, 0, F + .42f), 188, "nogo"); AFrame(V(7.20f, 0, F + .55f), 166, "nogo");
            Ladder(V(8.15f, 0, F + .50f), 90); D_SuTubeStand(V(7.72f, 0, F + .20f), 180, 6, true); Extinguisher(V(L + .16f, 0, F + .18f));
            // 뒷벽 오른쪽: 걸이와 양동이, 구석 개수대, 빨랫줄
            D_SuMopRack(V(5.55f, 1.62f, Bk), 0); MopBucket(V(4.85f, 0, Bk - .42f), 200); MopBucket(V(6.55f, 0, Bk - .50f), 40); D_SuMopSink(V(R - .45f, 0, Bk), 0); D_Wall("hands", V(R - .45f, 1.55f, Bk), 0, .52f, .30f);
            Vector3 la = V(7.05f, 1.98f, Bk), lb = V(R, 1.98f, 4.85f); k.Tube("ivory", .003f, 4, 4, la, (la + lb) / 2 + V(0, -.05f, 0), lb); for (int i = 0; i < 4; i++) { var q = Vector3.Lerp(la, lb, .2f + i * .2f) + V(0, -.045f, 0); float a = D_Yaw(la, lb) + 90; if (i < 2) D_SuGlove(q, a + i * 7); else At(q, a, () => { k.Box(i == 2 ? "yellow" : "cyan", -.14f, .14f, -.24f - (i - 2) * .05f, 0, -.006f, -.002f); k.Box(i == 2 ? "yellow" : "cyan", -.14f, .14f, -.14f, 0, .002f, .006f); k.Box("lgrey", -.07f, -.05f, -.03f, .02f, -.012f, .012f); k.Box("lgrey", .05f, .07f, -.03f, .02f, -.012f, .012f); }); }
            // 오른쪽 벽: 쉼터
            D_SuRest(V(R - .52f, 0, 2.75f), 0); D_Slippers(V(R - 1.22f, 0, 2.5f), 95); At(V(R, 1.72f, 1.55f), 90, () => I("d_su_vest", Vector3.zero, 0, () => { k.Cyl2("steel", V(0, .03f, 0), Vector3.back, .006f, .05f, 5); At(V(0, 0, -.05f), 0, () => D_Garment("D_suVest", .30f, false)); }, 0, 0, false)); At(V(R, 1.72f, 1.95f), 90, () => I("d_su_coat", Vector3.zero, 0, () => { k.Cyl2("steel", V(0, .03f, 0), Vector3.back, .006f, .05f, 5); At(V(0, 0, -.05f), 0, () => D_Garment("navy", .42f, true)); }, 0, 0, false));
            Clock(V(R, 2.2f, 2.9f), 90, 3.35f); D_Wall("notes", V(R, 1.45f, 3.25f), 90, .42f, .40f); WallFan(V(R, 2.1f, 3.9f), 90);
            // 바닥
            FloorStain(V(7.6f, .0005f, 5.3f), 20, 1.6f, 1.2f, 3); FloorStain(V(5.3f, .0005f, 5.2f), 80, 1.2f, .9f, 2); WallStain(V(7.2f, .5f, Bk), 0, 1.2f, .9f, 1); CeilStain(V(7.9f, 2.749f, 5.6f), 1.2f, 1);
            // 가운데: 막 들어온 휴지 한 팔레트 (풀다 만 것), 뜯은 상자
            At(V(5.55f, 0, 3.55f), 4, () => { D_SuPallet(Vector3.zero, 0); D_SuLoad("tp", V(0, .14f, 0)); D_SuLoad("tp", V(0, .14f, .50f)); D_SuLoad("tp", V(.01f, .54f, 0), 2); D_SuLoad("box2", V(0, .54f, .50f)); k.ColB(-.55f, .55f, .14f, .95f, -.5f, .5f); });
            Carton(V(5.45f, 0, 2.50f), 14, .48f, .34f, .36f, true); Carton(V(6.50f, 0, 3.75f), -8, .44f, .30f, .34f); k.RBox("D_suWrap", V(6.48f, .50f, 3.76f), V(.42f, .40f, .32f), .02f, 1);
            // 쉼터 옆: 작은 냉장고 위에 주전자와 종이컵, 그 옆에 내다 버릴 봉투
            Fridge(V(R, 0, 4.38f), 90, .88f); k.Lathe("ivory", V(R - .30f, .88f, 4.26f), 9, P(0, 0), P(.075f, 0), P(.082f, .11f), P(.062f, .185f), P(0, .195f)); k.Cyl("dark", V(R - .30f, 1.075f, 4.26f), .018f, .02f, 6); k.Tube("dark", .008f, 5, 3, V(R - .30f, 1.04f, 4.19f), V(R - .30f, 1.03f, 4.13f), V(R - .30f, .95f, 4.12f), V(R - .30f, .91f, 4.18f)); k.Cyl("dark", V(R - .30f, .88f, 4.26f), .08f, .012f, 9);
            Cup(V(R - .22f, .88f, 4.52f), "cardW"); Cup(V(R - .34f, .88f, 4.50f), "cardW"); k.RBox("yellow", V(R - .14f, .925f, 4.34f), V(.10f, .09f, .16f), .004f);
            D_SuGBag(V(R - .32f, 0, 5.03f), 20, "D_suWrap"); D_SuGBag(V(R - .34f, 0, 5.40f), 130, "D_suBag"); D_SuGBag(V(R - .80f, 0, 5.20f), 250, "D_suWrap"); k.ColB(R - .98f, R, 0, .5f, 4.82f, 5.64f);
        }

        // ── B108 전산 폐기물 ──
        static void D_SupplyB108(Room r, float W, float D, float L, float R, float F, float Bk)
        {
            // 왼쪽 벽·뒷벽: 파란 중량 선반
            D_SuBay(V(L, 0, 1.3f), 270, 2, "pc3", "crt", "kb", "box1"); D_SuBay(V(L, 0, 2.5f), 270, 2, "pc2", "pc3", "lcd", "-"); D_SuBay(V(L, 0, 3.7f), 270, 2, "crt", "prn", "cable", "boxL"); D_SuBay(V(L, 0, 4.9f), 270, 2, "pcl", "hdd", "-", "-");
            D_SuBay(V(1.3f, 0, Bk), 0, 2, "pc3", "kb", "box2", "-"); D_SuBay(V(2.5f, 0, Bk), 0, 2, "crt", "pc2", "prn", "box1"); D_SuBay(V(3.7f, 0, Bk), 0, 2, "pcl", "lcd", "crt", "-"); D_SuBay(V(4.9f, 0, Bk), 0, 2, "cable", "pc3", "hdd", "boxL"); D_SuBay(V(6.1f, 0, Bk), 0, 2, "box3", "kb", "-", "-");
            for (int i = 0; i < 3; i++) D_SuTubeBox(V(2.1f + i * .04f, 2.0f + (i / 2) * .171f, Bk - .16f - (i % 2) * .18f), i * 2 - 1, false);
            // 가운데: 팔레트 두 장에 쌓은 본체와 화면
            D_SuPallet(V(3.55f, 0, 2.55f), 3); At(V(3.55f, .14f, 2.55f), 3, () => { D_SuPcHeap(V(0, 0, -.28f), 0, 2, 4, 5); D_SuPcHeap(V(0, 0, .26f), 0, 2, 3, 11); });
            D_SuPallet(V(3.65f, 0, 3.95f), -4); At(V(3.65f, .14f, 3.95f), -4, () => { for (int i = 0; i < 4; i++) D_SuCrt(V(-.27f + (i % 2) * .54f, 0, -.26f + (i / 2) * .52f), i * 7 - 9); At(V(-.27f, .375f, -.24f), 6, () => D_SuCrt(Vector3.zero, 0)); At(V(.25f, .375f, .26f), -12, () => D_SuCrt(Vector3.zero, 0)); k.ColB(-.5f, .5f, 0, .76f, -.5f, .5f); });
            D_SuGaylord(V(5.55f, 0, 2.62f), 176); D_SuPc(V(6.32f, 0, 2.2f), 200, 3);
            D_Platform(V(5.5f, 0, 4.3f), 190); At(V(5.5f, .176f, 4.3f), 190, () => { D_MonPile(V(0, 0, -.18f), 3, 6); D_MonPile(V(.01f, 0, .20f), -6, 4); });
            // 오른쪽 벽: 작업대, 서버장(숨는 곳)
            At(V(R - .38f, 0, 2.55f), 90, () => { FoldTable(Vector3.zero, 0, 1.8f, .7f, "plyW"); At(V(-.45f, .730f, 0), 90, () => At(V(0, .09f, 0), 0, () => D_SuPc(Vector3.zero, 0, 2, 0, 90))); for (int i = 0; i < 5; i++) At(V(.18f, .730f + i * .027f, .12f), i * 17 % 11 - 5, () => { k.Box("steel", -.05f, .05f, 0, .026f, -.073f, .073f, "110111"); k.Cyl("gi", V(.005f, .0262f, .01f), .008f, .0006f, 6); }); At(V(.20f, .730f, -.14f), 25, () => { k.Box("steel", -.05f, .05f, 0, .026f, -.073f, .073f, "110111"); k.Box("white", -.035f, .035f, .0262f, .0264f, -.04f, .03f, "000100"); });
                At(V(.52f, .730f, .02f), -30, () => { k.RBox("teal", V(0, .08f, 0), V(.07f, .15f, .22f), .02f, 1); k.RBox("dark", V(0, -.0f + .03f, .14f), V(.06f, .06f, .10f), .012f, 1); k.Cyl2("steel", V(0, .10f, -.11f), Vector3.back, .014f, .05f, 6); k.Cyl2("steel", V(0, .10f, -.16f), Vector3.back, .004f, .07f, 5); }); k.Cyl2("orange", V(-.02f, .742f, -.20f), V(1, 0, .3f), .011f, .10f, 6); k.Cyl2("steel", V(.08f, .742f, -.17f), V(1, 0, .3f), .003f, .10f, 5); D_Lay("retn", V(.72f, .730f, -.16f), 12, .16f, .11f); D_Lay("paper", V(.70f, .730f, .14f), -8, .21f, .297f); });
            Battery(V(R - .30f, .735f, 3.30f)); D_Stool(V(R - 1.05f, 0, 2.7f), 20, "lBlack", .52f);
            D_HollowRack(V(R - .01f, 0, 5.75f), 90); Hide("빈 서버장", V(R - .46f, 0, 5.75f), 270, V(R - 1.65f, 0, 5.6f), 1.9f); D_Rack(V(R - .03f, 0, 5.02f), 90, 0); D_Rack(V(R - .03f, 0, 4.40f), 90, 0);
            // 문 벽: 본체 더미, 사다리, 형광등 상자
            D_SuPcHeap(V(3.75f, 0, F + .30f), 2, 3, 3, 3); D_SuPcHeap(V(5.25f, 0, F + .32f), -3, 3, 4, 8); D_SuPc(V(6.15f, 0, F + .36f), 14, 1); D_SuCrt(V(6.65f, 0, F + .36f), 195);
            D_SuTubeStand(V(7.15f, 0, F + .22f), 180, 6, true); D_SuTubeStand(V(7.36f, 0, F + .20f), 176, 5); D_SuTubeStand(V(7.58f, 0, F + .21f), 183, 8); Ladder(V(8.15f, 0, F + .55f), 90); D_SuLamp(V(7.3f, .017f, F + .75f), 12); D_SuLamp(V(7.4f, .017f, F + .86f), -5);
            Extinguisher(V(L + .16f, 0, F + .18f)); D_Wall("label", V(1.0f, 1.5f, F), 180, .40f, .30f); D_Wall("label", V(R, 1.55f, 1.95f), 90, .40f, .30f); D_Wall("todo", V(R, 1.45f, 2.45f), 90, .26f, 1.05f, -1.5f);
            // 바닥: 전선 뭉치, 상자, 얼룩
            D_Coil(V(6.4f, 0, 4.25f), 40); D_Coil(V(6.75f, 0, 4.6f), 130, "blue"); D_Cable(.006f, V(6.05f, .006f, 3.95f), V(6.85f, .006f, 3.85f), V(7.25f, .006f, 4.35f), V(6.95f, .006f, 4.95f)); Carton(V(7.22f, 0, 6.12f), 12, .48f, .34f, .36f, true); Keyboard(V(7.1f, .0f, 3.8f), 40);
            // 오른쪽 벽: 쌓아 둔 폐 프린터, 작업대 옆 뚫은 디스크 통
            for (int i = 0; i < 3; i++) Printer(V(R - .02f - (i % 2) * .012f, i * .262f, 3.78f + (i % 2) * .02f), 90 + i * 5 - 5);
            At(V(R - .38f, 0, 1.32f), 80, () => { foreach (int s in new[] { -1, 1 }) { k.Box("blue", s * .24f - .006f, s * .24f + .006f, 0, .26f, -.19f, .19f); k.Box("blue", -.234f, .234f, 0, .26f, s * .19f - .006f, s * .19f + .006f, "001111"); } k.Box("blue", -.234f, .234f, 0, .01f, -.184f, .184f, "000100"); for (int i = 0; i < 12; i++) At(V(-.15f + (i % 4) * .10f, .012f + (i / 4) * .05f + (i % 2) * .012f, -.09f + (i % 3) * .09f), i * 37 % 80 - 40, () => { k.Box("steel", -.05f, .05f, 0, .026f, -.073f, .073f); k.Cyl("gi", V(.005f, .0262f, .01f), .008f, .0006f, 6); }, i * 23 % 24 - 12, i * 31 % 20 - 10); k.ColB(-.24f, .24f, 0, .26f, -.19f, .19f); });
            FloorStain(V(4.6f, .0005f, 4.9f), 50, 1.8f, 1.3f, 3); FloorStain(V(2.2f, .0005f, 3.4f), 0, 1.3f, 1.0f, 2); WallStain(V(R, 1.9f, 3.6f), 90, 1.4f, 1.1f, 0); CeilStain(V(4.4f, 2.749f, 4.6f), 1.5f, 1);
        }
    }
}
