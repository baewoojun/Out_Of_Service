using System;
using System.Collections.Generic;
using System.Linq;
using LotteWorld.Gameplay;
using OutOfService;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    const string DepartmentDressing = "Market department displays and service recesses";
    internal const string DressingHideGroup = "Market department hiding spaces";

    sealed class DressingMaterials
    {
        public readonly Material Ash = OakVeneer(new(.49f, .39f, .28f));
        public readonly Material DarkOak = OakVeneer(new(.33f, .26f, .20f));
        public readonly Material Frame = ProductFinish("fitted satin black steel", new(.19f, .21f, .21f), .30f, "Enamel");
        public readonly Material Powder = ProductFinish("fitted almond powder-coated steel", new(.66f, .65f, .58f), .32f, "Enamel");
        public readonly Material Green = ProductFinish("market muted bottle green enamel", new(.24f, .34f, .31f), .28f, "Enamel");
        public readonly Material Steel = ProductFinish("market deeply brushed stainless", new(.54f, .56f, .53f), .45f, "Steel");
        public readonly Material Paper = ProductFinish("uncoated packing board with paper tooth", new(.66f, .50f, .29f), .15f, "Paper");
        public readonly Material Ticket = ProductFinish("warm thermal store ticket", new(.83f, .80f, .71f), .15f, "Paper");
        public readonly Material Rubber = ProductFinish("trolley molded charcoal rubber", new(.15f, .16f, .15f), .29f, "Polymer");
        public readonly Material Fabric = ProductFinish("thick brown changing-room cotton", new(.39f, .30f, .25f), .17f, "Fabric");
        public readonly Material Denim = ProductFinish("deep washed denim twill", new(.22f, .31f, .40f), .18f, "Fabric");
        public readonly Material Tray = ProductFinish("pale food-grade tray polymer", new(.74f, .75f, .70f), .27f, "Polymer");
    }

    internal static void ApplyMarketDepartmentDressing(Transform market)
    {
        if (market.Find(DepartmentDressing) is Transform previousLayout)
        {
            RemoveLegacyApparelSilhouettes(market, previousLayout);
            ClearNorthConcourse(previousLayout);
            var existingHiding = previousLayout.Find(DressingHideGroup);
            if (existingHiding) FitDepartmentHidingSpaces(market, existingHiding, null);
            return;
        }
        var savedRoot = root;
        root = market;
        try
        {
            var materials = new DressingMaterials();
            BindDressingMaterials(market, materials);
            var branches = NewDressingGroup(DepartmentDressing, market);
            var original = market.GetComponentsInChildren<Transform>(true);
            var baked = original.Where(t => t.name.StartsWith("Small props sector ", StringComparison.Ordinal)).ToArray();
            int apparel = ReplaceApparelIslands(market, branches, original, baked, materials);
            RemoveLegacyApparelSilhouettes(market, branches);
            int basement = RefitBasementCounters(market, branches, baked, materials);
            int service = FillServicePockets(market, branches, materials);
            var shelters = NewDressingGroup(DressingHideGroup, branches);
            int hides = FitDepartmentHidingSpaces(market, shelters, materials);
            if (apparel != 10 || basement < 4 || hides < 9 || service < 5)
                throw new InvalidOperationException($"Market dressing needs a clear fitting for each department: apparel {apparel}/10, B1 {basement}, service {service}, hides {hides}.");

            if (market.TryGetComponent<MarketWestSlabVisibility>(out var visibility))
            {
                visibility.staticStock = visibility.staticStock.Where(renderer => renderer)
                    .Concat(branches.GetComponentsInChildren<Renderer>()
                        .Where(renderer => !renderer.GetComponentInParent<LWHideSpotVisual>())).ToArray();
                visibility.staticLights = visibility.staticLights.Where(light => light)
                    .Concat(branches.GetComponentsInChildren<Light>()).ToArray();
            }
            Debug.Log($"Market department dressing: {apparel} reworked apparel displays, {basement} B1 counter types, {service} filled service pockets, {hides} usable hiding places.");
        }
        finally
        {
            root = savedRoot;
        }
    }

    static void RemoveLegacyApparelSilhouettes(Transform market, Transform layout)
    {
        const string cleanup = "Replaced apparel silhouette sectors";
        if (layout.Find(cleanup)) return;

        var silhouettes = market.GetComponentsInChildren<Transform>(true)
            .Where(t => t.name.StartsWith("Stock silhouette sector ", StringComparison.Ordinal) ||
                        t.name.StartsWith("Small props sector ", StringComparison.Ordinal)).ToArray();
        int removed = 0;
        foreach (Transform display in layout)
        {
            if (!display.name.EndsWith("independent display", StringComparison.Ordinal)) continue;
            // The former nesting tables had an extra shallow shelf toward -Z.
            // These volumes cover their stock on all shelf levels without touching adjacent islands.
            bool nesting = Mathf.Abs(display.position.z + 1.5f) < .1f || Mathf.Abs(display.position.z - 20.5f) < .1f;
            var bounds = new Bounds(display.position + new Vector3(-.045f, .86f, nesting ? -.33f : 0),
                new Vector3(3.32f, 1.42f, nesting ? 2.50f : 1.62f));
            removed += ClipStoredTriangles(DressingBatchesNear(silhouettes, bounds),
                "RetiredApparelSilhouette_" + display.GetSiblingIndex(),
                bounds.Contains, _ => true);
        }
        NewDressingGroup(cleanup, layout);
        Debug.Log($"Removed former apparel stock from {removed} nearby material batches.");
    }

    internal static void FitDepartmentTaskLighting(Transform market)
    {
        const string fitout = "Market counter task lights";
        var layout = market.Find(DepartmentDressing);
        if (!layout || market.Find(fitout)) return;

        var rig = NewDressingGroup(fitout, market);
        var enclosure = ProductFinish("fitted satin black steel", new(.19f, .21f, .21f), .30f, "Enamel");
        var trim = ProductFinish("market deeply brushed stainless", new(.54f, .56f, .53f), .45f, "Steel");
        var fittings = new (string Name, float Height, float Output, Color Color)[]
        {
            ("B1 모퉁이 커피 purpose-built counter", 3.18f, 5.1f, new(1f,.83f,.68f)),
            ("B1 온유 약국 purpose-built counter", 3.14f, 5.3f, new(.86f,.93f,1f)),
            ("B1 바늘 세탁·수선 purpose-built counter", 3.14f, 4.7f, new(.92f,.97f,1f)),
            ("B1 바른 안경 purpose-built counter", 3.20f, 4.1f, new(1f,.88f,.74f)),
            ("B1 식당가 사이 퇴식 수레", 3.18f, 3.9f, new(1f,.88f,.74f)),
            ("1F 정육·수산 경계 카트 대기소", 3.64f, 5f, new(.94f,.97f,1f)),
            ("1F 수산 포장용기 보충 수레", 3.67f, 5.8f, new(.86f,.95f,1f)),
            ("2F 면 티셔츠 independent display", 3.69f, 3.4f, new(1f,.88f,.75f))
        };
        foreach (var fitting in fittings)
        {
            var surface = layout.Find(fitting.Name);
            if (!surface) continue;
            AddAislePractical(rig, fitting.Name + " shielded task light",
                surface.TransformPoint(new(0, fitting.Height, -.17f)),
                surface.TransformPoint(new(0, .93f, 0)), 1.15f, fitting.Color,
                fitting.Output, 4.15f, 73, enclosure, trim);
        }
        if (market.TryGetComponent<MarketWestSlabVisibility>(out var slab))
        {
            slab.staticStock = slab.staticStock.Concat(rig.GetComponentsInChildren<Renderer>()).ToArray();
            slab.staticLights = slab.staticLights.Concat(rig.GetComponentsInChildren<Light>()).ToArray();
        }
    }

    static void BindDressingMaterials(Transform market, DressingMaterials m)
    {
        var existing = market.GetComponentsInChildren<MeshRenderer>(true).Select(draw => draw.sharedMaterial)
            .Where(material => material).Distinct().ToArray();
        Material Find(string name, Material substitute) => existing.FirstOrDefault(material => material.name == name) ?? substitute;
        if (!shelf) shelf = Find("Evening retail fixture - shelf charcoal", m.Frame);
        if (!shelfTop) shelfTop = Find("Evening retail fixture - shelf light trim", m.Steel);
        if (!cream) cream = Find("warm shop fixtures", m.Ash);
        if (!dark) dark = Find("dark ceiling", m.Rubber);
        if (!glass) glass = Find("opaque reflective night glass", m.Frame);
        if (!cabinetGlass) cabinetGlass = Find("Anti-reflective display case glazing",
            TransparentMat("dressing showcase safety glass", new(.49f,.65f,.69f,.035f)));
        if (!fabric) fabric = Find("clothing colours", m.Fabric);
        if (!wornMetal) wornMetal = Find("rusted stockroom metal PBR", m.Steel);
        if (!priceWhite) priceWhite = Find("price label white", m.Ticket);
        if (!bottleClear) bottleClear = Find("bottle clear blue", m.Tray);
        if (!green) green = Find("food green", m.Green);
        if (!blue) blue = Find("utility blue", m.Denim);
        if (!red) red = Find("market red", m.DarkOak);
    }

    static Transform NewDressingGroup(string name, Transform parent)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    static Transform DressAt(string name, Transform parent, Vector3 position, Quaternion rotation, Action<Transform> dress)
    {
        var fitting = NewDressingGroup(name, parent);
        var previous = root;
        root = fitting;
        try { dress(fitting); }
        finally { root = previous; }
        fitting.SetPositionAndRotation(position, rotation);
        return fitting;
    }

    static int ReplaceApparelIslands(Transform market, Transform parent, Transform[] original,
        Transform[] baked, DressingMaterials materials)
    {
        var islands = original.Where(t => t.name is "2F two sided folded apparel gondola" or "2F nesting apparel display")
            .OrderBy(t => t.position.z).ThenBy(t => t.position.x).ToArray();
        string[] labels = { "여성 니트", "캐주얼 셔츠", "데님·치노", "면 티셔츠", "가디건", "아동복", "아동 외투", "베이직 웨어", "라운지웨어", "아동 니트" };
        for (int index = 0; index < islands.Length; index++)
        {
            var old = islands[index];
            var position = old.position;
            bool nested = old.name.Contains("nesting", StringComparison.Ordinal);
            var trim = new Bounds(position + new Vector3(nested ? -.20f : 0, .99f, nested ? -.35f : 0),
                new Vector3(nested ? 3.20f : 3.16f, 1.88f, nested ? 2.35f : 1.54f));
            ClipStoredTriangles(DressingBatchesNear(baked, trim), "ReworkedApparelIsland" + index, trim.Contains, _ => true);
            Object.DestroyImmediate(old.gameObject);

            int role = index % 5;
            string label = labels[index % labels.Length];
            var display = DressAt("2F " + label + " independent display", parent, position,
                Quaternion.Euler(0, index is 1 or 4 or 7 ? 180 : 0, 0), stand =>
                {
                    switch (role)
                    {
                        case 0: BuildNestingTextiles(stand, materials, index); break;
                        case 1: BuildApparelRail(stand, materials, index, false); break;
                        case 2: BuildDenimBay(stand, materials, index); break;
                        case 3: BuildApparelRail(stand, materials, index, true); break;
                        default: BuildKnitCubbies(stand, materials, index); break;
                    }
                    DressingLabel(stand, market, materials, label, new(-.88f, role is 1 or 3 ? 1.62f : 1.07f, -.55f),
                        role is 1 or 3 ? .64f : .51f);
                    if (index % 2 == 0 || role == 1)
                        AddAislePractical(stand, "clothing directional display light", new(0,3.73f,-.71f), new(0,1.05f,.1f),
                            1.42f, new Color(.99f,.86f,.70f), 3.4f, 4.1f, 92f, materials.Frame, materials.Steel);
                });
            MergeMapStock(display, "apparel_dressing_" + index);
        }
        return islands.Length;
    }

    static void BuildNestingTextiles(Transform stand, DressingMaterials m, int seed)
    {
        DressingOval("oval ash display top", new(-.34f, .84f, .12f), new(2.14f, .068f, 1.12f), m.Ash, stand, true);
        DressingOval("lower round nesting top", new(.76f, .54f, -.36f), new(1.04f, .072f, .81f), m.DarkOak, stand, true);
        foreach (float depth in new[] { -.21f, .44f })
        foreach (float x in new[] { -.98f, .31f })
            MerchBox("inset nesting steel foot", new(x, .40f, depth), new(.046f, .80f, .046f), m.Frame, stand, true);
        MerchBox("cast nesting pedestal", new(.76f, .25f, -.36f), new(.53f, .50f, .51f), m.Frame, stand, true);
        FoldCollection(stand, m, new(-.91f, .874f, .17f), 0, 3, seed, -8);
        FoldCollection(stand, m, new(-.46f, .874f, .08f), 1, 2, seed + 1, 4);
        FoldCollection(stand, m, new(.04f, .874f, .25f), 0, 4, seed + 2, 10);
        FoldCollection(stand, m, new(.68f, .576f, -.34f), 2, 2, seed, -9);
        FoldCollection(stand, m, new(1.00f, .576f, -.30f), 2, 1, seed + 2, 10);
    }

    static void BuildApparelRail(Transform stand, DressingMaterials m, int seed, bool low)
    {
        float top = low ? 1.49f : 1.88f;
        for (int side = -1; side <= 1; side += 2)
        {
            var x = side * 1.27f;
            MerchBox("clothing rail weighted T foot", new(x, .070f, .05f), new(.095f, .14f, .91f), m.Frame, stand, true);
            RailSegment("clothing rail upright", new(x, .13f, .05f), new(x, top, .05f), .031f, m.Steel, stand);
        }
        MerchBox("rail stock tray with timber edge", new(0, .22f, .04f), new(2.55f, .085f, .76f), m.Ash, stand, true);
        RailSegment("wide rack top tube", new(-1.27f, top, .05f), new(1.27f, top, .05f), .028f, m.Steel, stand);
        MerchBox("thin merchandising back", new(0, .89f, .32f), new(2.45f, 1.26f, .04f), m.Green, stand, true);
        foreach (float x in new[] { -.79f, -.29f, .41f, .83f })
        {
            int index = Mathf.RoundToInt((x + 1) * 10) + seed;
            if ((index + seed) % 7 == 1) continue;
            var neck = new Vector3(x, top - .15f, .025f);
            float scale = low ? .71f + .04f * (index % 3) : .91f + .038f * (index % 3);
            int style = low ? index % 3 : index % 2;
            var rotation = Quaternion.Euler((index % 3 - 1) * 2, (index % 6 - 3) * 9, index % 5 - 2);
            var item = HandmadeProp("loose hanging shop garment", LaundryGarment(style), neck, Vector3.one * scale,
                GarmentCloth(style, index % 4), stand);
            item.transform.rotation = rotation;
            GarmentDetails(neck, rotation, scale, style, stand);
            var apex = neck + new Vector3(0, .08f, 0);
            RailSegment("wooden hanger shoulder", apex, neck + rotation * new Vector3(-.20f * scale, -.043f, 0), .012f, m.Ash, stand);
            RailSegment("wooden hanger shoulder", apex, neck + rotation * new Vector3(.20f * scale, -.043f, 0), .012f, m.Ash, stand);
            RailSegment("thin hanger hook", apex, neck + new Vector3(0, .155f, .025f), .006f, m.Steel, stand);
        }
        FoldCollection(stand, m, new(-.81f, .263f, -.155f), 1, 2, seed + 3, -5);
        FoldCollection(stand, m, new(.50f, .263f, -.135f), 2, low ? 3 : 1, seed + 2, 8);
    }

    static void BuildDenimBay(Transform stand, DressingMaterials m, int seed)
    {
        MerchBox("denim cabinet recessed toe", new(0, .11f, .03f), new(2.72f, .22f, 1.05f), m.Frame, stand, true);
        MerchBox("slotted denim display central back", new(0, .76f, .09f), new(2.77f, 1.21f, .09f), m.DarkOak, stand, true);
        foreach (float x in new[] { -1.35f, .25f, 1.35f })
            MerchBox("denim cutout divider", new(x, .58f, .015f), new(.045f, .86f, 1.05f), m.Powder, stand, true);
        foreach (float y in new[] { .24f, .65f, 1.00f })
            MerchBox("painted denim tray rim", new(0, y, .015f), new(2.78f, .053f, 1.09f), m.Powder, stand, true);
        for (int i = 0; i < 5; i++)
        {
            float x = -1.08f + i * .53f;
            FoldCollection(stand, m, new(x, .677f, -.183f), 1, 1 + (seed + i * 3) % 4, seed + i, i * 4 - 11);
            if (i is 1 or 4)
                FoldCollection(stand, m, new(x, .267f, -.21f), 1, 3, seed + i * 2, i * 5 - 13);
        }
        FoldCollection(stand, m, new(.42f, 1.027f, -.14f), 1, 2, seed + 1, -12);
        FoldCollection(stand, m, new(-.38f, 1.027f, -.13f), 1, 1, seed + 2, 17);
        FoldCollection(stand, m, new(.67f, .677f, .32f), 1, 2, seed + 4, 180);
    }

    static void BuildKnitCubbies(Transform stand, DressingMaterials m, int seed)
    {
        MerchBox("open cream sideboard base", new(0, .20f, .035f), new(2.65f, .38f, 1.08f), m.DarkOak, stand, true);
        MerchBox("wide split-height knit table", new(-.36f, .89f, .015f), new(1.91f, .062f, 1.10f), m.Ash, stand, true);
        MerchBox("small lower side tray", new(1.02f, .53f, .07f), new(.75f, .055f, .97f), m.Green, stand, true);
        foreach (float x in new[] { -1.23f, .12f, .57f })
            MerchBox("offset cubby standard", new(x, .59f, .08f), new(.048f, .48f, 1.02f), m.Ash, stand, true);
        for (int i = 0; i < 4; i++)
        {
            float x = -.98f + i * .48f;
            if (i != 2) FoldCollection(stand, m, new(x, .921f, -.13f + .07f * (i % 2)), i % 2 * 2, 2 + i % 3, seed + i, i * 5 - 11);
        }
        FoldCollection(stand, m, new(1.025f, .558f, -.09f), 2, 2, seed, -8);
        FoldCollection(stand, m, new(-.77f, .391f, -.16f), 0, 2, seed + 1, 7);
        FoldCollection(stand, m, new(-.36f, .391f, -.16f), 2, 3, seed + 2, -5);
    }

    static void FoldCollection(Transform fitting, DressingMaterials m, Vector3 origin, int cut, int count, int seed, float yaw)
    {
        Vector3 size = cut switch { 1 => new(.281f, 1.13f, .392f), 2 => new(.263f, .65f, .272f), _ => new(.345f, 1f, .327f) };
        var cloth = cut == 1 && seed % 3 == 0 ? m.Denim : GarmentCloth(cut, seed % 4);
        for (int garment = 0; garment < count; garment++)
        {
            float h = .040f * size.y;
            Vector3 rest = origin + new Vector3(Fluctuate(seed + garment * 2.4f) * .019f, garment * (h - .001f), garment * .003f);
            var rotation = Quaternion.Euler(0, yaw + (garment == count - 1 ? Fluctuate(seed) * 9f : garment * 1.5f), 0);
            var folded = HandmadeProp("folded retail " + (cut == 1 ? "trousers" : cut == 2 ? "tee" : "knit"),
                FoldedRetailForm(cut, (seed + garment) % 3), rest, size, cloth, fitting);
            folded.transform.rotation = rotation;
            if (garment != count - 1) continue;
            if (cut == 1)
            {
                var belt = HandmadeProp("visible denim waistband", SoftShopEdge(new(size.x * .88f, .006f, .032f)),
                    rest + rotation * new Vector3(0, h + .003f, .125f), Vector3.one, cloth, fitting);
                belt.transform.rotation = rotation;
            }
            else
            {
                var collar = HandmadeProp("thin rib neck binding", FoldedKnitCollar(),
                    rest + new Vector3(0, h - .024f * size.y, 0),
                    new(size.x / .335f, size.y, size.z / .402f), cloth, fitting);
                collar.transform.rotation = rotation;
            }
            var label = MerchBox("stitched satin size ticket", rest + rotation * new Vector3(size.x * .31f, h + .006f, -.052f),
                new(.036f, .002f, .053f), m.Ticket, fitting);
            label.transform.rotation = rotation;
        }
    }

    static Mesh FoldedRetailForm(int cut, int variant)
    {
        return MallMesh($"market_folded_cloth_v4_{cut}_{variant}", (v, uv, triangles) =>
        {
            const int sides = 36;
            float[] heights = { .001f, .009f, .027f, .039f };
            for (int layer = 0; layer < heights.Length; layer++)
            for (int p = 0; p < sides; p++)
            {
                float a = p * Mathf.PI * 2f / sides;
                float x = Mathf.Cos(a), z = Mathf.Sin(a);
                float radius = layer is 0 or 3 ? .46f : .50f;
                float rect = cut == 1 ? .29f : .41f;
                x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), rect) * radius + .035f * z;
                z = Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), rect) * radius;
                float wrinkle = Mathf.Sin(a * (4 + cut) + variant) * .0028f + Mathf.Sin(a * 9) * .0014f;
                v.Add(new(x, heights[layer] + wrinkle, z));
                uv.Add(new(x + .5f, z + .5f));
                if (layer == heights.Length - 1) continue;
                int at = layer * sides + p, next = layer * sides + (p + 1) % sides;
                triangles.AddRange(new[] { at, at + sides, next, next, at + sides, next + sides });
            }
            int center = v.Count;
            v.Add(new(.035f, .042f, -.035f)); uv.Add(new(.535f, .465f));
            for (int p = 0; p < sides; p++)
                triangles.AddRange(new[] { center, 3 * sides + (p + 1) % sides, 3 * sides + p });
        });
    }

    static void DressingOval(string name, Vector3 center, Vector3 size, Material material, Transform parent, bool collision = false)
    {
        var deck = Decor(name, PrimitiveType.Cylinder, center, new(size.x, size.y * .5f, size.z), material, parent);
        if (collision)
        {
            var collider = deck.AddComponent<BoxCollider>();
            collider.size = new(.88f, 2f, .88f);
        }
    }

    static void DressingLabel(Transform group, Transform market, DressingMaterials m, string contents, Vector3 point, float width)
    {
        var frame = MerchBox("small changeable retail ticket housing", group.TransformPoint(point),
            new(width, .136f, .025f), m.Frame, group);
        frame.transform.rotation = group.rotation;
        MarketLocalLetter(group, market, contents, group.TransformPoint(point + Vector3.back * .015f),
            group.eulerAngles.y, .071f, new(.92f, .90f, .80f));
    }

    static IEnumerable<Transform> DressingBatchesNear(Transform[] source, Bounds footprint) =>
        source.Where(node => node && node.TryGetComponent<MeshRenderer>(out var draw) && draw.bounds.Intersects(footprint));
}
