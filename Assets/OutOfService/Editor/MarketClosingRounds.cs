using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        Material freezerInk;
        void ClosingRounds(Texture2D atlas)
        {
            if(!atlas)throw new InvalidOperationException("Missing freezer print");
            freezerInk=new Material(displayPrint){name="Homeway | cold stock print"};
            freezerInk.SetTexture("_BaseMap",atlas);
            freezerInk.SetColor("_BaseColor",new Color(.735f,.731f,.715f,1));
            freezerInk.SetFloat("_Smoothness",.38f);
            context.AddObjectToAsset("frozenInk",freezerInk);
            for(int k=0;k<4;k++)ColdRack(k);
            Refectory();
            TravelExtras();
            Flush();
        }

        // The second row stops behind the front facings. All of the freezer doors,
        // interactive food and the existing rack stops retain their original clearance.
        void ColdRack(int k)
        {
            float x=-12+9*k;
            for(int side=0;side<2;side++){
                V p=P(x+(side==0?-1.6f:1.6f),.48f,31.704f);
                Begin("Cold / reserve "+k+"."+side,p,180,true,freezerInk);
                for(int level=0;level<4;level++){
                    float step=k==1?.296f:k==3?.33f:.261f;
                    int places=FloorToInt(3.11f/step);
                    for(int i=0;i<places;i++){
                        int seed=level*13+17*side+7*k+31*i;
                        if(seed%7==0 || (side==1 && level==3 && i<3) || (level==1&&k==1&&side==1&&i>=places-3))continue;
                        int style=2*k+((level+side+(i<places/2?0:1))%2);
                        float a=Sin(seed*4.38f)*6;
                        V b=P(step*(i-(places-1)*.5f),level*.52f,.019f*Cos(seed*2.38f));
                        if(k==1||style==7){
                            float h=style==7?.082f:.136f;
                            int stacks=1+seed%(style==7?4:3);
                            for(int r=0;r<stacks;r++)
                                Box(b+P(.007f*Sin(r+seed),h*(r+.5f),.006f*r),P(step-.041f,h,.16f),style,0,a+r);
                        }else{
                            ColdPouch(b,Turn(a),step-.045f,.285f+.033f*Sin(seed*1.7f)+(k==0?.041f:0),style,seed);
                        }
                    }
                }
                Begin("Cold / retainers "+k+"."+side,p,180,true);
                for(int l=0;l<4;l++){
                    V o=P(0,l*.52f,0);
                    // Folded wire rail with bent returns and end clips.
                    Run(13,.004f,o+P(-1.56f,0,-.122f),o+P(-1.56f,.074f,-.122f),o+P(1.56f,.074f,-.122f),o+P(1.56f,0,-.122f));
                    for(int j=-1;j<=1;j++)Box(o+P(j*.78f,.039f,-.122f),P(.012f,.078f,.011f),0);
                }
            }
        }
        void ColdPouch(V b,Q rot,float width,float height,int tile,int seed){
            // Side gussets pinch at a crooked heat seal. Each span owns a continuous
            // portion of the printed face, without mirrored text on the adjacent bag.
            for(int side=0;side<2;side++){
                for(int j=0;j<=6;j++){
                    float v=j switch{0=>0,1=>.07f,2=>.28f,3=>.62f,4=>.83f,5=>.936f,_=>1};
                    float bulge=j switch{0=>.030f,1=>.053f,2=>.079f,3=>.065f,4=>.039f,_=>.002f};
                    for(int i=0;i<=6;i++){
                        float u=i/6f,t=2*u-1,sign=side==0?-1:1;
                        float ridge=Sin(4*t+seed+v*8);
                        float taper=.91f+.09f*v-.074f*Sin(PI*v);
                        float thick=bulge*Pow(Max(0,1-t*t),.6f)*(1+.052f*ridge);
                        float shift=Sin(seed)*.013f*v;
                        float y=v*height+.009f*ridge*v*v+.007f*t*v*Cos(seed);
                        V off=P(t*width*.5f*taper+shift,y,sign*thick+v*.017f);
                        V normal=P(t*bulge*11,(v-.46f)*.8f+ridge*.09f,sign).normalized;
                        int a=Vertex(b+rot*off,rot*normal,tile,side==0?u:1-u,v);
                        if(j>0 && i>0){if(side==0)Face(a-8,a-1,a,a-7);else Face(a-8,a-7,a,a-1);}
                    }
                }
            }
        }

        void Refectory(){
            // The rear bar looks into the room (+Z). Keep the trays and their place settings free.
            V bar=P(-15.46f,-4.1455f,-2.56f);
            Begin("Refectory / steel cutlery bar",bar,180,true);
            Box(P(0,.013f,0),P(.562f,.026f,.184f),0,.007f);
            Box(P(0,.031f,0),P(.548f,.012f,.174f),1,.004f);
            for(int k=0;k<3;k++){
                V centre=P(.16f*(k-1),.037f,0);
                Revolve(centre,13,20,Q.identity,(0,.052f),(.115f,.062f),(.123f,.065f),(.126f,.06f),(.12f,.057f),(.076f,.052f));
                Pipe(centre+.074f*Y,centre+.077f*Y,.053f,8,14);
                for(int i=0;i<11-k*3;i++){
                    float a=i*2.4f;
                    V lean=P(Sin(a),0,Cos(a))*Sqrt((i+1f)/11);
                    V tip=centre+lean*.069f+Y*(.225f+.024f*Sin(a*4)+k*.009f);
                    Pipe(centre+.078f*Y+lean*.031f,tip,k==2?.0045f:.0036f,k==0?33:13,6);
                    if(k==2)Revolve(tip,13,10,Turn(14*i),(0,.005f),(.018f,.016f),(.039f,.014f),(.046f,.001f));
                }
            }
            V trays=P(-19.68f,-4.1455f,-2.49f);
            Begin("Refectory / nested trays",trays,180,true);
            for(int i=0;i<6;i++){
                V a=P(.004f*Sin(i),i*.012f,.005f*Cos(i));
                Box(a+Y*.009f,P(.424f,.018f,.296f),i%3==2?8:5,.008f,i-3);
                Box(a+Y*.0185f,P(.396f,.002f,.265f),1,0,i-3);
            }
            V ticket=P(-13.05f,-4.2305f,2.03f);
            Begin("Refectory / pager",ticket,-67,true);
            Revolve(V.zero,8,24,Q.identity,(0,.058f),(.01f,.065f),(.03f,.063f),(.035f,.052f),(.036f,.001f));
            Revolve(V.zero,4,24,Q.identity,(.011f,.0652f),(.017f,.0652f));
            Top(Y*.037f,.068f,.068f,16);
            Begin("Refectory / thermal slip",ticket,-67,true,freezerInk);
            Top(P(.086f,.001f,-.04f),.075f,.158f,13,-14);

            // Slatted end returns on the seating panel. Don't span the glazed partition above.
            V back=P(-16.2f,-3.37f,-2.831f);
            Begin("Refectory / oak edge returns",back,180,true);
            foreach(int side in new[]{-1,1}){
                Box(P(3.79f*side,0,-.016f),P(1.112f,1.166f,.029f),8);
                for(int k=-8;k<=8;k++)
                    Box(P(3.79f*side+.065f*k,0,-.041f),P(.048f,1.166f,.03f),k%3==0?7:12,.003f);
            }
            Box(P(0,.588f,-.018f),P(8.728f,.041f,.071f),12);
            Box(P(0,.55f,-.015f),P(8.711f,.014f,.027f),0);
            Box(P(3.74f,.039f,-.086f),P(.58f,.505f,.059f),1,.007f);
            Begin("Refectory / tray notice",back,180,true,freezerInk);
            Front(P(3.74f,.039f,-.116f),.545f,.475f,12);
            V pay=P(25.16f,6.28f,34.632f);
            Begin("Break card / tap reader",pay,0,true);
            Box(P(0,0,-.02f),P(.165f,.258f,.043f),1,.012f);
            Box(P(0,-.075f,-.043f),P(.12f,.011f,.014f),0,.004f);
            for(int i=-1;i<=1;i++)Box(P(.039f*i,-.1f,-.042f),P(.029f,.013f,.009f),i==0?4:5,.003f);
            for(int i=0;i<6;i++)Box(P(0,.156f+i*.011f,-.004f),P(.09f,.005f,.008f),8);
            Begin("Break card / status",pay,0,true,freezerInk);
            Front(P(0,.021f,-.042f),.142f,.153f,14);
        }
        void TravelExtras(){
            // Merchandise in the open bays between the existing leather goods.
            for(int i=0;i<3;i++){
                V p=P(48.784f,i==1?7.1775f:6.2275f,i==0?22.19f:i==1?20.821f:18.956f);
                Begin("Travel / neck roll "+i,p,90+i*11,true);
                int tile=i==0?9:i==1?10:11;
                for(int s=0;s<=26;s++){
                    float t=s/26f,a=(t-.5f)*PI*1.56f;
                    float f=Min(1,Min(t,1-t)*13);
                    float r=.055f*Sqrt(Max(.0005f,1-(1-f)*(1-f)));
                    V outwards=P(Sin(a),0,Cos(a));
                    V c=P(.115f*Sin(a),.053f,.104f*Cos(a));
                    for(int j=0;j<=12;j++){
                        float angle=j*PI/6;
                        V n=Cos(angle)*outwards+Y*Sin(angle);
                        float pinch=.0025f*Sin(6*a+angle)*Cos(angle);
                        int u=Vertex(c+n*(r+pinch),n,tile,t,j/12f);
                        if(j*s>0)Face(u-14,u-1,u,u-13);
                    }
                    if(s>1 && s<26){
                        float b=a-PI*1.56f/26;
                        Pipe(P(.17f*Sin(b),.054f,.159f*Cos(b)),P(.17f*Sin(a),.054f,.159f*Cos(a)),.0017f,8,5);
                    }
                }
                Run(8,.003f,P(-.085f,.046f,-.082f),P(.003f,.022f,-.125f),P(.085f,.046f,-.082f));
                Box(P(.003f,.025f,-.125f),P(.028f,.017f,.011f),1,.004f);
            }
            // Folded webbing and a metal keeper. A pair of colourways on a short riser.
            V a0=P(48.747f,5.1675f,22.19f);
            Begin("Travel / woven belts",a0,90,true);
            Box(P(0,.044f,0),P(.47f,.088f,.30f),33,.01f);
            for(int j=0;j<3;j++){
                V b=P(.139f*(j-1),.088f,.012f*Sin(1+j));
                int tile=j==0?4:j==1?5:8;
                for(int k=0;k<=j;k++){
                    V c=b+Y*.054f*k;
                    Revolve(c,tile,24,Q.identity,(0,.059f),(.051f,.059f),(.054f,.052f),(.054f,.018f),(0,.018f));
                    for(int l=0;l<3;l++)
                        Revolve(c,7,18,Q.identity,(.0543f,.028f+.009f*l),(.0543f,.029f+.009f*l));
                    Box(c+P(0,.026f,-.058f),P(.047f,.045f,.012f),1,.004f);
                    Box(c+P(0,.026f,-.065f),P(.03f,.029f,.004f),13,.001f);
                    Box(c+P(0,.026f,-.068f),P(.024f,.016f,.003f),8);
                }
            }
        }
    }
}
