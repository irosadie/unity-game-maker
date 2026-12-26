#ifndef ACUAN_FX
#define ACUAN_FX
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Kedalaman digeser ke arah kamera supaya buih tidak tertelan permukaan air yang jaring-jaringnya lebih kasar.
float4 FxDecalClip(float3 ws)
{
    float4 c = TransformWorldToHClip(ws);
    float3 toCam = _WorldSpaceCameraPos - ws;
    float d = max(length(toCam), 0.01);
    float4 n = TransformWorldToHClip(ws + toCam / d * min(d * 0.4, 0.05 + d * 0.012));
    c.z = n.z / n.w * c.w;
    return c;
}

// Seperti FxDecalClip dengan jarak tetap; menghindari garis potong lurus gumpalan buih di permukaan air.
float4 FxLiftClip(float3 ws, float lift)
{
    float4 c = TransformWorldToHClip(ws);
    float3 toCam = _WorldSpaceCameraPos - ws;
    float d = max(length(toCam), 0.01);
    float4 n = TransformWorldToHClip(ws + toCam / d * min(d * 0.4, lift));
    c.z = n.z / n.w * c.w;
    return c;
}

// Cahaya sekitar untuk benda putih: ikut suasana dunia tetapi tidak pernah gelap atau menyilaukan.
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
