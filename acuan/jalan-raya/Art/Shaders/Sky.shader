// Photographed sky with haze that matches the fog, and far mountain ridges drawn into it.
Shader "Antar/Sky"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Sky (lat-long)", 2D) = "grey" {}
        _Exposure("Exposure", Range(0, 4)) = 1
        _Rotation("Rotation", Range(0, 360)) = 0
        _HazeColor("Haze", Color) = (0.7, 0.78, 0.85, 1)
        _MountainColor("Near ridge", Color) = (0.25, 0.36, 0.36, 1)
        _VolcanoYaw("Volcano direction", Range(0, 360)) = 20
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _HazeColor, _MountainColor;
                float _Exposure, _Rotation, _VolcanoYaw;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings Vertex(float4 positionOS : POSITION) { Varyings o; o.positionCS = TransformObjectToHClip(positionOS.xyz); o.dir = positionOS.xyz; return o; }

            // Set by the weather system; all zero on a clear day.
            half4 _SkyHaze;
            half _SkyCloud, _SkyGloom, _SkyFlash, _SkyMist, _SkyHeat;

            float Hash2(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float Noise2(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), f.x), lerp(Hash2(i + float2(0, 1)), Hash2(i + 1), f.x), f.y);
            }

            float Hash(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float Ridge(float x, float period) { float i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(Hash(fmod(i, period)), Hash(fmod(i + 1, period)), f); }
            // Heights repeat after a full turn, so there is no seam.
            float Ridges(float turn, float n) { return Ridge(turn * n, n) * 0.55 + Ridge(turn * n * 3, n * 3) * 0.28 + Ridge(turn * n * 8, n * 8) * 0.12 + Ridge(turn * n * 21, n * 21) * 0.05; }

            half4 Fragment(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float turn = atan2(d.x, d.z) / (2 * PI);
                float elevation = asin(clamp(d.y, -1, 1));
                float2 uv = float2(frac(turn + _Rotation / 360), elevation / PI + 0.5);
                half3 sky = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb * _Exposure;
                half3 air = lerp(_HazeColor.rgb, _SkyHaze.rgb, _SkyHaze.a);
                // A scorching day bleaches the blue out of the sky.
                sky = lerp(sky, sky * half3(1.12, 0.98, 0.72) + half3(0.20, 0.14, 0.05), _SkyHeat);
                half clouds = 0;
                if (_SkyCloud > 0.001)
                {
                    float2 deck = d.xz / (max(d.y, 0) + 0.16) + _Time.y * float2(0.014, 0.007) * (1 + 3 * _SkyGloom);
                    clouds = Noise2(deck * 1.3) * 0.55 + Noise2(deck * 3.1) * 0.30 + Noise2(deck * 7.3) * 0.15;
                    half3 overcast = lerp(half3(0.55, 0.60, 0.66), half3(0.21, 0.25, 0.31), _SkyGloom) * (0.45 + 1.1 * clouds);
                    sky = lerp(sky, overcast, _SkyCloud * 0.97);
                }
                half haze = exp(-max(0, elevation) * 11);
                sky = lerp(sky, air, haze * 0.92);

                float t = frac(turn + 1), e = elevation, w = max(fwidth(elevation), 0.0004);
                float away = abs(frac(t - _VolcanoYaw / 360 + 0.5) - 0.5) * 2 * PI;
                float cone = 0.185 * exp(-away * 5.2) * (1 + 0.04 * Ridge(t * 160, 160)) ; cone = min(cone, 0.158 + 0.004 * Ridge(t * 300, 300));
                half volcano = saturate((max(cone, 0.03 + 0.045 * Ridges(t, 9)) - e) / w + 0.5);
                half gullies = Ridge(t * 130 + e * 9, 130) * 0.7 + Ridge(t * 310 - e * 14, 310) * 0.3;
                half3 far = lerp(air, half3(0.33, 0.44, 0.57) * (1 - 0.6 * _SkyGloom) * (0.93 + 0.12 * gullies), saturate(0.10 + e * 4.6));
                sky = lerp(sky, far, volcano * 0.92);
                half hills = saturate((0.012 + 0.052 * Ridges(t + 0.31, 14) - e) / w + 0.5);
                half3 nearer = lerp(air, _MountainColor.rgb * (1 - 0.6 * _SkyGloom), saturate(0.32 + e * 9));
                sky = lerp(sky, nearer, hills);
                sky = lerp(sky, air, _SkyMist * saturate(1 - e * 1.6));
                sky += _SkyFlash * half3(0.55, 0.62, 0.85) * (0.25 + clouds);
                return half4(lerp(sky, air, step(e, -0.002)), 1);
            }
            ENDHLSL
        }
    }
}
