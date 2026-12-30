Shader "Overcharge/Character"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _SpecMap("Specular", 2D) = "gray" {}
        _EmissionMap("Energy scars", 2D) = "black" {}
        _Tint("Tint", Color) = (1,1,1,1)
        [HDR] _VeinCol("Energy colour", Color) = (0.4,1.6,3,1)
        _Bump("Normal strength", Float) = 1
        _Cut("Alpha cutout", Float) = 0
        _Skin("Skin", Float) = 0
        _HasEmission("Has energy map", Float) = 0
        _Veins("Energy", Float) = 0
        _Flash("Hit flash", Float) = 0
        _Dissolve("Dissolve", Float) = 0
        _Rim("Rim", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" } Cull Off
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
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _Tint; float4 _VeinCol; float _Bump; float _Cut; float _Skin; float _HasEmission; float _Veins; float _Flash; float _Dissolve; float _Rim; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_SpecMap); SAMPLER(sampler_SpecMap); TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

            half4 Frag(OCVary i, bool face : SV_IsFrontFace) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); if (_Cut > 0.5) clip(c.a - 0.42);
                float dn = OCFbm(i.positionWS.xy * 9.0 + i.positionWS.z * 5.0); float3 em = float3(0, 0, 0); if (_Dissolve > 0.001) { float e = dn - _Dissolve * 1.15; clip(e); em += _VeinCol.rgb * smoothstep(0.09, 0.0, e) * 2.5; }
                float3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _Bump); float3 n = OCNormal(i, nt); if (!face) n = -n; half sp = SAMPLE_TEXTURE2D(_SpecMap, sampler_SpecMap, i.uv).r;
                float3 alb = c.rgb * _Tint.rgb; float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS); Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS)); float nl = dot(n, l.direction);
                // soft red light bleeding through skin at the shadow edge, warm rim from the low sun
                em += alb * l.color * l.shadowAttenuation * _Skin * float3(0.55, 0.16, 0.08) * saturate(1.0 - abs(nl * 2.2)) * 0.32;
                float fr = pow(1.0 - saturate(dot(V, n)), 3.5); em += l.color * fr * saturate(dot(-V, l.direction) * 0.6 + 0.45) * _Rim * 0.34 * (0.35 + 0.65 * l.shadowAttenuation) * (alb * 0.7 + 0.12);
                if (_Veins > 0.001) { float3 e = _HasEmission > 0.5 ? SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb : float3(0, 0, 0); float pul = 0.72 + 0.28 * sin(_OCMood.z * 9.0 + i.positionWS.y * 7.0); em += e.g * _VeinCol.rgb * _Veins * pul * 0.62; float am = OCFbm(i.positionWS.xy * 2.1 + float2(_OCMood.z * 1.3, 7.0)), arc = pow(saturate(1.0 - abs(OCFbm(i.positionWS.xy * 6.5 + i.positionWS.z * 3.0 + float2(0, _OCMood.z * 2.3)) - 0.5) * 42.0), 2.0) * smoothstep(0.52, 0.62, am); em += arc * _VeinCol.rgb * saturate(_Veins - 1.15) * 0.60; em += _VeinCol.rgb * fr * saturate(_Veins - 0.9) * 0.07; }
                em += alb * SampleSH(n) * 0.30; { float ff = 1.0 - saturate(dot(V, n)); em += _Flash * (0.10 + 1.5 * ff * ff) * float3(1.5, 1.05, 0.85); } return OCShade(i.positionCS, i.positionWS, n, alb, 0.0, float3(0, 0, 0), saturate(0.16 + sp * 0.62), 1.0, em, 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _Tint; float4 _VeinCol; float _Bump; float _Cut; float _Skin; float _HasEmission; float _Veins; float _Flash; float _Dissolve; float _Rim; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            #define OC_CLIP(i) if (_Cut > 0.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - 0.42)
            #include "OCShadow.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" } ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _Tint; float4 _VeinCol; float _Bump; float _Cut; float _Skin; float _HasEmission; float _Veins; float _Flash; float _Dissolve; float _Rim; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            #define OC_CLIP(i) if (_Cut > 0.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - 0.42)
            #include "OCShadow.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" } ZWrite On Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVert
            #pragma fragment DepthNormalsFrag
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _Tint; float4 _VeinCol; float _Bump; float _Cut; float _Skin; float _HasEmission; float _Veins; float _Flash; float _Dissolve; float _Rim; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            #define OC_CLIP(i) if (_Cut > 0.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - 0.42)
            #include "OCShadow.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
