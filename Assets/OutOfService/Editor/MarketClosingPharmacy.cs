using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace OutOfService.Editor
{
    public sealed partial class MarketClosingImporter
    {
        // 24 consumer products, each with its own facing, quantity and matching price strip.
        enum Form { Carton, Rinse, Pump, Jar, Foil, Tube, Supplement }
        readonly struct CareSku
        {
            internal readonly Form shape;
            internal readonly float width,height,depth;
            internal readonly int color,cap;
            internal CareSku(Form kind,int w,int h,int d,int surface,int lid=56)
            {
                shape=kind;width=w*.001f;height=h*.001f;depth=d*.001f;color=surface;cap=lid;
            }
        }

        static readonly CareSku[] careItems={
            new(Form.Rinse,87,228,87,57,56), new(Form.Rinse,70,174,70,59,60),
            new(Form.Tube,78,190,56,56,57), new(Form.Carton,79,112,41,60),
            new(Form.Pump,88,211,88,60,56),new(Form.Foil,151,202,82,56),
            new(Form.Jar,87,114,87,56,57),new(Form.Foil,148,153,48,60),
            new(Form.Carton,115,140,54,56),new(Form.Carton,93,156,53,60),
            new(Form.Foil,134,178,51,56),new(Form.Carton,125,109,68,56),
            new(Form.Supplement,83,142,83,58,63),new(Form.Supplement,71,124,71,56,62),
            new(Form.Supplement,73,121,73,58,56),new(Form.Carton,123,189,83,63),
            new(Form.Pump,78,213,78,56,59),new(Form.Tube,68,155,45,60,59),
            new(Form.Jar,99,96,99,59,56),new(Form.Carton,65,126,37,56),
            new(Form.Foil,158,216,41,60),new(Form.Foil,151,191,36,56),
            new(Form.Carton,173,199,66,60),new(Form.Foil,157,209,76,62)
        };

        void CareBottle(V p,float a,int id,CareSku item,bool far)
        {
            Q q=Turn(a);
            bool pump=item.shape==Form.Pump,jar=item.shape==Form.Jar,rinse=item.shape==Form.Rinse;
            float r=item.width*.5f,h=item.height;
            float neck=jar?.95f:rinse?.49f:pump?.34f:.745f;
            float top=h*(pump?.70f:rinse?.736f:jar?.786f:.708f);
            float shoulder=h*(pump?.79f:rinse?.84f:jar?.81f:.81f);
            if(far){
                Revolve(p,item.color,7,q,(0,r),(top,r),(shoulder,r*neck));
                Revolve(p,item.cap,7,q,(shoulder,r*neck),(h,r*neck),(h,0));
                Sleeve(id,0,2.22f,.014f,top-.01f);
                return;
            }
            int count=14;
            Revolve(p,item.color,count,q,(0,r*.89f),(.006f,r),(top-.007f,r),(top,r*.96f),
                (shoulder,r*neck),(shoulder+.002f,r*neck));
            if(pump){
                Revolve(p,item.cap,count,q,(shoulder,r*.5f),(h-.027f,r*.5f),(h-.026f,r*.177f),
                    (h-.012f,r*.177f),(h-.011f,.001f));
                Q arm=Turn(a*4-17);
                var end=p+Y*(h-.009f);
                Box(end+arm*X*.012f,P(.049f,.016f,.022f),item.cap,.005f,a*4-17);
                Pipe(end+arm*X*.033f,end+arm*X*.04f-Y*.012f,.0045f,item.cap,6);
            }else{
                float cap=r*(rinse?.59f:jar?1.015f:.895f);
                Revolve(p,item.cap,count,q,(shoulder,r*neck),(shoulder,cap*.965f),
                    (shoulder+.002f,cap),(h-.003f,cap),(h,cap*.945f),(h,.0002f));
                if(!jar){
                    Revolve(p,61,count,q,(shoulder+.003f,cap+.0003f),(shoulder+.004f,cap+.0003f));
                    for(int i=0;i<10;i++){
                        float u=(i-4.5f)*.291f;
                        Box(p+q*P(Sin(u)*cap,(h+shoulder)*.5f,-Cos(u)*cap),
                            P(.0015f,h-shoulder-.011f,.0017f),item.cap,0,a-Rad2Deg*u);
                    }
                }
            }
            // Label wraps across the curved front rather than floating as a plane.
            void Sleeve(int tile,float phase,float spread,float low,float high){
                int steps=far?3:9;
                for(int i=0;i<=steps;i++){
                    float u=(float)i/steps,t=phase+(u-.5f)*spread;
                    V n=q*P(Sin(t),0,-Cos(t));
                    V v=p+n*r*1.025f;
                    int k=Vertex(v+Y*low,n,tile,u,0);
                    Vertex(v+Y*high,n,tile,u,1);
                    if(i!=0)Face(k-2,k-1,k+1,k);
                }
            }
            Sleeve(id,0,2.22f,.014f,top-.01f);
            Sleeve(54,PI,1.95f,.014f,top-.01f);
        }

        void CareParcel(V p,float angle,int id,CareSku sku,int serial,bool far)
        {
            Q q=Turn(angle);
            float w=sku.width,h=sku.height,d=sku.depth;
            if(sku.shape==Form.Carton){
                Box(p+Y*h*.5f,P(w,h,d),sku.color,far?0:.002f,angle);
                Front(p+q*P(0,h*.5f,-d*.5f-.00035f),w-.002f,h-.002f,id,angle);
                if(!far){
                    Front(p+q*P(0,h*.5f,d*.5f+.00035f),w-.004f,h-.004f,54,angle+180);
                    foreach(int s in new[]{-1,1})
                        Front(p+q*P(s*(w*.5f+.00036f),h*.5f,0),d-.005f,h-.009f,54,angle-90*s);
                    Top(p+Y*(h+.00026f),w*.68f,d*.73f,55,angle);
                    Box(p+q*P(0,h,-d*.34f),P(w-.004f,.0007f,.001f),61,0,angle);
                }
                return;
            }
            if(sku.shape!=Form.Foil && sku.shape!=Form.Tube){
                CareBottle(p,angle,id,sku,far);
                return;
            }
            bool tube=sku.shape==Form.Tube;
            float foot=tube?.026f:0;
            if(tube)Revolve(p,sku.cap,far?6:12,q,(0,d*.403f),(.003f,d*.424f),(.024f,d*.424f),(.027f,d*.38f));
            // Pinched edges and a compressed heat-welded top. Front/back converge on the same seams.
            V SkinPoint(float x,float t,int side)
            {
                float crease=Sin(14*x+serial+t*5);
                float half=tube?.34f+.16f*t:.485f+.01f*crease;
                float volume=tube?(.855f-.61f*t):(.73f+.19f*Sin(4*t+.27f));
                float seal=.976f-SmoothStep(0,.942f,Clamp01((t-.765f)/.164f));
                float bulge=(.03f+Sqrt(Max(0,1-x*x)))*volume*seal;
                float bend=.048f*Sin(serial*2.41f);
                float wrinkle=Sin(30*x+t*5+serial)*(.024f+.044f*t)*x*x;
                float offset=(.024f*crease+wrinkle)*(tube?.15f:1)+bend*t*t;
                return p+q*P(w*(x*half+bend*t*.18f),foot+(h-foot)*t,
                    d*(side*bulge*.5f+offset));
            }
            int faces=2;
            for(int i=0;i<faces;i++){
                int side=i==0?-1:1;
                Fold(i==0?id:54,far?2:6,far?3:8,(s,t)=>SkinPoint(s,t,side));
            }
            foreach(int sign in new[]{-1,1}){
                Fold(sku.color,1,far?3:8,(s,t)=>V.Lerp(SkinPoint(sign,t,-1),SkinPoint(sign,t,1),.5f+.5f*s));
            }
            Fold(sku.color,far?2:6,1,(s,t)=>V.Lerp(SkinPoint(s,1,-1),SkinPoint(s,1,1),t));
            Fold(sku.color,far?2:6,1,(s,t)=>V.Lerp(SkinPoint(s,0,-1),SkinPoint(s,0,1),t));
            if(far)return;
            for(int j=0;j<3;j++){
                float y=.951f+j*.013f;
                Fold(sku.color,far?2:6,1,(s,t)=>SkinPoint(s,y+.006f*t,-1)-q*Z*.0008f);
            }
        }

        // Keep only hooks that actually carry something. Back plates screw to the vertical board.
        void Peg(float x,float y,bool far)
        {
            V end=P(x,y,-.181f);
            Box(P(x,y,.157f),P(.037f,.061f,.016f),61);
            Pipe(P(x,y,.159f),end,.0046f,60,far?4:7);
            Pipe(end,end+P(0,.017f,-.008f),.0046f,60,far?4:7);
            // Keep the stop open so a card can slide off when tilted.
            if(!far)Pipe(P(x,y,.093f),P(x,y+.029f,.152f),.0041f,61,6);
        }

        void HangCard(V peg,int id,bool far)
        {
            var sku=careItems[id];
            float w=sku.width,h=sku.height+.044f;
            // Rectangular die-cut tab with solid bridges on either side of the wire.
            int edge=sku.color==56?57:59;
            Box(peg+Y*.012f,P(w,.011f,.003f),edge);
            foreach(int s in new[]{-1,1})
                Box(peg+X*(s*(w+.022f)*.25f),P((w-.022f)*.5f,.013f,.003f),edge);
            V card=peg-Y*(h*.5f+.0065f);
            Box(card,P(w,h,.003f),sku.color);
            Front(card+P(0,h*.233f,-.0019f),w-.002f,h*.525f,id);
            if(!far)Front(card+Z*.0019f,w,h,54,180);
            V p=card-Y*(h*.245f);
            if(id==3){
                // Pocket floss dispenser with snap lid and finger indent.
                Box(p-Z*.012f,P(.057f,.058f,.023f),56,far?0:.010f);
                Box(p+P(0,.02f,-.012f),P(.058f,.021f,.024f),59,far?0:.007f);
                if(!far)Front(p+P(0,-.006f,-.024f),.032f,.027f,id);
            }else if(id==11){
                foreach(int s in new[]{-1,1}){
                    V core=p+X*(s*.029f);
                    Revolve(core,56,far?7:14,Q.FromToRotation(Y,-Z),(.001f,.023f),(.022f,.023f),
                        (.023f,.022f),(.023f,.012f),(.001f,.012f));
                }
            }else{
                V tube=p-Y*.039f-Z*.009f;
                Revolve(tube,56,far?5:12,Q.identity,(0,.008f),(.043f,.008f));
                Revolve(tube,59,far?5:12,Q.identity,(.043f,.009f),(.076f,.009f),(.077f,0));
            }
        }

        // Front-edge and backboard coordinates measured from the six existing 1.22 m decks.
        static readonly float[] heights={.2465f,.6195f,1.0645f,1.4805f,1.9145f};
        // Cutaway counter units are supported by the shelf. The rear step
        // raises a second facing above the first without changing the SKU.
        void CareStand(float x,float y,float span,int id,CareSku sku,int seed,bool far)
        {
            float w=span-.031f;
            float lift=sku.height*.44f;
            int ink=sku.cap is 56 or 60 ? (id%2==0?57:59) : sku.cap;
            float left=x-w*.5f;
            Box(P(x,y+.006f,-.023f),P(w,.012f,.37f),60);
            Box(P(x,y+.012f+lift*.5f,.065f),P(w-.01f,lift,.154f),ink);
            Box(P(x,y+.027f,-.206f),P(w,.039f,.005f),ink);
            Box(P(x,y+.045f,-.206f),P(w,.004f,.006f),56);
            if(!far){
                Front(P(x,y+.027f,-.209f),.122f,.028f,24+id);
                for(int s=-1;s<=1;s+=2){
                    float wall=x+s*(w*.5f-.003f);
                    Box(P(wall,y+.031f,-.11f),P(.006f,.058f,.196f),ink);
                    Box(P(wall,y+.041f+lift*.5f,.068f),P(.006f,lift+.054f,.165f),ink);
                }
            }
            int n=Min(4,FloorToInt((w-.012f)/(sku.width+.013f)));
            if(n<=0)throw new InvalidOperationException("Care unit overflow");
            float step=(w-.012f)/n;
            for(int row=0;row<2;row++){
                int picked=(seed+row*2)%n;
                for(int k=0;k<n;k++){
                    if(row==0 && k==picked && n>2)continue;
                    float f=Sin(seed+k*2.2f+row*4.25f);
                    V p=P(left+.006f+(k+.5f)*step,y+.012f+row*lift,
                        row==0?-.129f+.012f*f:.063f+.014f*f);
                    CareParcel(p,f*6,id,sku,seed+row*11+k,far||row==1);
                }
            }
        }

        void PublicShelf(int bay,bool far)
        {
            int hue=new[]{57,59,62,58,59,57}[bay];
            // Mounted department locator below the existing two wide store signs.
            Box(P(0,2.221f,.117f),P(1.174f,.132f,.022f),hue,far?0:.004f);
            Front(P(0,2.221f,.105f),1.145f,.119f,48+bay);
            foreach(int s in new[]{-1,1}){
                Box(P(.50f*s,2.221f,.153f),P(.034f,.086f,.06f),61);
                Box(P(.59f*s,1.17825f,.147f),P(.02f,1.8635f,.042f),hue);
            }
            for(int j=0;j<5;j++){
                float y=heights[j];
                Box(P(0,y-.023f,-.235f),P(1.215f,.051f,.014f),hue,far?0:.002f);
                if(!far){
                    Box(P(0,y-.045f,-.243f),P(1.21f,.005f,.006f),60);
                    Box(P(0,y+.003f,-.239f),P(1.204f,.009f,.009f),56);
                }
                // Wider groups for foil and cotton, narrow lanes for small boxed care items.
                int groups=(bay==5 || (bay+j)%3==1)?2:3;
                float pitch=1.148f/groups;
                for(int lane=0;lane<groups;lane++){
                    int id=bay*4+(lane+new[]{0,2,1,3,0}[j]+bay)%4;
                    var sku=careItems[id];
                    float x=-.574f+pitch*(lane+.5f);
                    int seed=bay*43+j*23+lane*7;
                    float spacing=sku.width+.015f;
                    int slots=Min(5,FloorToInt((pitch-.016f)/spacing));
                    if(slots==0)throw new InvalidOperationException("Shelf too small for "+id);
                    if(!far){
                        // Shelf cards attach to a common rail, and stops separate adjacent products.
                        for(int side=-1;side<=1;side+=2){
                            if(lane>0 && side<0)continue;
                            Box(P(x+side*pitch*.5f,y+.017f,-.027f),P(.005f,.034f,.366f),60);
                        }
                    }
                    bool hung=j>0 && j<4 && (id==3 || id==11 || id==19);
                    float hook=hung?heights[j+1]-.105f:0;
                    if(hung){
                        // The projecting rail is fixed to the underside. A recessed dark strip
                        // and a hanging ticket keep the metalwork legible in a straight-on view.
                        Box(P(x,hook+.042f,-.169f),P(pitch-.024f,.026f,.045f),hue);
                        Box(P(x,hook+.056f,-.169f),P(pitch-.06f,.031f,.029f),61);
                        Box(P(x,hook+.043f,-.197f),P(.18f,.044f,.015f),56);
                        Front(P(x,hook+.043f,-.205f),.168f,.04f,24+id);
                        Box(P(x,hook,.171f),P(pitch-.031f,.074f,.019f),60);
                        if(!far){
                            Box(P(x,y+.003f,-.032f),P(pitch-.016f,.006f,.335f),60);
                            for(int line=0;line<7;line++)
                                Box(P(x,y+.007f,-.172f+line*.044f),P(pitch-.025f,.004f,.005f),56);
                        }
                    }else{
                        Box(P(x,y-.022f,-.244f),P(.18f,.045f,.005f),56);
                        Front(P(x,y-.022f,-.247f),.168f,.041f,24+id);
                    }
                    bool stepped=!hung && j<4 && sku.width<=.115f &&
                        (lane==(bay+j)%groups || (j==2 && bay%2==1));
                    if(stepped){
                        CareStand(x,y,pitch,id,sku,seed,far);
                        continue;
                    }
                    int count=slots-((slots>=3 && seed%3==0)?1:0);
                    for(int n=0;n<count;n++){
                        int serial=seed+n;
                        float dx=(n-(slots-1)*.5f)*spacing;
                        if(count<slots && (seed&1)==0)dx+=spacing;
                        if(hung){
                            Peg(x+dx,hook,far);
                            V tag=P(x+dx,hook-.0019f,-.151f+.014f*(serial%3));
                            HangCard(tag,id,far);
                            if(!far && serial%3!=1)HangCard(tag+Z*.049f,id,true);
                            continue;
                        }
                        float depth=-.208f+sku.depth*.5f+.013f*(1+Sin(serial*5.39f));
                        bool picked=serial%9==0;
                        if(picked)depth+=.067f;
                        V p=P(x+dx,y,depth);
                        float turn=5*Sin(serial*1.761f);
                        CareParcel(p,turn,id,sku,serial,far);
                        if(j<4 && sku.shape is (Form.Jar or Form.Carton) && sku.height<.144f && serial%3!=1)
                            CareParcel(p+Y*sku.height,turn+2.6f*Cos(serial),id,sku,serial+19,far);
                        // A second rank is visible at eye level but doesn't need full cap ribs.
                        if(!far && !picked && serial%3!=1)
                            CareParcel(p+Z*(sku.depth+.035f),3*Cos(serial*4.2f),id,sku,serial+47,true);
                    }
                }
            }
        }

        void Dispensary(Texture2D print)
        {
            if(!print)throw new InvalidOperationException("Missing Onyu product art");
            var care=new Material(solid.shader){name="Homeway | Onyu shelf stock",enableInstancing=true};
            care.SetTexture("_BaseMap",print);
            care.SetFloat("_Smoothness",.17f);
            care.SetFloat("_SpecularHighlights",0);
            care.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            care.SetColor("_BaseColor",new Color(.675f,.68f,.665f,1));
            context.AddObjectToAsset("pharmacy",care);
            for(int bay=0;bay<6;bay++){
                string label="Onyu - bay "+(bay+1);
                V origin=P(13+bay*1.25f,-5,-9.55f);
                for(int j=0;j<2;j++){
                    Begin(label+(j==0?"":" - distance"),origin,0,false,care);
                    PublicShelf(bay,j==1);
                    Flush();
                }
                var near=root.Find(label);
                var far=root.Find(label+" - distance");
                far.SetParent(near,true);
                var lod=near.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.259f,new Renderer[]{near.GetComponent<MeshRenderer>()}),
                    new LOD(.018f,new Renderer[]{far.GetComponent<MeshRenderer>()})});
                lod.RecalculateBounds();
            }
        }
    }
}
