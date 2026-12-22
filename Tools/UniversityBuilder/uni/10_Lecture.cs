using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 일반 강의실. 문은 앞벽(z=0), 창은 뒷벽(z=D). 칠판은 왼쪽이나 오른쪽 벽
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_lecture(Room r) => new() { wall = "wallP", lo = new[] { "dadoP", "dadoC", "dadoB" }[r.Seed % 3], dado = 1.0f, rail = "orwood", floor = new[] { "vinyl", "vinylG", "vinylB" }[(r.Seed / 7) % 3], ceil = "ctile", win = NightOf(r), winB = true };
        static void Kind_lecture(Room r)
        {
            float W = r.W, D = r.D, H = 2.75f; int v = r.Seed % 4; bool left = r.Seed % 2 == 0; float S = left ? 1 : -1;   // 칠판 벽에서 멀어지는 쪽
            float X(float d) => left ? TK + d : W - TK - d; float yb = left ? 270 : 90;   // 칠판을 보는 쪽 = 벽 쪽
            // 앞쪽: 칠판, 스크린, 교탁, 교단, 시계
            float bw = Mathf.Min(D - 1.4f, 4.6f), cz = D * .5f; Chalkboard(V(X(0), 1.50f, cz), yb, bw, v == 1 ? 1 : v == 3 ? -1 : 0); RollScreen(V(X(.02f), H - .12f, cz), yb, 2.4f, v == 2 ? 1.25f : 0); Clock(V(X(0), 2.38f, cz - S * (bw / 2 - .25f)), yb, 3.35f); At(V(X(.62f), 0, cz), yb, () => { k.RBox("orwood", V(0, .06f, 0), V(bw - .4f, .12f, 1.22f), .006f); k.ColB(-bw / 2 + .2f, bw / 2 - .2f, 0, .12f, -.61f, .61f); });
            Lectern(V(X(.80f), .12f, cz + S * (bw * .30f)), yb + 0, "walnut"); Projector(V(X(W * .26f), H, cz), yb); Board(V(W / 2 + (left ? 1.6f : -1.6f), 1.55f, TK), 180, 2.4f, 1.1f); Sock(V(X(0), .32f, TK + .5f), yb);
            // 앞 구석: 에어컨, 교사 책상과 컴퓨터
            AcStand(V(X(.05f) + S * .0f, 0, D - TK - .42f), yb); float tz = TK + .80f; if (D > 6.5f) { At(V(X(1.35f), 0, D - 1.25f), yb + 180, () => { ODesk(V(0, 0, .35f), 0, 1.2f, "oakl"); Monitor(V(-.1f, .72f, .18f), 180); Keyboard(V(-.1f, .72f, -.14f), 180); OChair(V(.12f, 0, -.78f), 150, "clothK"); }); }
            // 책걸상 줄: 일부는 비었고 일부는 비뚤다
            int cols = Mathf.FloorToInt((W - 5.2f) / 1.18f), rows = Mathf.FloorToInt((D - 1.5f) / .98f); float z0 = (D - (rows - 1) * .98f) / 2; float gone = v == 1 ? .42f : .12f; for (int i = 0; i < cols; i++) for (int j = 0; j < rows; j++)
            {
                float x = 2.95f + i * 1.18f, z = z0 + j * .98f; if (rows > 5 && j == rows / 2) continue; if (Ch(gone)) continue; float face = left ? 270 : 90; float ex = Rf(-.05f, .05f), ez = Rf(-.04f, .04f); bool off = Ch(.10f); if (off) { ex *= 3; ez *= 3; } SDesk(V(X(x + ex), 0, z + ez), face + Rf(-3, 3) * (off ? 5 : 1)); if (Ch(.06f)) SChair(V(X(x + .62f), .21f, z + Rf(-.1f, .1f)), face + Rf(-40, 40), 0, 88); else if (Ch(.9f)) SChair(V(X(x + .50f + Rf(-.06f, .10f)), 0, z + Rf(-.05f, .05f)), face + Rf(-9, 9) * (off ? 4 : 1));
                if (Ch(.10f)) BookPile(V(X(x), .727f, z), Rf(0, 360), Ri(2, 5)); else if (Ch(.12f)) { Sheet(V(X(x), .727f, z), face + Rf(-30, 30)); if (Ch(.4f)) Cup(V(X(x + .1f), .727f, z + .15f)); }
            }
            // 뒤쪽: 사물함·청소함·쌓인 책걸상
            float bx = W - 2 * TK; float ya = left ? 90 : 270; CleanLocker(V(X(bx), 0, TK + .62f), ya); Hide("청소도구함", V(X(bx - .29f), 0, TK + .62f), left ? 270 : 90, V(X(bx - 1.1f), 0, TK + .62f), 1.8f); if (v != 1) Lockers(V(X(bx), 0, TK + 1.15f + .64f), ya, 4, new[] { "cabB", "cabG" }[r.Seed / 3 % 2]); else DeskPile(V(X(bx - .34f), 0, D * .55f), 90, 3, 3); if (D > 7) { Board(V(X(bx), 1.55f, D - 2.2f), ya, 2.2f, 1.1f, v % 2 == 0); ChairStack(V(X(bx - .35f), 0, D - .8f), ya, Ri(3, 6)); } Bin(V(X(bx - .30f), 0, TK + 3.55f), v);
            WallFan(V(W * .5f + 2.1f * S, 2.2f, TK), 180); for (int i = 0; i < 2; i++) Poster(V(W * .5f - S * (2.2f + i * .62f), 1.62f, TK + .001f), 180, (r.Seed + i * 3) % 8, .42f, .84f, Rf(-1.5f, 1.5f));
            // 흩어진 것, 얼룩
            Mess(V(W * .5f, 0, D * .5f), W * .36f, D * .34f, 16); for (int i = 0; i < 3; i++) FloorStain(V(Rf(2, W - 2), .0005f, Rf(1, D - 1)), Rf(0, 360), Rf(.7f, 1.6f), Rf(.7f, 1.4f), 2 + i % 2); CeilStain(V(Rf(2, W - 2), H, Rf(1.4f, D - 1.4f)), Rf(1.0f, 1.8f)); WallStain(V(X(bx) - S * .001f, 1.9f, D * .55f), ya, 1.4f, 1.6f, 0); WallStain(V(W * Rf(.3f, .7f), .6f, TK + .001f), 180, 1.6f, 1.1f, 2);
            if (Ch(.7f)) CeilHole(V(Mathf.Round(W * Rf(.3f, .7f) / .6f) * .6f + .3f, H, 2.1f), v); if (Ch(.35f)) Battery(V(X(1.3f), D > 6.5f ? .75f : .13f, D > 6.5f ? D - 1.1f : cz));
        }
    }
}
