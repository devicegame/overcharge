#ifndef RT_DEPTH_INCLUDED
#define RT_DEPTH_INCLUDED
Texture2D _CameraDepthTexture;
float SampleSceneDepth(float2 uv) { return _CameraDepthTexture.SampleLevel(sampler_PointClamp, uv, 0).r; }
#endif
