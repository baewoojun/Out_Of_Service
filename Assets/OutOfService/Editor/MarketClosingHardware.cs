using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        // Cell 30 packs retail stickers at nine independent crop windows.
        void GoodsCard(V c,float w,float h,int kind,float a=0){
            V x=Turn(a)*X*(.5f*w),y=Y*(.5f*h),n=Turn(a)*-Z;
            int U(int side,int top)=>Vertex(c+x*side+y*top,n,30,
                (kind%3+.5f+.468f*side)/3,(2-kind/3+.5f+.468f*top)/3);
            Face(U(-1,-1),U(-1,1),U(1,1),U(1,-1));
        }

        void UtilityCase(V p,int color,float length,int kind){
            float w=length*.5f,b=length*.343f;
            Box(p+Y*.105f,P(length,.206f,b*2),color,.024f);
            Box(p+Y*.178f,P(length+.01f,.016f,b*2+.01f),1,.006f);
            foreach(float s in new[]{-1f,1f}){
                Box(p+P(w*s*.64f,.158f,-b-.006f),P(.05f,.069f,.021f),7,.007f);
                Box(p+P(w*s*.79f,.082f,-b-.004f),P(.017f,.112f,.012f),1,.004f);
            }
            GoodsCard(p+P(0,.097f,-b-.001f),.154f,.103f,kind);
            Run(1,.012f,p+P(-.086f,.203f,0),p+P(-.074f,.248f,0),
                p+P(.074f,.248f,0),p+P(.086f,.203f,0));
        }

        void LampDemo(V p,int variant){
            Revolve(p,1,22,Q.identity,(0,.084f),(.011f,.087f),(.02f,.074f),(.026f,0));
            Revolve(p,variant==0?6:7,16,Q.identity,(.019f,.058f),(.035f,.048f),(.048f,.024f),(.081f,.024f));
            Revolve(p,2,22,Q.identity,(.075f,.021f),(.103f,.032f),(.127f,.047f),(.153f,.054f),
                (.173f,.05f),(.19f,.036f),(.201f,.012f),(.202f,0));
            for(int i=0;i<4;i++)
                Revolve(p+Y*(.067f+.006f*i),0,14,Q.identity,(0,.025f),(.004f,.025f));
        }

        void Extension(V c,int color,int kind){
            Box(c,P(.185f,.447f,.019f),color,.009f);
            GoodsCard(c+P(0,.153f,-.0102f),.174f,.128f,kind);
            if(kind==2){
                Box(c+P(-.029f,-.061f,-.039f),P(.085f,.282f,.061f),2,.021f);
                for(int i=-1;i<2;i++){
                    V p=c+P(-.029f,-.077f+i*.075f,-.071f);
                    Pipe(p,p-.006f*Z,.029f,0,16);
                    foreach(int s in new[]{-1,1}){
                        V pin=p+P(s*.009f,s*.006f,-.006f);
                        Pipe(pin,pin-Z*.002f,.0045f,1);
                    }
                }
                Box(c+P(-.029f,.034f,-.073f),P(.036f,.023f,.012f),4,.004f);
                for(int t=0;t<3;t++){
                    V path(float a)=>c+P(.045f+.021f*Sin(a),-.063f+.12f*Cos(a),-.026f-t*.009f);
                    for(int j=0;j<18;j++)Pipe(path(j*PI/9),path((j+1)*PI/9),.0047f,2,5);
                }
                Box(c+P(.045f,-.078f,-.038f),P(.062f,.011f,.037f),1,.004f);
            }
            else{
                for(int i=0;i<4;i++){
                    V p=c+P(0,.037f-.066f*i,-.024f);
                    Box(p,P(.13f,.046f,.028f),i%2==0?2:1,.011f);
                    Box(p+P(0,0,-.016f),P(.037f,.027f,.008f),0,.003f);
                }
            }
            Run(0,.005f,c+P(0,.185f,.07f),c+P(0,.243f,.066f),c+P(0,.243f,-.02f),c+P(0,.204f,-.022f));
        }

        // Pegboard cards sit behind the existing demonstration samples.
        // Each pack has a folded hang tab and a steel return into the perforations.
        void ToolCard(V v,int type,int seed){
            int panel=type==4?8:type==7?4:5;
            Box(v,P(.223f,.316f,.008f),panel,.0035f);
            GoodsCard(v+P(0,.073f,-.0045f),.206f,.113f,type);
            Run(0,.004f,v+P(0,.152f,.092f),v+P(0,.148f,-.026f),v+P(0,.164f,-.025f));
            if(type==4){
                V c=v+P(0,-.069f,-.041f);
                Box(c,P(.149f,.131f,.074f),7,.029f);
                Pipe(c-Z*.032f,c-Z*.045f,.054f,1,18);
                Pipe(c-Z*.044f,c-Z*.047f,.041f,3,18);
                Box(c+P(.042f,-.059f,-.011f),P(.096f,.014f,.067f),0,.006f);
                Box(c+P(.087f,-.048f,-.013f),P(.009f,.032f,.055f),0,.004f);
            }
            else if(type==7){
                int tape=seed%2==0?6:1;
                var q=Q.FromToRotation(Y,-Z);
                V c=v+P(0,-.069f,-.006f);
                Revolve(c,tape,22,q,(0,.069f),(.052f,.069f),(.055f,.065f),(.055f,.043f),(.05f,.039f),(0,.039f));
                Revolve(c,3,20,q,(.052f,.044f),(.056f,.044f),(.056f,.038f),(0,.038f));
            }
            else{
                Box(v+P(0,-.072f,-.038f),P(.196f,.147f,.063f),1,.01f);
                for(int j=0;j<2;j++)for(int i=0;i<4;i++)
                    Box(v+P(-.069f+.046f*i,-.105f+.066f*j,-.072f),P(.038f,.053f,.011f),
                        j==0?0:seed%2==0?8:7,.004f);
            }
        }
        void WorkshopStock(int section,int side,V origin){
            Shelf($"1F tools / retail hooks {section} {side}",origin,-90*side,true);
            for(int bay=0;bay<4;bay++){
                float cx=-2.58f+1.72f*bay;
                int style=section==0 ? (bay==0 || bay==3?4:7) : (bay==2?7:3);
                int count=(side>0?bay:3-bay)%3+2;
                for(int i=0;i<count;i++){
                    float x=cx+(i-(count-1)*.5f)*.298f;
                    float y=1.919f-.091f*((bay+section)%2);
                    ToolCard(P(x,y,-.089f),style,bay+i);
                }
                if(section==0 && bay%2==0){
                    for(int i=0;i<3;i++)ToolCard(P(cx-.309f+.313f*i,1.526f,-.088f),3,2+i);
                }
            }
        }
        void HardwareWall(){
            // Two sided pegboards. Cross supports fix to the upright, just inside
            // the plinth on both sides so a moving player cannot catch the display.
            float[] xs={32,39,46,32,42.6f,46};
            int[] tags={4,3,7,1,6,5};
            for(int section=0;section<xs.Length;section++)for(int side=-1;side<=1;side+=2){
                float z=section<3?-20:-10;
                V origin=P(xs[section]+side*.111f,0,z);
                Shelf($"1F tools {section} side {side}",origin,-90*side,false);
                foreach(int end in new[]{-1,1}){
                    Box(P(3.481f*end,1.4f,-.038f),P(.041f,1.92f,.078f),0,.009f);
                    Box(P(3.477f*end,.546f,-.352f),P(.069f,.091f,.678f),1,.008f);
                }
                Box(P(0,.485f,-.741f),P(7.237f,.048f,.02f),1,.006f);
                Box(P(0,2.267f,-.042f),P(6.983f,.134f,.078f),section==3?5:section==4?9:4,.011f);
                for(int i=0;i<4;i++){
                    float c=-2.58f+1.72f*i;
                    GoodsCard(P(c,2.267f,-.082f),.242f,.127f,tags[section]);
                }
                // The former electrical aisle had a single row of sample tabs
                // and no support between its hooks and the bottom kickboard.
                if(section==3){
                    Box(P(0,1.167f,-.269f),P(6.826f,.042f,.539f),2,.009f);
                    Box(P(0,1.151f,-.543f),P(6.837f,.081f,.019f),5,.005f);
                    for(int i=0;i<5;i++){
                        float x=-3.29f+i*1.645f;
                        Run(0,.014f,P(x,.886f,0),P(x,1.133f,-.457f),P(x,1.145f,0));
                    }
                    for(int i=0;i<10;i++){
                        float x=-3.05f+i*.673f;
                        if((i+side+2)%5!=0)Extension(P(x,1.768f,-.087f),i%3==0?5:8,(i+side+3)%3==0?8:2);
                        if(i%3==0)LampDemo(P(x,1.188f,-.345f),i%2);
                        else for(int k=0;k<2+(i%2);k++){
                            if(k==1&&i==5)continue;
                            CounterBox(P(x-.171f+.158f*k,1.188f,-.359f+.023f*Cos(i*7+k)),5*Cos(i+k),.141f,.215f,.136f,
                                i%3==1?5:8,101);
                        }
                        if(i%2==0)GoodsCard(P(x,1.152f,-.555f),.126f,.068f,1);
                    }
                }
                // Separate the small stock from the rack so distance culling keeps the structure.
                if(section<2)WorkshopStock(section,side,origin);
                if(section==4)continue;
                Shelf($"1F spares {section} side {side}",origin,-90*side,true);
                for(int i=0;i<8;i++){
                    int code=section*13+side*3+i+12;
                    if(code%7==0 || code%8==1)continue;
                    float x=-2.94f+.834f*i;
                    if(section<=1 && code%3!=1)
                        UtilityCase(P(x,.501f,-.394f),code%2==1?8:1,.41f+.035f*(i%3),3);
                    else for(int k=0;k<2+code%2;k++){
                        int t=section==3?2:tags[section];
                        CounterBox(P(x-.205f+k*.203f,.501f,-.449f+.056f*Sin(code+k)),5*Sin(i*3+k),.184f,.22f+.041f*(code%3),
                            .248f,code%3==1?8:code%2==1?4:5,t+100);
                    }
                }
            }
            // Suspend the moved meat fascia clear of the 1F column at x=-40.
            Shelf("1F meat fascia rails",P(-42,3.27f,29.24f),0,false);
            foreach(float x in new[]{-3.15f,0,3.15f}){
                Box(P(x,.817f,0),P(.032f,1.025f,.032f),0);
                Box(P(x,.31f,0),P(.18f,.026f,.138f),1);
                Box(P(x,.277f,-.241f),P(.042f,.05f,.488f),1);
                Box(P(x,.35f,-.465f),P(.049f,.117f,.044f),1);
            }
        }
    }
}
