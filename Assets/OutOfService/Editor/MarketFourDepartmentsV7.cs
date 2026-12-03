using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    const string DepartmentModel = "Retail department fitted stock";
    const string DepartmentFolder = "Assets/OutOfService/Generated/";
    enum DepartmentStock { Pharmacy, Florist, Laundry }
    readonly struct DisplayVolume
    {
        internal readonly Transform Frame;
        internal readonly Bounds Bounds;
        internal readonly DepartmentStock Stock;
        internal DisplayVolume(Transform frame, Bounds bounds, DepartmentStock stock)
        { Frame=frame; Bounds=bounds; Stock=stock; }
        internal bool Contains(Vector3 point) => Bounds.Contains(Frame.InverseTransformPoint(point));
    }

    internal static void ApplyFourDepartments(Transform market, bool baked)
    {
        if(market.Find(DepartmentModel))return;
        var nodes=market.GetComponentsInChildren<Transform>(true);
        var islands=nodes.Where(node=>node.name=="public aisle-facing medicine assortment").ToArray();
        var bouquets=nodes.Where(node=>node.name.StartsWith("wrapped florist window bouquet ",StringComparison.Ordinal)).ToArray();
        var laundry=nodes.Where(node=>node.name=="organized cleaning stock").ToArray();
        var freezer=nodes.Where(node=>node.name.StartsWith("냉동 - ",StringComparison.Ordinal)).ToArray();
        if(baked && (islands.Length!=2 || bouquets.Length<4 || laundry.Length<12 || freezer.Length!=4))
            throw new InvalidOperationException($"Retail fitout anchors missing: {islands.Length} pharmacy faces, {bouquets.Length} bouquets, {laundry.Length} cleaning packs, {freezer.Length} freezer banks");
        var visibleMaterials=market.GetComponentsInChildren<MeshRenderer>()
            .Select(r=>r.sharedMaterial).Where(m=>m).Distinct()
            .GroupBy(m=>m.name).ToDictionary(g=>g.Key,g=>g.First());
        var volumes=new List<DisplayVolume>();
        foreach(var face in islands)
            volumes.Add(new DisplayVolume(face,new Bounds(new(0,.911f,-.295f),new(2.53f,.318f,.42f)),DepartmentStock.Pharmacy));
        foreach(var bouquet in bouquets)
            volumes.Add(new DisplayVolume(bouquet,new Bounds(new(0,.413f,0),new(.505f,.841f,.50f)),DepartmentStock.Florist));
        foreach(var product in laundry)
            volumes.Add(new DisplayVolume(product,new Bounds(new(0,.172f,0),new(.238f,.352f,.230f)),DepartmentStock.Laundry));
        int sectors=baked?TrimDepartmentBatches(market,volumes):0;

        foreach(var face in islands)
        {
            var replaced=volumes.First(volume=>volume.Frame==face);
            RetireDepartmentFaces(face,renderer=>replaced.Contains(renderer.bounds.center) &&
                DepartmentMaterial(renderer.sharedMaterial,DepartmentStock.Pharmacy));
            FittedAt(face, "public pharmacy display recase", Vector3.zero, 0,
                rig=>FitPharmacyIsland(rig,visibleMaterials,Array.IndexOf(islands,face)));
        }
        foreach(var bouquet in bouquets)
        {
            RetireDepartmentFaces(bouquet,_=>true);
            int kind=bouquet.name[^1]-'0';
            FittedAt(bouquet,"conditioned florist bouquet",Vector3.zero,0,rig=>FitCutFlowers(rig,kind));
        }
        foreach(var table in nodes.Where(node=>node.name=="florist low botanical table rounded worktop"))
        {
            if(table.position.y>0 || !table.TryGetComponent<MeshRenderer>(out var surface))continue;
            var bounds=surface.bounds;
            // Preserve the existing top and its collision. Fit the removable watering
            // pan and its folded visible apron directly to the original board edge.
            var lip=table.position-table.forward*(Mathf.Min(bounds.size.x,bounds.size.z)*.5f-.018f);
            lip.y=bounds.max.y-.009f;
            float width=Mathf.Max(bounds.size.x,bounds.size.z);
            var e=FittedAt(table.parent,"folded steel rail on florist bench",
                table.parent.InverseTransformPoint(lip),0,rig=>FitFloristBench(rig,width));
            e.rotation=table.rotation;
        }
        foreach(var product in laundry)
        {
            RetireDepartmentFaces(product,_=>true);
            int kind=product.position.y<.8f?(product.position.x<26?0:1):2;
            // Original category 22 assets turned 90 degrees to face the aisle.
            FittedAt(product,"moulded laundry package",Vector3.zero,-90,
                rig=>FitLaundryPack(rig,kind));
        }
        foreach(var shelf in nodes.Where(node=>node.name=="retail shelf folded rolled front"))
        {
            if(shelf.position.y>2 || Mathf.Abs(shelf.position.x-26f)>.3f)continue;
            FittedAt(shelf,"laundry shelf pusher and rolled foot",Vector3.zero,0,FitLaundryDeck);
        }
        int freezerShelves=0;
        foreach(var bank in freezer)
        {
            int family=bank.name.Contains("냉동만두")?20:bank.name.Contains("아이스크림")?21:
                bank.name.Contains("간편식")?22:23;
            foreach(var shelf in bank.GetComponentsInChildren<Transform>().Where(node=>node.name=="freezer shelf"))
            {
                var a=shelf.position-shelf.forward*.265f+Vector3.up*.041f;
                bool wire=family!=21 && shelf.position.y<1f;
                var rig=FittedAt(bank,"formed freezer deck divider and tray lip",bank.InverseTransformPoint(a),0,
                    frame=>FitFreezerDeck(frame,wire,family));
                rig.rotation=shelf.rotation;
                freezerShelves++;
            }
            foreach(var door in bank.GetComponentsInChildren<OutOfService.MarketSwingDoor>())
            {
                var pane=door.transform.Find("moving glass panel");
                if(!pane)continue;
                Vector3 anchor=pane.position-pane.forward*.009f;
                anchor.y=.135f;
                var rig=FittedAt(door.transform,"door-mounted cold glass tape and stop",door.transform.InverseTransformPoint(anchor),0,FitFreezerDoor);
                rig.rotation=pane.rotation;
            }
        }
        int films=FitFrozenFilms(market);
        var marker=new GameObject(DepartmentModel);
        marker.transform.SetParent(market,false);
        AssetDatabase.SaveAssets();
        Debug.Log($"Department fitout: {islands.Length} public pharmacy decks, {bouquets.Length} bouquets, {laundry.Length} laundry packages, {freezerShelves} freezer decks, {films} frozen stock renderers, {sectors} replaced legacy sectors.");
    }

    static Transform FittedAt(Transform parent,string name,Vector3 local,float yaw,Action<Transform> build)
    {
        // Mesh authoring utilities take world positions. Build at an identity
        // frame and then attach the finished assembly to the existing mount.
        var rig=new GameObject(name).transform;
        build(rig);
        rig.SetParent(parent,false);
        rig.localPosition=local;
        rig.localRotation=Quaternion.Euler(0,yaw,0);
        rig.localScale=new Vector3(1/parent.lossyScale.x,1/parent.lossyScale.y,1/parent.lossyScale.z);
        return rig;
    }

    static void RetireDepartmentFaces(Transform group,Func<MeshRenderer,bool> test)
    {
        foreach(var renderer in group.GetComponentsInChildren<MeshRenderer>())
        {
            if(!test(renderer) || !renderer.TryGetComponent<MeshFilter>(out var filter))continue;
            Object.DestroyImmediate(renderer); Object.DestroyImmediate(filter);
        }
    }

    static bool DepartmentMaterial(Material material,DepartmentStock stock)
    {
        if(!material)return false;
        string name=material.name.ToLowerInvariant();
        return stock switch
        {
            DepartmentStock.Pharmacy=> (name.Contains("pharmacy") || name.Contains("vitamin package") ||
                name.Contains("oral rinse")) && !name.Contains("island") && !name.Contains("oak") && !name.Contains("care_"),
            DepartmentStock.Florist=> name.Contains("petal diffuse") || name.Contains("florist wrap") ||
                name.Contains("florist tissue") || name.Contains("leaf fibre") || name.Contains("florist green"),
            _ => name.Contains("retail film") || name.Contains("detergent") || name.Contains("moulded closure") ||
                name.Contains("package cap") || name.Contains("pack_22") || name.Contains("pantry 22") ||
                name.Contains("seam printed fold") || name.StartsWith("laundry retail hdpe",StringComparison.Ordinal) ||
                name.StartsWith("cleaning closure resin",StringComparison.Ordinal) ||
                name.StartsWith("korean supermarket pack 27 variant ",StringComparison.Ordinal) ||
                name.StartsWith("consumer information 27-",StringComparison.Ordinal)
        };
    }

    static int TrimDepartmentBatches(Transform market,List<DisplayVolume> volumes)
    {
        int changed=0;
        using(new AssetDatabase.AssetEditingScope())
        foreach(var renderer in market.GetComponentsInChildren<MeshRenderer>())
        {
            if(!renderer.name.Contains(" sector ") || !renderer.TryGetComponent<MeshFilter>(out var filter))continue;
            var mesh=filter.sharedMesh;
            if(!mesh || !mesh.isReadable || mesh.subMeshCount!=1) continue;
            var matches=volumes.Where(volume=>renderer.bounds.SqrDistance(volume.Frame.position)<2.1f &&
                DepartmentMaterial(renderer.sharedMaterial,volume.Stock)).ToArray();
            if(matches.Length==0)continue;
            var vertices=mesh.vertices;
            var world=vertices.Select(renderer.transform.TransformPoint).ToArray();
            var indices=mesh.GetTriangles(0);
            var result=new List<int>(indices.Length);
            for(int i=0;i<indices.Length;i+=3)
            {
                int a=indices[i],b=indices[i+1],c=indices[i+2];
                bool removed=false;
                foreach(var volume in matches)
                {
                    if(!volume.Contains(world[a]) || !volume.Contains(world[b]) || !volume.Contains(world[c]))continue;
                    removed=true;break;
                }
                if(!removed){result.Add(a);result.Add(b);result.Add(c);}
            }
            if(result.Count==indices.Length)continue;
            var fit=Object.Instantiate(mesh);
            fit.SetTriangles(result,0,false);
            var bounds=new Bounds(result.Count>0?vertices[result[0]]:Vector3.zero,Vector3.zero);
            foreach(int index in result)bounds.Encapsulate(vertices[index]);
            fit.bounds=bounds;
            filter.sharedMesh=SaveDepartmentMesh("DepartmentTrimV1_"+mesh.name,fit);
            changed++;
        }
        return changed;
    }

    static Mesh SaveDepartmentMesh(string key,Mesh mesh)
    {
        string path=DepartmentFolder+key+".asset";
        mesh.name=key;
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!existing){AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);
        return existing;
    }

    static void ShelfLabel(Transform root,Material print,Vector3 p,Vector2 size)
    {
        if(!print)return;
        var q=Decor("store stock printed front panel",PrimitiveType.Quad,p,new(size.x,size.y,1),print,root);
        q.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }

    static Material FindDeptInk(Dictionary<string,Material> inks,string key)
        => inks.TryGetValue(key,out var material)?material:null;

    static void FitPharmacyIsland(Transform rig,Dictionary<string,Material> inks,int face)
    {
        var powder=ProductFinish("pharmacy ivory powder coated retail module",new(.71f,.76f,.716f),.36f,"Enamel");
        var kick=ProductFinish("pharmacy recessed bottle lane divider",new(.222f,.33f,.293f),.29f,"Polymer");
        var screen=TransparentMat("pharmacy etched acrylic push dividers",new(.70f,.79f,.74f,.25f));
        const float deck=.750f;
        var tray=MallMesh("dept_pharmacy_folded_case_v1",(v,u,t)=>{
            FinishCuboid(v,u,t,new(0,.009f,-.315f),new(2.38f,.018f,.385f));
            FinishQuad(v,u,t,new(-1.19f,.014f,-.509f),new(1.19f,.014f,-.509f),
                new(1.19f,.057f,-.473f),new(-1.19f,.057f,-.473f));
            FinishCuboid(v,u,t,new(0,.020f,-.500f),new(2.37f,.023f,.012f));
            FinishCuboid(v,u,t,new(0,.058f,-.149f),new(2.37f,.095f,.017f));
            MallTwoSides(v,u,t);
        });
        HandmadeProp("pharmacy angled return and removable shelf cassette",tray,new(0,deck,0),Vector3.one,powder,rig);
        for(int section=0;section<4;section++)
        {
            float start=-1.13f+section*.59f;
            int form=(section+face)%4;
            MerchBox("pharmacy lane back spring",new(start+.245f,deck+.052f,-.205f),
                new(.455f,.052f,.025f),kick,rig);
            if(section>0)MerchBox("pharmacy slimmer removable acrylic separator",new(start-.019f,deck+.047f,-.307f),
                new(.010f,.064f,.331f),screen,rig).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            for(int n=0;n<4;n++)
            for(int depth=0;depth<2;depth++)
            {
                if((section*9+face*3+n*6+depth)%17==12)continue;
                var position=new Vector3(start+.075f+n*.135f,deck+.019f,-.423f+depth*.144f);
                FitPharmacyProduct(rig,position,form,face,inks);
            }
        }
    }

    static void FitPharmacyProduct(Transform rig,Vector3 foot,int kind,int tone,Dictionary<string,Material> inks)
    {
        var shell=ProductFinish("neutral medicine card stock",new(.79f,.754f,.66f),.17f);
        var brown=ProductFinish("amber medicine mouth rinse",new(.35f,.23f,.141f),.39f,"Polymer");
        var white=ProductFinish("ribbed medical bottle cap",new(.61f,.68f,.637f),.26f,"Polymer");
        var film=ProductFinish("silver sterile laminated foils",new(.58f,.63f,.624f),.40f,"Polymer");
        Vector3 label;
        Vector2 labelSize;
        int ink;
        if(kind==0 || kind==1)
        {
            bool pump=kind==1;
            float w=pump?.065f:.066f,h=pump?.132f:.124f,d=pump?.043f:.052f;
            var body=StockLoft(pump?"dept_medicine_oval_pump":"dept_amber_short_shoulder",(a,y)=>{
                float r=y<.11f?Mathf.Lerp(.83f,1,y/.11f):Mathf.Lerp(1,.52f,Mathf.SmoothStep(0,1,(y-.67f)/.27f));
                return new(ProfilePower(Mathf.Cos(a),.57f)*w*.5f*r,y*h,ProfilePower(Mathf.Sin(a),.64f)*d*.5f*r);
            },24,9);
            HandmadeProp("moulded pharmacy shoulders and neck",body,foot,Vector3.one,pump?shell:brown,rig);
            var cap=StockLoft(pump?"dept_small_pump_cap":"dept_amber_cap",(a,y)=>{
                float r=(pump?.0128f:.0174f)*(1+.039f*Mathf.Cos(a*20))*Mathf.Lerp(1,.94f,y);
                return new(r*Mathf.Cos(a),y*(pump?.019f:.014f),r*Mathf.Sin(a));
            },40,2);
            HandmadeProp("ribbed pharmacy closure and tamper skirt",cap,foot+Vector3.up*(h-.002f),Vector3.one,white,rig);
            if(pump)MerchBox("metered soap actuator tip",foot+new Vector3(0,h+.019f,-.012f),new(.022f,.007f,.040f),white,rig);
            label=foot+new Vector3(0,h*.43f,-d*.5f-.0009f);
            labelSize=new(w*.78f,h*.40f);
            ink=pump?1:4;
        }
        else
        {
            bool pouch=kind==3;
            float width=pouch?.114f:.112f,height=pouch?.149f:.083f, depth=pouch?.018f:.059f;
            if(pouch)
            {
                var mesh=StockLoft("dept_flat_foil_patch_pouch",(a,y)=>{
                    float s=Mathf.Sin(a),c=Mathf.Cos(a);
                    float inflation=.12f+.88f*Mathf.Sin(Mathf.PI*y);
                    return new(ProfilePower(c,.22f)*width*.5f,y*height,
                        ProfilePower(s,.43f)*depth*.5f*inflation);
                },24,9);
                HandmadeProp("sterile dressing foil with pressed edge and soft load",mesh,foot,Vector3.one,film,rig);
                MerchBox("sealed upper crimp",foot+new Vector3(0,.143f,0),new(.111f,.009f,.003f),white,rig);
            }
            else
            {
                HandmadeProp("tuck end gauze carton scored corners",SoftShopEdge(new(width,height,depth)),
                    foot+Vector3.up*(height*.5f),Vector3.one,shell,rig);
                MerchBox("small tuck flap at shallow carton end",foot+new Vector3(width*.468f,height*.69f,0),
                    new(.004f,.035f,depth-.006f),white,rig);
            }
            label=foot+new Vector3(0,height*.53f,-depth*.5f-.0011f);
            labelSize=new(width*.88f,height*.73f);
            ink=pouch?7:2;
        }
        ShelfLabel(rig,FindDeptInk(inks,$"shop ink pharmacy_stock_{ink}_{tone%3} paper"),label,labelSize);
    }

    static void FitCutFlowers(Transform rig,int kind)
    {
        kind=Mathf.Clamp(kind,0,2);
        var paper=ProductFinish("korean kraft florist corner fold "+kind,
            kind==0?new(.59f,.423f,.249f):kind==1?new(.663f,.494f,.493f):new(.43f,.501f,.388f),.18f);
        var tissue=ProductFinish("florist sheer fibre tissue",new(.73f,.679f,.585f),.22f);
        var stem=ProductFinish("florist clipped leaves",new(.182f,.307f,.151f),.28f,"Canvas");
        var petals=ProductFinish("cut flower petal pigments "+kind,
            kind==0?new(.617f,.213f,.235f):kind==1?new(.80f,.724f,.56f):new(.51f,.646f,.74f),.29f,"Paper");
        var center=ProductFinish("cut flower inner pigments "+kind,
            kind==0?new(.73f,.392f,.389f):kind==1?new(.587f,.39f,.147f):new(.703f,.764f,.756f),.24f);
        var wrap=MallMesh("dept_folded_tissue_and_wrap_"+kind,(v,u,t)=>{
            int faces=7;
            for(int i=0;i<faces;i++)
            {
                float a=i*Mathf.PI*2/faces,b=(i+1)*Mathf.PI*2/faces;
                Vector3 P(float r,float y,float angle)=>new(r*Mathf.Cos(angle),y,r*Mathf.Sin(angle));
                var baseA=P(.059f,.013f,a);var baseB=P(.057f,.01f,b);
                var n1=P(.078f,.202f,a+.12f);var n2=P(.071f,.208f,b+.12f);
                float top=.45f+.072f*Mathf.Sin(a*2+kind*.51f);
                var corner=P(.173f+.031f*Mathf.Sin(a+kind),top,a+.23f);
                var fold=P(.155f,top-.071f,b+.09f);
                FinishQuad(v,u,t,baseA,n1,n2,baseB);
                FinishQuad(v,u,t,n1,corner,fold,n2);
            }
            MallTwoSides(v,u,t);
        });
        HandmadeProp("overlapping kraft panels with asymmetric fold corners",wrap,Vector3.zero,Vector3.one,paper,rig);
        HandmadeProp("thin inner tissue wrapping edge",wrap,new(0,.025f,0),new(.85f,.91f,.85f),tissue,rig);
        MerchBox("florist tied narrow textile band",new(0,.205f,0),new(.152f,.018f,.159f),stem,rig);
        var branches=MallMesh("dept_cut_herbarium_leaves_"+kind,(v,u,t)=>{
            for(int i=0;i<9;i++)
            {
                float a=i*2.39996f+kind*.5f;
                var direction=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var edge=Vector3.Cross(direction,Vector3.up)*(.022f+(i%3)*.007f);
                var p=direction*.049f+Vector3.up*(.418f+i%3*.028f);
                var mid=p+direction*.059f+Vector3.up*.053f;
                var tip=mid+direction*(.047f+i%2*.015f)+Vector3.up*.013f;
                FinishQuad(v,u,t,p,mid-edge,tip,mid+Vector3.up*.012f);
                FinishQuad(v,u,t,p,mid+Vector3.up*.012f,tip,mid+edge);
            }
            MallTwoSides(v,u,t);
        });
        HandmadeProp("irregular folded leaf margins",branches,Vector3.zero,Vector3.one,stem,rig);
        var flowers=MallMesh("dept_cut_flower_spread_"+kind,(v,u,t)=>{
            int heads=kind==0?8:kind==1?11:16;
            int lobes=kind==0?6:kind==1?9:4;
            for(int head=0;head<heads;head++)
            {
                float angle=head*2.39996f+kind*.37f;
                var p=new Vector3(.124f*Mathf.Cos(angle)*Mathf.Sqrt(head/(float)heads),
                    .524f+.108f*(1-head/(float)heads)+.036f*Mathf.Sin(angle*2.3f),
                    .120f*Mathf.Sin(angle)*Mathf.Sqrt(head/(float)heads));
                for(int petal=0;petal<lobes;petal++)
                {
                    var away=new Vector3(Mathf.Cos(petal*Mathf.PI*2/lobes+angle),0,Mathf.Sin(petal*Mathf.PI*2/lobes+angle));
                    var side=Vector3.Cross(away,Vector3.up)*(kind==0?.017f:.010f);
                    float length=kind==0?.037f:kind==1?.043f:.027f;
                    var bowl=p+away*length*.68f+Vector3.up*(kind==0?.031f:.008f);
                    var end=p+away*length+Vector3.up*(kind==0?.043f:.009f);
                    var fold=bowl+Vector3.up*.009f;
                    FinishQuad(v,u,t,p,bowl-side,end,fold);
                    FinishQuad(v,u,t,p,fold,end,bowl+side);
                }
            }
            MallTwoSides(v,u,t);
        });
        HandmadeProp("hand positioned tulip daisy or hydrangea corollas",flowers,Vector3.zero,Vector3.one,petals,rig);
        var cores=MallMesh("dept_cut_flower_centers_"+kind,(v,u,t)=>{
            int heads=kind==0?8:kind==1?11:16;
            for(int i=0;i<heads;i++){
                float a=i*2.39996f+kind*.37f,r=Mathf.Sqrt(i/(float)heads);
                var p=new Vector3(.124f*Mathf.Cos(a)*r,.533f+.108f*(1-i/(float)heads)+.036f*Mathf.Sin(a*2.3f),.120f*Mathf.Sin(a)*r);
                FinishCuboid(v,u,t,p,new(.011f,.012f,.011f));
            }
        });
        HandmadeProp("small flower stamens visible between curled petals",cores,Vector3.zero,Vector3.one,center,rig);
    }

    static void FitFloristBench(Transform rig,float width)
    {
        var steel=ProductFinish("florist zinc wet bench rolled edge",new(.335f,.392f,.351f),.44f,"Steel");
        var drain=ProductFinish("florist rinsed rubber water tray edge",new(.143f,.181f,.159f),.24f,"Polymer");
        HandmadeProp("shallow zinc wet bench replaceable folded nose",SoftShopEdge(new(width-.021f,.076f,.043f)),
            new(0,-.014f,-.003f),Vector3.one,steel,rig);
        foreach(int side in new[]{-1,1})
            MerchBox("drain cap below the rolled florist bench edge",
                new(side*(width*.5f-.084f),-.022f,-.026f),new(.026f,.024f,.007f),drain,rig);
    }

    static Vector3 DetergentSection(int kind,float width,float height,float depth,float angle,float y)
    {
        float taper=y<.08f?Mathf.Lerp(.88f,1f,y/.08f):Mathf.Lerp(1,.39f,Mathf.SmoothStep(0,1,(y-.65f)/.35f));
        float waist=.99f-.077f*Mathf.Exp(-Mathf.Pow((y-.52f)*6,2));
        float neck=kind<2?-.037f*Mathf.SmoothStep(0,1,(y-.62f)/.38f):0;
        return new(neck+ProfilePower(Mathf.Cos(angle),.45f)*width*.5f*taper*waist,y*height,
            ProfilePower(Mathf.Sin(angle),.54f)*depth*.5f*taper*(1-.044f*Mathf.Sin(y*19)));
    }

    static void FitLaundryPack(Transform rig,int kind)
    {
        var resin=ProductFinish("in-mould natural laundry jug "+kind,
            kind==0?new(.701f,.733f,.675f):kind==1?new(.242f,.413f,.394f):new(.44f,.489f,.601f),.36f,"Polymer");
        var lid=ProductFinish("ridged measuring closure laundry",new(.239f,.313f,.301f),.30f,"Polymer");
        float width=kind<2?.151f:.112f, height=kind<2?.205f:.174f,depth=kind<2?.094f:.074f;
        var body=StockLoft("dept_detergent_jug_"+kind,(a,y)=>DetergentSection(kind,width,height,depth,a,y),32,16);
        HandmadeProp("real detergent blow moulded shoulder and inset grip",body,Vector3.zero,Vector3.one,resin,rig);
        if(kind<2)
        {
            var path=new[]{new Vector3(.046f,.143f,.008f),new(.071f,.172f,.008f),
                new(.079f,.202f,.009f),new(.067f,.226f,.010f),new(.039f,.232f,.009f),
                new(.017f,.218f,.009f),new(-.007f,.196f,.008f)};
            StockPiping("through-opening integral jug grip","dept_laundry_open_handle",path,.0134f,resin,rig);
        }
        var cap=StockLoft("dept_detergent_measuring_cup",(a,y)=>{
            float r=.026f*(1+.025f*Mathf.Cos(a*24))*(1-.12f*y);
            return new(r*Mathf.Cos(a),.037f*y,r*Mathf.Sin(a));
        },48,3);
        HandmadeProp("injection moulded ridged measuring top",cap,new(kind<2?-.037f:0,height-.002f,0),Vector3.one,lid,rig);
        var label=MallMesh("dept_detergent_adhered_label_"+kind,(vertices,uv,triangles)=>{
            const int rows=8,cols=14;
            for(int row=0;row<=rows;row++)
            for(int col=0;col<=cols;col++)
            {
                float v=row/(float)rows,u=col/(float)cols;
                float span=.48f-.07f*Mathf.Pow(Mathf.Abs(v*2-1),6);
                float angle=Mathf.PI*1.5f+(u*2-1)*span;
                var point=DetergentSection(kind,width,height,depth,angle,Mathf.Lerp(.21f,.68f,v));
                vertices.Add(point+new Vector3(0,0,-.0012f));
                uv.Add(new Vector2(u,v));
                if(row==rows || col==cols)continue;
                int index=row*(cols+1)+col;
                triangles.AddRange(new[]{index,index+cols+1,index+1,index+1,index+cols+1,index+cols+2});
            }
        });
        HandmadeProp("conforming parody detergent label",label,Vector3.zero,Vector3.one,PackMaterial(27,kind==0?0:kind==1?3:5),rig);
    }

    static void FitLaundryDeck(Transform rig)
    {
        var edge=ProductFinish("laundry galvanised bin dark profile",new(.25f,.335f,.307f),.42f,"Steel");
        var rail=MallMesh("dept_laundry_dividers_and_shelf_bead",(v,u,t)=>{
            for(int i=0;i<5;i++){
                float x=(i-2)*.241f;
                FinishCuboid(v,u,t,new(x,.062f,-.011f),new(.012f,.073f,.490f));
                FinishCuboid(v,u,t,new(x,.039f,-.258f),new(.022f,.024f,.031f));
            }
            FinishCuboid(v,u,t,new(0,.024f,-.342f),new(1.51f,.013f,.012f));
        });
        HandmadeProp("individual laundry product lane channels and rounded clip nose",rail,Vector3.zero,Vector3.one,edge,rig);
    }

    static void FitFreezerDeck(Transform rig,bool wire,int family)
    {
        var metal=ProductFinish("cooled retail cabinet powder finish "+family,
            family==20?new(.32f,.396f,.431f):family==21?new(.43f,.512f,.517f):
            family==22?new(.291f,.353f,.378f):new(.378f,.473f,.444f),.43f,"Steel");
        var beam=MallMesh("dept_refrigerated_stock_division_"+wire,(v,u,t)=>{
            foreach(int leaf in new[]{-3,-2,-1,0,1,2})
            {
                float x=(leaf+.5f)*1.067f;
                FinishCuboid(v,u,t,new(x,-.012f,.015f),new(1.027f,.032f,.033f));
                FinishCuboid(v,u,t,new(x,.018f,.007f),new(1.027f,.011f,.018f));
                if(!wire)
                {
                    foreach(float dx in new[]{-.25f,.25f})
                    {
                        FinishCuboid(v,u,t,new(x+dx,.010f,.106f),new(.011f,.028f,.195f));
                        FinishCuboid(v,u,t,new(x+dx,.025f,.019f),new(.021f,.018f,.034f));
                    }
                }
                else
                {
                    for(int i=-4;i<=4;i++)
                        FinishCuboid(v,u,t,new(x+i*.111f,.054f,.015f),new(.006f,.091f,.007f));
                    FinishCuboid(v,u,t,new(x,.099f,.015f),new(1.01f,.008f,.011f));
                }
            }
        });
        HandmadeProp(wire?"wire bag basket detachable rails":"extruded shelf front and stop rails",beam,
            Vector3.zero,Vector3.one,metal,rig);
    }

    static void FitFreezerDoor(Transform rig)
    {
        var trim=ProductFinish("satin cold glass bottom plate",new(.287f,.355f,.364f),.47f,"Steel");
        var frost=TransparentMat("frozen door breathing edge condensed haze",new(.64f,.768f,.81f,.07f));
        HandmadeProp("raised anodised door lower glazing retainer",SoftShopEdge(new(.917f,.045f,.019f)),
            Vector3.zero,Vector3.one,trim,rig);
        var faded=Decor("narrow inner haze stripe",PrimitiveType.Quad,new(0,.057f,.006f),new(.897f,.063f,1),frost,rig);
        faded.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }

    static int FitFrozenFilms(Transform market)
    {
        int count=0;
        var packets=new Dictionary<string,(Mesh Mesh,Vector3[] Finished)>();
        var converted=new Dictionary<Mesh,Mesh>();
        using(new AssetDatabase.AssetEditingScope())
        foreach(var renderer in market.GetComponentsInChildren<MeshRenderer>())
        {
            if(!renderer.sharedMaterial || !renderer.TryGetComponent<MeshFilter>(out var filter))continue;
            var parts=renderer.sharedMaterial.name.Split('_');
            if(parts.Length!=3 || parts[0]!="FrozenFilm" || !int.TryParse(parts[1],out int family) ||
                !int.TryParse(parts[2],out int variant)) continue;
            var original=filter.sharedMesh;
            if(!original || original.subMeshCount!=1 || !original.isReadable)continue;
            string key=renderer.sharedMaterial.name;
            if(!packets.TryGetValue(key,out var data))
            {
                var master=AssetDatabase.LoadAssetAtPath<Mesh>(DepartmentFolder+key+".asset");
                if(!master)continue;
                var profile=master.vertices;
                for(int i=0;i<profile.Length;i++)
                {
                    var p=profile[i];
                    float y=p.y;
                    float realLoad=family==20?(variant==1?.94f:1.19f):family==23?
                        Mathf.Lerp(1.15f,.81f,Mathf.SmoothStep(0,1,(y-.41f)*2.0f)):.91f;
                    float crease=Mathf.Exp(-Mathf.Pow((Mathf.Abs(p.x)-.384f)*16,2));
                    float mid= Mathf.Sin(Mathf.PI*Mathf.Clamp01(y));
                    p.z*=1+(realLoad-1)*mid;
                    p.z*=1-.088f*crease*mid+mid*.071f*Mathf.Sin(p.x*14+y*17+variant*.7f);
                    p.x*=1-.042f*mid*Mathf.Pow(Mathf.Abs(p.x*2),6);
                    profile[i]=p;
                }
                data=(master,profile);packets.Add(key,data);
            }
            if(original==data.Mesh)
            {
                if(!converted.TryGetValue(original,out var updated))
                {
                    updated=Object.Instantiate(original);updated.vertices=data.Finished;
                    updated.RecalculateBounds();updated.RecalculateNormals();updated.RecalculateTangents();
                    updated=SaveDepartmentMesh("DepartmentColdFormV1_"+key,updated);
                    converted.Add(original,updated);
                }
                filter.sharedMesh=updated;
                count++;
            }
            else if(renderer.name.Contains(" sector ") && MoveColdBatch(original,data.Mesh,data.Finished,out var batch))
            {
                filter.sharedMesh=SaveDepartmentMesh("DepartmentColdStockV1_"+original.name,batch);
                count++;
            }
        }
        return count;
    }

    static bool MoveColdBatch(Mesh merged,Mesh source,Vector3[] finished,out Mesh output)
    {
        output=null;
        int size=source.vertexCount;
        if(merged.vertexCount%size!=0) return false;
        int copies=merged.vertexCount/size;
        var src=source.GetTriangles(0);
        var target=merged.GetTriangles(0);
        if(target.Length!=src.Length*copies)return false;
        for(int block=0;block<copies;block++)
        for(int i=0;i<src.Length;i++)
            if(target[block*src.Length+i]!=src[i]+block*size)return false;
        var local=source.vertices;
        var verts=merged.vertices;
        int x=Enumerable.Range(1,size-1).OrderByDescending(i=>(local[i]-local[0]).sqrMagnitude).First();
        int y=Enumerable.Range(1,size-1).OrderByDescending(i=>Vector3.Cross(local[x]-local[0],local[i]-local[0]).sqrMagnitude).First();
        var normal=Vector3.Cross(local[x]-local[0],local[y]-local[0]);
        int z=Enumerable.Range(1,size-1).OrderByDescending(i=>Mathf.Abs(Vector3.Dot(normal,local[i]-local[0]))).First();
        if(Mathf.Abs(Vector3.Dot(normal,local[z]-local[0]))<1e-5f)return false;
        Matrix4x4 Basis(Vector3[] geometry,int start)
        {
            var matrix=Matrix4x4.identity;
            var origin=geometry[start];
            matrix.SetColumn(0,geometry[start+x]-origin);matrix.SetColumn(1,geometry[start+y]-origin);
            matrix.SetColumn(2,geometry[start+z]-origin);
            return matrix;
        }
        var sourceInverse=Basis(local,0).inverse;
        for(int block=0;block<copies;block++)
        {
            int start=block*size;
            Matrix4x4 transform=Basis(verts,start)*sourceInverse;
            for(int i=0;i<size;i++)verts[start+i]+=transform.MultiplyVector(finished[i]-local[i]);
        }
        output=Object.Instantiate(merged);
        output.vertices=verts;
        output.RecalculateBounds();output.RecalculateNormals();output.RecalculateTangents();
        return true;
    }
}
