// Tanda di permukaan air: riak melebar, bayangan pemain, cincin ketinggian.
// uv = posisi -1..1 ; p = (jenis, umur 0..1, tebal, benih). Jenis: 0 riak, 1 bayangan, 2 cincin ketinggian.
Shader "Acuan/Fx/Decal"
{
    Properties { _FoamTex ("Buih", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+42" "RenderPipeline"="UniversalPipeline" }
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
            struct A { float4 pos:POSITION; half4 c:COLOR; float2 uv:TEXCOORD0; float4 p:TEXCOORD1; };
            struct V { float4 pos:SV_POSITION; half4 c:COLOR; float2 uv:TEXCOORD0; float4 p:TEXCOORD1; float2 ws:TEXCOORD2; half3 light:TEXCOORD3; half fog:TEXCOORD4; };
            V vert(A i) { V o; o.pos = FxDecalClip(i.pos.xyz); o.c = i.c; o.uv = i.uv; o.p = i.p; o.ws = i.pos.xz; o.light = FxLight(); o.fog = ComputeFogFactor(o.pos.z); return o; }
            half Line(float r, float at, float w) { float d = (r - at) / w; return exp(-d * d); }
            half4 frag(V i):SV_Target
            {
                float r = length(i.uv); half a; half3 c;
                if (i.p.x < 0.5)
                {
                    float2 q = i.ws * 0.16 + i.p.w;
                    half n = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, q).r, g = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, q * 0.4).g;
                    float rr = r + (g - 0.5) * 0.05;
                    half main = Line(rr, 0.90, i.p.z), second = Line(rr, 0.66, i.p.z * 0.8) * 0.55, third = Line(rr, 0.45, i.p.z * 0.7) * 0.3;
                    half sum = main + second + third;
                    half th = saturate(i.p.y * 1.15 - 0.10);
                    a = sum * lerp(1, smoothstep(th - 0.35, th + 0.20, n), 0.85);
                    c = lerp(half3(0.72,0.90,0.96), half3(1.02,1.02,1.02), saturate(sum)) * i.light;
                }
                else if (i.p.x < 1.5) { a = smoothstep(1, i.p.z, r); a *= a * 0.35 + 0.65; c = i.c.rgb; }
                else
                {
                    // Garis putus-putus halus yang berputar pelan supaya terbaca di air terang maupun gelap.
                    float ang = atan2(i.uv.y, i.uv.x) * 0.1591549 * 12 + _Time.y * 0.35;
                    half dash = smoothstep(0.12, 0.22, abs(frac(ang) - 0.5) );
                    a = Line(r, 0.90, i.p.z) * lerp(0.45, 1, dash); c = i.c.rgb;
                }
                a = saturate(a * i.c.a) ;
                return half4(MixFog(c, i.fog) * a, a);
            }
            ENDHLSL
        }
    }
}
