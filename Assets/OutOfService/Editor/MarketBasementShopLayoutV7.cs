using System;
using System.Linq;
using OutOfService;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    const string BasementJoinery = "B1 shop glazing and consolidated west logistics";
    const string CustomerGlazing = "B1 shopfront full-height glazed entrances";

    internal static void FitBasementShopLayout(Transform market)
    {
        if (market.Find(BasementJoinery)) return;
        var layout = NewDressingGroup(BasementJoinery,market);
        var bright = ProductFinish("B1 warm porcelain wall cladding",new(.73f,.70f,.63f),.30f,"Enamel");
        var cream = ProductFinish("B1 ivory mineral wash plaster",new(.78f,.74f,.66f),.27f,"Enamel");
        var ash = OakVeneer(new(.63f,.51f,.36f));
        var steel = ProductFinish("B1 champagne anodised storefront trim",new(.53f,.48f,.39f),.43f,"Steel");
        var service = ProductFinish("B1 warehouse grey washable wall",new(.56f,.60f,.55f),.30f,"Enamel");
        var protection = ProductFinish("B1 deep green loading wall protections",new(.24f,.34f,.30f),.35f,"Enamel");
        var safety = ProductFinish("B1 industrial muted yellow floor strip",new(.70f,.55f,.21f),.28f,"Enamel");
        var glass = WorkableFullHeightGlass();
        var shops=market.Cast<Transform>().Where(t=>t.name.StartsWith("B1 tenant - ",StringComparison.Ordinal))
            .OrderBy(t=>t.name,StringComparer.Ordinal).ToArray();
        int glazed=0;
        foreach(var shop in shops)
        {
            int kind=shop.name switch
            {
                "B1 tenant - 모퉁이 커피"=>0,
                "B1 tenant - 한끼 식당"=>1,
                "B1 tenant - 화장실"=>2,
                "B1 tenant - 온유 약국"=>3,
                "B1 tenant - 잎새 화원"=>4,
                "B1 tenant - 바늘 세탁·수선"=>5,
                "B1 tenant - 모아 뷰티"=>6,
                "B1 tenant - 바른 안경"=>7,
                "B1 tenant - 픽셀 모바일"=>8,
                "B1 tenant - 맡김 보관서비스"=>9,
                _=>-1
            };
            if (kind==-1) continue;

            foreach(var child in shop.Cast<Transform>().Where(t=>t.name is
                "tenant back partition" or "tenant west partition" or "tenant east partition"))
                if(child.TryGetComponent<MeshRenderer>(out var wall))
                    wall.sharedMaterial=kind is 0 or 1 or 4 ? cream : bright;

            // The tenant's opaque back and divider are separate from the three public glazed faces.
            var rear = NewDressingGroup("B1 rear fixed tenant wall connection",shop);
            BasementWallPart(rear,shop,"continuous partition head joint",new(0,4.30f,16),new(14,.60f,.18f),bright);
            if(shop.position.z<-27.5f)
                BasementWallPart(rear,shop,"solid return to the south building envelope",new(0,2.30f,16.37f),
                    new(14,4.60f,.74f),bright);

            if(kind==2) continue;
            FitPublicShopGlazing(shop,MallOpening(kind),glass,steel);
            glazed++;
        }
        FitBasementTenantSpine(layout,market,bright,ash,steel,service,protection,safety);
        var surfaces=layout.GetComponentsInChildren<Renderer>()
            .Concat(shops.Select(shop=>shop.Find(CustomerGlazing)).Where(shopfront=>shopfront)
                .SelectMany(shopfront=>shopfront.GetComponentsInChildren<Renderer>()));
        if(market.TryGetComponent<MarketWestSlabVisibility>(out var visibility))
            visibility.staticStock=visibility.staticStock.Where(r=>r).Concat(surfaces).Distinct().ToArray();
        Physics.SyncTransforms();
        int sideAssemblies=shops.SelectMany(t=>t.Cast<Transform>()).Count(t=>t.name=="floor-to-ceiling retail side glazing");
        if(glazed!=9 || sideAssemblies!=glazed*2)
            throw new InvalidOperationException($"Expected nine glazed retail fronts with two public side walls apiece; found {glazed} and {sideAssemblies}.");
        foreach(float x in new[]{-26f,26f})
        foreach(float z in new[]{-6f,14f})
            for(float step=-.8f;step<=.81f;step+=.4f)
                if(DressingCapsuleBlocked(new(x+step,-4.987f,z)))
                    throw new InvalidOperationException($"A basement public/service opening is obstructed near ({x:F1}, {z:F1}).");
        Debug.Log($"B1: {glazed} retail fronts, {sideAssemblies} side assemblies, opaque preparation areas and west-side stock corridor.");
    }

    static Transform BasementWallPart(Transform group,Transform basis,string title,Vector3 local,Vector3 size,
        Material mat,bool solid=true)
    {
        var part=MerchBox(title,basis.TransformPoint(local),size,mat,group,solid).transform;
        part.rotation=basis.rotation;
        return part;
    }

    static void FitPublicShopGlazing(Transform shop,float opening,Material glass,Material frame)
    {
        var fit=NewDressingGroup(CustomerGlazing,shop);
        var existing = shop.Cast<Transform>().Where(t=>t.name=="B1 full height fixed glass").ToArray();
        foreach(var panel in shop.GetComponentsInChildren<MeshRenderer>(true))
        {
            if(panel.name is "B1 full height fixed glass" or "full-height low iron retail safety glass")
            {
                panel.sharedMaterial=glass;
                panel.shadowCastingMode=ShadowCastingMode.Off;
                panel.receiveShadows=false;
            }
            else if(panel.name is "glazing vertical mullion" or "glazing horizontal shoe" or
                "floor-mounted anodised side mullion" or "continuously sealed glass head and sill")
                panel.sharedMaterial=frame;
        }
        if (existing.Length>0)
        {
            foreach(var frost in shop.Cast<Transform>().Where(t=>t.name=="laminated frost on fixed glass only").ToArray())
                Object.DestroyImmediate(frost.gameObject);
            return;
        }

        foreach(var legacy in shop.GetComponentsInChildren<Transform>(true).Where(t=>t.name is
            "storefront opaque knee wall" or "storefront horizontal glazing frame" or "storefront glass sidelight" or
            "store entrance jamb" or "shop window caution stripe" or "shopfront metal kickplate" or
            "raised shutter side guide").ToArray())
            Object.DestroyImmediate(legacy.gameObject);

        float aperture=Mathf.Clamp(opening,4f,13.6f)*.5f;
        float wing=7-aperture;
        float height=2.96f;
        foreach(float side in new[]{-1f,1f})
        {
            var center=side*(aperture+wing*.5f);
            var lite=BasementWallPart(fit,shop,"floor-to-head shopfront clear pane",new(center,height*.5f,.008f),
                new(wing-.035f,height-.087f,.029f),glass);
            var renderer=lite.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            foreach(float at in new[]{aperture,6.975f})
                BasementWallPart(fit,shop,"continuous shopfront edge mullion",new(side*at,height*.5f,0),
                    new(.048f,height,.083f),frame);
            foreach(float y in new[]{.022f,height-.031f})
                BasementWallPart(fit,shop,"shopfront head and sill profile",new(center,y,.005f),
                    new(wing,.047f,.068f),frame);
            for(int dot=0;dot<Mathf.FloorToInt(wing/.27f);dot++)
            {
                float x=side*(aperture+.17f+.27f*dot);
                BasementWallPart(fit,shop,"translucent anti-impact glass marker",new(x,1.17f,-.009f),
                    new(.068f,.033f,.004f),frame,false);
            }
        }
    }

    static void FitBasementTenantSpine(Transform layout, Transform market, Material bright, Material ash,
        Material trim, Material service, Material protection, Material safety)
    {
        const float storey=-5f;
        const float height=4.60f;
        foreach(float x in new[]{-26f,26f})
        foreach(float z in new[]{-6f,14f})
        {
            // Two shortcuts on each side keep the service routes linked to the public loop.
            const float opening=3.02f;
            float span=(6f-opening)*.5f;
            foreach(float side in new[]{-1f,1f})
            {
                Vector3 p=new(x,storey+height*.5f,z+side*(opening*.5f+span*.5f));
                MerchBox("tenant perimeter demising wall return",p,new(.22f,height,span),bright,layout,true);
                MerchBox("tenant return oak impact rail",p+new Vector3(x<0?.125f:-.125f,-1.50f,0),
                    new(.041f,.18f,span),ash,layout);
            }
            var top=new Vector3(x,storey+3.83f,z);
            MerchBox("public-to-service portal overhead lintel",top,new(.22f,1.54f,opening),bright,layout,true);
            float angle=x<0?-90:90;
            var signPosition=top+new Vector3(x<0?.14f:-.14f,-.46f,0);
            var board=MerchBox("fixed sign at service portal",signPosition,new(1.85f,.35f,.06f),protection,layout);
            board.transform.rotation=Quaternion.Euler(0,angle,0);
            MarketLocalLetter(layout,market,x<0?"공용 물류 · 창고":"시설 · 직원 통로",
                signPosition+Vector3.right*(x<0?.036f:-.036f),angle,.154f,new(.91f,.91f,.84f));
        }

        foreach(float z in new[]{-6f,14f})
        {
            // Join the warehouse front wings so three rooms read as one logistics suite.
            var face=new Vector3(-32,storey+2.10f,z);
            MerchBox("warehouse shared envelope between stock bays",face,new(.21f,4.20f,6.01f),service,layout,true);
            foreach(float y in new[]{.12f,.77f})
                MerchBox("continuous logistics wall impact edge",new(-31.868f,storey+y,z),
                    new(.092f,.15f,6.01f),protection,layout);
            for(int i=0;i<5;i++)
                MerchBox("west service corridor yellow walking line",new(-28.42f,storey+.007f,z-2.3f+i*1.08f),
                    new(.061f,.007f,.73f),safety,layout);
            var p=new Vector3(-31.859f,storey+2.69f,z);
            var label=MerchBox("western logistics zone wall signage",p,new(2.66f,.43f,.038f),protection,layout);
            label.transform.rotation=Quaternion.Euler(0,-90,0);
            MarketLocalLetter(layout,market,z<0?"B1 서편   공용창고 · 입고":"B1 서편   보충 재고 · 비품",
                p+Vector3.right*.026f,-90,.169f,new(.93f,.93f,.89f));
        }

        foreach(var wall in market.Cast<Transform>().Where(t=>t.name is "B1 west enclosure" or "B1 east enclosure" or
            "B1 front enclosure" or "B1 rear enclosure"))
            if(wall.TryGetComponent<MeshRenderer>(out var finish)) finish.sharedMaterial=bright;
        foreach(var column in market.Cast<Transform>().Where(t=>t.name=="B1 column"))
            if(column.TryGetComponent<MeshRenderer>(out var finish)) finish.sharedMaterial=bright;

        var westBoundary=market.Cast<Transform>().Where(t=>t.name.StartsWith("B1 support room - ",StringComparison.Ordinal));
        foreach(var bay in westBoundary)
            foreach(var surface in bay.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (surface.name is "service room front wing" or "service room door lintel")
                    surface.sharedMaterial=bay.position.x<0?service:bright;
                if (surface.name=="service wall lower protection")
                    surface.sharedMaterial=bay.position.x<0?protection:trim;
            }
    }
}
