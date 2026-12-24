// UniDust.shader — 손전등 빛 속에 떠다니는 먼지 (대학교 맵 전용)
// 메시 하나에 든 점 수백 개를 카메라 둘레 상자 안에서 되돌려 쓴다. 빛줄기 밖의 먼지는 크기가 0 이 되어 그려지지 않는다.
Shader "Hanul/UniDust"
{
    Properties
    {
        _Bright ("밝기", Range(0, 0.2)) = 0.045
        _Size ("크기 (m)", Range(0.0005, 0.01)) = 0.0021
        _Box ("상자 (m)", Vector) = (5, 3, 5, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+70" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Dust"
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

            CBUFFER_START(UnityPerMaterial)
                float4 _Box;
                float _Bright, _Size;
            CBUFFER_END

            struct A { float3 seed : POSITION; float2 uv : TEXCOORD0; float2 rnd : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half3 col : TEXCOORD1; };

            V vert(A i)
            {
                V o;
                float t = _Time.y;
                float3 eye = GetCameraPositionWS();
                // 천천히 가라앉으며 옆으로 흔들린다
                float3 w = i.seed * _Box.xyz + float3(sin(t * 0.21 + i.rnd.x * 40.0) * 0.16 + t * 0.012, -t * (0.008 + 0.014 * i.rnd.y), cos(t * 0.17 + i.rnd.y * 40.0) * 0.16);
                w = (frac((w - eye) / _Box.xyz + 0.5) - 0.5) * _Box.xyz;     // 카메라 둘레로 되돌리기
                float3 e = abs(w) / (_Box.xyz * 0.5);
                float edge = saturate((1.0 - max(e.x, max(e.y, e.z))) * 5.0);
                float3 p = eye + w;
                float3 d = p - _UniBeamPos.xyz;
                float d2 = dot(d, d);
                float lit = UniBeamShape(dot(d, _UniBeamDir.xyz) / max(sqrt(d2), 0.02)) / (d2 + 0.6) * _UniBeamPos.w;
                float z = max(dot(w, -UNITY_MATRIX_V[2].xyz), 0.0);
                float show = edge * saturate((z - 0.25) * 4.0) * _UniFx * (0.35 + 0.65 * i.rnd.y);
                float r = _Size * (0.6 + 0.9 * i.rnd.x);
                float px = z * 2.0 / (abs(UNITY_MATRIX_P[1][1]) * _ScaledScreenParams.y);  // 그 거리에서 화소 하나의 크기
                float rr = max(r, px * 1.7);                                              // 멀면 화소보다 작아지지 않게 키우고 그만큼 흐리게
                float k = lit * show * _Bright * (r * r) / (rr * rr) * 60.0;
                float3 q = p + (UNITY_MATRIX_V[0].xyz * i.uv.x + UNITY_MATRIX_V[1].xyz * i.uv.y) * rr * step(0.0004, k);
                o.pos = TransformWorldToHClip(q);
                o.uv = i.uv;
                o.col = min(k * _UniBeamColor.rgb, 0.3);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half a = saturate(1.0 - dot(i.uv, i.uv));
                return half4(i.col * a * a, 0);
            }
            ENDHLSL
        }
    }
}
