#ifndef RT_LIGHTING_INCLUDED
#define RT_LIGHTING_INCLUDED
#include "Core.hlsl"
#include "Shadows.hlsl"
Texture2D rtOcclusion; TextureCube rtReflection; SamplerState sampler_rtReflection;
struct Light { float3 direction; float3 color; float distanceAttenuation; float shadowAttenuation; };
struct InputData { float3 positionWS; float4 positionCS; float3 normalWS; float3 viewDirectionWS; float4 shadowCoord; float3 bakedGI; float2 normalizedScreenSpaceUV; float4 shadowMask; };
struct SurfaceData { float3 albedo; float3 specular; float metallic; float smoothness; float3 normalTS; float3 emission; float occlusion; float alpha; };

float3 SampleSH(float3 n)
{
    float4 a = float4(n, 1.0), b = n.xyzz * n.yzzx; float3 l = float3(dot(rtSH[0], a), dot(rtSH[1], a), dot(rtSH[2], a)); l += float3(dot(rtSH[3], b), dot(rtSH[4], b), dot(rtSH[5], b)) + rtSH[6].rgb * (n.x * n.x - n.y * n.y); return max(l, 0.0);
}
Light GetMainLight(float4 shadowCoord) { Light l; l.direction = rtSunDir.xyz; l.color = rtSunCol.rgb; l.distanceAttenuation = 1.0; l.shadowAttenuation = MainLightRealtimeShadow(shadowCoord); return l; }
uint GetAdditionalLightsCount() { return 32; }
uint rtTileMask(float2 uv) { uint2 t = min((uint2)(saturate(uv) * rtTile.xy), uint2(15, 8)); uint i = t.y * 16 + t.x; return rtMask[i >> 2][i & 3]; }
Light GetAdditionalLight(uint i, float3 p)
{
    Light l; float3 v = rtLPos[i].xyz - p; float d2 = max(dot(v, v), 1e-4); l.direction = v / sqrt(d2); float f = d2 * rtLPos[i].w; f = saturate(1.0 - f * f); l.distanceAttenuation = f * f / d2; l.color = rtLCol[i].rgb; l.shadowAttenuation = 1.0; return l;
}
#define LIGHT_LOOP_BEGIN(n) { uint rtBits = rtTileMask(inputData.normalizedScreenSpaceUV); [loop] while (rtBits != 0) { uint lightIndex = firstbitlow(rtBits); rtBits &= rtBits - 1;
#define LIGHT_LOOP_END } }

// Lambert plus GGX with a height-correlated visibility term. Light colours already include the factor pi.
float3 rtDirect(float3 n, float3 v, float3 l, float3 diff, float3 f0, float a)
{
    float nl = saturate(dot(n, l)); if (nl <= 0.0) return float3(0, 0, 0); float3 h = normalize(l + v); float nh = saturate(dot(n, h)), lh = saturate(dot(l, h)), nv = abs(dot(n, v)) + 1e-4, a2 = a * a;
    float d = (nh * a2 - nh) * nh + 1.0; float D = a2 / (d * d); float V = 0.5 / max(nl * (nv * (1.0 - a) + a) + nv * (nl * (1.0 - a) + a), 1e-4); float fc = pow(1.0 - lh, 5.0); float3 F = f0 + (1.0 - f0) * fc;
    return (diff + min(D * V, 60.0) * F) * nl;
}
float3 rtEnvironment(float3 f0, float rough, float nv) { float4 r = rough * float4(-1, -0.0275, -0.572, 0.022) + float4(1, 0.0425, 1.04, -0.04); float g = min(r.x * r.x, exp2(-9.28 * nv)) * r.x + r.y; return f0 * (-1.04 * g + r.z) + (1.04 * g + r.w); }

half4 UniversalFragmentPBR(InputData d, SurfaceData s)
{
    float rough = 1.0 - s.smoothness, a = max(rough * rough, 0.012); float3 diff = s.albedo * (0.96 * (1.0 - s.metallic)), f0 = lerp(float3(0.04, 0.04, 0.04), s.albedo, s.metallic); float3 n = d.normalWS, v = d.viewDirectionWS;
    float ao = rtOcclusion.SampleLevel(sampler_LinearClamp, d.normalizedScreenSpaceUV, 0).r, direct = lerp(1.0, ao, rtTile.w), occ = min(s.occlusion, ao); float nv = saturate(dot(n, v));
    float sh = lerp(MainLightRealtimeShadow(d.shadowCoord), 1.0, rtShadowFade(d.positionWS));
    float3 c = d.bakedGI * diff * occ; float3 r = reflect(-v, n); c += rtReflection.SampleLevel(sampler_rtReflection, r, rough * (1.7 - 0.7 * rough) * rtTile.z).rgb * rtEnvironment(f0, rough, nv) * occ;
    c += rtDirect(n, v, rtSunDir.xyz, diff, f0, a) * rtSunCol.rgb * (sh * direct); InputData inputData = d;
    LIGHT_LOOP_BEGIN(32) Light l = GetAdditionalLight(lightIndex, d.positionWS); c += rtDirect(n, v, l.direction, diff, f0, a) * l.color * (l.distanceAttenuation * direct); LIGHT_LOOP_END
    return half4(c + s.emission, s.alpha);
}
#endif
