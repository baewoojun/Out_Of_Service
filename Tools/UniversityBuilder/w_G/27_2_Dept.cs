using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 학과 사무실. 303 관광경영학과 = 아직 사람이 쓰던 그대로, 312 영미문화학과(좌우 반대) = 이삿짐 싸다 만 곳
namespace HanulBuild
{
    public static partial class Uni
    {
        static Style Style_dept(Room r) => r.id == "303" ? new() { wall = "wallP", lo = "dadoB", dado = .95f, rail = "orwood", floor = "vinylB", win = NightOf(r) } : new() { wall = "plaster", lo = "dadoC", dado = .95f, rail = "walnut", floor = "vinyl", win = NightOf(r) };
        // 조교 카운터 (학생 쪽 = -z, 안쪽 = +z). 폭 w, 높은 턱 1.08, 안쪽 책상 .74. 원점 = 바닥 앞면 가운데
        static void G_Counter(Vector3 p, float yaw, float w, string face, string top) => I($"g_counter_{F1(w)}_{face}_{top}", p, yaw, () =>
        {
            float d = .72f; B(face, -w / 2, w / 2, .09f, 1.045f, 0, .03f); B("dark", -w / 2 + .01f, w / 2 - .01f, 0, .09f, .03f, .05f, .002f); int n = Mathf.Max(2, Mathf.RoundToInt(w / .8f)); for (int i = 0; i < n; i++) { float a = -w / 2 + i * w / n; B(face, a + .012f, a + w / n - .012f, .13f, 1.0f, -.012f, .002f, .004f); } B("steel", -w / 2, w / 2, .09f, .12f, -.014f, 0, .002f); B(top, -w / 2 - .02f, w / 2 + .02f, 1.045f, 1.08f, -.05f, .28f, .008f); B(top, -w / 2 + .02f, w / 2 - .02f, .715f, .74f, .03f, d, .005f); foreach (float x in new[] { -w / 2, w / 2 - .03f }) B(face, x, x + .03f, .0f, 1.045f, .0f, d - .04f, .003f);
            float q = w / 2 - .26f; B("ivory", q - .20f, q + .20f, .04f, .71f, .08f, d - .06f); for (int i = 0; i < 3; i++) { B("ivory", q - .19f, q + .19f, .06f + i * .215f, .265f + i * .215f, d - .062f, d - .046f, .003f); B("dgrey", q - .05f, q + .05f, .225f + i * .215f, .24f + i * .215f, d - .048f, d - .038f, .002f); } k.ColB(-w / 2, w / 2, 0, 1.08f, -.02f, .08f); k.ColB(-w / 2, w / 2, .68f, .745f, 0, d); k.ColB(-w / 2, w / 2, 1.02f, 1.08f, -.05f, .28f); k.ColB(q - .2f, q + .2f, 0, .72f, .08f, d - .05f); foreach (int s in new[] { -1, 1 }) k.ColB(s * w / 2 - .03f, s * w / 2 + .03f, 0, 1.05f, 0, d);
        });
        // 커피 자리: 낮은 장 위 전자레인지·포트·컵, 옆에 작은 냉장고
        static void G_Coffee(Vector3 p, float yaw, bool packed) => At(p, yaw, () => { G_LowCab(Vector3.zero, 0, 1.0f, "oakl", .80f); Microwave(V(-.22f, .80f, -.03f), 0); I("g_kettleE", V(.18f, .80f, -.22f), 30, () => { k.Cyl("dark", Vector3.zero, .085f, .02f, 14); k.Lathe("steel", V(0, .02f, 0), 14, P(.08f, 0), P(.078f, .10f), P(.056f, .19f), P(.05f, .20f), P(0, .205f)); k.Tube("dark", .010f, 6, 3, V(.052f, .205f, 0), V(.11f, .19f, 0), V(.115f, .08f, 0), V(.078f, .05f, 0)); k.Bar("steel", V(-.055f, .18f, 0), V(-.085f, .205f, 0), .03f, .012f); }, 0, 0, false); for (int i = 0; i < 3; i++) G_Mug(V(.36f + i % 2 * .07f, .80f, -.12f - i * .09f), new[] { "porc", "teal", "yellow" }[i]); I("g_mixbox", V(.36f, .80f, -.05f), 0, () => { B("yellow", -.10f, .10f, 0, .14f, -.045f, .035f, .003f); k.Box("red", -.101f, .101f, .05f, .09f, -.0456f, .0356f, "110011"); }, 0, 0, false); if (!packed) Cooler(V(.78f, 0, -.22f), 0); });
        static void Kind_dept(Room r)
        {
            bool A = r.id == "303"; float W = r.W, D = r.D, H = 2.75f, b = D - TK, f = TK; float X(float x) => A ? x : W - x; float Y(float y) => A ? y : 360 - y; int S = A ? 1 : -1; string wood = A ? "oakl" : "walnut", flag = A ? "flagA" : "flagB";   // x 는 303 기준: 오른쪽(14.3)이 학생이 드나드는 문
            // ── 조교 카운터와 그 안 ──
            G_Counter(V(X(11.30f), 0, 2.02f), 0, 3.4f, A ? "maple" : "dadoC", A ? "walnut" : "oakl"); G_Pic("desk", V(X(11.95f), .62f, 2.02f - .0135f), .96f, .32f); G_Paper("move", V(X(10.4f), .66f, 2.02f - .010f), 0, .30f, .40f, 1.5f);
            At(V(X(10.75f), .74f, 2.40f), 180, () => { Monitor(V(0, 0, -.02f), 0); Keyboard(V(0, 0, -.28f), 0); Phone(V(-.46f, 0, -.12f), -12); G_Pens(V(.42f, 0, .02f)); }); G_Stack(V(X(11.55f), .74f, 2.48f), 176); G_Calendar(V(X(12.35f), 1.08f, 2.16f), A ? 12 : -10); OChair(V(X(10.80f), 0, 3.12f), A ? 196 : 150, "clothB"); if (A) { OChair(V(X(12.0f), 0, 3.18f), 168, "clothB"); G_Tray(V(X(9.95f), 1.08f, 2.14f), 180); G_Plant(V(X(11.35f), 1.08f, 2.14f), 2); } else { Carton(V(X(12.2f), 1.08f, 2.12f), 4, .40f, .28f, .28f, true); G_Cartons(V(X(12.55f), 0, 3.35f), 20, 2); }
            // 카운터 뒤 창 밑: 낮은 장과 프린터, 서류철
            G_LowCab(V(X(10.3f), 0, b), 0, 1.2f); G_LowCab(V(X(11.55f), 0, b), 0, 1.2f); Printer(V(X(10.1f), .75f, b - .03f), 0); if (A) { Binders(V(X(11.30f), .75f, b - .06f), 0, 6); G_Trophy(V(X(11.85f), .75f, b - .2f), 2); G_Plant(V(X(12.0f), .75f, b - .2f), 2, 1.1f); } else { BookPile(V(X(11.4f), .75f, b - .2f), 12, 6); BookPile(V(X(11.8f), .75f, b - .22f), -20, 3); }
            // ── 학생이 기다리는 곳 (문 14.3 쪽) ──
            float rw = X(W - TK), yr = Y(90); G_Submit(V(rw, 0, TK + .72f), yr); G_Link(V(X(W - TK - .02f), 0, 2.72f), yr, 3, A ? "navy" : "maroon"); G_Cork(V(rw, 1.62f, 2.72f), yr, 2.0f, 1.0f, ("table", -.62f, .16f, .60f, .42f, -1), ("move", -.10f, .12f, .30f, .42f, 1.5f), ("council", .52f, .22f, .74f, .40f, -1), ("form", -.80f, -.28f, .21f, .28f, 2), ("br3", -.48f, -.28f, .15f, .30f, -2), ("cal", .02f, -.30f, .26f, .26f, 0), ("ph2", .42f, -.27f, .30f, .23f, 4), ("ph4", .78f, -.29f, .26f, .20f, -5));
            if (A) { G_Plant(V(X(W - .55f), 0, b - .42f), 0); Recycle(V(X(13.4f), 0, b - .26f), 0); } else { G_Cartons(V(X(W - .50f), 0, b - .52f), 8, 3); G_Cartons(V(X(13.25f), 0, b - .50f), -8, 2, .52f, .38f, .42f, true); }
            // ── 문 벽: 우편함, 화이트보드, 시계 (한 줄로 얕게) ──
            G_Pigeon(V(X(11.9f), 0, f), 180, 5, A ? 1 : 2, wood); Clock(V(X(11.9f), 2.18f, f), 180, A ? 3.35f : 9.1f); Whiteboard(V(X(9.2f), 1.55f, f), 180, 1.8f, 1.1f); G_Paper("memoB", V(X(9.65f), 1.62f, f + .0195f), 180, .42f, .42f, -2); G_Paper("table", V(X(8.80f), 1.70f, f + .0195f), 180, .46f, .31f, 1);
            if (A) G_TrophyCase(V(X(6.55f), 0, f), 180, 2.0f, true, "walnut"); else G_TrophyCase(V(X(6.55f), 0, f), 180, 2.0f, false, "walnut"); G_Flag(flag, V(X(5.15f), 0, f + .26f), 180); for (int i = 0; i < 2; i++) G_Frame(i == 0 ? "ph3" : "ph1", V(X(4.35f), 1.78f - i * .42f, f), 180, .46f, .37f, A ? "walnut" : "gold", !A && i == 1 ? 7 : 0); CeilStain(V(X(8.1f), H, 2.2f), 1.5f);
            // ── 가운데 업무 책상 섬: 두 줄이 마주 본다 ──
            float ix = X(6.75f), iz = 3.35f; foreach (int s in new[] { -1, 1 }) foreach (int j in new[] { 0, 1 }) { float z = iz + (j - .5f) * 1.42f; bool gone = !A && (s * S < 0 || j == 1); int look = (s > 0 ? 2 : 0) + j; G_Work(V(ix + s * .025f, 0, z), s > 0 ? 270 : 90, 1.4f, wood, s * (j == 0 ? 1 : -1), look + (A ? 0 : 1), gone); if (!gone) OChair(V(ix + s * Rf(1.02f, 1.18f), 0, z + Rf(-.12f, .12f)), (s > 0 ? 270 : 90) + Rf(-28, 28), A ? "clothK" : "clothG"); }
            Partition(V(ix, 0, iz), 90, 2.84f, 1.18f, A ? "clothB" : "clothG"); if (!A) { OChair(V(X(8.6f), 0, 4.2f), 40, "clothG"); OChair(V(X(8.75f), 0, 3.55f), 100, "clothG"); G_Cartons(V(X(5.35f), 0, 4.25f), 5, 3, .52f, .38f, .42f); G_Cartons(V(X(5.35f), 0, 3.70f), -6, 1, .52f, .38f, .42f, true); }
            // ── 안쪽 구석 (문 2.2 쪽): 책장 벽, 커피, 탁자 ──
            float lw = X(TK), yl = Y(270); if (A) { for (int i = 0; i < 3; i++) Bookcase(V(lw, 0, 1.75f + i * .81f), yl, i, .80f, 1.95f, wood); G_Coffee(V(X(3.0f), 0, b), 0, false); Fridge(V(X(2.15f) , 0, b - .25f), 0); } else { Bookcase(V(lw, 0, 1.75f), yl, 1, .80f, 1.95f, wood); SteelCab(V(lw, 0, 2.62f), yl, true); Copier(V(lw, 0, 3.42f), yl); G_Coffee(V(X(3.0f), 0, b), 0, true); Fridge(V(X(2.15f), 0, b - .25f), 0); }
            LowTable(V(X(2.75f), 0, 2.95f), 90, 1.0f, wood); if (A) { G_DeskFrame("oldph", V(X(2.75f), .43f, 3.2f), 200); Cup(V(X(2.65f), .43f, 2.8f)); Cup(V(X(2.9f), .43f, 2.65f), "red", true); BookPile(V(X(2.8f), .43f, 2.98f), 20, 2); } else { for (int i = 0; i < 4; i++) G_Trophy(V(X(2.65f + i % 2 * .16f), .43f, 2.62f + i * .17f), i); Carton(V(X(3.35f), 0, 3.35f), 25, .48f, .34f, .36f, true); }
            foreach (var (x, z, y) in new[] { (2.0f, 2.95f, 270f), (3.55f, 2.45f, 70f) }) FoldChair(V(X(x), 0, z), Y(y) + 8, A ? "lNavy" : "lBlack");
            // 숨는 곳: 안쪽 문 옆 옷장
            CleanLocker(V(lw, 0, f + .50f), yl, wood); Hide("옷장", V(X(TK + .29f), 0, f + .50f), Y(90), V(X(TK + 1.25f), 0, f + 1.15f), 1.8f);
            // 흩어진 종이·얼룩·천장
            Mess(V(X(9.0f), 0, 1.35f), 4.6f, .7f, 11); Papers(V(X(8.6f), 0, 3.4f), A ? 3 : 7, .7f, 1.0f); FloorStain(V(X(13.4f), .0005f, 1.5f), 20, 1.4f, 1.2f, 3); FloorStain(V(X(4.2f), .0005f, 2.2f), 80, 1.6f, 1.1f, 2); WallStain(V(X(3.36f), 1.9f, b - .001f), 0, .42f, 1.5f, 0); if (!A) { CeilHole(V(X(8.1f), H, 3.3f), 3); Ladder(V(X(9.05f), 0, 4.45f), 12); } Bin(V(X(9.35f), 0, 2.75f), A ? 1 : 0); if (A) Battery(V(X(11.75f), .77f, 2.52f));
        }
    }
}
