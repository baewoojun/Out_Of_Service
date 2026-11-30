#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace OutOfService.EditorTools
{
    /// <summary>
    /// Poly Haven CC0 실사 텍스처(색·노멀·거칠기)로 URP Lit 머티리얼을 만든다.
    /// 텍스처 폴더가 없으면 null 을 돌려주므로, 호출하는 쪽은 기존 절차적 머티리얼로 대체하면 된다.
    /// </summary>
    public static class RealisticMaterials
    {
        public const string Dir = "Assets/QA_TestScene/Textures_PolyHaven";

        /// <param name="id">Poly Haven 텍스처 이름 (폴더명)</param>
        /// <param name="tint">색 곱하기 (gray = true 면 흑백으로 바꾼 뒤 이 색으로 물들임)</param>
        /// <param name="tiling">UV 반복 횟수 (미터 단위 UV 메시는 1 / 텍스처 한 장의 실제 크기)</param>
        /// <param name="smoothness">거칠기 맵에서 얻은 매끈함에 곱할 값</param>
        public static Material Get(string matName, string id, Color tint, Vector2 tiling, bool gray = false,
            float smoothness = 1f, float metallic = 0f, float normalStrength = 1f)
        {
            string folder = Dir + "/" + id;
            string diff = folder + "/" + id + "_diff_1k.jpg";
            string nor = folder + "/" + id + "_nor_gl_1k.jpg";
            string rough = folder + "/" + id + "_rough_1k.jpg";
            if (!File.Exists(diff) || !File.Exists(nor) || !File.Exists(rough)) return null;

            EnsureImporter(nor, true);
            Texture2D albedo = gray ? GrayCopy(diff, folder + "/" + id + "_gray.png") : AssetDatabase.LoadAssetAtPath<Texture2D>(diff);
            Texture2D ms = MetalSmooth(rough, folder + "/" + id + "_ms.png", metallic);
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(nor);

            Material m = ProceduralKit.Mat(matName, tint, albedo, smoothness, metallic);
            m.mainTextureScale = tiling;
            if (m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", normalStrength);
                m.EnableKeyword("_NORMALMAP");
            }
            if (m.HasProperty("_MetallicGlossMap"))
            {
                m.SetTexture("_MetallicGlossMap", ms);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                if (m.HasProperty("_SmoothnessTextureChannel")) m.SetFloat("_SmoothnessTextureChannel", 0f);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void EnsureImporter(string path, bool normalMap, bool sRGB = true)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            bool dirty = false;
            if (normalMap && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; dirty = true; }
            if (!normalMap && ti.sRGBTexture != sRGB) { ti.sRGBTexture = sRGB; dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }

        private static Texture2D ReadJpg(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(File.ReadAllBytes(path));
            return t;
        }

        /// <summary>거칠기 맵 → URP 금속성/매끈함 맵 (RGB = 금속성, A = 1 - 거칠기)</summary>
        private static Texture2D MetalSmooth(string roughPath, string outPath, float metallic)
        {
            if (!File.Exists(outPath))
            {
                Texture2D r = ReadJpg(roughPath);
                var px = r.GetPixels32();
                byte metal = (byte)Mathf.RoundToInt(Mathf.Clamp01(metallic) * 255f);
                for (int i = 0; i < px.Length; i++)
                    px[i] = new Color32(metal, metal, metal, (byte)(255 - px[i].r));
                var o = new Texture2D(r.width, r.height, TextureFormat.RGBA32, false);
                o.SetPixels32(px);
                File.WriteAllBytes(outPath, o.EncodeToPNG());
                Object.DestroyImmediate(r); Object.DestroyImmediate(o);
                AssetDatabase.ImportAsset(outPath);
                EnsureImporter(outPath, false, false);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        /// <summary>색 텍스처를 흑백으로 (평균 밝기 0.8 로 맞춤) → 머티리얼 색으로 물들이기 좋게</summary>
        private static Texture2D GrayCopy(string diffPath, string outPath)
        {
            if (!File.Exists(outPath))
            {
                Texture2D d = ReadJpg(diffPath);
                var px = d.GetPixels32();
                double sum = 0;
                for (int i = 0; i < px.Length; i++) sum += 0.299 * px[i].r + 0.587 * px[i].g + 0.114 * px[i].b;
                float mean = (float)(sum / px.Length) / 255f;
                float k = 0.8f / Mathf.Max(0.05f, mean);
                for (int i = 0; i < px.Length; i++)
                {
                    float l = (0.299f * px[i].r + 0.587f * px[i].g + 0.114f * px[i].b) / 255f * k;
                    byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(l) * 255f);
                    px[i] = new Color32(b, b, b, 255);
                }
                var o = new Texture2D(d.width, d.height, TextureFormat.RGBA32, false);
                o.SetPixels32(px);
                File.WriteAllBytes(outPath, o.EncodeToPNG());
                Object.DestroyImmediate(d); Object.DestroyImmediate(o);
                AssetDatabase.ImportAsset(outPath);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }
    }
}
#endif
