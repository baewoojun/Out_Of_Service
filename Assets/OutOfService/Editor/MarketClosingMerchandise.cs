using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        // All positions are measured relative to a display surface. No new physics or
        // interaction proxies. A whole row, including its trim, shares one material.
        void Shelf(string id,V countertop,float yaw=0,bool small=true)
            =>Begin("Display / "+id,countertop,yaw,small,stock);
        static float Rounded(float t,float corner)=>Sign(t)*Pow(Abs(t),corner);
        // Closed ring sections. The angle runs clockwise from the customer-facing seam.
        void Skin(int tile,int rows,int segments,Func<float,float,V> sample,bool planar=false)
        {
            const float e=.002f;
            for(int i=0;i<=rows;i++){
                float f=(float)i/rows;
                for(int j=0;j<=segments;j++){
                    float u=(float)j/segments,a=u*2*PI;
                    V p=sample(f,a);
                    V dt=sample(Min(1,f+e),a)-sample(Max(0,f-e),a);
                    V da=sample(f,a+e)-sample(f,a-e);
                    V n=(V.Cross(dt,da)*10000000f).normalized;
                    if(n.sqrMagnitude<.5f)n=f>.5f?Y:-Y;
                    int k=Vertex(p,n,tile,planar?.5f+.49f*Sin(a)*Sin(f*PI):u,
                        planar?.5f-.49f*Cos(a)*Sin(f*PI):f);
                    if(i*j!=0)Face(k-segments-2,k-1,k,k-segments-1);
                }
            }
        }
        // Arc length varies across a folded upper face. Keep print on a separate plane.
        void Soft(V p,float yaw,V size,int fabric,float seed,float corner=.44f)
        {
            var q=Turn(yaw);
            Skin(fabric,10,24,(t,a)=>{
                float r=Pow(Max(.0001f,Sin(PI*t)),.36f);
                float x=r*Rounded(Sin(a),corner),z=-r*Rounded(Cos(a),corner);
                float y=(1-Rounded(Cos(t*PI),.62f))*.5f;
                float fold=.026f*Sin(12*x+seed+z*2)+.019f*Sin(z*9-seed);
                return p+q*P(x*size.x*.5f*(1+fold),y*size.y*(1+fold*2),z*size.z*.5f*(1+fold));
            });
        }
        void Ticket(V p,float yaw,int tile,float w,float h,int frame=1)
        {
            var q=Turn(yaw);
            Box(p+Y*h*.5f,P(w,h,.012f),frame,.004f,yaw);
            Front(p+Y*h*.5f-q*Z*.0062f,w-.009f,h-.009f,tile,yaw);
            Box(p+q*Z*.013f+Y*.003f,P(w*.72f,.006f,.055f),frame,0,yaw);
        }
        void DayBag(V p,float yaw,int leather,float w,float tall,int seed)
        {
            var q=Turn(yaw);
            V Pt(float x,float y,float z)=>p+q*P(w*x,tall*y,w*z);
            float Shape(float t)=>.915f+.085f*Sin(PI*t)+.033f*Sin(seed+4*t);
            V Panel(float t,float a){
                float x=Rounded(Sin(a),.52f),z=-Rounded(Cos(a),.48f);
                float fold=Sin(11*x+seed+3*z+3*t)*.012f;
                float side=.215f*(1-t*t*.39f)+.025f*Sin(PI*t);
                float lip=.106f*t*t*(x*x-1)+t*.023f*Sin(8*x+seed);
                return Pt(x*.5f*Shape(t),t+lip,z*(side+fold)+.015f*t);
            }
            Skin(leather,9,32,Panel);
            for(int i=0;i<24;i++){
                float a=i*PI/12,b=(i+1)*PI/12;
                Pipe(Panel(1,a),Panel(1,b),.003f,12,5);
            }
            Soft(Pt(0,0,0),yaw,P(w*.91f,tall*.074f,w*.41f),12,seed);
            Soft(Pt(0,.797f,.015f),yaw,P(w*.85f,tall*.074f,w*.267f),1,seed);
            foreach(int side in new[]{-1,1}){
                V Handle(float t)=>Pt(-.26f*Cos(t),.884f+.53f*Sin(t),side*(.14f+.041f*Sin(t))+.017f);
                for(int i=0;i<12;i++)Pipe(Handle(PI*i/12),Handle(PI*(i+1)/12),.0082f,12,6);
                foreach(int s in new[]{-1,1}){
                    Box(Pt(.26f*s,.789f,.178f*side+.014f),P(.024f,tall*.21f,.017f),12,.005f,yaw);
                    Pipe(Pt(.26f*s,.833f,.2f*side+.012f),Pt(.26f*s,.833f,.2f*side+.02f),.0042f,7);
                }
            }
            Box(Pt(0,.616f,-.198f),P(w*.17f,.021f,.012f),7,.004f,yaw);
            if(seed%2==0){
                Run(12,.002f,Pt(.258f,.97f,-.14f),Pt(.34f,.82f,-.213f),Pt(.33f,.7f,-.241f));
                Box(Pt(.33f,.59f,-.243f),P(.049f,.072f,.004f),6,0,yaw);
                Front(Pt(.33f,.59f,-.243f)-q*Z*.0022f,.046f,.067f,22,yaw);
            }
        }

        void Hat(V p,float angle,int cloth,float seed){
            var q=Turn(angle);
            Skin(cloth,10,24,(t,a)=>{
                float crown=.104f+.042f*Sin(a*6+seed)*.063f;
                float r=Pow(Max(.0002f,Cos(t*PI*.5f)),.71f)*(1+.01f*Cos(6*a));
                return p+q*P(.097f*r*Sin(a),.007f+crown*Sin(t*PI*.5f),-.116f*r*Cos(a));
            });
            var brim=new V[15];
            for(int i=0;i<=5;i++)for(int j=0;j<=14;j++){
                float t=i*.2f,s=(j-7)/7f;
                V v=P(s*(.084f-.014f*t*t),.009f+.017f*(1-s*s)-.006f*t,-.057f-.132f*t+.033f*s*s*t);
                int k=Vertex(p+q*v,q*P(.41f*s,1,-.04f).normalized,cloth,j/14f,t);
                if(i*j>0)Face(k-16,k-15,k,k-1);
                if(i==5)brim[j]=p+q*v;
            }
            Run(cloth,.0028f,brim);
            Pipe(p+Y*.107f,p+Y*.114f,.006f,cloth);
        }

        void SaltRoll(V p,float angle,float length,int seed){
            var q=Turn(angle);
            // Hand rolled dough with overlapping turns, crisp taper and discrete salt grains.
            V Crust(float t,float a,int layer){
                float s=t*2-1;
                float round=Pow(Max(.0001f,Sin(PI*t)),.63f);
                float rise=.031f*round;
                float seam=Repeat(5.4f*t+.09f*Sin(a)+.013f*seed,1);
                float r=rise*(.91f+.15f*seam+.034f*Sin(5*a+seed));
                return p+q*P(s*length*.5f,.009f+rise*.67f+r*.868f*Cos(a)+layer*.0005f,
                    -.033f*s*s+1.29f*r*Sin(a));
            }
            Skin(14,36,14,(t,a)=>Crust(t,a,0));
            for(int i=0;i<9;i++){
                float s=.3f+.32f*Repeat((i+seed)*.618f,1);
                Box(Crust(s,.58f*Sin(45*i+seed),1),P(.0023f,.0018f,.0038f),2,0,i*17);
            }
        }
        void RoundBread(V p,int seed,float r){
            Skin(13,12,18,(t,a)=>{
                float sw=Pow(Max(.0001f,Sin(PI*t)),.71f);
                float height=.066f*(1-Cos(t*PI))*.5f;
                float line=sw*Sin(a)*3;
                float score=Max(0,1-Abs(line-Round(line))/.094f)*Max(0,t-.46f)*.01f;
                return p+P(sw*Sin(a)*r,height-score+.0012f*Sin(a*6+seed)*sw,-sw*Cos(a)*r*.87f);
            },true);
        }
        void PharmacyBottle(V p,int tile,float angle){
            Revolve(p,12,14,Q.identity,(0,.024f),(.007f,.028f),(.093f,.028f),(.102f,.026f),(.115f,.015f),(.123f,.014f));
            Revolve(p,7,14,Q.identity,(.119f,.016f),(.123f,.017f),(.141f,.017f),(.143f,.014f),(.143f,0));
            var q=Turn(angle);
            for(int i=0;i<=1;i++)for(int j=0;j<=14;j++){
                float a=(j-7)*.223f;
                V n=q*P(Sin(a),0,-Cos(a));
                int k=Vertex(p+n*.0285f+Y*(.017f+i*.071f),n,tile,j/14f,i);
                if(i*j>0)Face(k-16,k-1,k,k-15);
            }
        }
        void CounterBox(V p,float yaw,float width,float height,float depth,int wrap,int tile){
            var q=Turn(yaw);
            Box(p+Y*height*.5f,P(width,height,depth),wrap,.0024f,yaw);
            V label=p+Y*height*.5f-q*Z*(depth*.5f+.0003f);
            if(tile==30 || tile>=100)GoodsCard(label,width-.003f,height-.003f,tile==30?0:tile-100,yaw);
            else Front(label,width-.003f,height-.003f,tile,yaw);
            Box(p+Y*(height+.0004f)+q*Z*depth*.15f,P(width*.96f,.001f,depth*.65f),wrap,0,yaw);
        }
        void WireBowl(V p,float radius,int metal){
            Revolve(p,metal,26,Q.identity,(.003f,.001f),(.003f,radius*.77f),(.029f,radius*.95f),
                (.048f,radius),(.053f,radius),(.053f,radius-.006f),(.037f,radius-.012f),(.009f,radius*.76f),(.009f,0));
        }
        void Cut(V p,float yaw,float w,float d,int kind,int seed){
            // Separate food and thermoformed tray. The overwrap has narrow rolled-in seams.
            var q=Turn(yaw);
            V At(float x,float y,float z)=>p+q*P(x,y,z);
            int tray=kind==25?2:1;
            Box(At(0,.008f,0),P(w,.016f,d),tray,.006f,yaw);
            foreach(int s in new[]{-1,1}){
                Box(At(0,.025f,s*(d-.009f)*.5f),P(w,.035f,.009f),tray,.003f,yaw);
                Box(At(s*(w-.01f)*.5f,.025f,0),P(.009f,.035f,d-.012f),tray,.003f,yaw);
            }
            int count=kind==25?5:kind==24?3:2;
            for(int i=0;i<count;i++){
                float off=(i-(count-1)*.5f)*(w-.04f)/count;
                float h=.035f+.009f*Sin(seed+5*i);
                Skin(kind,10,20,(t,a)=>{
                    float f=Pow(Max(.001f,Sin(PI*t)),.35f);
                    float u=Rounded(Sin(a),.61f)*f,v=Rounded(Cos(a),.52f)*f;
                    return At(off+u*(w-.032f)*.52f/count*(.96f+.098f*Sin(v*5+seed))+.004f*v,
                        .014f+h*(1-Rounded(Cos(PI*t),.57f))*.5f+.003f*Cos(4*v+seed)*f,
                        -v*(d-.031f)*.485f+.003f*Sin(u*6+seed));
                },true);
            }
            if(kind!=26){
                // The printed strip folds over the tray rim and bears on the meat surface.
                var c=At(w*.22f,.054f,-.037f);
                Box(c,P(.072f,.002f,.079f),6,0,yaw);
                Top(c+Y*.0012f,.071f,.078f,19,yaw);
                Surface(At(.22f*w,.047f,-(d*.25f+.038f)),q*X*.072f,q*Z*(d*.5f-.076f)+Y*.012f,6);
            }
        }
        void Scallop(V p,float yaw,float size,int seed){
            var q=Turn(yaw);
            Skin(27,10,28,(t,a)=>{
                float f=Pow(Max(.0001f,Sin(PI*t)),.65f);
                float x=Sin(a)*f,z=-Cos(a)*f;
                float flutes=Cos(37*Atan2(x,1.43f-z)+.09f*seed);
                return p+q*P(size*x*(.81f-.28f*z),size*(.195f-.193f*Cos(PI*t)+.043f*f*flutes),size*z*(1+.032f*flutes));
            },true);
        }

        void Bakery(){
            Shelf("B1 bakery upper tier",P(-5.96f,-3.9f,-17.81f));
            foreach(int s in new[]{-1,1}){
                foreach(int t in new[]{-1,1})Pipe(P(.633f*s,0,.225f*t),P(.633f*s,.295f,.225f*t),.009f,0);
                Box(P(.632f*s,.232f,0),P(.021f,.021f,.484f),0,.004f);
                Box(P(0,.236f,.232f*s),P(1.28f,.016f,.018f),0);
            }
            Box(P(0,.246f,0),P(1.28f,.014f,.477f),3,.005f);
            foreach(int sign in new[]{-1,1}){
                Box(P(.32f*sign,.259f,0),P(.592f,.012f,.439f),1,.005f);
                Top(P(.32f*sign,.2653f,0),.568f,.4f,6);
            }
            for(int i=0;i<6;i++){
                if(i==2)continue;
                SaltRoll(P(-.501f+(i%3)*.18f,.266f,-.079f+.165f*(i/3)+.013f*Sin(7*i)),11*Sin(i*4),.16f+.009f*Sin(i),i);
            }
            for(int i=0;i<5;i++)
                RoundBread(P(.134f+.171f*(i%3),.266f,-.094f+.182f*(i/3)+.017f*Sin(3*i)),i,.075f+.007f*Sin(i*7));
            Ticket(P(-.306f,.246f,-.258f),0,20,.178f,.078f);
            Ticket(P(.354f,.246f,-.258f),0,21,.176f,.078f);
            Shelf("B1 bakery serving tray",P(-6.74f,-4f,-16.18f),83);
            for(int j=0;j<3;j++){
                Box(P(0,.007f+j*.018f,0),P(.398f,.014f,.292f),3,.006f);
                foreach(int sign in new[]{-1,1})
                    Box(P(0,.017f+j*.018f,sign*.142f),P(.395f,.017f,.008f),3,.003f);
            }
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                Run(0,.005f,P(-.135f,.06f,.05f),P(-.147f,.065f,.043f),
                    P(-.125f,.071f,.031f),P(.1f,.057f,-.012f+.025f*s));
                Box(P(.114f,.058f,-.017f+.027f*s),P(.056f,.012f,.022f),0,.005f,7-9*s);
            }
        }
        void Repairs(){
            Shelf("B1 alterations / uncollected order",P(11.6f,-4.14f,27.3f),90);
            Box(P(.785f,.023f,.116f),P(.44f,.046f,.233f),3,.012f);
            for(int i=0;i<6;i++){
                V v=P(.631f+.065f*i,.046f,.117f+.013f*Sin(i));
                Revolve(v,6,10,Q.identity,(0,.029f),(.009f,.029f),(.009f,.013f),(.128f,.013f),(.128f,0));
                Revolve(v,new[]{4,8,11,5,1,10}[i],12,Q.identity,(.009f,.027f),(.089f,.02f),(.091f,.013f));
            }
        }

        void FishAndMeat(){
            Shelf("1F salmon / second delivery",P(-24.09f,.713f,28.31f));
            for(int i=0;i<4;i++){
                Cut(P(-.581f+i*.37f,.001f*Cos(i),-.668f+.018f*Sin(i*7)),5*Sin(11*i),.302f,.164f,26,i);
            }
            Cut(P(-.67f,0,.039f),-7,.276f,.211f,26,5);
            foreach(int side in new[]{-1,1}){
                Shelf("1F shellfish lot "+side,P(-24.09f+side*1.69f,.719f,27.672f));
                for(int j=0;j<(side>0?2:1);j++){
                    V p=P(j*.496f-.16f*side,0,.038f+.054f*j);
                    WireBowl(p,.198f,0);
                    for(int i=0;i<17;i++){
                        float a=i*2.4f;
                        float r=i<11?.126f:i<16?.068f:0;
                        Scallop(p+P(r*Sin(a),i<11?.015f:i<16?.034f:.051f,r*Cos(a)),
                            a*Rad2Deg+23*Sin(i+side),.058f+.004f*Cos(7*i),i);
                    }
                }
                Ticket(P(side*.306f,0,.273f),-side*8,29,.224f,.128f);
            }
            Shelf("1F service counter / tray stacks",P(-39.24f,.86f,27.33f));
            for(int i=0;i<4;i++){
                var p=P(-.57f+i*.38f,0,.24f);
                Cut(p,5*Cos(i),.261f,.192f,24,i);
                if(i==1 || i==2)Cut(p+P(.006f,.048f,0),4*Sin(i),.257f,.187f,24,i+7);
                if(i!=0)Cut(P(-.57f+i*.38f,0,0),4*Sin(i),.264f,.181f,24,4+i);
                if(i!=1)Cut(P(-2.442f+i*.38f,.154f,.651f),4*Sin(i*3),.238f,.175f,25,7+i);
            }
            Ticket(P(-.908f,-.063f,.032f),8,28,.225f,.143f);
            Shelf("1F bagging / interrupted",P(-18.66f,.905f,24.865f));
            Box(P(0,.005f,0),P(.29f,.01f,.29f),6,.004f,-4);
            Cut(P(.011f,.01f,.012f),-7,.231f,.175f,25,3);
            Top(P(-.196f,.0007f,.017f),.062f,.143f,19,7);
        }
        void SoftGoods(){
            // Oak ledges in the two east display walls. Keep the existing trolley
            // handles, door reveals and the central neck-pillow hooks clear.
            Shelf("2F leather window",P(48.83f,6.073f,31.1f),90);
            DayBag(P(.01f,0,-.019f),8,10,.421f,.353f,2);
            DayBag(P(.52f,0,.086f),-15,8,.32f,.265f,5);
            Hat(P(-.49f,0,-.076f),-23,11,3);
            Ticket(P(.179f,0,-.258f),-5,23,.142f,.101f);
            Shelf("2F carry-on / oak ledge",P(48.83f,6.228f,21f),90);
            DayBag(P(-.745f,0,.034f),11,9,.355f,.308f,4);
            Hat(P(1.117f,0,-.006f),12,9,2);
            Ticket(P(1.069f,0,-.233f),5,23,.14f,.107f);
            Shelf("2F brass carrier",P(48.83f,6.228f,21f),90,false);
            foreach(float x in new[]{-3.54f,-1.674f,.192f,2.047f,3.54f}){
                Box(P(x,.308f,.279f),P(.035f,2.927f,.036f),7,.006f);
                foreach(float y in new[]{-1.06f,0,.95f}){
                    Run(7,.009f,P(x,y-.196f,.268f),P(x,y-.069f,-.192f),P(x,y-.067f,-.247f));
                }
            }
            Box(P(0,-.031f,-.344f),P(7.274f,.019f,.011f),7);
            Shelf("2F ladies / front table",P(-37.58f,5.923f,-29.88f),-90);
            DayBag(P(.317f,0,.162f),-17,10,.318f,.274f,6);
            Hat(P(.372f,0,-.143f),21,11,8);
            Ticket(P(.091f,0,-.363f),-6,22,.146f,.117f);
            Shelf("2F childrens / linen",P(-27.58f,5.653f,14.12f),-90);
            for(int i=0;i<3;i++)Soft(P(.288f,.053f*i,.083f),4*Sin(i),P(.315f,.065f,.3f),new[]{8,11,9}[i],3*i);
            Hat(P(.289f,.163f,.064f),22,4,4);
            Shelf("2F footwear / reserve cartons",P(-10,5.2f,15));
            foreach(int sign in new[]{-1,1}){
                float x=sign*1.278f;
                for(int i=0;i<(sign==1?3:2);i++){
                    var p=P(x,.133f*i,.027f);
                    float a=i*sign*3-2;
                    CounterBox(p,a,.237f,.106f,.343f,i==1?8:3,30);
                    Box(p+Y*.119f,P(.245f,.028f,.355f),i==1?1:12,.005f,a);
                }
            }
            Shelf("2F staff / inventory break",P(15.15f,5.788f,36.5f));
            DayBag(P(-.568f,0,.127f),23,12,.291f,.214f,5);
            Hat(P(-.293f,0,-.11f),37,8,3);
            PharmacyBottle(P(.25f,0,.12f),17,-21);
            Top(P(.461f,.0005f,.046f),.112f,.16f,31,21);
        }

        // Every strip clips onto a real price channel. Keep the area around the
        // loose story packs and the stock directly above each interaction empty.
        void ClipPacks(){
            float[] rowX={-8,1,10,19,26};
            float[] bayZ={-14,-6,7,15,23};
            int[] sku={0,0,0,5,5, 1,1,1,1,1, 2,2,2,2,4, 3,3,3,4,5, -1,-1,6,7,8};
            for(int k=0;k<sku.Length;k++){
                if(sku[k]<0)continue;
                int row=k/5,bay=k%5;
                int side=(k%3==1 || k%7==2)?-1:1;
                float face=(k==10 || k==23 || k==24)?.89f:.78f;
                float spacing=k<2?.35f:k==2?.30f:k==7?.43f:k==8||k==22?.64f:
                    k==9?.51f:k==10||k==23||k==24?.67f:.51f;
                float shelfHeight=.578f+spacing*RoundToInt((1.27f+.165f*Sin(k*2.19f))/spacing);
                float along=k==0?1.944f:2.475f*Sin(1.322f*k+.96f);
                float oldOffset=2.94f*Sin(bayZ[bay]*.92f+3*row+side);
                if(Abs(along-oldOffset)<.23f)along-=Sign(along)*.393f;
                Shelf("1F clip strip "+k,P(rowX[row]+side*face,shelfHeight,bayZ[bay]+along),-90*side);
                int count=2+(k*7+4)%4;
                float w=sku[k] switch {0=>.147f,1=>.102f,6=>.152f,8=>.114f,_=>.098f};
                float h=sku[k] switch {0=>.152f,3=>.119f,6=>.182f,_=>.14f};
                Box(P(0,.026f,-.024f),P(.064f,.013f,.081f),0,.003f);
                Box(P(0,-h*count*.49f,-.062f),P(.024f,h*count+.051f,.006f),2);
                for(int i=0;i<count;i++){
                    if(i==2 && k%4==0)continue;
                    V p=P(.004f*Sin(i+k),-i*h,-.066f);
                    Pipe(p,p-Z*.024f,.003f,0,6);
                    // The crimped seams stay flat while the filled centre bows out.
                    int flavor=sku[k];
                    V At(float u,float v,bool back){
                        float bulge=Pow(Max(0,Sin(u*PI)*Sin(v*PI)),.67f)*.026f;
                        return p+P((u-.5f)*w-.008f*v*Cos(i*4+k),-v*h+.009f+.002f*u,
                            -.009f-v*.015f-(back?0:bulge+.003f)+.0016f*Sin(u*14+3*v+k));
                    }
                    for(int j=0;j<=8;j++)for(int l=0;l<=8;l++){
                        float u=l*.125f,v=j*.125f;
                        V du=At(u+.004f,v,false)-At(u-.004f,v,false);
                        V dv=At(u,v+.004f,false)-At(u,v-.004f,false);
                        V n=(100000f*V.Cross(du,dv)).normalized;
                        int m=Vertex(At(u,v,false),n,15,(flavor%3+.043f+.914f*u)/3,
                            (2-flavor/3+.049f+.902f*(1-v))/3);
                        if(l*j>0)Face(m-10,m-9,m,m-1);
                    }
                    // A dark printed back is visible from the opposite end of the aisle.
                    Face(Vertex(At(0,0,true),Z,6,0,1),Vertex(At(0,1,true),Z,6,0,0),
                         Vertex(At(1,1,true),Z,6,1,0),Vertex(At(1,0,true),Z,6,1,1));
                    for(int s=0;s<2;s++)Box(At(.5f,s,false),P(w,.006f,.005f),s==0?0:6);
                }
            }
        }

        void Optician(){
            Shelf("B1 optician / try-on mirror",P(-15.424f,-4.082f,-29.57f),180);
            Revolve(V.zero,7,24,Q.identity,(0,.085f),(.007f,.092f),(.013f,.085f),(.014f,.008f));
            Pipe(Y*.014f,Y*.214f,.007f,7,10);
            var q=Q.AngleAxis(-14,X);
            V c=Y*.31f;
            Revolve(c,0,32,q*Q.FromToRotation(Y,-Z),(-.007f,0),(-.007f,.113f),(.003f,.113f),(.003f,.001f));
            for(int i=0;i<28;i++){
                V Rim(int j)=>c+q*P(.115f*Sin(j*PI/14),.115f*Cos(j*PI/14),.002f);
                Pipe(Rim(i),Rim(i+1),.004f,7,6);
            }
            Soft(P(.053f,0,-.212f),12,P(.187f,.055f,.074f),12,12,.78f);
            Top(P(.051f,.054f,-.21f),.067f,.019f,22,12);
        }
        void WrapDesk(){
            Shelf("1F bag dispenser",P(-19.56f,1.058f,24.967f));
            Box(Y*.006f,P(.566f,.014f,.397f),3,.005f);
            Box(Y*.016f,P(.388f,.007f,.032f),1,.003f);
            for(int j=0;j<=8;j++)for(int i=0;i<=10;i++){
                float u=i*.1f,t=j*.125f;
                V p=P((u-.5f)*.35f,.016f+.091f*Sin(1.74f*t)+.009f*t*Sin(15*u),
                    -.112f*t*t+.003f*Sin(15*u)*t);
                int m=Vertex(p,P(.08f*Cos(15*u),t,-1+t).normalized,6,u,t);
                if(i*j>0){Face(m-12,m-1,m,m-11);Face(m-11,m,m-1,m-12);}
            }
            Box(P(0,-.061f,-.195f),P(.31f,.062f,.005f),3);
            for(int i=0;i<3;i++)Box(P(0,-.109f-.014f*i,-.196f),P(.43f,.005f,.005f),12);
        }

        void Merchandising(){
            Optician(); ClipPacks(); WrapDesk(); HardwareWall();
            Bakery();
            Repairs();
            FishAndMeat();
            SoftGoods();
        }
    }
}
