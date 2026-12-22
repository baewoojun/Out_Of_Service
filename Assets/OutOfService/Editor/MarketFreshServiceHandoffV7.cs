using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    internal static void ApplyFreshServiceHandoff(Transform market)
    {
        if(market.Find("Fresh produce and staffed cold rooms handoff"))return;
        var all=market.GetComponentsInChildren<Transform>(true);
        var group=new GameObject("Fresh produce and staffed cold rooms handoff").transform;
        group.SetParent(market,false);
        var packs=all.Where(n=>n.name.StartsWith("쌈채소 - varied physical retail pack",StringComparison.Ordinal)).ToArray();
        ClipStoredTriangles(all.Where(n=>n.name.Contains(" sector ",StringComparison.Ordinal)),
            "SsamLeafReplacement",point=>point.x<-44.85f && point.x>-45.75f && point.z>-20.65f && point.z<-16.65f,
            material=>material.name.StartsWith("fresh corner leaf veins",StringComparison.Ordinal));
        int rebuilt=0;
        foreach(var pack in packs) rebuilt+=RefitSsamPack(pack,group);
        foreach(var shelf in all.Where(n=>n.name=="sloping produce shelf" && n.parent.name=="청과 벽면 - 잎채소" &&
            n.position.y>1.10f && n.position.y<1.15f))
            AddColdCaseVeil(shelf,group);
        foreach(var source in all.Where(n=>n.name=="vegetable chiller low mist" && n.position.z < -16.8f))
            if(source.TryGetComponent<ParticleSystem>(out var particles))particles.gameObject.SetActive(false);
        var hood=ProductFinish("sloping chilled cabinet fluorescent housing",new(.19f,.23f,.23f),.36f,"Enamel");
        AddAislePractical(group,"leaf cooler internal fluorescent strip",new(-44.87f,2.44f,-18.6f),
            new(-45.25f,1.24f,-18.6f),3.02f,new(.85f,.94f,.88f),3.15f,3.4f,98f,hood,hood);
        var fixture=group.Find("leaf cooler internal fluorescent strip linear aisle practical");
        fixture.rotation=Quaternion.Euler(0,90,0);
        var bulb=fixture.GetComponentInChildren<Light>();
        bulb.transform.rotation=Quaternion.LookRotation(new Vector3(-45.25f,1.24f,-18.6f)-bulb.transform.position);

        int hindquarters=0,seafood=0;
        var serviceCounters=all.Where(n=>n.name is "정육 display, cutting room and walk-in" or
            "수산 display, cutting room and walk-in").ToArray();
        foreach(var area in serviceCounters)
        {
            bool fish=area.name.StartsWith("수산",StringComparison.Ordinal);
            ColdServiceMarquee(area,fish,market);
            if(fish) seafood=FitSeafoodRoom(area,all);
            else hindquarters=FitButcherWalkIn(area,all);
        }
        Debug.Log($"Fresh service handoff: {rebuilt} ssam packs, {hindquarters} hanging butcher cuts, {seafood} fresh seafood pieces.");
    }

    static int RefitSsamPack(Transform pack, Transform group)
    {
        float wave=Fluctuate(pack.position.z*2.29f+pack.position.y);
        var meshSlot=new GameObject("three edible leaf silhouettes under a folded clear sleeve").transform;
        meshSlot.SetParent(group,false);
        meshSlot.SetPositionAndRotation(pack.position,pack.rotation);

        // The baked scene keeps the shell, label and seam. Replace direct foliage,
        // and retain the printed sleeve where stock has already been batched.
        foreach(var leaf in pack.GetComponentsInChildren<MeshRenderer>(true))
        {
            var ink=leaf.sharedMaterial;
            if(!ink || !(leaf.name.Contains("leaf",StringComparison.OrdinalIgnoreCase) ||
              ink.name.Contains("lettuce",StringComparison.OrdinalIgnoreCase) ||
              ink.name.Contains("perilla",StringComparison.OrdinalIgnoreCase)))continue;
            if(leaf.TryGetComponent<MeshFilter>(out var filter))Object.DestroyImmediate(filter);
            Object.DestroyImmediate(leaf);
        }
        int seed=Mathf.Abs(Mathf.RoundToInt(pack.position.z*171+pack.position.y*317));
        int style=seed%3;
        int leafCount=style==1?8:6;
        for(int leaf=0;leaf<leafCount;leaf++)
        {
            float shift=Fluctuate(seed*.31f+leaf*1.627f);
            int type=leaf==0 || leaf%4==0?(style+1)%3:style;
            var foot=meshSlot.TransformPoint(new((leaf%3-1)*.036f+shift*.015f,.015f+leaf*.0047f,
                -.107f+(leaf/3)*.022f+.022f*shift));
            var geo=HandmadeProp(type==1?"broad serrated perilla leaf":"curled living lettuce leaf",
                SsamLeafForm(type,leaf%2),foot,new(.101f+.022f*shift,1,.158f+.021f*shift),SsamLeafInk(type),meshSlot);
            geo.transform.rotation=meshSlot.rotation*Quaternion.Euler(leaf%3*3-5,(leaf%3-1)*18+shift*19,leaf%2*5-3);
        }
        MergeMapStock(meshSlot,"ssam_"+seed);
        return 1;
    }

    static float Fluctuate(float value)=>Mathf.Sin(value*2.163f+1.033f);

    static Mesh SsamLeafForm(int type,int variant)
    {
        return MallMesh($"ssam_leaf_broad_v2_{type}_{variant}",(v,u,t)=>{
            const int along=18,across=14;
            for(int z=0;z<=along;z++)
            for(int x=0;x<=across;x++)
            {
                float h=z/(float)along,s=x/(float)across*2-1;
                float shoulder=Mathf.Pow(Mathf.Max(0,Mathf.Sin(h*Mathf.PI)),type==1?.63f:.84f);
                float scallop=type==1?.043f*Mathf.Sin(h*88+variant):.081f*Mathf.Sin(h*56+s*1.54f+variant);
                float taper=(.48f+scallop*Mathf.Pow(Mathf.Abs(s),5))*shoulder;
                float cup=.031f*s*s*shoulder + .018f*Mathf.Pow(h,4);
                float curl=.016f*Mathf.Sin(h*17+variant+s*3)*Mathf.Pow(Mathf.Abs(s),2)*shoulder;
                v.Add(new(s*taper+.042f*h*h*Fluctuate(variant),cup+curl,h));
                u.Add(new(x/(float)across,h));
                if(z==along||x==across)continue;
                int i=z*(across+1)+x;
                t.AddRange(new[]{i,i+across+1,i+1,i+1,i+across+1,i+across+2});
            }
            MallTwoSides(v,u,t);
        });
    }

    static Material SsamLeafInk(int type)
    {
        var mat=RetailSurface("natural Korean ssam veined leaf "+type,Color.white,0,.28f);
        if(mat.mainTexture)return mat;
        float Vein(float u,float v)
        {
            float d=Mathf.Abs(u-.50f-.055f*v*v);
            float lateral=Mathf.Abs(Mathf.Sin((v-d*1.23f)*42))*d;
            return Mathf.Exp(-d*62)*.42f+Mathf.Exp(-lateral*93)*.17f;
        }
        mat.mainTexture=FinishTexture("SsamLeafVeinV2_"+type,(u,v)=>{
            Color darkGreen=type==1?new(.105f,.24f,.074f):type==2?new(.18f,.23f,.055f):new(.12f,.305f,.070f);
            Color tender=type==1?new(.305f,.40f,.125f):new(.39f,.52f,.155f);
            float grain=Mathf.PerlinNoise(u*43+type,v*65);
            Color colour=Color.Lerp(darkGreen,tender,Mathf.Clamp01(.10f+grain*.42f+Vein(u,v)));
            if(type==2)colour=Color.Lerp(colour,new(.285f,.107f,.084f),
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(.62f,.97f,Mathf.Abs(u-.5f)*1.8f+v*.37f)));
            return colour.linear;
        });
        FineRelief(mat,"SsamLeafFineVeinV2",(u,v)=>Vein(u,v)*.23f+Mathf.PerlinNoise(u*71,v*111)*.04f,.46f);
        return mat;
    }

    static void AddColdCaseVeil(Transform shelf,Transform group)
    {
        var shader=Shader.Find("OutOfService/Cold Case Veil");
        if(!shader)throw new InvalidOperationException("Missing cold case veil shader");
        var haze=new Material(shader){name="low moisture retained inside leafy display lip"};
        haze.SetColor("_Tint",new(.61f,.74f,.76f));
        haze.SetFloat("_Density",.045f);
        var mesh=MallMesh("ssam_case_drifting_lip_v1",(v,u,t)=>{
            for(int band=0;band<3;band++)
            {
                float lift=band*.027f,z=band*.13f-.13f;
                FinishQuad(v,u,t,new(z,lift,-1.49f),new(z+.07f,lift,1.49f),
                    new(z-.18f,lift+.22f,1.47f),new(z-.20f,lift+.17f,-1.47f));
            }
        });
        var fog=HandmadeProp("thin air spill inside leaf case",mesh,
            new Vector3(-45.24f,shelf.position.y+.077f,shelf.position.z),Vector3.one,haze,group);
        fog.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
    }

    static void ColdServiceMarquee(Transform area,bool fish,Transform market)
    {
        float x=fish?-27:-42;
        var frame=ProductFinish("cold counter ebonised steel header",new(.131f,.169f,.163f),.38f,"Enamel");
        var edge=ProductFinish("cold counter brushed aluminium header",new(.33f,.35f,.34f),.46f,"Steel");
        var ink=fish?new Color(.12f,.32f,.37f):new Color(.36f,.16f,.14f);
        var facing=ProductFinish(fish?"fishmonger's petrol enamel":"butcher dark red enamel",ink,.36f,"Enamel");
        Vector3 head=new(x,3.27f,fish?29.9f:29.24f);
        var board=new GameObject(fish?"수산 조명 간판":"정육 조명 간판").transform;
        board.SetParent(area,false);
        board.position=head;
        HandmadeProp("shaped charcoal blade sign housing",SoftShopEdge(new(7.65f,.61f,.21f)),head,Vector3.one,frame,board);
        HandmadeProp("enamel fitted brand face",SoftShopEdge(new(7.52f,.51f,.019f)),head+Vector3.back*.108f,
            Vector3.one,facing,board);
        MarketLocalLetter(board,market,fish?"수산  ·  손질 생선":"정육  ·  원육 손질",head+new Vector3(-1.53f,.045f,-.121f),0,.276f,new(.89f,.92f,.87f));
        MarketLocalLetter(board,market,fish?"FISH MARKET":"BUTCHER",head+new Vector3(2.29f,-.092f,-.121f),0,.19f,new(.67f,.76f,.73f));
        AddAislePractical(board,fish?"fish counter sign wash":"meat counter sign wash",
            head+new Vector3(0,.40f,-.45f),head+new Vector3(0,-.10f,0),6.9f,
            fish?new(.85f,.93f,.97f):new(1f,.89f,.76f),4.1f,3.6f,98f,frame,edge);
    }

    static Transform MarketLocalLetter(Transform group,Transform market,string value,Vector3 p,float yaw,float size,Color colour)
    {
        var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/OutOfService/Art/Fonts/Pretendard-SemiBold.ttf");
        if(!font)font=AssetDatabase.LoadAssetAtPath<Font>("Assets/OutOfService/UI/Fonts/NotoSansKR.ttf");
        if(!font)font=market.GetComponentsInChildren<TextMesh>(true).Select(t=>t.font)
            .FirstOrDefault(f=>f && (f.name.Contains("Noto")||f.name.Contains("Malgun")));
        if(!font)font=AssetDatabase.GetBuiltinExtraResource<Font>("LegacyRuntime.ttf");
        var obj=new GameObject(value,typeof(TextMesh));
        obj.transform.SetParent(group,false);
        obj.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
        var text=obj.GetComponent<TextMesh>();
        text.text=value;text.font=font;text.fontSize=60;text.characterSize=size/5f;
        text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=colour;
        var renderer=obj.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=font.material;
        DepthTestText(obj);
        return obj.transform;
    }
}
