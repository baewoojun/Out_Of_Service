using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        // Coordinates are the mounting surfaces in V7. Negative local Z faces customers.
        // Frames and the print slot have separate finishes. No emissive planes or new lights.
        void Notice(string name,V wall,float angle,int tile,float width,int frame,int count=1,float spacing=0)
        {
            float h=width*.5f, rim=Clamp(width*.014f,.009f,.031f);
            float center(int j)=>(j-(count-1)*.5f)*spacing;
            Begin(name+" / cases",wall,angle);
            for(int j=0;j<count;j++){
                float x=center(j);
                Box(P(x,0,-.024f),P(width,h,.052f),frame,rim*.56f);
                Box(P(x,0,-.053f),P(width-rim,h-rim,.012f),1,.004f);
                foreach(int side in new[]{-1,1}){
                    Box(P(x,side*(h-rim)*.5f,-.056f),P(width,rim,.02f),frame,.004f);
                    Box(P(x+side*(width-rim)*.5f,0,-.056f),P(rim,h-2*rim,.02f),frame,.004f);
                }
            }
            Begin(name+" / printed inserts",wall,angle,false,displayPrint);
            for(int j=0;j<count;j++) Front(P(center(j),0,-.0605f),width-2*rim-.005f,h-2*rim-.005f,tile+j);
        }

        void DepartmentDisplays()
        {
            Notice("Food court / lunch specials",P(-23.439f,-2.82f,1.83f),-90,0,2.46f,7,2,2.54f);
            Begin("Food court / oak menu rail",P(-23.439f,-2.82f,1.83f),-90);
            Box(P(0,-.682f,-.064f),P(5.36f,.134f,.134f),12,.012f);
            Box(P(0,-.619f,-.127f),P(5.39f,.054f,.022f),7,.006f);
            for(int i=-2;i<=2;i++){
                float x=1.13f*i;
                Box(P(x,-.802f,-.025f),P(.044f,.175f,.052f),40,.006f);
                Pipe(P(x,-.875f,-.034f),P(x,-.733f,-.11f),.012f,0);
            }
            // Ceramic glazed cruets stand on the actual communal table, between the existing trays.
            Begin("Food court / shared condiments",P(-16.21f,-4.209f,1.532f),-7,true);
            Box(P(0,.006f,0),P(.284f,.012f,.143f),7,.005f);
            foreach(int side in new[]{-1,1}){
                Box(P(0,.017f,.066f*side),P(.282f,.021f,.01f),12,.004f);
                V a=P(.062f*side,.012f,0);
                Revolve(a,side<0?5:2,18,Q.identity,(0,.036f),(.006f,.04f),(.078f,.036f),
                    (.09f,.03f),(.098f,.018f),(.11f,.016f));
                Pipe(a+Y*.11f,a+Y*.122f,.022f,side<0?1:4,16);
                Pipe(a+Y*.112f,a+P(.036f*side,.121f,0),.006f,13);
            }

            // The original three cafe title strips are the backing for removable priced menu cards.
            Notice("Cafe / order board",P(-18.10f,-2.65f,-22.643f),180,2,1.735f,7,3,2f);
            Begin("Cafe / sign brackets",P(-18.10f,-2.65f,-22.643f),180);
            foreach(float x in new[]{-2f,0,2f})
                foreach(int side in new[]{-1,1}){
                    Box(P(x+.67f*side,0,.104f),P(.049f,.735f,.214f),40,.009f);
                    Pipe(P(x+.67f*side,.317f,.20f),P(x+.67f*side,.317f,-.006f),.013f,13);
                }
            Begin("Cafe / ceramics awaiting rinse",P(-21.9f,-4.008f,-18.10f),-90,true);
            for(int j=0;j<3;j++){
                float x=new[]{-.759f,-.532f,.427f}[j];
                V a=P(x,.001f,.06f*Sin(j*2.5f));
                for(int k=0;k<(j==2?4:1);k++)
                    Revolve(a+Y*(.015f*k),3,22,Q.identity,(0,.044f),(.002f,.054f),(.015f,.09f),(.021f,.092f),
                            (.023f,.089f),(.01f,.053f),(.01f,.0001f));
                if(j==2)continue;
                var cup=a+Y*.0105f;
                Revolve(cup,11,22,Q.identity,(0,.027f),(.003f,.031f),(.014f,.038f),(.056f,.044f),(.078f,.044f),(.08f,.042f),
                        (.077f,.04f),(.028f,.035f),(.012f,.023f),(.011f,.0001f));
                var q=Turn(j==0?130:-35);
                Run(11,.006f,cup+q*P(.041f,.063f,0),cup+q*P(.067f,.063f,0),cup+q*P(.071f,.055f,0),
                    cup+q*P(.067f,.035f,0),cup+q*P(.039f,.024f,0));
                Pipe(cup+Y*.017f,cup+Y*.018f,.026f,62,18);
            }

            Notice("B1 storage / receiving",P(-47.91f,-2.58f,-16),-90,5,2.24f,40);
            Begin("B1 storage / impact rail",P(-47.91f,-5,-16),-90);
            foreach(float y in new[]{.38f,.81f}){
                Box(P(0,y,-.053f),P(6.24f,.155f,.11f),1,.021f);
                for(int i=-3;i<=3;i++){
                    Box(P(i*.935f,y,-.11f),P(.26f,.101f,.012f),14,.005f);
                    foreach(int side in new[]{-1,1})
                        Pipe(P(i*.935f+side*.18f,y,-.108f),P(i*.935f+side*.18f,y,-.12f),.017f,0);
                }
            }

            Notice("Fish market / preparation",P(-29.34f,1.69f,31.845f),0,6,1.94f,0);
            Begin("Fish market / washdown hooks",P(-26.97f,1.991f,31.845f),0,true);
            Box(P(0,0,-.027f),P(1.603f,.066f,.058f),0,.009f);
            foreach(int i in new[]{-2,-1,0,1,2}){
                float x=.326f*i;
                Run(13,.008f,P(x,.004f,-.044f),P(x,-.021f,-.119f),P(x,.016f,-.131f));
                if(i==0||i==2)continue;
                float length=i<0?.246f:.31f;
                V c=P(x+.016f*Sin(i),-length,-.084f);
                Pipe(P(x,-.043f,-.089f),c,.014f,13);
                Run(0,.004f,P(x-.01f,-.045f,-.089f),P(x-.014f,0,-.089f),P(x,.005f,-.089f),
                    P(x+.014f,0,-.089f),P(x+.01f,-.045f,-.089f));
                // Hanging stainless rinsing strainers with an open wire basket.
                c-=.115f*Y;
                V Ring(float t,float radius,float depth)=>c+P(Sin(t)*radius,Cos(t)*radius,depth);
                for(int j=0;j<16;j++){
                    float a=2*PI*j/16,b=2*PI*(j+1)/16;
                    Pipe(Ring(a,.12f,0),Ring(b,.12f,0),.004f,13,5);
                    Pipe(Ring(a,.082f,.046f),Ring(b,.082f,.046f),.002f,0,5);
                    Run(13,.0016f,Ring(a,.12f,0),Ring(a,.082f,.046f),c+.062f*Z);
                }
            }
            Notice("Kids / size guide",P(-49.14f,6.46f,20),-90,7,.58f,7);
            Shelf("Kids / caps and day packs",P(-48.8f,7.37f,20),-90);
            Hat(P(-2.257f,0,-.056f),-21,9,3);
            DayBag(P(2.30f,0,.051f),-12,9,.313f,.289f,4);
            Hat(P(1.38f,0,-.14f),16,11,1);
            Shelf("Kids / folded weekend sets",P(-48.75f,5.30f,20),-90);
            for(int j=0;j<3;j++)
                Soft(P(-.276f,.055f*j,-.052f),Sin(j*1.57f)*4,P(.347f,.067f,.282f),new[]{8,10,11}[j],7+j);
            DayBag(P(.269f,0,.023f),13,8,.315f,.34f,3);
        }
    }
}
