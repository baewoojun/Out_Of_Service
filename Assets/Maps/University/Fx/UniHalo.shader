// UniHalo.shader — 비상구 등처럼 어둠 속에 켜진 작은 불빛 둘레가 공기에 번져 보이게 한다 (대학교 맵 전용)
Shader "Hanul/UniHalo"
{
    Properties { _Bright ("밝기", Range(0, 1)) = 0.30 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+55" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Halo"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UniAir.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Bright;
            CBUFFER_END

            struct A { float3 center : POSITION; float4 color : COLOR; float3 uv : TEXCOORD0; };   // uv.xy 모서리, z 반지름(m)
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half3 col : TEXCOORD1; float z : TEXCOORD2; float r : TEXCOORD3; };

            V vert(A i)
            {
                V o;
                float3 c = TransformObjectToWorld(i.center);
                float3 to = c - GetCameraPositionWS();
                float dist = length(to);
                float r = i.uv.z;
                float3 p = c - to / max(dist, 0.01) * min(0.12, dist * 0.5) + (UNITY_MATRIX_V[0].xyz * i.uv.x + UNITY_MATRIX_V[1].xyz * i.uv.y) * r * _UniFx;
                o.pos = TransformWorldToHClip(p);
                o.uv = i.uv.xy; o.r = r;
                o.z = -TransformWorldToView(p).z;
                o.col = i.color.rgb * _Bright * UniFog(dist) * saturate(dist * 0.7);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float d = dot(i.uv, i.uv);
                clip(1.0 - d);
                float back = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)), _ZBufferParams) - i.z;
                float soft = saturate(back / (i.r * 0.35) + 0.25);
                float g = (1.0 - d); g = g * g * 0.35 + 0.65 * g * g / (1.0 + 26.0 * d);
                return half4(i.col * g * soft, 0);
            }
            ENDHLSL
        }
    }
}
