using System;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        Material tailoring;
        internal static readonly V TailorDesk=new(11.6f,-4.14f,27.3f);
        internal static readonly V LaundryDesk=new(16.7f,-4.122f,27.4f);
        internal static readonly float[] WasherCentres={13.6f,15.7f,17.8f,18.92f,22f};
        internal static readonly float[] DryerCentres={28.65f,27.35f,26.05f,24.75f};

        void Cleaners(Texture2D paper,Material fabric)
        {
            if(!paper)throw new InvalidOperationException("Missing laundry signage");
            tailoring=new Material(displayPrint){name="Homeway | Baneul care labels"};
            tailoring.SetTexture("_BaseMap",paper);
            tailoring.SetFloat("_Smoothness",.16f);
            tailoring.SetColor("_BaseColor",new Color(.80f,.80f,.78f,1));
            context.AddObjectToAsset("careLabels",tailoring);
            Lockstitch(fabric);
            ClaimCounter(fabric);
            WashStation(fabric);
            PackingIsland(fabric);
            Flush();
            // Switch the entire workbench together. The foot pedal and reel holder are
            // already part of the room and must remain in both views.
            Begin("Baneul distance / repair",TailorDesk,90);
            Box(P(0,.027f,0),P(.59f,.054f,.244f),2);
            Box(P(.202f,.174f,0),P(.15f,.274f,.19f),2);
            Box(P(-.002f,.339f,0),P(.55f,.144f,.178f),2);
            Box(P(-.209f,.247f,0),P(.119f,.084f,.161f),2);
            Pipe(P(.261f,.315f,0),P(.331f,.315f,0),.087f,1,10);
            Box(P(-.716f,.072f,.04f),P(.38f,.144f,.37f),9);
            Box(P(-.222f,.025f,-.25f),P(.22f,.05f,.47f),9);
            foreach(int side in new[]{-1,1})
                Box(P(side*.66f,-.49f,0),P(.63f,.265f,.51f),side<0?11:7);
            Begin("Baneul distance / collection",LaundryDesk,90);
            Box(P(.161f,.26f,.295f),P(.018f,.52f,.018f),1);
            Box(P(.161f,.361f,.295f),P(.247f,.334f,.022f),3);
            Box(P(-.38f,-.513f,0),P(.624f,.236f,.49f),11);
            Box(P(.32f,-.46f,0),P(.629f,.34f,.482f),5);
            Box(P(0,-.594f,-.304f),P(1.36f,.079f,.027f),5);
            Flush();
            LaundryRange("repair",8,23,"lockstitch","plates","unfinished hem","bolt shelf",
                "alterations bundles","hem receipts");
            LaundryRange("collection",8,21,"collection desk","claim display","completed orders",
                "order cubbies","claim card inserts");
            foreach(string bank in new[]{"washers","dryers"}){
                LaundryRange(null,14,0,bank+" seals",bank+" controls",bank+" loads");
                LaundryRange(null,25,0,bank+" drums");
            }
            foreach(int slot in new[]{0,4})
                LaundryRange(null,12,0,"concentrates "+slot,"dosing labels "+slot);
            LaundryRange(null,12,0,"linen basket","pressed linen");
            LaundryRange(null,9,0,"order bands","order slip");
            LaundryRange(null,14,0,"peg rail","work aprons");
            LaundryRange(null,15,0,"supply rail");
            LaundryRange(null,26,0,"pier","pier inserts");
            foreach(int tile in new[]{8,9})
                LaundryRange(null,26,0,"fascia "+tile,"wayfinding "+tile);
        }

        // Imported bounds define one screen-size threshold per assembly. Labels, contents
        // and their backing disappear as a unit. Keep the existing prefab paths intact.
        void LaundryRange(string proxy,float near,float far,params string[] names)
        {
            Transform LaundryPart(string key){
                foreach(Transform child in root)if(child.name==key)return child;
                throw new InvalidOperationException("Missing "+key);
            }
            var high=Array.ConvertAll(names,s=>LaundryPart("Baneul / "+s).GetComponent<Renderer>());
            var g=high[0].gameObject.AddComponent<LODGroup>();
            var bounds=high[0].bounds;
            foreach(var r in high)bounds.Encapsulate(r.bounds);
            float extent=Max(bounds.size.x,Max(bounds.size.y,bounds.size.z));
            float Height(float distance)=>Clamp(extent*.70f/distance,.012f,.85f);
            var level=new LOD(Height(near),high);
            if(proxy==null)g.SetLODs(new[]{level});
            else{
                var low=LaundryPart("Baneul distance / "+proxy).GetComponent<Renderer>();
                low.shadowCastingMode=ShadowCastingMode.Off;
                g.SetLODs(new[]{level,new LOD(Height(far),new[]{low})});
            }
            g.RecalculateBounds();
        }

        // A cast-metal throat and head swept along measured sections. Separate sections
        // follow the taper at the wheel, the narrow bridge, and the foot of the pillar.
        void CastSection(bool across,int metal,int segments,
            params (float at,float offset,float height,float depth)[] profile)
        {
            for(int j=0;j<profile.Length;j++)
                for(int k=0;k<=segments;k++){
                    float a=k*2f*PI/segments;
                    V Sample(int n,float angle){
                        var r=profile[n];
                        float rise=r.height*Rounded(Sin(angle),.43f);
                        float z=-r.depth*Rounded(Cos(angle),.43f);
                        return across?P(r.at,r.offset-rise,z):P(r.offset+rise,r.at,z);
                    }
                    V pos=Sample(j,a);
                    V dt=Sample(Min(profile.Length-1,j+1),a)-Sample(Max(j-1,0),a);
                    V da=Sample(j,a+.008f)-Sample(j,a-.008f);
                    V normal=(V.Cross(dt,da)*1e9f).normalized;
                    if(normal.sqrMagnitude<.5f)normal=(j==0?-1:1)*(across?X:Y);
                    int i=Vertex(pos,normal,metal,(float)k/segments,j/(profile.Length-1f));
                    if(j*k>0)Face(i-2-segments,i-1,i,i-1-segments);
                }
        }

        void Lockstitch(Material fabric)
        {
            // Preserve the existing steel needle, foot, linkage, spool stand and reel guides.
            // The needle plate top is 57 mm above this exact work surface.
            V p=TailorDesk;
            const int enamel=2;
            Begin("Baneul / lockstitch",p,90);
            Box(P(0,.009f,0),P(.603f,.018f,.257f),1,.008f);
            Box(P(0,.036f,0),P(.59f,.038f,.242f),enamel,.013f);
            Box(P(.007f,.054f,0),P(.567f,.002f,.214f),2);
            CastSection(false,enamel,22,
                (.046f,.171f,.125f,.11f),(.064f,.172f,.118f,.107f),(.077f,.181f,.099f,.104f),
                (.106f,.203f,.076f,.103f),(.147f,.211f,.065f,.099f),(.228f,.206f,.069f,.098f),
                (.261f,.193f,.081f,.098f),(.279f,.166f,.105f,.095f),(.312f,.153f,.119f,.093f),
                (.359f,.203f,.07f,.089f));
            CastSection(true,enamel,24,
                (-.276f,.338f,.001f,.001f),(-.275f,.338f,.054f,.073f),(-.266f,.337f,.073f,.092f),
                (-.243f,.336f,.082f,.096f),(-.184f,.337f,.081f,.096f),(-.159f,.342f,.073f,.092f),
                (-.112f,.346f,.059f,.082f),(-.057f,.347f,.055f,.078f),(.053f,.346f,.060f,.08f),
                (.10f,.343f,.067f,.085f),(.143f,.336f,.082f,.093f),(.19f,.327f,.091f,.098f),
                (.24f,.325f,.091f,.096f),(.263f,.323f,.087f,.093f),(.274f,.319f,.078f,.082f),
                (.277f,.319f,.066f,.069f),(.2772f,.319f,.001f,.001f));
            CastSection(false,enamel,22,
                (.195f,-.212f,.003f,.003f),(.1955f,-.212f,.035f,.047f),(.202f,-.213f,.048f,.065f),
                (.219f,-.212f,.052f,.079f),(.249f,-.212f,.058f,.097f),(.279f,-.205f,.066f,.098f),
                (.306f,-.197f,.073f,.097f),(.358f,-.215f,.051f,.089f));
            // Slotted face plate, tension discs, take-up eyelet, and a real thread path.
            Box(P(-.268f,.302f,0),P(.019f,.164f,.153f),2,.009f);
            Box(P(-.189f,.341f,-.098f),P(.013f,.094f,.007f),8,.003f);
            Pipe(P(-.189f,.358f,-.10f),P(-.181f,.375f,-.126f),.0045f,13);
            Pipe(P(-.221f,.19f,.022f),P(-.221f,.067f,.022f),.0045f,13);
            Pipe(P(-.21f,.204f,0),P(-.21f,.154f,0),.0075f,13);
            Run(0,.003f,P(-.24f,.179f,.019f),P(-.225f,.14f,.022f),P(-.222f,.062f,.02f),P(-.212f,.058f,-.012f));
            for(int i=0;i<3;i++)
                Pipe(P(-.162f,.273f,-.074f-.015f*i),P(-.162f,.273f,-.089f-.015f*i),
                    i==2?.015f:.019f,i==1?0:1,18);
            Run(4,.0012f,P(-.187f,.414f,-.009f),P(-.181f,.375f,-.126f),P(-.165f,.265f,-.116f),
                P(-.208f,.218f,-.092f),P(-.21f,.175f,-.005f),P(-.21f,.058f,-.002f));
            Box(P(-.233f,.42f,.03f),P(.061f,.008f,.077f),0,.003f);
            Pipe(P(-.236f,.424f,.027f),P(-.236f,.461f,.027f),.012f,1,14);
            Pipe(P(-.236f,.46f,.027f),P(-.236f,.466f,.027f),.017f,13,14);
            Box(P(.016f,.407f,.004f),P(.156f,.011f,.118f),0,.004f);
            for(int i=0;i<5;i++)Box(P(.112f+i*.013f,.329f,-.096f),P(.006f,.04f,.016f),1,.002f);
            Pipe(P(.2f,.175f,-.091f),P(.2f,.175f,-.105f),.037f,0,18);
            for(int i=0;i<8;i++){
                float a=i*.44f-1.5f;
                Front(P(.2f+.033f*Sin(a),.175f+.033f*Cos(a),-.106f),.002f,.004f,1);
            }
            Front(P(.205f,.187f,-.119f),.0027f,.016f,3,0);
            // Belt wheel and motor cover on the right end.
            V wheel=P(.31f,.315f,0);
            Revolve(wheel,1,30,Q.FromToRotation(Y,X),(-.038f,.02f),(-.036f,.069f),(-.026f,.09f),
                (-.012f,.09f),(-.009f,.082f),(.003f,.082f),(.006f,.09f),(.023f,.09f),(.029f,.084f),
                (.030f,.072f),(.016f,.068f),(.015f,.035f));
            for(int i=0;i<6;i++){
                float a=i*PI/3;
                Pipe(wheel+X*.021f,wheel+X*.022f+P(0,.077f*Sin(a),.077f*Cos(a)),.007f,13,8);
            }
            Pipe(P(.343f,.315f,0),P(.348f,.315f,0),.017f,13,12);
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
                Pipe(P(i*.261f,.047f,.079f*j),P(i*.261f,.0556f,.079f*j),.004f,0);
            foreach(float x in new[]{.16f,.36f}){
                Pipe(P(x,0,.25f),P(x,.026f,.25f),.056f,1,18);
                Pipe(P(x,.221f,.25f),P(x,.231f,.25f),.049f,13,18);
                Pipe(P(x,.231f,.25f),P(x,.251f,.25f),.013f,11,12);
            }
            Pipe(P(.45f,0,.20f),P(.45f,.026f,.20f),.023f,13,12);
            Box(P(-.013f,.346f,-.083f),P(.188f,.055f,.012f),8,.004f);
            Box(P(-.019f,.342f,.083f),P(.173f,.049f,.011f),8,.003f);
            Box(P(.185f,.113f,-.099f),P(.092f,.026f,.01f),2,.002f);
            Begin("Baneul / plates",p,90,true,tailoring);
            Front(P(-.013f,.346f,-.0896f),.181f,.047f,0);
            Front(P(-.019f,.342f,.0892f),.165f,.043f,0,180);
            Front(P(.185f,.113f,-.1048f),.088f,.022f,2);
            // The garment runs through the presser foot and curls over the workbench.
            Begin("Baneul / unfinished hem",p,90,true,fabric);
            V Drape(float u,float v){
                float t=1-v;
                float z=.053f-.67f*t;
                float s=Max(0,-z-.445f);
                float arc=Min(s/.022f,PI*.5f);
                float vertical=Max(0,s-.022f*PI*.5f);
                float edge=Clamp01(vertical/.044f);
                float fold=Sin(u*9+t*3)*.005f+.008f*Cos(u*5-t);
                float drop=SmoothStep(0,.057f,Clamp01((-.113f-z)/.073f));
                float y=.0582f-drop+Max(.0f,(fold+.006f)*Clamp01((t-.15f)*8))-.022f*(1-Cos(arc))-vertical;
                z=Max(z,-.445f)-.022f*Sin(arc)+edge*(fold-.009f);
                return P(-.222f+u*.109f+.009f*Sin(4*t)*t,y,z);
            }
            Fold(17,18,48,Drape);
            foreach(int side in new[]{-1,1})
                Fold(20,2,48,(u,t)=>Drape(side*.893f+u*.022f,t)+P(0,.001f,-.001f));
            Garment(P(-.712f,0,.04f),-5,.391f,.38f,.081f,6,7,false,false,false);
            Garment(P(-.717f,.076f,.029f),2,.382f,.365f,.077f,17,1,false,true,false);
            // The recessed shelf sits at -4.7625. Leave the centre and pedal unobstructed.
            Begin("Baneul / bolt shelf",p,90,true);
            foreach(int side in new[]{-1,1}){
                V b=P(side*.659f,-.6225f,0);
                Box(b+Y*.021f,P(.706f,.042f,.575f),7,.008f);
                foreach(int s in new[]{-1,1})
                    Box(b+P(.335f*s,.113f,0),P(.026f,.199f,.557f),12,.006f);
                Box(b+P(0,.069f,-.281f),P(.663f,.068f,.02f),12,.004f);
                if(side==1){
                    for(int j=0;j<3;j++){
                        V c=b+P(-.204f+j*.204f,.143f,.025f);
                        Pipe(c-Z*.255f,c+Z*.24f,.1f,j==0?5:j==1?11:9,22);
                        Pipe(c-Z*.26f,c-Z*.245f,.028f,6,16);
                        Pipe(c-Z*.261f,c-Z*.247f,.018f,1,16);
                    }
                }
            }
            Begin("Baneul / alterations bundles",p,90,true,fabric);
            for(int j=0;j<3;j++)
                Garment(P(-.648f,-.58f+.083f*j,.014f),-4+4*j,.467f,.405f,.089f,8+j*3,4+j,false,j==2,false);
            Begin("Baneul / hem receipts",p,90,true,tailoring);
            Front(P(-.659f,-.552f,-.292f),.226f,.06f,12);
            Top(P(-.73f,.001f,-.308f),.135f,.192f,3,9);
            Fold(1,2,28,(u,t)=>P(.101f+.866f*t,.0016f,-.231f+u*.014f+.061f*Sin(t*7)));
        }

        void ClaimCounter(Material fabric)
        {
            // Two clips reach back over the counter edge and clamp the existing ticket housing.
            V p=LaundryDesk;
            Begin("Baneul / collection desk",p,90,true);
            foreach(int s in new[]{-1,1}){
                V toe=P(-.52f+.188f*s,0,-.375f);
                Box(toe+Y*.005f,P(.061f,.01f,.049f),0,.002f);
                Box(toe+Y*.047f,P(.013f,.094f,.016f),1);
                Box(toe+P(0,.082f,-.032f),P(.024f,.015f,.068f),1);
            }
            Box(P(-.52f,.09f,-.445f),P(.568f,.133f,.006f),1,.002f);
            // Separated slips sit inside a divided ticket holder, under the old tray rim.
            foreach(int s in new[]{-1,1}){
                Box(P(.62f+.116f*s,.072f,.19f),P(.008f,.046f,.228f),8,.002f);
                Box(P(.62f,.072f,.19f+.111f*s),P(.225f,.045f,.01f),8,.002f);
            }
            Box(P(.62f,.062f,.188f),P(.228f,.011f,.213f),8);
            for(int i=0;i<5;i++)
                Box(P(.62f,.069f+.004f*i,.181f),P(.134f,.004f,.16f),3,0,3*i-8);
            Box(P(.593f,.0015f,-.172f),P(.143f,.003f,.211f),11,0,-14);
            Pipe(P(.704f,.005f,-.253f),P(.758f,.005f,-.105f),.005f,9);
            // Price frame on a weighted base behind the slips. Same design on each face.
            Box(P(.161f,.012f,.295f),P(.179f,.024f,.16f),1,.007f);
            Pipe(P(.161f,.018f,.295f),P(.161f,.283f,.295f),.011f,0,10);
            Box(P(.161f,.361f,.295f),P(.247f,.334f,.022f),0,.007f);
            Begin("Baneul / claim display",p,90,true,tailoring);
            Front(P(-.52f,.09f,-.449f),.558f,.122f,7);
            Top(P(.62f,.0878f,.181f),.128f,.158f,3,4);
            Top(P(.593f,.0035f,-.172f),.14f,.208f,3,-14);
            foreach(int s in new[]{-1,1})
                Front(P(.161f,.361f,.295f+.0116f*s),.233f,.319f,5,s==1?180:0);
            // Wrapped orders are kept under the pickup counter, leaving the aisle empty.
            // Shelf top -4.7545. Two stacks instead of duplicated parcels.
            Begin("Baneul / completed orders",p,90,true,fabric);
            foreach(int j in new[]{0,1}){
                float x=j==0?-.382f:.324f;
                for(int layer=0;layer<2+j;layer++)
                    Soft(P(x+.018f*Sin(6*j+layer),-.6325f+.116f*layer,-.018f),2*layer-3,
                        P(.506f,.121f,.416f),j==0?11-layer:3+layer,layer+j);
            }
            Begin("Baneul / order cubbies",p,90,true);
            Box(P(0,-.399f,.304f),P(1.525f,.467f,.046f),5,.012f);
            foreach(float x in new[]{-.7f,-.042f,.7f})
                Box(P(x,-.401f,0),P(.016f,.463f,.584f),12,.004f);
            foreach(float x in new[]{-.38f,.325f}){
                Box(P(x,-.593f,-.303f),P(.618f,.079f,.027f),5,.006f);
                Box(P(x,-.533f,-.301f),P(.164f,.049f,.012f),13,.002f);
            }
            Begin("Baneul / claim card inserts",p,90,true,tailoring);
            foreach(float x in new[]{-.38f,.325f})
                Front(P(x,-.533f,-.3076f),.153f,.042f,4);
        }

        void PackingIsland(Material fabric)
        {
            // Preserve both rows of existing orders. The 310 mm clear channel between
            // them takes a narrow ticket spindle and brushes, not another pile of shirts.
            V p=P(16,-4.11f,19.5f);
            Begin("Baneul / order bands",p,0,true);
            const float axle=.965f;
            Box(P(0,.008f,axle),P(.216f,.016f,.269f),5,.007f);
            foreach(int s in new[]{-1,1}){
                Box(P(.087f*s,.078f,axle),P(.015f,.126f,.068f),0,.006f);
                Pipe(P(.073f*s,.129f,axle),P(.102f*s,.129f,axle),.021f,1,12);
            }
            V roll=P(0,.129f,axle);
            Pipe(roll-X*.088f,roll+X*.088f,.012f,13);
            Revolve(roll,3,24,Q.FromToRotation(Y,X),(-.062f,.022f),(-.062f,.071f),
                (-.06f,.073f),(.06f,.073f),(.062f,.071f),(.062f,.022f));
            Pipe(roll-X*.07f,roll+X*.07f,.022f,7,16);
            Pipe(P(-.1f,.021f,1.071f),P(.1f,.021f,1.071f),.005f,0);
            Box(P(0,.026f,1.084f),P(.166f,.005f,.015f),0);
            // Colour coded spools hanging over the staff-facing end.
            Box(P(0,.013f,-.914f),P(.211f,.026f,.527f),7,.006f);
            foreach(int side in new[]{-1,1})
                Box(P(side*.098f,.049f,-.914f),P(.013f,.059f,.51f),5);
            for(int i=0;i<4;i++){
                var hub=P(0,.026f,-1.09f+i*.116f);
                float h=i==0?.13f:.084f+.013f*i;
                Pipe(hub,hub+Y*(h+.026f),.013f,6,10);
                Revolve(hub,3+i,16,Q.identity,(0,.047f),(.01f,.047f),(.012f,.043f),
                    (h-.01f,.038f),(h-.009f,.045f),(h,.045f),(h,.016f));
            }
            // A box of kraft sleeves sits on the lower shelf, kept within the underframe.
            Box(P(0,-.6445f,1.003f),P(.953f,.016f,.455f),6);
            foreach(int s in new[]{-1,1}){
                Box(P(.472f*s,-.5345f,1.003f),P(.01f,.218f,.458f),6);
                Box(P(0,-.5465f,1.003f+s*.224f),P(.932f,.18f,.01f),6);
            }
            foreach(int s in new[]{-1,1}){
                Box(P(.219f*s,-.5445f,1.009f),P(.393f,.184f,.352f),3);
                for(int i=0;i<7+(s+1)*3;i++){
                    V c=P(.219f*s+.007f*Sin(i),-.4495f+i*.006f,1.009f);
                    Box(c,P(.39f,.006f,.341f),i%4==0?11:3,0,Cos(i)*2);
                }
            }
            Begin("Baneul / order slip",p,0,true,tailoring);
            Front(P(0,-.5465f,1.2326f),.224f,.061f,4,180);
            Fold(6,3,14,(u,t)=>{
                float z=1.222f-.187f*t;
                return P(-u*.061f,.0012f+.026f*SmoothStep(0,1,Clamp01((t-.51f)*3))+
                    .096f*Pow(Max(0,(t-.82f)/.18f),1.7f),z);
            });
            // Pinned bib aprons on the rear wash wall. The upper pegs penetrate the wall
            // lining, lower panels drape outside the ceramic and stop above its crash rail.
            var wall=P(15.96f,-3.09f,17.175f);
            Begin("Baneul / peg rail",wall,0,true);
            Box(P(0,0,-.03f),P(2.36f,.115f,.072f),7,.007f);
            foreach(float x in new[]{-.975f,-.5f,0,.5f,.975f}){
                Pipe(P(x,0,0),P(x,0,.111f),.013f,0);
                Pipe(P(x,0,.105f),P(x,.032f,.119f),.015f,0);
            }
            Begin("Baneul / work aprons",wall,0,true,fabric);
            foreach(int j in new[]{-1,1}){
                float h=j>0?.721f:.638f;
                V Bib(float u,float t){
                    float swing=.032f*j*Sin(t*3.8f);
                    float fold=.013f*Sin(12*u+j+t*5)+.016f*Cos(6*u-t*2);
                    float w=.102f+.126f*SmoothStep(0,1,Clamp01((t-.22f)/.25f));
                    return P(.5f*j+w*u+swing,-.166f-h*t+.013f*Sin(u*5+j)*t,
                        .078f+.059f*t+fold);
                }
                int dye=j>0?17:7;
                Fold(dye,20,18,Bib);
                foreach(int side in new[]{-1,1}){
                    var tip=Bib(side*.822f,0);
                    Fold(dye,2,8,(u,t)=>V.Lerp(P(.5f*j,.013f,.082f),tip,t)+P(.011f*u,0,.002f*Sin(PI*t)));
                }
                Fold(dye,12,5,(u,t)=>Bib(u*.614f,.55f+t*.21f)+Z*(.004f+.008f*Cos(u*PI*.5f)));
                Fold(20,12,1,(u,t)=>Bib(u,.43f+t*.041f)+Z*.004f);
            }
        }

        void Detergent(V p,int id)
        {
            // Asymmetrical blow-moulded body with a stepped pouring neck and open handle.
            int color=id%2==0?5:6,cap=id%2==0?11:4;
            Skin(color,18,22,(v,a)=>{
                float shoulder=SmoothStep(0,1,Clamp01((v-.66f)/.315f));
                float r=Min(1,v*40+.78f)*(1-.62f*shoulder);
                return p+P(.074f*r*Rounded(Sin(a),.66f)-.026f*shoulder,.258f*v,-.061f*r*Rounded(Cos(a),.70f));
            });
            V neck=p+P(-.026f,.255f,0);
            Revolve(neck,cap,18,Q.identity,(-.001f,.032f),(.006f,.036f),(.014f,.035f),(.018f,.032f),
                (.045f,.033f),(.047f,.03f),(.047f,0));
            Run(color,.013f,p+P(.051f,.094f,0),p+P(.106f,.101f,0),p+P(.12f,.116f,0),
                p+P(.12f,.202f,0),p+P(.1f,.221f,0),p+P(.014f,.23f,0));
        }

        void PerforatedDrum(V c,float radius,int spin)
        {
            // One concave cap just behind the original smoked lens. Cylindrical
            // returns and real contents create parallax when viewed from an angle.
            const int steps=28;
            for(int k=0;k<=3;k++)for(int i=0;i<=steps;i++){
                float a=2*PI*i/steps;
                float t=k switch {0=>.0001f,1=>.84f,2=>.93f,_=>1f};
                V d=P(Sin(a),Cos(a),0);
                var tex=Q.AngleAxis(15*spin,Z)*d;
                V pos=c+d*(radius*t)+Z*(k switch{0=>.038f,1=>.031f,2=>.026f,_=>.012f});
                int ix=Vertex(pos,(-Z-d*(k*.17f)).normalized,15,.5f+tex.x*t*.492f,.5f+tex.y*t*.492f);
                if(k*i>0)Face(ix-steps-2,ix-1,ix,ix-steps-1);
            }
        }

        void WashStation(Material fabric)
        {
            V p=P(17.8f,-4.33f,29.465f);
            Begin("Baneul / supply rail",p);
            // Service lines behind the washers run to the wall, stopping before the column.
            foreach(float x in new[]{-1.74f,3.98f}){
                float len=x<0?6.68f:2.58f;
                Box(P(x,.767f,1.31f),P(len,.097f,.114f),5,.009f);
                foreach(float y in new[]{.725f,.81f})
                    Pipe(P(x-len*.5f,y,1.249f),P(x+len*.5f,y,1.249f),.009f,0);
            }
            foreach(float wx in WasherCentres){
                float x=wx-p.x;
                Box(P(x,.78f,1.258f),P(.259f,.183f,.083f),0,.006f);
                foreach(int s in new[]{-1,1}){
                    V socket=P(x+.081f*s,.774f,1.214f);
                    Pipe(socket,socket-Z*.049f,.025f,s==1?4:9);
                    Run(1,.012f,socket-Z*.049f,socket+P(.041f*s,.016f,-.075f),
                        P(x+.16f*s,.777f,1.101f),P(x+.179f*s,.659f,1.055f));
                }
            }
            // Follow the column's four exposed faces instead of hiding it in machine 04.
            Begin("Baneul / pier",P(20,-3.42f,30),0,true);
            foreach(int k in new[]{0,1,3}){
                var q=Turn(90*k);
                Box(q*P(0,1.185f,-.409f),P(.799f,2.37f,.022f),5,.008f,k*90);
                foreach(float y in new[]{.035f,2.303f})
                    Box(q*P(0,y,-.424f),P(.814f,.021f,.018f),13,.005f,90*k);
                foreach(float x in new[]{-.353f,.353f})
                    Box(q*P(x,1.17f,-.423f),P(.016f,2.264f,.014f),0,.003f,90*k);
                Box(q*P(0,.736f,-.432f),P(.568f,.847f,.029f),0,.006f,90*k);
            }
            Begin("Baneul / pier inserts",P(20,-3.42f,30),0,true,tailoring);
            foreach(int k in new[]{0,1,3})
                Front(Turn(90*k)*P(0,.736f,-.4475f),.54f,.815f,k==0?11:5,k*90);

            // Enamel header panels clip over the existing narrow signs.
            void Lintel(V c,float width,float h,int tile,float yaw){
                Begin("Baneul / fascia "+tile,c,yaw);
                Box(P(0,0,-.008f),P(width,h,.032f),tile==8?5:7,.01f);
                foreach(int s in new[]{-1,1}){
                    Box(P(s*width*.348f,0,-.029f),P(width*.27f,.013f,.014f),13);
                    Box(P(s*width*.47f,0,.035f),P(.039f,h*.8f,.104f),0,.004f);
                }
                Begin("Baneul / wayfinding "+tile,c,yaw,false,tailoring);
                Front(P(0,0,-.025f),1.74f,.389f,tile);
            }
            Lintel(P(17.4f,-2.3f,30.809f),3.411f,.515f,8,0);
            Lintel(P(25.764f,-1.95f,26.5f),5.21f,.473f,9,90);

            foreach(bool dry in new[]{false,true}){
                int count=dry?8:5;
                float radius=dry?.347f:.326f;
                V basePoint=dry?P(24.515f,-4.41f,26.7f):p;
                V Centre(int i)=>dry?P(26.7f-DryerCentres[i/2],(i%2)*1.25f,0):
                    P(WasherCentres[i]-p.x,0,0);
                string prefix=dry?"Baneul / dryers":"Baneul / washers";
                int yaw=dry?90:0;
                Begin(prefix+" drums",basePoint,yaw,false,tailoring);
                for(int i=0;i<count;i++)PerforatedDrum(Centre(i),radius,i);
                Begin(prefix+" seals",basePoint,yaw,true);
                for(int i=0;i<count;i++){
                    V c=Centre(i);
                    Revolve(c,1,32,Q.FromToRotation(Y,Z),(.004f,radius-.016f),(-.01f,radius-.018f),
                        (-.026f,radius-.01f),(-.028f,radius+.008f),(-.01f,radius+.016f),(.013f,radius+.012f));
                    Revolve(c,0,32,Q.FromToRotation(Y,Z),(-.021f,radius+.012f),(-.024f,radius+.019f),
                        (-.021f,radius+.022f),(-.012f,radius+.023f));
                    if(!dry){
                        Box(c+P(-.294f,.641f,.034f),P(.187f,.021f,.026f),1,.004f);
                        Pipe(c+P(0,.623f,.043f),c+P(0,.623f,.014f),.045f,0,20);
                        Pipe(c+P(0,.623f,.014f),c+P(0,.623f,.009f),.035f,1,18);
                        Front(c+P(.009f,.644f,.008f),.004f,.018f,2);
                    }
                    Box(c+P(0,dry?.373f:.437f,.053f),P(dry?.213f:.195f,.077f,.019f),8,.003f);
                }
                Begin(prefix+" controls",basePoint,yaw,true,tailoring);
                for(int i=0;i<count;i++)
                    Front(Centre(i)+P(0,dry?.373f:.437f,.0427f),dry?.206f:.19f,.07f,10);
                Begin(prefix+" loads",basePoint,yaw,true,fabric);
                for(int i=0;i<count;i++){
                    if((i+(dry?2:0))%3==1)continue;
                    V c=Centre(i);
                    float seed=i+(dry?4.73f:.26f);
                    // Bunched cloth sits within the curved drum. Three differently
                    // twisted lobes catch the beam through the inset window.
                    void Bunch(int tile,float dx,float dy,float w,float h,float phase,float tilt,float depth){
                        var turn=Q.AngleAxis(tilt,Z);
                        Skin(tile,11,24,(t,a)=>{
                            float r=Pow(Max(0,Sin(PI*t)),.57f);
                            float u=r*Sin(a),v=-Cos(PI*t);
                            float wave=Sin(u*8+v*3+phase)+.66f*Cos(u*14-v*1.6f-phase);
                            float edge=1+.09f*wave;
                            return c+P(dx,dy,depth)+turn*P(w*(u*edge+.093f*Sin(5*v+phase)),
                                h*(v*edge+.17f*Sin(6*u+v+phase)),-r*Cos(a)*(.013f+.004f*wave));
                        });
                    }
                    float dir=Cos(8*seed)>0?1:-1;
                    Bunch(i%7,.012f*dir,-.193f,.193f,.087f,seed,dir*9,.014f);
                    Bunch(8+(i+1)%7,-.078f*dir,-.114f,.153f,.082f,seed+3,-24*dir,.006f);
                    Bunch(i%9+4,.118f*dir,-.103f+.038f*Sin(seed),.108f,.087f,seed+7,33*dir,.011f);
                }
            }

            // Two different service trays. Fixtures sit on existing machine tops,
            // never in the space between the machines or the route to the ironing board.
            foreach(int slot in new[]{0,4}){
                var top=P(WasherCentres[slot],-3.52f,30.02f);
                Begin("Baneul / concentrates "+slot,top,0,true);
                Box(P(0,.014f,.016f),P(.788f,.028f,.501f),1,.008f);
                foreach(int s in new[]{-1,1}){
                    Box(P(.387f*s,.055f,.016f),P(.014f,.068f,.495f),0,.004f);
                    Box(P(0,.052f,.016f+.244f*s),P(.762f,.069f,.014f),5,.004f);
                }
                for(int i=0;i<(slot==0?3:2);i++)
                    Detergent(P(-.248f+i*.232f,.028f,-.09f),i+slot/4);
                foreach(float x in new[]{-.147f,.084f,.194f})
                    Revolve(P(x,.028f,.127f),2,14,Q.identity,(0,.037f),(.085f,.047f),(.085f,.042f),(.005f,.033f),(.005f,0));
                Begin("Baneul / dosing labels "+slot,top,0,true,tailoring);
                for(int i=0;i<(slot==0?3:2);i++){
                    var b=P(-.248f+i*.232f,.079f,-.09f);
                    Fold(13+(i+slot/4)%2,12,3,(u,v)=>b+P(.074f*Rounded(Sin(u*.608f),.66f),.116f*v,
                        -.0618f*Rounded(Cos(u*.608f),.7f)));
                }
            }
            V platform=P(15.7f,-3.52f,30);
            Begin("Baneul / linen basket",platform,0,true);
            Box(P(0,.019f,0),P(.618f,.038f,.41f),5,.009f);
            foreach(int s in new[]{-1,1}){
                Box(P(.301f*s,.135f,0),P(.016f,.232f,.396f),5,.007f);
                Box(P(0,.237f,.198f*s),P(.601f,.032f,.017f),5,.007f);
                Box(P(0,.131f,.198f*s),P(.601f,.017f,.016f),5,.005f);
                for(int i=-6;i<7;i++)Box(P(.044f*i,.127f,.198f*s),P(.014f,.204f,.011f),5);
            }
            Begin("Baneul / pressed linen",platform,0,true,fabric);
            for(int i=0;i<4;i++)Soft(P(.012f*Cos(i),.038f+i*.071f,0),i-2,P(.51f,.078f,.324f),i==2?5:10,1+i);
        }
    }
}
