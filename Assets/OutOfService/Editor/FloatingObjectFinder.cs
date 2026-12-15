// FloatingObjectFinder.cs - 아무 데도 닿지 않고 공중에 떠 있는 물체 찾기 (에디터)
// 메뉴: Tools > Out Of Service > 떠 있는 물체 찾기 (열린 씬)
//
// 하는 일
//   1) 열린 씬의 보이는 물체(MeshRenderer)를 모두 모아, 경계 상자가 서로 닿는(3 cm 이내) 것끼리 한 무리로 묶는다.
//   2) 가장 큰 무리 = 맵 본체. 거기에 이어지지 않은 작은 무리가 후보.
//   3) 후보 주변 5 cm 안에 다른 충돌체(바닥·벽·선반)가 있으면 받쳐진 것으로 보고 뺀다.
//   4) 남은 것을 셋으로 나눈다: 문제 가능성 높음(사람 높이에 떠 있음·작은 물체·맵 밖) / 천장 쪽 / 일부러 띄운 것(등·간판·빛나는 것).
//      "문제 가능성 높음" 만 Hierarchy 에서 선택해 주고, 전체 목록을 Logs/FloatingObjects_(씬이름).txt 에 적는다. 아무것도 지우지 않는다.
//      (이름 경로, 위치, 아래 바닥까지 거리. 거리가 큰 것부터).
// 걸러지는 것: 움직이는 것(Animator·Rigidbody·CharacterController·NavMeshAgent 가 자기나 부모에 달린 물체), 꺼진 물체, 2 cm 보다 작은 것.
// 한계: 경계 상자로 재므로 비스듬한 물체는 닿은 것으로 잘못 볼 수 있다 (떠 있는데 못 찾는 경우는 있어도, 멀쩡한 것을 잡는 일은 적다).
//       천장에 줄 없이 매달린 등·간판처럼 일부러 띄운 것도 잡힌다 → 목록을 보고 판단.
// 마트 씬이 열려 있고 결과 파일이 아직 없으면 한 번 자동으로 돈다. 씬은 바꾸지 않는다.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OutOfService.EditorTools
{
    [InitializeOnLoad]
    public static class FloatingObjectFinder
    {
        const float Touch = 0.03f, Support = 0.05f, Cell = 1.5f, MinSize = 0.02f;
        const int MaxCells = 96;
        // 분류 기준: 천장에서 이 거리 안이면 천장 쪽, 바닥에서 이보다 높고 SmallSize 보다 크면 머리 위 시설물로 본다
        const float CeilingNear = 0.6f, HeadHeight = 2.3f, SmallSize = 0.5f;

        static FloatingObjectFinder() { EditorApplication.delayCall += AutoOnce; }

        static void AutoOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (!scene.name.StartsWith("Market") || File.Exists(ReportPath(scene.name))) return;
            Run();
        }

        static string ReportPath(string scene) => "Logs/FloatingObjects_" + scene + ".txt";

        [MenuItem("Tools/Out Of Service/떠 있는 물체 찾기 (열린 씬)")]
        public static void Run()
        {
            var list = new List<Renderer>(); var boxes = new List<Bounds>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!r.enabled || Moving(r.transform)) continue;
                var b = r.bounds;
                if (Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) < MinSize) continue;
                b.Expand(Touch); list.Add(r); boxes.Add(b);
            }
            int n = list.Count;
            var parent = new int[n]; for (int i = 0; i < n; i++) parent[i] = i;

            // 닿는 것끼리 묶기: 작은 것은 격자에, 여러 칸에 걸치는 큰 것(바닥·벽)은 따로 모아 전부와 비교
            var grid = new Dictionary<long, List<int>>(); var big = new List<int>();
            for (int i = 0; i < n; i++)
            {
                Vector3Int a = CellOf(boxes[i].min), z = CellOf(boxes[i].max);
                long cells = (long)(z.x - a.x + 1) * (z.y - a.y + 1) * (z.z - a.z + 1);
                if (cells > MaxCells) { big.Add(i); continue; }
                for (int x = a.x; x <= z.x; x++) for (int y = a.y; y <= z.y; y++) for (int c = a.z; c <= z.z; c++)
                {
                    long key = ((long)(x + 100000) << 42) | ((long)(y + 100000) << 21) | (long)(c + 100000);
                    if (!grid.TryGetValue(key, out var cell)) grid[key] = cell = new List<int>();
                    foreach (int j in cell) if (boxes[i].Intersects(boxes[j])) Union(parent, i, j);
                    cell.Add(i);
                }
            }
            foreach (int b in big)
                for (int i = 0; i < n; i++) if (i != b && boxes[b].Intersects(boxes[i])) Union(parent, b, i);

            var groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < n; i++)
            {
                int root = Find(parent, i);
                if (!groups.TryGetValue(root, out var g)) groups[root] = g = new List<int>();
                g.Add(i);
            }
            int main = -1, mainCount = 0;
            foreach (var g in groups) if (g.Value.Count > mainCount) { main = g.Key; mainCount = g.Value.Count; }

            Physics.SyncTransforms();
            droppable.Clear();
            var found = new List<(int kind, float gap, string line, GameObject go)>();
            var hits = new Collider[32];
            foreach (var g in groups)
            {
                if (g.Key == main) continue;
                var members = new HashSet<Transform>();
                Bounds all = boxes[g.Value[0]];
                foreach (int i in g.Value) { members.Add(list[i].transform); all.Encapsulate(boxes[i]); }
                // 주변에 남의 충돌체가 있으면 받쳐진 것
                bool supported = false;
                int count = Physics.OverlapBoxNonAlloc(all.center, all.extents + Vector3.one * Support, hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                for (int h = 0; h < count && !supported; h++)
                {
                    bool own = false;
                    for (Transform t = hits[h].transform; t != null && !own; t = t.parent) own = members.Contains(t);
                    if (!own) supported = true;
                }
                if (supported || count >= hits.Length) continue;
                Vector3 bottom = new Vector3(all.center.x, all.min.y, all.center.z), top = new Vector3(all.center.x, all.max.y, all.center.z);
                float gap = Physics.Raycast(bottom + Vector3.up * 0.01f, Vector3.down, out var hit, 200f, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : -1f;
                float up = Physics.Raycast(top - Vector3.up * 0.01f, Vector3.up, out var hitUp, 200f, ~0, QueryTriggerInteraction.Ignore) ? hitUp.distance : -1f;
                float size = Mathf.Max(all.size.x, Mathf.Max(all.size.y, all.size.z)) - Touch;
                // 옆으로 1 m 안에 아무것도 없으면 "허공에 혼자" (복도 한가운데 등)
                int near = Physics.OverlapBoxNonAlloc(all.center, all.extents + new Vector3(1f, 0f, 1f), hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                bool alone = near < hits.Length;
                for (int h = 0; h < near && alone; h++)
                {
                    bool own = false;
                    for (Transform t = hits[h].transform; t != null && !own; t = t.parent) own = members.Contains(t);
                    if (!own) alone = false;   // 남의 충돌체가 옆에 있음
                }
                var first = list[g.Value[0]];
                bool meant = false;   // 일부러 띄운 것으로 보이는가: 등·간판·현수막 이름, 빛나는 것, 조명이 달린 것
                foreach (int i in g.Value) if (Intended(list[i])) { meant = true; break; }

                // 분류: 0 = 문제 가능성 높음, 1 = 천장 쪽 (일부러일 가능성), 2 = 일부러 띄운 것으로 보임
                int kind;
                if (meant) kind = 2;
                else if (gap < 0f) kind = 0;                                   // 아래에 바닥이 없음 = 맵 밖
                else if (up >= 0f && up < CeilingNear) kind = 1;               // 천장 바로 아래
                else if (gap > HeadHeight && size > SmallSize) kind = 1;       // 머리 위 높이의 큰 물체
                else kind = 0;                                                 // 사람 눈높이 아래에 떠 있거나, 작은 물체가 허공에
                string why = gap < 0f ? "아래에 바닥 없음" : gap < 0.3f ? "살짝 뜸 " + (gap * 100f).ToString("0") + " cm" : "공중 " + gap.ToString("0.00") + " m";
                if (kind == 0 && alone) why += " · 주변 1 m 안에 아무것도 없음";
                if (kind == 0 && size <= SmallSize) why += " · 작은 물체";
                if (kind == 0 && gap > 0f) droppable.Add((new List<Transform>(members), gap));
                found.Add((kind, gap, why + "\t크기 " + size.ToString("0.00") + " m\t물체 " + g.Value.Count + "개\t위치 " + all.center.ToString("0.0") + "\t" + PathOf(first.transform), first.gameObject));
            }
            found.Sort((a, b) => a.kind != b.kind ? a.kind.CompareTo(b.kind) : b.gap.CompareTo(a.gap));

            string scene = SceneManager.GetActiveScene().name;
            var sb = new StringBuilder();
            int[] counts = new int[3]; foreach (var f in found) counts[f.kind]++;
            sb.AppendLine("씬 " + scene + " · 보이는 물체 " + n + "개 · 맵 본체 " + mainCount + "개 · 어디에도 안 닿은 무리 " + found.Count + "개");
            string[] titles = { "■ 문제 가능성 높음 (사람 높이에 떠 있음 · 작은 물체 · 맵 밖)", "■ 천장 쪽에 있음 (일부러 띄웠을 가능성. 확인만)", "■ 일부러 띄운 것으로 보임 (등 · 간판 · 빛나는 것. 건드리지 않음)" };
            var select = new List<Object>(); int last = -1;
            foreach (var f in found)
            {
                if (f.kind != last) { last = f.kind; sb.AppendLine().AppendLine(titles[f.kind] + " — " + counts[f.kind] + "개"); }
                sb.AppendLine(f.line);
                if (f.kind == 0) select.Add(f.go);
            }
            Directory.CreateDirectory("Logs");
            File.WriteAllText(ReportPath(scene), sb.ToString());
            Selection.objects = select.ToArray();
            Debug.Log("[떠 있는 물체] 문제 가능성 높음 " + counts[0] + "개 (선택해 둠), 천장 쪽 " + counts[1] + "개, 일부러 띄운 것 " + counts[2] + "개. 목록: " + ReportPath(scene));
        }

        // Run() 이 찾은 "문제 가능성 높음" 무리와 아래 바닥까지 거리
        static readonly List<(List<Transform> members, float gap)> droppable = new List<(List<Transform>, float)>();

        /// <summary>"문제 가능성 높음" 으로 나온 무리를 바로 아래 물체에 닿을 때까지 내린다. 천장 쪽·일부러 띄운 것은 건드리지 않는다. Ctrl+Z 로 되돌림.</summary>
        [MenuItem("Tools/Out Of Service/떠 있는 물체 내려 앉히기 (문제 가능성 높은 것만)")]
        public static void DropToRest()
        {
            Run();
            int moved = 0;
            Undo.SetCurrentGroupName("떠 있는 물체 내려 앉히기");
            foreach (var d in droppable)
            {
                var set = new HashSet<Transform>(d.members);
                foreach (var t in d.members)
                {
                    bool childOfMember = false;   // 부모도 같이 내려가면 자식은 따로 내리지 않는다
                    for (Transform p = t.parent; p != null && !childOfMember; p = p.parent) childOfMember = set.Contains(p);
                    if (childOfMember) continue;
                    Undo.RecordObject(t, "떠 있는 물체 내려 앉히기");
                    t.position += Vector3.down * (d.gap - 0.005f);
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(t.gameObject.scene);
                }
                moved++;
            }
            Debug.Log("[떠 있는 물체] " + moved + "무리를 아래로 내려 앉혔습니다. 씬에서 확인하고 저장하세요 (Ctrl+Z 로 되돌리기).");
        }

        /// <summary>"문제 가능성 높음" 으로 나온 무리를 지운다. 천장 쪽·일부러 띄운 것은 건드리지 않는다. Ctrl+Z 로 되돌림.</summary>
        [MenuItem("Tools/Out Of Service/떠 있는 물체 지우기 (문제 가능성 높은 것만)")]
        public static void DeleteFloating()
        {
            Run();
            if (droppable.Count == 0) { Debug.Log("[떠 있는 물체] 지울 것이 없습니다."); return; }
            if (!EditorUtility.DisplayDialog("떠 있는 물체 지우기", "문제 가능성 높음으로 나온 " + droppable.Count + "무리를 씬에서 지웁니다.\n천장 쪽 시설물과 등·간판은 지우지 않습니다.\n(Ctrl+Z 로 되돌릴 수 있음)", "지우기", "취소")) return;
            int groups = 0, objects = 0;
            Undo.SetCurrentGroupName("떠 있는 물체 지우기");
            foreach (var d in droppable)
            {
                var set = new HashSet<Transform>(d.members);
                // 무리 전체가 한 부모 아래에 있고 그 부모에 다른 물체가 없으면 부모째 지운다 (빈 오브젝트를 남기지 않게)
                Transform parent = d.members[0] != null ? d.members[0].parent : null;
                bool whole = parent != null;
                if (whole)
                    foreach (var r in parent.GetComponentsInChildren<Renderer>(true))
                        if (!set.Contains(r.transform)) { whole = false; break; }
                if (whole)
                    foreach (var t in d.members) if (t != null && !t.IsChildOf(parent)) { whole = false; break; }
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(d.members[0].gameObject.scene);
                if (whole) { objects += d.members.Count; Undo.DestroyObjectImmediate(parent.gameObject); }
                else foreach (var t in d.members) if (t != null) { objects++; Undo.DestroyObjectImmediate(t.gameObject); }
                groups++;
            }
            droppable.Clear();
            Selection.objects = new Object[0];
            Debug.Log("[떠 있는 물체] " + groups + "무리(물체 " + objects + "개)를 지웠습니다. 씬을 저장하세요 (Ctrl+Z 로 되돌리기).");
        }

        static readonly string[] IntendedNames = { "sign", "lamp", "light", "banner", "hang", "pendant", "ceiling", "fixture", "speaker", "camera", "cctv", "sprinkler", "vent", "duct", "balloon", "flag", "glow", "beam", "dust", "fog", "smoke", "간판", "조명", "등", "현수막", "풍선" };

        static bool Intended(Renderer r)
        {
            for (Transform t = r.transform; t != null; t = t.parent)
            {
                if (t.GetComponent<Light>() || t.GetComponentInChildren<Light>(true)) { if (t == r.transform || t == r.transform.parent) return true; }
                string n = t.name.ToLowerInvariant();
                foreach (var k in IntendedNames) if (n.Contains(k)) return true;
                if (t != r.transform && t.parent == null) break;
            }
            foreach (var m in r.sharedMaterials)
                if (m != null && (m.IsKeywordEnabled("_EMISSION") || m.name.ToLowerInvariant().Contains("emis") || m.name.ToLowerInvariant().Contains("glow"))) return true;
            return false;
        }

        static bool Moving(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.GetComponent<Animator>() || t.GetComponent<Rigidbody>() || t.GetComponent<CharacterController>() || t.GetComponent<UnityEngine.AI.NavMeshAgent>()) return true;
            return false;
        }

        static Vector3Int CellOf(Vector3 p) => new Vector3Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell), Mathf.FloorToInt(p.z / Cell));
        static int Find(int[] p, int i) { while (p[i] != i) { p[i] = p[p[i]]; i = p[i]; } return i; }
        static void Union(int[] p, int a, int b) { a = Find(p, a); b = Find(p, b); if (a != b) p[a] = b; }

        static string PathOf(Transform t)
        {
            string s = t.name;
            for (int i = 0; i < 3 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }
    }
}
#endif
