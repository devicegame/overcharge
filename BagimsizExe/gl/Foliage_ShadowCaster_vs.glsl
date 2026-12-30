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

layout(std140) uniform type_UnityPerMaterial
{
    vec4 _Tint;
    float _Cutoff;
    float _Wind;
    float _Trans;
    float _Stripes;
} UnityPerMaterial;

layout(std140) uniform type_Globals
{
    vec3 _LightDirection;
    vec3 _LightPosition;
} _Globals;

layout(location = 0) in vec4 in_var_POSITION;
layout(location = 1) in vec3 in_var_NORMAL;
layout(location = 3) in vec2 in_var_TEXCOORD0;
layout(location = 4) in vec2 in_var_TEXCOORD1;
layout(location = 6) in vec4 in_var_TEXCOORD4;
layout(location = 7) in vec4 in_var_TEXCOORD5;
layout(location = 8) in vec4 in_var_TEXCOORD6;
layout(location = 0) out vec2 vary_TEXCOORD0;
layout(location = 1) out vec3 vary_TEXCOORD1;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    vec4 _71 = vec4(in_var_POSITION.xyz, 1.0);
    float _72 = dot(in_var_TEXCOORD4, _71);
    float _74 = dot(in_var_TEXCOORD6, _71);
    float _105 = (sin(((_72 * 0.699999988079071044921875) + (_74 * 0.5)) + (RTView._Time.y * 1.7000000476837158203125)) + (0.5 * sin(((_72 * 2.2999999523162841796875) - (_74 * 1.89999997615814208984375)) + (RTView._Time.y * 3.900000095367431640625)))) * ((UnityPerMaterial._Stripes > 0.5) ? ((UnityPerMaterial._Wind * clamp(in_var_TEXCOORD0.y, 0.0, 1.0)) * ((in_var_TEXCOORD1.y > 1.5) ? 1.0 : 0.3499999940395355224609375)) : UnityPerMaterial._Wind);
    vec3 _113 = cross(in_var_TEXCOORD5.xyz, in_var_TEXCOORD6.xyz);
    vec3 _123 = vec3(dot(_113, in_var_NORMAL), dot(cross(in_var_TEXCOORD6.xyz, in_var_TEXCOORD4.xyz), in_var_NORMAL), dot(cross(in_var_TEXCOORD4.xyz, in_var_TEXCOORD5.xyz), in_var_NORMAL)) * ((dot(in_var_TEXCOORD4.xyz, _113) < 0.0) ? (-1.0) : 1.0);
    float _124 = length(_123);
    vec3 _127 = _123 / vec3(isnan(9.9999999600419720025001879548654e-13) ? _124 : (isnan(_124) ? 9.9999999600419720025001879548654e-13 : max(_124, 9.9999999600419720025001879548654e-13)));
    vec3 _141 = ((vec3(_72, dot(in_var_TEXCOORD5, _71), _74) + vec3(_105, _105 * 0.300000011920928955078125, _105 * 0.60000002384185791015625)) - (_Globals._LightDirection * RTView.rtBias.x)) - (_127 * (RTView.rtBias.y * (1.0 - clamp(dot(_127, _Globals._LightDirection), 0.0, 1.0))));
    vec4 _148 = vec4(_141, 1.0) * spvWorkaroundRowMajor(RTView.rtVP);
    float _149 = _148.z;
    float _150 = _148.w;
    _148.z = isnan(_150) ? _149 : (isnan(_149) ? _150 : min(_149, _150));
    gl_Position = _148;
    vary_TEXCOORD0 = in_var_TEXCOORD0;
    vary_TEXCOORD1 = _127;
}

