using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        // A dropped knit. Lay the torso and bent sleeves on a wrinkled height field.
        void KnitOnFloor()
        {
            Begin("Fitting / turned sleeve",P(-32.08f,5.023f,32.17f),-17,true);
            for(int panel=-1;panel<=1;panel++){
                V Point(float s,float t){
                    float x=.256f*s*(.9f+.08f*Sin(7*t)),z=.294f-.57f*t;
                    if(panel!=0){
                        x=panel*(.204f+.158f*Sin(3*t)+s*(.083f-.032f*t));
                        z=.243f-.479f*t-.066f*s*Cos(PI*t);
                    }
                    float lift=.008f+.029f*Pow(.5f+.5f*Cos(21*s+6*t+2*Sin(11*t)),3);
                    return P(x+.024f*Cos(9*t+s),lift+.016f*(1-s*s)+(panel!=0?.008f:0),z+.029f*Cos(7*s+3*t));
                }
                const int n=20;
                for(int i=0;i<=n;i++)for(int j=0;j<=n;j++){
                    float s=j*2f/n-1,t=i/(float)n;
                    V p=Point(s,t);
                    V normal=V.Cross(Point(s+.002f,t)-p,Point(s,t+.002f)-p).normalized;
                    int k=Vertex(p,normal* (panel==-1?-1:1),9,s*.5f+.5f,t);
                    if(i>0&&j>0){
                        if(panel==-1)Face(k-n-2,k-1,k,k-n-1);
                        else Face(k-n-2,k-n-1,k,k-1);
                    }
                    if(i==n&&j>0)Pipe(Point(s-2f/n,t),p,.004f,8,6);
                }
            }
            for(int i=0;i<22;i++){
                V Rib(float t)=>P(.087f*Sin(t),.059f+.007f*Cos(t*3),.212f+.053f*Cos(t));
                Pipe(Rib(i*PI/11),Rib((i+1)*PI/11),.009f,8,6);
            }
            Top(P(.013f,.065f,.236f),.054f,.028f,19);
        }

        void Details()
        {
            LandedCatch();
            // Freezer door centres are 1067 mm apart. Leave the interactive cone unobstructed.
            for(int bay=-3;bay<3;bay++){
                Begin("Dessert end stock "+bay,P(-3+(bay+.5f)*1.067f,0,31.91f),180);
                for(int shelf=0;shelf<4;shelf++){
                    float y=.48f+.52f*shelf;
                    for(int pile=-1;pile<=1;pile++){
                        int seed=11*(bay+3)+5*shelf+pile+1;
                        if(seed%7==1 || shelf==1 && bay==0 && pile>=0)continue;
                        float x=pile*.278f;
                        float nearest=Mathf.Abs(Mathf.Repeat((bay+.5f)*1.067f-x,.82f)-.41f);
                        if(nearest<.175f){
                            // Move sideways inside this bay, leaving the cone and door stiles clear.
                            float dx=Mathf.Repeat((bay+.5f)*1.067f-x,.82f)-.41f;
                            x-=Mathf.Sign(dx)*(.177f-nearest);
                            if(Mathf.Abs(x)>.405f || Mathf.Abs(x-pile*.278f)>.055f)continue;
                        }
                        int tile=seed%3==0?60:53+(seed%2);
                        V centre=P(x,y,.022f*Sin(seed*4.31f));
                        int count=seed%3+1;
                        if(seed%5==0){
                            int ink=tile==53?8:tile==54?5:4;
                            for(int j=0;j<count;j++){
                                V tub=centre+Y*(.11f*j);
                                Revolve(tub,ink,16,Quaternion.identity,(0,.062f),(.105f,.078f));
                                for(int a=0;a<=10;a++){
                                    float angle=(a-5)*.155f;
                                    V normal=P(Sin(angle),0,-Cos(angle));
                                    int k=Vertex(tub+normal*.0644f+Y*.01f,normal,tile,a*.1f,0);
                                    Vertex(tub+normal*.0776f+Y*.097f,normal,tile,a*.1f,1);
                                    if(a>0)Face(k-2,k-1,k+1,k);
                                }
                                Pipe(tub+Y*.098f,tub+Y*.11f,.083f,11,16);
                            }
                        }else for(int j=0;j<count;j++){
                            V box=centre+P(.009f*Sin(seed+j),.066f+.132f*j,.005f*j);
                            float a=4*Sin(seed*1.771f+j);
                            Box(box,P(.204f,.132f,.154f),tile==60?4:tile==53?8:5,.008f,a);
                            Front(box-Turn(a)*Z*.0776f,.196f,.128f,tile,a);
                            Top(box+.0663f*Y,.196f,.149f,tile,a);
                        }
                    }
                }
            }
            KnitOnFloor();
            // Sparse flecks of lint in the nearest beam. No camera-facing texture or particle simulator.
            Begin("Dust motes",P(0,0,0),0,true,lit,true);
            for(int i=0;i<39;i++){
                V p=P(.632f*Sin(77.3f*i),.693f*Cos(4.4f*i),.557f*Cos(14.9f*i));
                float d=.00135f+.0011f*Sin(391*i);
                Surface(p,Turn(i*33)*X*d,Y*d*1.5f,43);
                Surface(p,Turn(i*33)*X*(-d),Y*d*1.5f,43);
            }
            Flush();root.GetChild(root.childCount-1).gameObject.SetActive(false);
            // Cart rubs on the open side of the grocery plinths.
            foreach(int x in new[]{-8,1,10,19}){
                Begin("Basket strikes "+x,P(x,.022f,-14),0,true,wet);
                for(int i=0;i<14;i++){
                    int side=i%2==0?1:-1;
                    Top(P(side*(1.04f+.09f*Sin(i*4.22f+x)),.0008f*(i%3),3*Sin(1.33f*i+x)),.065f,.275f+i*.019f,55,11*Sin(i));
                }
            }
            Begin("Contact / wheels",P(0,0,0),0,true,wet,true);
            foreach(float x in new[]{-.232f,.232f})foreach(float z in new[]{-.365f,.365f})Top(P(x,.011f,z),.28f,.35f,46);
            Flush();var feet=root.GetChild(root.childCount-1);
            feet.SetParent(root.Find("Rolling cart"),false);

            // Footprints are intentionally limited to the wet route from the wash station.
            Begin("Wash bay / damp soles",P(-20.41f,-4.975f,25.63f),9,true,wet);
            for(int i=0;i<4;i++){
                float side=i%2==0?1:-1;
                Top(P(.117f*side,0,i*.513f),.079f,.078f,48,side*9);
                Top(P(.125f*side,0,i*.513f+.138f),.112f,.156f,48,side*9);
            }
            // Inspection clipboard on the service room side wall.
            Begin("Plant / scheduled readings",P(43,-3.409f,-22.89f),180,true);
            Box(V.zero,P(.263f,.357f,.022f),7,.009f);
            Front(P(0,-.007f,-.013f),.223f,.324f,21);
            Box(P(0,.15f,-.02f),P(.124f,.036f,.02f),0,.008f);
            Run(1,.002f,P(.08f,.15f,-.023f),P(.166f,-.13f,-.042f),P(.158f,-.23f,-.02f),P(.138f,-.064f,-.018f));
            Pipe(P(.138f,-.065f,-.019f),P(.138f,.086f,-.019f),.004f,14);
        }
    }
}
