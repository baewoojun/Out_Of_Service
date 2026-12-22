using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// 그룹 E 공용: 재질, 매끈한 곡면, 책상 위 작은 것들. 약속은 공용 가구와 같다 (원점 = 바닥 뒤 가운데, 앞 = -z)
namespace HanulBuild
{
    public static partial class Uni
    {
        static void Mats_E()
        {
            K2.Pic("atlas_E", "atlas_E", .34f, 0, false, C(.88f, .88f, .88f)); K2.Pic("e_gloss", "atlas_E", .84f, 0, false, C(.86f, .86f, .86f));
            // 잎·흙·도자기
            K2.Mt("e_leaf", "leather", .16f, 44, 72, 38, 1.15f, 0, .5f); K2.Mt("e_leafL", "leather", .16f, 116, 112, 50, 1.0f, 0, .5f); K2.Mt("e_soil", "carpet", .3f, 54, 42, 32, .3f); K2.Mt("e_celad", null, 1, 122, 148, 130, .93f); K2.Mt("e_terra", "plaster", .6f, 148, 80, 54, .7f, 0, .4f); K2.Mt("e_bisque", "plaster", .5f, 92, 78, 66, .9f, 0, .5f);
            // 종이·나무·바닥
            K2.Mt("e_hanji", "textile", .35f, 228, 216, 186, .5f, 0, .5f); K2.Mt("e_mah", "oak", 1.5f, 104, 50, 30, 2.2f, 0, .5f); K2.Mt("e_mahD", "oak", 1.5f, 66, 32, 21, 2.3f, 0, .5f); K2.Mt("e_lac", null, 1, 24, 16, 14, .92f); K2.Mt("e_carW", "carpet", .9f, 104, 84, 62, .7f, 0, 1); K2.Mt("e_carN", "carpet", .9f, 38, 46, 66, .7f, 0, 1);
            // 벽
            K2.Mt("e_mint", "plaster", 2.4f, 190, 204, 186, .8f, 0, .5f); K2.Mt("e_apri", "plaster", 2.4f, 236, 208, 176, .8f, 0, .5f); K2.Mt("e_cool", "plaster", 2.4f, 214, 219, 222, .8f, 0, .5f); K2.Mt("e_gwall", "plaster", 2.4f, 240, 236, 224, .8f, 0, .3f); K2.Mt("e_tan", "plaster", 2.4f, 204, 188, 158, .8f, 0, .5f);
            // 천
            foreach (var (n, r, g, b) in new[] { ("e_must", 206, 156, 66), ("e_sage", 124, 144, 110), ("e_rose", 184, 106, 92), ("e_navy", 40, 50, 78), ("e_kh2", 134, 122, 90), ("e_beig", 196, 180, 152), ("e_choc", 78, 56, 44) }) K2.Mt(n, "jersey", .5f, r, g, b, .7f, 0, 1f);
            K2.Mt("e_fur", "fleece", .35f, 158, 108, 64, .4f, 0, 1f); K2.Mt("e_furW", "fleece", .35f, 226, 214, 196, .4f, 0, 1f); K2.Mt("e_sand", "carpet", .35f, 224, 202, 160, .3f, 0, .6f);
            K2.Mt("e_olive", "paint", 1.3f, 82, 88, 60, 1.0f); K2.Mt("e_oliD", "paint", 1.3f, 54, 60, 42, 1.0f); K2.Mt("e_safe", "paint", 1.1f, 66, 76, 74, 1.15f); K2.Mt("e_blk", "leather", .4f, 22, 22, 24, 1.3f, 0, .8f);
            K2.Glass("e_bag", 198, 206, 204, .36f, .78f); K2.Glass("e_acr", 214, 228, 230, .13f, .95f); K2.Mt("e_lampOn", null, 1, 250, 226, 180, .4f, 0, 1, C(1, .70f, .36f, 5)); K2.Mt("e_scrOn", null, 1, 20, 40, 60, .8f, 0, 1, C(.25f, .55f, .9f, .9f));
        }

        static int E_H(string s) { unchecked { uint h = (uint)K2.Hash(s); h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16; return (int)(h & 0x7fffffff); } }
        // ── 그림판 ──
        static Vector4 E_c(string n) => e_cell[n];
        static Vector2 E_uv(string n, float u, float v) { var q = e_cell[n]; return new Vector2(Mathf.Lerp(q.x, q.z, u), Mathf.Lerp(q.y, q.w, v)); }
        static void E_Img(string n, Vector3 c, Vector3 r, Vector3 up, float w, float h, string m = "atlas_E") { var q = e_cell[n]; k.Img(m, c, r, up, w, h, q.x, q.y, q.z, q.w); }
        // 칸의 일부만 (u0~u1, v0~v1)
        static void E_ImgS(string n, Vector3 c, Vector3 r, Vector3 up, float w, float h, float u0, float u1, float v0 = 0, float v1 = 1, string m = "atlas_E") { var a = E_uv(n, u0, v0); var b = E_uv(n, u1, v1); k.Img(m, c, r, up, w, h, a.x, a.y, b.x, b.y); }

