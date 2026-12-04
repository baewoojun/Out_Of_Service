#if UNITY_EDITOR
using BunnyMonsterKit;
using OutOfService;
using OutOfService.AI;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace OutOfService.AI.EditorTools
{
    /// <summary>
    /// 에일리언 스타일 이중 AI 및 맵 구역·기믹을 씬에 원클릭 배치하는 에디터 메뉴.
    /// 메뉴: Tools > Out Of Service > AI > ...
    /// </summary>
    public static class AlienAISetupMenu
    {
        private const string MenuRoot = "Tools/Out Of Service/AI/";

        [MenuItem(MenuRoot + "1. 씬에 관찰자 AI (ObserverDirectorAI) 배치", false, 1)]
        public static void CreateOrSelectDirector()
        {
            ObserverDirectorAI existing = Object.FindAnyObjectByType<ObserverDirectorAI>();
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                EditorGUIUtility.PingObject(existing.gameObject);
                Debug.Log("[AlienAI] 이미 씬에 ObserverDirectorAI가 있습니다.");
                return;
            }

            var go = new GameObject("ObserverDirectorAI");
            Undo.RegisterCreatedObjectUndo(go, "Create ObserverDirectorAI");
            go.AddComponent<MonsterLearningMemory>();
            go.AddComponent<ObserverDirectorAI>();
            Selection.activeGameObject = go;
            EditorGUIUtility.PingObject(go);
            Debug.Log("[AlienAI] ObserverDirectorAI + MonsterLearningMemory 생성 완료.");
        }

        [MenuItem(MenuRoot + "2. 맵 구역 (MapZone) 생성 (예: 열차 주변)", false, 2)]
        public static void CreateMapZone()
        {
            GameObject root = GameObject.Find("AI_MapZones");
            if (root == null)
            {
                root = new GameObject("AI_MapZones");
                Undo.RegisterCreatedObjectUndo(root, "Create AI_MapZones");
            }

            var go = new GameObject("Zone_열차주변");
            Undo.RegisterCreatedObjectUndo(go, "Create MapZone");
            go.transform.SetParent(root.transform, false);

            if (SceneView.lastActiveSceneView != null)
            {
                go.transform.position = SceneView.lastActiveSceneView.pivot;
            }

            MapZone zone = go.AddComponent<MapZone>();
            zone.zoneName = "열차 주변";
            zone.radius = 16f;

            Selection.activeGameObject = go;
            EditorGUIUtility.PingObject(go);
            Debug.Log("[AlienAI] MapZone 생성 완료. Inspector에서 zoneName(예: 열차 주변, 정문 로비 등)과 radius를 조정하세요.");
        }

        [MenuItem(MenuRoot + "3. 선택한 괴물에 NavMeshAgent + Monster 레이어 설정", false, 3)]
        public static void ConfigureNavMeshOnSelectedMonsters()
        {
            GameObject[] selected = Selection.gameObjects;
            if (selected == null || selected.Length == 0)
            {
                EditorUtility.DisplayDialog("Alien AI Setup", "먼저 Hierarchy에서 괴물 오브젝트(BunnyMonster, BunnyTwin, TurtleMonster, MarketThreat 등)를 선택하세요.", "OK");
                return;
            }

            int monsterLayer = LayerMask.NameToLayer("Monster");
            int updated = 0;

            for (int i = 0; i < selected.Length; i++)
            {
                GameObject go = selected[i];
                if (go.GetComponent<BunnyMonster>() == null && go.GetComponent<MarketThreat>() == null) continue;

                Undo.RecordObject(go, "Configure Monster NavMeshAgent");
                NavMeshAgent agent = go.GetComponent<NavMeshAgent>();
                if (agent == null) agent = Undo.AddComponent<NavMeshAgent>(go);

                float scale = 1.6f;
                BunnyMonster bm = go.GetComponent<BunnyMonster>();
                MarketThreat mt = go.GetComponent<MarketThreat>();
                if (bm != null) scale = Mathf.Max(0.5f, bm.monsterScale);
                else if (mt != null) scale = Mathf.Max(0.5f, mt.monsterScale);

                agent.radius = Mathf.Clamp(0.38f * scale, 0.35f, 0.72f);
                agent.height = 2.0f * scale;
                agent.speed = 3.8f;
                agent.angularSpeed = 320f;
                agent.acceleration = 12f;
                agent.stoppingDistance = 0.45f * Mathf.Lerp(1f, scale, 0.5f);
                agent.autoBraking = true;
                agent.updateRotation = false;

                if (monsterLayer >= 0) go.layer = monsterLayer;
                EditorUtility.SetDirty(go);
                updated++;
            }

            Debug.Log("[AlienAI] 괴물 " + updated + "개에 NavMeshAgent 및 Monster 레이어 설정 완료. (씬의 바닥에 NavMesh를 구우면 자동으로 벽을 피해 경로 탐색합니다.)");
        }

        [MenuItem(MenuRoot + "4. 테스트용 유인·퇴치 기믹 샘플 생성", false, 4)]
        public static void CreateSampleGimmicks()
        {
            Vector3 basePos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;

            GameObject decoy = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            decoy.name = "Sample_SoundDecoyGimmick";
            decoy.transform.position = basePos + Vector3.left * 2f;
            decoy.transform.localScale = new Vector3(0.35f, 0.25f, 0.35f);
            Undo.RegisterCreatedObjectUndo(decoy, "Create Sample Decoy");
            DistractionGimmick dg = decoy.AddComponent<DistractionGimmick>();
            dg.category = TacticCategory.SoundDecoy;
            dg.tacticId = "RadioDecoy";
            dg.isRepel = false;
            dg.effectiveRadius = 20f;
            dg.baseDuration = 8f;

            GameObject repel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            repel.name = "Sample_RepelGimmick";
            repel.transform.position = basePos + Vector3.right * 2f;
            repel.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            Undo.RegisterCreatedObjectUndo(repel, "Create Sample Repel");
            DistractionGimmick rg = repel.AddComponent<DistractionGimmick>();
            rg.category = TacticCategory.RepelDevice;
            rg.tacticId = "RepelFlare";
            rg.isRepel = true;
            rg.effectiveRadius = 16f;
            rg.baseDuration = 6.5f;

            Selection.activeGameObject = decoy;
            Debug.Log("[AlienAI] 샘플 유인/퇴치 기믹 2개 생성 완료. 코드나 버튼 이벤트에서 DistractionGimmick.Trigger()를 호출하세요.");
        }
    }
}
#endif
