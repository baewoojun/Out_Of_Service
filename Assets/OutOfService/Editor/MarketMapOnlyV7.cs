using System;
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
            .Where(node => PrefabUtility.IsOutermostPrefabInstanceRoot(node.gameObject)).ToArray();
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
        MarketPrototypeBuilderV7.ApplyMarketFusePuzzle(market);
        MarketPrototypeBuilderV7.FitFloorDirectoryBoards(market);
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
