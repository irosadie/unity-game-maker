#ifndef EXAMPLE_FX
#define EXAMPLE_FX
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Depth is shifted towards the camera so the foam is not swallowed by the water surface, whose mesh is coarser.
float4 FxDecalClip(float3 ws)
{
    float4 c = TransformWorldToHClip(ws);
    float3 toCam = _WorldSpaceCameraPos - ws;
    float d = max(length(toCam), 0.01);
    float4 n = TransformWorldToHClip(ws + toCam / d * min(d * 0.4, 0.05 + d * 0.012));
    c.z = n.z / n.w * c.w;
    return c;
}

// Like FxDecalClip but with a fixed distance; avoids straight cut lines on foam clumps at the water surface.
float4 FxLiftClip(float3 ws, float lift)
{
    float4 c = TransformWorldToHClip(ws);
    float3 toCam = _WorldSpaceCameraPos - ws;
    float d = max(length(toCam), 0.01);
    float4 n = TransformWorldToHClip(ws + toCam / d * min(d * 0.4, lift));
    c.z = n.z / n.w * c.w;
    return c;
}

// Ambient light for white objects: follows the world's mood but never dark or glaring.
half3 FxLight()
{
    half3 c = GetMainLight().color * 0.70 + SampleSH(half3(0, 1, 0)) * 0.55;
    c = lerp(dot(c, half3(0.3, 0.6, 0.1)), c, 0.35);
    return clamp(c, 0.98, 1.18);
}

half3 FxRainbow(half h)
{
    half3 c = saturate(abs(frac(h + half3(0, 0.6667, 0.3333)) * 6 - 3) - 1);
    return lerp(half3(1, 1, 1), c, 0.52);
}
#endif
