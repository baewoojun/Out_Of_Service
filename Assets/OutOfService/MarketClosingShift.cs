using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using BunnyMonsterKit;
using V = UnityEngine.Vector3;

namespace OutOfService
{
    // Owned by the playable market's ambience, never by the export or the player.
    [DisallowMultipleComponent]
    public sealed partial class MarketClosingShift : MonoBehaviour
    {
        Transform set, eye, cart, ticket;
        PlayerController walker;
        PlayerHiding hiding;
        MannequinMonster[] mannequins;
        BunnyMonster[] hunts;
        AjummaSampler[] hosts;
        MarketThreat[] patrols;
        Light[] lamps;
        float[] watts;
        bool[] secondary;
        readonly List<MarketSwingDoor> cases = new();
        readonly List<Renderer> tills = new();
        readonly List<Transform> packs = new();
        readonly System.Random random = new();
        float power, circuitClock;
        V lastCircuitEye;
        float[] passedAt;
        Light focus;
        Transform motes;
        V dustOrigin;
        Color sky, middle, bounce;
        float haze;
        bool live;
        int floor;
        V Ear => eye.position;
        static int Level(float y) => Mathf.Clamp(Mathf.RoundToInt((y-1.55f)/5f),-1,1);

        internal static bool Install(MarketAmbience host)
        {
            if(host.gameObject.scene.name!="MarketPrototype_v7")return false;
            foreach(var go in host.gameObject.scene.GetRootGameObjects())
            {
                var model=go.transform.Find("Homeway closing shift");
                if(!model)continue;
                var component=host.gameObject.GetComponent<MarketClosingShift>();
                if(!component)component=host.gameObject.AddComponent<MarketClosingShift>();
                component.set=model;
                return true;
            }
            return false;
        }

        void Start()
        {
            var p=MarketPlayer.Instance;
            if(!p || !p.viewCamera || !set){enabled=false;return;}
            eye=p.viewCamera.transform;
            walker=p.GetComponent<PlayerController>();
            hiding=p.GetComponent<PlayerHiding>();
            mannequins=FindObjectsByType<MannequinMonster>(FindObjectsInactive.Include);
            hunts=FindObjectsByType<BunnyMonster>(FindObjectsInactive.Include);
            hosts=FindObjectsByType<AjummaSampler>(FindObjectsInactive.Include);
            patrols=FindObjectsByType<MarketThreat>(FindObjectsInactive.Include);
            meter=p.GetComponentInChildren<Flashlight>(true);
            sceneGain=Flashlight.SceneDim;
            if(set.parent.TryGetComponent<MarketDetailVisibility>(out var display) && display.clothSamples!=null)
                foreach(var sample in display.clothSamples)
                    if(sample && sample.gameObject.activeInHierarchy)
                        fabric.Add(sample.bounds);
            // Use the fitted, fixed display bounds for reflected-light adaptation.
            // A shelf can have no eye-level collider, especially on the open shoe fixtures.
            foreach(Transform rack in set){
                string label=rack.name;
                if(label.StartsWith("Rail ",System.StringComparison.Ordinal) && label.EndsWith(" / department",System.StringComparison.Ordinal)
                    && rack.TryGetComponent<MeshRenderer>(out var signs)){
                    // The two tickets share one draw. Each has four vertices on its own
                    // side of the fixture; keep the open aisle out of the exposure mask.
                    var b=signs.bounds;
                    for(int s=-1;s<=1;s+=2){
                        var front=b.center+V.right*(s*b.extents.x);
                        for(int i=-2;i<=2;i++)
                            fabric.Add(new Bounds(front+V.forward*(i*1.38f),new V(.09f,1.42f,1.38f)));
                    }
                    continue;
                }
                if(!(label.StartsWith("Onyu - bay ",System.StringComparison.Ordinal) ||
                     label.StartsWith("Optician / edge rails",System.StringComparison.Ordinal) ||
                     label.StartsWith("Oven / tray pickup",System.StringComparison.Ordinal) ||
                     label.StartsWith("Footwear ",System.StringComparison.Ordinal) && label.EndsWith("/ rail frames",System.StringComparison.Ordinal)))continue;
                if(rack.TryGetComponent<MeshRenderer>(out var fitted))fabric.Add(fitted.bounds);
            }
            // Exposed glass and glossy bags don't have an eye-height beam blocker.
            // Use short sections rather than one room-wide dimming volume.
            for(int section=0;section<4;section++)
                for(int bay=-3;bay<3;bay++)
                    fabric.Add(new Bounds(new V(-12+9*section+(bay+.5f)*1.067f,1.28f,32.09f),new V(1.062f,2.38f,.077f)));
            // On tile, the floor-mounted lamp can overwhelm the filament at close range.
            // Limit only the reflected light. Keep the actual animated glass visible.
            foreach(var pulse in set.parent.GetComponentsInChildren<FuseGlow>(true)){
                if(!pulse.GetComponentInParent<MarketInteractable>())continue;
                pulse.lightIntensity=Mathf.Min(pulse.lightIntensity,.72f);
                if(pulse.glow)pulse.glow.range=Mathf.Min(pulse.glow.range,1.9f);
            }
            AttachStock();
            lamps=set.GetComponentsInChildren<Light>();
            motes=set.Find("Dust motes");
            watts=new float[lamps.Length];
            secondary=new bool[lamps.Length];
            passedAt=new float[lamps.Length];
            for(int i=0;i<lamps.Length;i++){
                watts[i]=lamps[i].intensity;
                secondary[i]=!lamps[i].enabled;
                lamps[i].GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier=UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow;
            }
            sky=RenderSettings.ambientSkyColor;
            middle=RenderSettings.ambientEquatorColor;
            bounce=RenderSettings.ambientGroundColor;
            haze=RenderSettings.fogDensity;
            cart=set.Find("Rolling cart");
            ticket=set.Find("Call 047");
            for(int i=0;i<3;i++){
                var t=set.Find("Loose pack "+i);
                if(t)packs.Add(t);
            }
            for(int i=1;i<=2;i++){
                var station=set.parent.Find("1F self-checkout station "+i);
                var screen=station?station.Find("installed lettering self_checkout_screen"):null;
                if(screen && screen.TryGetComponent<Renderer>(out var r))tills.Add(r);
            }
            SetUpAudio();
            live=true;
            floor=Level(Ear.y);
            power=Powered?1:0;
            ApplyPower();
            nextAttempt=Time.time+random.Next(26,45);
        }

