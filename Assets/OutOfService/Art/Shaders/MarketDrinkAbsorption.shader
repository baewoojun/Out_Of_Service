Shader "OutOfService/Drink absorption"
{
    Properties { _Transmittance("Light through a full bottle", Vector)=(.7,.4,.15,1) }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+2"}
        Pass
        {
            Name "LiquidAbsorption"
            Tags {"LightMode"="UniversalForward"}
            // Beer-Lambert transmission multiplies: rows of full bottles can be
            // combined by shelf sector without sorting each bottle in that sector.
            Blend DstColor Zero
            ColorMask RGB
            Cull Back
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Transmittance;
            CBUFFER_END
            struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half height:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
            Varyings Vert(Attributes v){
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o=(Varyings)0;UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=TransformObjectToWorldNormal(v.normalOS);
                o.height=v.uv.y;return o;
            }
            half4 Frag(Varyings v):SV_Target{
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(v);
                half facing=saturate(dot(normalize(v.normalWS),GetWorldSpaceNormalizeViewDir(v.positionWS)));
                half width=1-.64*smoothstep(.736,.939,v.height)-.19*(1-smoothstep(.01,.10,v.height));
                half lengthInLiquid=width*sqrt(max(.024,facing));
                half3 transmission=exp2(log2(max(_Transmittance.rgb,.002))*lengthInLiquid);
                return half4(transmission,1);
            }
            ENDHLSL
        }
    }
}

