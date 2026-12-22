using System.Collections.Generic;
using OutOfService;
using UnityEditor;
using UnityEngine;

public static partial class MarketPrototypeBuilderV7
{
    const float EscalatorBankCenter = 38f;
    const float EscalatorLaneOffset = .92f;
    const float EscalatorOpeningHalfWidth = 1.82f;
    static float EscalatorLaneCenter(int direction) => EscalatorBankCenter - direction * EscalatorLaneOffset;

    static float EscalatorRise(float z)=>MarketEscalator.Rise(z);

    static Mesh PoweredEscalatorMesh()
    {
        const string path="Assets/OutOfService/Generated/EscalatorTreadBandV1.asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing)return existing;
        var vertices=new List<Vector3>();var uv=new List<Vector2>();
        var metalIndices=new List<int>();var edgeIndices=new List<int>();
        var weights=new List<BoneWeight>();var binds=new Matrix4x4[MarketEscalator.TreadCount];
        float depth=MarketEscalator.Pitch-.003f;
        for(int i=0;i<binds.Length;i++){
            Vector3 p=MarketEscalator.TreadPosition(i,0);
            binds[i]=Matrix4x4.Translate(-p);
            FinishCuboid(vertices,uv,metalIndices,p+Vector3.down*.082f,new Vector3(1.40f,.164f,depth));
            for(int g=-23;g<=23;g++){
                float x=g*.029f;
                var a=p+new Vector3(x-.008f,0,-depth*.5f);
                var b=a+Vector3.forward*depth;
                var bevel=new Vector3(.003f,.005f,0);var crown=Vector3.right*.010f;
                FinishQuad(vertices,uv,metalIndices,a,b,b+bevel,a+bevel);
                FinishQuad(vertices,uv,metalIndices,a+bevel,b+bevel,b+bevel+crown,a+bevel+crown);
            }
            foreach(int side in new[]{-1,1})
                FinishCuboid(vertices,uv,edgeIndices,p+new Vector3(side*.686f,.002f,0),new Vector3(.018f,.006f,depth));
            FinishCuboid(vertices,uv,edgeIndices,p+new Vector3(0,.006f,-depth*.5f+.005f),new Vector3(1.39f,.003f,.010f));
            while(weights.Count<vertices.Count)weights.Add(new BoneWeight{boneIndex0=i,weight0=1});
        }
        var mesh=new Mesh{name="Articulated cast aluminium tread band",subMeshCount=2};
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);
        mesh.SetTriangles(metalIndices,0);mesh.SetTriangles(edgeIndices,1);
        mesh.boneWeights=weights.ToArray();mesh.bindposes=binds;
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }

    static void PoweredEscalator(float x,int direction,Material steel)
    {
        var deck=new GameObject("powered tread cassette").transform;
        deck.SetParent(root,false);deck.localPosition=Vector3.right*x;
        var motor=deck.gameObject.AddComponent<MarketEscalator>();
        motor.direction=direction;
        var bones=new Transform[MarketEscalator.TreadCount];
        for(int i=0;i<bones.Length;i++){
            bones[i]=new GameObject("tread "+i).transform;bones[i].SetParent(deck,false);
            bones[i].localPosition=MarketEscalator.TreadPosition(i,0);
        }
        var band=deck.gameObject.AddComponent<SkinnedMeshRenderer>();
        band.sharedMesh=PoweredEscalatorMesh();band.bones=bones;band.rootBone=deck;
        band.quality=SkinQuality.Bone1;band.sharedMaterials=new[]{steel,yellow};
        band.localBounds=new Bounds(new Vector3(0,2.5f,0),new Vector3(1.5f,5.7f,12.2f));
        motor.band=band;motor.treads=bones;
        var drive=new GameObject("upper landing drive housing").transform;
        drive.SetParent(deck,false);drive.localPosition=new Vector3(0,4.8f,5.3f);
        var audio=drive.gameObject.AddComponent<AudioSource>();
        audio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/OutOfService/Art/MallDetails/escalator_drive.wav");
        audio.spatialBlend=1;audio.dopplerLevel=0;audio.volume=.085f;audio.loop=true;
        audio.rolloffMode=AudioRolloffMode.Linear;audio.minDistance=.8f;audio.maxDistance=5;
    }

    static void EscalatorBoardingSignal(float x,int end,bool boarding)
    {
        var lip=new Vector3(x+end*.82f,(end<0?0:5)+.43f,end*6.32f);
        MerchBox("escalator newel direction window",lip,new Vector3(.16f,.16f,.075f),dark);
        var tint=boarding?new Color(.17f,.75f,.46f):new Color(.82f,.21f,.16f);
        var signal=RetailSurface("escalator direction diode "+boarding,tint,0,.42f);
        signal.EnableKeyword("_EMISSION");signal.SetColor("_EmissionColor",tint*.63f);
        var front=lip+Vector3.forward*(end*.039f);
        if(!boarding){
            MerchBox("no entry illuminated bar",front,new Vector3(.096f,.024f,.004f),signal);
            return;
        }
        foreach(int side in new[]{-1,1}){
            var bar=MerchBox("boarding chevron",front+Vector3.right*(side*.022f),new Vector3(.022f,.077f,.004f),signal);
            bar.transform.rotation=Quaternion.Euler(0,0,side*39);
        }
    }
    static Mesh EscalatorRailLoop()
    {
        return MallMesh("escalator_continuous_handrail_v1",(v,u,t)=>{
            var path=new List<Vector3>();
            void Arc(float z,float y,float from,float to){for(int i=0;i<=16;i++){float a=Mathf.Lerp(from,to,i/16f)*Mathf.Deg2Rad;path.Add(new Vector3(0,y+Mathf.Sin(a)*.38f,z+Mathf.Cos(a)*.38f));}}
            Arc(-6.1f,.52f,180,90);
            path.Add(new(0,.90f,-5.3f));path.Add(new(0,1.05f,-4.7f));path.Add(new(0,5.75f,4.7f));path.Add(new(0,5.90f,5.3f));
            Arc(6.1f,5.52f,90,-90);
            path.Add(new(0,5.14f,5.3f));path.Add(new(0,4.99f,4.7f));path.Add(new(0,.29f,-4.7f));path.Add(new(0,.14f,-5.3f));
            Arc(-6.1f,.52f,-90,-180);
            path.RemoveAt(path.Count-1);
            for(int i=0;i<path.Count;i++){
                var tangent=(path[(i+1)%path.Count]-path[(i+path.Count-1)%path.Count]).normalized;
                var inPlane=Vector3.Cross(Vector3.right,tangent).normalized;
                for(int s=0;s<12;s++){
                    float a=s*Mathf.PI/6;
                    v.Add(path[i]+Vector3.right*(Mathf.Cos(a)*.061f)+inPlane*(Mathf.Sin(a)*.035f));u.Add(new Vector2(i/(float)path.Count,s/12f));
                    int k=i*12+s,next=i*12+(s+1)%12,other=((i+1)%path.Count)*12+s,otherNext=((i+1)%path.Count)*12+(s+1)%12;
                    t.AddRange(new[]{k,next,other,next,otherNext,other});
                }
            }
        });
    }

    static float EscalatorLandingHeight(float z)
    {
        return Mathf.Lerp(.049f,.015f,Mathf.Clamp01((z-MarketEscalator.Comb)/(6.70f-MarketEscalator.Comb)));
    }

    static void EscalatorLandingCover(Vector3 origin,int end)
    {
        const float halfWidth=.73f,outerEnd=6.70f;
        float comb=MarketEscalator.Comb;
        float turn=end>0?0:180;
        var rotation=Quaternion.Euler(0,turn,0);
        var anodised=RetailSurface("escalator machined landing alloy",new(.48f,.51f,.49f),.67f,.42f);
        FineRelief(anodised,"EscLandingMachinedChannelsV1",(u,v)=>{
            float channels=Mathf.Pow(Mathf.Max(0,Mathf.Cos(u*150*Mathf.PI)),5);
            float wear=Mathf.PerlinNoise(u*37+4,v*51);
            return channels*(.019f+.019f*wear)+.008f*Mathf.PerlinNoise(u*230,v*20+19);
        },.41f);
        var cover=MallMesh("escalator_low_profile_floor_plate_v1",(v,uv,t)=>{
            const int divisions=3;
            float length=(outerEnd-comb)/divisions;
            for(int i=0;i<divisions;i++){
                float near=comb+i*length+.003f;
                float far=comb+(i+1)*length-.003f;
                float width=halfWidth-.012f;
                FinishQuad(v,uv,t,new(-width,EscalatorLandingHeight(near),near),
                    new(-width,EscalatorLandingHeight(far),far),
                    new(width,EscalatorLandingHeight(far),far),
                    new(width,EscalatorLandingHeight(near),near));
            }
        });
        var frame=MallMesh("escalator_floor_frame_and_joints_v1",(v,uv,t)=>{
            float inner=halfWidth-.013f;
            float bottom=.011f;
            foreach(int side in new[]{-1,1}){
                var a=new Vector3(side*inner,EscalatorLandingHeight(comb)-.002f,comb);
                var b=new Vector3(side*inner,EscalatorLandingHeight(outerEnd)-.001f,outerEnd);
                var c=new Vector3(side*halfWidth,bottom,outerEnd);
                var d=new Vector3(side*halfWidth,bottom,comb);
                if(side<0)FinishQuad(v,uv,t,d,c,b,a);
                else FinishQuad(v,uv,t,a,b,c,d);
            }
            FinishQuad(v,uv,t,new(-inner,bottom,outerEnd),new(inner,bottom,outerEnd),
                new(inner,EscalatorLandingHeight(outerEnd)-.001f,outerEnd),
                new(-inner,EscalatorLandingHeight(outerEnd)-.001f,outerEnd));
            for(int i=1;i<3;i++){
                float z=Mathf.Lerp(comb,outerEnd,i/3f);
                FinishCuboid(v,uv,t,new(0,EscalatorLandingHeight(z)-.004f,z),
                    new(2*inner,.002f,.009f));
            }
        });
        var teeth=MallMesh("escalator_comb_cast_teeth_v1",(v,uv,t)=>{
            for(int i=-23;i<=23;i++)
                FinishCuboid(v,uv,t,new(i*.029f+.0145f,.051f,comb),new(.011f,.012f,.12f));
            FinishCuboid(v,uv,t,new(0,.048f,comb+.056f),new(1.38f,.008f,.023f));
        });
        var frameMaterial=PrepSteel();
        HandmadeProp("three grooved maintenance cover panels",cover,origin,Vector3.one,anodised,root).transform.rotation=rotation;
        HandmadeProp("tapered edge frame and inspection seams",frame,origin,Vector3.one,frameMaterial,root).transform.rotation=rotation;
        HandmadeProp("one-piece replaceable comb insert",teeth,origin,Vector3.one,yellow,root).transform.rotation=rotation;
    }

    static void EscalatorAssembly(int direction)
    {
        float x=EscalatorLaneCenter(direction);
        var old=root;root=new GameObject(direction>0?"escalator ascending assembly":"escalator descending assembly").transform;root.SetParent(old);
        var steel=PrepSteel();
        var glazing=TransparentMat("laminated clear escalator balustrade",new(.38f,.54f,.52f,.122f));
        glazing.SetFloat("_Smoothness",.83f);
        var slope=Box("escalator invisible walking support",new Vector3(x,2.45f,0),new Vector3(1.48f,.22f,11.18f),steel);
        slope.transform.rotation=Quaternion.Euler(-26.565f,0,0);
        Object.DestroyImmediate(slope.GetComponent<MeshRenderer>());Object.DestroyImmediate(slope.GetComponent<MeshFilter>());
        PoweredEscalator(x,direction,steel);
        EscalatorTrussSkin(x);
        foreach(int side in new[]{-1,1}){
            float edge=x+side*.82f;
            float[] zs={-6.1f,-5f,5f,6.1f};
            var panel=MallMesh("escalator_upright_glass_v1",(v,u,t)=>{
                for(int i=0;i<zs.Length-1;i++){
                    float a=zs[i],b=zs[i+1];
                    FinishQuad(v,u,t,new(0,EscalatorRise(a)+.17f,a),new(0,EscalatorRise(b)+.17f,b),new(0,EscalatorRise(b)+.86f,b),new(0,EscalatorRise(a)+.86f,a));
                }
                MallTwoSides(v,u,t);
            });
            HandmadeProp("escalator upright balustrade glazing",panel,new Vector3(edge,0,0),Vector3.one,glazing,root)
                .GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var railRubber=RetailSurface("worn matt balustrade escalator rubber",new(.149f,.165f,.154f),0,.29f);
            FineRelief(railRubber,"EscalatorHandrailWearV1",(u,v)=>
                .043f*Mathf.PerlinNoise(u*109,v*177)+.02f*Mathf.Sin(u*290),.54f);
            HandmadeProp("escalator continuous rounded rubber handrail",EscalatorRailLoop(),new Vector3(edge,0,0),Vector3.one,railRubber,root);
            foreach(float z in new[]{-6.1f,6.1f}){
                float y=EscalatorRise(z);
                var at=new Vector3(edge,y+.146f,z);
                HandmadeProp("pressed tapered balustrade newel cap",SoftShopEdge(new(.195f,.283f,.621f)),
                    at,Vector3.one,steel,root);
                var mouth=at+new Vector3(0,.018f,Mathf.Sign(z)*.306f);
                HandmadeProp("dark moulded handrail entry bushing",SoftShopEdge(new(.149f,.108f,.034f)),
                    mouth,Vector3.one,dark,root);
                MerchBox("horizontal slot in handrail inlet",mouth+new Vector3(0,.008f,Mathf.Sign(z)*.019f),
                    new(.101f,.022f,.004f),railRubber);
            }
            for(int section=0;section<3;section++){
                float a=zs[section],b=zs[section+1],rise=EscalatorRise(b)-EscalatorRise(a),length=Mathf.Sqrt((b-a)*(b-a)+rise*rise);
                var p=new Vector3(edge,(EscalatorRise(a)+EscalatorRise(b))*.5f,(a+b)*.5f);
                var rotation=Quaternion.Euler(-Mathf.Atan2(rise,b-a)*Mathf.Rad2Deg,0,0);
                var skirt=HandmadeProp("rolled escalator stainless skirt case",SoftShopEdge(new(.16f,.34f,length)),
                    p+Vector3.up*.04f,Vector3.one,steel,root);
                skirt.transform.rotation=rotation;
                MerchBox("inboard safety skirt brush base",p+new Vector3(-side*.087f,.046f,0),
                    new(.026f,.059f,length-.019f),railRubber).transform.rotation=rotation;
                var guard=Box("escalator side safety collision",p+Vector3.up*.53f,new Vector3(.08f,.88f,length),steel);
                guard.transform.rotation=skirt.transform.rotation;
                Object.DestroyImmediate(guard.GetComponent<MeshRenderer>());Object.DestroyImmediate(guard.GetComponent<MeshFilter>());
            }
        }
        foreach(int end in new[]{-1,1}){
            float y=end<0?0:5;
            EscalatorBoardingSignal(x,end,direction==-end);
            EscalatorLandingCover(new(x,y,0),end);
        }
        root=old;
    }

    static void EscalatorTrussSkin(float x)
    {
        var metal=RetailSurface("folded slightly stained lift casing stainless steel",
            new(.364f,.391f,.364f),.43f,.45f);
        FineRelief(metal,"EscalatorBrushedPanelV1",(u,v)=>
            .05f*Mathf.PerlinNoise(u*5+4,v*231)+.025f*Mathf.PerlinNoise(u*43,v*17),.86f);
        var frame=RetailSurface("escalator underside dark joint strips",new(.205f,.225f,.211f),.41f,.29f);
        var skin=MallMesh("escalator_lower_folded_truss_skin_v1",(v,u,t)=>{
            for(int side=-1;side<=1;side+=2){
                var near=new Vector3(side*.78f,EscalatorRise(-5.03f)-.085f,-5.03f);
                var far=new Vector3(side*.78f,EscalatorRise(5.04f)-.085f,5.04f);
                var nearLip=near+new Vector3(-side*.114f,-.151f,0);
                var farLip=far+new Vector3(-side*.114f,-.532f,0);
                FinishQuad(v,u,t,near,far,farLip,nearLip);
                var nearSheet=nearLip+new Vector3(-side*.06f,-.028f,0);
                var farSheet=farLip+new Vector3(-side*.06f,-.028f,0);
                FinishQuad(v,u,t,nearLip,farLip,farSheet,nearSheet);
            }
            var start=new Vector3(0,EscalatorRise(-5.03f)-.264f,-5.03f);
            var end=new Vector3(0,EscalatorRise(5.04f)-.645f,5.04f);
            FinishQuad(v,u,t,start+Vector3.left*.616f,start+Vector3.right*.616f,
                end+Vector3.right*.616f,end+Vector3.left*.616f);
            MallTwoSides(v,u,t);
        });
        HandmadeProp("sloped wrapped structural truss underneath step band",skin,new(x,0,0),Vector3.one,metal,root);
        for(int joint=0;joint<3;joint++){
            float z=-2.96f+joint*2.84f;
            float blend=Mathf.InverseLerp(-5.03f,5.04f,z);
            var p=new Vector3(x,EscalatorRise(z)-Mathf.Lerp(.264f,.645f,blend)-.004f,z);
            MerchBox("underside maintenance panel transverse lock seam",p,new(1.25f,.017f,.022f),frame);
        }
    }

    static void EscalatorDivider(float floorY,Material steel,Transform parent)
    {
        var cover=MallMesh("escalator_bank_shared_center_cover_v1",(v,uv,t)=>{
            float[] breaks={-6.69f,-5.54f,-5,5,5.54f,6.69f};
            for(int i=0;i<breaks.Length-1;i++){
                float near=breaks[i],far=breaks[i+1];
                Vector3 Edge(float x,float z) => new(x,EscalatorRise(z)+
                    EscalatorLandingHeight(Mathf.Abs(z)),z);
                FinishQuad(v,uv,t,Edge(-.192f,near),Edge(-.192f,far),Edge(.192f,far),Edge(.192f,near));
                foreach(float sign in new[]{-1f,1f}){
                    var a=Edge(sign*.192f,near);
                    var b=Edge(sign*.192f,far);
                    var c=b+new Vector3(-sign*.022f,-.078f,0);
                    var d=a+new Vector3(-sign*.022f,-.078f,0);
                    if(sign<0)FinishQuad(v,uv,t,a,b,c,d);
                    else FinishQuad(v,uv,t,d,c,b,a);
                }
            }
            MallTwoSides(v,uv,t);
        });
        // The inner newels nearly touch. This casing closes the slot below
        // both rails, with its end plates flush with the maintenance covers.
        HandmadeProp("escalator shared stainless center casing",cover,
            new(EscalatorBankCenter,floorY,0),Vector3.one,steel,parent);
    }

    static void EscalatorOpeningGuard(float floorY,bool closeLowerEnd,Material steel=null,Material glazing=null)
    {
        steel=steel?steel:PrepSteel();
        glazing=glazing?glazing:TransparentMat("floor edge laminated safety glass",new(.41f,.51f,.47f,.144f));
        glazing.SetFloat("_Smoothness",.76f);
        var previous=root;
        root=new GameObject(floorY>0?"2F escalator bank perimeter":"1F escalator bank perimeter").transform;
        root.SetParent(previous,false);
        void Run(Vector3 a,Vector3 b,int spans){
            Vector3 direction=(b-a).normalized;
            float length=Vector3.Distance(a,b);
            float angle=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
            for(int i=0;i<=spans;i++){
                Vector3 p=Vector3.Lerp(a,b,i/(float)spans);
                MerchBox("landing guard anchored shoe",p+Vector3.up*.027f,new(.119f,.054f,.134f),steel);
                MerchBox("landing guard stainless post",p+Vector3.up*.641f,new(.047f,1.282f,.044f),steel);
            }
            for(int i=0;i<spans;i++){
                Vector3 p=Vector3.Lerp(a,b,(i+.5f)/spans)+Vector3.up*.681f;
                var panel=Box("clear safety guard at floor opening",p,new(.045f,1.156f,length/spans),glazing);
                var guard=panel.GetComponent<BoxCollider>();
                guard.center=Vector3.down*.025f;
                guard.size=new(1,1.12f,1.008f);
                panel.transform.rotation=Quaternion.Euler(0,angle,0);
                panel.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            RailSegment("landing guard brushed top cap",a+Vector3.up*1.293f,b+Vector3.up*1.293f,.045f,steel,root);
        }
        foreach(float side in new[]{-1,1}){
            float x=EscalatorBankCenter+side*(EscalatorOpeningHalfWidth+.04f);
            Run(new(x,floorY,-4.99f),new(x,floorY,4.96f),5);
        }
        // The south landing on 1F also serves the flights to 2F.
        if(closeLowerEnd)Run(new(EscalatorBankCenter-EscalatorOpeningHalfWidth-.04f,floorY,-4.99f),
            new(EscalatorBankCenter+EscalatorOpeningHalfWidth+.04f,floorY,-4.99f),2);
        root=previous;
    }
}
