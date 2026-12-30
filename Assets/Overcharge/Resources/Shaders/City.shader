Shader "Overcharge/City"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _MaskMap("AO / Smoothness / Metal", 2D) = "white" {}
        _NoiseMap("Noise", 2D) = "gray" {}
        _Tint("Tint", Color) = (1,1,1,1)
        _Bump("Normal strength", Float) = 1
        _SmoothMul("Smoothness", Float) = 1
        _MetalMul("Metal", Float) = 1
        _Macro("Macro variation", Float) = 0.35
        _Wet("Wetness", Float) = 0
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
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _Tint; float _Bump; float _SmoothMul; float _MetalMul; float _Macro; float _Wet; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap); TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);

            half4 Frag(OCVary i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half3 m = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv).rgb;
                float3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _Bump); float3 n = OCNormal(i, nt);
                // large scale variation breaks up tiling: sun-bleached and weathered zones
                float2 mu = (abs(i.normalWS.y) > 0.6 ? i.positionWS.xz : float2(i.positionWS.x + i.positionWS.z, i.positionWS.y)) * 0.043; float3 mac = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, mu).rgb;
                float3 alb = c.rgb * _Tint.rgb * i.color.rgb; alb *= lerp(1.0, 0.62 + mac.r * 0.8, _Macro); alb = lerp(alb, alb * float3(1.05, 0.96, 0.86), mac.g * _Macro);
                float wet = _Wet * smoothstep(0.52, 0.70, mac.b) * saturate(i.normalWS.y); alb *= 1.0 - wet * 0.45; float sm = lerp(m.g * _SmoothMul, 0.92, wet); n = normalize(lerp(n, normalize(i.normalWS), wet * 0.85));
                return OCShade(i.positionCS, i.positionWS, n, alb, m.b * _MetalMul, float3(0, 0, 0), saturate(sm), m.r, float3(0, 0, 0), 1.0);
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
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _Tint; float _Bump; float _SmoothMul; float _MetalMul; float _Macro; float _Wet; CBUFFER_END
            
            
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
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _Tint; float _Bump; float _SmoothMul; float _MetalMul; float _Macro; float _Wet; CBUFFER_END
            
            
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
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _Tint; float _Bump; float _SmoothMul; float _MetalMul; float _Macro; float _Wet; CBUFFER_END
            
            
            #include "OCShadow.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
