// Unlit particles. Premultiplied alpha: _Add 0 = normal, 1 = adds light.
Shader "Example/Fx/Particle"
{
    Properties
    {
        _MainTex ("Atlas", 2D) = "white" {}
        _Add ("Additive", Range(0,1)) = 0
        _Lit ("Follow world light", Range(0,1)) = 1
        _Boost ("Brightness", Range(0,3)) = 1
        _Lift ("Forward to camera, metres (so water does not clip it)", Range(0,2)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+60" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Fx.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; half _Add, _Lit, _Boost, _Lift;
            CBUFFER_END
            struct A { float4 pos:POSITION; half4 c:COLOR; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; half4 c:COLOR; float2 uv:TEXCOORD0; half fog:TEXCOORD1; };
            V vert(A i)
            {
                V o; o.pos = FxLiftClip(TransformObjectToWorld(i.pos.xyz), _Lift); o.uv = i.uv; o.fog = ComputeFogFactor(o.pos.z);
                o.c = i.c; o.c.rgb *= lerp(half3(1,1,1), FxLight(), _Lit) * _Boost;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.c;
                half3 c = lerp(MixFog(t.rgb, i.fog), MixFog(t.rgb, i.fog) - MixFog(half3(0,0,0), i.fog), _Add);
                return half4(c * t.a, t.a * (1 - _Add));
            }
            ENDHLSL
        }
    }
}
