// HideSpotSetup.cs — 맵에 이미 있는 소품에 숨는 장소(HideSpot)를 놓는다.
//   마트: 2층 탈의실 9칸 (커튼 뒤에 서서 숨기)
//   롯데월드: 북문 매표소 2곳 (서쪽 = 선반 뒤, 동쪽 = 카운터 뒤에 웅크리기)
// 메뉴: OutOfService > 숨는 장소 배치 (탈의실 · 매표소). 여러 번 눌러도 된다 (지우고 다시 만든다).
//
// 맵 오브젝트는 건드리지 않고, 씬 루트 "HideSpots (자동 배치)" 아래에 따로 만든다.
//   - 입구에 얇은 트리거 상자를 세워 둔다: 플레이어가 입구를 보고 E 를 누르면 숨는 지점으로 옮겨진다 (트리거라 길을 막지 않음).
//   - 웅크려 숨는 곳은 숨는 지점을 바닥보다 낮게 둔다 (숨는 동안은 충돌이 꺼져 있고, 눈높이가 그만큼 내려간다).
using System.Collections.Generic;
using OutOfService;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class HideSpotSetup
{
    const string RootName = "HideSpots (자동 배치)";
    const string MarketScene = "Assets/Scenes/MarketPrototype_v7.unity";
    const string LotteScene = "Assets/Maps/LotteWorld/Map3_LotteWorld.unity";
    const float CrouchDrop = 0.75f;   // 웅크릴 때 눈높이를 낮추는 만큼 (m)

    [MenuItem("OutOfService/숨는 장소 배치 (탈의실 · 매표소)", priority = 41)]
    public static void Menu() { Debug.Log(Run()); }

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        Each(MarketScene, s => log.AppendLine(Market(s)));
        Each(LotteScene, s => log.AppendLine(Lotte(s)));
        return log.ToString();
    }

    // 씬이 열려 있으면 그대로 쓰고, 아니면 잠깐 열어서 작업한 뒤 닫는다. 작업 뒤 저장.
    static void Each(string path, System.Action<Scene> work)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        work(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (opened) EditorSceneManager.CloseScene(scene, true);
    }

    static Transform FreshRoot(Scene scene)
    {
        foreach (var go in scene.GetRootGameObjects()) if (go.name == RootName) Object.DestroyImmediate(go);
        var root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);
        return root.transform;
    }

    // ------------------------------------------------------------------ 마트: 탈의실
    static string Market(Scene scene)
    {
        var root = FreshRoot(scene);
        int n = 0;
        foreach (var top in scene.GetRootGameObjects())
            foreach (var t in top.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("2F fitting booth")) continue;
                Bounds b = new Bounds(); bool any = false; Vector3 rail = Vector3.zero, curtain = Vector3.zero; bool hasRail = false;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.StartsWith("thin framed") || r.name.StartsWith("Sign")) continue;   // 칸 위 안내판은 크기에서 뺌
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                    if (r.name == "fitting curtain rail") { rail = r.bounds.center; hasRail = true; }
                    if (r.name == "gathered fitting curtain") curtain = r.bounds.center;
                }
                if (!any || !hasRail) continue;
                Vector3 floor = new Vector3(b.center.x, b.min.y, b.center.z);
                Vector3 outDir = rail - b.center; outDir.y = 0f; outDir.Normalize();            // 칸 안 → 입구 쪽
                Vector3 side = Vector3.Cross(Vector3.up, outDir);                               // 입구를 바라볼 때 오른쪽
                float curtainSide = Mathf.Sign(Vector3.Dot(curtain - b.center, side));          // 커튼이 모여 있는 쪽
                float depth = Mathf.Abs(Vector3.Dot(rail - b.center, outDir));
                // 커튼 바로 뒤에 서서, 커튼이 없는 틈 쪽을 비스듬히 본다
                Vector3 hide = floor + outDir * (depth - 0.65f) + side * curtainSide * 0.5f;
                Vector3 look = (outDir - side * curtainSide * 0.7f).normalized;
                Vector3 exit = floor + outDir * (depth + 0.9f) - side * curtainSide * 0.5f;
                Make(root, "Hide_" + t.name, "탈의실 커튼 뒤", hide, look, exit, outDir,
                    floor + outDir * depth + Vector3.up * 1.1f, outDir, new Vector3(2.3f, 2.2f, 0.5f), false);
                n++;
            }
        return "마트: 탈의실 " + n + "칸에 숨는 장소 배치";
    }

    // ------------------------------------------------------------------ 롯데월드: 북문 매표소
    static string Lotte(Scene scene)
    {
        var root = FreshRoot(scene);
        int n = 0;
        // 매표소는 남쪽(-z)으로 트인 좁은 방. 치수는 방 안 소품 묶음(Int_NG_Ticket_*)의 가운데 기준.
        // 서쪽: 선반(높이 2.2m)과 서쪽 벽 사이 틈에 서서 숨는다. 동쪽: 카운터(높이 1.0m) 북쪽 끝 뒤에 웅크린다.
        n += Ticket(root, scene, "Int_NG_Ticket_W", "매표소 선반 뒤", new Vector3(-1.08f, 0f, -0.6f), Vector3.right, false, -2.7f);
        n += Ticket(root, scene, "Int_NG_Ticket_E", "매표소 카운터 뒤", new Vector3(-1.0f, 0f, 0.8f), Vector3.back, true, -2.2f);
        return "롯데월드: 매표소 " + n + "곳에 숨는 장소 배치";
    }

    static int Ticket(Transform root, Scene scene, string groupName, string spotName, Vector3 hideLocal, Vector3 look, bool crouch, float entranceZ)
    {
        GameObject group = null;
        foreach (var top in scene.GetRootGameObjects())
        {
            foreach (var t in top.GetComponentsInChildren<Transform>(true)) if (t.name == groupName) { group = t.gameObject; break; }
            if (group) break;
        }
        if (!group) return 0;
        Bounds b = new Bounds(); bool any = false;
        foreach (var r in group.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
        if (!any) return 0;
        Vector3 floor = new Vector3(b.center.x, b.min.y, b.center.z);
        Vector3 hide = floor + hideLocal + (crouch ? Vector3.down * CrouchDrop : Vector3.zero);
        Vector3 exit = floor + new Vector3(0.2f, 0f, entranceZ - 0.8f);
        Make(root, "Hide_" + groupName, spotName, hide, look, exit, Vector3.back,
            floor + new Vector3(0f, 1.2f, entranceZ), Vector3.back, new Vector3(2.6f, 2.4f, 0.4f), false);
        return 1;
    }

    // ------------------------------------------------------------------ 공통
    static void Make(Transform root, string name, string spotName, Vector3 hidePos, Vector3 hideLook, Vector3 exitPos, Vector3 exitLook,
        Vector3 boxCenter, Vector3 boxForward, Vector3 boxSize, bool lockLook)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.SetPositionAndRotation(boxCenter, Quaternion.LookRotation(boxForward, Vector3.up));
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true; box.size = boxSize;
        var spot = go.AddComponent<HideSpot>();
        spot.spotName = spotName; spot.lockLook = lockLook;
        spot.hidePoint = Point(go.transform, "HidePoint", hidePos, hideLook);
        spot.exitPoint = Point(go.transform, "ExitPoint", exitPos, exitLook);
    }

    static Transform Point(Transform parent, string name, Vector3 pos, Vector3 look)
    {
        var p = new GameObject(name).transform;
        p.SetParent(parent, false);
        look.y = 0f;
        p.SetPositionAndRotation(pos, Quaternion.LookRotation(look.sqrMagnitude > 0.001f ? look.normalized : Vector3.forward, Vector3.up));
        return p;
    }
}
