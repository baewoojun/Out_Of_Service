using System;
using System.Linq;
using LotteWorld.Gameplay;
using OutOfService;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    const string FashionShopGroup = "2F fitted clothing shop fronts";
    const string FashionDisplay = "store clothing display with dressed mannequin";
    const string DisplayRevision = "shop-specific selling fixtures";

    static readonly (string Brand, string Stock, int Style, float Yaw, Vector2[] FittingSites)[] FashionShops =
    {
        ("수임옷방", "셔츠 · 가디건", 0, 0,
            new Vector2[]{new(-36.8f,-28.2f),new(-38.5f,-24.8f),new(-34.1f,-22.2f),new(-43.8f,-22.5f)}),
        ("편한결", "면 티셔츠 · 데일리웨어", 2, 0,
            new Vector2[]{new(-25.8f,-14.9f),new(-22.9f,-24.7f),new(-25.1f,-24.7f),new(-19.7f,-12.3f)}),
        ("결의선", "남성 셔츠 · 치노", 0, 180,
            new Vector2[]{new(-15.4f,-27.5f),new(-11.0f,-25.9f),new(-13.5f,-23.2f),new(-4.8f,-26.0f)}),
        ("콩단추", "아동 티셔츠 · 외투", 2, 90,
            new Vector2[]{new(-35.6f,21.3f),new(-41.9f,17.7f),new(-38.2f,20.5f),new(-45.2f,16.9f)}),
        ("등성이", "아웃도어 · 바람막이", 1, 180,
            new Vector2[]{new(4.8f,-25.7f),new(7.7f,-19.4f),new(12.5f,-23.6f),new(9.9f,-25.0f)})
    };

    internal static void FitFashionShops(Transform market)
    {
        var area = market.Find(FashionShopGroup);
        if (!area) area = NewDressingGroup(FashionShopGroup, market);
        var m = new DressingMaterials();
        BindDressingMaterials(market, m);
        foreach (var shop in FashionShops)
        {
            var existing = area.Find(shop.Brand);
            if (existing)
            {
                var old = existing.Find(FashionDisplay);
                if (old && !old.Find(DisplayRevision))
                {
                    Vector3 position = old.position;
                    Quaternion facing = old.rotation;
                    Object.DestroyImmediate(old.gameObject);
                    DressAt(FashionDisplay, existing, position, facing,
                        stand => DisplayFashionShop(stand,market,m,shop.Brand,shop.Stock,shop.Style));
                    RegisterFashionDisplays(market,existing);
                }
                continue;
            }

            var site = new HideSite(shop.Brand+" 피팅룸","피팅룸",1,1,shop.Yaw,shop.FittingSites);
            var rotation = Quaternion.Euler(0,site.Yaw,0);
            if (!FindDressingPocket(site.Points,FittingCurtainSize,rotation,true,out var fittingAt))
            {
                Debug.LogWarning($"No clear fitting room footprint for {shop.Brand}");
                continue;
            }

            // Keep the fixture facing the same way as its fitting room, with a side aisle between them.
            Vector3[] shifts = { new(2.62f,0,.04f), new(-2.62f,0,.04f), new(3.24f,0,1.02f),
                new(-3.24f,0,1.02f),new(2.78f,0,2.19f),new(-2.78f,0,2.19f),new(0,0,2.70f) };
            Vector3[] displaySites = Array.ConvertAll(shifts, offset => fittingAt + rotation*offset);
            if (!FindDressingPocket(displaySites,new(1.94f,2.12f,1.10f),rotation,false,out var displayAt))
            {
                Debug.LogWarning($"No clear clothing display footprint for {shop.Brand}");
                continue;
            }

            var department = NewDressingGroup(shop.Brand,area);
            var fitting = DressAt(site.Name,department,fittingAt,rotation,
                stand => BuildDepartmentShelter(stand,market,m,site,FittingCurtainSize));
            Physics.SyncTransforms();
            var spot = fitting.GetComponent<HideSpot>();
            if (!DressingGround(spot.exitPoint.position,out var exit) || DressingCapsuleBlocked(exit) ||
                DressingCapsuleBlocked(spot.hidePoint.position))
            {
                Object.DestroyImmediate(department.gameObject);
                Debug.LogWarning($"Fitting room entry or exit is obstructed for {shop.Brand}");
                continue;
            }
            spot.exitPoint.position=exit;

            DressAt(FashionDisplay,department,displayAt,rotation,
                stand => DisplayFashionShop(stand,market,m,shop.Brand,shop.Stock,shop.Style));
            Physics.SyncTransforms();
            if (DressingCapsuleBlocked(spot.exitPoint.position))
                throw new InvalidOperationException($"{shop.Brand} clothing display obstructs the fitting room exit.");
            FitFittingMirror(market,fitting);
            RegisterFashionDisplays(market,department);
            Debug.Log($"2F shop {shop.Brand}: display {displayAt:F2}, usable fitting room {fittingAt:F2}");
        }
        if (area.Find("결의선"))
        {
            foreach (var sign in market.GetComponentsInChildren<TextMesh>(true))
                if (sign.text == "남성의류" && sign.transform.position.y > 5)
                    Object.DestroyImmediate(sign.gameObject);
        }
    }

    static void RegisterFashionDisplays(Transform market, Transform department)
    {
        if(market.TryGetComponent<MarketWestSlabVisibility>(out var slab))
            slab.staticStock=slab.staticStock.Where(r=>r).Concat(department.GetComponentsInChildren<Renderer>()
                .Where(r=>!r.GetComponentInParent<LWHideSpotVisual>())).Distinct().ToArray();
    }

    static void DisplayFashionShop(Transform display, Transform market, DressingMaterials m, string brand, string stock, int style)
    {
        bool kids = brand=="콩단추";
        var accent = brand switch
        {
            "수임옷방" => m.DarkOak,
            "결의선" => m.Denim,
            "등성이" => m.Green,
            "콩단추" => m.Powder,
            _ => m.Ash
        };
        bool outdoor = brand=="등성이";
        bool shirts = brand=="결의선";
        bool basics = brand=="편한결";
        float baseHeight = brand=="수임옷방" ? .34f : outdoor ? .15f : .23f;
        float hanger = kids ? 1.33f : outdoor ? 1.63f : basics ? 1.43f : 1.53f;
        float fascia = kids ? 1.76f : 1.99f;
        var stockTop=baseHeight+.024f;
        MerchBox("clothing rail plinth",new(0,baseHeight*.5f,0),new(1.94f,baseHeight,1.08f),accent,display,true);
        MerchBox("clothing display hardwood cap",new(0,baseHeight+.012f,0),new(1.92f,.024f,1.04f),m.Ash,display);
        foreach (float end in new[]{-.88f,.88f})
            RailSegment("bolted freestanding clothes rail upright",new(end,stockTop,.34f),new(end,fascia,.34f),.041f,m.Frame,display);
        RailSegment("threaded merchandise rail",new(-.829f,hanger+.16f,.22f),new(.18f,hanger+.16f,.22f),.032f,m.Steel,display);
        foreach(float x in new[]{-.80f,.16f})
            RailSegment("rail tie to back upright",new(x,hanger+.16f,.34f),new(x,hanger+.16f,.22f),.027f,m.Frame,display);

        for(int index=0;index<4;index++)
        {
            float scale=(kids?.72f:.88f)+(index%2)*.022f;
            var neck=new Vector3(-.73f+.24f*index,hanger,.22f);
            var turn=Quaternion.Euler(0,(index-1.7f)*13f,0);
            int garment = index==3?(style+1)%3:style;
            var item=HandmadeProp("cut and sewn retail garment on hanger",LaundryGarment(garment),neck,Vector3.one*scale,
                GarmentCloth(garment,index%3),display);
            item.transform.rotation=turn;
            GarmentDetails(neck,turn,scale,garment,display);
            RailSegment("shoulder hanger left",neck+Vector3.up*.050f,neck+turn*new Vector3(-.19f,-.034f,0),.009f,m.Frame,display);
            RailSegment("shoulder hanger right",neck+Vector3.up*.050f,neck+turn*new Vector3(.19f,-.034f,0),.009f,m.Frame,display);
            RailSegment("hanger metal hook",neck+Vector3.up*.050f,neck+Vector3.up*.163f,.007f,m.Steel,display);
        }
        if (shirts)
        {
            MerchBox("menswear shirt drawer casework",new(-.45f,stockTop+.163f,-.27f),new(.90f,.326f,.44f),m.DarkOak,display);
            foreach (float y in new[]{.083f,.231f})
            {
                MerchBox("inset shirt drawer face",new(-.45f,stockTop+y,-.501f),new(.85f,.127f,.029f),m.Denim,display);
                RailSegment("shirt drawer flush pull",new(-.51f,stockTop+y,-.521f),new(-.39f,stockTop+y,-.521f),.011f,m.Steel,display);
            }
            FoldedClothStack(new(-.60f,stockTop+.328f,-.27f),style,0,display);
            FoldedClothStack(new(-.19f,stockTop+.328f,-.27f),style,1,display);
        }
        else
        {
            if (outdoor)
            {
                MerchBox("outdoor wire feature shelf",new(-.42f,stockTop+.147f,-.25f),new(.91f,.028f,.47f),m.Frame,display);
                foreach(float x in new[]{-.85f,-.01f})
                    MerchBox("outdoor low display shelf bracket",new(x,stockTop+.08f,-.25f),new(.032f,.16f,.46f),m.Frame,display);
                FoldedClothStack(new(-.61f,stockTop+.163f,-.26f),style,0,display);
                FoldedClothStack(new(-.22f,stockTop+.163f,-.24f),(style+1)%3,1,display);
            }
            else
            {
                float rise = basics ? .16f : kids ? .09f : .12f;
                float length = kids ? .34f : .46f;
                MerchBox("terraced folded clothing display",new(-.55f,stockTop+rise*.5f,-.31f),
                    new(length,rise,.37f),accent,display);
                FoldedClothStack(new(-.55f,stockTop+rise,-.31f),style,0,display);
                FoldedClothStack(new(-.09f,stockTop,-.28f),(style+1)%3,1,display);
            }
        }
        FitRetailMannequin(display,new(.58f,stockTop,-.16f),style,kids,outdoor,m);
        var sign = new Vector3(0,fascia,.34f);
        MerchBox("fashion shop fitted brand fascia",sign,new(1.94f,.27f,.07f),accent,display);
        var ink=brand=="콩단추"?new Color(.16f,.18f,.17f):new Color(.94f,.92f,.85f);
        MarketLocalLetter(display,market,brand,sign+new Vector3(0,.043f,-.041f),0,.131f,ink);
        MarketLocalLetter(display,market,stock,sign+new Vector3(0,-.067f,-.041f),0,.065f,ink);
        NewDressingGroup(DisplayRevision,display);
    }

    static void FitRetailMannequin(Transform display, Vector3 at, int style, bool kids, bool outdoor, DressingMaterials m)
    {
        var figure=NewDressingGroup("dressed shop mannequin with floor stand",display);
        float scale=kids?.73f:1f;
        var body=ProductFinish("powder matte display mannequin ivory",new(.71f,.70f,.63f),.31f,"Polymer");
        MerchBox("steel mannequin stand plate",at+Vector3.up*.019f,new(.43f,.038f,.305f),m.Steel,figure);

        var trousers=TurnedPackageMesh("shop_mannequin_tailored_tapered_leg",
            new[]{0f,.10f,.42f,.67f,.92f,1f},new[]{.34f,.38f,.42f,.44f,.56f,.58f});
        foreach(float side in new[]{-1f,1f})
        {
            Vector3 foot=at+new Vector3(side*.087f*scale,.044f,-.018f*side);
            MerchBox("shoe on mannequin plinth",foot+new Vector3(0,.036f,-.038f),
                new Vector3(.103f,.068f,.213f)*scale,m.Rubber,figure);
            var leg=HandmadeProp("tapered stitched mannequin trousers",trousers,foot+Vector3.up*(.061f*scale),
                new Vector3(.142f,.79f,.15f)*scale,outdoor?m.Green:m.Denim,figure);
            leg.transform.rotation=Quaternion.Euler(0,side*9,side*-1.7f);
        }
        var neck=at+new Vector3(.008f,1.38f*scale,0);
        var garment=HandmadeProp("dressed mannequin shaped cloth jacket",LaundryGarment(style),neck,
            Vector3.one*scale,GarmentCloth(style,2),figure);
        GarmentDetails(neck,garment.transform.rotation,scale,style,figure);
        var head=TurnedPackageMesh("window_mannequin_oval_head",
            new[]{0f,.07f,.20f,.38f,.61f,.81f,.95f,1f},new[]{.22f,.32f,.42f,.48f,.49f,.42f,.25f,0f});
        HandmadeProp("cast mannequin head and neck",head,neck+Vector3.up*(.016f*scale),new Vector3(.185f,.261f,.171f)*scale,
            body,figure);
        foreach(float side in new[]{-1f,1f})
            Decor("mannequin cuff display hand",PrimitiveType.Capsule,neck+new Vector3(side*.35f,-(style==2?.40f:.69f),-.019f)*scale,
                new Vector3(.067f,.078f,.050f)*scale,body,figure).transform.rotation=Quaternion.Euler(0,side*8,side*-14);
    }

    internal static void FitPublicRestroomEntrances(Transform market)
    {
        FitBasementRestroom(market);
        foreach (string level in new[]{"1F","2F"})
        {
            var suite = market.Find(level+" public restroom suite");
            if (!suite || suite.Find("Two public restroom entrances")) continue;
            var third = suite.Find(level+" public washroom entrance 2");
            var wallSample=suite.Cast<Transform>().FirstOrDefault(t=>t.name=="restroom privacy entrance wing");
            if (!third || !wallSample || !wallSample.TryGetComponent<MeshRenderer>(out var wallRenderer))
                continue;

            var update=NewDressingGroup("Two public restroom entrances",suite);
            var material=wallRenderer.sharedMaterial;
            Transform Create(string title,Vector3 local,Vector3 dimensions, Material surface,bool collision=true)
            {
                var part=MerchBox(title,suite.TransformPoint(local),dimensions,surface,update,collision).transform;
                part.rotation=suite.rotation;
                return part;
            }

            Object.DestroyImmediate(third.gameObject);
            foreach (var t in suite.Cast<Transform>().ToArray())
            {
                if (t.name==level+" public washroom entrance 2 fixed jamb" ||
                    t.TryGetComponent<TextMesh>(out var label) && label.text=="가족 화장실")
                    Object.DestroyImmediate(t.gameObject);
                else if (t.name=="restroom gender division" && t.localPosition.x>0)
                {
                    Create("privacy return at mens restroom entrance",new(2.10f,1.85f,2.78f),new(.14f,3.70f,.96f),material);
                    Create("restroom back cubicle divider",new(2.10f,1.85f,6.94f),new(.14f,3.70f,3.32f),material);
                    Object.DestroyImmediate(t.gameObject);
                }
                else if (t.name=="restroom tile side wall" && Mathf.Abs(t.localPosition.x-2.10f)<.18f)
                    Object.DestroyImmediate(t.gameObject);
            }
            Create("continuous finished wall at removed third portal",new(4.20f,1.85f,2.3f),new(1.43f,3.70f,.14f),material);
            var laminate=ProductFinish("toilet cubicle neutral compact laminate",new(.42f,.47f,.45f),.32f,"Enamel");
            Create("wide accessible WC privacy panel",new(3.29f,1.16f,6.36f),new(2.39f,2.14f,.055f),laminate);
            var p=Create("outward-swing accessible cubicle hinge post",new(5.76f,1.08f,6.36f),
                new(.05f,2.15f,.064f),laminate);
            var door=new GameObject("Accessible stall door within men's restroom");
            door.transform.SetParent(update,false);
            door.transform.SetPositionAndRotation(p.position-Vector3.up*1.08f,suite.rotation);
            door.AddComponent<MarketSwingDoor>().openAngle=-94f;
            var slab=MerchBox("accessible stall moving door leaf",suite.TransformPoint(new(5.12f,1.10f,6.36f)),
                new(1.23f,2.04f,.048f),laminate,door.transform,true);
            slab.transform.rotation=suite.rotation;
            var bolt=suite.TransformPoint(new(4.67f,1.03f,6.36f));
            var chrome=PrepSteel();
            foreach(float face in new[]{-1f,1f})
            {
                var hand=bolt+suite.forward*(face*.061f);
                RailSegment("accessible door fixed pull lever",hand-suite.right*.055f,hand+suite.right*.055f,.022f,chrome,door.transform);
            }
            for(int room=0;room<2;room++)
            {
                float x=-4.20f+room*4.20f;
                var colour=room==0?new Color(.43f,.26f,.24f):new Color(.22f,.35f,.41f);
                var plate=ProductFinish(room==0?"women restroom wayfinding enamel":"men restroom wayfinding enamel",colour,.38f,"Enamel");
                Create("restroom portal wayfinding plate",new(x,2.75f,2.185f),new(1.66f,.35f,.04f),plate,false);
                foreach(var old in suite.GetComponentsInChildren<TextMesh>(true))
                    if(old.transform.parent==suite && old.text==(room==0?"여자 화장실":"남자 화장실"))
                        Object.DestroyImmediate(old.gameObject);
                MarketLocalLetter(update,market,room==0?"여자 화장실":"남자 화장실",
                    suite.TransformPoint(new(x,2.75f,2.160f)),suite.eulerAngles.y,.147f,new(.95f,.94f,.87f));
            }
        }
    }

    static void FitBasementRestroom(Transform market)
    {
        var suite=market.Find("B1 tenant - 화장실");
        const string marker="B1 restroom privacy and men's sanitary fixtures";
        if (!suite || suite.Find(marker)) return;
        var update=NewDressingGroup(marker,suite);
        var chrome=PrepSteel();
        var finish=RetailSurface("sanitary porcelain glaze",new(.79f,.82f,.80f),0,.61f);
        foreach(float z in new[]{4.11f,4.91f})
        {
            Vector3 p=suite.TransformPoint(new(6.70f,.57f,z));
            var bowl=HandmadeProp("B1 male wall urinal ceramic basin",SanitaryBasin(),p,new(.37f,.23f,.43f),finish,update);
            bowl.transform.rotation=suite.rotation*Quaternion.Euler(0,90,0);
            var back=MerchBox("B1 wall urinal sanitary backplate",suite.TransformPoint(new(6.82f,.92f,z)),
                new(.16f,.54f,.365f),finish,update);
            back.transform.rotation=suite.rotation;
            RailSegment("B1 urinal attached flush pipe",suite.TransformPoint(new(6.83f,1.11f,z)),
                suite.TransformPoint(new(6.83f,1.32f,z)),.024f,chrome,update);
        }
        var privacy=ProductFinish("B1 washroom compact laminate screen",new(.42f,.49f,.45f),.29f,"Enamel");
        MerchBox("B1 urinal divider fixed to the side wall",suite.TransformPoint(new(6.64f,1.06f,4.51f)),
            new(.54f,1.10f,.056f),privacy,update,true).transform.rotation=suite.rotation;
        foreach (var old in suite.GetComponentsInChildren<TextMesh>(true))
            if (old.transform.parent==suite && (old.text=="여자 화장실" || old.text=="남자 화장실"))
                Object.DestroyImmediate(old.gameObject);
        foreach (float side in new[]{-1f,1f})
        {
            Material ink=ProductFinish(side<0?"B1 women restroom enamel sign":"B1 men restroom enamel sign",
                side<0?new(.43f,.26f,.24f):new(.22f,.35f,.41f),.36f,"Enamel");
            MerchBox("B1 restroom sign surface bolted to privacy wall",suite.TransformPoint(new(side*2.47f,2.71f,2.892f)),
                new(1.70f,.36f,.063f),ink,update).transform.rotation=suite.rotation;
            MarketLocalLetter(update,market,side<0?"← 여자 화장실":"남자 화장실 →",
                suite.TransformPoint(new(side*2.47f,2.71f,2.852f)),suite.eulerAngles.y,.142f,new(.95f,.94f,.87f));
        }
    }
}
