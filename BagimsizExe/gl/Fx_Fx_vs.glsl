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
layout(location = 5) in vec4 in_var_COLOR;
layout(location = 3) in vec2 in_var_TEXCOORD0;
layout(location = 4) in vec2 in_var_TEXCOORD1;
layout(location = 6) in vec4 in_var_TEXCOORD4;
layout(location = 7) in vec4 in_var_TEXCOORD5;
layout(location = 8) in vec4 in_var_TEXCOORD6;
layout(location = 0) out vec4 vary_COLOR;
layout(location = 1) out vec2 vary_TEXCOORD0;
layout(location = 2) out vec3 vary_TEXCOORD1;
layout(location = 3) out vec2 vary_TEXCOORD2;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    vec4 _44 = vec4(in_var_POSITION.xyz, 1.0);
    float _45 = dot(in_var_TEXCOORD4, _44);
    float _46 = dot(in_var_TEXCOORD5, _44);
    float _47 = dot(in_var_TEXCOORD6, _44);
    gl_Position = vec4(_45, _46, _47, 1.0) * spvWorkaroundRowMajor(RTView.rtVP);
    vary_COLOR = in_var_COLOR;
    vary_TEXCOORD0 = in_var_TEXCOORD0;
    vary_TEXCOORD1 = vec3(_45, _46, _47);
    vary_TEXCOORD2 = in_var_TEXCOORD1;
}

