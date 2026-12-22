using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        void Services()
        {
            // Clear of the 14 x 20 atrium, both escalator runs and stair headrooms.
            foreach(int level in new[]{-1,0,1}){
                float y=level*5f;
                foreach(int side in new[]{-1,1}){
                    float x=level<0?side*6.1f:side*14.3f;
                    for(int bay=0;bay<4;bay++){
                        Begin($"Return air / {level} {side} {bay}",P(x,y+(level<0?3.52f:4.12f),-21+14*bay));
                        Box(V.zero,P(.52f,.27f,14),43,.024f);
                        foreach(float z in new[]{-6.85f,-3.52f,.05f,3.43f}){
                            Box(Z*z,P(.56f,.3f,.054f),0);
                            foreach(int i in new[]{-1,1})Pipe(P(i*.274f,-.12f,z),P(i*.274f,level<0?1.08f:level==0?.48f:.88f,z),.009f,40);
                        }
                        Box(P(0,-.151f,1.42f),P(.427f,.032f,1.12f),1);
                        for(int i=0;i<15;i++)Box(P(0,-.175f,.92f+.071f*i),P(.408f,.028f,.022f),43);
                        Pipe(P(.46f,0,-7),P(.46f,0,7),.039f,level==0?4:5);
                        for(int i=0;i<3;i++){
                            float z=i*4.5f-4.5f;
                            Pipe(P(.46f,0,z),P(.46f,-.195f,z),.016f,0);
                            Pipe(P(.46f,-.189f,z),P(.46f,-.202f,z),.045f,13);
                            Box(P(.36f,.022f,z),P(.31f,.03f,.042f),40);
                        }
                        if(level<0||side<0){
                            foreach(float dx in new[]{-.78f,-.48f})Box(P(dx,.09f,0),P(.035f,.11f,14),13);
                            for(int i=0;i<22;i++)Box(P(-.63f,.043f,-6.9f+.63f*i),P(.286f,.02f,.058f),0);
                            for(int i=0;i<3;i++)Pipe(P(-.72f+.082f*i,.09f,-7),P(-.72f+.082f*i,.09f,7),.03f,i==1?7:1);
                            foreach(int s in new[]{-1,1})Box(P(-.49f,.1f,s*4.3f),P(.62f,.04f,.07f),0);
                        }
                    }
                }
                foreach(int side in new[]{-1,1}){
                    Begin($"Stair landing {level} {side}",P(46*side,y,-33.8f));
                    for(int i=0;i<4;i++)Box(P(0,.009f,-.12f+i*.067f),P(4.8f,.012f,.018f),i==0?14:0);
                }
            }
            foreach(int x in new[]{-40,-20,0,20,40})foreach(int z in new[]{-30,-10,10,30}){
                if(x==40 && (z==10||z==-10))continue;
                for(int level=0;level<2;level++){
                    Begin($"Impact boot {x} {z} {level}",P(x,level*5,z),0,true);
                    Box(Y*.115f,P(.838f,.226f,.838f),40,.016f);
                    Box(Y*.214f,P(.847f,.022f,.847f),0,.007f);
                    foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){
                        Box(P(.378f*i,.58f,.378f*j),P(.077f,.73f,.077f),level==1?6:43,.014f);
                        Box(P(.378f*i,.88f,.378f*j),P(.079f,.042f,.079f),level==0?14:7);
                    }
                }
            }
            foreach(int side in new[]{-1,1}){
                Begin("Atrium edge "+side,P(0,5,10*side));
                Box(Y*1.359f,P(14,.025f,.118f),6,.011f);
                for(int j=-7;j<=7;j+=2){
                    Box(P(j,.047f,0),P(.178f,.082f,.17f),0,.016f);
                    Box(P(j,1.192f,0),P(.097f,.026f,.092f),13);
                }
                Begin("Atrium long rail "+side,P(7*side,5,0));
                Box(Y*1.359f,P(.118f,.025f,19.88f),6,.011f);
                for(int j=-8;j<=8;j+=2)Box(P(0,.047f,j),P(.178f,.082f,.17f),0,.016f);
            }
            for(int level=0;level<2;level++){
                float y=level*5;
                foreach(int s in new[]{-1,1}){
                    if(level==1 && s<0)continue;
                    Begin($"Escalator approach {level} {s}",P(38,y,s*6.86f));
                    for(int i=0;i<5;i++)Box(P(0,.022f,s*.067f*i),P(3.55f,.009f,.026f),i==0?14:0);
                }
            }
        }

        void Cup(V basePos,int type=58)
        {
            Revolve(basePos,3,22,Q.identity,(0,.0001f),(0,.028f),(.004f,.031f),(.112f,.044f),(.116f,.045f),(.118f,.043f),(.116f,.041f),(.005f,.029f));
            Revolve(basePos,type,22,Q.identity,(.028f,.035f),(.084f,.042f));
            Pipe(basePos+Y*.074f,basePos+Y*.075f,.038f,62,20);
            Pipe(basePos+P(-.01f,.01f,.009f),basePos+P(.028f,.156f,.02f),.002f,12);
        }
        void Papers(V p,int sheet=19){
            for(int j=0;j<5;j++)Top(p+P(.016f*Sin(4*j),.0012f*j,.007f*j),.211f,.29f,sheet,9*j-25);
            Pipe(p+P(.04f,.012f,-.073f),p+P(.132f,.012f,.053f),.005f,1);
        }
        void Lunch(V p){
            Box(p+Y*.01f,P(.365f,.018f,.252f),5,.008f);
            V b=p+P(-.073f,.02f,0);
            Revolve(b,11,24,Q.identity,(0,.015f),(.003f,.047f),(.035f,.079f),(.059f,.086f),(.062f,.084f),(.061f,.08f),(.037f,.072f),(.011f,.039f),(.011f,.0002f));
            Pipe(b+Y*.025f,b+Y*.026f,.055f,63,24);
            for(int i=0;i<7;i++)Box(b+P(.037f*Sin(i*2.9f),.028f,.034f*Cos(i*2.2f)),P(.018f,.009f,.011f),i%3==0?5:61,.003f,i*17);
            for(int i=0;i<2;i++)Pipe(p+P(.07f+.012f*i,.024f,-.11f),p+P(.109f+.018f*i,.024f,.099f),.0035f,13);
        }
        void Basement()
        {
            Begin("Cafe / unfinished order",P(-16.5f,-4.209f,-18.2f),0,true);
            Cup(P(.18f,0,.16f));Top(P(.19f,.001f,-.064f),.08f,.20f,17,24);
            Revolve(P(-.15f,.001f,.10f),3,24,Q.identity,(0,.001f),(.002f,.07f),(.013f,.106f),(.014f,.10f),(.009f,.067f),(.009f,.001f));
            for(int i=0;i<6;i++)Box(P(-.158f+.023f*Cos(3*i),.02f,.11f+.046f*Sin(i)),P(.026f,.018f,.035f),i%2==0?61:63,.008f,9*i);
            Begin("Cafe / cup rings",P(-16.5f,-4.207f,-18.2f),0,true,wet);
            Top(P(.095f,0,.155f),.11f,.125f,48);
            Begin("Cafe / forgotten drink",P(-13.7f,-4.209f,-14.1f),0,true);Cup(P(-.18f,0,.11f),51);
            // Keep 14.04 m free for the original used tray and its chopsticks.
            Begin("Food court / second place",P(-12.79f,-4.144f,-2.43f),-4,true);
            Lunch(V.zero);Cup(P(.244f,0,.10f),3);
            Begin("Food court / returned bowl",P(-17.06f,-4.144f,-2.43f),0,true);Lunch(P(.06f,0,.01f));Top(P(-.2f,.001f,-.1f),.084f,.15f,17,-12);
            foreach(int s in new[]{-1,1}){
                Begin("B1 concourse / dropped soffit "+s,P(8.62f*s,-1.44f,4));
                for(int i=-3;i<=3;i++){
                    Box(P(0,.13f,i*8),P(.91f,.19f,7.97f),41,.025f);
                    Box(P(0,.01f,i*8),P(.94f,.055f,7.98f),40);
                    for(int j=0;j<2;j++)Box(P(0,.48f,i*8+j*3.65f),P(.061f,.70f,.052f),0);
                }
            }
            // Non-walkable wall thickness only. Keep all floor-mounted fuse candidates clear.
            Begin("B1 plant room / flow and return",P(47.91f,-5,-16),90);
            for(int i=-2;i<=2;i++){
                float x=i*1.27f;
                Box(P(x,1.49f,-.134f),P(1.16f,1.94f,.267f),i%2==0?41:43,.024f);
                Box(P(x,1.49f,-.283f),P(1.095f,1.83f,.038f),5,.013f);
                Box(P(x,1.79f,-.318f),P(.90f,.38f,.037f),40,.008f);
                for(int j=-1;j<2;j++){
                    var c=P(x+j*.26f,1.87f,-.338f);
                    Pipe(c,c-Z*.035f,.086f,0,18);
                    Pipe(c-Z*.036f,c-Z*.04f,.071f,3,18);
                    Pipe(c-Z*.041f,c+P(.046f*Sin(i+j),.047f*Cos(i-j),-.041f),.004f,1);
                    Pipe(c-Y*.173f,c-Y*.173f-Z*.032f,.029f,(j!=0?4:5));
                }
                for(int j=0;j<7;j++)Box(P(x,.74f+.04f*j,-.307f),P(.71f,.016f,.022f),40);
                Box(P(x+.41f,1.31f,-.345f),P(.03f,.21f,.08f),0,.01f);
                for(int j=0;j<3;j++){
                    float dx=x-.35f+.29f*j;
                    Pipe(P(dx,2.4f,-.127f),P(dx,3.58f,-.127f),.05f,0);
                    Pipe(P(dx,2.53f,-.127f),P(dx,2.65f,-.127f),.063f,40);
                }
                Front(P(x-.205f,1.314f,-.304f),.34f,.145f,29);
            }
            for(int j=0;j<3;j++)Pipe(P(-6.8f,3.16f+j*.24f,-.24f),P(6.8f,3.16f+j*.24f,-.24f),.102f,j==0?5:0,14);
            Begin("Plant room indicators",P(47.91f,-5,-16),90,false,lit);
            for(int i=-2;i<=2;i++)Front(P(i*1.27f,1.697f,-.373f),.041f,.041f,i==2?38:15);
            Begin("Maintenance log",P(35,-4.189f,-13.35f),90,true);
            Papers(V.zero,21);Cup(P(.19f,0,.055f));
            foreach(int z in new[]{-16,4,24}){
                Begin("Warehouse / utility chase "+z,P(-40,-5,z));
                for(int i=0;i<3;i++)Pipe(P(-7.84f,3.69f,-.42f+i*.26f),P(7.84f,3.69f,-.42f+i*.26f),.085f,i==2?5:43);
                for(int i=-3;i<=3;i++){
                    Box(P(2*i,3.566f,-.16f),P(.055f,.06f,1.04f),40);
                    foreach(int s in new[]{-1,1})Pipe(P(2*i,3.55f,-.16f+s*.48f),P(2*i,4.225f,-.16f+s*.48f),.018f,0);
                }
            }
            foreach(float x in new[]{-18.2f,-20.2f,-22.2f}){
                Begin("Mirror silvering "+x,P(x,-3.28f,24.164f),180,true,wet);
                Front(V.zero,.835f,.988f,45);
                Begin("Water on stone "+x,P(x,-4.128f,24.42f),0,true,wet);
                Top(P(.304f,0,.081f),.212f,.144f,48);
                for(int i=0;i<11;i++)Top(P(-.32f+.09f*Sin(i),.001f,.143f*Cos(i*3.76f)),.016f+.002f*i,.022f,49);
            }
            Begin("Gully / wash bay",P(-20.2f,-4.977f,25.18f),0,true);
            Box(V.zero,P(.377f,.012f,.114f),0,.005f);
            for(int j=-9;j<=9;j++)Top(P(j*.018f,.007f,0),.01f,.073f,1);
            Begin("Cleaning tide",P(-20.2f,-4.975f,25.18f),0,true,wet);Top(V.zero,1.15f,.67f,48,13);
        }
    }
}