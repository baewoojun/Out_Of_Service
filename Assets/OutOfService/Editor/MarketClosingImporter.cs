using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    // A source model, imported into a native Unity prefab and spatially batched meshes.
    // Nothing here builds meshes or reads files while the player is running.
    [ScriptedImporter(4, "homeway")]
    public sealed partial class MarketClosingImporter : ScriptedImporter
    {
        internal const string Folder = "Assets/OutOfService/Art/Closing/";
        internal const string FileName = Folder+"AfterHours.homeway";
        internal const string RootName = "Homeway closing shift";
        AssetImportContext context;
        Transform root;
        readonly List<V> points = new(), normals = new();
        readonly List<Vector2> uv = new();
        readonly List<int> indices = new();
        Material solid, wet, lit, stock, displayPrint;
        string group;
        V anchor;
        Q yaw;
        bool detail, mobile;
        Material finish;
        static readonly V X=V.right, Y=V.up, Z=V.forward;
        static Q Turn(float angle)=>Q.AngleAxis(angle,Y);
        static V P(float x,float y,float z)=>new(x,y,z);

        public override void OnImportAsset(AssetImportContext ctx)
        {
            context=ctx;
            root=new GameObject(RootName).transform;
            ctx.AddObjectToAsset("homeway",root.gameObject);
            ctx.SetMainObject(root.gameObject);
            Texture2D Sheet(string name)
            {
                string path=Folder+name+".png";
                ctx.DependsOnArtifact(path);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            var albedo=Sheet("Print");var mask=Sheet("Mask");var grain=Sheet("Grain");
            if(!albedo || !mask || !grain) throw new InvalidDataException("Homeway trim sheets are missing.");
            solid=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Homeway | satin trim and paper",enableInstancing=true};
            solid.SetTexture("_BaseMap",albedo);
            solid.SetTexture("_BumpMap",grain);solid.SetFloat("_BumpScale",.52f);
            solid.SetTexture("_MetallicGlossMap",mask);solid.SetFloat("_Smoothness",1f);
            solid.SetTexture("_OcclusionMap",mask);solid.SetFloat("_OcclusionStrength",.86f);
            foreach(var kw in new[]{"_NORMALMAP","_METALLICSPECGLOSSMAP","_OCCLUSIONMAP"})solid.EnableKeyword(kw);
            ctx.AddObjectToAsset("solid",solid);
            wet=new Material(solid){name="Homeway | condensation and contact film",renderQueue=3010};
            wet.SetOverrideTag("RenderType","Transparent");
            wet.SetFloat("_Surface",1);wet.SetFloat("_ZWrite",0);wet.SetFloat("_Blend",0);
            wet.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);wet.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            wet.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");wet.SetShaderPassEnabled("ShadowCaster",false);
            ctx.AddObjectToAsset("wet",wet);
            lit=new Material(solid){name="Homeway | backlit lettering"};
            lit.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
            lit.EnableKeyword("_EMISSION");lit.SetColor("_EmissionColor",Color.white*1.18f);lit.SetTexture("_EmissionMap",albedo);
            ctx.AddObjectToAsset("lit",lit);
            stock=new Material(solid){name="Homeway | counter merchandise"};
            var goods=Sheet("Stock");var finishMap=Sheet("StockMask");var normal=Sheet("StockNormal");
            if(!goods || !finishMap || !normal)throw new InvalidDataException("Missing shelf stock material sheets.");
            stock.SetTexture("_BaseMap",goods);
            stock.SetTexture("_MetallicGlossMap",finishMap);stock.SetTexture("_OcclusionMap",finishMap);
            stock.SetTexture("_BumpMap",normal);stock.SetFloat("_BumpScale",.78f);
            ctx.AddObjectToAsset("merchandise",stock);
            var print = Sheet("TradePrint");
            if (!print) throw new InvalidDataException("Missing department print sheet.");
            displayPrint = new Material(solid.shader){name="Homeway | matte display paper",enableInstancing=true};
            displayPrint.SetTexture("_BaseMap",print);
            displayPrint.SetFloat("_Smoothness",.21f);
            ctx.AddObjectToAsset("displayPrint",displayPrint);
            Services(); Basement(); Grocery(); Fashion(); Fixtures(); Details(); Merchandising();
            DepartmentDisplays();
            Florist(Sheet("Botanical"));
            Dispensary(Sheet("Onyu"));
            var fabric=Apparel(Sheet("Loom"),Sheet("LoomNormal"));
            StaffBreak(Sheet("Break"),fabric);
            Cleaners(Sheet("Baneul"),fabric);
            FarmShop(Sheet("Greengrocer"));
            ShopCounters(Sheet("CounterPrint"));
            ClosingRounds(Sheet("DeepFreeze"));
            ConcourseMarkers(Sheet("Arcade"));
            FacingRange(Sheet("MarketRange"));
            foreach(string line in File.ReadAllLines(ctx.assetPath))
            {
                if(string.IsNullOrWhiteSpace(line)||line.StartsWith("#"))continue;
                string[] a=line.Split(' ');
                float F(int i)=>float.Parse(a[i],CultureInfo.InvariantCulture);
                Practical(a[0],P(F(1),F(2),F(3)),P(F(4),F(5),F(6)),F(7),F(8),a[9]);
            }
            Flush();
        }
        void Begin(string name,V pos,float rotate=0,bool fine=false,Material material=null,bool moves=false)
        {
            Flush(); group=name;anchor=pos;yaw=Turn(rotate);
            detail=fine;finish=material?material:solid;mobile=moves;
        }
        void Flush()
        {
            if(points.Count==0)return;
            var mesh=new Mesh{name=group};
            if(points.Count>65534)throw new InvalidDataException("Split the merchandise batch "+group);
            mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
            mesh.RecalculateTangents();mesh.RecalculateBounds();
            context.AddObjectToAsset(group,mesh);
            var part=new GameObject(group,typeof(MeshFilter),typeof(MeshRenderer));
            part.transform.SetParent(root,false);part.transform.localPosition=anchor;part.transform.localRotation=yaw;
            part.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=part.GetComponent<MeshRenderer>();r.sharedMaterial=finish;
            if(detail||(finish!=solid && finish!=stock))r.shadowCastingMode=ShadowCastingMode.Off;
            int layer=LayerMask.NameToLayer("Market Small Props");
            if(detail && layer>=0)part.layer=layer;
            if(group=="Rolling cart"){
                var c=part.AddComponent<BoxCollider>();c.center=P(0,.516f,-.033f);c.size=P(.55f,1,.949f);
            }
            if(detail && !mobile && mesh.bounds.size.magnitude<3 &&
                !group.StartsWith("Baneul / ",StringComparison.Ordinal)){
                var lod=part.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.018f,new Renderer[]{r})});
                lod.RecalculateBounds();
            }
            if(!mobile)GameObjectUtility.SetStaticEditorFlags(part,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
            points.Clear();normals.Clear();uv.Clear();indices.Clear();
        }
        int Vertex(V v,V n,int tile,float u,float w)
        {
            if(!float.IsFinite(v.sqrMagnitude) || !float.IsFinite(n.sqrMagnitude))
                throw new InvalidDataException("Nonfinite vertex: "+group);
            points.Add(v);normals.Add(n);
            bool four=finish==botanical||finish==shiftPaper||finish==tailoring||finish==harvestPaper||finish==freezerInk||finish==shell||finish==enamel;
            int cols=finish==displayPrint?2:(four||finish==counterPrint)?4:8;
            int rows=finish==stock||finish==displayPrint||finish==rangeInk||four?4:8;
            if(tile<0||tile>=rows*cols)throw new InvalidDataException(group+" uses a missing trim tile");
            uv.Add(new Vector2(((tile%cols)+.034f+u*.932f)/cols,(rows-1-tile/cols+.034f+w*.932f)/rows));
            return points.Count-1;
        }
        void Face(int a,int b,int c,int d)
        {
            indices.Add(a);indices.Add(b);indices.Add(c);
            indices.Add(c);indices.Add(d);indices.Add(a);
        }
        void Surface(V c,V right,V up,int tile)
        {
            var n=V.Cross(up,right).normalized;
            V h=right*.5f,v=up*.5f;
            Face(Vertex(c-h-v,n,tile,0,0),Vertex(c-h+v,n,tile,0,1),Vertex(c+h+v,n,tile,1,1),Vertex(c+h-v,n,tile,1,0));
        }
        void Front(V c,float w,float h,int tile,float angle=0)=>Surface(c,Turn(angle)*X*w,Y*h,tile);
        void Top(V c,float w,float h,int tile,float angle=0)=>Surface(c,Turn(angle)*X*w,Turn(angle)*Z*h,tile);
        // Project a bevelled profile onto all six sides, keeping the flat faces planar.
        void Box(V c,V size,int tile,float bevel=0,float angle=0)
        {
            var q=Turn(angle);
            V half=size*.5f;
            float r=Min(bevel,Min(half.x,Min(half.y,half.z))*.92f);
            for(int i=0;i<6;i++){
                int k=i%3,u=(k+1)%3,v=(k+2)%3;
                V a=V.zero,b=V.zero,n=V.zero;
                n[k]=i>=3?1:-1;a[u]=i>=3?-1:1;b[v]=1;
                if(r<=0){Surface(c+q*n*half[k],q*a*size[u],q*b*size[v],tile);continue;}
                float Offset(int t,float h)=>t switch {0=>-h,1=>-h+r,2=>h-r,_=>h};
                for(int j=0;j<4;j++)for(int l=0;l<4;l++){
                    float s=Offset(l,half[u]),t=Offset(j,half[v]);
                    var p=n*half[k]+a*s+b*t;
                    var inner=n*(half[k]-r)+a*Clamp(s,r-half[u],half[u]-r)+b*Clamp(t,r-half[v],half[v]-r);
                    var normal=(p-inner).normalized;
                    int m=Vertex(c+q*(inner+normal*r),q*normal,tile,s/size[u]+.5f,t/size[v]+.5f);
                    if(l>0&&j>0)Face(m-5,m-1,m,m-4);
                }
            }
        }
        void Revolve(V p,int tile,int count,Q rotation,params (float y,float r)[] rings)
        {
            for(int j=0;j<rings.Length;j++){
                var prev=rings[Max(0,j-1)];var next=rings[Min(rings.Length-1,j+1)];
                for(int k=0;k<=count;k++){
                    float a=2*PI*k/count;
                    V ray=new(Sin(a),0,-Cos(a));
                    var n=(ray*(next.y-prev.y)-Y*(next.r-prev.r)).normalized;
                    int m=Vertex(p+rotation*(Y*rings[j].y+ray*rings[j].r),rotation*n,tile,(float)k/count,(float)j/(rings.Length-1));
                    if(k>0&&j>0)Face(m-count-2,m-1,m,m-count-1);
                }
            }
        }
        void Pipe(V a,V b,float radius,int tile,int steps=8)
        {
            float h=V.Distance(a,b);
            // Independent barrel normals keep long pipes cylindrical under raking light.
            var q=Q.FromToRotation(Y,b-a);
            Revolve(a,tile,steps,q,(0,radius),(h,radius));
            for(int i=0;i<steps;i++){
                float t=i*2*PI/steps,w=(i+1)*2*PI/steps;
                var l=q*P(Sin(t),0,-Cos(t))*radius;
                var r=q*P(Sin(w),0,-Cos(w))*radius;
                int dot=Vertex(a,q*-Y,tile,.5f,.5f);
                Vertex(a+l,q*-Y,tile,.5f+.5f*Sin(t),.5f+.5f*Cos(t));
                Vertex(a+r,q*-Y,tile,.5f+.5f*Sin(w),.5f+.5f*Cos(w));
                Vertex(b,q*Y,tile,.5f,.5f);
                Vertex(b+r,q*Y,tile,.5f+.5f*Sin(w),.5f+.5f*Cos(w));
                Vertex(b+l,q*Y,tile,.5f+.5f*Sin(t),.5f+.5f*Cos(t));
                for(int j=0;j<6;j++)indices.Add(dot+j);
            }
        }
        void Run(int tile,float radius,params V[] path)
        {
            for(int i=1;i<path.Length;i++)Pipe(path[i-1],path[i],radius,tile);
        }
        void Practical(string id,V p,V target,float power,float range,string tint)
        {
            // Continuously suspended folded housing, prismatic lens and a single linked pool of light.
            if(p.y>0 && p.y<5 && Abs(p.x)<7.7f && Abs(p.z)<10.1f)
                throw new InvalidDataException("No suspended hardware in the atrium: "+id);
            float ceiling=p.y<0?-.40f:p.y<5?4.6f:id=="Break"?8.1f:10f;
            bool pendant=id.StartsWith("Pendant");
            float length=pendant?.5f:1.38f;
            Begin("Carrier "+id,p,0,false,null,id=="PendantTasting");
            foreach(int sign in new[]{-1,1})Pipe(new V(sign*length*.34f,.046f,0),new V(sign*length*.34f,ceiling-p.y,0),.008f,0);
            Box(new V(0,.04f,0),new V(length,.08f,.224f),40,.014f);
            foreach(int side in new[]{-1,1})Box(new V(0,-.006f,.106f*side),new V(length,.05f,.018f),0);
            Begin("Lens "+id,p,0,false,lit,true);
            Box(new V(0,-.008f,0),new V(length-.075f,.022f,.165f),tint=="amber"?38:15,.008f);
            Flush();
            var tr=root.GetChild(root.childCount-1);
            var source=new GameObject("Emitter "+id,typeof(Light)).GetComponent<Light>();
            source.transform.SetParent(tr,false);source.transform.localPosition=V.down*.042f;
            source.transform.rotation=Q.LookRotation(target-p,Z);
            source.type=LightType.Spot;source.spotAngle=pendant?76:97;source.innerSpotAngle=pendant?36:48;
            source.enabled=!id.StartsWith("Breaker_",StringComparison.Ordinal);
            source.intensity=power;source.range=range;source.shadows=LightShadows.None;
            source.color=tint switch{"amber"=>new Color(1,.78f,.54f),"mint"=>new Color(.67f,.88f,.79f),
                "ice"=>new Color(.65f,.82f,1f),"linen"=>new Color(1,.89f,.74f),_=>new Color(.87f,.91f,.91f)};
            tr.gameObject.AddComponent<MarketLampLens>().source=source;
        }
    }
}
