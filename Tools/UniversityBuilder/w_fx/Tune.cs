using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace HanulBuild
{
    public static partial class Fx
    {
        const string MatDir = "Assets/Maps/University/Materials";
        static Color OldColor(string bak, string n) { var t = File.ReadAllText($"{bak}/Materials/{n}.mat"); var m = Regex.Match(t, @"_BaseColor: \{r: ([-\d.e]+), g: ([-\d.e]+), b: ([-\d.e]+), a: ([-\d.e]+)\}"); float F(int i) => float.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture); return new Color(F(1), F(2), F(3), F(4)); }
        // 재질: 천장과 흰 것은 덜 하얗게, 얇은 쇠 문틀은 덜 반짝이게, 창 유리는 얼룩지게
        public static string Mats(string bak, float ceil, float white, float steel)
        {
            var o = new List<string>(); var mul = new Dictionary<string, float> { ["U_ctile"] = ceil, ["U_ceilp"] = ceil * .98f, ["U_D_ceilK"] = .9f, ["U_white"] = white, ["U_plaster"] = white, ["U_cream"] = white * 1.05f, ["U_ivory"] = white * 1.05f, ["U_a_wallW"] = white * 1.05f, ["U_wallP"] = .92f, ["U_D_pale"] = white, ["U_panel"] = white, ["U_e_gwall"] = white, ["U_a_shade"] = white, ["U_porc"] = .88f, ["U_D_glossW"] = .85f };
            foreach (var kv in mul) { var m = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{kv.Key}.mat"); if (!m) { o.Add("없음 " + kv.Key); continue; } var c = OldColor(bak, kv.Key); var d = new Color(c.r * kv.Value, c.g * kv.Value, c.b * kv.Value, c.a); m.SetColor("_BaseColor", d); if (m.HasProperty("_Color")) m.SetColor("_Color", d); EditorUtility.SetDirty(m); o.Add($"{kv.Key} {c.g:0.00}→{d.g:0.00}"); }
            var st = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/U_steel.mat"); st.SetFloat("_Smoothness", steel); EditorUtility.SetDirty(st);
            var gm = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/fx_glass_m.png"); foreach (var n in new[] { "U_night", "U_nightN", "U_nightD" }) { var m = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{n}.mat"); m.SetTexture("_MetallicGlossMap", gm); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f); m.SetFloat("_Metallic", 0); EditorUtility.SetDirty(m); }
            AssetDatabase.SaveAssets(); return string.Join(", ", o);
        }
        public static string FloorSet(float strength, float shade, float wobble)
        {
            int n = 0; for (int f = 0; f < 13; f++) { var m = AssetDatabase.LoadAssetAtPath<Material>($"{Dir}/UniFloor_{f:00}.mat"); if (!m) continue; m.SetFloat("_Strength", strength); m.SetFloat("_Shade", shade); m.SetFloat("_Wobble", wobble); EditorUtility.SetDirty(m); n++; } AssetDatabase.SaveAssets(); return n + "개";
        }
    }
}
