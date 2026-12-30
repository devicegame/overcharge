#version 450

layout(std140) uniform type_RTView
{
    layout(row_major) mat4 rtVP;
    vec4 rtCam;
    vec4 _ZBufferParams;
    vec4 _ProjectionParams;
    vec4 rtScreen;
    vec4 rtBias;
    vec4 _Time;
} RTView;

layout(location = 0) in vec4 in_var_POSITION;
layout(location = 1) in vec3 in_var_NORMAL;
layout(location = 3) in vec2 in_var_TEXCOORD0;
layout(location = 6) in vec4 in_var_TEXCOORD4;
layout(location = 7) in vec4 in_var_TEXCOORD5;
layout(location = 8) in vec4 in_var_TEXCOORD6;
layout(location = 0) out vec2 vary_TEXCOORD0;
layout(location = 1) out vec3 vary_TEXCOORD1;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    vec4 _46 = vec4(in_var_POSITION.xyz, 1.0);
    vec3 _57 = cross(in_var_TEXCOORD5.xyz, in_var_TEXCOORD6.xyz);
    vec3 _67 = vec3(dot(_57, in_var_NORMAL), dot(cross(in_var_TEXCOORD6.xyz, in_var_TEXCOORD4.xyz), in_var_NORMAL), dot(cross(in_var_TEXCOORD4.xyz, in_var_TEXCOORD5.xyz), in_var_NORMAL)) * ((dot(in_var_TEXCOORD4.xyz, _57) < 0.0) ? (-1.0) : 1.0);
    float _68 = length(_67);
    gl_Position = vec4(dot(in_var_TEXCOORD4, _46), dot(in_var_TEXCOORD5, _46), dot(in_var_TEXCOORD6, _46), 1.0) * spvWorkaroundRowMajor(RTView.rtVP);
    vary_TEXCOORD0 = in_var_TEXCOORD0;
    vary_TEXCOORD1 = _67 / vec3(isnan(9.9999999600419720025001879548654e-13) ? _68 : (isnan(_68) ? 9.9999999600419720025001879548654e-13 : max(_68, 9.9999999600419720025001879548654e-13)));
}

