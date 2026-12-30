Shader "Overcharge/Sky"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "OCCommon.hlsl"
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A v) { V o; ZERO_INITIALIZE(V, o); UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.dir = TransformObjectToWorldDir(v.positionOS.xyz, false); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); return o; }
            half4 Frag(V i) : SV_Target { float3 d = normalize(i.dir); float3 c = d.y < 0.0 ? OCSkyBase(float3(d.x, 0.01, d.z)) : OCSky(d, 1.0); return half4(min(c, 40.0), 1); }
            ENDHLSL
        }
    }
    Fallback Off
}
