// Benda halus berwarna vertex: ikan emas, sasaran, paus, lumba-lumba, perahu. Di-instancing seperti Foliage.
Shader "Acuan/World/Solid"
{
    Properties
    {
        _Gloss ("Kilap", Range(0,2)) = 0.3
        _Emission ("Pancaran", Range(0,3)) = 0
        _Rim ("Cahaya tepi", Range(0,2)) = 0.4
        _RimColor ("Warna tepi", Color) = (1,0.9,0.7,1)
        _Bend ("Lentur (per meter)", Float) = 0
        _Wiggle ("Kibas ekor", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "AcuanWorld.hlsl"
        half _Gloss, _Emission, _Rim; half4 _RimColor; float _Bend, _Wiggle;
        struct A { float4 pos:POSITION; float3 n:NORMAL; half4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float3 Flex(float3 p, float3 org)
        {
            p.y += _Bend * p.z * p.z;
            p.x += _Wiggle * p.z * abs(p.z) * sin(_SluWind.w * 9 + p.z * 4 + org.z);
            return p;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_instancing
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; half fog:TEXCOORD2; };
            V vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i); V o;
                float3 org = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                o.ws = TransformObjectToWorld(Flex(i.pos.xyz, org)); o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n); o.c = half4(i.c.rgb * i.c.rgb, i.c.a); o.fog = SluFogAmount(o.ws); return o;
            }
            half4 frag(V i):SV_Target
            {
                half3 n = normalize(i.n), v = GetWorldSpaceNormalizeViewDir(i.ws);
                half sh = SluShadow(i.ws);
                half lit = SluRamp(n) * lerp(0.4, 1, sh);
                half3 c = SluShadeTwoTone(i.c.rgb, lit) + i.c.rgb * _Emission * i.c.a;
                half f = 1 - saturate(dot(n, v));
                c += _RimColor.rgb * f * f * f * _Rim;
                c += _SluLight.rgb * pow(saturate(dot(n, normalize(v + _MainLightPosition.xyz))), 48) * _Gloss * sh;
                return half4(SluFogApply(c, i.fog, i.ws), 1);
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
            float4 vs(A i):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 org = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                return SluShadowPos(TransformObjectToWorld(Flex(i.pos.xyz, org)), TransformObjectToWorldNormal(i.n));
            }
            half4 fs():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
