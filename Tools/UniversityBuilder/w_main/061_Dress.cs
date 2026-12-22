using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 복도와 홀 꾸미기. 층마다 쓰임과 남은 물건이 다르다
namespace HanulBuild
{
    public static partial class Uni
    {
        static readonly Vector3 Up = Vector3.up;
        static Action<HallDef, List<Seg>, Dresser> DressOf(HallDef h) => h.id switch { "B1W" => DressB1W, "B1T" => DressCore, "G6W" or "G6E" => DressGlass, "W6" or "E6" => DressFoyer, "T6" => DressSky, "T12" => DressTop, _ => h.id[0] is 'W' or 'E' ? DressWing : DressCore };
        static void Fire(Dresser D, float x, float z) => D.WallAt(x, z, 1.35f, 0, 1.95f, (p, y) => At(p, y, () => { FireBox(V(-.20f, 0, 0), 0); Extinguisher(V(.46f, 0, -.16f)); }), 4);
        static void Posters(Dresser D, int n) { int i0 = Ri(8); float w = n * .54f + .08f; D.Wall(w, 1.2f, 2.3f, (p, y) => At(p, y, () => { for (int i = 0; i < n; i++) Poster(V((i - (n - 1) / 2f) * .54f, 1.72f + Rf(-.03f, .03f), 0), 0, (i0 + i * 3) % 8, .42f, .84f, Rf(-1.6f, 1.6f)); })); }
        static void Boxes(Dresser D, int n, Func<Seg, float, bool> ok = null) { for (int i = 0; i < n; i++) { int v = Ri(4); D.Wall(v == 2 ? .7f : 1.3f, 0, v == 2 ? 1.2f : .9f, (p, y) => MovedBox(p, y, v), ok, .06f, true); } }
        static void Trolley(Vector3 p, float yaw, int load = 2) => At(p, yaw, () =>
        {
            I("trolley", Vector3.zero, 0, () => { B("dgrey", -.45f, .45f, .16f, .20f, -.30f, .30f, .006f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Cyl2("rubber", V(a * .36f - .02f, .065f, b * .22f), V(1, 0, 0), .065f, .035f, 10); k.Tube("steel", .014f, 6, 1, V(-.44f, .18f, -.26f), V(-.50f, .98f, -.26f), V(-.50f, .98f, .26f), V(-.44f, .18f, .26f)); k.Tube("steel", .010f, 6, 1, V(-.47f, .58f, -.26f), V(-.47f, .58f, .26f)); k.ColB(-.48f, .45f, 0, .22f, -.30f, .30f); });
            for (int i = 0; i < load; i++) Carton(V(i == 1 ? .22f : -.12f + i * .02f, .20f + (i > 1 ? .34f : 0), i == 1 ? .02f : 0), i == 1 ? 90 : Rf(-6, 6));
        });

        // ── 양쪽 날개 복도 (1~5층) ──
        static void DressWing(HallDef h, List<Seg> S, Dresser D)
        {
            int f = h.fl; bool W = h.id[0] == 'W'; float s = W ? -1 : 1, H = h.st.H; const float SW = 8.6f, NW = 11.4f;
            bool Main(Seg g, float a) { var p = g.P(a); return Mathf.Abs(p.x) < 58.5f && Mathf.Abs(g.u.x) > .9f; }
            void Put(float w, float h1, Action<Vector3, float> draw) => D.Wall(w, 0, h1, draw, Main, .06f, true);
            // 길 안내: 층 번호, 피난 안내도, 방향 표지, 유도등
            D.WallAt(s * 65.4f, SW, .95f, 1.1f, 2.25f, (p, y) => FloorNo(f, p + Up * 1.68f, y, .80f), 4); D.WallAt(s * 60.6f, SW, 1.0f, 1.2f, 2.0f, (p, y) => Evac(p + Up * 1.62f, y, f), 5); D.WallAt(s * 16.2f, SW, 1.0f, 1.2f, 2.0f, (p, y) => Evac(p + Up * 1.62f, y, f), 8);
            foreach (var x in new[] { 22f, 38f, 55f }) Fire(D, s * x, x < 30 ? SW : NW);
            D.WallAt(s * 33, NW, 1.35f, 2.2f, 2.55f, (p, y) => Sig(W ? 0 : 4, 4, 4, 1, p + Up * 2.38f, y, 1.25f), 9); D.WallAt(s * 49, SW, 1.35f, 2.2f, 2.55f, (p, y) => Sig(W ? 0 : 4, 5, 4, 1, p + Up * 2.38f, y, 1.25f), 9);
            foreach (var x in new[] { 24.5f, 46.8f }) Exit(V(s * x, H - .38f, 10), W ? 270 : 90, true, x > 40 ? 1.1f : .7f);
            // 열어 둔 방화문 두 짝
            foreach (int q in new[] { -1, 1 })
            {
                float z = 10 + q * 1.24f; var seg = S.First(g => Mathf.Abs(g.n.z + q) < .1f && Mathf.Abs(g.P(0).z - (10 + q * 1.4f)) < .05f && g.L > 20); float a = seg.S(V(s * 14.3f, 0, 0));
                if (f > 1 && seg.Free(a - .62f, a + .62f)) { seg.Use(a - .66f, a + .66f); I("fireleaf", V(s * 13.72f, 0, z), W ? 180 : 0, () => LeafGeo("steel2", 1.13f, 2.25f)); }
            }
            if (f == 1 && W)
            {
                D.WallAt(-25.5f, NW, 1.6f, 1.9f, 2.7f, (p, y) => Sig(0, 7, 4, 1, p + Up * 2.5f, y, 1.5f), 4); foreach (int b in new[] { 0, 3, 6, 1 }) Put(.8f, 1.9f, (p, y) => At(p, y, () => Banner(V(0, 0, -.45f), Rf(-8, 8), b)));
                Put(2.0f, .9f, (p, y) => Bench(p, y)); Put(2.0f, .9f, (p, y) => Bench(p, y)); Put(1.5f, 1.1f, (p, y) => At(p, y, () => { for (int i = 0; i < 4; i++) Suitcase(V((i - 1.5f) * .46f, 0, -.22f), Rf(-14, 14), i); }));
            }
            if (f == 1 && !W)
            {
                D.WallAt(17.5f, NW, 1.6f, 1.9f, 2.7f, (p, y) => Sig(4, 7, 4, 1, p + Up * 2.5f, y, 1.5f), 4); for (int i = 0; i < 3; i++) D.Wall(2.0f, 0, .9f, (p, y) => Bench(p, y, 1.8f, "oakl"), (g, a) => Main(g, a) && g.n.z > 0, .06f, true);
                Put(1.3f, 1.2f, (p, y) => At(p, y, () => Trolley(V(0, 0, -.36f), Rf(-5, 5), 3))); Put(1.1f, 1.9f, (p, y) => SteelCab(p, y, true)); AFrame(V(60.4f, 0, 13.0f), 12, "nogoE");
            }
            if (f >= 2)
            {
                foreach (var n in f == 2 ? new[] { 8, 6, 4 } : f == 3 ? new[] { 6, 6 } : f == 5 ? new[] { 8, 4 } : new[] { 4 }) Put(n * .32f + .1f, 1.9f, (p, y) => Lockers(p, y, n, W ? "cabB" : "cabG"));
                for (int i = 0; i < 2; i++) { bool full = i == 0 || f % 2 == 1; D.Wall(2.62f, 1.0f, 2.4f, (p, y) => Board(p + Up * 1.73f, y, 2.5f, 1.14f, full), Main); } Put(2.0f, .9f, (p, y) => Bench(p, y));
            }
            if (f == 3 && W) { AFrame(V(-60.6f, 0, 13.2f), -70, "nogo"); AFrame(V(-41.5f, 0, 9.5f), 262, "nogo"); }
            if (f == 4 && W) { Put(2.0f, 1.3f, (p, y) => At(p, y, () => { FoldTable(V(0, 0, -.32f), 0, 1.8f); ModelCity(V(0, .735f, -.32f), 0); })); Put(.8f, 1.2f, (p, y) => At(p, y, () => RollBin(V(0, 0, -.24f), 0))); }
            if (f == 5 && W) { Put(1.2f, 1.2f, (p, y) => At(p, y, () => WheelChair(V(0, 0, -.45f), Rf(-30, 30)))); Put(2.3f, 1.1f, (p, y) => At(p, y, () => Gurney(V(0, 0, -.42f), 90))); }
            if (f == 5 && !W) { Put(1.1f, 1.6f, (p, y) => At(p, y, () => TrayCart(V(0, 0, -.32f), 0))); AFrame(V(64.5f, 0, 13.2f), 20, "nogoE"); }
            Put(.5f, 1.4f, (p, y) => At(p, y, () => Cooler(V(0, 0, -.20f), 0))); Put(1.35f, 1.0f, (p, y) => Recycle(p, y)); Posters(D, 3); Posters(D, 2); Posters(D, 1); Boxes(D, f == 1 ? 3 : 4, Main);
            if (f >= 2)
            {
                Put(2.2f, 1.5f, (p, y) => At(p, y, () => DeskPile(V(0, 0, -.26f), 0, 3, f == 3 ? 2 : 3))); Put(.6f, 1.4f, (p, y) => At(p, y, () => ChairStack(V(0, 0, -.28f), Rf(-4, 4), Ri(4, 7)))); SChair(V(s * Rf(26, 44), .21f, 10 + Rf(-.6f, .6f)), Rf(0, 360), 0, 88); if (Ch(.6f)) Put(.5f, 1.4f, (p, y) => At(p, y, () => MopBucket(V(0, 0, -.25f), Rf(40, 140))));
            }
            D.WallAt(s * 18.5f, NW, .4f, 2.15f, 2.6f, (p, y) => Clock(p + Up * (H - .28f), y, 3.35f), 6); foreach (var (x, z) in new[] { (45.6f, 10.9f), (15.2f, 9.1f) }) I("cctv", V(s * x, H, z), 0, () => Cctv(Vector3.zero), 0, 0, false);
        }
        // ── 가운데 홀 ──
        static void DressCore(HallDef h, List<Seg> S, Dresser D)
        {
            int f = h.fl; float H = h.st.H; bool corr = h.id[0] != 'C', office = f >= 7; void Put(float w, float h1, Action<Vector3, float> draw, Func<Seg, float, bool> ok = null) => D.Wall(w, 0, h1, draw, ok, .06f, true); void Keep(float x, float z, float w, float y0, float y1) => D.WallAt(x, z, w, y0, y1, (p, y) => { }, .4f);
            FloorNo(f, V(-9.15f, 1.75f, 20.9f), 0, .85f); Keep(-9.15f, 20.9f, 1.0f, 1.2f, 2.3f);
            if (corr) { bool wing = f is >= 3 and <= 5; D.WallAt(-10.2f, 11.4f, 1.35f, 2.2f, 2.5f, (p, y) => Sig(wing ? 0 : 4, wing ? 4 : 5, 4, 1, p + Up * 2.35f, y, 1.25f), 3); D.WallAt(10.5f, 11.4f, 1.35f, 2.2f, 2.5f, (p, y) => Sig(wing ? 4 : 0, wing ? 4 : 5, 4, 1, p + Up * 2.35f, y, 1.25f), 3); }
            Exit(V(0, H - .38f, 18.9f), 0, true, .8f); Fire(D, 4.6f, 15.6f); FlagSign(V(9.1f, 2.28f, 18.75f), 90, 6);
            D.WallAt(-4.6f, 25.6f, 1.1f, 0, 1.9f, (p, y) => { if (f is 3 or 5 or 8 or 0) Vending(p, y, f % 2, f == 0); else if (office) AcStand(p, y); else Plant(p + V(.35f, 0, 0)); }, 1.5f); if (f == 0) Lit(V(-3.4f, 1.3f, 25.6f), C(.72f, .86f, 1f), 1.6f, 8);
            if (f > 1) { At(V(0, 0, 27.55f), 0, () => { Sofa(V(-1.6f, 0, .05f), 0, 3, f % 2 == 0 ? "lNavy" : "lBrown"); Sofa(V(1.7f, 0, .05f), 0, 2, f % 2 == 0 ? "lNavy" : "lBrown"); LowTable(V(0, 0, -1.6f), Rf(-6, 6)); Cup(V(.2f, .43f, -1.55f)); BookPile(V(-.25f, .43f, -1.6f), 20, 3); }); Plant(V(4.1f, 0, 27.4f)); Bin(V(-4.2f, 0, 27.45f), 1); }
            if (f == 0) { D.WallAt(-4.6f, 24.1f, 1.1f, 0, 1.9f, (p, y) => Vending(p, y, 1), 1.2f); D.WallAt(-4.6f, 13.8f, 2.6f, 1.0f, 2.4f, (p, y) => Board(p + Up * 1.75f, y, 2.4f, 1.1f), 2); D.WallAt(13.4f, 10, 1.2f, 0, 1.9f, (p, y) => SteelCab(p, y, true), .6f); At(V(0, 0, 27.9f), 0, () => { for (int i = 0; i < 3; i++) Shelf(V(-2.6f + i * 1.5f, 0, 0), 0, i); Ladder(V(3.0f, 0, -.8f), 60); }); Recycle(V(-3.6f, 0, 21.15f), 180); }
            if (corr && !office && f > 0)
            {
                D.WallAt(-4.6f, 14.5f, 2.62f, 1.0f, 2.4f, (p, y) => Board(p + Up * 1.73f, y, 2.5f, 1.14f), 2.5f); Put(2.0f, .9f, (p, y) => Bench(p, y)); Posters(D, 2); Posters(D, 3); Put(2.0f, 1.9f, (p, y) => Lockers(p, y, 6), (g, a) => g.P(a).z < 12); Put(.5f, 1.4f, (p, y) => At(p, y, () => Cooler(V(0, 0, -.2f), 0))); Put(2.2f, 1.5f, (p, y) => At(p, y, () => DeskPile(V(0, 0, -.26f), 0, 3, 2)), (g, a) => g.P(a).z < 12); Boxes(D, 3);
            }
            if (office)
            {
                if (f is 8 or 9 or 11) { Reception(V(0, 0, 15.8f), 0, f == 11 ? "walnut" : "oakl"); OChair(V(.2f, 0, 16.55f), 170 + Rf(-40, 40)); } Put(1.0f, 1.4f, (p, y) => Copier(p, y)); for (int i = 0; i < 3; i++) { int o = Ri(-1, 4); D.Wall(.5f, 0, 1.4f, (p, y) => FileCab(p, y, o), null, .03f, true); }
                Put(1.0f, 1.9f, (p, y) => SteelCab(p, y, f % 2 == 0)); Put(1.3f, 1.2f, (p, y) => At(p, y, () => Trolley(V(0, 0, -.36f), Rf(-5, 5), 3))); Boxes(D, f == 10 ? 1 : 5); for (int i = 0; i < 2; i++) { int v = i; D.Wall(1.1f, 1.1f, 2.1f, (p, y) => Frame2(p + Up * 1.65f, y, .9f, .65f, v + f)); }
                if (f == 10) { Put(1.2f, 2.3f, (p, y) => Flags(p, y)); Plant(V(-3.9f, 0, 12.2f)); Plant(V(3.9f, 0, 12.2f)); Sofa(V(-4.6f, 0, 15.4f), 270, 3, "lBrown"); Sofa(V(4.6f, 0, 15.4f), 90, 2, "lBrown"); LowTable(V(-2.9f, 0, 15.4f), 90, 1.2f); } else { Put(2.0f, .9f, (p, y) => Bench(p, y, 1.8f, "walnut")); Put(.5f, 1.4f, (p, y) => At(p, y, () => Cooler(V(0, 0, -.2f), 0))); }
            }
            if (f == 1) CoreLobby(D); if (f == 2) { Put(2.0f, .9f, (p, y) => Bench(p, y)); Posters(D, 3); Boxes(D, 2); }
            I("cctv", V(-.9f, H, 20.4f), 0, () => Cctv(Vector3.zero), 0, 0, false);
        }
        // 1층 가운데 홀: 발전기금 판, 길찾기 기계
        static void CoreLobby(Dresser D)
        {
            HalfDoor();             k.RB("maroon", -4.60f, -4.46f, .75f, 3.35f, 22.1f, 25.7f, .02f); k.Img("donor", V(-4.457f, 2.12f, 23.9f), Vector3.forward, Up, 3.4f, 2.21f); D.WallAt(-4.6f, 23.9f, 3.9f, .6f, 3.4f, (p, y) => { }, .4f);
            foreach (var z in new[] { 22.3f, 23.9f, 25.5f }) Stanchion(V(-3.75f, 0, z)); Belt("navy", V(-3.75f, .93f, 22.3f), V(-3.75f, .93f, 23.9f)); Belt("navy", V(-3.75f, .93f, 23.9f), V(-3.75f, .93f, 25.5f)); Kiosk(V(7.4f, 0, 23.55f), 25);
            D.WallAt(-12.4f, 18.1f, 1.3f, 0, 1.2f, (p, y) => MovedBox(p, y, 0), 1); D.WallAt(-8.5f, 18.1f, 2.0f, 0, .9f, (p, y) => Bench(p, y, 1.8f, "walnut"), 1.5f); Plant(V(-5.4f, 0, 18.7f)); D.WallAt(7.0f, 18.1f, 1.9f, 1.0f, 2.2f, (p, y) => At(p, y, () => { for (int i = 0; i < 3; i++) Poster(V((i - 1) * .6f, 1.7f, 0), 0, (i * 3 + 1) % 8, .48f, .96f); }), 1);
        }
        static void Kiosk(Vector3 p, float yaw) => I("kiosk", p, yaw, () => { k.RBox("white", V(0, .97f, 0), V(.78f, 1.94f, .16f), .03f); k.Box("off", -.31f, .31f, .57f, 1.67f, -.0823f, -.0818f, "000010"); k.RBox("dgrey", V(0, .02f, 0), V(.9f, .04f, .5f), .01f); k.ColB(-.4f, .4f, 0, 1.94f, -.12f, .12f); });
        static void Reception(Vector3 p, float yaw, string m) => I("reception_" + m, p, yaw, () =>
        {
            B(m, -1.3f, 1.3f, .06f, 1.04f, -.06f, 0, .006f); B("dgrey", -1.27f, 1.27f, 0, .06f, -.04f, 0, .002f); foreach (int s in new[] { -1, 1 }) B(m, s > 0 ? 1.24f : -1.3f, s > 0 ? 1.3f : -1.24f, 0, 1.04f, 0, .62f, .006f); B("darkst", -1.36f, 1.36f, 1.04f, 1.075f, -.12f, .26f, .006f); B("cream", -1.24f, 1.24f, .70f, .73f, .0f, .62f, .004f); for (int i = 0; i < 5; i++) B("steel", -1.28f + i * .62f, -1.265f + i * .62f, .10f, 1.0f, -.064f, -.058f, .001f);
            Monitor(V(.35f, .73f, .22f), 180); Keyboard(V(.35f, .73f, .42f), 180); Phone(V(-.35f, .73f, .35f), 160); k.ColB(-1.36f, 1.36f, 0, 1.07f, -.12f, .1f); foreach (int s in new[] { -1, 1 }) k.ColB(s > 0 ? 1.2f : -1.3f, s > 0 ? 1.3f : -1.2f, 0, 1.07f, 0, .62f); k.ColB(-1.24f, 1.24f, .66f, .74f, 0, .62f);
        });
        // 액자 (글·얼굴 없음)
        static void Frame2(Vector3 p, float yaw, float w, float h, int v) => I($"frame_{F1(w)}_{F1(h)}_{v % 4}", p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 }) { B("walnut", s * w / 2 - .025f, s * w / 2 + .025f, -h / 2 - .025f, h / 2 + .025f, -.034f, 0, .006f); B("walnut", -w / 2, w / 2, s * h / 2 - .025f, s * h / 2 + .025f, -.034f, 0, .006f); } k.Box("cream", -w / 2, w / 2, -h / 2, h / 2, -.012f, 0, "000010"); string[] m = { "teal", "khaki", "navy", "maroon" };
            k.Box(m[v % 4], -w * .34f, w * .34f, -h * .32f, h * .05f, -.0128f, -.0125f, "000010"); k.Box("lgrey", -w * .34f, w * .34f, h * .05f, h * .32f, -.0128f, -.0125f, "000010"); k.Cyl2("ivory", V(w * .14f, h * .16f, -.0125f), Vector3.back, h * .07f, .0006f, 14); k.Box("glassD", -w / 2, w / 2, -h / 2, h / 2, -.0205f, -.020f, "000010");
        });
        static void Flags(Vector3 p, float yaw) => I("flags", p, yaw, () => { string[] m = { "cloth", "clothB" }; for (int i = 0; i < 2; i++) { float x = (i - .5f) * .55f; k.Lathe("walnut", V(x, 0, -.32f), 14, P(0, 0), P(.16f, 0), P(.16f, .03f), P(.05f, .06f), P(.03f, .12f), P(0, .12f)); k.Tube("gold", .012f, 8, 1, V(x, .05f, -.32f), V(x, 2.15f, -.32f)); k.Lathe("gold", V(x, 2.15f, -.32f), 10, P(0, 0), P(.03f, .03f), P(0, .10f)); k.Curtain(m[i], V(x - .02f, 0, -.32f), V(x + .30f, 0, -.30f), 1.05f, 2.08f, .11f, .030f); } k.ColB(-.45f, .45f, 0, 1.8f, -.48f, -.16f); });
        static void Suitcase(Vector3 p, float yaw, int i)
        {
            string m = new[] { "navy", "maroon", "dgrey", "teal" }[i % 4]; float h = i % 2 == 0 ? .58f : .68f; I($"suitcase_{m}_{F1(h)}", p, yaw, () =>
            {
                k.RBox(m, V(0, .05f + h / 2, 0), V(.40f, h, .24f), .035f); for (int q = -1; q <= 1; q++) B(m, q * .12f - .02f, q * .12f + .02f, .12f, h - .04f, -.128f, -.118f, .004f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Cyl2("rubber", V(a * .16f - .012f, .025f, b * .08f), V(1, 0, 0), .025f, .024f, 8);
                k.Tube("steel", .006f, 5, 1, V(-.08f, h + .04f, .09f), V(-.08f, h + .34f, .09f), V(.08f, h + .34f, .09f), V(.08f, h + .04f, .09f)); B("rubber", -.09f, .09f, h + .325f, h + .355f, .075f, .105f, .006f); k.ColB(-.2f, .2f, 0, h + .05f, -.12f, .12f);
            });
        }
        // 건축과 모형: 하얀 폼보드 도시
        static void ModelCity(Vector3 p, float yaw) => I("modelcity", p, yaw, () =>
        {
            B("ply", -.62f, .62f, 0, .018f, -.28f, .28f, .003f); var q = new System.Random(5); for (int i = 0; i < 9; i++) for (int j = 0; j < 4; j++) { if (i is 3 or 4 or 5 && j is 1 or 2) continue; float h = .03f + (float)q.NextDouble() * .12f, w = .05f + (float)q.NextDouble() * .05f, x = -.53f + i * .128f, z = -.23f + j * .145f; k.Box("cardW", x - w / 2, x + w / 2, .018f, .018f + h, z - .04f, z + .04f, "110111"); }
            foreach (var (a, b, h) in new[] { (-.17f, .17f, .10f), (-.05f, .05f, .27f), (-.20f, -.13f, .13f), (.13f, .20f, .13f) }) k.Box("white", a, b, .018f, h, -.06f, .04f, "110111");
        });
        static void RollBin(Vector3 p, float yaw) => I("rollbin", p, yaw, () => { k.Lathe("dgrey", Vector3.zero, 14, P(0, .004f), P(.17f, .004f), P(.19f, .55f), P(.178f, .55f), P(.16f, .02f)); var q = new System.Random(3); for (int i = 0; i < 9; i++) { float a = i * .7f, r = .03f + (i % 3) * .045f, t = .9f + (float)q.NextDouble() * .4f; var b = V(Mathf.Cos(a) * r, .03f, Mathf.Sin(a) * r); k.Tube(i % 3 == 0 ? "cardW" : i % 3 == 1 ? "paper1" : "card", .022f + (i % 2) * .008f, 8, 1, b, b + V(Mathf.Cos(a) * .10f, t, Mathf.Sin(a) * .10f)); } k.ColB(-.18f, .18f, 0, .9f, -.18f, .18f); });
        static void WheelChair(Vector3 p, float yaw) => I("wheelchair", p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * .27f; var c = new List<Vector3>(); for (int i = 0; i <= 20; i++) c.Add(V(x + s * .03f, .30f + Mathf.Sin(i * .314159f) * .29f, .10f + Mathf.Cos(i * .314159f) * .29f)); k.Sweep("rubber", K2.Circle(.014f, 6), c); for (int i = 0; i < 8; i++) { float a = i * .7854f; k.Tube("steel", .0025f, 4, 1, V(x + s * .03f, .30f, .10f), V(x + s * .03f, .30f + Mathf.Sin(a) * .28f, .10f + Mathf.Cos(a) * .28f)); }
                k.Cyl2("rubber", V(x - .014f, .08f, -.34f), Vector3.right, .08f, .028f, 12); k.Tube("steel", .011f, 6, 1, V(x, .92f, .34f), V(x, .88f, .22f), V(x, .48f, .20f), V(x, .46f, -.24f), V(x, .12f, -.34f), V(x * .6f, .10f, -.46f)); k.Tube("steel", .011f, 6, 1, V(x, .66f, .20f), V(x, .66f, -.18f), V(x, .46f, -.20f)); B("lBlack", x - .025f, x + .025f, .665f, .695f, -.14f, .16f, .008f); B("dark", x * .6f - .07f, x * .6f + .07f, .085f, .10f, -.52f, -.38f, .003f); k.Tube("rubber", .015f, 6, 1, V(x, .92f, .34f), V(x, .925f, .42f));
            }
            B("lNavy", -.25f, .25f, .455f, .485f, -.24f, .18f, .008f); At(V(0, .70f, .205f), 0, () => k.RBox("lNavy", Vector3.zero, V(.50f, .40f, .025f), .008f), 4); k.ColB(-.3f, .3f, 0, .9f, -.45f, .4f);
        });
        // 이동 침대 (길이 z)
        static void Gurney(Vector3 p, float yaw) => I("gurney", p, yaw, () =>
        {
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Cyl2("rubber", V(a * .26f - .015f, .07f, b * .72f), Vector3.right, .07f, .03f, 10); k.Tube("steel", .014f, 6, 1, V(a * .26f, .10f, b * .72f), V(a * .26f, .30f, b * .70f), V(a * .24f, .60f, b * .30f)); }
            foreach (int a in new[] { -1, 1 }) { k.Tube("steel", .016f, 6, 1, V(a * .29f, .62f, -.95f), V(a * .29f, .62f, .95f)); k.Tube("steel", .009f, 5, 1, V(a * .31f, .64f, -.5f), V(a * .31f, .86f, -.45f), V(a * .31f, .86f, .45f), V(a * .31f, .64f, .5f)); }
            B("steel", -.29f, .29f, .60f, .63f, -.95f, .95f, .004f); k.RBox("lGrey", V(0, .68f, 0), V(.58f, .09f, 1.88f), .03f); k.RBox("cloth", V(0, .735f, -.2f), V(.60f, .03f, 1.35f), .012f); k.RBox("cloth", V(.02f, .77f, .72f), V(.44f, .10f, .30f), .045f); k.ColB(-.32f, .32f, 0, .8f, -.97f, .97f);
        });
        static void TrayCart(Vector3 p, float yaw) => I("traycart", p, yaw, () =>
        {
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Cyl2("rubber", V(a * .36f - .015f, .05f, b * .22f), Vector3.right, .05f, .03f, 10); B("steel", a * .38f - .012f, a * .38f + .012f, .09f, 1.50f, b * .25f - .012f, b * .25f + .012f, .002f); }
            for (int i = 0; i < 9; i++) { float y = .22f + i * .14f; foreach (int a in new[] { -1, 1 }) B("steel", a * .365f - .012f, a * .365f + .012f, y, y + .006f, -.24f, .24f, .001f); if (i % 4 != 2) B(i % 3 == 0 ? "plasticG" : "lgrey", -.36f, .36f, y + .008f, y + .022f, -.23f, .23f, .004f); } B("steel", -.39f, .39f, 1.49f, 1.51f, -.26f, .26f, .003f); k.ColB(-.39f, .39f, 0, 1.5f, -.26f, .26f);
        });

        // ── 지하 상가 ──
        static void DressB1W(HallDef h, List<Seg> S, Dresser D)
        {
            float H = h.st.H; foreach (var z in new[] { 7.2f, 12.8f }) SqCol(V(-42.5f, 0, z), .62f, H, h.st);
            // 지하 통로 셔터(닫힘)와 안내
            D.WallAt(-46.4f, 12f, 6.6f, 0, 2.6f, (p, y) => At(p, y, () => { Shutter(6.0f, 2.35f, 0); Sig(0, 10, 4, 2, V(-1.4f, 1.55f, -.03f), 0, .95f); AFrame(V(1.3f, 0, -1.0f), 12, "nogo"); Carton(V(2.5f, 0, -.5f), 14); }), 1);
            D.WallAt(-46.4f, 5.6f, 1.2f, 0, 1.9f, (p, y) => Vending(p, y, 0, true), 1.2f); D.WallAt(-46.4f, 6.9f, 1.2f, 0, 1.9f, (p, y) => Vending(p, y, 1), 1.2f); Lit(V(-45.2f, 1.25f, 5.6f), C(.72f, .86f, 1f), 2.6f, 9); D.WallAt(-42.5f, 3.6f, 1.4f, 0, 1.0f, (p, y) => Recycle(p, y), 2);
            D.WallAt(-38.6f, 5.6f, 2.1f, .6f, 2.65f, (p, y) => At(p, y, () => { k.RB("blue", -.78f, .78f, .78f, 2.62f, -.05f, 0, .01f); k.Img("directory", V(0, 1.70f, -.052f), Vector3.right, Up, 1.34f, 1.787f); }), 1); D.WallAt(-38.6f, 15.5f, 2.7f, 1.0f, 2.4f, (p, y) => Board(p + Up * 1.72f, y, 2.5f, 1.14f), 2); D.WallAt(-38.6f, 18.6f, 2.0f, 0, .9f, (p, y) => Bench(p, y), 1);
            D.WallAt(-42.5f, 20.4f, 4.4f, 0, 1.6f, (p, y) => At(p, y, () => { DeskPile(V(-1.2f, 0, -.28f), 0, 3, 3); ChairStack(V(.5f, 0, -.35f), 10, 6); MovedBox(V(1.5f, 0, 0), 0, 0); }), 1); Exit(V(-41f, H - .38f, 10), 90, true, .9f); Exit(V(-25f, H - .38f, 10), 90, true, .9f);
            D.WallAt(-46.4f, 17.6f, 1.0f, 1, 2.3f, (p, y) => FloorNo(0, p + Up * 1.72f, y, .85f), 1); Fire(D, -14.8f, 8.6f); D.WallAt(-24.8f, 11.4f, 1.0f, 1.2f, 2.0f, (p, y) => Evac(p + Up * 1.62f, y, 0), 3); Posters(D, 2); Posters(D, 2); Posters(D, 1); Boxes(D, 4, (g, a) => Mathf.Abs(g.n.z) > .9f); Sig(0, 14, 4, 2, V(-19.8f, 1.5f, 11.44f), 0, 1.1f);
            for (int i = 0; i < 3; i++) Mess(V(-43 + i * 11, 0, 10), 1.6f, 1.0f, 10); I("trayfall", V(-33.5f, .02f, 9.4f), 24, () => B("orange", -.2f, .2f, 0, .016f, -.15f, .15f, .006f), 0, 0, false);
        }
        static void SqCol(Vector3 p, float w, float H, Style st) => At(p, 0, () => { float a = w / 2, d = st.dado; k.RB(st.wall, -a, a, d, H, -a, a, .015f); if (d > 0) { k.RB(st.lo, -a - .012f, a + .012f, 0, d, -a - .012f, a + .012f, .015f); if (st.rail != null) k.RB(st.rail, -a - .03f, a + .03f, d - .04f, d + .04f, -a - .03f, a + .03f, .008f); } k.RB("rubW", -a - .022f, a + .022f, 0, .10f, -a - .022f, a + .022f, .004f); k.ColB(-a, a, 0, H, -a, a); });

        // ── 6층 ──
        static void DressGlass(HallDef h, List<Seg> S, Dresser D)
        {
            float s = h.id == "G6W" ? -1 : 1, H = h.st.H; for (int i = 0; i < 5; i++) { float x = s * (17.5f + i * 6.1f); if (i % 2 == 0) Bench(V(x, 0, 15.62f), 0, 1.8f, "walnut"); else Plant(V(x, 0, 15.3f)); }
            Exit(V(s * 43.5f, H - .40f, 14), s < 0 ? 270 : 90, true, .8f); Exit(V(s * 15.6f, H - .40f, 14), s < 0 ? 90 : 270, true, .6f); MovedBox(V(s * 26.6f, 0, 15.55f), 0, 0); Trolley(V(s * 38.6f, 0, 15.2f), 4, 2); for (int i = 0; i < 4; i++) Mess(V(s * Rf(16, 44), 0, 14 + Rf(-.9f, .7f)), .9f, .7f, 5);
            HangSign(V(s * 24, H - .42f, 14), s < 0 ? 270 : 90, s < 0 ? (0, 6) : (4, 6), s < 0 ? (4, 5) : (0, 5));
        }
        static void DressFoyer(HallDef h, List<Seg> S, Dresser D)
        {
            bool W = h.id == "W6"; float s = W ? -1 : 1, H = h.st.H; foreach (var x in new[] { 52.9f, 63.4f }) RCol(V(s * x, 0, 14.0f), .30f, H); D.WallAt(s * 63.4f, 11.6f, 1.0f, 1.1f, 2.3f, (p, y) => FloorNo(6, p + Up * 1.72f, y, .85f), 3);
            D.WallAt(s * 53.4f, 11.6f, 2.4f, 0, 1.1f, (p, y) => At(p, y, () => { FoldTable(V(0, 0, -.45f), 180, 1.8f, .6f, "oakl"); k.Curtain(W ? "clothB" : "clothR", V(-.9f, 0, -.76f), V(.9f, 0, -.76f), .05f, .72f, .12f, .02f); Papers(V(.1f, .735f, -.45f), 6, .6f, .2f); Cup(V(-.6f, .735f, -.4f)); Binders(V(.6f, .735f, -.30f), 0, 4); }), 2.5f);
            Fire(D, s * 66.4f, 11.6f); Sofa(V(s * 46.62f, 0, 19.2f), W ? 90 : 270, 3, "lNavy"); LowTable(V(s * 47.95f, 0, 19.2f), 90, 1.1f); Plant(V(s * 47.2f, 0, 21.6f)); for (int i = 0; i < 3; i++) Banner(V(s * (49.6f + i * 1.15f), 0, 15.95f), Rf(-9, 9), (i * 2 + (W ? 1 : 4)) % 8); D.Wall(1.1f, 1.2f, 2.0f, (p, y) => Evac(p + Up * 1.62f, y, 6));
            for (int i = 0; i < 4; i++) Stanchion(V(s * (55.4f + i * 1.3f), 0, 13.6f)); for (int i = 0; i < 3; i++) Belt(W ? "navy" : "maroon", V(s * (55.4f + i * 1.3f), .93f, 13.6f), V(s * (56.7f + i * 1.3f), .93f, 13.6f)); Boxes(D, 3); Posters(D, 2); Exit(V(s * 62.5f, H - .40f, 13.0f), 0, true, .9f); Exit(V(s * 48.0f, H - .4f, 14.0f), s < 0 ? 90 : 270, true, .7f);
            I("cctv", V(s * 50.5f, H, 12.4f), 0, () => Cctv(Vector3.zero), 0, 0, false); if (!W) AFrame(V(60.2f, 0, 13.8f), -20, "nogoE"); Mess(V(s * 56, 0, 14.6f), 2.2f, 1.0f, 12);
        }
        static void RCol(Vector3 p, float r, float H) => I($"rcol_{F1(r)}_{F1(H)}", p, 0, () => { k.Lathe("column", Vector3.zero, 20, P(r + .06f, 0), P(r + .07f, .02f), P(r + .07f, .14f), P(r + .02f, .18f), P(r, .20f), P(r, H - .20f), P(r + .02f, H - .18f), P(r + .10f, H - .04f), P(r + .10f, H)); foreach (var y in new[] { .20f, H - .24f }) k.Lathe("gold", V(0, y, 0), 20, P(r + .004f, 0), P(r + .006f, .012f), P(r + .004f, .024f)); k.ColB(-r * .85f, r * .85f, 0, H, -r * .85f, r * .85f); });
        static void DressSky(HallDef h, List<Seg> S, Dresser D)
        {
            float H = h.st.H; foreach (var x in new[] { -9.1f, -4.6f, 4.6f, 9.1f }) foreach (var z in new[] { 11.3f, 16.9f }) if (!(x > 9 && z > 15)) RCol(V(x, 0, z), .30f, H); FloorNo(6, V(-9.15f, 1.75f, 20.9f), 0, .85f); D.WallAt(-9.15f, 20.9f, 1.0f, 1.2f, 2.3f, (p, y) => { }, .4f); FlagSign(V(9.1f, 2.28f, 18.75f), 90, 6); Exit(V(-6.9f, H - .40f, 19.0f), 0, true, .8f); Exit(V(0, H - .40f, 14), 90, true, .5f);
            ArcSofa("lNavy", V(-6.9f, 0, 17.6f), 4, 3.3f, 5.2f); ArcSofa("lOrange", V(1.4f, 0, 9.7f), 172, 3.0f, 5.0f); /* 605호 문(x 6.7) 앞을 막지 않게 문 사이 빈 벽 앞으로 */ LowTable(V(-6.9f, 0, 16.0f), 3, 1.2f); Cup(V(-6.7f, .43f, 16.0f)); Reception(V(0, 0, 18.4f), 0, "walnut"); OChair(V(.3f, 0, 19.15f), 200, "lBlack"); foreach (var p in new[] { V(-12.8f, 0, 9.3f), V(12.8f, 0, 9.3f), V(-12.8f, 0, 20.2f), V(3.9f, 0, 27.3f) }) Plant(p);
            At(V(0, 0, 27.55f), 0, () => { Sofa(V(-1.4f, 0, .05f), 0, 3, "lBrown"); LowTable(V(-1.4f, 0, -1.4f), 4); }); D.WallAt(-13.4f, 18.4f, 2.6f, 1.0f, 2.4f, (p, y) => Board(p + Up * 1.75f, y, 2.4f, 1.1f), 1.5f); D.WallAt(13.4f, 10.2f, 1.3f, 0, 1.0f, (p, y) => MovedBox(p, y, 3), 1); D.WallAt(13.4f, 17.0f, 1.2f, 0, 1.9f, (p, y) => Vending(p, y, 0), .8f); Fire(D, -13.4f, 10.4f); Posters(D, 3);
            for (int i = 0; i < 4; i++) Banner(V(-2.4f + i * 1.6f, 0, 9.35f), 180 + Rf(-10, 10), i * 2 % 8); Mess(V(1.5f, 0, 14), 3.2f, 1.4f, 14); Boxes(D, 2); Sig(0, 6, 4, 1, V(-13.385f, 2.78f, 14), 270, 1.5f); Sig(4, 6, 4, 1, V(13.385f, 2.78f, 14), 90, 1.5f); I("cctv", V(-1.2f, H, 20.2f), 0, () => Cctv(Vector3.zero), 0, 0, false);
        }
        // ── 12층: 예배실 앞 ──
        static void DressTop(HallDef h, List<Seg> S, Dresser D)
        {
            float H = h.st.H; FloorNo(12, V(-9.15f, 1.75f, 20.9f), 0, .85f); D.WallAt(-9.15f, 20.9f, 1.0f, 1.2f, 2.3f, (p, y) => { }, .4f); Exit(V(-11.35f, H - .4f, 18.6f), 0, true, .8f); Sig(4, 14, 4, 2, V(1.9f, 1.72f, 16.115f), 180, .9f); D.WallAt(1.9f, 16.1f, 1.1f, 1.3f, 2.1f, (p, y) => { }, .3f);
            foreach (var x in new[] { -5.4f, 5.4f }) D.WallAt(x, 16.1f, 2.0f, 0, .9f, (p, y) => Bench(p, y, 1.8f, "walnut"), 1); foreach (var x in new[] { -2.4f, -8.6f, 8.6f }) Plant(V(x, 0, 16.6f)); D.WallAt(3.0f, 20.3f, 1.8f, 0, 1.3f, (p, y) => At(p, y, () => { Bookcase(V(-.42f, 0, 0), 0, 0, .8f, 1.2f, "walnut"); Bookcase(V(.42f, 0, 0), 0, 1, .8f, 1.2f, "walnut"); }), 1);
            D.WallAt(-12.2f, 16.1f, 1.4f, 0, .9f, (p, y) => MovedBox(p, y, 1), .8f); D.WallAt(5.6f, 20.3f, 1, 1.2f, 2, (p, y) => Evac(p + Up * 1.62f, y, 12), .8f); Fire(D, 12.2f, 16.1f); for (int i = 0; i < 2; i++) { int v = i + 1; D.WallAt(-6.5f - i * 1.3f, 16.1f, 1.0f, 1.2f, 2.1f, (p, y) => Frame2(p + Up * 1.7f, y, .9f, .65f, v), 1.5f); } Mess(V(0, 0, 18.2f), 3, 1.0f, 8); D.WallAt(-1.9f, 16.1f, .4f, 2.2f, 2.8f, (p, y) => Clock(p + Up * 2.5f, y, 3.35f), .6f); FlagSign(V(9.1f, 2.28f, 18.75f), 90, 6);
        }
    }
}
