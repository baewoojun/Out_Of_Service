using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        // All coordinates are pinned to the two staff counters, tabletops, bench and noticeboard.
        // No runtime objects, colliders, or changes to the two working locker doors.
        void StaffBreak(Texture2D paper,Material fabric)
        {
            if(!paper)throw new InvalidOperationException("Missing Homeway staff stationery");
            var ink=new Material(displayPrint){name="Homeway | handover and canteen print"};
            ink.SetTexture("_BaseMap",paper);
            ink.SetColor("_BaseColor",new Color(.78f,.77f,.75f,1));
            context.AddObjectToAsset("shiftPaper",ink);
            shiftPaper=ink;
            StaffKitchen(ink);
            StaffNotice(ink);
            StaffSupper(ink);
            StaffBench(ink,fabric);
        }

        Material shiftPaper;

        void StaffKitchen(Material ink)
        {
            V p=P(22.4f,5.875f,43.35f);
            Begin("Break / kitchenette",p);
            // Double outlet was hanging in the air off the back edge. Face the
            // riser towards the tables, with the existing socket proud of it.
            Box(P(0,.236f,.322f),P(3.132f,.472f,.019f),5,.006f);
            Box(P(0,.476f,.315f),P(3.144f,.013f,.034f),13,.004f);
            Box(P(0,.019f,.30f),P(3.118f,.038f,.027f),0,.005f);
            for(int i=-1;i<=1;i++)
                Box(P(i*1.04f,.235f,.311f),P(.009f,.465f,.004f),0);
            foreach(float x in new[]{-1.28f,-.148f}){
                if(x> -1)Box(P(x,.355f,.303f),P(.1f,.16f,.020f),3,.005f);
                foreach(float y in new[]{.325f,.384f}){
                    Pipe(P(x,y,.294f),P(x,y,.288f),.023f,2,16);
                    foreach(int s in new[]{-1,1})
                        Pipe(P(x+s*.009f,y,.288f),P(x+s*.009f,y,.286f),.003f,1);
                }
                Pipe(P(x,.325f,.289f),P(x,.325f,.256f),.019f,1,12);
            }
            Run(1,.0036f,P(-.148f,.325f,.26f),P(-.147f,.318f,.246f),P(-.158f,.25f,.232f),
                P(-.18f,.062f,.209f),P(-.213f,.006f,.177f),P(-.278f,.006f,.152f),P(-.358f,.014f,.069f));
            // Appliance feet, rear anti-slip rail and a washable ribbed drip tray.
            foreach(int s in new[]{-1,1})foreach(int k in new[]{-1,1}){
                V b=P(-.90f+.217f*s,0,-.01f+.146f*k);
                Pipe(b,b+Y*.012f,.016f,1);
            }
            Box(P(.43f,.0033f,-.096f),P(.562f,.0067f,.287f),5,.003f);
            Box(P(1.05f,.0025f,.04f),P(.263f,.005f,.20f),7,.002f);
            for(int i=-9;i<=9;i++){
                if(Abs(i-5)<3||Abs(i+5)<3)continue;
                Box(P(.43f+i*.028f,.0073f,-.096f),P(.004f,.002f,.263f),5);
            }
            // Kettle with hollow spout, lid release, handle, level gauge and corded base.
            V a=P(-.34f,0,-.038f);
            Revolve(a,1,24,Q.identity,(0,0),(0,.095f),(.004f,.101f),(.019f,.098f),(.021f,0));
            Revolve(a,13,24,Q.identity,(.018f,.074f),(.027f,.091f),(.048f,.095f),(.142f,.088f),
                (.178f,.081f),(.221f,.069f),(.222f,0));
            Revolve(a,1,24,Q.identity,(.212f,.071f),(.226f,.073f),(.236f,.047f),(.236f,0));
            Pipe(a+Y*.233f,a+Y*.251f,.019f,8,14);
            Run(1,.013f,a+P(.057f,.204f,0),a+P(.119f,.209f,0),a+P(.139f,.197f,0),
                a+P(.146f,.16f,0),a+P(.136f,.078f,0),a+P(.117f,.051f,0),a+P(.085f,.049f,0));
            var tip=a+P(-.119f,.221f,0);
            var q=Q.FromToRotation(Y,P(-.78f,1,0));
            Revolve(tip,0,16,q,(-.085f,.038f),(-.031f,.024f),(-.003f,.022f),(0,.021f),
                (0,.018f),(-.007f,.017f),(-.037f,.019f));
            Pipe(tip-q*Y*.032f,tip-q*Y*.026f,.019f,1,16);
            Box(a+P(0,.111f,-.089f),P(.024f,.11f,.012f),1,.005f);
            for(int i=0;i<6;i++)Front(a+P(-.003f,.081f+i*.013f,-.0956f),i%2==0?.014f:.008f,.002f,3);
            Box(a+P(.094f,.027f,-.013f),P(.032f,.01f,.021f),4,.004f);

            // Bridge the five loose bar pulls to their doors and the pull on the oven.
            // Keep narrow fittings out of the flashlight shadow map.
            Begin("Break / pull sockets",p,0,true);
            for(int i=-2;i<=2;i++)foreach(int side in new[]{-1,1}){
                V pin=P(i*.62f+side*.087f,-.175f,-.349f);
                Pipe(pin,pin+Z*.035f,.0058f,0);
                Pipe(pin+Z*.030f,pin+Z*.035f,.011f,1);
            }
            foreach(int side in new[]{-1,1}){
                V pin=P(-.795f,.16f+side*.061f,-.231f);
                Pipe(pin,pin+Z*.022f,.007f,0);
            }
            Begin("Break / pantry",p,0,true);
            // Tea, paper cups and open coffee stick carton.
            foreach(float x in new[]{.16f,.36f,.56f}){
                V c=P(x,0,.178f);
                Revolve(c,x<.24f?5:x<.5f?7:11,16,Q.identity,(0,.049f),(.01f,.055f),(.132f,.055f),
                    (.148f,.048f),(.153f,.04f));
                Pipe(c+Y*.15f,c+Y*.168f,.053f,12,16);
                Front(c+P(0,.087f,-.0555f),.045f,.076f,3);
            }
            foreach(int count in new[]{7,11}){
                V c=P(count==7?1.26f:1.38f,0,-.062f);
                Revolve(c,11,16,Q.identity,(0,.029f),(.005f,.031f),(.09f,.042f),(.092f,.04f),(.092f,0));
                for(int i=0;i<count;i++)
                    Revolve(c+Y*(i*.006f),3,16,Q.identity,(.082f,.041f),(.090f,.043f),(.092f,.045f),(.094f,.041f),(.09f,.039f));
                Pipe(c+Y*(.089f+.006f*(count-1)),c+Y*(.091f+.006f*(count-1)),.0395f,6,16);
            }
            Box(P(1.05f,.226f,.04f),P(.21f,.003f,.14f),7);
            Begin("Break / pantry labels",p,0,true,ink);
            Front(P(1.05f,.115f,-.0425f),.229f,.218f,4);
            Front(P(-.758f,.381f,.3111f),.434f,.079f,11);
            for(int j=0;j<3;j++)for(int i=0;i<6;i++){
                var c=P(.967f+i*.033f,.226f,.004f+j*.039f);
                float h=.047f+.021f*Sin(i*37+j*1.7f)+.019f*j;
                var top=c+P(.007f*Sin(i),h,.013f*Cos(i*4+j));
                Surface((c+top)*.5f,c-top,X*.03f,5);
                Surface((c+top)*.5f,top-c,X*.03f,5);
            }
        }

        void StaffNotice(Material ink)
        {
            // Reuse the existing wall cleats and cork panel. New print covers each
            // pinned copy of the generic sheet, including its small in-plane rotation.
            V a=P(22.4f,7.23f,44.54f);
            Begin("Break / board frame",a,0,true);
            foreach(int s in new[]{-1,1}){
                Box(P(.941f*s,0,-.019f),P(.024f,1.16f,.044f),0,.004f);
                Box(P(0,.568f*s,-.019f),P(1.872f,.024f,.044f),0,.004f);
            }
            Box(P(0,.44f,-.034f),P(1.77f,.158f,.016f),5,.003f);
            Box(P(0,-.472f,-.056f),P(1.82f,.019f,.068f),0,.004f);
            for(int i=0;i<3;i++){
                float x=(i-1)*.58f;
                Box(P(x,0,-.034f),P(.458f,.626f,.011f),2,.003f);
                Pipe(P(x,.261f,-.039f),P(x,.261f,-.05f),.009f,i==1?4:5);
            }
            for(int i=0;i<2;i++)
                Pipe(P(.38f,-.4545f+.016f*i,-.063f),P(.509f,-.4545f+.016f*i,-.063f),.008f,i==0?9:4);
            Begin("Break / board paper",a,0,true,ink);
            Front(P(0,.44f,-.043f),1.735f,.144f,3);
            for(int i=0;i<3;i++)Front(P((i-1)*.58f,0,-.0406f),.43f,.598f,i);
            Surface(P(.148f,-.261f,-.045f),P(.193f,-.03f,0),P(.022f,.152f,.008f),9);
        }

        void StaffSupper(Material ink)
        {
            // Post-closing meal on the right table, leaving the water and the handover slip clear.
            V p=P(16.752f,5.788f,36.407f);
            Begin("Break / late meal",p,-9,true);
            Box(P(0,.005f,0),P(.302f,.01f,.162f),1,.004f);
            foreach(int s in new[]{-1,1}){
                Box(P(.151f*s,.02f,0),P(.007f,.038f,.166f),1,.003f);
                Box(P(0,.02f,.081f*s),P(.3f,.038f,.007f),1,.003f);
                Box(P(0,.039f,.081f*s),P(.311f,.004f,.009f),8,.001f);
                Box(P(.151f*s,.039f,0),P(.009f,.004f,.17f),8,.001f);
            }
            for(int i=0;i<9;i++)Box(P(-.117f+i*.021f,.011f,0),P(.004f,.002f,.131f),8);
            Box(P(.092f,.025f,0),P(.007f,.034f,.153f),1,.002f);
            for(int i=0;i<4;i++){
                var c=P(.123f,.019f+i*.011f,.05f-i*.029f);
                Box(c,P(.034f,.016f,.056f),14,.006f,i%2==0?12:-12);
            }
            for(int i=0;i<2;i++){
                var c=P(-.113f,.0031f,-.122f-.012f*i);
                Pipe(c,c+P(.221f,0,.013f-i*.008f),.003f,12,8);
            }
            Box(P(-.041f,.001f,-.185f),P(.209f,.002f,.027f),11,0,-8);
            // Paper sleeve, second unopened box on the other table, and a returned badge.
            var wrap=P(.161f,.001f,.218f);
            Box(wrap,P(.249f,.002f,.13f),6,0,6);
            Begin("Break / gimbap cuts",p,-9,true,ink);
            Top(wrap+Y*.0016f,.248f,.129f,6,6);
            Top(P(-.041f,.0026f,-.185f),.207f,.025f,7,-8);
            for(int i=0;i<6;i++){
                var c=P(-.112f+.063f*(i%3),.012f,.036f-.068f*(i/3));
                float h=.027f+.004f*Cos(1.4f*i);
                float r=.028f+.0013f*Sin(2*i);
                for(int j=0;j<20;j++){
                    float u=PI*j/10,w=PI*(j+1)/10;
                    V Cut(float t)=>P(Sin(t),0,-Cos(t))*(r*(1+.041f*Sin(4*t+i)));
                    V left=Cut(u),right=Cut(w);
                    int v=Vertex(c+left,left.normalized,8,0,.008f);
                    Vertex(c+left+Y*h,left.normalized,8,0,.027f);
                    Vertex(c+right+Y*h,right.normalized,8,.12f,.027f);
                    Vertex(c+right,right.normalized,8,.12f,.008f);
                    Face(v,v+1,v+2,v+3);
                    int m=Vertex(c+Y*h,Y,8,.5f,.5f);
                    foreach(var delta in new[]{left,right}){
                        var k=Turn(i*109)*delta;
                        Vertex(c+delta+Y*h,Y,8,.5f+.48f*k.x/r,.5f+.48f*k.z/r);
                    }
                    indices.Add(m);indices.Add(m+2);indices.Add(m+1);
                }
            }
            Begin("Break / boxed lunch",P(22.34f,5.788f,37.389f),14,true);
            Box(P(0,.03f,0),P(.267f,.06f,.146f),1,.012f);
            Box(P(0,.065f,0),P(.273f,.013f,.15f),6,.005f);
            Box(P(0,.033f,-.073f),P(.122f,.066f,.003f),6);
            Pipe(P(-.127f,.009f,-.125f),P(.104f,.009f,-.135f),.009f,11);
            Begin("Break / boxed lunch sleeve",P(22.34f,5.788f,37.389f),14,true,ink);
            Top(P(0,.0725f,0),.255f,.135f,6);
            Begin("Break / lanyard",P(15.63f,5.788f,36.251f),-14,true);
            Box(P(0,.002f,0),P(.106f,.004f,.07f),5,.001f);
            Box(P(0,.003f,.042f),P(.019f,.006f,.017f),0,.002f);
            Run(5,.003f,P(0,.003f,.045f),P(.048f,.003f,.048f),P(.117f,.003f,.08f),
                P(.158f,.003f,.11f),P(.196f,.003f,.106f),P(.219f,.003f,.073f),
                P(.177f,.003f,.056f),P(.097f,.003f,.043f),P(.021f,.003f,.035f),P(0,.003f,.045f));
            Begin("Break / employee badge",P(15.63f,5.788f,36.251f),-14,true,ink);
            Top(P(0,.0045f,0),.099f,.063f,10);
        }

        void StaffBench(Material ink,Material fabric)
        {
            V bench=P(13.3f,5.5075f,41.65f);
            Begin("Break / uniform change",bench,0,true,fabric);
            Garment(P(-.65f,0,0),-4,.306f,.325f,.056f,18,1,false,false,false);
            Garment(P(-.65f,.054f,0),6,.281f,.31f,.057f,4,8,false,true,false);
            Shelf("2F staff shoulder bag",bench);
            DayBag(P(.67f,0,.021f),-9,8,.351f,.285f,6);
            Hat(P(.385f,0,-.023f),19,10,9);
            // Existing blank inserts are only 130 x 41 mm. Skip functional doors 4 and 12.
            foreach(int bank in new[]{0,1}){
                Begin("Break / locker team "+bank,P(10.9f+bank*3.68f,6.42f,43.402f),0,true,ink);
                for(int j=0;j<8;j++)
                    if(j!=3)Front(P(.46f*j-.005f,0,0),.124f,.039f,12+bank*2+j/5);
            }
        }
    }
}
