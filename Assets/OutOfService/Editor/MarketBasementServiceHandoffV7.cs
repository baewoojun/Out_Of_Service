using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    internal static void ApplyBasementServiceHandoff(Transform market)
    {
        if(market.Find("Basement glazed fitout and stock handling"))return;
        var group=new GameObject("Basement glazed fitout and stock handling").transform;
        group.SetParent(market,false);
        var nodes=market.GetComponentsInChildren<Transform>(true);
        var frame=RetailSurface("bronzed anodised full height glass frame",new(.23f,.24f,.214f),.68f,.43f);
        var panels=ProductFinish("facility mineral-filled wall panels",new(.39f,.43f,.40f),.22f,"Enamel");
        var dado=ProductFinish("facility dark pine washable lower panel",new(.19f,.282f,.249f),.33f,"Enamel");
        var glaze=nodes.Select(n=>n.GetComponent<MeshRenderer>())
            .FirstOrDefault(r=>r && r.sharedMaterial &&
                (r.name=="full-height storefront clear glass" || r.sharedMaterial.name.Contains("storefront clear",StringComparison.OrdinalIgnoreCase)))?.sharedMaterial;
        if(!glaze)glaze=WorkableFullHeightGlass();
        int panes=0;
        foreach(var unit in nodes.Where(n=>n.name.StartsWith("B1 tenant - ",StringComparison.Ordinal)))
        {
            float glazing=unit.name switch
            {
                "B1 tenant - 모퉁이 커피" => 9.20f,
                "B1 tenant - 한끼 식당" => 9.68f,
                "B1 tenant - 온유 약국" => 10.2f,
                "B1 tenant - 잎새 화원" => 13.9f,
                "B1 tenant - 바늘 세탁·수선" => 11.65f,
                "B1 tenant - 모아 뷰티" => 14.25f,
                "B1 tenant - 바른 안경" => 12.45f,
                "B1 tenant - 픽셀 모바일" => 14.25f,
                "B1 tenant - 맡김 보관서비스" => 6.65f,
                _ => 0
            };
            if(glazing<=0)continue;
            panes+=FitSideGlazing(unit,glazing,frame,glaze);
        }

        int cases=ReplaceServiceEquipment(nodes,group,market,panels,dado,frame);
        int loads=FillHighRackBays(nodes,group);
        Debug.Log($"Basement service handoff: {panes} side glazings, {cases} fire cabinets, {loads} new upper stock loads.");
    }

    static Material WorkableFullHeightGlass()
    {
        var mat=RetailSurface("sealed clear low iron mall glass",new(.48f,.60f,.57f,.079f),.05f,.77f);
        // Let the low alpha attenuate direct flashlight reflections on the two glass faces.
        mat.SetFloat("_BlendModePreserveSpecular",0);
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.SetFloat("_Surface",1);
        mat.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite",0);
        mat.SetInt("_Cull",0);
        mat.SetOverrideTag("RenderType","Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue=(int)RenderQueue.Transparent;
        return mat;
    }

    static int FitSideGlazing(Transform unit,float publicDepth,Material frame,Material glass)
    {
        var sideLining=unit.GetComponentsInChildren<MeshRenderer>(true).Where(renderer=>
            renderer.name.StartsWith("tenant washable ceramic course ",StringComparison.Ordinal) &&
            Mathf.Abs(unit.InverseTransformPoint(renderer.bounds.center).x)>6.5f).ToArray();
        var walls=unit.GetComponentsInChildren<Transform>(true).Where(n=>
            n.name is "tenant east partition" or "tenant west partition").ToArray();
        int replaced=0;
        foreach(var wall in walls)
        {
            if(!wall.TryGetComponent<MeshRenderer>(out var surface))continue;
            float x=wall.localPosition.x;
            float depthEnd=wall.localPosition.z+wall.localScale.z*.5f;
            float depthStart=wall.localPosition.z-wall.localScale.z*.5f;
            float floor=wall.localPosition.y-wall.localScale.y*.5f;
            float height=wall.localScale.y;
            if(publicDepth<=depthStart+.6f||depthEnd<publicDepth+.3f)continue;
            // Reduce the existing physical wall to the staff end. Units keep their
            // rear shell and any separate kitchen, restroom or stockroom doors.
            wall.localPosition=new(x,wall.localPosition.y,(depthEnd+publicDepth)*.5f);
            wall.localScale=new(wall.localScale.x,height,depthEnd-publicDepth);
            foreach(var liner in sideLining.Where(renderer=>
                Mathf.Sign(unit.InverseTransformPoint(renderer.bounds.center).x)==Mathf.Sign(x)))liner.enabled=false;
            var partition=new GameObject("floor-to-ceiling retail side glazing").transform;
            partition.SetParent(unit,false);
            partition.localPosition=new(x,floor,0);
            Vector3 At(float y,float z)=>partition.TransformPoint(new(0,y,z));
            int bays=Mathf.CeilToInt((publicDepth-depthStart)/2.35f);
            float step=(publicDepth-depthStart)/bays;
            for(int i=0;i<bays;i++)
            {
                float z=depthStart+(i+.5f)*step;
                var pane=MerchBox("full-height low iron retail safety glass",At(height*.5f,z),
                    new(.035f,height-.14f,step-.07f),glass,partition,true);
                pane.transform.rotation=unit.rotation;
                pane.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                foreach(float side in new[]{-.026f,.026f})
                {
                    var stripe=MerchBox("etched privacy and safety marking",partition.TransformPoint(new(side,1.12f,z)),
                        new(.003f,.023f,step-.15f),frame,partition);
                    stripe.transform.rotation=unit.rotation;
                }
                replaced++;
            }
            for(int edge=0;edge<=bays;edge++)
            {
                var mullion=MerchBox("floor-mounted anodised side mullion",At(height*.5f,depthStart+edge*step),
                    new(.093f,height,.057f),frame,partition);
                mullion.transform.rotation=unit.rotation;
            }
            foreach(float y in new[]{.049f,height-.048f})
            {
                var beam=MerchBox("continuously sealed glass head and sill",At(y,(depthStart+publicDepth)*.5f),
                    new(.093f,.090f,publicDepth-depthStart),frame,partition);
                beam.transform.rotation=unit.rotation;
            }
        }
        return replaced;
    }

    static int ReplaceServiceEquipment(Transform[] nodes,Transform group,Transform market,
        Material panel,Material dado,Material trim)
    {
        int number=0;
        var cabinet=ProductFinish("low sheen muted red fire equipment enamel",new(.49f,.117f,.083f),.33f,"Enamel");
        var rubber=ProductFinish("fire cabinet rolled rubber black edging",new(.13f,.14f,.132f),.29f,"Polymer");
        foreach(var old in nodes.Where(n=>n.name=="B1 recessed fire equipment case"))
        {
            if(!old.TryGetComponent<MeshRenderer>(out var core))continue;
            core.enabled=false;
            float sign=Mathf.Sign(old.position.x);
            var assembly=new GameObject("surface mounted fire hydrant with rolled jamb and service seals").transform;
            assembly.SetParent(group,false);
            assembly.SetPositionAndRotation(new Vector3(sign*25.86f,old.position.y,old.position.z),Quaternion.Euler(0,sign*90,0));
            Vector3 At(float x,float y,float z)=>assembly.TransformPoint(new(x,y,z));
            foreach(var legacy in nodes.Where(n=>(n.name=="fire case dark vision inset" || n.name=="소화전" || n.name=="Sign - 소화전") &&
                (n.position-old.position).sqrMagnitude<.8f && n.TryGetComponent<Renderer>(out _)))
                legacy.GetComponent<Renderer>().enabled=false;

            foreach(var part in new[]{
                (p:new Vector3(0,0,-.11f), size:new Vector3(1.14f,1.64f,.22f),mat:cabinet),
                (p:new Vector3(0,.031f,-.235f),size:new Vector3(1.042f,1.49f,.041f),mat:rubber),
                (p:new Vector3(0,.047f,-.262f),size:new Vector3(.995f,1.442f,.024f),mat:cabinet),
                (p:new Vector3(0,-.37f,-.286f),size:new Vector3(.83f,.046f,.029f),mat:trim),
                (p:new Vector3(.376f,.071f,-.302f),size:new Vector3(.11f,.055f,.053f),mat:rubber)
            })
            {
                var piece=HandmadeProp("pressed cabinet panel and recessed latch",SoftShopEdge(part.size),
                    At(part.p.x,part.p.y,part.p.z),Vector3.one,part.mat,assembly);
                piece.transform.rotation=assembly.rotation;
            }
            foreach(float y in new[]{-.48f,.49f})
            {
                var hinge=MerchBox("service hinge and fixing",At(-.466f,y,-.291f),new(.043f,.12f,.025f),trim,assembly);
                hinge.transform.rotation=assembly.rotation;
            }
            MarketLocalLetter(assembly,market,"소화전",At(0,.40f,-.288f),sign*90,.185f,new(.94f,.84f,.77f));
            MarketLocalLetter(assembly,market,"FIRE HOSE",At(0,.207f,-.288f),sign*90,.111f,new(.85f,.79f,.71f));
            if(old.TryGetComponent<Collider>(out var oldCollision))oldCollision.enabled=false;
            var obstacle=assembly.gameObject.AddComponent<BoxCollider>();
            obstacle.center=new(0,0,-.132f);
            obstacle.size=new(1.14f,1.64f,.276f);
            number++;
        }

        foreach(var bay in nodes.Where(n=>n.name.StartsWith("B1 support room - ",StringComparison.Ordinal)))
        {
            foreach(var panelNode in bay.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(panelNode.name is "service room front wing" or "service room door lintel")panelNode.sharedMaterial=panel;
                if(panelNode.name=="service wall lower protection")panelNode.sharedMaterial=dado;
                if (bay.name.EndsWith("시설 관리실",StringComparison.Ordinal) &&
                    panelNode.name.Contains("door steel leaf",StringComparison.Ordinal))
                    panelNode.sharedMaterial=panel;
            }
        }
        return number;
    }

    static int FillHighRackBays(Transform[] nodes,Transform group)
    {
        var cartons=ProductFinish("dry grocery warehouse fluted kraft",new(.62f,.44f,.284f),.15f);
        var paper=ProductFinish("wrapped white bulk tissue cases",new(.73f,.71f,.62f),.20f);
        var blue=ProductFinish("blue food logistics transfer crates",new(.165f,.29f,.323f),.38f,"Polymer");
        var wood=OakVeneer(new(.48f,.34f,.228f));
        var band=ProductFinish("grey polypropylene case strapping",new(.27f,.31f,.28f),.31f,"Polymer");
        int managed=0;
        foreach(var bay in nodes.Where(n=>n.name.StartsWith("bulk pallet rack bay ",StringComparison.Ordinal)))
        {
            if(!int.TryParse(bay.name.Substring("bulk pallet rack bay ".Length),out int id))continue;
            if(id%4==0)continue;
            bool basement=bay.position.y<-4.8f;
            var topLay=new GameObject(basement?"mixed warehouse cases on upper pallet":"upper dispatch inventory on compatible beam").transform;
            topLay.SetParent(group,false);
            topLay.SetPositionAndRotation(bay.TransformPoint(new(id%2==0?.63f:-.59f,3.185f,0)),bay.rotation);
            Vector3 At(float x,float y,float z)=>topLay.TransformPoint(new(x,y,z));
            var pallet=HandmadeProp("wood Euro-sized upper pallet",MallMesh("prepacked_stock_pallet_v1",(v,u,t)=>{
                for(int i=-2;i<=2;i++)FinishCuboid(v,u,t,new(i*.19f,.069f,0),new(.142f,.034f,.98f));
                for(int i=-1;i<=1;i++)
                {
                    FinishCuboid(v,u,t,new(0,.019f,i*.37f),new(.84f,.036f,.11f));
                    for(int j=-1;j<=1;j++)
                        FinishCuboid(v,u,t,new(j*.32f,.043f,i*.37f),new(.14f,.038f,.106f));
                }
            }),topLay.position,Vector3.one,wood,topLay);
            pallet.transform.rotation=topLay.rotation;
            int type=id%3;
            for(int i=0;i<2;i++)
            {
                var size=type==0?new Vector3(.36f,.48f,.67f):type==1?new Vector3(.37f,.44f,.74f):new Vector3(.39f,.35f,.73f);
                float x=(i-.5f)*.393f;
                var package=HandmadeProp(type==0?"sealed kraft shipping carton":type==1?"strapped bulk paper pallet box":"lidded grocery transit tote",
                    SoftShopEdge(size),At(x,.085f+size.y*.5f,0),Vector3.one,type==0?cartons:type==1?paper:blue,topLay);
                package.transform.rotation=topLay.rotation;
                for(int strap=0;strap<2;strap++)
                {
                    var bind=HandmadeProp("pressed freight case wrap strap",SoftShopEdge(new(.011f,size.y+.008f,size.z+.009f)),
                        At(x+(strap-.5f)*.18f,.085f+size.y*.5f,0),Vector3.one,band,topLay);
                    bind.transform.rotation=topLay.rotation;
                }
            }
            managed++;
        }
        return managed;
    }
}
