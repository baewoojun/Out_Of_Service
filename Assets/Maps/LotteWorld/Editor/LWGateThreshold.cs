// LWGateThreshold.cs — 롯데월드 북쪽 외벽과 매직아일랜드 잔디 사이의 빈 띠를 잔디로 메운다.
//   건물 바닥(z ~126.4 까지)과 매직아일랜드 땅(z ~127.4 부터) 사이에 폭 0.5~1m 띠가 비어 있었다:
//   보이는 바닥도 충돌체도 없어서 검게 뚫려 보이고, 북문으로 나가다 빠질 수 있었다.
//   외벽을 따라 1m 간격으로 광선을 쏴서 실제로 비어 있는 구간만 찾고, 그 구간에 잔디 띠(보이는 면 + 충돌체)를 깐다.
//   북문 아치 안쪽만은 문 안과 같은 돌 바닥으로 잇는다.
//   잔디는 매직아일랜드 땅과 같은 재질·같은 높이(3mm 아래)라서 이어진 잔디로 보인다. 다시 실행하면 지우고 새로 깐다.
// 메뉴: Tools > LotteWorld > 북문 앞 빈 띠 잔디로 메우기      (씬 저장은 직접)
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LotteWorld.EditorTools
{
    public static class LWGateThreshold
    {
        const string Name = "NorthGate_Threshold";
        const string MeshPath = "Assets/Maps/LotteWorld/NorthGate_Threshold.asset";
        const float ScanX0 = -186f, ScanX1 = 82f;          // 외벽 길이 방향으로 훑는 범위
        const float DoorX0 = -52.6f, DoorX1 = -47.0f, DoorZ0 = 125.6f, DoorZ1 = 127.8f;   // 북문 아치 안쪽 (돌 바닥으로 잇는 자리)
        const float Z0 = 126.2f, Z1 = 127.9f;              // 띠의 앞뒤 (빈 곳보다 조금 넓게, 넘치는 부분은 기존 바닥 밑으로 들어감)

        [MenuItem("Tools/LotteWorld/북문 앞 빈 띠 잔디로 메우기", false, 310)]
        public static void Fill()
        {
            Scene scene = SceneManager.GetSceneByName("Map3_LotteWorld");
            if (!scene.IsValid() || !scene.isLoaded) { Debug.LogWarning("[북문 잔디] Map3_LotteWorld 씬을 열어 두어야 함"); return; }
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == Name) Object.DestroyImmediate(root);
            Physics.SyncTransforms();

            // 잔디 재질과 높이: 매직아일랜드 땅(Lakeside)
            Material grass = null; float lawnY = 0.01f;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
                if (r.name == "Lakeside" && r.sharedMaterial != null) { grass = r.sharedMaterial; lawnY = r.bounds.max.y; break; }

            // 빈 구간 찾기: 띠 한가운데 두 줄에서 아래로 쏴서 둘 중 하나라도 안 맞으면 빈 곳
            var runs = new List<Vector2>();
            float start = float.NaN;
            for (float x = ScanX0; x <= ScanX1 + 0.01f; x += 0.5f)
            {
                bool gap = !Ground(x, 126.7f, lawnY) || !Ground(x, 127.15f, lawnY);
                if (gap && float.IsNaN(start)) start = x;
                if (!gap && !float.IsNaN(start)) { runs.Add(new Vector2(start - 0.6f, x + 0.1f)); start = float.NaN; }
            }
            if (!float.IsNaN(start)) runs.Add(new Vector2(start - 0.6f, ScanX1));
            if (runs.Count == 0) { Debug.Log("[북문 잔디] 빈 구간이 없음"); return; }

            float top = lawnY - 0.003f;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            var go = new GameObject(Name);
            SceneManager.MoveGameObjectToScene(go, scene);
            string log = "";
            foreach (Vector2 run in runs)
            {
                int i = verts.Count;
                verts.Add(new Vector3(run.x, top, Z0)); verts.Add(new Vector3(run.x, top, Z1)); verts.Add(new Vector3(run.y, top, Z1)); verts.Add(new Vector3(run.y, top, Z0));
                for (int k = 0; k < 4; k++) uvs.Add(new Vector2(verts[i + k].x, verts[i + k].z) * 0.25f);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3((run.x + run.y) * 0.5f, top - 0.25f, (Z0 + Z1) * 0.5f);
                box.size = new Vector3(run.y - run.x, 0.5f, Z1 - Z0);
                log += "  x " + run.x.ToString("F1") + ".." + run.y.ToString("F1");
            }
            var mesh = new Mesh { name = Name };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            AssetDatabase.DeleteAsset(MeshPath);
            AssetDatabase.CreateAsset(mesh, MeshPath);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = grass;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

            // 문 안(아치 두께만큼)은 잔디가 아니라 문 안쪽과 같은 돌 바닥으로 잇는다
            Material stone = null;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
                if (r.sharedMaterial != null && r.sharedMaterial.name == "Tile_LW_StoneGrey") { stone = r.sharedMaterial; break; }
            float floorY = lawnY;
            foreach (var hit in Physics.RaycastAll(new Vector3(-50f, lawnY + 2f, 125f), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.transform.root != go.transform && hit.point.y > floorY) floorY = hit.point.y;
            float sy = floorY + 0.004f;
            var sv = new List<Vector3> { new Vector3(DoorX0, sy, DoorZ0), new Vector3(DoorX0, sy, DoorZ1), new Vector3(DoorX1, sy, DoorZ1), new Vector3(DoorX1, sy, DoorZ0) };
            var su = new List<Vector2>();
            foreach (var v in sv) su.Add(new Vector2(v.x, v.z) * 0.5f);
            var smesh = new Mesh { name = Name + "_Stone" };
            smesh.SetVertices(sv); smesh.SetUVs(0, su); smesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            smesh.RecalculateNormals(); smesh.RecalculateTangents(); smesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(smesh, MeshPath);
            var door = new GameObject("DoorStone");
            door.transform.SetParent(go.transform, false);
            door.AddComponent<MeshFilter>().sharedMesh = smesh;
            door.AddComponent<MeshRenderer>().sharedMaterial = stone;
            var dbox = door.AddComponent<BoxCollider>();
            dbox.center = new Vector3((DoorX0 + DoorX1) * 0.5f, sy - 0.25f, (DoorZ0 + DoorZ1) * 0.5f);
            dbox.size = new Vector3(DoorX1 - DoorX0, 0.5f, DoorZ1 - DoorZ0);
            GameObjectUtility.SetStaticEditorFlags(door, StaticEditorFlags.BatchingStatic);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[북문 잔디] 빈 구간 " + runs.Count + "곳을 잔디로 메움 (높이 " + top.ToString("F3") + "):" + log + (grass == null ? "  (잔디 재질을 못 찾음)" : "") + " — 씬 저장(Ctrl+S) 필요", go);
        }

        // 그 자리에 잔디 높이 근처(위 0.3m ~ 아래 0.5m)의 바닥 충돌체가 있는가
        static bool Ground(float x, float z, float lawnY)
        {
            foreach (var hit in Physics.RaycastAll(new Vector3(x, lawnY + 0.3f, z), Vector3.down, 0.8f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.name != Name) return true;
            return false;
        }
    }
}
#endif
