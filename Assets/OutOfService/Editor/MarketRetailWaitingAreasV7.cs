using System.Linq;
using OutOfService;
using UnityEngine;

public static partial class MarketPrototypeBuilderV7
{
    const string RetailWaitingAreas = "Market fitting and concourse fitout";

    internal static void FitRetailWaitingAreas(Transform market)
    {
        if (market.Find(RetailWaitingAreas)) return;
        var dressing = market.Find(DepartmentDressing);
        var mirrors = market.Find(FittingMirrors);
        var hiding = dressing ? dressing.Find(DressingHideGroup) : null;
        if (!mirrors || !hiding) return;

        AlignConcourseFixtures(market);
        var layout = NewDressingGroup(RetailWaitingAreas, market);
        var m = new DressingMaterials();
        foreach (Transform mirror in mirrors)
        {
            var room = hiding.Find(mirror.name);
            if (room) FitChangingRoomWaitingArea(market, layout, room, mirror, m);
        }

        var b1 = new[] { new Vector3(-7.8f,-5,-31.8f), new(-7.7f,-5,-33.23f), new(-5.38f,-5,-32.1f) };
        FitWaitingBench(layout, "B1 몰 남측 벽면 대기석", b1, 180, true, m);

        var packing = new[] { new Vector3(-19.1f,0,24.9f), new(-20.8f,0,24.6f), new(-18.9f,0,26.17f) };
        var size = new Vector3(1.75f, 1.30f, .67f);
        if (FindDressingPocket(packing, size, Quaternion.identity, false, out var table))
        {
            var placed = DressAt("1F 신선식품 진열 끝 포장대", layout, table, Quaternion.identity,
                group => BuildFreshPackingCounter(group, market, m));
            MergeMapStock(placed, "fresh_food_bag_station");
            Debug.Log($"Fitted fresh food bag counter at {table:F2}.");
        }
        else Debug.LogWarning("No clear position for the fresh food bag counter.");

        if (market.TryGetComponent<MarketWestSlabVisibility>(out var slab))
        {
            slab.staticStock = slab.staticStock.Concat(layout.GetComponentsInChildren<Renderer>()).ToArray();
            slab.staticLights = slab.staticLights.Concat(layout.GetComponentsInChildren<Light>()).ToArray();
        }
    }

    static void AlignConcourseFixtures(Transform market)
    {
        var sector = market.GetComponentsInChildren<Transform>(true).Where(node => IsRetailStockSector(node)).ToArray();
        var florist = market.Find("B1 florist concourse pop up");
        if (florist && florist.position.x < 4.97f)
            RelocateRetailFixture(florist, new(.83f,0,-.05f), sector, new(.66f,0,.37f), new(.62f,0,-.52f));

        // This single loose cart sits ahead of the nested row on the exit side.
        var cart = market.GetComponentsInChildren<Transform>(true).FirstOrDefault(node =>
            node.name == "compact moulded shopping cart" && Vector2.Distance(
                new(node.position.x,node.position.z), new(-22.90f,-39.70f)) < .25f);
        if (cart)
            RelocateRetailFixture(cart, new(.13f,0,-1.04f), sector, new(.02f,0,-.83f), new(1.56f,0,-.97f));
    }

