// LWEscapeBuildingSetup.cs — 지하 통로(A11 계단) 탈출구에 석조 입구 건물을 씌움 (A안)
// 메뉴 Tools > LotteWorld > Gameplay > 5 탈출구 입구 건물 놓기 (A11)
//   모델: Rides/A11Gate/EscapeGate_A11_Building.fbx (블렌더에서 A11 계단과 같은 좌표로 만듦 → A11 과 같은 자리·회전으로 놓으면 맞음)
//     Static        돌기둥·박공지붕·옆 창살·뒤벽·간판 + 계단 옆·끝 벽, 아래 복도 천장, 비상구 문 (바깥 하늘 가림)
//     Door_Shutter  정면 창살 셔터 (원점 = 윗변). 열릴 때 위로 말려 올라감 (LWEscapeGate.rollUp)
//   하는 일: FBX 임포트 설정(A11 과 같게) → 씬에 놓기 → 재질 연결 → 콜라이더(Static = Mesh Collider, 셔터 = 막는 상자)
//            → LW_Gameplay 의 탈출 셔터(LWEscapeGate)를 새 창살 셔터로 바꾸고 예전 판 셔터를 지움 → 벽등 2개 + 비상구 등 1개
//   다시 누르면 놓았던 건물만 지우고 새로 놓음. Undo 됨, 씬 저장은 직접 (Ctrl+S).
//   주의: "2 게임 놓기" 를 다시 누르면 예전 판 셔터가 다시 생기니 그 뒤에 이 메뉴를 한 번 더 누를 것.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LotteWorld.Gameplay.EditorTools
{
    public static class LWEscapeBuildingSetup
    {
        const string Fbx = "Assets/Maps/LotteWorld/Rides/A11Gate/EscapeGate_A11_Building.fbx";
        const string MatDir = "Assets/Maps/LotteWorld/Rides/A11Gate/Materials";
        const string Shared = "Assets/Maps/LotteWorld/Rides/BldShared/Materials/";
        const string StairPath = "LotteWorld_Baked/LotteWorld_A11";
        const string Name = "EscapeGate_A11_Building";
        // 블렌더 치수 (m): 정면 기둥 줄, 기둥 중심 x, 벽등 높이, 끝 벽
        const float FrontY = 0.95f, PierX = 2.98f, LampZ = 2.2f, EndY = -20.75f;

        [MenuItem("Tools/LotteWorld/Gameplay/5 탈출구 입구 건물 놓기 (A11)", false, 6)]
        public static void Place()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[LW EscapeBuilding] 플레이 중에는 못 함"); return; }
            var stair = GameObject.Find(StairPath);
            if (stair == null) { Debug.LogError("[LW EscapeBuilding] " + StairPath + " 가 없음 (Map3_LotteWorld 씬을 열 것)"); return; }

            // 임포트 설정을 A11 과 같게 (축 변환 굽기)
            var imp = AssetImporter.GetAtPath(Fbx) as ModelImporter;
            if (imp == null) { Debug.LogError("[LW EscapeBuilding] 모델이 없음: " + Fbx); return; }
            if (!imp.bakeAxisConversion || imp.importCameras || imp.importLights)
            { imp.bakeAxisConversion = true; imp.importCameras = false; imp.importLights = false; imp.SaveAndReimport(); }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);

            Undo.IncrementCurrentGroup(); int grp = Undo.GetCurrentGroup();
            var log = new List<string>();
            var parent = stair.transform.parent;
            foreach (var old in stair.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t && t.name == Name).ToArray())
                if (old) Undo.DestroyObjectImmediate(old.gameObject);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, stair.scene);
            Undo.RegisterCreatedObjectUndo(go, "LW escape building");
            go.name = Name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = stair.transform.localPosition; go.transform.localRotation = stair.transform.localRotation; go.transform.localScale = stair.transform.localScale;

            // 재질
            var mats = Materials();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    string key = mats.Keys.FirstOrDefault(k => ms[i] != null && ms[i].name.StartsWith(k));
                    if (key != null) ms[i] = mats[key]; else log.Add("재질 못 맞춤: " + (ms[i] ? ms[i].name : "(없음)"));
                }
                r.sharedMaterials = ms;
            }

            // 콜라이더
            var stat = Find(go.transform, "Static"); var door = Find(go.transform, "Door_Shutter");
            if (stat == null || door == null) { log.Add("Static / Door_Shutter 를 못 찾음"); }
            if (stat != null) { var mc = stat.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = stat.GetComponent<MeshFilter>().sharedMesh; }   // Convex 끔: 안으로 들어갈 수 있어야 함
            BoxCollider blocker = null;
            if (door != null)
            {
                var b = door.GetComponent<MeshFilter>().sharedMesh.bounds;
                var holder = new GameObject("Blocker").transform; holder.SetParent(go.transform, false);   // 셔터와 따로 둠 (셔터가 줄어들어도 막는 상자는 그대로, 열리면 꺼짐)
                holder.localPosition = door.localPosition; holder.localRotation = door.localRotation; holder.localScale = door.localScale;
                blocker = holder.gameObject.AddComponent<BoxCollider>();
                Vector3 size = b.size; int thin = size.x < size.y ? (size.x < size.z ? 0 : 2) : (size.y < size.z ? 1 : 2);
                size[thin] = 0.5f; blocker.center = b.center; blocker.size = size;
            }

            // 탈출 셔터 연결
            var gate = Object.FindAnyObjectByType<LWEscapeGate>(FindObjectsInactive.Include);
            if (gate != null && door != null)
            {
                Undo.RecordObject(gate, "LW escape gate");
                var oldShutter = gate.transform.Find("Shutter");
                if (oldShutter) Undo.DestroyObjectImmediate(oldShutter.gameObject);
                gate.shutter = door; gate.blocker = blocker; gate.rollUp = true; gate.openSeconds = 4f;
                EditorUtility.SetDirty(gate);
                log.Add("탈출 셔터(LWEscapeGate)를 새 창살 셔터로 바꿈" + (oldShutter ? ", 예전 판 셔터 지움" : ""));
            }
            else log.Add("LWEscapeGate 가 씬에 없음 → 셔터 연결 안 함 (먼저 2 게임 놓기)");

            // 등: 정면 방향은 셔터 자리로 잼 (블렌더 +Y 가 Unity 에서 어느 쪽인지 따지지 않게)
            if (door != null)
            {
                Vector3 front = door.position - go.transform.position; front.y = 0f;
                float unit = front.magnitude / FrontY; front.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, front), o = go.transform.position;
                foreach (float sx in new[] { -1f, 1f })
                    Lamp(go.transform, "LampLight", o + (front * (FrontY + 0.8f) + right * (sx * PierX) + Vector3.up * LampZ) * unit, new Color(1f, 0.62f, 0.32f), 5f, 3f);
                Lamp(go.transform, "ExitLight", o + (front * (EndY + 1.0f) + Vector3.up * -3.6f) * unit, new Color(0.25f, 1f, 0.5f), 7f, 2.5f);
            }

            Undo.CollapseUndoOperations(grp);
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(stair.scene);
            Debug.Log("[LW EscapeBuilding] 입구 건물 놓음 " + go.transform.position.ToString("0.0") + "\n  " + string.Join("\n  ", log) + "\n씬 저장은 직접 (Ctrl+S)");
        }

        static void Lamp(Transform parent, string name, Vector3 world, Color color, float range, float intensity)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, true); l.transform.position = world;
            l.type = LightType.Point; l.color = color; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        }

        static Transform Find(Transform root, string name) { return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name); }

        // FBX 재질 이름 → Unity 재질. 돌·지붕은 건물 공용 타일 재질을 그대로 씀 (맵의 다른 건물과 같은 질감)
        static Dictionary<string, Material> Materials()
        {
            System.IO.Directory.CreateDirectory(MatDir);
            var d = new Dictionary<string, Material>();
            d["Gate_CreamStone"] = Load("Tile_LW_CreamWhite") ?? New("Gate_CreamStone", new Color(0.72f, 0.66f, 0.54f), Color.black, 0f, 0.2f);
            d["Gate_StoneTrim"] = Load("Tile_LW_StoneGrey") ?? New("Gate_StoneTrim", new Color(0.52f, 0.48f, 0.41f), Color.black, 0f, 0.2f);
            d["Gate_RoofSlate"] = Load("Tile_LW_DarkTeal") ?? New("Gate_RoofSlate", new Color(0.10f, 0.17f, 0.16f), Color.black, 0.2f, 0.4f);
            d["Gate_Inner"] = Dark("Gate_Inner", Load("Tile_LW_StoneGrey"), new Color(0.38f, 0.36f, 0.33f));
            d["Gate_Iron"] = New("Gate_Iron", new Color(0.035f, 0.035f, 0.04f), Color.black, 0.9f, 0.5f);
            d["Gate_SignPlate"] = New("Gate_SignPlate", new Color(0.06f, 0.05f, 0.04f), Color.black, 0.3f, 0.5f);
            d["Gate_SignGold"] = New("Gate_SignGold", new Color(0.85f, 0.62f, 0.2f), new Color(0.9f, 0.55f, 0.1f), 0.8f, 0.6f);
            d["Gate_Warn"] = New("Gate_Warn", new Color(0.85f, 0.62f, 0.05f), Color.black, 0f, 0.4f);
            d["Gate_Lamp"] = New("Gate_Lamp", new Color(1f, 0.7f, 0.35f), new Color(3f, 1.6f, 0.6f), 0f, 0.6f);
            d["Gate_ExitDoor"] = New("Gate_ExitDoor", new Color(0.16f, 0.2f, 0.19f), Color.black, 0.6f, 0.4f);
            d["Gate_ExitSign"] = New("Gate_ExitSign", new Color(0.1f, 0.8f, 0.35f), new Color(0.3f, 2.4f, 1f), 0f, 0.6f);
            AssetDatabase.SaveAssets();
            return d;
        }

        static Material Load(string name) { return AssetDatabase.LoadAssetAtPath<Material>(Shared + name + ".mat"); }

        static Material New(string name, Color baseColor, Color emission, float metal, float smooth)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", baseColor); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            EditorUtility.SetDirty(m);
            return m;
        }

        // 공용 타일 재질을 복사해 어둡게 (지하 벽)
        static Material Dark(string name, Material src, Color tint)
        {
            if (src == null) return New(name, tint * 0.5f, Color.black, 0f, 0.15f);
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
#endif
