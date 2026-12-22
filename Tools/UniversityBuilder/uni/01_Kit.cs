using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 공용 재질과 소품. 치수는 실제 물건 크기(m). 시안의 Set.cs 를 게임용으로 옮긴 것
namespace HanulBuild
{
    public static partial class Uni
    {
        public static K2 k; const bool Day = false, Pow = false, Dark = true;
        static Vector3 V(float x, float y, float z) => new(x, y, z); static Vector2 P(float x, float y) => new(x, y); static float Rf(float a, float b) => k.Rf(a, b); static bool Ch(float p) => k.R.NextDouble() < p; static int Ri(int n) => k.R.Next(n); static int Ri(int a, int b) => k.R.Next(a, b);
        static void At(Vector3 p, float yaw, Action a, float pitch = 0, float roll = 0) => k.At(p, yaw, a, pitch, roll);
        // 되풀이 물건 하나 놓기. key 가 같으면 모양이 같아야 한다 (모양이 다르면 key 를 다르게)
        static void I(string key, Vector3 p, float yaw, Action a, float pitch = 0, float roll = 0, bool col = true, string name = null, Action<GameObject> then = null) => k.Inst(key, p, yaw, a, pitch, roll, 1, col, name, then);
        static Color C(float r, float g, float b, float i = 1) => new(r * i, g * i, b * i);
        static string F1(float v) => Mathf.RoundToInt(v * 100).ToString();

        // ── 무늬 불러오기 설정 ──
        public static string TexImport()
        {
            int n = 0; AssetDatabase.Refresh(); foreach (var f in Directory.GetFiles(K2.TexDir).Where(q => !q.EndsWith(".meta")))
            {
                var p = f.Replace('\\', '/'); var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (!ti) continue; var b = Path.GetFileNameWithoutExtension(p); bool nm = b.EndsWith("_n"), mk = b.EndsWith("_m"), pic = !File.Exists(K2.TexDir + b[..^2] + "_n.jpg") && !File.Exists(K2.TexDir + b[..^2] + "_m.png") && !nm && !mk;
                var want = nm ? TextureImporterType.NormalMap : TextureImporterType.Default; bool alpha = p.EndsWith(".png"); var wrap = pic && b != "tape_c" && b != "books_c" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; int an = pic ? 4 : 8;
                if (ti.textureType == want && ti.sRGBTexture == (!nm && !mk) && ti.anisoLevel == an && ti.wrapMode == wrap && ti.maxTextureSize == 2048) continue;
                ti.textureType = want; if (!nm) ti.sRGBTexture = !mk; ti.anisoLevel = an; ti.wrapMode = wrap; ti.maxTextureSize = 2048; ti.mipmapEnabled = true; ti.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; ti.alphaIsTransparency = alpha && !mk; ti.textureCompression = TextureImporterCompression.Compressed; ti.SaveAndReimport(); n++;
            }
            return n + " 장 설정";
        }

