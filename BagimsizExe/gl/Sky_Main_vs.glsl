#version 450

vec3 _25;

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
layout(location = 6) in vec4 in_var_TEXCOORD4;
layout(location = 7) in vec4 in_var_TEXCOORD5;
layout(location = 8) in vec4 in_var_TEXCOORD6;
layout(location = 0) out vec3 vary_TEXCOORD0;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    vec3 _38 = vec3(dot(in_var_TEXCOORD4.xyz, in_var_POSITION.xyz), dot(in_var_TEXCOORD5.xyz, in_var_POSITION.xyz), dot(in_var_TEXCOORD6.xyz, in_var_POSITION.xyz));
    vec4 _43 = vec4(in_var_POSITION.xyz, 1.0);
    gl_Position = vec4(dot(in_var_TEXCOORD4, _43), dot(in_var_TEXCOORD5, _43), dot(in_var_TEXCOORD6, _43), 1.0) * spvWorkaroundRowMajor(RTView.rtVP);
    vary_TEXCOORD0 = vec3(_38.x, _38.y, _38.z);
}

