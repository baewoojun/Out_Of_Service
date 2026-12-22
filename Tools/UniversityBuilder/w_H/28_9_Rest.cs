using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 311·412 휴게실(창 없음). 311 = 시험 기간에 밤새우던 흔적, 412 = 짐을 빼다 만 방(속을 비운 자판기)
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_rest(Room r) => r.id == "412" ? new() { wall = "white", lo = "dadoB", dado = 1.1f, floor = "vinylB", ceil = "ctile", winB = false } : new() { wall = "wallP", lo = "dadoC", dado = 1.0f, rail = "orwood", floor = "woodfl", ceil = "ctile", baseb = "walnut", winB = false };
        static void Mats_H9() { K2.Mt("H_vBlue", "paint", .6f, 30, 64, 120, 1.1f); K2.Mt("H_vCream", "paint", .6f, 214, 204, 180, 1f); K2.Mt("H_vBrown", "paint", .6f, 84, 52, 36, 1f); K2.Glass("H_jug", 70, 130, 190, .45f, .9f); }

        // 자판기 조작부(세로 기둥): 화면, 지폐·동전 투입구, 반환 손잡이, 자물쇠. 앞면 z = f
        static void H_VendCtl(float cx, float f, bool on = false)
        {
            k.Box("off", cx - .07f, cx + .07f, 1.58f, 1.64f, f - .0016f, f - .0012f, "000010"); if (on) k.Box("ledR", cx - .05f, cx - .03f, 1.60f, 1.62f, f - .0022f, f - .0018f, "000010"); B("dgrey", cx - .05f, cx + .05f, 1.43f, 1.52f, f - .012f, f, .003f); k.Box("gi", cx - .036f, cx + .036f, 1.472f, 1.482f, f - .0128f, f - .0124f, "000010"); B("chrome", cx - .022f, cx + .022f, 1.31f, 1.39f, f - .008f, f, .003f); k.Box("gi", cx - .003f, cx + .003f, 1.33f, 1.37f, f - .0088f, f - .0084f, "000010"); k.Cyl2("chrome", V(cx, 1.22f, f), Vector3.back, .018f, .02f, 8); k.Cyl2("chrome", V(cx, 1.08f, f), Vector3.back, .013f, .008f, 8);
        }
        // 음료 자판기 문짝 앞면(폭 w, 문 두께 .05, 앞면 z = f, 왼쪽 끝 x = xl). gut = 속을 뺀 것(진열대 없음)
        static void H_VendDoor(float xl, float f, float w, float h, bool gut)
        {
            string bd = "H_vBlue"; float x0 = xl + .05f, x1 = xl + w - .25f, y0 = .98f, y1 = 1.74f; B(bd, xl, xl + w, y1, h, f, f + .05f, .005f); B(bd, xl, x0, y0, y1, f, f + .05f, .003f); B(bd, x1, xl + w, y0, y1, f, f + .05f, .003f); B("white", xl, xl + w, .07f, y0, f, f + .05f, .005f);
            k.Box("white", xl + .06f, xl + w - .06f, y1 + .035f, h - .035f, f - .0016f, f - .0012f, "000010"); k.Box("H_must", xl + .06f, xl + w - .06f, y1 + .035f, y1 + .05f, f - .0022f, f - .0018f, "000010");
            if (!gut)
            {
                k.Box("lamp", x0, x1, y0, y1, f + .047f, f + .0488f, "000010"); string[] c = { "red", "H_must", "green", "navy", "orange", "white", "teal", "maroon" };
                for (int r = 0; r < 3; r++) { float y = 1.035f + r * .245f; B("lgrey", x0, x1, y - .05f, y, f + .008f, f + .047f, .002f); for (int i = 0; i < 7; i++) { float x = x0 + .055f + i * (x1 - x0 - .11f) / 6; string m = c[(i * 3 + r * 5) % 8]; if ((i + r * 2) % 3 == 0) { k.Cyl(m, V(x, y, f + .03f), .024f, .13f, 6); k.Cyl("white", V(x, y + .13f, f + .03f), .011f, .028f, 5); } else k.Cyl(m, V(x, y, f + .03f), .026f, .115f, 6); k.Box("paper1", x - .022f, x + .022f, y - .026f, y - .008f, f + .0064f, f + .0068f, "000010"); k.Box("dgrey", x - .012f, x + .012f, y - .044f, y - .031f, f + .0064f, f + .0068f, "000010"); } }
                k.Box("H_glass", x0, x1, y0, y1, f + .002f, f + .004f, "000010");
            }
            else { k.Box("card", x0, x1, y0, 1.50f, f + .022f, f + .026f, "000111"); foreach (int s in new[] { -1, 1 }) { float tx = (x0 + x1) / 2 + s * .22f; k.Box("khaki", tx - .03f, tx + .03f, 1.40f, 1.50f, f + .0212f, f + .0216f, "000010"); k.Box("khaki", tx - .03f, tx + .03f, y0, y0 + .09f, f + .0212f, f + .0216f, "000010"); } }   // 유리를 빼고 골판지로 막아 둠(위 24cm 는 트임)
            H_VendCtl((x1 + xl + w) / 2, f); k.Box(bd, xl + .004f, xl + w - .004f, .56f, .90f, f - .0016f, f - .0012f, "000010"); k.Box("H_must", xl + .004f, xl + w - .004f, .60f, .63f, f - .0024f, f - .002f, "000010");
            B("dark", xl + .16f, xl + .66f, .22f, .44f, f - .012f, f, .006f); k.Box("gi", xl + .19f, xl + .63f, .25f, .41f, f - .0128f, f - .0124f, "000010"); B("dark", xl + .76f, xl + .88f, .30f, .40f, f - .012f, f, .004f); k.Box("gi", xl + .775f, xl + .865f, .315f, .37f, f - .0128f, f - .0124f, "000010");
        }
        // 자판기: 원점 = 뒷면 가운데 바닥, 앞 = -z. kind 0 = 캔·병 음료(폭 1.0), 1 = 종이컵 커피(폭 .72)
        static void H_Vend(Vector3 p, float yaw, int kind, bool on = false) => I($"H_vend_{kind}_{on}", p, yaw, () =>
        {
            if (kind == 0) { float w = 1.0f, d = .80f, h = 1.86f, f = -d; B("dark", -w / 2 + .04f, w / 2 - .04f, 0, .07f, f + .06f, -.04f); B("H_vBlue", -w / 2, w / 2, .07f, h, f + .05f, 0, .012f); H_VendDoor(-w / 2, f, w, h, false); k.ColB(-w / 2, w / 2, 0, h, f, 0); }
            else
            {
                float w = .72f, d = .68f, h = 1.80f, f = -d, cx = .275f; B("dark", -w / 2 + .04f, w / 2 - .04f, 0, .07f, f + .06f, -.04f); B("H_vCream", -w / 2, w / 2, .07f, h, f, 0, .012f); k.Box("H_vBrown", -w / 2 + .03f, w / 2 - .03f, 1.18f, h - .04f, f - .0016f, f - .0012f, "000010");
                string[] c = { "cream", "H_must", "white", "cream", "H_must" }; for (int r = 0; r < 2; r++) for (int i = 0; i < 5; i++) { float x = -.27f + i * .105f, y = 1.52f - r * .17f; k.Box(c[(i + r * 2) % 5], x - .04f, x + .04f, y, y + .10f, f - .003f, f - .0026f, "000010"); k.Box("H_vBrown", x - .028f, x + .028f, y + .012f, y + .03f, f - .0036f, f - .0032f, "000010"); k.Cyl2("lgrey", V(x, y - .03f, f), Vector3.back, .014f, .008f, 8); }
                H_VendCtl(cx, f, on); B("dark", -.27f, .09f, .78f, 1.12f, f - .008f, f, .004f); k.Box("gi", -.25f, .07f, .80f, 1.10f, f - .0088f, f - .0084f, "000010"); B("steel", -.25f, .07f, .80f, .812f, f - .06f, f - .004f, .002f); for (int i = 0; i < 6; i++) k.Box("gi", -.23f + i * .05f, -.21f + i * .05f, .8122f, .8126f, f - .05f, f - .012f, "000100");
                k.Box("gi", -w / 2 + .02f, w / 2 - .02f, .70f, .704f, f - .0016f, f - .0012f, "000010"); for (int i = 0; i < 6; i++) k.Box("dgrey", -.25f, .25f, .14f + i * .03f, .152f + i * .03f, f - .0016f, f - .0012f, "000010"); k.Cyl2("chrome", V(.27f, .52f, f), Vector3.back, .013f, .008f, 8); k.ColB(-w / 2, w / 2, 0, h, f, 0);
            }
        });
        // 속을 비운 음료 자판기: 문이 조금 열려 있고 안에 설 수 있다(안 높이 1.8). 원점·방향은 H_Vend 와 같다
        static void H_VendOpen(Vector3 p, float yaw) => I("H_vendopen", p, yaw, () =>
        {
            float w = 1.0f, d = .80f, h = 1.92f, f = -d, t = .025f; string bd = "H_vBlue"; B("dark", -w / 2 + .04f, w / 2 - .04f, 0, .07f, f + .06f, -.04f); foreach (int s in new[] { -1, 1 }) { B(bd, s > 0 ? w / 2 - t : -w / 2, s > 0 ? w / 2 : -w / 2 + t, .07f, h - t, f + .05f, -t, .003f); for (int i = 0; i < 4; i++) B("steel", s * (w / 2 - t - .012f) - .012f, s * (w / 2 - t - .012f) + .012f, 1.02f + i * .2f, 1.04f + i * .2f, -.66f, -.10f, .002f); }
            B(bd, -w / 2, w / 2, .07f, h, -t, 0, .003f); B(bd, -w / 2, w / 2, h - t, h, f + .05f, -t, .003f); B("dgrey", -w / 2 + t, w / 2 - t, .07f, .095f, f + .05f, -t, .002f);
            At(V(-w / 2, 0, f), 30, () => { H_VendDoor(0, 0, w, h, true); k.ColB(0, w, 0, h, 0, .05f); });
            k.ColB(-w / 2, -w / 2 + t, 0, h, f, 0); k.ColB(w / 2 - t, w / 2, 0, h, f, 0); k.ColB(-w / 2, w / 2, 0, h, -t, 0);
        });
        // 자판기에서 뺀 진열 선반(철망): 벽에 기대어 세움. 원점 = 바닥 가운데, 벽 = +z
        static void H_VTray(Vector3 p, float yaw, float lean = 12) => I("H_vtray", p, yaw, () => { float w = .66f, h = .50f; foreach (int s in new[] { -1, 1 }) { B("steel", s * w / 2 - .008f, s * w / 2 + .008f, 0, h, -.012f, .012f, .002f); B("steel", -w / 2, w / 2, (s + 1) / 2f * (h - .016f), (s + 1) / 2f * (h - .016f) + .016f, -.012f, .012f, .002f); } for (int i = 1; i < 7; i++) k.Box("steel", -w / 2 + i * w / 7 - .003f, -w / 2 + i * w / 7 + .003f, .016f, h - .016f, -.003f, .003f, "110011"); B("lgrey", -w / 2, w / 2, 0, .05f, -.05f, -.012f, .002f); }, lean, 0, false);
        // 잡지꽂이(낮은 나무): 원점 = 뒷면 가운데 바닥. few = 몇 권만 남음
        static void H_MagRack(Vector3 p, float yaw, bool few = false) => I("H_magrack_" + few, p, yaw, () =>
        {
            float w = .68f; foreach (int s in new[] { -1, 1 }) { k.Bar("H_dw", V(s * w / 2, 0, -.37f), V(s * w / 2, .95f, -.07f), .02f, .06f, .004f); k.Bar("H_dw", V(s * w / 2, 0, -.03f), V(s * w / 2, .95f, -.03f), .02f, .05f, .004f); } k.Bar("H_dw", V(-w / 2, .955f, -.05f), V(w / 2, .955f, -.05f), .07f, .02f, .004f);
            for (int j = 0; j < 3; j++) At(V(0, .12f + j * .28f, -.325f + j * .088f), 0, () =>
            {
                k.Box("H_dw", -w / 2, w / 2, -.012f, 0, -.05f, .036f); k.Box("H_dw", -w / 2, w / 2, 0, .045f, -.052f, -.044f); k.Box("H_dw", -w / 2, w / 2, 0, .25f, .03f, .036f, "110110");
                for (int i = 0; i < 3; i++) { int q = (i * 3 + j * 5 + 1) % 8; if (few && (i + j) % 3 != 0 || !few && i == 1 && j == 2) continue; float x = -.215f + i * .215f, z = .016f - (i + j) % 2 * .012f, u = (q % 4) * .25f, v = 1 - (q / 4 + 1) * .5f; k.Box("paper1", x - .097f, x + .097f, .002f, .268f, z, .03f, "110100"); k.Img("posters", V(x, .135f, z - .0006f), Vector3.right, Vector3.up, .194f, .266f, u + .003f, v + .158f, u + .247f, v + .497f); }
            }, 14);
            k.ColB(-w / 2, w / 2, 0, .95f, -.38f, 0);
        });
        // 네모 카페 탁자(.7), 기둥 하나
        static void H_CafeT(Vector3 p, float yaw, string top = "oakl") => I("H_cafet_" + top, p, yaw, () => { k.RBox(top, V(0, .705f, 0), V(.70f, .03f, .70f), .008f); k.Cyl("dgrey", V(0, .018f, 0), .032f, .674f, 8); k.Cyl("dgrey", Vector3.zero, .22f, .02f, 12); k.ColB(-.35f, .35f, .62f, .72f, -.35f, .35f); k.ColB(-.1f, .1f, 0, .7f, -.1f, .1f); });
        // 탕비대: 아래 장 + 개수대 + 타일 + 위 장. 폭 2.0, 원점 = 뒷면 가운데 바닥
        static void H_Kitchen(Vector3 p, float yaw) => I("H_kitchen", p, yaw, () =>
        {
            float w = 2.0f, d = .60f, h = .86f; B("dark", -w / 2 + .02f, w / 2 - .02f, 0, .09f, -d + .07f, -.02f); B("white", -w / 2, w / 2, .09f, h - .035f, -d + .02f, 0, .003f); B("darkst", -w / 2 - .01f, w / 2 + .01f, h - .035f, h, -d - .02f, 0, .006f); k.Box("wtile", -w / 2, w / 2, h, 1.42f, -.012f, 0, "110010"); B("white", -w / 2, w / 2, 1.42f, 2.08f, -.32f, 0, .003f);
            for (int i = 0; i < 4; i++) { float a = -w / 2 + i * w / 4 + .004f, e = -w / 2 + (i + 1) * w / 4 - .004f, hx = i % 2 == 0 ? e - .05f : a + .05f; B("oakl", a, e, .10f, h - .045f, -d, -d + .02f, .003f); B("steel", hx - .006f, hx + .006f, .52f, .68f, -d - .022f, -d, .003f); B("oakl", a, e, 1.43f, 2.07f, -.34f, -.32f, .003f); B("steel", hx - .006f, hx + .006f, 1.47f, 1.60f, -.362f, -.34f, .003f); }
            foreach (int s in new[] { -1, 1 }) { B("steel", -.675f + s * .285f - .01f, -.675f + s * .285f + .01f, h, h + .006f, -.50f, -.10f, .002f); B("steel", -.96f, -.39f, h, h + .006f, -.30f + s * .20f - .01f, -.30f + s * .20f + .01f, .002f); } k.Box("iron", -.95f, -.40f, h + .0012f, h + .0016f, -.49f, -.11f, "000100"); k.Cyl("chrome", V(-.675f, h + .0016f, -.30f), .026f, .003f, 8); k.Tube("chrome", .012f, 7, 3, V(-.675f, h, -.06f), V(-.675f, h + .27f, -.06f), V(-.675f, h + .31f, -.15f), V(-.675f, h + .23f, -.24f)); B("chrome", -.61f, -.55f, h, h + .05f, -.075f, -.045f, .004f); k.Bar("chrome", V(-.58f, h + .055f, -.06f), V(-.58f, h + .07f, -.13f), .014f, .010f, .003f);
            k.ColB(-w / 2, w / 2, 0, h, -d, 0); k.ColB(-w / 2, w / 2, 1.42f, 2.08f, -.34f, 0);
        });
        // 생수통(18.9L), 컵라면, 캔, 주전자, 실내화, 방석, 담요, TV 장, 음료 상자
        static void H_Jug(Vector3 p, float pitch = 0, float yaw = 0) => I("H_jug", p + V(0, pitch != 0 ? .136f : 0, 0), yaw, () => { k.Lathe("H_jug", Vector3.zero, 10, P(0, 0), P(.12f, 0), P(.135f, .02f), P(.135f, .14f), P(.127f, .155f), P(.135f, .17f), P(.135f, .30f), P(.10f, .36f), P(.03f, .39f), P(.028f, .44f)); k.Cyl("white", V(0, .43f, 0), .033f, .03f, 8); k.ColB(-.13f, .13f, 0, .44f, -.13f, .13f); }, pitch);
        static void H_Noodle(Vector3 p, int i, float yaw = 0) => I("H_noodle_" + i % 2, p, yaw, () => { k.Lathe("white", Vector3.zero, 8, P(0, 0), P(.038f, 0), P(.050f, .095f), P(.052f, .10f)); k.Lathe(i % 2 == 0 ? "red" : "H_must", V(0, .02f, 0), 8, P(.0408f, 0), P(.0482f, .055f)); k.Cyl("maroon", V(0, .082f, 0), .046f, .002f, 8); H_2s("paper1", V(-.05f, .101f, -.04f), V(-.065f, .15f, -.03f), V(-.065f, .15f, .03f), V(-.05f, .101f, .04f)); k.Bar("maple", V(-.03f, .104f, -.055f), V(.05f, .104f, .06f), .005f, .004f, .001f); k.Bar("maple", V(-.02f, .104f, -.06f), V(.062f, .104f, .05f), .005f, .004f, .001f); }, 0, 0, false);
        static void H_Can(Vector3 p, string m = "H_must", bool lying = false, float yaw = 0) => I("H_can_" + m, p + (lying ? V(0, .026f, 0) : Vector3.zero), yaw, () => { k.Cyl(m, Vector3.zero, .026f, .115f, 8); k.Cyl("chrome", V(0, .115f, 0), .022f, .002f, 8); }, lying ? 90 : 0, 0, false);
        static void H_Kettle(Vector3 p, float yaw) => I("H_kettle", p, yaw, () => { k.Cyl("dgrey", Vector3.zero, .078f, .02f, 10); k.Lathe("white", V(0, .02f, 0), 10, P(0, 0), P(.07f, 0), P(.074f, .02f), P(.064f, .17f), P(.05f, .195f), P(.012f, .21f), P(.012f, .225f)); k.Tube("dark", .009f, 5, 2, V(.066f, .16f, 0), V(.12f, .14f, 0), V(.12f, .06f, 0), V(.074f, .05f, 0)); k.Bar("white", V(-.06f, .17f, 0), V(-.095f, .19f, 0), .03f, .025f, .006f); }, 0, 0, false);
        static void H_Slip(Vector3 p, float yaw, string m = "H_mint") => I("H_slip_" + m, p, yaw, () => { foreach (int s in new[] { -1, 1 }) { k.RBox(m, V(s * .065f, .011f, s * .03f), V(.095f, .022f, .26f), .009f); k.RBox(m, V(s * .065f, .04f, s * .03f - .055f), V(.10f, .04f, .09f), .014f); } }, 0, 0, false);
        static void H_Cush(Vector3 p, float yaw, string m, float pitch = 0) => I("H_cushion_" + m, p, yaw, () => k.RBox(m, V(0, .20f, 0), V(.42f, .40f, .13f), .055f, 2, V(0, 0, .02f)), pitch, 0, false);
        // 소파(3인) 위에 덮인 담요. 소파와 같은 원점
        static void H_Blanket(string m) => I("H_blanket_" + m, Vector3.zero, 0, () => { k.RBox(m, V(.10f, .476f, -.52f), V(1.25f, .05f, .50f), .022f, 2, V(0, .02f, 0)); k.RBox(m, V(.22f, .31f, -.864f), V(1.0f, .34f, .04f), .018f, 2, V(0, 0, -.012f)); k.RBox(m, V(-.50f, .55f, -.50f), V(.36f, .16f, .44f), .07f, 2); }, 0, 0, false);
        static void H_TvCab(Vector3 p, float yaw) => I("H_tvcab", p, yaw, () => { B("H_dw", -.72f, .72f, .42f, .45f, -.40f, 0, .004f); foreach (float x in new[] { -.70f, 0, .70f }) B("H_dw", x - .01f, x + .01f, .04f, .42f, -.39f, 0, .002f); B("H_dw", -.70f, .70f, .04f, .06f, -.39f, 0, .002f); k.Box("H_dw", -.70f, .70f, .06f, .42f, -.012f, 0, "000010"); foreach (int s in new[] { -1, 1 }) B("dark", s * .62f - .03f, s * .62f + .03f, 0, .04f, -.36f, -.04f); k.ColB(-.72f, .72f, 0, .45f, -.4f, 0); });
        static void H_Crate(Vector3 p, float yaw, string m = "yellow") => I("H_crate_" + m, p, yaw, () => { B(m, -.20f, .20f, 0, .28f, -.15f, .15f, .008f); foreach (int s in new[] { -1, 1 }) k.Box("gi", -.07f, .07f, .20f, .235f, s * .1504f - .0002f, s * .1504f + .0002f, s < 0 ? "000010" : "000001"); k.Box("gi", -.185f, .185f, .2804f, .2808f, -.135f, .135f, "000100"); foreach (float x in new[] { -.062f, .062f }) k.Box(m, x - .004f, x + .004f, .281f, .2816f, -.135f, .135f, "000100"); foreach (float z in new[] { -.045f, .045f }) k.Box(m, -.185f, .185f, .281f, .2816f, z - .004f, z + .004f, "000100"); k.ColB(-.2f, .2f, 0, .28f, -.15f, .15f); });

        static void Kind_rest(Room r) { if (r.id == "412") H_Rest412(r); else H_Rest311(r); }

        // 311: 시험 기간. 소파에 담요, 탁자에 컵라면과 펴 둔 책. 자판기는 둘 다 꺼짐(정전)
        static void H_Rest311(Room r)
        {
            float W = r.W, D = r.D, H = 2.75f, R = W - TK, Z = D - TK;
            // ── TV 보는 자리 (왼쪽)
            Tv(V(TK, 1.55f, 3.9f), 270, 1.22f, .69f, "off"); H_TvCab(V(TK, 0, 3.9f), 270); At(V(TK, .45f, 3.9f), 270, () => { B("dark", -.46f, -.16f, 0, .045f, -.30f, -.10f, .004f); I("H_remote", V(.10f, 0, -.22f), 25, () => { B("dark", -.022f, .022f, 0, .016f, -.08f, .08f, .004f); k.Box("red", -.012f, -.002f, .0162f, .0166f, -.07f, -.06f, "000100"); }, 0, 0, false); BookPile(V(.46f, 0, -.2f), 8, 3); }); Battery(V(.33f, .455f, 4.14f)); Clock(V(TK, 2.33f, 3.9f), 270, 2.15f);
            Sofa(V(3.75f, 0, 3.9f), 90, 3, "lBrown"); At(V(3.75f, 0, 3.9f), 90, () => { H_Blanket("H_mint"); H_Cush(V(.66f, .52f, -.72f), 8, "H_must", 90); });
            LowTable(V(2.15f, 0, 3.9f), 90, 1.2f, "walnut"); At(V(2.15f, .4275f, 3.9f), 90, () => { H_OpenBook(V(-.20f, 0, .02f), 12, "navy"); H_Noodle(V(.26f, 0, -.12f), 0, 30); H_Noodle(V(.42f, 0, .10f), 1, 200); H_Can(V(.06f, 0, .19f)); H_Can(V(.13f, 0, .23f)); H_Can(V(-.50f, 0, -.18f), "teal"); H_Tumbler(V(-.47f, 0, .14f)); H_Pens(V(.02f, 0, -.20f)); Sheet(V(-.22f, .0005f, -.19f), 100, 1); });
            H_Bag(V(2.72f, 0, 5.25f), 200, "navy"); H_Slip(V(2.62f, 0, 3.2f), 80); H_Can(V(2.5f, 0, 4.72f), "H_must", true, 40);
            Sofa(V(1.72f, 0, Z), 0, 2, "lBrown"); H_Cush(V(1.38f, .45f, Z - .36f), 6, "H_pinkb", 12); AcStand(V(.44f, 0, Z), 0); Poster(V(1.35f, 1.66f, Z), 0, 0, .52f, 1.04f, -1.5f); Poster(V(2.02f, 1.63f, Z), 0, 6, .50f, 1.0f, 1);
            H_MagRack(V(TK, 0, 2.2f), 270); Poster(V(TK, 1.72f, 2.2f), 270, 7, .52f, 1.04f); WallFan(V(TK, 2.25f, 5.3f), 270); Plant(V(.52f, 0, .58f)); Extinguisher(V(1.25f, 0, .28f));
            // ── 뒷벽: 책장 둘, 자판기 둘, 분리수거
            Bookcase(V(3.12f, 0, Z), 0, 0, .80f, 1.95f, "walnut"); Bookcase(V(3.94f, 0, Z), 0, 1, .80f, 1.95f, "walnut");
            H_Vend(V(5.22f, 0, Z), 0, 0); H_Vend(V(6.12f, 0, Z), 0, 1); At(V(5.22f, 0, Z), 0, () => { H_Note(V(-.20f, .80f, -.802f), 0, 1, 4, .09f); H_Note(V(.02f, .74f, -.802f), 0, 2, -5, .09f); });
            Recycle(V(7.44f, 0, Z), 0); H_Jug(V(8.42f, 0, 6.12f)); H_Jug(V(8.40f, 0, 5.80f)); H_Can(V(6.9f, .90f, Z - .2f), "red"); H_Can(V(7.5f, 0, 5.72f), "teal", true, 100);
            // ── 오른쪽 벽: 냉장고, 탕비대(전자레인지 둘), 정수기, 청소도구함
            Fridge(V(R, 0, 5.30f), 90); H_Kitchen(V(R, 0, 3.90f), 90); At(V(R, .86f, 3.90f), 90, () => { Microwave(V(.16f, 0, -.07f), 0); Microwave(V(.70f, 0, -.07f), -5); H_Kettle(V(-.24f, 0, -.22f), 200); for (int i = 0; i < 3; i++) Cup(V(-.26f + i * .012f, i * .012f, -.46f)); H_Noodle(V(-.10f, 0, -.47f), 1, 70); H_Note(V(.16f, .30f, -.412f), 0, 0, 3, .09f); });
            Cooler(V(R - .19f, 0, 2.62f), 90); CleanLocker(V(R, 0, 1.75f), 90, "cabB"); Hide("청소도구함", V(R - .29f, 0, 1.75f), 270, V(R - 1.2f, 0, 1.75f), 1.8f); Bin(V(8.42f, 0, .95f), 0);
            // ── 문 벽: 게시판 밑 긴 탁자와 둥근 의자, 2인 소파
            Board(V(4.6f, 1.56f, TK), 180, 2.0f, 1.1f, true); FoldTable(V(4.6f, 0, TK + .33f), 180, 1.8f, .6f, "oakl"); H_Stool(V(4.1f, 0, 1.06f), 0); H_Stool(V(5.05f, 0, 1.15f), 30); At(V(4.6f, .729f, TK + .33f), 0, () => { H_Stand(V(.62f, 0, -.05f), 200); H_PaperPile(V(-.45f, 0, .02f), 10, 5); Cup(V(-.15f, 0, .08f), "cardW"); H_Can(V(.2f, 0, -.1f), "navy"); });
            Sofa(V(7.0f, 0, TK), 180, 2, "lGrey"); Poster(V(7.0f, 1.66f, TK), 180, 2, .52f, 1.04f, 1); Sock(V(5.9f, .32f, TK), 180);
            // ── 가운데: 카페 탁자 둘
            H_CafeT(V(5.9f, 0, 2.75f), 0); H_Shell(V(5.2f, 0, 2.75f), 268, "lgrey"); H_Shell(V(6.62f, 0, 2.80f), 96, "H_pla"); H_Shell(V(5.98f, 0, 3.47f), 352, "lgrey"); /* 남쪽 의자는 소파와의 사이(0.75m)를 막아 청소도구함 앞으로 갈 수 없게 했다 → 식탁 북쪽으로 옮긴다 */ At(V(5.9f, .72f, 2.75f), 0, () => { H_Noodle(V(-.12f, 0, .05f), 0, 110); H_Can(V(.12f, 0, -.14f), "navy"); Sheet(V(.14f, .0005f, .12f), 20, 2); });
            H_CafeT(V(6.3f, 0, 4.25f), 8); H_Shell(V(5.6f, 0, 4.2f), 262, "H_pla"); H_Shell(V(7.06f, 0, 4.42f), 70, "lgrey"); At(V(6.3f, .72f, 4.25f), 8, () => { BookPile(V(-.14f, 0, .12f), 20, 3); H_PaperPile(V(.12f, 0, -.08f), -14, 4); Cup(V(-.2f, 0, -.18f), "cardW"); });
            // ── 흔적
            Mess(V(4.5f, .001f, 2.3f), .5f, .7f, 5); CeilStain(V(6.7f, H, 3.3f), 1.1f); CeilStain(V(1.7f, H, 4.9f), .9f); FloorStain(V(5.5f, .0005f, 5.25f), 8, 1.3f, .7f, 3);
        }

        // 412: 짐을 빼다 만 방. 소파와 탁자는 한쪽에 모아 두고, 음료 자판기는 속을 비워 문이 열려 있다
        static void H_Rest412(Room r)
        {
            float W = r.W, D = r.D, H = 2.75f, R = W - TK, Z = D - TK;
            // ── 왼쪽 벽: 커피 자판기, 속 빈 음료 자판기(숨는 곳), 빼낸 선반과 빈 상자
            H_Vend(V(TK, 0, 4.25f), 270, 1); H_VendOpen(V(TK, 0, 5.25f), 270); Hide("빈 자판기 안", V(TK + .40f, 0, 5.25f), 90, V(2.05f, 0, 5.25f), 1.8f);
            for (int i = 0; i < 3; i++) H_VTray(V(.52f + i * .05f, 0, Z - .12f - i * .035f), i * 3 - 2, 11); H_Crate(V(1.25f, 0, 3.30f), 80, "yellow"); H_Crate(V(1.26f, .28f, 3.31f), 86, "yellow"); H_Crate(V(1.22f, 0, 2.86f), 96, "blue"); H_Can(V(1.3f, .5616f, 3.3f), "red"); H_Can(V(1.7f, 0, 3.05f), "H_must", true, 60);
            H_MagRack(V(TK, 0, 2.0f), 270, true); Clock(V(TK, 2.3f, 2.9f), 270, 11.6f); AcStand(V(.52f, 0, TK), 180); Extinguisher(V(1.25f, 0, .28f));
            // ── 뒷벽: 소파 둘을 붙여 놓고 그 위에 떼어 낸 TV 와 방석, 상자
            Sofa(V(3.6f, 0, Z), 0, 3, "lBrown"); Sofa(V(5.66f, 0, Z), 0, 2, "lBrown"); At(V(3.75f, .455f, Z - .47f), 3, () => Tv(V(0, .36f, 0), 0, 1.22f, .69f, "off", false), 13);
            H_Cush(V(2.86f, .525f, Z - .74f), 4, "H_must", 90); H_Cush(V(2.88f, .66f, Z - .73f), -8, "H_pinkb", 90); Carton(V(5.42f, .455f, Z - .50f), 6, .46f, .30f, .36f); H_Done(V(5.42f, .60f, Z - .682f), 6, .30f, 2); H_Cush(V(6.0f, .45f, Z - .36f), -5, "H_must", 12);
            At(V(3.6f, 1.62f, Z), 0, () => { k.RBox("dgrey", V(0, 0, -.02f), V(.42f, .30f, .04f), .004f); foreach (int s in new[] { -1, 1 }) B("steel", s * .16f - .015f, s * .16f + .015f, -.22f, .22f, -.055f, -.04f, .003f); k.Tube("dark", .005f, 5, 3, V(.12f, -.12f, -.045f), V(.16f, -.42f, -.06f), V(.10f, -.62f, -.05f), V(.14f, -.74f, -.07f)); });
            WallFan(V(5.4f, 2.25f, Z), 0); LowTable(V(3.75f, 0, 4.78f), 10, 1.2f, "walnut"); At(V(3.75f, .4275f, 4.78f), 10, () => { Carton(V(-.22f, 0, .02f), 4, .48f, .34f, .36f); H_Done(V(-.22f, .19f, -.164f), 4, .30f, -2); I("H_remote", V(.36f, 0, -.05f), 40, () => { B("dark", -.022f, .022f, 0, .016f, -.08f, .08f, .004f); k.Box("red", -.012f, -.002f, .0162f, .0166f, -.07f, -.06f, "000100"); }, 0, 0, false); Cup(V(.42f, 0, .16f), "cardW"); });
            Ladder(V(7.35f, 0, 5.55f), 20); CeilHole(V(7.3f, H, 5.5f), 2); MopBucket(V(6.95f, 0, 6.05f), 30);
            // ── 오른쪽 벽: 분리수거, 냉장고, 탕비대, 정수기와 빈 물통
            Recycle(V(R, 0, 5.72f), 90); Fridge(V(R, 0, 4.72f), 90); H_Kitchen(V(R, 0, 3.30f), 90); At(V(R, .86f, 3.30f), 90, () => { Microwave(V(.55f, 0, -.07f), 4); Carton(V(-.02f, 0, -.30f), -8, .50f, .30f, .40f, true); for (int i = 0; i < 4; i++) Cup(V(.12f + i * .004f, i * .012f, -.48f)); });
            Cooler(V(R - .19f, 0, 1.95f), 90); H_Jug(V(8.44f, 0, 1.46f)); H_Jug(V(8.42f, 0, 1.13f)); H_Jug(V(8.05f, 0, 1.22f), 90, 250); Bin(V(8.40f, 0, .55f), 2);
            // ── 문 벽: 빈 게시판, 탁자 둘과 쌓아 둔 의자, 손수레, 상자
            Board(V(4.7f, 1.56f, TK), 180, 2.0f, 1.1f, false); At(V(4.7f, 1.56f, TK + .0192f), 180, () => { H_Done(V(-.45f, .12f, 0), 0, .46f, -2); Poster(V(.55f, 0, 0), 0, 7, .40f, .80f, 2); foreach (var (x, y) in new[] { (-.80f, -.30f), (.05f, .34f), (-.2f, -.25f), (.86f, -.42f), (-.62f, .38f) }) k.Cyl2("blue", V(x, y, 0), Vector3.back, .008f, .010f, 6); });
            H_CafeT(V(4.0f, 0, TK + .40f), 0); H_CafeT(V(4.74f, 0, TK + .42f), 3); for (int i = 0; i < 4; i++) H_Shell(V(5.65f, i * .118f, .52f + i * .016f), 180, "lgrey"); for (int i = 0; i < 3; i++) H_Shell(V(6.28f, i * .118f, .54f + i * .016f), 176, "H_pla"); At(V(4.4f, .72f, TK + .40f), 0, () => { Carton(V(-.38f, 0, 0), 12, .40f, .26f, .32f); H_PaperPile(V(.40f, 0, .02f), 20, 6); });
            H_Dolly(V(7.2f, 0, TK), 180); Carton(V(7.95f, 0, .42f), 8, .5f, .36f, .4f); Carton(V(7.97f, .362f, .43f), -6, .46f, .30f, .36f);
            // ── 가운데: 싣다 만 손수레와 상자, 혼자 남은 의자
            H_Cart(V(5.75f, 0, 3.55f), 118, "blue"); At(V(5.75f, .203f, 3.55f), 118, () => { H_Crate(V(0, 0, -.18f), 90, "blue"); H_Crate(V(0, .28f, -.17f), 94, "yellow"); Carton(V(0, 0, .20f), 2, .44f, .30f, .34f); });
            Carton(V(4.9f, 0, 2.75f), 24, .5f, .36f, .4f); Carton(V(4.93f, .362f, 2.77f), -10, .44f, .30f, .34f, true); H_Done(V(4.82f, .19f, 2.56f), 24, .30f, 3); H_Shell(V(2.75f, 0, 3.85f), 255, "H_pla");
            // ── 흔적: 소파가 있던 자리의 긁힌 자국, 종이
            FloorStain(V(2.1f, .0005f, 3.6f), 90, 2.0f, .9f, 3); FloorStain(V(6.6f, .0005f, 2.3f), 10, 1.4f, 1.0f, 3); Mess(V(3.6f, .001f, 2.5f), 1.0f, .8f, 6); CeilStain(V(2.4f, H, 5.0f), 1.2f); CeilStain(V(6.2f, H, 1.8f), .9f); WallStain(V(1.6f, 2.2f, Z - .001f), 0, .7f, 1.0f, 0);
        }
    }
}
