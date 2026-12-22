using System.Collections.Generic;
using UnityEngine;

namespace OutOfService
{
    // All rays from the eye to the complete display must cross an authored solid
    // floor before we hide a sector. Open atria and stair wells stay visible.
    public sealed class MarketWestSlabVisibility : MonoBehaviour
    {
        public Bounds[] slabs;
        Bounds[] coverage;
        public Renderer[] staticStock;
        public Light[] staticLights;
        sealed class Sector
        {
            public uint above,below;
            public Renderer[] renderers;
            public bool hidden;
            public Bounds volume;
        }
        Sector[] sectors;
        uint[] lightAbove,lightBelow;
        bool[] lightHidden;
        Camera view;
        bool projection;
        Vector3 sampledEye=new Vector3(float.PositiveInfinity,0,0);
        uint lastAbove=uint.MaxValue,lastBelow=uint.MaxValue;
        public int LastRendererChanges { get; private set; }
        public int TotalRendererChanges { get; private set; }
        public int SectorCount=>sectors==null?0:sectors.Length;
        // Join only the common strip of touching, coplanar floor pieces. Never encapsulate
        // their outer rectangle: an L-shaped pair may border a stair or the open atrium.
        // Authored slabs remain unchanged. Each union is itself a fully covered rectangle.
        public static Bounds[] ContiguousCoverage(Bounds[] source)
        {
            if(source==null||source.Length==0)return System.Array.Empty<Bounds>();
            var result=new List<Bounds>(source);
            for(int i=1;i<result.Count&&result.Count<32;i++)
            for(int j=0;j<i&&result.Count<32;j++){
                var a=result[i];var b=result[j];
                if(a.min.y!=b.min.y||a.max.y!=b.max.y)continue;
                var lo=Vector3.Max(a.min,b.min);var hi=Vector3.Min(a.max,b.max);
                if(lo.x>hi.x||lo.z>hi.z)continue;
                for(int k=0;k<=2&&result.Count<32;k+=2){
                    var x=lo;var y=hi;
                    x[k]=Mathf.Min(a.min[k],b.min[k]);
                    y[k]=Mathf.Max(a.max[k],b.max[k]);
                    if(y.x-x.x<.4f||y.z-x.z<.4f)continue;
                    bool contained=false;
                    for(int r=0;r<result.Count;r++){
                        if(result[r].Contains(x)&&result[r].Contains(y)){contained=true;break;}
                    }
                    if(contained)continue;
                    var span=new Bounds();
                    span.SetMinMax(x,y);
                    result.Add(span);
                }
            }
            return result.ToArray();
        }
        void Start()
        {
            coverage=transform.Find("Homeway closing shift")?ContiguousCoverage(slabs):slabs;
            var grouped=new Dictionary<(ulong mask,Vector3Int cell),List<Renderer>>();
            // Model imports are not part of the original sector bake. Use the same conservative
            // floor masks for fixed details. Moving props and the atrium remain visible.
            var shift=transform.Find("Homeway closing shift");
            projection=shift;
            if(shift){
                var merged=new HashSet<Renderer>(staticStock);
                foreach(var item in shift.GetComponentsInChildren<MeshRenderer>()){
                    // Fixed LOD proxies are nested under the full mesh. The same slab
                    // must hide both when the camera crosses the floor above the shop.
                    var parent=item.transform.parent;
                    bool stockChild=parent.parent==shift && parent.TryGetComponent<LODGroup>(out _);
                    if((parent!=shift && !stockChild) || item.GetComponent<MarketLampLens>() ||
                       item.name is "Rolling cart" or "Counter service" or "Carrier PendantTasting" ||
                       item.name.StartsWith("Loose pack",System.StringComparison.Ordinal))continue;
                    merged.Add(item);
                }
                staticStock=new Renderer[merged.Count];
                merged.CopyTo(staticStock);
            }
            foreach(var renderer in staticStock)if(renderer) {
                var box=renderer.bounds;
                Masks(box,out uint a,out uint b);
                if(a==0&&b==0 && !projection)continue;
                var c=box.center;
                var cell=projection ? Vector3Int.FloorToInt(new Vector3(c.x/8,c.y/5,c.z/8)) : default;
                var key=(((ulong)a<<32)|b,cell);
                if(!grouped.TryGetValue(key,out var list)){list=new List<Renderer>();grouped.Add(key,list);}
                list.Add(renderer);
            }
            sectors=new Sector[grouped.Count];int index=0;
            foreach(var pair in grouped){
                var volume=pair.Value[0].bounds;
                foreach(var item in pair.Value)volume.Encapsulate(item.bounds);
                sectors[index++]=new Sector{above=(uint)(pair.Key.mask>>32),below=(uint)pair.Key.mask,
                    renderers=pair.Value.ToArray(),volume=volume};
            }
            lightAbove=new uint[staticLights.Length];lightBelow=new uint[staticLights.Length];lightHidden=new bool[staticLights.Length];
            for(int i=0;i<staticLights.Length;i++)if(staticLights[i]) {
                var light=staticLights[i];
                if(light.type!=LightType.Spot||Vector3.Angle(light.transform.forward,Vector3.down)+light.spotAngle*.5f>=89)continue;
                var bounds=new Bounds(light.transform.position-Vector3.up*light.range*.5f,new Vector3(light.range*2,light.range,light.range*2));
                Masks(bounds,out lightAbove[i],out lightBelow[i]);
                for(int j=0;j<coverage.Length&&j<32;j++) {
                    var s=coverage[j];
                    if(bounds.min.x>=s.min.x&&bounds.max.x<=s.max.x&&bounds.min.z>=s.min.z&&bounds.max.z<=s.max.z&&light.transform.position.y>s.max.y+.1f)lightAbove[i]|=1u<<j;
                }
            }
        }
        void Masks(Bounds b,out uint up,out uint down)
        {
            up=down=0;
            for(int j=0;j<coverage.Length&&j<32;j++) {
                var s=coverage[j];
                if(b.min.x<s.min.x||b.max.x>s.max.x||b.min.z<s.min.z||b.max.z>s.max.z)continue;
                if(b.min.y>=s.max.y+.001f)up|=1u<<j;
                if(b.max.y<=s.min.y-.001f)down|=1u<<j;
            }
        }
        // Project the extreme corners of a closed box on the mid-plane of a slab.
        // Padding covers every eye position before the next sample, including jumps.
        // A projected rectangle must fit ONE contiguous rectangle, never its union AABB.
        bool Blocked(Vector3 eye,Bounds volume)
        {
            var lo=volume.min;var hi=volume.max;
            const float pad=.42f;
            foreach(var s in coverage){
                float y=s.center.y;
                bool under=eye.y<y;
                float distance=Mathf.Abs(eye.y-y);
                if(distance<pad+s.extents.y)continue;
                float close=under?lo.y-y:y-hi.y;
                if(close<.01f+s.extents.y)continue;
                float far=under?hi.y-y:y-lo.y;
                float t0=(distance-pad)/(distance-pad+far);
                float t1=(distance+pad)/(distance+pad+close);
                var a=s.min;var b=s.max;
                if(Inside(eye.x,lo.x,hi.x,t0,t1,a.x,b.x) &&
                   Inside(eye.z,lo.z,hi.z,t0,t1,a.z,b.z))return true;
            }
            return false;
            static bool Inside(float origin,float min,float max,float left,float right,float start,float end){
                float x=min-origin,y=max-origin;
                return origin+x*(x<0?right:left)>start+1.22f && origin+y*(y>0?right:left)<end-1.22f;
            }
        }

