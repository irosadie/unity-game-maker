// Still water: mirror picture from PlanarReflection.cs, reflection probe when that is off, dark depth, small ripples.
Shader "Example/Pond"
{
    Properties
    {
        [HideInInspector] _PlanarReflection ("Mirror", 2D) = "black" {}
        [HideInInspector] _PlanarAmount ("Mirror on", Float) = 0
        _Deep ("Deep colour", Color) = (0.03,0.07,0.07,1)
        _Ripple ("Ripple strength", Range(0,0.2)) = 0.012
        _RippleSize ("Ripple size, metres", Float) = 0.9
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_PlanarReflection); SAMPLER(sampler_PlanarReflection);
        CBUFFER_START(UnityPerMaterial) half4 _Deep; half _Ripple; float _RippleSize, _PlanarAmount; CBUFFER_END
        struct A { float4 pos:POSITION; }; struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half fog:TEXCOORD1; };
        V vert(A i) { V o; o.world = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.world); o.fog = ComputeFogFactor(o.pos.z); return o; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            half4 frag(V i):SV_Target
            {
                float2 p = i.world.xz / _RippleSize; float t = _Time.y; half2 slope = 0; // three crossing waves, the same speed everywhere so they never turn into streaks
                slope += half2(0.8, 0.6) * cos(dot(p, float2(0.8, 0.6)) * 6.3 + t * 1.7); slope += half2(-0.5, 0.86) * cos(dot(p, float2(-0.5, 0.86)) * 9.1 + t * 2.1) * 0.6; slope += half2(0.2, -0.98) * cos(dot(p, float2(0.2, -0.98)) * 14.3 + t * 2.9) * 0.35;
                half3 n = normalize(half3(-slope.x * _Ripple, 1, -slope.y * _Ripple)), view = GetWorldSpaceNormalizeViewDir(i.world);
                float2 screen = GetNormalizedScreenSpaceUV(i.pos); half3 probe = GlossyEnvironmentReflection(reflect(-view, n), i.world, 0.05, 1);
                half3 mirror = SAMPLE_TEXTURE2D(_PlanarReflection, sampler_PlanarReflection, float2(1 - screen.x, screen.y) + n.xz * float2(-0.6, 0.6)).rgb;
                half fresnel = 0.02 + 0.98 * pow(1 - saturate(dot(n, view)), 5); Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 color = lerp(_Deep.rgb, lerp(probe, mirror, _PlanarAmount), fresnel);
                color += sun.color * sun.shadowAttenuation * pow(saturate(dot(n, normalize(sun.direction + view))), 600) * 2;
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i):SV_Target { return i.pos.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i):SV_Target { return half4(0, 1, 0, 0); }
            ENDHLSL
        }
    }
}
