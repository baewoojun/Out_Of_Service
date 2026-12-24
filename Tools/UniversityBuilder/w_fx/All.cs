using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace HanulBuild
{
    // 빛을 구운 뒤 화면 효과를 처음부터 끝까지 한 번에 입힌다
    public static partial class Fx
    {
        const string LmDir = "Assets/Maps/University/Map4_University";
        static string LmPath(int i) => $"{LmDir}/Lightmap-{i}_comp_light.exr";
        static int LmCount => Directory.GetFiles(LmDir, "Lightmap-*_comp_light.exr").Length;
        static string Print(string p) { using var h = System.Security.Cryptography.SHA256.Create(); return "fx:" + BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(p))).Replace("-", "").Substring(0, 16); }
        // 고친 빛 그림에는 .meta 에 내용의 지문을 남긴다. 새로 구우면 내용이 달라지므로 표시가 저절로 풀린다
        static bool Marked() => Enumerable.Range(0, LmCount).All(i => AssetImporter.GetAtPath(LmPath(i)).userData == Print(LmPath(i)));
        public static string Mark() { for (int i = 0; i < LmCount; i++) { var ti = AssetImporter.GetAtPath(LmPath(i)); ti.userData = Print(LmPath(i)); ti.SaveAndReimport(); } return "표시 " + Marked(); }

        // bak: 갓 구운 빛 그림과 재질의 원본을 둘 폴더. 없으면 만들어 담고, 있으면 거기서 다시 시작한다 (그래서 되풀이해도 빛이 두 번 바뀌지 않는다)
        public static string All(string bak)
        {
            if (EditorApplication.isPlaying) return "멈춤: 플레이 중"; if (string.IsNullOrWhiteSpace(bak) || !Path.IsPathRooted(bak)) return "멈춤: 백업 폴더를 전체 경로로 적어야 한다";
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty) return "멈춤: 저장하지 않은 장면이 있다. 먼저 저장한다 (Uni.MapSave)";
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/Maps/University/Map4_University.unity") return "멈춤: 대학교 장면을 열어 둔다 (Fx.Open)";
            int n = LmCount; if (n == 0 || LightmapSettings.lightmaps.Length != n) return $"멈춤: 이 장면에 구운 빛이 없다 (장면 {LightmapSettings.lightmaps.Length}장, 파일 {n}장). 먼저 빛을 굽는다"; bool marked = Marked(), has = Directory.Exists(bak + "/Materials");
            if (!has && marked) return "멈춤: 이미 고친 빛 그림이다. 처음 만든 백업 폴더를 적는다";
            if (has && !marked && !(Directory.GetFiles(bak, "Lightmap-*_comp_light.exr").Length == n && Enumerable.Range(0, n).All(i => Print($"{bak}/Lightmap-{i}_comp_light.exr") == Print(LmPath(i))))) return "멈춤: 이 백업 뒤에 빛을 새로 구웠다. 새 폴더 이름을 적는다";
            if (!has) { Directory.CreateDirectory(bak); for (int i = 0; i < n; i++) File.Copy(LmPath(i), $"{bak}/Lightmap-{i}_comp_light.exr", true); File.Copy($"{LmDir}/LightingData.asset", $"{bak}/LightingData.asset", true); Directory.CreateDirectory(bak + "/Materials"); foreach (var f in Directory.GetFiles(MatDir, "U_*.mat")) File.Copy(f, $"{bak}/Materials/{Path.GetFileName(f)}", true); }
            var sw = System.Diagnostics.Stopwatch.StartNew(); var o = new System.Text.StringBuilder(has ? "백업에서 다시 시작\n" : "백업 만듦\n"); void Do(string name, Func<string> f) { double t = sw.Elapsed.TotalSeconds; string r = f(); int cut = r.IndexOf('\n'); o.Append($"{name} {sw.Elapsed.TotalSeconds - t:0.0}초: {(cut < 0 ? r : r[..cut])}\n"); }
            Do("탐지점 되돌리기", () => ProbesReset(bak)); Do("탐지점 빛", () => RelightProbes(.5f, 1.25f, 1.6f)); Do("빛 그림", () => Relight(bak, .5f, 1.25f, 1.6f)); Do("종이 자리", () => Papers(bak, true, "U_papers")); Do("빛 그림 줄이지 않기", () => LmMip(true)); Do("표시", Mark);
            Do("그림 준비", Import); Do("재질", () => Mats(bak, .62f, .80f, .66f)); Do("거울", () => MirrorMat(.28f)); Do("바닥", () => Floors(.05f)); Do("불빛 번짐", Glow); Do("바닥 값", () => FloorSet(2.2f, .8f, .008f)); Do("효과 값", () => Val("UniDust", "_Bright", .022f) + ", " + Val("UniHaze", "_Density", .0008f) + ", " + Val("UniHalo", "_Bright", .15f)); Do("저장", Save); return o.ToString();
        }
    }
}
