Shader "Overcharge/Window"
{
    Properties
    {
        _Tint("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" } Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex OCVert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "OCLit.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Tint; CBUFFER_END
            

            half4 Frag(OCVary i) : SV_Target
            {
                float2 size = i.color.rg * 255.0 / 25.0; float code = floor(i.color.b * 255.0 + 0.5), frame = floor(code / 20.0), kind = floor((code - frame * 20.0) / 5.0 + 0.1);
                float3 n = normalize(i.normalWS), t = normalize(i.tangentWS.xyz), up = float3(0, 1, 0); float3 V = normalize(i.positionWS - GetCameraPositionWS()); float3 v = float3(dot(V, t), dot(V, up), dot(V, -n));
                OCWin w = OCWindow(i.uv, size, frame, kind, i.color.a, OCPower(i.uv2.x), v, float3(0.80, 0.76, 0.70)); float3 nn = normalize(n + (t * w.nrm.x + up * w.nrm.y) * (w.glass > 0.5 ? 1.0 : 1.6));
                float3 em = w.emission; if (w.glass > 0.5) { float3 r = reflect(V, nn); float f = 0.085 + 0.915 * pow(1.0 - saturate(dot(-V, nn)), 5.0); float3 sky = r.y > -0.02 ? OCSky(normalize(float3(r.x, max(r.y, 0.01), r.z)), 0.0) : float3(0.16, 0.13, 0.12); float block = smoothstep(-0.05, 0.22, r.y + (OCNoise(r.xz * 5.0 + i.color.a * 9.0) - 0.5) * 0.22); em = lerp(em, lerp(float3(0.17, 0.135, 0.12), sky, block), saturate(f * 1.55 + 0.10)); }
                return OCShade(i.positionCS, i.positionWS, nn, w.albedo * _Tint.rgb, w.metal, float3(0, 0, 0), w.glass > 0.5 ? 0.80 : w.gloss, w.glass > 0.5 ? 0.25 : 1.0, em, 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Tint; CBUFFER_END
            
            
            #include "OCShadow.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" } ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Tint; CBUFFER_END
            
            
            #include "OCShadow.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" } ZWrite On Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVert
            #pragma fragment DepthNormalsFrag
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Tint; CBUFFER_END
            
            
            #include "OCShadow.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
