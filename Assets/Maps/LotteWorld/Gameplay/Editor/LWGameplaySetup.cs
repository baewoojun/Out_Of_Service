// LWGameplaySetup.cs — 롯데월드 맵을 플레이할 수 있게 놓기 (마켓 맵의 플레이어·게임 관리자·괴물·사망/탈출 화면 재사용)
// 메뉴 Tools > LotteWorld > Gameplay >
//   1 플레이어 프리팹 만들기   Scenes/MarketPrototype_v7 의 플레이어(MarketPlayer)를 Gameplay/Prefabs/LW_Player.prefab 로 복사
//                              + Tag Player + LWDeathJudge(물·추락·맵 밖 사망). 퓨즈 프리팹 LW_Fuse.prefab 도 만듦
//   2 게임 놓기               Map3_LotteWorld 에 LW_Gameplay 를 새로 만듦 (다시 누르면 LW_Gameplay 만 지우고 새로):
//                              플레이어(서쪽 성문 안 홀) / 게임 관리자(MarketGame + LWGame) / 퓨즈 3개 /
//                              A11 지하 계단 탈출 셔터(LWEscapeGate) / 토끼 괴물 1마리·거북이 괴물 1마리, 둘 다 어드벤처 (LWMonster)
//                              퀴즈 미션(LWRideMission): 스폰 앞 게시판 둘 (퓨즈 안내도 LWFuseBoard, 퀴즈 LWQuizBoard). 기구는 퀴즈 순서대로 앞에서 R.
//                              퓨즈를 다 모은 뒤 기구 앞에서 R → AI 퀴즈 → 다 맞히면 그 기구 가동 (순서 상관없음)
//                              씬의 MainCamera·Flashlight(LotteWorldFlashlight)는 끔 (플레이어 것이 대신함)
//                              매직아일랜드 호수·석호·아틀란티스 물에 WaterSurface (빠짐 판정용)
//                              어드벤처 기구 4개에 탑승(RideSeats) 붙이기 (RidesParkSetup.AddSeats)
// 퓨즈·괴물 자리는 아래 배열. 옮기고 싶으면 씬에서 직접 옮겨도 됨 (단, 2 를 다시 누르면 배열 자리로 돌아감).
// 씬 저장은 직접 (Ctrl+S). Undo 됨.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using BunnyMonsterKit;
using LotteWorld.Rides;
using LotteWorld.Sound;
using OutOfService;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LotteWorld.Gameplay.EditorTools
{
    public static class LWGameplaySetup
    {
        const string Menu = "Tools/LotteWorld/Gameplay/";
        const string Dir = "Assets/Maps/LotteWorld/Gameplay";
        const string PrefabDir = Dir + "/Prefabs";
        const string MatDir = Dir + "/Materials";
        const string PlayerPrefab = PrefabDir + "/LW_Player.prefab";
        const string FusePrefab = PrefabDir + "/LW_Fuse.prefab";
        const string MarketScene = "Assets/Scenes/MarketPrototype_v7.unity";
        const string BunnyPrefab = "Assets/OutOfService/Monsters/BunnyMonster/BunnyMonster.prefab";
        const string LotteScene = "Map3_LotteWorld";
        const string RootName = "LW_Gameplay";

        // 시작 자리: 서쪽 성(Bld_NWCastleHalls) 가운데 홀, 큰 양문 4.5 m 안쪽 (x, z). 문(동쪽, 공원 안)을 봄. 문은 LWStartGate 가 엶
        static readonly Vector2 WestGateSpawn = new Vector2(-174.6f, -6.3f);
        const float WestGateYaw = 93.1f;
        // 퓨즈 자리 (월드 x, z). 높이는 바닥을 쏴서 맞춤. 1 회전목마 남쪽(실내 동쪽)만 여기서 정하고, 2·3 은 매직아일랜드(IslandFuseSpots)
        static readonly Vector2[] FuseSpots = { new Vector2(87.25f, -25f) };
        // 매직아일랜드 퓨즈 자리 (섬 씬이 안 열려 있어도 놓이게 높이까지 적음): 2 성 앞, 3 스카이드롭 옆. 물체는 실내 씬(LW_Gameplay/Fuses)에 둔다
        static readonly Vector3[] IslandFuseSpots = { new Vector3(-124f, -5.97f, 228f), new Vector3(-171.2f, -5.97f, 308f) };
        // 괴물 자리 (x, z, 나타나는 퓨즈 수). 토끼는 어드벤처 서쪽에 한 마리, 처음부터 나온다
        static readonly Vector3[] MonsterSpots = { new Vector3(-60f, 20f, 0) };
        // 거북이 괴물 자리 (x, z, 나타나는 퓨즈 수). 어드벤처 동쪽(탈출로 근처)에 한 마리, 처음부터 나온다
        const string TurtlePrefab = "Assets/OutOfService/Monsters/BunnyMonster/TurtleMonster.prefab";
        static readonly Vector3[] TurtleSpots = { new Vector3(60f, -20f, 0) };

        // ------------------------------------------------------------------ 1
        [MenuItem(Menu + "1 플레이어·퓨즈 프리팹 만들기", false, 1)]
        public static void BuildPrefabs()
        {
            System.IO.Directory.CreateDirectory(PrefabDir); System.IO.Directory.CreateDirectory(MatDir);
            BuildPlayerPrefab();
            BuildFusePrefab();
            AssetDatabase.SaveAssets();
        }

        static void BuildPlayerPrefab()
        {
            var already = SceneManager.GetSceneByPath(MarketScene);
            bool wasOpen = already.IsValid() && already.isLoaded;
            var opened = wasOpen ? already : EditorSceneManager.OpenScene(MarketScene, OpenSceneMode.Additive);
            try
            {
                var src = opened.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MarketPlayer>(true)).FirstOrDefault();
                if (src == null) { Debug.LogError("[LW Gameplay] " + MarketScene + " 에 MarketPlayer 가 없음"); return; }
                var copy = Object.Instantiate(src.gameObject);
                copy.name = "LW_Player";
                SceneManager.MoveGameObjectToScene(copy, opened);
                copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                copy.tag = "Player";
                if (!copy.GetComponent<LWDeathJudge>()) copy.AddComponent<LWDeathJudge>();
                int saved = SaveSceneOnlyAssets(copy);   // 마트 빌더가 씬 안에만 만든 손 메시·재질 → 에셋으로 (안 그러면 프리팹에서 비어 분홍색)
                PrefabUtility.SaveAsPrefabAsset(copy, PlayerPrefab);
                Object.DestroyImmediate(copy);
                Debug.Log("[LW Gameplay] 플레이어 프리팹: " + PlayerPrefab + " (원본: " + src.name + ", 씬 전용 메시·재질 " + saved + "개 에셋으로 저장)");
            }
            finally { if (!wasOpen) EditorSceneManager.CloseScene(opened, true); }
        }

        // 에셋 파일이 없는(씬 안에서만 만든) 메시·재질을 Gameplay/PlayerAssets 에 저장하고 그걸로 바꿔 끼움
        static int SaveSceneOnlyAssets(GameObject go)
        {
            const string dir = Dir + "/PlayerAssets";
            System.IO.Directory.CreateDirectory(dir);
            var done = new Dictionary<Object, Object>(); int n = 0;
            T Keep<T>(T obj, string ext) where T : Object
            {
                if (obj == null || !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(obj))) return obj;
                if (done.TryGetValue(obj, out var d)) return (T)d;
                var copy = Object.Instantiate(obj); copy.name = obj.name;
                string safe = string.Concat(obj.name.Split(System.IO.Path.GetInvalidFileNameChars())).Trim(); if (safe == "") safe = typeof(T).Name;
                string path = AssetDatabase.GenerateUniqueAssetPath(dir + "/" + safe + ext);
                AssetDatabase.CreateAsset(copy, path); done[obj] = copy; n++;
                return copy;
            }
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) mf.sharedMesh = Keep(mf.sharedMesh, ".asset");
            foreach (var sm in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sm.sharedMesh = Keep(sm.sharedMesh, ".asset");
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Keep(mats[i], ".mat");
                r.sharedMaterials = mats;
            }
            return n;
        }

        static Material Mat(string name, Color baseColor, Color emission, float metal, float smooth)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", baseColor); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale;
            g.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        static void BuildFusePrefab()
        {
            var glass = Mat("LW_FuseGlass", new Color(1f, 0.55f, 0.1f, 1f), new Color(3.2f, 1.4f, 0.2f), 0f, 0.85f);
            var cap = Mat("LW_FuseCap", new Color(0.75f, 0.72f, 0.65f), Color.black, 1f, 0.6f);
            var root = new GameObject("LW_Fuse");
            var visual = new GameObject("Visual").transform; visual.SetParent(root.transform, false); visual.localPosition = new Vector3(0, 1.0f, 0);
            Part(PrimitiveType.Cylinder, visual, Vector3.zero, new Vector3(0.16f, 0.16f, 0.16f), glass);
            Part(PrimitiveType.Cylinder, visual, new Vector3(0, 0.19f, 0), new Vector3(0.19f, 0.04f, 0.19f), cap);
            Part(PrimitiveType.Cylinder, visual, new Vector3(0, -0.19f, 0), new Vector3(0.19f, 0.04f, 0.19f), cap);
            var lg = new GameObject("Glow").AddComponent<Light>(); lg.transform.SetParent(visual, false);
            lg.type = LightType.Point; lg.color = new Color(1f, 0.6f, 0.2f); lg.range = 4f; lg.intensity = 2f; lg.shadows = LightShadows.None;
            var col = root.AddComponent<BoxCollider>(); col.center = new Vector3(0, 1.0f, 0); col.size = new Vector3(0.6f, 0.8f, 0.6f);   // E 로 집는 레이캐스트 대상
            root.AddComponent<MarketInteractable>().kind = MarketInteractable.Kind.Fuse;
            root.AddComponent<LWFuseBob>().visual = visual;
            PrefabUtility.SaveAsPrefabAsset(root, FusePrefab);
            Object.DestroyImmediate(root);
            Debug.Log("[LW Gameplay] 퓨즈 프리팹: " + FusePrefab);
            LWFusePrefabUpgrade.Upgrade();   // 마트와 같은 카트리지 퓨즈 모양으로
        }

        // ------------------------------------------------------------------ 2
        [MenuItem(Menu + "2 게임 놓기 (플레이어·퓨즈·탈출로·괴물)", false, 2)]
        public static void PlaceGame()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[LW Gameplay] 플레이 중에는 못 함"); return; }
            var scene = SceneManager.GetSceneByName(LotteScene);
            if (!scene.isLoaded) { Debug.LogError("[LW Gameplay] " + LotteScene + " 씬이 열려 있어야 함"); return; }
            var playerPf = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
            var fusePf = AssetDatabase.LoadAssetAtPath<GameObject>(FusePrefab);
            if (playerPf == null || fusePf == null) { BuildPrefabs(); playerPf = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab); fusePf = AssetDatabase.LoadAssetAtPath<GameObject>(FusePrefab); }
            if (playerPf == null) return;

            Undo.IncrementCurrentGroup(); int grp = Undo.GetCurrentGroup();
            var log = new List<string>();
            var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old) Undo.DestroyObjectImmediate(old);
            var root = new GameObject(RootName); Undo.RegisterCreatedObjectUndo(root, "LW gameplay");
            SceneManager.MoveGameObjectToScene(root, scene);
            Physics.SyncTransforms();

            // 플레이어
            // 시작 자리: 어드벤처 서쪽 성문 안쪽 홀, 닫힌 문(공원 쪽)을 보고 섬. 마트에서 탈출하면 여기로 이어지고 문이 열림
            var spawnGo = new GameObject("Spawn_WestGate"); spawnGo.transform.SetParent(root.transform, false);
            // 홀 안이라 천장을 맞지 않게 1층 바닥 바로 위(2.5 m)에서 아래로 쏨
            spawnGo.transform.SetPositionAndRotation(Ground(new Vector3(WestGateSpawn.x, 2.5f, WestGateSpawn.y), 0f), Quaternion.Euler(0, WestGateYaw, 0));
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPf, scene);
            player.transform.SetParent(root.transform, false);
            // 플레이어 루트는 캡슐 가운데라서 발이 바닥에 닿게 (높이/2 - center.y) 만큼 올림. 안 그러면 몸 절반이 바닥 밑이라 빠짐
            var pcc = player.GetComponent<CharacterController>();
            float footLift = pcc ? pcc.height * 0.5f - pcc.center.y + 0.05f : 0.05f;
            player.transform.SetPositionAndRotation(spawnGo.transform.position + Vector3.up * footLift, spawnGo.transform.rotation);
            log.Add("플레이어 " + player.transform.position.ToString("0.0"));

            // 게임 관리자
            var gameGo = new GameObject("Game"); gameGo.transform.SetParent(root.transform, false);
            var game = gameGo.AddComponent<MarketGame>(); game.fusesNeeded = FuseSpots.Length + IslandFuseSpots.Length;
            var lw = gameGo.AddComponent<LWGame>();
            gameGo.AddComponent<LWStartGate>();

            // 탈출로
            lw.escapeGate = BuildEscapeGate(root.transform, log);

            // 퓨즈
            var fuses = new GameObject("Fuses").transform; fuses.SetParent(root.transform, false);
            for (int i = 0; i < FuseSpots.Length + IslandFuseSpots.Length; i++)
            {
                var f = (GameObject)PrefabUtility.InstantiatePrefab(fusePf, scene);
                f.name = "Fuse_" + (i + 1); f.transform.SetParent(fuses, false);
                f.transform.position = i < FuseSpots.Length ? Ground(new Vector3(FuseSpots[i].x, 30f, FuseSpots[i].y)) : IslandFuseSpots[i - FuseSpots.Length];
                log.Add(f.name + " " + f.transform.position.ToString("0.0"));
            }

            // 퀴즈 미션(놀이기구 순서 가동) + 스폰 게시판(퓨즈 안내도)
            LWRideMissionBuilder.Build(root.transform, gameGo, lw.escapeGate, spawnGo.transform, log);

            // 괴물
            var bunnyPf = AssetDatabase.LoadAssetAtPath<GameObject>(BunnyPrefab);
            if (bunnyPf)
            {
                var mons = new GameObject("Monsters").transform; mons.SetParent(root.transform, false);
                for (int i = 0; i < MonsterSpots.Length; i++)
                {
                    var m = (GameObject)PrefabUtility.InstantiatePrefab(bunnyPf, scene);
                    m.name = "Bunny_" + (i + 1); m.transform.SetParent(mons, false);
                    m.transform.SetPositionAndRotation(Ground(new Vector3(MonsterSpots[i].x, 30f, MonsterSpots[i].y)), Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                    m.AddComponent<LWMonster>().appearAtFuses = (int)MonsterSpots[i].z;
                    log.Add(m.name + " " + m.transform.position.ToString("0.0") + " (퓨즈 " + (int)MonsterSpots[i].z + "개부터)");
                }
                var turtlePf = AssetDatabase.LoadAssetAtPath<GameObject>(TurtlePrefab);
                for (int i = 0; turtlePf && i < TurtleSpots.Length; i++)
                {
                    var m = (GameObject)PrefabUtility.InstantiatePrefab(turtlePf, scene);
                    m.name = "Turtle_" + (i + 1); m.transform.SetParent(mons, false);
                    m.transform.SetPositionAndRotation(Ground(new Vector3(TurtleSpots[i].x, 30f, TurtleSpots[i].y)), Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                    m.AddComponent<LWMonster>().appearAtFuses = (int)TurtleSpots[i].z;
                    log.Add(m.name + " " + m.transform.position.ToString("0.0") + " (퓨즈 " + (int)TurtleSpots[i].z + "개부터)");
                }
            }
            else log.Add("토끼 괴물 프리팹 없음: " + BunnyPrefab);

            // 겹치는 카메라·손전등 끄기
            foreach (var cam in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)))
                if (cam.CompareTag("MainCamera") && !cam.transform.IsChildOf(root.transform) && cam.gameObject.activeSelf)
                { Undo.RecordObject(cam.gameObject, "LW cam off"); cam.gameObject.SetActive(false); log.Add("씬 카메라 끔: " + cam.name); }
            foreach (var fl in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<LotteWorld.Night.LotteWorldFlashlight>(true)))
                if (fl.gameObject.activeSelf) { Undo.RecordObject(fl.gameObject, "LW flashlight off"); fl.gameObject.SetActive(false); log.Add("씬 손전등 끔: " + fl.name); }

            // 매직아일랜드 물 빠짐 판정
            int ws = 0;
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                var sc = SceneManager.GetSceneAt(s); if (!sc.isLoaded) continue;
                foreach (var r in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true)))
                    if ((r.name == "Lake_Water" || r.name == "Water_Lagoon" || r.name == "Water_AtlantisPool") && !r.GetComponent<WaterSurface>())
                    { Undo.AddComponent<WaterSurface>(r.gameObject); EditorSceneManager.MarkSceneDirty(sc); ws++; }
            }
            log.Add("물 판정 붙임 " + ws);

            // 어드벤처 기구 탑승
            LotteWorldLook.RidesParkSetup.AddSeats();

            Undo.CollapseUndoOperations(grp);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[LW Gameplay] 게임 놓기:\n  " + string.Join("\n  ", log) + "\n씬 저장은 직접 (Ctrl+S)");
        }

        // 바닥 높이 (위에서 아래로 쏴서 가장 높은 위쪽 면)
        static Vector3 Ground(Vector3 p, float above = 30f)
        {
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, p.y + above, p.z), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (h.normal.y > 0.7f) return h.point;
            return p;
        }

        // A11 계단: 계단 디딤판(1층 높이~지하) 꼭짓점으로 내려가는 방향과 폭을 재서 입구에 셔터를 세움
        static LWEscapeGate BuildEscapeGate(Transform root, List<string> log)
        {
            var a11 = GameObject.Find("LotteWorld_Baked/LotteWorld_A11");
            if (a11 == null) { log.Add("A11 계단 없음 → 탈출로 못 만듦"); return null; }
            var rail = a11.GetComponentsInChildren<MeshFilter>().FirstOrDefault(m => m.name.Contains("CreamWhite"));
            var top = new List<Vector3>(); var bottom = new List<Vector3>();
            foreach (var mf in a11.GetComponentsInChildren<MeshFilter>())
            {
                var M = mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var w = M.MultiplyPoint3x4(v);
                    if (mf == rail && w.y > -0.3f && w.y < 1.6f) top.Add(w);
                    if (w.y < -5.2f) bottom.Add(w);
                }
            }
            if (top.Count == 0 || bottom.Count == 0) { log.Add("A11 난간·바닥을 못 찾음"); return null; }
            Vector3 topC = Avg(top), botC = Avg(bottom);
            Vector3 dir = botC - topC; dir.y = 0; dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            float aMin = top.Min(v => Vector3.Dot(v - topC, dir)), aMax = top.Max(v => Vector3.Dot(v - topC, dir));
            float sMin = top.Min(v => Vector3.Dot(v - topC, side)), sMax = top.Max(v => Vector3.Dot(v - topC, side));
            float width = sMax - sMin, length = aMax - aMin;
            Vector3 entrance = topC + dir * (aMin + 0.4f) + side * ((sMin + sMax) * 0.5f); entrance.y = 0f;

            var gateGo = new GameObject("EscapeGate_A11"); gateGo.transform.SetParent(root, false);
            gateGo.transform.SetPositionAndRotation(entrance, Quaternion.LookRotation(dir, Vector3.up));
            var gate = gateGo.AddComponent<LWEscapeGate>();

            var steel = Mat("LW_EscapeShutter", new Color(0.32f, 0.33f, 0.34f), Color.black, 0.8f, 0.35f);
            var stripe = Mat("LW_EscapeStripe", new Color(0.95f, 0.75f, 0.1f), new Color(0.4f, 0.25f, 0f), 0f, 0.4f);
            var shutter = new GameObject("Shutter").transform; shutter.SetParent(gateGo.transform, false);
            float h = 3.2f;
            Part(PrimitiveType.Cube, shutter, new Vector3(0, h * 0.5f, 0), new Vector3(width, h, 0.12f), steel);
            for (int i = 0; i < 6; i++) Part(PrimitiveType.Cube, shutter, new Vector3(0, 0.35f + i * 0.5f, -0.07f), new Vector3(width, 0.05f, 0.02f), steel);
            Part(PrimitiveType.Cube, shutter, new Vector3(0, 0.12f, -0.08f), new Vector3(width, 0.18f, 0.03f), stripe);
            var blocker = shutter.gameObject.AddComponent<BoxCollider>(); blocker.center = new Vector3(0, h * 0.5f, 0); blocker.size = new Vector3(width + 0.6f, h, 0.4f);
            gate.shutter = shutter; gate.blocker = blocker;
            gate.promptBox = new Bounds(new Vector3(0, 1.5f, -2.2f), new Vector3(width + 3f, 3f, 3.5f));
            gate.exitBox = new Bounds(new Vector3(0, botC.y + 1.2f, length - 2.5f), new Vector3(width + 2f, 3f, 4f));

            var snd = gateGo.AddComponent<AudioSource>(); snd.playOnAwake = false; snd.spatialBlend = 1f; snd.maxDistance = 40f;
            gate.openSound = snd;
            log.Add(string.Format("탈출 셔터 {0} 폭 {1:0.0} m, 계단 길이 {2:0.0} m, 방향 {3}", entrance.ToString("0.0"), width, length, dir.ToString("0.00")));
            return gate;
        }

        // ------------------------------------------------------------------ 퀴즈 미션·게시판
        [MenuItem(Menu + "2b 퀴즈 미션·게시판만 놓기", false, 3)]
        public static void PlaceRideMission()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[LW Gameplay] 플레이 중에는 못 함"); return; }
            var scene = SceneManager.GetSceneByName(LotteScene);
            var root = scene.isLoaded ? scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName) : null;
            var game = root ? root.GetComponentInChildren<LWGame>(true) : null;
            var spawn = root ? root.transform.Find("Spawn_WestGate") : null;
            if (game == null || spawn == null) { Debug.LogError("[LW Gameplay] " + RootName + " 가 없음 → 먼저 2 게임 놓기"); return; }
            Undo.IncrementCurrentGroup(); int grp = Undo.GetCurrentGroup();
            var oldMission = game.GetComponent<LWRideMission>(); if (oldMission) Undo.DestroyObjectImmediate(oldMission);
            foreach (var name in new[] { "RideConsoles", "FuseBoard", "QuizBoard" })   // RideConsoles: 예전 조작반이 남아 있으면 지움
            { var t = root.transform.Find(name); if (t) Undo.DestroyObjectImmediate(t.gameObject); }
            int before = root.transform.childCount;
            var log = new List<string>();
            LWRideMissionBuilder.Build(root.transform, game.gameObject, game.escapeGate, spawn, log);
            for (int i = before; i < root.transform.childCount; i++) Undo.RegisterCreatedObjectUndo(root.transform.GetChild(i).gameObject, "LW ride mission");
            Undo.CollapseUndoOperations(grp);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[LW Gameplay] 퀴즈 미션 놓기:\n  " + string.Join("\n  ", log) + "\n씬 저장은 직접 (Ctrl+S)");
        }

        // ------------------------------------------------------------------ 3
        // 빌드에서도 마트 → 롯데월드로 넘어가게 롯데월드 실내·야외 씬을 빌드 목록에 넣음 (있으면 그대로)
        [MenuItem(Menu + "3 빌드 목록에 롯데월드 넣기", false, 4)]
        public static void AddToBuild()
        {
            var list = EditorBuildSettings.scenes.ToList();
            int added = 0;
            foreach (var path in new[] { "Assets/Maps/LotteWorld/Map3_LotteWorld.unity", "Assets/Maps/LotteWorld/Map3_MagicIsland.unity" })
            {
                if (list.Any(s => s.path == path)) continue;
                list.Add(new EditorBuildSettingsScene(path, true)); added++;
            }
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[LW Gameplay] 빌드 목록: " + added + "개 넣음 → " + string.Join(", ", list.Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path))));
        }

        static Vector3 Avg(List<Vector3> l) { var s = Vector3.zero; foreach (var v in l) s += v; return s / l.Count; }
    }
}
#endif
