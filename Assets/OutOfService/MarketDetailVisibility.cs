using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace OutOfService
{
    // Only static decorative batches. Doors, pickups, architecture, signs and collision are never culled.
    public sealed class MarketDetailVisibility : MonoBehaviour
    {
        public Renderer[] details;
        public Renderer[] portableStock;
        Bounds[] stockBounds;
        bool[] stockVisible;
        public float visibleDistance=34f;
        Bounds[] bounds;
        bool[] visible;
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
                distances[layer]=value?18:0;
                int stockLayer=LayerMask.NameToLayer("Market Stock Silhouettes");
                if(stockLayer>=0)distances[stockLayer]=value?32:0;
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
        void Update(){if(optimized && view && Time.unscaledTime>=nextCheck && (view.transform.position-lastEye).sqrMagnitude>.16f){nextCheck=Time.unscaledTime+.15f;Refresh();}}
        public void Refresh()
        {
            if(view==null||bounds==null)return;
            Vector3 p=view.transform.position;lastEye=p;
            float near=visibleDistance*visibleDistance,far=(visibleDistance+3f)*(visibleDistance+3f);
            for(int i=0;i<details.Length;i++)
            {
                bool show=!optimized || bounds[i].SqrDistance(p)<(visible[i]?far:near);
                if(visible[i]==show)continue;
                visible[i]=show;
                if(details[i])details[i].enabled=show;
            }
            RefreshPortableStock(p);
        }

        void RefreshPortableStock(Vector3 eye)
        {
            if (stockBounds == null) return;
            for (int i = 0; i < stockBounds.Length; i++)
            {
                bool show = !optimized ||
                    stockBounds[i].SqrDistance(eye) < (stockVisible[i] ? 35 * 35 : 32 * 32);
                if (show == stockVisible[i]) continue;
                stockVisible[i] = show;
                if (portableStock[i]) portableStock[i].enabled = show;
            }
        }

        void OnDisable(){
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
