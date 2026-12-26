// Plants, rocks, wood and landmarks in one material: leaf atlas, wind sway, light through leaves.
// Vertex colour: rgb = colour, a = shade. uv: xy atlas, z = sway (metres), w = leaf flutter.
Shader "Example/World/Foliage"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Atlas", 2D) = "white" {}
        _Translucency ("Translucency", Range(0,2)) = 0.7
        _TintAmount ("Colour variation", Range(0,1)) = 1
        [Toggle(_DETAIL)] _Detail ("Rock and wood detail", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #include "ExampleWorld.hlsl"
        // Deliberately outside UnityPerMaterial: identical objects are drawn with GPU instancing, not the SRP batcher.
        half _Translucency, _TintAmount;
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        struct A { float4 pos:POSITION; float3 n:NORMAL; half4 c:COLOR; float4 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float3 Sway(float3 ws, float3 origin, float4 uv, float3 n)
        {
            float t = _SluWind.w, p = dot(origin.xz, float2(0.071, 0.053));
            float s = sin(t * 1.05 + p) * 0.65 + sin(t * 2.3 + p * 2.7) * 0.3;
            ws.xz += _SluWind.xz * (s + 0.35) * uv.z;
            ws += n * sin(t * 4.6 + dot(ws, float3(1.3, 0.9, 1.1))) * uv.w * 0.07;
            return ws;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #pragma shader_feature_local _DETAIL
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; float2 uv:TEXCOORD2; half3 f:TEXCOORD3; };
            V vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o; float3 org = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                o.n = TransformObjectToWorldNormal(i.n);
                o.ws = Sway(TransformObjectToWorld(i.pos.xyz), org, i.uv, o.n);
                o.pos = TransformWorldToHClip(o.ws);
                half h = frac(sin(dot(org.xz, float2(12.9898, 78.233))) * 43758.5453);
                o.c.rgb = i.c.rgb * i.c.rgb * lerp(1, lerp(_SluTintA.rgb, _SluTintB.rgb, h), _TintAmount);
                o.c.a = i.c.a; o.uv = i.uv.xy;
                float3 v = _WorldSpaceCameraPos - o.ws; float d = length(v);
                half back = saturate(dot(-v / d, _MainLightPosition.xyz) * 0.6 + 0.4);
                o.f = half3(SluFogAmount(o.ws), saturate(i.uv.w * 4) * back * back * _Translucency, saturate(d * 0.4 - 0.9));
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half4 x = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half a = (x.a - 0.45) / max(fwidth(x.a), 1e-3) + 0.5;
                a *= i.f.z; // leaves touching the camera fade out
                clip(a - 0.05);
                half3 n = normalize(i.n);
                half3 al = x.rgb * 1.25 * i.c.rgb;
                #if _DETAIL
                half4 d1 = SAMPLE_TEXTURE2D(_SluNoise, sampler_SluNoise, float2(i.ws.x + i.ws.z * 0.8, i.ws.y * 0.45) * 0.07);
                half4 d2 = SAMPLE_TEXTURE2D(_SluNoise, sampler_SluNoise, float2(i.ws.x - i.ws.z, i.ws.y * 0.5) * 0.17);
                al *= 0.64 + 0.52 * d1.r + 0.22 * d2.b;
                n = normalize(n + half3(d2.r - 0.5, d1.b - 0.5, d2.b - 0.5) * 0.45);
                #endif
                half lit = SluRamp(n) * i.c.a * lerp(0.35, 1, SluShadow(i.ws));
                half3 col = SluShadeTwoTone(al, lit) * (0.55 + 0.45 * i.c.a);
                col += al * _SluLight.rgb * half3(1.0, 1.05, 0.55) * i.f.y * i.c.a;
                return half4(SluFogApply(col, i.f.x, i.ws), saturate(a));
            }
            ENDHLSL
        }
        Pass
        {
            Name "Shadow" Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V vs(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o; float3 n = TransformObjectToWorldNormal(i.n);
                float3 org = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                o.pos = SluShadowPos(Sway(TransformObjectToWorld(i.pos.xyz), org, i.uv, n), n); o.uv = i.uv.xy; return o;
            }
            half4 fs(V i):SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - 0.45); return 0; }
            ENDHLSL
        }
    }
}
