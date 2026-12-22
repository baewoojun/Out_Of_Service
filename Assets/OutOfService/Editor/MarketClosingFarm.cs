using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        Material harvestPaper;
        internal static readonly V[] FarmCentres={
            new(-39.08f,0,-14.39f),new(-39.08f,0,-1.46f),new(-39.08f,0,14.12f),
            new(-30,0,-15),new(-30,0,0),new(-30,0,15),new(-22,0,-15),new(-22,0,0),new(-22,0,15)
        };
        internal static readonly string[] CropNames={"사과","배","감귤","양파","감자","대파","토마토","오이","고구마"};
        internal static readonly V PepperOrigin=new(-30,0,-8);

        void FarmShop(Texture2D labels)
        {
            if(!labels)throw new InvalidOperationException("Missing orchard labels");
            harvestPaper=new Material(displayPrint){name="Homeway | farm carton stock"};
            harvestPaper.SetTexture("_BaseMap",labels);
            harvestPaper.SetColor("_BaseColor",new Color(.84f,.825f,.79f,1));
            harvestPaper.SetFloat("_Smoothness",.12f);
            context.AddObjectToAsset("farmPaper",harvestPaper);
            PepperCounter();
            for(int i=0;i<FarmCentres.Length;i++)OrchardCrate(i);
            Flush();
        }

        // Fit over the 2.85 m structural plinth, exposing the sloping produce bins.
        // Every face has folded edging, a recess for the hand, and a replaceable card.
        void PepperCounter()
        {
            var p=PepperOrigin;
            Begin("Field / paprika chassis",p,0,true);
            Box(P(0,.074f,0),P(2.882f,.143f,1.514f),1,.011f);
            Box(P(0,.806f,0),P(2.944f,.047f,1.568f),0,.009f);
            foreach(int side in new[]{-1,1}){
                Box(P(side*1.431f,.457f,0),P(.024f,.651f,1.478f),7);
                for(int k=0;k<3;k++)
                    Box(P(side*1.451f,.244f+.215f*k,0),P(.021f,.201f,1.452f),k==1?42:12,.005f);
                for(int j=0;j<2;j++){
                    float x=side*.705f;
                    float z=j==0?-.752f:.752f;
                    Box(P(x,.461f,z),P(1.402f,.638f,.022f),j==0?5:12,.009f);
                    if(j==1){
                        // Slotted rear hand holds beneath the sloping deck.
                        Box(P(x,.704f,.764f),P(.321f,.076f,.012f),7,.005f);
                        Box(P(x,.701f,.771f),P(.276f,.047f,.009f),1,.004f);
                        Box(P(x,.742f,.777f),P(.317f,.011f,.019f),6,.003f);
                        foreach(int s in new[]{-1,1})
                            Box(P(x+s*.598f,.46f,.765f),P(.062f,.635f,.014f),6);
                    }
                }
                foreach(int sign in new[]{-1,1}){
                    V c=P(side*1.427f,.454f,sign*.739f);
                    Box(c,P(.072f,.69f,.073f),1,.012f);
                    foreach(float y in new[]{.206f,.724f}){
                        V a=P(side*1.426f,y,sign*.773f);
                        Pipe(a,a+Z*(sign*.005f),.012f,13);
                    }
                }
                // End-on farm stencils, out of the walking lane.
                Box(P(side*1.463f,.452f,0),P(.009f,.463f,1.123f),6,.004f);
            }
            Box(P(0,.457f,-.769f),P(.054f,.658f,.025f),1);
            Box(P(-.398f,.461f,-.775f),P(1.878f,.589f,.023f),7,.009f);
            Box(P(.942f,.464f,-.774f),P(.74f,.591f,.025f),4,.009f);
            foreach(int s in new[]{-1,1}){
                Box(P(-.398f,.461f+s*.282f,-.795f),P(1.871f,.024f,.027f),0,.005f);
                Box(P(.942f,.464f+s*.28f,-.793f),P(.716f,.026f,.019f),1,.003f);
            }
            // Corner returns continue up each side of the two sloped crates.
            foreach(float x in new[]{-1.39f,0f,1.39f}){
                V lo=P(x,.982f,-.697f),hi=P(x,1.278f,.697f);
                Pipe(lo,hi,.012f,0);
                for(int i=0;i<10;i++){
                    float t=(i+.5f)*.1f;
                    V top=V.Lerp(lo,hi,t);
                    Pipe(P(x,.818f,top.z),top,.008f,1,6);
                }
            }
            foreach(float x in new[]{-.7f,.7f}){
                Box(P(x,.864f,-.7f),P(1.348f,.098f,.031f),1,.006f);
                Box(P(x,.97f,.706f),P(1.356f,.294f,.022f),7,.005f);
                for(int i=0;i<7;i++)
                    Box(P(x+(i-3)*.18f,.971f,.72f),P(.141f,.223f,.012f),6,.004f);
                Box(P(x,.956f,.732f),P(1.211f,.242f,.017f),12,.005f);
            }
            // A continuous telescoping post for the original upright price snap frame.
            V pole=P(.98f,0,.55f);
            Pipe(pole+Y*.819f,pole+Y*1.48f,.013f,1,12);
            Pipe(pole+Y*1.468f,pole+Y*1.581f,.009f,13,10);
            Box(pole+Y*1.575f,P(.097f,.023f,.033f),1,.004f);
            Begin("Field / paprika print",p,0,false,harvestPaper);
            Front(P(-.398f,.461f,-.7872f),1.813f,.545f,9);
            Front(P(.942f,.464f,-.7872f),.664f,.536f,10);
            foreach(int s in new[]{-1,1}){
                Front(P(s*1.468f,.452f,0),1.106f,.451f,11,-90*s);
                Front(P(s*.705f,.418f,.7644f),1.039f,.43f,11,180);
                Front(P(s*.7f,.956f,.7411f),.39f,.19f,12,180);
            }
        }

        void OrchardCrate(int id)
        {
            var origin=FarmCentres[id];
            bool fruit=id<=2, tuber=id==3||id==4||id==8, stacked=id==5||id==7;
            bool roll=id==0||id==4||id==6;
            float x=id switch {0=>.63f,1=>-.58f,2=>.21f,3=>-.78f,4=>.76f,5=>-.48f,6=>.33f,7=>.73f,_=>-.21f};
            int tone=id switch{0 or 6=>4,1 or 4=>12,2 or 3=>42,5 or 7=>5,_=>7};
            string suffix=CropNames[id];
            Begin("Field / fittings "+suffix,origin,0,true);
            // Original fixtures vary between slatted orchard timbers, open potato boxes
            // and stackable green plastic bins. Retain that structure on all four sides.
            foreach(int side in new[]{-1,1}){
                Box(P(side*2.043f,.472f,-2.05f),P(.086f,.702f,.095f),stacked?5:1,.009f);
                Box(P(side*2.043f,.472f, 2.05f),P(.086f,.702f,.095f),stacked?5:1,.009f);
                Box(P(0,.785f,side*2.061f),P(4.18f,.069f,.077f),stacked?5:tuber?7:0,.007f);
                Box(P(side*2.061f,.785f,0),P(.077f,.069f,4.13f),stacked?5:tuber?7:0,.007f);
                foreach(float y in new[]{.242f,.676f}){
                    var a=P(side*2.042f,y,-2.096f);
                    Pipe(a,a-Z*.006f,.012f,13);
                }
                if(tuber){
                    foreach(float y in new[]{.356f,.641f}){
                        V hand=P(1.59f*side,y,-2.081f);
                        Box(hand,P(.429f,.095f,.027f),42,.008f);
                        Box(hand-Z*.015f,P(.377f,.052f,.006f),1);
                        Box(hand+P(0,.033f,-.022f),P(.38f,.012f,.017f),6,.003f);
                    }
                }
                if(fruit||id==6){
                    Box(P(side*1.785f,.472f,-2.079f),P(.087f,.55f,.034f),tone,.006f);
                    foreach(int rivet in new[]{-1,1}){
                        var b=P(side*1.785f,.472f+.227f*rivet,-2.098f);
                        Pipe(b,b-Z*.003f,.009f,0);
                    }
                }
                if(stacked){
                    Box(P(side*1.028f,.873f,-1.966f),P(1.931f,.126f,.043f),5,.009f);
                    for(int j=0;j<12;j++)
                        Box(P(side*1.028f-.819f+j*.149f,.872f,-1.989f),P(.102f,.073f,.007f),1);
                }
            }
            // Build a rail rather than positioning a free-floating sticker over the fascia.
            float w=tuber?.952f:stacked?1.022f:1.233f,h=w*.415f;
            float y0=.471f;
            Box(P(x,y0,-2.09f),P(w+.044f,h+.047f,.037f),tone,.008f);
            foreach(int s in new[]{-1,1})
                Box(P(x,y0+s*(h*.5f+.007f),-2.113f),P(w+.051f,.017f,.022f),tuber?6:0,.004f);
            // A different facing on the side seen when cutting across the centre walkway.
            int dir=id<=2||id==4?1:-1;
            float z=id%3==0?.747f:id%3==1?-.734f:.128f;
            Box(P(dir*2.094f,.453f,z),P(.044f,.405f,.941f),tone,.007f);
            Box(P(dir*2.079f,.248f,z),P(.041f,.022f,.961f),1,.003f);
            // Retain the existing price and its support and attach the stem to the rail.
            Box(P(0,.851f,-2.044f),P(.103f,.149f,.081f),1,.008f);
            Box(P(0,1.461f,-2.039f),P(.136f,.034f,.038f),0,.005f);
            if(roll){
                // Pair of bent stainless cheeks follows the centre of the existing roll.
                foreach(int side in new[]{-1,1}){
                    float rx=-1.5f+.185f*side;
                    Run(0,.009f,P(rx,.789f,-2.078f),P(rx,1.017f,-2.074f),P(rx,1.12f,-2.112f));
                    var b=P(rx,1.12f,-2.112f);
                    Pipe(b-X*.013f,b+X*.013f,.034f,1,14);
                }
                Box(P(-1.5f,.691f,-2.103f),P(.422f,.158f,.025f),1,.005f);
            }
            if(id==0){
                Box(P(0,3.28f,-.035f),P(2.367f,.985f,.009f),1);
                foreach(int s in new[]{-1,1}){
                    Box(P(0,3.28f+s*.49f,-.042f),P(2.39f,.023f,.028f),0);
                    Pipe(P(s*.87f,3.763f,0),P(s*.87f,4.611f,0),.006f,1);
                }
            }
            if(fruit||tuber){
                // Flat-packed gift sleeves and a slotted label strip by the side handle.
                float hx=fruit?(id==0?-.826f:1.281f):(id==3?.66f:-1.043f);
                Box(P(hx,.395f,-2.092f),P(.54f,.185f,.034f),fruit?7:42,.006f);
                foreach(int s in new[]{-1,1})
                    Box(P(hx+s*.266f,.41f,-2.094f),P(.012f,.221f,.043f),1);
                if(fruit){
                    for(int i=0;i<3;i++)
                        Box(P(hx,.495f+i*.024f,-2.086f-i*.005f),P(.49f,.094f,.004f),i==2?6:11);
                }
            }
            if(stacked){
                // A narrow double-sided end marker on a folded steel back.
                float a=id==5?1.392f:-1.381f;
                Pipe(P(a,.8f,-2.064f),P(a,1.596f,-2.064f),.014f,0,10);
                Box(P(a,1.727f,-2.064f),P(.59f,.262f,.033f),1,.006f);
            }
            Begin("Field / print "+suffix,origin,0,true,harvestPaper);
            Front(P(x,y0,-2.1092f),w,h,id);
            Front(P(dir*2.1166f,.453f,z),.913f,.38f,id,-dir*90);
            if(fruit||tuber)Front(P(fruit?(id==0?-.826f:1.281f):(id==3?.66f:-1.043f),.395f,-2.1097f),.511f,.165f,fruit?14:15);
            if(roll)Front(P(-1.5f,.691f,-2.1162f),.393f,.142f,13);
            if(stacked){
                float a=id==5?1.392f:-1.381f;
                Front(P(a,1.727f,-2.0813f),.565f,.236f,id);
                Front(P(a,1.727f,-2.0467f),.565f,.236f,id,180);
            }
            if(id==0)Front(P(0,3.28f,-.0402f),2.34f,.942f,0);
        }
    }
}
