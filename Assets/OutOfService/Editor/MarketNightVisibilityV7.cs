using System;
using System.Linq;
using OutOfService;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class MarketPrototypeBuilderV7
{
    const float MarketNightRange = 54f;
    static readonly Color LotteNightFog = new(.04f, .044f, .06f);

    internal static void ApplyMarketNightVisibility(Transform market)
    {
        // Map3_LotteWorld at e91ed4806. Keep the indoor market skybox and practical lights.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = LotteNightFog;
        RenderSettings.fogDensity = .075f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new(.04f, .044f, .07f);
        RenderSettings.ambientEquatorColor = new(.024f, .024f, .036f);
        RenderSettings.ambientGroundColor = new(.01f, .01f, .012f);

        foreach (var rootObject in market.gameObject.scene.GetRootGameObjects())
        {
            if (!rootObject.TryGetComponent<MarketPlayer>(out var player) || !player.viewCamera) continue;
            player.viewCamera.farClipPlane = MarketNightRange;
            if (player.viewCamera.clearFlags is CameraClearFlags.SolidColor or CameraClearFlags.Skybox)
            {
                player.viewCamera.clearFlags = CameraClearFlags.SolidColor;
                player.viewCamera.backgroundColor = LotteNightFog;
            }
        }

        var grade = market.Find("Market calibrated night grade")?.GetComponent<Volume>();
        if (grade && grade.sharedProfile.TryGet<ColorAdjustments>(out var marketColor))
        {
            var source = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Maps/LotteWorld/Look/LW_ParkD.asset");
            if (source && source.TryGet<ColorAdjustments>(out var lotteColor))
            {
                marketColor.postExposure.Override(lotteColor.postExposure.value);
                marketColor.contrast.Override(Mathf.Min(22f, lotteColor.contrast.value));
                EditorUtility.SetDirty(marketColor);
            }
        }

        const string rendererPath = "Assets/OutOfService/Rendering/Market_Renderer.asset";
        var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
        if (rendererData)
        {
            var ao = rendererData.rendererFeatures.FirstOrDefault(feature => feature &&
                feature.GetType().Name == "ScreenSpaceAmbientOcclusion");
            if (ao)
            {
                var settings = new SerializedObject(ao);
                var downsample = settings.FindProperty("m_Settings.Downsample");
                if (downsample != null && !downsample.boolValue)
                {
                    downsample.boolValue = true;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(ao);
                }
            }
        }

        int details = 0;
        foreach (var renderer in market.GetComponentsInChildren<MeshRenderer>())
        {
            if (renderer.shadowCastingMode != ShadowCastingMode.On || renderer.GetComponent<Collider>() ||
                !IsFineTrim(renderer.name)) continue;
            Vector3 size = renderer.bounds.size;
            if (Mathf.Min(size.x, Mathf.Min(size.y, size.z)) > .065f ||
                size.x * size.y + size.y * size.z + size.x * size.z > .16f) continue;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            details++;
        }
        Debug.Log($"Market night visibility: fog .075, camera {MarketNightRange} m, half-resolution market AO, {details} fine trim renderers removed from shadow passes.");
    }

    static bool IsFineTrim(string name) =>
        name.Contains("price rail", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("barcode", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("price label", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("cap fluting", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("stitch", StringComparison.OrdinalIgnoreCase);
}
