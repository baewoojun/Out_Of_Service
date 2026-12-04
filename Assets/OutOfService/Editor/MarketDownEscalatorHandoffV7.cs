using System;
using System.Linq;
using OutOfService;
using UnityEngine;

public static partial class MarketPrototypeBuilderV7
{
    internal static void ApplyDownEscalatorHandoff(Transform market)
    {
        if(market.Find("B1 down escalator exposed upper comb"))return;
        var lane=market.GetComponentsInChildren<MarketEscalator>(true)
            .Single(l=>l.direction==-1 && l.transform.position.y<-4.5f);
        var slab=market.Find("1F east rear floor");
        if(!slab || !slab.TryGetComponent<BoxCollider>(out var floorCollider) ||
           !slab.TryGetComponent<MeshRenderer>(out var floorRenderer))
            throw new InvalidOperationException("Cannot locate the B1 stairwell's upper landing slab");

        var prior=floorCollider.bounds;
        float top=prior.max.y;
        float openingWest=lane.transform.position.x-2.76f;
        float openingEast=lane.transform.position.x+.95f;
        float inset=.51f;
        float lip=prior.min.z+inset;
        var material=floorRenderer.sharedMaterial;
        var assembly=new GameObject("B1 down escalator exposed upper comb").transform;
        assembly.SetParent(market,false);

        // Trim the upper edge of the solid floor at the bank. Preserve the
        // adjacent left/right floor strips and mount a separate tread plate.
        slab.position=new(prior.center.x,prior.center.y,(lip+prior.max.z)*.5f);
        slab.localScale=new(prior.size.x,prior.size.y,prior.max.z-lip);
        var visibility=market.GetComponent<MarketWestSlabVisibility>();
        if(visibility && visibility.slabs!=null)
            for(int i=0;i<visibility.slabs.Length;i++)
                if(Vector3.Distance(visibility.slabs[i].center,prior.center)<.12f &&
                    Vector3.Distance(visibility.slabs[i].size,prior.size)<.25f)
                    visibility.slabs[i]=new Bounds(slab.position,slab.localScale);

        SolidApron(prior.min.x,openingWest);
        SolidApron(openingEast,prior.max.x);
        void SolidApron(float a,float b)
        {
            if(b-a<.1f)return;
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name="flush side apron alongside escalator comb";
            floor.transform.SetParent(assembly,false);
            floor.transform.position=new((a+b)*.5f,prior.center.y,prior.min.z+inset*.5f);
            floor.transform.localScale=new(b-a,prior.size.y,inset);
            floor.GetComponent<MeshRenderer>().sharedMaterial=material;
        }

        var brushed=RetailSurface("brushed serrated landing plate metal",new(.36f,.39f,.39f),.64f,.46f);
        var rubber=ProductFinish("landing plate dark moulded lateral casing",new(.16f,.20f,.19f),.33f,"Polymer");
        var stripe=ProductFinish("worn amber escalator comb safety face",new(.69f,.48f,.087f),.28f,"Enamel");
        float width=openingEast-openingWest;
        Vector3 combBase=new((openingWest+openingEast)*.5f,top-.024f,lip-.23f);
        MerchBox("independent flush B1 landing tread plate",combBase,new(width,.048f,.51f),brushed,assembly,true);
        var serration=MallMesh("B1_exposed_comb_raised_beads_v1",(v,u,t)=>{
            for(int line=-34;line<=34;line++)
                FinishCuboid(v,u,t,new(line*.050f,.0254f,0),new(.016f,.005f,.435f));
        });
        HandmadeProp("high grip longitudinal landing beads underfoot",serration,combBase,Vector3.one,rubber,assembly);
        MerchBox("permanent warning colour at leading edge",
            combBase+new Vector3(0,.026f,-.225f),new(width-.11f,.0048f,.023f),stripe,assembly);

        var longBoard=ProductFinish("blackened escalator wayfinding plaque",new(.18f,.236f,.204f),.30f,"Enamel");
        Vector3 direction=new(lane.transform.position.x,2.34f,7.30f);
        HandmadeProp("B1 down landing direction flag",SoftShopEdge(new(1.66f,.41f,.11f)),
            direction,Vector3.one,longBoard,assembly);
        MarketLocalLetter(assembly,market,"B1 하행",direction+Vector3.forward*.063f,180,.236f,new(.96f,.95f,.81f));
        Vector3 opposite=new(lane.transform.position.x,2.38f,-6.63f);
        HandmadeProp("B1 route direction on opposite landing approach",SoftShopEdge(new(1.66f,.37f,.11f)),
            opposite,Vector3.one,longBoard,assembly);
        MarketLocalLetter(assembly,market,"B1 하행은 뒤편",opposite+Vector3.back*.061f,0,.156f,new(.90f,.92f,.84f));

        // Cover any leftover cap from an older map with the narrow fixture
        // rather than letting a full-width tile span the running belt again.
        Debug.Log($"B1 down landing cutback: x {openingWest:F2} to {openingEast:F2}; solid floor begins z {lip:F2}.");
    }
}
