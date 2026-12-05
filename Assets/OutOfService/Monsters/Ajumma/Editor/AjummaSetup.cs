// 아줌마 괴물 한 번에 세팅하기
//   Tools > Out Of Service > Monsters > 아줌마 1. 프리팹 만들기
//       ajumma.fbx 가져오기 설정(Generic 리그, 클립 이름·반복) → Animator Controller → 프리팹 2개
//         - Ajumma.prefab        : 게임에 놓는 것 (AjummaDisguise + BunnyMonster + LWMonster + 잡힘 컷신 연결)
//         - Ajumma_Caught.prefab : 잡힘 컷신에 띄우는 겉모습 전용 (MonsterFormPose 로 괴물 모습 고정)
//   Tools > Out Of Service > Monsters > 아줌마 2. 씬에 놓기 (선택한 위치 또는 씬 화면 가운데)
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BunnyMonsterKit;
using LotteWorld.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace OutOfService.EditorTools
{
    public static class AjummaSetup
    {
        const string ModelName = "ajumma";
        const string PrefabName = "Ajumma";
        const string CaughtPrefabName = "Ajumma_Caught";
        const string Title = "아줌마 괴물";

        // 사람일 때 키(m). FBX 단위가 크게 어긋났을 때만 이 키로 맞춘다.
        const float HumanHeight = 1.62f;
        // 괴물 동작의 걷기·달리기 기준 속도(m/s). 발이 미끄러져 보이면 이 값과 BunnyMonster 의 walkSpeed·runSpeed 를 함께 맞춘다.
        const float WalkSpeed = 1.0f;
        const float RunSpeed = 3.0f;
        public const float Lod0ScreenHeight = 0.30f;
        const float CullScreenHeight = 0.01f;

        static readonly string[] LoopClips = { "Idle", "M_Idle", "M_Walk", "M_Run", "M_Search" };
        static readonly string[] RequiredClips = { "Idle", "Beckon", "Offer", "Transform", "M_Idle", "M_Walk", "M_Run", "M_Attack", "M_Scream" };
        static readonly string[] TransformShapes = { "Neck", "Body", "Mouth", "Claws" };

        [MenuItem("Tools/Out Of Service/Monsters/아줌마 1. 프리팹 만들기")]
        public static void Setup()
        {
            string fbxPath = FindAsset(ModelName, "t:Model");
            if (fbxPath == null) { Fail("ajumma.fbx 를 찾지 못했어요. Assets/OutOfService/Monsters/Ajumma/Model 에 있어야 해요."); return; }
            string root = ParentFolder(ParentFolder(fbxPath));

            var clipMap = ImportModel(fbxPath);
            if (clipMap == null) return;
            var missing = RequiredClips.Where(n => !clipMap.ContainsKey(n)).ToArray();
            if (missing.Length > 0)
            {
                Fail("ajumma.fbx 안에 클립이 없어요: " + string.Join(", ", missing) + "\n찾은 클립: " + string.Join(", ", clipMap.Keys.ToArray()));
                return;
            }

            bool texturesWired = WireTextures(fbxPath, root);
            AnimatorController controller = BuildController(root + "/" + PrefabName + ".controller", clipMap);
            string caughtPath = BuildCaughtPrefab(fbxPath, root, controller);
            string prefabPath = BuildGamePrefab(fbxPath, root, controller, caughtPath);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            EditorUtility.DisplayDialog(Title,
                "세팅 완료!\n\n- " + prefabPath + "\n- " + caughtPath + "\n\n" +
                (texturesWired ? "" : "※ 아줌마 텍스처(ajumma_..._albedo / _normal png)가 프로젝트에 없어서 FBX 기본 재질을 그대로 썼어요. 텍스처를 Ajumma/Textures 에 넣고 다시 실행하면 연결돼요.\n\n") +
                "씬에서 놓을 자리를 고르고 Tools > Out Of Service > Monsters > 아줌마 2. 씬에 놓기 를 누르세요.", "OK");
        }

        [MenuItem("Tools/Out Of Service/Monsters/아줌마 2. 씬에 놓기")]
        public static void PlaceInScene()
        {
            string prefabPath = FindAsset(PrefabName, "t:Prefab");
            if (prefabPath == null) { Setup(); prefabPath = FindAsset(PrefabName, "t:Prefab"); }
            if (prefabPath == null) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

            // 선택한 오브젝트 자리, 없으면 씬 화면 가운데. 아래로 레이를 쏴서 바닥에 세운다.
            Vector3 pos;
            Quaternion rot = Quaternion.identity;
            if (Selection.activeTransform != null && !Selection.activeTransform.GetComponentInParent<AjummaDisguise>())
            {
                pos = Selection.activeTransform.position;
                rot = Quaternion.Euler(0f, Selection.activeTransform.eulerAngles.y, 0f);
            }
            else if (SceneView.lastActiveSceneView != null)
            {
                pos = SceneView.lastActiveSceneView.pivot;
                Vector3 camFwd = SceneView.lastActiveSceneView.camera.transform.forward;
                camFwd.y = 0f;
                if (camFwd.sqrMagnitude > 0.001f) rot = Quaternion.LookRotation(-camFwd);   // 씬 카메라 쪽을 보게
            }
            else pos = Vector3.zero;

            RaycastHit hit;
            if (Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, out hit, 20f, ~0, QueryTriggerInteraction.Ignore)) pos = hit.point;

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetPositionAndRotation(pos, rot);
            Undo.RegisterCreatedObjectUndo(go, "아줌마 놓기");
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(go.scene);

            if (Object.FindAnyObjectByType<MarketPlayer>() == null)
                Debug.LogWarning("[Ajumma] 이 씬에 MarketPlayer 가 없어요. 플레이어가 없으면 아줌마는 가만히 서 있기만 해요.");
            Debug.Log("[Ajumma] 씬에 놓았어요: " + pos.ToString("F2") + "  (시식 코너 매대 앞에 두고, 정면이 통로를 보게 돌려 주세요)");
        }

        // ------------------------------------------------------------------ import
        static Dictionary<string, AnimationClip> ImportModel(string fbxPath)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbxPath);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importBlendShapes = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.SaveAndReimport();

            var clips = new List<ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation c in importer.defaultClipAnimations)
            {
                string n = c.takeName;
                int bar = n.LastIndexOf('|');
                if (bar >= 0) n = n.Substring(bar + 1);
                c.name = n;
                c.loopTime = LoopClips.Contains(n);
                clips.Add(c);
            }
            importer.clipAnimations = clips.ToArray();
            importer.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            float height = MeasureHeight(model);
            if (height > 0.01f && (height < 1.0f || height > 3.0f))
            {
                importer.globalScale = importer.globalScale * (HumanHeight / height);
                importer.SaveAndReimport();
                Debug.Log("[Ajumma] 크기 보정: 키 " + height.ToString("0.00") + " m → " + HumanHeight + " m");
            }

            var map = new Dictionary<string, AnimationClip>();
            foreach (AnimationClip clip in AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>())
            {
                if (clip.name.StartsWith("__preview__")) continue;
                if (!map.ContainsKey(clip.name)) map.Add(clip.name, clip);
            }
            return map;
        }

        // FBX 는 ajumma_normal_albedo.png / ajumma_normal_normal.png / ajumma_normal_hp_normal.png 를 가리킨다.
        // 프로젝트에 있으면 URP(또는 Built-in) 재질을 만들어 LOD0·LOD1 에 연결하고, 없으면 FBX 재질을 그대로 둔다.
        static bool WireTextures(string fbxPath, string root)
        {
            string albedoPath = FindAsset("ajumma_normal_albedo", "t:Texture2D") ?? FindAsset("ajumma_albedo", "t:Texture2D");
            if (albedoPath == null) return false;
            string normalPath = FindAsset("ajumma_normal_normal", "t:Texture2D") ?? FindAsset("ajumma_normal", "t:Texture2D");
            string hpNormalPath = FindAsset("ajumma_normal_hp_normal", "t:Texture2D") ?? FindAsset("ajumma_hp_normal", "t:Texture2D") ?? normalPath;
            ConfigureNormalMap(normalPath);
            ConfigureNormalMap(hpNormalPath);

            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            Material lod0 = MakeMaterial(root, PrefabName + "_LOD0_Mat", albedo, LoadTexture(hpNormalPath));
            Material lod1 = MakeMaterial(root, PrefabName + "_LOD1_Mat", albedo, LoadTexture(normalPath));

            var importer = (ModelImporter)AssetImporter.GetAtPath(fbxPath);
            foreach (Material embedded in AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Material>())
            {
                if (embedded.name.Contains("LOD0")) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name), lod0);
                else if (embedded.name.Contains("LOD1")) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name), lod1);
            }
            importer.SaveAndReimport();
            return true;
        }

        // ------------------------------------------------------------------ animator
        // 사람: Idle ⇄ Beckon / Offer      변신: (Any) --Transform--> Transform → 괴물 Locomotion
        // 괴물: Locomotion(Speed: M_Idle·M_Walk·M_Run) ⇄ M_Attack / M_Scream   (BunnyMonster 가 Speed·Attack·Scream 을 쓴다)
        // Monster bool 이 켜져 있으면 사람 Idle 에서 바로 괴물 Locomotion 으로 넘어간다 (잡힘 컷신 모델용)
        static AnimatorController BuildController(string path, Dictionary<string, AnimationClip> clips)
        {
            AssetDatabase.DeleteAsset(path);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Scream", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Monster", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Transform", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Beckon", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Offer", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

            AnimatorState idle = sm.AddState("Idle", new Vector3(260f, 0f, 0f));
            idle.motion = clips["Idle"];
            sm.defaultState = idle;
            AnimatorState beckon = sm.AddState("Beckon", new Vector3(520f, -80f, 0f));
            beckon.motion = clips["Beckon"];
            AnimatorState offer = sm.AddState("Offer", new Vector3(520f, 80f, 0f));
            offer.motion = clips["Offer"];
            Gesture(idle, beckon, "Beckon");
            Gesture(idle, offer, "Offer");

            AnimatorState transform = sm.AddState("Transform", new Vector3(260f, 200f, 0f));
            transform.motion = clips["Transform"];
            AnimatorStateTransition toTransform = sm.AddAnyStateTransition(transform);
            toTransform.AddCondition(AnimatorConditionMode.If, 0f, "Transform");
            toTransform.hasExitTime = false;
            toTransform.duration = 0.15f;
            toTransform.canTransitionToSelf = false;

            BlendTree tree;
            AnimatorState locomotion = ctrl.CreateBlendTreeInController("Locomotion", out tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(clips["M_Idle"], 0f);
            tree.AddChild(clips["M_Walk"], WalkSpeed);
            tree.AddChild(clips["M_Run"], RunSpeed);

            AnimatorStateTransition afterTransform = transform.AddTransition(locomotion);
            afterTransform.hasExitTime = true;
            afterTransform.exitTime = 0.95f;
            afterTransform.duration = 0.2f;

            AnimatorStateTransition straightToMonster = idle.AddTransition(locomotion);
            straightToMonster.AddCondition(AnimatorConditionMode.If, 0f, "Monster");
            straightToMonster.AddCondition(AnimatorConditionMode.IfNot, 0f, "Transform");
            straightToMonster.hasExitTime = false;
            straightToMonster.duration = 0f;

            AnimatorState attack = sm.AddState("M_Attack", new Vector3(560f, 300f, 0f));
            attack.motion = clips["M_Attack"];
            AnimatorState scream = sm.AddState("M_Scream", new Vector3(560f, 200f, 0f));
            scream.motion = clips["M_Scream"];
            MonsterAction(sm, attack, locomotion, "Attack");
            MonsterAction(sm, scream, locomotion, "Scream");

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        static void Gesture(AnimatorState idle, AnimatorState gesture, string trigger)
        {
            AnimatorStateTransition enter = idle.AddTransition(gesture);
            enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            enter.hasExitTime = false;
            enter.duration = 0.2f;
            AnimatorStateTransition back = gesture.AddTransition(idle);
            back.hasExitTime = true;
            back.exitTime = 0.9f;
            back.duration = 0.25f;
        }

        // 괴물이 된 뒤에만 (Monster bool) 공격·비명으로 넘어간다. 변신 동작 도중에는 끊기지 않는다.
        static void MonsterAction(AnimatorStateMachine sm, AnimatorState state, AnimatorState back, string trigger)
        {
            AnimatorStateTransition enter = sm.AddAnyStateTransition(state);
            enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            enter.AddCondition(AnimatorConditionMode.If, 0f, "Monster");
            enter.hasExitTime = false;
            enter.duration = 0.1f;
            enter.canTransitionToSelf = false;
            AnimatorStateTransition exit = state.AddTransition(back);
            exit.hasExitTime = true;
            exit.exitTime = 0.9f;
            exit.duration = 0.15f;
        }

        // ------------------------------------------------------------------ prefabs
        static GameObject InstantiateModel(string fbxPath, string name, AnimatorController controller)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = name;
            Animator animator = instance.GetComponent<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            foreach (SkinnedMeshRenderer smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                // 변신하면 목이 길어지고 몸이 커지므로 화면 밖 판정 상자를 넉넉하게
                smr.updateWhenOffscreen = false;
                Bounds lb = smr.localBounds;
                lb.Expand(lb.size * 0.5f);
                smr.localBounds = lb;
            }
            SetupLods(instance);
            return instance;
        }

        static string BuildCaughtPrefab(string fbxPath, string root, AnimatorController controller)
        {
            string path = root + "/" + CaughtPrefabName + ".prefab";
            GameObject instance = InstantiateModel(fbxPath, CaughtPrefabName, controller);
            // 컷신에서는 들고 있던 쟁반·꼬치·입 가리개 없이 괴물 모습만
            foreach (string propName in new[] { "HeldTray", "HeldSample", "MouthGuard" })
            {
                Transform t = FindDeep(instance.transform, propName);
                if (t != null) t.gameObject.SetActive(false);
            }
            var pose = instance.AddComponent<MonsterFormPose>();
            pose.animatorBool = "Monster";
            pose.blendShapes = TransformShapes;
            pose.weight = 100f;
            PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return path;
        }

        static string BuildGamePrefab(string fbxPath, string root, AnimatorController controller, string caughtPath)
        {
            string path = root + "/" + PrefabName + ".prefab";
            GameObject instance = InstantiateModel(fbxPath, PrefabName, controller);

            // 몸통 충돌체 = 플레이어 E 상호작용(레이) 대상도 겸한다
            CharacterController cc = instance.AddComponent<CharacterController>();
            cc.height = 1.7f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 0.85f, 0f);
            cc.stepOffset = 0.3f;

            BunnyMonster monster = instance.AddComponent<BunnyMonster>();
            monster.applyScaleOnAwake = false;   // 크기는 AjummaDisguise.monsterScale 로 변신하면서 키운다
            monster.monsterScale = 1f;
            monster.walkSpeed = WalkSpeed;
            monster.runSpeed = RunSpeed;
            monster.enabled = false;             // 사람인 동안은 꺼 둔다

            LWMonster hook = instance.AddComponent<LWMonster>();   // 잡으면 잡힘 컷신 → 게임 오버, 숨기 상태 전달
            hook.assignMonsterLayer = false;                       // 레이어는 변신할 때 AjummaDisguise 가 Monster 로 바꾼다 (그 전엔 무전기에 안 잡힘)

            AjummaDisguise disguise = instance.AddComponent<AjummaDisguise>();
            disguise.monster = monster;
            disguise.meshes = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            disguise.transformShapes = TransformShapes;
            disguise.dropOnTransform = FindAll(instance.transform, "HeldTray", "HeldSample");
            disguise.hideMidTransform = FindAll(instance.transform, "MouthGuard");

            CaughtCutsceneModel cutscene = instance.AddComponent<CaughtCutsceneModel>();
            cutscene.cutscenePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(caughtPath);

            PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ajumma] 프리팹 저장: " + path);
            return path;
        }

        static void SetupLods(GameObject instance)
        {
            SkinnedMeshRenderer[] smrs = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Renderer[] lod0 = smrs.Where(r => r.name.EndsWith("_LOD0")).Cast<Renderer>().ToArray();
            Renderer[] lod1 = smrs.Where(r => r.name.EndsWith("_LOD1")).Cast<Renderer>().ToArray();
            if (lod0.Length == 0 || lod1.Length == 0) { Debug.LogWarning("[Ajumma] _LOD0/_LOD1 메시를 못 찾아서 LOD Group 은 건너뜀"); return; }
            // 들고 있는 소품(쟁반·꼬치·입 가리개)은 LOD 에 넣지 않는다. 변신하면 떨어져서 따로 굴러다니기 때문.
            LODGroup group = instance.GetComponent<LODGroup>();
            if (group == null) group = instance.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.None;
            group.SetLODs(new[] { new LOD(Lod0ScreenHeight, lod0), new LOD(CullScreenHeight, lod1) });
            group.RecalculateBounds();
        }

        // ------------------------------------------------------------------ helpers
        static Material MakeMaterial(string root, string name, Texture2D albedo, Texture2D normal)
        {
            string folder = root + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(root, "Materials");
            string path = folder + "/" + name + ".mat";
            RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
            bool urp = rp != null && rp.GetType().Name.Contains("Universal");
            Shader shader = urp ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;

            if (albedo != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            }
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.25f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void ConfigureNormalMap(string path)
        {
            if (path == null) return;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
        }

        static Texture2D LoadTexture(string path) { return path != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(path) : null; }

        static GameObject[] FindAll(Transform root, params string[] names)
        {
            return names.Select(n => FindDeep(root, n)).Where(t => t != null).Select(t => t.gameObject).ToArray();
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        static float MeasureHeight(GameObject model)
        {
            var tmp = (GameObject)PrefabUtility.InstantiatePrefab(model);
            float h = 0f;
            Renderer[] rends = tmp.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                foreach (Renderer r in rends) b.Encapsulate(r.bounds);
                h = b.size.y;
            }
            Object.DestroyImmediate(tmp);
            return h;
        }

        static string FindAsset(string name, string filter)
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " " + filter))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(p) == name) return p;
            }
            return null;
        }

        static string ParentFolder(string path) { return Path.GetDirectoryName(path).Replace('\\', '/'); }

        static void Fail(string message)
        {
            Debug.LogError("[Ajumma] " + message);
            EditorUtility.DisplayDialog(Title, message, "OK");
        }
    }
}
#endif
