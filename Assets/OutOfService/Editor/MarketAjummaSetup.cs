using System;
using System.Collections.Generic;
using System.Linq;
using OutOfService;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class MarketAjummaSetup
{
    const string Folder = "Assets/OutOfService/Monsters/Ajumma/";
    const string ModelPath = Folder + "Ajumma.fbx";

    static readonly (string state, string clip)[] Motions =
    {
        ("Idle", "M_Idle"), ("Walk", "M_Walk"), ("Run", "M_Run"),
        ("Search", "M_Search"), ("Attack", "M_Attack")
    };

    internal static void Apply(Scene scene)
    {
        var threat = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MarketThreat>(true))
            .SingleOrDefault(actor => actor.name is "temporary clothing-floor mannequin enemy" or "Ajumma - sampling counter monster");
        if (!threat || threat.TryGetComponent<MarketAjummaVisual>(out _))
            return;
        if (!(AssetImporter.GetAtPath(ModelPath) is ModelImporter importer))
            return;

        ConfigureModel(importer);
        var clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().ToArray();
        var required = Motions.ToDictionary(motion => motion.state, motion => clips.SingleOrDefault(clip =>
            ClipMatches(clip.name, motion.clip)));
        if (required.Any(pair => !pair.Value || pair.Value.length <= .1f))
            throw new InvalidOperationException("Missing animation clips for the imported market monster: " +
                string.Join(", ", clips.Select(clip => clip.name)));

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, threat.transform);
        instance.name = "Ajumma appearance and animation";
        var renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (renderers.Length == 0 || !instance.GetComponentsInChildren<Transform>().Any(bone => bone.name == "Head"))
            throw new InvalidOperationException("The market monster needs skinned meshes and a head bone");

        threat.transform.SetParent(null, true);
        foreach (Transform part in threat.transform.Cast<Transform>().ToArray())
            if (part.name is "mannequin body" or "mannequin head" or "red face mark" or "mannequin red glow")
                Object.DestroyImmediate(part.gameObject);
        threat.name = "Ajumma - sampling counter monster";
        AnchorAtFloor(threat, instance.transform, renderers);
        ApplyMaterials(renderers);
        SetupAnimation(threat, instance, required);
        AssetDatabase.SaveAssets();
        Debug.Log($"Market Ajumma attached to the original AI and spawn, with {renderers.Length} skinned meshes and {required.Count} tested clip references.");
    }

    static bool ClipMatches(string name, string motion) =>
        name == motion || name == "Ajumma_Rig|" + motion;

    static void ConfigureModel(ModelImporter importer)
    {
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = true;
        importer.importLights = false;
        importer.importCameras = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.SaveAndReimport();
        var definitions = importer.defaultClipAnimations;
        foreach (var clip in definitions)
        {
            if (!Motions.Any(motion => ClipMatches(clip.name, motion.clip)))
                continue;
            clip.loopTime = !ClipMatches(clip.name, "M_Attack");
            clip.loopPose = clip.loopTime;
            clip.keepOriginalPositionY = true;
        }
        importer.clipAnimations = definitions;
        importer.SaveAndReimport();
    }

    static void AnchorAtFloor(MarketThreat threat, Transform model, SkinnedMeshRenderer[] renderers)
    {
        var feet = renderers.SingleOrDefault(renderer => renderer.name == "Shoes");
        if (!feet)
            throw new InvalidOperationException("The imported shoes are needed to align the monster to the shop floor");
        float eyeLevel = threat.transform.position.y;
        float floor = Mathf.Round(eyeLevel / 5f) * 5f;
        Physics.SyncTransforms();
        foreach (var hit in Physics.RaycastAll(threat.transform.position + Vector3.up, Vector3.down, 3f,
                     ~0, QueryTriggerInteraction.Ignore))
            if (!hit.collider.transform.IsChildOf(threat.transform) && Mathf.Abs(hit.point.y - floor) < .12f)
                floor = Mathf.Max(floor, hit.point.y);
        float scale = threat.transform.lossyScale.y * (threat.applyScaleOnAwake ? threat.monsterScale : 1f);
        float shoeOffset = feet.bounds.min.y - model.position.y;
        model.localPosition += Vector3.up * ((floor - eyeLevel) / scale - shoeOffset);
    }

    static void SetupAnimation(MarketThreat threat, GameObject instance, Dictionary<string, AnimationClip> clips)
    {
        var animator = instance.GetComponent<Animator>();
        if (!animator)
            animator = instance.AddComponent<Animator>();
        const string controllerPath = Folder + "MarketAjumma.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (!controller)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var graph = controller.layers[0].stateMachine;
            foreach (var (stateName, _) in Motions)
            {
                var state = graph.AddState(stateName);
                state.motion = clips[stateName];
                if (stateName == "Idle")
                    graph.defaultState = state;
            }
        }
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        var driver = threat.gameObject.AddComponent<MarketAjummaVisual>();
        driver.animator = animator;
        driver.attackClip = clips["Attack"];
    }

    static Texture2D Texture(string name, bool normal = false)
    {
        string path = Folder + "Textures/" + name + ".png";
        if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            throw new InvalidOperationException("Missing original Ajumma texture " + name);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = !normal && name != "skin_surface";
        importer.maxTextureSize = name.StartsWith("skin_", StringComparison.Ordinal) ? 2048 : 1024;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void ApplyMaterials(SkinnedMeshRenderer[] renderers)
    {
        var imported = new Dictionary<string, Material>();
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader)
            throw new InvalidOperationException("Ajumma materials need the project's URP Lit shader");
        foreach (var renderer in renderers)
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i])
                    continue;
                string materialName = slots[i].name;
                if (!imported.TryGetValue(materialName, out var material))
                {
                    material = ConfigureMaterial(shader, materialName);
                    imported.Add(materialName, material);
                }
                slots[i] = material;
            }
            renderer.sharedMaterials = slots;
        }
    }

    static Material ConfigureMaterial(Shader shader, string materialName)
    {
        string path = Folder + materialName + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material)
            return material;

        material = new Material(shader) { name = materialName, enableInstancing = true };
        (Color tint, float gloss, string print) = materialName switch
        {
            "AJ_Skin" => (Color.white, .54f, "skin_m_albedo"),
            "AJ_Eye" => (Color.white, .65f, "eye_m_albedo"),
            "AJ_Apron" => (new Color(.92f, .91f, .87f), .18f, "apron_print"),
            "AJ_Blouse" => (new Color(.88f, .86f, .84f), .24f, "fabric_floral"),
            "AJ_NameTag" => (Color.white, .42f, "nametag"),
            "AJ_Cap" => (new Color(.63f, .67f, .64f), .14f, null),
            "AJ_Hair" or "AJ_Lash" or "AJ_BrowHair" => (new Color(.11f, .083f, .067f), .47f, null),
            "AJ_Slacks" => (new Color(.21f, .22f, .24f), .18f, null),
            "AJ_Shoes" => (new Color(.15f, .14f, .13f), .28f, null),
            "AJ_SleeveCover" => (new Color(.44f, .48f, .46f), .32f, null),
            "AJ_Claw" => (new Color(.45f, .39f, .33f), .55f, null),
            "AJ_Teeth" => (new Color(.79f, .71f, .53f), .54f, null),
            "AJ_Gum" or "AJ_Tongue" => (new Color(.42f, .19f, .17f), .52f, null),
            "AJ_Cornea" => (new Color(.78f, .88f, .95f, .055f), .72f, null),
            _ => (new Color(.57f, .56f, .53f), .36f, null)
        };
        material.color = tint;
        material.SetFloat("_Smoothness", gloss);
        if (print != null)
            material.mainTexture = Texture(print);
        if (materialName == "AJ_Skin")
        {
            material.SetTexture("_BumpMap", Texture("skin_normal", normal: true));
            material.SetTexture("_MetallicGlossMap", Texture("skin_surface"));
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        if (materialName == "AJ_Cornea")
        {
            material.SetFloat("_Surface", 1);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
