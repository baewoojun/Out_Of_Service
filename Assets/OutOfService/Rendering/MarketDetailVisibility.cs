using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace OutOfService
{
    // Only static decorative batches. Doors, pickups, architecture, signs and collision are never culled.
    public sealed class MarketDetailVisibility : MonoBehaviour
    {
        // V7 also ships in projects without the two optional camera culling layers.
        // Distances are to the nearest point of the sector, not its centre.
        const float FineDistance=14f, StockDistance=24f;
        public const float FilmDistance=5.5f;
        const float FilmLeave=FilmDistance+1.5f;
        bool isClosing;
        public Renderer[] details;
        public Renderer[] portableStock;
        public MeshRenderer[] clothSamples;
        public MarketClosingStock aisleStock;
        public MeshFilter[] shelfFilters;
        struct FixedShelf
        {
            public MeshFilter filter;
            public Mesh full, distant;
            public Bounds volume;
            public float nearSq, farSq;
            public bool reduced;
        }
        FixedShelf[] shelves;
        Bounds[] stockBounds;
        bool[] stockVisible;
        public float visibleDistance=34f;
        Bounds[] bounds;
        bool[] visible;
        // Some imported V7 scenes have no named layer for fine transparent stock.
        // Use the builder's fixed-stock index, which already excludes interactive rigidbodies.
        struct Film
        {
            public Renderer renderer;
            public Vector3 center;
            public float nearSq,farSq;
            public bool shown;
        }
        Film[] films;
        Camera view;
        float nextCheck;
        Vector3 lastEye=new Vector3(float.PositiveInfinity,0,0);
        public bool optimized=true;
        public void Configure(bool value)
        {
            optimized=value;
            if(!view)view=Camera.main;
            int layer=LayerMask.NameToLayer("Market Small Props");
            if(view && layer>=0)
            {
                var distances=view.layerCullDistances;
                bool closing=transform.Find("Homeway closing shift");
                distances[layer]=value?(closing?FineDistance:18):0;
                int stockLayer=LayerMask.NameToLayer("Market Stock Silhouettes");
                if(stockLayer>=0)distances[stockLayer]=value?(closing?StockDistance:32):0;
                view.layerCullDistances=distances;
                var player=view.GetComponentInParent<MarketPlayer>();
                var torch=player ? player.flashlight : view.GetComponent<Light>();
                if(torch && torch.type==LightType.Spot)
                {
                    // Bottle caps and package folds cast fine shadows in the close beam.
                    // Doors, the monster and shelf frames keep their full shadow distance.
                    var shadowDistances=torch.layerShadowCullDistances;
                    shadowDistances[layer]=value?9f:0f;
                    if(stockLayer>=0)shadowDistances[stockLayer]=value?9f:0f;
                    torch.layerShadowCullDistances=shadowDistances;
                    var shadows=torch.GetUniversalAdditionalLightData();
                    // Visibility A/B must not switch shadow shader variants or
                    // silently change filtering quality while restoring renderers.
                    shadows.softShadowQuality=SoftShadowQuality.Medium;
                    shadows.additionalLightsShadowResolutionTier=UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh;
                }
            }
            // A/B validation must really restore all decorative sectors when
            // optimization is disabled, including sectors hidden on the last floor.
            Refresh();
        }
        void Start()
        {
            if(transform.Find("Homeway closing shift"))
            {
                isClosing=true;
                visibleDistance=Mathf.Min(FineDistance,visibleDistance);
                CacheBottleFilms();
                CacheFixedShelves();
                CacheAssemblyTrim();
            }
            view=Camera.main;bounds=new Bounds[details.Length];visible=new bool[details.Length];
            for(int i=0;i<details.Length;i++)if(details[i]){
                bounds[i]=details[i].bounds;
                visible[i]=details[i].enabled;
            }
            if (LayerMask.NameToLayer("Market Stock Silhouettes") < 0 && portableStock != null)
            {
                stockBounds = new Bounds[portableStock.Length];
                stockVisible = new bool[portableStock.Length];
                for (int i = 0; i < portableStock.Length; i++)
                {
                    if (!portableStock[i]) continue;
                    stockBounds[i] = portableStock[i].bounds;
                    stockVisible[i] = portableStock[i].enabled;
                }
            }
            Configure(optimized);
        }
        // Avoid thousands of managed-to-native Bounds.SqrDistance calls on the
        // approach to an aisle. Bounds are cached once for the fixed merchandise.
        static float DistanceSquared(in Bounds box,Vector3 eye)
        {
            var v=eye-box.center;var e=box.extents;
            float x=Mathf.Max(Mathf.Abs(v.x)-e.x,0f);
            float y=Mathf.Max(Mathf.Abs(v.y)-e.y,0f);
            float z=Mathf.Max(Mathf.Abs(v.z)-e.z,0f);
            return x*x+y*y+z*z;
        }
        void Update(){if(optimized && view && Time.unscaledTime>=nextCheck && (view.transform.position-lastEye).sqrMagnitude>.16f){nextCheck=Time.unscaledTime+.15f;Refresh();}}
        public void Refresh()
        {
            if(view==null||bounds==null)return;
            Vector3 p=view.transform.position;lastEye=p;
            float near=visibleDistance*visibleDistance,far=(visibleDistance+3f)*(visibleDistance+3f);
            for(int i=0;i<details.Length;i++)
            {
                bool show=!optimized || DistanceSquared(bounds[i],p)<(visible[i]?far:near);
                if(visible[i]==show)continue;
                visible[i]=show;
                if(details[i])details[i].enabled=show;
            }
            RefreshPortableStock(p);
            RefreshBottleFilms(p, optimized);
            RefreshFixedShelves(p,optimized);
            RefreshAssemblyTrim(p,optimized);
        }

        void CacheFixedShelves()
        {
            if(!aisleStock || shelfFilters==null || aisleStock.levels==null ||
               shelfFilters.Length!=aisleStock.levels.Length)return;
            var garments=aisleStock.apparel;
            bool rails=garments!=null && clothSamples!=null;
            shelves=new FixedShelf[shelfFilters.Length+(rails?clothSamples.Length:0)];
            int used=0;
            for(int i=0;i<shelfFilters.Length;i++){
                var filter=shelfFilters[i];
                var pair=aisleStock.levels[i];
                if(!filter || !pair.full || !pair.distant || filter.sharedMesh!=pair.full ||
                   !filter.TryGetComponent<MeshRenderer>(out var renderer) || renderer.isPartOfStaticBatch ||
                   filter.GetComponentInParent<MarketProduct>() || filter.GetComponentInParent<Rigidbody>())continue;
                float radius=pair.range;
                shelves[used++]=new FixedShelf{filter=filter,volume=renderer.bounds,full=pair.full,
                    distant=pair.distant,nearSq=radius*radius,farSq=(radius+1.25f)*(radius+1.25f)};
            }
            if(rails){
                var catalogue=new Dictionary<Mesh,MarketClosingStock.Level>(garments.Length);
                foreach(var item in garments)if(item.full && item.distant)catalogue[item.full]=item;
                foreach(var r in clothSamples){
                    if(!r || !r.enabled || r.isPartOfStaticBatch || !r.TryGetComponent<MeshFilter>(out var f) ||
                       !f.sharedMesh || !catalogue.TryGetValue(f.sharedMesh,out var item) ||
                       r.GetComponentInParent<MarketProduct>() || r.GetComponentInParent<Rigidbody>() ||
                       r.GetComponentInParent<MarketInteractable>())continue;
                    float enter=item.range, leave=enter+1.6f;
                    shelves[used++]=new FixedShelf{filter=f,volume=r.bounds,full=item.full,
                        distant=item.distant,nearSq=enter*enter,farSq=leave*leave};
                }
            }
            System.Array.Resize(ref shelves,used);
        }

        // The nearest point of the complete bay determines detail. Enter full detail
        // before reaching the shelf, lower it later when retreating, never hide a row.
#if HOMEWAY_PROFILE
        [System.NonSerialized] public bool measureFullShelves;
#endif
        void RefreshFixedShelves(Vector3 eye,bool limit)
        {
#if HOMEWAY_PROFILE
            if(measureFullShelves)limit=false;
#endif
            if(shelves==null)return;
            for(int i=0;i<shelves.Length;i++){
                ref FixedShelf row=ref shelves[i];
                bool reduce=limit && DistanceSquared(row.volume,eye)>(row.reduced?row.nearSq:row.farSq);
                if(row.reduced==reduce || !row.filter)continue;
                if(row.filter.sharedMesh!=(row.reduced?row.distant:row.full)){
                    row.filter=null;
                    continue;
                }
                row.filter.sharedMesh=reduce?row.distant:row.full;
                row.reduced=reduce;
            }
        }

        // The add-on bag and door assemblies predate the scene's fixed-stock
        // index. Keep the carrier, latch, glass, handles and all physics live.
        // Only trims outside that index are owned by this pass.
        struct AssemblyTrim
        {
            public Bounds volume;
            public Renderer[] pieces;
            public float enter,leave;
            public bool hidden;
        }
        AssemblyTrim[] trims;
        void CacheAssemblyTrim()
        {
            if(!TryGetComponent<MarketWestSlabVisibility>(out var sectors) || sectors.staticStock==null)return;
            var reserved=new HashSet<Renderer>(sectors.staticStock);
            if(details!=null)reserved.UnionWith(details);
            if(portableStock!=null)reserved.UnionWith(portableStock);
            var groups=new List<AssemblyTrim>(150);
            var found=new List<MeshRenderer>(32);
            var pieces=new List<Renderer>(16);
            var visited=new HashSet<Transform>();
            void Register(Transform holder,bool accessory,float radius,float motion){
                if(!holder || holder==transform || !visited.Add(holder))return;
                holder.GetComponentsInChildren(false,found);
                pieces.Clear();
                Bounds area=default;
                foreach(var item in found){
                    if(!item.enabled || item.forceRenderingOff || reserved.Contains(item))continue;
                    bool match=accessory ? item.name is
                        "retained strap hardware pin" or "maker tab two woven threads" or
                        "die cast zipper carriage" or "folded zipper pull tab" or
                        "stitched lower gusset binding" or "small stitched blank maker patch" or
                        "setback teeth seam" or "stitched strap fold and attachment"
                        : item.name is "upper hinge pin" or "lower hinge pin" or "through glass handle boss" or
                          "handle fixing rosette" or "door rubber gasket left" or "door rubber gasket right" or
                          "door rubber gasket top" or "door rubber gasket bottom" or "narrow inner haze stripe" or
                          "door upper condensation";
                    if(!match || item.GetComponentInParent<MarketProduct>() ||
                        item.GetComponentInParent<Rigidbody>())continue;
                    if(pieces.Count==0)area=item.bounds;
                    else area.Encapsulate(item.bounds);
                    reserved.Add(item);
                    pieces.Add(item);
                }
                if(pieces.Count==0)return;
                // Include the entire door travel. Never depend on today's hinge
                // angle or the eye moving while a door is opening.
                area.Expand(2*motion);
                groups.Add(new AssemblyTrim{volume=area,pieces=pieces.ToArray(),
                    enter=radius*radius,leave=(radius+2)*(radius+2)});
            }
            if(clothSamples!=null)foreach(var sample in clothSamples)
                if(sample && sample.name=="sewn load-bearing fabric panels" &&
                   sample.transform.parent && sample.transform.parent.name=="sewn or folded stock model")
                    Register(sample.transform.parent,true,11f,0);
            foreach(var leaf in GetComponentsInChildren<MarketSwingDoor>())
                Register(leaf.transform,false,15f,2.8f);
            foreach(var leaf in GetComponentsInChildren<MarketSlidingDoor>())
                Register(leaf.transform,false,13f,leaf.transform.TransformVector(leaf.openOffset).magnitude+.25f);
            trims=groups.ToArray();
        }

        void RefreshAssemblyTrim(Vector3 eye,bool limit)
        {
            if(trims==null)return;
            for(int i=0;i<trims.Length;i++){
                ref var g=ref trims[i];
                bool hidden=limit && DistanceSquared(g.volume,eye)>(g.hidden?g.enter:g.leave);
                if(hidden==g.hidden)continue;
                g.hidden=hidden;
                foreach(var r in g.pieces)if(r)r.forceRenderingOff=hidden;
            }
        }

        void CacheBottleFilms()
        {
            if (!TryGetComponent<MarketWestSlabVisibility>(out var sectors) || sectors.staticStock == null) return;
            var list = new List<Film>();
            var radii = new Dictionary<Material,float>();
            foreach (var r in sectors.staticStock)
            {
                if (!r || !r.enabled) continue;
                var material = r.sharedMaterial;
                if (!material) continue;
                if(!radii.TryGetValue(material,out float radius)){
                    // Only secondary transparent skins, never the product, printed face,
                    // moving doors, fixture glass or the ice well. Cache once per material.
                    radius=material.name switch {
                        "clear beverage PET v1" => FilmDistance,
                        "clear chiller display film with diffused highlights" or
                        "compact paper clear polyethylene" or "clear creased chiller wrap" or
                        "clear optical lens" => 10f,
                        "clear pressed preserve glass with amber rim True" or
                        "clear pressed preserve glass with amber rim False" => 14f,
                        _ => 0
                    };
                    radii.Add(material,radius);
                }
                // Keep product bodies, full outfits, rims, shelf cards and transparent
                // moving panels. Only the trim on fixed merchandise gets a short LOD.
                if(radius!=FilmDistance && radius>0 && r.name is not ("thermoformed lid with rounded rim" or
                    "clear overwrap and top window" or "clear sealed cucumber sleeve" or
                    "fitted glass lens pairs" or "transparent pocket multipack overwrap" or
                    "moulded transparent preserve jar"))continue;
                if(radius<=0 && r.bounds.extents.sqrMagnitude<.24f){
                    radius=r.name switch {
                        "retained strap hardware pin" or "maker tab two woven threads" or
                        "die cast zipper carriage" or "folded zipper pull tab" or
                        "raised replaceable bridge pad" or "topstitch following fabric" or
                        "button row on draped placket" or "small stitched blank maker patch" or
                        "setback teeth seam" or "handle fixing rosette" or "through glass handle boss" or
                        "ceiling mounting collar" or "cable tray folded splice" => 10f,
                        "folded knit neck binding" or "stitched lower gusset binding" or
                        "stitched strap fold and attachment" or "discontinuous contrast sewn welt" or
                        "front pocket folded zip tape" or "top opening zipper textile tape" or
                        "single molded transparent punnet ribs" or "clear tomato clamshell" or
                        "stretched tray film with a formed edge" or "content shaped retail film" or
                        "clear formed gel pen blister" => 14f,
                        _=>0f
                    };
                }
                if(radius<=0 || r.GetComponentInParent<MarketProduct>() || r.GetComponentInParent<Rigidbody>() ||
                    r.GetComponentInParent<MarketInteractable>())continue;
                float leave=radius+(FilmLeave-FilmDistance);
                list.Add(new Film { renderer = r, center = r.bounds.center, shown = true,
                    nearSq=radius*radius,farSq=leave*leave });
            }
            films = list.ToArray();
        }

        void RefreshBottleFilms(Vector3 eye, bool limit)
        {
            if (films == null) return;
            for (int i = 0; i < films.Length; i++)
            {
                ref Film f = ref films[i];
                // Leave caps, liquid, labels and silhouettes intact. Hysteresis keeps the
                // transparent highlights stable while moving along the edge of the aisle.
                bool show = !limit || (f.center - eye).sqrMagnitude <
                    (f.shown ? f.farSq : f.nearSq);
                if (show == f.shown) continue;
                f.shown = show;
                if (f.renderer) f.renderer.enabled = show;
            }
        }

        void RefreshPortableStock(Vector3 eye)
        {
            if (stockBounds == null) return;
            float near = isClosing ? StockDistance : 32f, far=near+3f;
            for (int i = 0; i < stockBounds.Length; i++)
            {
                bool show = !optimized ||
                    DistanceSquared(stockBounds[i],eye) < (stockVisible[i] ? far * far : near * near);
                if (show == stockVisible[i]) continue;
                stockVisible[i] = show;
                if (portableStock[i]) portableStock[i].enabled = show;
            }
        }

        void OnDisable(){
            RefreshFixedShelves(default,false);
            RefreshAssemblyTrim(default,false);
            RefreshBottleFilms(default, false);
            if(details==null)return;
            for(int i=0;i<details.Length;i++)if(details[i]){
                details[i].enabled=true;
                if(visible!=null)visible[i]=true;
            }
            if (stockVisible != null)
                for (int i = 0; i < stockVisible.Length; i++)
                {
                    if (portableStock[i]) portableStock[i].enabled = true;
                    stockVisible[i] = true;
                }
            lastEye=new Vector3(float.PositiveInfinity,0,0);
        }
    }
}
