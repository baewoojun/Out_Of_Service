using UnityEditor;
using UnityEngine;
namespace HanulBuild
{
    public static partial class Fx
    {
        // 낮은 품질의 '그림 크기 줄이기'에서 빛 그림만 뺀다 (줄이면 옆 칸 빛이 번져 종이가 초록으로 빛나고 벽에 점선이 생긴다)
        public static string LmMip(bool ignore)
        {
            var o = $"줄이기 단계 {QualitySettings.globalTextureMipmapLimit}: "; for (int i = 0; i < LmCount; i++) { var p = $"Assets/Maps/University/Map4_University/Lightmap-{i}_comp_light.exr"; var ti = (TextureImporter)AssetImporter.GetAtPath(p); o += $"[{i}] 밉맵 {ti.mipmapEnabled} 무시 {ti.ignoreMipmapLimit} -> {ignore}; "; ti.ignoreMipmapLimit = ignore; ti.SaveAndReimport(); } return o;
        }
    }
}
