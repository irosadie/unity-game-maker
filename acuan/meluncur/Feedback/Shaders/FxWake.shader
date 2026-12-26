// Jejak buih: dua lengan berbulu membentuk V dan jalur teraduk di tengah.
// a = (jarak samping bertanda, jarak sepanjang jejak, setengah lebar V, umur); b = (kuat lengan, kuat tengah, jarak dari haluan, rona)
Shader "Acuan/Fx/Wake"
{
    Properties
    {
        _FoamTex ("Buih (R renda, G gumpal, B gelembung)", 2D) = "white" {}
        _Tint ("Warna buih", Color) = (1,1,1,1)
        _Edge ("Warna tepi", Color) = (1,1,1,1)
        _Aqua ("Air teraduk", Color) = (0.62,0.90,0.93,1)
        _Rainbow ("Pelangi", Range(0,1)) = 0
        _Life ("Umur", Float) = 6
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+40" "RenderPipeline"="UniversalPipeline" }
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
                half4 _Tint, _Edge, _Aqua; half _Rainbow; float _Life;
            CBUFFER_END
            struct A { float4 pos:POSITION; float4 a:TEXCOORD0; float4 b:TEXCOORD1; };
            struct V { float4 pos:SV_POSITION; float4 a:TEXCOORD0; float4 b:TEXCOORD1; half3 light:TEXCOORD2; half fog:TEXCOORD3; };
            V vert(A i)
            {
                V o; float3 ws = i.pos.xyz; o.pos = FxDecalClip(ws);
                o.a = i.a; o.b = i.b; o.light = FxLight(); o.fog = ComputeFogFactor(o.pos.z); return o;
            }
            half3 Foam(float2 uv) { return SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, uv).rgb; }
            half4 frag(V i):SV_Target
            {
                float x = i.a.x, ax = abs(x), s = i.a.y, hw = i.a.z, age = i.a.w;
                half life = saturate(1 - age / _Life);
                half young = exp(-age * 1.6);

                // Koordinat tekstur dijaga kontinu di x = 0 supaya tidak muncul garis jahitan.
                // Tepi lengan dibuat bergerigi oleh gumpalan besar.
                half lump = Foam(float2(s * 0.115 + x * 0.13, x * 0.10 + 0.2)).g;
                float w = lerp(0.50, 0.12, young);
                float d = ax - hw + (lump - 0.5) * w * 1.9;
                half outer = smoothstep(w * 0.42, -w * 0.10, d);
                half arm = outer * exp(min(0, d + w * 0.12) / (w * 1.15));
                // Lipatan ombak miring khas haluan: garis-garis yang menyebar keluar.
                half crest = Foam(float2((s + ax * 1.5) * 0.31 + x * 0.11, (ax - hw) * 0.13)).g;
                arm *= 0.62 + 0.75 * smoothstep(0.25, 0.8, crest);

                float cw = lerp(0.95, 0.25, young);
                half core = exp(-(x * x) / (cw * cw));
                half fill = smoothstep(hw * 1.02, hw * 0.55, ax);

                float t = _Time.y;
                float drift = 0.05 * sin(s * 0.9 + t * 1.3);
                half3 n1 = Foam(float2((ax - hw * 0.6) * 0.50 + drift, s * 0.31 + x * 0.23));
                half3 n2 = Foam(float2(x * 1.05 - drift + 0.37, s * 0.66 + t * 0.035));
                half lace = n1.r * 0.62 + n2.r * 0.38;
                half boil = lerp(n2.r, n2.g, 0.35);

                half dens = min(arm * i.b.x * (0.25 + 1.05 * life * life), 0.90);
                half mid = min((core * 0.95 + fill * 0.24 * life) * i.b.y * (0.20 + 0.75 * life * life), 0.84);
                half th = 1.02 - saturate(dens) * 1.02;
                half aArm = smoothstep(th - 0.10, th + 0.22, lace) * saturate(dens * 2.6);
                half tm = 1.02 - saturate(mid) * 1.02;
                half aMid = smoothstep(tm - 0.12, tm + 0.26, boil) * saturate(mid * 2.4);
                half foam = saturate(aArm + aMid * (1 - aArm)) * smoothstep(0, 0.22, life);
                // Busa rapat tepat di belakang papan.
                half fresh = saturate(1.1 - i.b.z * 0.42) * saturate(max(arm * i.b.x, core * i.b.y * 0.9) * 1.5);
                foam = saturate(foam + fresh * (0.55 + 0.45 * n2.b));

                // Relief semu: puncak busa putih, lekuk dan tepi tipis kebiruan.
                half relief = Foam(float2((ax - hw * 0.6) * 0.50 + drift + 0.010, s * 0.31 + x * 0.23 - 0.010)).r - n1.r;
                half shade = saturate(0.42 + foam * 0.46 + (lace - 0.5) * 0.36 - relief * 0.45 * saturate(ax / max(hw, 0.2) * 2 - 0.5) + (n2.b - 0.5) * 0.16);
                half3 white = lerp(half3(0.66, 0.86, 0.93), half3(1.06, 1.06, 1.05), shade);
                half3 tint = lerp(_Tint.rgb, _Edge.rgb, saturate(arm * 1.3));
                tint = lerp(tint, FxRainbow(0.5 + 0.40 * x / max(hw, 0.3)) , _Rainbow);
                half3 c = white * tint * i.light;

                // Air bergelembung di bawah busa.
                half under = saturate((arm * 0.55 * i.b.x + (core * 0.70 + fill * 0.16) * i.b.y) * (0.35 + 0.65 * n2.g)) * life * 0.62;
                half3 aqua = lerp(_Aqua.rgb, _Aqua.rgb * tint, 0.7) * i.light;
                half a = foam + under * (1 - foam);
                half3 col = (c * foam + aqua * under * (1 - foam)) / max(a, 1e-3);
                a *= 0.96;
                return half4(MixFog(col, i.fog) * a, a);
            }
            ENDHLSL
        }
    }
}
