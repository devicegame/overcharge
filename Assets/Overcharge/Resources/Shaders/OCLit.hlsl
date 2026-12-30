#ifndef OC_LIT_INCLUDED
#define OC_LIT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "OCCommon.hlsl"

struct OCAttr { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct OCVary { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; float2 uv2 : TEXCOORD4; float4 color : COLOR; UNITY_VERTEX_OUTPUT_STEREO };

OCVary OCVert(OCAttr v)
{
    OCVary o; ZERO_INITIALIZE(OCVary, o); UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS);
    o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.tangentWS = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
    o.uv = v.uv; o.uv2 = v.uv2; o.color = v.color; return o;
}
float3 OCNormal(OCVary i, float3 nts)
{
    float3 n = normalize(i.normalWS), t = normalize(i.tangentWS.xyz - n * dot(n, i.tangentWS.xyz) + float3(1e-5, 0, 0)), b = cross(n, t) * i.tangentWS.w;
    return normalize(t * nts.x + b * nts.y + n * nts.z);
}
// Full URP lighting (sun with shadows, clustered lights, ambient probe, reflections, SSAO) plus our aerial fog.
half4 OCShade(float4 positionCS, float3 posWS, float3 n, float3 albedo, float metallic, float3 specular, float smooth, float occ, float3 emission, float alpha)
{
    InputData d = (InputData)0; d.positionWS = posWS; d.positionCS = positionCS; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(posWS);
#if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
    d.shadowCoord = ComputeScreenPos(TransformWorldToHClip(posWS));
#else
    d.shadowCoord = TransformWorldToShadowCoord(posWS);
#endif
    d.bakedGI = SampleSH(n); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS); d.shadowMask = half4(1, 1, 1, 1);
    SurfaceData s = (SurfaceData)0; s.albedo = albedo; s.metallic = metallic; s.specular = specular; s.smoothness = smooth; s.normalTS = half3(0, 0, 1); s.occlusion = occ; s.emission = emission; s.alpha = alpha;
    half4 c = UniversalFragmentPBR(d, s); c.rgb = OCFogApply(c.rgb, posWS, GetCameraPositionWS()); return c;
}
#endif
