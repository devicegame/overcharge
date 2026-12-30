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
    vec4 _66 = vec4(in_var_POSITION.xyz, 1.0);
    float _67 = dot(in_var_TEXCOORD4, _66);
    float _69 = dot(in_var_TEXCOORD6, _66);
    float _100 = (sin(((_67 * 0.699999988079071044921875) + (_69 * 0.5)) + (RTView._Time.y * 1.7000000476837158203125)) + (0.5 * sin(((_67 * 2.2999999523162841796875) - (_69 * 1.89999997615814208984375)) + (RTView._Time.y * 3.900000095367431640625)))) * ((UnityPerMaterial._Stripes > 0.5) ? ((UnityPerMaterial._Wind * clamp(in_var_TEXCOORD0.y, 0.0, 1.0)) * ((in_var_TEXCOORD1.y > 1.5) ? 1.0 : 0.3499999940395355224609375)) : UnityPerMaterial._Wind);
    vec3 _115 = cross(in_var_TEXCOORD5.xyz, in_var_TEXCOORD6.xyz);
    vec3 _125 = vec3(dot(_115, in_var_NORMAL), dot(cross(in_var_TEXCOORD6.xyz, in_var_TEXCOORD4.xyz), in_var_NORMAL), dot(cross(in_var_TEXCOORD4.xyz, in_var_TEXCOORD5.xyz), in_var_NORMAL)) * ((dot(in_var_TEXCOORD4.xyz, _115) < 0.0) ? (-1.0) : 1.0);
    float _126 = length(_125);
    gl_Position = vec4(vec3(_67, dot(in_var_TEXCOORD5, _66), _69) + vec3(_100, _100 * 0.300000011920928955078125, _100 * 0.60000002384185791015625), 1.0) * spvWorkaroundRowMajor(RTView.rtVP);
    vary_TEXCOORD0 = in_var_TEXCOORD0;
    vary_TEXCOORD1 = _125 / vec3(isnan(9.9999999600419720025001879548654e-13) ? _126 : (isnan(_126) ? 9.9999999600419720025001879548654e-13 : max(_126, 9.9999999600419720025001879548654e-13)));
}

