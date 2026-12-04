using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    const string TradingFinish = "Shop floor fitted stock and counter finishing";

    internal static void FinishShopFloorStock(Transform market)
    {
        if (market.Find(TradingFinish)) return;
        var nodes = market.GetComponentsInChildren<Transform>(true);
        var materials=nodes.Select(node=>node.GetComponent<MeshRenderer>())
            .Where(renderer=>renderer && renderer.sharedMaterial)
            .Select(renderer=>renderer.sharedMaterial).Distinct().ToArray();
        var group = new GameObject(TradingFinish).transform;
        group.SetParent(market,false);
        int drinks=RefillChilledDrinks(nodes,group);
        int pantry=RefillDryGrocery(nodes,group);
        int seafood=FinishFreshService(nodes,materials,group);
        int optical=FitOpticalTrialTrays(nodes,group);
        int apparel=FitFoldedStockAccessories(nodes,group);
        Debug.Log($"Shop floor finish: {drinks} chilled facings, {pantry} pantry facings, "
            + $"{seafood} sea-counter surfaces, {optical} optical trays, {apparel} apparel packs.");
    }

    static int RefillChilledDrinks(Transform[] nodes, Transform group)
    {
        int count=0;
        var aluminium=RetailSurface("slim can drawn aluminium",new(.66f,.69f,.70f),.61f,.40f);
        var paper=ProductFinish("creased juice carton board",new(.89f,.87f,.81f),.22f);
        var cradle=ProductFinish("oiled fibreboard refrigerated pull tray",new(.44f,.31f,.19f),.16f);
        foreach(var shelf in nodes.Where(node=>node.name=="cooler shelf" && node.position.x>6 && node.position.y<1.52f))
        {
            bool juice=shelf.position.x>10;
            var row=new GameObject("small package facings inside the cooler").transform;
            row.SetParent(group,false);
            row.position=shelf.position;
            int tier=Mathf.RoundToInt((shelf.position.y-.42f)/.54f);
            for(int unit=0;unit<15;unit++)
            {
                // Existing facings sit at .5 intervals. Slim fillers occupy the corresponding
                // spaces between them and keep a clear strip around the original bottles.
                int slot=2+unit+(unit>=5?3:0)+(unit>=10?4:0);
                float x=shelf.position.x-2.52f+(slot+1)*.168f;
                bool carton=juice && unit<10;
                Vector3 foot=new(x,shelf.position.y+.031f,shelf.position.z+(tier==2?.07f:-.173f));
                if(carton) AddSlimJuiceBrick(row,foot,(unit/3+tier)%2,paper);
                else AddSlimSoda(row,foot,(unit/5+tier)%2,aluminium);
                count++;
            }
            // The shallow tray remains behind the pricing rail and below the package bottoms.
            MerchBox("folded stocking pull-tab at shelf edge",
                new(shelf.position.x+1.46f,shelf.position.y+.035f,shelf.position.z-.259f),new(.27f,.012f,.027f),cradle,row);
            MergeMapStock(row,"chiller_"+(juice?"juice":"soda")+"_"+tier);
        }
        return count;
    }

    static void AddSlimSoda(Transform row,Vector3 p,int ink,Material aluminium)
    {
        const float diameter=.055f;
        float height=ink==0?.131f:.111f;
        HandmadeProp("drawn slim beverage can",HandmadeCanMesh(),p,new(diameter,height,diameter),aluminium,row);
        CurvedPrint(p+Vector3.up*height*.062f,diameter*1.014f,height*.865f,PackMaterial(11,ink==0?5:3),row);
        Decor("stamped drink can top",PrimitiveType.Cylinder,p+Vector3.up*(height-.001f),
            new(diameter*.85f,.001f,diameter*.85f),aluminium,row);
        var tab=DetailRing("riveted aluminium pull tab",p+new Vector3(0,height+.0003f,-.003f),
            new(.012f,.019f,.0022f),aluminium,row,new Vector3(90,0,0));
        tab.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
    }

    static void AddSlimJuiceBrick(Transform row,Vector3 p,int ink,Material board)
    {
        const float width=.053f,height=.122f,depth=.048f;
        HandmadeProp("paperboard brick with folded gable",HandmadeMilkCartonMesh(),p,new(width,height,depth),board,row);
        MerchBox("juice carton gusset seal",p+Vector3.up*(height+.001f),new(width,.004f,.005f),board,row);
        ShelfLabel(row,PackMaterial(13,ink==0?1:4),p+new Vector3(0,height*.427f,-depth*.5f-.0008f),
            new(width*.971f,height*.78f));
        CartonInformation(p,new(width,height,depth),13,ink==0?1:4,row);
    }

    static int RefillDryGrocery(Transform[] nodes, Transform group)
    {
        int count=0;
        string[] names={ "봉지라면", "컵라면", "즉석밥" };
        Vector2[] origins={ new(-8,-14), new(-8,-6), new(-8,7) };
        for(int category=0;category<names.Length;category++)
        {
            if(!nodes.Any(node=>node.name==names[category]+" - category fixture")) continue;
            var row=new GameObject(names[category]+" partially restocked customer facings").transform;
            row.SetParent(group,false);
            var xy=origins[category];
            int items=category==0?25:category==1?32:36;
            for(int shelf=0;shelf<6;shelf++)
            for(int side=-1;side<=1;side+=2)
            for(int item=3;item<items-2;item++)
            {
                bool releaseGap=(item*7+shelf*3+category+40)%53==0;
                bool boughtOut=ShoppedFrontGap(category,shelf,item,side,0);
                if(!releaseGap && !(boughtOut && (item%5==1||item%5==3)))continue;
                float y=.565f+shelf*(category==2?.30f:.35f);
                float z=xy.y-3.2f+(item+.5f)*6.4f/items;
                Vector3 foot=new(xy.x+side*.64f,y,z);
                int variant=((item/3)+shelf*2+side+category+12)%6;
                var container=new GameObject("newly faced store stock").transform;
                container.SetParent(row,false);
                PantryFacing(names[category],category,variant,foot,side,container,false);
                count++;
            }
            MergeMapStock(row,"ambient_"+category);
        }
        return count;
    }

    static int FinishFreshService(Transform[] nodes,Material[] materials,Transform group)
    {
        int count=0;
        var current=materials.FirstOrDefault(m=>m.name=="silver mackerel skin v2");
        if(current)
        {
            var fish=new Material(current){name="counter fish wet scales and dorsal breakup"};
            float Scales(float u,float v)
            {
                float rows=v*106;
                float column=Mathf.Repeat(u*57+Mathf.Floor(rows)*.5f,1)-.5f;
                float top=Mathf.Repeat(rows,1);
                float round=1-Mathf.Clamp01(Mathf.Abs(column)*1.88f);
                return .17f*Mathf.Exp(-Mathf.Pow((top-(.2f+.34f*round))*8,2))*round;
            }
            FineRelief(fish,"MarketWideScalesV1",Scales,.48f);
            fish.SetFloat("_Smoothness",.50f);
            fish.SetFloat("_Metallic",.29f);
            foreach(var node in nodes)
                if(node.TryGetComponent<MeshRenderer>(out var renderer) && renderer.sharedMaterial==current)
                { renderer.sharedMaterial=fish;count++; }
        }
        var charcoal=ProductFinish("seafood cabinet hammered underside",new(.145f,.231f,.243f),.29f,"Steel");
        var iron=ProductFinish("cold cabinet rolled kickplate steel",new(.35f,.405f,.417f),.43f,"Steel");
        var cream=ProductFinish("butchery cabinet warm plated enamel",new(.48f,.34f,.27f),.29f,"Enamel");
        foreach(var pair in new[]{ (Name:"정육",Centre:-42f), (Name:"수산",Centre:-27f) })
        {
            var area=nodes.FirstOrDefault(node=>node.name==pair.Name+" display, cutting room and walk-in");
            if(!area)continue;
            bool fish=pair.Name=="수산";
            var finish=fish?charcoal:cream;
            var fascia=new GameObject(pair.Name+" meter-wide service front modules").transform;
            fascia.SetParent(group,false);
            fascia.position=new(pair.Centre,0,27.12f);
            // Curved fish front remains low. The butcher uses tall flat plinth panels.
            Mesh mesh=MallMesh(fish?"fisher_service_tambour_v1":"butcher_service_panels_v1",(v,u,t)=>{
                int panels=fish?7:5;
                float stride=11.15f/panels;
                for(int panel=0;panel<panels;panel++)
                {
                    float x=(panel+.5f-panels*.5f)*stride;
                    float inset=fish?.06f*Mathf.Pow(x/5.6f,2):0;
                    FinishCuboid(v,u,t,new(x,fish?.30f:.34f,-.026f+inset),new(stride-.035f,fish?.42f:.51f,.041f));
                }
            });
            HandmadeProp("staggered fitted refrigeration service fascia",mesh,fascia.position,Vector3.one,finish,fascia);
            var shoe=MallMesh(fish?"fisher_brushed_steel_toekick_v1":"butcher_brushed_steel_toekick_v1",(v,u,t)=>{
                FinishCuboid(v,u,t,new(0,.090f,-.026f),new(11.14f,.10f,.045f));
                FinishCuboid(v,u,t,new(0,fish?.538f:.622f,-.049f),new(11.2f,.036f,.063f));
                if(fish)for(int i=-20;i<=20;i+=2)
                    FinishCuboid(v,u,t,new(i*.25f,.19f,-.075f),new(.14f,.009f,.012f));
            });
            HandmadeProp("formed stainless edge cap and raised wash-down kick",shoe,fascia.position,Vector3.one,iron,fascia);
            count+=2;
        }
        return count;
    }

    static int FitOpticalTrialTrays(Transform[] nodes,Transform group)
    {
        int count=0;
        var felt=ProductFinish("charcoal lens polishing felt",new(.14f,.174f,.15f),.16f,"Fabric");
        var casing=ProductFinish("optician champagne flexible case skin",new(.51f,.37f,.25f),.25f,"Leather");
        var suede=ProductFinish("spectacle case lining",new(.26f,.22f,.20f),.14f,"Fabric");
        foreach(var node in nodes.Where(node=>node.name=="optical sample order and compare bar countertop" ||
            node.name=="optical adjustment and fitting bar countertop"))
        {
            if(!node.TryGetComponent<MeshRenderer>(out var top))continue;
            var b=top.bounds;
            var p=new Vector3(b.center.x+b.extents.x*.58f,b.max.y+.003f,b.center.z+b.extents.z*.37f);
            var tray=new GameObject("optician felt-backed try-on tray").transform;
            tray.SetParent(group,false);
            tray.position=p;
            HandmadeProp("stitched non-slip optician mat",SoftShopEdge(new(.36f,.012f,.23f)),p+Vector3.up*.006f,
                Vector3.one,felt,tray);
            for(int i=0;i<2;i++)
            {
                var mount=p+new Vector3((i-.5f)*.157f,.016f,i==0?.028f:-.04f);
                var lower=HandmadeProp("rounded spectacles clamshell",SoftShopEdge(new(.133f,.026f,.056f)),
                    mount+Vector3.up*.013f,Vector3.one,casing,tray);
                lower.transform.rotation=Quaternion.Euler(0,i==0?-10:12,0);
                var lining=HandmadeProp("inset lens compartment",SoftShopEdge(new(.118f,.008f,.044f)),
                    mount+Vector3.up*.03f,Vector3.one,suede,tray);
                lining.transform.rotation=lower.transform.rotation;
                var lid=HandmadeProp("hinged spectacles case top",SoftShopEdge(new(.136f,.017f,.059f)),
                    mount+new Vector3(0,i==0?.034f:.061f,i==0?0:.046f),Vector3.one,casing,tray);
                lid.transform.rotation=Quaternion.Euler(i==0?0:62,i==0?-10:12,0);
                count++;
            }
        }
        return count;
    }

    static int FitFoldedStockAccessories(Transform[] nodes,Transform group)
    {
        int count=0;
        var ivory = ProductFinish("folded garment retail wrap ivory",new(.75f,.70f,.59f),.23f);
        var navy = ProductFinish("folded garment retail wrap slate",new(.30f,.37f,.42f),.24f,"Fabric");
        var band = ProductFinish("fashion wrap uncoated paper belly band",new(.82f,.78f,.66f),.19f);
        foreach(var table in nodes.Where(node=>node.name=="2F folded knit display tabletop"))
        {
            if(!table.TryGetComponent<MeshRenderer>(out var top))continue;
            var b=top.bounds;
            if(b.size.z<1.2f)continue;
            var packs=new GameObject("fabric accessory stock with pressed edges").transform;
            packs.SetParent(group,false);
            for(int i=0;i<3;i++)
            {
                var foot=new Vector3(b.center.x+(i-1)*.43f,b.max.y+.001f,b.min.z+.146f);
                float yaw=(i-1)*8f;
                var pack=new GameObject(i==1?"folded scarf retail sleeve":"thin knit gifting pack").transform;
                pack.SetParent(packs,false);
                pack.position=foot;
                var size=i==1?new Vector3(.25f,.035f,.16f):new Vector3(.23f,.046f,.20f);
                var sheath=HandmadeProp("folded taper with sealed thin edge",SoftShopEdge(size),
                    foot+Vector3.up*size.y*.5f,Vector3.one,i==1?navy:ivory,pack);
                var label=HandmadeProp("paper band pressed around folded textile",SoftShopEdge(new(.063f,size.y+.0019f,size.z+.0024f)),
                    foot+new Vector3(size.x*.18f,size.y*.5f,0),Vector3.one,band,pack);
                pack.rotation=Quaternion.Euler(0,yaw,0);
                count++;
            }
        }
        return count;
    }

    static void MergeMapStock(Transform root, string batchKey)
    {
        // Scope the merge to one static shelf or one gondola. This preserves
        // distance/occlusion culling between departments and never merges old props.
        var sources=root.GetComponentsInChildren<MeshRenderer>(true)
            .Where(r=>r && r.sharedMaterial && r.sharedMaterial.renderQueue<3000 && r.TryGetComponent<MeshFilter>(out _))
            .GroupBy(r=>(r.sharedMaterial,r.shadowCastingMode,r.receiveShadows)).ToArray();
        foreach(var set in sources)
        {
            var renderers=set.ToArray();
            if(renderers.Length<3)continue;
            string key=batchKey+"_"+Hash128.Compute(set.Key.sharedMaterial.name+"_"+set.Key.shadowCastingMode
                +"_"+set.Key.receiveShadows);
            string path="Assets/OutOfService/Generated/Dec04StockBatch_"+key+".asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var combined=new Mesh{name="Dec04 fitted stock "+batchKey,indexFormat=IndexFormat.UInt32};
            combined.CombineMeshes(renderers.Select(r=>new CombineInstance {
                mesh=r.GetComponent<MeshFilter>().sharedMesh,
                transform=root.worldToLocalMatrix*r.localToWorldMatrix
            }).ToArray(),true,true);
            if(!saved){AssetDatabase.CreateAsset(combined,path);saved=combined;}
            else
            {
                EditorUtility.CopySerialized(combined,saved);
                EditorUtility.SetDirty(saved);
                Object.DestroyImmediate(combined);
            }
            var obj=HandmadeProp("material-batched fitted stock",saved,root.position,Vector3.one,
                set.Key.sharedMaterial,root);
            obj.transform.localRotation=Quaternion.identity;
            var display=obj.GetComponent<MeshRenderer>();
            display.shadowCastingMode=set.Key.shadowCastingMode;
            display.receiveShadows=set.Key.receiveShadows;
            foreach(var renderer in renderers)
            {
                if(renderer.transform.childCount==0 && renderer.GetComponents<Component>().Length==3)
                {
                    Object.DestroyImmediate(renderer.gameObject);
                    continue;
                }
                Object.DestroyImmediate(renderer.GetComponent<MeshFilter>());
                Object.DestroyImmediate(renderer);
            }
        }
    }
}
