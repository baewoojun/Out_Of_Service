using System;
using System.Collections.Generic;
using System.Linq;
using OutOfService;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class MarketMapOnlyV7
{
    internal const string Source = "Assets/Scenes/MarketPrototype_v7.unity";
    internal const string Map = "Assets/Scenes/MarketOnly.unity";

    [MenuItem("Out Of Service/Market/Apply Directory and Aisle Cleanup")]
    public static void ApplyDirectoryAndAisles()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var playable = EditorSceneManager.OpenScene(Source);
        var market = playable.GetRootGameObjects().Single(go => go.GetComponent<MarketDetailVisibility>()).transform;
        MarketPrototypeBuilderV7.ClearMarketOpenings(market);
        MarketPrototypeBuilderV7.VerifyAtrium(market);
        Debug.Log(HideSpotSetup.ApplyMarket(market));
        FinishPublicLayout(market);
        MarketPrototypeBuilderV7.ApplyMarketNightVisibility(market);
        EditorSceneManager.MarkSceneDirty(playable);
        if (!EditorSceneManager.SaveScene(playable))
            throw new InvalidOperationException("Could not save the updated playable market.");

        var map = EditorSceneManager.OpenScene(Map, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(map);
            var mapRoot = map.GetRootGameObjects().Single().transform;
            MarketPrototypeBuilderV7.ClearMarketOpenings(mapRoot);
            MarketPrototypeBuilderV7.VerifyAtrium(mapRoot);
            HideSpotSetup.RetireDetachedMarketShelters(mapRoot);
            FinishPublicLayout(mapRoot);
            MarketPrototypeBuilderV7.ApplyMarketNightVisibility(mapRoot);
            Validate(map);
            EditorSceneManager.MarkSceneDirty(map);
            if (!EditorSceneManager.SaveScene(map))
                throw new InvalidOperationException("Could not save the updated standalone market.");
        }
        finally
        {
            SceneManager.SetActiveScene(playable);
            EditorSceneManager.CloseScene(map, true);
        }
        AssetDatabase.SaveAssets();
    }

    internal static void FinishPublicLayout(Transform market)
    {
        if (!market.Find(MarketExterior.CollisionName))
        {
            var shell = new GameObject(MarketExterior.CollisionName);
            shell.transform.SetParent(market, false);
            foreach (var bounds in MarketExterior.CollisionBoxes)
            {
                var collision = shell.AddComponent<BoxCollider>();
                collision.center = bounds.center;
                collision.size = bounds.size;
            }
        }
        MarketPrototypeBuilderV7.SeatFuseFixtureLabels(market);
        MarketPrototypeBuilderV7.SeatEscalatorDirectionDisplays(market);
        MarketPrototypeBuilderV7.CleanObsoleteAisleDetails(market);
        MarketPrototypeBuilderV7.CleanDetachedMarketFixtures(market);
        MarketPrototypeBuilderV7.FinishBasementFeedback(market);
        MarketPrototypeBuilderV7.FitFloorDirectoryBoards(market);
        UsePassivePrint(market);

        // Keep one copy of the coincident trim at storefronts and the top landing.
        var trim = market.GetComponentsInChildren<MeshRenderer>()
            .Where(r => r.enabled && (r.name is "window transom internal return" or
                "landing guard stainless post" or "landing guard anchored shoe"))
            .Where(r => r.transform.childCount == 0 && r.GetComponents<Component>().Length == 3 &&
                r.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh)
            .GroupBy(r => (r.transform.parent, r.name, r.transform.localPosition, r.transform.localRotation,
                r.transform.localScale, r.GetComponent<MeshFilter>().sharedMesh));
        int removed = 0;
        foreach (var copies in trim)
        {
            var original = copies.First();
            foreach (var copy in copies.Skip(1))
            {
                if (copy.gameObject.layer != original.gameObject.layer ||
                    !copy.sharedMaterials.SequenceEqual(original.sharedMaterials)) continue;
                Object.DestroyImmediate(copy.gameObject);
                removed++;
            }
        }
        Debug.Log($"{market.gameObject.scene.name}: removed {removed} coincident storefront and landing trim pieces.");
    }

    static void UsePassivePrint(Transform market)
    {
        var worldText = Shader.Find("OutOfService/WorldText");
        if (!worldText) throw new InvalidOperationException("The market world text shader is unavailable.");

        var textMaterials = new Dictionary<Material, Material>();
        foreach (var text in market.GetComponentsInChildren<TextMesh>(true))
        {
            if (!text.TryGetComponent<MeshRenderer>(out var renderer)) continue;
            var previous = renderer.sharedMaterial;
            if (!previous || (previous.shader == worldText && previous.GetFloat("_MinimumIllumination") <= 0f))
                continue;
            if (!textMaterials.TryGetValue(previous, out var print))
            {
                Texture atlas = previous.mainTexture;
                if (!atlas && text.font) atlas = text.font.material.mainTexture;
                if (!atlas) continue;
                print = new Material(worldText)
                {
                    name = "matte market lettering",
                    mainTexture = atlas
                };
                textMaterials.Add(previous, print);
            }
            renderer.sharedMaterial = print;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // Printed graphics can share materials with batches of retail fixtures.
        var papers = new Dictionary<Material, Material>();
        int printedFaces = 0;
        foreach (var renderer in market.GetComponentsInChildren<MeshRenderer>(true))
        {
            var materials = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                if (!material || !material.name.StartsWith("shop ink ", StringComparison.Ordinal) ||
                    !material.HasProperty("_EmissionColor") || material.GetColor("_EmissionColor").maxColorComponent <= 0f)
                    continue;
                if (!papers.TryGetValue(material, out var paper))
                {
                    paper = new Material(material) { name = material.name + " matte print" };
                    paper.SetColor("_EmissionColor", Color.black);
                    paper.DisableKeyword("_EMISSION");
                    papers.Add(material, paper);
                }
                materials[i] = paper;
                changed = true;
                printedFaces++;
            }
            if (changed) renderer.sharedMaterials = materials;
        }
        if (textMaterials.Count + printedFaces > 0)
            Debug.Log($"{market.gameObject.scene.name}: corrected {textMaterials.Count} text materials and {printedFaces} emissive print material slots.");
    }

    [MenuItem("Out Of Service/Market/Apply Finishes to Playable Scene")]
    public static void SavePlayable()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = OpenPlayableSource(out _);
        MarketAjummaSetup.Apply(scene);
        MarketPrototypeBuilderV7.EnsurePlayablePausePrefab(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the playable market scene");
    }

    [MenuItem("Out Of Service/Market/Export Map Only")]
    public static void Export()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = OpenPlayableSource(out var market);

        // Geometry remains in place. Interactables become ordinary pieces of the store.
        foreach (var root in scene.GetRootGameObjects())
            if (root != market)
                Object.DestroyImmediate(root);
        foreach (var actor in market.GetComponentsInChildren<MarketThreat>(true))
            if (actor)
                Object.DestroyImmediate(actor.gameObject);

        var instances = market.GetComponentsInChildren<Transform>(true)
            .Where(node => PrefabUtility.IsOutermostPrefabInstanceRoot(node.gameObject) &&
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(node.gameObject) != OutOfService.Editor.MarketClosingImporter.FileName)
            .ToArray();
        foreach (var instance in instances)
            PrefabUtility.UnpackPrefabInstance(instance.gameObject, PrefabUnpackMode.Completely,
                InteractionMode.AutomatedAction);

        foreach (var script in market.GetComponentsInChildren<MonoBehaviour>(true))
            if (script && !IsMapBehaviour(script))
                Object.DestroyImmediate(script);

        foreach (var node in market.GetComponentsInChildren<Transform>(true))
        {
            if (!node) continue;
            if (node.name == MarketPrototypeBuilderV7.MarketHideReach)
            {
                Object.DestroyImmediate(node.gameObject);
                continue;
            }
            if (node.TryGetComponent<ParticleSystem>(out var particles))
                Object.DestroyImmediate(particles);
            foreach (var component in node.GetComponents<Component>())
                if (component is ParticleSystemRenderer or AudioSource or AudioListener or
                    Camera or Canvas or Animator or CharacterController or TrailRenderer or
                    LineRenderer or Projector or Rigidbody or UnityEngine.AI.NavMeshAgent)
                    Object.DestroyImmediate(component);
        }

        // Preserve the scene environment; gameplay cameras and volumes are stripped above.
        RenderSettings.sun = null;
        EditorSceneManager.MarkSceneDirty(scene);
        Validate(scene);
        if (!EditorSceneManager.SaveScene(scene, Map))
            throw new InvalidOperationException("Could not save the standalone market scene");
    }

    static Scene OpenPlayableSource(out GameObject market)
    {
        var scene = EditorSceneManager.OpenScene(Source, OpenSceneMode.Single);
        market = scene.GetRootGameObjects().Single(root => root.GetComponent<MarketDetailVisibility>());
        ApplyMapFinishes(market.transform);
        return scene;
    }

    internal static void ApplyMapFinishes(Transform market)
    {
        MarketPrototypeBuilderV7.FinishMapAisles(market);
        MarketPrototypeBuilderV7.FitClothingCrossAisle(market);
        MarketPrototypeBuilderV7.FinishMarketHall(market);
        MarketPrototypeBuilderV7.FinishShopFloorStock(market);
        MarketPrototypeBuilderV7.ApplyFreshServiceHandoff(market);
        MarketPrototypeBuilderV7.ApplyBasementServiceHandoff(market);
        MarketPrototypeBuilderV7.ApplyDownEscalatorHandoff(market);
        MarketPrototypeBuilderV7.FitStairDoorClearance(market);
        MarketPrototypeBuilderV7.RefitProduceWall(market);
        MarketPrototypeBuilderV7.RefitRetailArchitecture(market);
        MarketPrototypeBuilderV7.ApplyEveningRetailFinish(market);
        MarketPrototypeBuilderV7.ApplyMarketPlayableGrade(market);
        MarketPrototypeBuilderV7.ApplyMarketDepartmentDressing(market);
        MarketPrototypeBuilderV7.FitDepartmentTaskLighting(market);
        MarketPrototypeBuilderV7.FitRetailWaitingAreas(market);
        MarketPrototypeBuilderV7.FitLowerFrontage(market);
        MarketPrototypeBuilderV7.ApplyEscalatorAndRetailZones(market);
        MarketPrototypeBuilderV7.FitPublicRestroomEntrances(market);
        MarketPrototypeBuilderV7.FitFashionShops(market);
        MarketPrototypeBuilderV7.FitBasementShopLayout(market);
        MarketPrototypeBuilderV7.ClearMarketOpenings(market);
        Debug.Log(HideSpotSetup.ApplyMarket(market));
        MarketPrototypeBuilderV7.ApplyMarketFusePuzzle(market);
        FinishPublicLayout(market);
        MarketPrototypeBuilderV7.ApplyMarketNightVisibility(market);
        foreach (var lens in market.GetComponentsInChildren<MarketLampLens>(true))
            if (!lens.TryGetComponent<Renderer>(out var lensFace) || !lensFace.sharedMaterial || !lens.source)
                Object.DestroyImmediate(lens);
    }

    internal static void Validate(Scene scene)
    {
        var root = scene.GetRootGameObjects().Single();
        var nodes = root.GetComponentsInChildren<Transform>(true);
        int colliders = root.GetComponentsInChildren<Collider>(true).Length;
        int renderers = root.GetComponentsInChildren<MeshRenderer>(true).Length;
        int lights = root.GetComponentsInChildren<Light>(true).Length;
        if (!root.GetComponent<MarketDetailVisibility>() || colliders < 1000 || renderers < 5000 ||
            root.GetComponentsInChildren<MarketEscalator>(true).Length != 4)
            throw new InvalidOperationException("Market geometry or circulation is missing");

        if (root.GetComponentsInChildren<MonoBehaviour>(true).Any(script => !script || !IsMapBehaviour(script)) ||
            root.GetComponentsInChildren<Camera>(true).Length != 0 ||
            root.GetComponentsInChildren<Canvas>(true).Length != 0 ||
            root.GetComponentsInChildren<Volume>(true).Length != 0 ||
            root.GetComponentsInChildren<ParticleSystem>(true).Length != 0 ||
            root.GetComponentsInChildren<AudioSource>(true).Length != 0)
            throw new InvalidOperationException("A non-map object survived the export");

        Debug.Log($"Map-only audit: {nodes.Length:N0} objects, {renderers:N0} mesh renderers, "
            + $"{colliders:N0} colliders, {lights:N0} lights, 4 escalators; no camera, game scripts, UI, volumes, particles or audio.");
    }

    static bool IsMapBehaviour(MonoBehaviour script) =>
        script is MarketDetailVisibility or MarketWestSlabVisibility or MarketEscalator or
                  MarketSwingDoor or MarketSlidingDoor or MarketLampLens;
}
