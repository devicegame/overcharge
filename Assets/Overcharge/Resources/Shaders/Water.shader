Shader "Overcharge/Water"
{
    Properties { [Normal] _BumpMap("Ripples", 2D) = "bump" {} _Deep("Deep", Color) = (0.010,0.065,0.105,1) _Shallow("Shallow", Color) = (0.05,0.30,0.32,1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" "RenderType" = "Transparent" }
        Pass
        {
            Name "Water" Tags { "LightMode" = "UniversalForward" } ZWrite On Cull Off Blend One Zero
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "OCLit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Deep; float4 _Shallow; CBUFFER_END
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A v) { V o; ZERO_INITIALIZE(V, o); UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); return o; }
            // explicit mip 0: these are called inside a loop
            float SceneD(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, UnityStereoTransformScreenSpaceTex(uv), 0).r; }
            float3 SceneC(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_LinearClamp, UnityStereoTransformScreenSpaceTex(uv), 0).rgb; }
            half4 Frag(V i) : SV_Target
            {
                float3 cam = GetCameraPositionWS(), P = i.positionWS; float3 Vd = P - cam; float dist = length(Vd); Vd /= dist; float t = _OCMood.z;
                float3 n = OCWaterNormal(P.xz, t, dist); float2 u = P.xz; float3 r1 = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, u * 0.085 + float2(t * 0.018, t * 0.011))), r2 = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, u * 0.21 - float2(t * 0.022, t * 0.034))), r3 = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, u * 0.017 + float2(t * 0.004, -t * 0.003)));
                float rf = 1.0 / (1.0 + dist * 0.006); n = normalize(n + float3(r1.x + r3.x, 0, r1.y + r3.y) * 0.16 * (0.35 + 0.65 * rf) + float3(r2.x, 0, r2.y) * 0.14 * rf); n = normalize(lerp(n, float3(0, 1, 0), saturate(dist / 1600.0) * 0.6));
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS); float2 off = n.xz * 0.045 * saturate(6.0 / dist + 0.1); float raw = SceneD(suv + off); float zs = LinearEyeDepth(raw, _ZBufferParams), zw = LinearEyeDepth(i.positionCS.z, _ZBufferParams); if (zs < zw) { off = float2(0, 0); raw = SceneD(suv); zs = LinearEyeDepth(raw, _ZBufferParams); } float depth = max(zs - zw, 0.0) * abs(Vd.y) + 0.02;
                float shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(P)); float3 refr = SceneC(suv + off); float3 ab = exp(-depth * float3(0.85, 0.26, 0.20)); float3 body = lerp(_Deep.rgb, _Shallow.rgb, exp(-depth * 0.32)) * (0.55 + 0.45 * shadow) * lerp(1.0, 0.45, _OCMood.y); float3 under = lerp(body, refr * float3(0.75, 0.95, 0.95), ab);
                float3 R = reflect(Vd, n); R.y = abs(R.y) + 0.012; R = normalize(R); float3 refl = OCSky(R, 0.0);
                // short screen-space march so ships, quays and lamps mirror in the harbour
                float3 hit = float3(0, 0, 0); float w = 0.0; float3 Rm = normalize(reflect(Vd, normalize(lerp(n, float3(0, 1, 0), 0.72)))); Rm.y = max(Rm.y, 0.01); float st = 0.7 + dist * 0.02; float3 q = P + Rm * st * OCHash1(i.positionCS.xy);
                [loop] for (int k = 0; k < 22; k++) { q += Rm * st; st *= 1.18; float4 cp = TransformWorldToHClip(q); if (cp.w <= 0.0) break; float3 nd = cp.xyz / cp.w; float2 su = nd.xy * 0.5 + 0.5; su.y = _ProjectionParams.x < 0.0 ? 1.0 - su.y : su.y; if (any(su < 0.0) || any(su > 1.0)) break; float zr = LinearEyeDepth(SceneD(su), _ZBufferParams); float dz = cp.w - zr; if (dz > 0.0 && dz < st * 1.7 + 0.6) { hit = SceneC(su); float2 e = smoothstep(0.0, 0.1, su) * (1.0 - smoothstep(0.9, 1.0, su)); w = e.x * e.y; break; } }
                refl = lerp(refl, hit, w * 0.9); float f = 0.025 + 0.975 * pow(1.0 - saturate(dot(-Vd, n)), 5.0); f = min(f, 0.88); float3 c = lerp(under, refl, f);
                // sun glitter road
                float3 H = normalize(_OCSun.xyz - Vd); float nh = saturate(dot(n, H)); float gl = pow(nh, 420.0) * 26.0 + pow(nh, 60.0) * 0.55; c += _OCSunCol.rgb * gl * shadow * (1.0 - _OCMood.y * 0.92) * saturate(f * 3.0 + 0.15);
                float fo = smoothstep(0.95, 0.0, depth) * smoothstep(0.42, 0.62, OCFbm(P.xz * 1.6 + n.xz * 3.0 + float2(sin(t * 0.7) * 0.25, t * 0.12)) + 0.25 * smoothstep(0.35, 0.0, depth)); c = lerp(c, float3(0.86, 0.74, 0.66) * (0.35 + 0.65 * shadow), fo * 0.75);
                float wc = smoothstep(0.74, 0.86, OCFbm(P.xz * float2(0.11, 0.05) + float2(t * 0.05, 0))) * smoothstep(0.6, 0.85, OCNoise(P.xz * 1.1 + t * 0.4)) * rf; c += wc * float3(0.30, 0.24, 0.22);
#if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0; inputData.positionWS = P; inputData.normalizedScreenSpaceUV = suv; uint lc = GetAdditionalLightsCount(); LIGHT_LOOP_BEGIN(lc) Light L = GetAdditionalLight(lightIndex, P); float3 h2 = normalize(L.direction - Vd); c += L.color * L.distanceAttenuation * pow(saturate(dot(n, h2)), 120.0) * 3.0; LIGHT_LOOP_END
#endif
                return half4(OCFogApply(c, P, cam), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
