#ifndef SQUADRA_WARP_PICTURE_INCLUDED
#define SQUADRA_WARP_PICTURE_INCLUDED

// The picture the camera has taken of what is solid (WarpPicture.cs), for the parts of a warp that show it from elsewhere:
// the bent space round the point and the hole a Dart goes through.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

float _HasPicture; // 1 while the camera that took one draws, and 0 for every other; set by WarpPicture.cs

// How far from the camera the picture is at a place on the screen.
float DepthAt(float2 screen)
{
    float raw = SampleSceneDepth(screen);
    #if UNITY_REVERSED_Z
    float level = 1.0 - raw;
    #else
    float level = raw;
    #endif
    return unity_OrthoParams.w > 0.5 ? lerp(_ProjectionParams.y, _ProjectionParams.z, level) : LinearEyeDepth(raw, _ZBufferParams);
}

// What lies there farther away than depth (WarpDepth). A Dart is not part of what a warp shows, and leaves the other color.
float3 PictureBeyond(float2 screen, float depth, float3 other)
{
    return DepthAt(screen) < depth ? other : SampleSceneColor(screen);
}

#endif
