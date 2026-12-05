using System.Linq;
using OutOfService;
using UnityEngine;

public static partial class MarketPrototypeBuilderV7
{
    const string LowerFrontage = "B1 and 1F frontage refinement";
    const string BouquetStation = "B1 화원 주문 포장대";
    const string BasketStation = "1F 교차통로 장바구니 보충대";
    const string ButcherLocker = "1F 정육 옆 위생 장비함";

    internal static void FitLowerFrontage(Transform market)
    {
        var group = market.Find(LowerFrontage);
        bool alreadyRefined = group != null;
        if (alreadyRefined && group.Find(BouquetStation) && group.Find(BasketStation)) return;
        if (!group) group = NewDressingGroup(LowerFrontage, market);
        var m = new DressingMaterials();

        if (!group.Find(BouquetStation))
            FitLowerStation(market, group, m, BouquetStation, true, 90,
                new[] { new Vector3(8.35f, -5, 12.28f), new(8.8f, -5, 12.23f), new(9.18f, -5, 12.13f),
                    new(9.18f, -5, 12.8f), new(7.45f, -5, 11.55f), new(8.25f, -5, 7.02f) });
        if (!group.Find(BasketStation))
            FitLowerStation(market, group, m, BasketStation, false, 0,
                new[] { new Vector3(20.6f, 0, 3.05f), new(21.7f, 0, 3.07f), new(20.9f, 0, 3.66f) });

        if (alreadyRefined)
        {
            RefreshLowerSlabStock(market, group, System.Array.Empty<Transform>());
            return;
        }

        var locker = market.Find(DepartmentDressing)?.Find(DressingHideGroup)?.Find(ButcherLocker);
        if (locker && locker.position.x < -42.55f &&
            TryMoveDepartmentFitting(locker,
                new[] { new Vector3(-42.22f, 0, 23.60f), new(-42.18f, 0, 24.55f), new(-42.28f, 0, 23.10f) },
                new(1.45f, 2.18f, 1.23f), true))
        {
            var spot = locker.GetComponent<HideSpot>();
            if (spot && spot.exitPoint && DressingGround(spot.exitPoint.position, out var exit)) spot.exitPoint.position = exit;
            Debug.Log($"Cleared the salad frontage by setting the butcher locker back to {locker.position:F2}.");
        }

        var unchangingTrim = market.GetComponentsInChildren<Transform>(true)
            .Where(t => t.name == "floor-to-ceiling retail side glazing" ||
                t.name == "cart bay steel rear protection and storage")
            .Where(t => t.GetComponentsInChildren<MeshRenderer>().All(r => r.gameObject.layer == 0)).ToArray();
        int removed = 0;
        for (int i = 0; i < unchangingTrim.Length; i++)
        {
            var trim = unchangingTrim[i];
            int before = trim.GetComponentsInChildren<MeshRenderer>().Length;
            MergeMapStock(trim, "lower_frontage_trim_" + i);
            removed += before - trim.GetComponentsInChildren<MeshRenderer>().Length;
        }
        Debug.Log($"Lower frontage materials combined: {removed} fewer static renderers in {unchangingTrim.Length} local fixtures.");

        RefreshLowerSlabStock(market, group, unchangingTrim);
    }

    static void RefreshLowerSlabStock(Transform market, Transform group, Transform[] unchangingTrim)
    {
        if (market.TryGetComponent<MarketWestSlabVisibility>(out var slab))
        {
            slab.staticStock = slab.staticStock.Where(r => r).Concat(group.GetComponentsInChildren<Renderer>())
                .Concat(unchangingTrim.SelectMany(fixture => fixture.GetComponentsInChildren<Renderer>())).Distinct().ToArray();
        }
    }

    static void FitLowerStation(Transform market, Transform parent, DressingMaterials m, string name, bool floral,
        float yaw, Vector3[] candidates)
    {
        var rotation = Quaternion.Euler(0,yaw,0);
        var size = floral ? new Vector3(1.46f,1.27f,.63f) : new Vector3(1.29f,1.13f,.60f);
        if (!FindDressingPocket(candidates,size,rotation,false,out var position))
        {
            Debug.LogWarning($"No clear pocket for {name}.");
            return;
        }

        var fitting = DressAt(name, parent, position, rotation, group =>
        {
            if (floral) BuildBouquetStation(group, market, m);
            else BuildBasketStation(group, market, m);
        });
        MergeMapStock(fitting, floral ? "lower_florist_wrap" : "lower_basket_refill");
        Physics.SyncTransforms();
        Debug.Log($"Fitted {name} at {position:F2}.");
    }

    static void BuildBouquetStation(Transform group, Transform market, DressingMaterials m)
    {
        CounterBase(group,m,new(1.41f,.87f,.59f),m.DarkOak,m.Ash);
        MerchBox("corner of folded wrapping paper", new(-.37f,.887f,-.06f), new(.50f,.026f,.31f), m.Paper, group)
            .transform.rotation = Quaternion.Euler(0,-7,0);
        foreach (float x in new[] { -.08f,.14f,.36f })
        {
            RailSegment("floral kraft or tissue roll", new(x,.986f,.14f), new(x+.15f,.973f,.14f), .044f,
                x < .1f ? m.Paper : m.Ticket, group);
            RailSegment("cardboard core end of florist roll", new(x+.145f,.973f,.14f), new(x+.152f,.973f,.14f), .021f,
                m.DarkOak, group);
        }
        MerchBox("bagged order pickup bin", new(.43f,.965f,-.106f), new(.34f,.18f,.24f), m.Green, group);
        MerchBox("upright unfinished bouquet order wrapper", new(.45f,1.08f,-.088f), new(.19f,.21f,.134f), m.Paper, group)
            .transform.rotation = Quaternion.Euler(-7,12,9);
        DressingLabel(group,market,m,"꽃 포장",new(-.33f,.712f,-.306f),.43f);
    }

    static void BuildBasketStation(Transform group, Transform market, DressingMaterials m)
    {
        MerchBox("basket stand recessed steel plinth", new(0,.082f,.02f), new(1.19f,.17f,.50f), m.Frame, group, true);
        foreach (float x in new[] { -.53f,.53f })
        {
            MerchBox("rolled hand basket stand side", new(x,.45f,.037f), new(.062f,.82f,.50f), m.Steel, group, true);
            RailSegment("folded runner on basket stand", new(x,.171f,-.248f), new(x,.171f,.28f), .012f, m.Frame, group);
        }
        MerchBox("upright aisle basket placard mount", new(0,.77f,.247f), new(1.10f,.37f,.044f), m.Green, group);
        var plastic = ProductFinish("recycled grocery basket red plastic", new(.44f,.105f,.092f), .32f, "Polymer");
        foreach (float side in new[] { -1f,1f })
        {
            int count = side < 0 ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                float x = side * .255f + (i == count-1 ? .016f : 0f);
                float y = .228f + .089f*i;
                HandmadeProp("open moulded hand basket", ProduceShell(false, false), new(x,y,.036f),
                    new(.429f,.184f,.338f), plastic, group);
                RailSegment("basket handle near folded position", new(x-.172f,y+.157f,.135f),
                    new(x+.172f,y+.157f,.147f), .011f, m.Frame, group);
            }
        }
        DressingLabel(group,market,m,"장바구니",new(0,.807f,.207f),.50f);
    }
}
