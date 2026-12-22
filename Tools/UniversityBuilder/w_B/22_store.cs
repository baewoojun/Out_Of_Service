using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// B102 창고: 행사 물건. 가운데 선반 섬을 빙 도는 길, 고장난 자판기, 단상, 접이식 탁자·의자, 성탄 장식
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_store(Room r) => new() { wall = "wallP", lo = "dadoB", dado = 1.1f, rail = null, floor = "vinylG", ceil = "concD", H = 3.0f, lights = false, fcu = false, winB = false };

        // 선반에 물건 채우기. 놓는 물건은 몇 가지 크기로 정해 메시를 되풀이해 쓴다. full = 채운 정도, labs = 상자 이름표
        static void B_Fill(Vector3 p, float yaw, float w, float h, float d, int n, int[] labs, float full = .85f, int top = 1) => At(p, yaw, () =>
        {
            for (int i = 0; i < n; i++)
            {
                if (i == n - 1 && top == 0) continue; float y = B_RY(i, h, n), room = i == n - 1 ? .60f : (h - .14f) / (n - 1) - .06f, x = -w / 2 + .05f + Rf(0, .05f); while (x < w / 2 - .20f)
                {
                    if (!Ch(full)) { x += Rf(.15f, .35f); continue; } float L = w / 2 - .045f - x, t = Rf(0, 1), z = -d / 2; int lab = Ch(.75f) ? labs[Ri(labs.Length)] : -1; float dd = d > .5f ? .44f : .34f;
                    if (t < .30f && L > .40f) { float bh = room > .33f && Ch(.6f) ? .30f : .22f; B_LBox(V(x + .20f, y, z + Rf(-.02f, .02f)), Rf(-5, 5), .38f, bh, dd, lab); if (bh < .25f && room > .46f && Ch(.6f)) B_LBox(V(x + .21f, y + bh, z), Rf(-7, 7), .38f, .22f, dd, lab); x += .43f; }
                    else if (t < .46f && L > .56f) { B_Crate(V(x + .27f, y, z), Rf(-3, 3), new[] { "blue", "yellow", "lgrey", "green" }[Ri(4)], .52f, Mathf.Min(.26f, room), .36f); if (Ch(.6f)) B_Coil(V(x + .27f, y + .05f, z), Ch(.5f) ? "orange" : "rubber", .13f, 4, .010f); x += .58f; }
                    else if (t < .60f && L > .30f) { B_LBox(V(x + .145f, y, z), Rf(-6, 6), .27f, .20f, .30f, lab, false, "cardW"); if (room > .42f) B_LBox(V(x + .15f, y + .20f, z), Rf(-9, 9), .27f, .20f, .30f, lab, false, "cardW"); x += .33f; }
                    else if (t < .70f) { int c = Mathf.Min(3, Mathf.FloorToInt(L / .19f)); for (int j = 0; j < c; j++) B_Can(V(x + .10f + j * .185f, y, z + Rf(-.05f, .05f)), new[] { "white", "b_sky", "red", "b_lime" }[Ri(4)]); x += c * .185f + .05f; }
                    else if (t < .80f && L > .27f && room > .37f) { B_Tin18(V(x + .13f, y, z), Rf(-8, 8), Ch(.5f) ? "white" : "b_sky", -1); x += .29f; }
                    else if (t < .92f && L > .5f) { B_LBox(V(x + .24f, y, z + .02f), Rf(-4, 4), .46f, Mathf.Min(.26f, room - .02f), dd, lab, true); x += .53f; }
                    else { Binders(V(x + .16f, y, z + .13f), 0, 5); x += .36f; }
                }
            }
        });
        // 현수막 두루마리 (가운데, 길이 x). 끝에 그림 조각이 보인다
        static void B_BanRoll(Vector3 p, float yaw, string m, float L = 1.9f, float R = .055f, float pitch = 0, float roll = 0) => I($"b_banroll_{m}_{F1(L)}", p, yaw, () => { k.Cyl2(m, V(-L / 2, R, 0), Vector3.right, R, L, 10); foreach (int s in new[] { -1, 1 }) { B_Disc("cardW", V(s * (L / 2 + .0005f), R, 0), V(s, 0, 0), R * .9f, .0008f, 10); B_Disc("gi", V(s * (L / 2 + .0014f), R, 0), V(s, 0, 0), R * .4f, .0006f, 8); k.Cyl2("yellow", V(s * L * .3f - .01f, R, 0), Vector3.right, R + .003f, .02f, 10); } }, pitch, roll, false);
        // 접은 접이식 탁자 (벽에 기대 세움: 뒷면 아래가 원점, 길이 x)
        static void B_FoldedT(Vector3 p, float yaw, float lean, string top = "oakl") => I("b_foldedt_" + top, p, yaw, () => { B(top, -.9f, .9f, 0, .60f, -.030f, 0, .005f); foreach (int s in new[] { -1, 1 }) { B("steel", s * .72f - .014f, s * .72f + .014f, .05f, .55f, -.058f, -.030f, .004f); k.Bar("dgrey", V(s * .72f, .05f, -.045f), V(s * .72f - s * .62f, .08f, -.045f), .026f, .026f, .004f); k.Box("rubber", s * .10f - .02f, s * .10f + .02f, .06f, .10f, -.062f, -.030f); } k.Box("dgrey", -.80f, .80f, .48f, .51f, -.042f, -.030f, "110110"); k.ColB(-.9f, .9f, 0, .6f, -.06f, 0); }, lean);
        // 접은 의자 수레 (가운데, 길이 x)
        static void B_ChairCart(Vector3 p, float yaw, int n, string m = "lBlack") => I($"b_chaircart_{n}_{m}", p, yaw, () =>
        {
            float L = 1.5f; foreach (float z in new[] { -.24f, .24f }) k.Bar("dgrey", V(-L / 2, .14f, z), V(L / 2, .14f, z), .035f, .035f, .003f); foreach (int s in new[] { -1, 1 }) { k.Bar("dgrey", V(s * L / 2, .14f, -.26f), V(s * L / 2, .14f, .26f), .035f, .035f, .003f); foreach (float z in new[] { -.24f, .24f }) { k.Cyl2("rubber", V(s * (L / 2 - .05f), .055f, z - .014f), Vector3.forward, .055f, .028f, 10); k.Bar("dgrey", V(s * L / 2, .14f, z), V(s * L / 2, 1.05f, z), .028f, .028f, .003f); } k.Bar("dgrey", V(s * L / 2, 1.05f, -.25f), V(s * L / 2, 1.05f, .25f), .03f, .03f, .003f); }
            for (int i = 0; i < n; i++) k.At(V(-L / 2 + .12f + i * .075f, .16f, 0), Quaternion.Euler(0, 0, -4 + i * 37 % 5), () => { foreach (int s in new[] { -1, 1 }) k.Tube("steel", .010f, 5, 1, V(0, 0, s * .20f), V(0, .86f, s * .20f)); B(m, -.028f, -.006f, .34f, .68f, -.185f, .185f, .006f); B(m, -.014f, .012f, .70f, .85f, -.185f, .185f, .006f); k.Bar("steel", V(0, .12f, -.2f), V(0, .12f, .2f), .016f, .016f, .002f); }); k.ColB(-L / 2, L / 2, 0, 1.1f, -.27f, .27f);
        });
        // 이동식 단상 한 짝 (가운데). 카펫 윗면, 알루미늄 테, 아래는 주름천
        static void B_Stage(Vector3 p, float yaw, float h = .40f, bool skirt = true, float w = 1.8f, float d = .9f) => I($"b_stage_{F1(w)}_{F1(d)}_{F1(h)}_{skirt}", p, yaw, () =>
        {
            B("b_alu", -w / 2, w / 2, h - .08f, h - .008f, -d / 2, d / 2, .004f); k.Box("carpR", -w / 2 + .02f, w / 2 - .02f, h - .008f, h, -d / 2 + .02f, d / 2 - .02f, "110111"); foreach (int a in new[] { -1, 0, 1 }) foreach (int b in new[] { -1, 1 }) { k.Cyl("steel", V(a * (w / 2 - .06f), 0, b * (d / 2 - .06f)), .022f, h - .08f, 8); k.Cyl("rubber", V(a * (w / 2 - .06f), 0, b * (d / 2 - .06f)), .03f, .02f, 8); } foreach (int b in new[] { -1, 1 }) k.Bar("steel", V(-w / 2 + .06f, .10f, b * (d / 2 - .06f)), V(w / 2 - .06f, .10f, b * (d / 2 - .06f)), .02f, .02f, .002f); if (skirt) k.Curtain("curtR", V(-w / 2 + .03f, 0, -d / 2 - .012f), V(w / 2 - .03f, 0, -d / 2 - .012f), .015f, h - .05f, .11f, .022f, 4); k.ColB(-w / 2, w / 2, 0, h, -d / 2, d / 2);
        });
        // 인조 성탄 나무 (가운데). 별과 방울, 꼬마 전구
        static void B_XTree(Vector3 p, float yaw, float h = 1.55f, bool lit = false) => I($"b_xtree_{F1(h)}_{lit}", p, yaw, () =>
        {
            k.Cyl("walnut", V(0, .04f, 0), .022f, h - .1f, 6); for (int i = 0; i < 3; i++) At(V(0, .05f, 0), i * 120, () => k.Bar("dgrey", V(0, .02f, 0), V(0, -.035f, -.28f), .03f, .02f, .003f)); int T = 6; for (int t = 0; t < T; t++)
            {
                float y1 = h * (.40f + t * .118f), R = h * (.34f - t * .052f), dy = h * .23f; const int N = 22; Vector3 Q(int i) { float a = i * 6.28318f / N + t * .3f, q = i % 2 == 0 ? 1 : .60f; return V(Mathf.Cos(a) * R * q, y1 - dy * (i % 2 == 0 ? 1f : .70f) + .02f * ((i * 5 + t) % 3), Mathf.Sin(a) * R * q); } var o = V(0, y1, 0); for (int i = 0; i < N; i += 2) { k.Quad("turf", Q(i + 2), Q(i + 1), Q(i), o); k.Quad("turf", o, Q(i), Q(i + 1), Q(i + 2)); }
                for (int i = 0; i < 5 - t / 2; i++) { var c = Q(((i * 4 + t * 2) % N) / 2 * 2); string m = new[] { "red", "gold", "b_sky", "red", "b_vio" }[(i + t) % 5]; k.LatheA(m, c + V(0, -.065f, 0), 8, 60, new[] { P(0, 0), P(.024f, .010f), P(.030f, .03f), P(.022f, .052f), P(0, .06f) }); }
            }
            for (int i = 0; i < 26; i++) { float t = i / 25f, a = i * 1.05f, R = h * (.325f - t * .28f), y = h * (.20f + t * .70f); k.Box(lit ? "ledA" : "lens", Mathf.Cos(a) * R - .006f, Mathf.Cos(a) * R + .006f, y - .009f, y + .009f, Mathf.Sin(a) * R - .006f, Mathf.Sin(a) * R + .006f); }
            for (int i = 0; i < 5; i++) { float a = i * 1.2566f + 1.5708f; var c = V(0, h * 1.01f, 0); Vector3 A(float an, float r) => c + V(Mathf.Cos(an) * r, Mathf.Sin(an) * r, 0); foreach (int s in new[] { -1, 1 }) { var f = c + V(0, 0, s * .014f); if (s < 0) k.Quad("gold", f, A(a + .628f, .032f), A(a, .085f), A(a - .628f, .032f)); else k.Quad("gold", f, A(a - .628f, .032f), A(a, .085f), A(a + .628f, .032f)); } }
        }, 0, 0, false);
        static void B_Cone(Vector3 p, float lie = 0) => I("b_cone", p, Rf(0, 360), () => { B("rubber", -.18f, .18f, 0, .03f, -.18f, .18f, .008f); k.Lathe("orange", V(0, .03f, 0), 14, P(.13f, 0), P(.028f, .62f), P(.020f, .64f), P(0, .64f)); foreach (float y in new[] { .24f, .42f }) k.Lathe("white", V(0, .03f, 0), 14, P(.132f - y * .165f, y), P(.132f - (y + .09f) * .165f, y + .09f)); k.ColB(-.15f, .15f, 0, .5f, -.15f, .15f); }, lie);
        // 스피커 (가운데)
        static void B_Speaker(Vector3 p, float yaw) => I("b_speaker", p, yaw, () => { B("dark", -.21f, .21f, 0, .72f, -.19f, .19f, .012f); k.Box("rubW", -.185f, .185f, .03f, .69f, -.1915f, -.1905f, "000010"); B_Disc("off", V(0, .24f, -.1915f), B_bk, .15f, .004f, 18); B_Ring("dgrey", V(0, .24f, -.195f), B_bk, .155f, .010f, 18, 5); B_Disc("dgrey", V(0, .24f, -.1955f), B_bk, .05f, .012f, 10); B("off", -.11f, .11f, .50f, .62f, -.197f, -.190f, .004f); foreach (int s in new[] { -1, 1 }) B("rubber", s * .215f - .006f, s * .215f + .006f, .40f, .52f, -.06f, .06f, .004f); k.ColB(-.21f, .21f, 0, .72f, -.19f, .19f); });

        static void Kind_store(Room r)
        {
            float W = r.W, D = r.D, H = 3.0f; for (int i = 0; i < 4; i++) B_HangFl(V(1.4f + i * 3.2f, H, i < 3 ? 3.75f : 2.6f), 90, .30f); for (int i = 0; i < 2; i++) B_HangFl(V(3.0f + i * 3.2f, H, 1.3f), 90, .30f); B_Wrap("b_wrap", .07f, "blue", 10, V(TK, 2.80f, .42f), V(W - TK, 2.80f, .42f)); B_Pipe("red", .03f, 8, V(TK, 2.82f, .64f), V(W - TK, 2.82f, .64f)); foreach (float x in new[] { 1.8f, 4.6f, 7.4f, 10.6f }) { B_Hanger(V(x, 2.80f, .42f), .07f, H); B_Hanger(V(x, 2.82f, .64f), .03f, H); }
            int[] ev = { 5, 5, 4, 6 }, xm = { 4, 4, 5 }, ot = { 6, 3, 1, 7 };
            // 안쪽 벽 선반 넷, 문 쪽 벽 선반 셋, 가운데 섬 (앞뒤로 등 맞댐)
            for (int i = 0; i < 4; i++) { var p = V(2.15f + i * 1.65f, 0, D - TK - .02f); B_Rack(p, 0, 1.6f, 2.1f, .46f, 4); B_Fill(p, 0, 1.6f, 2.1f, .46f, 4, i < 2 ? xm : ev, i == 2 ? .55f : .9f); }
            for (int i = 0; i < 3; i++) { var p = V(1.15f + i * 1.65f, 0, TK + .02f); B_Rack(p, 180, 1.6f, 1.9f, .46f, 4); B_Fill(p, 180, 1.6f, 1.9f, .46f, 4, i == 1 ? ev : ot, i == 2 ? .45f : .85f); }
            for (int i = 0; i < 3; i++) { var p = V(2.70f + i * 1.65f, 0, 2.86f); B_Rack(p, 0, 1.6f, 1.75f, .62f, 4, "cabB"); if (i != 1) B_Fill(p, 0, 1.6f, 1.75f, .62f, 4, i == 0 ? xm : ot, .8f); }
            // 섬 가운데 칸: 현수막 두루마리를 켜켜이 (선반 밖으로 조금 나온다)
            string[] rl = { "cardW", "b_sky", "red", "cream", "b_pink", "navy", "white" }; for (int s = 0; s < 4; s++) { float y = B_RY(s, 1.75f, 4); int n = new[] { 4, 4, 3, 2 }[s]; for (int i = 0; i < n; i++) B_BanRoll(V(4.35f + Rf(-.03f, .03f), y, 2.38f + i * .118f), Rf(-.6f, .6f), rl[(s * 3 + i) % 7], 1.5f); if (s < 3) for (int i = 0; i < n - 1; i++) B_BanRoll(V(4.35f + Rf(-.05f, .05f), y + .098f, 2.44f + i * .118f), Rf(-.6f, .6f), rl[(s * 2 + i + 4) % 7], 1.5f); }
            // 막다른 구석: 무대 막 뒤 (숨는 곳). ㄱ자 레일
            float rx = 1.22f, rz = 3.72f; k.Tube("steel", .016f, 8, 1, B_Bend(.12f, V(TK, 2.12f, rz), V(rx, 2.12f, rz), V(rx, 2.12f, D - TK))); foreach (var q in new[] { V(.65f, 2.12f, rz), V(rx, 2.12f, 4.3f) }) k.Box("steel", q.x - .006f, q.x + .006f, 2.12f, H, q.z - .006f, q.z + .006f, "110011"); k.Curtain("curtR", V(.12f, 0, rz), V(.86f, 0, rz), .04f, 2.10f, .17f, .045f, 6); k.Curtain("curtR", V(1.02f, 0, rz), V(rx - .02f, 0, rz), .04f, 2.10f, .12f, .045f, 6); k.Curtain("curtR", V(rx, 0, rz + .06f), V(rx, 0, D - .58f), .04f, 2.10f, .17f, .045f, 6); k.ColB(TK, rx, 0, 2.1f, rz - .03f, rz + .03f); k.ColB(rx - .03f, rx + .03f, 0, 2.1f, rz, D - TK); Hide("무대 막 뒤", V(.66f, 0, 4.40f), 180, V(.66f, 0, 3.05f), 2.0f);
            // 왼쪽 벽: 고장난 자판기, 교통 고깔
            B_Vend(V(TK + .04f, 0, 2.35f), 270, "b_sky", 0, true); for (int i = 0; i < 3; i++) B_Cone(V(.42f, i * .075f, 1.45f)); B_Cone(V(.80f, .18f, 1.18f), 88);
            // 오른쪽 열린 구역: 단상, 연설대, 스피커, 탁자 더미, 의자 수레, 성탄 나무
            B_Stage(V(11.40f, 0, 4.30f), 0); B_Stage(V(11.42f, .40f, 4.32f), 1.5f, .40f, false); B_Stage(V(9.95f, 0, 4.48f), 90, .20f, false, .6f, .9f); Lectern(V(11.85f, .80f, 4.38f), 12, "walnut"); B_Speaker(V(10.92f, .80f, 4.42f), -8); B_Speaker(V(9.25f, 0, 4.62f), 6);
            for (int i = 0; i < 4; i++) B_FoldedT(V(W - TK - .20f - i * .072f, 0, 2.85f + (i % 2) * .05f), 90, -13, i == 2 ? "white" : "oakl"); At(V(W - TK - .005f, 0, 2.85f), 90, () => k.ColB(-.95f, .95f, 0, .75f, -.5f, 0)); B_ChairCart(V(W - TK - .42f, 0, .98f), 90, 15); B_XTree(V(8.45f, 0, 4.25f), 20, 1.60f, true); Lit(V(8.45f, .95f, 3.65f), C(1f, .50f, .16f), .42f, 3.8f);
            B_LBox(V(8.62f, 0, 3.42f), 24, .46f, .30f, .36f, 4, true); B_Coil(V(8.18f, 0, 3.55f), "turf", .12f, 3, .016f); for (int i = 0; i < 5; i++) { string m = new[] { "red", "gold", "b_sky" }[i % 3]; I("b_ball_" + m, V(8.62f + Rf(-.12f, .12f) + (i > 2 ? Rf(.25f, .5f) : 0), i > 2 ? .032f : .145f, 3.42f + Rf(-.08f, .08f) - (i > 2 ? .34f : 0)), Rf(0, 360), () => k.LatheA(m, Vector3.zero, 10, 60, new[] { P(0, -.032f), P(.022f, -.023f), P(.032f, 0), P(.022f, .023f), P(.008f, .030f), P(.008f, .038f), P(0, .038f) }), 70, 0, false); }
            // 문 쪽 벽 오른쪽·왼쪽: 걸린 현수막, 손수레, 사다리, 세워 둔 배너
            B_Pic("fest", V(7.55f, 1.95f, TK + .012f), 2.9f, .90f, Vector3.left, V(0, 1, .02f)); foreach (int s in new[] { -1, 1 }) foreach (float y in new[] { 1.50f, 2.40f }) B_Disc("steel", V(7.55f + s * 1.42f, y, TK + .006f), Vector3.forward, .012f, .012f, 7); B_HandTruck(V(6.35f, 0, TK + .30f), 180); B_Cart4(V(7.55f, 0, TK + .42f), 180, "b_mach"); At(V(7.55f, .203f, TK + .42f), 180, () => { B_LBox(V(-.18f, 0, 0), 3, .38f, .30f, .34f, 5); B_LBox(V(.20f, 0, .02f), -6, .27f, .20f, .30f, 5, false, "cardW"); B_LBox(V(-.17f, .30f, .0f), -9, .38f, .22f, .34f, 6); });
            Bin(V(8.75f, 0, TK + .30f), 0); Extinguisher(V(9.15f, 0, TK + .15f), 180); B_Clip(V(9.12f, 1.42f, TK + .001f), 180, "check_w"); B_Pic("moved", V(9.10f, 1.80f, TK + .004f), .44f, .20f, Vector3.left); Ladder(V(8.35f, 0, 2.1f), 80); Battery(V(6.0f, B_RY(2, 1.75f, 4), 2.30f));
            for (int i = 0; i < 3; i++) FloorStain(V(Rf(1.5f, 11), .0005f, i == 0 ? 1.5f : Rf(3.2f, 3.9f)), Rf(0, 360), 1.3f, 1.1f, 2 + i % 2); WallStain(V(W - TK - .001f, 1.6f, 3.4f), 90, 1.5f, 2.2f, 0); WallStain(V(8.4f, 2.0f, D - TK - .001f), 0, 1.4f, 1.8f, 0); CeilStain(V(9.6f, H, 2.4f), 1.6f); Papers(V(9.2f, .001f, 2.2f), 6, 1.2f); B_Puddle(V(1.05f, 0, 1.9f), .32f, .42f);
        }
    }
}
