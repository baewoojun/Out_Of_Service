using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace HanulBuild
{
    public static partial class Fx
    {
        // 대학교의 안개와 주변광을 정해 둔 값으로 맞춘다 (다른 맵의 도구가 바꿔 놓았을 때를 대비해 저장 직전에 부른다)
        public static string Night()
        {
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .02f; RenderSettings.fogColor = new Color(.01f, .0125f, .0175f, 1);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientSkyColor = new Color(.0035f, .0042f, .0058f, 1); RenderSettings.ambientEquatorColor = new Color(.114f, .125f, .133f, 1); RenderSettings.ambientGroundColor = new Color(.047f, .043f, .035f, 1); RenderSettings.ambientIntensity = 1;
            return $"안개 {RenderSettings.fogDensity} 색 {RenderSettings.fogColor} 둘레빛 {RenderSettings.ambientSkyColor}";
        }
        public static string MatVal(string name, string prop, float v) { var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Maps/University/Materials/{name}.mat"); float o = m.GetFloat(prop); m.SetFloat(prop, v); EditorUtility.SetDirty(m); return $"{name} {prop} {o} -> {v}"; }
        // 플레이 중 효과 재질 값 바꾸기: haze|dust|halo 이름, 속성, 값
        public static string Val(string mat, string prop, float v) { var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Maps/University/Fx/{mat}.mat"); float o = m.GetFloat(prop); m.SetFloat(prop, v); EditorUtility.SetDirty(m); return $"{mat} {prop} {o} -> {v}"; }
    }
}
