using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace OutOfService
{
    public sealed partial class MarketClosingShift
    {
        // Three nearest-source beds, one story voice, one contact layer. Never mute the game mixer.
        readonly Dictionary<string,AudioClip> sounds = new();
        sealed class Emitter
        {
            internal AudioSource source;
            internal AudioLowPassFilter filter;
            internal float transmission=1;
            internal V position;
        }
        Emitter ballast,air,compressor,story,foot;
        AudioEchoFilter echo;
        float mixClock,quiet=1,level,voiceVolume;
        int step;
        static readonly V[] machinery={
            new(-11,2.5f,32.4f),new(-1,2.5f,32.4f),new(13,2.5f,32.4f),new(-6,2.4f,41),
            new(-27,1,29),new(-38,1,29),new(41,2.4f,38),new(46,-2.3f,-16),new(-40,-2,4)
        };

        Emitter Voice(string id,float range,string clip=null)
        {
            var node=new GameObject("Homeway / "+id);
            node.transform.SetParent(transform,false);
            var s=node.AddComponent<AudioSource>();
            s.playOnAwake=false;s.volume=0;s.spatialBlend=1;s.dopplerLevel=0;
            s.rolloffMode=AudioRolloffMode.Linear;s.maxDistance=range;s.minDistance=1.8f;
            s.spread=clip!=null?61:18;s.priority=clip!=null?215:164;
            if(clip!=null && sounds.TryGetValue(clip,out var loop)){
                s.loop=true;s.clip=loop;s.timeSamples=random.Next(loop.samples);s.Play();
            }
            var f=node.AddComponent<AudioLowPassFilter>();
            f.lowpassResonanceQ=1;
            return new Emitter{source=s,filter=f};
        }
        void SetUpAudio()
        {
            foreach(var clip in Resources.LoadAll<AudioClip>("ClosingAudio"))sounds[clip.name]=clip;
            ballast=Voice("electrical",9,"ballast");air=Voice("return air",16,"duct");
            compressor=Voice("motor",18,"compressor");story=Voice("empty store",25);foot=Voice("surface",4);
            echo=story.source.gameObject.AddComponent<AudioEchoFilter>();
            echo.dryMix=1;echo.wetMix=.12f;echo.decayRatio=.19f;
            step=walker?walker.StepCount:0;
        }
        void StopAudio()
        {
            foreach(var e in new[]{ballast,air,compressor,story,foot})if(e.source)e.source.Stop();
        }
        void Position(Emitter e,V point)
        {
            e.position=point;
            e.source.transform.position=point;
            var diff=point-Ear;
            bool blocked=diff.sqrMagnitude>1 && Physics.Raycast(Ear,diff.normalized,out var hit,
                diff.magnitude-.24f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(eye.root);
            e.transmission=blocked?.34f:1f;
            e.filter.cutoffFrequency=blocked?1140:14700;
        }
        void NearestBeds()
        {
            float near=float.MaxValue;
            V bulb=Ear+V.up*25;
            foreach(var lamp in lamps)
            {
                if(!lamp || !lamp.enabled || lamp.intensity<.1f)continue;
                var point=lamp.transform.position;
                float distance=(Ear-point).sqrMagnitude;
                if(distance<near){near=distance;bulb=point;}
            }
            Position(ballast,bulb);
            float x=Ear.x<0?-1:1;
            Position(air,new V(x*(floor<0?6.1f:14.3f),floor*5+(floor<0?3.2f:3.8f),
                Mathf.Clamp(Mathf.Round((Ear.z-1.42f)/14+.5f)*14-5.58f,-19.58f,22.42f)));
            near=float.MaxValue;
            var motor=machinery[0];
            foreach(var point in machinery){
                float distance=(Ear-point).sqrMagnitude;
                if(distance<near){near=distance;motor=point;}
            }
            Position(compressor,motor);
            if(story.source.isPlaying)Position(story,story.source.transform.position);
        }
        void Speak(string id,V position,float amount=.36f)
        {
            if(!sounds.TryGetValue(id,out var clip))return;
            Position(story,position);
            echo.delay=floor<0&&Ear.x<-27?139:floor==0?115:78;
            echo.wetMix=floor<0&&Ear.x<-27?.29f:floor>0?.095f:.15f;
            voiceVolume=amount;
            var s=story.source;
            s.clip=clip;s.volume=amount*story.transmission*level;
            s.pitch=id=="closing"?1f:.974f+.052f*(float)random.NextDouble();
            s.Play();
        }
        void Contact()
        {
            if(!walker || step==walker.StepCount)return;
            step=walker.StepCount;
            if(!walker.isActiveAndEnabled || !walker.IsGrounded || (hiding && hiding.IsHidden))return;
            V point=walker.transform.position;
            if(!Physics.Raycast(point+V.up*.18f,V.down,out var hit,.55f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return;
            // The controller still owns cadence, volume and all AI hearing events.
            bool metal=hit.collider.GetComponentInParent<MarketEscalator>() || hit.collider.name.Contains("stair");
            bool soft=floor>0&&point.x<-12 || floor<0&&point.x<-8&&point.x>-27&&point.z<5;
            string id=metal?"sole2":soft?"sole0":"sole1";
            if(!sounds.TryGetValue(id,out var clip))return;
            var s=foot.source;s.transform.position=hit.point+V.up*.06f;
            s.pitch=.94f+(float)random.NextDouble()*.12f;
            s.volume=(metal?.17f:soft?.08f:.106f)*level;
            s.clip=clip;s.Play();
        }
        void Mix(float dt,bool danger)
        {
            var settings=MarketSettings.Instance;
            level=(settings && settings.Current!=null?settings.Current.ambienceVolume:1)*(danger?.32f:1);
            if((mixClock-=dt)<=0){mixClock=.23f;NearestBeds();}
            quiet=Mathf.MoveTowards(quiet,cue==Cue.Silence?0:1,dt*(cue==Cue.Silence?9:1.25f));
            void Bed(Emitter e,float volume){
                e.source.volume=Mathf.MoveTowards(e.source.volume,volume*level*quiet*e.transmission,dt*1.3f);
            }
            Bed(air,.098f);Bed(ballast,.064f+power*.02f);Bed(compressor,.156f);
            story.source.volume=Mathf.MoveTowards(story.source.volume,voiceVolume*story.transmission*level,dt*2.7f);
            Contact();
        }
    }
}
