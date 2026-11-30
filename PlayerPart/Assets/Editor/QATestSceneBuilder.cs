#if UNITY_EDITOR
using System.IO;
using OutOfService.QA;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace OutOfService.EditorTools
{
    /// <summary>
    /// 상단 메뉴 OutOfService > ... 로 QA 테스트 환경을 자동 생성한다.
    ///  - 아이템 에셋 (바나나우유, 삼각김밥, 컵라면, 박카스, 건전지, 무전기, 계산대 마감키)
    ///  - 플레이어 (모든 컴포넌트 + 카메라 + 손전등 연결 완료)
    ///  - 테스트 방: 아이템 줍기 / 앉기 터널 / 계단 / 숨는 곳 / 더미 괴물 / 마감키 3개 잠긴 문
    /// </summary>
    public static class QATestSceneBuilder
    {
        private const string Root = "Assets/QA_TestScene";
        private const string ItemsDir = Root + "/Items";
        private const string MatDir = Root + "/Materials";
        private const string OutfitsDir = Root + "/Outfits";
        private const string ScenePath = Root + "/QA_TestScene.unity";
        private const string MonsterLayerName = "Monster";
        /// <summary>바닥·진열대에 놓인 아이템 모델 배율 (손에 든 모델은 실제 크기 그대로)</summary>
        private const float PickupModelScale = 2f;

        // ───────────────────────── 메뉴 ─────────────────────────

        [MenuItem("OutOfService/QA 테스트 씬 만들기", priority = 0)]
        public static void BuildTestScene()
        {
            BuildTestSceneInternal(true);
        }

        /// <summary>배치 모드용 (대화상자 없이): Unity.exe -batchmode -executeMethod OutOfService.EditorTools.QATestSceneBuilder.BuildTestSceneBatch</summary>
        public static void BuildTestSceneBatch()
        {
            BuildTestSceneInternal(false);
        }

        private static void BuildTestSceneInternal(bool interactive)
        {
            if (interactive)
            {
                if (!EnsureInputHandlingBoth()) return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

                if (File.Exists(ScenePath) &&
                    !EditorUtility.DisplayDialog("QA 테스트 씬", "QA_TestScene 이 이미 있습니다. 새로 만들어 덮어쓸까요?\n(아이템 에셋은 그대로 재사용, 임시 모델은 새로 생성)", "덮어쓰기", "취소"))
                    return;
            }

            EnsureFolder("Assets", "QA_TestScene");
            EnsureFolder(Root, "Items");
            EnsureFolder(Root, "Materials");
            EnsureFolder(Root, "Outfits");
            int monsterLayer = EnsureLayer(MonsterLayerName);
            EnsureLayer("FirstPerson"); // 1인칭 팔·손 아이템 전용 레이어
            EnsureFolder(Root, "HeldModels");

            Items items = CreateItems();
            ProceduralModels.Set models = ProceduralModels.BuildAll();
            AssignHeldModels(items, models);
            GameObject flashlightModel = models.flashlight;
            Outfits outfits = CreateOutfits(models);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting();
            BuildRoom();
            GameObject player = BuildPlayer(items, monsterLayer);
            AddOutfitToPlayer(player, outfits, flashlightModel);
            BuildTestZones(items, monsterLayer);
            BuildOutfitZone(outfits);
            BuildMirror();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = player;
            if (!interactive) return;

            EditorUtility.DisplayDialog("QA 테스트 씬 완성",
                "Assets/QA_TestScene/QA_TestScene 을 만들었습니다.\n\n" +
                "▶ Play 를 눌러 테스트하세요.\n" +
                "시작 복장은 캐주얼 → 오른쪽 ⑦ 직원 사물함에서 E 로 근무복으로 갈아입기\n" +
                "조작: WASD, Shift 달리기, Ctrl 앉기, E 상호작용, F 손전등, R 건전지, V 무전기, 1~6 슬롯, Q 사용\n" +
                "치트: F1 즉사 테스트, F2 부활, F3 아이템 지급, F4 무적, F5 배터리 5%, F12 HUD\n" +
                "체력 없음: 괴물에게 한 번 닿으면 즉사 (F4 무적으로 테스트)\n\n" +
                "체크리스트: Docs/QA_테스트계획.md", "확인");
        }

        [MenuItem("OutOfService/Test Framework 패키지 설치", priority = 20)]
        public static void InstallTestFramework()
        {
            UnityEditor.PackageManager.Client.Add("com.unity.test-framework");
            EditorUtility.DisplayDialog("Test Framework", "설치를 요청했습니다. 잠시 후 Window > General > Test Runner 에서 EditMode > Run All 을 누르세요.", "확인");
        }

        [MenuItem("OutOfService/입력 설정을 Both 로 바꾸기", priority = 21)]
        public static void SetInputBothMenu()
        {
            if (GetActiveInputHandler() == 2)
            {
                EditorUtility.DisplayDialog("입력 설정", "이미 Both 입니다.", "확인");
                return;
            }
            EnsureInputHandlingBoth();
        }

        // ───────────────────────── 프로젝트 설정 ─────────────────────────

        private static SerializedObject PlayerSettingsSO()
        {
            Object ps = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
            return ps != null ? new SerializedObject(ps) : null;
        }

        /// <returns>0 = 기존 Input Manager, 1 = 새 Input System, 2 = Both, -1 = 알 수 없음</returns>
        private static int GetActiveInputHandler()
        {
            SerializedObject so = PlayerSettingsSO();
            if (so == null) return -1;
            SerializedProperty p = so.FindProperty("activeInputHandler");
            return p != null ? p.intValue : -1;
        }

        /// <summary>플레이어 스크립트는 기존 Input Manager 를 쓰므로 Both 가 필요. 바꿨으면 재시작하고 false.</summary>
        private static bool EnsureInputHandlingBoth()
        {
            int current = GetActiveInputHandler();
            if (current == 0 || current == 2 || current == -1) return true;

            bool ok = EditorUtility.DisplayDialog("입력 설정 변경 필요",
                "지금 프로젝트는 '새 Input System' 전용이라 플레이어 조작이 동작하지 않습니다.\n" +
                "Active Input Handling 을 'Both' 로 바꾸고 에디터를 재시작할까요?\n\n" +
                "재시작 후 OutOfService > QA 테스트 씬 만들기 를 다시 눌러 주세요.",
                "바꾸고 재시작", "취소");
            if (!ok) return false;

            SerializedObject so = PlayerSettingsSO();
            so.FindProperty("activeInputHandler").intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorApplication.OpenProject(Directory.GetCurrentDirectory());
            return false;
        }

        private static int EnsureLayer(string layerName)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0) return existing;

            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty l = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(l.stringValue))
                {
                    l.stringValue = layerName;
                    tagManager.ApplyModifiedPropertiesWithoutUndo();
                    return i;
                }
            }
            Debug.LogWarning("[QA] 빈 레이어가 없어 Monster 레이어를 만들지 못했습니다. 무전기 노이즈 테스트가 동작하지 않습니다.");
            return 0;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        // ───────────────────────── 아이템 ─────────────────────────

        private class Items
        {
            public ConsumableData bacchus;
            public ItemData battery, radio, registerKey;
            public ItemData[] All { get { return new ItemData[] { bacchus, battery, radio, registerKey }; } }
        }

        private static Items CreateItems()
        {
            var it = new Items();
            it.bacchus = CreateItem<ConsumableData>("Consumable_Bacchus", "drink_bacchus", "박카스", ItemType.Consumable, 2,
                c => { c.staminaAmount = 100f; c.useTime = 0.8f; });
            it.battery = CreateItem<ItemData>("Item_Battery", "battery_aa", "건전지", ItemType.Battery, 5, null);
            it.radio = CreateItem<ItemData>("Item_Radio", "tool_radio", "무전기", ItemType.Tool, 1, null);
            it.registerKey = CreateItem<ItemData>("Key_EmartRegister", "key_emart_register", "계산대 마감키", ItemType.Key, 3, null);
            AssetDatabase.SaveAssets();
            return it;
        }

        private static T CreateItem<T>(string fileName, string id, string displayName, ItemType type, int maxStack, System.Action<T> setup) where T : ItemData
        {
            string path = ItemsDir + "/" + fileName + ".asset";
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            T item = ScriptableObject.CreateInstance<T>();
            item.displayName = displayName;
            item.type = type;
            if (setup != null) setup(item);
            AssetDatabase.CreateAsset(item, path);

            var so = new SerializedObject(item);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("maxStack").intValue = maxStack;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
            return item;
        }

        // ───────────────────────── 씬 구성 ─────────────────────────

        private static void SetupLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.06f, 0.063f, 0.075f); // 손전등이 필요할 정도로 어둡게
            // 폐점한 매장의 탁한 공기
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.015f, 0.017f, 0.02f);
            RenderSettings.fogDensity = 0.03f;

            var sun = new GameObject("Dim Light");
            var l = sun.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 0.04f;
            l.color = new Color(0.6f, 0.7f, 1f);
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            SetupPostProcessing();
        }

        /// <summary>테스트 씬 전용 후처리 (프로젝트 전체 설정은 건드리지 않음)</summary>
        private static void SetupPostProcessing()
        {
            string path = Root + "/QA_PostProcess.asset";
            AssetDatabase.DeleteAsset(path); // 값을 바꿨을 때 반영되도록 매번 새로 생성
            VolumeProfile profile = null;
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                var tm = profile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
                var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(0.95f); bloom.intensity.Override(0.7f); bloom.scatter.Override(0.7f);
                var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.4f); vig.smoothness.Override(0.45f);
                var grain = profile.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Medium3); grain.intensity.Override(0.35f);
                var ca = profile.Add<ColorAdjustments>(true);
                ca.postExposure.Override(0.9f); ca.contrast.Override(18f); ca.saturation.Override(-25f); ca.colorFilter.Override(new Color(0.93f, 1f, 0.96f));
                var chroma = profile.Add<ChromaticAberration>(true); chroma.intensity.Override(0.12f);
                foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
            }
            var go = new GameObject("PostProcess (QA)");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;
        }

        /// <summary>천장 형광등 (일부만 켜짐, 하나는 깜빡임) + 비상구 표시등</summary>
        private static void BuildCeilingLights(Transform room)
        {
            Material on = ProceduralKit.Mat("Mat_FluorescentOn", new Color(0.9f, 0.95f, 1f), null, 0.6f, 0f, new Color(2.2f, 2.4f, 2.6f));
            Material off = ProceduralKit.Mat("Mat_FluorescentOff", new Color(0.55f, 0.56f, 0.58f), null, 0.6f);
            float[] xs = { -9f, 0f, 9f }, zs = { -9f, 0f, 9f };
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    bool lit = !(i == 0 && j == 0) && !(i == 2 && j == 2) && !(i == 2 && j == 0); // 9개 중 6개 켜짐 (일부 고장)
                    bool flicker = i == 0 && j == 2;
                    var fixture = Box("Fluorescent_" + i + "_" + j, room, new Vector3(xs[i], 2.96f, zs[j]), new Vector3(1.2f, 0.06f, 0.3f), lit ? on : off);
                    fixture.isStatic = !flicker;
                    if (!lit) continue;
                    var lg = new GameObject("Light").AddComponent<Light>();
                    lg.transform.SetParent(fixture.transform, false);
                    lg.transform.localPosition = new Vector3(0f, -0.25f, 0f);
                    lg.type = LightType.Point;
                    lg.range = 11f;
                    lg.intensity = 1.8f;
                    lg.color = new Color(0.85f, 0.95f, 1f);
                    lg.shadows = LightShadows.Soft;
                    if (flicker)
                    {
                        var fl = fixture.AddComponent<FlickerLight>();
                        fl.targetLight = lg;
                        fl.fixtureRenderer = fixture.GetComponent<Renderer>();
                        fl.onMaterial = on;
                        fl.offMaterial = off;
                    }
                }

            // 비상구 표시등 (출구 문 위)
            Material green = ProceduralKit.Mat("Mat_ExitSign", new Color(0.1f, 0.8f, 0.3f), null, 0.5f, 0f, new Color(0.2f, 2.5f, 0.7f));
            var sign = Box("ExitSign", room, new Vector3(0f, 2.75f, 14.8f), new Vector3(0.5f, 0.18f, 0.06f), green);
            var gl = new GameObject("Light").AddComponent<Light>();
            gl.transform.SetParent(sign.transform, false);
            gl.transform.localPosition = new Vector3(0f, -0.1f, -0.3f);
            gl.type = LightType.Point;
            gl.range = 3.5f;
            gl.intensity = 0.8f;
            gl.color = new Color(0.3f, 1f, 0.5f);
        }

        private static void BuildRoom()
        {
            var room = new GameObject("Room").transform;
            Material floor = Mat("Floor", new Color(0.35f, 0.35f, 0.33f));
            Material wall = Mat("Wall", new Color(0.55f, 0.55f, 0.5f));

            Box("Ceiling", room, new Vector3(0f, 3.05f, 0f), new Vector3(30.6f, 0.1f, 30.6f), Mat("Ceiling", new Color(0.6f, 0.6f, 0.6f)));
            BuildCeilingLights(room);
            Box("Floor", room, new Vector3(0f, -0.05f, 0f), new Vector3(30f, 0.1f, 30f), floor);
            Box("Wall_South", room, new Vector3(0f, 1.5f, -15f), new Vector3(30f, 3f, 0.3f), wall);
            Box("Wall_West", room, new Vector3(-15f, 1.5f, 0f), new Vector3(0.3f, 3f, 30f), wall);
            Box("Wall_East", room, new Vector3(15f, 1.5f, 0f), new Vector3(0.3f, 3f, 30f), wall);
            // 북쪽 벽은 가운데 출구(문) 자리를 비워 둠
            Box("Wall_North_L", room, new Vector3(-8.25f, 1.5f, 15f), new Vector3(13.5f, 3f, 0.3f), wall);
            Box("Wall_North_R", room, new Vector3(8.25f, 1.5f, 15f), new Vector3(13.5f, 3f, 0.3f), wall);
            // 문 밖 공간 (탈출 확인용)
            Box("Outside_Floor", room, new Vector3(0f, -0.05f, 18f), new Vector3(6f, 0.1f, 6f), Mat("Exit", new Color(0.2f, 0.5f, 0.25f)));
        }

        private static GameObject BuildPlayer(Items items, int monsterLayer)
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 0.05f, -12f);

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;

            player.AddComponent<PlayerInputReader>();
            player.AddComponent<PlayerStamina>();
            var controller = player.AddComponent<PlayerController>();
            player.AddComponent<PlayerDeath>(); // 체력 없음: 맞으면 즉사
            player.AddComponent<PlayerHiding>();
            var inventory = player.AddComponent<PlayerInventory>();
            player.AddComponent<ItemUser>();

            var footsteps = player.AddComponent<AudioSource>();
            footsteps.playOnAwake = false;
            controller.footstepSource = footsteps;

            // 카메라
            var pivot = new GameObject("CameraPivot");
            pivot.tag = "MainCamera";
            pivot.transform.SetParent(player.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cam = pivot.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var camData = cam.GetUniversalAdditionalCameraData(); // 후처리(톤매핑·블룸·비네트·필름 그레인) 켜기
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            pivot.AddComponent<AudioListener>();
            pivot.AddComponent<PlayerInteractor>();
            controller.cameraPivot = pivot.transform;

            // 손전등 (flashlightItem 비움 = 처음부터 소지)
            var fl = new GameObject("Flashlight");
            fl.transform.SetParent(pivot.transform, false);
            fl.transform.localPosition = new Vector3(-0.2f, -0.2f, 0.72f); // 왼손 손전등 모델 앞 (몸 그림자 모델 바깥이라 빛이 안 막힘)
            var spot = fl.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 18f;
            spot.spotAngle = 55f;
            spot.intensity = 2.5f;
            spot.color = new Color(1f, 0.95f, 0.85f);
            spot.shadows = LightShadows.Soft;
            var flashlight = fl.AddComponent<Flashlight>();
            flashlight.spotLight = spot;
            flashlight.batteryItem = items.battery;
            flashlight.secondsPerBattery = 60f; // 테스트하기 쉽게 짧게
            flashlight.startCharge = 0.5f;

            // 무전기 (무전기 아이템을 주워야 동작)
            var radio = player.AddComponent<Radio>();
            radio.radioItem = items.radio;
            radio.monsterMask = 1 << monsterLayer;
            var staticSrc = player.AddComponent<AudioSource>();
            staticSrc.playOnAwake = false;
            staticSrc.loop = true;
            staticSrc.volume = 0f;
            radio.staticSource = staticSrc;

            var hud = player.AddComponent<DebugHUD>();
            hud.giveItems = items.All;

            return player;
        }

        private static void BuildTestZones(Items items, int monsterLayer)
        {
            var zones = new GameObject("TestZones").transform;
            Material table = Mat("Table", new Color(0.4f, 0.28f, 0.18f));
            Material keyMat = Mat("Key", new Color(1f, 0.8f, 0.1f));
            Material foodMat = Mat("Food", new Color(0.9f, 0.9f, 0.4f));
            Material toolMat = Mat("Tool", new Color(0.3f, 0.6f, 1f));
            Material obstacle = Mat("Obstacle", new Color(0.45f, 0.45f, 0.55f));

            // ① 아이템 진열대 (시작 지점 앞)
            var shelf = new GameObject("Zone_Items").transform;
            shelf.SetParent(zones, false);
            Sign(shelf, new Vector3(0f, 2.2f, -7.5f), "① 아이템 줍기 / 인벤토리");
            Box("Shelf", shelf, new Vector3(0f, 0.4f, -8f), new Vector3(9f, 0.8f, 1f), table);
            Pickup(shelf, items.bacchus, 1, new Vector3(-2f, 0.95f, -8f), foodMat);
            Pickup(shelf, items.bacchus, 1, new Vector3(0.5f, 0.95f, -8f), foodMat);
            Pickup(shelf, items.battery, 2, new Vector3(3f, 0.95f, -8f), toolMat);
            Pickup(shelf, items.radio, 1, new Vector3(4f, 0.95f, -8f), toolMat);

            // ② 앉기 터널 (천장 높이 1.3m → 서서는 못 지나감)
            var tunnel = new GameObject("Zone_Crouch").transform;
            tunnel.SetParent(zones, false);
            Sign(tunnel, new Vector3(-10f, 2.4f, -4.5f), "② 앉기 터널 (Ctrl)");
            Box("Tunnel_Top", tunnel, new Vector3(-10f, 1.55f, -2f), new Vector3(2.4f, 0.5f, 4f), obstacle);
            Box("Tunnel_WallL", tunnel, new Vector3(-11.4f, 1f, -2f), new Vector3(0.4f, 2f, 4f), obstacle);
            Box("Tunnel_WallR", tunnel, new Vector3(-8.6f, 1f, -2f), new Vector3(0.4f, 2f, 4f), obstacle);
            Pickup(tunnel, items.registerKey, 1, new Vector3(-10f, 0.15f, -1f), keyMat);

            // ③ 계단 + 단상
            var stairs = new GameObject("Zone_Stairs").transform;
            stairs.SetParent(zones, false);
            Sign(stairs, new Vector3(10f, 2.4f, -5f), "③ 계단 / 낙하");
            for (int i = 0; i < 6; i++)
            {
                float h = 0.2f * (i + 1);
                Box("Step_" + i, stairs, new Vector3(10f, h * 0.5f, -4f + i * 0.5f), new Vector3(3f, h, 0.5f), obstacle);
            }
            Box("Platform", stairs, new Vector3(10f, 0.6f, 0.25f), new Vector3(3f, 1.2f, 3f), obstacle);
            Pickup(stairs, items.registerKey, 1, new Vector3(10f, 1.35f, 1.5f), keyMat);

            // ④ 숨는 곳 (냉장 쇼케이스)
            var hide = new GameObject("Zone_Hide").transform;
            hide.SetParent(zones, false);
            Sign(hide, new Vector3(-6f, 2.6f, 3f), "④ 숨기 (E)");
            GameObject showcase = Box("Showcase", hide, new Vector3(-6f, 1f, 4f), new Vector3(1.6f, 2f, 1f), Mat("Showcase", new Color(0.7f, 0.85f, 0.95f)));
            var spot = showcase.AddComponent<HideSpot>();
            spot.spotName = "냉장 쇼케이스";
            spot.lockLook = false;
            var hp = new GameObject("HidePoint").transform;
            hp.SetParent(hide, false);
            hp.position = new Vector3(-6f, 0.05f, 4f);
            hp.rotation = Quaternion.LookRotation(Vector3.back);
            var ep = new GameObject("ExitPoint").transform;
            ep.SetParent(hide, false);
            ep.position = new Vector3(-6f, 0.05f, 2.6f);
            ep.rotation = Quaternion.LookRotation(Vector3.back);
            spot.hidePoint = hp;
            spot.exitPoint = ep;

            // 쇼케이스 앞 유리에 자기 모습이 희미하게 비침
            var glass = new GameObject("Glass").transform;
            glass.SetParent(hide, false);
            glass.position = new Vector3(-6f, 1.2f, 3.5f);
            glass.rotation = Quaternion.LookRotation(Vector3.back);
            var refl = showcase.AddComponent<HideReflection>();
            refl.glass = glass;

            // ⑤ 더미 괴물 (순찰, 소음 조사, 근접 공격)
            var mz = new GameObject("Zone_Monster").transform;
            mz.SetParent(zones, false);
            Sign(mz, new Vector3(0f, 2.8f, 7f), "⑤ 더미 괴물 — 소음·피격·무전기 테스트");
            var a = new GameObject("PatrolA").transform; a.SetParent(mz, false); a.position = new Vector3(-9f, 0f, 9f);
            var b = new GameObject("PatrolB").transform; b.SetParent(mz, false); b.position = new Vector3(9f, 0f, 9f);
            GameObject monster = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            monster.name = "DummyMonster";
            monster.transform.SetParent(mz, false);
            monster.transform.position = new Vector3(0f, 1f, 9f);
            monster.layer = monsterLayer;
            monster.GetComponent<Renderer>().sharedMaterial = Mat("Monster", new Color(0.8f, 0.1f, 0.1f));
            var dummy = monster.AddComponent<DummyMonster>();
            dummy.pointA = a;
            dummy.pointB = b;
            Pickup(mz, items.registerKey, 1, new Vector3(12f, 0.15f, 12f), keyMat);

            // ⑥ 출구 (마감키 3개 필요)
            var exit = new GameObject("Zone_Exit").transform;
            exit.SetParent(zones, false);
            Sign(exit, new Vector3(0f, 2.35f, 14.7f), "⑥ 출구 — 계산대 마감키 3개");
            GameObject door = Box("ExitDoor", exit, new Vector3(0f, 1.5f, 15f), new Vector3(3f, 3f, 0.3f), Mat("Door", new Color(0.5f, 0.15f, 0.1f)));
            var keyLock = door.AddComponent<KeyLock>();
            keyLock.lockName = "출구";
            keyLock.requiredKey = items.registerKey;
            keyLock.requiredCount = 3;
            keyLock.consumeKeys = true;
            keyLock.disableOnUnlock = door;
        }

        // ───────────────────────── 옷 (외형) ─────────────────────────

        private class Outfits
        {
            public OutfitData casual, uniform;
        }

        /// <summary>임시 옷 2벌: 캐주얼(청재킷 소매 + 맨손), 마트 근무복(남색 소매 + 목장갑 + 손목시계). 나중에 실제 모델로 교체.</summary>
        private static Outfits CreateOutfits(ProceduralModels.Set models)
        {
            var o = new Outfits();
            // Assets/Characters/Player 에 Mixamo 캐릭터가 있으면 진짜 사람 몸 (없으면 임시 몸)
            PlayerCharacterSetup.Result real = PlayerCharacterSetup.Setup(models);
            GameObject bodyCasual = real != null ? real.bodyCasual : models.bodyCasual;
            GameObject bodyUniform = real != null ? real.bodyUniform : models.bodyUniform;
            GameObject armsCasual = real != null && real.armsCasual != null ? real.armsCasual : models.armsCasual;
            GameObject armsUniform = real != null && real.armsUniform != null ? real.armsUniform : models.armsUniform;
            o.casual = CreateOutfit("Outfit_Casual", "outfit_casual", "캐주얼 복장", armsCasual, bodyCasual);
            o.uniform = CreateOutfit("Outfit_MartUniform", "outfit_mart_uniform", "마트 근무복", armsUniform, bodyUniform);
            AssetDatabase.SaveAssets();
            return o;
        }

        /// <summary>자동 생성된 임시 에셋인지 (QA_TestScene 폴더 안). 팀원이 연결한 진짜 모델은 덮어쓰지 않기 위함.</summary>
        private static bool IsGenerated(Object o)
        {
            return o == null || AssetDatabase.GetAssetPath(o).StartsWith(Root + "/");
        }

        private static OutfitData CreateOutfit(string fileName, string id, string displayName, GameObject arms, GameObject body)
        {
            string path = OutfitsDir + "/" + fileName + ".asset";
            OutfitData existing = AssetDatabase.LoadAssetAtPath<OutfitData>(path);
            if (existing != null)
            {
                if (IsGenerated(existing.armsPrefab) || existing.armsPrefab.name.StartsWith("Arms_Player_")) existing.armsPrefab = arms;
                if (IsGenerated(existing.bodyPrefab) || existing.bodyPrefab.name.StartsWith("Body_Player_")) existing.bodyPrefab = body;
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var o = ScriptableObject.CreateInstance<OutfitData>();
            o.id = id;
            o.displayName = displayName;
            o.armsPrefab = arms;
            o.bodyPrefab = body;
            AssetDatabase.CreateAsset(o, path);
            return o;
        }

        private static GameObject MakeArmsPrefab(string name, Color sleeve, Color hand, bool watch)
        {
            string path = OutfitsDir + "/" + name + ".prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            Material sleeveMat = Mat(name + "_Sleeve", sleeve);
            Material handMat = Mat(name + "_Hand", hand);
            var root = new GameObject(name);
            for (int s = -1; s <= 1; s += 2)
            {
                Part(root.transform, PrimitiveType.Cube, new Vector3(0.22f * s, -0.3f, 0.32f), new Vector3(0.09f, 0.09f, 0.42f), sleeveMat)
                    .transform.localRotation = Quaternion.Euler(8f, -6f * s, 0f);
                Part(root.transform, PrimitiveType.Cube, new Vector3(0.2f * s, -0.27f, 0.56f), new Vector3(0.08f, 0.06f, 0.1f), handMat);
            }
            if (watch) // 왼손목 전자시계 (23:00 에 멈춘 시계 연출용 자리)
                Part(root.transform, PrimitiveType.Cube, new Vector3(-0.2f, -0.24f, 0.49f), new Vector3(0.095f, 0.03f, 0.04f), Mat("Watch", new Color(0.05f, 0.05f, 0.05f)));

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject MakeBodyPrefab(string name, Color shirt, Color? vest)
        {
            string path = OutfitsDir + "/" + name + ".prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var root = new GameObject(name);
            Part(root.transform, PrimitiveType.Capsule, new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 0.9f, 0.4f), Mat(name + "_Shirt", shirt));
            if (vest.HasValue)
                Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.15f, 0f), new Vector3(0.62f, 0.6f, 0.42f), Mat(name + "_Vest", vest.Value));

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject Part(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>()); // 옷 모델은 충돌 없음
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void AddOutfitToPlayer(GameObject player, Outfits outfits, GameObject flashlightModel)
        {
            Transform pivot = player.transform.Find("CameraPivot");
            var arms = new GameObject("ArmsAnchor").transform;
            arms.SetParent(pivot, false);
            var body = new GameObject("BodyAnchor").transform;
            body.SetParent(player.transform, false);

            // 손 위치 (임시 팔 모델의 손 끝)
            var rightHand = new GameObject("RightHandAnchor").transform;
            rightHand.SetParent(arms, false);
            rightHand.localPosition = new Vector3(0.2f, -0.23f, 0.58f);
            var leftHand = new GameObject("LeftHandAnchor").transform;
            leftHand.SetParent(arms, false);
            leftHand.localPosition = new Vector3(-0.2f, -0.23f, 0.58f);

            var po = player.AddComponent<PlayerOutfit>();
            po.armsAnchor = arms;
            po.bodyAnchor = body;
            po.startingOutfit = outfits.casual;
            po.audioSource = player.GetComponent<AudioSource>();

            var view = pivot.gameObject.AddComponent<FirstPersonView>();
            view.mainCamera = pivot.GetComponent<Camera>();
            view.viewModelRoot = arms;

            var held = player.AddComponent<HeldItemView>();
            held.rightHandAnchor = rightHand;
            held.leftHandAnchor = leftHand;
            held.flashlightModelPrefab = flashlightModel;

            player.AddComponent<PlayerBodyAnimator>();
            player.AddComponent<HandPoseDriver>(); // 손가락 자세 (쥐기·펴기·떨림)
            var armMotion = player.AddComponent<ArmMotion>(); // 걷기 = 한 손, 달리기 = 양팔 흔들기
            armMotion.walkVisibleHand = WalkHand.Left;          // 평소엔 손전등 든 왼손만
        }

        // ───────────────────────── 손에 드는 임시 모델 ─────────────────────────

        /// <returns>손전등 모델 프리팹</returns>
        private static GameObject CreateHeldModels(Items items)
        {
            Material dark = Mat("Held_Dark", new Color(0.12f, 0.12f, 0.12f));
            Material white = Mat("Held_White", new Color(0.95f, 0.95f, 0.95f));

            GameObject flashlight = HeldPrefab("Held_Flashlight", root =>
            {
                Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0.06f), new Vector3(0.035f, 0.08f, 0.035f), dark)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0.145f), new Vector3(0.05f, 0.01f, 0.05f), Mat("Held_Lens", new Color(1f, 0.95f, 0.7f)))
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            });

            AssignHeld(items.bacchus, HeldPrefab("Held_Bacchus", root =>
            {
                Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(0.032f, 0.05f, 0.032f), Mat("Held_Brown", new Color(0.4f, 0.22f, 0.08f)));
                Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.105f, 0f), new Vector3(0.024f, 0.008f, 0.024f), Mat("Held_Gold", new Color(0.85f, 0.7f, 0.2f)));
            }));
            AssignHeld(items.battery, HeldPrefab("Held_Battery", root =>
            {
                Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.03f, 0f), new Vector3(0.016f, 0.025f, 0.016f), Mat("Held_Copper", new Color(0.75f, 0.45f, 0.2f)));
            }));
            AssignHeld(items.radio, HeldPrefab("Held_Radio", root =>
            {
                Part(root, PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), new Vector3(0.06f, 0.11f, 0.035f), dark);
                Part(root, PrimitiveType.Cylinder, new Vector3(0.018f, 0.15f, 0f), new Vector3(0.008f, 0.035f, 0.008f), dark);
                Part(root, PrimitiveType.Cube, new Vector3(0f, 0.08f, -0.018f), new Vector3(0.04f, 0.025f, 0.002f), Mat("Held_Screen", new Color(0.3f, 0.8f, 0.4f)));
            }));
            AssignHeld(items.registerKey, HeldPrefab("Held_Key", root =>
            {
                Part(root, PrimitiveType.Cube, new Vector3(0f, 0.01f, 0.03f), new Vector3(0.015f, 0.004f, 0.05f), Mat("Held_Gold", new Color(0.85f, 0.7f, 0.2f)));
                Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0f), new Vector3(0.03f, 0.003f, 0.03f), Mat("Held_KeyTag", new Color(1f, 0.8f, 0.1f)));
            }));

            AssetDatabase.SaveAssets();
            return flashlight;
        }

        private static GameObject HeldPrefab(string name, System.Action<Transform> build)
        {
            string path = Root + "/HeldModels/" + name + ".prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var root = new GameObject(name);
            build(root.transform);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void AssignHeld(ItemData item, GameObject prefab)
        {
            if (item == null || !IsGenerated(item.heldPrefab)) return; // 팀원이 진짜 모델을 연결했으면 건드리지 않음
            item.heldPrefab = prefab;
            EditorUtility.SetDirty(item);
        }

        private static void AssignHeldModels(Items items, ProceduralModels.Set models)
        {
            AssignHeld(items.bacchus, models.bacchus);
            AssignHeld(items.battery, models.battery);
            AssignHeld(items.radio, models.radio);
            AssignHeld(items.registerKey, models.key);
            AssetDatabase.SaveAssets();
        }

        // ⑨ 전신거울: 사물함 옆, 시작 지점 쪽을 보게 세움 (갈아입고 바로 확인)
        public static readonly Vector3 MirrorPos = new Vector3(6.2f, 0f, -9.4f);
        public const float MirrorYaw = -108f;

        private static void BuildMirror()
        {
            var zone = new GameObject("Zone_Mirror").transform;
            var root = new GameObject("FullLengthMirror").transform;
            root.SetParent(zone, false);
            root.SetPositionAndRotation(MirrorPos, Quaternion.Euler(0f, MirrorYaw, 0f)); // forward = 거울 앞(방 쪽)

            Material frame = Mat("MirrorFrame", new Color(0.18f, 0.13f, 0.09f)); // 짙은 나무
            const float w = 0.62f, h = 1.62f, bottom = 0.2f, t = 0.045f;
            float cy = bottom + h * 0.5f;
            MirrorPart(root, "Back", new Vector3(0f, cy, -0.03f), new Vector3(w + 2f * t, h + 2f * t, 0.025f), frame);
            MirrorPart(root, "Frame_L", new Vector3(-(w + t) * 0.5f, cy, -0.005f), new Vector3(t, h + 2f * t, 0.05f), frame);
            MirrorPart(root, "Frame_R", new Vector3((w + t) * 0.5f, cy, -0.005f), new Vector3(t, h + 2f * t, 0.05f), frame);
            MirrorPart(root, "Frame_T", new Vector3(0f, bottom + h + t * 0.5f, -0.005f), new Vector3(w, t, 0.05f), frame);
            MirrorPart(root, "Frame_B", new Vector3(0f, bottom - t * 0.5f, -0.005f), new Vector3(w, t, 0.05f), frame);
            // 받침 다리 (뒤로 비스듬히)
            for (int s = -1; s <= 1; s += 2)
            {
                var leg = MirrorPart(root, "Leg", new Vector3(s * 0.26f, 0.35f, -0.16f), new Vector3(0.035f, 0.75f, 0.035f), frame);
                leg.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
                MirrorPart(root, "Foot", new Vector3(s * 0.26f, 0.015f, -0.05f), new Vector3(0.05f, 0.03f, 0.42f), frame);
            }

            var glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(glass.GetComponent<Collider>());
            glass.name = "MirrorGlass";
            glass.transform.SetParent(root, false);
            glass.transform.localPosition = new Vector3(0f, cy, 0.022f);
            glass.transform.localScale = new Vector3(w, h, 1f);
            var mr = glass.GetComponent<MeshRenderer>();
            mr.sharedMaterial = MirrorMaterial();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glass.AddComponent<Mirror>();

            // 거울 위 조명 (탈의실 거울등): 거울 앞에 선 사람의 얼굴·몸을 비춤
            var lamp = new GameObject("MirrorLamp").AddComponent<Light>();
            lamp.transform.SetParent(root, false);
            lamp.transform.localPosition = new Vector3(0f, bottom + h + 0.25f, 0.45f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.88f, 0.72f);
            lamp.intensity = 1.6f;
            lamp.range = 3.5f;
            lamp.shadows = LightShadows.Soft;
            MirrorPart(root, "LampShade", new Vector3(0f, bottom + h + 0.1f, 0.06f), new Vector3(0.3f, 0.05f, 0.12f), frame);

            var col = root.gameObject.AddComponent<BoxCollider>(); // 지나가지 못하게
            col.center = new Vector3(0f, 0.95f, -0.1f);
            col.size = new Vector3(0.72f, 1.9f, 0.4f);

            Sign(zone, MirrorPos + Vector3.up * 2.25f, "⑨ 전신거울 — 내 모습 확인");
            zone.Find("Sign").rotation = Quaternion.Euler(0f, MirrorYaw + 180f, 0f);
        }

        private static GameObject MirrorPart(Transform parent, string name, Vector3 local, Vector3 size, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.AddComponent<MeshFilter>().sharedMesh = ProceduralKit.BoxMeters(size);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static Material MirrorMaterial()
        {
            string path = Root + "/Mat_Mirror.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("OutOfService/Mirror");
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = sh;
            // 아주 옅은 얼룩 (손자국·먼지)
            var dirt = new ProceduralKit.Painter(256, 512, Color.white, 77).Blotch(5f, 0.5f, new Color(0.78f, 0.78f, 0.78f)).Noise(0.04f).Save("Tex_MirrorDirt");
            mat.SetTexture("_Dirt", dirt);
            mat.SetFloat("_DirtStrength", 0.35f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildOutfitZone(Outfits outfits)
        {
            var zone = new GameObject("Zone_Outfit").transform;
            Sign(zone, new Vector3(6.4f, 2.5f, -12f), "⑦ 직원 사물함 — 근무복 갈아입기");
            zone.Find("Sign").rotation = Quaternion.Euler(0f, 90f, 0f); // 서쪽(시작 지점)에서 읽히게

            GameObject locker = Box("StaffLocker", zone, new Vector3(7f, 1f, -12f), new Vector3(1f, 2f, 1.2f), Mat("Locker", new Color(0.5f, 0.55f, 0.5f)));
            locker.isStatic = false;
            var hanging = Part(zone, PrimitiveType.Cube, new Vector3(6.45f, 1.2f, -12f), new Vector3(0.05f, 0.9f, 0.6f), Mat("HangingUniform", new Color(0.12f, 0.15f, 0.3f)));
            hanging.name = "HangingUniform";

            var ol = locker.AddComponent<OutfitLocker>();
            ol.lockerName = "직원 사물함";
            ol.outfit = outfits.uniform;
            ol.changeDuration = 2f;
            ol.swapLeavesPrevious = true;
            ol.displayObject = hanging;
        }

        // ───────────────────────── 헬퍼 ─────────────────────────

        /// <summary>상자 (미터 단위 UV 메시 → 크기가 달라도 텍스처가 늘어나지 않음) + 충돌체</summary>
        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.AddComponent<MeshFilter>().sharedMesh = ProceduralKit.BoxMeters(size);
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            go.AddComponent<BoxCollider>().size = size;
            go.isStatic = true;
            return go;
        }

        /// <summary>테스트 방 재질 이름 → Poly Haven 실사 재질 (텍스처가 없으면 null)</summary>
        private static Material RealisticFor(string name)
        {
            switch (name)
            {
                case "Floor": return RealisticMaterials.Get("RM_Floor", "large_floor_tiles_02", new Color(1.1f, 1.1f, 1.08f), Vector2.one / 1.8f, false, 1f);
                case "Wall": return RealisticMaterials.Get("RM_Wall", "painted_plaster_wall", new Color(0.85f, 0.86f, 0.8f), Vector2.one / 2f, false, 0.8f);
                case "Ceiling": return RealisticMaterials.Get("RM_Ceiling", "ceiling_interior", new Color(0.8f, 0.8f, 0.78f), Vector2.one / 1.2f, false, 0.6f);
                case "Table": return RealisticMaterials.Get("RM_ShelfMetal", "metal_plate", new Color(0.75f, 0.75f, 0.78f), Vector2.one, false, 1f, 0.7f);
                case "Obstacle": return RealisticMaterials.Get("RM_ObstacleMetal", "metal_plate", new Color(0.55f, 0.55f, 0.6f), Vector2.one / 1.5f, false, 0.9f, 0.6f);
                case "Showcase": return RealisticMaterials.Get("RM_Showcase", "painted_metal_shutter", new Color(0.85f, 0.95f, 1.05f), Vector2.one / 1.5f, true, 1f, 0.2f);
                case "Door": return RealisticMaterials.Get("RM_Shutter", "painted_metal_shutter", new Color(0.75f, 0.75f, 0.78f), Vector2.one / 2.5f, false, 1f, 0.3f);
                case "Locker": return RealisticMaterials.Get("RM_Locker", "painted_metal_shutter", new Color(0.6f, 0.72f, 0.65f), Vector2.one / 1.5f, true, 1f, 0.3f);
                case "HangingUniform": return RealisticMaterials.Get("RM_Fleece_Navy", "polar_fleece", new Color(0.2f, 0.25f, 0.45f), new Vector2(3f, 3f), true, 0.6f);
            }
            return null;
        }

        /// <param name="pos">예전 0.3m 큐브 중심 위치 (바닥면 = pos.y - 0.15)</param>
        private static void Pickup(Transform parent, ItemData item, int amount, Vector3 pos, Material mat)
        {
            GameObject go;
            if (item.heldPrefab != null)
            {
                // 실제 모델을 바닥/진열대 위에 놓고, 줍기 쉽게 콜라이더는 넉넉하게
                go = new GameObject("Pickup_" + item.Id);
                go.transform.SetParent(parent, false);
                go.transform.position = pos - new Vector3(0f, 0.15f, 0f);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(item.heldPrefab);
                model.transform.SetParent(go.transform, false);
                model.transform.localScale = Vector3.one * PickupModelScale; // 바닥에서 잘 보이게 실제보다 크게
                var b = ModelBounds(model);
                model.transform.localPosition = new Vector3(0f, -b.min.y, 0f); // 바닥에 딱 붙게
                model.transform.localRotation = Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f);
                var col = go.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, Mathf.Max(0.06f, b.size.y * 0.5f), 0f);
                col.size = new Vector3(Mathf.Max(0.18f, b.size.x + 0.06f), Mathf.Max(0.12f, b.size.y), Mathf.Max(0.18f, b.size.z + 0.06f));
                // 어두운 방에서 찾기 쉽게 작은 불빛
                var glow = new GameObject("Glint").AddComponent<Light>();
                glow.transform.SetParent(go.transform, false);
                glow.transform.localPosition = new Vector3(0f, b.size.y + 0.15f, 0f);
                glow.type = LightType.Point;
                glow.range = 0.45f;
                glow.intensity = 0.12f; // 은은하게 (찾을 수는 있지만 눈에 띄지 않게)
                glow.color = new Color(1f, 0.9f, 0.7f);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Pickup_" + item.Id;
                go.transform.SetParent(parent, false);
                go.transform.position = pos;
                go.transform.localScale = Vector3.one * 0.3f;
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }
            var p = go.AddComponent<ItemPickup>();
            p.item = item;
            p.amount = amount;
        }

        private static Bounds ModelBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one * 0.1f);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            b.center -= go.transform.position;
            return b;
        }

        private static void Sign(Transform parent, Vector3 pos, string text)
        {
            var go = new GameObject("Sign");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 48;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(1f, 1f, 0.8f);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                tm.font = font;
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
        }

        private static Material Mat(string name, Color color)
        {
            Material real = RealisticFor(name); // 실사 텍스처가 있으면 우선 사용
            if (real != null) return real;
            string path = MatDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;

            Shader shader = GraphicsSettings.currentRenderPipeline != null
                ? Shader.Find("Universal Render Pipeline/Lit")
                : Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
#endif