        // ── 재질 ──
        static bool matsDone;
        public static void Mats()
        {
            if (matsDone) return; matsDone = true; K2.Mats.Clear(); AssetDatabase.StartAssetEditing(); try
            {
                // 돌
                K2.Mt("grout", null, 1, 128, 124, 116, .12f); K2.Mt("floor", "gr_floor", 1.15f, 236, 236, 236, 1.02f); K2.Mt("floorB", "gr_floor", 1.15f, 226, 226, 227, 1.0f); K2.Mt("band", "gr_orange", 1.15f, 214, 214, 222, 1.0f); K2.Mt("wall", "gr_wall", 1.2f, 250, 251, 252, .62f); K2.Mt("wallB", "gr_wall", 1.2f, 240, 242, 245, .60f); K2.Mt("pink", "gr_pink", 1.2f, 238, 234, 230, .45f); K2.Mt("column", "gr_grey", 1.3f, 255, 255, 252, 1.0f); K2.Mt("darkst", "gr_dark", 1.2f, 250, 250, 250, .93f); K2.Mt("stone", "gr_wall", 1.4f, 196, 192, 184, .45f);
                K2.Mt("terrazzo", "terrazzo", .78f, 236, 234, 228, 1.08f, 0, .6f); K2.Mt("tzz", "terrazzo", .95f, 226, 222, 212, 1.08f, 0, .4f); K2.Mt("tzB", "terrazzo", .95f, 150, 142, 130, 1.08f, 0, .4f); K2.Mt("oldtile", "oldtile", .8f, 200, 198, 190, .9f, 0, .9f); K2.Mt("brick", "brick", 1.6f, 235, 232, 228, 1, 0, 1); K2.Mt("btile", "btile", 1.6f, 232, 232, 230, 1, 0, .9f);
                // 벽·천장·바닥
                K2.Mt("plaster", "plaster", 2.6f, 224, 222, 216, .75f, 0, .55f); K2.Mt("wallP", "plaster", 2.4f, 222, 217, 204, .8f, 0, .5f); K2.Mt("dadoP", "paint", 1.5f, 126, 140, 138, .95f, 0, .5f); K2.Mt("dadoB", "paint", 1.5f, 112, 128, 146, .95f, 0, .5f); K2.Mt("dadoC", "paint", 1.5f, 176, 166, 146, .95f, 0, .5f); K2.Mt("white", "paint", 1.4f, 226, 226, 222, .85f); K2.Mt("ceilp", "paint", 2.2f, 240, 239, 235, .35f, 0, .12f); K2.Mt("ctile", "ctile", 2.4f, 250, 250, 250, 1, 0, .9f); K2.Mt("vinyl", "vinyl", 1.8f, 250, 250, 250, 1, 0, .8f); K2.Mt("vinylG", "vinyl", 1.8f, 206, 220, 214, 1, 0, .8f); K2.Mt("vinylB", "vinyl", 1.8f, 190, 204, 224, 1, 0, .8f);
                K2.Mt("wtile", "wtile", 1.2f, 250, 250, 250, 1, 0, .8f); K2.Mt("ftile", "ftile", 1.0f, 250, 250, 250, 1, 0, .9f); K2.Mt("perf", "perf", .256f, 240, 240, 240, 1, 0, .9f); K2.Mt("tex", "textile", .6f, 236, 235, 230, 1, 0, .8f); K2.Mt("conc", "plaster", 3.0f, 132, 130, 126, .9f, 0, .9f); K2.Mt("concD", "plaster", 2.6f, 84, 83, 80, .8f, 0, 1);
                K2.Mt("carpG", "carpet", .9f, 84, 88, 94, .8f, 0, 1); K2.Mt("carpB", "carpet", .9f, 46, 62, 96, .8f, 0, 1); K2.Mt("carpR", "carpet", .9f, 110, 34, 38, .8f, 0, 1); K2.Mt("mat", "carpet", .5f, 40, 42, 46, .5f, 0, 1.2f); K2.Mt("turf", "carpetg", 1, 220, 220, 220, .8f);
                // 칠·쇠·나무·가죽·천
                foreach (var (n, r, g, b, s) in new[] { ("grey", 128, 132, 136, .95f), ("dgrey", 58, 60, 64, 1f), ("dark", 26, 27, 29, 1f), ("cream", 222, 212, 190, 1f), ("cyan", 30, 172, 206, 1.05f), ("blue", 30, 100, 166, 1.05f), ("navy", 26, 48, 92, 1.05f), ("maroon", 118, 20, 34, 1.1f), ("orange", 232, 104, 30, 1.05f), ("yellow", 238, 190, 44, 1.05f), ("green", 60, 150, 70, 1.05f), ("red", 190, 34, 28, 1.15f), ("plasticG", 120, 124, 126, .9f), ("plg", 112, 110, 106, .95f), ("stub", 92, 104, 112, 1.05f), ("rubW", 38, 38, 40, .8f), ("ivory", 214, 206, 188, 1.0f), ("teal", 40, 110, 112, 1.0f), ("lgrey", 176, 180, 182, 1.0f), ("cabG", 148, 156, 152, 1.0f), ("cabB", 92, 116, 140, 1.0f), ("chalkG", 38, 72, 58, .7f) }) K2.Mt(n, "paint", 1.3f, r, g, b, s);
                K2.Mt("rubber", "paint", .7f, 34, 34, 36, .6f); K2.Mt("gold", "brushed", .8f, 158, 118, 60, 1.1f, 1, .4f); K2.Mt("goldD", "brushed", .8f, 128, 98, 52, 1.0f, 1, .5f); K2.Mt("steel", "brushed", .6f, 186, 188, 190, 1.15f, 1, .5f); K2.Mt("chrome", null, 1, 210, 212, 214, .93f, 1); K2.Mt("iron", "brushed", .6f, 92, 94, 98, .95f, 1, .7f); K2.Mt("refl", null, 1, 210, 214, 216, .85f, .6f); K2.Mt("shut", "shutter", 1.2f, 168, 172, 174, 1.1f, .5f, 1);
                foreach (var (n, sz, r, g, b, s) in new[] { ("maple", 1.3f, 206, 168, 120, 1.9f), ("redwood", 1.4f, 138, 70, 40, 2.1f), ("walnut", 1.4f, 92, 62, 44, 1.9f), ("oakl", 1.4f, 190, 160, 124, 1.9f), ("orwood", 1.6f, 176, 92, 50, 2f), ("doorW", 1.3f, 158, 98, 58, 1.9f), ("ply", 1.2f, 206, 164, 108, 1.8f), ("plyW", 1.4f, 214, 204, 188, 1.7f), ("woodfl", 1.8f, 176, 126, 78, 2.1f) }) K2.Mt(n, "oak", sz, r, g, b, s, 0, .6f);
                foreach (var (n, r, g, b) in new[] { ("lOrange", 224, 92, 34), ("lLime", 196, 190, 74), ("lNavy", 44, 74, 124), ("lDark", 46, 56, 64), ("lBlack", 30, 30, 32), ("lBrown", 92, 54, 34), ("lRed", 150, 36, 36), ("lGrey", 120, 122, 124) }) K2.Mt(n, "leather", .45f, r, g, b, 1.25f, 0, .8f);
                K2.Mt("cloth", "jersey", .5f, 206, 204, 198, .7f, 0, 1f); K2.Mt("clothB", "jersey", .5f, 62, 78, 110, .7f, 0, 1f); K2.Mt("clothG", "jersey", .5f, 92, 98, 96, .7f, 0, 1f); K2.Mt("clothR", "jersey", .5f, 140, 46, 44, .7f, 0, 1f); K2.Mt("clothK", "jersey", .5f, 40, 42, 46, .7f, 0, 1f); K2.Mt("khaki", "jersey", .5f, 96, 98, 70, .7f, 0, 1f); K2.Mt("card", "fleece", .9f, 176, 136, 92, .35f, 0, .3f); K2.Mt("cardW", "fleece", .9f, 214, 208, 196, .35f, 0, .3f); K2.Mt("seatb", "seatb", .5f, 235, 235, 235, .9f, 0, .8f); K2.Mt("curt", "jersey", .35f, 150, 138, 112, .6f, 0, 1); K2.Mt("curtR", "fleece", .5f, 120, 22, 30, .7f, 0, .5f); K2.Mt("cork", "carpet", .5f, 176, 132, 88, .5f, 0, .6f);
                K2.Mt("paper1", null, 1, 232, 231, 226, .12f); K2.Mt("off", null, 1, 10, 11, 13, .93f); K2.Mt("gi", null, 1, 8, 10, 12, .3f); K2.Mt("black", null, 1, 1, 1, 1, 0); K2.Mt("porc", null, 1, 236, 236, 232, .90f); K2.Mt("lens", null, 1, 235, 236, 234, .75f); K2.Mt("mirror", null, 1, 226, 230, 232, .97f, 1);
                // 불빛 (꺼진 것은 lens/off, 켜진 것은 *On)
                Color w = C(1, .975f, .93f); K2.Mt("lamp", null, 1, 236, 236, 230, .4f); K2.Mt("lampOn", null, 1, 240, 240, 236, .4f, 0, 1, w * 9); K2.Mt("panel", null, 1, 232, 232, 228, .3f); K2.Mt("cove", null, 1, 236, 232, 220, .3f); K2.Mt("tubeOn", null, 1, 240, 244, 250, .5f, 0, 1, C(.84f, .94f, 1f, 9)); K2.Mt("ledG", null, 1, 20, 60, 30, .5f, 0, 1, C(.1f, 1, .35f, 4)); K2.Mt("ledR", null, 1, 60, 10, 10, .5f, 0, 1, C(1, .06f, .03f, 5)); K2.Mt("ledA", null, 1, 60, 40, 10, .5f, 0, 1, C(1, .5f, .06f, 4));
                foreach (var m in new[] { "ledG", "ledR", "ledA" }) K2.Mats[m].globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                // 창: 안개 낀 밤(밖은 안 보임). night = 남쪽(달 쪽), nightN = 북쪽, nightD = 아주 어둠
                foreach (var (n, i) in new[] { ("night", .34f), ("nightN", .16f), ("nightD", .05f) }) { var m = K2.Mt(n, null, 1, 8, 10, 14, .94f); m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(K2.TexDir + "frost_c.jpg")); m.SetColor("_EmissionColor", C(.40f, .60f, 1f, i)); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }
                K2.Mt("frost", "textile", .4f, 96, 106, 114, .9f, 0, .25f);
                // 그림
                Pic("firebox", .6f); Pic("exit", .5f, 2.2f); Pic("directory", .72f); Pic("donor", .7f); Pic("notice", .2f); Pic("posters", .5f); Pic("papers", .15f); Pic("tape", .55f); K2.Mats["tape"].SetFloat("_Cull", 0); Pic("board", .25f); Pic("nogo", .5f); Pic("burger", .6f); Pic("goods", .6f); Pic("banner", .4f); Pic("headrest", .3f); Pic("chalk", .12f); foreach (var s in new[] { "tv1", "tv2", "tv3", "kiosk" }) { Pic(s, .88f); K2.Pic(s + "On", s, .88f, 1.1f); } foreach (var s in new[] { "sign_xr", "sign_3d", "sign_main", "sign_burger", "sign_cvs" }) Pic(s, .62f); if (File.Exists(K2.TexDir + "plates_c.jpg")) Pic("plates", .6f); if (File.Exists(K2.TexDir + "signs_c.jpg")) Pic("signs", .5f); if (File.Exists(K2.TexDir + "maps_c.jpg")) Pic("maps", .5f); K2.Mt("leafD", "fleece", .3f, 96, 88, 46, .5f, 0, .5f);
                var bk = K2.Mt("books", "books", 1, 250, 250, 250, .35f, 0, 1); bk.SetFloat("_Smoothness", .35f);
                K2.Glass("glass", 200, 216, 214, .06f, .97f); K2.Glass("glassD", 168, 190, 190, .16f, .96f); K2.Glass("shade", 60, 74, 78, .35f, .95f); K2.Glass("glassF", 190, 206, 206, .62f, .55f); K2.Stain("stain", "stain");
            }
            finally { AssetDatabase.StopAssetEditing(); }
            // 방 파일마다 따로 만든 재질: 이름이 Mats_ 로 시작하는 함수
            foreach (var f in typeof(Uni).GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Where(q => q.Name.StartsWith("Mats_")).OrderBy(q => q.Name)) f.Invoke(null, null);
        }
        static void Pic(string n, float sm, float emit = 0) => K2.Pic(n, n, sm, emit, false, C(.86f, .86f, .86f));

