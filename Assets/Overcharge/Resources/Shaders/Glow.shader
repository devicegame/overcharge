Shader "Overcharge/Glow"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        _Tint("Tint", Color) = (1,1,1,1)
        _Mode("0 lamp, 1 sign, 2 decal", Float) = 0
        _Cutoff("Cutoff", Float) = 0.4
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
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _Tint; float _Mode; float _Cutoff; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            half4 Frag(OCVary i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); float3 alb = c.rgb * i.color.rgb * _Tint.rgb; float p = OCPower(i.uv2.x), k = i.uv2.y, t = _OCMood.z; float3 em = float3(0, 0, 0);
                float fl = p > 0.55 ? 1.0 : p < 0.04 ? 0.0 : step(0.32, OCNoise(float2(t * 7.0, dot(floor(i.positionWS.xz * 0.2), float2(3.1, 7.7))))) * (0.35 + p);
                if (_Mode < 0.5) { float g = fl; if (k > 3.5) g = 1.0; if (k > 4.5) g = 0.35 + 0.65 * step(0.0, sin(t * 2.6)); if (k > 2.5 && k < 3.5) { em = lerp(float3(1.0, 0.12, 0.05), float3(0.15, 1.0, 0.45), step(0.35, p)) * 5.0; } else em = i.color.rgb * g * (k > 3.5 && k < 4.5 ? 5.5 + 1.8 * sin(t * 5.0 + i.positionWS.y * 2.0) : 7.0); alb *= 0.4; }
                else if (_Mode < 1.5) em = alb * fl * 0.85; else clip(c.a - _Cutoff);
                return OCShade(i.positionCS, i.positionWS, normalize(i.normalWS), alb, 0.0, float3(0, 0, 0), 0.3, 1.0, em, 1.0);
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
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _Tint; float _Mode; float _Cutoff; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            #define OC_CLIP(i) if (_Mode > 1.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff)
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
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _Tint; float _Mode; float _Cutoff; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            #define OC_CLIP(i) if (_Mode > 1.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff)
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
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _Tint; float _Mode; float _Cutoff; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            #define OC_CLIP(i) if (_Mode > 1.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff)
            #include "OCShadow.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
