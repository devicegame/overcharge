#ifndef OC_SHADOW_INCLUDED
#define OC_SHADOW_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
// Depth-only style passes. OC_CLIP(i) can be defined before including to cut holes.
float3 _LightDirection; float3 _LightPosition;
struct SAttr { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct SVary { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
#ifndef OC_CLIP
#define OC_CLIP(i)
#endif
#ifndef OC_MOVE
#define OC_MOVE(p, v)
#endif
SVary ShadowVert(SAttr v)
{
    SVary o; ZERO_INITIALIZE(SVary, o); UNITY_SETUP_INSTANCE_ID(v); float3 p = TransformObjectToWorld(v.positionOS.xyz); OC_MOVE(p, v); float3 n = TransformObjectToWorldNormal(v.normalOS);
#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 l = normalize(_LightPosition - p);
#else
    float3 l = _LightDirection;
#endif
    o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l))); o.uv = v.uv; o.normalWS = n; return o;
}
half4 ShadowFrag(SVary i) : SV_Target { OC_CLIP(i); return 0; }
SVary DepthVert(SAttr v) { SVary o; ZERO_INITIALIZE(SVary, o); UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 p = TransformObjectToWorld(v.positionOS.xyz); OC_MOVE(p, v); o.positionCS = TransformWorldToHClip(p); o.uv = v.uv; o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
half DepthFrag(SVary i) : SV_Target { OC_CLIP(i); return i.positionCS.z; }
half4 DepthNormalsFrag(SVary i) : SV_Target { OC_CLIP(i); return half4(NormalizeNormalPerPixel(i.normalWS), 0.0); }
#endif
