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
    vec4 _Tint;
    float _Cutoff;
    float _Wind;
    float _Trans;
    float _Stripes;
} UnityPerMaterial;

uniform sampler2D SPIRV_Cross_Combined_BaseMapsampler_BaseMap;
uniform sampler2DShadow SPIRV_Cross_CombinedrtShadowMaprtShadowCmp;
uniform sampler2D SPIRV_Cross_CombinedrtOcclusionsampler_LinearClamp;
uniform samplerCube SPIRV_Cross_CombinedrtReflectionsampler_rtReflection;

layout(location = 0) in vec2 vary_TEXCOORD0;
layout(location = 1) in vec3 vary_TEXCOORD1;
layout(location = 2) in vec3 vary_TEXCOORD2;
layout(location = 4) in vec2 vary_TEXCOORD4;
layout(location = 5) in vec4 vary_COLOR;
layout(location = 0) out vec4 out_var_SV_Target;

mat4 spvWorkaroundRowMajor(mat4 wrap) { return wrap; }

void main()
{
    vec4 _203 = texture(SPIRV_Cross_Combined_BaseMapsampler_BaseMap, vary_TEXCOORD0);
    vec3 _204 = normalize(vary_TEXCOORD2);
    vec3 _209 = vary_COLOR.xyz * UnityPerMaterial._Tint.xyz;
    bool _212 = UnityPerMaterial._Stripes > 0.5;
    vec3 _314;
    vec3 _315;
    if (_212)
    {
        vec2 _225 = vary_TEXCOORD0 * 90.0;
        vec2 _226 = floor(_225);
        vec2 _227 = fract(_225);
        vec2 _231 = (_227 * _227) * (vec2(3.0) - (_227 * 2.0));
        vec3 _234 = fract(_226.xyx * 0.103100001811981201171875);
        vec3 _239 = _234 + vec3(dot(_234, _234.yzx + vec3(33.3300018310546875)));
        vec3 _249 = fract((_226 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
        vec3 _254 = _249 + vec3(dot(_249, _249.yzx + vec3(33.3300018310546875)));
        float _261 = _231.x;
        vec3 _266 = fract((_226 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
        vec3 _271 = _266 + vec3(dot(_266, _266.yzx + vec3(33.3300018310546875)));
        vec3 _281 = fract((_226 + vec2(1.0)).xyx * 0.103100001811981201171875);
        vec3 _286 = _281 + vec3(dot(_281, _281.yzx + vec3(33.3300018310546875)));
        vec3 _303;
        if (!gl_FrontFacing)
        {
            _303 = -_204;
        }
        else
        {
            _303 = _204;
        }
        _314 = mix(vec3(0.89999997615814208984375, 0.86000001430511474609375, 0.7799999713897705078125), _209, vec3((vary_TEXCOORD4.y > 1.5) ? 1.0 : step(0.5, fract(vary_TEXCOORD0.x * 0.5)))) * (0.86000001430511474609375 + (0.14000000059604644775390625 * mix(mix(fract((_239.x + _239.y) * _239.z), fract((_254.x + _254.y) * _254.z), _261), mix(fract((_271.x + _271.y) * _271.z), fract((_286.x + _286.y) * _286.z), _261), _231.y)));
        _315 = _303;
    }
    else
    {
        if ((_203.w - UnityPerMaterial._Cutoff) < 0.0)
        {
            discard;
        }
        _314 = _209 * (_203.xyz * 1.25);
        _315 = _204;
    }
    int _359;
    bool _360;
    vec3 _320 = normalize(RTView.rtCam.xyz - vary_TEXCOORD1);
    vec4 _375;
    do
    {
        vec3 _326 = vary_TEXCOORD1 - RTLight.rtSph[0].xyz;
        vec3 _331 = vary_TEXCOORD1 - RTLight.rtSph[1].xyz;
        vec3 _336 = vary_TEXCOORD1 - RTLight.rtSph[2].xyz;
        vec3 _341 = vary_TEXCOORD1 - RTLight.rtSph[3].xyz;
        _359 = ((dot(_326, _326) < RTLight.rtSph[0].w) ? 0 : ((dot(_331, _331) < RTLight.rtSph[1].w) ? 1 : ((dot(_336, _336) < RTLight.rtSph[2].w) ? 2 : ((dot(_341, _341) < RTLight.rtSph[3].w) ? 3 : 4))));
        _360 = _359 > 3;
        if (_360)
        {
            _375 = vec4(0.0, 0.0, 0.0, 4.0);
            break;
        }
        _375 = vec4((vec4(vary_TEXCOORD1, 1.0) * spvWorkaroundRowMajor(RTLight.rtW2S[_359])).xyz, float(_359));
        break;
    } while(false);
    float _482;
    do
    {
        if (_375.w > 3.5)
        {
            _482 = 1.0;
            break;
        }
        vec2 _391 = RTLight.rtShadow.xx * 1.14999997615814208984375;
        float _402 = float(2 - abs(-1));
        float _412 = float(2 - abs(0));
        float _423 = float(2 - abs(1));
        _482 = mix(1.0, (((((((_402 * (((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_375.xy + (vec2(-1.0) * _391), _375.z), 0.0) * _402) + (textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_375.xy + (vec2(0.0, -1.0) * _391), _375.z), 0.0) * _412)) + (textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_375.xy + (vec2(1.0, -1.0) * _391), _375.z), 0.0) * _423))) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_375.xy + (vec2(-1.0, 0.0) * _391), _375.z), 0.0) * _402) * _412)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_375.xy, _375.z), 0.0) * _412) * _412)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_375.xy + (vec2(1.0, 0.0) * _391), _375.z), 0.0) * _423) * _412)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_375.xy + (vec2(-1.0, 1.0) * _391), _375.z), 0.0) * _402) * _423)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_375.xy + (vec2(0.0, 1.0) * _391), _375.z), 0.0) * _412) * _423)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_375.xy + _391, _375.z), 0.0) * _423) * _423)) * 0.0625, RTLight.rtShadow.w);
        break;
    } while(false);
    vec3 _488 = -_320;
    vec4 _518;
    do
    {
        if (_360)
        {
            _518 = vec4(0.0, 0.0, 0.0, 4.0);
            break;
        }
        _518 = vec4((vec4(vary_TEXCOORD1, 1.0) * spvWorkaroundRowMajor(RTLight.rtW2S[_359])).xyz, float(_359));
        break;
    } while(false);
    vec4 _522 = vec4(_315, 1.0);
    vec4 _525 = _315.xyzz * _315.yzzx;
    vec3 _554 = vec3(dot(RTLight.rtSH[0], _522), dot(RTLight.rtSH[1], _522), dot(RTLight.rtSH[2], _522)) + (vec3(dot(RTLight.rtSH[3], _525), dot(RTLight.rtSH[4], _525), dot(RTLight.rtSH[5], _525)) + (RTLight.rtSH[6].xyz * ((_315.x * _315.x) - (_315.y * _315.y))));
    vec2 _560 = gl_FragCoord.xy * RTView.rtScreen.zw;
    float _561 = 1.0 - (_212 ? 0.0999999940395355224609375 : 0.2799999713897705078125);
    float _562 = _561 * _561;
    float _563 = isnan(0.01200000010430812835693359375) ? _562 : (isnan(_562) ? 0.01200000010430812835693359375 : max(_562, 0.01200000010430812835693359375));
    vec3 _564 = _314 * 0.959999978542327880859375;
    vec4 _568 = textureLod(SPIRV_Cross_CombinedrtOcclusionsampler_LinearClamp, _560, 0.0);
    float _569 = _568.x;
    float _573 = mix(1.0, _569, RTLight.rtTile.w);
    float _574 = isnan(_569) ? 1.0 : (isnan(1.0) ? _569 : min(1.0, _569));
    float _575 = dot(_315, _320);
    float _677;
    do
    {
        if (_518.w > 3.5)
        {
            _677 = 1.0;
            break;
        }
        vec2 _586 = RTLight.rtShadow.xx * 1.14999997615814208984375;
        float _597 = float(2 - abs(-1));
        float _607 = float(2 - abs(0));
        float _618 = float(2 - abs(1));
        _677 = mix(1.0, (((((((_597 * (((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_518.xy + (vec2(-1.0) * _586), _518.z), 0.0) * _597) + (textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_518.xy + (vec2(0.0, -1.0) * _586), _518.z), 0.0) * _607)) + (textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_518.xy + (vec2(1.0, -1.0) * _586), _518.z), 0.0) * _618))) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_518.xy + (vec2(-1.0, 0.0) * _586), _518.z), 0.0) * _597) * _607)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_518.xy, _518.z), 0.0) * _607) * _607)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_518.xy + (vec2(1.0, 0.0) * _586), _518.z), 0.0) * _618) * _607)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_518.xy + (vec2(-1.0, 1.0) * _586), _518.z), 0.0) * _597) * _618)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_518.xy + (vec2(0.0, 1.0) * _586), _518.z), 0.0) * _607) * _618)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_518.xy + _586, _518.z), 0.0) * _618) * _618)) * 0.0625, RTLight.rtShadow.w);
        break;
    } while(false);
    vec3 _678 = vary_TEXCOORD1 - RTView.rtCam.xyz;
    vec4 _703 = (vec4(-1.0, -0.0274999998509883880615234375, -0.572000026702880859375, 0.02199999988079071044921875) * _561) + vec4(1.0, 0.0425000004470348358154296875, 1.03999996185302734375, -0.039999999105930328369140625);
    float _704 = _703.x;
    float _705 = _704 * _704;
    float _707 = exp2((-9.27999973297119140625) * clamp(_575, 0.0, 1.0));
    float _711 = ((isnan(_707) ? _705 : (isnan(_705) ? _707 : min(_705, _707))) * _704) + _703.y;
    vec3 _765;
    do
    {
        float _727 = clamp(dot(_315, RTLight.rtSunDir.xyz), 0.0, 1.0);
        if (_727 <= 0.0)
        {
            _765 = vec3(0.0);
            break;
        }
        vec3 _732 = normalize(RTLight.rtSunDir.xyz + _320);
        float _734 = clamp(dot(_315, _732), 0.0, 1.0);
        float _738 = abs(_575) + 9.9999997473787516355514526367188e-05;
        float _739 = _563 * _563;
        float _743 = (((_734 * _739) - _734) * _734) + 1.0;
        float _746 = 1.0 - _563;
        float _753 = (_727 * ((_738 * _746) + _563)) + (_738 * ((_727 * _746) + _563));
        float _760 = (_739 / (_743 * _743)) * (0.5 / (isnan(9.9999997473787516355514526367188e-05) ? _753 : (isnan(_753) ? 9.9999997473787516355514526367188e-05 : max(_753, 9.9999997473787516355514526367188e-05))));
        _765 = (_564 + ((vec3(0.039999999105930328369140625) + (vec3(0.959999978542327880859375) * pow(1.0 - clamp(dot(RTLight.rtSunDir.xyz, _732), 0.0, 1.0), 5.0))) * (isnan(60.0) ? _760 : (isnan(_760) ? 60.0 : min(_760, 60.0))))) * _727;
        break;
    } while(false);
    uvec2 _775 = min(uvec2(clamp(_560, vec2(0.0), vec2(1.0)) * RTLight.rtTile.xy), uvec2(15u, 8u));
    uint _779 = (_775.y * 16u) + _775.x;
    uint _780 = _779 >> 2u;
    uint _781 = _779 & 3u;
    vec3 _785;
    _785 = (((mix(mix(max(_554, vec3(0.0)), vec3(0.0), isnan(_554)), _554, isnan(vec3(0.0))) * _564) * _574) + ((textureLod(SPIRV_Cross_CombinedrtReflectionsampler_rtReflection, reflect(_488, _315), (_561 * (1.7000000476837158203125 - (0.699999988079071044921875 * _561))) * RTLight.rtTile.z).xyz * ((vec3(0.039999999105930328369140625) * (((-1.03999996185302734375) * _711) + _703.z)) + vec3((1.03999996185302734375 * _711) + _703.w))) * _574)) + ((_765 * RTLight.rtSunCol.xyz) * (mix(_677, 1.0, clamp((dot(_678, _678) * RTLight.rtShadow.y) + RTLight.rtShadow.z, 0.0, 1.0)) * _573));
    vec3 _786;
    uint _789;
    SPIRV_CROSS_LOOP
    for (uint _788 = RTLight.rtMask[_780][_781]; _788 != 0u; _785 = _786, _788 = _789)
    {
        uint _793 = uint(findLSB(_788));
        _789 = _788 & (_788 - 1u);
        vec3 _798 = RTLight.rtLPos[_793].xyz - vary_TEXCOORD1;
        float _799 = dot(_798, _798);
        float _800 = isnan(9.9999997473787516355514526367188e-05) ? _799 : (isnan(_799) ? 9.9999997473787516355514526367188e-05 : max(_799, 9.9999997473787516355514526367188e-05));
        vec3 _803 = _798 / vec3(sqrt(_800));
        float _806 = _800 * RTLight.rtLPos[_793].w;
        float _809 = clamp(1.0 - (_806 * _806), 0.0, 1.0);
        vec3 _856;
        do
        {
            float _818 = clamp(dot(_315, _803), 0.0, 1.0);
            if (_818 <= 0.0)
            {
                _856 = vec3(0.0);
                break;
            }
            vec3 _823 = normalize(_803 + _320);
            float _825 = clamp(dot(_315, _823), 0.0, 1.0);
            float _829 = abs(_575) + 9.9999997473787516355514526367188e-05;
            float _830 = _563 * _563;
            float _834 = (((_825 * _830) - _825) * _825) + 1.0;
            float _837 = 1.0 - _563;
            float _844 = (_818 * ((_829 * _837) + _563)) + (_829 * ((_818 * _837) + _563));
            float _851 = (_830 / (_834 * _834)) * (0.5 / (isnan(9.9999997473787516355514526367188e-05) ? _844 : (isnan(_844) ? 9.9999997473787516355514526367188e-05 : max(_844, 9.9999997473787516355514526367188e-05))));
            _856 = (_564 + ((vec3(0.039999999105930328369140625) + (vec3(0.959999978542327880859375) * pow(1.0 - clamp(dot(_803, _823), 0.0, 1.0), 5.0))) * (isnan(60.0) ? _851 : (isnan(_851) ? 60.0 : min(_851, 60.0))))) * _818;
            break;
        } while(false);
        _786 = _785 + ((_856 * RTLight.rtLCol[_793].xyz) * (((_809 * _809) / _800) * _573));
    }
    vec4 _864 = vec4(_785 + (((((_314 * RTLight.rtSunCol.xyz) * _482) * (clamp((dot(-_315, RTLight.rtSunDir.xyz) * 0.60000002384185791015625) + 0.4000000059604644775390625, 0.0, 1.0) + (pow(clamp(dot(_488, RTLight.rtSunDir.xyz), 0.0, 1.0), 5.0) * 1.60000002384185791015625))) * UnityPerMaterial._Trans) * 0.300000011920928955078125), 1.0);
    float _866 = length(_678);
    vec3 _869 = _678 / vec3(isnan(0.001000000047497451305389404296875) ? _866 : (isnan(_866) ? 0.001000000047497451305389404296875 : max(_866, 0.001000000047497451305389404296875)));
    float _871 = isnan(0.0) ? RTView.rtCam.y : (isnan(RTView.rtCam.y) ? 0.0 : max(RTView.rtCam.y, 0.0));
    float _873 = isnan(0.0) ? vary_TEXCOORD1.y : (isnan(vary_TEXCOORD1.y) ? 0.0 : max(vary_TEXCOORD1.y, 0.0));
    float _889 = _866 - _Globals._OCFog.z;
    float _902 = _869.y;
    vec3 _908 = normalize(vec3(_869.x, ((isnan(0.0) ? _902 : (isnan(_902) ? 0.0 : max(_902, 0.0))) * 0.60000002384185791015625) + 0.0350000001490116119384765625, _869.z));
    float _909 = _908.y;
    float _910 = isnan(0.0) ? _909 : (isnan(_909) ? 0.0 : max(_909, 0.0));
    float _921 = clamp((dot(normalize(_908.xz + vec2(9.9999997473787516355514526367188e-05)), normalize(_Globals._OCSun.xz)) * 0.5) + 0.5, 0.0, 1.0);
    float _922 = _921 * _921;
    float _936 = clamp(dot(_908, _Globals._OCSun.xyz), 0.0, 1.0);
    float _937 = _936 * _936;
    float _938 = _937 * _937;
    float _939 = _938 * _938;
    float _940 = _939 * _939;
    float _941 = _940 * _940;
    vec3 _961 = ((mix(mix(mix(vec3(0.540000021457672119140625, 0.4199999868869781494140625, 0.4799999892711639404296875), vec3(1.37999999523162841796875, 0.60000002384185791015625, 0.20000000298023223876953125), vec3(_922 * _921)), mix(vec3(0.2700000107288360595703125, 0.3400000035762786865234375, 0.5299999713897705078125), vec3(0.7200000286102294921875, 0.4099999964237213134765625, 0.2700000107288360595703125), vec3(_922)), vec3(smoothstep(0.0, 0.20000000298023223876953125, _910))), vec3(0.07500000298023223876953125, 0.16500000655651092529296875, 0.36000001430511474609375), vec3(smoothstep(0.0599999986588954925537109375, 0.7799999713897705078125, _910))) + (_Globals._OCSunCol.xyz * ((_939 * 0.070000000298023223876953125) + ((_941 * _941) * 0.20000000298023223876953125)))) * mix(vec3(1.0), vec3(1.15999996662139892578125, 0.7400000095367431640625, 0.660000026226043701171875), vec3(clamp(-_Globals._OCMood.x, 0.0, 1.0)))) * mix(vec3(1.0), vec3(0.939999997615814208984375, 1.019999980926513671875, 1.10000002384185791015625), vec3(clamp(_Globals._OCMood.x, 0.0, 1.0)));
    vec3 _977 = mix(_864.xyz, (mix(_961, (vec3(0.4000000059604644775390625, 0.4699999988079071044921875, 0.62000000476837158203125) * dot(_961, vec3(0.300000011920928955078125, 0.550000011920928955078125, 0.1500000059604644775390625))) * 0.7200000286102294921875, vec3(_Globals._OCMood.y * 0.85000002384185791015625)) * 0.920000016689300537109375) + (vec3(0.100000001490116119384765625, 0.12999999523162841796875, 0.20000000298023223876953125) * _Globals._OCMood.w), vec3(clamp((1.0 - exp(((-(isnan(0.0) ? _889 : (isnan(_889) ? 0.0 : max(_889, 0.0)))) * _Globals._OCFog.x) * ((exp((-(isnan(_873) ? _871 : (isnan(_871) ? _873 : min(_871, _873)))) * _Globals._OCFog.y) * 0.64999997615814208984375) + (exp((-(isnan(_873) ? _871 : (isnan(_871) ? _873 : max(_871, _873)))) * _Globals._OCFog.y) * 0.3499999940395355224609375)))) * _Globals._OCFog.w, 0.0, 1.0)));
    out_var_SV_Target = vec4(_977.x, _977.y, _977.z, _864.w);
}

