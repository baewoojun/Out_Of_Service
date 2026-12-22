using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        Material enamel,shell;
        void ConcourseMarkers(Texture2D atlas)
        {
            if(!atlas)throw new InvalidOperationException("Missing enamel artwork");
            enamel=new Material(displayPrint){name="Homeway | baked enamel bands"};
            enamel.SetTexture("_BaseMap",atlas);
            enamel.SetColor("_BaseColor",new Color(.75f,.742f,.715f,1));
            enamel.SetFloat("_Smoothness",.27f);
            context.AddObjectToAsset("enamel",enamel);
            shell=new Material(enamel){name="Homeway | shellstock"};
            shell.SetFloat("_Smoothness",.67f);
            shell.SetFloat("_Metallic",.08f);
            context.AddObjectToAsset("shell",shell);
            // Selected clear intersections in V7, excluding the shop cornices,
            // aisle endcaps, freezer header and the glass stair enclosure.
            foreach(int level in new[]{-1,0,1}){
                foreach(int z in new[]{-30,-10,10,30}){
                    if(level==0 && z==30)continue;
                    string id=level+"."+z;
                    V p=P(0,level*5+2.48f,z);
                    Begin("Arcade / collar "+id,p,0,false);
                    Box(V.zero,P(.82f,.616f,.82f),8);
                    for(int s=-1;s<=1;s+=2)
                        Box(Y*s*.31f,P(.831f,.016f,.831f),13);
                    for(int i=0;i<4;i++){
                        Q rot=Turn(90*i);
                        foreach(int j in new[]{-1,1})
                            Pipe(rot*P(.364f*j,-.256f,-.41f),rot*P(.364f*j,-.256f,-.415f),.009f,13,6);
                    }
                    Begin("Arcade / level "+id,p,0,false,enamel);
                    for(int i=0;i<4;i++)Front(Turn(90*i)*P(0,0,-.411f),.807f,.604f,
                        level+1+(i%2==1 && Abs(z)==30?4:0),90*i);
                }
            }
            Shellfish();
            Flush();
        }
        void Shellfish()
        {
            // The middle well already has sealed salmon cuts. Rest the perforated
            // fishmonger's trays only on the unused ice between the two outer dividers.
            for(int side=0;side<2;side++){
                V origin=side==0?P(-25.765f,.745f,28.304f):P(-22.505f,.745f,28.34f);
                float yaw=side==0?-8:6;
                string id=side==0?"scallops":"mussels";
                Begin("Market catch / sieve "+id,origin,yaw,true);
                Box(P(0,.004f,0),P(.928f,.026f,.47f),8,.009f);
                foreach(int s in new[]{-1,1}){
                    Box(P(.458f*s,.038f,0),P(.015f,.078f,.48f),0,.005f);
                    Box(P(0,.027f,s*.237f),P(.916f,.054f,.012f),5);
                    Pipe(P(-.46f,.075f,s*.24f),P(.46f,.075f,s*.24f),.008f,13,8);
                    Pipe(P(.459f*s,.075f,-.24f),P(.459f*s,.075f,.24f),.008f,13,8);
                    for(int j=-11;j<=11;j++){
                        Box(P(j*.038f,.032f,s*.2435f),P(.022f,.015f,.002f),1);
                        Box(P(j*.038f,.064f,s*.24f),P(.003f,.022f,.003f),0);
                    }
                }
                V stand=P(.33f,.202f,.165f);
                Pipe(stand-Y*.192f,stand,.007f,0);
                Box(stand,P(.234f,.125f,.012f),8,.005f);
                Begin("Market catch / origin "+id,origin,yaw,true,enamel);
                Front(stand-.0066f*Z,.227f,.118f,8+side);
                Begin("Market catch / iced "+id,origin,yaw,true,shell);
                int rows=side==0?4:6,cols=side==0?7:10;
                for(int k=0;k<rows;k++)for(int j=0;j<cols;j++){
                    int seed=31*k+13*j;
                    if(seed%13==8 || (k==rows-1 && j>=cols-2))continue;
                    float x=((j+.5f)/cols-.5f)*.854f+.008f*Cos(seed);
                    float z=((k+.5f)/rows-.5f)*.374f+.006f*Sin(seed);
                    var point=P(x,.019f+.005f*Abs(Sin(seed)),z);
                    if(side==0)FanShell(point,seed);
                    else BlueMussel(point,seed);
                }
            }
        }

        void FanShell(V p,int seed)
        {
            float radius=.093f+.009f*Cos(seed*1.27f);
            var q=Turn(seed*143f);
            // Scalloped edge, fan ribs radiating from the hinge, and a thickened lip.
            for(int j=0;j<=6;j++)for(int i=0;i<=26;i++){
                float t=j/6f, a=(i-13)*.077f;
                float rib=i%2==0?.0023f:-.0011f;
                float span=.008f+t*(radius+rib-.019f*a*a);
                float lift=.023f*Sin(PI*t)*Cos(a*1.45f)+rib*t+.013f*t;
                V local=P(span*Sin(a)*.87f,lift,span*Cos(a)-.048f);
                int v=Vertex(p+q*local,q*P(a*.6f+(i%2==0?.12f:-.12f),1,t-.51f).normalized,12+(seed&1),i/26f,t);
                if(i*j>0)Face(v-28,v-1,v,v-27);
            }
        }

        void BlueMussel(V p,int seed)
        {
            Q rot=Turn(18+55*Sin(seed*.44f));
            float length=.084f+.012f*Cos(seed);
            for(int z=0;z<=7;z++){
                float t=z/7f,k=Pow(Sin(PI*Clamp(t,.003f,.997f)),.61f)*(.67f+.55f*t);
                for(int j=0;j<=10;j++){
                    float a=2*PI*j/10;
                    var local=P(k*.027f*Cos(a)+t*t*.009f,.017f+.018f*k*Sin(a),length*(t-.5f));
                    int u=Vertex(p+rot*local,rot*P(Cos(a),Sin(a),t-.54f).normalized,14+(seed&1),j*.1f,t);
                    if(j*z>0)Face(u-12,u-11,u,u-1);
                }
            }
        }
    }
}
