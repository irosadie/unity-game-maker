#ifndef ACUAN_COMMON
#define ACUAN_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
float _AcuanWet;    // 0 kering, 1 basah kuyup
float _AcuanNight;  // 0 siang, 1 malam

half4 AcuanShade(float3 ws, half3 n, half3 albedo, half metallic, half smoothness, half3 emission, half fog)
{
    InputData i = (InputData)0;
    i.positionWS = ws;
    i.normalWS = n;
    i.viewDirectionWS = GetWorldSpaceNormalizeViewDir(ws);
    i.shadowCoord = TransformWorldToShadowCoord(ws);
    i.fogCoord = fog;
    i.bakedGI = SampleSH(n);
    i.shadowMask = half4(1, 1, 1, 1);
    SurfaceData s = (SurfaceData)0;
    s.albedo = albedo; s.metallic = metallic; s.smoothness = smoothness; s.occlusion = 1; s.emission = emission; s.alpha = 1;
    half4 c = UniversalFragmentPBR(i, s);
    c.rgb = MixFog(c.rgb, fog);
    return c;
}
float AcuanHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
float AcuanNoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(AcuanHash(i), AcuanHash(i + float2(1, 0)), f.x), lerp(AcuanHash(i + float2(0, 1)), AcuanHash(i + 1), f.x), f.y);
}
#endif