        // ── 굽는 빛 · 게임 표시 ── (지금 짓는 공간에 쌓아 두었다가 마무리할 때 만든다)
        public class LightRec { public Vector3 p; public Quaternion q; public Color c; public float i, range, spot, w, h; public string tag; }
        static List<LightRec> lights = new();
        // 구운 점 조명. i = 밝기, r = 닿는 거리
        static void Lit(Vector3 p, Color c, float i, float r) => lights.Add(new LightRec { p = k.M.MultiplyPoint3x4(p), q = Quaternion.identity, c = c, i = i, range = r });
        // 구운 네모 면 조명 (창으로 들어오는 하늘빛). dir = 빛이 나가는 쪽
        static void LitArea(Vector3 p, Vector3 dir, Vector3 up, float w, float h, Color c, float i, float r) => lights.Add(new LightRec { p = k.M.MultiplyPoint3x4(p), q = Quaternion.LookRotation(k.M.MultiplyVector(dir), k.M.MultiplyVector(up)), c = c, i = i, range = r, w = w, h = h });
        static void LitSpot(Vector3 p, Vector3 dir, Color c, float i, float r, float ang) => lights.Add(new LightRec { p = k.M.MultiplyPoint3x4(p), q = Quaternion.LookRotation(k.M.MultiplyVector(dir)), c = c, i = i, range = r, spot = ang });

