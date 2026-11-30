#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace OutOfService.EditorTools
{
    /// <summary>
    /// Mixamo 캐릭터(Assets/Characters/Player)를 플레이어 몸으로 쓰기 위한 자동 설정.
    ///  1) 캐릭터 FBX → Humanoid 리그, 텍스처 추출
    ///  2) 애니메이션 FBX 32개 → 캐릭터 아바타 복사, 반복/제자리 설정, 클립 이름 = 파일 이름
    ///  3) Animator Controller (Player_Body.controller) 생성
    ///  4) 근무복 텍스처(흰 셔츠 → 남색) · 재질 · 몸 프리팹 2개 생성
    /// 메뉴: OutOfService > 플레이어 캐릭터 설정 (QA 테스트 씬 만들기도 자동 호출)
    /// 캐릭터 FBX 가 없으면 아무것도 안 함 (기존 임시 몸 모델 사용).
    /// </summary>
    public static class PlayerCharacterSetup
    {
        public const string Dir = "Assets/Characters/Player";
        public const string CharPath = Dir + "/Ch01_nonPBR.fbx";
        public const string AnimDir = Dir + "/Animations";
        public const string GenDir = Dir + "/Generated";
        public const string ControllerPath = GenDir + "/Player_Body.controller";

        public class Result
        {
            public GameObject bodyCasual, bodyUniform;
            /// <summary>1인칭 진짜 팔 (Mixamo 팔 메시 + IK)</summary>
            public GameObject armsCasual, armsUniform;
        }

        // 반복 재생할 클립
        private static readonly HashSet<string> Looping = new HashSet<string>
        {
            "Breathing_Idle", "Walking", "Walking_Backwards", "Left_Strafe_Walking", "Right_Strafe_Walking",
            "Running", "Running_Backward", "Left_Strafe_Running", "Right_Strafe_Running", "Sneak_Walk",
            "Crouch_Idle", "Crouched_Walking", "Crouched_Walking_Backwards", "Crouch_Walk_Left", "Crouch_Walk_Right",
            "Injured_Idle", "Injured_Walk", "Terrified", "Falling_Idle", "Kneeling_Idle", "Looking_Around",
        };

        public static bool HasCharacter { get { return File.Exists(CharPath); } }

        [MenuItem("OutOfService/플레이어 캐릭터 설정 (Mixamo)", priority = 30)]
        public static void SetupMenu()
        {
            Result r = Setup();
            if (r == null) EditorUtility.DisplayDialog("플레이어 캐릭터", CharPath + " 가 없습니다.", "확인");
            else EditorUtility.DisplayDialog("플레이어 캐릭터", "설정 완료. QA 테스트 씬을 다시 만들면 적용됩니다.", "확인");
        }

        /// <returns>캐릭터가 없으면 null</returns>
        public static Result Setup() { return Setup(null); }

        /// <param name="models">1인칭 팔의 손 위치·소켓 틀로 쓸 절차적 팔 모델 (null 이면 새로 만듦)</param>
        public static Result Setup(ProceduralModels.Set models)
        {
            if (!HasCharacter) return null;
            EnsureFolder(Dir, "Generated");
            Avatar avatar = ConfigureCharacter();
            if (avatar == null || !avatar.isHuman)
            {
                Debug.LogError("[PlayerCharacterSetup] Humanoid 아바타 생성 실패: " + CharPath);
                return null;
            }
            Dictionary<string, AnimationClip> clips = ConfigureAnimations(avatar);
            AnimatorController controller = BuildController(clips);

            var r = new Result();
            Material casual = CharacterMaterial(false);
            Material uniform = CharacterMaterial(true);
            r.bodyCasual = BodyPrefab("Body_Player_Casual", controller, casual);
            r.bodyUniform = BodyPrefab("Body_Player_MartUniform", controller, uniform);
            TuneTimeScales(controller, r.bodyCasual);

            if (models == null) models = ProceduralModels.BuildAll();
            r.armsCasual = ArmsPrefab("Arms_Player_Casual", models.armsCasual, casual);
            r.armsUniform = ArmsPrefab("Arms_Player_MartUniform", models.armsUniform, uniform);
            AssetDatabase.SaveAssets();
            return r;
        }

        // ───────────────────────── 1) 캐릭터 ─────────────────────────

        private static Avatar ConfigureCharacter()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(CharPath);
            if (imp == null) return null;
            bool dirty = false;
            if (imp.animationType != ModelImporterAnimationType.Human) { imp.animationType = ModelImporterAnimationType.Human; dirty = true; }
            if (imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; dirty = true; }
            if (imp.importAnimation) { imp.importAnimation = false; dirty = true; }
            if (imp.importCameras || imp.importLights) { imp.importCameras = false; imp.importLights = false; dirty = true; }
            if (dirty) imp.SaveAndReimport();

            // 내장 텍스처를 꺼내 둠 (근무복 색 바꾸기·재질 직접 관리용)
            string texDir = Dir + "/Textures";
            if (!AssetDatabase.IsValidFolder(texDir))
            {
                EnsureFolder(Dir, "Textures");
                imp.ExtractTextures(texDir);
                AssetDatabase.Refresh();
            }
            return AssetDatabase.LoadAllAssetsAtPath(CharPath).OfType<Avatar>().FirstOrDefault();
        }

        // ───────────────────────── 2) 애니메이션 ─────────────────────────

        private static Dictionary<string, AnimationClip> ConfigureAnimations(Avatar avatar)
        {
            var result = new Dictionary<string, AnimationClip>();
            if (!AssetDatabase.IsValidFolder(AnimDir)) return result;
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { AnimDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                if (imp == null) continue;

                bool loop = Looping.Contains(name);
                // 점프는 높이를 CharacterController 가 만들므로 클립의 위아래 움직임은 버림 (안 그러면 두 배로 뜸)
                bool bakeY = name != "Jump";
                bool dirty = imp.animationType != ModelImporterAnimationType.Human
                             || imp.avatarSetup != ModelImporterAvatarSetup.CopyFromOther
                             || imp.sourceAvatar != avatar
                             || imp.clipAnimations.Length != 1
                             || imp.clipAnimations[0].name != name
                             || imp.clipAnimations[0].loopTime != loop
                             || !imp.clipAnimations[0].lockRootRotation
                             || imp.clipAnimations[0].lockRootHeightY != bakeY;
                if (dirty)
                {
                    imp.animationType = ModelImporterAnimationType.Human;
                    imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    imp.sourceAvatar = avatar;
                    imp.importAnimation = true;
                    imp.SaveAndReimport(); // defaultClipAnimations 가 Humanoid 기준으로 다시 만들어지도록 먼저 한 번

                    ModelImporterClipAnimation[] defs = imp.defaultClipAnimations;
                    if (defs.Length == 0) { Debug.LogWarning("[PlayerCharacterSetup] 클립 없음: " + path); continue; }
                    ModelImporterClipAnimation c = defs[0];
                    c.name = name;
                    c.loopTime = loop;
                    c.loopPose = loop;
                    // 이동은 CharacterController 가 하므로 루트 움직임은 전부 자세에 굽거나 버림 (몸이 제자리에 있게)
                    c.lockRootRotation = true; c.keepOriginalOrientation = true;
                    c.lockRootHeightY = bakeY; c.keepOriginalPositionY = false; c.heightFromFeet = true; // 발 기준 → 앉기 자세에서도 발이 바닥에
                    c.lockRootPositionXZ = false; // 굽지 않음 → applyRootMotion 꺼져 있으니 수평 이동은 버려짐
                    imp.clipAnimations = new[] { c };
                    imp.SaveAndReimport();
                }
                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .FirstOrDefault(a => !a.name.StartsWith("__preview__"));
                if (clip != null) result[name] = clip;
            }
            return result;
        }

        // ───────────────────────── 3) Animator Controller ─────────────────────────

        // 블렌드 트리 좌표 = 실제 이동 속도 (m/s, 몸 기준 X 오른쪽 · Y 앞)
        // timeScale = 원본 클립 보폭에 맞춰 발이 덜 미끄러지게
        // 블렌드 트리의 걷기 위치 = PlayerController 기본 걷기 속도
        private const float WalkSpeed = 2.2f; // PlayerController.walkSpeed 와 같게

        private static AnimatorController BuildController(Dictionary<string, AnimationClip> clips)
        {
            AssetDatabase.DeleteAsset(ControllerPath); // 매번 새로 (수동 수정은 복사본에서)
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            ac.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            ac.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Hidden", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Injured", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Use", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Pickup", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Fidget", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("AirTime", AnimatorControllerParameterType.Float);
            AnimatorControllerParameter[] ps = ac.parameters;
            foreach (var q in ps) if (q.name == "Grounded") q.defaultBool = true;
            ac.parameters = ps;

            AnimatorStateMachine sm = ac.layers[0].stateMachine;
            Vector3 pos = new Vector3(300, 0, 0);

            // 서서 이동
            BlendTree standTree;
            AnimatorState stand = ac.CreateBlendTreeInController("Locomotion", out standTree, 0);
            standTree.blendType = BlendTreeType.FreeformCartesian2D;
            standTree.blendParameter = "MoveX"; standTree.blendParameterY = "MoveY";
            Add2D(standTree, clips, "Breathing_Idle", 0f, 0f, 1f);
            Add2D(standTree, clips, "Walking", 0f, WalkSpeed, 1.6f);
            Add2D(standTree, clips, "Walking_Backwards", 0f, -WalkSpeed, 1.6f);
            Add2D(standTree, clips, "Left_Strafe_Walking", -WalkSpeed, 0f, 1.6f);
            Add2D(standTree, clips, "Right_Strafe_Walking", WalkSpeed, 0f, 1.6f);
            Add2D(standTree, clips, "Running", 0f, 5.5f, 1.2f);
            Add2D(standTree, clips, "Running_Backward", 0f, -5.5f, 1.2f);
            Add2D(standTree, clips, "Left_Strafe_Running", -5.5f, 0f, 1.2f);
            Add2D(standTree, clips, "Right_Strafe_Running", 5.5f, 0f, 1.2f);
            sm.defaultState = stand;

            // 다친 상태 (체력 낮음): 다친 채 서 있기 / 절뚝이며 걷기
            BlendTree injTree;
            AnimatorState injured = ac.CreateBlendTreeInController("Injured", out injTree, 0);
            injTree.blendType = BlendTreeType.Simple1D;
            injTree.blendParameter = "Speed";
            injTree.useAutomaticThresholds = false;
            AddChild(injTree, clips, "Injured_Idle", 0f, 1f);
            AddChild(injTree, clips, "Injured_Walk", WalkSpeed, 1.7f);

            // 앉기
            BlendTree crouchTree;
            AnimatorState crouch = ac.CreateBlendTreeInController("Crouch", out crouchTree, 0);
            crouchTree.blendType = BlendTreeType.FreeformCartesian2D;
            crouchTree.blendParameter = "MoveX"; crouchTree.blendParameterY = "MoveY";
            Add2D(crouchTree, clips, "Crouch_Idle", 0f, 0f, 1f);
            Add2D(crouchTree, clips, "Crouched_Walking", 0f, 1.5f, 1.3f);
            Add2D(crouchTree, clips, "Crouched_Walking_Backwards", 0f, -1.5f, 1.3f);
            Add2D(crouchTree, clips, "Crouch_Walk_Left", -1.5f, 0f, 1.3f);
            Add2D(crouchTree, clips, "Crouch_Walk_Right", 1.5f, 0f, 1.3f);

            AnimatorState hidden = State(sm, "Hidden", clips, "Terrified");     // 숨어서 떨기
            AnimatorState falling = State(sm, "Falling", clips, "Falling_Idle");
            AnimatorState hit = State(sm, "Hit", clips, "Hit_Reaction");
            AnimatorState dead = State(sm, "Dead", clips, "Dying");
            AnimatorState use = State(sm, "Use", clips, "Drinking");          // 먹기·마시기 (먹는 동작이 없어 마시기로 대신)
            AnimatorState pickup = State(sm, "Pickup", clips, "Picking_Up");
            AnimatorState interact = State(sm, "Interact", clips, "Opening_Door");

            // 상태 전환 ─ 서기 ↔ 앉기 ↔ 다침
            Trans(stand, crouch, 0.25f, C("Crouch", true));
            Trans(crouch, stand, 0.25f, C("Crouch", false), C("Injured", false));
            Trans(crouch, injured, 0.25f, C("Crouch", false), C("Injured", true));
            Trans(stand, injured, 0.4f, C("Injured", true));
            Trans(injured, stand, 0.4f, C("Injured", false));
            Trans(injured, crouch, 0.25f, C("Crouch", true));

            // 어디서든: 죽음 > 숨기 > 떨어지기 > 맞기
            AnyTrans(sm, dead, 0.15f, false, C("Dead", true));
            AnyTrans(sm, hidden, 0.2f, false, C("Hidden", true), C("Dead", false));
            Trans(hidden, stand, 0.3f, C("Hidden", false));
            // 점프 (Animations/Jump.fbx 가 있을 때만). 잠깐 뜨는 건 점프 동작, 오래 떨어지면 낙하 자세
            if (clips.ContainsKey("Jump"))
            {
                AnimatorState jump = State(sm, "Jump", clips, "Jump");
                // Mixamo 제자리 점프: 0~0.28 준비(앉았다 밀기) → 0.3~0.5 공중 → 0.5~0.65 착지
                // 게임은 누르는 즉시 뜨므로 준비 동작은 건너뛰고, 공중 0.43초를 게임 체공(약 0.6초)에 맞춰 느리게
                jump.cycleOffset = 0.28f;
                jump.speed = 0.72f;
                Trans(stand, jump, 0.1f, T("Jump"));
                Trans(injured, jump, 0.1f, T("Jump"));
                Trans(jump, falling, 0.3f, Gt("AirTime", 1.0f));
                Exit(jump, stand, 0.2f, 0.6f);
            }
            AnyTrans(sm, falling, 0.25f, false, C("Grounded", false), Gt("AirTime", 0.6f), C("Hidden", false), C("Dead", false));
            Trans(falling, stand, 0.15f, C("Grounded", true)); // 착지 클립은 발이 바닥 아래로 꺼져서 안 씀
            AnyTrans(sm, hit, 0.08f, true, T("Hit"), C("Dead", false), C("Hidden", false));
            Exit(hit, stand, 0.2f, 0.75f);

            // 행동 (서 있을 때만)
            Trans(stand, use, 0.2f, T("Use"));
            Trans(injured, use, 0.2f, T("Use"));
            Exit(use, stand, 0.3f, 0.85f);
            Trans(stand, pickup, 0.15f, T("Pickup"));
            Trans(crouch, pickup, 0.15f, T("Pickup"));
            Exit(pickup, stand, 0.25f, 0.7f);
            Trans(stand, interact, 0.2f, T("Interact"));
            Exit(interact, stand, 0.3f, 0.6f);

            // 오래 가만히 있으면 가끔 두리번거림 (그림자·반사가 마네킹처럼 굳어 보이지 않게)
            AnimatorState fidget = State(sm, "Fidget", clips, "Looking_Around");
            Trans(stand, fidget, 0.4f, T("Fidget"));
            Trans(fidget, stand, 0.3f, Gt("Speed", 0.3f));   // 움직이면 바로 그만
            Trans(fidget, crouch, 0.3f, C("Crouch", true));
            Exit(fidget, stand, 0.5f, 0.92f);

            EditorUtility.SetDirty(ac);
            return ac;
        }

        // 재생 속도 한계: 이보다 빠르면 다리가 허둥대 보여서, 나머지는 약간 미끄러지는 쪽을 택함
        public const float MaxTimeScale = 1.5f, MinTimeScale = 0.7f;

        /// <summary>
        /// 각 이동 클립의 원래 속도(발이 땅을 미는 속도)를 재서, 블렌드 트리 위치(게임 속도)에 맞게 재생 속도를 정함
        /// → 발이 덜 미끄러짐. 측정이 불확실한 클립(0.3m/s 미만)은 손대지 않음.
        /// </summary>
        private static void TuneTimeScales(AnimatorController ac, GameObject bodyPrefab)
        {
            var body = (GameObject)PrefabUtility.InstantiatePrefab(bodyPrefab);
            var log = new StringBuilder("[PlayerCharacterSetup] 재생 속도 자동 맞춤" + System.Environment.NewLine);
            foreach (var st in ac.layers[0].stateMachine.states)
            {
                var tree = st.state.motion as BlendTree;
                if (tree == null) continue;
                ChildMotion[] ch = tree.children;
                for (int i = 0; i < ch.Length; i++)
                {
                    var clip = ch[i].motion as AnimationClip;
                    if (clip == null) continue;
                    float target = tree.blendType == BlendTreeType.Simple1D ? ch[i].threshold : ch[i].position.magnitude;
                    if (target < 0.01f) continue; // 제자리 클립
                    float cycle;
                    float native = MeasureStride(body, clip, out cycle).magnitude;
                    if (native < 0.3f) continue;
                    ch[i].timeScale = Mathf.Clamp(target / native, MinTimeScale, MaxTimeScale);
                    log.AppendLine(string.Format("{0}: 원래 {1:F2} m/s, 게임 {2:F2} m/s → x{3:F2}", clip.name, native, target, ch[i].timeScale));
                }
                tree.children = ch;
                EditorUtility.SetDirty(tree);
            }
            Object.DestroyImmediate(body);
            EditorUtility.SetDirty(ac);
            Debug.Log(log.ToString());
        }

        private struct Cond { public string p; public AnimatorConditionMode m; public float v; }
        private static Cond Gt(string p, float v) { return new Cond { p = p, m = AnimatorConditionMode.Greater, v = v }; }
        private static Cond C(string p, bool v) { return new Cond { p = p, m = v ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot }; }
        private static Cond T(string p) { return new Cond { p = p, m = AnimatorConditionMode.If }; }

        private static void Trans(AnimatorState from, AnimatorState to, float dur, params Cond[] conds)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false; t.duration = dur; t.hasFixedDuration = true;
            foreach (var c in conds) t.AddCondition(c.m, c.v, c.p);
        }

        private static void AnyTrans(AnimatorStateMachine sm, AnimatorState to, float dur, bool self, params Cond[] conds)
        {
            var t = sm.AddAnyStateTransition(to);
            t.hasExitTime = false; t.duration = dur; t.hasFixedDuration = true; t.canTransitionToSelf = self;
            foreach (var c in conds) t.AddCondition(c.m, c.v, c.p);
        }

        /// <summary>한 번 재생하는 동작이 끝나면 돌아감 (앉기·다침 조건은 돌아간 상태에서 다시 판단)</summary>
        private static void Exit(AnimatorState from, AnimatorState to, float dur, float exitTime)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = true; t.exitTime = exitTime; t.duration = dur; t.hasFixedDuration = true;
        }

        private static AnimatorState State(AnimatorStateMachine sm, string name, Dictionary<string, AnimationClip> clips, string clip)
        {
            var s = sm.AddState(name);
            AnimationClip c;
            if (clips.TryGetValue(clip, out c)) s.motion = c;
            else Debug.LogWarning("[PlayerCharacterSetup] 애니메이션 없음: " + clip);
            return s;
        }

        private static void Add2D(BlendTree tree, Dictionary<string, AnimationClip> clips, string clip, float x, float y, float timeScale)
        {
            AnimationClip c;
            if (!clips.TryGetValue(clip, out c)) { Debug.LogWarning("[PlayerCharacterSetup] 애니메이션 없음: " + clip); return; }
            tree.AddChild(c, new Vector2(x, y));
            SetLastTimeScale(tree, timeScale);
        }

        private static void AddChild(BlendTree tree, Dictionary<string, AnimationClip> clips, string clip, float threshold, float timeScale)
        {
            AnimationClip c;
            if (!clips.TryGetValue(clip, out c)) { Debug.LogWarning("[PlayerCharacterSetup] 애니메이션 없음: " + clip); return; }
            tree.AddChild(c, threshold);
            SetLastTimeScale(tree, timeScale);
        }

        private static void SetLastTimeScale(BlendTree tree, float timeScale)
        {
            ChildMotion[] ch = tree.children;
            ch[ch.Length - 1].timeScale = timeScale;
            tree.children = ch;
        }

        // ───────────────────────── 4) 재질 · 프리팹 ─────────────────────────

        private static Texture2D MainTexture()
        {
            string texDir = Dir + "/Textures";
            if (!AssetDatabase.IsValidFolder(texDir)) return null;
            Texture2D best = null;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                string n = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
                if (n.Contains("normal") || n.Contains("spec") || n.Contains("gloss") || n.Contains("rough") || n.Contains("metal")) continue;
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (best == null || n.Contains("diffuse") || n.Contains("albedo") || n.Contains("color")) best = t;
            }
            return best;
        }

        private static Color? _skin;
        /// <summary>캐릭터 텍스처의 손 부분 평균 피부색 (1인칭 손을 몸과 같은 색으로). 캐릭터 없으면 null</summary>
        public static Color? SkinTone()
        {
            if (_skin.HasValue) return _skin;
            if (!HasCharacter) return null;
            Texture2D tex = MainTexture();
            if (tex == null) return null;
            var imp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
            if (imp != null && !imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); }
            Color sum = Color.black; int n = 0;
            int w = tex.width, h = tex.height;
            // 손 텍스처 영역 (오른쪽 가운데, 손등·손가락)
            for (int y = (int)(h * 0.53f); y < (int)(h * 0.64f); y += 4)
                for (int x = (int)(w * 0.58f); x < (int)(w * 0.96f); x += 4)
                {
                    Color c = tex.GetPixel(x, y);
                    float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                    float sat = max > 0.01f ? (max - min) / max : 0f;
                    if (max < 0.35f || sat < 0.12f || sat > 0.55f || c.r < c.b) continue; // 피부 같은 색만
                    sum += c; n++;
                }
            if (n < 50) return null;
            Color avg = sum / n; avg.a = 1f;
            _skin = avg;
            return _skin;
        }

        private static Texture2D FindTexture(string keyword)
        {
            string texDir = Dir + "/Textures";
            if (!AssetDatabase.IsValidFolder(texDir)) return null;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(p).ToLowerInvariant().Contains(keyword)) return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            return null;
        }

        private static Material CharacterMaterial(bool uniform)
        {
            string path = GenDir + (uniform ? "/Mat_Player_MartUniform.mat" : "/Mat_Player_Casual.mat");
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = sh;

            Texture2D tex = MainTexture();
            if (tex != null && uniform) tex = UniformTexture(tex);
            if (tex != null) { mat.SetTexture("_BaseMap", tex); mat.SetTexture("_MainTex", tex); }
            mat.SetColor("_BaseColor", Color.white);
            Texture2D normal = FindTexture("normal");
            if (normal != null)
            {
                MarkNormal(normal);
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Smoothness", 0.25f);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void MarkNormal(Texture2D t)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t));
            if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        }

        /// <summary>
        /// 근무복: 흰 폴로셔츠(밝고 채도 낮은 픽셀)만 남색 근무복 색으로 바꾼 텍스처.
        /// 셔츠의 주름·그늘(밝기 차이)은 그대로 살림. 피부·청바지·신발은 그대로.
        /// </summary>
        private static Texture2D UniformTexture(Texture2D src)
        {
            string srcPath = AssetDatabase.GetAssetPath(src);
            string outPath = GenDir + "/Tex_Player_MartUniform.png";
            var imp = (TextureImporter)AssetImporter.GetAtPath(srcPath);
            if (imp != null && !imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); }

            Color[] px = src.GetPixels();
            Color navy = new Color(0.11f, 0.16f, 0.30f);
            int w0 = src.width, h0 = src.height;
            for (int i = 0; i < px.Length; i++)
            {
                // 흰 운동화 부분(텍스처 오른쪽 가운데)은 그대로
                float u = (i % w0) / (float)w0, v = (i / w0) / (float)h0;
                Color c = px[i];
                // 손 부분 → 흰 면장갑 (피부색 픽셀만, 밝기 차이로 손가락 주름 유지)
                if (u > 0.54f && v > 0.49f && v < 0.655f)
                {
                    float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), mn = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                    float st = mx > 0.01f ? (mx - mn) / mx : 0f;
                    if (mx > 0.25f && st > 0.1f && c.r > c.b)
                    {
                        float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                        Color glove = new Color(0.9f, 0.89f, 0.85f) * Mathf.Clamp(0.55f + lum * 0.6f, 0.6f, 1.05f);
                        glove.a = c.a;
                        px[i] = glove;
                    }
                    continue;
                }
                if (u > 0.445f && v > 0.33f && v < 0.61f) continue;
                float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                float min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                float sat = max > 0.001f ? (max - min) / max : 0f;
                // 흰 천: 밝기 0.45 이상 + 채도 0.12 이하
                float wt = Mathf.Clamp01((max - 0.45f) / 0.15f) * Mathf.Clamp01((0.14f - sat) / 0.06f);
                if (wt <= 0f) continue;
                float shade = Mathf.Clamp01(max / 0.9f); // 주름 그늘 유지
                Color dyed = navy * (0.55f + 0.75f * shade);
                dyed.a = c.a;
                px[i] = Color.Lerp(c, dyed, wt);
            }
            var outTex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            outTex.SetPixels(px);
            outTex.Apply();
            File.WriteAllBytes(outPath, outTex.EncodeToPNG());
            Object.DestroyImmediate(outTex);
            AssetDatabase.ImportAsset(outPath);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        private static GameObject BodyPrefab(string name, AnimatorController controller, Material mat)
        {
            string path = GenDir + "/" + name + ".prefab";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CharPath);
            var root = new GameObject(name);
            var go = (GameObject)Object.Instantiate(model, root.transform, false);
            go.name = "Character";
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            anim.avatar = AssetDatabase.LoadAllAssetsAtPath(CharPath).OfType<Avatar>().FirstOrDefault();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.updateWhenOffscreen = true; // 1인칭에서 카메라 바로 뒤에 있어도 잘리지 않게
            }
            root.AddComponent<FirstPersonBody>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ───────────────────────── 5) 1인칭 진짜 팔 ─────────────────────────

        // 카메라(눈) 기준 캐릭터 위치: 눈높이 ≈ 머리뼈 + 9cm, 어깨가 카메라 약간 뒤
        private static readonly Vector3 ArmsCharacterOffset = new Vector3(0f, -1.64f, -0.02f);

        /// <summary>
        /// 절차적 팔 모델을 틀로 써서(손 위치·소켓·ProceduralHand·ArmMotion 이름 그대로) 겉모습만 Mixamo 팔로 바꾼 프리팹.
        /// 메시는 팔 뼈에 붙은 삼각형만 남긴 것 (어깨 아래 맨팔·소매·손).
        /// </summary>
        private static GameObject ArmsPrefab(string name, GameObject template, Material mat)
        {
            string path = GenDir + "/" + name + ".prefab";
            var root = (GameObject)Object.Instantiate(template);
            root.name = name;
            Transform watch = FindDeep(root.transform, "Watch");

            var rig = root.AddComponent<FirstPersonArmsRig>();
            StripFrame(root.transform, "RightArm", "RightHandSocket", watch, rig.right);
            StripFrame(root.transform, "LeftArm", "LeftHandSocket", watch, rig.left, LeftWristEuler);
            foreach (var r in root.GetComponents<Renderer>()) Object.DestroyImmediate(r);

            var model = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CharPath), root.transform, false);
            model.name = "Character";
            model.transform.localPosition = ArmsCharacterOffset;
            model.transform.localRotation = Quaternion.identity;
            var anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.avatar = AssetDatabase.LoadAllAssetsAtPath(CharPath).OfType<Avatar>().FirstOrDefault();
            Fill(rig.right, anim, false);
            Fill(rig.left, anim, true);

            var armBones = new HashSet<Transform>();
            foreach (var b in new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm })
                foreach (var t in anim.GetBoneTransform(b).GetComponentsInChildren<Transform>(true)) armBones.Add(t);

            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh arms = (smr.name == "Ch01_Body" || smr.name == "Ch01_Shirt") ? ArmsMesh(smr, armBones) : null;
                if (arms == null) { Object.DestroyImmediate(smr.gameObject); continue; }
                smr.sharedMesh = arms;
                var mats = smr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                smr.sharedMaterials = mats;
                smr.updateWhenOffscreen = true;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Object.DestroyImmediate(anim); // 뼈 위치는 IK 가 직접 정함

            if (watch != null) PlaceWatch(watch, rig.left);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>틀의 RightArm/LeftArm 에서 손 방향 기준(Hand)과 소켓만 남기고 절차적 메시는 지움</summary>
        // 손전등 쥔 왼손목 꺾임: 절차적 손(50°)은 진짜 손에선 손등만 크게 보여서 줄임. 손전등 방향은 그대로
        private static readonly Vector3 LeftWristEuler = new Vector3(20f, 0f, 0f);

        private static void StripFrame(Transform root, string frameName, string socketName, Transform keep, FirstPersonArmsRig.Side side, Vector3? wristEuler = null)
        {
            Transform frame = FindDeep(root, frameName);
            if (frame == null) return;
            Transform hand = frame.Find("Hand");
            Transform socket = hand != null ? FindDeep(hand, socketName) : null;
            if (socket != null && socket.parent != hand) socket.SetParent(hand, true);
            if (hand != null && socket != null && wristEuler.HasValue)
            {
                Vector3 sp = socket.position; Quaternion sr = socket.rotation;
                hand.localRotation = Quaternion.Euler(wristEuler.Value);
                socket.SetPositionAndRotation(sp, sr); // 아이템 위치·방향은 그대로, 손만 덜 꺾임
            }
            for (int i = frame.childCount - 1; i >= 0; i--)
            {
                Transform c = frame.GetChild(i);
                if (c != hand && c != keep) Object.DestroyImmediate(c.gameObject);
            }
            if (hand != null)
                for (int i = hand.childCount - 1; i >= 0; i--)
                {
                    Transform c = hand.GetChild(i);
                    if (c != socket) Object.DestroyImmediate(c.gameObject);
                }
            foreach (var r in frame.GetComponents<Renderer>()) Object.DestroyImmediate(r);
            foreach (var f in frame.GetComponents<MeshFilter>()) Object.DestroyImmediate(f);
            side.frame = frame;
            side.handPivot = hand;
            side.socket = socket;
        }

        private static void Fill(FirstPersonArmsRig.Side s, Animator a, bool left)
        {
            s.upper = a.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            s.lower = a.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            s.hand = a.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            HumanBodyBones[] f = left
                ? new[] { HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal,
                          HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal,
                          HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal,
                          HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal,
                          HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal }
                : new[] { HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal,
                          HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal,
                          HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal,
                          HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal,
                          HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal };
            s.fingers = new Transform[15];
            for (int i = 0; i < 15; i++) s.fingers[i] = a.GetBoneTransform(f[i]);
        }

        /// <summary>팔 뼈(위팔 아래)에 주로 붙은 삼각형만 남긴 메시</summary>
        private static Mesh ArmsMesh(SkinnedMeshRenderer smr, HashSet<Transform> armBones)
        {
            Mesh src = smr.sharedMesh;
            Transform[] bones = smr.bones;
            BoneWeight[] bw = src.boneWeights;
            var keep = new bool[bw.Length];
            for (int v = 0; v < bw.Length; v++)
            {
                BoneWeight w = bw[v];
                int best = w.boneIndex0; float bestW = w.weight0;
                if (w.weight1 > bestW) { best = w.boneIndex1; bestW = w.weight1; }
                if (w.weight2 > bestW) { best = w.boneIndex2; bestW = w.weight2; }
                if (w.weight3 > bestW) { best = w.boneIndex3; }
                keep[v] = best >= 0 && best < bones.Length && armBones.Contains(bones[best]);
            }
            Mesh m = Object.Instantiate(src);
            m.name = "Mesh_FPArms_" + smr.name;
            int total = 0;
            for (int sub = 0; sub < src.subMeshCount; sub++)
            {
                int[] tris = src.GetTriangles(sub);
                var outT = new List<int>();
                for (int i = 0; i + 2 < tris.Length; i += 3)
                    if (keep[tris[i]] && keep[tris[i + 1]] && keep[tris[i + 2]]) { outT.Add(tris[i]); outT.Add(tris[i + 1]); outT.Add(tris[i + 2]); }
                m.SetTriangles(outT, sub);
                total += outT.Count;
            }
            if (total == 0) { Object.DestroyImmediate(m); return null; }
            string p = GenDir + "/" + m.name + ".asset";
            AssetDatabase.DeleteAsset(p);
            AssetDatabase.CreateAsset(m, p);
            return m;
        }

        /// <summary>근무복 손목시계를 진짜 왼팔 손목(아래팔 뼈)에 채움</summary>
        private static void PlaceWatch(Transform watch, FirstPersonArmsRig.Side s)
        {
            if (s.lower == null || s.hand == null) return;
            Vector3 fore = (s.hand.position - s.lower.position).normalized;
            Vector3 across = (s.fingers[0] != null && s.fingers[9] != null) ? s.fingers[0].position - s.fingers[9].position : Vector3.forward;
            Vector3 mid = s.fingers[3] != null ? s.fingers[3].position : s.hand.position + fore * 0.1f;
            Vector3 palm = -Vector3.Cross((mid - s.hand.position).normalized, across).normalized; // 왼손
            watch.SetParent(s.lower, true);
            watch.position = s.hand.position - fore * 0.045f;
            watch.rotation = Quaternion.LookRotation(fore, -palm); // 시계판이 손등 쪽
            watch.localScale = Vector3.one;
            Vector3 ls = watch.lossyScale;
            watch.localScale = new Vector3(1.1f / ls.x, 1.1f / ls.y, 1.1f / ls.z);
        }

        private static Transform FindDeep(Transform root, string n)
        {
            if (root.name == n) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform f = FindDeep(root.GetChild(i), n);
                if (f != null) return f;
            }
            return null;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        // ───────────────────────── 확인용 ─────────────────────────

        /// <summary>배치 확인용: 설정 후 뼈 이름·키·주요 자세의 머리 높이를 로그로</summary>
        public static void SetupAndDump()
        {
            Result r = Setup();
            var sb = new StringBuilder("[PlayerCharacterSetup] DUMP\n");
            if (r == null) { Debug.Log(sb.Append("no character").ToString()); return; }
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Dir + "/Textures" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                sb.AppendLine("tex " + p + " " + t.width + "x" + t.height);
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(r.bodyCasual);
            var anim = go.GetComponentInChildren<Animator>();
            sb.AppendLine("human=" + anim.isHuman + " renderers=" + go.GetComponentsInChildren<SkinnedMeshRenderer>().Length);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                sb.AppendLine("smr " + smr.name + " mats=" + smr.sharedMaterials.Length + " bounds=" + smr.bounds.size);
            foreach (HumanBodyBones b in new[] { HumanBodyBones.Hips, HumanBodyBones.Neck, HumanBodyBones.Head, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftShoulder, HumanBodyBones.LeftFoot })
            {
                Transform t = anim.GetBoneTransform(b);
                sb.AppendLine(b + " = " + (t != null ? t.name + " " + t.position.ToString("F3") : "null"));
            }
            var ac = (AnimatorController)anim.runtimeAnimatorController;
            foreach (var clip in ac.animationClips.Distinct())
            {
                var graph = PlayableGraph.Create();
                var output = AnimationPlayableOutput.Create(graph, "o", anim);
                var cp = AnimationClipPlayable.Create(graph, clip);
                output.SetSourcePlayable(cp);
                cp.SetTime(clip.length * 0.3f);
                graph.Evaluate();
                Transform head = anim.GetBoneTransform(HumanBodyBones.Head);
                Transform neck = anim.GetBoneTransform(HumanBodyBones.Neck);
                Transform lf = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                sb.AppendLine(string.Format("clip {0} len={1:F2} loop={2} head={3} neck={4} lfoot={5}", clip.name, clip.length, clip.isLooping,
                    head.position.ToString("F2"), neck.position.ToString("F2"), lf.position.ToString("F2")));
                graph.Destroy();
            }
            Object.DestroyImmediate(go);
            Debug.Log(sb.ToString());
        }
        /// <summary>
        /// 제자리(In Place) 이동 클립의 "원래 속도" 측정 (m/s).
        /// 땅을 딛고 있는 발(가장 낮은 발)이 몸 기준으로 뒤로 밀리는 속도 = 실제로 앞으로 갈 속도.
        /// 이 속도에 맞춰 재생 속도를 정하면 발이 미끄러지지 않는다.
        /// </summary>
        public static Vector2 MeasureStride(GameObject body, AnimationClip clip, out float cycle)
        {
            cycle = clip.length;
            var anim = body.GetComponentInChildren<Animator>();
            var go = anim.gameObject;
            var graph = PlayableGraph.Create();
            var output = AnimationPlayableOutput.Create(graph, "o", anim);
            var cp = AnimationClipPlayable.Create(graph, clip);
            output.SetSourcePlayable(cp);
            Transform lf = anim.GetBoneTransform(HumanBodyBones.LeftFoot), rf = anim.GetBoneTransform(HumanBodyBones.RightFoot);
            const int N = 60;
            var pts = new Vector3[N + 1, 2];
            for (int i = 0; i <= N; i++)
            {
                cp.SetTime(clip.length * i / N);
                graph.Evaluate();
                pts[i, 0] = go.transform.InverseTransformPoint(lf.position);
                pts[i, 1] = go.transform.InverseTransformPoint(rf.position);
            }
            graph.Destroy();

            Vector2 sum = Vector2.zero; float n = 0f;
            float dt = clip.length / N;
            for (int f = 0; f < 2; f++)
            {
                float lowest = float.MaxValue;
                for (int i = 0; i <= N; i++) lowest = Mathf.Min(lowest, pts[i, f].y);
                for (int i = 0; i < N; i++)
                {
                    // 발이 바닥에 붙어 있는 프레임만 (가장 낮은 높이 + 2.5cm 이내, 다음 프레임도)
                    if (pts[i, f].y > lowest + 0.025f || pts[i + 1, f].y > lowest + 0.025f) continue;
                    Vector3 v = (pts[i + 1, f] - pts[i, f]) / dt;
                    sum += new Vector2(-v.x, -v.z); // 발이 뒤로 밀리는 만큼 몸은 앞으로
                    n += 1f;
                }
            }
            return n > 0f ? sum / n : Vector2.zero;
        }

        public static void DumpStrides()
        {
            Result r = Setup();
            if (r == null) return;
            var sb = new StringBuilder("[PlayerCharacterSetup] STRIDES" + System.Environment.NewLine);
            var body = (GameObject)PrefabUtility.InstantiatePrefab(r.bodyCasual);
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { AnimDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(a => !a.name.StartsWith("__preview__"));
                if (clip == null || !clip.isLooping) continue;
                float cycle;
                Vector2 v = MeasureStride(body, clip, out cycle);
                sb.AppendLine(string.Format("{0,-28} speed=({1:F2},{2:F2}) |{3:F2}| cycle={4:F2}", clip.name, v.x, v.y, v.magnitude, cycle));
            }
            Object.DestroyImmediate(body);
            Debug.Log(sb.ToString());
        }

        /// <summary>배치 확인용: 점프 클립의 시간별 엉덩이·발 높이</summary>
        public static void DumpJump()
        {
            Result r = Setup();
            if (r == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(r.bodyCasual);
            var anim = go.GetComponentInChildren<Animator>();
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(AnimDir + "/Jump.fbx").OfType<AnimationClip>().First(a => !a.name.StartsWith("__preview__"));
            var sb = new StringBuilder("[PlayerCharacterSetup] JUMP len=" + clip.length + System.Environment.NewLine);
            for (int i = 0; i <= 20; i++)
            {
                var graph = PlayableGraph.Create();
                var output = AnimationPlayableOutput.Create(graph, "o", anim);
                var cp = AnimationClipPlayable.Create(graph, clip);
                output.SetSourcePlayable(cp);
                cp.SetTime(clip.length * i / 20f);
                graph.Evaluate();
                sb.AppendLine(string.Format("t={0:F2} hips={1:F2} lfoot={2:F2} rfoot={3:F2}", i / 20f,
                    anim.GetBoneTransform(HumanBodyBones.Hips).position.y, anim.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, anim.GetBoneTransform(HumanBodyBones.RightFoot).position.y));
                graph.Destroy();
            }
            Object.DestroyImmediate(go);
            Debug.Log(sb.ToString());
        }
    }
}
#endif