    static void FitChangingRoomWaitingArea(Transform market, Transform layout, Transform room, Transform mirror, DressingMaterials m)
    {
        bool casual = room.name == CasualCurtainSite;
        var powder = casual ? m.Green : m.Powder;
        var upholstery = ProductFinish(casual ? "casual fitting twill" : "fitting waiting linen",
            casual ? new(.27f,.32f,.32f) : new(.49f,.40f,.33f), .23f, "Fabric");
        var floor = ProductFinish(casual ? "fitting graphite floor runner" : "fitting taupe woven floor runner",
            casual ? new(.27f,.30f,.30f) : new(.39f,.33f,.27f), .19f, "Fabric");
        var mirrorWall = DressAt(room.name + " 거울 주변", layout, mirror.position, mirror.rotation, group =>
        {
            foreach (float side in new[] { -.427f, .427f })
            {
                MerchBox("mirror alcove shallow backing wing", new(side,1.071f,.012f), new(.19f,2.04f,.057f), powder, group);
                if (casual)
                    RailSegment("aluminium edge of mirror laminate panel", new(side,.11f,-.021f),
                        new(side,2.035f,-.021f), .013f, m.Steel, group);
                else
                    for (int slat=0; slat<4; slat++)
                        MerchBox("oiled oak narrow reveal", new(side+(slat-1.5f)*.038f,1.071f,-.023f),
                            new(.020f,1.94f,.019f), m.Ash, group);
            }
            MerchBox("floor runner low woven backing", new(0,.005f,-.78f), new(1.08f,.010f,1.20f), floor, group);
            foreach (float x in new[] { -.51f,.51f })
                MerchBox("bound edge of textile runner", new(x,.010f,-.78f), new(.018f,.006f,1.18f), upholstery, group);
            MerchBox("recessed mirror foot guard", new(0,.084f,-.014f), new(1.01f,.083f,.047f), m.Frame, group);
            AddAislePractical(group, "fitting room mirror hood", new(0,2.24f,-.235f), new(0,1.17f,-.45f),
                .91f, casual ? new(.89f,.94f,1f) : new(1f,.86f,.71f), 3.6f, 3.35f, 72f, m.Frame, m.Steel);
        });
        MergeMapStock(mirrorWall, casual ? "casual_fitting_mirror" : "fashion_fitting_mirror");

        var entry = DressAt(room.name + " 출입구", layout, room.position, room.rotation, group =>
        {
            MerchBox("fitting room entrance number beam", new(0,2.265f,-.62f), new(1.53f,.16f,.104f), powder, group);
            MerchBox("flush fitting room number inset", new(-.553f,2.267f,-.677f),
                new(.16f,.085f,.013f), casual ? m.Powder : m.DarkOak, group);
            MarketLocalLetter(group, market, casual ? "02" : "01", new(-.553f,2.267f,-.686f), 0f, .049f,
                casual ? new(.16f,.20f,.21f) : new(.83f,.79f,.66f));
            MarketLocalLetter(group, market, "FITTING ROOM", new(.18f,2.263f,-.678f), 0f, .046f,
                casual ? new(.87f,.89f,.86f) : new(.17f,.20f,.18f));
            MerchBox("side return instruction backing", new(.735f,1.56f,-.66f), new(.164f,.198f,.023f), m.Frame, group);
            MarketLocalLetter(group, market, "시착 안내", new(.735f,1.591f,-.678f), 0f, .024f, new(.84f,.83f,.77f));
            MarketLocalLetter(group, market, "3벌까지", new(.735f,1.535f,-.678f), 0f, .021f, new(.75f,.76f,.67f));
            MerchBox("short fitting room coat-hook backing", new(-.77f,1.70f,.32f), new(.039f,.095f,.36f), m.Ash, group);
            foreach (float z in new[] { .22f,.42f })
                RailSegment("rounded fitting room bag hook", new(-.75f,1.685f,z), new(-.679f,1.728f,z), .013f, m.Steel, group);
        });
        MergeMapStock(entry, casual ? "casual_fitting_entry" : "fashion_fitting_entry");

        var candidates = casual
            ? new[] { new Vector3(-45.28f,5,-15.15f), new(-45.48f,5,-17.10f), room.TransformPoint(new(-1.62f,0,.45f)) }
            : new[] { new Vector3(-31.4f,5,26.08f), new(-30.0f,5,26.55f), room.TransformPoint(new(1.82f,0,1.04f)) };
        FitWaitingBench(layout, room.name + " 대기석", candidates, casual ? 90 : 0, false, m, upholstery);
    }

    static void FitWaitingBench(Transform layout, string name, Vector3[] candidates, float yaw, bool concourse,
        DressingMaterials m, Material upholstery = null)
    {
        float width = concourse ? 1.31f : 1.14f;
        var rotation = Quaternion.Euler(0,yaw,0);
        if (!FindDressingPocket(candidates, new(width,.91f,.51f), rotation, false, out var location))
        {
            Debug.LogWarning($"No clear position for waiting furniture: {name}");
            return;
        }

        var fitting = DressAt(name, layout, location, rotation, group =>
        {
            MerchBox("upholstered waiting seat with eased corners", new(0,.441f,0),
                new(width,.112f,.49f), upholstery ? upholstery : m.Green, group, true);
            MerchBox("recessed waiting seat saddle", new(0,.372f,.005f), new(width-.10f,.058f,.39f), m.DarkOak, group);
            foreach (float x in new[] { -.405f,.405f })
            {
                foreach (float depth in new[] { -.172f,.172f })
                    RailSegment("splayed steel bench leg", new(x*1.06f,.018f,depth*1.13f), new(x,.372f,depth), .024f, m.Frame, group);
                RailSegment("bench cross brace", new(x,.13f,-.177f), new(x,.13f,.177f), .012f, m.Steel, group);
            }
            if (concourse)
                MerchBox("communal bench upholstered back cushion", new(0,.67f,.215f), new(width-.07f,.32f,.078f), m.Green, group, true);
        });
        MergeMapStock(fitting, concourse ? "mall_waiting_bench" : "fitting_seat_" + yaw);
        Physics.SyncTransforms();
        Debug.Log($"Fitted {name} at {location:F2}.");
    }

    static void BuildFreshPackingCounter(Transform group, Transform market, DressingMaterials m)
    {
        CounterBase(group,m,new(1.69f,.87f,.63f),m.Green,m.Steel);
        MerchBox("folded paper bag organiser", new(-.46f,.96f,.067f), new(.56f,.18f,.39f), m.Powder, group);
        for (int i=0; i<3; i++)
        {
            var bag = MerchBox("flat paper grocery bag with folded gusset", new(-.45f,.969f+i*.009f,.055f),
                new(.44f,.009f,.30f), m.Paper, group);
            bag.transform.rotation = Quaternion.Euler(0, i*2.3f-4f, 0);
        }
        MerchBox("bag station counter inset", new(.44f,.881f,-.035f), new(.62f,.032f,.43f), m.Rubber, group);
        MerchBox("packing roll end bracket", new(.68f,.963f,.157f), new(.062f,.18f,.071f), m.Steel, group);
        MerchBox("packing roll end bracket", new(.219f,.963f,.157f), new(.062f,.18f,.071f), m.Steel, group);
        RailSegment("paper roll held above the counter", new(.244f,1.002f,.157f), new(.65f,1.002f,.157f), .035f, m.Ticket, group);
        DressingLabel(group,market,m,"봉투 · 포장",new(-.43f,.66f,-.317f),.48f);
    }
}
