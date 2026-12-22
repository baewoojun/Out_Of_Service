using System;
using System.Linq;
using OutOfService;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    internal const string EastRetailWork = "East landing and hardware retail fixtures";
    const string FittedSoffit = "Escalator opening soffit return";
    const string NewelMount = "Bolted escalator direction display bracket";

    [MenuItem("Out Of Service/Market/Fit Escalator and Retail Zones")]
    public static void SaveEscalatorAndRetailZones()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        var scene = EditorSceneManager.OpenScene(MarketMapOnlyV7.Source);
        var market = scene.GetRootGameObjects().Single(obj => obj.GetComponent<MarketDetailVisibility>()).transform;
        ApplyEscalatorAndRetailZones(market);
        FitPublicRestroomEntrances(market);
        ApplyMarketDepartmentDressing(market);
        FitFashionShops(market);
        FitBasementShopLayout(market);
        ClearMarketOpenings(market);
        EnsurePlayablePausePrefab(scene);
        VerifyRetailZoneClearances(market);
        VerifyAtrium(market);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the market fixture update.");
        AssetDatabase.SaveAssets();
    }

    internal static void ApplyEscalatorAndRetailZones(Transform market)
    {
        FitEscalatorSoffits(market);
        MountEscalatorDirectionDisplays(market);
        if (market.Find(EastRetailWork))
            return;

        var group = NewDressingGroup(EastRetailWork, market);
        var steel = ProductFinish("brushed retail fixture steel", new(.33f,.36f,.36f), .32f, "Steel");
        var charcoal = ProductFinish("charcoal moulded fixture shell", new(.16f,.19f,.19f), .43f, "Polymer");
        var wood = OakVeneer(new(.46f,.37f,.28f));
        FitTravelAccessoryCounter(group, market, wood, steel, charcoal);
        FitHardwareStock(group, market, steel, charcoal);
        if (market.TryGetComponent<MarketWestSlabVisibility>(out var visibility))
            visibility.staticStock=visibility.staticStock.Where(r=>r).Concat(group.GetComponentsInChildren<Renderer>()).ToArray();
    }

    static void VerifyRetailZoneClearances(Transform market)
    {
        Physics.SyncTransforms();
        var lanes=market.GetComponentsInChildren<MarketEscalator>(true);
        if (lanes.Length!=4)
            throw new InvalidOperationException("The market should have four escalator lanes between its three floors.");
        var trim=market.Cast<Transform>().Where(t=>t.name is "plain slab soffit" or FittedSoffit)
            .Select(t=>t.GetComponent<Renderer>()).Where(r=>r).Select(r=>r.bounds).ToArray();
        foreach (var lane in lanes)
        {
            var p=lane.transform.position;
            var brackets=lane.transform.parent.Cast<Transform>().Count(t=>t.name.StartsWith(NewelMount,StringComparison.Ordinal));
            if (brackets!=2)
                throw new InvalidOperationException("Both ends of every escalator lane need a mounted sign.");
            for (var z=-4.5f; z<=4.5f; z+=.5f)
            {
                Vector3 headClearance=p+new Vector3(0,4.597f,z);
                if (trim.Any(b=>b.Contains(headClearance)))
                    throw new InvalidOperationException($"A closed soffit overlaps an escalator opening at {headClearance:F2}.");
                var foot=p+new Vector3(0,EscalatorRise(z),z);
                if (Physics.CheckCapsule(foot+Vector3.up*.42f,foot+Vector3.up*1.52f,.26f,~0,QueryTriggerInteraction.Ignore))
                    throw new InvalidOperationException($"Escalator walking clearance is obstructed at {foot:F2}.");
            }
        }

        var shops=market.Find(FashionShopGroup);
        int fittings=0;
        foreach(var shop in shops.Cast<Transform>())
        {
            var spot=shop.GetComponentInChildren<HideSpot>(true);
            if (!spot || DressingCapsuleBlocked(spot.exitPoint.position) || DressingCapsuleBlocked(spot.hidePoint.position))
                throw new InvalidOperationException($"The fitting room can't be entered and exited safely at {shop.name}.");
            fittings++;
        }
        if (fittings!=FashionShops.Length)
            throw new InvalidOperationException($"The clothing floor has {fittings} fitting rooms for {FashionShops.Length} shops.");
        Debug.Log($"Verified four open escalator lanes, eight supported direction panels, and {fittings} fitting room entry/exit points.");
    }

    static void FitEscalatorSoffits(Transform market)
    {
        float west = EscalatorBankCenter - EscalatorOpeningHalfWidth;
        float east = EscalatorBankCenter + EscalatorOpeningHalfWidth;
        const float front = -5f;
        foreach (var panel in market.Cast<Transform>().Where(t => t.name == "plain slab soffit").ToArray())
        {
            if (!panel.TryGetComponent<MeshRenderer>(out var renderer))
                continue;
            Bounds bounds = renderer.bounds;
            bool aboveBasement = Mathf.Abs(bounds.center.y + .403f) < .018f;
            bool aboveGround = Mathf.Abs(bounds.center.y - 4.597f) < .018f;
            if (!aboveBasement && !aboveGround)
                continue;
            float rear = aboveBasement && market.Find("B1 down escalator exposed upper comb") ? 5.51f : 5f;
            Vector3 lo = bounds.min, hi = bounds.max;
            float left = Mathf.Max(west, lo.x), right = Mathf.Min(east, hi.x);
            float near = Mathf.Max(front, lo.z), far = Mathf.Min(rear, hi.z);
            if (right - left <= .003f || far - near <= .003f)
                continue;

            Material material = renderer.sharedMaterial;
            AddPanel(lo.x, left, lo.z, hi.z);
            AddPanel(right, hi.x, lo.z, hi.z);
            AddPanel(left, right, lo.z, near);
            AddPanel(left, right, far, hi.z);
            Object.DestroyImmediate(panel.gameObject);

            void AddPanel(float x0, float x1, float z0, float z1)
            {
                if (x1 - x0 <= .003f || z1 - z0 <= .003f)
                    return;
                Decor(FittedSoffit, PrimitiveType.Cube, new((x0+x1)*.5f, bounds.center.y, (z0+z1)*.5f),
                    new(x1-x0, bounds.size.y, z1-z0), material, market);
            }
        }
    }

    static void MountEscalatorDirectionDisplays(Transform market)
    {
        var satin = PrepSteel();
        var charcoal=ProductFinish("escalator charcoal indicator housing",new(.16f,.18f,.17f),.37f,"Polymer");
        var baked=market.Cast<Transform>().Where(t=>
            t.name.StartsWith("Small props sector ",StringComparison.Ordinal)).ToArray();
        foreach (var motor in market.GetComponentsInChildren<MarketEscalator>(true))
        {
            Transform lane = motor.transform.parent;
            var parts = lane.Cast<Transform>().ToArray();
            foreach (int sign in new[]{-1,1})
            {
                if (lane.Find(NewelMount + " " + sign))
                    continue;

                Vector3 former=motor.transform.position+new Vector3(sign*.82f,sign<0?.43f:5.43f,sign*6.32f);
                var signal=parts.FirstOrDefault(t=>t.name=="escalator newel direction window" &&
                    (t.position-former).sqrMagnitude<.015f);
                var cap = parts.Where(t => t.name == "pressed tapered balustrade newel cap")
                    .OrderBy(t => (t.position - former).sqrMagnitude).FirstOrDefault();
                if (!cap)
                    throw new InvalidOperationException("Missing escalator newel for the direction display.");

                var plateAt = cap.position + new Vector3(0,.059f,sign*.30f);
                MerchBox(NewelMount + " " + sign, plateAt, new(.182f,.168f,.113f), satin, lane);
                Vector3 socket = plateAt + Vector3.forward * (sign*.031f);
                Vector3 delta = socket - former;
                if (signal) signal.position=socket;
                else
                {
                    // Earlier versions combined these four sockets into nearby decorative geometry.
                    var cut=new Bounds(former,new(.168f,.168f,.083f));
                    ClipStoredTriangles(DressingBatchesNear(baked,cut),
                        $"RetireEscSignal_{Mathf.RoundToInt(motor.transform.position.y)}_{motor.direction}_{sign}",
                        cut.Contains,material=>material && material.name.Contains("dark ceiling",StringComparison.OrdinalIgnoreCase));
                    MerchBox("escalator newel direction window",socket,new(.16f,.16f,.075f),charcoal,lane);
                }
                foreach (var face in parts.Where(t => t.name is "boarding chevron" or "no entry illuminated bar"))
                    if ((face.position - former).sqrMagnitude < .015f)
                        face.position += delta;
                foreach (float x in new[]{-.068f,.068f})
                    Decor("direction display casing fastener", PrimitiveType.Sphere,
                        plateAt + new Vector3(x,-.065f,sign*.056f), Vector3.one*.011f, satin, lane);
            }
        }

        var landing = market.Find("B1 down escalator exposed upper comb");
        if (landing && !landing.Find("Direction flag ceiling mount"))
        {
            var mounts = NewDressingGroup("Direction flag ceiling mount", landing);
            foreach (var flag in landing.Cast<Transform>().Where(t => t.name is
                "B1 down landing direction flag" or "B1 route direction on opposite landing approach").ToArray())
            {
                foreach (float offset in new[]{-.57f,.57f})
                {
                    Vector3 p = flag.position + new Vector3(offset,.18f,0);
                    Vector3 top = new(p.x,4.594f,p.z);
                    RailSegment("fixed sign suspension", p, top, .022f, satin, mounts);
                    MerchBox("suspension top anchor", top - Vector3.up*.013f, new(.14f,.026f,.14f), satin, mounts);
                }
            }
        }
    }

    internal static void SeatEscalatorDirectionDisplays(Transform market)
    {
        int adjusted = 0;
        foreach (var motor in market.GetComponentsInChildren<MarketEscalator>(true))
        {
            Transform lane = motor.transform.parent;
            var parts = lane.Cast<Transform>().ToArray();
            foreach (int end in new[] { -1, 1 })
            {
                var mount = lane.Find(NewelMount + " " + end);
                if (!mount) continue;

                Vector3 lower = motor.transform.position;
                float floor = lower.y + (end > 0 ? 5f : 0f);
                float tipZ = lower.z + end * 6.1f;
                var cap = parts.Where(part => part.name == "pressed tapered balustrade newel cap" &&
                    Mathf.Abs(part.position.z - tipZ) < .32f && Mathf.Abs(part.position.y - floor - .146f) < .25f)
                    .OrderBy(part => Mathf.Abs(part.position.x - mount.position.x)).FirstOrDefault();
                float railX = cap ? cap.position.x : lower.x + end * .82f;
                Vector3 seated = new(railX, floor + .301f, tipZ + end * .12f);
                Vector3 old = mount.position;
                Vector3 offset = seated - old;
                if (offset.sqrMagnitude < .0001f) continue;

                mount.position = seated;
                foreach (var part in parts)
                    if ((part.name is "escalator newel direction window" or "no entry illuminated bar" or
                        "boarding chevron" or "direction display casing fastener") &&
                        Vector3.SqrMagnitude(part.position - old) < .0289f)
                        part.position += offset;
                adjusted++;
            }
        }
        if (adjusted > 0) Debug.Log($"{market.gameObject.scene.name}: seated {adjusted} escalator indicators on the correct newel ends.");
    }

    internal static void CleanObsoleteAisleDetails(Transform market)
    {
        int mounted = 0, removed = 0;
        foreach (var label in market.Cast<Transform>().Where(t => t.name.StartsWith("Sign - ", StringComparison.Ordinal)).ToArray())
        {
            if (!label.TryGetComponent<TextMesh>(out var text)) continue;
            Vector3 p = label.position;
            if (Mathf.Abs(p.y - 3.5f) < .02f && Mathf.Abs(p.z - 31.8f) < .02f &&
                (text.text is "물품창고" or "냉동창고"))
            {
                string door = text.text == "물품창고" ? "1F stockroom" : "1F freezer";
                var header = market.Find(door + " sliding door overhead track housing");
                if (!header || !header.TryGetComponent<MeshRenderer>(out var renderer)) continue;
                var track = renderer.bounds;
                var face = new Vector3(p.x, track.center.y, track.min.z - .011f);
                var ink = RetailSurface("service door graphite nameplate", new(.21f, .243f, .231f), .14f, .22f);
                var plate = MerchBox("printed room name on the fixed door head", face, new(1.15f, .23f, .026f), ink, market);
                MarketLocalLetter(plate.transform, market, text.text, face + Vector3.back * .016f, 0, .139f,
                    new(.88f, .89f, .84f));
                mounted++;
            }
            else if (!(Mathf.Abs(p.y - 7.45f) < .02f && (text.text is "여성의류" or "남성의류" or "아동의류" or "신발 · 잡화")) &&
                !(Mathf.Abs(p.x - 38f) < .02f && (text.text is "2F  패션 · 고객센터" or "B1  카페 · 식당 · 편의시설")))
            {
                continue;
            }
            Object.DestroyImmediate(label.gameObject);
            removed++;
        }

        // Clear the empty carton left outside the 1F service niche.
        var alcoves = market.Find("Market service alcoves");
        if (alcoves)
            foreach (Transform supplies in alcoves)
            {
                Vector3 p = supplies.position;
                if (supplies.name != "abandoned closing shift supplies" ||
                    (p - new Vector3(28.25f, .008f, -13.6f)).sqrMagnitude > .02f) continue;
                var carton = supplies.Find("crushed carton with uneven torn side and bent flaps");
                if (!carton || carton.GetComponent<Collider>()) continue;
                Object.DestroyImmediate(carton.gameObject);
                removed++;
            }

        if (removed > 0)
            Debug.Log($"{market.gameObject.scene.name}: cleared {removed} obsolete aisle objects and mounted {mounted} service labels on the fixed door heads.");
    }

    static void FitTravelAccessoryCounter(Transform parent, Transform market, Material wood, Material steel, Material darkFinish)
    {
        var group = NewDressingGroup("2F travel preparation and packing display", parent);
        var p = new Vector3(44.55f,5f,-9.54f);
        MerchBox("travel accessory table timber top", p+Vector3.up*.864f,new(1.86f,.068f,.94f),wood,group,true);
        MerchBox("recessed travel display plinth",p+Vector3.up*.40f,new(1.68f,.80f,.73f),darkFinish,group,true);
        var fabric = ProductFinish("travel ripstop graphite",new(.25f,.30f,.32f),.34f,"Fabric");
        var blueFabric = ProductFinish("travel woven dusty navy",new(.22f,.31f,.43f),.35f,"Fabric");
        var paleFabric = ProductFinish("travel pillow heather jersey",new(.54f,.48f,.43f),.36f,"Fabric");

        float stack = .90f;
        for (int i=0; i<3; i++)
        {
            var bag = NewDressingGroup("sewn travel packing organiser",group);
            float width = .38f - .066f*i;
            float height = .115f - .021f*i;
            var at = p + new Vector3(-.50f,stack+height*.5f,-.045f);
            stack += height;
            MerchBox("packed nylon gusset",at,new(width,height,.255f-i*.023f),i==1?blueFabric:fabric,bag);
            MerchBox("zip tape on the front seam",at+new Vector3(0,height*.25f,-.129f+i*.0115f),
                new(width-.02f,.011f,.006f),darkFinish,bag);
            MerchBox("metal zip head",at+new Vector3(-width*.25f,height*.25f,-.136f+i*.0115f),
                new(.018f,.012f,.009f),steel,bag);
        }
        HandmadeProp("contoured travel neck cushion", NeckCushion(),p+new Vector3(.25f,.97f,.05f),
            Vector3.one,paleFabric,group);
        HandmadeProp("navy travel neck cushion side sample",NeckCushion(),p+new Vector3(.54f,.96f,.04f),
            Vector3.one*.78f,blueFabric,group).transform.rotation=Quaternion.Euler(0,-29,0);
        var card = p + new Vector3(0,1.13f,.36f);
        MerchBox("travel shelf label plate",card,new(.82f,.24f,.027f),darkFinish,group);
        foreach(float end in new[]{-.31f,.31f})
            MerchBox("travel label folded leg",p+new Vector3(end,1.01f,.36f),new(.025f,.22f,.056f),steel,group);
        MarketLocalLetter(group,market,"여행 준비   ·   수납 파우치",card + Vector3.back*.018f,0,.083f,new(.89f,.89f,.81f));
        var price = p + new Vector3(0,.856f,-.481f);
        MerchBox("price insert on table edge",price,new(.25f,.051f,.009f),steel,group);
        MarketLocalLetter(group,market,"파우치   9,900",price + Vector3.back*.006f,0,.047f,new(.94f,.93f,.86f));
    }

    static Mesh NeckCushion()
    {
        return MallMesh("travel_neck_jersey_cushion", (vertices, uv, triangles) =>
        {
            const int arcs=26, sides=12;
            for(int i=0;i<=arcs;i++)
            {
                float t=i/(float)arcs;
                float angle=Mathf.Lerp(34,326,t)*Mathf.Deg2Rad;
                var outward=new Vector3(Mathf.Sin(angle),0,-Mathf.Cos(angle));
                float thickness=Mathf.Lerp(.009f,.058f,Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.PI)),.36f));
                for(int j=0;j<=sides;j++)
                {
                    float section=j*Mathf.PI*2/sides;
                    vertices.Add(outward*(.126f+Mathf.Cos(section)*thickness)+Vector3.up*(Mathf.Sin(section)*thickness*.83f));
                    uv.Add(new(t,j/(float)sides));
                    if(i==arcs || j==sides)continue;
                    int a=i*(sides+1)+j;
                    int b=a+sides+1;
                    triangles.AddRange(new[]{a,a+1,b,a+1,b+1,b});
                }
            }
            foreach (int ring in new[]{0,arcs})
            {
                int start=ring*(sides+1);
                for(int s=1;s<sides-1;s++)
                    if(ring==0)triangles.AddRange(new[]{start,start+s+1,start+s});
                    else triangles.AddRange(new[]{start,start+s,start+s+1});
            }
        });
    }

    static void FitHardwareStock(Transform parent, Transform market, Material steel, Material darkFinish)
    {
        var group=NewDressingGroup("1F tool sample counter and packaged stock",parent);
        var casing=ProductFinish("corded tools moulded olive ABS",new(.24f,.36f,.29f),.35f,"Polymer");
        var caseGrey=ProductFinish("blow moulded tool case grey",new(.29f,.31f,.33f),.38f,"Polymer");
        var carton=ProductFinish("hardware recycled carton",new(.56f,.47f,.34f),.28f);
        var insert=ProductFinish("hardware off-white price card",new(.81f,.82f,.73f),.26f);
        var rubber=ProductFinish("textured black tool grip",new(.095f,.103f,.10f),.31f,"Polymer");

        foreach(float side in new[]{-1f,1f})
        {
            for(int i=0;i<4;i++)
            {
                var at=new Vector3(39+side*.47f,.50f,-22.51f+i*1.42f);
                var shell=i==1?caseGrey:casing;
                float h=.215f-i*.015f;
                MerchBox("ribbed blow molded tool case",at+Vector3.up*(h*.5f),new(.37f,h,.42f),shell,group);
                MerchBox("tool case parting line",at+new Vector3(side*.186f,h*.53f,0),new(.007f,.012f,.39f),rubber,group);
                foreach(float z in new[]{-.13f,.13f})
                    MerchBox("case latch block",at+new Vector3(side*.191f,h*.58f,z),new(.021f,.049f,.041f),steel,group);
                var handle=at+new Vector3(side*.203f,h*.69f,0);
                foreach(float z in new[]{-.044f,.044f})
                    MerchBox("tool case handle socket",handle+Vector3.forward*z,new(.025f,.030f,.023f),rubber,group);
                MerchBox("tool case inset bridge grip",handle+Vector3.right*(side*.018f),new(.024f,.022f,.075f),rubber,group);
            }
            for(int i=0;i<3;i++)
            {
                var at=new Vector3(46+side*.46f,.50f,-22.35f+i*1.68f);
                float width=.37f+i*.025f;
                MerchBox("stacked fixing hardware carton",at+Vector3.up*.094f,new(.29f,.188f,width),carton,group);
                MerchBox("hardware carton taped top join",at+Vector3.up*.189f,new(.275f,.003f,.039f),insert,group);
                MerchBox("hardware stock printed card",at+new Vector3(side*.147f,.105f,0),new(.003f,.089f,.241f),insert,group);
                MarketLocalLetter(group,market,i==1?"앙카 세트":"나사 세트",
                    at+new Vector3(side*.151f,.109f,0),-side*90,.052f,new(.21f,.23f,.20f));
            }
        }

        var origin=new Vector3(39,0,-15.97f);
        MerchBox("hardware demo counter enclosed cabinet",origin+Vector3.up*.44f,new(1.42f,.88f,.72f),darkFinish,group,true);
        MerchBox("edge-bent steel tool demonstration deck",origin+Vector3.up*.909f,new(1.50f,.058f,.75f),steel,group,true);
        var plaque=origin+new Vector3(0,1.22f,-.319f);
        MerchBox("tool counter sample header",plaque,new(1.38f,.26f,.044f),casing,group);
        foreach(float x in new[]{-.61f,.61f})
            MerchBox("header stand fixed to worktop",origin+new Vector3(x,1.104f,-.316f),new(.043f,.36f,.056f),steel,group);
        MarketLocalLetter(group,market,"전동공구   ·   진열용",plaque+Vector3.forward*.027f,180,.096f,new(.93f,.92f,.82f));
        var drill=origin+new Vector3(-.33f,.94f,.025f);
        MerchBox("cordless drill slide battery",drill+new Vector3(0,.040f,0),new(.19f,.08f,.136f),rubber,group);
        var grip=MerchBox("rubberised drill pistol grip",drill+new Vector3(-.005f,.143f,.008f),new(.083f,.179f,.094f),rubber,group);
        grip.transform.rotation=Quaternion.Euler(0,0,-12);
        MerchBox("contoured cordless drill motor housing",drill+new Vector3(.025f,.242f,.004f),new(.241f,.117f,.138f),casing,group);
        RailSegment("keyless drill chuck sleeve",drill+new Vector3(.143f,.237f,.004f),drill+new Vector3(.221f,.237f,.004f),.075f,rubber,group);
        RailSegment("drill chuck collet",drill+new Vector3(.220f,.237f,.004f),drill+new Vector3(.238f,.237f,.004f),.047f,steel,group);
        MerchBox("folded drill bit selection case",origin+new Vector3(.34f,.973f,.016f),new(.32f,.072f,.27f),caseGrey,group);
        for(int i=0;i<5;i++)
        {
            Vector3 bit=origin+new Vector3(.25f+.045f*i,1.014f,-.071f);
            RailSegment("bit blank in fitted tray",bit,bit+Vector3.forward*(.079f+i*.019f),.006f+i*.0017f,steel,group);
        }
    }
}
