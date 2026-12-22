using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 그룹 A 공용: 재질과 여러 방이 같이 쓰는 작은 물건. 원점 = 바닥 뒤 가운데, 앞 = -z
namespace HanulBuild
{
    public static partial class Uni
    {
        static void Mats_A()
        {
            K2.Pic("atlas_A", "atlas_A", .30f, 0, false, C(.90f, .90f, .90f)); K2.Pic("a_gloss", "atlas_A", .86f, 0, false, C(.80f, .80f, .80f)); K2.Pic("a_rug", "atlas_A", .06f, 0, false, C(.62f, .62f, .62f));
            // 비행기
            K2.Mt("a_shell", "paint", 1.2f, 226, 222, 210, .92f, 0, .4f); K2.Mt("a_cwall", "paint", 1.4f, 232, 228, 216, .75f, 0, .3f); K2.Mt("a_ext", "paint", 1.8f, 232, 234, 236, 1.1f, 0, .3f); K2.Mt("a_blue", "paint", 1.8f, 26, 54, 118, 1.15f, 0, .3f); K2.Mt("a_seat", "seatb", .30f, 235, 235, 235, .9f, 0, 1f); K2.Mt("a_belt", "textile", .22f, 138, 130, 120, .6f); K2.Mt("a_cabfl", "carpet", .42f, 96, 86, 82, .42f, 0, 1.1f); K2.Mt("a_cart", "brushed", .5f, 150, 153, 158, .9f, .8f, .5f); K2.Mt("a_cartB", "paint", 1, 34, 62, 120, 1.0f); K2.Mt("a_scarf", "textile", .3f, 206, 70, 76, 1.2f); K2.Mt("a_vest", "textile", .3f, 244, 186, 30, .9f); K2.Mt("a_unif", "jersey", .4f, 30, 42, 78, .8f);
            K2.Mt("a_line", null, 1, 206, 222, 208, .3f, 0, 1, C(.20f, 1f, .46f, .30f)).globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            // 계단 나무(밝은 단풍) 세 톤, 세로 살 벽, 카펫
            K2.Mt("a_mapL", "oak", 1.5f, 214, 172, 118, 1.75f, 0, .45f); K2.Mt("a_mapM", "oak", 1.5f, 202, 158, 104, 1.7f, 0, .45f); K2.Mt("a_mapD", "oak", 1.5f, 222, 184, 132, 1.8f, 0, .45f); K2.Mt("a_slat", "paint", 1.2f, 180, 176, 164, .75f, 0, .4f); K2.Mt("a_slatB", null, 1, 60, 58, 54, .2f); K2.Mt("a_brz", "paint", 1, 50, 46, 42, .98f, .2f); K2.Mt("a_turf", "carpetg", 1.15f, 214, 214, 214, .5f, 0, 1f); K2.Mt("a_concL", "plaster", 3f, 178, 173, 161, .5f, 0, .9f); K2.Mt("a_felt", "fleece", .6f, 74, 86, 92, .35f, 0, 1f); K2.Mt("a_feltO", "fleece", .6f, 196, 92, 44, .35f, 0, 1f); K2.Mt("a_feltG", "fleece", .6f, 150, 152, 146, .35f, 0, 1f);
            foreach (var (n, r, g, b) in new[] { ("a_cOr", 214, 88, 34), ("a_cBr", 92, 66, 48), ("a_cGp", 170, 152, 150), ("a_cYe", 222, 170, 50), ("a_cWh", 206, 198, 190), ("a_cTe", 44, 112, 116), ("a_cNv", 44, 62, 100), ("a_cGr", 108, 136, 84), ("a_bag", 96, 66, 60) }) K2.Mt(n, "fleece", .5f, r, g, b, .4f, 0, 1.1f);
            // 라운지·토론실
            K2.Mt("a_wallT", "plaster", 2.4f, 54, 92, 100, .8f, 0, .5f); K2.Mt("a_wallW", "plaster", 2.4f, 230, 226, 216, .8f, 0, .5f); K2.Mt("a_wallO", "plaster", 2.4f, 206, 128, 78, .8f, 0, .5f); K2.Mt("a_loF", "carpet", .6f, 134, 130, 124, .5f); K2.Mt("a_leaf", "leather", .16f, 46, 78, 40, 1.15f, 0, .5f); K2.Mt("a_soil", "carpet", .3f, 54, 42, 32, .3f); K2.Mt("a_terra", "plaster", .6f, 176, 98, 66, .6f, 0, .6f); K2.Mt("a_tape", "fleece", .5f, 206, 178, 120, .9f, 0, .2f); K2.Mt("a_tapeB", "textile", .3f, 40, 92, 168, 1f);
            K2.Glass("a_vinyl", 214, 222, 224, .20f, .90f, "textile", .7f); K2.Glass("a_pane", 206, 222, 218, .07f, .97f); K2.Glass("a_smud", 226, 232, 230, .055f, .40f, "textile", .5f); K2.Glass("a_film", 214, 224, 224, .58f, .45f); K2.Glass("a_shade", 236, 236, 230, .26f, .92f); foreach (var g in new[] { "a_vinyl", "a_shade" }) K2.Mats[g].SetFloat("_Cull", 0);
        }
        // 둥근 네모(타원 창)를 가로 띠로 나눠 붙이는 그림. -z 를 본다
        static void A_Oval(string id, Vector3 c, float w, float h, float r, string m = "atlas_A", int n = 9)
        {
            var q = A_Cell[id]; float Hw(float y) { float d = Mathf.Abs(y) - (h / 2 - r); return d <= 0 ? w / 2 : w / 2 - r + Mathf.Sqrt(Mathf.Max(0, r * r - d * d)); }
            var ys = new List<float>(); for (int i = 0; i <= n / 2; i++) ys.Add(-h / 2 + r * (1 - Mathf.Cos(i / (float)(n / 2) * 1.5708f))); for (int i = n / 2; i >= 0; i--) ys.Add(h / 2 - r * (1 - Mathf.Cos(i / (float)(n / 2) * 1.5708f)));
            for (int i = 0; i + 1 < ys.Count; i++) { float a = ys[i], b = ys[i + 1], p = Hw(a), s = Hw(b); Vector2 T(float x, float y) => new(Mathf.Lerp(q.u0, q.u1, x / w + .5f), Mathf.Lerp(q.v0, q.v1, y / h + .5f)); k.RawQuad(m, c + V(-p, a, 0), c + V(-s, b, 0), c + V(s, b, 0), c + V(p, a, 0), T(-p, a), T(-s, b), T(s, b), T(p, a)); }
        }
        // 둥근 네모 고리(창틀). -z 쪽으로 d 만큼 나온다
        static void A_Ring(string m, Vector3 c, float w, float h, float r, float tw, float d, int n = 3) { var p = new List<Vector3>(); foreach (var q in K2.Rect2(w, h, r, n)) p.Add(c + V(q.x, q.y, 0)); k.Sweep(m, K2.Rect2(d, tw, Mathf.Min(d, tw) * .4f, 1), p, true, 60, Vector3.forward, true); }
        // 방석·쿠션
        static void A_Cush(Vector3 p, float yaw, string m, float w = .42f, float pitch = 0) => I($"A_cush_{m}_{F1(w)}", p, yaw, () => k.RBox(m, V(0, .02f, 0), V(w, .038f, .42f), .014f), pitch, 0, false);
        static void A_Pillow(Vector3 p, float yaw, string m, float pitch = -62) => I("A_pillow_" + m, p, yaw, () => k.RBox(m, V(0, .18f, 0), V(.40f, .36f, .10f), .048f, 2, V(0, 0, .022f)), pitch, 0, false);
        // 여행 가방(바퀴 달린 것)
        static void A_Case(Vector3 p, float yaw, string m = "a_cartB", bool up = true, float roll = 0) => I($"A_case_{m}_{up}", p, yaw, () =>
        {
            k.RBox(m, V(0, .315f, -.11f), V(.36f, .52f, .21f), .03f); foreach (float x in new[] { -.11f, -.037f, .037f, .11f }) k.RBox(m, V(x, .315f, -.2175f), V(.034f, .44f, .010f), .004f); k.Box("dark", -.181f, .181f, .31f, .318f, -.216f, -.004f, "110000"); k.RBox("dark", V(0, .583f, -.10f), V(.13f, .022f, .03f), .006f);
            foreach (int s in new[] { -1, 1 }) { foreach (float z in new[] { -.18f, -.04f }) k.Cyl2("rubber", V(s * .14f - .012f, .028f, z), Vector3.right, .028f, .024f, 8); k.RBox("dark", V(s * .14f, .052f, -.11f), V(.05f, .03f, .19f), .006f); if (up) k.Tube("steel", .007f, 6, 1, V(s * .075f, .56f, -.02f), V(s * .075f, .97f, -.02f)); } if (up) k.RBox("dark", V(0, .98f, -.02f), V(.19f, .03f, .032f), .008f); k.Col(V(0, .31f, -.11f), V(.36f, .6f, .22f));
        }, 0, roll);
        // 초록 화분 (잎 달린 것): kind 0 큰 잎, 1 길쭉한 잎
        static void A_Plant(Vector3 p, float yaw, int kind = 0, string pot = "white") => I($"A_plant_{kind}_{pot}", p, yaw, () =>
        {
            if (kind == 2) { k.Lathe(pot, Vector3.zero, 12, P(0, 0), P(.055f, 0), P(.075f, .12f), P(.066f, .12f)); k.Lathe("a_soil", V(0, .105f, 0), 10, P(.068f, 0), P(0, .006f)); for (int i = 0; i < 9; i++) At(V(0, .11f, 0), i * 137.5f, () => A_Leaf(V(0, 0, .015f), .030f, .24f - i * .012f, -72 + i * 7, 1.1f)); return; }
            k.Lathe(pot, Vector3.zero, 16, P(0, 0), P(.15f, 0), P(.20f, .34f), P(.21f, .36f), P(.195f, .36f), P(.18f, .30f)); k.Lathe("a_soil", V(0, .30f, 0), 14, P(.185f, 0), P(0, .015f)); int n = kind == 0 ? 11 : 15;
            for (int i = 0; i < n; i++)
            {
                float a = i * 137.5f, t = i / (float)n; At(V(Mathf.Sin(a) * .04f, .31f, Mathf.Cos(a) * .04f), a, () =>
                {
                    if (kind == 0) { float h = .85f - t * .55f, o = .10f + t * .30f; k.Tube("a_leaf", .007f, 5, 2, Vector3.zero, V(0, h * .6f, o * .35f), V(0, h, o)); A_Leaf(V(0, h, o), .19f + .05f * (i % 3), .34f, 34 + t * 34); }
                    else A_Leaf(Vector3.zero, .05f, .95f - t * .35f, -74 + t * 34, .35f);
                });
            }
            k.ColB(-.17f, .17f, 0, .8f, -.17f, .17f);
        });
        // 잎 한 장(양면). +z 로 뻗고 pitch 만큼 숙인다
        static void A_Leaf(Vector3 p, float w, float L, float pitch, float bend = .9f) => At(p, 0, () =>
        {
            const int N = 5; var c = new Vector3[N + 1]; var hw = new float[N + 1]; float a = 0, y = 0, z = 0; for (int i = 0; i <= N; i++) { float t = i / (float)N; c[i] = V(0, y, z); hw[i] = w * Mathf.Sin(Mathf.Clamp01(t * .93f + .07f) * Mathf.PI) * (1.1f - .35f * t); y -= Mathf.Sin(a) * L / N; z += Mathf.Cos(a) * L / N; a += bend / N; } hw[N] = .002f;
            for (int i = 0; i < N; i++) foreach (int s in new[] { -1, 1 }) { Vector3 A = c[i], B2 = c[i + 1], C2 = B2 + V(s * hw[i + 1], hw[i + 1] * .28f, 0), D2 = A + V(s * hw[i], hw[i] * .28f, 0); if (s > 0) { k.Quad("a_leaf", A, B2, C2, D2); k.Quad("a_leaf", D2, C2, B2, A); } else { k.Quad("a_leaf", D2, C2, B2, A); k.Quad("a_leaf", A, B2, C2, D2); } }
        }, pitch);
        // 펼친·덮인 노트북
        static void A_Laptop(Vector3 p, float yaw, bool open = true) => I("A_laptop" + open, p, yaw, () => { k.RBox("lgrey", V(0, .009f, 0), V(.33f, .016f, .23f), .003f); if (open) { A_Pic("keys", V(0, .0176f, .02f), .28f, .10f, Vector3.right, Vector3.forward); At(V(0, .014f, .112f), 0, () => { k.RBox("lgrey", V(0, .11f, .004f), V(.33f, .22f, .007f), .002f); k.Box("off", -.155f, .155f, .012f, .21f, -.0004f, -.0002f, "000010"); }, 18); } else k.RBox("lgrey", V(0, .0215f, 0), V(.33f, .007f, .23f), .002f); }, 0, 0, false);
        static void A_Mug(Vector3 p, float yaw, string m = "porc") => I("A_mug_" + m, p, yaw, () => { k.Lathe(m, Vector3.zero, 12, P(0, 0), P(.036f, 0), P(.040f, .006f), P(.041f, .092f), P(.037f, .092f), P(.035f, .012f), P(0, .012f)); k.Tube(m, .0055f, 5, 2, V(.038f, .074f, 0), V(.066f, .068f, 0), V(.064f, .032f, 0), V(.038f, .022f, 0)); k.Cyl("lBrown", V(0, .05f, 0), .0375f, .001f, 10); }, 0, 0, false);
        // 벽에 붙인 종이 한 장 (테이프 두 조각)
        static void A_Note(Vector3 p, float yaw, string id, float w, float h, float roll = 0, bool tape = true) => At(p, yaw, () => { A_Pic(id, V(0, 0, -.003f), w, h); if (tape) foreach (int s in new[] { -1, 1 }) k.Img("a_tape", V(s * w * .42f, h / 2 - .004f, -.0036f), V(1, s * .35f, 0), V(-s * .35f, 1, 0), .045f, .016f); }, 0, roll);
    }
}
