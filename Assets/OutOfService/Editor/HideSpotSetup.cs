using System.Linq;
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

    [MenuItem("Out Of Service/Market/Apply Integrated Hiding")]
    public static void ApplyToPlayableMarket()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.OpenScene(MarketScene);
        Debug.Log(Market(scene));
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.InvalidOperationException("Could not save the market hiding places.");
    }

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

    static string Market(Scene scene)
    {
        var market = scene.GetRootGameObjects().Single(go => go.GetComponent<MarketDetailVisibility>());
        return ApplyMarket(market.transform);
    }

    internal static string ApplyMarket(Transform market)
    {
        var scene = market.gameObject.scene;
        var legacy = scene.GetRootGameObjects().FirstOrDefault(go => go.name == RootName);
        var booths = market.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("2F fitting booth ")).ToArray();
        foreach (var booth in booths)
        {
            var interaction = legacy ? legacy.transform.Find("Hide_" + booth.name) : null;
            if (interaction)
            {
                if (booth.Find(MarketPrototypeBuilderV7.MarketHideReach)) continue;
                interaction.SetParent(booth, true);
                interaction.name = MarketPrototypeBuilderV7.MarketHideReach;
            }
        }
        if (legacy && legacy.transform.childCount == 0) Object.DestroyImmediate(legacy);

        int n = 0;
        foreach (var t in booths)
        {
            if (t.GetComponentInChildren<HideSpot>())
            {
                n++;
                continue;
            }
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
            Make(t, MarketPrototypeBuilderV7.MarketHideReach, "탈의실 커튼 뒤", hide, look, exit, outDir,
                floor + outDir * depth + Vector3.up * 1.1f, outDir, new Vector3(2.3f, 2.2f, 0.5f), false);
            n++;
        }

        Physics.SyncTransforms();
        var fixtures = market.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger).ToArray();
        int basement = AttachFixtureCover(fixtures, -5f, "카운터 뒤", 3, false,
            "coffee order counter cabinet", "laundry forward reception cabinet", "counter concealed storage panels");
        int ground = AttachFixtureCover(fixtures, 0f, "계산대 뒤", 3, false,
            "powder coated rounded checkout chassis", "checkout lane base");
        int warehouse = AttachFixtureCover(fixtures, -5f, "창고 선반 사이", 5, true, "loaded pallet collision");
        int aisle = AttachFixtureCover(fixtures, 0f, "매대 뒤", 5, true,
            "perforated shelf back", "hanging packet pegboard");
        int mall = AttachFixtureCover(fixtures, -5f, "매장 가구 뒤", 3, false,
            "restaurant serving counter cabinet", "pharmacy forward consultation counter cabinet", "florist cabinet insulated back");
        int demonstration = AttachFixtureCover(fixtures, 0f, "진열장 뒤", 3, false,
            "counter lower cabinet", "hardware demo counter enclosed cabinet");
        int clothesRails = AttachFixtureCover(fixtures, 5f, "옷 행거 뒤", 4, true, "thin merchandising back");
        int denim = AttachFixtureCover(fixtures, 5f, "의류 진열장 뒤", 2, true, "slotted denim display central back");

        if (basement > 0 && ground > 0)
            RetireDetachedMarketShelters(market);
        return $"Market integrated hiding: B1 counters {basement}, B1 loaded racks {warehouse}, "
            + $"B1 shop furniture {mall}, 1F checkouts {ground}, 1F shelf backs {aisle}, 1F demonstration cabinets {demonstration}, "
            + $"2F curtain booths {n}, 2F clothes rails {clothesRails}, 2F apparel cabinets {denim}.";
    }

    static int AttachFixtureCover(Collider[] fixtures, float floor, string label, int limit, bool shelving,
        params string[] names)
    {
        var covers = fixtures.Where(c => names.Contains(c.name) && Mathf.Abs(c.bounds.min.y - floor) < .35f)
            .OrderByDescending(c => !shelving && c.transform.Find(MarketPrototypeBuilderV7.MarketHideReach) != null)
            .ThenBy(c => c.bounds.center.x).ThenBy(c => c.bounds.center.z).ToArray();
        var selected = new System.Collections.Generic.List<Collider>(limit);
        float spacing = shelving ? (floor < 0f ? 8f : 13f) : 6f;
        foreach (var cover in covers)
        {
            Bounds bounds = cover.bounds;
            if (selected.Any(prior => (prior.bounds.center - bounds.center).sqrMagnitude < spacing * spacing)) continue;
            if (!cover.transform.Find(MarketPrototypeBuilderV7.MarketHideReach) &&
                !TryAttachFixtureCover(cover, floor, label, shelving))
                continue;

            selected.Add(cover);
            if (selected.Count == limit) break;
        }
        if (shelving)
        {
            foreach (var cover in covers.Except(selected))
            {
                var reach = cover.transform.Find(MarketPrototypeBuilderV7.MarketHideReach);
                if (reach && reach.TryGetComponent<HideSpot>(out var spot) && spot.spotName == label)
                    Object.DestroyImmediate(reach.gameObject);
            }
        }
        return selected.Count;
    }

    static bool TryAttachFixtureCover(Collider cover, float floor, string label, bool shelving)
    {
        Bounds bounds = cover.bounds;
        bool alongX = bounds.size.x >= bounds.size.z;
        float halfWidth = alongX ? bounds.extents.x : bounds.extents.z;
        if (halfWidth < (shelving ? .46f : .55f) || bounds.max.y < floor + (shelving ? 1.1f : .76f)) return false;

        Vector3 longEdge = alongX ? Vector3.right : Vector3.forward;
        Vector3 across = alongX ? Vector3.forward : Vector3.right;
        float halfDepth = alongX ? bounds.extents.z : bounds.extents.x;
        // The shelving footprint includes the deck and stock that extend past the thin back.
        if (shelving)
            halfDepth = Mathf.Max(halfDepth, cover.name == "loaded pallet collision" ? .70f : .80f);
        var baseCenter = new Vector3(bounds.center.x, floor, bounds.center.z);
        foreach (float side in new[] { 1f, -1f })
        foreach (float end in new[] { 1f, -1f })
        {
            Vector3 outward = across * side;
            Vector3 along = longEdge * end;
            float endOffset = shelving ? Mathf.Max(0f, halfWidth - .72f) : halfWidth * .43f;
            Vector3 potential = baseCenter + outward * (halfDepth + .43f) + along * endOffset;
            if (!MarketPrototypeBuilderV7.DressingGround(potential, out var hide) ||
                !MarketPrototypeBuilderV7.DressingGround(hide + along * .64f, out var exit) ||
                MarketPrototypeBuilderV7.DressingCapsuleBlocked(hide) ||
                MarketPrototypeBuilderV7.DressingCapsuleBlocked(exit)) continue;

            var eye = hide + Vector3.up * .68f;
            var observer = eye - outward * (halfDepth * 2f + 1.6f) + Vector3.up * (shelving ? 1f : 0f);
            Vector3 sightLine = eye - observer;
            if (!cover.Raycast(new Ray(observer, sightLine.normalized), out _, sightLine.magnitude) ||
                Physics.CapsuleCast(hide + Vector3.up * .31f, hide + Vector3.up * 1.53f, .29f,
                    along, .64f, ~0, QueryTriggerInteraction.Ignore)) continue;

            // Keep the prompt and the exit entirely on the side that the cover shields.
            Make(cover.transform, MarketPrototypeBuilderV7.MarketHideReach, label, hide, along, exit, along,
                hide + Vector3.up, outward, new Vector3(.64f, 1.60f, .31f), false, true);
            Debug.Log($"Integrated hiding: {label} ({cover.transform.parent.name}/{cover.name}) at {hide:F2}, exit {exit:F2}.");
            return true;
        }
        return false;
    }

    internal static void RetireDetachedMarketShelters(Transform market)
    {
        var cabinets = market.Find("Market additional hiding places");
        if (cabinets) Object.DestroyImmediate(cabinets.gameObject);

        var shelters = market.Find("Market department displays and service recesses/" + MarketPrototypeBuilderV7.DressingHideGroup);
        if (!shelters) return;
        var mirrors = market.Find("2F fitting room mirrors");
        if (mirrors)
        {
            foreach (Transform shelter in shelters)
            {
                var mirror = mirrors.Find(shelter.name);
                if (mirror) Object.DestroyImmediate(mirror.gameObject);
            }
        }
        Object.DestroyImmediate(shelters.gameObject);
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
        Vector3 boxCenter, Vector3 boxForward, Vector3 boxSize, bool lockLook, bool crouchBehindCover = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.SetPositionAndRotation(boxCenter, Quaternion.LookRotation(boxForward, Vector3.up));
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        Vector3 scale = go.transform.lossyScale;
        box.size = new Vector3(boxSize.x / Mathf.Abs(scale.x), boxSize.y / Mathf.Abs(scale.y), boxSize.z / Mathf.Abs(scale.z));
        var spot = go.AddComponent<HideSpot>();
        spot.spotName = spotName; spot.lockLook = lockLook;
        spot.crouchBehindCover = crouchBehindCover;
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
