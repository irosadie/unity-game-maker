// Shader bersama untuk karakter dan benda: warna vertex, bayangan lembut, cahaya tepi hangat, kabut.
Shader "Acuan/Toon"
{
    Properties
    {
        [MainColor] _BaseColor ("Warna", Color) = (1,1,1,1)
        _ShadowTint ("Warna bayangan", Color) = (0.52,0.50,0.68,1)
        _RimColor ("Cahaya tepi", Color) = (1,0.93,0.8,1)
        _RimStrength ("Kuat cahaya tepi", Range(0,2)) = 0.45
        _RampSoft ("Kelembutan bayangan", Range(0.02,1)) = 0.42
        _Gloss ("Kilap", Range(0,1)) = 0
        _Emission ("Pancaran", Range(0,4)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _ShadowTint, _RimColor;
            half _RimStrength, _RampSoft, _Gloss, _Emission;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct A { float4 pos:POSITION; float3 n:NORMAL; half4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; half fog:TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };

            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i,o);
                o.ws = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.c = i.c; o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 frag(V i, bool front:SV_IsFrontFace):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 n = normalize(i.n) * (front ? 1 : -1);
                half3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.ws));
                half nl = dot(n, l.direction) * 0.5 + 0.5;
                half lit = smoothstep(0.5 - _RampSoft, 0.5 + _RampSoft, nl) * lerp(0.35, 1, l.shadowAttenuation);
                half3 albedo = i.c.rgb * _BaseColor.rgb;
                half3 amb = SampleSH(n);
                half3 col = albedo * (lerp(_ShadowTint.rgb, 1, lit) * l.color * 0.78 + amb * 0.5);
                half rim = pow(1 - saturate(dot(n, v)), 3) * _RimStrength * (0.35 + 0.65 * saturate(n.y * 0.5 + 0.5));
                col += rim * _RimColor.rgb * (0.3 + albedo);
                half spec = pow(saturate(dot(n, normalize(l.direction + v))), 60) * _Gloss * l.shadowAttenuation;
                col += spec * l.color + albedo * _Emission;
                return half4(MixFog(col, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Shadow" Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 pos:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vs(A i):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.pos.xyz), TransformObjectToWorldNormal(i.n), _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return p;
            }
            half4 fs():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
