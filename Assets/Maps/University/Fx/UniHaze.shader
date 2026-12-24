// UniHaze.shader — 손전등 빛줄기가 공기 속에서 뿌옇게 보이게 한다 (대학교 맵 전용)
// 화면 전체를 덮는 삼각형 하나. 픽셀마다 눈에서 벽까지 가면서 빛줄기 안에 있는 만큼을 더한다.
// 거리 제곱으로 어두워지는 부분은 식으로 풀고(등각 표본), 나머지만 몇 번 나눠 재므로 낮은 품질에서는 5번이면 된다.
Shader "Hanul/UniHaze"
{
    Properties
    {
        _Density ("공기 짙기", Range(0, 0.01)) = 0.0008
        _Reach ("보이는 거리 (m)", Range(2, 40)) = 16
        [NoScaleOffset] _Noise ("뭉게짐 (3D)", 3D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+60" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Haze"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _UNI_LOW
            #include "UniAir.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Density, _Reach;
            CBUFFER_END
            TEXTURE3D(_Noise); SAMPLER(sampler_Noise);

            struct A { float4 pos : POSITION; };
            struct V { float4 pos : SV_POSITION; };

            V vert(A i)
            {
                V o;
                float on = _UniFx * step(0.0001, _UniBeamPos.w);
                float2 p = i.pos.xy;                       // 화면을 덮는 네모의 모서리
            #ifdef _UNI_LOW
                // 낮은 품질: 굵은 빛줄기(원뿔)가 지나는 네모로 줄인다. 그리는 화소가 화면의 1/4 쯤으로 준다
                float4 c = TransformWorldToHClip(_UniBeamPos.xyz);
                float2 lo = c.xy / max(c.w, 0.05), hi = lo;
                float3 x = normalize(cross(_UniBeamDir.xyz, abs(_UniBeamDir.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0))), y = cross(x, _UniBeamDir.xyz);
                for (int k = 0; k < 8; k++)
                {
                    float s, q; sincos(k * 0.7853982, s, q);
                    float4 e = TransformWorldToHClip(_UniBeamPos.xyz + (_UniBeamDir.xyz + (x * q + y * s) * 0.42) * _Reach);
                    float2 n = e.xy / max(e.w, 0.05);
                    lo = min(lo, n); hi = max(hi, n);
                }
                lo = clamp(lo, -1.0, 1.0); hi = clamp(hi, -1.0, 1.0);
                p = lerp(lo, hi, p * 0.5 + 0.5);
            #endif
                o.pos = float4(p * on - (1.0 - on) * 5.0, UNITY_NEAR_CLIP_VALUE, 1.0);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.pos);
                float3 eye = GetCameraPositionWS();
                float3 ray = ComputeWorldSpacePosition(uv, SampleSceneDepth(uv), UNITY_MATRIX_I_VP) - eye;
                float len = length(ray);
                ray /= len;
                float end = min(len, _Reach);

                float3 o = _UniBeamPos.xyz - eye;
                float mid = dot(o, ray);
                float D = sqrt(max(dot(o, o) - mid * mid, 0.0) + UNI_SOFT);
                float a = atan((0.02 - mid) / D), b = atan((end - mid) / D);
                float n0 = UniDither(i.pos.xy);
                float j = 0.5 + (n0 - 0.5) * 0.4;      // 조금만 흩는다. 다 흩으면 벽에 잔무늬가 보인다
            #ifdef _UNI_LOW
                const int N = 3;
            #else
                const int N = 10;
            #endif
                float sum = 0;
                for (int k = 0; k < N; k++)
                {
                    float t = mid + D * tan(lerp(a, b, (k + j) / N));
                    float3 p = eye + ray * t;
                    float3 d = p - _UniBeamPos.xyz;
                    float s = UniBeamShape(dot(d, _UniBeamDir.xyz) / max(length(d), 0.02));
                #ifndef _UNI_LOW
                    float n = SAMPLE_TEXTURE3D_LOD(_Noise, sampler_Noise, p * 0.21 + float3(_Time.y * 0.011, -_Time.y * 0.006, _Time.y * 0.008), 0).r;
                    s *= 0.65 + 0.7 * n;
                    sum += s * exp(-0.05 * t);
                #else
                    sum += s;
                #endif
                }
            #ifdef _UNI_LOW
                sum *= exp(-0.05 * clamp(mid, 0.0, end));
            #endif
                float L = sum / N * (b - a) / D * _UniBeamPos.w * _Density;
                L += (n0 - 0.5) * 0.0012;   // 어두운 화면의 띠 무늬를 흩는다
                return half4(max(L, 0) * _UniBeamColor.rgb, 0);
            }
            ENDHLSL
        }
    }
}
