using System;
using System.Linq;
using LotteWorld.Gameplay;
using OutOfService;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    const string LaundryWaitingBench = "B1 세탁소 옆 수령 대기대";
    const float NorthConcourseLine = 34f;
    static readonly Vector3 LaundryWaitingSize = new(1.89f, 1.22f, .90f);
    static readonly Vector3[] LaundryWaitingPockets =
    {
        new(11.5f,-5,32.21f), new(11.42f,-5,31.85f), new(10.95f,-5,31.37f),
        new(10.7f,-5,16.3f), new(12.2f,-5,16)
    };

    static void ClearNorthConcourse(Transform layout)
    {
        var bench = layout.Find(LaundryWaitingBench);
        if (!bench || Mathf.Abs(bench.position.z - NorthConcourseLine) >= LaundryWaitingSize.x * .5f + .63f)
            return;

        if (TryMoveDepartmentFitting(bench, LaundryWaitingPockets, LaundryWaitingSize, false))
        {
            Debug.Log($"Moved the laundry pickup bench out of the B1 cross aisle to {bench.position:F2}.");
        }
        else
        {
            Object.DestroyImmediate(bench.gameObject);
            Debug.Log("Removed the laundry pickup bench from the B1 cross aisle.");
        }
    }

    static bool TryMoveDepartmentFitting(Transform fitting, Vector3[] candidates, Vector3 size, bool hide)
    {
        var colliders = fitting.GetComponentsInChildren<Collider>().Where(collider => collider.enabled).ToArray();
        foreach (var collider in colliders) collider.enabled = false;
        try
        {
            if (!FindDressingPocket(candidates, size, fitting.rotation, hide, out var position)) return false;
            fitting.position = position;
            return true;
        }
        finally
        {
            foreach (var collider in colliders) collider.enabled = true;
            Physics.SyncTransforms();
        }
    }

    readonly struct CounterSite
    {
        public readonly string Shop, Former, Sign;
        public readonly int Kind;

        public CounterSite(string shop, string former, string sign, int kind)
        { Shop = shop; Former = former; Sign = sign; Kind = kind; }
    }

    static readonly CounterSite[] BasementSites =
    {
        new("모퉁이 커피", "coffee bakery pickup", "포장 · 픽업", 0),
        new("한끼 식당", "restaurant cutlery and pickup station", "수저 · 퇴식", 1),
        new("온유 약국", "pharmacy low health display", "상비용품", 2),
        new("바늘 세탁·수선", "laundry collection sorting bench", "세탁물 수령", 3),
        new("모아 뷰티", "beauty open entrance tester table", "테스터", 4),
        new("바른 안경", "optical entrance frames", "프레임 피팅", 5),
        new("픽셀 모바일", "mobile entrance repair pickup", "접수 · 수리", 6),
        new("맡김 보관서비스", "parcel packing station", "포장 접수", 7)
    };

    static int RefitBasementCounters(Transform market, Transform parent, Transform[] baked, DressingMaterials materials)
    {
        int rebuilt = 0;
        var shops = market.GetComponentsInChildren<Transform>(true);
        foreach (var site in BasementSites)
        {
            var shop = shops.FirstOrDefault(node => node && node.name == "B1 tenant - " + site.Shop);
            if (!shop) continue;
            var previous = shop.GetComponentsInChildren<Transform>(true)
                .Where(part => part.name.StartsWith(site.Former + " ", StringComparison.Ordinal) &&
                    part.TryGetComponent<Collider>(out _)).ToArray();
            const float x = -4.8f, z = 1.1f;
            Vector3 p = shop.TransformPoint(new(x, 0, z));
            if (previous.Length == 0)
            {
                var pockets = new Vector3[]
                {
                    new(-4.8f,0,1.35f), new(4.82f,0,1.57f), new(-4.63f,0,2.50f), new(4.66f,0,3.3f),
                    new(4.9f,0,5.25f), new(-4.8f,0,5.4f), new(5.45f,0,7.2f), new(-5.28f,0,8.6f),
                    new(3.43f,0,2.36f), new(-3.43f,0,2.36f), new(2.9f,0,6.3f), new(-3.4f,0,6.7f)
                };
                if (!FindDressingPocket(pockets.Select(shop.TransformPoint).ToArray(), new(1.96f,1.27f,.89f),
                        shop.rotation, false, out p))
                {
                    Debug.LogWarning($"No clear front display pocket in {site.Shop}");
                    continue;
                }
            }

            bool InStock(Vector3 point)
            {
                Vector3 local = shop.InverseTransformPoint(point);
                return Mathf.Abs(local.x - x) < 1.05f && Mathf.Abs(local.z - z) < .57f &&
                    local.y > .24f && local.y < 1.46f;
            }
            if (previous.Length != 0)
            {
                var selection = new Bounds(p + Vector3.up * .84f, new(2.12f, 1.24f, 2.12f));
                ClipStoredTriangles(DressingBatchesNear(baked, selection), "ReworkedB1Counter" + site.Kind, InStock, _ => true);
                foreach (var renderer in shop.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (renderer.GetComponent<Collider>() || !InStock(renderer.bounds.center) ||
                        renderer.bounds.size.y > .95f || renderer.bounds.size.x > 1.85f || renderer.bounds.size.z > 1.85f)
                        continue;
                    if (renderer.TryGetComponent<MeshFilter>(out var filter)) Object.DestroyImmediate(filter);
                    Object.DestroyImmediate(renderer);
                }
                foreach (var piece in previous)
                    if (piece) Object.DestroyImmediate(piece.gameObject);
            }

            var fit = DressAt("B1 " + site.Shop + " purpose-built counter", parent, p, shop.rotation, stand =>
            {
                BuildBasementCounter(stand, materials, site.Kind);
                DressingLabel(stand, market, materials, site.Sign, new(-.52f, .96f, -.43f), .57f);
            });
            MergeMapStock(fit, "b1_dressing_" + site.Kind);
            Physics.SyncTransforms();
            Debug.Log($"Dressed basement counter {site.Shop} at {p:F2}");
            rebuilt++;
        }
        return rebuilt;
    }

    static void BuildBasementCounter(Transform stand, DressingMaterials m, int kind)
    {
        switch (kind)
        {
            case 0:
                CounterBase(stand, m, new(1.89f, .86f, .78f), m.DarkOak, m.Ash);
                MerchBox("sliding pastry case glass sides", new(-.43f, 1.02f, .02f), new(.86f, .29f, .57f), cabinetGlass, stand);
                MerchBox("dark case base gasket", new(-.43f, .9f, .02f), new(.9f, .075f, .61f), m.Frame, stand);
                for (int i = 0; i < 4; i++)
                    HandmadeProp("baked roll under glass", BreadForm(i % 2 == 0), new(-.68f + i % 2 * .44f, .937f, -.11f + i / 2 * .23f),
                        new(.19f, .093f, .13f), BreadCrust(i % 2 == 0), stand);
                for (int i = 0; i < 3; i++) CeramicCup(new(.28f + i * .155f, .865f, .091f - i * .055f), stand, true);
                break;
            case 1:
                CounterBase(stand, m, new(1.78f, .90f, .76f), m.Steel, m.Powder);
                for (int stack = 0; stack < 4; stack++)
                    HandmadeProp("nested melamine collection tray", ProduceShell(false, false),
                        new(-.47f, .904f + stack * .019f, .10f), new(.52f,.044f,.415f), m.Rubber, stand);
                MerchBox("angled cutlery caddy", new(.47f, 1.025f, .075f), new(.63f, .25f, .36f), m.Steel, stand)
                    .transform.rotation = Quaternion.Euler(-12, 0, 0);
                for (int i = 0; i < 7; i++)
                    RailSegment("wrapped utensil", new(.25f + i * .064f, 1.095f, -.07f),
                        new(.26f + i * .064f, 1.155f, .22f), .012f, m.Ticket, stand);
                break;
            case 2:
                CounterBase(stand, m, new(1.74f, .79f, .83f), m.Powder, m.Ticket);
                for (int tier = 0; tier < 3; tier++)
                {
                    float y = .82f + .175f * tier;
                    float z = -.25f + tier * .23f;
                    MerchBox("sloped healthcare stair tray", new(0, y, z), new(1.58f, .049f, .24f), m.Ticket, stand, true);
                    MerchBox("clear pharmacy front retainer", new(0, y + .048f, z - .115f), new(1.57f, .061f, .012f), cabinetGlass, stand);
                    for (int i = 0; i < 7 - tier; i++)
                        PharmacyStock(new(-.67f + i * .214f, y + .026f, z + .02f), tier + i / 3, 1, stand);
                }
                break;
            case 3:
                OpenRetailTable("laundry claim counter", Vector3.zero, new(1.78f, .80f), .87f, m.DarkOak);
                FoldCollection(stand, m, new(-.57f, .87f, .078f), 0, 2, 2, 14);
                FoldCollection(stand, m, new(-.13f, .87f, .118f), 2, 3, 1, -9);
                FoldCollection(stand, m, new(.32f, .87f, -.01f), 1, 2, 3, 5);
                MerchBox("claim ticket slotted tray", new(.62f, .899f, .19f), new(.24f, .057f, .23f), m.Tray, stand);
                break;
            case 4:
                DressingOval("low round closed beauty island", new(-.13f, .43f, .03f), new(1.43f, .86f, .81f), m.DarkOak, stand, true);
                DressingOval("stone cosmetics island rim", new(-.13f, .878f, .03f), new(1.57f, .045f, .89f), m.Ticket, stand, true);
                DressingOval("offset round tester riser", new(.24f, .99f, .12f), new(.63f, .177f, .43f), m.Green, stand);
                for (int i = 0; i < 9; i++)
                {
                    float angle = (i * 36f + 17f) * Mathf.Deg2Rad;
                    CosmeticProduct(new(-.16f + Mathf.Cos(angle) * (.45f + i % 2 * .044f), .9f, Mathf.Sin(angle) * .235f),
                        i % 6, i % 3, i * 11);
                }
                CosmeticProduct(new(.25f, 1.08f, .11f), 0, 1, -8);
                break;
            case 5:
                CounterBase(stand, m, new(1.77f, .91f, .76f), m.Green, m.DarkOak);
                MerchBox("optical tilting showcase glass", new(-.24f, 1.06f, .01f), new(1.16f, .23f, .59f), cabinetGlass, stand);
                for (int i = 0; i < 5; i++)
                {
                    var p = new Vector3(-.72f + i * .22f, .925f + i * .014f, -.09f + (i % 2) * .15f);
                    MerchBox("felt-covered optical cradle", p, new(.20f,.025f,.24f), m.Fabric, stand);
                    Spectacles(p + Vector3.up * .015f, i + 1, i * 7 - 12);
                }
                MerchBox("framed optical fitting mirror", new(.62f, 1.14f, .163f), new(.25f, .41f, .022f), m.Steel, stand)
                    .transform.rotation = Quaternion.Euler(5, -11, 0);
                break;
            case 6:
                CounterBase(stand, m, new(1.83f, .90f, .72f), m.Frame, m.DarkOak);
                for (int i = 0; i < 4; i++)
                    DisplayPhone(new(-.64f + i * .38f, .952f, i % 2 * .095f), i, Quaternion.Euler(20, i * 9 - 11, 0));
                MerchBox("repair mat with raised edge", new(.59f, .917f, .15f), new(.34f, .033f, .385f), m.Green, stand);
                break;
            default:
                OpenRetailTable("parcel packing counter", Vector3.zero, new(1.81f, .76f), .9f, m.DarkOak);
                Carton(stand, m, new(-.48f, .9f, .13f), new(.52f, .28f, .37f), 8);
                Carton(stand, m, new(.41f, .9f, -.025f), new(.35f, .19f, .28f), -11);
                MerchBox("packaging scale paddle", new(-.08f, .92f, -.22f), new(.37f, .04f, .245f), m.Steel, stand);
                break;
        }
    }

    static void CounterBase(Transform fitting, DressingMaterials m, Vector3 size, Material front, Material top)
    {
        MerchBox("fixed display recessed plinth", new(0,.083f,.015f), new(size.x-.09f,.166f,size.z-.08f), m.Frame, fitting, true);
        MerchBox("counter concealed storage panels", new(0,(size.y-.146f)*.5f+.125f,0),
            new(size.x-.046f,size.y-.146f,size.z-.055f), front, fitting, true);
        MerchBox("lipped commercial counter surface", new(0,size.y-.031f,0), new(size.x,.062f,size.z), top, fitting, true);
        foreach (float x in new[] { -.265f, .28f })
            MerchBox("inset door pull", new(x,size.y*.69f,-size.z*.483f), new(.13f,.021f,.026f), m.Steel, fitting);
    }

    static int FillServicePockets(Transform market, Transform parent, DressingMaterials m)
    {
        var pockets = new (string Label, int Kind, float Yaw, Vector3 Size, Vector3[] Points)[]
        {
            ("B1 점포 사이 분리수거함", 0, 90, new(1.70f,1.17f,.78f),
                new[]{ new Vector3(11.7f,-5,-5.7f), new(10.1f,-5,-5.3f), new(12.1f,-5,13.6f), new(10.3f,-5,13.7f) }),
            (LaundryWaitingBench, 1, 90, LaundryWaitingSize, LaundryWaitingPockets),
            ("B1 식당가 사이 퇴식 수레", 2, -90, new(1.59f,1.36f,.86f),
                new[]{ new Vector3(-11.4f,-5,-5.3f), new(-12.4f,-5,-6.6f), new(-10.2f,-5,12.1f), new(-10.7f,-5,14.8f) }),
            ("B1 입고실 빈 벽 보충 선반", 3, -90, new(2.05f,1.59f,1.05f),
                new[]{ new Vector3(-29.4f,-5,16), new(-28.6f,-5,11.4f), new(-31.5f,-5,25), new(-35,-5,29) }),
            ("1F 정육 보충·포장 작업대", 4, 0, new(2.20f,1.31f,.88f),
                new[]{ new Vector3(-46.8f,0,30.66f), new(-44.1f,0,30.62f), new(-46.0f,0,25.47f), new(-46.8f,.08f,34.1f) }),
            ("1F 정육·수산 경계 카트 대기소", 3, 0, new(1.49f,1.54f,.96f),
                new[]{ new Vector3(-34.50f,0,30.58f), new(-34.75f,0,27f), new(-34.43f,0,25f), new(-31.1f,0,30.65f) }),
            ("1F 수산 포장용기 보충 수레", 2, 0, new(1.49f,1.32f,.84f),
                new[]{ new Vector3(-30.4f,0,30.65f), new(-31.85f,0,25.55f), new(-28.1f,0,30.65f), new(-23,0,25.55f) }),
            ("2F 시착 뒤 반납 행거", 1, 0, new(1.85f,1.74f,.88f),
                new[]{ new Vector3(-35.3f,5,27.4f), new(-36.8f,5,29.1f), new(-29.2f,5,28f), new(-29.6f,5,25.3f) }),
            ("2F 고객센터 뒤 포장·반품대", 3, 0, new(1.79f,1.59f,.86f),
                new[]{ new Vector3(20.5f,5,-26.9f), new(19.7f,5,-29.7f), new(25.8f,5,-26f), new(12.8f,5,-30f) })
        };
        int count = 0;
        foreach (var item in pockets)
        {
            var rotation = Quaternion.Euler(0, item.Yaw, 0);
            if (!FindDressingPocket(item.Points, item.Size, rotation, false, out var point))
            {
                Debug.LogWarning($"No clear fitting for {item.Label}");
                continue;
            }
            var stand = DressAt(item.Label, parent, point, rotation, group =>
            {
                BuildPocketFixture(group, m, item.Kind, item.Label, item.Size);
                if (item.Kind == 4)
                {
                    DressingLabel(group, market, m, "포장 · 보충", new(-.59f, 1.14f, -.32f), .52f);
                    AddAislePractical(group, "butcher packing worktop wash", new(0,3.49f,-.35f), new(0,.91f,.04f),
                        1.55f, new Color(.91f,.94f,.87f), 3.2f, 4.0f, 83f, m.Frame, m.Steel);
                }
            });
            MergeMapStock(stand, "shop_gap_" + count);
            Physics.SyncTransforms();
            Debug.Log($"Dressed service recess {item.Label} at {point:F2}");
            count++;
        }
        return count;
    }

    static bool FindDressingPocket(Vector3[] candidates, Vector3 size, Quaternion rotation, bool hide, out Vector3 location)
    {
        Physics.SyncTransforms();
        foreach (var candidate in candidates)
        {
            if (!DressingGround(candidate, out var spot)) continue;
            if (Physics.CheckBox(spot + Vector3.up * (size.y * .5f + .056f),
                new(size.x * .5f + .09f, size.y * .5f - .015f, size.z * .5f + .12f), rotation, ~0,
                QueryTriggerInteraction.Ignore)) continue;
            bool accessible = true;
            foreach (float x in new[] { -.46f, 0f, .46f })
            foreach (float reach in new[] { .53f, 1.19f })
            {
                var approach = spot + rotation * new Vector3(x, 0, -size.z * .5f - reach);
                if (!DressingGround(approach, out var foot) || DressingCapsuleBlocked(foot))
                    accessible = false;
            }
            if (!accessible && hide) continue;
            if (!hide)
            {
                var serving = spot + rotation * new Vector3(0, 0, -size.z * .5f - .62f);
                if (!DressingGround(serving, out var front) || DressingCapsuleBlocked(front)) continue;
            }
            location = spot;
            return true;
        }
        location = default;
        return false;
    }

    internal static bool DressingGround(Vector3 estimate, out Vector3 foot)
    {
        foot = estimate;
        if (!Physics.Raycast(estimate + Vector3.up * .34f, Vector3.down, out var hit, .62f, ~0,
                QueryTriggerInteraction.Ignore) || hit.normal.y < .87f)
            return false;
        foot.y = hit.point.y + .008f;
        return true;
    }

    internal static bool DressingCapsuleBlocked(Vector3 feet) =>
        Physics.CheckCapsule(feet + Vector3.up * .31f, feet + Vector3.up * 1.53f, .29f, ~0, QueryTriggerInteraction.Ignore);

    static void BuildPocketFixture(Transform fitting, DressingMaterials m, int kind, string label, Vector3 size)
    {
        float half = size.x * .47f;
        if (kind == 0)
        {
            CounterBase(fitting, m, new(size.x - .04f, .95f, size.z - .07f), m.Green, m.Steel);
            for (int bin = -1; bin <= 1; bin++)
            {
                MerchBox("sorted waste hatch rubber lip", new(bin * .48f, .982f, -.03f), new(.33f, .062f, .25f), m.Rubber, fitting);
                MerchBox("colour panel for separated waste", new(bin * .48f, .71f, -.38f),
                    new(.26f, .10f, .015f), bin == 0 ? m.Powder : bin < 0 ? m.Steel : m.DarkOak, fitting);
            }
            return;
        }
        if (kind == 1)
        {
            if (label.StartsWith("2F", StringComparison.Ordinal))
            {
                float top = 1.67f;
                foreach (float x in new[] { -.75f, .75f })
                {
                    MerchBox("returned garment rail foot", new(x, .097f, 0), new(.08f, .19f, .71f), m.Frame, fitting, true);
                    RailSegment("reception trolley upright", new(x, .15f, 0), new(x, top, 0), .026f, m.Steel, fitting);
                }
                RailSegment("return clothes top rail", new(-.75f, top, 0), new(.75f, top, 0), .022f, m.Steel, fitting);
                for (int i = 0; i < 5; i++)
                {
                    var neck = new Vector3(-.51f + i * .225f, top - .15f, .028f);
                    var yaw = Quaternion.Euler(0, 67 + i * 13, 0);
                    HandmadeProp("customer clothing left on return rail", LaundryGarment(i % 3), neck,
                        Vector3.one * (.85f + .035f * i), GarmentCloth(i % 3, i % 4), fitting).transform.rotation = yaw;
                    RailSegment("empty space below return hanger hook", neck + Vector3.up * .064f,
                        neck + new Vector3(0,.154f,-.028f), .006f, m.Steel, fitting);
                }
                return;
            }
            OpenRetailTable("laundry waiting claim bench", Vector3.zero, new(size.x-.09f,size.z-.08f), .77f, m.DarkOak);
            FoldCollection(fitting, m, new(-.46f,.772f,.01f), 0, 2, 4, -9);
            FoldCollection(fitting, m, new(.19f,.772f,.08f), 2, 2, 1, 6);
            Carton(fitting, m, new(.65f,.773f,-.04f),new(.29f,.27f,.37f),-11);
            return;
        }
        if (kind == 4)
        {
            OpenRetailTable("butchery stainless rewrapping table", Vector3.zero, new(size.x-.08f,size.z-.09f), .884f, m.Steel);
            MerchBox("sealed food-grade cutting board", new(-.49f,.906f,.025f), new(.68f,.043f,.42f), m.Tray, fitting);
            var scale = new Vector3(.52f,.914f,.09f);
            MerchBox("weighing platform with rubber foot", scale, new(.455f,.052f,.38f), m.Rubber, fitting);
            MerchBox("sanitizable scale pan", scale + Vector3.up*.043f, new(.403f,.036f,.344f), m.Steel, fitting);
            MerchBox("digital scale rear terminal", scale + new Vector3(.12f,.16f,.167f), new(.18f,.15f,.043f), m.Powder, fitting);
            for (int i = 0; i < 5; i++)
                HandmadeProp("nested food service tray", ProduceShell(false,false), new(.19f,.24f+.017f*i,.005f),
                    new(.50f,.05f,.38f),m.Tray,fitting);
            return;
        }

        for (int side = -1; side <= 1; side += 2)
        {
            foreach (int depth in new[] { -1, 1 })
            {
                float x = side * (half - .065f), z = depth * .29f;
                RailSegment("stock trolley folded frame upright", new(x,.125f,z), new(x,kind == 2 ? 1.11f : 1.40f,z), .022f, m.Steel, fitting);
                var roller = Decor("stock trolley rubber wheel", PrimitiveType.Cylinder, new(x,.077f,z), new(.118f,.027f,.118f),m.Rubber,fitting);
                roller.transform.rotation = Quaternion.Euler(0,0,90);
            }
        }
        foreach (float y in kind == 2 ? new[] { .20f, .57f, .94f } : new[] { .19f, .66f, 1.13f })
        {
            MerchBox("washable trolley drip shelf", new(0,y,0), new(size.x-.16f,.041f,size.z-.14f), m.Steel, fitting, true);
            foreach (float z in new[] { -.30f,.30f })
                RailSegment("pressed and rolled trolley rim", new(-half+.05f,y+.053f,z),new(half-.05f,y+.053f,z),.015f,m.Steel,fitting);
        }
        if (kind == 2)
        {
            for (int tray = 0; tray < 7; tray++)
                HandmadeProp("nested washable return tray", ProduceShell(false,false), new(-.28f,.963f+tray*.016f,-.007f),
                    new(.57f,.052f,.414f), m.Tray, fitting);
            MerchBox("food trolley washable bin",new(.38f,.73f,.08f),new(.46f,.29f,.48f),m.Green,fitting);
        }
        else
        {
            Carton(fitting,m,new(-half*.48f,.213f,.025f),new(.53f,.35f,.44f),-9);
            Carton(fitting,m,new(half*.46f,.683f,-.05f),new(.42f,.38f,.43f),7);
            Carton(fitting,m,new(-half*.43f,1.153f,.012f),new(.38f,.26f,.44f),-5);
        }
    }

    static void Carton(Transform parent, DressingMaterials m, Vector3 feet, Vector3 size, float yaw)
    {
        var bundle = NewDressingGroup("shipping carton with tape and stock label", parent);
        bundle.position = feet;
        MerchBox("compressed corrugated parcel walls", feet + Vector3.up * (size.y * .5f), size, m.Paper, bundle);
        MerchBox("brown carton spine tape", feet + new Vector3(0,size.y+.0015f,0), new(.057f,.003f,size.z+.003f), m.DarkOak, bundle);
        var slip = MerchBox("thermal dispatch label", feet + new Vector3(size.x*.21f,size.y*.66f,-size.z*.5f-.0015f),
            new(.132f,.071f,.003f), m.Ticket, bundle);
        for (int i=0; i<11; i++)
            if ((i * 11 + 3) % 7 < 5)
                MerchBox("packing barcode ink", slip.transform.position + new Vector3(-.045f + i*.008f,-.011f,-.002f),
                    new(i%3==0?.004f:.0025f,.021f,.0015f), m.Frame, bundle);
        bundle.rotation = Quaternion.Euler(0,yaw,0);
    }
}
