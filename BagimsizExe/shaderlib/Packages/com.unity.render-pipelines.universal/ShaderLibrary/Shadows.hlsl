#ifndef RT_SHADOWS_INCLUDED
#define RT_SHADOWS_INCLUDED
#include "Core.hlsl"
Texture2D rtShadowMap; SamplerComparisonState rtShadowCmp;
float3 ApplyShadowBias(float3 p, float3 n, float3 l) { float k = 1.0 - saturate(dot(n, l)); return p - l * rtBias.x - n * (rtBias.y * k); }
float4 ApplyShadowClamping(float4 p) { p.z = min(p.z, p.w); return p; } // casters behind the slice are flattened onto it
// xyz: atlas position, w: cascade (4 = outside)
float4 TransformWorldToShadowCoord(float3 p)
{
    float4 d = float4(dot(p - rtSph[0].xyz, p - rtSph[0].xyz), dot(p - rtSph[1].xyz, p - rtSph[1].xyz), dot(p - rtSph[2].xyz, p - rtSph[2].xyz), dot(p - rtSph[3].xyz, p - rtSph[3].xyz));
    int i = d.x < rtSph[0].w ? 0 : d.y < rtSph[1].w ? 1 : d.z < rtSph[2].w ? 2 : d.w < rtSph[3].w ? 3 : 4; if (i > 3) return float4(0, 0, 0, 4);
    return float4(mul(rtW2S[i], float4(p, 1.0)).xyz, i);
}
float MainLightRealtimeShadow(float4 c)
{
    if (c.w > 3.5) return 1.0; float s = 0.0; float2 t = rtShadow.xx * 1.15;
    // 3 x 3 tent over hardware 2 x 2 comparisons
    [unroll] for (int y = -1; y <= 1; y++) [unroll] for (int x = -1; x <= 1; x++) s += rtShadowMap.SampleCmpLevelZero(rtShadowCmp, c.xy + float2(x, y) * t, c.z) * (2 - abs(x)) * (2 - abs(y));
    return lerp(1.0, s / 16.0, rtShadow.w);
}
float rtShadowFade(float3 p) { float3 v = p - rtCam.xyz; return saturate(dot(v, v) * rtShadow.y + rtShadow.z); }
#endif
