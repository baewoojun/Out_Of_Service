using UnityEngine;

namespace OutOfService
{
    [DefaultExecutionOrder(220)]
    public sealed class MarketLampLens : MonoBehaviour
    {
        public Light source;
        Renderer face;
        MaterialPropertyBlock block;
        Color radiance;
        float nominal, last=-1;
        static readonly int Emission=Shader.PropertyToID("_EmissionColor");

        void Start()
        {
            face=GetComponent<Renderer>();
            radiance=face.sharedMaterial.GetColor(Emission);
            nominal=Mathf.Max(source.intensity,.001f);
            block=new MaterialPropertyBlock();
            Refresh();
        }
        void LateUpdate(){Refresh();}
        public void Refresh()
        {
            if(!face)return;
            float power=source && source.isActiveAndEnabled?Mathf.Clamp01(source.intensity/nominal):0;
            if(Mathf.Abs(last-power)<.002f)return;
            last=power;
            face.GetPropertyBlock(block);
            block.SetColor(Emission,radiance*power);
            face.SetPropertyBlock(block);
        }
    }
}
