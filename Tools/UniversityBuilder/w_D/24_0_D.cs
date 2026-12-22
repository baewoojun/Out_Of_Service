using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// 그룹 D 공용: 재질, 그림판(atlas_D) 자리표, 여러 방이 같이 쓰는 작은 부품
namespace HanulBuild
{
    public static partial class Uni
    {
        static void Mats_D()
        {
            K2.Pic("D_pic", "atlas_D", .32f, 0, false, C(.90f, .90f, .90f));
            // 그림판을 바탕에 곱해서 얹는 잉크 (흰 바탕은 안 보이고 선만 남는다)
            var ink = K2.Stain("D_ink", "atlas_D"); ink.SetColor("_BaseColor", Color.white); ink.SetFloat("_Blend", 3); ink.SetInt("_SrcBlend", (int)BlendMode.DstColor); ink.SetInt("_DstBlend", (int)BlendMode.Zero); ink.SetInt("_SrcBlendAlpha", (int)BlendMode.Zero); ink.SetInt("_DstBlendAlpha", (int)BlendMode.One); ink.EnableKeyword("_ALPHAMODULATE_ON"); ink.renderQueue = 2999 + 2;
            // 방송실
            K2.Mt("D_green", "paint", 1.6f, 38, 158, 64, .55f, 0, .35f); K2.Mt("D_floorK", "paint", 2.4f, 66, 69, 74, 1.12f, 0, .3f); K2.Mt("D_wallK", "plaster", 2.4f, 62, 64, 70, .55f, 0, .6f); K2.Mt("D_ceilK", "plaster", 2.8f, 46, 47, 51, .4f, 0, .9f); K2.Mt("D_aco", "textile", .5f, 74, 78, 88, .45f, 0, 1.2f); K2.Mt("D_drape", "jersey", .4f, 24, 24, 28, .45f, 0, 1); K2.Mt("D_perf", "perf", .256f, 214, 206, 196, 1, 0, .9f); K2.Mt("D_glossW", null, 1, 226, 230, 234, .94f); K2.Mt("D_glossB", null, 1, 18, 50, 112, .93f);
            // 실험실
            K2.Mt("D_epoxy", "paint", 1.2f, 38, 41, 44, 1.15f, 0, .25f); K2.Mt("D_bone", "paint", .8f, 224, 212, 184, .8f, 0, .5f); K2.Glass("D_gl", 208, 226, 226, .22f, .97f); K2.Glass("D_liqB", 38, 104, 176, .62f, .95f); K2.Glass("D_liqG", 74, 150, 96, .60f, .95f); K2.Glass("D_liqO", 206, 132, 40, .62f, .95f); K2.Glass("D_amber", 110, 58, 18, .80f, .93f);
            // 건축: 폼보드, 투사지
            K2.Mt("D_foam", "paint", .9f, 236, 236, 232, .5f, 0, .2f); K2.Mt("D_foamG", "paint", .9f, 148, 152, 150, .5f, 0, .2f); K2.Mt("D_vellum", null, 1, 236, 232, 214, .22f);
            // 간호: 시트, 커튼, 인형 살갗
            K2.Mt("D_sheet", "fleece", .55f, 224, 229, 232, .35f, 0, .55f); K2.Mt("D_blank", "jersey", .5f, 122, 168, 176, .5f, 0, 1); K2.Mt("D_curt", "jersey", .42f, 146, 186, 176, .5f, 0, .8f); K2.Mt("D_skin", "leather", .7f, 220, 178, 150, .95f, 0, .12f); K2.Mt("D_vinylB", "leather", .6f, 60, 98, 132, 1.15f, 0, .5f);
            // 만들기 공간: 빈백 천, 잔디색 고무
            K2.Mt("D_bagY", "fleece", .5f, 226, 172, 46, .4f, 0, .9f); K2.Mt("D_bagT", "fleece", .5f, 46, 132, 138, .4f, 0, .9f); K2.Mt("D_bagR", "fleece", .5f, 198, 74, 58, .4f, 0, .9f); K2.Mt("D_bagP", "fleece", .5f, 108, 88, 148, .4f, 0, .9f); K2.Mt("D_acr", null, 1, 226, 118, 34, .95f);
        }
        // ── 그림판 ── 이름 → u0 v0 u1 v1
        static Vector4 D_Px(float x, float y, float w, float h) => new((x + .6f) / 1024, 1 - (y + h - .6f) / 1024, (x + w - .6f) / 1024, 1 - (y + .6f) / 1024);
        static readonly Dictionary<string, Vector4> D_A = new()
        {
            ["news"] = D_Px(0, 0, 512, 192), ["mixer"] = D_Px(512, 0, 256, 128), ["switch"] = D_Px(768, 0, 256, 128), ["onair"] = D_Px(512, 128, 128, 48), ["check"] = D_Px(640, 128, 96, 64), ["clap"] = D_Px(736, 128, 80, 64), ["cue"] = D_Px(816, 128, 112, 80), ["goggle"] = D_Px(928, 128, 96, 64),
            ["plan"] = D_Px(0, 192, 256, 180), ["elev"] = D_Px(256, 192, 256, 180), ["sect"] = D_Px(0, 372, 256, 180), ["site"] = D_Px(256, 372, 256, 180), ["idea"] = D_Px(512, 208, 512, 224), ["exam"] = D_Px(512, 432, 512, 144), ["body1"] = D_Px(0, 552, 128, 232), ["body2"] = D_Px(128, 552, 128, 232), ["chart"] = D_Px(256, 552, 256, 150), ["rack"] = D_Px(512, 576, 128, 256),
            ["paper"] = D_Px(640, 576, 128, 180), ["omr"] = D_Px(768, 576, 80, 180), ["cuesheet"] = D_Px(848, 576, 112, 160), ["mat"] = D_Px(256, 702, 192, 128), ["notes"] = D_Px(0, 784, 256, 240), ["robot"] = D_Px(256, 830, 256, 194), ["label"] = D_Px(512, 832, 128, 96), ["eye"] = D_Px(640, 756, 96, 172), ["shower"] = D_Px(736, 756, 112, 80), ["nofood"] = D_Px(848, 736, 112, 100), ["hands"] = D_Px(736, 836, 160, 92), ["seats"] = D_Px(896, 836, 128, 92),
            ["plate"] = D_Px(512, 176, 128, 32), ["code"] = D_Px(512, 928, 256, 96), ["formula"] = D_Px(768, 928, 256, 96), ["todo"] = D_Px(960, 576, 64, 260), ["asset"] = D_Px(448, 702, 64, 44), ["retn"] = D_Px(448, 746, 64, 44)
        };
        // 그림 한 장. 보이는 쪽 = Cross(위, 오른쪽). 벽에 걸 때는 D_Wall, 눕힐 때는 D_Lay
        static void D_Im(string n, Vector3 c, Vector3 r, Vector3 up, float w, float h, string m = "D_pic") { var q = D_A[n]; k.Img(m, c, r, up, w, h, q.x, q.y, q.z, q.w); }
        static void D_Wall(string n, Vector3 p, float yaw, float w, float h, float roll = 0, string m = "D_pic") => At(p, yaw, () => D_Im(n, V(0, 0, -.003f), Vector3.right, Vector3.up, w, h, m), 0, roll);
        static void D_Lay(string n, Vector3 p, float yaw, float w, float h, string m = "D_pic") => At(p, yaw, () => D_Im(n, V(0, .0022f, 0), Vector3.right, Vector3.forward, w, h, m));
        static void D_Poster(string n, Vector3 p, float yaw, float w, float h, string frame = null) => At(p, yaw, () => { D_Im(n, V(0, 0, frame == null ? -.003f : -.014f), Vector3.right, Vector3.up, w, h); if (frame == null) return; foreach (int s in new[] { -1, 1 }) { k.RB(frame, -w / 2 - .02f, w / 2 + .02f, s * h / 2 - .012f, s * h / 2 + .012f, -.022f, 0, .003f); k.RB(frame, s * w / 2 - .012f, s * w / 2 + .012f, -h / 2, h / 2, -.022f, 0, .003f); } });
        // p 에 선 물건의 앞(-z)이 q 를 보게 하는 각도
        static float D_Yaw(Vector3 p, Vector3 q) => Mathf.Atan2(p.x - q.x, p.z - q.z) * Mathf.Rad2Deg;
        // 사방이 막힌 벽 조각(서 있는 판). 두 점 사이, 두께 t, 높이 y0~y1. 부딪힘 포함
        static void D_Panel(string m, Vector3 a, Vector3 b, float t, float y0, float y1, string on = "111111", bool col = true) { var d = b - a; float L = d.magnitude; k.At(V((a.x + b.x) / 2, 0, (a.z + b.z) / 2), Quaternion.LookRotation(Vector3.Cross(d / L, Vector3.up), Vector3.up), () => { k.Box(m, -L / 2, L / 2, y0, y1, -t / 2, t / 2, on); if (col) k.ColB(-L / 2, L / 2, y0, y1, -t / 2, t / 2); }); }
        // 바닥이나 벽을 따라 늘어진 전선
        static void D_Cable(float r, params Vector3[] p) => k.Tube("rubber", r, 5, 4, p);
        // 둥글게 감아 걸거나 바닥에 둔 전선 뭉치 (가운데, 누운 상태)
        static void D_Coil(Vector3 p, float yaw, string m = "rubber", float pitch = 0) => I("d_coil_" + m, p, yaw, () => { for (int j = 0; j < 4; j++) { var c = new List<Vector3>(); float q = .135f + (j % 2) * .016f, y = .010f + j * .013f; for (int i = 0; i < 14; i++) { float a = i / 14f * 6.2832f; c.Add(V(Mathf.Cos(a) * q * 1.08f + j * .004f, y + Mathf.Sin(a * 2 + j) * .004f, Mathf.Sin(a) * q)); } k.Sweep(m, K2.Circle(.0085f, 5), c, true, 80, null, true); } k.RBox("red", V(.142f, .03f, 0), V(.05f, .05f, .022f), .004f); k.Tube(m, .0085f, 5, 3, V(.12f, .02f, .06f), V(.20f, .012f, .12f), V(.26f, .010f, .10f)); }, pitch, 0, false);
        // 눌러 찌그러뜨린 좌표에서 그리기 (돌려 깎은 모양을 납작하게)
        static void D_Sq(Vector3 p, Quaternion q, Vector3 s, Action a) { var o = k.M; k.M = o * Matrix4x4.TRS(p, q, s); try { a(); } finally { k.M = o; } }
        // 옷걸이에 걸린 옷 한 벌 (고리 꼭대기가 원점, 앞 -z). I 안에서 쓴다
        static void D_Garment(string m, float L, bool sleeve = true)
        {
            k.Tube("steel", .003f, 4, 3, V(.012f, .03f, 0), V(0, .045f, 0), V(-.010f, .02f, 0), V(0, -.06f, 0)); D_Sq(Vector3.zero, Quaternion.identity, V(1, 1, .30f), () => k.LatheA(m, Vector3.zero, 12, 50, new[] { P(.20f, -.13f - L), P(.195f, -.11f - L * .55f), P(.188f, -.20f), P(.190f, -.14f), P(.14f, -.085f), P(.062f, -.058f), P(.050f, -.035f) }));
            if (sleeve) foreach (int s in new[] { -1, 1 }) D_Sq(V(s * .178f, -.125f, 0), Quaternion.Euler(0, 0, s * 7), V(1, 1, .62f), () => k.LatheA(m, Vector3.zero, 8, 50, new[] { P(.040f, -.56f), P(.050f, -.30f), P(.056f, -.05f), P(.030f, .012f), P(0, .018f) }));
        }
        // 작은 쓰레기통 대신 쓰는 종이 뭉치
        static void D_Crumple(Vector3 p) => I("d_crumple", p, Rf(0, 360), () => { k.RBox("paper1", V(0, .030f, 0), V(.065f, .055f, .060f), .020f, 2); k.RBox("paper1", V(.012f, .034f, -.008f), V(.05f, .05f, .058f), .018f, 2); }, 0, 0, false);
        // 높은 걸상 (실험실·작업대). 앞뒤 없음
        static void D_Stool(Vector3 p, float yaw, string seat = "lBlack", float h = .62f, float roll = 0) => I($"d_stool_{seat}_{F1(h)}", p, yaw, () => { k.Lathe(seat, V(0, h - .05f, 0), 14, P(0, 0), P(.155f, 0), P(.165f, .012f), P(.160f, .046f), P(.12f, .052f), P(0, .050f)); k.Cyl("dgrey", V(0, h - .075f, 0), .05f, .026f, 8); k.Cyl("chrome", V(0, h * .42f, 0), .018f, h * .58f - .07f, 8); k.Cyl("dgrey", V(0, h * .16f, 0), .028f, h * .30f, 8); for (int i = 0; i < 4; i++) { float a = (i * 90 + 45) * Mathf.Deg2Rad; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Tube("chrome", .012f, 6, 1, V(0, h * .42f, 0) + d * .02f, V(0, h * .20f, 0) + d * .17f, d * .215f + V(0, .012f, 0)); k.Cyl("rubber", d * .215f, .017f, .016f, 6); } var ring = new List<Vector3>(); for (int i = 0; i < 12; i++) { float a = i * 30 * Mathf.Deg2Rad; ring.Add(V(Mathf.Cos(a) * .168f, h * .205f, Mathf.Sin(a) * .168f)); } k.Sweep("chrome", K2.Circle(.007f, 5), ring, true, 80, null, true); k.Col(V(0, h / 2, 0), V(.34f, h, .34f)); }, 0, roll);
        // 이름표 붙은 이삿짐 상자
        static void D_Box(Vector3 p, float yaw, float w = .48f, float h = .34f, float d = .36f, bool label = true) { Carton(p, yaw, w, h, d); if (label) At(p, yaw, () => D_Im("label", V(w * .18f, h * .46f, -d / 2 - .0026f), Vector3.right, Vector3.up, .15f, .112f)); }
    }
}
