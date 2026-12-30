#version 450

layout(std140) uniform type_UnityPerMaterial
{
    vec4 _Tint;
    float _Cutoff;
    float _Wind;
    float _Trans;
    float _Stripes;
} UnityPerMaterial;

uniform sampler2D SPIRV_Cross_Combined_BaseMapsampler_BaseMap;

layout(location = 0) in vec2 vary_TEXCOORD0;
layout(location = 1) in vec3 vary_TEXCOORD1;
layout(location = 0) out vec4 out_var_SV_Target;

void main()
{
    if (UnityPerMaterial._Stripes < 0.5)
    {
        if ((texture(SPIRV_Cross_Combined_BaseMapsampler_BaseMap, vary_TEXCOORD0).w - UnityPerMaterial._Cutoff) < 0.0)
        {
            discard;
        }
    }
    float _52 = length(vary_TEXCOORD1);
    out_var_SV_Target = vec4(vary_TEXCOORD1 / vec3(isnan(9.9999999392252902907785028219223e-09) ? _52 : (isnan(_52) ? 9.9999999392252902907785028219223e-09 : max(_52, 9.9999999392252902907785028219223e-09))), 0.0);
}

