// 평면 거울: 반사 카메라가 그린 화면(_MainTex)을, 거울 표면 각 점을 그 카메라로 투영한 위치에서 읽는다.
// (Mirror.cs 가 _MirrorVP 와 _MainTex 를 매 프레임 넣어 줌)
Shader "OutOfService/Mirror"
{
    Properties
    {
        _MainTex ("Reflection (자동)", 2D) = "black" {}
        _Tint ("거울 색 (약간 푸르스름·어둡게)", Color) = (0.88, 0.92, 0.94, 1)
        _Dirt ("얼룩 텍스처", 2D) = "white" {}
        _DirtStrength ("얼룩 정도", Range(0, 1)) = 0.15
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Mirror"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off // Quad 방향과 상관없이 보이게 (뒤쪽은 반사 카메라의 비스듬한 근평면이 잘라냄)

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Dirt); SAMPLER(sampler_Dirt);
            float4x4 _MirrorVP;

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Dirt_ST;
                float4 _Tint;
                float _DirtStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(i.uv, _Dirt);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float4 c = mul(_MirrorVP, float4(i.positionWS, 1.0));
                float2 uv = c.xy / c.w * 0.5 + 0.5;
                half3 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb * _Tint.rgb;
                half dirt = SAMPLE_TEXTURE2D(_Dirt, sampler_Dirt, i.uv).r;
                col *= lerp(1.0, dirt, _DirtStrength);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
