Shader "OutOfService/WorldText"
{
    Properties
    {
        _MainTex("Font Atlas", 2D) = "white" {}
        _Color("Tint", Color) = (1,1,1,1)
        _MinimumIllumination("Minimum illumination", Float) = 0
        _MaximumIllumination("Maximum illumination", Float) = 0
        [HideInInspector] _PrintFace("Print face", Float) = 0
        [HideInInspector] _PrintDepth("Write depth", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite [_PrintDepth]
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _MinimumIllumination;
            float _MaximumIllumination;
            float _PrintFace;
            CBUFFER_END
            struct A { float4 positionOS: POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; float3 positionWS:TEXCOORD1; float3 normalWS:TEXCOORD2; half fog:TEXCOORD3; };
            V vert(A i) { V o; o.positionCS=TransformObjectToHClip(i.positionOS.xyz); o.uv=i.uv; o.color=i.color*_Color; o.positionWS=TransformObjectToWorld(i.positionOS.xyz); o.normalWS=TransformObjectToWorldNormal(float3(0,0,-1)); o.fog=ComputeFogFactor(o.positionCS.z); return o; }
            half4 frag(V i):SV_Target {
                half4 ink=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                half3 normal=normalize(i.normalWS);
                half3 light=max(0,SampleSH(normal))+.035;
                Light main=GetMainLight();light+=main.color*saturate(dot(normal,main.direction));
                #ifdef _ADDITIONAL_LIGHTS
                InputData inputData=(InputData)0;
                inputData.positionWS=i.positionWS;
                inputData.normalWS=normal;
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for(uint lightIndex=0;lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);lightIndex++){
                    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                    Light lamp=GetAdditionalLight(lightIndex,i.positionWS,half4(1,1,1,1));
                    light+=lamp.color*lamp.distanceAttenuation*lamp.shadowAttenuation*saturate(dot(normal,lamp.direction));
                }
                #endif
                uint count=GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light lamp=GetAdditionalLight(lightIndex,i.positionWS,half4(1,1,1,1));
                    light+=lamp.color*lamp.distanceAttenuation*lamp.shadowAttenuation*saturate(dot(normal,lamp.direction));
                LIGHT_LOOP_END
                #endif
                if (_MaximumIllumination > 0)
                    light *= _MaximumIllumination / max(_MaximumIllumination, max(light.r,max(light.g,light.b)));
                half4 print = lerp(half4(i.color.rgb, i.color.a*ink.a),half4(ink.rgb*_Color.rgb,1),_PrintFace);
                return half4(MixFog(print.rgb*max(light,_MinimumIllumination),i.fog),print.a);
            }
            ENDHLSL
        }
    }
}
