using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        Material counterPrint;

        void ShopCounters(Texture2D labels)
        {
            if(!labels)throw new InvalidOperationException("Missing counter inserts");
            counterPrint=new Material(displayPrint){name="Homeway | shelf talkers"};
            counterPrint.SetTexture("_BaseMap",labels);
            counterPrint.SetColor("_BaseColor",new Color(.795f,.78f,.75f,1));
            counterPrint.SetFloat("_Smoothness",.12f);
            context.AddObjectToAsset("counterPrint",counterPrint);
            AisleFurniture();
            OpticalCounter();
            BreadCounter();
            SampleRacks();
            ServiceFittings();
            ElectricalSpools();
            KidsWall();
            Flush();
        }

        // Shelf lip positions are measured at the centre of each V7 category fixture.
        // The print and all its clips share the same origin. No loose labels in the aisle.
        void AisleFurniture()
        {
            float[] step={.35f,.35f,.30f,.51f,.245f,.51f,.51f,.32f,.49f,.36f,
                .47f,.51f,.51f,.51f,.51f,.37f,.51f,.37f,.37f,.51f,.64f,.43f,.46f};
            float[] zs={-14,-6,7,15,23};
            for(int id=0;id<step.Length;id++){
                bool deep=id==10||id>=21;
                bool wetGoods=id>=10&&id<=14||id==19||id==20;
                float edge=deep?.89f:.78f;
                float pitch=step[id], height=id==4?.532f:.578f;
                float heightAt=height+pitch*Round((1.40f-height)/pitch);
                float width=id==4?.329f:deep?.476f:id%2==0?.414f:.368f;
                string key="Rail "+(id+1).ToString("D2");
                V p=P(id<20?-8+9*(id/5):26,0,zs[id<20?id%5:id-18]);
                var strip=root.Find("Display / 1F clip strip "+(id<20?id:id+2));
                float Offset(int s){
                    float t=s*(1.51f-.4f*(id%3))+.12f*Cos(id*1.74f);
                    float pack=2.94f*Sin(p.z*.92f+3*(id/5)+s);
                    for(int i=0;i<5;i++){
                        bool overlap=strip && s*(strip.localPosition.x-p.x)>0 && Abs(p.z+t-strip.localPosition.z)<.39f;
                        if(!overlap && Abs(t-pack)>.42f)break;
                        t+=s*.34f;
                    }
                    return t;
                }
                V Centre(int s)=>P((edge+.063f)*s,heightAt-width*.18f,Offset(s));
                Begin(key+" / clips and lower protection",p,0,true);
                for(int s=-1;s<=1;s+=2){
                    var c=Centre(s);
                    Box(c,P(.015f,width*.5f+.013f,width+.014f),id%3==0?1:0,.003f);
                    for(int side=-1;side<=1;side+=2){
                        var arm=P(s*(edge+.034f),heightAt,c.z+side*width*.323f);
                        Box(arm,P(.062f,.035f,.026f),0);
                        Box(arm+P(s*.028f,width*.07f,.0f),P(.031f,.012f,.031f),1);
                        // Short external bends return both ends of the bumper into the base.
                        float end=side*3.28f;
                        Box(P((edge-.014f)*s,.18f,end),P(.125f,.063f,.088f),1);
                        Box(P((edge+.009f)*s,.18f,side*2.02f),P(.087f,.05f,.057f),0);
                    }
                    Box(P((edge+.041f)*s,.182f,0),P(.051f,.055f,6.62f),1,.009f);
                    Box(P((edge+.065f)*s,.201f,0),P(.009f,.009f,6.54f),0);
                    if(!wetGoods && id!=4)continue;
                    // Retaining wires, anchored to the lowest two rails of heavier goods.
                    for(int row=0;row<2;row++){
                        float y=height+row*pitch;
                        float lip=id==4?.063f:.101f;
                        Box(P((edge+.026f)*s,y+lip,0),P(.013f,.013f,6.81f),0);
                        for(int u=-3;u<=3;u++){
                            Box(P((edge+.024f)*s,y+lip*.5f,u*1.129f),P(.012f,lip,.012f),0);
                            Box(P((edge+.017f)*s,y,u*1.129f),P(.033f,.038f,.026f),8);
                        }
                    }
                }
                Begin(key+" / department",p,0,true,counterPrint);
                for(int s=-1;s<=1;s+=2)Surface(Centre(s)+s*X*.009f,s*Z*width,Y*width*.5f,id);
                ImpulseTray(p,id,edge,height+pitch,strip);
            }
        }

        // Accessory trays hang below the price lip. The 1F story pickups and
        // the long clipped strips use a different portion of the rack.
        void ImpulseTray(V p,int id,float edge,float lip,Transform strip)
        {
            int k=id<20?id:id+2;
            int side=k%3==1||k%7==2?-1:1;
            int[] goods={0,0,0,5,5,1,2,1,1,2,2,1,2,2,2,3,3,4,3,5,6,7,8};
            int tile=goods[id];
            float offset=id==0?.97f:id==20?-2.32f:Sin(3.49f*k+.38f)*1.94f;
            float loose=2.94f*Sin(p.z*.92f+3*(id/5)+side);
            for(int attempt=0;attempt<9;attempt++){
                if(Abs(loose-offset)>.57f && (!strip || Abs(strip.localPosition.z-p.z-offset)>.64f)
                    && (id!=20||Abs(offset)>2.13f))break;
                offset=attempt%2==0?2.84f-attempt*.25f:-2.93f+attempt*.24f;
            }
            var anchor=p+P(side*edge,lip,offset);
            Shelf("Rail refills "+id,anchor,-90*side,true);
            int lanes=3+id%3;
            float space=tile==0?.131f:tile==6?.123f:.112f;
            float height=tile==0?.137f:tile>=6?.148f:.127f;
            float width=lanes*space+.016f;
            int enamel=id%3==0?5:id%3==1?1:4;
            // The removable rack is 12 cm deep including the return of the clip.
            Box(P(0,-.132f,-.084f),P(width,.012f,.117f),enamel,.003f);
            Box(P(0,-.058f,-.031f),P(width,.148f,.009f),1);
            for(int sign=-1;sign<=1;sign+=2){
                Box(P(sign*width*.36f,.001f,-.02f),P(.03f,.034f,.05f),0);
                Box(P(sign*width*.5f,-.089f,-.082f),P(.008f,.09f,.118f),enamel);
            }
            if(tile==6||tile==7||id%3==1){
                Box(P(0,-.109f,-.14f),P(width,.041f,.008f),enamel,.002f);
                Box(P(0,-.088f,-.14f),P(width,.005f,.01f),0);
            }else{
                for(int j=0;j<2;j++)
                    Box(P(0,-.1f+j*.029f,-.141f),P(width,.006f,.006f),0);
                for(int j=0;j<=lanes;j++)
                    Box(P((j-lanes*.5f)*space,-.1f,-.142f),P(.005f,.062f,.005f),0);
            }
            for(int j=0;j<lanes;j++){
                bool picked=(id*7+j*5)%11==0;
                float x=(j+.5f-.5f*lanes)*space;
                if(picked && j!=0)continue;
                bool carton=tile==3||tile==4||tile==7;
                for(int row=0;row<2;row++){
                    if(row==1 && (id+j)%3==0)continue;
                    float angle=3.6f*Sin(4.47f*id+5.81f*j+row);
                    float h=height+.007f*Cos(j+2*row);
                    var b=P(x,-.126f,-.057f-row*.048f);
                    if(carton){
                        Box(b+Y*h*.5f,P(space-.011f,h,.038f),tile==7?8:3,.002f,angle);
                        Box(b+Y*(h+.0005f),P(space-.015f,.001f,.026f),2,0,angle);
                    }
                    var q=Turn(angle);
                    V Point(float u,float v){
                        float weight=carton?0:Pow(Max(0,Sin(PI*u)*Sin(PI*v)),.67f);
                        return b+q*P((u-.5f)*(space-.013f),h*v,
                            carton?-.0203f:.004f*v-.021f*weight+.0015f*Sin((u*4+v)*PI+j));
                    }
                    int count=carton?1:5;
                    for(int iy=0;iy<=count;iy++)
                    for(int ix=0;ix<=count;ix++){
                        float u=(float)ix/count,v=(float)iy/count;
                        var normal=V.Cross(Point(u,v+.01f)-Point(u,v-.01f),Point(u+.01f,v)-Point(u-.01f,v));
                        int m=Vertex(Point(u,v),(normal*10000).normalized,15,
                            (tile%3+.045f+.91f*u)/3,(2-tile/3+.045f+.91f*v)/3);
                        if(ix*iy!=0)Face(m-count-2,m-1,m,m-count-1);
                    }
                    if(carton)continue;
                    // Roll the back film around the seam so the packs read from above.
                    Box(b+P(0,h*.5f,.008f),P(space-.014f,h,.011f),tile==0?5:tile==2?6:7,.003f,angle);
                    Box(b+P(0,h,.004f),P(space-.009f,.006f,.014f),0,0,angle);
                }
            }
        }

        void OpticalCounter()
        {
            // Existing bronze glass case and its five pairs stay. A stepped try-on set
            // sits on top of the glass, clear of the freestanding mirror and till.
            var origin=P(-14.58f,-3.817f,-29.58f);
            Begin("Optician / edge rails and display blocks",origin,0,true);
            for(int s=-1;s<=1;s+=2){
                Box(P(0,-.006f,.293f*s),P(1.169f,.018f,.01f),0);
                Box(P(.58f*s,-.008f,0),P(.009f,.022f,.59f),0);
                for(int t=-1;t<=1;t+=2)
                    Box(P(.578f*s,-.131f,.292f*t),P(.012f,.266f,.013f),7);
            }
            Box(P(.108f,.015f,-.043f),P(.788f,.029f,.24f),8,.007f);
            for(int i=0;i<3;i++){
                float h=.033f+.035f*i;
                var c=P(.376f-i*.257f,.03f,-.04f);
                Box(c+Y*(h*.5f),P(.177f,h,.171f),i==1?9:i==0?5:8,.009f);
                Box(c+Y*(h-.003f),P(.174f,.004f,.17f),0);
                var q=Turn(-12+i*11);
                V At(float x,float y,float z)=>c+Y*h+q*P(x,y,z);
                int trim=i==0?7:i==1?0:1;
                for(int side=-1;side<=1;side+=2){
                    // Panto, softened rectangle and aviator. Taper each rim toward the bridge.
                    V last=default;
                    for(int k=0;k<=20;k++){
                        float t=k*PI/10, u=Cos(t),v=Sin(t);
                        float Curve(float value)=>Sign(value)*Pow(Abs(value),i==1?.62f:.92f);
                        var point=At(side*(.035f+Curve(u)*.028f),.0245f+.022f*Curve(v)+(i==2?.004f*u:0),
                            .061f-.006f*u-.002f*v);
                        if(k!=0)Pipe(last,point,i==1?.00155f:.00215f,trim,5);
                        last=point;
                    }
                    Run(trim,.0019f,At(.063f*side,.025f,.055f),At(.069f*side,.026f,.052f),
                        At(.064f*side,.023f,-.039f),At(.061f*side,.016f,-.056f),At(.058f*side,.002f,-.067f));
                    Pipe(At(.062f*side,.025f,.056f),At(.068f*side,.026f,.053f),.003f,13,6);
                }
                Run(trim,.0018f,At(-.009f,.032f,.067f),At(0,.034f,.068f),At(.009f,.032f,.067f));
            }
            var card=P(-.381f,.083f,.075f);
            Box(card,P(.285f,.154f,.011f),1,.004f);
            Box(P(card.x,.005f,.058f),P(.281f,.01f,.081f),0,.003f);
            Begin("Optician / consultation",origin,0,true,counterPrint);
            Front(card+.007f*Z,.271f,.136f,23,180);
        }

        void BreadCounter()
        {
            var p=P(-4.839f,-4,-17.86f);
            Begin("Oven / tray pickup and bread bag caddy",p,0,true);
            // Eight stacked, pressed trays. Leave the centre clear for the tongs.
            for(int i=0;i<8;i++){
                float y=.006f+i*.009f;
                float offset=.002f*Sin(i*4.5f);
                Box(P(.013f+offset,y,0),P(.393f,.007f,.287f),i%2==0?5:8,.002f);
                for(int s=-1;s<=1;s+=2){
                    Box(P(.013f+offset,y+.005f,s*.143f),P(.392f,.009f,.008f),5);
                    Box(P(.013f+offset+s*.193f,y+.005f,0),P(.007f,.011f,.28f),5);
                }
            }
            Box(P(.016f,.081f,0),P(.356f,.003f,.248f),3,0,2);
            var handle=P(-.122f,.094f,.042f);
            for(int s=-1;s<=1;s+=2){
                Run(13,.005f,handle,handle+P(.035f,0,s*.013f),handle+P(.192f,0,s*.023f-.075f));
                Box(handle+P(.22f,0,s*.024f-.089f),P(.072f,.021f,.006f),0,.002f,25);
                for(int k=0;k<5;k++)
                    Box(handle+P(.20f+.008f*k,0,.019f*s-.08f-k*.0038f),P(.004f,.017f,.007f),13);
            }
            // Paper sleeves and raised kraft handles behind the register.
            Box(P(.01f,.068f,.266f),P(.378f,.136f,.131f),12,.007f);
            for(int i=0;i<8;i++){
                var bag=P(.01f+Sin(i*4)*.009f,.073f,.214f+i*.013f);
                float h=.246f+.014f*Sin(i*3.6f);
                Box(bag+Y*h*.5f,P(.272f,h,.011f),i%3==0?33:6);
                if(i%2!=0)continue;
                var top=bag+Y*h;
                Run(12,.003f,top-X*.051f-Y*.003f,top-X*.051f+Y*.036f,top-X*.034f+Y*.056f,
                    top+X*.034f+Y*.056f,top+X*.051f+Y*.036f,top+X*.051f-Y*.003f);
            }
            Box(P(0,.02f,-.311f),P(.328f,.177f,.016f),7,.004f);
            for(int s=-1;s<=1;s+=2)
                Box(P(s*.112f,.003f,-.282f),P(.019f,.01f,.064f),0);
            Begin("Oven / fresh insert",p,0,true,counterPrint);
            Front(P(0,.02f,-.32f),.313f,.157f,24);
            Front(P(.01f,.212f,.207f),.203f,.102f,24);
        }

        static readonly V[] shoeIslands={
            new(-10,5,15),new(0,5,25),new(10,5,4),new(10,5,15),new(10,5,25),new(20,5,15)
        };
        void SampleRacks()
        {
            for(int k=0;k<shoeIslands.Length;k++){
                V p=shoeIslands[k];
                string label="Footwear "+(k+1);
                float x=k%2==0?-.52f:.51f;
                var card=P(x,1.442f,.284f);
                Begin(label+" / rail frames",p,0,true);
                Box(card,P(.436f,.229f,.021f),8,.005f);
                for(int s=-1;s<=1;s+=2){
                    Box(card+P(.153f*s,0,.018f),P(.023f,.071f,.041f),0);
                    Box(P(s*1.237f,.214f,.32f),P(.164f,.025f,.117f),1,.004f);
                    // Open backs, perforated uprights and alternating slatted risers.
                    for(int h=0;h<12;h++)
                        Box(P(s*1.24f,.293f+h*.11f,.297f),P(.012f,.036f,.004f),0);
                    for(int u=0;u<4;u++){
                        var y=.38f+u*.36f;
                        Box(P(s*.654f,y,.348f),P(1.072f,.083f,.018f),k%3==0?12:k%3==1?42:8);
                    }
                }
                for(int side=-1;side<=1;side+=2){
                    float dx=side*(k==3?.495f:.449f);
                    var root=P(dx,1.129f,.012f);
                    Box(P(dx,1.116f,.093f),P(.38f,.026f,.435f),0,.0035f);
                    Box(P(dx,1.101f,.296f),P(.135f,.072f,.024f),1);
                    float lift=side==(k%2==0?1:-1)?.062f:.013f;
                    Box(root+Y*lift*.5f,P(.374f,lift,.252f),1,.005f);
                    Box(root+Y*(lift+.002f),P(.371f,.006f,.246f),k%2==0?2:5,.002f);
                    RunningSample(root+Y*(lift+.005f),side==1?-17+4*k:164-7*k,k,side);
                }
                Begin(label+" / rack insert",p,0,true,counterPrint);
                Front(card-Z*.012f,.417f,.207f,27);
            }
        }

        // Longitudinal sections follow a curved last. Flared ball, pinched arch, lifted toe,
        // padded ankle and a recessed opening keep the side and front views distinct.
        void RunningSample(V p,float angle,int style,int side)
        {
            var q=Turn(angle);
            float length=.972f+.04f*(style%3);
            float high=style%3==1?.041f:style%3==2?.017f:0;
            V At(float a,float b,float d)=>p+q*P(a*length,b,d);
            float[] xx={-.147f,-.144f,-.131f,-.102f,-.067f,-.038f,-.003f,.036f,.077f,.109f,.134f,.145f,.147f};
            float[] zz={.003f,.026f,.04f,.046f,.044f,.043f,.045f,.052f,.055f,.05f,.034f,.017f,.003f};
            float[] bottom={.016f,.01f,.003f,.001f,0,.003f,.006f,0,0,.004f,.014f,.02f,.026f};
            float[] peak={.109f,.125f,.14f,.141f,.127f,.133f,.121f,.098f,.081f,.07f,.061f,.054f,.049f};
            int cloth=new[]{9,10,5,7,8,11}[style],stripe=new[]{4,8,3,11,14,5}[style];
            int sole=style%2==0?11:2;
            const int sides=14;
            for(int layer=0;layer<3;layer++){
                for(int i=0;i<xx.Length;i++){
                    float arch=bottom[i],heel=Clamp01((-xx[i]+.035f)*8);
                    float low=arch+(layer==0?0:layer==1?.006f:.022f);
                    float top=layer==0?low+.011f:layer==1?low+.02f+.01f*heel:peak[i]+high*heel;
                    float dz=zz[i]*(layer==2?.967f:1);
                    for(int s=0;s<=sides;s++){
                        float t=s*2*PI/sides;
                        float Phase(float a,float e)=>Sign(a)*Pow(Abs(a),e);
                        float v=Phase(Cos(t),layer==2?.83f:.42f),u=Phase(Sin(t),.69f);
                        float depth=dz*u*(layer==2?1-.16f*v:1);
                        var pos=At(xx[i],Lerp(low,top,v*.5f+.5f),depth+side*.003f*Sin(i*.72f));
                        float cap=i<3?-(3-i)/3f:i>=10?(i-9)/3f:0;
                        var n=q*P(cap,Cos(t),Sin(t)).normalized;
                        int a=Vertex(pos,n,layer==0?1:layer==1?sole:cloth,i/(xx.Length-1f),s/(float)sides);
                        if(s>0&&i>0)Face(a-sides-2,a-sides-1,a,a-1);
                    }
                }
            }
            float rim=.138f+high;
            var collar=At(-.088f,rim,0);
            var prev=collar+q*X*.038f;
            for(int i=1;i<=20;i++){
                float t=i*PI*.1f;
                var rimPoint=collar+q*P(.038f*Cos(t),-.003f*Sin(t),.026f*Sin(t));
                Pipe(prev,rimPoint,.006f,cloth,6);
                int a=Vertex(collar+Y*.001f,Y,1,.5f,.5f);
                Vertex(rimPoint,Y,1,0,1);Vertex(prev,Y,1,1,0);
                indices.Add(a);indices.Add(a+1);indices.Add(a+2);
                prev=rimPoint;
            }
            Run(stripe,.004f,At(-.137f,rim-.03f,0),At(-.151f,rim+.016f,0),At(-.126f,rim+.002f,0));
            for(int s=-1;s<=1;s+=2){
                Run(stripe,.0042f,At(-.101f,.039f,s*.045f),At(-.052f,.084f,s*.043f),
                    At(.008f,.053f,s*.048f),At(.088f,.043f,s*.056f));
                Run(sole,.0016f,At(-.119f,.037f,s*.044f),At(-.041f,.036f,s*.042f),At(.054f,.031f,s*.053f));
            }
            for(int j=0;j<5;j++){
                float x=-.035f+.018f*j, y=.135f-.009f*j+high*(.58f-j*.14f);
                for(int s=-1;s<=1;s+=2){
                    Run(3,.00165f,At(x,y-.021f,.032f*s),At(x+.006f,y+.002f,0),
                        At(x+.013f,y-.024f,-.031f*s));
                }
            }
        }

        void ElectricalSpools()
        {
            // The open bays in the V7 electrical fixture sit between triangular brackets.
            for(int side=-1;side<=1;side+=2){
                var pos=P(32f+.111f*side,.5f,-10f);
                Begin("Worksite / cable drums "+side,pos,-90f*side,true);
                for(int i=0;i<8;i++){
                    int code=51+side*3+i;
                    if(code%7!=0 && code%8!=1)continue;
                    float x=-2.94f+.834f*i;
                    int trim=i%2==0?4:5;
                    var basis=Turn(-14f+5f*i);
                    var hub=P(x,.208f,-.416f);
                    V At(float u,float v,float d)=>hub+basis*P(u,v,d);
                    var face=basis*Q.FromToRotation(Y,-Z);
                    // Rubber feet and bent tubular stand with an insulated handle.
                    foreach(int s in new[]{-1,1}){
                        var foot=At(s*.133f,-.196f,0);
                        Box(foot,P(.048f,.024f,.264f),1,.005f,-14f+5f*i);
                        Run(0,.011f,At(s*.133f,-.19f,-.098f),At(s*.133f,-.187f,.108f),
                            At(s*.133f,-.164f,.151f),At(s*.105f,.174f,.151f),At(s*.086f,.208f,.14f));
                        Revolve(At(0,0,s*.087f),trim,24,face,(-.007f,0),(-.007f,.153f),(-.004f,.163f),
                            (.005f,.163f),(.009f,.149f),(.009f,0));
                    }
                    Pipe(At(-.096f,.207f,.14f),At(.096f,.207f,.14f),.021f,1,10);
                    for(int j=0;j<11;j++){
                        float z=-.074f+.014f*j;
                        Revolve(At(0,0,z),i%2==1?1:7,22,face,(-.007f,.136f),(0,.143f),(.007f,.136f));
                    }
                    Revolve(hub,1,26,face,(.095f,.117f),(.11f,.115f),(.112f,.107f),(.112f,0));
                    for(int j=0;j<3;j++){
                        float a=j*2*PI/3+.05f*code;
                        float u=Cos(a)*.061f,v=Sin(a)*.061f;
                        var outlet=At(u,v,-.113f);
                        Revolve(outlet,2,12,face,(0,.036f),(.008f,.034f),(.008f,0));
                        for(int s=-1;s<=1;s+=2)
                            Pipe(At(u+s*.012f,v,-.121f),At(u+s*.012f,v,-.124f),.0047f,1,7);
                    }
                    Revolve(At(0,0,-.112f),4,10,face,(0,.013f),(.012f,.012f),(.012f,0));
                    Pipe(At(.087f,.084f,-.09f),At(.087f,.084f,-.142f),.013f,1);
                }
            }
        }

        void KidsWall()
        {
            var foot=P(-48.726f,5.3f,20);
            Begin("Junior / oak risers",foot,-90,true);
            for(int i=0;i<4;i++){
                float x=i switch{0=>-2.624f,1=>-1.87f,2=>1.84f,_=>2.577f};
                float h=i%3==0?.171f:.077f;
                Box(P(x,h*.5f,0),P(.284f,h,.311f),i%3==0?6:5,.009f);
                Box(P(x,.012f,0),P(.288f,.023f,.313f),1,.003f);
                Box(P(x,h-.015f,-.157f),P(.281f,.006f,.006f),0);
            }
            Shelf("Junior / weekend accessories",foot,-90);
            DayBag(P(-2.624f,.171f,0),13,8,.231f,.266f,9);
            Hat(P(-1.87f,.077f,-.031f),-16,10,7);
            Soft(P(1.84f,.077f,.016f),-6,P(.224f,.059f,.249f),9,6);
            Soft(P(1.84f,.13f,.021f),1,P(.227f,.053f,.24f),11,5);
            Hat(P(2.577f,.171f,-.01f),24,8,9);
        }

        void ServiceFittings()
        {
            // Angle brackets on the centre divider, never on an animated fridge door.
            var p=P(36.65f,1.32f,24.595f);
            Begin("Appliances / comparison bracket",p,0,true);
            Box(P(0,0,-.046f),P(.055f,.202f,.097f),0,.005f);
            Box(P(0,0,-.097f),P(.332f,.177f,.012f),1,.004f);
            for(int k=0;k<2;k++)
                Box(P(0,k==0?.088f:-.088f,-.104f),P(.333f,.008f,.013f),13);
            Begin("Appliances / comparison",p,0,true,counterPrint);
            Front(P(0,0,-.105f),.32f,.16f,28);

            // Raised ticket on the fixed tissue dispenser. Folded sleeves and a tape spool.
            p=P(-19.56f,1.058f,24.967f);
            Begin("Pack / folded bags",p,0,true);
            for(int k=0;k<5;k++){
                var c=P(.008f*k,.0165f+k*.005f,.114f-.003f*k);
                Box(c,P(.302f,.005f,.142f),k%2==0?3:11,.001f,k*1.6f-3);
                Box(c+P(-.137f,.003f,0),P(.018f,.002f,.138f),2);
            }
            Box(P(0,-.082f,-.206f),P(.272f,.139f,.023f),7,.004f);
            var spool=P(.399f,-.18f,-.087f);
            Revolve(spool,4,20,Q.identity,(0,.059f),(.045f,.059f),(.046f,.041f));
            Revolve(spool,33,20,Q.identity,(.046f,.041f),(.046f,.037f),(0,.037f));
            Begin("Pack / scale insert",p,0,true,counterPrint);
            Front(P(0,-.082f,-.219f),.259f,.129f,29);

            // The front lips of meat and fish cases extend past the recessed plinths.
            for(int k=0;k<3;k++){
                bool meat=k==2;
                p=k==0?P(-31.47f,.897f,27.20f):k==1?P(-22.58f,.747f,27.39f):P(-37.58f,.731f,27.13f);
                string label=meat?"Butcher / trim":("Ice well "+k);
                Begin(label+" / folded edge",p,0,true);
                float size=meat?.446f:.381f;
                var c=P(0,-size*.27f,meat?-.07f:-.055f);
                Box(c,P(size+.022f,size*.5f+.022f,.026f),8,.006f);
                for(int sign=-1;sign<=1;sign+=2){
                    var m=P(sign*size*.34f,.0f,0);
                    Box(m+P(0,0,-.027f),P(.032f,.03f,.07f),0,.004f);
                    Box(m+P(0,-.019f,c.z),P(.028f,.044f,.021f),0);
                }
                Begin(label+" / counter print",p,0,true,counterPrint);
                Front(c-Z*.014f,size,size*.5f,meat?26:25);
            }

            p=P(20.028f,6.2f,-23.23f);
            Begin("Service desk / return slips and pen",p,0,true);
            Box(P(.116f,.011f,.045f),P(.529f,.022f,.365f),8,.007f);
            for(int i=0;i<3;i++){
                var t=P(.118f+.004f*i,.024f+.002f*i,.057f);
                Box(t,P(.217f,.002f,.297f),3,0,-4+i);
                Top(t+Y*.0014f,.201f,.275f,19,-4+i);
            }
            var well=P(.297f,.022f,.043f);
            Revolve(well,7,14,Q.identity,(0,.046f),(.014f,.046f),(.016f,.035f),(.118f,.035f),(.119f,.031f),(.018f,.031f));
            for(int i=0;i<5;i++){
                var d=P(.029f*Cos(i*2.2f),.153f+.014f*Sin(i*4f),.031f*Sin(i*2.2f));
                Pipe(well+Y*.018f,well+d,.005f,i==3?4:1);
                Pipe(well+d,well+d*1.055f,.005f,13);
            }
            var holder=P(-.39f,.129f,-.078f);
            Box(holder,P(.4f,.213f,.016f),5,.004f);
            Box(P(-.39f,.012f,-.078f),P(.37f,.024f,.118f),0,.004f);
            Begin("Service desk / returns notice",p,0,true,counterPrint);
            Front(holder-Z*.009f,.383f,.192f,30);
        }
    }
}
