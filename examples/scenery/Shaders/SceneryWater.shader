// Opaque water for phones: no depth texture and no screen copy. Depth comes from the mesh (vertex colour r, 0 = shore, 1 = 3 m and more).
// Three ripples move at the speed of real waves, the sky shows at grazing angles, a sun glint, foam in the shallows, the sun's shadow.
Shader "Example/Scenery/Water"
{
    Properties
    {
        _Shallow ("Shallow", Color) = (0.06, 0.30, 0.30, 1)
        _Deep ("Deep", Color) = (0.015, 0.07, 0.12, 1)
        _Horizon ("Sky at the horizon", Color) = (0.93, 0.55, 0.36, 1)
        _Zenith ("Sky above", Color) = (0.20, 0.27, 0.45, 1)
        _Foam ("Foam", Color) = (0.85, 0.86, 0.84, 1)
        _Ripple ("Ripple height (m)", Range(0, 0.2)) = 0.035
        [Toggle] _Plain ("Plain colour, for the before picture", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _Horizon, _Zenith, _Foam; float _Ripple, _Plain;
            CBUFFER_END
            struct Attributes { float4 position:POSITION; half4 color:COLOR; };
            struct Varyings { float4 position:SV_POSITION; float3 world:TEXCOORD0; half depth:TEXCOORD1; half fog:TEXCOORD2; };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                o.world = TransformObjectToWorld(i.position.xyz); o.position = TransformWorldToHClip(o.world); o.depth = i.color.r; o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            // slope of one ripple: h = a sin(k d.x - w t), w = sqrt(g k)
            float2 Wave(float2 at, float2 direction, float wavelength, float height)
            {
                float k = TWO_PI / wavelength; float2 d = normalize(direction);
                return d * (height * k * cos(k * dot(d, at) - sqrt(9.81 * k) * _Time.y));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_Plain > 0.5) return half4(MixFog(half3(0.02, 0.16, 0.36), i.fog), 1);
                float3 view = _WorldSpaceCameraPos - i.world; float distance = length(view); view /= distance;
                float2 at = i.world.xz;
                at += 1.3 * sin(at.yx * float2(0.31, 0.23) + _Time.y * 0.25) + 0.6 * sin(at.yx * float2(0.83, 0.71) - _Time.y * 0.4); // bent crests: straight ones read as stripes
                float2 slope = Wave(at, float2(1, 0.3), 4.7, _Ripple) + Wave(at, float2(-0.4, 1), 2.6, _Ripple * 0.5) + Wave(at, float2(0.7, -0.8), 1.3, _Ripple * 0.3) + Wave(at, float2(-0.9, -0.35), 0.83, _Ripple * 0.18);
                slope /= 1 + distance * 0.05; // far ripples are smaller than a pixel and would sparkle
                half3 n = normalize(float3(-slope.x, 1, -slope.y));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half shadow = sun.shadowAttenuation;
                half3 mirrored = reflect(-view, n);
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, saturate(mirrored.y * 3));
                half fresnel = 0.02 + 0.98 * pow(1 - saturate(dot(n, view)), 5); // water: 2 % straight down, a mirror at grazing angles
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, i.depth) * (SampleSH(half3(0, 1, 0)) + sun.color * (0.35 * shadow));
                half3 colour = lerp(body, sky * lerp(0.6, 1, shadow), fresnel);
                colour += sun.color * (pow(saturate(dot(n, normalize(sun.direction + view))), 250) * 2.5 * shadow);
                half foam = smoothstep(0.24, 0.03, i.depth) * (0.55 + 0.45 * sin(i.depth * 90 - _Time.y * 2.2 + at.x * 1.7 + sin(at.y * 2.3)));
                colour = lerp(colour, _Foam.rgb * (SampleSH(half3(0, 1, 0)) + sun.color * (0.5 * shadow)), saturate(foam));
                return half4(MixFog(colour, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
