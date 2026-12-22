using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using OutOfService;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    const string EveningRetail = "Retail store three-floor evening finish";
    const string LookAssets = "Assets/OutOfService/Generated/";

    readonly struct EveningJunction
    {
        public readonly string Label;
        public readonly Vector3 Centre;
        public readonly float Width;
        public readonly float Yaw;
        public readonly Color Light;
        public readonly float Power;
        public readonly int Floor;
        public EveningJunction(string label,float x,float z,int floor,float width,float yaw,Color light,float power)
        {
            Label=label; Centre=new Vector3(x,floor*5+3.84f,z); Width=width;
            Yaw=yaw; Floor=floor; Light=light; Power=power;
        }
    }

    static readonly EveningJunction[] EveningJunctions={
        new("카페 · 베이커리",-3.62f,-18.4f,-1,5.4f,0,new(.96f,.83f,.65f),19),
        new("식당가",-7.9f,3.95f,-1,4.75f,-90,new(1f,.87f,.70f),19),
        new("약국 · 화원",8.30f,-5.38f,-1,4.70f,90,new(.86f,.93f,.88f),16),
        new("편의시설",-.58f,22.8f,-1,5.30f,0,new(.82f,.90f,.87f),16),
        new("매장 입구",.46f,-37.65f,0,6.75f,0,new(.95f,.85f,.70f),22),
        new("계산대",10.75f,-23.25f,0,6.5f,0,new(.87f,.92f,.84f),18),
        new("신선식품",-34.2f,-7.35f,0,7.35f,0,new(1f,.88f,.68f),22),
        new("냉장 · 냉동",.63f,26.2f,0,5.75f,0,new(.82f,.91f,.97f),18),
        new("생활 · 가전",27.2f,-8.8f,0,5.5f,0,new(.84f,.92f,.94f),17),
        new("패션",-29.35f,-29.95f,1,5.9f,0,new(1f,.89f,.73f),19),
        new("신발 · 잡화",-9.4f,17.55f,1,5.65f,0,new(.99f,.86f,.71f),18),
        new("여행용품",39.1f,-24.9f,1,5.15f,0,new(.92f,.87f,.76f),15),
        new("고객서비스",22.25f,23.45f,1,5.40f,0,new(.87f,.94f,.89f),20),
    };

    internal static void ApplyEveningRetailFinish(Transform market)
    {
        if(market.Find(EveningRetail))
        {
            CalibrateEveningDisplays(market);
            return;
        }
        var group=new GameObject(EveningRetail).transform;
        group.SetParent(market,false);
        var existing=market.GetComponentsInChildren<MeshRenderer>(true);
        int floor=FinishEveningFloors(existing);
        int fixtures=FinishEveningFixtureSurfaces(existing);
        foreach(var junction in EveningJunctions) BuildEveningJunction(market,group,junction);
        if(market.TryGetComponent<MarketWestSlabVisibility>(out var visibility))
        {
            visibility.staticStock=visibility.staticStock.Where(r=>r).Concat(group.GetComponentsInChildren<Renderer>()).ToArray();
            visibility.staticLights=visibility.staticLights.Where(l=>l && l.enabled)
                .Concat(group.GetComponentsInChildren<Light>()).ToArray();
        }
        RenderSettings.reflectionIntensity=.19f;
        RenderSettings.ambientSkyColor=new(.096f,.109f,.134f);
        RenderSettings.ambientEquatorColor=new(.051f,.063f,.080f);
        RenderSettings.ambientGroundColor=new(.027f,.030f,.037f);
        RenderSettings.fogDensity=.040f;
        CalibrateEveningDisplays(market);
        Debug.Log($"Evening market finish: {floor} tiled circulation surfaces, {fixtures} retail fixture meshes and {EveningJunctions.Length} fitted junctions.");
    }

    static void CalibrateEveningDisplays(Transform market)
    {
        var group=market.Find(EveningRetail);
        CalibrateEveningSignHousings(market);
        if(group.Find("Grout and shop lighting calibration"))return;
        var floorMaterials=new Dictionary<Material,Material>();
        var films=new Dictionary<Material,Material>();
        foreach(var renderer in market.GetComponentsInChildren<MeshRenderer>(true))
        {
            var current=renderer.sharedMaterial;
            if(!current)continue;
            string name=current.name;
            if(name.StartsWith("EveningRetailTile_",StringComparison.Ordinal))
            {
                if(!floorMaterials.TryGetValue(current,out var tile))
                {
                    int floor=name["EveningRetailTile_".Length]-'0';
                    tile=EveningFloorPbr(floor,name.EndsWith("_True",StringComparison.Ordinal));
                    floorMaterials.Add(current,tile);
                }
                renderer.sharedMaterial=tile;
            }
            else if(name=="clear creased chiller wrap" &&
                renderer.name is "thin folded produce pouch" or "thermoformed lid with rounded rim")
            {
                if(!films.TryGetValue(current,out var film))
                {
                    film=new Material(current){name="clear chiller display film with diffused highlights"};
                    film.color=new Color(.86f,.91f,.88f,.062f);
                    film.SetFloat("_Smoothness",.42f);
                    film.SetFloat("_EnvironmentReflections",0f);
                    film.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                    films.Add(current,film);
                }
                renderer.sharedMaterial=film;
            }
        }

        foreach(var bay in EveningJunctions)
        {
            var junction=group.Find("Retail ceiling junction - "+bay.Label);
            var spot=junction.GetComponentInChildren<Light>();
            Vector3 facing=bay.Label switch
            {
                "카페 · 베이커리" or "식당가" or "신선식품" => Vector3.left,
                "약국 · 화원" or "생활 · 가전" or "여행용품" => Vector3.right,
                _ => Vector3.forward
            };
            spot.transform.rotation=Quaternion.LookRotation(Vector3.down+facing*.44f,Vector3.up);
            spot.innerSpotAngle=77;
            spot.spotAngle=110;
            spot.intensity*=.94f;
            foreach(var text in junction.GetComponentsInChildren<TextMesh>())
            {
                text.color=new Color(.94f,.93f,.85f);
                text.characterSize*=1.21f;
            }
        }
        var marker=new GameObject("Grout and shop lighting calibration").transform;
        marker.SetParent(group,false);
        Debug.Log($"Calibrated {floorMaterials.Count} floor finishes and {films.Count} chiller film materials.");
    }

    internal static void CalibrateEveningSignHousings(Transform market)
    {
        var group=market.Find(EveningRetail);
        if(!group)return;
        const string calibrated=" with opal backlight";
        var shared=new Dictionary<Material,Material>();
        int changed=0;
        foreach(var renderer in group.GetComponentsInChildren<MeshRenderer>())
        {
            if(renderer.name is not ("slim recessed department front fascia" or "slim recessed department rear fascia"))
                continue;
            var current=renderer.sharedMaterial;
            if(!current || current.name.EndsWith(calibrated,StringComparison.Ordinal))continue;
            if(!shared.TryGetValue(current,out var face))
            {
                face=new Material(current){name=current.name+calibrated};
                face.EnableKeyword("_EMISSION");
                face.SetColor("_EmissionColor",current.color*.36f);
                shared.Add(current,face);
            }
            renderer.sharedMaterial=face;
            changed++;
        }
        if(changed!=0) Debug.Log($"Calibrated {changed} opal sign faces with {shared.Count} shared materials.");
    }

    internal static void ApplyMarketPlayableGrade(Transform market)
    {
        if(market.Find("Market calibrated night grade")) return;
        const string file=LookAssets+"MarketEveningLighting.asset";
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(file);
        if(!profile)
        {
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile,file);
        }
        T Addition<T>() where T:VolumeComponent
        {
            if(profile.TryGet<T>(out var old)) return old;
            var effect=profile.Add<T>(false);
            AssetDatabase.AddObjectToAsset(effect,profile);
            return effect;
        }
        var tone=Addition<Tonemapping>();
        tone.mode.Override(TonemappingMode.ACES);
        var colour=Addition<ColorAdjustments>();
        colour.postExposure.Override(.3f);
        colour.saturation.Override(-13f);
        colour.contrast.Override(9f);
        var bloom=Addition<Bloom>();
        bloom.threshold.Override(1.23f); bloom.intensity.Override(.24f);
        bloom.clamp.Override(4f);
        var vignette=Addition<Vignette>();
        vignette.intensity.Override(.21f); vignette.smoothness.Override(.64f);
        foreach(var component in profile.components) EditorUtility.SetDirty(component);
        EditorUtility.SetDirty(profile);
        var volume=new GameObject("Market calibrated night grade",typeof(Volume)).GetComponent<Volume>();
        volume.transform.SetParent(market,false);
        volume.isGlobal=true;
        volume.priority=7;
        volume.sharedProfile=profile;
    }

    static int FinishEveningFloors(MeshRenderer[] scene)
    {
        int count=0;
        foreach(var renderer in scene)
        {
            if(!renderer || !renderer.sharedMaterial || renderer.sharedMaterials.Length!=1 ||
                !renderer.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh ||
                !filter.sharedMesh.isReadable) continue;
            string name=renderer.sharedMaterial.name;
            if(!name.StartsWith("600 mm porcelain tiles",StringComparison.Ordinal) &&
                !name.StartsWith("continuous public floor -",StringComparison.Ordinal) &&
                !name.StartsWith("continuous mineral tile flooring",StringComparison.Ordinal) &&
                !name.StartsWith("circulation porcelain -",StringComparison.Ordinal)) continue;
            var bounds=renderer.bounds;
            if(bounds.size.y>.46f || bounds.size.x<.7f||bounds.size.z<.7f)continue;
            bool route=bounds.size.y<.045f;
            int floor=bounds.center.y<-3?0:bounds.center.y>3?2:1;
            filter.sharedMesh=EveningFloorUv(filter.sharedMesh,renderer.transform);
            renderer.sharedMaterial=EveningFloorPbr(floor,route);
            count++;
        }
        return count;
    }

    static Mesh EveningFloorUv(Mesh original,Transform part)
    {
        string key="EveningFloorUV_"+Hash128.Compute(original.name+"|"+part.localToWorldMatrix.ToString("F4"));
        string path=LookAssets+key+".asset";
        var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(asset) return asset;
        asset=Object.Instantiate(original);
        var vertices=asset.vertices;
        var uv=new Vector2[vertices.Length];
        for(int i=0;i<vertices.Length;i++)
        {
            var p=part.TransformPoint(vertices[i]);
            uv[i]=new Vector2(p.x,p.z)/4.8f;
        }
        asset.name=key; asset.uv=uv;
        asset.RecalculateTangents();
        AssetDatabase.CreateAsset(asset,path);
        return asset;
    }

    static Material EveningFloorPbr(int floor,bool route)
    {
        string key=$"EveningRetailTile_{floor}_{route}";
        var tint=floor==0?new Color(.71f,.65f,.56f):floor==1?new Color(.73f,.73f,.67f):new Color(.71f,.64f,.57f);
        if(route) tint*=floor==1?.88f:.93f;
        var mat=RetailSurface(key,tint,0,.50f);
        if(mat.mainTexture) return mat;
        float Bevel(float u,float v)
        {
            float row=Mathf.Floor(v*8);
            float x=Mathf.Repeat(u*8+(floor==2 && ((int)row&1)!=0?.5f:0),1);
            float y=Mathf.Repeat(v*8,1);
            float gap=Mathf.Min(Mathf.Min(x,1-x),Mathf.Min(y,1-y));
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(.003f,.016f,gap));
        }
        float Marks(float u,float v) => Mathf.PerlinNoise(u*42+19,v*37+floor)*.60f+
            Mathf.PerlinNoise(u*179+11,v*153+7)*.40f;

        mat.mainTexture=FinishTexture(key+"_Base_v2",(u,v)=>{
            float x=Mathf.Floor(u*8), y=Mathf.Floor(v*8);
            float kiln=Mathf.PerlinNoise(x*1.15f+floor*5,y*1.37f+4);
            float cloud=Mathf.PerlinNoise(u*12+1,v*13+11);
            float grit=Marks(u,v),face=Bevel(u,v);
            float polish=.55f+kiln*.27f+cloud*.17f+grit*.06f;
            float scuffs=Mathf.PerlinNoise(u*6+25,v*98+9);
            polish-=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.70f,.92f,scuffs))*.065f;
            float seam=.40f+cloud*.08f;
            return Color.Lerp(new(seam,seam*.985f,seam*.964f),new(polish,polish,polish),face);
        });
        mat.SetTexture("_BumpMap",FinishTexture(key+"_Normal_v2",(u,v)=>{
            const float e=1f/512;
            float Height(float x,float y)=>Bevel(x,y)*.37f+Marks(x,y)*.048f;
            var n=new Vector3(Height(u-e,v)-Height(u+e,v),Height(u,v-e)-Height(u,v+e),1.23f).normalized;
            return new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f,1);
        }));
        mat.SetTexture("_MetallicGlossMap",FinishTexture(key+"_Gloss_v2",(u,v)=>{
            float tracked=Mathf.PerlinNoise(u*19+53,v*32+31);
            return new Color(0,0,0,Mathf.Lerp(.15f,.41f+tracked*.24f,Bevel(u,v)));
        }));
        mat.SetFloat("_BumpScale",.49f);
        mat.SetFloat("_Smoothness",.9f);
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        return mat;
    }

    static int FinishEveningFixtureSurfaces(MeshRenderer[] scene)
    {
        int count=0;
        var variations=new Dictionary<Material,Material>();
        foreach(var renderer in scene)
        {
            if(!renderer || renderer.sharedMaterials.Length!=1 || !renderer.sharedMaterial ||
                !renderer.TryGetComponent<MeshFilter>(out var mesh) || !mesh.sharedMesh)continue;
            var original=renderer.sharedMaterial;
            string name=original.name;
            if(original.renderQueue>=2500)continue;
            string detail=EveningFixtureDetail(name);
            if(detail==null)continue;
            if(!variations.TryGetValue(original,out var target))
            {
                target=new Material(original){name="Evening retail fixture - "+name};
                var surface=ProductFinish("evening "+detail+" secondary fine surface",Color.white,.38f,detail);
                if(!target.mainTexture)target.mainTexture=surface.mainTexture;
                if(!target.GetTexture("_BumpMap") && surface.GetTexture("_BumpMap"))
                {
                    target.SetTexture("_BumpMap",surface.GetTexture("_BumpMap"));
                    target.SetFloat("_BumpScale",.30f);
                    target.EnableKeyword("_NORMALMAP");
                }
                target.SetFloat("_Smoothness",Mathf.Clamp(target.GetFloat("_Smoothness"),.24f,.52f));
                variations.Add(original,target);
            }
            renderer.sharedMaterial=target;
            count++;
        }
        return count;
    }

    static string EveningFixtureDetail(string name)
    {
        if(name is "shelf charcoal" or "shelf light trim" or "fixture charcoal" or "off white enamel" or "matte graphite chiller liner")
            return "Enamel";
        if(name.Contains("brushed stainless",StringComparison.Ordinal) ||
            name.Contains("food prep satin stainless",StringComparison.Ordinal) ||
            name.Contains("folded steel",StringComparison.Ordinal)) return "Steel";
        if(name.Contains("honed quartz",StringComparison.Ordinal)) return "Enamel";
        return null;
    }

    static void BuildEveningJunction(Transform market,Transform group,EveningJunction bay)
    {
        var node=new GameObject("Retail ceiling junction - "+bay.Label).transform;
        node.SetParent(group,false);
        node.SetPositionAndRotation(bay.Centre,Quaternion.Euler(0,bay.Yaw,0));
        Vector3 At(float x,float y,float z)=>node.TransformPoint(new(x,y,z));
        var frame=ProductFinish("ceiling aged powdercoat charcoal",new(.146f,.166f,.162f),.30f,"Enamel");
        var edge=ProductFinish("ceiling rolled metal service rim",new(.43f,.47f,.46f),.46f,"Steel");
        var panel=bay.Floor==0?ProductFinish("retail mineral ceiling fitted liner",new(.44f,.47f,.44f),.30f,"Enamel"):
            OakVeneer(bay.Floor<0?new(.47f,.38f,.26f):new(.40f,.30f,.22f));
        var face=ProductFinish("retail direction fascia floor "+bay.Floor,
            bay.Floor<0?new(.285f,.245f,.193f):bay.Floor==0?new(.17f,.28f,.24f):new(.29f,.21f,.18f),.28f,"Enamel");

        void Placed(string title,Vector3 position,Vector3 dimensions,Material mat)
        {
            var part=HandmadeProp(title,SoftShopEdge(dimensions),position,Vector3.one,mat,node);
            part.transform.rotation=node.rotation;
        }
        Placed("suspended fitted bulkhead between retail bays",At(0,.005f,0),new(bay.Width,.29f,1.34f),frame);
        Placed("inset removable ceiling liner",At(0,-.141f,0),new(bay.Width-.115f,.018f,1.18f),panel);
        Placed("side finishing extrusion",At(0,-.158f,-.592f),new(bay.Width-.12f,.060f,.059f),edge);
        Placed("side finishing extrusion",At(0,-.158f,.592f),new(bay.Width-.12f,.060f,.059f),edge);
        Placed("slim recessed department front fascia",At(0,-.100f,-.690f),new(bay.Width-.045f,.33f,.045f),face);
        Placed("slim recessed department rear fascia",At(0,-.100f,.690f),new(bay.Width-.045f,.33f,.045f),face);
        var ink=new Color(.87f,.88f,.82f);
        MarketLocalLetter(node,market,bay.Label,At(0,-.083f,-.723f),bay.Yaw,.165f,ink);
        MarketLocalLetter(node,market,bay.Label,At(0,-.083f,.723f),bay.Yaw+180,.165f,ink);

        var lens=RetailSurface("energized opal service strip "+bay.Floor,bay.Light*.62f,0,.34f);
        lens.EnableKeyword("_EMISSION");lens.SetColor("_EmissionColor",bay.Light*.93f);
        for(int side=-1;side<=1;side+=2)
        {
            Placed("recessed continuous shop lens",At(side*(bay.Width*.24f),-.172f,0),
                new(bay.Width*.40f,.026f,.137f),lens);
        }
        var lamp=new GameObject("recessed store ceiling shielded emitter",typeof(Light)).GetComponent<Light>();
        lamp.transform.SetParent(node,false);
        lamp.transform.SetPositionAndRotation(At(0,-.191f,0),Quaternion.LookRotation(Vector3.down,node.forward));
        lamp.type=LightType.Spot; lamp.range=7.7f; lamp.spotAngle=108;
        lamp.innerSpotAngle=72; lamp.color=bay.Light; lamp.intensity=bay.Power;
        // One shadow anchor per storey keeps contact at the most visible junctions.
        bool key=bay.Label is "식당가" or "매장 입구" or "패션";
        lamp.shadows=key?LightShadows.Soft:LightShadows.None;
        lamp.shadowStrength=.61f;
        if(key)
        {
            var settings=new SerializedObject(lamp.GetUniversalAdditionalLightData());
            var tier=settings.FindProperty("m_AdditionalLightsShadowResolutionTier");
            if(tier!=null)
            {
                tier.intValue=UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
