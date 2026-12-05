using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using OutOfService;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    const string ProduceRefit = "Fresh produce wall merchandising refit";
    static readonly string[] RefitBayNames = { "잎채소", "버섯", "손질채소", "과일", "샐러드" };
    static readonly string[][] RefitTicketNames = {
        new[] {"적상추","깻잎","로메인","모둠 쌈"},
        new[] {"표고","새송이","양송이","느타리","팽이"},
        new[] {"손질 대파","깐감자","요리용 채소","깐마늘","브로콜리","애호박","가지","적양배추"},
        new[] {"사과","신고배","귤","세척 사과","바나나"},
        new[] {"어린잎","양상추 믹스","채소 샐러드"}
    };

    internal static void RefitProduceWall(Transform market)
    {
        if (market.Find(ProduceRefit)) return;
        var bays = RefitBayNames.Select(name =>
            market.Find("청과 벽면 - " + name)).ToArray();
        if (bays.Any(bay => !bay))
            throw new InvalidOperationException("The five fresh produce bays could not be found");

        var work = new GameObject(ProduceRefit).transform;
        work.SetParent(market, false);
        var source = market.GetComponentsInChildren<Transform>(true);
        var batches = source.Where(IsRetailStockSector).ToArray();
        int count = 0, trimmed = 0;
        for (int type = 0; type < bays.Length; type++)
        {
            Transform bay = bays[type];
            var decks = bay.GetComponentsInChildren<BoxCollider>(true)
                .Where(box => box.name == "sloping produce shelf").OrderBy(box => box.bounds.center.y).ToArray();
            if (decks.Length < 3 || decks.Length > 4)
                throw new InvalidOperationException($"Unexpected number of physical shelves in {bay.name}: {decks.Length}");
            var bayBounds = decks[0].bounds;
            bool InsideStock(Vector3 p) => p.x > -46.65f && p.x < -44.54f &&
                p.z > bayBounds.min.z-.08f && p.z < bayBounds.max.z+.08f &&
                p.y > .378f && p.y < 2.82f;
            var nearbyBatches = batches.Where(node => node && node.TryGetComponent<MeshRenderer>(out var r) &&
                r.bounds.Intersects(new Bounds(new Vector3(-45.62f,1.54f,bayBounds.center.z),
                new Vector3(2.14f,2.50f,bayBounds.size.z+.2f)))).ToArray();
            trimmed += ClipStoredTriangles(nearbyBatches, "FreshWallReplacedStock" + type, InsideStock,
                material => !KeepProduceFixture(material.name));

            foreach (var oldUnit in bay.Cast<Transform>().Where(node =>
                node.name.Contains(" - varied physical retail pack",StringComparison.Ordinal) ||
                node.name.StartsWith("chilled retail produce ",StringComparison.Ordinal) ||
                node.name.StartsWith("Poly Haven CC0 - ",StringComparison.Ordinal) ||
                node.name is "간편채소 투명 용기" or "적양배추 반통 밀봉" or "양배추 반통 밀봉").ToArray())
            {
                if(!oldUnit.GetComponentInChildren<Collider>(true)) Object.DestroyImmediate(oldUnit.gameObject);
            }

            var legacyRenderers = bay.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r && InsideStock(r.bounds.center) && !r.GetComponent<Collider>() &&
                    !KeepProduceFixture(r.name) && !r.GetComponent<TextMesh>()).ToArray();
            foreach (var old in legacyRenderers)
            {
                if (old.TryGetComponent<MeshFilter>(out var mf)) Object.DestroyImmediate(mf);
                Object.DestroyImmediate(old);
            }

            var trim = new GameObject("Refrigerated bay " + RefitBayNames[type]).transform;
            trim.SetParent(work, false);
            InstallProduceFixture(market, bay, trim, decks, type);
            for (int tier = 0; tier < decks.Length; tier++)
                count += FaceRefittedShelf(decks[tier], trim, type, tier);
        }

        foreach (var replaced in source.Where(node => node &&
            (node.name is "three edible leaf silhouettes under a folded clear sleeve" or
             "leaf cooler internal fluorescent strip linear aisle practical")).ToArray())
            Object.DestroyImmediate(replaced.gameObject);
        RegisterFreshWallVisibility(market, work);
        Debug.Log($"Fresh wall refit: {bays.Length} bays and {count} retail units; replaced stock in {trimmed} sectors.");
    }

    static void RegisterFreshWallVisibility(Transform market,Transform work)
    {
        var renderers=work.GetComponentsInChildren<MeshRenderer>(true);
        var rowStock=renderers.Where(r=>r.GetComponentsInParent<Transform>()
            .Any(n=>n.name=="refrigerated shelf stock by category")).ToArray();
        int stockLayer=LayerMask.NameToLayer("Market Stock Silhouettes");
        if(stockLayer>=0)
            foreach(var r in rowStock) r.gameObject.layer=stockLayer;
        if(market.TryGetComponent<MarketDetailVisibility>(out var details))
            details.portableStock=(details.portableStock??Array.Empty<Renderer>()).Where(r=>r).Concat(rowStock).Distinct().ToArray();
        if(market.TryGetComponent<MarketWestSlabVisibility>(out var slabs))
        {
            slabs.staticStock=slabs.staticStock.Where(r=>r).Concat(renderers).Distinct().ToArray();
            slabs.staticLights=slabs.staticLights.Where(l=>l && l.enabled)
                .Concat(work.GetComponentsInChildren<Light>(true).Where(l=>l.enabled)).Distinct().ToArray();
        }
    }

    static bool IsRetailStockSector(Transform node) =>
        node.name.StartsWith("Small props sector ",StringComparison.Ordinal) ||
        node.name.StartsWith("Stock silhouette sector ",StringComparison.Ordinal);

    static bool KeepProduceFixture(string name) => name is "sloping produce shelf" or "shelf front lip" or
        "dark refrigerated base" or "woodgrain fascia" or "inclined chiller stock support" or
        "prepared vegetable rear stock support" or "rear salad shelf riser" ||
        name.Contains("matte graphite chiller liner",StringComparison.Ordinal);

    static void InstallProduceFixture(Transform market, Transform bay, Transform trim, BoxCollider[] decks, int type)
    {
        var extent = decks[0].bounds;
        float z = extent.center.z, span = extent.size.z;
        var steel = ProductFinish("Produce case dark folded stainless", new(.29f,.32f,.30f), .33f, "Steel");
        var rail = ProductFinish("Produce case black food-safe shelf trim", new(.11f,.145f,.126f), .21f, "Polymer");
        var face = ProductFinish("Fresh case chilled off-white enamel", new(.63f,.66f,.58f), .26f, "Enamel");
        var print = new Color(.84f,.89f,.78f);
        var stripe = ProductFinish("Fresh case dark green category trim", new(.105f,.235f,.148f), .27f, "Enamel");

        MerchBox("chiller liner with removable rear panel", new(-46.57f,1.76f,z),new(.047f,2.46f,span),face,trim);
        MerchBox("vented powdercoat canopy",new(-45.77f,2.95f,z),new(1.76f,.161f,span+.12f),steel,trim);
        MerchBox("matching green header glass-free case",new(-45.08f,3.079f,z),new(.16f,.17f,span+.16f),stripe,trim);
        foreach (int side in new[] {-1,1})
            MerchBox("radius profile by cooler bay end",new(-45.62f,1.69f,z+side*(span*.5f+.031f)),
                new(1.77f,2.38f,.079f),rail,trim);

        var grille = MallMesh("fresh_case_vent_refit_" + type,(v,u,t) => {
            foreach (int section in Enumerable.Range(0,Mathf.FloorToInt(span/.108f)))
                FinishCuboid(v,u,t,new Vector3(0,-.032f,-span*.5f+.052f+section*.108f),new(.031f,.078f,.079f));
        });
        HandmadeProp("segmented removable return-air slots",grille,new Vector3(-44.917f,.50f,z),Vector3.one,rail,trim);
        foreach (var deck in decks)
        {
            MerchBox("case replaceable stainless pricing channel",new(-44.811f,deck.transform.position.y-.126f,z),
                new(.046f,.073f,span),steel,trim);
        }

        // The matching fixture and down-facing emitter are contained inside this cabinet.
        if (type is 0 or 1 or 2 or 3 or 4)
        {
            foreach (var old in bay.GetComponentsInChildren<Light>(true))
                if (old.name is "stock case night light" or "refrigerated case shelf wash") old.enabled = false;
            foreach (var old in bay.GetComponentsInChildren<MeshRenderer>(true))
                if (old.name=="recessed case linear lens" ||
                    old.name.StartsWith("installed lettering case_section_",StringComparison.Ordinal) ||
                    old.name.StartsWith("installed lettering crop_shelf_",StringComparison.Ordinal))
                    Object.DestroyImmediate(old);
            var diffuser = RetailSurface("chilled case low-voltage opal", new(.51f,.60f,.54f),0,.34f);
            diffuser.EnableKeyword("_EMISSION");
            diffuser.SetColor("_EmissionColor",new Color(.60f,.73f,.65f));
            int segments = type == 0 ? 1 : 2;
            for (int i = 0; i < segments; i++)
            {
                float centre = z + (i-(segments-1)*.5f)*span/segments*.78f;
                MerchBox("integrated cold case lens",new(-45.12f,2.853f,centre),new(.105f,.029f,span/segments*.79f),diffuser,trim);
                var bulb = new GameObject("shielded cabinet light",typeof(Light)).GetComponent<Light>();
                bulb.transform.SetParent(trim,false);
                bulb.transform.position = new Vector3(-45.10f,2.831f,centre);
                bulb.transform.rotation = Quaternion.LookRotation(new Vector3(-.39f,-1f,0));
                bulb.type = LightType.Spot;
                bulb.color = new Color(.87f,.95f,.90f);
                bulb.spotAngle = 117;
                bulb.innerSpotAngle = 96;
                bulb.range = 4.1f;
                bulb.intensity = type == 0 ? 3.85f : type==3 ? 2.8f : 3.05f;
                bulb.shadows = LightShadows.None;
            }
        }

        string title = type == 0 ? "쌈채소 · 잎채소" : RefitBayNames[type];
        MarketLocalLetter(trim,market,title,new Vector3(-44.991f,3.08f,z),-90,.161f,print);
    }

    static int FaceRefittedShelf(BoxCollider deck, Transform bay, int type, int tier)
    {
        var row = new GameObject("refrigerated shelf stock by category").transform;
        row.SetParent(bay,false);
        row.position = deck.bounds.center;
        float span = deck.bounds.size.z;
        float edges = type == 0 ? .12f : .22f;
        int families = type==2?4:RefitTicketNames[type].Length;
        int count = 0;
        for (int family = 0; family < families; family++)
        {
            float lane = (span-2*edges)/families;
            float center = row.position.z-(span-2*edges)*.5f+(family+.5f)*lane;
            int style = type==2 && tier<2 ? 4+family : family;
            int facings = Mathf.FloorToInt((lane-.10f)/(type==0 ? .27f : .29f));
            for (int i = 0; i < facings; i++)
            {
                int seed = type*3251+tier*167+family*43+i*7;
                float z = center+((i+.5f)/facings-.5f)*(lane-.08f);
                AddFreshFacing(deck,row,type,tier,style,seed,-45.15f,z);
                count++;
                if ((tier == 0 || type == 3 || type == 0) && (i+family+tier)%4!=2)
                {
                    AddFreshFacing(deck,row,type,tier,style,seed+11,-45.66f,z+.021f);
                    count++;
                }
            }

            var ink = FreshRefitLabel(type,style,true);
            var ticket = HandmadeProp("printed price insert in the shelf edge channel", MallMesh("fresh_shelf_ticket_reading_face",(v,u,t) => {
                    FinishQuad(v,u,t,new(-.5f,-.5f,0),new(.5f,-.5f,0),new(.5f,.5f,0),new(-.5f,.5f,0));
                    for(int uv=0;uv<u.Count;uv++) u[uv]=new Vector2(1-u[uv].x,u[uv].y);
                }),
                new Vector3(-44.782f,deck.transform.position.y-.124f,center),new(.154f,.059f,1),ink,row);
            ticket.transform.rotation=Quaternion.Euler(0,90,0);
        }
        MergeMapStock(row,$"west_case_{type}_tier_{tier}");
        foreach(var stalk in row.GetComponentsInChildren<Transform>(true)
            .Where(t=>t.name=="fresh mushroom" && t.childCount==0).ToArray())
            Object.DestroyImmediate(stalk.gameObject);
        return count;
    }

    static Material FreshRefitLabel(int type,int style,bool price=false)
    {
        int[] starts = {0,4,9,17,22};
        int cell=starts[type]+style;
        var label=RetailSurface($"west chiller label {cell} {(price?"shelf rail":"package")}",Color.white,0,.19f);
        if (label.mainTexture) return label;
        label.mainTexture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/OutOfService/Art/Textures/fresh_wall_refit_labels_v1.png");
        if (!label.mainTexture) throw new InvalidOperationException("Missing the original produce label atlas");
        label.SetTextureScale("_BaseMap",new Vector2(.1378f,.120f));
        label.SetTextureOffset("_BaseMap",new Vector2(cell%7/7f+.0025f,1-(cell/7+(price?4:0)+1)*.125f+.0025f));
        return label;
    }

    static void AddFreshFacing(BoxCollider deck,Transform row,int type,int tier,int style,int seed,float x,float z)
    {
        bool loose = type==3 && style!=3 || type==0 && tier==0 && style!=3 || type==2 && style>=4;
        bool soft = type==0 && !loose || type==1 && style>=3 || type==2 && style<2;
        float lift = loose ? .004f : soft ? .038f : .014f;
        var p=new Vector3(x,deck.transform.position.y+.048f-(x+45.8f)*Mathf.Tan(9*Mathf.Deg2Rad)+lift,z);
        var sku = new GameObject(RefitTicketNames[type][style]+" - chilled retail unit").transform;
        sku.SetParent(row,false);
        sku.position = p;
        float w = type switch { 0 => .24f, 1 => style==4?.147f:.222f, 3 => .222f, 4 => style==2?.256f:.193f, _=> .201f };
        float l = type switch { 0 => style==2?.292f:.242f, 1 => style==4?.30f:.241f, 3=> .246f, _=> .247f };
        w *= .967f+ProduceNoise(seed,9)*.065f;
        float fill = type==1 ? (style==4?.068f:.094f) : loose ? .095f : type==0 ? .137f : .108f;
        var tray = ProductFinish(type==4?"recycled clear clamshell base":type==3?"slate sloped field crate":"rigid ribbed pulp punnet",
            type==4?new(.29f,.34f,.29f):type==3?new(.17f,.20f,.16f):new(.16f,.178f,.149f),.23f,"Polymer");
        if (!soft)
            HandmadeProp("sculpted tray with tapered corners",ProduceShell(false,loose),p,new(w,.027f,l),tray,sku);

        if (type==0 || type==4) FillRefittedLeaves(sku,p,w,l,style,seed,type==4);
        else if (type==1) FillRefittedFungi(sku,p,w,l,style,seed);
        else if (type==2) FillRefittedPrepared(sku,p,w,l,style,seed);
        else FillRefittedFruit(sku,p,w,l,style,seed);

        if (!loose)
        {
            var hood=HandmadeProp(soft?"thin folded produce pouch":"thermoformed lid with rounded rim",
                ProduceShell(true,soft),p,new(w+.003f,fill,l+.004f),ChilledWrap(),sku);
            hood.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            var label=Decor("Korean retail weight and product label",PrimitiveType.Quad,
                p+new Vector3(style%2==0?-.019f:.016f,fill+.002f,l*.18f),
                new Vector3(w*(type==1?.48f:.79f),.042f,1),FreshRefitLabel(type,style),sku);
            label.transform.rotation=Quaternion.Euler(90,(style%3-1)*3,0);
            if (soft)
            {
                var seal=ProductFinish("crimped folded sleeve seal",new(.42f,.54f,.45f),.37f,"Polymer");
                MerchBox("folded film seam",p+new Vector3(0,.019f,-l*.48f),new(w,.007f,.014f),seal,sku);
            }
        }
        float slope = loose ? -8f : soft ? -28f : -16f;
        sku.rotation = Quaternion.Euler(0,-90+(ProduceNoise(seed,4)-.5f)*12f,0) *
            Quaternion.Euler(slope,0,(ProduceNoise(seed,3)-.5f)*7f);
    }

    static void FillRefittedLeaves(Transform pack,Vector3 p,float w,float l,int style,int seed,bool torn)
    {
        int leaves = torn ? 12 : 9;
        for (int i=0;i<leaves;i++)
        {
            int green = (style==1) ? 1 : (style==0 && i%3!=0) ? 2 : (i%5==0 ? 1 : 0);
            float yaw = torn ? i*119 + seed%33 : (i-4)*22 + (seed%7-3)*4;
            float height = .014f+(i%5)*.010f;
            var stem = p+new Vector3((ProduceNoise(seed+i,5)-.5f)*w*.48f,height,
                (ProduceNoise(seed+i,7)-.61f)*l*.48f);
            var leaf = HandmadeProp(torn?"torn layered salad leaves":"loose folded leaf with curved veins",
                SsamLeafForm(green,i%2),stem,
                new(w*(torn?.29f:.48f),torn?.67f:1.09f,l*(torn?.3f:.59f)),SsamLeafInk(green),pack);
            leaf.transform.rotation=Quaternion.Euler(
                (ProduceNoise(seed+i,7)-.5f)*31,yaw,(ProduceNoise(seed+i,1)-.5f)*56f);
        }
    }

    static void FillRefittedFungi(Transform pack,Vector3 p,float w,float l,int style,int seed)
    {
        int pieces = style switch {0=>5,1=>3,2=>7,3=>8,_=>18};
        for (int i=0;i<pieces;i++)
        {
            float rx=ProduceNoise(seed+i*23,2),rz=ProduceNoise(seed+i*17,6);
            float s= .79f+ProduceNoise(seed+i*11,3)*.38f;
            bool delicate=style>=3;
            float capSize = new[] {.071f,.055f,.044f,.042f,.013f}[style]*s;
            float stalkWidth = new[] {.015f,.032f,.020f,.011f,.0035f}[style]*s;
            float h = new[] {.036f,.087f,.051f,.067f,.103f}[style]*s;
            float spacingX=style==4?w*.65f:w*.63f;
            float spacingZ=style==4?l*.37f:l*.66f;
            var center=p+new Vector3((rx-.5f)*spacingX,.026f,(rz-.5f)*spacingZ);
            var group=new GameObject("fresh mushroom").transform;
            group.SetParent(pack,false);
            group.position=center;
            var stem=ProductFinish("cream fungal stem with fine fibres",new(.83f,.77f,.62f),.24f,"Paper");
            var cap = ProductFinish("chiller mushroom cap "+style,new[]{
                new Color(.43f,.278f,.166f),new Color(.52f,.40f,.26f),new Color(.84f,.80f,.70f),
                new Color(.49f,.43f,.38f),new Color(.82f,.74f,.62f)}[style],.26f,"Paper");
            HandmadeProp("tapered stalk lifted into the cap",HarvestBody(4,i%4),center+Vector3.up*(h*.45f),
                new(stalkWidth,h,stalkWidth),stem,group);
            HandmadeProp("ridged folded mushroom cap",FreshFungiCap(style,i%2),center+Vector3.up*(h*.92f),
                new(capSize,capSize*.34f,capSize*(delicate?.78f:.97f)),cap,group);
            group.rotation=Quaternion.Euler(delicate ? 51+rz*34 : style==1?74+rz*12:rx*32-16,rx*344,rz*31-15);
        }
    }

    static Mesh FreshFungiCap(int style,int form) => MallMesh($"refrigerated_fungus_cap_{style}_{form}",(v,u,t) => {
        const int spokes=18, rings=7;
        for(int i=0;i<=rings;i++)
        for(int j=0;j<=spokes;j++)
        {
            float profile=i/(float)rings, a=j/(float)spokes*Mathf.PI*2;
            float radius=Mathf.Sin(profile*Mathf.PI)*.5f;
            if(style==3) radius*=.88f+.12f*Mathf.Sin(a*3+form);
            float y = Mathf.Cos(profile*Mathf.PI)*.84f+.083f*Mathf.Cos(a*6+form)*radius;
            if(style!=2) y*=.61f;
            v.Add(new(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius*(style==3?.87f:1f)));
            u.Add(new(j/(float)spokes,profile));
            if(i==rings || j==spokes) continue;
            int k=i*(spokes+1)+j;
            t.AddRange(new[]{k,k+spokes+1,k+1,k+1,k+spokes+1,k+spokes+2});
        }
    });

    static void FillRefittedPrepared(Transform pack,Vector3 p,float w,float l,int style,int seed)
    {
        if(style>=4)
        {
            FillWholeVegetableTray(pack,p,w,l,style,seed);
            return;
        }
        if (style < 3)
        {
            FillVegetablePack(6+style,seed,w,l,p+new Vector3(0,.008f,0),pack);
            return;
        }
        var clove=RetailSurface("peeled garlic satin ivory",new(.89f,.81f,.64f),0,.36f);
        for (int i=0;i<11;i++)
        {
            var point=p+new Vector3((i%4-1.5f)*w*.18f,.039f,(i/4-1)*l*.26f);
            var bulb=HandmadeProp("irregular peeled garlic clove",HarvestBody(4,i%5),point,
                new(.035f,.028f,.053f),clove,pack);
            bulb.transform.rotation=Quaternion.Euler(0, seed*9+i*126, (i%3-1)*15);
        }
    }

    static void FillWholeVegetableTray(Transform pack,Vector3 p,float w,float l,int style,int seed)
    {
        if(style==4)
        {
            var flower=ProductFinish("matte broccoli crown",new(.12f,.27f,.094f),.22f,"Enamel");
            var stalk=RetailSurface("fresh broccoli stalk",new(.44f,.60f,.28f),0,.25f);
            for(int head=0;head<2;head++)
            {
                var center=p+new Vector3((head-.5f)*w*.45f,.042f,(head-.5f)*l*.20f);
                HandmadeProp("broccoli stem supporting floret clusters",HarvestBody(7,seed%4),center,
                    new(.038f,.068f,.037f),stalk,pack);
                for(int j=0;j<7;j++)
                {
                    var offset=Quaternion.Euler(0,j*137.5f,0)*Vector3.forward*(j==0?.006f:.036f);
                    HandmadeProp("closely joined broccoli buds",FreshFungiCap(1,j%2),center+offset+Vector3.up*.039f,
                        new(.050f,.028f,.044f),flower,pack);
                }
            }
            return;
        }
        if(style==7)
        {
            var cabbage=ProductFinish("red cabbage waxed purple outer bracts",new(.33f,.13f,.24f),.29f,"Polymer");
            for(int j=0;j<2;j++)
            {
                var center=p+new Vector3((j-.5f)*.10f,.078f,(j-.5f)*.042f);
                HandmadeProp("rounded purple cabbage core",HarvestBody(0,(seed+j)%5),center,
                    new(.102f,.098f,.097f),cabbage,pack);
                for(int leaf=0;leaf<4;leaf++)
                {
                    float angle=leaf*90+j*21;
                    var radial=Quaternion.Euler(0,angle,0)*Vector3.forward;
                    var outer=HandmadeProp("red cabbage outer leaf folds",SsamLeafForm(0,leaf%2),
                        center-radial*.042f-Vector3.up*.039f,new(.078f,.89f,.087f),cabbage,pack);
                    outer.transform.rotation=Quaternion.Euler(0,angle,0)*Quaternion.Euler(-42,0,0);
                }
            }
            return;
        }

        Material surface=style==5?HarvestSkin(7):
            ProductFinish("eggplant aubergine satin coloured skin",new(.25f,.095f,.32f),.34f,"Enamel");
        var stem=RetailSurface("cut aubergine and squash stems",new(.28f,.45f,.16f),0,.32f);
        for(int k=0;k<3;k++)
        {
            var center=p+new Vector3((k-1)*w*.29f,.061f,(ProduceNoise(seed+k,2)-.5f)*.035f);
            var vegetable=HandmadeProp(style==5?"light green short curved squash":"purple eggplant with larger rounded base",
                HarvestBody(style==5?7:0,(k+seed)%5),center,
                new(style==5?.051f:.064f,l*(.61f+.09f*ProduceNoise(seed+k,5)),.052f),surface,pack);
            vegetable.transform.rotation=Quaternion.Euler(90,(k-1)*9,6);
            var end=HandmadeProp("matte stem and calyx",HarvestBody(4,k),center+new Vector3(0,.007f,l*.30f),
                new(.033f,.031f,.029f),stem,pack);
            end.transform.rotation=vegetable.transform.rotation;
        }
    }

    static void FillRefittedFruit(Transform pack,Vector3 p,float w,float l,int style,int seed)
    {
        if(style==4)
        {
            var bowl=RetailSurface("market banana peel with small freckles",new(.76f,.58f,.12f),0,.28f);
            var tips=RetailSurface("banana dried stems",new(.29f,.24f,.115f),0,.33f);
            var curved=MallMesh("whole_ripening_banana",(v,u,t)=>{
                const int rings=18,sides=12;
                for(int r=0;r<=rings;r++)
                for(int j=0;j<=sides;j++)
                {
                    float f=r/(float)rings,a=j*2*Mathf.PI/sides;
                    float radius=Mathf.Lerp(.21f,.49f,Mathf.Sin(f*Mathf.PI));
                    v.Add(new(Mathf.Cos(a)*radius+.9f*Mathf.Sin(f*Mathf.PI),
                        Mathf.Sin(a)*radius,f-.5f));
                    u.Add(new(j/(float)sides,f));
                    if(r==rings||j==sides)continue;
                    int i=r*(sides+1)+j;t.AddRange(new[]{i,i+1,i+sides+1,i+1,i+sides+2,i+sides+1});
                }
            });
            for(int k=0;k<4;k++)
            {
                Vector3 center=p+new Vector3((k-1.4f)*w*.18f,.047f+k*.005f,(k-1.5f)*.008f);
                var banana=HandmadeProp("curved tapered banana with raised tip",curved,center,
                    new(.039f,.038f,l*(.72f+k*.03f)),bowl,pack);
                banana.transform.rotation=Quaternion.Euler(2+k*5,(k-1)*9,(-k+2)*7);
                var tip=HandmadeProp("banana stem end",HarvestBody(4,1),
                    center+banana.transform.forward*l*(.35f+k*.015f),new(.014f,.014f,.022f),tips,pack);
                tip.transform.rotation=banana.transform.rotation;
            }
            return;
        }

        int total=style==2?6:4;
        for(int i=0;i<total;i++)
        {
            float diameter=style==2?.061f:style==1?.079f:.082f;
            float wiggle=(ProduceNoise(seed+i*31,4)-.5f)*.011f;
            var pos=p+new Vector3((i%2-.5f)*(diameter+.008f)+wiggle,.026f+diameter*.44f,
                (i/2-(total/2-1)*.5f)*(diameter+.006f)-wiggle);
            var fruit=HandmadeProp("resting orchard fruit with natural variation",
                HarvestBody(style==2?6:style==1?12:0,(i+seed)%5),pos,
                new(diameter,diameter*(style==1?1.04f:.91f),diameter),RefitOrchardSkin(style),pack);
            fruit.transform.rotation=Quaternion.Euler((i%3-1)*15,seed+i*71, (i%4-1)*9);
        }
    }

    static Material RefitOrchardSkin(int style)
    {
        var mat=RetailSurface("textured chilled orchard fruit skin "+style,Color.white,0,.33f);
        if(mat.mainTexture)return mat;
        mat.mainTexture=FinishTexture("fresh_case_orchard_skin_"+style,(u,v)=>{
            float patch=VegetableMottle(u,v,7), pores=VegetableMottle(u,v,114);
            Color baseColor=style switch {
                1=>Color.Lerp(new(.56f,.40f,.18f),new(.81f,.67f,.38f),patch),
                2=>Color.Lerp(new(.79f,.21f,.024f),new(.96f,.46f,.029f),patch),
                _=>Color.Lerp(new(.36f,.032f,.03f),new(.77f,.16f,.083f),patch)
            };
            if(style is 0 or 3)
                baseColor=Color.Lerp(baseColor,new(.72f,.56f,.24f),Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,.84f,patch))*.58f);
            return (baseColor*(.84f+.22f*pores)).linear;
        });
        FineRelief(mat,"fresh_case_orchard_pores",(u,v)=>VegetableMottle(u,v,102)*.085f,.53f);
        return mat;
    }
}
