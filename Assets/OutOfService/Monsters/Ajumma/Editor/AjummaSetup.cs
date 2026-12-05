// AjummaSetup.cs — 시식 코너 아줌마(변신 괴물) 한 번에 세팅
//   Tools > Bunny Monster > 3. 아줌마 프리팹 만들기
//       ajumma.fbx 불러오기 설정(동작 이름·반복), 키 맞추기, 재질 2개(LOD0·LOD1),
//       애니메이터(사람 동작 + Transform + 괴물 동작), 프리팹(Ajumma.prefab) 까지 만든다. 다시 눌러도 됨.
//       텍스처는 FBX 안에 들어 있지 않다. ajumma_normal_albedo / ajumma_normal_hp_normal / ajumma_normal_normal (.png) 를
//       Ajumma/Textures 폴더에 넣고 이 메뉴를 다시 누르면 재질에 붙는다 (없으면 민무늬 흰색).
//   Tools > Bunny Monster > 4. 아줌마 놓기 (씬 뷰가 보는 자리)
//       지금 열린 씬에 아줌마를 놓는다. 씬 뷰 가운데 바닥에 서고, 씬 뷰 카메라 쪽을 본다. 씬 저장은 직접 (Ctrl+S).
//
// 애니메이터
//   사람:  Idle ─(Beckon)→ Beckon ─→ Idle,  Idle ─(Offer)→ Offer ─→ Idle
//   변신:  아무 상태 ─(Transform)→ Transform ─→ M_Locomotion
//   괴물:  M_Locomotion(Speed 로 M_Idle·M_Walk·M_Run 섞기), Monster 가 켜진 동안 Attack → M_Attack, Scream → M_Scream
//   괴물 쪽 매개변수 이름(Speed, Attack, Scream)은 토끼·거북이와 같아서 괴물 AI(BunnyMonster)가 그대로 움직인다.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BunnyMonsterKit;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OutOfService.EditorTools
{
    public static class AjummaSetup
    {
        const string ModelName = "ajumma";
        const string PrefabName = "Ajumma";
        const float HumanHeight = 1.62f;                 // 사람일 때 키 (m). 괴물이 되면 AjummaDisguise.monsterScale 배
        const float WalkSpeed = 0.9f, RunSpeed = 2.6f;   // 토끼와 같은 기준 (괴물 AI 가 크기로 나눠서 넣음)

        static readonly string[] LoopClips = { "Idle", "M_Idle", "M_Walk", "M_Run", "M_Search" };
        static readonly string[] RequiredClips = { "Idle", "Beckon", "Offer", "Transform", "M_Idle", "M_Walk", "M_Run", "M_Attack", "M_Scream" };

        [MenuItem("Tools/Bunny Monster/3. 아줌마 프리팹 만들기", false, 20)]
        public static void Setup()
        {
            string prefabPath = Build();
            if (prefabPath == null) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Say("세팅 완료!\n\n- " + prefabPath + "\n\nTools > Bunny Monster > 4. 아줌마 놓기 로 씬에 놓을 수 있어요.");
        }

        /// <summary>명령줄(-executeMethod)용. 창을 띄우지 않고 실패하면 종료 코드 1.</summary>
        public static void SetupBatch()
        {
            string path = Build();
            Debug.Log("[Ajumma] batch result: " + (path ?? "FAILED"));
            if (Application.isBatchMode) EditorApplication.Exit(path != null ? 0 : 1);
        }

        static string Build()
        {
            string fbxPath = FindAsset(ModelName, "t:Model");
            if (fbxPath == null) { Fail(ModelName + ".fbx 를 찾지 못했어요. Assets/OutOfService/Monsters/Ajumma/Model 에 있어야 해요."); return null; }
            string root = ParentFolder(ParentFolder(fbxPath));

            // ---- 1. 불러오기 설정: Generic 뼈대, 동작 이름("Ajumma_Rig|Idle" → "Idle")과 반복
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

            // ---- 2. 키 맞추기 (단위가 달라 너무 작거나 크면 사람 키로)
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            float height = MeasureHeight(model);
            if (height > 0.01f && (height < 1.3f || height > 2.0f))
            {
                importer.globalScale = importer.globalScale * (HumanHeight / height);
                importer.SaveAndReimport();
                Debug.Log("[Ajumma] 키 보정: " + height.ToString("0.00") + " → " + HumanHeight + " m");
            }

            // ---- 3. 재질 (텍스처는 프로젝트 안에서 이름으로 찾음)
            string albedoPath = FindTexture("albedo");
            string hpNormalPath = FindTexture("hp_normal");
            string normalPath = FindTexture("normal", "hp_normal");
            SetNormalMap(hpNormalPath); SetNormalMap(normalPath);
            if (albedoPath == null) Debug.LogWarning("[Ajumma] 색 텍스처(ajumma_normal_albedo.png)가 프로젝트에 없음 → 재질이 민무늬 흰색으로 나옴. Ajumma/Textures 에 넣고 다시 실행");
            Material matLod0 = MakeMaterial(root, PrefabName + "_LOD0_Mat", albedoPath, hpNormalPath ?? normalPath);
            Material matLod1 = MakeMaterial(root, PrefabName + "_LOD1_Mat", albedoPath, normalPath ?? hpNormalPath);

            // ---- 4. 애니메이터
            var clipMap = new Dictionary<string, AnimationClip>();
            foreach (AnimationClip clip in AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>())
            {
                if (clip.name.StartsWith("__preview__")) continue;
                if (!clipMap.ContainsKey(clip.name)) clipMap.Add(clip.name, clip);
            }
            foreach (string n in RequiredClips)
                if (!clipMap.ContainsKey(n)) { Fail(ModelName + ".fbx 안에 '" + n + "' 동작이 없어요. (찾은 동작: " + string.Join(", ", clipMap.Keys.ToArray()) + ")"); return null; }
            AnimatorController controller = BuildController(root + "/" + PrefabName + ".controller", clipMap);

            // ---- 5. 프리팹
            string prefabPath = root + "/" + PrefabName + ".prefab";
            model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = PrefabName;

            Animator animator = instance.GetComponent<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var smrs = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            int shapes = 0;
            foreach (SkinnedMeshRenderer smr in smrs)
            {
                smr.sharedMaterial = smr.name.EndsWith("_LOD0") ? matLod0 : matLod1;
                smr.updateWhenOffscreen = false;
                Bounds lb = smr.localBounds;          // 변신하면 목이 늘어나고 팔을 뻗으므로 넉넉하게
                lb.Expand(lb.size * 0.5f);
                smr.localBounds = lb;
                if (smr.sharedMesh) shapes = Mathf.Max(shapes, smr.sharedMesh.blendShapeCount);
            }
            if (shapes == 0) Debug.LogWarning("[Ajumma] 메시에 모양 변형(블렌드 셰이프)이 없음 → 변신할 때 몸이 일그러지지 않고 동작·크기만 바뀜");
            SetupLods(instance, smrs);

            CharacterController cc = instance.GetComponent<CharacterController>();
            if (cc == null) cc = instance.AddComponent<CharacterController>();
            cc.height = 1.6f; cc.radius = 0.3f; cc.center = new Vector3(0f, 0.8f, 0f); cc.stepOffset = 0.3f;

            BunnyMonster monster = instance.GetComponent<BunnyMonster>();
            if (monster == null) monster = instance.AddComponent<BunnyMonster>();
            monster.walkSpeed = WalkSpeed;
            monster.runSpeed = RunSpeed;
            monster.applyScaleOnAwake = false;        // 크기는 AjummaDisguise 가 변신하면서 키움
            monster.enabled = false;                  // 사람인 동안은 꺼 둠 (AjummaDisguise 가 켬)

            AjummaDisguise disguise = instance.GetComponent<AjummaDisguise>();
            if (disguise == null) disguise = instance.AddComponent<AjummaDisguise>();
            disguise.monster = monster;
            disguise.meshes = smrs;
            disguise.dropOnTransform = FindParts(instance, "HeldTray", "HeldSample");
            disguise.hideMidTransform = FindParts(instance, "MouthGuard");
            disguise.transformSeconds = clipMap["Transform"].length;

            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Object.DestroyImmediate(instance);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ajumma] 프리팹: " + prefabPath + "  (키 " + MeasureHeight(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)).ToString("0.00") + " m, 모양 변형 " + shapes
                      + "개, 변신 " + clipMap["Transform"].length.ToString("0.0") + "초, 떨어뜨리는 것 " + disguise.dropOnTransform.Length + "개, 가리개 " + disguise.hideMidTransform.Length + "개)");
            return prefabPath;
        }

        [MenuItem("Tools/Bunny Monster/4. 아줌마 놓기 (씬 뷰가 보는 자리)", false, 21)]
        public static void Place()
        {
            if (EditorApplication.isPlaying) { Say("플레이 중에는 못 놓아요."); return; }
            string prefabPath = FindAsset(PrefabName, "t:Prefab") ?? Build();
            if (prefabPath == null) return;
            SceneView view = SceneView.lastActiveSceneView;
            if (view == null) { Say("씬 뷰를 한 번 열어 주세요. 씬 뷰 가운데 바닥에 놓습니다."); return; }

            Vector3 pos = view.pivot;
            Ray ray = new Ray(view.camera.transform.position, view.camera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore)) pos = hit.point;
            if (Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, out RaycastHit floor, 20f, ~0, QueryTriggerInteraction.Ignore)) pos = floor.point;
            Vector3 toCam = view.camera.transform.position - pos; toCam.y = 0f;

            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), EditorSceneManager.GetActiveScene());
            go.transform.SetPositionAndRotation(pos, toCam.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toCam) : Quaternion.identity);
            Undo.RegisterCreatedObjectUndo(go, "아줌마 놓기");
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(go.scene);
            Debug.Log("[Ajumma] 놓음: " + go.scene.name + " " + pos.ToString("0.0") + "  (씬 저장은 직접 Ctrl+S)");
        }

        // ------------------------------------------------------------------ 애니메이터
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

            // 사람
            AnimatorState idle = sm.AddState("Idle", new Vector3(260f, 0f, 0f));
            idle.motion = clips["Idle"];
            sm.defaultState = idle;
            foreach (string g in new[] { "Beckon", "Offer" })
            {
                AnimatorState st = sm.AddState(g, new Vector3(520f, g == "Beckon" ? -60f : 60f, 0f));
                st.motion = clips[g];
                AnimatorStateTransition go = idle.AddTransition(st);
                go.AddCondition(AnimatorConditionMode.If, 0f, g);
                go.hasExitTime = false; go.duration = 0.2f;
                AnimatorStateTransition back = st.AddTransition(idle);
                back.hasExitTime = true; back.exitTime = 0.9f; back.duration = 0.2f;
            }

            // 괴물
            BlendTree tree;
            AnimatorState loco = ctrl.CreateBlendTreeInController("M_Locomotion", out tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(clips["M_Idle"], 0f);
            tree.AddChild(clips["M_Walk"], WalkSpeed);
            tree.AddChild(clips["M_Run"], RunSpeed);
            sm.defaultState = idle;                    // 블렌드 트리를 만들면서 기본 상태가 바뀌었을 수 있음

            // 변신
            AnimatorState tf = sm.AddState("Transform", new Vector3(260f, 180f, 0f));
            tf.motion = clips["Transform"];
            AnimatorStateTransition toTf = sm.AddAnyStateTransition(tf);
            toTf.AddCondition(AnimatorConditionMode.If, 0f, "Transform");
            toTf.hasExitTime = false; toTf.duration = 0.25f; toTf.canTransitionToSelf = false;
            AnimatorStateTransition tfDone = tf.AddTransition(loco);
            tfDone.hasExitTime = true; tfDone.exitTime = 0.97f; tfDone.duration = 0.15f;

            foreach (string t in new[] { "Attack", "Scream" })
            {
                AnimatorState st = sm.AddState("M_" + t, new Vector3(520f, t == "Attack" ? 300f : 400f, 0f));
                st.motion = clips["M_" + t];
                AnimatorStateTransition enter = sm.AddAnyStateTransition(st);
                enter.AddCondition(AnimatorConditionMode.If, 0f, t);
                enter.AddCondition(AnimatorConditionMode.If, 0f, "Monster");
                enter.hasExitTime = false; enter.duration = 0.1f; enter.canTransitionToSelf = false;
                AnimatorStateTransition exit = st.AddTransition(loco);
                exit.hasExitTime = true; exit.exitTime = 0.9f; exit.duration = 0.15f;
            }

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        // ------------------------------------------------------------------ 도우미
        static GameObject[] FindParts(GameObject root, params string[] names)
        {
            var found = new List<GameObject>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (names.Contains(t.name)) found.Add(t.gameObject);
            if (found.Count < names.Length) Debug.LogWarning("[Ajumma] 모델에서 못 찾은 부품이 있음: 찾는 것 " + string.Join(", ", names) + " / 찾은 것 " + found.Count + "개");
            return found.ToArray();
        }

        static void SetupLods(GameObject instance, SkinnedMeshRenderer[] smrs)
        {
            Renderer[] lod0 = smrs.Where(r => r.name.EndsWith("_LOD0")).Cast<Renderer>().ToArray();
            Renderer[] lod1 = smrs.Where(r => r.name.EndsWith("_LOD1")).Cast<Renderer>().ToArray();
            if (lod0.Length == 0 || lod1.Length == 0) { Debug.LogWarning("[Ajumma] _LOD0/_LOD1 메시를 못 찾아 LOD Group 은 건너뜀"); return; }
            LODGroup group = instance.GetComponentInChildren<LODGroup>(true);
            if (group == null) group = instance.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.None;
            group.SetLODs(new[] { new LOD(0.30f, lod0), new LOD(0.01f, lod1) });
            group.RecalculateBounds();
        }

        // 이름에 "ajumma" 와 key 가 들어가는 텍스처 (not 이 들어간 것은 뺌)
        static string FindTexture(string key, string not = null)
        {
            foreach (string guid in AssetDatabase.FindAssets(ModelName + " t:Texture2D"))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                string n = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
                if (!n.Contains(ModelName) || !n.EndsWith(key)) continue;
                if (not != null && n.EndsWith(not)) continue;
                return p;
            }
            return null;
        }

        static void SetNormalMap(string path)
        {
            if (path == null) return;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
        }

        static Material MakeMaterial(string root, string matName, string albedoPath, string normalPath)
        {
            string path = EnsureFolder(root, "Materials") + "/" + matName + ".mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;

            var albedo = albedoPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath) : null;
            var normal = normalPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath) : null;
            if (albedo) { if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo); if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo); }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (normal && mat.HasProperty("_BumpMap")) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);   // 옷·피부: 번들거리지 않게
            EditorUtility.SetDirty(mat);
            return mat;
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

        static string EnsureFolder(string parent, string name)
        {
            string path = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
            return path;
        }

        static void Say(string message)
        {
            Debug.Log("[Ajumma] " + message);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("아줌마", message, "OK");
        }

        static void Fail(string message)
        {
            Debug.LogError("[Ajumma] " + message);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("아줌마", message, "OK");
        }
    }
}
#endif
