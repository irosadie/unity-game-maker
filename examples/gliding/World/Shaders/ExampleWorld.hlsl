// Functions shared by all world shaders: sky, fog, two-tone light. Global values are filled by WorldLook.Apply.
#ifndef EXAMPLE_WORLD_INCLUDED
#define EXAMPLE_WORLD_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

half4 _SluSkyTop, _SluSkyMid, _SluHorizon, _SluGlow;   // glow.a = strength of the sunlight in the fog
float4 _SluSun;      // xyz direction of the sun in the sky, w = disc size
float4 _SluFog;      // x = density, y = mist layer height, z = mist base, w = mist density
half4 _SluLight;     // main light for the world
half4 _SluShade;     // colour of the shaded side
half4 _SluTintA, _SluTintB; // plant colour variation
float4 _SluWind;     // xz direction, w = time
float _SluFogMax;
TEXTURE2D(_SluNoise); SAMPLER(sampler_SluNoise); // R soft clouds, G lacy foam, B clumps, A fine grain

// Horizon colour in the horizontal direction; fog, sea and sky use this function so they blend without a line.
half3 SluHorizon(float3 dir)
{
    float2 a = normalize(dir.xz + 1e-4), b = normalize(_SluSun.xz + 1e-4);
    half s = saturate(dot(a, b) * 0.5 + 0.5);
    return lerp(_SluHorizon.rgb, _SluGlow.rgb, s * s * s * s * s * s * _SluGlow.a * 0.7);
}
half3 SluSky(float3 dir)
{
    half h = saturate(dir.y);
    half3 c = lerp(SluHorizon(dir), _SluSkyMid.rgb, smoothstep(0.0, 0.32, h));
    c = lerp(c, _SluSkyTop.rgb, smoothstep(0.18, 0.85, h));
    half s = saturate(dot(dir, _SluSun.xyz));
    return c + _SluGlow.rgb * (pow(s, 6) * 0.22 + pow(s, 40) * 0.3) * _SluGlow.a;
}
half SluFogAmount(float3 ws)
{
    float d = distance(ws, _WorldSpaceCameraPos);
    float x = d * _SluFog.x;
    half f = 1 - exp(-x * sqrt(x) );
    half m = _SluFog.w * exp(-max(0, ws.y - _SluFog.z) / _SluFog.y) * (1 - exp(-d * d * 0.00004));
    return min(f + (1 - f) * m, lerp(_SluFogMax, 1, smoothstep(650, 1150, d)));
}
half3 SluFogApply(half3 c, half f, float3 ws) { return lerp(c, SluHorizon(ws - _WorldSpaceCameraPos), f); }

// Four samples around the point: soft shadow edges that do not depend on URP's soft shadow setting.
half SluShadow(float3 ws)
{
#if defined(_MAIN_LIGHT_SHADOWS)
    float4 c = TransformWorldToShadowCoord(ws);
    float2 o = _MainLightShadowmapSize.xy * 1.1;
    half s = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, c.xyz + float3(o.x, o.y * 0.4, 0));
    s += SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, c.xyz + float3(-o.x * 0.4, o.y, 0));
    s += SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, c.xyz + float3(-o.x, -o.y * 0.4, 0));
    s += SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, c.xyz + float3(o.x * 0.4, -o.y, 0));
    s = c.z <= 0 || c.z >= 1 ? 1 : s * 0.25;
    return lerp(s, 1, GetMainLightShadowFade(ws));
#else
    return 1;
#endif
}
// Light for foam, clouds and mist: almost white so it does not turn yellow.
half3 SluPale(half lit) { half3 l = lerp(_SluShade.rgb * 1.5, _SluLight.rgb, lit); return lerp(max(l.r, max(l.g, l.b)).xxx, l, 0.45); }
half3 SluShadeTwoTone(half3 albedo, half lit) { return albedo * lerp(_SluShade.rgb, _SluLight.rgb, lit); }
half SluRamp(half3 n) { return smoothstep(0.08, 0.98, dot(n, _MainLightPosition.xyz) * 0.5 + 0.5); }

float3 _LightDirection;
float4 SluShadowPos(float3 ws, float3 n)
{
    float4 p = TransformWorldToHClip(ws - _LightDirection * 0.12 - n * 0.04);
    #if UNITY_REVERSED_Z
    p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
    #else
    p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
    #endif
    return p;
}
#endif
