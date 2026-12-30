#version 450

layout(location = 1) in vec3 vary_TEXCOORD1;
layout(location = 0) out vec4 out_var_SV_Target;

void main()
{
    float _16 = length(vary_TEXCOORD1);
    out_var_SV_Target = vec4(vary_TEXCOORD1 / vec3(isnan(9.9999999392252902907785028219223e-09) ? _16 : (isnan(_16) ? 9.9999999392252902907785028219223e-09 : max(_16, 9.9999999392252902907785028219223e-09))), 0.0);
}

