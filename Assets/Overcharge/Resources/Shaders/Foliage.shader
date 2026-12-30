Shader "Overcharge/Foliage"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        _Tint("Tint", Color) = (1,1,1,1)
        _Cutoff("Cutoff", Float) = 0.45
        _Wind("Wind", Float) = 0.06
        _Trans("Translucency", Float) = 0.6
        _Stripes("Cloth stripes", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertW
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "OCLit.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Tint; float _Cutoff; float _Wind; float _Trans; float _Stripes; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
float3 OCWind(float3 p, float w) { float t = _Time.y; float a = sin(p.x * 0.7 + p.z * 0.5 + t * 1.7) + 0.5 * sin(p.x * 2.3 - p.z * 1.9 + t * 3.9); return float3(a * w, a * w * 0.3, a * w * 0.6); }
            OCVary VertW(OCAttr v) { OCVary o = OCVert(v); float w = _Stripes > 0.5 ? _Wind * saturate(v.uv.y) * (v.uv2.y > 1.5 ? 1.0 : 0.35) : _Wind; o.positionWS += OCWind(o.positionWS, w); o.positionCS = TransformWorldToHClip(o.positionWS); return o; }
            half4 Frag(OCVary i, bool face : SV_IsFrontFace) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); float3 n = normalize(i.normalWS); float3 alb = i.color.rgb * _Tint.rgb;
                if (_Stripes > 0.5) { float s = i.uv2.y > 1.5 ? 1.0 : step(0.5, frac(i.uv.x * 0.5)); alb = lerp(float3(0.90, 0.86, 0.78), alb, s) * (0.86 + 0.14 * OCNoise(i.uv * 90.0)); if (!face) n = -n; }
                else { clip(c.a - _Cutoff); alb *= c.rgb * 1.25; }
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS); Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float back = saturate(dot(-n, l.direction) * 0.6 + 0.4) + pow(saturate(dot(-V, l.direction)), 5.0) * 1.6; float3 em = alb * l.color * l.shadowAttenuation * back * _Trans * 0.30;
                return OCShade(i.positionCS, i.positionWS, n, alb, 0.0, float3(0, 0, 0), _Stripes > 0.5 ? 0.1 : 0.28, 1.0, em, 1.0);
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
            CBUFFER_START(UnityPerMaterial) float4 _Tint; float _Cutoff; float _Wind; float _Trans; float _Stripes; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float3 OCWind(float3 p, float w) { float t = _Time.y; float a = sin(p.x * 0.7 + p.z * 0.5 + t * 1.7) + 0.5 * sin(p.x * 2.3 - p.z * 1.9 + t * 3.9); return float3(a * w, a * w * 0.3, a * w * 0.6); }
            #define OC_MOVE(p, v) p += OCWind(p, _Stripes > 0.5 ? _Wind * saturate(v.uv.y) * (v.uv2.y > 1.5 ? 1.0 : 0.35) : _Wind)
            #define OC_CLIP(i) if (_Stripes < 0.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff)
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
            CBUFFER_START(UnityPerMaterial) float4 _Tint; float _Cutoff; float _Wind; float _Trans; float _Stripes; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float3 OCWind(float3 p, float w) { float t = _Time.y; float a = sin(p.x * 0.7 + p.z * 0.5 + t * 1.7) + 0.5 * sin(p.x * 2.3 - p.z * 1.9 + t * 3.9); return float3(a * w, a * w * 0.3, a * w * 0.6); }
            #define OC_MOVE(p, v) p += OCWind(p, _Stripes > 0.5 ? _Wind * saturate(v.uv.y) * (v.uv2.y > 1.5 ? 1.0 : 0.35) : _Wind)
            #define OC_CLIP(i) if (_Stripes < 0.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff)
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
            CBUFFER_START(UnityPerMaterial) float4 _Tint; float _Cutoff; float _Wind; float _Trans; float _Stripes; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float3 OCWind(float3 p, float w) { float t = _Time.y; float a = sin(p.x * 0.7 + p.z * 0.5 + t * 1.7) + 0.5 * sin(p.x * 2.3 - p.z * 1.9 + t * 3.9); return float3(a * w, a * w * 0.3, a * w * 0.6); }
            #define OC_MOVE(p, v) p += OCWind(p, _Stripes > 0.5 ? _Wind * saturate(v.uv.y) * (v.uv2.y > 1.5 ? 1.0 : 0.35) : _Wind)
            #define OC_CLIP(i) if (_Stripes < 0.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff)
            #include "OCShadow.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
