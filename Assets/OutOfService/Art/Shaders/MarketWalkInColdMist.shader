Shader "OutOfService/Walk-in Cold Mist"
{
    Properties
    {
        _Tint ("Cold air colour", Color) = (0.65, 0.75, 0.80, 1)
        _DepthFeather ("Surface blend distance", Range(0.02, 0.6)) = 0.26
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _DepthFeather;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float eyeDepth : TEXCOORD1;
                float3 centerNoise : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.eyeDepth = -TransformWorldToView(world).z;
                output.centerNoise = world * 1.3;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half Hash(float2 p)
            {
                p = frac(p * float2(.1031, .1173));
                p += dot(p, p.yx + 19.19);
                return frac((p.x + p.y) * p.x * 13.13);
            }

            half Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                    lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                // Remove the card silhouette before the depth and noise work.
                float edge = 1.0 - smoothstep(.23, .98, length(p));
                clip(edge - .004);

                float sceneZ = SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS));
                float sceneEyeDepth = LinearEyeDepth(sceneZ, _ZBufferParams);
                float surfaceFade = smoothstep(0, _DepthFeather, sceneEyeDepth - input.eyeDepth);
                float nearFade = smoothstep(.20, .82, input.eyeDepth);
                float farFade = 1.0 - smoothstep(9.0, 16.0, input.eyeDepth);
                float t = _Time.y;
                float2 flow = input.uv * float2(4.7, 3.8) +
                    input.centerNoise.xz + float2(t * .21, t * -.10);
                half rolls = Noise(flow);
                half wisps = Noise(flow * 2.04 + float2(rolls * 1.9, .66));
                half density = smoothstep(.21, .79, rolls * .68 + wisps * .32);
                half alpha = input.color.a * _Tint.a * edge * edge * density * surfaceFade * nearFade * farFade;
                return half4(_Tint.rgb * input.color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
