#version 450

layout(std140) uniform type_UnityPerMaterial
{
    vec4 _BaseMap_ST;
    vec4 _Tint;
    vec4 _VeinCol;
    float _Bump;
    float _Cut;
    float _Skin;
    float _HasEmission;
    float _Veins;
    float _Flash;
    float _Dissolve;
    float _Rim;
} UnityPerMaterial;

uniform sampler2D SPIRV_Cross_Combined_BaseMapsampler_BaseMap;

layout(location = 0) in vec2 vary_TEXCOORD0;
layout(location = 1) in vec3 vary_TEXCOORD1;
layout(location = 0) out vec4 out_var_SV_Target;

void main()
{
    if (UnityPerMaterial._Cut > 0.5)
    {
        if ((texture(SPIRV_Cross_Combined_BaseMapsampler_BaseMap, vary_TEXCOORD0).w - 0.4199999868869781494140625) < 0.0)
        {
            discard;
        }
    }
    float _50 = length(vary_TEXCOORD1);
    out_var_SV_Target = vec4(vary_TEXCOORD1 / vec3(isnan(9.9999999392252902907785028219223e-09) ? _50 : (isnan(_50) ? 9.9999999392252902907785028219223e-09 : max(_50, 9.9999999392252902907785028219223e-09))), 0.0);
}

