// 마네킹 괴물 셋업 (에디터 전용).
// Model/mannequin.fbx 하나로 임포트 설정 · 머티리얼 · 애니메이터 · 프리팹을 만든다 (텍스처 없음: 흰 광택 플라스틱 단색).
//   - 프리팹(Mannequin.prefab)이 아직 없으면 스크립트가 컴파일된 직후 한 번 자동으로 돈다.
//   - 다시 만들 때: 메뉴 Out Of Service ▸ Monsters ▸ Mannequin ▸ 1. 셋업
//   - 씬에 놓을 때: 2. 마네킹 괴물 배치 (살아 있음) / 3. 진열 마네킹 배치 (안 움직임) — 씬 뷰가 보고 있는 바닥에 놓인다
// 만들어지는 것: Materials/*.mat, Mannequin.controller, Mannequin.prefab, MannequinDisplay.prefab
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace OutOfService
{
    [InitializeOnLoad]
    public static class MannequinSetup
    {
        const string Root = "Assets/OutOfService/Monsters/Mannequin";
        const string FbxPath = Root + "/Model/mannequin.fbx";
        const string MatDir = Root + "/Materials";
        const string ControllerPath = Root + "/Mannequin.controller";
        const string PrefabPath = Root + "/Mannequin.prefab";
        const string DisplayPrefabPath = Root + "/MannequinDisplay.prefab";
        const string Tag = "[Mannequin] ";

        static readonly string[] Clips = { "Idle", "Idle2", "Idle3", "Wrong", "Run", "Scream", "Attack" };
        static readonly string[] LoopClips = { "Idle", "Idle2", "Idle3", "Wrong", "Run" };
        static readonly string[] PoseClips = { "Idle", "Idle2", "Idle3", "Wrong" };

        static MannequinSetup()
        {
            EditorApplication.delayCall += AutoRun;
        }

        static void AutoRun()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool("OutOfService.MannequinSetup.Tried", false)) return;
            if (File.Exists(PrefabPath) || !File.Exists(FbxPath)) return;
            SessionState.SetBool("OutOfService.MannequinSetup.Tried", true);
            Debug.Log(Tag + "Mannequin.prefab 이 없어서 셋업을 자동으로 실행합니다.");
            Run(false);
        }

        [MenuItem("Out Of Service/Monsters/Mannequin/1. 셋업 (임포트 · 머티리얼 · 프리팹)")]
        public static void Setup()
        {
            Run(true);
        }

        static void Run(bool interactive)
        {
            try
            {
                if (!Build()) return;
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log(Tag + "완료: " + PrefabPath + ", " + DisplayPrefabPath);
                if (interactive) Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            }
            catch (System.Exception e)
            {
                Debug.LogError(Tag + "셋업 실패: " + e);
            }
        }

        static bool Build()
        {
            var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null) { Debug.LogError(Tag + FbxPath + " 를 찾을 수 없습니다."); return false; }

            // ---- 1. 머티리얼: 약간 광나는 흰 플라스틱 + 조금 어두운 관절 구슬
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materials");
            Material white = Plastic("Mannequin_White", new Color(0.90f, 0.90f, 0.88f), 0.72f);
            Material joint = Plastic("Mannequin_Joint", new Color(0.66f, 0.66f, 0.64f), 0.5f);
            AssetDatabase.SaveAssets();

            // ---- 2. 모델 임포트: Generic 리그, 이름 붙인 클립, 머티리얼 연결
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importBlendShapes = false;
            importer.importNormals = ModelImporterNormals.Import;              // 관절 단면의 날 선 모서리까지 맞춰 둔 노멀
            importer.importTangents = ModelImporterTangents.None;              // UV · 노멀맵 없음
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "MQ_White"), white);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "MQ_Joint"), joint);
            importer.SaveAndReimport();

            var clipDefs = new List<ModelImporterClipAnimation>();
            var seen = new HashSet<string>();
            foreach (ModelImporterClipAnimation c in importer.defaultClipAnimations)
            {
                string n = c.takeName;
                int bar = n.LastIndexOf('|');
                if (bar >= 0) n = n.Substring(bar + 1);
                if (!Clips.Contains(n) || !seen.Add(n)) continue;
                c.name = n;
                c.loopTime = LoopClips.Contains(n);
                clipDefs.Add(c);
            }
            importer.clipAnimations = clipDefs.ToArray();
            importer.SaveAndReimport();

            var clips = new Dictionary<string, AnimationClip>();
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(FbxPath))
            {
                var clip = o as AnimationClip;
                if (clip != null && !clip.name.StartsWith("__preview__")) clips[clip.name] = clip;
            }
            foreach (string n in Clips)
            {
                if (clips.ContainsKey(n)) continue;
                Debug.LogError(Tag + "mannequin.fbx 안에 '" + n + "' 클립이 없습니다. (찾은 클립: " + string.Join(", ", clips.Keys.ToArray()) + ")");
                return false;
            }

            // ---- 3. 애니메이터
            AnimatorController controller = BuildController(clips);

            // ---- 4. 프리팹 두 개: 살아 있는 것 / 진열용 (겉모습은 같다)
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            return SavePrefab(model, controller, white, joint, "Mannequin", PrefabPath, true)
                && SavePrefab(model, controller, white, joint, "MannequinDisplay", DisplayPrefabPath, false);
        }

        static bool SavePrefab(GameObject model, AnimatorController controller, Material white, Material joint, string name, string path, bool alive)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = name;
            try
            {
                Animator animator = instance.GetComponent<Animator>();
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

                Transform near = FindDeep(instance.transform, "Mannequin");
                Transform far = FindDeep(instance.transform, "Mannequin_LOD1");
                // FBX 루트와 메시 이름이 같을 수 있으므로 렌더러가 있는 쪽을 찾는다
                SkinnedMeshRenderer lod0 = null, lod1 = null;
                foreach (SkinnedMeshRenderer r in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (r.name == "Mannequin_LOD1") lod1 = r;
                    else if (r.name == "Mannequin") lod0 = r;
                }
                if (lod0 == null && near != null) lod0 = near.GetComponent<SkinnedMeshRenderer>();
                if (lod1 == null && far != null) lod1 = far.GetComponent<SkinnedMeshRenderer>();
                if (lod0 == null) { Debug.LogError(Tag + "스킨 메시 'Mannequin' 이 모델에 없습니다."); return false; }

                foreach (SkinnedMeshRenderer r in new[] { lod0, lod1 })
                {
                    if (r == null) continue;
                    // 머티리얼 슬롯 이름으로 연결 (MQ_White = 몸, MQ_Joint = 관절 구슬)
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                        mats[i] = mats[i] != null && mats[i].name.Contains("Joint") ? joint : white;
                    r.sharedMaterials = mats;
                    r.updateWhenOffscreen = false;
                    // 달리는 자세 · 팔 뻗는 자세까지 덮는 넉넉한 경계
                    r.localBounds = new Bounds(new Vector3(0f, 0f, 0f), Vector3.one * 3.2f);
                }

                if (lod1 != null)
                {
                    LODGroup group = instance.GetComponent<LODGroup>();
                    if (group == null) group = instance.AddComponent<LODGroup>();
                    group.SetLODs(new[]
                    {
                        new LOD(0.3f, new Renderer[] { lod0 }),     // 화면 높이의 30% 보다 크게 보일 때만 7만 삼각형
                        new LOD(0.004f, new Renderer[] { lod1 })    // 그 밖에는 1.3만 삼각형
                    });
                    group.RecalculateBounds();
                }

                CharacterController cc = instance.GetComponent<CharacterController>();
                if (cc == null) cc = instance.AddComponent<CharacterController>();
                cc.height = 1.8f; cc.radius = 0.25f; cc.center = new Vector3(0f, 0.9f, 0f); cc.stepOffset = 0.3f;

                MannequinMonster ai = instance.GetComponent<MannequinMonster>();
                if (ai == null) ai = instance.AddComponent<MannequinMonster>();
                ai.animator = animator;
                ai.alive = alive;

                int layer = LayerMask.NameToLayer("Monster");
                if (layer >= 0) instance.layer = layer;

                PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
            return true;
        }

        [MenuItem("Out Of Service/Monsters/Mannequin/2. 마네킹 괴물을 씬에 배치 (살아 있음)")]
        public static void PlaceMonster()
        {
            Place(PrefabPath, "Place Mannequin Monster", "플레이어가 보고 있으면 굳고, 안 보면 달려옵니다");
        }

        [MenuItem("Out Of Service/Monsters/Mannequin/3. 진열 마네킹을 씬에 배치 (안 움직임)")]
        public static void PlaceDisplay()
        {
            Place(DisplayPrefabPath, "Place Display Mannequin", "움직이지 않는 진열 마네킹입니다");
        }

        static void Place(string path, string undo, string note)
        {
            if (!File.Exists(path)) Run(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError(Tag + "프리팹이 없습니다. 먼저 1. 셋업을 실행하세요."); return; }

            Vector3 pos = Vector3.zero;
            Quaternion rot = Quaternion.identity;
            SceneView view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                pos = view.pivot;
                RaycastHit hit;
                if (Physics.Raycast(view.pivot + Vector3.up * 2f, Vector3.down, out hit, 30f, ~0, QueryTriggerInteraction.Ignore)) pos = hit.point;
                // 씬 뷰 카메라 쪽을 보게 놓는다
                Vector3 toCam = view.camera != null ? view.camera.transform.position - pos : Vector3.forward;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.01f) rot = Quaternion.LookRotation(toCam.normalized, Vector3.up);
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetPositionAndRotation(pos, rot);
            Undo.RegisterCreatedObjectUndo(go, undo);
            Selection.activeGameObject = go;
            Debug.Log(Tag + "배치: " + go.name + " @ " + pos.ToString("0.0") + "  (" + note + ")");
        }

        // ------------------------------------------------------------------ 애니메이터
        // 진열 자세 4개(Idle, Idle2, Idle3, Wrong)와 Run 은 MannequinMonster 가 이름으로 직접 틀고,
        // Scream · Attack 트리거는 잡힘 컷신(CaughtCutscene)이 당긴다. Speed 는 컷신이 0 으로 넣는 값이라 자리만 있다.
        static AnimatorController BuildController(Dictionary<string, AnimationClip> clips)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Scream", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

            for (int i = 0; i < PoseClips.Length; i++)
            {
                AnimatorState st = sm.AddState(PoseClips[i], new Vector3(300f, 70f * i, 0f));
                st.motion = clips[PoseClips[i]];
                if (i == 0) sm.defaultState = st;
            }
            AnimatorState run = sm.AddState("Run", new Vector3(560f, 0f, 0f));
            run.motion = clips["Run"];

            AnimatorState scream = sm.AddState("Scream", new Vector3(560f, 140f, 0f));
            scream.motion = clips["Scream"];
            AnimatorState attack = sm.AddState("Attack", new Vector3(560f, 210f, 0f));
            attack.motion = clips["Attack"];
            foreach (AnimatorState to in new[] { scream, attack })
            {
                AnimatorStateTransition t = sm.AddAnyStateTransition(to);
                t.AddCondition(AnimatorConditionMode.If, 0f, to == scream ? "Scream" : "Attack");
                t.hasExitTime = false;
                t.duration = 0.04f;                 // 마네킹은 부드럽게 넘어가지 않는다: 툭 꺾인다
                t.canTransitionToSelf = false;
            }

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        // ------------------------------------------------------------------ 머티리얼
        static Material Plastic(string name, Color color, float smoothness)
        {
            RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
            string rpName = rp != null ? rp.GetType().Name : "";
            Shader shader = null;
            if (rpName.Contains("Universal")) shader = Shader.Find("Universal Render Pipeline/Lit");
            else if (rpName.Contains("HDRenderPipeline")) shader = Shader.Find("HDRP/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            string path = MatDir + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                Transform r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
#endif
