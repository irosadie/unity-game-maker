// Instanced grass: two sides, wind that grows with height, light through the blade, the sun's shadow. One material, instancing on.
Shader "Example/Scenery/GrassWind"
{
    Properties
    {
        _Root ("Colour at the ground", Color) = (0.11, 0.17, 0.06, 1)
        _Tip ("Colour at the tip", Color) = (0.55, 0.62, 0.25, 1)
        _Wind ("Tip moves x, z (m); speed (rad/s)", Vector) = (0.11, 0.05, 2.2, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Root, _Tip; float4 _Wind;
            CBUFFER_END
            struct Attributes { float4 position:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position:SV_POSITION; float3 world:TEXCOORD0; half height:TEXCOORD1; half fog:TEXCOORD2; };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(i);
                float3 world = TransformObjectToWorld(i.position.xyz);
                float phase = dot(world.xz, float2(0.35, 0.22)); // gusts travel over the field
                float gust = sin(_Time.y * _Wind.z - phase) + 0.4 * sin(_Time.y * _Wind.z * 2.7 - phase * 2.3);
                world.xz += _Wind.xy * (gust * i.uv.y * i.uv.y); // the root stays put
                o.world = world; o.position = TransformWorldToHClip(world); o.height = i.uv.y; o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 colour = lerp(_Root.rgb, _Tip.rgb, i.height);
                half through = pow(saturate(dot(normalize(i.world - _WorldSpaceCameraPos), sun.direction)), 4) * i.height;
                half3 light = SampleSH(half3(0, 1, 0)) + sun.color * (sun.shadowAttenuation * (0.35 + 0.45 * saturate(sun.direction.y) + 0.8 * through));
                return half4(MixFog(colour * light, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
