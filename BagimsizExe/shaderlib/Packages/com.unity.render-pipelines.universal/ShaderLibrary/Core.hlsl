#ifndef RT_CORE_INCLUDED
#define RT_CORE_INCLUDED
// Overcharge stand-alone runtime: a small lighting library written for this game.
// It offers the handful of function names the game's shaders call, so the same .shader files run without an engine.
#define CBUFFER_START(n) cbuffer n {
#define CBUFFER_END };
#define TEXTURE2D(n) Texture2D n
#define SAMPLER(n) SamplerState n
#define SAMPLE_TEXTURE2D(t, s, uv) t.Sample(s, uv)
#define SAMPLE_TEXTURE2D_X(t, s, uv) t.Sample(s, uv)
#define SAMPLE_TEXTURE2D_X_LOD(t, s, uv, l) t.SampleLevel(s, uv, l)
#define ZERO_INITIALIZE(T, o) o = (T)0
#define UNITY_VERTEX_INPUT_INSTANCE_ID float4 rtR0 : TEXCOORD4; float4 rtR1 : TEXCOORD5; float4 rtR2 : TEXCOORD6;
#define UNITY_VERTEX_OUTPUT_STEREO
#define UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o)
#define UNITY_SETUP_INSTANCE_ID(v) rtM0 = v.rtR0; rtM1 = v.rtR1; rtM2 = v.rtR2
#define UnityStereoTransformScreenSpaceTex(uv) (uv)

cbuffer RTView
{
    float4x4 rtVP;
    float4 rtCam;              // xyz: camera
    float4 _ZBufferParams;     // eye depth = 1 / (z * d + w)
    float4 _ProjectionParams;  // x: -1, picture rows run downwards
    float4 rtScreen;           // size, 1 / size
    float4 rtBias;             // x: along the light, y: along the normal (shadow pass)
    float4 _Time;
};
cbuffer RTLight
{
    float4 rtSunDir;
    float4 rtSunCol;
    float4x4 rtW2S[4];
    float4 rtSph[4];           // cascade spheres: centre, squared radius
    float4 rtShadow;           // texel size, fade scale, fade bias, strength
    float4 rtSH[7];
    float4 rtTile;             // tiles x, tiles y, reflection mips, occlusion on direct light
    float4 rtLPos[32];         // xyz, 1 / range^2
    float4 rtLCol[32];
    uint4 rtMask[36];          // 16 x 9 screen tiles, one bit per light
};
static float4 rtM0, rtM1, rtM2;
SamplerState sampler_LinearClamp; SamplerState sampler_PointClamp;

float3 TransformObjectToWorld(float3 p) { float4 q = float4(p, 1.0); return float3(dot(rtM0, q), dot(rtM1, q), dot(rtM2, q)); }
float3 rtRotate(float3 d) { return float3(dot(rtM0.xyz, d), dot(rtM1.xyz, d), dot(rtM2.xyz, d)); }
float3 TransformObjectToWorldDir(float3 d, bool norm = true) { float3 r = rtRotate(d); return norm ? r / max(length(r), 1e-8) : r; }
float3 TransformObjectToWorldNormal(float3 n)
{   // cofactor matrix: right for any scale, mirrored ones included
    float3 a = rtM0.xyz, b = rtM1.xyz, c = rtM2.xyz; float3 r = float3(dot(cross(b, c), n), dot(cross(c, a), n), dot(cross(a, b), n)); r *= dot(a, cross(b, c)) < 0.0 ? -1.0 : 1.0; return r / max(length(r), 1e-12);
}
float GetOddNegativeScale() { return dot(rtM0.xyz, cross(rtM1.xyz, rtM2.xyz)) < 0.0 ? -1.0 : 1.0; }
float4 TransformWorldToHClip(float3 p) { return mul(rtVP, float4(p, 1.0)); }
float4 TransformObjectToHClip(float3 p) { return TransformWorldToHClip(TransformObjectToWorld(p)); }
float3 GetCameraPositionWS() { return rtCam.xyz; }
float3 GetWorldSpaceNormalizeViewDir(float3 p) { return normalize(rtCam.xyz - p); }
float2 GetNormalizedScreenSpaceUV(float4 positionCS) { return positionCS.xy * rtScreen.zw; }
float LinearEyeDepth(float d, float4 z) { return 1.0 / (z.z * d + z.w); }
float3 UnpackNormalScale(float4 c, float k) { float2 n = (c.xy * 2.0 - 1.0) * k; return float3(n, max(sqrt(saturate(1.0 - dot(n, n))), 1e-3)); }
float3 UnpackNormal(float4 c) { return UnpackNormalScale(c, 1.0); }
float3 NormalizeNormalPerPixel(float3 n) { return n / max(length(n), 1e-8); }
#endif
