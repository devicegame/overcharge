#version 450
#if defined(GL_EXT_control_flow_attributes)
#extension GL_EXT_control_flow_attributes : require
#define SPIRV_CROSS_FLATTEN [[flatten]]
#define SPIRV_CROSS_BRANCH [[dont_flatten]]
#define SPIRV_CROSS_UNROLL [[unroll]]
#define SPIRV_CROSS_LOOP [[dont_unroll]]
#else
#define SPIRV_CROSS_FLATTEN
#define SPIRV_CROSS_BRANCH
#define SPIRV_CROSS_UNROLL
#define SPIRV_CROSS_LOOP
#endif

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

layout(std140) uniform type_RTLight
{
    vec4 rtSunDir;
    vec4 rtSunCol;
    layout(row_major) mat4 rtW2S[4];
    vec4 rtSph[4];
    vec4 rtShadow;
    vec4 rtSH[7];
    vec4 rtTile;
    vec4 rtLPos[32];
    vec4 rtLCol[32];
    uvec4 rtMask[36];
} RTLight;

layout(std140) uniform type_Globals
{
    vec4 _OCSun;
    vec4 _OCSunCol;
    vec4 _OCFog;
    vec4 _OCMood;
    vec4 _OCPowerA;
    vec4 _OCPowerB;
} _Globals;

layout(std140) uniform type_UnityPerMaterial
{
    vec4 _BaseMap_ST;
    vec4 _Tint;
    vec4 _VeinCol;
    float _Bump;
    float _Cut;
    float _Skin;
    float _HasEmission;
    float _Veins;
    float _Flash;
    float _Dissolve;
    float _Rim;
} UnityPerMaterial;

uniform sampler2D SPIRV_Cross_Combined_BaseMapsampler_BaseMap;
uniform sampler2D SPIRV_Cross_Combined_BumpMapsampler_BumpMap;
uniform sampler2D SPIRV_Cross_Combined_SpecMapsampler_SpecMap;
uniform sampler2DShadow SPIRV_Cross_CombinedrtShadowMaprtShadowCmp;
uniform sampler2D SPIRV_Cross_Combined_EmissionMapsampler_EmissionMap;
uniform sampler2D SPIRV_Cross_CombinedrtOcclusionsampler_LinearClamp;
uniform samplerCube SPIRV_Cross_CombinedrtReflectionsampler_rtReflection;