        // Loose garments do not have solid colliders. Estimate beam coverage
        // against their fixed display bounds, without adding physics surfaces
        // that would block sight lines, interactions or movement through racks.
        readonly List<Bounds> fabric=new(720);
        readonly List<Bounds> nearbyFabric=new(80);
        V fabricAnchor=V.positiveInfinity;
        float clothLimit=1f;
        float FabricLimit()
        {
            var pos=eye.position;
            var dir=eye.forward;
            float limit=1f;
            // Fixed fittings only. Until the eye moves 1 m, the previous 5 m
            // sphere fully contains today's 4 m test, even after a fast turn.
            if((pos-fabricAnchor).sqrMagnitude>=1f){
                fabricAnchor=pos;
                nearbyFabric.Clear();
                for(int i=0;i<fabric.Count;i++){
                    var item=fabric[i];
                    if((item.center-pos).sqrMagnitude<=25.001f)nearbyFabric.Add(item);
                }
            }
            for(int i=0;i<nearbyFabric.Count;i++){
                var box=nearbyFabric[i];
                var delta=box.center-pos;
                if(delta.sqrMagnitude>16f)continue;
                float along=V.Dot(delta,dir);
                if(along<=0 || along>3.8f)continue;
                float offset=box.SqrDistance(pos+along*dir);
                float width=.28f+.21f*along;
                if(offset>=width*width)continue;
                float aperture=Mathf.SmoothStep(0,1,offset/(width*width));
                float distance=Mathf.InverseLerp(1.45f,3.8f,along);
                float target=Mathf.Clamp(.0068f*along*along,.005f,.10f);
                target=Mathf.SmoothStep(target,1,distance);
                limit=Mathf.Min(limit,Mathf.Lerp(target,1,aperture));
            }
            // Quick adaptation on approach, a gentler return to the long beam.
            clothLimit=Mathf.MoveTowards(clothLimit,limit,Time.deltaTime*(limit<clothLimit?14f:4f));
            return clothLimit;
        }
        // Undo battery/gain when reading the light's own filtered wall signal.
        Flashlight meter;
        float sceneGain=1f, lastGain=-1f;
        void LateUpdate()
        {
            if(!live || !meter || !meter.isActiveAndEnabled || meter.Battery==null || !meter.spotLight || !meter.IsOn || !meter.spotLight.enabled ||
               meter.closeDimDistance<=0 || meter.lightBrightness<=0 || Flashlight.SceneDim<=0 || Time.deltaTime<=0)return;
            float full=meter.lightBrightness*Mathf.Lerp(.4f,1f,meter.Battery.Charge);
            float signal=meter.spotLight.intensity/(full*Flashlight.SceneDim);
            float away=Mathf.InverseLerp(.18f,.91f,signal);
            float local=Mathf.SmoothStep(.19f,1f,away);
            local=Mathf.Min(local,FabricLimit()/Mathf.Max(signal,.01f));
            lastGain=sceneGain*local;
            Flashlight.SceneDim=lastGain;
        }