        // ── 공용 부품 ──
        static void Exit(Vector3 p, float yaw, bool hang = false, float light = .9f)
        {
            At(p, yaw, () => { k.RBox("dgrey", V(0, 0, .035f), V(.62f, .27f, .07f), .012f); k.Img("exit", V(0, 0, -.001f), Vector3.right, Vector3.up, .575f, .23f); if (hang) foreach (int s in new[] { -1, 1 }) k.Tube("steel", .006f, 8, 1, V(s * .2f, .13f, .035f), V(s * .2f, .6f, .035f)); });
            if (light > 0 && !k.InProp) At(p, yaw, () => Lit(V(0, -.04f, -.34f), C(.16f, 1f, .46f), light, 9));
        }
        static void Down(Vector3 p, bool lit = false, float r = .075f) => At(p, 0, () => { k.Lathe("white", V(0, 0, 0), 14, P(r, -.003f), P(r * 1.28f, -.012f), P(r * 1.36f, .002f)); k.Lathe(lit ? "lampOn" : "lamp", V(0, -.004f, 0), 14, P(0, 0), P(r, 0)); });
        static void Sprinkler(Vector3 p) { k.LatheA("chrome", p, 7, 50, new[] { P(0, -.045f), P(.016f, -.042f), P(.005f, -.034f), P(.005f, -.012f), P(.030f, 0) }, 0, 358.9f); }
        static void Smoke(Vector3 p) { k.LatheA("white", p, 14, 50, new[] { P(0, -.045f), P(.030f, -.044f), P(.050f, -.026f), P(.054f, 0) }, 0, 358.9f); At(p + V(.04f, -.028f, 0), 0, () => k.Box("ledR", -.003f, .003f, -.002f, .002f, -.003f, .003f)); }
        static void Cctv(Vector3 p) { k.Lathe("white", p, 18, P(.0f, -.075f), P(.05f, -.07f), P(.07f, -.03f), P(.07f, 0)); k.Lathe("off", p + V(0, -.07f, 0), 16, P(0, -.042f), P(.030f, -.032f), P(.048f, .006f)); }
        static void Diffuser(Vector3 p, float w = .6f) => At(p, 0, () => { for (int i = 0; i < 3; i++) { float a = w / 2 - i * w * .15f, b = a - w * .10f; k.Frus("white", a, 0, b, .028f); } k.Box("white", -w * .06f, w * .06f, .006f, .010f, -w * .06f, w * .06f, "001000"); k.Box("dark", -w / 2, w / 2, .03f, .032f, -w / 2, w / 2, "001000"); });
        static void Sock(Vector3 p, float yaw, bool sw = false) => At(p, yaw, () => { k.RBox("white", V(0, 0, -.005f), V(sw ? .07f : .12f, .12f, .01f), .004f); if (sw) k.RBox("cream", V(0, 0, -.012f), V(.036f, .07f, .006f), .0015f); else foreach (int s in new[] { -1, 1 }) k.Cyl2("dark", V(s * .03f, 0, -.0102f), Vector3.back, .018f, .002f, 8); });
        static void Extinguisher(Vector3 p, float yaw = 0) => I("extinguisher", p, yaw, () => { k.Lathe("red", Vector3.zero, 18, P(0, 0), P(.074f, 0), P(.08f, .02f), P(.08f, .34f), P(.066f, .40f), P(.026f, .43f), P(.024f, .46f), P(0, .46f)); k.Cyl("steel", V(0, .46f, 0), .02f, .03f, 10); k.RBox("dark", V(.03f, .505f, 0), V(.13f, .014f, .022f), .004f); k.Bar("dark", V(-.01f, .485f, 0), V(.10f, .475f, 0), .018f, .01f); k.Tube("rubber", .009f, 6, 3, V(-.02f, .47f, 0), V(-.085f, .42f, .01f), V(-.095f, .25f, .02f), V(-.092f, .12f, .02f)); k.Lathe("white", V(0, .12f, 0), 18, P(.0806f, 0), P(.0806f, .16f)); });
        static void FireBox(Vector3 p, float yaw) => I("firebox", p, yaw, () => { k.RBox("red", V(0, 1.0f, -.07f), V(.75f, 1.15f, .16f), .01f); k.RBox("red", V(0, .98f, -.152f), V(.68f, 1.05f, .012f), .004f); k.RBox("chrome", V(.27f, 1.0f, -.165f), V(.03f, .10f, .02f)); k.Img("firebox", V(0, 1.18f, -.1585f), Vector3.right, Vector3.up, .46f, .20f); At(V(0, 1.68f, -.04f), 0, () => { k.Cyl2("red", Vector3.zero, Vector3.back, .055f, .05f, 14); k.Cyl2("ledR", V(0, 0, -.05f), Vector3.back, .03f, .03f, 12); }); k.ColB(-.38f, .38f, .42f, 1.58f, -.15f, .01f); });
        // 곡선 소파 (R 반지름 호)
        static void ArcSofa(string m, Vector3 p, float yaw, float L, float R) => I($"arcsofa_{m}_{F1(L)}_{F1(R)}", p, yaw, () =>
        {
            float a = L / R; int n = 14; var path = new List<Vector3>(); for (int i = 0; i <= n; i++) { float t = (.5f - i / (float)n) * a; path.Add(V(Mathf.Sin(t) * R, 0, R - Mathf.Cos(t) * R)); }
            Vector2[] seat = Sm(new[] { P(-.34f, .24f), P(-.385f, .31f), P(-.375f, .405f), P(-.31f, .452f), P(-.05f, .450f), P(.22f, .435f), P(.31f, .41f), P(.33f, .33f), P(.29f, .235f), P(0, .215f) }, 2); Vector2[] back = Sm(new[] { P(.09f, .40f), P(.15f, .56f), P(.235f, .73f), P(.29f, .795f), P(.36f, .80f), P(.405f, .74f), P(.375f, .55f), P(.335f, .38f), P(.22f, .30f) }, 2); k.Sweep(m, seat, path); k.Sweep(m, back, path);
            foreach (float u in new[] { -.42f, -.14f, .14f, .42f }) foreach (float z in new[] { -.26f, .24f }) { float t = u * a; var c = V(Mathf.Sin(t) * (R - z), .30f, R - Mathf.Cos(t) * (R - z)); var o = V(Mathf.Sin(t), 0, -Mathf.Cos(t)) * (z < 0 ? .05f : -.05f) * -1; k.Tube("chrome", .014f, 8, 1, c, V(c.x, 0, c.z) + o * -1f); k.Cyl("rubber", V(c.x, 0, c.z) - o, .018f, .012f, 8); }
            for (int i = 0; i < 4; i++) { float t = (.5f - (i + .5f) / 4f) * a; k.At(V(Mathf.Sin(t) * R, 0, R - Mathf.Cos(t) * R), -t * Mathf.Rad2Deg, () => k.ColB(-L / 8, L / 8, 0, .62f, -.36f, .38f)); }
        });
        static Vector2[] Sm(Vector2[] p, int sub = 4) { int n = p.Length; var o = new List<Vector2>(); for (int i = 0; i < n; i++) { Vector2 a = p[(i + n - 1) % n], b = p[i], c = p[(i + 1) % n], d = p[(i + 2) % n]; for (int s = 0; s < sub; s++) { float t = s / (float)sub; o.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); } } return o.ToArray(); }
        static void Banner(Vector3 p, float yaw, int i, bool fallen = false) => I("banner" + i, p, yaw, () => { float u = (i % 4) * .25f, v = 1 - (i / 4 + 1) * .5f; float e = .0015f; k.Img("posters", V(0, .92f, 0), Vector3.right, V(0, 1, .05f), .60f, 1.62f, u + e, v + e, u + .25f - e, v + .5f - e); k.Img("white", V(0, .92f, .003f), Vector3.left, V(0, 1, .05f), .60f, 1.62f); k.Tube("dgrey", .006f, 6, 1, V(-.29f, .10f, .02f), V(.0f, .95f, .12f), V(.29f, 1.74f, .06f)); k.Tube("dgrey", .006f, 6, 1, V(.29f, .10f, .02f), V(.0f, .95f, .12f), V(-.29f, 1.74f, .06f)); k.Tube("dgrey", .007f, 6, 1, V(-.28f, .012f, -.18f), V(0, .05f, .06f), V(.28f, .012f, -.18f)); k.Tube("dgrey", .007f, 6, 1, V(0, .05f, .06f), V(0, .012f, .42f)); }, fallen ? -86 : 0);
        static void Poster(Vector3 p, float yaw, int i, float w, float h, float roll = 0) => At(p, yaw, () => { float u = (i % 4) * .25f, v = 1 - (i / 4 + 1) * .5f, e = .0015f; k.Img("posters", V(0, 0, -.003f), Vector3.right, Vector3.up, w, h, u + e, v + e, u + .25f - e, v + .5f - e); }, 0, roll);
        static void Sheet(Vector3 p, float yaw, int i = -1, float s = 1) { if (i < 0) i = k.R.Next(4); At(p, yaw, () => { float u = (i % 2) * .5f, v = (i / 2) * .5f; k.Img("papers", V(0, .0022f, 0), Vector3.right, Vector3.forward, .21f * s, .297f * s, u, v, u + .5f, v + .5f); }); }
        // 흩어진 종이 한 무더기 (n 장, 반지름 r)
        static void Papers(Vector3 p, int n, float r, float rz = -1) { if (rz < 0) rz = r; for (int i = 0; i < n; i++) { float t = Rf(0, 6.28f), q = Mathf.Sqrt(Rf(0, 1)); Sheet(p + V(Mathf.Cos(t) * q * r, i * .0009f, Mathf.Sin(t) * q * rz), Rf(0, 360)); } }
        static void Stanchion(Vector3 p) => I("stanchion", p, 0, () => { k.Lathe("chrome", Vector3.zero, 16, P(.16f, 0), P(.165f, .012f), P(.05f, .032f), P(.022f, .06f), P(.022f, .9f), P(.034f, .905f), P(.034f, .955f), P(0, .99f)); k.ColB(-.05f, .05f, 0, .99f, -.05f, .05f); });
        static void Belt(string m, Vector3 a, Vector3 b, float sag = .05f, float h = .05f) { var pts = new List<Vector3>(); for (int i = 0; i <= 8; i++) { float t = i / 8f; pts.Add(Vector3.Lerp(a, b, t) - Vector3.up * sag * 4 * t * (1 - t)); } float L = (b - a).magnitude; for (int i = 0; i < 8; i++) { float u0 = i / 8f * L / .4f, u1 = (i + 1) / 8f * L / .4f; k.ImgQ(m, pts[i] - V(0, h / 2, 0), pts[i] + V(0, h / 2, 0), pts[i + 1] + V(0, h / 2, 0), pts[i + 1] - V(0, h / 2, 0), u0, u1); if (m != "tape") k.ImgQ(m, pts[i + 1] - V(0, h / 2, 0), pts[i + 1] + V(0, h / 2, 0), pts[i] + V(0, h / 2, 0), pts[i] - V(0, h / 2, 0), u1, u0); } }
        static void Carton(Vector3 p, float yaw, float w = .48f, float h = .34f, float d = .36f, bool open = false) => I($"carton_{F1(w)}_{F1(h)}_{F1(d)}{(open ? "o" : "")}", p, yaw, () => { k.RBox("card", V(0, h / 2, 0), V(w, h, d), .004f); k.Box("cream", -.025f, .025f, h, h + .0012f, -d / 2, d / 2, "000100"); k.Box("cream", -.025f, .025f, h - .06f, h, -d / 2 - .001f, d / 2 + .001f, "000011"); if (open) foreach (int s in new[] { -1, 1 }) At(V(0, h, s * d / 2), 0, () => k.Box("card", -w / 2, w / 2, -.002f, .002f, Mathf.Min(0, s * .17f), Mathf.Max(0, s * .17f)), s * 24); k.ColB(-w / 2, w / 2, 0, h, -d / 2, d / 2); });
        static void Tv(Vector3 p, float yaw, float w, float h, string pic, bool bracket = true) => I($"tv_{F1(w)}_{pic}{(bracket ? "b" : "")}", p, yaw, () => { k.RBox("dark", V(0, 0, .02f), V(w + .03f, h + .03f, .045f), .008f); if (pic == "off") k.Box("off", -w / 2, w / 2, -h / 2, h / 2, -.0036f, -.0035f, "000010"); else k.Img(pic, V(0, 0, -.0035f), Vector3.right, Vector3.up, w, h); if (bracket) k.RBox("dgrey", V(0, 0, .07f), V(.3f, .3f, .06f)); });
        static void Table(float w, float d, string top, float h = .74f) { k.RBox(top, V(0, h - .015f, 0), V(w, .03f, d), .006f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.RBox("iron", V(a * (w / 2 - .05f), (h - .03f) / 2, b * (d / 2 - .05f)), V(.035f, h - .03f, .035f), .003f); foreach (int b in new[] { -1, 1 }) k.RBox("iron", V(0, h - .06f, b * (d / 2 - .05f)), V(w - .1f, .05f, .02f), .003f); k.ColB(-w / 2, w / 2, h - .05f, h, -d / 2, d / 2); }
        // 회전의자(사무용)
        static void Chair(Vector3 p, float yaw, string m) => I("chair_" + m, p, yaw, () =>
        {
            k.RBox(m, V(0, .46f, 0), V(.46f, .075f, .45f), .035f, 2, V(0, .012f, 0)); At(V(0, .78f, .235f), 0, () => k.RBox(m, Vector3.zero, V(.44f, .46f, .05f), .024f, 2, V(0, 0, .014f)), 10); k.RBox("dark", V(0, .60f, .245f), V(.06f, .26f, .02f)); k.Cyl("dgrey", V(0, .12f, 0), .028f, .32f, 10); for (int i = 0; i < 5; i++) At(Vector3.zero, i * 72, () => { k.Bar("dark", V(0, .115f, .02f), V(0, .075f, .27f), .045f, .03f, .01f); k.Cyl2("rubber", V(-.018f, .03f, .28f), Vector3.right, .029f, .036f, 8); }); foreach (int s in new[] { -1, 1 }) { k.Tube("dark", .011f, 6, 2, V(s * .2f, .44f, .05f), V(s * .275f, .46f, .05f), V(s * .285f, .64f, .02f)); k.RBox("rubber", V(s * .285f, .655f, 0), V(.055f, .025f, .26f), .011f); } k.ColB(-.22f, .22f, 0, .5f, -.22f, .22f);
        });
        // 강의실 의자·책상
        static void SChair(Vector3 p, float yaw, float pitch = 0, float roll = 0) => I("schair", p, yaw, () =>
        {
            foreach (int s in new[] { -1, 1 }) { float x = s * .185f; k.Tube("stub", .0115f, 6, 1, V(x, .01f, -.19f), V(x, .41f, -.165f), V(x, .425f, -.14f), V(x, .425f, .13f), V(x, .40f, .155f), V(x, .01f, .21f)); k.Tube("stub", .0115f, 6, 1, V(x, .42f, .10f), V(x, .55f, .165f), V(x, .80f, .225f)); foreach (float z in new[] { -.19f, .21f }) k.Cyl("rubber", V(x, 0, z), .015f, .025f, 6); }
            foreach (float z in new[] { -.17f, .17f }) k.Tube("stub", .010f, 6, 1, V(-.185f, .20f, z), V(.185f, .20f, z)); k.RBox("ply", V(0, .444f, -.015f), V(.40f, .016f, .40f), .007f, 2, V(0, -.004f, 0), 3); At(V(0, .725f, .215f), 0, () => k.RBox("ply", Vector3.zero, V(.40f, .19f, .014f), .006f, 2, V(0, 0, .012f), 3), 14); k.ColB(-.2f, .2f, 0, .45f, -.2f, .22f);
        }, pitch, roll);
        static void SDesk(Vector3 p, float yaw, float pitch = 0) => I("sdesk", p, yaw, () =>
        {
            k.RBox("ply", V(0, .715f, 0), V(.65f, .022f, .45f), .006f); k.RBox("stub", V(0, .64f, .03f), V(.56f, .012f, .36f), .003f); k.RBox("stub", V(0, .67f, .205f), V(.56f, .08f, .012f), .003f); foreach (int s in new[] { -1, 1 }) { k.RBox("stub", V(s * .285f, .67f, .02f), V(.012f, .08f, .38f), .003f); foreach (int q in new[] { -1, 1 }) { k.Tube("stub", .013f, 6, 1, V(s * .285f, .70f, q * .18f), V(s * .285f, .02f, q * .19f)); k.Cyl("rubber", V(s * .285f, 0, q * .19f), .017f, .025f, 6); } k.Tube("stub", .011f, 6, 1, V(s * .285f, .14f, -.18f), V(s * .285f, .14f, .18f)); } k.ColB(-.325f, .325f, 0, .726f, -.225f, .225f);
        }, pitch);
        static void AFrame(Vector3 p, float yaw, string pic) => I("aframe_" + pic, p, yaw, () => { foreach (int s in new[] { -1, 1 }) At(V(0, 0, s * .20f), 0, () => { k.RBox("yellow", V(0, .50f, 0), V(.64f, 1.0f, .026f), .012f); k.Box("white", -.29f, .29f, .15f, .95f, s < 0 ? -.0145f : .0135f, s < 0 ? -.0135f : .0145f, s < 0 ? "000010" : "000001"); if (s < 0) k.Img(pic, V(0, .62f, -.0165f), Vector3.right, Vector3.up, .565f, .40f); foreach (int q in new[] { -1, 1 }) k.RBox("rubber", V(q * .25f, .015f, 0), V(.10f, .03f, .05f), .006f); }, -s * 10.5f); k.RBox("dark", V(0, .985f, 0), V(.30f, .03f, .07f), .010f); k.ColB(-.32f, .32f, 0, 1, -.22f, .22f); });
        static void Cooler(Vector3 p, float yaw) => I("cooler", p, yaw, () => { k.RBox("white", V(0, .62f, 0), V(.32f, 1.24f, .36f), .02f); k.RBox("dgrey", V(0, .92f, -.176f), V(.27f, .34f, .02f), .008f); k.RBox("off", V(0, 1.14f, -.181f), V(.27f, .07f, .006f), .002f); foreach (int s in new[] { -1, 1 }) k.Cyl2(s < 0 ? "red" : "blue", V(s * .06f, .99f, -.185f), Vector3.back, .017f, .03f, 10); k.RBox("steel", V(0, .755f, -.215f), V(.24f, .012f, .10f), .003f); k.RBox("plg", V(0, .30f, -.181f), V(.27f, .48f, .004f), .002f); k.Cyl("cream", V(.21f, .62f, -.08f), .034f, .14f, 12); });
        static void Plate(Vector3 p, float yaw, int i) => At(p, yaw, () => { const int nx = 8, ny = 16; float u = (i % nx) / (float)nx, v = 1 - (i / nx + 1) / (float)ny, e = .0004f; k.RBox("steel", V(0, 0, .002f), V(.335f, .172f, .012f), .003f); k.Img("plates", V(0, 0, -.0046f), Vector3.right, Vector3.up, .32f, .16f, u + e, v + e, u + 1f / nx - e, v + 1f / ny - e); });
        // 얼룩 (0 세로 물자국, 1 천장 물얼룩, 2 벽 때, 3 긁힘). 벽에서 4mm 띄운다
        static void Stain(Vector3 p, Vector3 right, Vector3 up, float w, float h, int i) { float u = (i % 2) * .5f, v = 1 - (i / 2 + 1) * .5f, e = .004f; k.Img("stain", p + Vector3.Cross(up.normalized, right.normalized) * .004f, right, up, w, h, u + e, v + e, u + .5f - e, v + .5f - e); }
        // 화분
        static void Plant(Vector3 p, float s = 1) => k.Inst("plant_dead", p, Rf(0, 360), () =>
        {
            k.Lathe("white", Vector3.zero, 22, P(0, 0), P(.21f, 0), P(.27f, .46f), P(.285f, .50f), P(.285f, .53f), P(.262f, .53f), P(.255f, .46f)); k.Lathe("mat", V(0, .455f, 0), 18, P(.26f, 0), P(0, .02f)); k.ColB(-.2f, .2f, 0, .9f, -.2f, .2f);
            for (int i = 0; i < 5; i++) { float a = Rf(0, 360), h = Rf(.7f, 1.25f); At(V(Rf(-.06f, .06f), .46f, Rf(-.06f, .06f)), a, () => { k.Tube("walnut", .011f, 6, 2, Vector3.zero, V(.03f, h * .5f, .05f), V(.02f, h, .16f)); for (int j = 0; j < 6; j++) Leaf(V(.024f, h * (.45f + j * .11f), .05f + j * .02f), j * 137 + i * 40, Rf(.26f, .42f)); }); }
        }, 0, 0, s);
        static void Leaf(Vector3 p, float yaw, float L) => At(p, yaw, () => { var q = new Vector3[5]; for (int i = 0; i < 5; i++) { float t = i / 4f; q[i] = V(0, L * (.35f * t - .85f * t * t), L * .8f * t); } for (int i = 0; i < 4; i++) { float wa = Mathf.Sin(Mathf.Clamp01(i / 4f + .08f) * 3.14f) * L * .17f, wb = Mathf.Sin(Mathf.Clamp01((i + 1) / 4f) * 3.14f) * L * .17f; foreach (int s in new[] { -1, 1 }) { Vector3 a = q[i], b = q[i + 1], c = b + V(s * wb, wb * .35f, 0), d = a + V(s * wa, wa * .35f, 0); if (s > 0) { k.Quad("leafD", a, b, c, d); k.Quad("leafD", d, c, b, a); } else { k.Quad("leafD", d, c, b, a); k.Quad("leafD", a, b, c, d); } } } });
    }
}
