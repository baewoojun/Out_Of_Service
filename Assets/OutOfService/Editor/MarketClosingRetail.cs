using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        void Bottle(V v){
            Revolve(v,5,16,Q.identity,(0,.001f),(.002f,.031f),(.012f,.036f),(.025f,.034f),(.129f,.034f),(.15f,.032f),(.176f,.015f),(.198f,.015f),(.198f,.001f));
            Revolve(v,24,16,Q.identity,(.042f,.035f),(.129f,.035f));
            Pipe(v+Y*.19f,v+Y*.208f,.017f,14,16);
        }
        void Packet(V p,float angle,int tile){
            Box(p+Y*.108f,P(.159f,.216f,.064f),tile,.009f,angle);
            Box(p+Y*.215f,P(.14f,.002f,.05f),12,0,angle);
        }
        void Trolley(){
            Begin("Rolling cart",P(3.6f,.012f,-34.85f),-13,false,null,true);
            foreach(int s in new[]{-1,1}){
                Run(0,.017f,P(s*.246f,.16f,.43f),P(s*.265f,.16f,-.39f),P(s*.265f,.96f,-.48f));
                Run(0,.014f,P(s*.265f,.19f,-.38f),P(s*.265f,.55f,-.19f),P(s*.252f,.5f,.41f));
                foreach(int z in new[]{-1,1}){
                    V wheel=P(s*.232f,.068f,z*.365f);
                    Pipe(wheel-X*.027f,wheel+X*.027f,.065f,1,16);
                    Pipe(wheel-X*.034f,wheel+X*.034f,.032f,13,12);
                    foreach(int k in new[]{-1,1})Pipe(wheel+X*k*.031f,wheel+P(.031f*k,.095f,.028f),.011f,0);
                    Pipe(wheel+P(0,.09f,.028f),wheel+P(s*.028f,.09f,.028f),.02f,0);
                }
                for(int j=0;j<18;j++){
                    float z=-.369f+j*.046f;
                    Pipe(P(s*.248f,.431f,z),P(s*.279f,.85f,z),.0036f,13,5);
                }
                Box(P(s*.279f,.85f,.385f),P(.046f,.055f,.112f),5,.016f);
            }
            for(int j=0;j<=5;j++){
                float w=.248f+j*.0062f,h=.431f+j*.084f;
                Run(0,j==5?.012f:.004f,P(-w,h,-.38f),P(w,h,-.38f),P(w,h,.43f),P(-w,h,.43f),P(-w,h,-.38f));
            }
            for(int j=-6;j<=6;j++){
                float x=j*.037f;
                Run(0,.0036f,P(x,.85f,-.38f),P(x,.431f,-.38f),P(x,.431f,.43f),P(x,.85f,.43f));
            }
            Pipe(P(-.30f,.97f,-.48f),P(.30f,.97f,-.48f),.024f,4,16);
            Pipe(P(-.25f,.16f,.42f),P(.25f,.16f,.42f),.017f,0);
            Box(P(0,.70f,-.293f),P(.475f,.024f,.164f),4,.009f);
            Packet(P(.05f,.435f,.125f),-13,23);Bottle(P(-.081f,.435f,.12f));
            Box(P(-.058f,.49f,-.117f),P(.164f,.107f,.145f),33,.011f,-10);
        }

        void Grocery(){
            Trolley();
            Begin("One till still open",P(8,3.2f,-30),0,false,lit);
            Front(-Z*.065f,.704f,.415f,16);
            Front(Z*.065f,.704f,.415f,16,180);
            Begin("Suspended transaction",P(8,1.02f,-30),0,true);
            Packet(P(.042f,0,-.372f),-24,23);Packet(P(-.16f,0,-.206f),16,22);
            Bottle(P(.21f,0,.058f));Bottle(P(.204f,0,.176f));
            Box(P(-.128f,.037f,.401f),P(.207f,.074f,.148f),57,.014f,28);
            Top(P(-.135f,.075f,.405f),.121f,.079f,50,28);
            Box(P(-.454f,.083f,.696f),P(.217f,.166f,.234f),40,.025f);
            Box(P(-.49f,.163f,.696f),P(.038f,.011f,.106f),1,.004f);
            for(int i=0;i<6;i++)Box(P(-.416f,.166f,.641f+i*.018f),P(.079f,.003f,.006f),1);
            // Two printed sides of one free paper ribbon, bent at the exit lip.
            V Paper(float u)=>P(-.49f-.248f*(1-Exp(-u*9))+.025f*Sin(u*9),.168f+.115f*Sin(Min(1,u*3)*PI)-Max(0,u-.32f)*1.25f,.696f+.044f*u*u);
            for(int s=-1;s<=1;s+=2)for(int i=0;i<=36;i++){
                float u=i/36f;
                V line=(Paper(u+.002f)-Paper(u-.002f)).normalized;
                V n=V.Cross(line,Z).normalized*s;
                int a=Vertex(Paper(u)-Z*.043f,n,17,0,1-u);
                Vertex(Paper(u)+Z*.043f,n,17,1,1-u);
                if(i>0){if(s==1)Face(a-2,a,a+1,a-1);else Face(a-1,a+1,a,a-2);}
            }
            for(int x=-24;x<=32;x+=8){
                if(x==0)continue;
                Begin("Lane mechanics "+x,P(x,1.02f,-30.65f),0,true);
                for(int i=0;i<2;i++){
                    float side=i==0?-1:1;
                    Pipe(P(-.523f,-.008f,side*1.433f),P(.523f,-.008f,side*1.433f),.024f,0,12);
                    Box(P(.514f*side,.009f,0),P(.022f,.018f,2.93f),1,.005f);
                }
                if(x<0 && x!=-16)Top(P(-.124f,.002f,-.04f),.112f,.189f,17,17+x);
            }
            Begin("Edge of closure",P(-4.9f,1.61f,-43.674f),180);
            Box(V.zero,P(1.036f,.388f,.047f),1,.021f);
            Front(-Z*.024f,.994f,.35f,18);
            // The shutter covers the fixed side light only. The centre opening stays operable.
            Begin("Vestibule grille",P(-4.9f,2.75f,-43.706f));
            for(int i=0;i<23;i++)Box(P(0,-i*.112f,0),P(1.535f,.108f,.021f),43,.008f);
            Begin("Trolley rubber tracks",P(3.6f,.02f,-35.25f),-13,true,wet);
            for(int k=0;k<2;k++)Top(P(k*.48f-.24f,0,0),.182f,4.2f,55);

            int[] inks={32,34,35,36};
            for(int i=0;i<4;i++){
                float x=-8+i*9;
                Begin("Gondola "+i+" end guides",P(x,0,0));
                foreach(float z in new[]{-2.5f,3.5f,26.5f}){
                    int s=z==-2.5f||z==26.5f?1:-1;
                    Box(P(0,2.35f,z+s*.085f),P(1.518f,.402f,.124f),40,.021f);
                    Front(P(0,2.35f,z+s*.15f),1.485f,.378f,inks[i],s<0?0:180);
                    Box(P(0,.283f,z+s*.055f),P(1.543f,.052f,.064f),1,.021f);
                    foreach(int j in new[]{-1,1})Pipe(P(.719f*j,.32f,z+s*.046f),P(.719f*j,2.15f,z+s*.046f),.019f,0);
                }
                foreach(float z in new[]{-14,-6,7,15,23}){
                    Begin($"Clip rail {i} {z}",P(x,0,z),0,true);
                    for(int k=0;k<2;k++){
                        int s=k==0?-1:1;
                        bool water=i==2 && z==-14;
                        float h=water?1.048f:.578f+.35f*((int)Abs(z+3*i+k)%5);
                        float offset=2.94f*Sin(z*.92f+3*i+s);
                        Box(P(s*(water?.927f:.803f),h-.032f,offset),P(.036f,.135f,.187f),1,.008f);
                        Front(P(s*(water?.947f:.823f),h-.032f,offset),.177f,.125f,50,-s*90);
                    }
                }
            }
            for(int i=0;i<3;i++){
                Begin("Loose pack "+i,P(i==2?10.87f:-7.243f+9*i,i==2?1.04f:.919f,-12.6f+i*.34f),0,false,null,true);
                Box(Y*.089f,P(.137f,.178f,.141f),i==0?23:i==1?22:24,.01f);
            }
            for(int i=0;i<4;i++){
                float x=-12+i*9;
                Begin("Refrigeration grille "+i,P(x,2.753f,32.034f),0,true);
                for(int k=0;k<6;k++){
                    Box(P((k-2.5f)*1.066f,0,0),P(1.035f,.115f,.065f),1,.008f);
                    for(int j=-2;j<=2;j++)Box(P((k-2.5f)*1.066f,j*.021f,.036f),P(.991f,.006f,.012f),0);
                }
            }
            Begin("Moisture template",V.zero,0,true,wet,true);
            Front(V.zero,.96f,2.42f,44);Front(Z*.001f,.96f,2.42f,44,180);
            Flush();root.GetChild(root.childCount-1).gameObject.SetActive(false);
            Begin("Counter service",V.zero,0,true,null,true);
            for(int i=0;i<3;i++)Cup(P(.426f,.916f, .28f+i*.107f),28);
            Revolve(P(-.49f,.915f,.30f),3,16,Q.identity,(0,.026f),(.076f,.033f),(.076f,.029f),(.01f,.022f));
            for(int i=0;i<15;i++)Pipe(P(-.49f+.012f*Sin(i),.92f,.30f+.013f*Cos(i)),P(-.49f+.033f*Sin(i),1.043f+.007f*Sin(i*2.6f),.30f+.031f*Cos(i)),.0012f,12,5);
            Flush();root.GetChild(root.childCount-1).gameObject.SetActive(false);
        }
        void Drape(V basePos,int cloth,float drop,float width,float phase)
        {
            // Fold over the shelf lip, gathering and twisting towards the hem.
            V Sample(float u,float t){
                float wave=.014f*Sin(u*24+phase+2*t)+.011f*Sin(17*u-.8f*t);
                float bend=Clamp01((t-.22f)/.14f)*PI*.5f;
                return basePos+P((u-.5f)*width*(1-.13f*Sin(4*t))+.051f*t*t,
                    .013f+wave*.44f-.055f*(1-Cos(bend))-Max(0,t-.36f)*drop/.64f+.017f*Sin(12*u+phase)*t,
                    Max(0,.22f-t)-.055f*Sin(bend)+wave*.9f-t*.036f);
            }
            const int rows=26,cols=30;
            for(int i=0;i<=rows;i++)for(int j=0;j<=cols;j++){
                float u=(float)j/cols,t=(float)i/rows;
                V p=Sample(u,t), n=V.Cross(Sample(u+.001f,t)-p,Sample(u,t+.001f)-p).normalized;
                int a=Vertex(p,n,cloth,u,1-t);
                if(i>0&&j>0)Face(a-cols-2,a-cols-1,a,a-1);
            }
            for(int j=0;j<cols;j++)Pipe(Sample(j/(float)cols,.973f),Sample((j+1)/(float)cols,.973f),.0026f,7,5);
        }
        void Shoe(V p,float a){
            V At(float z)=>p+Turn(a)*Z*z;
            Box(p+Y*.014f,P(.108f,.028f,.251f),11,.013f,a);
            Box(At(.041f)+Y*.069f,P(.106f,.097f,.165f),8,.043f,a);
            Box(At(-.063f)+Y*.044f,P(.107f,.064f,.126f),9,.03f,a);
            Box(At(.061f)+Y*.112f,P(.071f,.018f,.089f),1,.008f,a);
            for(int i=0;i<4;i++)Pipe(At(-.054f+.017f*i)+Y*(.079f+.008f*i)-Turn(a)*X*.034f,At(-.047f+.017f*i)+Y*(.079f+.008f*i)+Turn(a)*X*.034f,.0024f,3,5);
        }
        void Fashion(){
            Begin("Service / last ticket",P(18.95f,6.2f,-23.05f));
            Box(Y*.027f,P(.52f,.053f,.327f),40,.022f);
            Pipe(Y*.038f,Y*.67f,.027f,0,14);
            Box(P(0,.662f,0),P(.916f,.486f,.065f),1,.024f);
            Begin("Call 047",P(18.95f,6.862f,-23.085f),0,false,lit,true);
            Front(V.zero,.873f,.448f,20);
            Begin("Exchange slip",P(17,6.201f,-23.16f),0,true);Papers(V.zero);Top(P(.32f,.001f,-.18f),.088f,.151f,59,-9);
            Begin("Service / handset",P(16.4f,6.2f,-23.12f),22,true);
            Box(Y*.037f,P(.259f,.073f,.195f),40,.026f);
            Top(P(.029f,.074f,0),.141f,.17f,37);
            foreach(int s in new[]{-1,1})Box(P(-.087f,.099f,.079f*s),P(.061f,.055f,.068f),1,.021f);
            Box(P(-.087f,.128f,0),P(.048f,.035f,.186f),1,.016f);
            V last=P(-.09f,.098f,-.104f);
            for(int i=1;i<=48;i++){
                float u=i/48f;
                V pt=P(-.09f-.076f*Sin(PI*u)+.008f*Sin(i*2.2f),.016f+.09f*Exp(-9*u)+.006f*Cos(i*2.2f),-.104f-.11f*Sin(PI*u)+u*.117f);
                Pipe(last,pt,.0027f,1,5);last=pt;
            }
            foreach(int j in new[]{0,1,2,3,4,5,6,7,8}){
                float x=-41.8f+2.55f*j;
                Begin("Fitting rail carriers "+j,P(x,5,32.65f),0,true);
                for(int i=-6;i<=6;i++)Box(P(-.46f+.106f*i,2.36f,0),P(.022f,.112f,.056f),0,.007f);
                if(j is 4 or 7){Shoe(P(.49f,.021f,-.36f),j*12);Shoe(P(.665f,.021f,-.61f),-8);}
                Begin("Curtain shadow "+j,P(x,5.022f,32.58f),0,true,wet);
                Top(V.zero,2.49f,.46f,46);
            }
            int index=0;
            foreach(int z in new[]{-25,-16,2,11,20}){
                float top=z<0?7.57f:7.37f;
                // Original folded knits occupy ±0.95, ±1.85 and ±2.75 m on the ledges.
                // Place the extras between those stacks, never through their collars.
                var origin=P(-48.8f,top,z);
                if(index%2==0){
                    Begin("Back wall scarf "+z,origin,-90);
                    Drape(P(-1.4f,0,-.322f),index==0?10:9,.218f+.010f*index,.254f,index);
                }
                if(z!=20){
                    Shelf("Back wall folded stock "+z,origin,-90);
                    float x0=index%2==0?2.30f:-2.30f;
                    for(int h=0;h<=index%3;h++)
                        Soft(P(x0,.057f*h,.038f+.006f*Sin(index+h)),3*Sin(index+h),
                            P(.318f,.067f,.315f),8+(index+h)%4,index+2*h);
                    if(index==1 || index==2)
                        DayBag(P(1.40f,0,.037f),index==1?-6:8,10-index,.306f,.307f,index);
                    else Hat(P(.538f,0,-.07f),-16,8+index,index);
                }
                index++;
            }
            Begin("Unpacked scarf",P(39.63f,5.815f,-24.11f),0,true);
            // Actual top is the centre plus half of the 70 mm veneer.
            Drape(P(.22f,.035f,-.38f),10,.43f,.27f,4);
        }
        void Fixtures()
        {
            foreach(int j in new[]{0,1,2}){
                float y=j*5-5;
                Begin("Landing pylon plates "+j,P(47.96f,y,-32.847f));
                // Right-hand wall standoffs leave the original green exit board readable.
                foreach(int s in new[]{-1,1})Pipe(P(.54f*s,1.63f,-.1f),P(.54f*s,1.63f,0),.015f,0);
                Box(Y*1.63f,P(1.32f,.514f,.084f),1,.031f);
                Front(P(0,1.63f,.045f),1.28f,.475f,25+j,180);
            }
        }
    }
}
