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
    float _Soft;
    float _Src;
    float _Dst;
    float _ZT;
    float _Lit;
} UnityPerMaterial;

uniform sampler2D SPIRV_Cross_Combined_BaseMapsampler_BaseMap;
uniform sampler2D SPIRV_Cross_Combined_CameraDepthTexturesampler_PointClamp;

layout(location = 0) in vec4 vary_COLOR;
layout(location = 1) in vec2 vary_TEXCOORD0;
layout(location = 2) in vec3 vary_TEXCOORD1;
layout(location = 3) in vec2 vary_TEXCOORD2;
layout(location = 0) out vec4 out_var_SV_Target;

void main()
{
    vec4 _338;
    do
    {
        vec4 _122 = texture(SPIRV_Cross_Combined_BaseMapsampler_BaseMap, vary_TEXCOORD0);
        float _125 = _122.w * vary_COLOR.w;
        float _133 = 1.0 / ((RTView._ZBufferParams.z * gl_FragCoord.z) + RTView._ZBufferParams.w);
        float _156;
        if (UnityPerMaterial._Soft > 0.0)
        {
            _156 = _125 * clamp(((1.0 / ((RTView._ZBufferParams.z * textureLod(SPIRV_Cross_Combined_CameraDepthTexturesampler_PointClamp, gl_FragCoord.xy * RTView.rtScreen.zw, 0.0).x) + RTView._ZBufferParams.w)) - _133) / UnityPerMaterial._Soft, 0.0, 1.0);
        }
        else
        {
            _156 = _125;
        }
        float _160 = _156 * clamp((_133 - 0.25) * 2.0, 0.0, 1.0);
        vec3 _165 = (_122.xyz * vary_COLOR.xyz) * vary_TEXCOORD2.x;
        if (UnityPerMaterial._Lit > 0.5)
        {
            float _171 = isnan(0.0) ? 0.699999988079071044921875 : (isnan(0.699999988079071044921875) ? 0.0 : max(0.699999988079071044921875, 0.0));
            vec2 _176 = normalize(_Globals._OCSun.xz);
            float _180 = clamp((dot(normalize(vec2(0.200100004673004150390625, 0.100100003182888031005859375)), _176) * 0.5) + 0.5, 0.0, 1.0);
            float _181 = _180 * _180;
            float _195 = clamp(dot(vec3(0.20000000298023223876953125, 0.699999988079071044921875, 0.100000001490116119384765625), _Globals._OCSun.xyz), 0.0, 1.0);
            float _196 = _195 * _195;
            float _197 = _196 * _196;
            float _198 = _197 * _197;
            float _199 = _198 * _198;
            float _200 = _199 * _199;
            vec3 _215 = mix(vec3(1.0), vec3(1.15999996662139892578125, 0.7400000095367431640625, 0.660000026226043701171875), vec3(clamp(-_Globals._OCMood.x, 0.0, 1.0)));
            vec3 _219 = mix(vec3(1.0), vec3(0.939999997615814208984375, 1.019999980926513671875, 1.10000002384185791015625), vec3(clamp(_Globals._OCMood.x, 0.0, 1.0)));
            vec3 _220 = ((mix(mix(mix(vec3(0.540000021457672119140625, 0.4199999868869781494140625, 0.4799999892711639404296875), vec3(1.37999999523162841796875, 0.60000002384185791015625, 0.20000000298023223876953125), vec3(_181 * _180)), mix(vec3(0.2700000107288360595703125, 0.3400000035762786865234375, 0.5299999713897705078125), vec3(0.7200000286102294921875, 0.4099999964237213134765625, 0.2700000107288360595703125), vec3(_181)), vec3(smoothstep(0.0, 0.20000000298023223876953125, _171))), vec3(0.07500000298023223876953125, 0.16500000655651092529296875, 0.36000001430511474609375), vec3(smoothstep(0.0599999986588954925537109375, 0.7799999713897705078125, _171))) + (_Globals._OCSunCol.xyz * ((_198 * 0.070000000298023223876953125) + ((_200 * _200) * 0.20000000298023223876953125)))) * _215) * _219;
            vec3 _227 = vec3(_Globals._OCMood.y * 0.85000002384185791015625);
            vec3 _236 = vary_TEXCOORD1 - RTView.rtCam.xyz;
            float _237 = length(_236);
            vec3 _240 = _236 / vec3(isnan(0.001000000047497451305389404296875) ? _237 : (isnan(_237) ? 0.001000000047497451305389404296875 : max(_237, 0.001000000047497451305389404296875)));
            float _242 = isnan(0.0) ? RTView.rtCam.y : (isnan(RTView.rtCam.y) ? 0.0 : max(RTView.rtCam.y, 0.0));
            float _244 = isnan(0.0) ? vary_TEXCOORD1.y : (isnan(vary_TEXCOORD1.y) ? 0.0 : max(vary_TEXCOORD1.y, 0.0));
            float _260 = _237 - _Globals._OCFog.z;
            float _273 = _240.y;
            vec3 _279 = normalize(vec3(_240.x, ((isnan(0.0) ? _273 : (isnan(_273) ? 0.0 : max(_273, 0.0))) * 0.60000002384185791015625) + 0.0350000001490116119384765625, _240.z));
            float _280 = _279.y;
            float _281 = isnan(0.0) ? _280 : (isnan(_280) ? 0.0 : max(_280, 0.0));
            float _288 = clamp((dot(normalize(_279.xz + vec2(9.9999997473787516355514526367188e-05)), _176) * 0.5) + 0.5, 0.0, 1.0);
            float _289 = _288 * _288;
            float _302 = clamp(dot(_279, _Globals._OCSun.xyz), 0.0, 1.0);
            float _303 = _302 * _302;
            float _304 = _303 * _303;
            float _305 = _304 * _304;
            float _306 = _305 * _305;
            float _307 = _306 * _306;
            vec3 _315 = ((mix(mix(mix(vec3(0.540000021457672119140625, 0.4199999868869781494140625, 0.4799999892711639404296875), vec3(1.37999999523162841796875, 0.60000002384185791015625, 0.20000000298023223876953125), vec3(_289 * _288)), mix(vec3(0.2700000107288360595703125, 0.3400000035762786865234375, 0.5299999713897705078125), vec3(0.7200000286102294921875, 0.4099999964237213134765625, 0.2700000107288360595703125), vec3(_289)), vec3(smoothstep(0.0, 0.20000000298023223876953125, _281))), vec3(0.07500000298023223876953125, 0.16500000655651092529296875, 0.36000001430511474609375), vec3(smoothstep(0.0599999986588954925537109375, 0.7799999713897705078125, _281))) + (_Globals._OCSunCol.xyz * ((_305 * 0.070000000298023223876953125) + ((_307 * _307) * 0.20000000298023223876953125)))) * _215) * _219;
            vec3 _328 = mix(_165 * ((mix(_220, (vec3(0.4000000059604644775390625, 0.4699999988079071044921875, 0.62000000476837158203125) * dot(_220, vec3(0.300000011920928955078125, 0.550000011920928955078125, 0.1500000059604644775390625))) * 0.7200000286102294921875, _227) * 1.10000002384185791015625) + (_Globals._OCSunCol.xyz * 0.319999992847442626953125)), (mix(_315, (vec3(0.4000000059604644775390625, 0.4699999988079071044921875, 0.62000000476837158203125) * dot(_315, vec3(0.300000011920928955078125, 0.550000011920928955078125, 0.1500000059604644775390625))) * 0.7200000286102294921875, _227) * 0.920000016689300537109375) + (vec3(0.100000001490116119384765625, 0.12999999523162841796875, 0.20000000298023223876953125) * _Globals._OCMood.w), vec3(clamp((1.0 - exp(((-(isnan(0.0) ? _260 : (isnan(_260) ? 0.0 : max(_260, 0.0)))) * _Globals._OCFog.x) * ((exp((-(isnan(_244) ? _242 : (isnan(_242) ? _244 : min(_242, _244)))) * _Globals._OCFog.y) * 0.64999997615814208984375) + (exp((-(isnan(_244) ? _242 : (isnan(_242) ? _244 : max(_242, _244)))) * _Globals._OCFog.y) * 0.3499999940395355224609375)))) * _Globals._OCFog.w, 0.0, 1.0))) * _160;
            _338 = vec4(_328, _160);
            break;
        }
        _338 = vec4(_165 * _160, _160);
        break;
    } while(false);
    out_var_SV_Target = _338;
}

