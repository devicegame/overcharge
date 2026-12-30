Shader "Hidden/Overcharge/GodRays"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" } ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        float4 _OCRay; float4 _OCRayCol; // xy: sun in screen uv, z: strength, w: aspect
        half4 Mask(Varyings i) : SV_Target { float2 u = i.texcoord; float d = SampleSceneDepth(u);
        #if UNITY_REVERSED_Z
            float sky = d <= 0.0000001 ? 1.0 : 0.0;
        #else
            float sky = d >= 0.9999999 ? 1.0 : 0.0;
        #endif
            float2 v = (u - _OCRay.xy) * float2(_OCRay.w, 1.0); float g = exp(-dot(v, v) * 3.2); half3 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, u).rgb; float l = saturate(dot(c, half3(0.3, 0.5, 0.2)) * 0.55); return half4((sky * g * l).xxx, 1); }
        half4 Blur(Varyings i) : SV_Target { float2 u = i.texcoord, dv = (_OCRay.xy - u) * 0.80 / 24.0; float n = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715)))); u += dv * n; float s = 0.0, w = 1.0, tw = 0.0; [loop] for (int k = 0; k < 24; k++) { s += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, u, 0).r * w; tw += w; w *= 0.965; u += dv; } return half4((s / tw).xxx, 1); }
        half4 Add(Varyings i) : SV_Target { float s = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, i.texcoord).r; return half4(_OCRayCol.rgb * s * _OCRay.z, 0); }
        ENDHLSL
        Pass { Name "Mask"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Mask
            ENDHLSL
        }
        Pass { Name "Blur"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Blur
            ENDHLSL
        }
        Pass { Name "Add" Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Add
            ENDHLSL
        }
    }
    Fallback Off
}
