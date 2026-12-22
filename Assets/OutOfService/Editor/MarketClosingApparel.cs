using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        internal static readonly string[] ApparelNames={
            "여성 니트","캐주얼 셔츠","데님·치노","면 티셔츠","가디건",
            "아동복","아동 외투","베이직 웨어","라운지웨어","아동 니트"
        };
        internal static readonly V[] ApparelPositions={
            new(-32.5f,5,-23.5f),new(-22.5f,5,-23.5f),new(-12.5f,5,-23.5f),
            new(-32.5f,5,-1.5f),new(-22.5f,5,-1.5f),new(-32.5f,5,9.5f),
            new(-22.5f,5,9.5f),new(-12.5f,5,9.5f),new(-32.5f,5,20.5f),new(-22.5f,5,20.5f)
        };
        internal static readonly V KnitCellPosition=new(-32.12f,5.875f,-23.432f);

        // The upper cloth is not planar. Bindings, folded sleeves and tags sample
        // this same drape so they conform to the compressed shoulders and hem.
        void Garment(V p,float angle,float width,float depth,float h,int fabric,int seed,
                     bool cardigan,bool top,bool far)
        {
            Q q=Turn(angle);
            bool pants=fabric>=16;
            float phase=seed*1.234f;
            float swing=.023f*Sin(phase);
            int edge=pants?fabric:24+fabric%8;
            V Panel(float x,float z)
            {
                float u=x*(1-.086f*Pow(Abs(z),10f))+.013f*Sin(z*4+phase)+swing*z;
                float v=z*(1-.072f*Pow(Abs(x),10f))+.015f*Cos(x*6+phase*.77f);
                float a=Sin(9*x+z*2.1f+phase);
                float crest=Sin(4*x-5*z+phase*.83f);
                float seam=Pow(Abs(x),8)+Pow(Abs(z),9);
                float dip=Exp(-24*Sq(x+.12f*Sin(z*4+phase))-.42f*z*z);
                float level=.986f+.044f*a+.044f*crest-.106f*seam;
                if(top)level+=.058f*Sin(x*17+z*3+phase)*Abs(x)+.035f*Cos(z*12-x*4)-.074f*dip;
                return p+q*P(width*.5f*u,h*level,depth*.5f*v);
            }
            int cols=far?4:top?17:7;
            int rows=far?4:top?15:6;
            for(int j=0;j<=rows;j++)for(int i=0;i<=cols;i++){
                float u=(float)i/cols,v=(float)j/rows;
                float x=2*u-1,z=2*v-1;
                V dx=Panel(x+.008f,z)-Panel(x-.008f,z);
                V dz=Panel(x,z+.008f)-Panel(x,z-.008f);
                V n=(V.Cross(dz,dx)*1e6f).normalized;
                int k=Vertex(Panel(x,z),n,fabric,u,v);
                if(i*j!=0)Face(k-cols-2,k-1,k,k-cols-1);
            }
            for(int side=0;side<4;side++){
                int count=side%2==0?cols:rows;
                V Rim(float x)=>side switch{0=>Panel(x,-1),1=>Panel(1,x),2=>Panel(-x,1),_=>Panel(-1,-x)};
                int slices=far?2:5;
                for(int j=0;j<=slices;j++)for(int i=0;i<=count;i++){
                    float u=(float)i/count;
                    float x=u*2-1,t=(float)j/slices;
                    V lip=Rim(x)-p;
                    V axis=(V.Cross(Y,Rim(x+.004f)-Rim(x-.004f))).normalized;
                    float roll=.009f*Sin(PI*t)+(.0019f*Sin(u*15+phase)-.004f)*Sin(2*PI*t);
                    V delta=lip+axis*roll;
                    delta.y=lip.y*t;
                    V n=(axis+Y*(t-.43f)*1.42f).normalized;
                    int k=Vertex(p+delta,n,fabric,u,.039f+.17f*t);
                    if(i*j!=0)Face(k-count-2,k-1,k,k-count-1);
                }
                if(far)continue;
                // Close the underside. The hem folds back at the front edge.
                V last=p+V.ProjectOnPlane(Rim(-1)-p,Y);
                for(int i=1;i<=count;i++){
                    V next=p+V.ProjectOnPlane(Rim(2f*i/count-1)-p,Y);
                    int k=Vertex(p,-Y,fabric,.5f,.5f);
                    Vertex(last,-Y,fabric,0,0);
                    Vertex(next,-Y,fabric,1,1);
                    indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                    last=next;
                }
            }
            if(!top)return;
            if(pants){
                Fold(fabric,far?2:10,2,(s,t)=>Panel(.962f*s,.645f+.227f*t)+Y*(.002f+.003f*Sin(PI*t)));
                if(far)return;
                Fold(56+fabric-16,7,6,(s,t)=>Panel(.493f*s-.228f,-.264f+.851f*t)+Y*.0017f);
                foreach(float x in new[]{-.76f,.18f,.77f})
                    Fold(fabric,2,4,(s,t)=>Panel(x+s*.05f,.596f+.32f*t)+Y*(.002f+.006f*Sin(t*PI)));
                Fold(50,3,3,(s,t)=>Panel(.467f+.189f*s,.682f+.158f*t)+Y*.006f);
                Pipe(Panel(-.703f,.53f),Panel(-.703f,.53f)+Y*.0042f,.0035f,51,7);
            }else{
                // A tucked shadow inside the actual rib binding and a sewn neck tape.
                float rx=cardigan?.34f:.368f,rz=cardigan?.287f:.227f;
                V Neck(float a,float scale,float lift)
                {
                    float z=.576f-rz*scale*Cos(a);
                    if(cardigan)z-=.267f*Pow(Max(0,Cos(a)),5)*scale;
                    return Panel(rx*scale*Sin(a),z)+Y*lift;
                }
                int count=far?10:26;
                for(int j=0;j<=4;j++)for(int i=0;i<=count;i++){
                    float u=(float)i/count,a=u*PI*2;
                    float radius=j switch{0=>.005f,1=>.81f,2=>.818f,3=>.92f,_=>1.05f};
                    float rise=j switch{0=>.0018f,1=>.0022f,2=>.010f,3=>.012f,_=>.0015f};
                    var n=(Y+q*P(Sin(a),0,-Cos(a))*(j==2?-.89f:j==4?.78f:0)).normalized;
                    int k=Vertex(Neck(a,radius,rise),n,j<2?55:edge,u,.25f*j);
                    if(i*j!=0)Face(k-count-2,k-count-1,k,k-1);
                }
                if(far)return;
                Fold(fabric%2==0?46:47,5,2,(s,t)=>Panel(.15f*s,.59f+.082f*t)+Y*.006f);
                if(cardigan){
                    Fold(edge,3,12,(s,t)=>Panel(.073f*s,-.93f+t*1.025f)+Y*(.003f+.0006f*s));
                    for(int k=0;k<4;k++){
                        V b=Panel(0,-.817f+k*.261f)+Y*.003f;
                        Revolve(b,fabric==2?53:54,9,Q.identity,(0,.007f),(.002f,.008f),(.004f,.006f),(.004f,0));
                        foreach(float a in new[]{-.0014f,.0014f})Pipe(b+X*a,b+X*a+Y*.0046f,.0008f,48,4);
                    }
                }else if(seed%3!=0){
                    // A loose sleeve breaks the outline of the topmost fold.
                    V Sleeve(float s,float t){
                        float x=-.911f+.949f*t+.102f*s;
                        float z=-.03f-.58f*t+.227f*s;
                        return Panel(x,z)+Y*(.001f+.016f*Cos(1.51f*s)+.003f*Sin(t*14+3*s));
                    }
                    Fold(fabric,6,13,Sleeve);
                    Fold(edge,6,5,(s,t)=>Sleeve(s,.819f+.18f*t)+Y*.0015f);
                }
            }
            // The ticket follows the cloth along the unattached side of the fold.
            float shift=.066f*Cos(seed*4.21f);
            Fold(42+seed%4,4,5,(s,t)=>Panel(.577f+.114f*s+t*shift,-.633f+.37f*t+.038f*s)+Y*(.002f+.001f*t*t));
            V hole=Panel(.577f+shift,-.278f)+Y*.003f;
            V seamPoint=Panel(.95f,-.125f);
            Run(53,.00073f,hole,(hole+seamPoint)*.5f+Y*.006f,seamPoint+Y*.001f);
        }

        static float Sq(float x)=>x*x;

        void ShopTicket(int i,bool far)
        {
            int role=i%5;
            bool rack=role==1 || role==3;
            float y=rack?1.62f:1.07f,w=rack?.64f:.51f;
            V p=P(-.88f,y,-.55f);
            // The original black frames are also batched with the table legs.
            // Replace only the printed inserts, and fit each frame to its own furniture.
            Front(p-Z*.0133f,w-.013f,.124f,32+i);
            if(rack){
                float top=role==1?1.88f:1.49f;
                Box(P(-1.27f,top,.05f),P(.079f,.09f,.089f),48,.004f);
                Box(P(-1.27f,top,-.223f),P(.032f,.032f,.546f),49);
                Box(P(-1.27f,(top+y)*.5f,-.494f),P(.032f,Abs(top-y)+.032f,.032f),49);
                Box(P(-1.10f,y,-.494f),P(.37f,.039f,.032f),48);
                Box(P(-1.05f,y,-.524f),P(.068f,.089f,.048f),48);
                if(!far)foreach(int sign in new[]{-1,1})
                    Pipe(P(sign*1.27f,top-.139f,.05f),P(sign*1.27f,top-.074f,.05f),.038f,50);
            }else{
                float deck=role==0?.874f:role==2?1.0265f:.921f;
                foreach(int sign in new[]{1,-1}){
                    float x=-.88f+.141f*sign;
                    float toe=role==0?-.202f:-.475f;
                    Box(P(x,deck+.005f,toe),P(.041f,.011f,.083f),48);
                    Box(P(x,(deck+y)*.5f,toe),P(.016f,y-deck,.016f),49);
                    Box(P(x,y,(toe-.544f)*.5f),P(.018f,.021f,toe+.544f),49);
                    if(!far)Pipe(P(x,deck,toe+.022f),P(x,deck+.013f,toe+.022f),.0048f,51,6);
                }
            }
        }

        void KnitCap(V p,int tile,int seed,bool far)
        {
            // Ribbed turnover band and a gathered six-panel crown.
            Q q=Turn(seed*19f);
            int segments=far?10:28;
            Skin(tile,far?4:9,segments,(t,a)=>{
                float pinch=1+.053f*t*Sin(6*a+seed+t*.59f);
                float rad=.104f*Cos(1.57f*t)*pinch;
                return p+q*P(rad*Sin(a)+.033f*t,.016f+.124f*Sin(1.57f*t),-rad*Cos(a)*.934f);
            });
            Revolve(p,24+tile%8,segments,q,(0,.098f),(.004f,.104f),(.038f,.11f),(.045f,.106f),(.044f,.093f));
            if(!far){
                Front(p+P(.012f,.024f,-.109f),.047f,.017f,47,-7);
                if(seed%2!=0)Skin(tile,7,12,(t,a)=>{
                    float radius=.029f*Sin(t*PI)*(1+.083f*Cos(5*a+t*8));
                    return p+q*P(.034f+radius*Sin(a),.161f-.03f*Cos(t*PI),-radius*Cos(a));
                });
            }
        }

        void ApparelBay(int id,bool far)
        {
            int ordinal=id*31;
            void Pile(float x,float y,float z,int n,int fabric,float angle,float width=.338f,
                      float depth=.315f,bool cardigan=false,float height=.047f){
                for(int j=0;j<n;j++){
                    int seed=++ordinal;
                    bool top=j==n-1;
                    float shift=Sin(seed*7.1f);
                    V center=P(x+(j>0?.011f*shift:0),y,z+.007f*Cos(seed*4.17f));
                    float yaw=angle+(top?3.6f:1.32f)*Sin(seed*3.76f);
                    float h=height*(1+.084f*Cos(seed*1.13f));
                    Garment(center,yaw,width*(1+.021f*shift),depth,h,fabric,seed,cardigan,top,far);
                    y+=h*.943f;
                }
            }

            ShopTicket(id,far);
            switch(id%5){
                case 0:
                    // The tops are oval. Keep the right end of the large table free for a pickup.
                    if(id==0){
                        Pile(-.891f,.874f,.182f,3,0,-6);
                        Pile(-.435f,.874f,.069f,2,8,2,.34f,.342f);
                        Pile(.017f,.874f,.239f,4,2,6,.343f,.33f,true);
                        KnitCap(P(.053f,.874f,-.14f),4,8,far);
                        Pile(.695f,.576f,-.342f,2,1,-3,.244f,.265f);
                        Pile(.997f,.576f,-.362f,1,9,7,.233f,.244f);
                    }else{
                        Pile(-.909f,.874f,.196f,2,11,-5,.281f,.302f);
                        Pile(-.498f,.874f,.102f,4,10,7,.307f,.328f);
                        Pile(-.064f,.874f,.176f,2,15,-9,.30f,.305f,true);
                        Pile(.364f,.874f,.10f,1,12,4,.264f,.265f);
                        KnitCap(P(.682f,.576f,-.345f),11,5,far);
                        KnitCap(P(.969f,.576f,-.327f),10,7,far);
                    }
                    if(!far)foreach(float z in new[]{-.21f,.44f})
                        foreach(float x in new[]{-.98f,.31f}){
                            Box(P(x,.815f,z),P(.076f,.052f,.082f),48);
                            Box(P(x,.044f,z),P(.054f,.053f,.054f),49);
                        }
                    break;
                case 1:
                case 3:
                    // The rack meshes combine some hanging and folded clothes. Keep both;
                    // fill only the open portions of the timber return at floor level.
                    Pile(-.174f,.263f,-.137f,id==6?3:2,id==1?9:id==3?14:id==6?11:8,-7,.291f,.295f);
                    if(id==3 || id==6)KnitCap(P(.99f,.263f,-.146f),id==3?3:2,id,far);
                    if(!far)foreach(int sign in new[]{-1,1}){
                        V clip=P(.823f*sign,.226f,-.431f);
                        Box(clip,P(.129f,.044f,.014f),48,.002f);
                        Front(clip-Z*.0077f,.113f,.032f,id<5?46:47);
                    }
                    break;
                case 2:
                    for(int level=0;level<3;level++){
                        float y=level==0?.2665f:level==1?.6765f:1.0265f;
                        float[] xs={-1.09f,-.634f,-.164f,.514f,1.019f};
                        for(int k=0;k<xs.Length;k++){
                            int index=level*7+k*3+id;
                            if(index%8==1 || (level==0 && k==0))continue;
                            Pile(xs[k],y,-.222f,1+index%4,id==2?16+(k+level)%6:19+(k+level)%5,
                                4*Cos(index*.676f),.309f,.374f,false,.042f);
                        }
                        for(int k=0;k<xs.Length;k++){
                            if((k+level)%3==1)continue;
                            int style=(id==2?16:20)+(k+level)%4;
                            Pile(xs[k],y,.349f,1+(k+level*2)%3,style,180,.288f,.29f,false,.039f);
                        }
                        if(far)continue;
                        foreach(int s in new[]{-1,1}){
                            V pt=P(0,y-.026f,.015f+s*.549f);
                            Box(pt,P(2.742f,.027f,.013f),48);
                            for(int k=0;k<5;k++)Front(pt+P(xs[k],0,s*.007f),.099f,.024f,47,s<0?0:180);
                        }
                    }
                    break;
                case 4:
                    for(int k=0;k<4;k++){
                        int tint=id==4?new[]{4,7,2,1}[k]:new[]{12,6,15,10}[k];
                        float x=-1.044f+k*.435f;
                        Pile(x,.921f,.021f+(k%2==0?.08f:-.053f),1+(k+id)%3,tint,4*Sin(k+id),.312f,.328f,true);
                    }
                    Pile(1.016f,.5575f,-.102f,2,id==4?5:12,3,.317f,.315f);
                    Pile(-.89f,.39f,-.139f,2,id==4?1:15,7,.277f,.289f);
                    Pile(-.405f,.39f,-.123f,3,id==4?9:12,-9,.28f,.276f);
                    if(!far){
                        Box(P(-.36f,.867f,-.537f),P(1.908f,.014f,.008f),51);
                        Box(P(1.02f,.51f,-.419f),P(.74f,.014f,.008f),51);
                    }
                    break;
            }
        }

        Material Apparel(Texture2D yarn,Texture2D weave)
        {
            if(!yarn||!weave)throw new InvalidOperationException("Missing SoOim wool or twill");
            var cloth=new Material(solid.shader){name="Homeway | cable knit and twill",enableInstancing=true};
            cloth.SetTexture("_BaseMap",yarn);
            cloth.SetTexture("_BumpMap",weave);
            cloth.SetFloat("_BumpScale",.64f);
            cloth.SetFloat("_Smoothness",.13f);
            cloth.SetColor("_BaseColor",new Color(.827f,.818f,.8f,1));
            cloth.EnableKeyword("_NORMALMAP");
            cloth.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            cloth.SetFloat("_SpecularHighlights",0);
            context.AddObjectToAsset("loom",cloth);
            for(int i=0;i<ApparelNames.Length;i++){
                string label="Sooim - "+ApparelNames[i];
                for(int j=0;j<2;j++){
                    Begin(label+(j==1?" - distance":""),ApparelPositions[i],i is 1 or 4 or 7?180:0,false,cloth);
                    ApparelBay(i,j==1);
                    Flush();
                }
                var close=root.Find(label);
                var proxy=root.Find(label+" - distance");
                proxy.SetParent(close,true);
                var lod=close.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.228f,new Renderer[]{close.GetComponent<MeshRenderer>()}),
                    new LOD(.022f,new Renderer[]{proxy.GetComponent<MeshRenderer>()})});
                lod.RecalculateBounds();
            }
            return cloth;
        }
    }
}
