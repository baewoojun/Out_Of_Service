// MapBatteryScatter.cs — 맵 곳곳의 바닥에 건전지를 더 놓는다 (마트, 롯데월드 어드벤처, 매직아일랜드).
//
// 씬 파일은 건드리지 않고, 씬이 열릴 때 빈 바닥을 찾아 놓는다. 자리는 씬마다 항상 같다 (난수 씨앗 고정).
//   - 기준점: 씬에 이미 있는 상호작용 물건(퓨즈·건전지·출구…)과 숨는 곳. 그 주변 scatterRadius 안에서 고른다.
//   - 조건: 아래로 쏜 광선이 평평한 바닥에 닿고, 그 자리에 사람이 설 만큼 빈 공간이 있고, 다른 건전지와 minSpacing 이상 떨어져 있다.
//   - 마트처럼 씬에 건전지가 이미 있으면 그것을 복제하고, 없으면(롯데월드) 건전지 묶음 모양을 직접 만든다.
// 개수를 바꾸려면 Extra 표의 숫자만 고치면 된다. 0 이면 그 맵에는 놓지 않는다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OutOfService
{
    public static class MapBatteryScatter
    {
        // 씬 이름 → 더 놓을 개수
        static readonly Dictionary<string, int> Extra = new Dictionary<string, int>
        {
            { "MarketPrototype_v7", 14 },
            { "Map3_LotteWorld", 12 },
            { "Map3_MagicIsland", 10 },
        };

        const float ScatterRadius = 14f, MinSpacing = 9f, AnchorClearance = 2.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!Extra.TryGetValue(scene.name, out int want) || want <= 0) return;
            bool market = scene.name == GameFlow.FirstLevelScene;

            var anchors = new List<Vector3>();
            var taken = new List<Vector3>();
            GameObject template = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (var item in root.GetComponentsInChildren<MarketInteractable>(false))
                {
                    anchors.Add(item.transform.position);
                    if (item.kind != MarketInteractable.Kind.Battery) continue;
                    taken.Add(item.transform.position);
                    if (template == null) template = item.gameObject;
                }
                foreach (var spot in root.GetComponentsInChildren<HideSpot>(false)) anchors.Add(spot.transform.position);
            }
            if (anchors.Count == 0) return;

            Physics.SyncTransforms();
            var parent = new GameObject("Extra batteries (자동 배치)");
            SceneManager.MoveGameObjectToScene(parent, scene);
            var rng = new System.Random(scene.name.Length * 7919 + 17);
            int placed = 0;
            for (int attempt = 0; attempt < want * 400 && placed < want; attempt++)
            {
                Vector3 a = anchors[rng.Next(anchors.Count)];
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float radius = Mathf.Lerp(AnchorClearance, ScatterRadius, Mathf.Sqrt((float)rng.NextDouble()));
                var origin = new Vector3(a.x + Mathf.Cos(angle) * radius, a.y + 1.6f, a.z + Mathf.Sin(angle) * radius);

                // 바닥: 기준점보다 조금 위에서 아래로. 선반 위·경사면·기준점과 다른 층은 뺀다.
                if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 4.2f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.97f || hit.point.y > a.y + 0.4f) continue;
                if (hit.collider.GetComponentInParent<CharacterController>() != null || hit.collider.attachedRigidbody != null) continue;
                Vector3 p = hit.point;
                if (market)
                {
                    int floor = MarketDirectory.Floor(a.y);
                    float floorY = (floor - 1) * 5f;
                    if (Mathf.Abs(p.y - floorY) > 0.22f) continue;
                }

                // 사람이 설 수 있는 빈자리 (선반 속·벽 속·좁은 틈은 뺀다)
                if (Physics.CheckCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.5f, 0.32f, ~0, QueryTriggerInteraction.Ignore)) continue;
                // 지붕 위·맵 바깥 같은 데가 아니라 기준점에서 걸어갈 수 있는 쪽: 기준점 높이에서 그 자리 위까지 막힌 것이 없어야 한다
                Vector3 eye = new Vector3(a.x, Mathf.Max(a.y, p.y) + 1.3f, a.z), over = p + Vector3.up * 1.3f;
                if (Physics.Linecast(eye, over, ~0, QueryTriggerInteraction.Ignore)) continue;

                bool crowded = false;
                foreach (Vector3 t in taken)
                {
                    if (market && MarketDirectory.Floor(t.y) != MarketDirectory.Floor(p.y)) continue;
                    if ((t - p).sqrMagnitude < MinSpacing * MinSpacing) { crowded = true; break; }
                }
                if (crowded) continue;

                Quaternion rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                GameObject battery = template != null ? Clone(template, p, rot, parent.transform) : Build(p, rot, parent.transform);
                battery.name = "battery pickup - E (자동 배치 " + (placed + 1) + ")";
                taken.Add(p);
                placed++;
            }
            Debug.Log("[MapBatteryScatter] " + scene.name + ": 건전지 " + placed + "/" + want + "개 추가 배치");
        }

        // 씬에 있던 건전지를 그대로 복제 (바닥에 닿도록 높이만 맞춘다)
        static GameObject Clone(GameObject template, Vector3 floor, Quaternion rot, Transform parent)
        {
            GameObject go = Object.Instantiate(template, floor, rot, parent);
            go.SetActive(true);
            var item = go.GetComponent<MarketInteractable>();
            if (item != null) item.SetCheckpointId("");
            float lowest = float.MaxValue;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) lowest = Mathf.Min(lowest, r.bounds.min.y);
            if (lowest < float.MaxValue) go.transform.position += Vector3.up * (floor.y + 0.01f - lowest);
            return go;
        }

        // 건전지 두 개 묶음: 어두운 바닥에서도 눈에 띄게 살짝 빛난다
        static GameObject Build(Vector3 floor, Quaternion rot, Transform parent)
        {
            var go = new GameObject("battery");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(floor, rot);
            Material body = Mat(new Color(0.85f, 0.62f, 0.12f), new Color(0.55f, 0.36f, 0.05f));
            Material cap = Mat(new Color(0.75f, 0.75f, 0.78f), new Color(0.12f, 0.12f, 0.13f));
            for (int i = 0; i < 2; i++)
            {
                float x = (i - 0.5f) * 0.075f;
                Part(go.transform, new Vector3(x, 0.036f, 0f), new Vector3(0.07f, 0.085f, 0.07f), body);
                Part(go.transform, new Vector3(x, 0.036f, 0.095f), new Vector3(0.03f, 0.012f, 0.03f), cap);
            }
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.09f, 0f);
            box.size = new Vector3(0.34f, 0.2f, 0.34f);      // 조준하기 쉽게 실제보다 넉넉히
            go.AddComponent<MarketInteractable>().kind = MarketInteractable.Kind.Battery;
            return go;
        }

        // 옆으로 눕힌 원통 (길이 방향 = z)
        static void Part(Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(c.GetComponent<Collider>());
            c.transform.SetParent(parent, false);
            c.transform.localPosition = pos;
            c.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            c.transform.localScale = scale;
            c.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static Material Mat(Color color, Color glow)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.6f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", glow);
            return m;
        }
    }
}