        // ── 매끈한 곡면 ── f(u,v) 0~1. u 가 오른쪽, v 가 위로 보이는 쪽이 앞면. I(...) 안에서만 쓴다
        static MethodInfo e_q4, e_bf;
        static void E_Surf(string m, int nu, int nv, Func<float, float, Vector3> f, bool two = false, float su = 1, float sv = 1, Func<float, float, Vector2> uv = null)
        {
            var fl = BindingFlags.NonPublic | BindingFlags.Instance; e_q4 ??= typeof(K2).GetMethod("Q4", fl); e_bf ??= typeof(K2).GetMethod("B", fl); var buf = e_bf.Invoke(k, new object[] { m }); float q = K2.Uv[m]; uv ??= (a, b) => new Vector2(a * su, b * sv) * q;
            var p = new Vector3[nu + 1, nv + 1]; var n = new Vector3[nu + 1, nv + 1]; var t = new Vector2[nu + 1, nv + 1]; const float e = .004f;
            for (int i = 0; i <= nu; i++) for (int j = 0; j <= nv; j++)
                {
                    float a = i / (float)nu, b = j / (float)nv, c = Mathf.Clamp(b, .012f, .988f); p[i, j] = f(a, b); var du = f(Mathf.Min(1, a + e), c) - f(Mathf.Max(0, a - e), c); var dv = f(a, c + e) - f(a, c - e); var x = Vector3.Cross(dv, du); n[i, j] = x.sqrMagnitude < 1e-18f ? Vector3.up : x.normalized; t[i, j] = uv(a, b);
                }
            object z = Vector2.zero, ch = 0; void Face(int i0, int i1, int j, float s) => e_q4.Invoke(k, new[] { buf, p[i0, j], p[i0, j + 1], p[i1, j + 1], p[i1, j], n[i0, j] * s, n[i0, j + 1] * s, n[i1, j + 1] * s, n[i1, j] * s, t[i0, j], t[i0, j + 1], t[i1, j + 1], t[i1, j], ch, z, z, z, z });
            for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++) { Face(i, i + 1, j, 1); if (two) Face(i + 1, i, j, -1); }
        }
        // 둥근 덩어리(타원체)
        static void E_Ball(string m, Vector3 c, float rx, float ry, float rz, int nu = 10, int nv = 6) => E_Surf(m, nu, nv, (u, v) => { float a = u * 6.2832f, b = (v - .5f) * 3.1416f; return c + V(rx * Mathf.Cos(b) * Mathf.Cos(a), ry * Mathf.Sin(b), rz * Mathf.Cos(b) * Mathf.Sin(a)); }, false, 6.28f * rx, 3.14f * ry);
        // 베개·방석: 가운데 c, 네 귀가 조금 뾰족하다
        static void E_Pad(string m, Vector3 c, float w, float h, float d, int n = 7)
        {
            float H(float u, float v) { float a = 2 * u - 1, b = 2 * v - 1; return h / 2 * Mathf.Pow(Mathf.Max(0, (1 - a * a * a * a) * (1 - b * b * b * b)), .45f); } float I0(float v) { float b = 2 * v - 1; return 1 - .07f * (1 - b * b); }
            E_Surf(m, n, n, (u, v) => c + V((u - .5f) * w * I0(v), H(u, v), (v - .5f) * d * I0(u)), false, w, d); E_Surf(m, n, n, (u, v) => c + V((.5f - u) * w * I0(v), -H(1 - u, v), (v - .5f) * d * I0(u)), false, w, d);
        }
        // 걸친 천: 옆에서 본 길(z,y)을 따라 폭 w 로 늘어진다. wave = 주름 깊이
        static void E_Drape(string m, float w, Vector2[] path, float wave = .012f, int nu = 10, int sub = 3, float seed = 0)
        {
            var q = new List<Vector2>(); for (int i = 0; i + 1 < path.Length; i++) for (int s = 0; s < sub; s++) { Vector2 a = path[Mathf.Max(0, i - 1)], b = path[i], c = path[i + 1], d = path[Mathf.Min(path.Length - 1, i + 2)]; float t = s / (float)sub; q.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); } q.Add(path[^1]); int n = q.Count - 1; float L = 0; for (int i = 0; i < n; i++) L += (q[i + 1] - q[i]).magnitude;
            Vector3 F(float u, float v) { float g = v * n; int i = Mathf.Min((int)g, n - 1); var a = Vector2.Lerp(q[i], q[i + 1], g - i); var dr = (q[i + 1] - q[i]).normalized; float o = wave * (.5f + .5f * Mathf.Sin(u * 17 + seed + v * 2.1f) * Mathf.Cos(u * 7.3f + v * 5 + seed)); return V((u - .5f) * w * (1 + .02f * Mathf.Sin(v * 9 + seed)), a.y + dr.x * o, a.x - dr.y * o); }
            E_Surf(m, nu, n, F, true, w, L);
        }
        static void E_Taper(string m, Vector3 a, Vector3 b, float ra, float rb, int seg = 8) => k.At(a, Quaternion.FromToRotation(Vector3.up, b - a), () => { float L = (b - a).magnitude; k.Lathe(m, Vector3.zero, seg, P(0, 0), P(ra, 0), P(rb, L), P(0, L)); });
        // 잎 한 장: 밑동 p, 방향 yaw, 길이 L, 폭 w, 처음 기울기 a0(도, 0=곧게 위), 휘는 정도(도)
        static void E_Blade(string m, Vector3 p, float yaw, float L, float w, float a0, float bend, int seg = 5, bool oval = false) => At(p, yaw, () =>
        {
            float A = a0 * Mathf.Deg2Rad, Bn = bend * Mathf.Deg2Rad; if (Mathf.Abs(Bn) < .01f) Bn = .01f; float Wd(float t) => w * (oval ? Mathf.Pow(Mathf.Sin(Mathf.Clamp(t * .93f + .05f, 0, 1) * 3.1416f), .7f) : Mathf.Min(1, 3.2f * (1.02f - t)) * (.55f + .45f * Mathf.Min(1, t * 4)));
            E_Surf(m, oval ? 2 : 1, seg, (u, t) => V((u - .5f) * Wd(t), L / Bn * (Mathf.Sin(A + Bn * t) - Mathf.Sin(A)) + (oval ? Mathf.Abs(u - .5f) * Wd(t) * .28f : 0), L / Bn * (Mathf.Cos(A) - Mathf.Cos(A + Bn * t))), true, w, L);
        });

        // ── 책 ── 책등 그림에서 한 권씩 잘라 쓴다. 누운 책: 밑면 가운데 원점, 책등이 -z. 두께를 돌려준다
        static int E_BkN => e_bk.Length / 4;
        static float E_Book(int id, bool both = false)
        {
            int i = (id % E_BkN + E_BkN) % E_BkN * 4, r = e_bk[i], x0 = e_bk[i + 1], x1 = e_bk[i + 2], t = e_bk[i + 3]; float th = (x1 - x0) / 1024f, L = (254 - t) / 1010f, d = L * .70f; float U(float x) => x / 1024f; float W(float y) => 1 - (r * 256 + y) / 1024f;
            k.RawQuad("books", V(-L / 2, 0, -d / 2), V(-L / 2, th, -d / 2), V(L / 2, th, -d / 2), V(L / 2, 0, -d / 2), new(U(x0), W(t + 1)), new(U(x1), W(t + 1)), new(U(x1), W(254)), new(U(x0), W(254)));
            Vector2 a = new(U(x0 + 3), W(228)), b = new(U(x0 + 3), W(250)), c = new(U(x1 - 3), W(250)), e = new(U(x1 - 3), W(228)); k.RawQuad("books", V(-L / 2, th, -d / 2), V(-L / 2, th, d / 2), V(L / 2, th, d / 2), V(L / 2, th, -d / 2), a, b, c, e); if (both) k.RawQuad("books", V(-L / 2, 0, d / 2), V(-L / 2, 0, -d / 2), V(L / 2, 0, -d / 2), V(L / 2, 0, d / 2), a, b, c, e);
            k.Box("paper1", -L / 2 + .003f, L / 2 - .003f, .002f, th - .002f, -d / 2 + .004f, d / 2 - .003f, "110001"); return th;
        }
        // 책 더미 (I 안에서도 밖에서도)
        static void E_Pile(Vector3 p, float yaw, int n, int v = 0) => I($"e_pile_{n}_{v}", p, yaw, () => E_PileG(n, v), 0, 0, n > 14);
        static float E_PileG(int n, int v)
        {
            float y = 0; for (int i = 0; i < n; i++) { int h = E_H("p" + v + "_" + i); float yw = (h % 25 - 12) * (i % 5 == 4 ? 2f : .8f) + (h % 7 == 0 ? 180 : 0); float t = 0; At(V((h / 31 % 9 - 4) * .004f, y, (h / 97 % 9 - 4) * .004f), yw, () => t = E_Book(h / 13)); y += t; } if (n > 14) k.ColB(-.13f, .13f, 0, y, -.11f, .11f); return y;
        }
        // 바닥에 무리 지은 책 더미 (가운데, 약 1.0 x .5). hi = 높이 정도 0~2
        static void E_Heap(Vector3 p, float yaw, int v, int hi = 1) => I($"e_heap_{v}_{hi}", p, yaw, () =>
        {
            for (int i = 0; i < 5; i++) { int h = E_H("h" + v + "_" + i); float x = -.42f + i * .21f + h % 5 * .006f, z = (i % 2 == 0 ? -.10f : .09f) + h / 7 % 5 * .01f; int n = new[] { 5, 11, 20 }[hi] + h / 11 % (hi == 2 ? 13 : 8); At(V(x + (i % 2 == 0 ? -.02f : .02f), 0, z), (h / 3 % 5 - 2) * 9 + 90 * (h / 17 % 2), () => E_PileG(n, v * 10 + i)); }
            if (hi == 2) k.ColB(-.52f, .52f, 0, .9f, -.22f, .24f);
        }, 0, 0, hi > 0);
        // 세워 꽂은 책 몇 권(기울어짐): x 방향으로 늘어선다. p = 왼쪽 아래
        static void E_Lean(Vector3 p, int n, int v, float tilt = 14) => At(p, 0, () => { float x = 0; for (int i = 0; i < n; i++) { int h = E_H("l" + v + "_" + i) / 7, j = h % E_BkN * 4; float L = (254 - e_bk[j + 3]) / 1010f, th = (e_bk[j + 2] - e_bk[j + 1]) / 1024f, a = tilt * Mathf.Deg2Rad; At(V(x + L / 2 * Mathf.Sin(a), L / 2 * Mathf.Cos(a) + .001f, 0), 0, () => E_Book(h, true), 0, -90 - tilt); x += th / Mathf.Cos(a) + .001f; } });

        // ── 책장 ── kind: 0·1 빽빽 2 바인더·학술지 3 반쯤 빈 4 텅 빈 5 장식품 섞임
        static void E_Case(Vector3 p, float yaw, int kind, float w = .90f, float h = 2.06f, string m = "walnut", float d = .30f) => I($"e_case_{kind}_{F1(w)}_{F1(h)}_{m}", p, yaw, () =>
        {
            float t = .022f, a = -w / 2 + t, e = w / 2 - t; foreach (int s in new[] { -1, 1 }) B(m, s > 0 ? w / 2 - t : -w / 2, s > 0 ? w / 2 : -w / 2 + t, 0, h, -d, 0, .003f); k.Box(m, a, e, .05f, h - .02f, -.010f, -.008f, "000010"); int n = Mathf.RoundToInt((h - .1f) / .33f); float st = (h - .08f - t) / n; for (int i = 0; i <= n; i++) B(m, a, e, .08f + i * st - t, .08f + i * st, -d + .004f, 0, .003f); k.Box(m, a, e, 0, .06f, -d + .03f, -d + .04f, "000010");
            for (int i = 0; i < n; i++)
            {
                float y = .0805f + i * st, x0 = a + .004f, x1 = e - .004f, clear = st - t; int q = E_H("s" + kind + "_" + i); float r1 = q % 97 / 97f, r2 = q / 97 % 89 / 89f, r3 = q / 9000 % 83 / 83f; int ty = kind <= 1 ? 0 : kind == 2 ? (i % 3 == 1 ? 0 : 1) : kind == 3 ? new[] { 0, 2, 3, 2, 3, 0 }[(i + q % 2) % 6] : kind == 4 ? (i == 1 ? 4 : 5) : new[] { 0, 1, 6, 2, 6, 0 }[i % 6];
                void Row(float u, float v, float dz) { if (v - u > .06f) BookRow(u, v, y, -d + .035f + dz, (int)(r1 * 4 + u * 9 + 8) % 4, r2 + u * 1.7f); }
                switch (ty)
                {
                    case 0: { float c = Mathf.Lerp(x0, x1, .30f + r1 * .35f), g = Mathf.Lerp(c, x1, .55f + r2 * .3f); Row(x0, c, r2 * .02f); Row(c + .002f, g, r3 * .03f + .004f); if (r3 < .55f) { float z = g + .006f; E_Lean(V(z, y, -d / 2 + .02f), 2 + (int)(r1 * 2), q % 50, 9); } else Row(g + .002f, x1 - r1 * .05f, .012f); if (clear > .27f && (kind == 1 || r2 < .5f)) At(V(Mathf.Lerp(x0 + .14f, x1 - .16f, r1), y + .2455f, -d / 2 + .03f), r2 * 16 - 8, () => E_Book(q / 5)); break; }
                    case 1: { int nb = Mathf.FloorToInt((x1 - x0) / .484f); float bh = Mathf.Min(.30f, clear - .012f); for (int b = 0; b < nb; b++) { float u = x0 + b * .486f; E_Img("binders", V(u + .242f, y + bh / 2, -d + .03f), Vector3.right, Vector3.up, .484f, bh); k.Box("dgrey", u, u + .484f, y, y + bh, -d + .031f, -.02f, "110100"); } float z = x0 + nb * .486f; if (x1 - z > .12f) for (int b = 0; b < 3; b++) At(V(z + (x1 - z) / 2, y + b * .032f, -d / 2), b * 5 - 4, () => k.Box(new[] { "lgrey", "navy", "ivory" }[b], -Mathf.Min(.11f, (x1 - z) / 2 - .012f), Mathf.Min(.11f, (x1 - z) / 2 - .012f), 0, .03f, -.10f, .12f, "110111")); break; }
                    case 2: { float c = Mathf.Lerp(x0, x1, .25f + r1 * .3f); Row(x0, c, r2 * .02f); E_Lean(V(c + .005f, y, -d / 2 + .02f), 3, q % 40, 16); break; }
                    case 3: { At(V(Mathf.Lerp(x0 + .15f, x1 - .15f, r2), y, -d / 2 + .01f), 4, () => { float yy = 0; for (int b = 0; b < 2 + q % 4; b++) { float tt = 0; At(V(0, yy, 0), (b * 37 + q) % 20 - 10, () => tt = E_Book(q / 3 + b * 7)); yy += tt; } }); break; }
                    case 4: { At(V(x0 + .20f, y, -d / 2), 12, () => E_Book(q / 3)); k.Box("paper1", x1 - .30f, x1 - .10f, y, y + .002f, -d + .05f, -.04f, "110110"); break; }
                    case 6: E_Trinket(V(Mathf.Lerp(x0, x1, .20f), y, -d / 2), q % 5); E_Trinket(V(Mathf.Lerp(x0, x1, .55f), y, -d / 2 + .02f), (q + 2) % 5); if (r3 > .4f) E_Lean(V(x1 - .14f, y, -d / 2 + .02f), 3, q % 30, 8); break;
                }
            }
            k.Col(V(0, h / 2, -d / 2), V(w, h, d));
        });
        // 선반 장식 (높이 .27 안쪽): 0 작은 액자 1 꽃병 2 감사패 3 상자 시계 4 트로피
        static void E_Trinket(Vector3 p, int v) => At(p, v * 7 - 12, () =>
        {
            switch (v)
            {
                case 0: At(Vector3.zero, 0, () => { k.RBox("maple", V(0, .085f, 0), V(.21f, .17f, .012f), .003f); E_Img("trees", V(0, .085f, -.0066f), Vector3.right, Vector3.up, .18f, .13f); }, 12); k.Box("maple", -.01f, .01f, 0, .09f, .035f, .04f, "110011"); break;
                case 1: k.Lathe("e_celad", Vector3.zero, 12, P(0, 0), P(.035f, 0), P(.062f, .07f), P(.066f, .11f), P(.03f, .17f), P(.022f, .20f), P(.032f, .215f), P(.026f, .214f), P(.015f, .19f)); break;
                case 2: k.RBox("e_lac", V(0, .012f, 0), V(.15f, .024f, .07f), .003f); At(V(0, .022f, 0), 0, () => { k.RBox("gold", V(0, .075f, .004f), V(.15f, .15f, .008f), .003f); E_Img("award", V(0, .078f, -.0006f), Vector3.right, Vector3.up, .135f, .10f); }, 8); break;
                case 3: k.RBox("walnut", V(0, .07f, 0), V(.16f, .14f, .07f), .006f); k.Cyl2("paper1", V(0, .075f, -.035f), Vector3.back, .05f, .002f, 14); k.Box("dark", -.002f, .002f, .075f, .115f, -.0386f, -.0382f, "000010"); k.Box("dark", 0, .028f, .073f, .077f, -.0386f, -.0382f, "000010"); break;
                default: E_Trophy(0, .20f); break;
            }
        });
        // 트로피 (원점 바닥 가운데): 0 손잡이 잔 1 별 2 기둥 위 사람
        static void E_Trophy(int v, float h)
        {
            string g = v == 1 ? "steel" : "gold"; k.RBox("e_lac", V(0, h * .09f, 0), V(h * .40f, h * .18f, h * .40f), .003f); k.Box("goldD", -h * .12f, h * .12f, h * .05f, h * .13f, -h * .2015f, -h * .201f, "000010");
            if (v == 0) { k.Lathe(g, V(0, h * .18f, 0), 12, P(h * .10f, 0), P(h * .03f, h * .10f), P(h * .03f, h * .24f), P(h * .17f, h * .46f), P(h * .20f, h * .80f), P(h * .17f, h * .79f), P(h * .05f, h * .42f)); foreach (int s in new[] { -1, 1 }) k.Tube(g, h * .016f, 5, 2, V(s * h * .18f, h * .90f, 0), V(s * h * .30f, h * .86f, 0), V(s * h * .28f, h * .68f, 0), V(s * h * .15f, h * .62f, 0)); }
            else if (v == 1) { k.Lathe(g, V(0, h * .18f, 0), 8, P(h * .08f, 0), P(h * .03f, h * .08f), P(h * .04f, h * .42f)); for (int i = 0; i < 5; i++) k.At(V(0, h * .78f, 0), Quaternion.Euler(0, 0, i * 72), () => { k.Quad("gold", V(-h * .06f, h * .06f, -.004f), V(0, h * .20f, 0), V(h * .06f, h * .06f, -.004f), V(0, 0, -h * .03f)); k.Quad("gold", V(h * .06f, h * .06f, .004f), V(0, h * .20f, 0), V(-h * .06f, h * .06f, .004f), V(0, 0, h * .03f)); }); }
            else { k.Cyl("maroon", V(0, h * .18f, 0), h * .07f, h * .34f, 10); k.Cyl("gold", V(0, h * .52f, 0), h * .10f, h * .03f, 10); E_Taper("gold", V(0, h * .55f, 0), V(0, h * .80f, 0), h * .035f, h * .06f, 8); E_Ball("gold", V(0, h * .86f, 0), h * .045f, h * .05f, h * .045f, 8, 5); foreach (int s in new[] { -1, 1 }) E_Taper("gold", V(s * h * .05f, h * .78f, 0), V(s * h * .13f, h * .98f, 0), h * .02f, h * .012f, 5); }
        }

        // ── 책상 위 작은 것들 ── p = 놓이는 면
        static void E_Mug(Vector3 p, float yaw, string m = "porc") => I("e_mug_" + m, p, yaw, () => { k.Lathe(m, Vector3.zero, 10, P(0, .001f), P(.033f, .001f), P(.038f, .006f), P(.038f, .088f), P(.034f, .088f), P(.033f, .05f)); k.Cyl("e_choc", V(0, .052f, 0), .0335f, .001f, 10); k.Tube(m, .005f, 5, 2, V(.036f, .072f, 0), V(.060f, .066f, 0), V(.062f, .036f, 0), V(.037f, .022f, 0)); }, 0, 0, false);
        static void E_PenG(Vector3 p, int v = 0) => At(p, v * 50, () => { k.Lathe(new[] { "dgrey", "e_celad", "walnut" }[v % 3], Vector3.zero, 9, P(0, .001f), P(.038f, .001f), P(.040f, .098f), P(.036f, .098f), P(.034f, .01f)); string[] c = { "navy", "red", "dark", "yellow", "green", "dark" }; for (int i = 0; i < 6; i++) { float a = i * 1.05f + v; k.Bar(c[(i + v) % 6], V(Mathf.Cos(a) * .012f, .012f, Mathf.Sin(a) * .012f), V(Mathf.Cos(a) * .042f, .150f + i % 3 * .012f, Mathf.Sin(a) * .042f), .007f, .007f, .001f); } });
        static void E_TrayG(Vector3 p, float yaw, int tiers = 3, string m = "dgrey") => At(p, yaw, () => { for (int i = 0; i < tiers; i++) { float y = i * .075f; k.Box(m, -.125f, .125f, y, y + .004f, -.165f, .165f, "111111"); foreach (int s in new[] { -1, 1 }) k.Box(m, s * .123f - .002f, s * .123f + .002f, y, y + .035f, -.165f, .165f, "110111"); k.Box(m, -.125f, .125f, y, y + .035f, .161f, .165f, "000111"); float t = .006f + (i * 7 + tiers) % 3 * .009f; k.Box("paper1", -.105f, .105f, y + .004f, y + .004f + t, -.150f, .147f, "110110"); if (i < tiers - 1) foreach (int s in new[] { -1, 1 }) foreach (int q in new[] { -1, 1 }) k.Box(m, s * .118f - .004f, s * .118f + .004f, y + .03f, y + .078f, q * .15f - .004f, q * .15f + .004f, "110011"); } });
        static void E_TissueG(Vector3 p, float yaw, string m = "e_celad") => At(p, yaw, () => { k.RBox(m, V(0, .045f, 0), V(.23f, .09f, .12f), .006f); k.Box("dgrey", -.06f, .06f, .0902f, .0904f, -.015f, .015f, "000100"); E_Surf("paper1", 4, 3, (u, v) => V((u - .5f) * .09f * (1 - v * .3f) + .01f * Mathf.Sin(v * 5), .088f + v * .075f * (1 - .4f * Mathf.Abs(u - .5f)), Mathf.Sin(u * 7 + v * 3) * .014f + v * .02f), true); });
        static void E_CalG(Vector3 p, float yaw) => At(p, yaw, () => { At(V(0, 0, -.035f), 0, () => { k.Box("paper1", -.09f, .09f, 0, .135f, 0, .002f, "110111"); E_ImgS("cal", V(0, .07f, -.0006f), Vector3.right, Vector3.up, .165f, .118f, 0, 1, .02f, .60f); }, 15); At(V(0, 0, .035f), 180, () => k.Box("ivory", -.09f, .09f, 0, .135f, 0, .002f, "110011"), 15); for (int i = 0; i < 7; i++) k.Box("steel", -.078f + i * .025f, -.072f + i * .025f, .124f, .137f, -.006f, .006f, "110111"); });
        static void E_MemoG(Vector3 p, Vector3 r, Vector3 up, int i, float s = .076f) => E_ImgS("memo", p, r, up, s, s, (i % 4) * .25f + .004f, (i % 4) * .25f + .246f);
        static void E_GlassesG(Vector3 p, float yaw) => At(p, yaw, () => { foreach (int s in new[] { -1, 1 }) { var l = new List<Vector3>(); for (int i = 0; i <= 8; i++) l.Add(V(s * .033f + Mathf.Cos(i * .7854f) * .023f, .018f + Mathf.Sin(i * .7854f) * .016f, 0)); k.Sweep("dark", K2.Circle(.0016f, 4), l); k.Tube("dark", .0015f, 4, 1, V(s * .056f, .022f, 0), V(s * .058f, .020f, .11f), V(s * .055f, .004f, .135f)); } k.Tube("dark", .0015f, 4, 1, V(-.010f, .022f, 0), V(.010f, .022f, 0)); });
        // 탁상 스탠드
        static void E_Lamp(Vector3 p, float yaw, string m = "dark") => I("e_lamp_" + m, p, yaw, () => { k.Lathe(m, Vector3.zero, 14, P(0, 0), P(.085f, 0), P(.085f, .014f), P(.02f, .024f), P(0, .026f)); k.Tube("steel", .007f, 6, 1, V(0, .02f, 0), V(0, .28f, .07f)); k.Tube("steel", .007f, 6, 1, V(0, .28f, .07f), V(0, .44f, -.14f)); k.Cyl2(m, V(-.014f, .28f, .07f), Vector3.right, .014f, .028f, 8); k.At(V(0, .45f, -.16f), Quaternion.Euler(24, 0, 0), () => { k.Lathe(m, V(0, -.085f, 0), 12, P(.072f, 0), P(.030f, .085f), P(.020f, .115f), P(0, .118f)); k.Lathe("white", V(0, -.084f, 0), 12, P(.024f, .078f), P(.070f, 0)); E_Ball("lens", V(0, -.045f, 0), .024f, .028f, .024f, 8, 5); }); }, 0, 0, false);
        // 책상 모서리 꾸러미 (가로 .42 x 세로 .34 안, 부딪힘 없음)
        static void E_Set(Vector3 p, float yaw, int v) => I("e_set_" + v % 6, p, yaw, () =>
        {
            switch (v % 6)
            {
                case 0: E_TrayG(V(-.07f, 0, 0), 4, 3); E_PenG(V(.12f, 0, .08f), 0); E_CalG(V(.15f, 0, -.07f), -14); break;
                case 1: E_TissueG(V(-.06f, 0, .09f), 6); E_PenG(V(.12f, 0, .09f), 1); for (int i = 0; i < 3; i++) At(V(-.07f + i * .004f, i * .0025f + .0005f, -.10f), 8 - i * 9, () => k.Box(i == 2 ? "yellow" : "ivory", -.11f, .11f, 0, .002f, -.08f, .08f, "110111")); E_MemoG(V(.13f, .002f, -.06f), V(1, 0, .12f), V(-.12f, 0, 1), 0); break;
                case 2: E_TrayG(V(.06f, 0, .01f), -3, 2, "cream"); E_CalG(V(-.14f, 0, .07f), 12); k.RBox("dark", V(-.13f, .022f, -.08f), V(.045f, .044f, .13f), .01f); k.Cyl("e_acr", V(.0f, 0, -.22f), .03f, .02f, 8); break;
                case 3: { float y = 0; for (int i = 0; i < 4; i++) { float t = 0; At(V(-.06f, y, .02f), 90 + i * 11 % 17 - 8, () => t = E_Book(i * 23 + 4)); y += t; } E_PenG(V(.13f, 0, .10f), 2); E_GlassesG(V(.10f, .001f, -.08f), 24); break; }
                case 4: E_TissueG(V(.07f, 0, .08f), -8, "maroon"); E_PenG(V(-.12f, 0, .08f), 0); k.Box("paper1", -.15f, .06f, 0, .018f, -.18f, .02f, "110110"); At(V(-.03f, .0185f, -.10f), 12, () => k.Box("khaki", -.11f, .11f, 0, .003f, -.12f, .10f, "110110")); break;
                default: E_CalG(V(-.10f, 0, .08f), 10); E_PenG(V(.08f, 0, .10f), 1); k.RBox("cream", V(.07f, .03f, -.06f), V(.14f, .06f, .09f), .008f); E_MemoG(V(-.10f, .0015f, -.08f), Vector3.right, Vector3.forward, 2); E_MemoG(V(-.09f, .003f, -.095f), V(1, 0, .3f), V(-.3f, 0, 1), 1); break;
            }
        }, 0, 0, false);
        // 서류 한 묶음 (낱장이 조금 어긋난다)
        static void E_Stack(Vector3 p, float yaw, int v = 0) => I("e_stack_" + v % 3, p, yaw, () => { float y = 0; for (int i = 0; i < 5; i++) { float t = .006f + (i * 5 + v) % 4 * .006f; At(V((i * 3 % 5 - 2) * .004f, y, (i * 2 % 5 - 2) * .005f), (i * 7 + v * 3) % 11 - 5, () => { k.Box(i == 3 && v % 3 == 1 ? "khaki" : i == 2 && v % 3 == 2 ? "navy" : "paper1", -.105f, .105f, 0, t - .0006f, -.148f, .148f, "110111"); }); y += t; } At(V(0, y + .0005f, 0), 3, () => k.Img("papers", Vector3.zero, Vector3.right, Vector3.forward, .20f, .285f, 0, v % 2 * .5f, .5f, v % 2 * .5f + .5f)); }, 0, 0, false);
        static void E_Kettle(Vector3 p, float yaw, string m = "steel") => I("e_kettle_" + m, p, yaw, () => { k.Lathe("dark", Vector3.zero, 14, P(0, 0), P(.085f, 0), P(.085f, .02f), P(.07f, .026f)); k.Lathe(m, V(0, .022f, 0), 16, P(.074f, 0), P(.078f, .02f), P(.072f, .12f), P(.058f, .18f), P(.05f, .19f), P(.018f, .20f), P(0, .20f)); k.Cyl("dark", V(0, .222f, 0), .014f, .02f, 8); E_Taper(m, V(-.065f, .13f, 0), V(-.115f, .18f, 0), .020f, .010f, 7); k.Tube("dark", .010f, 6, 2, V(.055f, .20f, 0), V(.115f, .20f, 0), V(.125f, .13f, 0), V(.078f, .06f, 0)); }, 0, 0, false);
        static void E_Noodle(Vector3 p, float yaw, bool open = true) => I("e_noodle_" + open, p, yaw, () => { int n = 10; for (int i = 0; i < n; i++) { float a = i * 6.2832f / n, b = (i + 1) * 6.2832f / n; var q0 = E_uv("ramen", i / (float)n, 0); var q1 = E_uv("ramen", (i + 1) / (float)n, 1); Vector3 R(float t, float r, float y) => V(Mathf.Sin(t) * -r, y, -Mathf.Cos(t) * r); k.RawQuad("atlas_E", R(-a, .036f, .012f), R(-a, .046f, .088f), R(-b, .046f, .088f), R(-b, .036f, .012f), new(q0.x, q0.y), new(q0.x, q1.y), new(q1.x, q1.y), new(q1.x, q0.y)); } k.Lathe("porc", Vector3.zero, n, P(0, .001f), P(.035f, .001f), P(.036f, .012f)); k.Lathe("porc", V(0, .086f, 0), n, P(.046f, 0), P(.049f, .004f), P(.044f, .006f), P(.038f, -.05f), P(0, -.05f)); k.Cyl("orange", V(0, .038f, 0), .039f, .001f, 9); if (open) { E_Surf("ivory", 3, 3, (u, v) => V((u - .5f) * .08f * (1 - .3f * v), .092f + v * v * .05f, .045f + v * .05f - v * v * .02f), true); foreach (int s in new[] { -1, 1 }) k.Bar("ply", V(-.09f, .094f, s * .006f), V(.12f, .096f, s * .012f), .005f, .005f, .001f); } }, 0, 0, false);
        static void E_Slippers(Vector3 p, float yaw, string m = "navy") => I("e_slip_" + m, p, yaw, () => { foreach (int s in new[] { -1, 1 }) At(V(s * .065f, 0, s * .02f), s * 7, () => { k.RBox("dark", V(0, .009f, 0), V(.095f, .018f, .26f), .006f); E_Surf(m, 6, 4, (u, v) => { float a = (1 - u) * 3.1416f; return V(Mathf.Cos(a) * .047f, .016f + Mathf.Sin(a) * (.028f + v * .022f), -.125f + v * .115f); }, true); }); }, 0, 0, false);
        static void E_Umb(Vector3 p, float yaw, string m = "e_navy", float lean = 12) => I("e_umb_" + m + F1(lean / 100), p, yaw, () => { k.Tube("steel", .004f, 5, 1, V(0, 0, 0), V(0, .10f, 0)); k.Lathe(m, V(0, .06f, 0), 8, P(.006f, 0), P(.026f, .10f), P(.034f, .38f), P(.022f, .58f), P(.008f, .62f)); k.Tube("walnut", .010f, 6, 3, V(0, .66f, 0), V(0, .80f, 0), V(.02f, .86f, 0), V(.055f, .85f, 0), V(.06f, .80f, 0)); }, lean, 0, false);
        // 벽걸이 액자. 벽면 가운데 p. cell = 그림 칸(null 이면 빈 종이)
        static void E_Frame(Vector3 p, float yaw, string cell, float w, float h, string fm = "walnut", float mt = .045f, float roll = 0) => I($"e_frame_{cell}_{F1(w)}_{F1(h)}_{fm}_{F1(mt)}", p, yaw, () =>
        {
            float W = w / 2 + mt, H = h / 2 + mt, t = .022f, d = .026f; B(fm, -W - t, W + t, H, H + t, -d, 0); B(fm, -W - t, W + t, -H - t, -H, -d, 0); B(fm, -W - t, -W, -H, H, -d, 0); B(fm, W, W + t, -H, H, -d, 0); k.Box("paper1", -W, W, -H, H, -.009f, -.0085f, "000010"); if (cell != null) E_Img(cell, V(0, 0, -.0105f), Vector3.right, Vector3.up, w, h); k.Box("e_acr", -W, W, -H, H, -.0182f, -.018f, "000010");
        }, 0, roll, false);
        // 벽 달력 (못에 걸림)
        static void E_Cal(Vector3 p, float yaw, float w = .34f, float roll = 0) => I("e_calw_" + F1(w), p, yaw, () => { float h = w * 1.375f; k.Box("paper1", -w / 2, w / 2, -h / 2, h / 2, -.006f, 0, "111111"); E_Img("cal", V(0, 0, -.0066f), Vector3.right, Vector3.up, w, h); k.Box("dgrey", -w / 2, w / 2, h / 2 - .012f, h / 2 + .006f, -.009f, 0, "111111"); k.Cyl2("steel", V(0, h / 2 + .012f, 0), Vector3.back, .004f, .014f, 6); }, 0, roll, false);
        // 그림·가구를 떼어낸 자리 (덜 바랜 벽 + 못)
        static void E_Ghost(Vector3 p, float yaw, float w, float h, string m = "e_gwall", bool nail = true) => At(p, yaw, () => { k.Box(m, -w / 2, w / 2, -h / 2, h / 2, -.0015f, 0, "000010"); foreach (int s in new[] { -1, 1 }) { k.Box("conc", s * w / 2 - .003f, s * w / 2 + .003f, -h / 2, h / 2, -.002f, 0, "000010"); } k.Box("conc", -w / 2, w / 2, h / 2 - .003f, h / 2 + .004f, -.002f, 0, "000010"); if (nail) k.Cyl2("steel", V(0, h / 2 - .04f, 0), V(0, .3f, -1), .003f, .022f, 5); });
        // 화이트보드에 그림(일정표·도식)을 채운 것. 벽면 가운데
        static void E_WBoard(Vector3 p, float yaw, string cell, float w, float h) => I($"e_wb_{cell}_{F1(w)}", p, yaw, () => { E_Img(cell, V(0, 0, -.016f), Vector3.right, Vector3.up, w, h, "e_gloss"); foreach (int s in new[] { -1, 1 }) { B("steel", s * w / 2 - .012f, s * w / 2 + .012f, -h / 2 - .012f, h / 2 + .012f, -.024f, 0); B("steel", -w / 2, w / 2, s * h / 2 - .012f, s * h / 2 + .012f, -.024f, 0); } B("steel", -w / 3, w / 3, -h / 2 - .03f, -h / 2 - .018f, -.075f, 0, .003f); string[] c = { "dark", "red", "blue", "green" }; for (int i = 0; i < 4; i++) k.Cyl2(c[i], V(-w * .22f + i * .15f, -h / 2 - .010f, -.045f), V(1, 0, .1f * (i - 1)), .008f, .125f, 6); k.RBox("navy", V(w * .22f, -h / 2 - .002f, -.045f), V(.12f, .032f, .045f), .006f); }, 0, 0, false);
        static void E_News(Vector3 p, float yaw) => I("e_news", p, yaw, () => { k.Box("paper1", -.20f, .20f, 0, .010f, -.135f, .135f, "110011"); E_ImgS("news", V(0, .0103f, 0), Vector3.right, Vector3.forward, .40f, .27f, 0, 1, .48f, 1); }, 0, 0, false);
        // 손으로 쓴 상자 딱지 대신 색 테이프를 두른 이삿짐 상자 더미 (가운데). v = 쌓는 모양
        static void E_Boxes(Vector3 p, float yaw, int v = 0) => At(p, yaw, () => { switch (v % 5) { case 0: Carton(V(-.25f, 0, 0), 3); Carton(V(.26f, 0, .02f), -2); Carton(V(.0f, .34f, 0), 5); break; case 1: Carton(Vector3.zero, 2, .5f, .36f, .4f); Carton(V(.01f, .36f, 0), -5, .48f); Carton(V(-.01f, .70f, .01f), 7, .36f, .28f, .30f); break; case 2: Carton(V(-.22f, 0, .03f), -4, .36f, .28f, .30f); Carton(V(.20f, 0, 0), 5, .48f, .34f, .36f, true); break; case 3: for (int i = 0; i < 4; i++) Carton(V((i % 2) * .02f, i * .34f, 0), i * 5 % 9 - 4); break; default: Carton(V(-.26f, 0, 0), 2, .5f, .36f, .4f); Carton(V(.27f, 0, .02f), -3, .5f, .36f, .4f); Carton(V(-.25f, .36f, 0), -4); Carton(V(.27f, .36f, 0), 6, .36f, .28f, .30f); break; } });
        // 묶은 쓰레기 봉투. 0 검정 1 속이 비치는 종이 봉투
        static void E_Trash(Vector3 p, float yaw, int v = 0) => I("e_trash_" + v, p, yaw, () =>
        {
            float Rr(float u, float w) { float a = u * 6.2832f; float b = w < .80f ? Mathf.Pow(Mathf.Sin(Mathf.Clamp01(w / .80f * .86f + .10f) * 3.1416f), .55f) : .18f + (w - .80f) * .9f; return (.24f + .028f * Mathf.Sin(a * 5 + w * 6 + v) + .018f * Mathf.Sin(a * 9 - w * 11)) * b; } float Yy(float w) => w < .80f ? w / .80f * .46f : .46f + (w - .80f) * .55f; if (v == 1) for (int i = 0; i < 26; i++) { float a = i * 2.4f, r = .15f * Mathf.Sqrt(i % 9 / 9f); At(V(Mathf.Cos(a) * r, .06f + i * .0125f, Mathf.Sin(a) * r), i * 47, () => k.RBox("paper1", Vector3.zero, V(.11f, .07f, .09f), .02f), i * 31, i * 17); }
            E_Surf(v == 1 ? "e_bag" : "e_blk", 14, 9, (u, w) => V(Rr(u, w) * Mathf.Cos(u * 6.2832f), .004f + Yy(w), Rr(u, w) * Mathf.Sin(u * 6.2832f)), false, 1.5f, .6f); k.Col(V(0, .23f, 0), V(.42f, .46f, .42f));
        });
    }
}
