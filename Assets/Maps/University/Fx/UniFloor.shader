// UniFloor.shader — 닦인 바닥에 비친 모습과, 물건이 바닥에 닿는 자리의 그늘을 원래 바닥 위에 얹는다 (대학교 맵 전용)
//   비친 모습: 바닥에서 튕긴 시선을 화면 깊이를 따라 더듬어(화면 공간 반사) 부딪힌 곳의 색을 가져온다. 화면 밖에 있는 것은 비치지 않는다.
//   닿는 그늘: 물건 배치로 미리 계산해 둔 그림(층마다 한 장)을 곱한다.
//   꼭짓점 색 r = 비치는 세기, g = 거칠기(흐림). 카펫은 r 이 0 이라 그늘만 얹힌다.
Shader "Hanul/UniFloor"
{
    Properties
    {
        [NoScaleOffset] _Contact ("닿는 그늘 (층 전체)", 2D) = "white" {}
        [NoScaleOffset] _Wear ("바닥 닳은 무늬 (rg 기울기, b 광택)", 2D) = "gray" {}
        _Rect ("그늘 그림이 덮는 자리 (x, z, 1/너비, 1/깊이)", Vector) = (0, 0, 1, 1)
        _Strength ("비치는 세기", Range(0, 4)) = 1.7
        _Shade ("그늘 세기", Range(0, 1)) = 0.8
        _Wobble ("비친 모습의 일렁임", Range(0, 0.05)) = 0.010
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-80" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Floor"
            Tags { "LightMode" = "UniversalForward" }
            Blend One SrcAlpha, Zero One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _UNI_LOW
            #include "UniAir.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            #ifdef _UNI_LOW
                #define _UNI_PC 0.0
            #else
                #define _UNI_PC 1.0
            #endif

            CBUFFER_START(UnityPerMaterial)
                float4 _Rect;
                float _Strength, _Shade, _Wobble;
            CBUFFER_END
            TEXTURE2D(_Contact); SAMPLER(sampler_Contact);
            TEXTURE2D(_Wear); SAMPLER(sampler_Wear);

            struct A { float3 pos : POSITION; float4 color : COLOR; };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; half2 g : TEXCOORD1; };

            V vert(A i)
            {
                V o;
                o.w = TransformObjectToWorld(i.pos);
                o.pos = TransformWorldToHClip(o.w);
                if (_UniFx < 0.5) o.pos = float4(-5, -5, UNITY_NEAR_CLIP_VALUE, 1);
                o.g = i.color.rg;
                return o;
            }

            float EyeZ(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
            float2 NdcToUv(float2 n)
            {
                float2 uv = n * 0.5 + 0.5;
            #if UNITY_UV_STARTS_AT_TOP
                if (_ProjectionParams.x < 0) uv.y = 1.0 - uv.y;
            #endif
                return uv;
            }

            // 비친 자리의 화면 좌표(xy)와 바닥에서 거기까지의 거리(z), 믿을 만한 정도(w)
            // 빛줄기가 보이는 면 뒤로 넘어간 자리를 좁혀 찾고, 정말 그 면에 닿았는지 다시 확인한다.
            // 물건 뒤로 지나갔을 뿐이면 계속 나아간다 (확인하지 않으면 물건 가장자리가 톱니처럼 갈라진다)
            float4 Trace(float3 P, float3 R, float phase)
            {
            #ifdef _UNI_LOW
                const int N = 7; const int M = 3; const float tol = 0.35;
            #else
                const int N = 48; const int M = 6; const float tol = 0.07;
            #endif
            #ifdef _UNI_LOW
                const float far = 18.0;
            #else
                const float far = 26.0;
            #endif
                float4 H0 = TransformWorldToHClip(P + R * 0.01), H1 = TransformWorldToHClip(P + R * far);
                if (H1.w < 0.2) return 0;                       // 카메라 쪽으로 돌아오는 빛은 화면에 없다
                float k0 = 1.0 / H0.w, k1 = 1.0 / H1.w;
                float2 s0 = H0.xy * k0, d = H1.xy * k1 - s0;
                float2 lim = (sign(d) - s0) / (abs(d) < 1e-5 ? 1e-5 : d);
                float f = min(1.0, min(lim.x, lim.y));          // 화면 끝까지만
                float prev = 0, hit = -1, zp = H0.w; bool behind = false; int tries = 0;
                [loop] for (int i = 1; i <= N; i++)
                {
                    float x = (i - phase) / N;
                    float a = f * x * (0.35 + 0.65 * x);        // 가까운 데를 촘촘히
                    float zr = 1.0 / lerp(k0, k1, a);
                    float gap = zr - EyeZ(NdcToUv(s0 + d * a));
                    bool under = gap > 0.004 + 0.003 * zr;
                    if (under && tries < 6 && (!behind || gap < (zr - zp) * 1.2 + tol))
                    {
                        float lo = prev, hi = a;
                        [loop] for (int m = 0; m < M; m++)
                        {
                            float c = (lo + hi) * 0.5;
                            if (1.0 / lerp(k0, k1, c) > EyeZ(NdcToUv(s0 + d * c)) + 0.004) hi = c; else lo = c;
                        }
                        float zh = 1.0 / lerp(k0, k1, hi);
                        if (zh - EyeZ(NdcToUv(s0 + d * hi)) < tol + 0.02 * zh) { hit = hi; break; }
                        tries++;
                    }
                    behind = under; prev = a; zp = zr;
                }
                if (hit < 0) return 0;
                float2 s = s0 + d * hit;
                // 화면 좌표의 진행에서 실제 거리를 되짚는다 (원근 보정)
                float travel = far * hit * k1 / lerp(k0, k1, hit);
                float2 e = saturate((1.0 - abs(s)) * float2(7.0, 9.0));
                return float4(NdcToUv(s), travel, e.x * e.y);
            }

            half3 Blurred(float2 uv, float2 r)
            {
            #ifdef _UNI_LOW
                static const int K = 1;                     // 이 품질의 화면 사본은 1/4 크기라 그대로도 흐리다
                static const float3 T[1] = { float3(0, 0, 1) };
            #else
                static const int K = 13;
                static const float3 T[13] = { float3(0, 0, .15), float3(0, .3, .12), float3(0, -.3, .12), float3(.5, .12, .08), float3(-.5, -.12, .08), float3(.35, .55, .07), float3(-.35, -.55, .07),
                    float3(-.4, .5, .07), float3(.4, -.5, .07), float3(.1, .95, .055), float3(-.1, -.95, .055), float3(.85, -.1, .03), float3(-.85, .1, .03) };
            #endif
                half3 c = 0;
                for (int i = 0; i < K; i++) c += min(SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_LinearClamp, UnityStereoTransformScreenSpaceTex(uv + T[i].xy * r), 0).rgb, 3.0) * T[i].z;
                return c;
            }

            half4 frag(V i) : SV_Target
            {
                float2 cuv = (i.w.xz - _Rect.xy) * _Rect.zw;
                half shade = lerp(1.0, SAMPLE_TEXTURE2D(_Contact, sampler_Contact, cuv).r, _Shade);
                half3 col = 0;
                // 네 화소가 한 묶음: 저마다 다른 자리를 짚고 끝에 평균낸다 (걸음 수를 늘리지 않고 네 배 촘촘해진다)
                uint2 q = uint2(i.pos.xy) & 1;
                float phase = 0.25 * (q.x ^ q.y) + 0.5 * q.y + 0.25 * UniDither(floor(i.pos.xy * 0.5));
                float3 v = i.w - GetCameraPositionWS();
                float dist = length(v);
                float fog = UniFog(dist);
                float c = saturate(-v.y / dist);
                float fresnel = 0.07 + 0.93 * pow(1.0 - c, 4.0);   // 닦고 왁스 먹인 돌바닥: 가까운 데도 조금 비친다
                UNITY_BRANCH
                if (i.g.x > 0.02 && fresnel * fog > 0.012)
                {
                    half3 wear = SAMPLE_TEXTURE2D(_Wear, sampler_Wear, i.w.xz * 0.23).rgb;
                    half3 wide = SAMPLE_TEXTURE2D(_Wear, sampler_Wear, i.w.zx * 0.061 + 0.37).rgb;
                    float2 tilt = (wear.rg + wide.rg - 1.0) * _Wobble;
                    half gloss = saturate(0.30 + 1.0 * wear.b) * saturate(0.45 + 0.9 * wide.b);
                    float3 n = normalize(float3(tilt.x, 1.0, tilt.y));
                    float3 R = reflect(v / dist, n);
                    R.y = max(R.y, 0.01);
                    float4 h = Trace(i.w, normalize(R), phase);
                    UNITY_BRANCH
                    if (h.w > 0)
                    {
                        // 거친 바닥일수록, 비친 것이 바닥에서 멀수록 흐려진다. 닦인 바닥은 위아래로 길게 늘어진다
                        float cone = (0.012 + i.g.y * i.g.y * 0.55) * h.z / (dist + h.z);
                        float2 r = min(float2(0.55 * _ScaledScreenParams.y / _ScaledScreenParams.x, 1.0) * cone, float2(0.022, 0.05));
                        half3 s = Blurred(h.xy, r);
                        float fade = saturate(1.0 - h.z / (17.0 + 9.0 * _UNI_PC));
                        col = s * (fresnel * i.g.x * gloss * _Strength * h.w * fade * fog) * lerp(1.0, shade, 0.5);
                    }
                }
                float2 side = 0.5 - (float2)q;
                col += ddx_fine(col) * side.x;
                col += ddy_fine(col) * side.y;
                shade = lerp(1.0, shade, fog);
                return half4(max(col, 0), shade);
            }
            ENDHLSL
        }
    }
}
