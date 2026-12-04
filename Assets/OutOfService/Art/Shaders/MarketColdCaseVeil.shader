Shader "OutOfService/Cold Case Veil"
{
    Properties
    {
        _Tint("Cold air colour", Color) = (0.62,0.77,0.81,1)
        _Density("Density", Range(0,0.22)) = 0.07
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Density;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.uv=input.uv;
                return output;
            }
            float Hash(float2 p)
            {
                p=frac(p*float2(0.123,0.147));
                p+=dot(p,p.yx+23.19);
                return frac(p.x*p.y*31.7);
            }
            float Mist(float2 p)
            {
                float2 c=floor(p),f=frac(p);
                f=f*f*(3.0-2.0*f);
                return lerp(lerp(Hash(c),Hash(c+float2(1,0)),f.x),
                    lerp(Hash(c+float2(0,1)),Hash(c+1),f.x),f.y);
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv=input.uv;
                float t=_Time.y;
                float ends=smoothstep(0,.2,uv.x)*(1-smoothstep(.8,1,uv.x));
                float flow=Mist(float2(uv.x*10+t*.31,uv.y*4+t*.17));
                float curls=Mist(float2(uv.x*22+t*.47,uv.y*6+flow*1.5+t*.089));
                float height=smoothstep(0,.19,uv.y)*(1-smoothstep(.34,.93,uv.y+flow*.11));
                float alpha=ends*height*smoothstep(.35,.82,flow*.72+curls*.28)*_Density;
                return half4(_Tint.rgb,alpha);
            }
            ENDHLSL
        }
    }
}
