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
layout(location = 2) in vec4 in_var_TANGENT;
layout(location = 3) in vec2 in_var_TEXCOORD0;
layout(location = 4) in vec2 in_var_TEXCOORD1;
layout(location = 5) in vec4 in_var_COLOR;
layout(location = 6) in vec4 in_var_TEXCOORD4;
layout(location = 7) in vec4 in_var_TEXCOORD5;
layout(location = 8) in vec4 in_var_TEXCOORD6;
layout(location = 0) out vec2 vary_TEXCOORD0;
layout(location = 1) out vec3 vary_TEXCOORD1;
layout(location = 2) out vec3 vary_TEXCOORD2;
layout(location = 3) out vec4 vary_TEXCOORD3;
layout(location = 4) out vec2 vary_TEXCOORD4;
layout(location = 5) out vec4 vary_COLOR;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    vec4 _75 = vec4(in_var_POSITION.xyz, 1.0);
    float _76 = dot(in_var_TEXCOORD4, _75);
    float _78 = dot(in_var_TEXCOORD6, _75);
    vec3 _85 = cross(in_var_TEXCOORD5.xyz, in_var_TEXCOORD6.xyz);
    float _94 = (dot(in_var_TEXCOORD4.xyz, _85) < 0.0) ? (-1.0) : 1.0;
    vec3 _95 = vec3(dot(_85, in_var_NORMAL), dot(cross(in_var_TEXCOORD6.xyz, in_var_TEXCOORD4.xyz), in_var_NORMAL), dot(cross(in_var_TEXCOORD4.xyz, in_var_TEXCOORD5.xyz), in_var_NORMAL)) * _94;
    float _96 = length(_95);
    vec3 _104 = vec3(dot(in_var_TEXCOORD4.xyz, in_var_TANGENT.xyz), dot(in_var_TEXCOORD5.xyz, in_var_TANGENT.xyz), dot(in_var_TEXCOORD6.xyz, in_var_TANGENT.xyz));
    float _105 = length(_104);
    float _144 = (sin(((_76 * 0.699999988079071044921875) + (_78 * 0.5)) + (RTView._Time.y * 1.7000000476837158203125)) + (0.5 * sin(((_76 * 2.2999999523162841796875) - (_78 * 1.89999997615814208984375)) + (RTView._Time.y * 3.900000095367431640625)))) * ((UnityPerMaterial._Stripes > 0.5) ? ((UnityPerMaterial._Wind * clamp(in_var_TEXCOORD0.y, 0.0, 1.0)) * ((in_var_TEXCOORD1.y > 1.5) ? 1.0 : 0.3499999940395355224609375)) : UnityPerMaterial._Wind);
    vec3 _148 = vec3(_76, dot(in_var_TEXCOORD5, _75), _78) + vec3(_144, _144 * 0.300000011920928955078125, _144 * 0.60000002384185791015625);
    gl_Position = vec4(_148, 1.0) * spvWorkaroundRowMajor(RTView.rtVP);
    vary_TEXCOORD0 = in_var_TEXCOORD0;
    vary_TEXCOORD1 = _148;
    vary_TEXCOORD2 = _95 / vec3(isnan(9.9999999600419720025001879548654e-13) ? _96 : (isnan(_96) ? 9.9999999600419720025001879548654e-13 : max(_96, 9.9999999600419720025001879548654e-13)));
    vary_TEXCOORD3 = vec4(_104 / vec3(isnan(9.9999999392252902907785028219223e-09) ? _105 : (isnan(_105) ? 9.9999999392252902907785028219223e-09 : max(_105, 9.9999999392252902907785028219223e-09))), in_var_TANGENT.w * _94);
    vary_TEXCOORD4 = in_var_TEXCOORD1;
    vary_COLOR = in_var_COLOR;
}