layout(location = 0) in vec2 vary_TEXCOORD0;
layout(location = 1) in vec3 vary_TEXCOORD1;
layout(location = 2) in vec3 vary_TEXCOORD2;
layout(location = 3) in vec4 vary_TEXCOORD3;
layout(location = 0) out vec4 out_var_SV_Target;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    vec4 _233 = texture(SPIRV_Cross_Combined_BaseMapsampler_BaseMap, vary_TEXCOORD0);
    if (UnityPerMaterial._Cut > 0.5)
    {
        if ((_233.w - 0.4199999868869781494140625) < 0.0)
        {
            discard;
        }
    }
    vec2 _249 = (vary_TEXCOORD1.xy * 9.0) + vec2(vary_TEXCOORD1.z * 5.0);
    vec2 _250 = floor(_249);
    vec2 _251 = fract(_249);
    vec2 _255 = (_251 * _251) * (vec2(3.0) - (_251 * 2.0));
    vec3 _258 = fract(_250.xyx * 0.103100001811981201171875);
    vec3 _263 = _258 + vec3(dot(_258, _258.yzx + vec3(33.3300018310546875)));
    vec3 _273 = fract((_250 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
    vec3 _278 = _273 + vec3(dot(_273, _273.yzx + vec3(33.3300018310546875)));
    float _285 = _255.x;
    vec3 _290 = fract((_250 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
    vec3 _295 = _290 + vec3(dot(_290, _290.yzx + vec3(33.3300018310546875)));
    vec3 _305 = fract((_250 + vec2(1.0)).xyx * 0.103100001811981201171875);
    vec3 _310 = _305 + vec3(dot(_305, _305.yzx + vec3(33.3300018310546875)));
    vec2 _322 = (_249 * 2.0299999713897705078125) + vec2(11.30000019073486328125);
    vec2 _323 = floor(_322);
    vec2 _324 = fract(_322);
    vec2 _328 = (_324 * _324) * (vec2(3.0) - (_324 * 2.0));
    vec3 _331 = fract(_323.xyx * 0.103100001811981201171875);
    vec3 _336 = _331 + vec3(dot(_331, _331.yzx + vec3(33.3300018310546875)));
    vec3 _346 = fract((_323 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
    vec3 _351 = _346 + vec3(dot(_346, _346.yzx + vec3(33.3300018310546875)));
    float _358 = _328.x;
    vec3 _363 = fract((_323 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
    vec3 _368 = _363 + vec3(dot(_363, _363.yzx + vec3(33.3300018310546875)));
    vec3 _378 = fract((_323 + vec2(1.0)).xyx * 0.103100001811981201171875);
    vec3 _383 = _378 + vec3(dot(_378, _378.yzx + vec3(33.3300018310546875)));
    vec2 _396 = (_249 * 4.099999904632568359375) + vec2(5.099999904632568359375);
    vec2 _397 = floor(_396);
    vec2 _398 = fract(_396);
    vec2 _402 = (_398 * _398) * (vec2(3.0) - (_398 * 2.0));
    vec3 _405 = fract(_397.xyx * 0.103100001811981201171875);
    vec3 _410 = _405 + vec3(dot(_405, _405.yzx + vec3(33.3300018310546875)));
    vec3 _420 = fract((_397 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
    vec3 _425 = _420 + vec3(dot(_420, _420.yzx + vec3(33.3300018310546875)));
    float _432 = _402.x;
    vec3 _437 = fract((_397 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
    vec3 _442 = _437 + vec3(dot(_437, _437.yzx + vec3(33.3300018310546875)));
    vec3 _452 = fract((_397 + vec2(1.0)).xyx * 0.103100001811981201171875);
    vec3 _457 = _452 + vec3(dot(_452, _452.yzx + vec3(33.3300018310546875)));
    float _468 = ((mix(mix(fract((_263.x + _263.y) * _263.z), fract((_278.x + _278.y) * _278.z), _285), mix(fract((_295.x + _295.y) * _295.z), fract((_310.x + _310.y) * _310.z), _285), _255.y) * 0.519999980926513671875) + (mix(mix(fract((_336.x + _336.y) * _336.z), fract((_351.x + _351.y) * _351.z), _358), mix(fract((_368.x + _368.y) * _368.z), fract((_383.x + _383.y) * _383.z), _358), _328.y) * 0.2700000107288360595703125)) + (mix(mix(fract((_410.x + _410.y) * _410.z), fract((_425.x + _425.y) * _425.z), _432), mix(fract((_442.x + _442.y) * _442.z), fract((_457.x + _457.y) * _457.z), _432), _402.y) * 0.14000000059604644775390625);
    vec2 _470 = (_249 * 8.30000019073486328125) + vec2(1.7000000476837158203125);
    vec2 _471 = floor(_470);
    vec2 _472 = fract(_470);
    vec2 _476 = (_472 * _472) * (vec2(3.0) - (_472 * 2.0));
    vec3 _479 = fract(_471.xyx * 0.103100001811981201171875);
    vec3 _484 = _479 + vec3(dot(_479, _479.yzx + vec3(33.3300018310546875)));
    vec3 _494 = fract((_471 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
    vec3 _499 = _494 + vec3(dot(_494, _494.yzx + vec3(33.3300018310546875)));
    float _506 = _476.x;
    vec3 _511 = fract((_471 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
    vec3 _516 = _511 + vec3(dot(_511, _511.yzx + vec3(33.3300018310546875)));
    vec3 _526 = fract((_471 + vec2(1.0)).xyx * 0.103100001811981201171875);
    vec3 _531 = _526 + vec3(dot(_526, _526.yzx + vec3(33.3300018310546875)));
    vec3 _559;
    if (UnityPerMaterial._Dissolve > 0.001000000047497451305389404296875)
    {
        float _549 = (_468 + (mix(mix(fract((_484.x + _484.y) * _484.z), fract((_499.x + _499.y) * _499.z), _506), mix(fract((_516.x + _516.y) * _516.z), fract((_531.x + _531.y) * _531.z), _506), _476.y) * 0.070000000298023223876953125)) - (UnityPerMaterial._Dissolve * 1.14999997615814208984375);
        if (_549 < 0.0)
        {
            discard;
        }
        _559 = (UnityPerMaterial._VeinCol.xyz * smoothstep(0.0900000035762786865234375, 0.0, _549)) * 2.5;
    }
    else
    {
        _559 = vec3(0.0);
    }
    vec4 _563 = texture(SPIRV_Cross_Combined_BumpMapsampler_BumpMap, vary_TEXCOORD0);
    vec2 _569 = ((_563.xy * 2.0) - vec2(1.0)) * UnityPerMaterial._Bump;
    float _573 = sqrt(clamp(1.0 - dot(_569, _569), 0.0, 1.0));
    vec3 _577 = normalize(vary_TEXCOORD2);
    vec3 _583 = normalize((vary_TEXCOORD3.xyz - (_577 * dot(_577, vary_TEXCOORD3.xyz))) + vec3(9.9999997473787516355514526367188e-06, 0.0, 0.0));
    vec3 _592 = normalize(((_583 * _569.x) + ((cross(_577, _583) * vary_TEXCOORD3.w) * _569.y)) + (_577 * (isnan(0.001000000047497451305389404296875) ? _573 : (isnan(_573) ? 0.001000000047497451305389404296875 : max(_573, 0.001000000047497451305389404296875)))));
    vec3 _597;
    if (!gl_FrontFacing)
    {
        _597 = -_592;
    }
    else
    {
        _597 = _592;
    }
    int _651;
    bool _652;
    vec4 _601 = texture(SPIRV_Cross_Combined_SpecMapsampler_SpecMap, vary_TEXCOORD0);
    vec3 _607 = _233.xyz * UnityPerMaterial._Tint.xyz;
    vec3 _612 = normalize(RTView.rtCam.xyz - vary_TEXCOORD1);
    vec4 _666;
    do
    {
        vec3 _618 = vary_TEXCOORD1 - RTLight.rtSph[0].xyz;
        vec3 _623 = vary_TEXCOORD1 - RTLight.rtSph[1].xyz;
        vec3 _628 = vary_TEXCOORD1 - RTLight.rtSph[2].xyz;
        vec3 _633 = vary_TEXCOORD1 - RTLight.rtSph[3].xyz;
        _651 = ((dot(_618, _618) < RTLight.rtSph[0].w) ? 0 : ((dot(_623, _623) < RTLight.rtSph[1].w) ? 1 : ((dot(_628, _628) < RTLight.rtSph[2].w) ? 2 : ((dot(_633, _633) < RTLight.rtSph[3].w) ? 3 : 4))));
        _652 = _651 > 3;
        if (_652)
        {
            _666 = vec4(0.0, 0.0, 0.0, 4.0);
            break;
        }
        _666 = vec4((vec4(vary_TEXCOORD1, 1.0) * spvWorkaroundRowMajor(RTLight.rtW2S[_651])).xyz, float(_651));
        break;
    } while(false);
    float _773;
    do
    {
        if (_666.w > 3.5)
        {
            _773 = 1.0;
            break;
        }
        vec2 _682 = RTLight.rtShadow.xx * 1.14999997615814208984375;
        float _693 = float(2 - abs(-1));
        float _703 = float(2 - abs(0));
        float _714 = float(2 - abs(1));
        _773 = mix(1.0, (((((((_693 * (((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_666.xy + (vec2(-1.0) * _682), _666.z), 0.0) * _693) + (textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_666.xy + (vec2(0.0, -1.0) * _682), _666.z), 0.0) * _703)) + (textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_666.xy + (vec2(1.0, -1.0) * _682), _666.z), 0.0) * _714))) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_666.xy + (vec2(-1.0, 0.0) * _682), _666.z), 0.0) * _693) * _703)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_666.xy, _666.z), 0.0) * _703) * _703)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_666.xy + (vec2(1.0, 0.0) * _682), _666.z), 0.0) * _714) * _703)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_666.xy + (vec2(-1.0, 1.0) * _682), _666.z), 0.0) * _693) * _714)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_666.xy + (vec2(0.0, 1.0) * _682), _666.z), 0.0) * _703) * _714)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_666.xy + _682, _666.z), 0.0) * _714) * _714)) * 0.0625, RTLight.rtShadow.w);
        break;
    } while(false);
    float _774 = dot(_597, RTLight.rtSunDir.xyz);
    float _790 = 1.0 - clamp(dot(_612, _597), 0.0, 1.0);
    float _791 = pow(_790, 3.5);
    vec3 _793 = -_612;
    vec3 _809 = (_559 + ((((((_607 * RTLight.rtSunCol.xyz) * _773) * UnityPerMaterial._Skin) * vec3(0.550000011920928955078125, 0.1599999964237213134765625, 0.07999999821186065673828125)) * clamp(1.0 - abs(_774 * 2.2000000476837158203125), 0.0, 1.0)) * 0.319999992847442626953125)) + ((((((RTLight.rtSunCol.xyz * _791) * clamp((dot(_793, RTLight.rtSunDir.xyz) * 0.60000002384185791015625) + 0.449999988079071044921875, 0.0, 1.0)) * UnityPerMaterial._Rim) * 0.3400000035762786865234375) * (0.3499999940395355224609375 + (0.64999997615814208984375 * _773))) * ((_607 * 0.699999988079071044921875) + vec3(0.119999997317790985107421875)));
    vec3 _1460;
    if (UnityPerMaterial._Veins > 0.001000000047497451305389404296875)
    {
        vec2 _846 = (vary_TEXCOORD1.xy * 2.099999904632568359375) + vec2(_Globals._OCMood.z * 1.2999999523162841796875, 7.0);
        vec2 _847 = floor(_846);
        vec2 _848 = fract(_846);
        vec2 _852 = (_848 * _848) * (vec2(3.0) - (_848 * 2.0));
        vec3 _855 = fract(_847.xyx * 0.103100001811981201171875);
        vec3 _860 = _855 + vec3(dot(_855, _855.yzx + vec3(33.3300018310546875)));
        vec3 _870 = fract((_847 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
        vec3 _875 = _870 + vec3(dot(_870, _870.yzx + vec3(33.3300018310546875)));
        float _882 = _852.x;
        vec3 _887 = fract((_847 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
        vec3 _892 = _887 + vec3(dot(_887, _887.yzx + vec3(33.3300018310546875)));
        vec3 _902 = fract((_847 + vec2(1.0)).xyx * 0.103100001811981201171875);
        vec3 _907 = _902 + vec3(dot(_902, _902.yzx + vec3(33.3300018310546875)));
        vec2 _919 = (_846 * 2.0299999713897705078125) + vec2(11.30000019073486328125);
        vec2 _920 = floor(_919);
        vec2 _921 = fract(_919);
        vec2 _925 = (_921 * _921) * (vec2(3.0) - (_921 * 2.0));
        vec3 _928 = fract(_920.xyx * 0.103100001811981201171875);
        vec3 _933 = _928 + vec3(dot(_928, _928.yzx + vec3(33.3300018310546875)));
        vec3 _943 = fract((_920 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
        vec3 _948 = _943 + vec3(dot(_943, _943.yzx + vec3(33.3300018310546875)));
        float _955 = _925.x;
        vec3 _960 = fract((_920 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
        vec3 _965 = _960 + vec3(dot(_960, _960.yzx + vec3(33.3300018310546875)));
        vec3 _975 = fract((_920 + vec2(1.0)).xyx * 0.103100001811981201171875);
        vec3 _980 = _975 + vec3(dot(_975, _975.yzx + vec3(33.3300018310546875)));
        vec2 _993 = (_846 * 4.099999904632568359375) + vec2(5.099999904632568359375);
        vec2 _994 = floor(_993);
        vec2 _995 = fract(_993);
        vec2 _999 = (_995 * _995) * (vec2(3.0) - (_995 * 2.0));
        vec3 _1002 = fract(_994.xyx * 0.103100001811981201171875);
        vec3 _1007 = _1002 + vec3(dot(_1002, _1002.yzx + vec3(33.3300018310546875)));
        vec3 _1017 = fract((_994 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
        vec3 _1022 = _1017 + vec3(dot(_1017, _1017.yzx + vec3(33.3300018310546875)));
        float _1029 = _999.x;
        vec3 _1034 = fract((_994 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
        vec3 _1039 = _1034 + vec3(dot(_1034, _1034.yzx + vec3(33.3300018310546875)));
        vec3 _1049 = fract((_994 + vec2(1.0)).xyx * 0.103100001811981201171875);
        vec3 _1054 = _1049 + vec3(dot(_1049, _1049.yzx + vec3(33.3300018310546875)));
        float _1065 = ((mix(mix(fract((_860.x + _860.y) * _860.z), fract((_875.x + _875.y) * _875.z), _882), mix(fract((_892.x + _892.y) * _892.z), fract((_907.x + _907.y) * _907.z), _882), _852.y) * 0.519999980926513671875) + (mix(mix(fract((_933.x + _933.y) * _933.z), fract((_948.x + _948.y) * _948.z), _955), mix(fract((_965.x + _965.y) * _965.z), fract((_980.x + _980.y) * _980.z), _955), _925.y) * 0.2700000107288360595703125)) + (mix(mix(fract((_1007.x + _1007.y) * _1007.z), fract((_1022.x + _1022.y) * _1022.z), _1029), mix(fract((_1039.x + _1039.y) * _1039.z), fract((_1054.x + _1054.y) * _1054.z), _1029), _999.y) * 0.14000000059604644775390625);
        vec2 _1067 = (_846 * 8.30000019073486328125) + vec2(1.7000000476837158203125);
        vec2 _1068 = floor(_1067);
        vec2 _1069 = fract(_1067);
        vec2 _1073 = (_1069 * _1069) * (vec2(3.0) - (_1069 * 2.0));
        vec3 _1076 = fract(_1068.xyx * 0.103100001811981201171875);
        vec3 _1081 = _1076 + vec3(dot(_1076, _1076.yzx + vec3(33.3300018310546875)));
        vec3 _1091 = fract((_1068 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
        vec3 _1096 = _1091 + vec3(dot(_1091, _1091.yzx + vec3(33.3300018310546875)));
        float _1103 = _1073.x;
        vec3 _1108 = fract((_1068 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
        vec3 _1113 = _1108 + vec3(dot(_1108, _1108.yzx + vec3(33.3300018310546875)));
        vec3 _1123 = fract((_1068 + vec2(1.0)).xyx * 0.103100001811981201171875);
        vec3 _1128 = _1123 + vec3(dot(_1123, _1123.yzx + vec3(33.3300018310546875)));
        vec2 _1146 = ((vary_TEXCOORD1.xy * 6.5) + vec2(vary_TEXCOORD1.z * 3.0)) + vec2(0.0, _Globals._OCMood.z * 2.2999999523162841796875);
        vec2 _1147 = floor(_1146);
        vec2 _1148 = fract(_1146);
        vec2 _1152 = (_1148 * _1148) * (vec2(3.0) - (_1148 * 2.0));
        vec3 _1155 = fract(_1147.xyx * 0.103100001811981201171875);
        vec3 _1160 = _1155 + vec3(dot(_1155, _1155.yzx + vec3(33.3300018310546875)));
        vec3 _1170 = fract((_1147 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
        vec3 _1175 = _1170 + vec3(dot(_1170, _1170.yzx + vec3(33.3300018310546875)));
        float _1182 = _1152.x;
        vec3 _1187 = fract((_1147 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
        vec3 _1192 = _1187 + vec3(dot(_1187, _1187.yzx + vec3(33.3300018310546875)));
        vec3 _1202 = fract((_1147 + vec2(1.0)).xyx * 0.103100001811981201171875);
        vec3 _1207 = _1202 + vec3(dot(_1202, _1202.yzx + vec3(33.3300018310546875)));
        vec2 _1219 = (_1146 * 2.0299999713897705078125) + vec2(11.30000019073486328125);
        vec2 _1220 = floor(_1219);
        vec2 _1221 = fract(_1219);
        vec2 _1225 = (_1221 * _1221) * (vec2(3.0) - (_1221 * 2.0));
        vec3 _1228 = fract(_1220.xyx * 0.103100001811981201171875);
        vec3 _1233 = _1228 + vec3(dot(_1228, _1228.yzx + vec3(33.3300018310546875)));
        vec3 _1243 = fract((_1220 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
        vec3 _1248 = _1243 + vec3(dot(_1243, _1243.yzx + vec3(33.3300018310546875)));
        float _1255 = _1225.x;
        vec3 _1260 = fract((_1220 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
        vec3 _1265 = _1260 + vec3(dot(_1260, _1260.yzx + vec3(33.3300018310546875)));
        vec3 _1275 = fract((_1220 + vec2(1.0)).xyx * 0.103100001811981201171875);
        vec3 _1280 = _1275 + vec3(dot(_1275, _1275.yzx + vec3(33.3300018310546875)));
        vec2 _1293 = (_1146 * 4.099999904632568359375) + vec2(5.099999904632568359375);
        vec2 _1294 = floor(_1293);
        vec2 _1295 = fract(_1293);
        vec2 _1299 = (_1295 * _1295) * (vec2(3.0) - (_1295 * 2.0));
        vec3 _1302 = fract(_1294.xyx * 0.103100001811981201171875);
        vec3 _1307 = _1302 + vec3(dot(_1302, _1302.yzx + vec3(33.3300018310546875)));
        vec3 _1317 = fract((_1294 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
        vec3 _1322 = _1317 + vec3(dot(_1317, _1317.yzx + vec3(33.3300018310546875)));
        float _1329 = _1299.x;
        vec3 _1334 = fract((_1294 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
        vec3 _1339 = _1334 + vec3(dot(_1334, _1334.yzx + vec3(33.3300018310546875)));
        vec3 _1349 = fract((_1294 + vec2(1.0)).xyx * 0.103100001811981201171875);
        vec3 _1354 = _1349 + vec3(dot(_1349, _1349.yzx + vec3(33.3300018310546875)));
        float _1365 = ((mix(mix(fract((_1160.x + _1160.y) * _1160.z), fract((_1175.x + _1175.y) * _1175.z), _1182), mix(fract((_1192.x + _1192.y) * _1192.z), fract((_1207.x + _1207.y) * _1207.z), _1182), _1152.y) * 0.519999980926513671875) + (mix(mix(fract((_1233.x + _1233.y) * _1233.z), fract((_1248.x + _1248.y) * _1248.z), _1255), mix(fract((_1265.x + _1265.y) * _1265.z), fract((_1280.x + _1280.y) * _1280.z), _1255), _1225.y) * 0.2700000107288360595703125)) + (mix(mix(fract((_1307.x + _1307.y) * _1307.z), fract((_1322.x + _1322.y) * _1322.z), _1329), mix(fract((_1339.x + _1339.y) * _1339.z), fract((_1354.x + _1354.y) * _1354.z), _1329), _1299.y) * 0.14000000059604644775390625);
        vec2 _1367 = (_1146 * 8.30000019073486328125) + vec2(1.7000000476837158203125);
        vec2 _1368 = floor(_1367);
        vec2 _1369 = fract(_1367);
        vec2 _1373 = (_1369 * _1369) * (vec2(3.0) - (_1369 * 2.0));
        vec3 _1376 = fract(_1368.xyx * 0.103100001811981201171875);
        vec3 _1381 = _1376 + vec3(dot(_1376, _1376.yzx + vec3(33.3300018310546875)));
        vec3 _1391 = fract((_1368 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
        vec3 _1396 = _1391 + vec3(dot(_1391, _1391.yzx + vec3(33.3300018310546875)));
        float _1403 = _1373.x;
        vec3 _1408 = fract((_1368 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
        vec3 _1413 = _1408 + vec3(dot(_1408, _1408.yzx + vec3(33.3300018310546875)));
        vec3 _1423 = fract((_1368 + vec2(1.0)).xyx * 0.103100001811981201171875);
        vec3 _1428 = _1423 + vec3(dot(_1423, _1423.yzx + vec3(33.3300018310546875)));
        vec3 _1448 = UnityPerMaterial._VeinCol.xyz * (pow(clamp(1.0 - (abs((_1365 + (mix(mix(fract((_1381.x + _1381.y) * _1381.z), fract((_1396.x + _1396.y) * _1396.z), _1403), mix(fract((_1413.x + _1413.y) * _1413.z), fract((_1428.x + _1428.y) * _1428.z), _1403), _1373.y) * 0.070000000298023223876953125)) - 0.5) * 42.0), 0.0, 1.0), 2.0) * smoothstep(0.519999980926513671875, 0.62000000476837158203125, _1065 + (mix(mix(fract((_1081.x + _1081.y) * _1081.z), fract((_1096.x + _1096.y) * _1096.z), _1103), mix(fract((_1113.x + _1113.y) * _1113.z), fract((_1128.x + _1128.y) * _1128.z), _1103), _1073.y) * 0.070000000298023223876953125)));
        _1460 = ((_809 + ((((UnityPerMaterial._VeinCol.xyz * mix(vec3(0.0), texture(SPIRV_Cross_Combined_EmissionMapsampler_EmissionMap, vary_TEXCOORD0).xyz, bvec3(UnityPerMaterial._HasEmission > 0.5)).y) * UnityPerMaterial._Veins) * (0.7200000286102294921875 + (0.2800000011920928955078125 * sin((_Globals._OCMood.z * 9.0) + (vary_TEXCOORD1.y * 7.0))))) * 0.62000000476837158203125)) + ((_1448 * clamp(UnityPerMaterial._Veins - 1.14999997615814208984375, 0.0, 1.0)) * 0.60000002384185791015625)) + (((UnityPerMaterial._VeinCol.xyz * _791) * clamp(UnityPerMaterial._Veins - 0.89999997615814208984375, 0.0, 1.0)) * 0.070000000298023223876953125);
    }
    else
    {
        _1460 = _809;
    }
    vec4 _1464 = vec4(_597, 1.0);
    vec4 _1467 = _597.xyzz * _597.yzzx;
    vec3 _1496 = vec3(dot(RTLight.rtSH[0], _1464), dot(RTLight.rtSH[1], _1464), dot(RTLight.rtSH[2], _1464)) + (vec3(dot(RTLight.rtSH[3], _1467), dot(RTLight.rtSH[4], _1467), dot(RTLight.rtSH[5], _1467)) + (RTLight.rtSH[6].xyz * ((_597.x * _597.x) - (_597.y * _597.y))));
    vec3 _1497 = mix(mix(max(_1496, vec3(0.0)), vec3(0.0), isnan(_1496)), _1496, isnan(vec3(0.0)));
    vec4 _1527;
    do
    {
        if (_652)
        {
            _1527 = vec4(0.0, 0.0, 0.0, 4.0);
            break;
        }
        _1527 = vec4((vec4(vary_TEXCOORD1, 1.0) * spvWorkaroundRowMajor(RTLight.rtW2S[_651])).xyz, float(_651));
        break;
    } while(false);
    vec2 _1532 = gl_FragCoord.xy * RTView.rtScreen.zw;
    float _1533 = 1.0 - clamp(0.1599999964237213134765625 + (_601.x * 0.62000000476837158203125), 0.0, 1.0);
    float _1534 = _1533 * _1533;
    float _1535 = isnan(0.01200000010430812835693359375) ? _1534 : (isnan(_1534) ? 0.01200000010430812835693359375 : max(_1534, 0.01200000010430812835693359375));
    vec3 _1536 = _607 * 0.959999978542327880859375;
    vec4 _1540 = textureLod(SPIRV_Cross_CombinedrtOcclusionsampler_LinearClamp, _1532, 0.0);
    float _1541 = _1540.x;
    float _1545 = mix(1.0, _1541, RTLight.rtTile.w);
    float _1546 = isnan(_1541) ? 1.0 : (isnan(1.0) ? _1541 : min(1.0, _1541));
    float _1547 = dot(_597, _612);
    float _1649;
    do
    {
        if (_1527.w > 3.5)
        {
            _1649 = 1.0;
            break;
        }
        vec2 _1558 = RTLight.rtShadow.xx * 1.14999997615814208984375;
        float _1569 = float(2 - abs(-1));
        float _1579 = float(2 - abs(0));
        float _1590 = float(2 - abs(1));
        _1649 = mix(1.0, (((((((_1569 * (((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_1527.xy + (vec2(-1.0) * _1558), _1527.z), 0.0) * _1569) + (textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_1527.xy + (vec2(0.0, -1.0) * _1558), _1527.z), 0.0) * _1579)) + (textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_1527.xy + (vec2(1.0, -1.0) * _1558), _1527.z), 0.0) * _1590))) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_1527.xy + (vec2(-1.0, 0.0) * _1558), _1527.z), 0.0) * _1569) * _1579)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_1527.xy, _1527.z), 0.0) * _1579) * _1579)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_1527.xy + (vec2(1.0, 0.0) * _1558), _1527.z), 0.0) * _1590) * _1579)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_1527.xy + (vec2(-1.0, 1.0) * _1558), _1527.z), 0.0) * _1569) * _1590)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_1527.xy + (vec2(0.0, 1.0) * _1558), _1527.z), 0.0) * _1579) * _1590)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_1527.xy + _1558, _1527.z), 0.0) * _1590) * _1590)) * 0.0625, RTLight.rtShadow.w);
        break;
    } while(false);
    vec3 _1650 = vary_TEXCOORD1 - RTView.rtCam.xyz;
    vec4 _1675 = (vec4(-1.0, -0.0274999998509883880615234375, -0.572000026702880859375, 0.02199999988079071044921875) * _1533) + vec4(1.0, 0.0425000004470348358154296875, 1.03999996185302734375, -0.039999999105930328369140625);
    float _1676 = _1675.x;
    float _1677 = _1676 * _1676;
    float _1679 = exp2((-9.27999973297119140625) * clamp(_1547, 0.0, 1.0));
    float _1683 = ((isnan(_1679) ? _1677 : (isnan(_1677) ? _1679 : min(_1677, _1679))) * _1676) + _1675.y;
    vec3 _1736;
    do
    {
        float _1698 = clamp(_774, 0.0, 1.0);
        if (_1698 <= 0.0)
        {
            _1736 = vec3(0.0);
            break;
        }
        vec3 _1703 = normalize(RTLight.rtSunDir.xyz + _612);
        float _1705 = clamp(dot(_597, _1703), 0.0, 1.0);
        float _1709 = abs(_1547) + 9.9999997473787516355514526367188e-05;
        float _1710 = _1535 * _1535;
        float _1714 = (((_1705 * _1710) - _1705) * _1705) + 1.0;
        float _1717 = 1.0 - _1535;
        float _1724 = (_1698 * ((_1709 * _1717) + _1535)) + (_1709 * ((_1698 * _1717) + _1535));
        float _1731 = (_1710 / (_1714 * _1714)) * (0.5 / (isnan(9.9999997473787516355514526367188e-05) ? _1724 : (isnan(_1724) ? 9.9999997473787516355514526367188e-05 : max(_1724, 9.9999997473787516355514526367188e-05))));
        _1736 = (_1536 + ((vec3(0.039999999105930328369140625) + (vec3(0.959999978542327880859375) * pow(1.0 - clamp(dot(RTLight.rtSunDir.xyz, _1703), 0.0, 1.0), 5.0))) * (isnan(60.0) ? _1731 : (isnan(_1731) ? 60.0 : min(_1731, 60.0))))) * _1698;
        break;
    } while(false);
    uvec2 _1746 = min(uvec2(clamp(_1532, vec2(0.0), vec2(1.0)) * RTLight.rtTile.xy), uvec2(15u, 8u));
    uint _1750 = (_1746.y * 16u) + _1746.x;
    uint _1751 = _1750 >> 2u;
    uint _1752 = _1750 & 3u;
    vec3 _1756;
    _1756 = (((_1497 * _1536) * _1546) + ((textureLod(SPIRV_Cross_CombinedrtReflectionsampler_rtReflection, reflect(_793, _597), (_1533 * (1.7000000476837158203125 - (0.699999988079071044921875 * _1533))) * RTLight.rtTile.z).xyz * ((vec3(0.039999999105930328369140625) * (((-1.03999996185302734375) * _1683) + _1675.z)) + vec3((1.03999996185302734375 * _1683) + _1675.w))) * _1546)) + ((_1736 * RTLight.rtSunCol.xyz) * (mix(_1649, 1.0, clamp((dot(_1650, _1650) * RTLight.rtShadow.y) + RTLight.rtShadow.z, 0.0, 1.0)) * _1545));
    vec3 _1757;
    uint _1760;
    SPIRV_CROSS_LOOP
    for (uint _1759 = RTLight.rtMask[_1751][_1752]; _1759 != 0u; _1756 = _1757, _1759 = _1760)
    {
        uint _1764 = uint(findLSB(_1759));
        _1760 = _1759 & (_1759 - 1u);
        vec3 _1769 = RTLight.rtLPos[_1764].xyz - vary_TEXCOORD1;
        float _1770 = dot(_1769, _1769);
        float _1771 = isnan(9.9999997473787516355514526367188e-05) ? _1770 : (isnan(_1770) ? 9.9999997473787516355514526367188e-05 : max(_1770, 9.9999997473787516355514526367188e-05));
        vec3 _1774 = _1769 / vec3(sqrt(_1771));
        float _1777 = _1771 * RTLight.rtLPos[_1764].w;
        float _1780 = clamp(1.0 - (_1777 * _1777), 0.0, 1.0);
        vec3 _1827;
        do
        {
            float _1789 = clamp(dot(_597, _1774), 0.0, 1.0);
            if (_1789 <= 0.0)
            {
                _1827 = vec3(0.0);
                break;
            }
            vec3 _1794 = normalize(_1774 + _612);
            float _1796 = clamp(dot(_597, _1794), 0.0, 1.0);
            float _1800 = abs(_1547) + 9.9999997473787516355514526367188e-05;
            float _1801 = _1535 * _1535;
            float _1805 = (((_1796 * _1801) - _1796) * _1796) + 1.0;
            float _1808 = 1.0 - _1535;
            float _1815 = (_1789 * ((_1800 * _1808) + _1535)) + (_1800 * ((_1789 * _1808) + _1535));
            float _1822 = (_1801 / (_1805 * _1805)) * (0.5 / (isnan(9.9999997473787516355514526367188e-05) ? _1815 : (isnan(_1815) ? 9.9999997473787516355514526367188e-05 : max(_1815, 9.9999997473787516355514526367188e-05))));
            _1827 = (_1536 + ((vec3(0.039999999105930328369140625) + (vec3(0.959999978542327880859375) * pow(1.0 - clamp(dot(_1774, _1794), 0.0, 1.0), 5.0))) * (isnan(60.0) ? _1822 : (isnan(_1822) ? 60.0 : min(_1822, 60.0))))) * _1789;
            break;
        } while(false);
        _1757 = _1756 + ((_1827 * RTLight.rtLCol[_1764].xyz) * (((_1780 * _1780) / _1771) * _1545));
    }
    vec4 _1835 = vec4(_1756 + ((_1460 + ((_607 * _1497) * 0.300000011920928955078125)) + (vec3(1.5, 1.0499999523162841796875, 0.85000002384185791015625) * (UnityPerMaterial._Flash * (0.100000001490116119384765625 + ((1.5 * _790) * _790))))), 1.0);
    float _1837 = length(_1650);
    vec3 _1840 = _1650 / vec3(isnan(0.001000000047497451305389404296875) ? _1837 : (isnan(_1837) ? 0.001000000047497451305389404296875 : max(_1837, 0.001000000047497451305389404296875)));
    float _1842 = isnan(0.0) ? RTView.rtCam.y : (isnan(RTView.rtCam.y) ? 0.0 : max(RTView.rtCam.y, 0.0));
    float _1844 = isnan(0.0) ? vary_TEXCOORD1.y : (isnan(vary_TEXCOORD1.y) ? 0.0 : max(vary_TEXCOORD1.y, 0.0));
    float _1860 = _1837 - _Globals._OCFog.z;
    float _1873 = _1840.y;
    vec3 _1879 = normalize(vec3(_1840.x, ((isnan(0.0) ? _1873 : (isnan(_1873) ? 0.0 : max(_1873, 0.0))) * 0.60000002384185791015625) + 0.0350000001490116119384765625, _1840.z));
    float _1880 = _1879.y;
    float _1881 = isnan(0.0) ? _1880 : (isnan(_1880) ? 0.0 : max(_1880, 0.0));
    float _1892 = clamp((dot(normalize(_1879.xz + vec2(9.9999997473787516355514526367188e-05)), normalize(_Globals._OCSun.xz)) * 0.5) + 0.5, 0.0, 1.0);
    float _1893 = _1892 * _1892;
    float _1907 = clamp(dot(_1879, _Globals._OCSun.xyz), 0.0, 1.0);
    float _1908 = _1907 * _1907;
    float _1909 = _1908 * _1908;
    float _1910 = _1909 * _1909;
    float _1911 = _1910 * _1910;
    float _1912 = _1911 * _1911;
    vec3 _1932 = ((mix(mix(mix(vec3(0.540000021457672119140625, 0.4199999868869781494140625, 0.4799999892711639404296875), vec3(1.37999999523162841796875, 0.60000002384185791015625, 0.20000000298023223876953125), vec3(_1893 * _1892)), mix(vec3(0.2700000107288360595703125, 0.3400000035762786865234375, 0.5299999713897705078125), vec3(0.7200000286102294921875, 0.4099999964237213134765625, 0.2700000107288360595703125), vec3(_1893)), vec3(smoothstep(0.0, 0.20000000298023223876953125, _1881))), vec3(0.07500000298023223876953125, 0.16500000655651092529296875, 0.36000001430511474609375), vec3(smoothstep(0.0599999986588954925537109375, 0.7799999713897705078125, _1881))) + (_Globals._OCSunCol.xyz * ((_1910 * 0.070000000298023223876953125) + ((_1912 * _1912) * 0.20000000298023223876953125)))) * mix(vec3(1.0), vec3(1.15999996662139892578125, 0.7400000095367431640625, 0.660000026226043701171875), vec3(clamp(-_Globals._OCMood.x, 0.0, 1.0)))) * mix(vec3(1.0), vec3(0.939999997615814208984375, 1.019999980926513671875, 1.10000002384185791015625), vec3(clamp(_Globals._OCMood.x, 0.0, 1.0)));
    vec3 _1948 = mix(_1835.xyz, (mix(_1932, (vec3(0.4000000059604644775390625, 0.4699999988079071044921875, 0.62000000476837158203125) * dot(_1932, vec3(0.300000011920928955078125, 0.550000011920928955078125, 0.1500000059604644775390625))) * 0.7200000286102294921875, vec3(_Globals._OCMood.y * 0.85000002384185791015625)) * 0.920000016689300537109375) + (vec3(0.100000001490116119384765625, 0.12999999523162841796875, 0.20000000298023223876953125) * _Globals._OCMood.w), vec3(clamp((1.0 - exp(((-(isnan(0.0) ? _1860 : (isnan(_1860) ? 0.0 : max(_1860, 0.0)))) * _Globals._OCFog.x) * ((exp((-(isnan(_1844) ? _1842 : (isnan(_1842) ? _1844 : min(_1842, _1844)))) * _Globals._OCFog.y) * 0.64999997615814208984375) + (exp((-(isnan(_1844) ? _1842 : (isnan(_1842) ? _1844 : max(_1842, _1844)))) * _Globals._OCFog.y) * 0.3499999940395355224609375)))) * _Globals._OCFog.w, 0.0, 1.0)));
    out_var_SV_Target = vec4(_1948.x, _1948.y, _1948.z, _1835.w);
}

