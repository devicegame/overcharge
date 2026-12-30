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
    float _Mode;
    float _Cutoff;
} UnityPerMaterial;

uniform sampler2D SPIRV_Cross_Combined_BaseMapsampler_BaseMap;
uniform sampler2D SPIRV_Cross_CombinedrtOcclusionsampler_LinearClamp;
uniform sampler2DShadow SPIRV_Cross_CombinedrtShadowMaprtShadowCmp;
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
    vec4 _206 = texture(SPIRV_Cross_Combined_BaseMapsampler_BaseMap, vary_TEXCOORD0);
    vec3 _213 = (_206.xyz * vary_COLOR.xyz) * UnityPerMaterial._Tint.xyz;
    float _216 = floor(vary_TEXCOORD4.x + 0.5);
    vec4 _222 = vec4(1.0) - clamp(abs(vec4(0.0, 1.0, 2.0, 3.0) - vec4(_216 - 4.0 * trunc(_216 / 4.0))), vec4(0.0), vec4(1.0));
    float _230 = (_216 < 3.5) ? dot(_Globals._OCPowerA, _222) : dot(_Globals._OCPowerB, _222);
    vec2 _241 = vec2(_Globals._OCMood.z * 7.0, dot(floor(vary_TEXCOORD1.xz * 0.20000000298023223876953125), vec2(3.099999904632568359375, 7.69999980926513671875)));
    vec2 _242 = floor(_241);
    vec2 _243 = fract(_241);
    vec2 _247 = (_243 * _243) * (vec2(3.0) - (_243 * 2.0));
    vec3 _250 = fract(_242.xyx * 0.103100001811981201171875);
    vec3 _255 = _250 + vec3(dot(_250, _250.yzx + vec3(33.3300018310546875)));
    vec3 _265 = fract((_242 + vec2(1.0, 0.0)).xyx * 0.103100001811981201171875);
    vec3 _270 = _265 + vec3(dot(_265, _265.yzx + vec3(33.3300018310546875)));
    float _277 = _247.x;
    vec3 _282 = fract((_242 + vec2(0.0, 1.0)).xyx * 0.103100001811981201171875);
    vec3 _287 = _282 + vec3(dot(_282, _282.yzx + vec3(33.3300018310546875)));
    vec3 _297 = fract((_242 + vec2(1.0)).xyx * 0.103100001811981201171875);
    vec3 _302 = _297 + vec3(dot(_297, _297.yzx + vec3(33.3300018310546875)));
    float _316 = (_230 > 0.550000011920928955078125) ? 1.0 : ((_230 < 0.039999999105930328369140625) ? 0.0 : (step(0.319999992847442626953125, mix(mix(fract((_255.x + _255.y) * _255.z), fract((_270.x + _270.y) * _270.z), _277), mix(fract((_287.x + _287.y) * _287.z), fract((_302.x + _302.y) * _302.z), _277), _247.y)) * (0.3499999940395355224609375 + _230)));
    vec3 _372;
    vec3 _373;
    if (UnityPerMaterial._Mode < 0.5)
    {
        bool _323 = vary_TEXCOORD4.y > 3.5;
        float _333;
        if (vary_TEXCOORD4.y > 4.5)
        {
            _333 = 0.3499999940395355224609375 + (0.64999997615814208984375 * step(0.0, sin(_Globals._OCMood.z * 2.599999904632568359375)));
        }
        else
        {
            _333 = _323 ? 1.0 : _316;
        }
        vec3 _356;
        if ((vary_TEXCOORD4.y > 2.5) && (vary_TEXCOORD4.y < 3.5))
        {
            _356 = mix(vec3(1.0, 0.119999997317790985107421875, 0.0500000007450580596923828125), vec3(0.1500000059604644775390625, 1.0, 0.449999988079071044921875), vec3(step(0.3499999940395355224609375, _230))) * 5.0;
        }
        else
        {
            _356 = (vary_COLOR.xyz * _333) * ((_323 && (vary_TEXCOORD4.y < 4.5)) ? (5.5 + (1.7999999523162841796875 * sin((_Globals._OCMood.z * 5.0) + (vary_TEXCOORD1.y * 2.0)))) : 7.0);
        }
        _372 = _356;
        _373 = _213 * 0.4000000059604644775390625;
    }
    else
    {
        vec3 _371;
        if (UnityPerMaterial._Mode < 1.5)
        {
            _371 = (_213 * _316) * 0.85000002384185791015625;
        }
        else
        {
            if ((_206.w - UnityPerMaterial._Cutoff) < 0.0)
            {
                discard;
            }
            _371 = vec3(0.0);
        }
        _372 = _371;
        _373 = _213;
    }
    vec3 _374 = normalize(vary_TEXCOORD2);
    vec3 _379 = normalize(RTView.rtCam.xyz - vary_TEXCOORD1);
    vec4 _434;
    do
    {
        vec3 _385 = vary_TEXCOORD1 - RTLight.rtSph[0].xyz;
        vec3 _390 = vary_TEXCOORD1 - RTLight.rtSph[1].xyz;
        vec3 _395 = vary_TEXCOORD1 - RTLight.rtSph[2].xyz;
        vec3 _400 = vary_TEXCOORD1 - RTLight.rtSph[3].xyz;
        int _418 = ((dot(_385, _385) < RTLight.rtSph[0].w) ? 0 : ((dot(_390, _390) < RTLight.rtSph[1].w) ? 1 : ((dot(_395, _395) < RTLight.rtSph[2].w) ? 2 : ((dot(_400, _400) < RTLight.rtSph[3].w) ? 3 : 4))));
        if (_418 > 3)
        {
            _434 = vec4(0.0, 0.0, 0.0, 4.0);
            break;
        }
        _434 = vec4((vec4(vary_TEXCOORD1, 1.0) * spvWorkaroundRowMajor(RTLight.rtW2S[_418])).xyz, float(_418));
        break;
    } while(false);
    float _435 = _374.x;
    float _436 = _374.y;
    vec4 _438 = vec4(_435, _436, _374.z, 1.0);
    vec4 _441 = _374.xyzz * _374.yzzx;
    vec3 _470 = vec3(dot(RTLight.rtSH[0], _438), dot(RTLight.rtSH[1], _438), dot(RTLight.rtSH[2], _438)) + (vec3(dot(RTLight.rtSH[3], _441), dot(RTLight.rtSH[4], _441), dot(RTLight.rtSH[5], _441)) + (RTLight.rtSH[6].xyz * ((_435 * _435) - (_436 * _436))));
    vec2 _476 = gl_FragCoord.xy * RTView.rtScreen.zw;
    float _477 = isnan(0.01200000010430812835693359375) ? 0.4899999797344207763671875 : (isnan(0.4899999797344207763671875) ? 0.01200000010430812835693359375 : max(0.4899999797344207763671875, 0.01200000010430812835693359375));
    vec3 _478 = _373 * 0.959999978542327880859375;
    vec4 _482 = textureLod(SPIRV_Cross_CombinedrtOcclusionsampler_LinearClamp, _476, 0.0);
    float _483 = _482.x;
    float _487 = mix(1.0, _483, RTLight.rtTile.w);
    float _488 = isnan(_483) ? 1.0 : (isnan(1.0) ? _483 : min(1.0, _483));
    float _489 = dot(_374, _379);
    float _591;
    do
    {
        if (_434.w > 3.5)
        {
            _591 = 1.0;
            break;
        }
        vec2 _500 = RTLight.rtShadow.xx * 1.14999997615814208984375;
        float _511 = float(2 - abs(-1));
        float _521 = float(2 - abs(0));
        float _532 = float(2 - abs(1));
        _591 = mix(1.0, (((((((_511 * (((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_434.xy + (vec2(-1.0) * _500), _434.z), 0.0) * _511) + (textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_434.xy + (vec2(0.0, -1.0) * _500), _434.z), 0.0) * _521)) + (textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_434.xy + (vec2(1.0, -1.0) * _500), _434.z), 0.0) * _532))) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_434.xy + (vec2(-1.0, 0.0) * _500), _434.z), 0.0) * _511) * _521)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_434.xy, _434.z), 0.0) * _521) * _521)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_434.xy + (vec2(1.0, 0.0) * _500), _434.z), 0.0) * _532) * _521)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_434.xy + (vec2(-1.0, 1.0) * _500), _434.z), 0.0) * _511) * _532)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_434.xy + (vec2(0.0, 1.0) * _500), _434.z), 0.0) * _521) * _532)) + ((textureLod(SPIRV_Cross_CombinedrtShadowMaprtShadowCmp, vec3(_434.xy + _500, _434.z), 0.0) * _532) * _532)) * 0.0625, RTLight.rtShadow.w);
        break;
    } while(false);
    vec3 _592 = vary_TEXCOORD1 - RTView.rtCam.xyz;
    float _615 = exp2((-9.27999973297119140625) * clamp(_489, 0.0, 1.0));
    float _618 = ((isnan(_615) ? 0.0900000035762786865234375 : (isnan(0.0900000035762786865234375) ? _615 : min(0.0900000035762786865234375, _615))) * 0.300000011920928955078125) + 0.02325000055134296417236328125;
    vec3 _673;
    do
    {
        float _635 = clamp(dot(_374, RTLight.rtSunDir.xyz), 0.0, 1.0);
        if (_635 <= 0.0)
        {
            _673 = vec3(0.0);
            break;
        }
        vec3 _640 = normalize(RTLight.rtSunDir.xyz + _379);
        float _642 = clamp(dot(_374, _640), 0.0, 1.0);
        float _646 = abs(_489) + 9.9999997473787516355514526367188e-05;
        float _647 = _477 * _477;
        float _651 = (((_642 * _647) - _642) * _642) + 1.0;
        float _654 = 1.0 - _477;
        float _661 = (_635 * ((_646 * _654) + _477)) + (_646 * ((_635 * _654) + _477));
        float _668 = (_647 / (_651 * _651)) * (0.5 / (isnan(9.9999997473787516355514526367188e-05) ? _661 : (isnan(_661) ? 9.9999997473787516355514526367188e-05 : max(_661, 9.9999997473787516355514526367188e-05))));
        _673 = (_478 + ((vec3(0.039999999105930328369140625) + (vec3(0.959999978542327880859375) * pow(1.0 - clamp(dot(RTLight.rtSunDir.xyz, _640), 0.0, 1.0), 5.0))) * (isnan(60.0) ? _668 : (isnan(_668) ? 60.0 : min(_668, 60.0))))) * _635;
        break;
    } while(false);
    uvec2 _686 = min(uvec2(clamp(_476, vec2(0.0), vec2(1.0)) * RTLight.rtTile.xy), uvec2(15u, 8u));
    uint _690 = (_686.y * 16u) + _686.x;
    uint _691 = _690 >> 2u;
    uint _692 = _690 & 3u;
    vec3 _696;
    _696 = (((mix(mix(max(_470, vec3(0.0)), vec3(0.0), isnan(_470)), _470, isnan(vec3(0.0))) * _478) * _488) + ((textureLod(SPIRV_Cross_CombinedrtReflectionsampler_rtReflection, reflect(-_379, _374), 0.84700000286102294921875 * RTLight.rtTile.z).xyz * ((vec3(0.039999999105930328369140625) * (((-1.03999996185302734375) * _618) + 0.63959991931915283203125)) + vec3((1.03999996185302734375 * _618) + (-0.0245999991893768310546875)))) * _488)) + ((_673 * RTLight.rtSunCol.xyz) * (mix(_591, 1.0, clamp((dot(_592, _592) * RTLight.rtShadow.y) + RTLight.rtShadow.z, 0.0, 1.0)) * _487));
    vec3 _697;
    uint _700;
    SPIRV_CROSS_LOOP
    for (uint _699 = RTLight.rtMask[_691][_692]; _699 != 0u; _696 = _697, _699 = _700)
    {
        uint _704 = uint(findLSB(_699));
        _700 = _699 & (_699 - 1u);
        vec3 _709 = RTLight.rtLPos[_704].xyz - vary_TEXCOORD1;
        float _710 = dot(_709, _709);
        float _711 = isnan(9.9999997473787516355514526367188e-05) ? _710 : (isnan(_710) ? 9.9999997473787516355514526367188e-05 : max(_710, 9.9999997473787516355514526367188e-05));
        vec3 _714 = _709 / vec3(sqrt(_711));
        float _717 = _711 * RTLight.rtLPos[_704].w;
        float _720 = clamp(1.0 - (_717 * _717), 0.0, 1.0);
        vec3 _767;
        do
        {
            float _729 = clamp(dot(_374, _714), 0.0, 1.0);
            if (_729 <= 0.0)
            {
                _767 = vec3(0.0);
                break;
            }
            vec3 _734 = normalize(_714 + _379);
            float _736 = clamp(dot(_374, _734), 0.0, 1.0);
            float _740 = abs(_489) + 9.9999997473787516355514526367188e-05;
            float _741 = _477 * _477;
            float _745 = (((_736 * _741) - _736) * _736) + 1.0;
            float _748 = 1.0 - _477;
            float _755 = (_729 * ((_740 * _748) + _477)) + (_740 * ((_729 * _748) + _477));
            float _762 = (_741 / (_745 * _745)) * (0.5 / (isnan(9.9999997473787516355514526367188e-05) ? _755 : (isnan(_755) ? 9.9999997473787516355514526367188e-05 : max(_755, 9.9999997473787516355514526367188e-05))));
            _767 = (_478 + ((vec3(0.039999999105930328369140625) + (vec3(0.959999978542327880859375) * pow(1.0 - clamp(dot(_714, _734), 0.0, 1.0), 5.0))) * (isnan(60.0) ? _762 : (isnan(_762) ? 60.0 : min(_762, 60.0))))) * _729;
            break;
        } while(false);
        _697 = _696 + ((_767 * RTLight.rtLCol[_704].xyz) * (((_720 * _720) / _711) * _487));
    }
    vec4 _775 = vec4(_696 + _372, 1.0);
    float _777 = length(_592);
    vec3 _780 = _592 / vec3(isnan(0.001000000047497451305389404296875) ? _777 : (isnan(_777) ? 0.001000000047497451305389404296875 : max(_777, 0.001000000047497451305389404296875)));
    float _782 = isnan(0.0) ? RTView.rtCam.y : (isnan(RTView.rtCam.y) ? 0.0 : max(RTView.rtCam.y, 0.0));
    float _784 = isnan(0.0) ? vary_TEXCOORD1.y : (isnan(vary_TEXCOORD1.y) ? 0.0 : max(vary_TEXCOORD1.y, 0.0));
    float _800 = _777 - _Globals._OCFog.z;
    float _813 = _780.y;
    vec3 _819 = normalize(vec3(_780.x, ((isnan(0.0) ? _813 : (isnan(_813) ? 0.0 : max(_813, 0.0))) * 0.60000002384185791015625) + 0.0350000001490116119384765625, _780.z));
    float _820 = _819.y;
    float _821 = isnan(0.0) ? _820 : (isnan(_820) ? 0.0 : max(_820, 0.0));
    float _832 = clamp((dot(normalize(_819.xz + vec2(9.9999997473787516355514526367188e-05)), normalize(_Globals._OCSun.xz)) * 0.5) + 0.5, 0.0, 1.0);
    float _833 = _832 * _832;
    float _847 = clamp(dot(_819, _Globals._OCSun.xyz), 0.0, 1.0);
    float _848 = _847 * _847;
    float _849 = _848 * _848;
    float _850 = _849 * _849;
    float _851 = _850 * _850;
    float _852 = _851 * _851;
    vec3 _872 = ((mix(mix(mix(vec3(0.540000021457672119140625, 0.4199999868869781494140625, 0.4799999892711639404296875), vec3(1.37999999523162841796875, 0.60000002384185791015625, 0.20000000298023223876953125), vec3(_833 * _832)), mix(vec3(0.2700000107288360595703125, 0.3400000035762786865234375, 0.5299999713897705078125), vec3(0.7200000286102294921875, 0.4099999964237213134765625, 0.2700000107288360595703125), vec3(_833)), vec3(smoothstep(0.0, 0.20000000298023223876953125, _821))), vec3(0.07500000298023223876953125, 0.16500000655651092529296875, 0.36000001430511474609375), vec3(smoothstep(0.0599999986588954925537109375, 0.7799999713897705078125, _821))) + (_Globals._OCSunCol.xyz * ((_850 * 0.070000000298023223876953125) + ((_852 * _852) * 0.20000000298023223876953125)))) * mix(vec3(1.0), vec3(1.15999996662139892578125, 0.7400000095367431640625, 0.660000026226043701171875), vec3(clamp(-_Globals._OCMood.x, 0.0, 1.0)))) * mix(vec3(1.0), vec3(0.939999997615814208984375, 1.019999980926513671875, 1.10000002384185791015625), vec3(clamp(_Globals._OCMood.x, 0.0, 1.0)));
    vec3 _888 = mix(_775.xyz, (mix(_872, (vec3(0.4000000059604644775390625, 0.4699999988079071044921875, 0.62000000476837158203125) * dot(_872, vec3(0.300000011920928955078125, 0.550000011920928955078125, 0.1500000059604644775390625))) * 0.7200000286102294921875, vec3(_Globals._OCMood.y * 0.85000002384185791015625)) * 0.920000016689300537109375) + (vec3(0.100000001490116119384765625, 0.12999999523162841796875, 0.20000000298023223876953125) * _Globals._OCMood.w), vec3(clamp((1.0 - exp(((-(isnan(0.0) ? _800 : (isnan(_800) ? 0.0 : max(_800, 0.0)))) * _Globals._OCFog.x) * ((exp((-(isnan(_784) ? _782 : (isnan(_782) ? _784 : min(_782, _784)))) * _Globals._OCFog.y) * 0.64999997615814208984375) + (exp((-(isnan(_784) ? _782 : (isnan(_782) ? _784 : max(_782, _784)))) * _Globals._OCFog.y) * 0.3499999940395355224609375)))) * _Globals._OCFog.w, 0.0, 1.0)));
    out_var_SV_Target = vec4(_888.x, _888.y, _888.z, _775.w);
}

