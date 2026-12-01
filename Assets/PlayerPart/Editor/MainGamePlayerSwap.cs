// MainGamePlayerSwap.cs — 메인 게임의 기존 플레이어(MarketPlayer)를 플레이어 파트(QA_TestScene 의 Player) 구성으로 바꾼다.
//
// 바꾸는 곳: Assets/Maps/LotteWorld/Gameplay/Prefabs/LW_Player.prefab, Assets/Scenes/MarketPrototype_v7.unity 의 플레이어.
// 방식: 기존 플레이어 오브젝트(루트·카메라)는 그대로 두고 (씬의 다른 오브젝트가 걸어 둔 참조가 안 끊기게)
//       QA 씬 Player 의 컴포넌트를 옮겨 붙이고, 자식(손전등·팔 앵커·몸 앵커)을 옮긴 뒤, 서로 가리키던 참조를 새 대상으로 바꿔 준다.
//       예전 손 모델·손전등 빛은 지운다. MarketPlayer 는 연결층으로 남는다.
// 루트 위치 기준이 바뀐다: 예전 = 몸 가운데, 플레이어 파트 = 발바닥. 씬 플레이어는 0.9m 내려 준다.
using System.Collections.Generic;
using System.Linq;
using OutOfService;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MainGamePlayerSwap
{
    const string QaScene = "Assets/QA_TestScene/QA_TestScene.unity";
    const string LwPrefab = "Assets/Maps/LotteWorld/Gameplay/Prefabs/LW_Player.prefab";
    const string MarketScene = "Assets/Scenes/MarketPrototype_v7.unity";

    [MenuItem("OutOfService/플레이어 파트로 교체 (LW_Player · 마트 씬)", priority = 40)]
    public static void Menu() { Debug.Log(Run()); }

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        EnsureLayer("FirstPerson"); EnsureLayer("Monster");

        // QA 씬 Player 를 임시 씬으로 복사해 둔다 (열린 씬은 건드리지 않음)
        var qa = EditorSceneManager.OpenScene(QaScene, OpenSceneMode.Additive);
        var src = qa.GetRootGameObjects().First(g => g.name == "Player");
        var temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var template = Object.Instantiate(src);
        SceneManager.MoveGameObjectToScene(template, temp);
        EditorSceneManager.CloseScene(qa, true);
        Tune(template);

        try
        {
            // 1) 롯데월드 플레이어 프리팹
            var root = PrefabUtility.LoadPrefabContents(LwPrefab);
            log.AppendLine(Swap(root, template, false));
            PrefabUtility.SaveAsPrefabAsset(root, LwPrefab);
            PrefabUtility.UnloadPrefabContents(root);

            // 2) 마트 씬 (씬 오브젝트)
            var ms = EditorSceneManager.OpenScene(MarketScene, OpenSceneMode.Additive);
            var mp = ms.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MarketPlayer>(true)).FirstOrDefault();
            if (mp) { log.AppendLine(Swap(mp.gameObject, template, true)); EditorSceneManager.SaveScene(ms); }
            else log.AppendLine("마트 씬에 MarketPlayer 없음");
            EditorSceneManager.CloseScene(ms, true);
        }
        finally
        {
            EditorSceneManager.CloseScene(temp, true);
        }
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    // 메인 게임용 값 (QA 씬은 테스트하기 쉽게 짧게 잡혀 있음)
    static void Tune(GameObject t)
    {
        var fl = t.GetComponentInChildren<Flashlight>(true);
        fl.secondsPerBattery = 180f;   // 예전 플레이어와 같음 (완충 3분)
        fl.startCharge = 1f;
        var hud = t.GetComponent<OutOfService.QA.DebugHUD>();
        if (hud) hud.show = false;
        // QA 프로젝트의 레이어 번호(8 = Monster)가 여기선 Player 라서 이름으로 다시 잡는다
        var radio = t.GetComponent<Radio>();
        if (radio) radio.monsterMask = LayerMask.GetMask("Monster");
    }

    static string Swap(GameObject target, GameObject template, bool lowerToFeet)
    {
        var map = new Dictionary<Object, Object>();
        var clone = Object.Instantiate(template);
        SceneManager.MoveGameObjectToScene(clone, target.scene);
        clone.transform.SetParent(target.transform.parent, false);

        var oldCam = target.GetComponentInChildren<Camera>(true);
        var pivot = clone.transform.Find("CameraPivot");
        var touched = new List<GameObject> { target };

        // 예전 손 모델·손전등 빛 지우기 (카메라 자식 전부, 카메라 외 루트 자식)
        foreach (Transform c in oldCam.transform.Cast<Transform>().ToList()) Object.DestroyImmediate(c.gameObject);
        foreach (Transform c in target.transform.Cast<Transform>().ToList()) if (c != oldCam.transform) Object.DestroyImmediate(c.gameObject);

        Transplant(clone, target, map);
        Transplant(pivot.gameObject, oldCam.gameObject, map);
        touched.Add(oldCam.gameObject);

        // 자식 옮기기
        foreach (Transform c in pivot.Cast<Transform>().ToList()) c.SetParent(oldCam.transform, false);
        foreach (Transform c in clone.transform.Cast<Transform>().ToList()) if (c != pivot) c.SetParent(target.transform, false);
        oldCam.transform.SetParent(target.transform, false);
        oldCam.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        oldCam.transform.localRotation = Quaternion.identity;

        // 옮긴 것들이 복제본을 가리키던 참조를 새 대상으로
        foreach (var go in target.GetComponentsInChildren<Transform>(true).Select(t => t.gameObject))
            foreach (var comp in go.GetComponents<Component>())
                Remap(comp, map);

        // 연결층
        var bridge = target.GetComponent<MarketPlayer>();
        bridge.viewCamera = oldCam;
        bridge.flashlight = target.GetComponentInChildren<Flashlight>(true).spotLight;
        bridge.bareHandsModel = bridge.flashlightModel = bridge.calculatorModel = null;
        // 다른 컴포넌트보다 늦게 붙은 연결층이 PlayerPart 컴포넌트 뒤에 오게 (인스펙터 정리용)
        while (ComponentUtility.MoveComponentDown(bridge)) { }
        var judge = target.GetComponent("LWDeathJudge") as Component;
        if (judge) while (ComponentUtility.MoveComponentDown(judge)) { }

        if (lowerToFeet) target.transform.position -= Vector3.up * 0.9f;
        Object.DestroyImmediate(clone);
        EditorUtility.SetDirty(target);
        return $"{target.name}: 교체 완료 (컴포넌트 {map.Count}개 연결)";
    }

    // from 의 컴포넌트를 to 에 붙인다. to 에 같은 종류가 이미 있으면(CharacterController·Camera·AudioListener 등) 그대로 둔다.
    static void Transplant(GameObject from, GameObject to, Dictionary<Object, Object> map)
    {
        map[from] = to; map[from.transform] = to.transform;
        var used = new HashSet<Component>();
        foreach (var c in from.GetComponents<Component>())
        {
            if (c is Transform) continue;
            var existing = to.GetComponents(c.GetType()).FirstOrDefault(e => !used.Contains(e));
            if (existing && (c is CharacterController || c is Camera || c is AudioListener || c.GetType().Name == "UniversalAdditionalCameraData"))
            {
                if (c is CharacterController) { ComponentUtility.CopyComponent(c); ComponentUtility.PasteComponentValues(existing); }
                used.Add(existing); map[c] = existing; continue;
            }
            ComponentUtility.CopyComponent(c);
            ComponentUtility.PasteComponentAsNew(to);
            var added = to.GetComponents(c.GetType()).Last();
            used.Add(added); map[c] = added;
        }
    }

    static void Remap(Component comp, Dictionary<Object, Object> map)
    {
        if (!comp) return;
        var so = new SerializedObject(comp);
        var it = so.GetIterator();
        bool changed = false;
        while (it.Next(true))
        {
            if (it.propertyType != SerializedPropertyType.ObjectReference || !it.objectReferenceValue) continue;
            if (map.TryGetValue(it.objectReferenceValue, out var to)) { it.objectReferenceValue = to; changed = true; }
        }
        if (changed) so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureLayer(string name)
    {
        if (LayerMask.NameToLayer(name) >= 0) return;
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            var l = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(l.stringValue)) continue;
            l.stringValue = name;
            tm.ApplyModifiedPropertiesWithoutUndo();
            return;
        }
        Debug.LogError("빈 레이어 칸이 없음: " + name);
    }
}