        void LateUpdate()
        {
            LastRendererChanges=0;
            if(!view)view=Camera.main;
            if(!view||sectors==null)return;
            Vector3 eye=view.transform.position;
            var delta=eye-sampledEye;
            bool sameSample=delta.x*delta.x+delta.z*delta.z<1.39f && Mathf.Abs(delta.y)<.38f;
            uint up=0,down=0;
            for(int i=0;i<coverage.Length&&i<32;i++) {
                var s=coverage[i];
                if(eye.x<=s.min.x+.1f||eye.x>=s.max.x-.1f||eye.z<=s.min.z+.1f||eye.z>=s.max.z-.1f)continue;
                if(eye.y>s.max.y+.1f)up|=1u<<i;
                if(eye.y<s.min.y-.1f)down|=1u<<i;
            }
            bool sameMasks=up==lastAbove&&down==lastBelow;
            if(sameMasks && (!projection||sameSample))return;
            sampledEye=eye;
            foreach(var sector in sectors) {
                bool hidden=((sector.above&down)|(sector.below&up))!=0 ||
                    (projection && Blocked(eye,sector.volume));
                if(sector.hidden==hidden)continue;
                foreach(var renderer in sector.renderers)if(renderer){renderer.forceRenderingOff=hidden;LastRendererChanges++;}
                sector.hidden=hidden;
            }
            if(sameMasks){TotalRendererChanges+=LastRendererChanges;return;}
            for(int i=0;i<staticLights.Length;i++)if(staticLights[i]) {
                bool hidden=((lightAbove[i]&down)|(lightBelow[i]&up))!=0;
                if(lightHidden[i]==hidden)continue;
                staticLights[i].enabled=!hidden;lightHidden[i]=hidden;
            }
            TotalRendererChanges+=LastRendererChanges;lastAbove=up;lastBelow=down;
        }
        void OnDisable()
        {
            if(sectors!=null)foreach(var sector in sectors){if(sector.hidden)foreach(var renderer in sector.renderers)if(renderer)renderer.forceRenderingOff=false;sector.hidden=false;}
            if(staticLights!=null&&lightHidden!=null)for(int i=0;i<staticLights.Length;i++)if(lightHidden[i]){if(staticLights[i])staticLights[i].enabled=true;lightHidden[i]=false;}
            lastAbove=lastBelow=uint.MaxValue;
        }
    }
}
