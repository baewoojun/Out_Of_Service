using System;
using System.IO;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        Material rangeInk;
        void FacingRange(Texture2D print)
        {
            if(!print)throw new InvalidDataException("Missing Homeway stock separations");
            rangeInk=new Material(solid.shader){name="Homeway | short runs",enableInstancing=true};
            rangeInk.SetTexture("_BaseMap",print);
            rangeInk.SetFloat("_Smoothness",.186f);
            rangeInk.SetColor("_BaseColor",new Color(.755f,.745f,.72f,1));
            context.AddObjectToAsset("rangeInk",rangeInk);
            // Measured top surfaces of the V7 decks. Local -Z points out
            // into the aisle. All product toes stop short of the price rail.
            Begin("Short run - noodle bowls",P(-8,0,-14),-90,false,rangeInk);
            void Bowls(float x,float y,int count,int flavour,int tier,float depth){
                float w=.184f*count+.024f;
                Flat(x,y,depth,w,.191f,18+flavour);
                for(int j=0;j<count;j++){
                    int layers=tier==0?1:j==tier-1?1:2;
                    V at=P(x+.184f*(j+.5f-count*.5f),y+.007f,depth+.008f*Sin(j*4+y*9));
                    for(int i=0;i<layers;i++){
                        int id=j==count-1&&count>3?(flavour+1)%3:flavour;
                        V foot=at+i*(Y*.126f+X*.003f);
                        RetailTin(foot,id,15*Sin(9*j+13*y-i*2),.057f,.084f,.126f,true);
                    }
                }
            }
            Bowls(.571f,1.265f,4,0,2,-.635f);
            Bowls(.526f,.915f,3,1,3,-.643f);
            Bowls(-2.578f,.565f,5,2,4,-.609f);
            Bowls(1.642f,1.965f,4,1,1,-.615f);
            Begin("Short run - pantry stacks",P(-8,0,23),-90,false,rangeInk);
            void Pantry(float x,float y,int n,int id,float dz){
                float r=id==3?.043f:.039f,step=r*2+.008f,h=id==3?.045f:.116f;
                Flat(x,y,dz,n*step+.013f,.097f,id==3?18:19);
                for(int j=0;j<n;j++){
                    int count=id==3?(j%5==1?1:2+(j*5%4)%2):1;
                    for(int k=0;k<count;k++)
                        RetailTin(P(x+step*(j+.5f-n*.5f),y+.007f+h*k,dz+.004f*Cos(j+k)),id,
                                  13*Sin(j*4-k*2),r,r,h,false);
                }
            }
            Pantry(1.541f,1.545f,7,4,-.664f);
            Pantry(.364f,1.3f,6,3,-.676f);
            Pantry(-.643f,1.055f,4,5,-.673f);
            Pantry(-1.671f,.81f,6,3,-.689f);
            Pantry(2.438f,1.3f,4,5,-.682f);
            Begin("Short run - refill spouts",P(26,0,7),90,false,rangeInk);
            void Row(float x,float y,int n,int first,float z,bool spout){
                float step=spout?.21f:.231f;
                for(int i=0;i<n;i++){
                    int id=i<n/2+1?first:first==7?8:first==8?6:first+1;
                    float h=spout?(id==6?.342f:id==7?.308f:.295f):(id==9?.323f:.274f);
                    int k=i+RoundToInt(y*11);
                    UprightBag(P(x+(i-(n-1)*.5f)*step,y,z+.023f*Sin(k*2.55f)),id,
                        6.3f*Cos(k*1.28f),k,step-.027f,h,spout?.109f:.117f,spout);
                }
            }
            Row(-.571f,1.205f,4,6,-.573f,true);
            Row(-2.722f,.565f,3,7,-.595f,true);
            Row(1.325f,1.845f,3,8,-.636f,true);
            Begin("Short run - pet provisions",P(26,0,23),90,false,rangeInk);
            Row(1.573f,1.485f,4,9,-.683f,false);
            Row(.831f,.565f,5,9,-.674f,false);
            Row(-1.783f,.565f,3,9,-.675f,false);
            Pantry(1.51f,1.025f,7,11,-.686f);
            Pantry(2.416f,.565f,5,11,-.682f);
            Pantry(.474f,1.485f,6,11,-.697f);
            Flush();
            TailoredLooks();
        }

        void Flat(float x,float y,float z,float w,float d,int color)
        {
            Box(P(x,y+.0035f,z),P(w,.007f,d),21);
            Box(P(x,y+.012f,z-d*.5f),P(w,.024f,.004f),color);
            for(int j=-1;j<=1;j+=2)
                Box(P(x+j*(w*.5f-.002f),y+.028f,z),P(.004f,.056f,d),color);
        }

        void RetailTin(V p,int art,float yaw,float foot,float rim,float h,bool cup)
        {
            var q=Turn(yaw);
            int edge=cup?17:16;
            int segments=cup?18:14;
            Revolve(p,edge,segments,q,(0,foot),(.004f,foot+.002f),(.006f,foot),
                (h-.007f,rim),(h-.006f,rim+.0025f),(h-.002f,rim+.0025f),(h,rim),(h,.0001f));
            for(int side=0;side<2;side++){
                for(int i=0;i<=segments/2;i++){
                    float u=2f*i/segments;
                    float t=(u-.5f+side)*PI;
                    V outwards=q*P(Sin(t),0,-Cos(t));
                    V normal=(outwards-Y*((rim-foot)/h)).normalized;
                    int a=Vertex(p+outwards*(foot+.0012f)+Y*.006f,normal,art,u,0);
                    Vertex(p+outwards*(rim+.0014f)+Y*(h-.007f),normal,art,u,1);
                    if(i!=0)Face(a-2,a-1,a+1,a);
                }
            }
            if(cup){
                // Offset pull corner and die-cut printed foil lid.
                for(int j=0;j<segments;j++){
                    V Point(int i)=>P(Sin(2*PI*i/segments),0,-Cos(2*PI*i/segments));
                    int Edge(V c)=>Vertex(p+q*c*(rim-.002f)+Y*(h+.00045f),Y,art,.5f+c.x*.5f,.5f+c.z*.5f);
                    indices.Add(Edge(V.zero));indices.Add(Edge(Point(j+1)));indices.Add(Edge(Point(j)));
                }
                Box(p+q*P(.004f,h,-rim),P(.021f,.001f,.017f),17,0,yaw);
            }else{
                Revolve(p,17,segments,q,(h+.0002f,rim*.91f),(h+.0005f,.0001f));
                Box(p+q*P(.002f,h+.0011f,-.011f),P(.012f,.0016f,.021f),16,0,yaw);
            }
        }

        void UprightBag(V p,int id,float yaw,int seed,float width,float h,float depth,bool spout)
        {
            Q q=Turn(yaw);
            int trim=spout?17:21;
            V Skin(float s,float t,int sign){
                float toe=1-.116f*Pow(1-t,7);
                float pinch=1-.978f*SmoothStep(0,1,InverseLerp(spout?.64f:.8f,.958f,t));
                float bulge=(spout?.84f:.72f)+(spout?.125f:.26f)*Sin(t*4+.26f);
                float seam=Pow(Max(0,1-s*s),.37f);
                float crease=(.032f*Sin(17*s+seed+7*t)+.047f*Sin(29*s+seed-t*5))*s*s;
                float drift=.041f*t*t*Sin(seed*2.21f);
                float top=spout?.19f*SmoothStep(0,1,InverseLerp(-.45f,-1,s)):0;
                return p+q*P(width*(.5f*s*toe+drift),t*h*(1-top+.012f*Sin(7*s+seed)*t),
                    depth*(sign*(.01f+seam*bulge*pinch)*.5f+crease+.11f*Sin(seed)*t*t));
            }
            foreach(int sign in new[]{-1,1}){
                Fold(sign<0?id:trim,10,9,(s,t)=>Skin(s,t,sign));
                Fold(trim,1,9,(s,t)=>V.Lerp(Skin(sign,t,-1),Skin(sign,t,1),.5f+.5f*s));
            }
            Fold(trim,10,1,(s,t)=>V.Lerp(Skin(s,1,-1),Skin(s,1,1),t));
            for(int i=0;i<3;i++){
                float a=.958f+i*.013f;
                Fold(trim,10,1,(s,t)=>Skin(s,a+.006f*t,-1)-q*Z*.0012f);
            }
            if(!spout)return;
            var rot=q*Q.AngleAxis(35,Z);
            var neck=Skin(-.72f,.963f,0);
            Revolve(neck,17,10,rot,(-.012f,.015f),(.026f,.016f),(.027f,.021f));
            Revolve(neck,19+id%3,12,rot,(.022f,.021f),(.026f,.023f),(.051f,.023f),(.053f,.020f),(.053f,0));
        }

        // Derive secondary panels from the actual front pattern. Column 12 is
        // the placket of each 24 segment ring. Increasing columns run right to left.
        // The source matrices include the tilt, size and handedness of each hanger.
        void TailoredLooks()
        {
            string source=Folder+"FacingCuts.txt";
            context.DependsOnSourceAsset(source);
            V last=V.positiveInfinity;
            int bay=-1,place=0;
            foreach(string line in File.ReadLines(source)){
                if(string.IsNullOrWhiteSpace(line))continue;
                var a=line.Split(' ');
                float Read(int i)=>float.Parse(a[i],CultureInfo.InvariantCulture);
                V Point(int i)=>P(Read(i),Read(i+1),Read(i+2));
                V at=Point(2);
                if(at!=last){
                    last=at;bay++;place=0;
                    Begin("Capsule rail "+bay,at,Read(5),false,rangeInk);
                }
                var local=Point(6);
                var turn=new Q(Read(9),Read(10),Read(11),Read(12));
                int seat=place++;
                bool kids=a[0]=="1";
                int key=7*bay+seat;
                bool longCut=a[1].Contains("body_1_");
                int look=kids&&bay==4?new[]{0,2,1,3,2,4,0,3}[seat]:(seat*5+bay*4+(seat>3?2:0))%6;
                if(a[0]=="2"){
                    // South wall is menswear. Rotate the outer layer, jersey,
                    // team sweatshirt and plain sample between the three bays.
                    int[] selection={6,1,7,5, 2,7,6,3, 7,5,2,6};
                    look=selection[(bay-5)*4+seat];
                }
                if(longCut && look==2)look=8;
                if(look==5)continue; // A plain shirt between sets
                string path="Assets/OutOfService/Generated/"+a[1]+".asset";
                context.DependsOnArtifact(path);
                var body=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(!body||body.vertexCount<325)throw new InvalidDataException("Rail pattern missing "+path);
                V[] v=body.vertices;
                float scale=Read(13);
                V World(V p)=>local+turn*(scale*p);
                V Fit(float col,float row,float loft=.007f){
                    float x=12-col;
                    int u=FloorToInt(x),y=FloorToInt(row),ix=u+25*y;
                    float s=x-u,t=row-y;
                    V p=s+t<1? v[ix]*(1-s-t)+v[ix+1]*s+v[ix+25]*t:
                        v[ix+26]*(s+t-1)+v[ix+25]*(1-s)+v[ix+1]*(1-t);
                    return p-Z*loft;
                }
                void Panel(float x,float y,float w,float h,int cloth,float loft=.007f,int n=8,int m=6)
                    =>Fold(cloth,n,m,(s,t)=>World(Fit(x+w*.5f*s,y+t*h,loft)));
                int cloth=24+new[]{0,1,4,2,6,5,7}[(key+seat/2)%7];
                int piping=key%3==0?26:27;
                if(look==8){
                    // Long coats use a floating lapel in the original pattern.
                    // Keep its collar clear. Sew the belt, placket and welt
                    // pockets to the waist below the lapel tip.
                    Panel(0,.18f,.38f,6.25f,29,.011f,3,18);
                    Panel(0,4.55f,10.45f,.34f,25,.017f,32,4);
                    Panel(.26f,4.49f,.96f,.46f,18,.022f,6,3);
                    foreach(int side in new[]{-1,1}){
                        Fold(29,9,3,(s,t)=>World(Fit(side*(2.37f+s*.91f),2.91f+.29f*s+.14f*t,.013f)));
                        for(int k=0;k<4;k++){
                            V snap=World(Fit(side*.66f,2.54f+k*1.17f,.018f));
                            Pipe(snap,snap-turn*Z*.0045f,.012f*scale,16,8);
                        }
                    }
                }else if(look==6){
                    // Two quilted front panels. The channels stand off the
                    // underlying jersey at the chest and taper at each armhole.
                    int facing=bay==5?28:bay==6?29:24;
                    V Puff(int side,float u,float t){
                        float neck=SmoothStep(0,1,InverseLerp(.77f,1f,t));
                        float width=.291f-.088f*neck-.028f*Sin(t*PI)-.027f*Pow(1-t,6);
                        float x=Lerp(.006f+.079f*neck,width,u);
                        float chamber=Pow(Abs(Sin(6*PI*t)),.51f);
                        float roll=Sin(PI*u);
                        return World(P(side*x-.003f,Lerp(-.717f,-.047f,t)-.018f*u,
                            -.075f-(.021f+.037f*chamber)*Pow(Max(0,roll),.65f)+.027f*u*u*u));
                    }
                    foreach(int side in new[]{-1,1}){
                        V Skin(float s,float t)=>Puff(side,s*.5f+.5f,t);
                        Fold(facing,12,36,Skin);
                        // Return to the matching side seam, closing the visible edge.
                        Fold(facing,3,30,(s,t)=>V.Lerp(Skin(1,t),World(Fit(side*5f,.4f+10.6f*t,.002f)),(s+1)*.5f));
                        Fold(facing,12,1,(s,t)=>V.Lerp(Skin(s,0),World(Fit(side*(s+1)*2.5f,.34f)),t));
                        Fold(facing,12,1,(s,t)=>V.Lerp(Skin(s,1),World(Fit(side*(1.15f+1.5f*(s+1)),11.3f)),t));
                        Fold(16,2,24,(s,t)=>Skin(-.97f+s*.04f,t)-turn*Z*.004f);
                        Fold(16,7,6,(s,t)=>Skin(.44f+s*.044f,.16f+.216f*t+.022f*s)-turn*Z*.004f);
                        Fold(27,2,10,(s,t)=>Skin(.423f+s*.014f,.165f+.213f*t+.022f*s)-turn*Z*.006f);
                        for(int j=1;j<6;j++){
                            float row=j/6f;
                            Fold(29,12,1,(s,t)=>Skin(s,row+t*.003f)-turn*Z*.002f);
                        }
                    }
                    Fold(16,2,20,(s,t)=>World(P(.01f*s-.003f,-.72f+.51f*t,-.077f)));
                    var pull=World(P(-.003f,-.206f,-.085f));
                    Pipe(pull,pull+turn*P(.013f,-.044f,-.007f),.0065f,18,6);
                    Fold(13,8,6,(s,t)=>Puff(1,.5f+.16f*s,.555f+.074f*t)-turn*Z*.004f);
                }else if(look==7){
                    // Cable-knit V neck. Carry the trim over the shoulders and
                    // taper it into a double layer of ribbing at the bottom.
                    int knit=bay==6?24:bay==5?30:31;
                    V Knit(float s,float t){
                        float neck=Pow(Max(0,1-Abs(s)*2.72f),1.32f);
                        float row=Lerp(.69f,11.27f-4.82f*neck,t);
                        float x=s*Lerp(5.04f,3.82f,Pow(t,3));
                        return World(Fit(x,row,.017f+.003f*Cos(x*14)));
                    }
                    Fold(knit,40,15,Knit);
                    Fold(27,40,3,(s,t)=>Knit(s,.937f+.063f*t)-turn*Z*.003f);
                    Fold(knit,40,2,(s,t)=>Knit(s,.964f+.016f*t)-turn*Z*.004f);
                    Fold(27,36,3,(s,t)=>Knit(s,.035f+.032f*t)-turn*Z*.007f);
                    Fold(27,36,1,(s,t)=>Knit(s,.083f+.012f*t)-turn*Z*.007f);
                    Fold(15,6,6,(s,t)=>Knit(.445f+s*.119f,.578f+.144f*t)-turn*Z*.004f);
                }else if(look==0 || look==4){
                    // Pinafore with gores, or a shorter pleated skirt. The rear
                    // panel wraps fully around the lower hem of the original cut.
                    float hem=longCut?1.071f:(look==4?.782f:.905f);
                    V Pleat(float u,float t){
                        float a=PI*u;
                        float flare=(1-t)*(1-t);
                        float pleat=Sin(14*a+.31f*t+key);
                        float width=Lerp(.276f,longCut?.351f:.326f,flare)+.009f*pleat;
                        float z=Cos(a)*(.083f+flare*.031f+.013f*pleat);
                        return World(P(Sin(a)*width-.008f,Lerp(-hem,-.355f,t)+flare*.012f*Cos(7*a+key),-z));
                    }
                    Fold(cloth,64,6,Pleat);
                    Fold(piping,64,1,(s,t)=>Pleat(s,.042f+t*.016f)+turn*P(Sin(PI*s),0,-Cos(PI*s))*.0014f);
                    Fold(29,64,3,(s,t)=>Pleat(s,.923f+t*.077f)+turn*P(Sin(PI*s),0,-Cos(PI*s))*.004f);
                    if(look==4)continue;
                    // The bib tucks into the waistband and two straps run over the shoulders.
                    Fold(cloth,14,8,(s,t)=>World(V.Lerp(P(.157f*s,-.382f,-.067f),Fit(2.5f*s,8.1f,.026f),t)));
                    foreach(int side in new[]{-1,1}){
                        Fold(cloth,5,9,(s,t)=>World(Fit(side*(1.84f+.16f*t)+.284f*s,7.64f+t*3.51f,.033f)));
                        V snap=World(Fit(1.86f*side,7.96f,.041f));
                        Pipe(snap,snap-turn*Z*.004f,.011f*scale,18,8);
                    }
                }else if(look==1){
                    // Open waistcoat, piping, two angled pockets and metal snaps.
                    foreach(int side in new[]{-1,1}){
                        V Cut(float s,float t){
                            float h=1.42f+9.94f*t;
                            float inner=.22f+1.51f*Pow(t,4);
                            float c=Lerp(inner,4.76f-1.32f*t*t*t,(s+1)*.5f);
                            return World(Fit(side*c,h,.022f+.004f*Sin(t*9+c)));
                        }
                        Fold(cloth,13,16,Cut);
                        Fold(piping,2,16,(s,t)=>Cut(-.97f+s*.03f,t)-turn*Z*.0016f);
                        Fold(29,8,4,(s,t)=>World(Fit(side*(2.12f+.78f*s),2.48f+t*.82f+.18f*s,.031f)));
                    }
                    for(int i=0;i<4;i++){
                        var b=World(Fit(-.54f,2.85f+i*1.15f,.033f));
                        Pipe(b,b-turn*Z*.004f,.0095f*scale,18,8);
                    }
                }else if(look==2){
                    // Rugby stripes follow the folds rather than a flat billboard.
                    Panel(0,5.1f,9,2.31f,cloth,.011f,24,9);
                    Panel(0,7.48f,9,.25f,piping,.012f,24,2);
                    Panel(0,4.66f,9,.18f,piping,.012f,24,2);
                    Panel(1.82f,5.58f,1.32f,1.34f,15,.018f);
                }else{
                    if(kids){
                        Panel(0,4.6f,3.4f,3.82f,(key/2)%2==0?14:12,.013f,16,14);
                        Panel(0,3.14f,9,.18f,piping,.008f,24,2);
                        Panel(0,3.48f,9,.21f,piping,.008f,24,2);
                    }
                    else Panel(1.56f,6.26f,1.65f,1.91f,13,.01f);
                    Panel(0,.42f,9,.38f,cloth,.008f,24,2);
                }
            }
            Flush();
        }
    }
}
