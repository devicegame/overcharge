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
    vec4 _57 = vec4(in_var_POSITION.xyz, 1.0);
    float _58 = dot(in_var_TEXCOORD4, _57);
    float _59 = dot(in_var_TEXCOORD5, _57);
    float _60 = dot(in_var_TEXCOORD6, _57);
    vec3 _69 = cross(in_var_TEXCOORD5.xyz, in_var_TEXCOORD6.xyz);
    float _78 = (dot(in_var_TEXCOORD4.xyz, _69) < 0.0) ? (-1.0) : 1.0;
    vec3 _79 = vec3(dot(_69, in_var_NORMAL), dot(cross(in_var_TEXCOORD6.xyz, in_var_TEXCOORD4.xyz), in_var_NORMAL), dot(cross(in_var_TEXCOORD4.xyz, in_var_TEXCOORD5.xyz), in_var_NORMAL)) * _78;
    float _80 = length(_79);
    vec3 _88 = vec3(dot(in_var_TEXCOORD4.xyz, in_var_TANGENT.xyz), dot(in_var_TEXCOORD5.xyz, in_var_TANGENT.xyz), dot(in_var_TEXCOORD6.xyz, in_var_TANGENT.xyz));
    float _89 = length(_88);
    gl_Position = vec4(_58, _59, _60, 1.0) * spvWorkaroundRowMajor(RTView.rtVP);
    vary_TEXCOORD0 = in_var_TEXCOORD0;
    vary_TEXCOORD1 = vec3(_58, _59, _60);
    vary_TEXCOORD2 = _79 / vec3(isnan(9.9999999600419720025001879548654e-13) ? _80 : (isnan(_80) ? 9.9999999600419720025001879548654e-13 : max(_80, 9.9999999600419720025001879548654e-13)));
    vary_TEXCOORD3 = vec4(_88 / vec3(isnan(9.9999999392252902907785028219223e-09) ? _89 : (isnan(_89) ? 9.9999999392252902907785028219223e-09 : max(_89, 9.9999999392252902907785028219223e-09))), in_var_TANGENT.w * _78);
    vary_TEXCOORD4 = in_var_TEXCOORD1;
    vary_COLOR = in_var_COLOR;
}

