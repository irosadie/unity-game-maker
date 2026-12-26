// Wind ribbons at the canopy tips and a rainbow trail in the air. uv.x along the trail, uv.y across.
Shader "Example/Fx/Trail"
{
    Properties { _FoamTex ("Foam", 2D) = "white" {} _Rainbow ("Rainbow", Range(0,1)) = 0 _Soft ("Softness", Range(0.5,6)) = 2 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+65" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Fx.hlsl"
            TEXTURE2D(_FoamTex); SAMPLER(sampler_FoamTex);
            CBUFFER_START(UnityPerMaterial)
                half _Rainbow, _Soft;
            CBUFFER_END
            struct A { float4 pos:POSITION; half4 c:COLOR; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; half4 c:COLOR; float2 uv:TEXCOORD0; half fog:TEXCOORD1; };
            V vert(A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; o.fog = ComputeFogFactor(o.pos.z); o.c = i.c; return o; }
            half4 frag(V i):SV_Target
            {
                half v = i.uv.y * 2 - 1;
                half body = pow(saturate(1 - v * v), _Soft);
                half n = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, float2(i.uv.x * 1.7 - _Time.y * 0.4, i.uv.y * 0.25)).g;
                half a = body * i.c.a * lerp(0.55 + 0.75 * n, 1, _Rainbow);
                half3 c = i.c.rgb * lerp(half3(1.05,1.05,1.05), FxRainbow(0.78 - i.uv.y * 0.80), _Rainbow);
                a = saturate(a);
                return half4(MixFog(c, i.fog) * a, a * lerp(0.55, 0.85, _Rainbow));
            }
            ENDHLSL
        }
    }
}
