using UnityEngine;
using V = UnityEngine.Vector3;

namespace OutOfService
{
    public sealed partial class MarketClosingShift
    {
        enum Cue { None, Scan, Cart, Dark, Fall, Checkout, Call, Door, Wheel, Page, Silence, Above, Pipe }
        Cue cue, last;
        float nextAttempt, elapsed, duration;
        Light outage;
        MarketSwingDoor swung;
        Transform prop;
        Renderer display;
        Material original,glow;
        MaterialPropertyBlock illuminated;
        V start;
        bool struck,rolled;
        void DriveCues(float dt)
        {
            if(cue!=Cue.None){
                elapsed+=dt;
                AnimateCue();
                if(elapsed>=duration)FinishCue();
                return;
            }
            if(Time.time<nextAttempt)return;
            nextAttempt=Time.time+random.Next(9,17);
            if(random.NextDouble()>.31)return;
            // Shuffle the available actions by starting at a random offset. Only one owns the voice.
            int offset=random.Next(12);
            for(int i=0;i<12;i++){
                Cue id=(Cue)(1+(i+offset)%12);
                if(id!=last && TryCue(id))break;
            }
        }
        bool Within(V point,float min,float max)
        {
            V v=point-Ear;
            return Mathf.Abs(v.y)<3.5f && v.sqrMagnitude>=min*min && v.sqrMagnitude<max*max;
        }

