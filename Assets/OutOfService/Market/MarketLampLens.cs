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
            // 발광(_EMISSION) 키워드가 꺼진 렌즈 재질은 _EmissionColor 를 읽지 않는다: 블록을 넣어도 화면은 그대로이고,
            // 블록이 붙은 렌더러는 SRP Batcher·GPU Resident Drawer 에서 빠져 하나씩 따로 그려진다 (마트 렌즈 393개). 그런 렌즈는 끈다
            var lens=GetComponent<Renderer>();
            var lensMaterial=lens?lens.sharedMaterial:null;
            if(lensMaterial&&lensMaterial.shader&&lensMaterial.shader.keywordSpace.FindKeyword("_EMISSION").isValid&&!lensMaterial.IsKeywordEnabled("_EMISSION")){enabled=false;return;}
            face=lens;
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
