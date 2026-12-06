// 시식 코너 아줌마 셋업 (에디터 전용).
// ajumma.fbx 와 Textures/ 의 파일만으로 임포트 설정 · 머티리얼 · 애니메이터 · 프리팹을 만든다.
//   - 프리팹(Ajumma.prefab)이 아직 없으면 스크립트가 컴파일된 직후 한 번 자동으로 돈다 (git pull 후 손댈 것 없음).
//   - 다시 만들 때: 메뉴 Out Of Service ▸ Monsters ▸ Ajumma ▸ 1. 셋업
//   - 씬에 놓을 때: 메뉴 Out Of Service ▸ Monsters ▸ Ajumma ▸ 2. 시식 코너를 씬에 배치 (씬 뷰가 보고 있는 바닥에 놓인다)
// 만들어지는 것: Materials/*.mat, Ajumma.controller, Ajumma.prefab, AjummaSamplingBooth.prefab
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace BunnyMonsterKit
{
    [InitializeOnLoad]
    public static class AjummaSetup
    {
        const string Root = "Assets/OutOfService/Monsters/Ajumma";
        const string FbxPath = Root + "/Model/ajumma.fbx";
        const string BoothFbxPath = Root + "/Model/sampling_booth.fbx";
        const string TexDir = Root + "/Textures";
        const string MatDir = Root + "/Materials";
        const string ControllerPath = Root + "/Ajumma.controller";
        const string PrefabPath = Root + "/Ajumma.prefab";
        const string BoothPrefabPath = Root + "/AjummaSamplingBooth.prefab";
        const string Tag = "[Ajumma] ";

        // 기는 클립의 제자리 보폭 속도 (m/s, Blender 리그 기준) 와 게임 속도
        const float NativeWalk = 0.46f, NativeRun = 4.37f;
        const float WalkSpeed = 0.6f, RunSpeed = 4.0f;

        static readonly string[] Clips = { "Idle", "Offer", "Beckon", "Transform", "M_Idle", "M_Walk", "M_Run", "M_Attack", "M_Scream", "M_Search" };
        static readonly string[] LoopClips = { "Idle", "Offer", "Beckon", "M_Idle", "M_Walk", "M_Run", "M_Search" };
        // 스킨 메시 순서 = AjummaSampler.renderers 순서
        static readonly string[] Parts = { "Ajumma_Skin", "Ajumma_Eyes", "Ajumma_Mouth", "Ajumma_Hair", "Ajumma_Outfit" };
        static readonly string[] PropMats = { "Prop_Tray", "Prop_Food", "Prop_Pick", "Prop_Guard" };

        static AjummaSetup()
        {
            EditorApplication.delayCall += AutoRun;
        }

        static void AutoRun()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool("OutOfService.AjummaSetup.Tried", false)) return;
            if (File.Exists(PrefabPath) || !File.Exists(FbxPath)) return;
            SessionState.SetBool("OutOfService.AjummaSetup.Tried", true);
            Debug.Log(Tag + "Ajumma.prefab 이 없어서 셋업을 자동으로 실행합니다.");
            Run(false);
        }

        [MenuItem("Out Of Service/Monsters/Ajumma/1. 셋업 (임포트 · 머티리얼 · 프리팹)")]
        public static void Setup()
        {
            Run(true);
        }

        static void Run(bool interactive)
        {
            try
            {
                string prefab = Build();
                if (prefab == null) return;
                string booth = BuildBooth();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log(Tag + "완료: " + prefab + (booth != null ? ", " + booth : ""));
                if (interactive) Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(booth ?? prefab);
            }
            catch (System.Exception e)
            {
                Debug.LogError(Tag + "셋업 실패: " + e);
            }
        }

        // ------------------------------------------------------------------ 모델 → 프리팹
        static string Build()
        {
            var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null) { Debug.LogError(Tag + FbxPath + " 를 찾을 수 없습니다."); return null; }

            // ---- 1. 텍스처 임포트 설정
            ConfigureTexture("ajumma_skin_albedo", TextureImporterType.Default, true, 4096);
            ConfigureTexture("ajumma_skin_m_albedo", TextureImporterType.Default, true, 4096);
            ConfigureTexture("ajumma_skin_normal", TextureImporterType.NormalMap, false, 4096);
            ConfigureTexture("ajumma_skin_m_normal", TextureImporterType.NormalMap, false, 4096);
            ConfigureTexture("ajumma_skin_mask", TextureImporterType.Default, false, 2048);
            ConfigureTexture("ajumma_skin_m_mask", TextureImporterType.Default, false, 2048);
            ConfigureTexture("ajumma_outfit_albedo", TextureImporterType.Default, true, 4096);
            ConfigureTexture("ajumma_outfit_normal", TextureImporterType.NormalMap, false, 2048);
            ConfigureTexture("ajumma_outfit_mask", TextureImporterType.Default, false, 2048);
            ConfigureTexture("ajumma_mouth_albedo", TextureImporterType.Default, true, 1024);
            ConfigureTexture("ajumma_mouth_m_albedo", TextureImporterType.Default, true, 1024);
            ConfigureTexture("ajumma_mouth_mask", TextureImporterType.Default, false, 1024);
            ConfigureTexture("ajumma_eye_albedo", TextureImporterType.Default, true, 1024);
            ConfigureTexture("ajumma_eye_m_albedo", TextureImporterType.Default, true, 1024);
            // 머리카락: 가닥마다 팔레트의 한 칸을 읽는다 → 밉맵·보간 없이
            ConfigureTexture("ajumma_hair_albedo", TextureImporterType.Default, true, 64, false, FilterMode.Point);

            // ---- 2. 머티리얼 (사람 / 괴물 세트)
            EnsureFolder(Root, "Materials");
            var human = new Material[Parts.Length];
            var monster = new Material[Parts.Length];
            human[0] = LitMaterial("Ajumma_Skin", "ajumma_skin_albedo", "ajumma_skin_normal", "ajumma_skin_mask", 0.85f, false);
            monster[0] = LitMaterial("Ajumma_Skin_Monster", "ajumma_skin_m_albedo", "ajumma_skin_m_normal", "ajumma_skin_m_mask", 1.0f, false);
            human[1] = LitMaterial("Ajumma_Eyes", "ajumma_eye_albedo", null, null, 0.86f, false);
            monster[1] = LitMaterial("Ajumma_Eyes_Monster", "ajumma_eye_m_albedo", null, null, 0.86f, false);
            human[2] = LitMaterial("Ajumma_Mouth", "ajumma_mouth_albedo", null, "ajumma_mouth_mask", 1.0f, false);
            monster[2] = LitMaterial("Ajumma_Mouth_Monster", "ajumma_mouth_m_albedo", null, "ajumma_mouth_mask", 1.0f, false);
            human[3] = monster[3] = LitMaterial("Ajumma_Hair", "ajumma_hair_albedo", null, null, 0.45f, true);
            human[4] = monster[4] = LitMaterial("Ajumma_Outfit", "ajumma_outfit_albedo", "ajumma_outfit_normal", "ajumma_outfit_mask", 1.0f, true);
            var props = new Dictionary<string, Material>();
            foreach (string n in PropMats) props[n] = PropMaterial(n);
            AssetDatabase.SaveAssets();

            // ---- 3. 모델 임포트 설정: Generic 리그, 블렌드셰이프, 이름 붙인 클립, 머티리얼 연결
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importBlendShapes = true;
            importer.importNormals = ModelImporterNormals.Import;              // 입 찢어지는 선이 닫혀 있을 때 안 보이도록 맞춘 노멀
            importer.importBlendShapeNormals = ModelImporterNormals.None;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            for (int i = 0; i < Parts.Length; i++)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), Parts[i]), human[i]);
            foreach (var kv in props)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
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
                Debug.LogError(Tag + "ajumma.fbx 안에 '" + n + "' 클립이 없습니다. (찾은 클립: " + string.Join(", ", clips.Keys.ToArray()) + ")");
                return null;
            }

            // ---- 4. 애니메이터
            AnimatorController controller = BuildController(clips);

            // ---- 5. 프리팹 (모델의 변형: FBX 를 다시 내보내도 연결이 유지된다)
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = "Ajumma";
            try
            {
                Animator animator = instance.GetComponent<Animator>();
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

                var smrs = new SkinnedMeshRenderer[Parts.Length];
                for (int i = 0; i < Parts.Length; i++)
                {
                    Transform t = FindDeep(instance.transform, Parts[i]);
                    smrs[i] = t != null ? t.GetComponent<SkinnedMeshRenderer>() : null;
                    if (smrs[i] == null) { Debug.LogError(Tag + "스킨 메시 '" + Parts[i] + "' 가 모델에 없습니다."); return null; }
                    smrs[i].sharedMaterial = human[i];
                    smrs[i].updateWhenOffscreen = false;
                    // 사람 자세와 긴 팔다리로 기는 자세를 모두 덮는 넉넉한 경계 (루트 뼈 기준 정육면체)
                    smrs[i].localBounds = new Bounds(Vector3.zero, Vector3.one * 3.8f);
                }

                CharacterController cc = instance.GetComponent<CharacterController>();
                if (cc == null) cc = instance.AddComponent<CharacterController>();
                cc.height = 1.6f; cc.radius = 0.28f; cc.center = new Vector3(0f, 0.8f, 0f); cc.stepOffset = 0.3f;

                // 추격은 팀의 괴물 AI 를 그대로 쓴다. 변신이 끝날 때 AjummaSampler 가 켠다.
                BunnyMonster ai = instance.GetComponent<BunnyMonster>();
                if (ai == null) ai = instance.AddComponent<BunnyMonster>();
                ai.enabled = false;
                ai.monsterScale = 1f;
                ai.applyScaleOnAwake = false;
                ai.walkSpeed = WalkSpeed;
                ai.runSpeed = RunSpeed;
                ai.patrolSpeed = WalkSpeed;
                ai.investigateSpeed = 2.0f;
                ai.chaseSpeed = RunSpeed;
                ai.attackRange = 1.7f;

                AjummaSampler sampler = instance.GetComponent<AjummaSampler>();
                if (sampler == null) sampler = instance.AddComponent<AjummaSampler>();
                sampler.animator = animator;
                sampler.renderers = smrs;
                sampler.humanMaterials = human;
                sampler.monsterMaterials = monster;
                sampler.monster = ai;
                sampler.tray = FindDeep(instance.transform, "HeldTray");
                sampler.sample = FindDeep(instance.transform, "HeldSample");
                sampler.mouthGuard = FindDeep(instance.transform, "MouthGuard");
                if (sampler.tray == null || sampler.sample == null || sampler.mouthGuard == null)
                    Debug.LogWarning(Tag + "소품(HeldTray / HeldSample / MouthGuard) 중 일부를 찾지 못했습니다.");

                PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
            return PrefabPath;
        }

        // 시식 코너 = 테이블 소품 + 그 뒤에 선 아줌마
        static string BuildBooth()
        {
            var boothModel = AssetDatabase.LoadAssetAtPath<GameObject>(BoothFbxPath);
            var ajumma = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (boothModel == null || ajumma == null) return null;

            ConfigureTexture("booth_albedo", TextureImporterType.Default, true, 2048);
            Material boothMat = LitMaterial("Booth_Mat", "booth_albedo", null, null, 0.25f, true);
            var bi = AssetImporter.GetAtPath(BoothFbxPath) as ModelImporter;
            if (bi != null)
            {
                bi.animationType = ModelImporterAnimationType.None;
                bi.importAnimation = false;
                bi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                bi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Booth_Mat"), boothMat);
                bi.SaveAndReimport();
                boothModel = AssetDatabase.LoadAssetAtPath<GameObject>(BoothFbxPath);
            }

            var root = new GameObject("AjummaSamplingBooth");
            try
            {
                var table = (GameObject)PrefabUtility.InstantiatePrefab(boothModel);
                table.name = "Booth";
                table.transform.SetParent(root.transform, false);
                Transform body = null;
                foreach (MeshRenderer mr in table.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.sharedMaterial = boothMat;
                    if (mr.name.StartsWith("HeldSample")) mr.gameObject.SetActive(false);   // 아줌마 손에 든 것을 쓴다
                    else body = mr.transform;
                }
                // 테이블 상판 크기의 상자 하나 (뒤쪽 가격표·아줌마 자리까지 덮지 않도록 직접 잡는다)
                BoxCollider box = null;
                if (body != null)
                {
                    box = body.gameObject.AddComponent<BoxCollider>();
                    Vector3 c = body.InverseTransformPoint(root.transform.TransformPoint(new Vector3(0f, 0.39f, -0.30f)));
                    Vector3 s = body.InverseTransformVector(root.transform.TransformVector(new Vector3(1.24f, 0.78f, 0.64f)));
                    box.center = c;
                    box.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                }

                var aj = (GameObject)PrefabUtility.InstantiatePrefab(ajumma);
                aj.transform.SetParent(root.transform, false);
                // 테이블 뒤, 팬 쪽에 서서 통로(+Z)를 본다 (가운데 뒤에는 '시식' 팻말이 있다)
                aj.transform.localPosition = new Vector3(0.30f, 0f, -0.84f);
                AjummaSampler sampler = aj.GetComponent<AjummaSampler>();
                if (sampler != null && body != null)
                {
                    sampler.table = body;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(sampler);
                }

                PrefabUtility.SaveAsPrefabAsset(root, BoothPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            return BoothPrefabPath;
        }

        [MenuItem("Out Of Service/Monsters/Ajumma/2. 시식 코너를 씬에 배치")]
        public static void PlaceInScene()
        {
            if (!File.Exists(BoothPrefabPath) && !File.Exists(PrefabPath)) Run(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoothPrefabPath);
            if (prefab == null) prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) { Debug.LogError(Tag + "프리팹이 없습니다. 먼저 1. 셋업을 실행하세요."); return; }

            Vector3 pos = Vector3.zero;
            Quaternion rot = Quaternion.identity;
            SceneView view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                pos = view.pivot;
                RaycastHit hit;
                if (Physics.Raycast(view.pivot + Vector3.up * 2f, Vector3.down, out hit, 30f, ~0, QueryTriggerInteraction.Ignore)) pos = hit.point;
                // 씬 뷰 카메라 쪽(손님이 오는 쪽)을 보게 놓는다
                Vector3 toCam = view.camera != null ? view.camera.transform.position - pos : Vector3.forward;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.01f) rot = Quaternion.LookRotation(toCam.normalized, Vector3.up);
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetPositionAndRotation(pos, rot);
            Undo.RegisterCreatedObjectUndo(go, "Place Ajumma Sampling Booth");
            Selection.activeGameObject = go;
            Debug.Log(Tag + "배치: " + go.name + " @ " + pos.ToString("0.0") + "  (플레이어가 다가가면 부르고, 거절하면 변신해서 쫓아옵니다)");
        }

        // ------------------------------------------------------------------ 애니메이터
        // 사람 상태(Idle / Offer / Beckon) → Transform → 기는 상태(M_Locomotion 블렌드 트리, M_Attack, M_Scream, M_Search).
        // 기는 상태의 파라미터(Speed, Attack, Scream)는 BunnyMonster 가, Search 는 AjummaSampler 가 넣는다.
        static AnimatorController BuildController(Dictionary<string, AnimationClip> clips)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            foreach (string b in new[] { "Offer", "Beckon", "Search" }) ctrl.AddParameter(b, AnimatorControllerParameterType.Bool);
            foreach (string t in new[] { "Transform", "Attack", "Scream" }) ctrl.AddParameter(t, AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

            AnimatorState idle = sm.AddState("Idle", new Vector3(300f, 0f, 0f)); idle.motion = clips["Idle"];
            AnimatorState offer = sm.AddState("Offer", new Vector3(560f, -80f, 0f)); offer.motion = clips["Offer"];
            AnimatorState beckon = sm.AddState("Beckon", new Vector3(560f, 80f, 0f)); beckon.motion = clips["Beckon"];
            AnimatorState trans = sm.AddState("Transform", new Vector3(300f, 200f, 0f)); trans.motion = clips["Transform"];
            sm.defaultState = idle;
            Toggle(idle, offer, "Offer", 0.3f);
            Toggle(idle, beckon, "Beckon", 0.3f);
            foreach (AnimatorState st in new[] { idle, offer, beckon })
            {
                AnimatorStateTransition tr = st.AddTransition(trans);
                tr.AddCondition(AnimatorConditionMode.If, 0f, "Transform");
                tr.hasExitTime = false; tr.duration = 0.15f;
            }

            BlendTree tree;
            AnimatorState loco = ctrl.CreateBlendTreeInController("M_Locomotion", out tree, 0);
            tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
            tree.AddChild(clips["M_Idle"], 0f);
            tree.AddChild(clips["M_Walk"], WalkSpeed);
            tree.AddChild(clips["M_Run"], RunSpeed);
            // 발이 미끄러지지 않도록 클립 재생 속도를 게임 속도에 맞춘다
            ChildMotion[] children = tree.children;
            children[1].timeScale = WalkSpeed / NativeWalk;
            children[2].timeScale = RunSpeed / NativeRun;
            tree.children = children;

            AnimatorStateTransition done = trans.AddTransition(loco);
            done.hasExitTime = true; done.exitTime = 0.99f; done.duration = 0.05f;

            AnimatorState attack = sm.AddState("M_Attack", new Vector3(620f, 360f, 0f)); attack.motion = clips["M_Attack"];
            AnimatorState scream = sm.AddState("M_Scream", new Vector3(620f, 220f, 0f)); scream.motion = clips["M_Scream"];
            AnimatorState search = sm.AddState("M_Search", new Vector3(620f, 500f, 0f)); search.motion = clips["M_Search"];
            AnimatorState[] crawl = { loco, search, attack, scream };
            foreach (AnimatorState from in crawl)
            {
                if (from != attack) Triggered(from, attack, "Attack");
                if (from != scream) Triggered(from, scream, "Scream");
            }
            foreach (AnimatorState st in new[] { attack, scream })
            {
                AnimatorStateTransition back = st.AddTransition(loco);
                back.hasExitTime = true; back.exitTime = 0.9f; back.duration = 0.15f;
            }
            Toggle(loco, search, "Search", 0.25f);

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        static void Toggle(AnimatorState off, AnimatorState on, string param, float duration)
        {
            AnimatorStateTransition a = off.AddTransition(on);
            a.AddCondition(AnimatorConditionMode.If, 0f, param); a.hasExitTime = false; a.duration = duration;
            AnimatorStateTransition b = on.AddTransition(off);
            b.AddCondition(AnimatorConditionMode.IfNot, 0f, param); b.hasExitTime = false; b.duration = duration;
        }

        static void Triggered(AnimatorState from, AnimatorState to, string trigger)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.AddCondition(AnimatorConditionMode.If, 0f, trigger); t.hasExitTime = false; t.duration = 0.1f;
        }

        // ------------------------------------------------------------------ 텍스처 · 머티리얼
        static string TexPath(string name)
        {
            string p = TexDir + "/" + name + ".png";
            return File.Exists(p) ? p : null;
        }

        static Texture2D Tex(string name)
        {
            if (name == null) return null;
            string p = TexPath(name);
            if (p == null) { Debug.LogWarning(Tag + "텍스처 없음: " + name + ".png"); return null; }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        static void ConfigureTexture(string name, TextureImporterType type, bool srgb, int maxSize, bool mipmaps = true, FilterMode filter = FilterMode.Bilinear)
        {
            string p = TexPath(name);
            if (p == null) return;
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) return;
            bool dirty = false;
            if (ti.textureType != type) { ti.textureType = type; dirty = true; }
            if (type != TextureImporterType.NormalMap && ti.sRGBTexture != srgb) { ti.sRGBTexture = srgb; dirty = true; }
            if (ti.maxTextureSize != maxSize) { ti.maxTextureSize = maxSize; dirty = true; }
            if (ti.mipmapEnabled != mipmaps) { ti.mipmapEnabled = mipmaps; dirty = true; }
            if (ti.filterMode != filter) { ti.filterMode = filter; dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }

        static Material LoadOrCreate(string name, Shader shader)
        {
            string path = MatDir + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;
            return mat;
        }

        // mask: R 금속성(0), G 오클루전, A 매끄러움.  smoothness: 마스크가 있으면 그 배율, 없으면 값 그대로.
        static Material LitMaterial(string name, string albedo, string normal, string mask, float smoothness, bool doubleSided)
        {
            Shader shader; string pipeline;
            PickShader(out shader, out pipeline);
            Material mat = LoadOrCreate(name, shader);
            Texture2D a = Tex(albedo), n = Tex(normal), m = Tex(mask);

            if (pipeline == "hdrp")
            {
                SetTexture(mat, "_BaseColorMap", a);
                if (n != null && mat.HasProperty("_NormalMap")) { mat.SetTexture("_NormalMap", n); mat.EnableKeyword("_NORMALMAP"); mat.EnableKeyword("_NORMALMAP_TANGENT_SPACE"); }
                if (m != null && mat.HasProperty("_MaskMap")) { mat.SetTexture("_MaskMap", m); mat.EnableKeyword("_MASKMAP"); }
                SetFloat(mat, "_Metallic", 0f);
                SetFloat(mat, "_Smoothness", smoothness);
                if (doubleSided) { SetFloat(mat, "_DoubleSidedEnable", 1f); SetFloat(mat, "_CullMode", 0f); mat.EnableKeyword("_DOUBLESIDED_ON"); }
            }
            else
            {
                SetTexture(mat, "_BaseMap", a);
                SetTexture(mat, "_MainTex", a);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
                if (n != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", n);
                    SetFloat(mat, "_BumpScale", 1f);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (m != null && mat.HasProperty("_MetallicGlossMap"))
                {
                    mat.SetTexture("_MetallicGlossMap", m);                  // 매끄러움 = 알파
                    mat.EnableKeyword(pipeline == "urp" ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP");
                    SetFloat(mat, "_SmoothnessTextureChannel", 0f);
                    SetFloat(mat, "_GlossMapScale", smoothness);
                }
                if (m != null && mat.HasProperty("_OcclusionMap"))
                {
                    mat.SetTexture("_OcclusionMap", m);                      // 오클루전 = G
                    SetFloat(mat, "_OcclusionStrength", 1f);
                    if (pipeline == "urp") mat.EnableKeyword("_OCCLUSIONMAP");
                }
                SetFloat(mat, "_Metallic", 0f);
                SetFloat(mat, "_Smoothness", smoothness);
                SetFloat(mat, "_Glossiness", smoothness);
                if (doubleSided && pipeline == "urp") { SetFloat(mat, "_Cull", (float)CullMode.Off); mat.doubleSidedGI = true; }
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // 손에 든 소품(쟁반·만두·이쑤시개)은 단색, 투명 마스크는 반투명
        static Material PropMaterial(string name)
        {
            Color c = name.Contains("Tray") ? new Color(0.92f, 0.92f, 0.90f) : name.Contains("Food") ? new Color(0.78f, 0.52f, 0.24f)
                    : name.Contains("Pick") ? new Color(0.86f, 0.74f, 0.52f) : new Color(0.9f, 0.95f, 1f, 0.22f);
            bool clear = name.Contains("Guard");
            Shader shader; string pipeline;
            PickShader(out shader, out pipeline);
            Material mat = LoadOrCreate(name, shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            SetFloat(mat, "_Metallic", 0f);
            SetFloat(mat, "_Glossiness", clear ? 0.95f : 0.4f);
            SetFloat(mat, "_Smoothness", clear ? 0.95f : 0.4f);
            if (clear)
            {
                if (pipeline == "urp")
                {
                    SetFloat(mat, "_Surface", 1f); SetFloat(mat, "_Blend", 0f);
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    SetFloat(mat, "_SrcBlend", (float)BlendMode.SrcAlpha);
                    SetFloat(mat, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    SetFloat(mat, "_ZWrite", 0f);
                    SetFloat(mat, "_Cull", (float)CullMode.Off);
                }
                else if (pipeline != "hdrp")
                {
                    SetFloat(mat, "_Mode", 3f);
                    mat.SetOverrideTag("RenderType", "Transparent");
                    SetFloat(mat, "_SrcBlend", (float)BlendMode.One);
                    SetFloat(mat, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    SetFloat(mat, "_ZWrite", 0f);
                    mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                }
                mat.renderQueue = 3000;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void PickShader(out Shader shader, out string pipeline)
        {
            RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
            string rpName = rp != null ? rp.GetType().Name : "";
            shader = null;
            pipeline = "builtin";
            if (rpName.Contains("Universal")) { shader = Shader.Find("Universal Render Pipeline/Lit"); pipeline = "urp"; }
            else if (rpName.Contains("HDRenderPipeline")) { shader = Shader.Find("HDRP/Lit"); pipeline = "hdrp"; }
            if (shader == null) { shader = Shader.Find("Standard"); pipeline = "builtin"; }
        }

        static void SetTexture(Material mat, string prop, Texture tex)
        {
            if (tex != null && mat.HasProperty(prop)) mat.SetTexture(prop, tex);
        }

        static void SetFloat(Material mat, string prop, float value)
        {
            if (mat.HasProperty(prop)) mat.SetFloat(prop, value);
        }

        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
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
