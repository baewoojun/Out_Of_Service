// UniContact.shader — (편집기 도구용) 층마다 "물건이 바닥에 닿는 자리의 그늘" 그림을 굽는다
Shader "Hidden/Hanul/UniContact"
{
    SubShader
    {
        HLSLINCLUDE
        #pragma target 4.5
        #include "UnityCG.cginc"
        float4 _FloorRect;   // x, z, 1/너비, 1/깊이
        float4 _FloorY;      // x 바닥 높이, y 볼 높이, zw 기울임 (수직면이 선으로 사라지지 않게)
        struct A { float4 pos : POSITION; };
        struct V { float4 pos : SV_POSITION; float h : TEXCOORD0; };
        V Flat(A i, float low)
        {
            V o; float3 w = mul(unity_ObjectToWorld, float4(i.pos.xyz, 1)).xyz; o.h = w.y - _FloorY.x;
            float2 p = ((w.xz + _FloorY.zw * o.h - _FloorRect.xy) * _FloorRect.zw) * 2 - 1;
            float d = saturate((o.h + 1) / (_FloorY.y + 2)); d = low > 0 ? 1 - d : d;   // 가까운 것(1)이 남는다
        #if !defined(UNITY_REVERSED_Z)
            d = 1 - d;
        #endif
            o.pos = float4(p.x, -p.y, d, 1); return o;
        }
        struct G { float4 pos : SV_POSITION; float h : TEXCOORD0; nointerpolation float2 r : TEXCOORD1; };
        [maxvertexcount(3)] void Tri(triangle V i[3], inout TriangleStream<G> s)
        {
            float2 r = float2(min(i[0].h, min(i[1].h, i[2].h)), max(i[0].h, max(i[1].h, i[2].h)));
            for (int k = 0; k < 3; k++) { G o; o.pos = i[k].pos; o.h = i[k].h; o.r = r; s.Append(o); }
        }
        ENDHLSL
        Pass   // 0: 바닥에서 올려다본 가장 낮은 면
        {
            Cull Off ZWrite On ZTest LEqual Conservative True
            HLSLPROGRAM
            #pragma vertex vert
            #pragma geometry Tri
            #pragma fragment frag
            V vert(A i) { return Flat(i, 1); }
            float frag(G i) : SV_Target { float h = clamp(i.h, max(i.r.x, 0.0), i.r.y); clip(i.r.y - 0.02); clip(_FloorY.y - h); return h; }
            ENDHLSL
        }
        Pass   // 1: 위에서 내려다본 가장 높은 면 (볼 높이 아래에서)
        {
            Cull Off ZWrite On ZTest LEqual Conservative True
            HLSLPROGRAM
            #pragma vertex vert
            #pragma geometry Tri
            #pragma fragment frag
            V vert(A i) { return Flat(i, 0); }
            float frag(G i) : SV_Target { float h = clamp(i.h, i.r.x, min(i.r.y, _FloorY.y)); clip(h + 0.01); clip(_FloorY.y - i.r.x); return h; }
            ENDHLSL
        }
        Pass   // 2: 그늘 계산 (방향 24 × 거리 11, 하늘을 32칸으로 나눠 가린 칸을 센다)
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert_img2
            #pragma fragment frag
            Texture2D<float> _Low, _Top; SamplerState sampler_point_clamp; float4 _Px;   // xy 1/크기(uv), z 화소 크기(m)
            struct Q { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Q vert_img2(uint id : SV_VertexID) { Q o; o.uv = float2((id << 1) & 2, id & 2); o.pos = float4(o.uv * 2 - 1, 0.5, 1); o.uv.y = 1 - o.uv.y; return o; }
            uint Bits(float a, float b) { uint x = (uint)floor(saturate(a) * 32), y = (uint)ceil(saturate(b) * 32); if (y <= x) return 0; uint n = y - x; return (n >= 32 ? 0xffffffffu : ((1u << n) - 1u)) << x; }
            float frag(Q i) : SV_Target
            {
                const float R = 0.62; float total = 0;
                static const float rs[12] = { 0.0, 0.03, 0.06, 0.09, 0.13, 0.18, 0.24, 0.31, 0.39, 0.47, 0.55, 0.62 };
                for (int k = 0; k < 24; k++)
                {
                    float an = (k + 0.5) * 6.2831853 / 24; float2 dir = float2(cos(an), sin(an)); uint mask = 0; float got = 0;
                    for (int s = 0; s < 11; s++)
                    {
                        float r0 = rs[s], r1 = rs[s + 1], r = (r0 + r1) * 0.5; float2 uv = i.uv + dir * (r / _Px.z) * _Px.xy;
                        float lo = _Low.SampleLevel(sampler_point_clamp, uv, 0), hi = _Top.SampleLevel(sampler_point_clamp, uv, 0);
                        if (lo > 9 || hi < 0.03) continue;           // 빈자리, 또는 종이처럼 얇은 것
                        lo = min(lo, hi); float a = lo * lo / (lo * lo + r1 * r1), b = hi * hi / (hi * hi + r0 * r0 + 1e-6);
                        uint m = Bits(a, b), fresh = m & ~mask; mask |= m; float w = 1 - (r / R) * (r / R); got += countbits(fresh) / 32.0 * w * w;
                    }
                    total += got;
                }
                return 1 - saturate(total / 24);
            }
            ENDHLSL
        }
    }
}
