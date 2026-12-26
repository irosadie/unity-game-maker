// Cheap screen layer: dark edges and wind lines while diving. Water on the lens is in FxLensWater.
Shader "Example/Fx/Lens"
{
    Properties { _FoamTex ("Foam", 2D) = "white" {} _Mode ("Mode", Float) = 0 _Amount ("Strength", Float) = 0 _Lines ("Lines", Float) = 1 _Age ("Age", Float) = 0 _Aspect ("Ratio", Float) = 0.46 _Center ("Centre", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Overlay" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Fx.hlsl"
            TEXTURE2D(_FoamTex); SAMPLER(sampler_FoamTex);
            CBUFFER_START(UnityPerMaterial)
                float _Mode, _Amount, _Lines, _Age, _Aspect; float4 _Center;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float2 scr:TEXCOORD0; };
            V vert(A i)
            {
                V o; o.scr = i.uv;
                o.pos = float4(i.uv.x, i.uv.y * _ProjectionParams.x, UNITY_NEAR_CLIP_VALUE, 1);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 p = i.scr * float2(_Aspect, 1);
                float r = length(p * float2(1.25, 0.86));
                half vig = smoothstep(0.42, 1.10, r) * 0.42 * _Amount;
                float2 q = (i.scr - _Center.xy) * float2(_Aspect, 1);
                float ang = atan2(q.y, q.x) * 0.1591549, rad = length(q);
                half n = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, float2(ang * 5, rad * 0.10 - _Time.y * 0.9)).g;
                half m = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, float2(ang * 17 + 0.3, rad * 0.06 - _Time.y * 1.3)).g;
                half streak = smoothstep(0.80, 0.98, m * 0.75 + n * 0.32) * smoothstep(0.42, 1.0, rad) * _Amount * _Lines * 0.24;
                half3 dark = half3(0.05, 0.14, 0.22) * vig;
                return half4(dark * (1 - streak) + streak, saturate(vig + streak * (1 - vig)));
            
            }
            ENDHLSL
        }
    }
}
