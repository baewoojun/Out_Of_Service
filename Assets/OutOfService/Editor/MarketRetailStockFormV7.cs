using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    const string RetailFormStamp = "Retail sewn and formed stock";
    enum StockForm { Shoulder, Daypack, Tote, Brief, Coffee, Bread }
    readonly struct StockSlot
    {
        internal readonly Transform Anchor;
        internal readonly StockForm Form;
        internal readonly Bounds Local;
        internal StockSlot(Transform anchor, StockForm form, Bounds local)
        { Anchor=anchor; Form=form; Local=local; }
        internal bool Contains(Vector3 point) => Local.Contains(Anchor.InverseTransformPoint(point));
    }

    internal static void ApplyRetailStockForms(Transform market, bool baked)
    {
        if(market.Find(RetailFormStamp))return;
        var slots=new List<StockSlot>();
        var nodes=market.GetComponentsInChildren<Transform>(true);
        foreach(var node in nodes)
        {
            var form=FormAt(node);
            if(!form.HasValue)continue;
            var bounds=form.Value switch
            {
                StockForm.Shoulder => new Bounds(new(0,.235f,0),new(.48f,.49f,.23f)),
                StockForm.Daypack => new Bounds(new(0,.23f,0),new(.39f,.48f,.32f)),
                StockForm.Tote => new Bounds(new(0,.218f,0),new(.44f,.46f,.20f)),
                StockForm.Brief => new Bounds(new(0,.194f,0),new(.39f,.42f,.20f)),
                StockForm.Coffee => new Bounds(new(0,.121f,0),new(.172f,.25f,.17f)),
                _ => new Bounds(new(0,.107f,0),new(.174f,.222f,.118f))
            };
            slots.Add(new StockSlot(node,form.Value,bounds));
        }
        int retired=baked?RetireBakedStock(market,slots):0;
        foreach(var slot in slots)
        {
            foreach(var renderer in slot.Anchor.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.TryGetComponent<MeshFilter>(out var filter))
                { Object.DestroyImmediate(renderer); Object.DestroyImmediate(filter); }
            BuildRetailForm(slot.Anchor,slot.Form);
        }
        int lids=0,pots=0;
        foreach(var node in nodes)
        {
            if(!node || node.position.y>-.15f)continue;
            if(node.name=="clear flat takeaway lid top" && node.TryGetComponent<MeshFilter>(out var lid))
            {
                var size=node.localScale;
                lid.sharedMesh=FormedTakeoutLid();
                node.localScale=new(size.x,.023f,size.z);
                lid.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                lids++;
            }
            if (node.name=="tapered ceramic plant pot" && node.TryGetComponent<MeshFilter>(out var pot))
            {
                int glaze=Mathf.Abs(Mathf.RoundToInt(node.position.z*11+node.position.x*5))%3;
                pot.sharedMesh=ThrownRetailPlanter(glaze);
                var surface=ProductFinish(glaze==0?"terracotta":glaze==1?"stoneware":"nursery plastic",
                    glaze==0?new(.51f,.271f,.142f):glaze==1?new(.35f,.365f,.324f):new(.17f,.185f,.17f),glaze==1?.42f:.22f);
                node.GetComponent<MeshRenderer>().sharedMaterial=surface;
                pots++;
            }
        }
        var marker=new GameObject(RetailFormStamp);
        marker.transform.SetParent(market,false);
        Debug.Log($"Retail forms: {slots.Count(s=>!IsPaperStock(s.Form))} travel goods, {slots.Count(s=>IsPaperStock(s.Form))} paper stock, {lids} takeaway covers, {pots} planters, {retired} legacy sectors.");
        AssetDatabase.SaveAssets();
    }

    static StockForm? FormAt(Transform node) => node.name switch
    {
        "crescent shoulder bag" => StockForm.Shoulder,
        "canvas zip daypack" => StockForm.Daypack,
        "two-way canvas tote" => StockForm.Tote,
        "compact padded laptop brief" => StockForm.Brief,
        "cafe sealed coffee bag facing" => StockForm.Coffee,
        "standing paper take-home bakery bag" => StockForm.Bread,
        _ => null
    };

    static void BuildRetailForm(Transform anchor,StockForm form)
    {
        var build=new GameObject("sewn or folded stock model").transform;
        build.SetParent(anchor,false);
        // Build in metres around an identity frame, then inherit the original shelf pose.
        var scale=anchor.localScale;
        var position=anchor.position;
        var rotation=anchor.rotation;
        anchor.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        anchor.localScale=Vector3.one;
        int display=Mathf.Abs(Mathf.RoundToInt(position.x*747+position.z*397));
        if(IsPaperStock(form)) BuildPaperStock(build,form==StockForm.Coffee,display);
        else BuildSoftLuggage(build,form,display);
        anchor.SetPositionAndRotation(position,rotation);
        anchor.localScale=scale;
    }

    internal static void UpgradeSewnStockPiping(Transform market)
    {
        int count=0;
        foreach(var anchor in market.GetComponentsInChildren<Transform>())
        {
            if(!anchor)continue;
            var form=FormAt(anchor);
            if(!form.HasValue || IsPaperStock(form.Value))continue;
            var previous=anchor.Find("sewn or folded stock model");
            if(!previous || previous.GetComponentsInChildren<MeshRenderer>().Length<40)continue;
            Object.DestroyImmediate(previous.gameObject);
            BuildRetailForm(anchor,form.Value);
            count++;
        }
        if(count>0)
        {
            AssetDatabase.SaveAssets();
            Debug.Log($"Baked continuous piping for {count} luggage models");
        }
    }

    static Material ProductFinish(string key,Color tint,float roughness,string detail="Paper")
    {
        var material=RetailSurface("retail constructed "+key,tint,0,roughness);
        var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(
            $"Assets/OutOfService/Generated/MarketDisplayFinishV1_{detail}_Normal.asset");
        if(normal)
        {
            material.SetTexture("_BumpMap",normal);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_BumpScale",detail=="Leather"?.57f:.33f);
        }
        return material;
    }

    static float ProfilePower(float value,float power) => Mathf.Sign(value)*Mathf.Pow(Mathf.Abs(value),power);
    static bool IsPaperStock(StockForm form) => form is StockForm.Coffee or StockForm.Bread;

    static Mesh StockLoft(string key,Func<float,float,Vector3> point,int sides=32,int rows=12)
    {
        return MallMesh("constructed_stock_"+key,(v,uv,t)=>{
            for(int row=0;row<=rows;row++)
            for(int i=0;i<=sides;i++){
                v.Add(point(i*Mathf.PI*2/sides,row/(float)rows));
                uv.Add(new(i/(float)sides,row/(float)rows));
                if(i==sides||row==rows)continue;
                int k=row*(sides+1)+i;
                t.AddRange(new[]{k,k+sides+1,k+1,k+1,k+sides+1,k+sides+2});
            }
            int baseIndex=v.Count;
            v.Add(new Vector3(0,point(0,0).y,0));uv.Add(Vector2.one*.5f);
            v.Add(new Vector3(0,point(0,1).y,0));uv.Add(Vector2.one*.5f);
            int top=rows*(sides+1);
            for(int i=0;i<sides;i++)t.AddRange(new[]{baseIndex,i,i+1,baseIndex+1,top+i+1,top+i});
        });
    }

    static void BuildSoftLuggage(Transform group,StockForm form,int variant)
    {
        bool satchel=form==StockForm.Shoulder;
        bool backpack=form==StockForm.Daypack;
        bool tote=form==StockForm.Tote;
        int color=variant%3;
        int shape=satchel?color:0;
        Vector3 size=form switch
        {
            StockForm.Daypack=>new(.319f,.419f,.189f),
            StockForm.Tote=>new(.350f,.283f,.128f),
            StockForm.Brief=>new(.350f,.269f,.090f),
            _=>shape==0?new(.388f,.211f,.166f):shape==1?new(.343f,.227f,.129f):new(.373f,.203f,.111f)
        };
        Color[] tones={new(.279f,.325f,.281f),new(.373f,.267f,.205f),new(.225f,.281f,.335f)};
        bool leather=satchel&&shape==1;
        var shell=ProductFinish($"{form} {color}",tote?Color.Lerp(new(.565f,.499f,.369f),tones[color],.26f):tones[color],
            leather?.37f:.22f,leather?"Leather":backpack?"Knit":"Canvas");
        var trim=ProductFinish("binding nylon",new(.113f,.126f,.122f),.23f,"Canvas");
        var lining=ProductFinish("lining contrast "+color,Color.Lerp(tones[color],new(.56f,.51f,.407f),.33f),.17f,"Canvas");
        var nickel=RetailSurface("retail dark nickel fittings",new(.41f,.421f,.397f),.63f,.41f);
        float w=size.x*.5f,h=size.y,d=size.z*.5f;
        Vector3 Section(float a,float y)
        {
            float c=Mathf.Cos(a),s=Mathf.Sin(a);
            float bottom=Mathf.SmoothStep(.88f,1f,Mathf.Clamp01(y*12));
            float top=Mathf.SmoothStep(1,backpack?.69f:satchel?.83f:.94f,Mathf.Clamp01((y-.73f)/.27f));
            float width=w*bottom*top*(tote?(.85f+.15f*y):1f);
            float depth=d*bottom*top*(backpack?(.98f-.10f*y):(satchel?(.90f+.10f*Mathf.Sin(Mathf.PI*y)):1f));
            float sideTuck=.0048f*Mathf.Pow(Mathf.Abs(c),9)*Mathf.Pow(y,1.5f);
            float wrinkle=(.0019f*Mathf.Sin(7*a+8*y+shape)+.0013f*Mathf.Sin(13*a-12*y))*Mathf.Sin(Mathf.PI*y);
            float sag=(satchel?.021f:tote?.012f:backpack?.012f:0)*Mathf.Pow(y,6)*Mathf.Abs(s);
            return new(ProfilePower(c,satchel?.43f:.32f)*width,y*h-sag,
                ProfilePower(s,.34f)*(depth+wrinkle)-sideTuck*Mathf.Sign(s));
        }
        HandmadeProp("sewn load-bearing fabric panels",StockLoft(form+"_"+shape,Section),Vector3.zero,Vector3.one,shell,group);
        foreach(float fraction in new[]{.041f,.116f})
        {
            var seam=Enumerable.Range(0,33).Select(i=>Section(i*Mathf.PI/16,fraction)+
                Vector3.ProjectOnPlane(Section(i*Mathf.PI/16,fraction),Vector3.up).normalized*.0013f).ToArray();
            StockPiping("stitched lower gusset binding",form+"_"+shape+"_hem"+(fraction<.05f?0:1),
                seam,fraction<.05f?.0027f:.0012f,trim,group);
        }
        float zipY=h-(satchel?.019f:tote?.014f:.010f);
        var zip=Enumerable.Range(0,17).Select(i=>{
            float x=(i/16f*2-1)*w*.83f;
            return new Vector3(x,zipY+(satchel?.016f*x*x/(w*w):0),-.013f+Mathf.Sin(i*.19f)*.007f);
        }).ToArray();
        StockPiping("top opening zipper textile tape",form+"_"+shape+"_zip",zip,.0032f,trim,group);
        StockPiping("setback teeth seam",form+"_"+shape+"_teeth",
            zip.Select(p=>p+new Vector3(0,.0019f,-.0015f)).ToArray(),.0011f,nickel,group);
        MerchBox("die cast zipper carriage",zip[13]+new Vector3(.004f,.003f,-.003f),new(.010f,.006f,.009f),nickel,group);
        var pull=MerchBox("folded zipper pull tab",zip[13]+new Vector3(.015f,.001f,-.010f),new(.020f,.0035f,.006f),trim,group);
        pull.transform.rotation=Quaternion.Euler(0,-26,0);
        if(satchel||backpack||form==StockForm.Brief)
        {
            float pw=w*(backpack?.70f:.74f),ph=h*(backpack?.145f:.18f);
            HandmadeProp("cut shaped outer pocket with turned seams",SoftShopEdge(new(pw*2,ph*2,.018f)),
                new(0,h*.44f,-d+.003f),Vector3.one,lining,group);
            RailSegment("front pocket folded zip tape",new(-pw*.88f,h*.44f+ph*.78f,-d-.008f),
                new(pw*.92f,h*.44f+ph*.79f,-d-.008f),.0027f,trim,group);
        }
        float handleWidth=w*(backpack?.25f:satchel?.83f:.52f);
        float rise=backpack?.035f:tote?.142f:satchel?.148f:.069f;
        foreach(int side in new[]{-1,1})
        {
            if((satchel||backpack)&&side>0)continue;
            float handleZ=(satchel||backpack)?0:side*d*.69f;
            var strap=StockStrap(form+"_"+shape+"_"+side,handleWidth,rise,side,tote);
            HandmadeProp("flat seamed handles and straps",strap,new(0,h-.024f,handleZ),Vector3.one,trim,group);
            foreach(int end in new[]{-1,1})
            {
                var p=new Vector3(end*handleWidth,h-.038f,handleZ);
                MerchBox("stitched strap fold and attachment",p,new(.028f,.036f,.008f),trim,group);
                if(!tote)MerchBox("retained strap hardware pin",p+Vector3.back*.005f,new(.017f,.006f,.007f),nickel,group);
            }
        }
        if(backpack)
        {
            foreach(int side in new[]{-1,1})
            {
                HandmadeProp("spaced back panel airflow pad",SoftShopEdge(new(.074f,.257f,.023f)),
                    new(.054f*side,.166f,d-.009f),Vector3.one,trim,group);
                StockPiping("curved reinforced pack straps","backpack_padded_strap_"+side,new[]{new Vector3(side*.057f,.371f,d-.02f),
                    new Vector3(side*.091f,.290f,d+.031f),new Vector3(side*.110f,.160f,d+.038f),
                    new Vector3(side*.122f,.045f,d-.012f)},.009f,lining,group);
            }
        }
        if(satchel)
            MerchBox("threaded shoulder strap ladder buckle",new(-handleWidth*.75f,h+rise*.59f,-.027f),
                new(.028f,.017f,.007f),nickel,group).transform.rotation=Quaternion.Euler(0,0,-35);
        var patch=new Vector3(-w*.52f,h*.28f,-d-.007f);
        MerchBox("small stitched blank maker patch",patch,new(.033f,.021f,.003f),trim,group);
        for(int row=0;row<2;row++)
            RailSegment("maker tab two woven threads",patch+new Vector3(-.011f,row*.005f,-.002f),
                patch+new Vector3(.008f,row*.005f,-.002f),.0007f,lining,group);
    }

    static void StockPiping(string name,string key,Vector3[] path,float radius,Material material,Transform group)
    {
        var mesh=MallMesh("constructed_stock_piping_"+key,(v,uv,t)=>{
            const int sides=6;
            bool closed=(path[0]-path[^1]).sqrMagnitude<0.00000001f;
            float run=0;
            for(int row=0;row<path.Length;row++)
            {
                if(row>0)run+=Vector3.Distance(path[row-1],path[row]);
                int first=row==0&&closed?path.Length-2:Mathf.Max(0,row-1);
                int last=row==path.Length-1&&closed?1:Mathf.Min(row+1,path.Length-1);
                var tangent=(path[last]-path[first]).normalized;
                var side=Vector3.Cross(Mathf.Abs(tangent.y)<.88f?Vector3.up:Vector3.forward,tangent).normalized;
                var across=Vector3.Cross(tangent,side);
                for(int ring=0;ring<=sides;ring++){
                    float angle=ring*Mathf.PI*2/sides;
                    v.Add(path[row]+radius*(side*Mathf.Cos(angle)+across*Mathf.Sin(angle)));
                    uv.Add(new(ring/(float)sides,run*8f));
                    if(row==path.Length-1||ring==sides)continue;
                    int i=row*(sides+1)+ring;
                    t.AddRange(new[]{i,i+1,i+sides+1,i+1,i+sides+2,i+sides+1});
                }
            }
        });
        HandmadeProp(name,mesh,Vector3.zero,Vector3.one,material,group);
    }

    static Mesh StockStrap(string key,float span,float height,int side,bool longLoops)
    {
        return MallMesh("constructed_stock_handle_"+key,(v,uv,t)=>{
            const int steps=22;
            for(int i=0;i<=steps;i++){
                float a=i*Mathf.PI/steps;
                Vector3 p=new(-span*Mathf.Cos(a),height*Mathf.Pow(Mathf.Max(0f,Mathf.Sin(a)),longLoops?.67f:.83f),
                    side*(.011f*Mathf.Sin(a)+.018f*Mathf.Sin(a)*Mathf.Cos(a)));
                float w=longLoops?.011f:.010f;
                var tangent=new Vector3(span*Mathf.Sin(a),height*Mathf.Cos(a),0).normalized;
                var across=new Vector3(-tangent.y,tangent.x,0)*w;
                for(int j=0;j<4;j++){
                    v.Add(p+across*(j==0||j==3?-1:1)+Vector3.forward*(j<2?-.0018f:.0018f));
                    uv.Add(new(j/3f,i/(float)steps));
                    if(i==steps)continue;
                    int k=i*4+j,b=i*4+(j+1)%4;
                    t.AddRange(new[]{k,b,k+4,b,b+4,k+4});
                }
            }
        });
    }

    static void BuildPaperStock(Transform group,bool coffee,int variant)
    {
        int edition=variant%3;
        float width=coffee?.133f+edition*.005f:.164f;
        float height=coffee?.193f+edition*.013f:.199f;
        float depth=coffee?.088f-edition*.006f:.093f;
        float w=width*.5f,d=depth*.5f;
        var paper=ProductFinish((coffee?"valved coffee kraft foil ":"bakery uncoated kraft ")+edition,
            coffee?(edition==0?new(.44f,.315f,.19f):edition==1?new(.32f,.36f,.288f):new(.56f,.464f,.317f)):
            new(.597f,.429f,.264f),coffee?.33f:.17f);
        var seam=ProductFinish("compressed paper fibre edges",new(.337f,.248f,.152f),.19f);
        var packet=StockLoft((coffee?"roasted":"bread")+edition,(a,y)=>{
            float s=Mathf.Sin(a),c=Mathf.Cos(a);
            float pleat=Mathf.Pow(Mathf.Abs(c),11)*Mathf.SmoothStep(.010f,1,Mathf.Clamp01(y*9))*.015f;
            float fold=d*Mathf.SmoothStep(1,.042f,Mathf.Clamp01((y-.70f)/.30f));
            float crease=(.0022f*Mathf.Sin(6*a+y*13+edition)+.0014f*Mathf.Sin(y*52+a*8))*Mathf.Sin(Mathf.PI*y);
            return new(ProfilePower(c,.28f)*w*(1-.12f*y),y*height,
                ProfilePower(s,.24f)*(fold+crease)-pleat*s*Mathf.Pow(1-y,.35f));
        });
        HandmadeProp("flat bottom bag with tucked side folds",packet,Vector3.zero,Vector3.one,paper,group);
        MerchBox(coffee?"heat pressed crimp seal":"folded tin tie closure",
            new(0,height-.002f,-.0005f),new(width*.85f,.012f,.0037f),paper,group);
        RailSegment("compressed fold catchlight",new(-w*.81f,height+.004f,-.002f),
            new(w*.81f,height+.004f,-.002f),.0013f,seam,group);
        if(coffee)
        {
            var valve=Decor("one way coffee valve moulded inset",PrimitiveType.Cylinder,
                new(.025f,height*.68f,-d-.0006f),new(.012f,.001f,.012f),seam,group);
            valve.transform.localRotation=Quaternion.Euler(90,0,0);
            MerchArt("local coffee roaster retail facing",ShelfArtIndex(15)*6+edition,
                new(-.007f,height*.39f,-d-.003f),new(.078f,.083f),Vector3.zero,group);
        }
        else
        {
            var ticket=ProductFinish("bakery blank paper ticket",new(.70f,.588f,.421f),.17f);
            MerchBox("uncoated bakery batch label",new(0,height*.46f,-d-.003f),new(.056f,.043f,.0008f),ticket,group);
            for(int line=0;line<3;line++)
                RailSegment("bakery batch label rules",new(-.018f,height*.46f+.007f-line*.006f,-d-.0035f),
                    new(.016f-line*.004f,height*.46f+.007f-line*.006f,-d-.0035f),.00055f,seam,group);
        }
    }

    static Mesh FormedTakeoutLid()
    {
        // The upper panel rises away from the sealing rim. Small shoulders
        // divide the heat-formed surface from the flat face that carries the label.
        return StockLoft("clear_pet_meal_cover",(a,row)=>{
            float ridge=1-.090f*Mathf.SmoothStep(0,1,row*1.5f);
            float y=row-1+.20f*Mathf.Sin(row*Mathf.PI);
            return new(.5f*ridge*ProfilePower(Mathf.Cos(a),.26f),y,.5f*ridge*ProfilePower(Mathf.Sin(a),.26f));
        },40,6);
    }

    static Mesh ThrownRetailPlanter(int style)
    {
        return MallMesh("constructed_stock_planter_"+style,(v,uv,t)=>{
            float[] radii={.147f,.154f,.163f,.191f,.210f,.216f,.210f,.188f,.183f,.141f};
            float[] height={0,.014f,.028f,.390f,.441f,.490f,.513f,.513f,.471f,.100f};
            const int sides=40;
            for(int row=0;row<height.Length;row++)
            for(int i=0;i<=sides;i++){
                float a=i*Mathf.PI*2/sides;
                float rib=style==1 && (row is 2 or 3) ?.0037f*Mathf.Cos(a*20):0;
                float r=radii[row]+rib+.0012f*Mathf.Sin(a*7);
                v.Add(new(r*Mathf.Cos(a),height[row],r*Mathf.Sin(a)));
                uv.Add(new(i/(float)sides,row/(float)(height.Length-1)));
                if(row==height.Length-1||i==sides)continue;
                int k=row*(sides+1)+i;
                t.AddRange(new[]{k,k+sides+1,k+1,k+1,k+sides+1,k+sides+2});
            }
            int bottom=v.Count;
            v.Add(Vector3.zero);uv.Add(Vector2.one*.5f);
            for(int i=0;i<sides;i++)t.AddRange(new[]{bottom,i,i+1});
        });
    }

    static int RetireBakedStock(Transform market,List<StockSlot> slots)
    {
        int count=0;
        foreach(var renderer in market.GetComponentsInChildren<MeshRenderer>())
        {
            if(!renderer.name.Contains(" sector ") || !renderer.sharedMaterial ||
                !renderer.TryGetComponent<MeshFilter>(out var filter))continue;
            var name=renderer.sharedMaterial.name.ToLowerInvariant();
            bool luggage=name.Contains("bag") || name.Contains("daypack") || name.Contains("tote canvas") ||
                name.Contains("brief") || name.Contains("seam binding") || name.Contains("nickel hardware") ||
                name.Contains("satin stainless") || name.Contains("textile") || name.Contains("jersey") ||
                name.Contains("garment tag");
            bool paper=name.Contains("coffee") || name.Contains("retail film") || name.Contains("bakery bag") ||
                name.Contains("shop ink b1_pickup_bread") || name.Contains("catalog");
            if(!luggage&&!paper)continue;
            var candidates=slots.Where(slot=>(IsPaperStock(slot.Form)?paper:luggage) &&
                renderer.bounds.SqrDistance(slot.Anchor.position)<.34f).ToArray();
            var mesh=filter.sharedMesh;
            if(candidates.Length==0 || !mesh || !mesh.isReadable || mesh.subMeshCount!=1)continue;
            var verts=mesh.vertices;
            var points=verts.Select(renderer.transform.TransformPoint).ToArray();
            var original=mesh.GetTriangles(0);
            var revised=new List<int>(original.Length);
            for(int i=0;i<original.Length;i+=3)
            {
                int a=original[i],b=original[i+1],c=original[i+2];
                bool remove=false;
                foreach(var slot in candidates)
                {
                    if(!slot.Contains(points[a])||!slot.Contains(points[b])||!slot.Contains(points[c]))continue;
                    remove=true;break;
                }
                if(!remove){revised.Add(a);revised.Add(b);revised.Add(c);}
            }
            if(revised.Count==original.Length)continue;
            var copy=Object.Instantiate(mesh);
            copy.name="RetailConstructedV1_"+mesh.name;
            copy.SetTriangles(revised,0,false);
            var bounds=new Bounds(revised.Count>0?verts[revised[0]]:Vector3.zero,Vector3.zero);
            foreach(int index in revised)bounds.Encapsulate(verts[index]);
            copy.bounds=bounds;
            var path="Assets/OutOfService/Generated/"+copy.name+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing){ EditorUtility.CopySerialized(copy,existing); Object.DestroyImmediate(copy); copy=existing; }
            else AssetDatabase.CreateAsset(copy,path);
            filter.sharedMesh=copy;
            count++;
        }
        return count;
    }
}