        void AttachStock()
        {
            // Counter rotates during the sampler sequence. Use its real surface, not the NPC pivot.
            var tray=set.Find("Counter service");
            foreach(var host in hosts)
            {
                if(!tray || !host.table || host.gameObject.scene!=gameObject.scene)continue;
                var top=host.table.GetComponentInChildren<Renderer>();
                if(!top)continue;
                var b=top.bounds;
                var origin=new V(b.center.x,b.max.y-.914f,b.center.z-.383f);
                tray.position=origin;
                tray.SetParent(host.table,true);
                tray.gameObject.SetActive(true);
                var delta=origin-new V(-26,0,7.5f);
                foreach(string part in new[]{"Lens PendantTasting","Carrier PendantTasting"}){
                    var t=set.Find(part);
                    if(t)t.position+=delta;
                }
                break;
            }
            var film=set.Find("Moisture template");
            foreach(var door in FindObjectsByType<MarketSwingDoor>())
            {
                if(door.gameObject.scene!=gameObject.scene)continue;
                // The first interaction still opens fully and the next closes to the authored jamb.
                if(door.name=="B1 washroom stall door" && door.transform.parent.name=="B1 women stall 2" && !door.isOpen)
                    door.transform.localRotation*=Quaternion.Euler(0,door.openAngle*.43f,0);
                if(!(door.name.Contains("냉동고 문") || door.name.Contains("냉장고 문")))continue;
                var glass=door.transform.Find("moving glass panel");
                if(!glass || !glass.TryGetComponent<Renderer>(out var r))continue;
                cases.Add(door);
                int index=Mathf.Abs(Mathf.RoundToInt(glass.position.x*13));
                if(!film || index%4==0)continue;
                var pane=Instantiate(film,r.bounds.center-glass.forward*.0205f,glass.rotation,door.transform);
                pane.name="Cold edge on glass";
                pane.localScale=new V(.93f+.017f*(index%5),.94f+.018f*(index%4),1);
                if(index%2==1)pane.Rotate(0,0,180);
                pane.gameObject.SetActive(true);
            }
        }

        bool Powered => MarketFusePuzzle.Instance && MarketFusePuzzle.Instance.Installed;
        bool ThreatNearby()
        {
            foreach(var m in mannequins)if(m && m.isActiveAndEnabled && m.IsChasing)return true;
            foreach(var m in hunts)if(m && m.isActiveAndEnabled && m.IsChasing)return true;
            foreach(var m in patrols)if(m && m.isActiveAndEnabled && m.IsChasing)return true;
            foreach(var m in hosts)if(m && m.isActiveAndEnabled && m.CurrentPhase>=AjummaSampler.Phase.Offering)return true;
            return false;
        }

