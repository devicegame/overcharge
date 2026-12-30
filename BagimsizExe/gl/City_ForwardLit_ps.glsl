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
    float _Bump;
    float _SmoothMul;
    float _MetalMul;
    float _Macro;
    float _Wet;
} UnityPerMaterial;

uniform sampler2D SPIRV_Cross_Combined_BaseMapsampler_BaseMap;
uniform sampler2D SPIRV_Cross_Combined_MaskMapsampler_MaskMap;
uniform sampler2D SPIRV_Cross_Combined_BumpMapsampler_BumpMap;
uniform sampler2D SPIRV_Cross_Combined_NoiseMapsampler_NoiseMap;
uniform sampler2D SPIRV_Cross_CombinedrtOcclusionsampler_LinearClamp;
uniform sampler2DShadow SPIRV_Cross_CombinedrtShadowMaprtShadowCmp;
uniform samplerCube SPIRV_Cross_CombinedrtReflectionsampler_rtReflection;

layout(location = 0) in vec2 vary_TEXCOORD0;
layout(location = 1) in vec3 vary_TEXCOORD1;
layout(location = 2) in vec3 vary_TEXCOORD2;
layout(location = 3) in vec4 vary_TEXCOORD3;
layout(location = 5) in vec4 vary_COLOR;
layout(location = 0) out vec4 out_var_SV_Target;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    vec4 _200 = texture(SPIRV_Cross_Combined_BaseMapsampler_BaseMap, vary_TEXCOORD0);
    vec4 _204 = texture(SPIRV_Cross_Combined_MaskMapsampler_MaskMap, vary_TEXCOORD0);
    vec4 _208 = texture(SPIRV_Cross_Combined_BumpMapsampler_BumpMap, vary_TEXCOORD0);
    vec2 _214 = ((_208.xy * 2.0) - vec2(1.0)) * UnityPerMaterial._Bump;
    float _218 = sqrt(clamp(1.0 - dot(_214, _214), 0.0, 1.0));
    vec3 _222 = normalize(vary_TEXCOORD2);
    vec3 _228 = normalize((vary_TEXCOORD3.xyz - (_222 * dot(_222, vary_TEXCOORD3.xyz))) + vec3(9.9999997473787516355514526367188e-06, 0.0, 0.0));
    vec4 _253 = texture(SPIRV_Cross_Combined_NoiseMapsampler_NoiseMap, mix(vec2(vary_TEXCOORD1.x + vary_TEXCOORD1.z, vary_TEXCOORD1.y), vary_TEXCOORD1.xz, bvec2(abs(vary_TEXCOORD2.y) > 0.60000002384185791015625)) * 0.0430000014603137969970703125);
    vec3 _267 = ((_200.xyz * UnityPerMaterial._Tint.xyz) * vary_COLOR.xyz) * mix(1.0, 0.62000000476837158203125 + (_253.x * 0.800000011920928955078125), UnityPerMaterial._Macro);
    float _279 = (UnityPerMaterial._Wet * smoothstep(0.519999980926513671875, 0.699999988079071044921875, _253.z)) * clamp(vary_TEXCOORD2.y, 0.0, 1.0);
    vec3 _282 = mix(_267, _267 * vec3(1.0499999523162841796875, 0.959999978542327880859375, 0.86000001430511474609375), vec3(_253.y * UnityPerMaterial._Macro)) * (1.0 - (_279 * 0.449999988079071044921875));
    vec3 _291 = normalize(mix(normalize(((_228 * _214.x) + ((cross(_222, _228) * vary_TEXCOORD3.w) * _214.y)) + (_222 * (isnan(0.001000000047497451305389404296875) ? _218 : (isnan(_218) ? 0.001000000047497451305389404296875 : max(_218, 0.001000000047497451305389404296875))))), _222, vec3(_279 * 0.85000002384185791015625)));
    float _295 = _204.z * UnityPerMaterial._MetalMul;
    float _297 = _204.x;
    vec3 _302 = normalize(RTView.rtCam.xyz - vary_TEXCOORD1);
    vec4 _354;
    do
    {
        vec3 _308 = vary_TEXCOORD1 - RTLight.rtSph[0].xyz;
        vec3 _313 = vary_TEXCOORD1 - RTLight.rtSph[1].xyz;
        vec3 _318 = vary_TEXCOORD1 - RTLight.rtSph[2].xyz;
        vec3 _323 = vary_TEXCOORD1 - RTLight.rtSph[3].xyz;
        int _341 = ((dot(_308, _308) < RTLight.rtSph[0].w) ? 0 : ((dot(_313, _313) < RTLight.rtSph[1].w) ? 1 : ((dot(_318, _318) < RTLight.rtSph[2].w) ? 2 : ((dot(_323, _323) < RTLight.rtSph[3].w) ? 3 : 4))));
        if (_341 > 3)
        {
            _354 = vec4(0.0, 0.0, 0.0, 4.0);
            break;
        }
        _354 = vec4((vec4(vary_TEXCOORD1, 1.0) * spvWorkaroundRowMajor(RTLight.rtW2S[_341])).xyz, float(_341));
        break;
    } while(false);
    float _355 = _291.x;
    float _356 = _291.y;
    vec4 _358 = vec4(_355, _356, _291.z, 1.0);
    vec4 _361 = _291.xyzz * _291.yzzx;
    vec3 _390 = vec3(dot(RTLight.rtSH[0], _358), dot(RTLight.rtSH[1], _358), dot(RTLight.rtSH[2], _358)) + (vec3(dot(RTLight.rtSH[3], _361), dot(RTLight.rtSH[4], _361), dot(RTLight.rtSH[5], _361)) + (RTLight.rtSH[6].xyz * ((_355 * _355) - (_356 * _356))));
    vec2 _396 = gl_FragCoord.xy * RTView.rtScreen.zw;
    float _397 = 1.0 - clamp(mix(_204.y * UnityPerMaterial._SmoothMul, 0.920000016689300537109375, _279), 0.0, 1.0);
    float _398 = _397 * _397;
    float _399 = isnan(0.01200000010430812835693359375) ? _398 : (isnan(_398) ? 0.01200000010430812835693359375 : max(_398, 0.01200000010430812835693359375));
    vec3 _402 = _282 * (0.959999978542327880859375 * (1.0 - _295));
    vec3 _404 = mix(vec3(0.039999999105930328369140625), _282, vec3(_295));
    vec4 _408 = textureLod(SPIRV_Cross_CombinedrtOcclusionsampler_LinearClamp, _396, 0.0);
    float _409 = _408.x;
    float _413 = mix(1.0, _409, RTLight.rtTile.w);
    float _414 = isnan(_409) ? _297 : (isnan(_297) ? _409 : min(_297, _409));
    float _415 = dot(_291, _302);
    float _517;
    do
    {
        if (_354.w > 3.5)
        {
            _517 = 1.0;
            break;
        }
        vec2 _426 = RTLight.rtShadow.xx * 1.14999997615814208984375;
        float _437 = float(2 - abs(-1));
        float _447 = float(2 - abs(0));
        float _458 = float(2 - abs(1));
        _517 = mix(1.0, (((((((_437 * (((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_354.xy + (vec2(-1.0) * _426), _354.z), 0.0) * _437) + (textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_354.xy + (vec2(0.0, -1.0) * _426), _354.z), 0.0) * _447)) + (textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_354.xy + (vec2(1.0, -1.0) * _426), _354.z), 0.0) * _458))) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_354.xy + (vec2(-1.0, 0.0) * _426), _354.z), 0.0) * _437) * _447)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_354.xy, _354.z), 0.0) * _447) * _447)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_354.xy + (vec2(1.0, 0.0) * _426), _354.z), 0.0) * _458) * _447)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_354.xy + (vec2(-1.0, 1.0) * _426), _354.z), 0.0) * _437) * _458)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_354.xy + (vec2(0.0, 1.0) * _426), _354.z), 0.0) * _447) * _458)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_354.xy + _426, _354.z), 0.0) * _458) * _458)) * 0.0625, RTLight.rtShadow.w);
        break;
    } while(false);
    vec3 _518 = vary_TEXCOORD1 - RTView.rtCam.xyz;
    vec4 _544 = (vec4(-1.0, -0.0274999998509883880615234375, -0.572000026702880859375, 0.02199999988079071044921875) * _397) + vec4(1.0, 0.0425000004470348358154296875, 1.03999996185302734375, -0.039999999105930328369140625);
    float _545 = _544.x;
    float _546 = _545 * _545;
    float _548 = exp2((-9.27999973297119140625) * clamp(_415, 0.0, 1.0));
    float _552 = ((isnan(_548) ? _546 : (isnan(_546) ? _548 : min(_546, _548))) * _545) + _544.y;
    vec3 _610;
    do
    {
        float _571 = clamp(dot(_291, RTLight.rtSunDir.xyz), 0.0, 1.0);
        if (_571 <= 0.0)
        {
            _610 = vec3(0.0);
            break;
        }
        vec3 _576 = normalize(RTLight.rtSunDir.xyz + _302);
        float _578 = clamp(dot(_291, _576), 0.0, 1.0);
        float _582 = abs(_415) + 9.9999997473787516355514526367188e-05;
        float _583 = _399 * _399;
        float _587 = (((_578 * _583) - _578) * _578) + 1.0;
        float _590 = 1.0 - _399;
        float _597 = (_571 * ((_582 * _590) + _399)) + (_582 * ((_571 * _590) + _399));
        float _605 = (_583 / (_587 * _587)) * (0.5 / (isnan(9.9999997473787516355514526367188e-05) ? _597 : (isnan(_597) ? 9.9999997473787516355514526367188e-05 : max(_597, 9.9999997473787516355514526367188e-05))));
        _610 = (_402 + ((_404 + ((vec3(1.0) - _404) * pow(1.0 - clamp(dot(RTLight.rtSunDir.xyz, _576), 0.0, 1.0), 5.0))) * (isnan(60.0) ? _605 : (isnan(_605) ? 60.0 : min(_605, 60.0))))) * _571;
        break;
    } while(false);
    uvec2 _623 = min(uvec2(clamp(_396, vec2(0.0), vec2(1.0)) * RTLight.rtTile.xy), uvec2(15u, 8u));
    uint _627 = (_623.y * 16u) + _623.x;
    uint _628 = _627 >> 2u;
    uint _629 = _627 & 3u;
    vec3 _633;
    _633 = (((mix(mix(max(_390, vec3(0.0)), vec3(0.0), isnan(_390)), _390, isnan(vec3(0.0))) * _402) * _414) + ((textureLod(SPIRV_Cross_CombinedrtReflectionsampler_rtReflection, reflect(-_302, _291), (_397 * (1.7000000476837158203125 - (0.699999988079071044921875 * _397))) * RTLight.rtTile.z).xyz * ((_404 * (((-1.03999996185302734375) * _552) + _544.z)) + vec3((1.03999996185302734375 * _552) + _544.w))) * _414)) + ((_610 * RTLight.rtSunCol.xyz) * (mix(_517, 1.0, clamp((dot(_518, _518) * RTLight.rtShadow.y) + RTLight.rtShadow.z, 0.0, 1.0)) * _413));
    vec3 _634;
    uint _637;
    SPIRV_CROSS_LOOP
    for (uint _636 = RTLight.rtMask[_628][_629]; _636 != 0u; _633 = _634, _636 = _637)
    {
        uint _641 = uint(findLSB(_636));
        _637 = _636 & (_636 - 1u);
        vec3 _646 = RTLight.rtLPos[_641].xyz - vary_TEXCOORD1;
        float _647 = dot(_646, _646);
        float _648 = isnan(9.9999997473787516355514526367188e-05) ? _647 : (isnan(_647) ? 9.9999997473787516355514526367188e-05 : max(_647, 9.9999997473787516355514526367188e-05));
        vec3 _651 = _646 / vec3(sqrt(_648));
        float _654 = _648 * RTLight.rtLPos[_641].w;
        float _657 = clamp(1.0 - (_654 * _654), 0.0, 1.0);
        vec3 _705;
        do
        {
            float _666 = clamp(dot(_291, _651), 0.0, 1.0);
            if (_666 <= 0.0)
            {
                _705 = vec3(0.0);
                break;
            }
            vec3 _671 = normalize(_651 + _302);
            float _673 = clamp(dot(_291, _671), 0.0, 1.0);
            float _677 = abs(_415) + 9.9999997473787516355514526367188e-05;
            float _678 = _399 * _399;
            float _682 = (((_673 * _678) - _673) * _673) + 1.0;
            float _685 = 1.0 - _399;
            float _692 = (_666 * ((_677 * _685) + _399)) + (_677 * ((_666 * _685) + _399));
            float _700 = (_678 / (_682 * _682)) * (0.5 / (isnan(9.9999997473787516355514526367188e-05) ? _692 : (isnan(_692) ? 9.9999997473787516355514526367188e-05 : max(_692, 9.9999997473787516355514526367188e-05))));
            _705 = (_402 + ((_404 + ((vec3(1.0) - _404) * pow(1.0 - clamp(dot(_651, _671), 0.0, 1.0), 5.0))) * (isnan(60.0) ? _700 : (isnan(_700) ? 60.0 : min(_700, 60.0))))) * _666;
            break;
        } while(false);
        _634 = _633 + ((_705 * RTLight.rtLCol[_641].xyz) * (((_657 * _657) / _648) * _413));
    }
    vec4 _712 = vec4(_633, 1.0);
    float _714 = length(_518);
    vec3 _717 = _518 / vec3(isnan(0.001000000047497451305389404296875) ? _714 : (isnan(_714) ? 0.001000000047497451305389404296875 : max(_714, 0.001000000047497451305389404296875)));
    float _719 = isnan(0.0) ? RTView.rtCam.y : (isnan(RTView.rtCam.y) ? 0.0 : max(RTView.rtCam.y, 0.0));
    float _720 = isnan(0.0) ? vary_TEXCOORD1.y : (isnan(vary_TEXCOORD1.y) ? 0.0 : max(vary_TEXCOORD1.y, 0.0));
    float _736 = _714 - _Globals._OCFog.z;
    float _749 = _717.y;
    vec3 _755 = normalize(vec3(_717.x, ((isnan(0.0) ? _749 : (isnan(_749) ? 0.0 : max(_749, 0.0))) * 0.60000002384185791015625) + 0.0350000001490116119384765625, _717.z));
    float _756 = _755.y;
    float _757 = isnan(0.0) ? _756 : (isnan(_756) ? 0.0 : max(_756, 0.0));
    float _768 = clamp((dot(normalize(_755.xz + vec2(9.9999997473787516355514526367188e-05)), normalize(_Globals._OCSun.xz)) * 0.5) + 0.5, 0.0, 1.0);
    float _769 = _768 * _768;
    float _783 = clamp(dot(_755, _Globals._OCSun.xyz), 0.0, 1.0);
    float _784 = _783 * _783;
    float _785 = _784 * _784;
    float _786 = _785 * _785;
    float _787 = _786 * _786;
    float _788 = _787 * _787;
    vec3 _808 = ((mix(mix(mix(vec3(0.540000021457672119140625, 0.4199999868869781494140625, 0.4799999892711639404296875), vec3(1.37999999523162841796875, 0.60000002384185791015625, 0.20000000298023223876953125), vec3(_769 * _768)), mix(vec3(0.2700000107288360595703125, 0.3400000035762786865234375, 0.5299999713897705078125), vec3(0.7200000286102294921875, 0.4099999964237213134765625, 0.2700000107288360595703125), vec3(_769)), vec3(smoothstep(0.0, 0.20000000298023223876953125, _757))), vec3(0.07500000298023223876953125, 0.16500000655651092529296875, 0.36000001430511474609375), vec3(smoothstep(0.0599999986588954925537109375, 0.7799999713897705078125, _757))) + (_Globals._OCSunCol.xyz * ((_786 * 0.070000000298023223876953125) + ((_788 * _788) * 0.20000000298023223876953125)))) * mix(vec3(1.0), vec3(1.15999996662139892578125, 0.7400000095367431640625, 0.660000026226043701171875), vec3(clamp(-_Globals._OCMood.x, 0.0, 1.0)))) * mix(vec3(1.0), vec3(0.939999997615814208984375, 1.019999980926513671875, 1.10000002384185791015625), vec3(clamp(_Globals._OCMood.x, 0.0, 1.0)));
    vec3 _824 = mix(_712.xyz, (mix(_808, (vec3(0.4000000059604644775390625, 0.4699999988079071044921875, 0.62000000476837158203125) * dot(_808, vec3(0.300000011920928955078125, 0.550000011920928955078125, 0.1500000059604644775390625))) * 0.7200000286102294921875, vec3(_Globals._OCMood.y * 0.85000002384185791015625)) * 0.920000016689300537109375) + (vec3(0.100000001490116119384765625, 0.12999999523162841796875, 0.20000000298023223876953125) * _Globals._OCMood.w), vec3(clamp((1.0 - exp(((-(isnan(0.0) ? _736 : (isnan(_736) ? 0.0 : max(_736, 0.0)))) * _Globals._OCFog.x) * ((exp((-(isnan(_720) ? _719 : (isnan(_719) ? _720 : min(_719, _720)))) * _Globals._OCFog.y) * 0.64999997615814208984375) + (exp((-(isnan(_720) ? _719 : (isnan(_719) ? _720 : max(_719, _720)))) * _Globals._OCFog.y) * 0.3499999940395355224609375)))) * _Globals._OCFog.w, 0.0, 1.0)));
    out_var_SV_Target = vec4(_824.x, _824.y, _824.z, _712.w);
}

