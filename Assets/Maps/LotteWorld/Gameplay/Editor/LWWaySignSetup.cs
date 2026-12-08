// LWWaySignSetup.cs — "매직월드 가는 길" 표지판 (왼쪽 화살표 / 오른쪽 화살표 두 가지)
// 메뉴 Tools > LotteWorld > Gameplay > 4 매직월드 가는 길 표지판 만들기 (좌·우)
//   프리팹 둘을 만들고 (Gameplay/Prefabs/LW_WaySign_Left.prefab, LW_WaySign_Right.prefab. 다시 누르면 덮어씀)
//   지금 열린 씬의 Scene 뷰가 보는 자리에 하나씩 놓음 (왼쪽 화살표가 왼쪽). 놓인 건 골라서 옮기면 됨. Undo 됨, 씬 저장은 직접.
// 모양: 기둥 하나 + 판(1.8 x 0.7 m, 판 가운데 높이 2 m). 글자·화살표는 판 앞면(-Z)에 붙는 월드 캔버스라 어두운 데서도 보임.
// 문구를 바꾸려면 아래 Title 을 고치고 메뉴를 다시 누르거나, 놓인 표지판의 Face/Title 글자를 직접 고치면 됨.
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LotteWorld.Gameplay.EditorTools
{
    public static class LWWaySignSetup
    {
        const string Title = "매직월드 가는 길";
        const string Dir = "Assets/Maps/LotteWorld/Gameplay";
        const string PrefabDir = Dir + "/Prefabs";
        const string MatDir = Dir + "/Materials";

        static readonly Color Ink = new Color(0.95f, 0.91f, 0.82f);
        static readonly Color Amber = new Color(0.95f, 0.66f, 0.22f);

        [MenuItem("Tools/LotteWorld/Gameplay/4 매직월드 가는 길 표지판 만들기 (좌·우)", false, 5)]
        public static void Make()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[LW WaySign] 플레이 중에는 못 함"); return; }
            System.IO.Directory.CreateDirectory(PrefabDir); System.IO.Directory.CreateDirectory(MatDir);
            var left = SavePrefab(false); var right = SavePrefab(true);
            AssetDatabase.SaveAssets();

            // Scene 뷰가 보는 자리 바닥에 둘을 나란히, 앞면이 카메라를 보게
            var scene = SceneManager.GetActiveScene();
            var view = SceneView.lastActiveSceneView;
            Vector3 at = view ? view.pivot : Vector3.zero, side = view ? view.camera.transform.right : Vector3.right;
            Vector3 toCam = view ? view.camera.transform.position - at : Vector3.back;
            side.y = 0f; side = side.sqrMagnitude > 0.01f ? side.normalized : Vector3.right;
            toCam.y = 0f;
            var rot = toCam.sqrMagnitude > 0.01f ? Quaternion.LookRotation(-toCam.normalized, Vector3.up) : Quaternion.identity;   // 앞면(-Z)이 카메라 쪽
            Undo.IncrementCurrentGroup(); int grp = Undo.GetCurrentGroup();
            var a = Place(left, scene, Ground(at - side * 1.3f), rot);
            var b = Place(right, scene, Ground(at + side * 1.3f), rot);
            Undo.CollapseUndoOperations(grp);
            Selection.objects = new Object[] { a, b };
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[LW WaySign] 프리팹: " + PrefabDir + "/LW_WaySign_Left.prefab, LW_WaySign_Right.prefab\n씬 '" + scene.name + "' 에 하나씩 놓음 " + a.transform.position.ToString("0.0") + " / " + b.transform.position.ToString("0.0") + " (씬 저장은 직접)");
        }

        static GameObject Place(GameObject prefab, Scene scene, Vector3 pos, Quaternion rot)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            go.transform.SetPositionAndRotation(pos, rot);
            Undo.RegisterCreatedObjectUndo(go, "LW way sign");
            return go;
        }

        static Vector3 Ground(Vector3 p)
        {
            RaycastHit hit;
            return Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out hit, 30f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : p;
        }

        static GameObject SavePrefab(bool right)
        {
            var go = Build(right);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/" + go.name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject Build(bool right)
        {
            var wood = Mat("LW_BoardWood", new Color(0.20f, 0.13f, 0.08f), 0f, 0.3f);
            var go = new GameObject(right ? "LW_WaySign_Right" : "LW_WaySign_Left");
            Part(go.transform, "Post", new Vector3(0, 1.0f, 0.02f), new Vector3(0.12f, 2.0f, 0.12f), wood);
            Part(go.transform, "Panel", new Vector3(0, 2.0f, 0), new Vector3(1.9f, 0.8f, 0.08f), wood);
            var col = go.AddComponent<BoxCollider>(); col.center = new Vector3(0, 1.2f, 0); col.size = new Vector3(0.3f, 2.4f, 0.3f);   // 기둥만 막음 (판 밑으로는 지나감)

            // 판 앞면: 글자 + 화살표
            const float W = 900f, H = 350f;
            var face = new GameObject("Face", typeof(RectTransform));
            face.transform.SetParent(go.transform, false);
            face.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            face.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            var rt = (RectTransform)face.transform;
            rt.sizeDelta = new Vector2(W, H); rt.localScale = Vector3.one * (1.8f / W);
            rt.localPosition = new Vector3(0, 2.0f, -0.045f);
            Fill(rt, "Paper", 0, 0, W, H, 0, new Color(0.10f, 0.095f, 0.08f));

            var t = Box(rt, "Title", 0, 75f, W - 40f, 130f).gameObject.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");   // 한글은 OS 글꼴로 자동 대체됨 (GameHUD 와 같음)
            t.text = Title; t.fontSize = 96; t.fontStyle = FontStyle.Bold; t.color = Ink; t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;

            // 화살표: 몸통 + 끝에서 벌어지는 날개 둘
            float dir = right ? 1f : -1f, tip = 230f * dir, y = -85f;
            Fill(rt, "ArrowShaft", -8f * dir, y, 450f, 34f, 0, Amber);
            foreach (float ang in new[] { 40f, -40f })
            {
                var wing = Fill(rt, "ArrowWing", tip, y, 170f, 34f, ang * dir, Amber).rectTransform;
                wing.pivot = new Vector2(right ? 1f : 0f, 0.5f);   // 뾰족한 끝이 돌리는 중심
                wing.anchoredPosition = new Vector2(tip, y);
            }
            return go;
        }

        static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        static Image Fill(Transform parent, string name, float x, float y, float w, float h, float angle, Color color)
        {
            var rt = Box(parent, name, x, y, w, h);
            rt.localRotation = Quaternion.Euler(0, 0, angle);
            var img = rt.gameObject.AddComponent<Image>(); img.color = color; img.raycastTarget = false;
            return img;
        }

        static Material Mat(string name, Color baseColor, float metal, float smooth)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", baseColor); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Part(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale;
            g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }
}
#endif
