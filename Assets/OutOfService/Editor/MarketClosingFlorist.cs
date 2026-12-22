using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        Material botanical;

        // Advance along a stem or a fold in v. Preserve an illuminated back face
        // on curled edges without making the rest of the material two-sided.
        void Fold(int tile,int across,int length,Func<float,float,V> shape)
        {
            const float e=.003f;
            for(int j=0;j<=length;j++)for(int i=0;i<=across;i++){
                float u=i*2f/across-1f,v=(float)j/length;
                V p=shape(u,v);
                V along=shape(u,Min(1,v+e))-shape(u,Max(0,v-e));
                V side=shape(Min(1,u+e),v)-shape(Max(-1,u-e),v);
                V n=(V.Cross(along,side)*1e9f).normalized;
                if(n.sqrMagnitude<.5f)n=Y;
                int k=Vertex(p,n,tile,(1+u)*.5f,v);
                Vertex(p,-n,tile,(1+u)*.5f,v);
                if(i*j==0)continue;
                int prev=k-2*(across+1);
                Face(prev-2,k-2,k,prev);
                Face(prev+1,k+1,k-1,prev-1);
            }
        }

        void Sprig(V p,float angle,float rise,float span,int shade,bool far)
        {
            Q q=Turn(angle);
            Fold(shade,far?1:4,far?2:5,(s,t)=>{
                float b=Sin(t*PI);
                float width=(.04f+Pow(Max(0,b),shade==5?.55f:.85f))*(shade==5?.159f:.12f);
                float rib=(.038f-.052f*Abs(s))*b;
                return p+q*P(span*(s*width+.044f*t*t),t*rise+span*(b*.19f+rib+s*.047f*t),t*span);
            });
        }

        void Rosette(V p,V axis,float r,int color,int seed,bool daisy,bool far)
        {
            var q=Q.FromToRotation(Y,axis);
            if(far){
                Skin(color,3,10,(t,a)=>{
                    float h=daisy?.39f:.88f;
                    float ring=Sin(PI*t)*.8f*(1f+.11f*Cos(7*a));
                    return p+q*P(r*ring*Sin(a),h*r*t,-r*ring*Cos(a));
                });
                return;
            }
            // Guard petals roll outwards. The centre stays tightly cupped.
            int layers=daisy?2:3;
            for(int ring=0;ring<layers;ring++){
                int count=daisy?11-ring:7-ring;
                for(int k=0;k<count;k++){
                    float a=seed*31f+ring*47f+k*360f/count;
                    Q orient=q*Turn(a);
                    float lift=.075f*Cos(seed*2.36f+k*9.1f+ring*5.7f);
                    float size=1+.066f*Sin(a);
                    Fold(color,daisy?2:4,4,(s,t)=>{
                        float bell=Pow(Max(0,Sin(PI*t)),daisy?.46f:.64f);
                        float d=daisy?.28f:.50f;
                        float w=daisy?.07f+.22f*bell:(.045f+.34f*bell+.276f*t)*(1-.224f*ring);
                        float reach=daisy?.105f+(.88f-ring*.19f)*t:
                            .06f+(.84f-.29f*ring)*Sin(1.43f*t)-.103f*t*t*(ring+1);
                        float margin=.05f*t*t*Sin(7*s+a)+.03f*Sin(3*s+t);
                        float y=daisy?.13f+t*(d+.12f*ring+lift)+.061f*s*s*bell-.187f*t*t:
                            (.035f+.976f*t-(.40f-.18f*ring)*Pow(t,4)+margin+lift*t-.072f*t*s*s);
                        return p+orient*P(r*size*(s*w+t*t*(daisy?.013f:.127f)),
                            r*y,r*(size*reach-s*s*w*d+.018f*t*Sin(a)));
                    });
                }
            }
            float height=daisy?.34f:.86f;
            Revolve(p,daisy?8:color,10,q,(0,.02f*r),(.16f*r,.218f*r),
                    (height*r,.185f*r),((height+.046f)*r,.005f*r));
            if(daisy)for(int k=0;k<9;k++){
                V node=p+q*P(.178f*r*Sin(.698f*k),.285f*r,.178f*r*Cos(.698f*k));
                Revolve(node,2,5,q,(0,.047f*r),(.079f*r,.065f*r),(.107f*r,0));
            }
            Revolve(p,4,7,q,(-.067f*r,.05f*r),(.046f*r,.151f*r),(.145f*r,.24f*r));
        }

        void Bundle(V origin,int seed,bool handTied,bool far)
        {
            int n=handTied?7:10;
            float h=handTied?.405f:.46f;
            for(int j=0;j<n;j++){
                float k=j*2.39996f+seed,s=Sqrt(j/(n-1f));
                float spread=(handTied?.126f:.157f)*s;
                V side=P(Sin(k),0,Cos(k));
                V bloom=origin+side*spread+Y*(h+.085f*(1-s)+.034f*Cos(k*2.18f));
                V start=origin+Y*.05f-side*.026f;
                V knot=origin+Y*.207f+side*(handTied?.022f:.061f);
                Pipe(start,knot,.0032f,4,5);
                Pipe(knot,bloom,.003f,6,5);
                bool daisy=(j+seed)%4==0;
                int tint=daisy?1:handTied?(j%3==1?2:1):(j%5==1?3:0);
                Rosette(bloom,Y+side*(.32f+s*.68f),(.056f+.008f*Sin(k))*(daisy?.81f:1),
                        tint,seed+j,daisy,far);
                V node=V.Lerp(knot,bloom,.4f);
                Sprig(node,k*Rad2Deg+33,.037f,.133f,j%3+4,far);
                if(far)continue;
                Sprig(V.Lerp(knot,bloom,.62f),k*Rad2Deg-55,.052f,.096f,j%2+4,false);
            }
            if(far)return;
            // Dusty green eucalyptus and cream filler break up the rose silhouettes.
            for(int j=0;j<6;j++){
                float a=seed+j*1.047f;
                V side=P(Sin(a),0,Cos(a));
                V p=origin+side*.019f+Y*.181f;
                V tip=origin+side*(handTied?.157f:.18f)+Y*(h+.079f*Cos(a*8));
                Pipe(p,tip,.0023f,5,5);
                for(int nLeaf=0;nLeaf<6;nLeaf++){
                    float t=.41f+nLeaf*.115f;
                    V node=V.Lerp(p,tip,t);
                    Sprig(node,a*Rad2Deg+(nLeaf%2==0?71:-73),.039f,.085f-t*.025f,5,false);
                    if(nLeaf<3)continue;
                    V bud=node+side*.018f+Y*.048f;
                    Pipe(node,bud,.0013f,4,4);
                    Revolve(bud,1,7,Q.identity,(0,.001f),(.006f,.009f),(.014f,.007f),(.018f,0));
                }
            }
        }

        void Tissue(V basePoint,bool far)
        {
            // Two offset folded sheets flare from the same gathered waist.
            for(int layer=0;layer<2;layer++){
                float phase=layer*2.77f;
                Fold(9-layer,far?14:54,far?2:7,(s,t)=>{
                    float a=PI*s+phase;
                    float fold=Sin(14*a+t*2.33f);
                    float r=.031f+.132f*t-.022f*layer*t+.012f*t*fold;
                    float h=.17f+.16f*t+.055f*t*Cos(3*a+phase)-.057f*t*Cos(a);
                    return basePoint+P(r*Sin(a),h,-r*Cos(a));
                });
            }
        }

        void PottedFlowers(bool tall,bool far)
        {
            // Existing 1.80 x 1.15 benches use five pots on a 49 cm staggered grid.
            for(int j=0;j<5;j++){
                if(j==(tall?2:0))continue;
                float scale=.34f+.06f*(j%3);
                V soil=P((j%3-1)*.49f,.274f*scale,(j/3-.5f)*.49f);
                int count=(j%2==1)?4:3;
                for(int n=0;n<count;n++){
                    float a=2.4f*n+j*4.74f;
                    V side=P(Sin(a),0,Cos(a));
                    V tip=soil+side*(.073f+.013f*n)+Y*(scale*(1.02f+.117f*Sin(a*8))+.025f*n);
                    var node=V.Lerp(soil,tip,.55f)-side*.029f;
                    Pipe(soil,node,.003f,4,5);
                    Pipe(node,tip,.0026f,6,5);
                    Sprig(node,a*Rad2Deg,.072f,.098f,4+n%3,far);
                    int color=tall?(j==1?0:1):(j<3?2:3);
                    Rosette(tip,Y+side*.57f-Z*.37f,.048f+.006f*Cos(a),color,j+n,tall||j==1,far);
                }
            }
        }

        void FloristTools(V anchor)
        {
            Shelf("B1 wrap desk brassware",anchor,90);
            V tub=P(-.447f,0,.018f);
            // Galvanized, rolled rim cut-flower bucket, raised handle sockets.
            Revolve(tub,0,28,Q.identity,(0,.076f),(.007f,.083f),(.014f,.082f),
                (.185f,.111f),(.193f,.111f),(.201f,.115f),(.207f,.114f),
                (.209f,.110f),(.203f,.106f),(.19f,.106f),(.012f,.076f),(.012f,.001f));
            Revolve(tub,5,28,Q.identity,(.048f,.089f),(.049f,.09f),(.132f,.103f),(.134f,.102f));
            Revolve(tub,1,24,Q.identity,(.131f,.101f),(.132f,.0001f));
            foreach(int s in new[]{-1,1}){
                Pipe(tub+P(.094f*s,.163f,0),tub+P(.116f*s,.163f,0),.009f,7);
                V Hook(int k)=>tub+P(.114f*s*Cos(k*PI/22),.163f-.075f*Sin(k*PI/22),-.10f*Sin(k*PI/22));
                for(int k=0;k<11;k++)Pipe(Hook(k),Hook(k+1),.0021f,7,5);
            }
            // Stepped wooden ribbon spindle. Shaft actually passes through each core.
            V rack=P(-.05f,0,.187f);
            Box(rack+Y*.009f,P(.339f,.018f,.135f),3,.004f);
            foreach(int s in new[]{1,-1})
                Box(rack+P(.151f*s,.066f,0),P(.017f,.108f,.073f),3,.005f);
            Pipe(rack+P(-.169f,.09f,0),rack+P(.169f,.09f,0),.008f,7);
            for(int j=0;j<5;j++){
                V p=rack+P(-.128f+.052f*j,.09f,0);
                float radius=.061f-.005f*(j%3);
                Q axis=Q.FromToRotation(Y,X);
                var hue=new[]{5,6,4,7,9};
                Revolve(p,hue[j],22,axis,(0,radius),(.043f,radius));
                foreach(float end in new[]{-.002f,.043f}){
                    Revolve(p+X*end,2,22,axis,(0,.007f),(0,.066f),(.002f,.066f),(.002f,.007f));
                }
            }
            // Florist's snips laid on top of a sheaf, not a standing interaction prop.
            V mat=P(-.055f,0,-.096f);
            for(int j=0;j<4;j++)Box(mat+Y*(.001f+.0018f*j),P(.358f,.0018f,.241f),
                j==3?6:j==2?9:11,0,-7+j*3);
            V pivot=mat+P(-.034f,.015f,0);
            Q turn=Turn(-33);
            foreach(int side in new[]{1,-1}){
                V Handle(float a)=>pivot+turn*P(-.069f+.037f*Cos(a),0,side*(.028f+.019f*Sin(a)));
                for(int i=0;i<14;i++)Pipe(Handle(PI*i/7),Handle(PI*(i+1)/7),.0058f,5,6);
                Pipe(Handle(0),pivot,.006f,5);
                V tip=pivot+turn*P(.096f,.002f,.011f*side);
                Revolve(pivot,0,8,Q.FromToRotation(Y,tip-pivot),(0,.006f),(.087f,.003f),(.098f,0));
            }
            Pipe(pivot-Y*.007f,pivot+Y*.009f,.0065f,7);
            Box(P(-.326f,-.131f,-.294f),P(.368f,.119f,.044f),7,.006f);
            Box(P(.33f,-.129f,-.294f),P(.285f,.112f,.042f),5,.006f);
        }

        void Parcel(V b,bool far)
        {
            // Semi-rigid gusseted florist carrier, paper handles through rolled-over holes.
            Box(b+Y*.003f,P(.235f,.006f,.182f),10);
            foreach(int s in new[]{-1,1}){
                Fold(10,far?4:12,3,(x,t)=>b+P((.117f+.012f*t)*x,.177f*t,
                    s*(.09f+.013f*t+.003f*Cos(4*x+t))));
                Fold(10,4,2,(x,t)=>b+P(s*(.117f+.012f*t-.015f*t*(1-Abs(x))),.177f*t,
                    x*(.09f+.013f*t+.003f*Cos(4*s+t))));
                if(far)continue;
                V Handle(int k)=>b+P(.071f*Cos(k*PI/14),.149f+.103f*Sin(k*PI/14),
                    s*(.105f+.026f*Sin(k*PI/14)));
                for(int k=0;k<14;k++)Pipe(Handle(k),Handle(k+1),.0031f,9,5);
                foreach(int d in new[]{0,14})Pipe(Handle(d)-Z*.006f,Handle(d)+Z*.006f,.006f,8);
            }
            Front(b+P(0,.082f,-.102f),.116f,.059f,12);
        }

        void Florist(Texture2D sheet)
        {
            if(!sheet)throw new InvalidOperationException("No florist print and petal sheet");
            botanical=new Material(solid.shader){name="Homeway | cut flowers and paper",enableInstancing=true};
            botanical.SetTexture("_BaseMap",sheet);botanical.SetFloat("_Smoothness",.226f);
            context.AddObjectToAsset("botanical",botanical);

            V desk=P(8.35f,-4.122f,12.28f);
            FloristTools(desk);
            void Arrangement(string label,V origin,Action<bool> draw)
            {
                for(int j=0;j<2;j++){
                    Begin(label+(j==1?" - distance":""),origin,90,false,botanical);
                    draw(j==1);
                    Flush();
                }
                Transform near=root.Find(label),far=root.Find(label+" - distance");
                far.SetParent(near,true);
                var lod=near.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.183f,new Renderer[]{near.GetComponent<MeshRenderer>()}),
                    new LOD(.02f,new Renderer[]{far.GetComponent<MeshRenderer>()})});
                lod.RecalculateBounds();
            }
            Arrangement("Ipsae - counter",desk,far=>{
                V pos=P(.411f,0,.02f);
                Bundle(P(-.447f,0,.018f),1,false,far);
                Parcel(pos,far);
                Tissue(pos,far);
                Bundle(pos,7,true,far);
                Front(P(-.326f,-.131f,-.3167f),.353f,.107f,12);
                Front(P(.33f,-.129f,-.3157f),.274f,.102f,13);
                if(!far){
                    Top(P(.181f,.001f,-.168f),.115f,.07f,15,9);
                    // Ribbon running off the half-used centre reel, cut stalks and petals.
                    Fold(11,2,23,(s,t)=>{
                        float u=Clamp01(t*3);
                        float tail=Clamp01((t-.3333f)*1.5f);
                        float drape=Sin(u*PI*.5f);
                        return P(-.052f+.009f*s+.102f*tail+.016f*Sin(8*tail),
                            .09f-.07f*drape-.0119f*SmoothStep(0,1,tail*3.4f)+.003f*Sin(10*tail)*Sin(10*tail),
                            .136f-.063f*u*u-.25f*tail);
                    });
                    for(int j=0;j<3;j++){
                        var q=Turn(36+j*57);
                        V p=P(-.584f+.089f*j,.001f,-.149f-.051f*Sin(j*5));
                        Fold(j==2?1:0,4,4,(s,t)=>p+q*P(s*.021f*(.1f+.91f*Sin(t*2.49f)),
                            .004f*s*s+.006f*t*t,t*.037f));
                    }
                    Pipe(P(-.369f,.0025f,-.231f),P(-.485f,.0025f,-.215f),.0025f,4,6);
                    Pipe(P(-.334f,.0025f,-.187f),P(-.411f,.0025f,-.210f),.0025f,6,6);
                    Fold(12,12,2,(s,t)=>{
                        float r=.094f+.0068f*t;
                        return P(-.447f+r*Sin(.52f*s),.071f+.045f*t,.018f-r*Cos(.52f*s));
                    });
                }
            });
            foreach(bool tall in new[]{true,false}){
                V deck=P(9.35f,tall?-4.34f:-4.57f,tall?-.65f:8.65f);
                Arrangement(tall?"Ipsae - daisies":"Ipsae - seasonal",deck,far=>{
                    PottedFlowers(tall,far);
                    V p=P(tall?-.405f:.351f,.046f,-.588f);
                    Box(p,P(.272f,.126f,.015f),10,.004f);
                    Front(p-Z*.008f,.265f,.117f,14);
                    foreach(float x in new[]{-.087f,.087f}){
                        Box(p+P(x,-.041f,.046f),P(.015f,.01f,.079f),10);
                    }
                });
            }
        }
    }
}
