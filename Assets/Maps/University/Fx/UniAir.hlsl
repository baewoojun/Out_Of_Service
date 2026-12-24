// UniAir.hlsl — 대학교 맵 공기 효과가 함께 쓰는 값과 함수 (손전등 빛줄기, 안개)
#ifndef UNI_AIR_INCLUDED
#define UNI_AIR_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float4 _UniBeamPos;    // xyz 빛줄기가 나오는 자리 (화면에 보이는 손전등 앞머리), w 세기 (꺼지면 0)
float4 _UniBeamDir;    // xyz 방향
float4 _UniBeamColor;  // rgb 빛 색
float  _UniFx;         // 보는 카메라에서만 1 (거울 카메라에서는 0)

#define UNI_SOFT 0.10  // 손전등 바로 앞이 하얗게 타지 않게 누그러뜨리는 값 (m²)

// 빛줄기의 가로 모양: 넓게 번지는 빛 조금 + 가운데 굵은 줄기
float UniBeamShape(float c)
{
    float wide = saturate((c - 0.70) / 0.30);
    float core = saturate((c - 0.925) / 0.075);
    return 0.16 * wide * wide + core * core * (3.0 - 2.0 * core) * 0.84;
}

float UniFog(float z)   // 이 맵의 안개(지수 제곱)만큼 옅어지는 정도
{
    float f = unity_FogParams.x * z;
    return exp2(-f * f);
}

float UniDither(float2 px) { return frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715)))); }
#endif
