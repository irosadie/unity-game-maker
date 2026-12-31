// A beam of light as one flat ribbon: it turns around its own axis to face the camera, adds light, fades at both ends and near the camera.
// Mesh (LightShafts.cs): position = a point on the axis, normal = the axis, uv = (side 0..1, along 0..1), uv1 = (width there, phase).
Shader "Example/Scenery/LightShaft"
{
    Properties
    {
        [HDR] _Color ("Light", Color) = (1, 0.66, 0.34, 1)
        _Strength ("Strength", Range(0, 1)) = 0.2
        _Forward ("Brighter towards the sun, g (0 = same from everywhere)", Range(0, 0.9)) = 0.35
        _FadeStart ("Fade in, part of the length", Range(0.01, 1)) = 0.25
        _FadeEnd ("Fade out, part of the length", Range(0.01, 1)) = 0.6
        _Near ("Invisible closer than, then full at three times this (m)", Float) = 3
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half _Strength, _Forward, _FadeStart, _FadeEnd; float _Near;
            CBUFFER_END
            struct Attributes { float4 position:POSITION; float3 axis:NORMAL; float2 uv:TEXCOORD0; float2 extra:TEXCOORD1; };
            struct Varyings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; half seen:TEXCOORD1; half phase:TEXCOORD2; half fog:TEXCOORD3; };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                float3 world = TransformObjectToWorld(i.position.xyz), axis = normalize(TransformObjectToWorldDir(i.axis));
                float3 view = world - _WorldSpaceCameraPos; float distance = length(view); view /= max(distance, 1e-3);
                float3 side = cross(axis, view); float open = length(side); side /= max(open, 1e-4);
                world += side * ((i.uv.x - 0.5) * i.extra.x);
                // forward scattering, 1 when looking straight at the sun; never below a quarter
                float g = _Forward, c = dot(view, GetMainLight().direction);
                half forward = lerp(0.25, 1.0, pow(abs((1 - g) * (1 - g) / (1 + g * g - 2 * g * c)), 1.5));
                if (g <= 0) forward = 1;
                o.seen = forward * smoothstep(0.05, 0.35, open) * smoothstep(_Near, _Near * 3, distance); // a ribbon seen end-on has no width left
                o.position = TransformWorldToHClip(world); o.uv = i.uv; o.phase = i.extra.y; o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half across = saturate(1 - (2 * i.uv.x - 1) * (2 * i.uv.x - 1)); across *= across;
                half ends = smoothstep(0, _FadeStart, i.uv.y) * (1 - smoothstep(1 - _FadeEnd, 1, i.uv.y));
                half dust = 0.75 + 0.25 * sin(i.uv.x * 11 + i.phase * 7 + _Time.y * 0.6) * sin(i.uv.x * 5 - i.phase * 3 - _Time.y * 0.35); // streaks that drift across
                half3 light = _Color.rgb * (_Strength * _Color.a * across * ends * dust * i.seen);
                return half4(MixFogColor(light, half3(0, 0, 0), i.fog), 0); // fog takes added light away, it never adds any
            }
            ENDHLSL
        }
    }
}
