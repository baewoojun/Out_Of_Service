using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 1층 로비와 중2층. 좌표는 세계 x,z, 높이는 1층 바닥 기준. 바깥은 없다: 유리벽 뒤는 뿌연 밤빛 판이고 정문 안쪽은 어두운 방풍실이다
namespace HanulBuild
{
    public static partial class Uni
    {
        const float LbX = 13.4f, LbH = 8.7f, LbMZ = 11.5f, LbMS = 4.72f, LbMY = 5.2f, LbZ = 17.4f, LbCW = 4.5f, LbHC = 3.75f, LbBay = LbX * 2 / 6, LbCX = 5.4f, LbGate = -LbBay / 2, LbBX = -10.9f;
        static void Mats_lobby() { Pic("gate", .3f); Pic("nogoE", .5f); }

        public static Transform BuildLobby(Transform floor)
        {
            Packs.Cur = "F01"; cur = null; var root = Node("L 로비", floor, floor ? Vector3.zero : Vector3.up * FY[1], 0); int sd = K2.Hash("lobby"); Part("Shell", root, sd, true, 1, LobbyShell); Part("Inside", root, sd + 1, false, 1, LobbyDress); return root;
        }
        // 돌판 벽. face = 0 남향(-z) 1 서향(-x) 2 북향(+z) 3 동향(+x). a..b 는 x 또는 z 범위
        static void Stone(int face, float at, float a, float b, float y0, float y1, float su = 1.2f, float sw = .6f, string m = null, bool brick = true)
        {
            if (b - a < .02f || y1 - y0 < .02f) return; Vector3 o, u; switch (face) { case 0: o = V(a, y0, at); u = Vector3.right; break; case 2: o = V(b, y0, at); u = Vector3.left; break; case 3: o = V(at, y0, a); u = Vector3.forward; break; default: o = V(at, y0, b); u = Vector3.back; break; }
            int n = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / sw)); k.Slabs((x, y, c) => m ?? (Ch(.5f) ? "wall" : "wallB"), o, u, Vector3.up, b - a, y1 - y0, su, (y1 - y0) / n, .006f, .16f, brick, "grout", .004f);
        }
        static string LobbyTile(float x, float z)
        {
            x = Mathf.Abs(x); float zc = Mathf.Abs(z - 5.75f), f = Mathf.Max(x - 7.5f, Mathf.Max(zc - 3.6f, (x + zc - 9.3f) * .7071f)); if (f >= 0 && f < .9f) return "band"; if (f > .9f && zc < .46f && x > 8.4f) return "band"; if (f > .9f && z > 9 && x > 2.68f && x < 3.6f) return "band"; if (z > 10.9f && z < 11.8f && x > 3.6f && f > .9f) return "band"; return Ch(.5f) ? "floor" : "floorB";
        }
        // 벽 구멍(홀로 이어지는 곳)의 옆면과 윗면
        static void Reveal(int s, float z0, float z1, float y0, float h) { float a = s * LbX, b = s * 13.5f; var n = V(s, 0, 0); k.Flat(() => { QN("wall", V(a, y0, z0), n, Vector3.up, TK, h); QN("wall", V(a, y0, z1), n, Vector3.up, TK, h); }); if (s > 0) { k.Quad("wall", V(a, y0, z1), V(a, y0 + h, z1), V(b, y0 + h, z1), V(b, y0, z1)); k.Quad("wall", V(b, y0, z0), V(b, y0 + h, z0), V(a, y0 + h, z0), V(a, y0, z0)); k.Quad("wall", V(a, y0 + h, z1), V(a, y0 + h, z0), V(b, y0 + h, z0), V(b, y0 + h, z1)); } else { k.Quad("wall", V(b, y0, z1), V(b, y0 + h, z1), V(a, y0 + h, z1), V(a, y0, z1)); k.Quad("wall", V(a, y0, z0), V(a, y0 + h, z0), V(b, y0 + h, z0), V(b, y0, z0)); k.Quad("wall", V(b, y0 + h, z1), V(b, y0 + h, z0), V(a, y0 + h, z0), V(a, y0 + h, z1)); } float l = Mathf.Min(a, b), r = Mathf.Max(a, b); k.Quad("darkst", V(l, y0, z0), V(l, y0, z1), V(r, y0, z1), V(r, y0, z0)); }

        // ── 유리벽 ──
        static void GoldBox(float x0, float x1, float y0, float y1, float z0, float z1, float r = .006f) => k.RB("gold", x0, x1, y0, y1, z0, z1, r);
        static void CurtainWall()
        {
            float w = LbBay, H = LbH; for (int i = 0; i <= 6; i++) I("cw_post", V(-LbX + i * w, 0, 0), 0, () => { foreach (int s in new[] { -1, 1 }) GoldBox(s * .085f - .055f, s * .085f + .055f, 0, H, -.15f, .13f); GoldBox(-.04f, .04f, 0, H, -.10f, .07f); }, 0, 0, false);
            for (int b = 0; b < 6; b++)
            {
                float c = -LbX + (b + .5f) * w, h = w / 2; bool gate = Mathf.Abs(c - LbGate) < .1f, vest = b is 2 or 3;
                I("cw_up", V(c, 0, 0), 0, () =>
                {
                    for (int j = 1; j < 3; j++) GoldBox(-h + w * j / 3 - .032f, -h + w * j / 3 + .032f, 2.5f, H, -.09f, .08f); foreach (var y in new[] { 3.55f, 4.65f, 5.75f, 6.75f }) GoldBox(-h + .13f, h - .13f, y - .035f, y + .035f, -.08f, .065f); GoldBox(-h + .13f, h - .13f, H - .13f, H, -.1f, .09f); GoldBox(-h + .13f, h - .13f, 2.46f, 2.92f, -.13f, .12f); GoldBox(-h + .13f, h - .13f, 2.50f, 2.53f, .12f, .128f); GoldBox(-h + .13f, h - .13f, 2.85f, 2.88f, .12f, .128f);
                    float R = 1.42f, y0 = 6.8f; var arc = new List<Vector3>(); for (int i = 0; i <= 18; i++) { float t = Mathf.PI * (1 - i / 18f); arc.Add(V(Mathf.Cos(t) * R, y0 + Mathf.Sin(t) * 1.05f, 0)); } k.Sweep("gold", K2.Rect2(.13f, .07f, .006f, 1), arc, true, 35, Vector3.forward); GoldBox(-.03f, .03f, y0 + 1.05f, H, -.06f, .05f); foreach (int s in new[] { -1, 1 }) { k.Bar("gold", V(s * 1.0f, y0 + .74f, 0), V(s * 1.95f, H - .1f, 0), .06f, .11f); k.Bar("gold", V(s * 1.36f, y0 + .33f, 0), V(s * 2.06f, y0 + .62f, 0), .06f, .11f); }
                }, 0, 0, false);
                k.Box("glass", c - h, c + h, gate ? 2.5f : .05f, H, -.012f, -.004f, "000010"); float u = Rf(0, .3f); k.Img("night", V(c, vest ? (H + 3.0f) / 2 : H / 2, -.34f), Vector3.left, Vector3.up, w, vest ? H - 3.0f : H, u, vest ? .42f : .12f, u + .66f, .98f); LitArea(V(c, 5.8f, .16f), Vector3.forward, Vector3.up, w - .5f, 5.2f, C(.50f, .66f, 1f), 1.0f, 18);
                if (!vest) LitArea(V(c, 1.35f, .16f), Vector3.forward, Vector3.up, w - .5f, 2.1f, C(.50f, .66f, 1f), 1.0f, 12);
                if (gate) continue;
                I(b is 1 or 3 or 4 ? "cw_low_door" : "cw_low", V(c, 0, 0), 0, () =>
                {
                    for (int j = 1; j < 3; j++) GoldBox(-h + w * j / 3 - .032f, -h + w * j / 3 + .032f, 0, 2.5f, -.09f, .08f); GoldBox(-h + .13f, h - .13f, 0, .10f, -.06f, .06f); k.Box("navy", -h + .14f, h - .14f, 1.08f, 1.17f, -.003f, -.002f, "000011"); for (int i = 0; i < 9; i++) k.Cyl2("white", V(-h + .42f + i * .45f, 1.125f, -.0015f), Vector3.forward, .018f, .0012f, 10);
                    if (b is 1 or 3 or 4) foreach (int s in new[] { -1, 1 }) { float d = s * .06f; GoldBox(d - .03f, d + .03f, .1f, 2.46f, .02f, .07f); k.Tube("gold", .014f, 8, 1, V(d + s * .10f, .85f, .13f), V(d + s * .10f, 1.75f, .13f)); foreach (var y in new[] { .95f, 1.65f }) k.Tube("gold", .009f, 6, 1, V(d + s * .10f, y, .13f), V(d + s * .10f, y, .0f)); }
                    k.ColB(-h, h, 0, 3, -.15f, .13f);
                }); if (b == 3) { k.Tube("iron", .012f, 6, 6, V(c - .16f, 1.30f, .15f), V(c - .10f, 1.14f, .19f), V(c + .02f, 1.08f, .20f), V(c + .13f, 1.16f, .18f), V(c + .16f, 1.32f, .15f), V(c, 1.38f, .17f), V(c - .16f, 1.30f, .15f)); k.RBox("goldD", V(c + .02f, 1.02f, .20f), V(.06f, .075f, .03f), .006f); }
            }
            k.ColB(-LbX, LbGate - LbBay / 2 + .13f, 0, LbH, -.35f, -.12f); k.ColB(LbGate + LbBay / 2 - .13f, LbX, 0, LbH, -.35f, -.12f); k.ColB(-LbX, LbX, 2.5f, LbH, -.35f, .0f);
            // 방풍실
            foreach (int s in new[] { -1, 1 }) Stone(s < 0 ? 3 : 1, s * 4.55f, -3.1f, -.15f, 0, 2.95f); k.Quad("ceilp", V(-4.55f, 2.95f, -.1f), V(-4.55f, 2.95f, -3.1f), V(4.55f, 2.95f, -3.1f), V(4.55f, 2.95f, -.1f)); k.Box("plaster", -4.7f, 4.7f, 2.96f, 3.0f, -3.3f, -.15f); k.Box("plaster", -4.7f, -4.6f, 0, 3.0f, -3.3f, -.15f); k.Box("plaster", 4.6f, 4.7f, 0, 3.0f, -3.3f, -.15f); k.Flat(() => k.Quad("darkst", V(-4.55f, 0, -3.1f), V(-4.55f, 0, 0), V(4.55f, 0, 0), V(4.55f, 0, -3.1f))); k.RB("mat", -4.1f, 4.1f, .001f, .016f, -2.7f, -.5f, .004f); k.ColB(-4.6f, 4.6f, -.2f, 0, -3.3f, 0); k.ColB(-4.6f, 4.6f, 0, 3, -3.4f, -3.1f); foreach (int s in new[] { -1, 1 }) k.ColB(s * 4.65f - .1f, s * 4.65f + .1f, 0, 3, -3.3f, -.1f); k.Img("nightD", V(0, 1.45f, -3.2f), Vector3.left, Vector3.up, 9.2f, 2.9f, .05f, .1f, .95f, .9f);
            for (int i = 0; i < 4; i++) { float c = -3.4f + i * 2.27f; foreach (int s in new[] { -1, 1 }) { k.RB("steel", c + s * 1.08f - .045f, c + s * 1.08f + .045f, 0, 2.9f, -3.14f, -3.06f, .006f); k.RB("steel", c + s * .05f - .035f, c + s * .05f + .035f, .05f, 2.3f, -3.13f, -3.07f, .006f); } k.RB("steel", c - 1.08f, c + 1.08f, 2.3f, 2.42f, -3.14f, -3.06f, .006f); k.RB("steel", c - 1.08f, c + 1.08f, 0, .12f, -3.13f, -3.07f, .006f); } LitArea(V(0, 1.3f, -2.95f), Vector3.forward, Vector3.up, 8, 2.1f, C(.50f, .66f, 1f), .35f, 8);
            foreach (int s in new[] { -1, 1 }) Exit(V(s * LbBay / 2, 2.69f, .20f), 180, false, 1.1f); k.RB("mat", -4.2f, 4.2f, .001f, .014f, .5f, 2.3f, .004f);
        }
        static void TagGate(GameObject g) => marks.Add(new Mark { type = "gate", go = g, root = curRoot });

        // ── 중2층 앞 난간: 가운데 m, 길이 L. 지역 -z 가 트인 쪽 ──
        static void Fascia(Vector3 m, float yaw, float L) => At(m, yaw, () =>
        {
            float h = L / 2; k.Slabs((x, y, c) => "column", V(-h, LbMS + .16f, -.06f), Vector3.right, Vector3.up, L, LbMY + .86f - LbMS - .16f, 1.3f, .6f, .006f, .12f); k.Slabs((x, y, c) => "pink", V(-h, LbMS, -.06f), Vector3.right, Vector3.up, L, .16f, 1.3f, .16f, .006f, .1f); k.Box("ceilp", -h, h, LbMS, LbMY + .86f, -.05f, .12f, "110001"); k.Box("ceilp", -h, h, LbMS - .0005f, LbMS, -.06f, .12f, "001000"); k.RB("gold", -h, h, LbMY + .86f, LbMY + .94f, -.10f, .15f, .01f); k.RB("gold", -h, h, LbMS - .03f, LbMS + .02f, -.09f, -.03f, .008f);
            k.Box("glassD", -h, h, LbMY + .94f, LbMY + 1.42f, 0, .012f, "000011"); int n = Mathf.Max(2, Mathf.RoundToInt(L / 1.45f)); for (int i = 0; i <= n; i++) k.RBox("gold", V(Mathf.Lerp(-h + .02f, h - .02f, i / (float)n), LbMY + 1.18f, .006f), V(.035f, .5f, .05f), .004f); k.Tube("gold", .032f, 10, 1, V(-h, LbMY + 1.45f, .006f), V(h, LbMY + 1.45f, .006f)); k.ColB(-h, h, LbMS, LbMY + 2.2f, -.07f, .13f);
        });
        static void StoneColumn(Vector3 p, float h) { k.Lathe("column", p, 36, P(1.10f, 0), P(1.12f, .02f), P(1.12f, .16f), P(1.09f, .20f), P(1.02f, .22f), P(1.02f, .24f), P(1.05f, .28f), P(1.04f, .33f), P(.95f, .38f), P(.87f, .42f)); k.SlabColumn("column", p, .85f, .42f, h - .28f, 5, 1.22f, 8); k.Lathe("white", p + V(0, h - .28f, 0), 36, P(.853f, 0), P(.87f, .03f), P(.93f, .10f), P(1.08f, .19f), P(1.22f, .23f), P(1.24f, .25f), P(1.24f, .28f)); k.ColB(p.x - .8f, p.x + .8f, p.y, p.y + h, p.z - .8f, p.z + .8f); k.ColB(p.x - .95f, p.x + .95f, p.y, p.y + .4f, p.z - .95f, p.z + .95f); }

        static void LobbyShell()
        {
            float X = LbX, H = LbH, MZ = LbMZ, MS = LbMS, MY = LbMY, Z = LbZ; CurtainWall();
            k.Slabs((x, y, c) => LobbyTile(c.x - X, c.y), V(-X, 0, 0), Vector3.right, Vector3.forward, X * 2, Z, X * 2 / 29, Z / 19, .003f, .14f, false, "grout", .0012f); k.ColB(-13.5f, 13.5f, -.2f, 0, -.1f, 17.5f); k.Quad("darkst", V(-LbCW, 0, Z), V(-LbCW, 0, Z + TK), V(LbCW, 0, Z + TK), V(LbCW, 0, Z));
            // 옆벽: 1층 통로(8.7~11.3, 높이 2.6)와 2층 통로(8.85~11.15, 5.2~7.5)
            foreach (int s in new[] { -1, 1 })
            {
                int f = s < 0 ? 3 : 1; float x = s * X; void Base(float a, float b) => Stone(f, x, a, b, 0, .18f, 1.2f, .18f, "darkst"); void Cols(float a, float b, float y0, float y1) => k.ColB(s > 0 ? x : x - .18f, s > 0 ? x + .18f : x, y0, y1, a, b);
                Stone(f, x, 0, 8.7f, .18f, 4.9f); Base(0, 8.7f); Stone(f, x, 8.7f, 11.3f, 2.6f, 4.9f, 1.2f, .58f); Cols(0, 8.7f, 0, 5.2f); Cols(8.7f, 11.3f, 2.6f, 5.2f); Cols(11.3f, 17.5f, 0, 5.2f);
                if (s < 0) { Stone(f, x, 11.3f, Z, .18f, 4.9f); Base(11.3f, Z); } else { Stone(f, x, 11.3f, 11.95f, .18f, 4.9f); Base(11.3f, 11.95f); Stone(f, x, 17.05f, Z, .18f, 4.9f); Stone(f, x, 11.95f, 17.05f, 2.85f, 4.9f); }
                Stone(f, x, 0, Z, 4.9f, 5.2f, 1.2f, .3f, "pink"); Stone(f, x, 0, 8.85f, 5.2f, H); Stone(f, x, 11.15f, Z, 5.2f, H); Stone(f, x, 8.85f, 11.15f, 7.5f, H); Cols(0, 8.85f, 5.2f, H); Cols(11.15f, 17.5f, 5.2f, H); Cols(8.85f, 11.15f, 7.5f, H); Reveal(s, 8.7f, 11.3f, 0, 2.6f); Reveal(s, 8.85f, 11.15f, MY, 2.3f);
            }
            // 뒷벽
            foreach (int s in new[] { -1, 1 }) { float a = s < 0 ? -X : LbCW, b = s < 0 ? -LbCW : X; Stone(0, Z, a, b, .18f, MS); Stone(0, Z, a, b, 0, .18f, 1.2f, .18f, "darkst"); Stone(0, Z, a, b, MY, H); k.ColB(a, b, 0, H, Z, Z + .1f); float q = s * LbCW; void Side(float y0, float h) { if (s < 0) k.Quad("wall", V(q, y0, Z), V(q, y0 + h, Z), V(q, y0 + h, Z + TK), V(q, y0, Z + TK)); else k.Quad("wall", V(q, y0, Z + TK), V(q, y0 + h, Z + TK), V(q, y0 + h, Z), V(q, y0, Z)); } Side(0, LbHC); Side(MY, 2.6f); }
            Stone(0, Z, -LbCW, LbCW, LbHC, MS); Stone(0, Z, -LbCW, LbCW, MY + 2.6f, H); foreach (var y in new[] { LbHC, MY + 2.6f }) k.Quad("wall", V(-LbCW, y, Z + TK), V(-LbCW, y, Z), V(LbCW, y, Z), V(LbCW, y, Z + TK)); k.ColB(-LbCW, LbCW, LbHC, MS, Z, Z + .1f); k.ColB(-LbCW, LbCW, MY + 2.6f, H, Z, Z + .1f);
            // 큰 천장: 한 단 들어간 판과 몰딩
            float tx = 9.4f, ta = 1.9f, tb = 9.7f, th = H + .26f; void Cq(float x0, float x1, float z0, float z1, float y) => k.Quad("ceilp", V(x0, y, z1), V(x0, y, z0), V(x1, y, z0), V(x1, y, z1)); Cq(-X, -tx, 0, Z, H); Cq(tx, X, 0, Z, H); Cq(-tx, tx, 0, ta, H); Cq(-tx, tx, tb, Z, H); Cq(-tx, tx, ta, tb, th); k.ColCeil(-13.5f, 13.5f, H, H + .3f, 0, 17.5f); k.Box("plaster", -13.6f, 13.6f, th + .02f, th + .06f, -.3f, 17.6f);
            Vector2[] corn = { P(-.02f, -.02f), P(-.02f, .26f), P(.28f, .26f), P(.28f, .235f), P(.24f, .225f), P(.22f, .18f), P(.16f, .15f), P(.13f, .09f), P(.07f, .075f), P(.06f, .015f), P(.03f, -.02f) }; k.Sweep("white", corn, new[] { V(-tx, H, ta), V(-tx, H, tb), V(tx, H, tb), V(tx, H, ta) }, true, 35, null, true); { float q = .75f, a = tx - q, c = ta + q, d = tb - q; Vector2[] mo = { P(-.05f, 0), P(-.05f, -.015f), P(-.02f, -.035f), P(.02f, -.035f), P(.05f, -.015f), P(.05f, 0) }; Array.Reverse(mo); k.Sweep("white", mo, new[] { V(-a, th, c), V(-a, th, d), V(a, th, d), V(a, th, c) }, true, 35, null, true); }
            // 중2층 바닥·밑면. 양옆 발코니가 2층 복도와 이어진다
            void Deck(float x0, float x1, float z0, float z1, float su) { k.Slabs((x, y, c) => Ch(.5f) ? "floor" : "floorB", V(x0, MY, z0), Vector3.right, Vector3.forward, x1 - x0, z1 - z0, su, (z1 - z0) / Mathf.Round((z1 - z0) / .92f), .003f, .14f, false, "grout", .0012f); Cq(x0, x1, z0, z1, MS); k.ColB(x0, x1, MS, MY, z0, z1); }
            Deck(-X, X, MZ, Z, X * 2 / 29); k.ColB(-LbCW, LbCW, MS, MY, Z, Z + .1f); k.Quad("darkst", V(-LbCW, MY, Z), V(-LbCW, MY, Z + TK), V(LbCW, MY, Z + TK), V(LbCW, MY, Z)); foreach (int s in new[] { -1, 1 }) { float a = s < 0 ? -X : 11.5f; Deck(a, a + 1.9f, 8.5f, MZ, .95f); Fascia(V(s * 12.42f, 0, 8.5f), 0, 1.96f); Fascia(V(s * 11.5f, 0, 9.97f), s < 0 ? 270 : 90, 3.06f); } Fascia(V(0, 0, MZ), 0, 22.88f);
            // 간판
            float gw = 8.6f; foreach (var (a, b, c, d) in new[] { (-gw / 2, gw / 2, MS + .06f, MS + .17f), (-gw / 2, gw / 2, MS + 1.42f, MS + 1.53f), (-gw / 2, -gw / 2 + .11f, MS + .06f, MS + 1.53f), (gw / 2 - .11f, gw / 2, MS + .06f, MS + 1.53f) }) k.RB("gold", a, b, c, d, MZ - .24f, MZ - .10f, .012f); k.Img("sign_main", V(0, MS + .795f, MZ - .19f), Vector3.right, Vector3.up, gw - .22f, 1.25f, 0, -.04f, 1, 1.04f);
            foreach (int s in new[] { -1, 1 }) { StoneColumn(V(s * LbCX, 0, 3.3f), H); StoneColumn(V(s * LbCX, 0, MZ + 1.75f), MS); k.SlabColumn("column", V(s * LbCX, 0, MZ + 1.75f), .85f, MY, H, 5, 1.22f, 8); k.ColB(s * LbCX - .8f, s * LbCX + .8f, MY, H, MZ + .95f, MZ + 2.55f); }
        }
        static void LobbyDress()
        {
            float X = LbX, H = LbH, MZ = LbMZ, MS = LbMS, MY = LbMY, Z = LbZ, th = H + .26f; void Dn(float x, float y, float z) => I("down", V(x, y, z), 0, () => Down(Vector3.zero), 0, 0, false); void Sp(float x, float y, float z) => I("sprinkler", V(x, y, z), 0, () => Sprinkler(Vector3.zero), 0, 0, false); void Sm(float x, float y, float z) => I("smoke", V(x, y, z), 0, () => Smoke(Vector3.zero), 0, 0, false); void Df(float x, float y, float z) => I("diffuser", V(x, y - .03f, z), 0, () => Diffuser(Vector3.zero, .55f), 0, 0, false);
            foreach (float x in new[] { -6.2f, 0f, 6.2f }) foreach (int s in new[] { -1, 1 }) foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Dn(x + a * .3f, th, 5.8f + s * 1.6f + b * .3f); for (int i = 0; i < 9; i++) { Dn(-11.2f + i * 2.8f, H, 1.0f); Dn(-11.2f + i * 2.8f, H, 13.6f); for (int j = 0; j < 2; j++) Dn(-11.2f + i * 2.8f, MS, MZ + 1.3f + j * 3.1f); } foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Dn(s * 11.2f, H, 3.4f + i * 2.4f); for (int i = 0; i < 4; i++) { Sp(-9 + i * 6, H, .5f); Df(-7.5f + i * 5, H, 11.1f); Sp(-9.8f + i * 6.5f, MS, MZ + 2.2f); } Sm(3, th, 5.8f); foreach (var x in new[] { -8.4f, 8.4f }) { Df(x, MS, MZ + 3.0f); Sm(x + 1.6f, MS, MZ + 3.2f); } I("cctv", V(-2, H, .6f), 0, () => Cctv(Vector3.zero), 0, 0, false); I("cctv", V(9.6f, MS, 12.2f), 0, () => Cctv(Vector3.zero), 0, 0, false);
            // 정문 셔터 (전원이 돌아온 뒤 다가서면 위로 말려 올라간다: 원점은 윗변). 안내판은 셔터에 붙어 함께 올라간다
            I("gate_shutter", V(LbGate, 2.5f, .0f), 0, () => { float w = LbBay - .27f; k.Box("shut", -w / 2, w / 2, -2.44f, 0, -.012f, .012f, "000011"); k.RB("steel", -w / 2, w / 2, -2.5f, -2.42f, -.03f, .03f, .006f); k.RBox("steel", V(0, -1.65f, .03f), V(.16f, .03f, .02f), .006f); At(V(1.15f, -.98f, .03f), 180, () => { k.RBox("steel", V(0, 0, .007f), V(.80f, .54f, .012f), .002f); k.Img("gate", Vector3.zero, Vector3.right, Vector3.up, .78f, .52f); }); k.ColB(-w / 2, w / 2, -2.5f, 0, -.04f, .04f); }, 0, 0, true, "Gate_Shutter", TagGate); foreach (int s in new[] { -1, 1 }) k.RB("steel", LbGate + s * (LbBay / 2 - .135f) - .04f, LbGate + s * (LbBay / 2 - .135f) + .04f, 0, 2.5f, -.06f, .06f, .006f);
            LobbyXr(); LobbyEast();
            // 뒷벽: 층별 안내, 포스터
            k.RB("blue", -7.4f, -5.4f, .85f, 3.65f, Z - .12f, Z - .01f, .02f); k.Img("directory", V(-6.4f, 2.25f, Z - .122f), Vector3.right, Vector3.up, 1.9f, 2.533f); foreach (var (x, i) in new[] { (8.2f, 2), (8.95f, 4), (9.7f, 6) }) Poster(V(x, 1.75f, Z - .012f), 0, i, .62f, 1.24f); Extinguisher(V(5.1f, 0, Z - .18f)); FireBox(V(6.4f, 0, Z - .01f), 0); Sock(V(-8.4f, .32f, Z - .008f), 0); Sock(V(7.35f, 1.2f, Z - .008f), 0, true); Evac(V(-4.95f, 1.62f, Z - .002f), 0, 1, .72f); FloorNo(1, V(-10.2f, 1.75f, Z - .012f), 0, .95f);
            ArcSofa("lOrange", V(-3.1f, 0, 10.2f), -4, 3.3f, 5.2f); ArcSofa("lLime", V(5.6f, 0, 10.3f), 6, 3.4f, 5.4f); ArcSofa("lNavy", V(-8.3f, 0, 2.1f), 172, 2.9f, 5.0f); ArcSofa("lOrange", V(9.4f, 0, 3.2f), 200, 2.6f, 4.6f);
            I("lobbybin", V(-8.2f, 0, 10.8f), 0, () => { k.RBox("steel", V(0, .42f, 0), V(1.05f, .84f, .42f), .015f); foreach (var (x, m) in new[] { (-.35f, "green"), (0f, "blue"), (.35f, "dgrey") }) { k.RBox(m, V(x, .62f, -.212f), V(.30f, .30f, .006f), .002f); k.RBox("dark", V(x, .70f, -.216f), V(.2f, .07f, .004f), .001f); } k.ColB(-.53f, .53f, 0, .84f, -.22f, .22f); }); foreach (var p in new[] { V(-7.3f, 0, 4.3f), V(7.4f, 0, 5.1f), V(-10.2f, 0, 16.7f), V(11.4f, 0, 1.0f) }) Plant(p);
            HangSign(V(-9.6f, MS - .95f, 12.6f), 0, (0, 7), (0, 5)); HangSign(V(9.6f, MS - .95f, 12.6f), 0, (4, 7), (4, 5));
            // 이사하다 만 흔적
            (float x, float z, float y, float a)[] bx = { (2.75f, 8.9f, 0, 14), (3.35f, 9.15f, 0, -8), (2.98f, 8.98f, .345f, 27), (3.9f, 8.75f, 0, 38), (-4.9f, 8.6f, 0, -20), (-5.45f, 8.95f, 0, 9), (-5.1f, 8.75f, .345f, -4), (-5.15f, 8.8f, .69f, 12) }; for (int i = 0; i < bx.Length; i++) Carton(V(bx[i].x, bx[i].y, bx[i].z), bx[i].a, .52f, .34f, .38f, i == 2 || i == 3); for (int i = 0; i < 5; i++) Sheet(V(2.95f + Rf(-.1f, .1f), .69f + i * .004f, 8.98f + Rf(-.06f, .06f)), Rf(0, 360));
            for (int i = 0; i < 58; i++) { float t = Rf(0, 6.28f), r = Mathf.Sqrt(Rf(0, 1)) * 5.2f; Sheet(V(-.4f + Mathf.Cos(t) * r * 1.2f, .002f + i * .00008f, 7.4f + Mathf.Sin(t) * r * .8f), Rf(0, 360)); } At(V(-2.15f, .03f, 6.5f), 64, () => Banner(Vector3.zero, 0, 2, true));
            I("easel", V(1.75f, 0, 7.5f), -13, () => { foreach (int s in new[] { -1, 1 }) k.Bar("walnut", V(s * .36f, 0, -.02f), V(s * .12f, 1.80f, .20f), .032f, .02f); k.Bar("walnut", V(0, 0, .70f), V(0, 1.78f, .22f), .032f, .02f); k.RBox("walnut", V(0, .62f, .05f), V(.82f, .03f, .05f), .004f); At(V(0, 1.16f, .035f), 0, () => { k.RBox("dgrey", Vector3.zero, V(.78f, 1.02f, .012f), .002f); k.Img("notice", V(0, 0, -.0072f), Vector3.right, Vector3.up, .74f, .98f); }, 8); k.ColB(-.36f, .36f, 0, 1.7f, 0, .4f); });
            foreach (var x in new[] { -2.4f, -.8f, 1.5f, 2.9f }) Stanchion(V(x, 0, 16.4f)); Belt("tape", V(-2.4f, .93f, 16.4f), V(-.8f, .93f, 16.4f), .06f, .07f); Belt("tape", V(1.5f, .93f, 16.4f), V(2.9f, .93f, 16.4f), .06f, .07f);
            // 2층 쪽: 공부 자리, 이전 물품
            At(V(0, MY, 0), 0, () =>
            {
                for (int i = 0; i < 3; i++) { float x = -9.6f + i * 2.35f; FoldTable(V(x, 0, 14.5f), 0, 1.6f, .7f, "oakl"); OChair(V(x - .35f, 0, 13.75f), 180 + Rf(-25, 25), "lGrey"); OChair(V(x + .4f, 0, 15.3f), Rf(-25, 25), "lGrey"); if (i != 1) Papers(V(x, .735f, 14.5f), 4, .4f, .18f); else BookPile(V(x + .3f, .735f, 14.5f), 12, 4); } Cup(V(-9.3f, .735f, 14.35f)); Bench(V(8.0f, 0, Z - .02f), 0); Bench(V(10.6f, 0, Z - .02f), 0); DeskPile(V(8.6f, 0, 13.0f), 180, 3, 2); ChairStack(V(10.9f, 0, 13.1f), 200, 6); for (int i = 0; i < 3; i++) MovedBox(V(6.9f + i * 1.6f, 0, 15.9f), 180 + Rf(-20, 20), i); Plant(V(-12.6f, 0, 16.8f)); Plant(V(12.7f, 0, 12.3f)); foreach (int s in new[] { -1, 1 }) FireBox(V(s * 5.6f, 0, Z - .01f), 0);
                for (int i = 0; i < 4; i++) Poster(V(-8.9f + i * .62f, 1.7f, Z - .012f), 0, (i * 3 + 2) % 8, .48f, .96f); Board(V(10.2f, 1.75f, Z - .01f), 0, 2.5f, 1.14f); Evac(V(-5.05f, 1.62f, Z - .002f), 0, 2, .66f); FloorNo(2, V(-12.0f, 1.75f, Z - .012f), 0, .95f); Exit(V(0, 2.95f, Z - .08f), 0, false, 1.0f); Papers(V(1, 0, 14.2f), 14, 2.6f, 1.2f); SChair(V(3.6f, .21f, 12.5f), 130, 0, 88);
            });
            Note(V(13.15f, 1.04f, 13.6f), "lobby"); Battery(V(13.15f, 1.04f, 15.6f)); Hide("체험 부스 책상 뒤", V(-12.72f, 0, 1.48f), 90, V(-11.58f, 0, 2.55f), 1.25f);
        }
        // 서쪽: 청록 체험 부스 두 칸, 가운데는 서쪽 복도로 가는 길
        static void LobbyXr()
        {
            float X = LbX, B = LbBX; k.RB("cyan", -X, B + .05f, 2.62f, 3.12f, .9f, 16.5f, .02f); k.Box("ceilp", -X, B, 2.58f, 2.62f, 1, 16.4f, "001000"); foreach (var z in new[] { .95f, 8.55f, 11.45f, 16.45f }) { k.RB("cyan", -X, B + .04f, 0, 2.62f, z - .07f, z + .07f, .01f); k.ColB(-X, B + .04f, 0, 2.62f, z - .07f, z + .07f); }
            foreach (var (a, b, n, door) in new[] { (1.02f, 8.48f, 4, true), (11.52f, 16.38f, 3, false) })
            {
                k.Box("dgrey", -X, -X + .03f, 0, 2.62f, a, b, "010000"); float e = door ? b - 1.25f : b; k.RB("cyan", B - .14f, B + .03f, 0, .34f, a, e, .01f); for (int i = 1; i < n; i++) { float z = Mathf.Lerp(a, e, i / (float)n); k.RB("cyan", B - .09f, B + .01f, .34f, 2.62f, z - .045f, z + .045f, .008f); } if (door) k.RB("cyan", B - .09f, B + .01f, 0, 2.62f, e - .05f, e + .05f, .008f); k.Box("glass", B - .045f, B - .037f, .34f, 2.6f, a, e, "110000"); k.ColB(B - .14f, B + .03f, 0, 2.62f, a, e);
                int m = door ? 3 : 2; for (int i = 0; i < m; i++) { float z = a + (door ? 1.64f : .95f) + i * (door ? 1.76f : 2.3f); /* 들어갈 수 있는 칸은 책상을 벽에 붙이고 의자를 밀어 넣어 1m 통로를 낸다. 맨 안쪽(남쪽 끝) 0.9m 는 숨을 구석으로 비운다 */ XrDesk(V(door ? -13.05f : -12.55f, 0, z), 90, i); OChair(V(door ? -12.44f : -11.75f, 0, z + Rf(-.3f, .3f)), 270 + Rf(-30, 30), "lBlack"); } for (int i = 0; i < 3; i++) I("down", V(-12.1f, 2.58f, a + .9f + i * (b - a - 1.8f) / 2), 0, () => Down(Vector3.zero), 0, 0, false); for (int i = 0; i < (door ? 3 : 2); i++) Poster(V(-X + .034f, 1.7f, a + 1.9f + i * 1.95f), 270, (i * 2 + (door ? 1 : 4)) % 8, .55f, 1.1f);
            }
            // 가운데 사다리꼴 간판
            float x0 = B + .16f, x1 = B - .5f, za = 7.45f, zb = 12.55f, zc = 8.55f, zd = 11.45f; k.Quad("cyan", V(x0, 3.12f, zb), V(x0, 4.35f, zd), V(x0, 4.35f, zc), V(x0, 3.12f, za)); k.Quad("cyan", V(x0, 2.62f, zb), V(x0, 3.12f, zb), V(x0, 3.12f, za), V(x0, 2.62f, za)); k.Quad("cyan", V(x0, 4.35f, zc), V(x0, 4.35f, zd), V(x1, 4.35f, zd), V(x1, 4.35f, zc)); k.Quad("cyan", V(x1, 3.12f, za), V(x0, 3.12f, za), V(x0, 4.35f, zc), V(x1, 4.35f, zc)); k.Quad("cyan", V(x0, 3.12f, zb), V(x1, 3.12f, zb), V(x1, 4.35f, zd), V(x0, 4.35f, zd)); k.Quad("cyan", V(x0, 2.62f, za), V(x0, 3.12f, za), V(x1, 3.12f, za), V(x1, 2.62f, za)); k.Quad("cyan", V(x1, 2.62f, zb), V(x1, 3.12f, zb), V(x0, 3.12f, zb), V(x0, 2.62f, zb)); k.Quad("cyan", V(x1, 2.62f, zb), V(x1, 2.62f, za), V(x0, 2.62f, za), V(x0, 2.62f, zb)); k.Quad("cyan", V(x1, 3.12f, za), V(x1, 4.35f, zc), V(x1, 4.35f, zd), V(x1, 3.12f, zb));
            k.Img("sign_xr", V(x0 + .012f, 4.10f, 10), Vector3.forward, Vector3.up, 2.7f, .30f); foreach (var z in new[] { 9.1f, 10.9f }) Tv(V(x0 + .05f, 3.35f, z), 270, 1.62f, .92f, "off", false); k.Img("sign_3d", V(B + .052f, 2.87f, 4.2f), Vector3.forward, Vector3.up, 3.2f, .346f); k.Img("sign_xr", V(B + .052f, 2.87f, 14.5f), Vector3.forward, Vector3.up, 3.0f, .324f);
            for (int i = 0; i < 7; i++) { float z = i < 5 ? 1.9f + i * 1.05f : 12.4f + (i - 5) * 1.3f; Banner(V(B + .55f + (i % 2) * .12f, 0, z), 270 + Rf(-14, 14), i); } Exit(V(B + .10f, 2.40f, 10), 270, false, 1.1f);
        }
        static void XrDesk(Vector3 p, float yaw, int v) => I("xrdesk" + v % 2, p, yaw + 180, () =>
        {
            k.RBox("white", V(0, .735f, 0), V(1.5f, .03f, .62f), .005f); foreach (int s in new[] { -1, 1 }) k.RBox("steel", V(s * .70f, .36f, 0), V(.035f, .72f, .55f), .005f); k.RBox("lgrey", V(0, .50f, .27f), V(1.36f, .36f, .02f), .004f); Monitor(V(-.32f, .75f, .12f), 0); Keyboard(V(-.32f, .75f, -.14f), 0); if (v % 2 == 0) { k.RBox("white", V(.42f, .80f, -.05f), V(.20f, .10f, .13f), .04f); k.RBox("dark", V(.42f, .80f, -.12f), V(.18f, .08f, .03f), .012f); k.Tube("dark", .012f, 6, 4, V(.33f, .80f, 0), V(.34f, .82f, .12f), V(.42f, .83f, .17f), V(.50f, .82f, .12f), V(.51f, .80f, 0)); } else { k.RBox("dgrey", V(.45f, .93f, .05f), V(.36f, .36f, .36f), .01f); k.Box("off", .30f, .60f, .80f, 1.06f, -.1315f, -.131f, "000010"); k.RBox("orange", V(.45f, .80f, .0f), V(.07f, .06f, .07f), .01f); }
            Tower(V(.55f, 0, .05f), 0); k.ColB(-.75f, .75f, 0, .76f, -.31f, .31f);
        });
        // 동쪽: 안내 창구, 무인 발급기
        static void LobbyEast()
        {
            float x = LbX, a0 = 11.95f, b0 = 17.05f; void W(string m, float xa, float xb, float ya, float yb, float za, float zb, float r = .006f) => k.RB(m, xa, xb, ya, yb, za, zb, r); W("orwood", x - .10f, x, 2.35f, 2.85f, a0, b0, .01f); foreach (var z in new[] { a0 + .07f, 14.5f, b0 - .07f }) W("orwood", x - .10f, x + .02f, 0, 2.35f, z - .07f, z + .07f, .008f);
            foreach (var (a, b) in new[] { (a0 + .14f, 14.43f), (14.57f, b0 - .14f) }) { float c = (a + b) / 2; W("orwood", x - .06f, x, 0, .98f, a, b, .004f); for (int i = 1; i < 4; i++) W("walnut", x - .068f, x - .058f, .08f, .90f, Mathf.Lerp(a, b, i / 4f) - .008f, Mathf.Lerp(a, b, i / 4f) + .008f, .001f); W("darkst", x - .36f, x + .40f, .98f, 1.03f, a, b, .008f); k.Box("glassD", x - .03f, x - .022f, 1.16f, 2.35f, a, b, "110000"); W("steel", x - .04f, x - .012f, 1.14f, 1.17f, a, b, .003f); Monitor(V(x + .30f, 1.03f, c - .3f), 270); Phone(V(x + .18f, 1.03f, c + .55f), 100); Binders(V(x + .26f, 1.03f, c + .85f), 270, 3); }
            // 창구 안쪽 방 (들어갈 수 없음)
            float x2 = x + 2.2f; k.Flat(() => { k.Quad("vinylG", V(x, 0, a0), V(x, 0, b0), V(x2, 0, b0), V(x2, 0, a0)); k.Quad("ceilp", V(x, 2.6f, b0), V(x, 2.6f, a0), V(x2, 2.6f, a0), V(x2, 2.6f, b0)); k.Quad("cream", V(x2, 0, b0), V(x2, 2.6f, b0), V(x2, 2.6f, a0), V(x2, 0, a0)); k.Quad("cream", V(x2, 0, a0), V(x2, 2.6f, a0), V(x, 2.6f, a0), V(x, 0, a0)); k.Quad("cream", V(x, 0, b0), V(x, 2.6f, b0), V(x2, 2.6f, b0), V(x2, 0, b0)); }); Bookcase(V(x2 - .01f, 0, 13.0f), 90, 1, .9f, 2.0f, "oakl"); SteelCab(V(x2 - .01f, 0, 14.2f), 90, true); Bookcase(V(x2 - .01f, 0, 15.6f), 90, 2, .9f, 2.0f, "oakl"); OChair(V(x + .95f, 0, 13.4f), 60, "lBlack"); OChair(V(x + 1.0f, 0, 15.9f), 110, "lBlack"); k.ColB(x - .10f, x + .05f, 0, 2.85f, a0, b0); k.ColB(x - .36f, x, 0, 1.03f, a0, b0); k.Img("sign_main", V(x - .102f, 2.6f, 14.5f), Vector3.back, Vector3.up, 2.6f, .357f);
            string[] ac = { "orange", "green", "navy" }; for (int i = 0; i < 3; i++) { string m = ac[i]; I("ticket_" + m, V(x - .40f, 0, 6.9f - i * .84f), 90, () => { k.RBox("cream", V(0, .72f, .08f), V(.68f, 1.44f, .62f), .025f); k.RBox(m, V(0, 1.62f, .10f), V(.68f, .36f, .58f), .02f); At(V(0, 1.18f, -.235f), 0, () => { k.RBox("dark", Vector3.zero, V(.44f, .34f, .02f), .004f); k.Box("off", -.20f, .20f, -.15f, .15f, -.0115f, -.011f, "000010"); }, -14); k.RBox("dgrey", V(0, .93f, -.27f), V(.5f, .05f, .16f), .01f); k.RBox(m, V(0, .48f, -.232f), V(.6f, .62f, .014f), .006f); k.ColB(-.34f, .34f, 0, 1.8f, -.25f, .39f); }); }
            FireBox(V(x - .01f, 0, 8.0f), 90); Extinguisher(V(x - .18f, 0, 7.5f)); for (int i = 0; i < 3; i++) Poster(V(x - .012f, 1.75f, 1.6f + i * .75f), 90, (i * 3) % 8, .62f, 1.24f); Exit(V(x - .08f, 2.82f, 10), 90, false, 1.1f);
        }
        // ── 가운데 홀 북쪽 끝: 반 층 올라간 잠긴 문 ──
        static void HalfDoor()
        {
            HalfStair(); I("halfdoor", V(0, 1.32f, 28), 0, () =>
            {
                foreach (var x in new[] { -2.06f, -.98f, .98f, 2.06f }) k.RB("steel", x - .04f, x + .04f, 0, 2.16f, -.11f, .05f, .006f); k.RB("steel", -2.1f, 2.1f, 2.06f, 2.16f, -.11f, .05f, .006f); foreach (int s in new[] { -1, 1 }) { k.RB("steel", s * 1.52f - .54f, s * 1.52f + .54f, 0, .10f, -.10f, .04f, .006f); k.RB("steel", s * 1.52f - .54f, s * 1.52f + .54f, .98f, 1.03f, -.09f, .03f, .006f); k.Box("glassF", s * 1.52f - .5f, s * 1.52f + .5f, .1f, 2.06f, -.034f, -.030f, "000010"); At(V(s * .94f, 0, -.03f), s < 0 ? 0 : 180, () => LeafGeo("glass2", .94f, 2.06f)); } k.ColB(-2.1f, 2.1f, 0, 2.2f, -.1f, .06f);
            }, 0, 0, true, "LockedDoor", TagLocked); k.Img("nightN", V(0, 2.4f, 28.12f), Vector3.right, Vector3.up, 4.2f, 2.16f, .1f, .2f, .7f, .9f); LitArea(V(0, 2.5f, 27.82f), Vector3.back, Vector3.up, 4.0f, 1.8f, C(.52f, .60f, .76f), .6f, 9);
        }
    }
}
