using UnityEditor;
using UnityEngine;
namespace HanulBuild
{
    public static partial class Fx
    {
        // 거울에 손때와 먼지: 까만 판에 하얀 동그라미만 뜨던 것을 번진 빛으로
        public static string MirrorMat(float gray)
        {
            var p = $"{Dir}/fx_mirror_m.png"; AssetDatabase.ImportAsset(p); var ti = (TextureImporter)AssetImporter.GetAtPath(p); ti.sRGBTexture = false; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Repeat; ti.anisoLevel = 4; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/U_mirror.mat"); m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(p)); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f); m.SetFloat("_Metallic", 1f); m.SetColor("_BaseColor", new Color(gray, gray * 1.03f, gray * 1.05f, 1)); EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); return $"거울 재질 {gray}";
        }
    }
}
