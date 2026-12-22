using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        // The counter and its collision are original V7 assets. Fit each specimen to
        // the actual packed ice mesh when the model imports. No queries in play mode.
        const string BedAsset="Assets/OutOfService/Generated/MallDetailV3_formed_ice_bed_v4_False.asset";
        const int FishWidth=512, BandHeight=128;
        static readonly Color32[] Inlays={
            new(31,36,42,255),new(176,155,98,255),new(13,21,24,255),new(215,224,210,255),
            new(78,48,41,255),new(116,128,121,255),new(63,79,64,255),new(66,76,84,255)
        };
        Material LandedFishFinish()
        {
            // Two species, with distinct fin grain and thickness. Light-facing scale
            // rims alternate in offset rows; the head and gill cover stay smooth.
            int width=FishWidth,height=4*BandHeight;
            var albedo=new Color32[width*height];
            var metal=new Color32[albedo.Length];
            var relief=new Color32[albedo.Length];
            var values=new float[albedo.Length];
            var rng=new System.Random(71430);
            for(int j=0;j<height;j++)
            for(int i=0;i<width;i++){
                int section=j/BandHeight,k=i+j*width;
                bool croaker=(section&1)==1;
                int row=j%BandHeight;
                if(row<12){
                    int index=i/64;
                    albedo[k]=Inlays[index];
                    metal[k]=new Color32(16,242,0,(byte)(index==2?208:123));
                    continue;
                }
                float u=Clamp01((i-5f)/501f),v=Clamp01((row-16f)/107f);
                float grain=(float)rng.NextDouble()-.5f;
                float drift=PerlinNoise(7f*u,4f*v)-.5f;
                Color shade;
                float gloss,reflectance;
                if(section<2){
                    float dorsal=SmoothStep(0,1,InverseLerp(.37f,.065f,v+drift*.08f));
                    float yellowLine=Exp(-Pow((v-.524f+.054f*Sin(u*3.94f))*23,2));
                    float bars=Pow(Max(0,Cos(143*u+3.42f*Sin(21*v+11*u)+drift*8f)),3f);
                    var belly=croaker?new Color(.717f,.657f,.491f):new Color(.607f,.676f,.704f);
                    var flank=croaker?new Color(.534f,.497f,.332f):new Color(.302f,.439f,.477f);
                    var back=croaker?new Color(.242f,.25f,.148f):new Color(.082f,.183f,.208f);
                    shade=Color.Lerp(Color.Lerp(flank,belly,SmoothStep(0,1,InverseLerp(.31f,.85f,v))),back,dorsal);
                    float band=v*(croaker?17:14)+.41f*Sin(u*6.5f);
                    float cell=u*(croaker?48:57)+.5f*(FloorToInt(band)&1);
                    float offset=Repeat(band,1)-.5f;
                    float edge=Repeat(cell,1)-(.66f-1.5f*offset*offset);
                    float shell=Exp(-edge*edge*88f)-.65f*Exp(-Pow(edge-.136f,2)*70f);
                    float cover=SmoothStep(0,1,InverseLerp(.193f,.26f,u));
                    values[k]=cover*shell*.64f+grain*.12f;
                    shade*=.985f+cover*shell*.205f+drift*.16f+grain*.081f
                        -(croaker?.105f:.46f)*dorsal*cover*bars;
                    shade+=yellowLine*(croaker?new Color(.17f,.102f,.016f):new Color(.073f,.10f,.127f));
                    shade*=1-.25f*(1-cover);
                    gloss=137f+38*shell*cover+12*grain;
                    reflectance=croaker?42:65;
                }else{
                    float ridge=Cos(u*2*PI*(croaker?16:21)+.6f*Sin(v*6));
                    shade=croaker?new Color(.58f,.374f,.159f):new Color(.213f,.289f,.311f);
                    shade*=.85f+.20f*ridge+.23f*v+.1f*grain;
                    values[k]=ridge*.48f+grain*.13f;
                    reflectance=27;gloss=124+19*ridge;
                }
                shade.a=1;albedo[k]=shade;
                metal[k]=new Color32((byte)reflectance,234,0,(byte)gloss);
            }
            for(int y=0;y<height;y++)
            for(int x=0;x<width;x++){
                int k=x+y*width;
                V n=P(values[x==0?k:k-1]-values[x==width-1?k:k+1],
                      values[y==0?k:k-width]-values[y==height-1?k:k+width],2.8f).normalized;
                relief[k]=new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z,1);
            }
            Texture2D Sheet(string id,Color32[] data,bool linear)
            {
                var t=new Texture2D(width,height,TextureFormat.RGBA32,true,linear)
                {name="Catch / "+id,wrapMode=TextureWrapMode.Clamp,anisoLevel=4,filterMode=FilterMode.Trilinear};
                t.SetPixels32(data);t.Apply(true,true);
                context.AddObjectToAsset("fish_"+id,t);
                return t;
            }
            var finish=new Material(solid){name="Homeway | landed fish",enableInstancing=true};
            finish.SetTexture("_BaseMap",Sheet("skin",albedo,false));
            var pack=Sheet("scale roughness",metal,true);
            finish.SetTexture("_MetallicGlossMap",pack);finish.SetTexture("_OcclusionMap",pack);
            finish.SetTexture("_BumpMap",Sheet("relief",relief,true));finish.SetFloat("_BumpScale",.75f);
            context.AddObjectToAsset("fish_material",finish);
            return finish;
        }

        void LandedCatch()
        {
            context.DependsOnArtifact(BedAsset);
            Mesh bed=AssetDatabase.LoadAssetAtPath<Mesh>(BedAsset);
            if(!bed||!bed.isReadable)throw new InvalidDataException("The V7 packed ice surface must be readable.");
            var vertices=bed.vertices;
            var tris=bed.triangles;
            float SurfaceHeight(V foot)
            {
                for(int k=0;k<tris.Length;k+=3){
                    V a=vertices[tris[k]],b=vertices[tris[k+1]]-a,c=vertices[tris[k+2]]-a,f=foot-a;
                    float det=b.x*c.z-b.z*c.x;
                    if(Abs(det)<1e-8f)continue;
                    float s=(f.x*c.z-f.z*c.x)/det,t=(f.z*b.x-f.x*b.z)/det;
                    if(s>=-.00001f && t>=-.00001f && s+t<=1.00001f)return a.y+s*b.y+t*c.y;
                }
                throw new InvalidDataException("Catch outside ice at "+foot);
            }
            var material=LandedFishFinish();
            var contact=new Color32[ContactW*ContactH];
            // A fishmonger lays out one handful at a time. Adjacent lots change
            // direction, with gaps left where a shopper has picked up a fish.
            int species=0,serial=0;
            var lot=new System.Collections.Generic.List<(V origin,float angle,float span,float bend,int index)>();
            void Add(float x,float z,float angle,float span,float bend){
                lot.Add((P(x,0,z),angle,span,bend,serial));
                Specimen(P(x,0,z),angle,span,bend,species,serial++,SurfaceHeight,contact);
            }
            void FarStock()
            {
                // Keep exactly the same bed and colour pattern when a shopper walks back.
                // At aisle distance only the body and tail span more than a few pixels.
                string label=group;
                Begin(label+" - distance",anchor,0,false,material);
                foreach(var v in lot)
                    Specimen(v.origin,v.angle,v.span,v.bend,species,v.index,SurfaceHeight,null);
                Flush();
                lot.Clear();
                var close=root.Find(label);
                var far=root.Find(label+" - distance");
                far.SetParent(close,true);
                var lod=close.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]{
                    new LOD(.139f,new Renderer[]{close.GetComponent<MeshRenderer>()}),
                    new LOD(.016f,new Renderer[]{far.GetComponent<MeshRenderer>()})});
                lod.RecalculateBounds();
            }
            void Lot(float x,float z,int count,float angle,float spacing,float splay,float span,int seed,int flip=-1,int other=-1)
            {
                float r=angle*Deg2Rad;
                for(int i=0;i<count;i++){
                    float f=i-(count-1)*.5f,t=seed+i*.842f;
                    float cross=f*spacing+.005f*Sin(t*5),along=.038f*Sin(t*4.411f);
                    Add(x+cross*Sin(r)+along*Cos(r),z+cross*Cos(r)-along*Sin(r),
                        angle+f*splay+2.2f*Sin(t*7.09f)+(i==flip||i==other?180:0),
                        span*(1+.075f*Sin(t*9.5f)),.031f*Sin(t*8.6f));
                }
            }
            Begin("Catch - blue mackerel",P(-29.91f,0,28.31f),0,false,material);
            Lot(-2.40f,-.47f,5,-12,.151f,4,.437f,4,3);
            Lot(-1.66f,-.59f,5,-70,.156f,3,.462f,7,0);
            Lot(-1.32f,-.096f,3,188,.148f,-5,.466f,9);
            Lot(-1.964f,.083f,3,18,.141f,1.5f,.474f,3,2);
            Lot(-1.497f,.573f,4,-16,.14f,4,.446f,1);
            Lot(-2.349f,.601f,3,-165,.15f,3,.488f,11);
            FarStock();
            species=1;
            Begin("Catch - yellow croaker",P(-29.91f,0,28.31f),0,false,material);
            Lot(-.565f,-.604f,5,-109,.133f,-5,.331f,5,0);
            Lot(.443f,-.645f,6,-64,.135f,3,.355f,4,4);
            Lot(.032f,-.098f,7,-72,.128f,-4,.314f,22,1,5);
            Lot(-.699f,-.054f,3,5,.126f,-6,.299f,19);
            Lot(.718f,.019f,3,191,.131f,5,.295f,8);
            Lot(-.408f,.388f,6,74,.139f,4,.32f,29,3);
            Lot(.389f,.505f,5,-93,.134f,-6,.329f,15);
            Add(-.096f,-.742f,-97,.305f,.032f);
            Add(-.249f,.799f,-6,.339f,-.032f);
            Add(-.633f,.77f,2,.31f,.011f);
            Add(.736f,.71f,-104,.291f,-.035f);
            FarStock();
            ContactPass(contact,vertices,tris);
        }

        // A point on the bed, never a level quad crossing a specimen. The contact
        // term follows the same packed-ice triangles as the original V7 surface.
        const int ContactW=768,ContactH=256;
        static Vector2 IceUV(V v)=>new Vector2(.5f+v.x/5.61f,.5f+v.z/2.22f);
        static void Seat(Color32[] map,V origin,float radius)
        {
            var uv0=IceUV(origin);
            float u=uv0.x*ContactW-.5f,v=uv0.y*ContactH-.5f;
            float w=ContactW*radius/5.61f,h=ContactH*radius/2.22f;
            for(int y=Max(0,FloorToInt(v-h));y<=Min(ContactH-1,CeilToInt(v+h));y++)
            for(int x=Max(0,FloorToInt(u-w));x<=Min(ContactW-1,CeilToInt(u+w));x++){
                float dx=(x-u)/w,dy=(y-v)/h;
                byte a=(byte)(135*SmoothStep(1,0,dx*dx+dy*dy));
                if(a>map[x+y*ContactW].a)map[x+y*ContactW]=new Color32(11,21,28,a);
            }
        }
        void ContactPass(Color32[] data,V[] source,int[] tri)
        {
            var tex=new Texture2D(ContactW,ContactH,TextureFormat.RGBA32,true,false)
                {name="Fish bed pressure",wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(data);tex.Apply(true,true);context.AddObjectToAsset("fish_contact",tex);
            var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="Homeway | fish bed contact",renderQueue=2995};
            mat.SetTexture("_BaseMap",tex);mat.SetFloat("_Surface",1);
            mat.SetOverrideTag("RenderType","Transparent");mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetFloat("_ZWrite",0);
            mat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetShaderPassEnabled("ShadowCaster",false);
            context.AddObjectToAsset("fish_contact_material",mat);
            Begin("Catch - settled ice",P(-29.91f,0,28.31f),0,true,mat);
            foreach(var v in source){
                points.Add(v+Y*.0009f);normals.Add(Y);uv.Add(IceUV(v));
            }
            for(int i=0;i<tri.Length;i+=3){
                if(source[tri[i]].x>1.05f&&source[tri[i+1]].x>1.05f&&source[tri[i+2]].x>1.05f)continue;
                indices.Add(tri[i]);indices.Add(tri[i+1]);indices.Add(tri[i+2]);
            }
        }

        int CatchVertex(V p,V n,int band,float u,float v)
        {
            points.Add(p);normals.Add(n);
            // The narrow swatches carry natural iris and gill colours in the same draw.
            uv.Add(band<0?new Vector2(((-1-band)*64+32+5*u)/512f,(6+3*v)/512f):
                   new Vector2((5.5f+501*u)/512f,(band*128+16.5f+107*v)/512f));
            return points.Count-1;
        }

        void Specimen(V origin,float rotation,float length,float bend,int kind,int seed,Func<V,float> height, Color32[] contact)
        {
            var q=Turn(rotation);
            bool gold=kind==1;
            float build=(gold?.136f:.106f)*(1+.062f*Cos(11.31f*seed));
            float Width(float u)
            {
                float t=Clamp01(u/.838f);
                float belly=Pow(Max(0,Sin(PI*Pow(t,.814f))),.73f);
                return .011f+.008f*t+build*belly*(1.04f-.57f*t);
            }
            V Axis(float u)=>origin+q*P(u-.465f,0,bend*Sin(u*5.15f))*length;
            bool far=contact==null;
            if(!far)for(int k=0;k<=22;k++){
                float u=k/23f;
                Seat(contact,Axis(u),.014f+length*Width(u)*1.52f);
            }
            float[] sample=new float[7];
            for(int k=0;k<=6;k++)sample[k]=height(Axis(k/6f));
            float Bed(float u)
            {
                float k=Clamp(u*6,0,6);int a=Min(5,(int)k);
                return Lerp(sample[a],sample[a+1],k-a);
            }
            V Shape(float u,float side,float rise)
            {
                float w=Width(u);
                float h=w*(gold?.561f:.637f);
                return Axis(u)+Y*(Bed(u)-.0035f+length*(h*(1+rise)+.006f))+q*Z*(length*w*side);
            }
            V SkinAt(float u,float a)=>Shape(u,Cos(a),Sin(a));
            V TopAt(float u,float side)=>Shape(u,side,Sqrt(Max(0,1-side*side)));
            int rings=far?8:26,sides=far?6:16;
            for(int i=0;i<=rings;i++){
                float u=.838f*i/rings;
                for(int j=0;j<=sides;j++){
                    float a=2*PI*j/sides;
                    V along=SkinAt(u+.002f,a)-SkinAt(u-.002f,a);
                    V around=SkinAt(u,a+.016f)-SkinAt(u,a-.016f);
                    V normal=V.Cross(along.normalized,around.normalized).normalized;
                    int k=CatchVertex(SkinAt(u,a),normal,kind,u/.838f,.5f-.497f*Cos(a));
                    if(i>0&&j>0)Face(k-sides-2,k-1,k,k-sides-1);
                }
            }
            // Seal the snout and the caudal peduncle.
            foreach(int side in new[]{-1,1}){
                float u=side<0?0:.838f;
                V n=q*X*side;
                int c=CatchVertex(Shape(u,0,0),n,-1,0,0);
                for(int j=0;j<=sides;j++){
                    int k=CatchVertex(SkinAt(u,j*2*PI/sides),n,-1,Cos(j*2*PI/sides),Sin(j*2*PI/sides));
                    if(j>0){indices.Add(c);indices.Add(side<0?k-1:k);indices.Add(side<0?k:k-1);}
                }
            }
            void Patch(int band,int count,int steps,Func<float,float,V> point)
            {
                for(int i=0;i<=count;i++)
                for(int j=0;j<=steps;j++){
                    float u=i/(float)count,v=j/(float)steps;
                    V p=point(u,v);
                    V a=point(Min(1,u+.013f),v)-point(Max(0,u-.013f),v);
                    V b=point(u,Min(1,v+.013f))-point(u,Max(0,v-.013f));
                    V n=V.Cross(a.normalized,b.normalized);
                    bool flip=n.y<0;
                    int k=CatchVertex(p,n.sqrMagnitude<1e-6f?Y:(flip?-n:n).normalized,band,u,v);
                    if(i==0||j==0)continue;
                    if(flip)Face(k-steps-2,k-steps-1,k,k-1);
                    else Face(k-steps-2,k-1,k,k-steps-1);
                }
            }
            // Fanned fork with a concave notch and separate radial membranes.
            Patch(2+kind,far?4:18,far?1:4,(u,t)=>{
                float s=u*2-1;
                float tip=.915f+Pow(Abs(s),1.54f)*(gold?.054f:.096f)+.006f*Cos(23*s);
                float a=Lerp(.807f,tip,t);
                return Axis(a)+Y*(Bed(a)+.004f+.003f*Sin(PI*t)+.0013f*Cos(22*s))+
                    q*Z*(length*s*Lerp(.013f,gold?.092f:.117f,t));
            });
            if(far)return;
            // Recessed gill operculum, pectoral fin and narrow jaw crease.
            Patch(-5,16,1,(s,t)=>{
                float v=-.85f+s*1.69f;
                return TopAt(.208f+.038f*(1-v*v)+.006f*t,v)+Y*.00081f;
            });
            Patch(-6,16,1,(s,t)=>{
                float v=-.84f+s*1.68f;
                return TopAt(.199f+.037f*(1-v*v)+.008f*t,v)+Y*.00096f;
            });
            Patch(-1,7,1,(s,t)=>TopAt(.001f+.09f*s,-.72f+.222f*s+.068f*t)+Y*.00077f);
            Patch(2+kind,7,5,(u,t)=>{
                float a=.249f+t*(.154f+.043f*u);
                float z=Lerp(-.425f+.45f*u,-.71f+.058f*u,t);
                return TopAt(a,z)+Y*(.0012f+.0027f*Sin(t*PI));
            });
            // Dorsal ray folds down towards the tail, with a second small fin below.
            foreach(int side in new[]{-1,1}){
                Patch(2+kind,11,3,(u,t)=>{
                    float a=(side>0?.269f:.536f)+u*(side>0?.23f:.13f)+.054f*t;
                    float reach=(side>0?.047f:.032f)*Pow(Max(.01f,Sin(PI*u)),.73f);
                    return Axis(a)+Y*(Bed(a)+length*(.012f+Width(a)*(.59f-.38f*t)))+
                        q*Z*(side*length*(Width(a)*.976f+reach*t));
                });
            }
            V eye=TopAt(.108f,.173f);
            float radius=length*(gold?.024f:.021f);
            void Lens(V center,float size,float baseY,float dome,int band)
            {
                int mid=CatchVertex(center+Y*(baseY+dome),Y,band,0,0);
                for(int i=0;i<=14;i++){
                    float a=i*PI/7;
                    V radial=q*P(Cos(a),0,-Sin(a));
                    int k=CatchVertex(center+radial*size+Y*baseY,(Y+.37f*radial).normalized,band,Cos(a),Sin(a));
                    if(i>0){indices.Add(mid);indices.Add(k-1);indices.Add(k);}
                }
            }
            Lens(eye,radius*1.2f,-.0007f,.0027f,-1);
            Lens(eye,radius,.0014f,.0015f,-2);
            Lens(eye,radius*.67f,.00262f,.0014f,-3);
            Lens(eye+q*P(-.29f,0,.18f)*radius,radius*.149f,.00392f,.0005f,-4);
        }
    }
}
