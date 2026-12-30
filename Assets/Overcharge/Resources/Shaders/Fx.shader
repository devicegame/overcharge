Shader "Overcharge/Fx"
{
    // One shader for every particle, arc, trail and marker. Vertex colour carries HDR brightness in TEXCOORD1.x.
    Properties { [MainTexture] _BaseMap("Sprite", 2D) = "white" {} _Soft("Soft fade", Float) = 1 [Enum(UnityEngine.Rendering.BlendMode)] _Src("Src", Float) = 1 [Enum(UnityEngine.Rendering.BlendMode)] _Dst("Dst", Float) = 1 [Enum(UnityEngine.Rendering.CompareFunction)] _ZT("ZTest", Float) = 4 _Lit("Lit by sky", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Fx" Tags { "LightMode" = "UniversalForward" } Blend [_Src] [_Dst] ZWrite Off ZTest [_ZT] Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "OCCommon.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float _Soft; float _Src; float _Dst; float _ZT; float _Lit; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct A { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float2 uv2 : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A v) { V o; ZERO_INITIALIZE(V, o); UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.color = v.color; o.uv = v.uv; o.uv2 = v.uv2; return o; }
            half4 Frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); float a = c.a * i.color.a; float zw = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
                if (_Soft > 0.0) { float zs = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams); a *= saturate((zs - zw) / _Soft); } a *= saturate((zw - 0.25) * 2.0);
                float3 col = c.rgb * i.color.rgb * i.uv2.x; if (_Lit > 0.5) { col = OCFogApply(col * (OCSkyBase(float3(0.2, 0.7, 0.1)) * 1.1 + _OCSunCol.rgb * 0.32), i.positionWS, GetCameraPositionWS()); return half4(col * a, a); } return half4(col * a, a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
