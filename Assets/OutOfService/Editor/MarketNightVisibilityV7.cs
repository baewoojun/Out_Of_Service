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
    const float MarketFogDensity = .038f;
    static readonly Color MarketNightFog = new(.115f, .139f, .157f);

    internal static void ApplyMarketNightVisibility(Transform market)
    {
        FitClosingShift(market);
        // Keep unlit aisle edges readable between practical lights.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = MarketNightFog;
        RenderSettings.fogDensity = MarketFogDensity;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new(.399f, .422f, .441f);
        RenderSettings.ambientEquatorColor = new(.32f, .338f, .359f);
        RenderSettings.ambientGroundColor = new(.205f, .218f, .23f);

        var eveningFinish = market.Find(EveningRetail);
        if (eveningFinish)
        {
            foreach (var bay in EveningJunctions)
            {
                var junction = eveningFinish.Find("Retail ceiling junction - " + bay.Label);
                var emitter = junction ? junction.Find("recessed store ceiling shielded emitter") : null;
                if (!emitter || !emitter.TryGetComponent<Light>(out var light)) continue;

                light.intensity = bay.Power * 1.41f;
                light.range = 9.5f;
                light.spotAngle = 115f;
            }
        }

        foreach (var rootObject in market.gameObject.scene.GetRootGameObjects())
        {
            if (!rootObject.TryGetComponent<MarketPlayer>(out var player) || !player.viewCamera) continue;
            player.viewCamera.farClipPlane = MarketNightRange;
            if (player.viewCamera.clearFlags is CameraClearFlags.SolidColor or CameraClearFlags.Skybox)
            {
                player.viewCamera.clearFlags = CameraClearFlags.SolidColor;
                player.viewCamera.backgroundColor = MarketNightFog;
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
        Debug.Log($"Market night visibility: fog {MarketFogDensity}, camera {MarketNightRange} m, half-resolution market AO, {details} fine trim renderers removed from shadow passes.");
    }

    static bool IsFineTrim(string name) =>
        name.Contains("price rail", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("barcode", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("price label", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("cap fluting", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("stitch", StringComparison.OrdinalIgnoreCase);
}