        void ApplyPower()
        {
            // Keep the ambient probe tied to the installed breaker, including checkpoint restores.
            float k=Mathf.SmoothStep(0,1,power);
            RenderSettings.ambientSkyColor=Color.Lerp(sky,new Color(.563f,.581f,.591f),k);
            RenderSettings.ambientEquatorColor=Color.Lerp(middle,new Color(.463f,.474f,.476f),k);
            RenderSettings.ambientGroundColor=Color.Lerp(bounce,new Color(.297f,.303f,.305f),k);
            RenderSettings.fogDensity=Mathf.Lerp(haze,.028f,k);
            for(int i=0;i<lamps.Length;i++)
                if(lamps[i])lamps[i].intensity=watts[i]*(secondary[i]?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.72f,k)):1f+k*1.25f);
        }

        // Limit the extra shadow atlas cost to a single local fixture with hysteresis.
        void Focus()
        {
            Light lamp=null;
            float best=81;
            var settings=MarketSettings.Instance;
            bool shadow=settings && settings.Current!=null && settings.Current.shadowQuality>=2;
            foreach(var source in lamps){
                if(!source || !source.enabled || source.intensity<.1f)continue;
                V delta=source.transform.position-Ear;
                if(delta.y<.3f || delta.y>3.1f)continue;
                float d=delta.sqrMagnitude*(source==focus?.73f:1);
                if(d<best){lamp=source;best=d;}
            }
            if(focus && focus!=lamp)focus.shadows=LightShadows.None;
            focus=lamp;
            if(focus){
                focus.shadows=shadow?LightShadows.Hard:LightShadows.None;
                focus.shadowBias=.055f;
                focus.shadowNormalBias=.19f;
                focus.shadowStrength=.62f;
                dustOrigin=focus.transform.position+focus.transform.forward*1.34f;
            }
            if(motes && motes.gameObject.activeSelf!=(bool)focus)motes.gameObject.SetActive(focus);
        }

        void Update()
        {
            if(!live || !eye || gameObject.scene!=SceneManager.GetActiveScene())return;
            float dt=Time.deltaTime;
            if(dt<=0)return;
            floor=Level(Ear.y);
            float target=Powered?1:0;
            if(power!=target){
                if(cue!=Cue.None)FinishCue();
                power=Mathf.MoveTowards(power,target,dt*.66f);
                ApplyPower();
                nextAttempt=Time.time+32;
            }
            // Light volumes outside the visible neighbourhood add no local detail.
            if((circuitClock-=dt)<=0 || (Ear-lastCircuitEye).sqrMagnitude>4){
                circuitClock=.17f;
                lastCircuitEye=Ear;
                for(int i=0;i<lamps.Length;i++){
                    var light=lamps[i];
                    if(!light || light==outage)continue;
                    if(secondary[i] && light.intensity<.01f){light.enabled=false;continue;}
                    V delta=Ear-light.transform.position;
                    float d=delta.sqrMagnitude;
                    if(d<18 && Mathf.Abs(delta.y)<3.2f)passedAt[i]=Time.time;
                    // Adjacent floors share the atrium. Keep their light there, cull distant volumes.
                    light.enabled=d<(light.enabled?900:784);
                }
                Focus();
            }
            if(motes && focus){
                float t=Time.time*.345f;
                motes.position=dustOrigin+new V(.18f*Mathf.Sin(t),.109f*Mathf.Cos(.91f*t),.113f*Mathf.Cos(.64f*t));
                motes.localRotation=Quaternion.Euler(t*7,t*13,0);
            }
            var game=MarketGame.Instance;
            bool danger=ThreatNearby();
            bool blocked=danger || !MarketRenderPreparation.IsReady || PauseMenu.IsReading ||
                MarketSettings.InputBlocked || (hiding && hiding.IsHidden) || (game && (game.failed || game.finished));
            if(blocked)
            {
                if(cue!=Cue.None)FinishCue();
                nextAttempt=Mathf.Max(nextAttempt,Time.time+10);
            }
            else DriveCues(dt);
            Mix(dt,danger);
        }
        void OnEnable()
        {
            if(!live)return;
            foreach(var e in new[]{ballast,air,compressor})if(e.source && e.source.clip)e.source.Play();
            circuitClock=0;
        }
        void OnDisable()
        {
            if(!live)return;
            FinishCue();
            StopAudio();
            if(lastGain>=0 && Mathf.Approximately(Flashlight.SceneDim,lastGain))Flashlight.SceneDim=sceneGain;
            lastGain=-1f;
            if(focus)focus.shadows=LightShadows.None;
            if(motes)motes.gameObject.SetActive(false);
            if(gameObject.scene==SceneManager.GetActiveScene()){
                power=0;
                ApplyPower();
            }
        }
        void OnDestroy(){if(glow)Destroy(glow);}
    }
}
