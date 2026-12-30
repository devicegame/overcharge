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

layout(std140) uniform type_Globals
{
    vec3 _LightDirection;
    vec3 _LightPosition;
} _Globals;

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
    vec4 _53 = vec4(in_var_POSITION.xyz, 1.0);
    vec3 _61 = cross(in_var_TEXCOORD5.xyz, in_var_TEXCOORD6.xyz);
    vec3 _71 = vec3(dot(_61, in_var_NORMAL), dot(cross(in_var_TEXCOORD6.xyz, in_var_TEXCOORD4.xyz), in_var_NORMAL), dot(cross(in_var_TEXCOORD4.xyz, in_var_TEXCOORD5.xyz), in_var_NORMAL)) * ((dot(in_var_TEXCOORD4.xyz, _61) < 0.0) ? (-1.0) : 1.0);
    float _72 = length(_71);
    vec3 _75 = _71 / vec3(isnan(9.9999999600419720025001879548654e-13) ? _72 : (isnan(_72) ? 9.9999999600419720025001879548654e-13 : max(_72, 9.9999999600419720025001879548654e-13)));
    vec4 _96 = vec4((vec3(dot(in_var_TEXCOORD4, _53), dot(in_var_TEXCOORD5, _53), dot(in_var_TEXCOORD6, _53)) - (_Globals._LightDirection * RTView.rtBias.x)) - (_75 * (RTView.rtBias.y * (1.0 - clamp(dot(_75, _Globals._LightDirection), 0.0, 1.0)))), 1.0) * spvWorkaroundRowMajor(RTView.rtVP);
    float _97 = _96.z;
    float _98 = _96.w;
    _96.z = isnan(_98) ? _97 : (isnan(_97) ? _98 : min(_97, _98));
    gl_Position = _96;
    vary_TEXCOORD0 = in_var_TEXCOORD0;
    vary_TEXCOORD1 = _75;
}