        bool TryCue(Cue id)
        {
            if(cue!=Cue.None || ThreatNearby() || id==Cue.None)return false;
            elapsed=0;duration=2.8f;struck=false;
            V at=Ear;
            switch(id){
                case Cue.Scan:
                    at=new V(8,1.17f,-29.6f);
                    if(!Within(at,3,19))return false;
                    Speak("till",at);break;
                case Cue.Cart:
                    if(!cart || rolled || !Within(cart.position,5,20))return false;
                    start=cart.position;
                    if(Physics.CheckBox(start+V.up*.56f+cart.forward*1.22f,new V(.36f,.48f,.66f),
                        cart.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return false;
                    duration=4;rolled=true;Speak("wheels",start,.44f);break;
                case Cue.Dark:
                    float nearest=14;
                    for(int i=0;i<lamps.Length;i++){
                        if(passedAt[i]<=0 || Time.time-passedAt[i]>14)continue;
                        var l=lamps[i];
                        if(!l || !l.enabled || l.intensity<.1f || !Within(l.transform.position,3,nearest) ||
                            V.Dot(l.transform.position-Ear,eye.forward)>-1.6f)continue;
                        nearest=V.Distance(l.transform.position,Ear);
                        outage=l;
                    }
                    if(!outage)return false;
                    outage.enabled=false;duration=8;Speak("relay",outage.transform.position,.27f);break;
                case Cue.Fall:
                    if(floor!=0 || packs.Count==0)return false;
                    int pick=random.Next(packs.Count);
                    for(int n=0;n<packs.Count;n++){
                        int k=(pick+n)%packs.Count;
                        if(!Within(packs[k].position,3,15))continue;
                        prop=packs[k];packs.RemoveAt(k);break;
                    }
                    if(!prop)return false;
                    start=prop.position;break;
                case Cue.Checkout:
                    if(tills.Count==0)return false;
                    var chosen=tills[random.Next(tills.Count)];
                    if(!Within(chosen.bounds.center,2.4f,17))return false;
                    display=chosen;
                    original=chosen.sharedMaterial;
                    if(!glow){
                        glow=new Material(original);
                        glow.EnableKeyword("_EMISSION");
                        glow.SetTexture("_EmissionMap",original.GetTexture("_BaseMap"));
                        glow.SetColor("_EmissionColor",new Color(.52f,.82f,.75f));
                    }
                    display.sharedMaterial=glow;
                    duration=6;Speak("wake",display.bounds.center);break;
                case Cue.Call:
                    if(!ticket || !Within(ticket.position,3,21))return false;
                    display=ticket.GetComponent<Renderer>();
                    illuminated ??= new MaterialPropertyBlock();
                    illuminated.SetColor("_EmissionColor",new Color(2.4f,2.1f,1.7f));
                    display.SetPropertyBlock(illuminated);
                    Speak("ticket",ticket.position);break;
                case Cue.Door:
                    if(floor!=0 || cases.Count==0)return false;
                    int first=random.Next(cases.Count);
                    for(int i=0;i<cases.Count;i++){
                        var d=cases[(i+first)%cases.Count];
                        if(!d || d.isOpen || !Within(d.transform.position,5,13))continue;
                        swung=d;swung.isOpen=true;break;
                    }
                    if(!swung)return false;
                    duration=4.2f;Speak("latch",swung.transform.position);break;
                case Cue.Wheel:
                    if(floor==0){if(!cart)return false;at=cart.position;}
                    if(floor>0)at=new V(39,5.2f,-24);
                    if(floor<0)at=new V(-35,-4.7f,random.Next(2)==1?6:-15);
                    if(!Within(at,7,21))return false;
                    duration=4.1f;Speak("wheels",at);break;
                case Cue.Page:
                    var pa=NearbyLamp(17);
                    if(!pa)return false;
                    Speak("closing",pa.transform.position,.39f);
                    duration=story.source.clip?story.source.clip.length+.5f:1;break;
                case Cue.Silence:duration=5.8f;break;
                case Cue.Above:
                    float dy=floor==1 || (floor==0 && random.Next(2)==0)?-5:5;
                    at=new V(Mathf.Clamp(Ear.x+random.Next(-6,7),-46,46),floor*5+dy+.14f,Mathf.Clamp(Ear.z+4,-40,40));
                    if(Mathf.Abs(at.x)<7 && Mathf.Abs(at.z)<10)at.x=8;
                    Speak("steps",at,.61f);duration=4.3f;break;
                case Cue.Pipe:
                    NearestBeds();
                    if(!Within(air.position,3,16))return false;
                    Speak("pipe",air.position,.32f);break;
            }
            last=cue=id;
            nextAttempt=Time.time+duration+random.Next(55,96);
            return true;
        }
        Light NearbyLamp(float distance){
            Light closest=null;
            foreach(var l in lamps){
                if(!l || !Within(l.transform.position,3,distance))continue;
                closest=l;distance=V.Distance(Ear,l.transform.position);
            }
            return closest;
        }
        void AnimateCue()
        {
            if(cue==Cue.Cart){
                if((cart.position-Ear).sqrMagnitude<9){FinishCue();return;}
                cart.position=start+cart.forward*Mathf.SmoothStep(0,1.32f,elapsed/duration);
                story.source.transform.position=cart.position;
            }
            if(cue==Cue.Fall && prop){
                float t=Mathf.Clamp01((elapsed-.10f)/.45f);
                float rock=Mathf.Clamp01((elapsed-.55f)/.22f);
                float bounce=.064f*Mathf.Sin(rock*Mathf.PI);
                prop.position=start+V.right*(.44f*t+.04f*rock)+V.up*(bounce+(.09f-start.y)*t*t);
                prop.localRotation=Quaternion.Euler(0,14*t,-90*t+8*bounce);
                if(!struck && t>=1){struck=true;Speak("box",prop.position,.53f);}
            }
            if(cue==Cue.Door && swung){
                // Hand control back to the real door as soon as someone approaches or operates it.
                if(!swung.isOpen || V.Distance(Ear,swung.transform.position)<3){swung=null;FinishCue();return;}
                if(elapsed>2.7f){swung.isOpen=false;Speak("latch",swung.transform.position,.24f);swung=null;}
            }
        }
        void FinishCue()
        {
            if(outage)outage.enabled=true;
            outage=null;
            if(display){
                if(original)display.sharedMaterial=original;
                else display.SetPropertyBlock(null);
            }
            display=null;original=null;
            if(swung && swung.isOpen && eye && V.Distance(Ear,swung.transform.position)>3)swung.isOpen=false;
            swung=null;
            if(prop && !struck){
                prop.position=start;prop.localRotation=Quaternion.identity;packs.Add(prop);
            }else if(prop){
                prop.position=new V(start.x+.48f,.09f,start.z);prop.localRotation=Quaternion.Euler(0,14,-90);
            }
            prop=null;
            if(story.source)story.source.Stop();
            cue=Cue.None;
        }
    }
}
