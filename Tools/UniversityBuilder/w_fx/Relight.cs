using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace HanulBuild
{
    // 구워 둔 빛을 색으로 나눠 다시 섞는다: 비상구 초록 / 달빛 파랑 / 등불 주황. 다시 굽지 않고 세기만 고칠 때 쓴다
    public static partial class Fx
    {
        static readonly Vector3 HG = new(.16f, 1f, .46f), HB = new(.51f, .66f, .98f), HW = new(1f, .62f, .30f);
        static readonly float NG = 1 / HG.sqrMagnitude, NB = 1 / HB.sqrMagnitude, NW = 1 / HW.sqrMagnitude;
        // 색을 세 빛의 합(음수 없이)으로 나눈 뒤, 채널마다 세 빛의 몫대로 섞은 배율. 배율은 늘 세 값 사이라 음수나 엉뚱한 색이 나오지 않는다
        static Vector3 Gain(float r, float g, float b, float green, float blue, float warm)
        {
            float G = 0, B = 0, W = 0; for (int i = 0; i < 14; i++)
            {
                float x = r - G * HG.x - B * HB.x - W * HW.x, y = g - G * HG.y - B * HB.y - W * HW.y, z = b - G * HG.z - B * HB.z - W * HW.z, d = Mathf.Max(-G, (x * HG.x + y * HG.y + z * HG.z) * NG); G += d; x -= d * HG.x; y -= d * HG.y; z -= d * HG.z;
                d = Mathf.Max(-B, (x * HB.x + y * HB.y + z * HB.z) * NB); B += d; x -= d * HB.x; y -= d * HB.y; z -= d * HB.z; d = Mathf.Max(-W, (x * HW.x + y * HW.y + z * HW.z) * NW); W += d;
            }
            float K(float hg, float hb, float hw) { float s = G * hg + B * hb + W * hw; return s < 1e-7f ? 1 : (green * G * hg + blue * B * hb + warm * W * hw) / s; }
            return new Vector3(K(HG.x, HB.x, HW.x), K(HG.y, HB.y, HW.y), K(HG.z, HB.z, HW.z));
        }
        public static string Relight(string bak, float green, float blue, float warm)
        {
            if (EditorApplication.isPlaying) return "플레이 중"; var sw = System.Diagnostics.Stopwatch.StartNew(); var dir = "Assets/Maps/University/Map4_University"; var o = new System.Text.StringBuilder();
            for (int i = 0; i < LmCount; i++)
            {
                string src = $"{bak}/Lightmap-{i}_comp_light.exr", tmp = $"{Dir}/tmp_lm{i}.exr", dst = $"{dir}/Lightmap-{i}_comp_light.exr"; File.Copy(src, tmp, true); AssetDatabase.ImportAsset(tmp); var ti = (TextureImporter)AssetImporter.GetAtPath(tmp); ti.sRGBTexture = false; ti.isReadable = true; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None; ti.maxTextureSize = 4096; ti.SaveAndReimport();
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tmp); var c = t.GetPixels(); double l0 = 0, l1 = 0; System.Threading.Tasks.Parallel.For(0, t_h(c, out int wd), y => { for (int k = y * wd; k < (y + 1) * wd; k++) { var q = c[k]; if (q.r + q.g + q.b < 1e-6f) continue; var m = Gain(q.r, q.g, q.b, green, blue, warm); c[k] = new Color(q.r * m.x, q.g * m.y, q.b * m.z, q.a); } }); foreach (var q in c) l1 += q.r * .21 + q.g * .72 + q.b * .07;
                var e = new Texture2D(t.width, t.height, TextureFormat.RGBAHalf, false, true); e.SetPixels(c); File.WriteAllBytes(dst, e.EncodeToEXR(Texture2D.EXRFlags.CompressZIP)); UnityEngine.Object.DestroyImmediate(e); AssetDatabase.DeleteAsset(tmp); AssetDatabase.ImportAsset(dst); o.Append($"[{i}] 밝기 {l1 / c.Length:0.000} {new FileInfo(dst).Length / 1e6:0.0}MB ");
            }
            return o + $"{sw.Elapsed.TotalSeconds:0.0}초";
        }
        static int t_h(Color[] c, out int w) { w = (int)Mathf.Round(Mathf.Sqrt(c.Length)); return c.Length / w; }
        // 원래 탐지점으로 되돌리고 장면을 다시 연다
        public static string ProbesReset(string bak)
        {
            if (EditorApplication.isPlaying) return "플레이 중"; const string sc = "Assets/Maps/University/Map4_University.unity", ld = "Assets/Maps/University/Map4_University/LightingData.asset"; EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); File.Copy(bak + "/LightingData.asset", ld, true); AssetDatabase.ImportAsset(ld, ImportAssetOptions.ForceUpdate); EditorSceneManager.OpenScene(sc, OpenSceneMode.Single); return "탐지점 되돌림 " + ProbeCheck();
        }
        public static string ProbeCheck()
        {
            var p = LightmapSettings.lightProbes.bakedProbes; int neg = 0; double r = 0, g = 0, b = 0; var d = new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }; var c = new Color[6]; foreach (var s in p) { s.Evaluate(d, c); foreach (var q in c) if (q.r < -.002f || q.g < -.002f || q.b < -.002f) { neg++; break; } r += s[0, 0]; g += s[1, 0]; b += s[2, 0]; } return $"{p.Length}개, 음수 있는 것 {neg}, 평균 ({r / p.Length:0.0000},{g / p.Length:0.0000},{b / p.Length:0.0000})";
        }
        // 빛 탐지점(움직이는 물건과 손이 받는 빛)도 같은 비율로. 원본에서 한 번만 (ProbesReset 다음에)
        public static string RelightProbes(float green, float blue, float warm)
        {
            var lp = LightmapSettings.lightProbes; if (!lp) return "탐지점 없음"; var p = lp.bakedProbes; for (int i = 0; i < p.Length; i++) { var s = p[i]; var m = Gain(Mathf.Max(0, s[0, 0]), Mathf.Max(0, s[1, 0]), Mathf.Max(0, s[2, 0]), green, blue, warm); for (int c = 0; c < 9; c++) { s[0, c] *= m.x; s[1, c] *= m.y; s[2, c] *= m.z; } p[i] = s; }
            lp.bakedProbes = p; EditorUtility.SetDirty(lp); AssetDatabase.SaveAssets(); return $"탐지점 {ProbeCheck()} ({AssetDatabase.GetAssetPath(lp)})";
        }
    }
}
