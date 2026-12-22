// UniTools.cs — 대학교 맵 손질 도구 (메뉴: Tools > University)
//   길찾기 바닥 다시 굽기: 벽·가구의 부딪힘 상자를 옮기거나 더한 뒤에 한 번 돌린다. 괴물(NavMeshAgent)이 다닐 바닥이 새로 만들어진다.
//   AI Navigation 패키지 없이 엔진에 들어 있는 기능만 쓴다. 구운 결과는 Map4_University_NavMesh.asset 이고, 씬의 UniNav 가 실행 중에 얹는다.
using System.Collections.Generic;
using System.IO;
using OutOfService;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Hanul.EditorTools
{
    public static class UniTools
    {
        public const string ScenePath = "Assets/Maps/University/Map4_University.unity";
        public const string NavPath = "Assets/Maps/University/Map4_University_NavMesh.asset";

        // 괴물 크기: 플레이어(반지름 0.35, 키 1.8)와 비슷하게 잡았다. 문 폭이 0.9m 라 반지름을 0.4 넘게 키우면 문을 못 지난다.
        public const float AgentRadius = 0.36f, AgentHeight = 1.8f, AgentClimb = 0.3f, AgentSlope = 44f;

        [MenuItem("Tools/University/길찾기 바닥 다시 굽기")]
        static void BakeNavMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("대학교", "플레이를 끈 뒤에 실행하세요.", "확인"); return; }
            if (SceneManager.GetActiveScene().path != ScenePath) { EditorUtility.DisplayDialog("대학교", "Map4_University 씬을 연 뒤에 실행하세요.", "확인"); return; }
            EditorUtility.DisplayDialog("대학교", BakeNav(), "확인");
        }

        /// <summary>열려 있는 대학교 씬의 길찾기 바닥을 다시 굽고 저장한다. 결과를 한 줄로 돌려준다.</summary>
        public static string BakeNav()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) return "대학교 씬이 열려 있지 않음";

            // 건물 전체: 가로 140m, 세로 33m, 지하 1층 바닥(-4.2m)부터 12층 천장(약 60m)까지
            var bounds = new Bounds(new Vector3(0f, 30f, 14f), new Vector3(150f, 80f, 50f));
            var skip = new List<NavMeshBuildMarkup>();
            // 여닫는 문짝은 뺀다 (닫힌 문이 길을 끊지 않게. 잠긴 문은 그대로 벽으로 남는다)
            foreach (var door in Object.FindObjectsByType<MarketSwingDoor>(FindObjectsInactive.Include))
                skip.Add(new NavMeshBuildMarkup { root = door.transform, ignoreFromBuild = true });
            // 엘리베이터 칸과 승강장 문은 움직이므로 뺀다
            var lift = Object.FindAnyObjectByType<UniElevator>(FindObjectsInactive.Include);
            if (lift)
            {
                if (lift.car) skip.Add(new NavMeshBuildMarkup { root = lift.car, ignoreFromBuild = true });
                foreach (var stop in lift.stops)
                {
                    if (stop.left) skip.Add(new NavMeshBuildMarkup { root = stop.left, ignoreFromBuild = true });
                    if (stop.right) skip.Add(new NavMeshBuildMarkup { root = stop.right, ignoreFromBuild = true });
                }
            }

            // 천장 판("ColCeil")도 뺀다: 윗면이 걷는 바닥으로 구워지면 지붕 위와 천장 속에 아무도 못 가는 바닥이 생겨,
            // 괴물 자리를 길찾기 바닥에서 아무 데나 뽑을 때 그런 곳이 걸린다
            foreach (var box in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include))
                if (box.name == "ColCeil") skip.Add(new NavMeshBuildMarkup { root = box.transform, ignoreFromBuild = true });

            var nav = Object.FindAnyObjectByType<UniNav>(FindObjectsInactive.Include);
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, skip, sources);
            // 굽지 않을 상자: 안쪽을 "걸을 수 없음"(영역 1)으로 덮는다
            if (nav && nav.noWalk != null)
                foreach (var box in nav.noWalk)
                    sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, transform = Matrix4x4.TRS(box.center, Quaternion.identity, Vector3.one), size = box.size, area = 1 });
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = AgentRadius; settings.agentHeight = AgentHeight; settings.agentClimb = AgentClimb; settings.agentSlope = AgentSlope;
            settings.minRegionArea = 18f;  // 책상 위, 막아 둔 계단참, 셔터 밖 현관 같은 외딴 조각은 버린다 (이어진 바닥은 넓이와 상관없이 남는다)
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (!data) return "길찾기 바닥을 만들지 못함";
            data.name = "Map4_University_NavMesh";

            AssetDatabase.CreateAsset(data, NavPath);   // 같은 자리에 덮어쓴다 (파일의 고유 번호는 그대로)

            if (!nav)
            {
                var parent = GameObject.Find("U_Gameplay");
                var holder = new GameObject("Nav");
                if (parent) holder.transform.SetParent(parent.transform, false);
                nav = holder.AddComponent<UniNav>();
            }
            if (nav.data != data) { nav.data = data; EditorUtility.SetDirty(nav); EditorSceneManager.MarkSceneDirty(scene); }
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);
            return $"길찾기 바닥을 구웠습니다. 재료 {sources.Count}개(굽지 않을 상자 {(nav.noWalk != null ? nav.noWalk.Length : 0)}개), 파일 {new FileInfo(NavPath).Length / 1e6:0.0}MB";
        }
    }
}
