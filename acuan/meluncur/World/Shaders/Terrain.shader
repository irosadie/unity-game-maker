// Daratan: warna vertex dilukis saat pembangunan, ditambah sapuan kuas dari derau; tebing memakai proyeksi samping.
Shader "Acuan/World/Terrain"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #include "AcuanWorld.hlsl"
            half4 _SluRock, _SluMoss;
            struct A { float4 pos:POSITION; float3 n:NORMAL; half4 c:COLOR; };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; half fog:TEXCOORD2; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.ws);
                o.n = i.n; o.c = i.c; o.fog = SluFogAmount(o.ws); return o;
            }
            half4 S(float2 uv) { return SAMPLE_TEXTURE2D(_SluNoise, sampler_SluNoise, uv); }
            half4 frag(V i):SV_Target
            {
                half3 n = normalize(i.n);
                half4 a = S(i.ws.xz * 0.06), b = S(i.ws.xz * 0.23);
                half2 w = abs(n.xz) + 0.05; w = w * w; w /= w.x + w.y; // proyeksi samping, dicampur menurut arah tebing
                half4 r1 = S(i.ws.zy * float2(0.05, 0.03)) * w.x + S(i.ws.xy * float2(0.05, 0.03)) * w.y;
                half4 r2 = S(i.ws.zy * float2(0.19, 0.06) + 0.3) * w.x + S(i.ws.xy * float2(0.19, 0.06) + 0.3) * w.y;
                half steep = smoothstep(0.78, 0.56, n.y + (a.r - 0.5) * 0.22);
                half3 ground = i.c.rgb * i.c.rgb * (0.72 + 0.34 * a.r + 0.24 * b.b);
                half3 rock = _SluRock.rgb * (0.3 + 0.7 * r1.r + 0.5 * r2.b);
                rock = lerp(rock, _SluMoss.rgb, smoothstep(0.52, 0.8, r1.b * 0.55 + n.y * 0.62 + (r2.r - 0.5) * 0.6) * 0.9);
                half3 al = lerp(ground, rock, steep);
                half3 nn = normalize(n + half3(r2.r - 0.5, (a.b - 0.5) * 0.3, r1.b - 0.5) * (0.25 + 0.75 * steep));
                half lit = SluRamp(nn) * lerp(0.3, 1, SluShadow(i.ws)) * i.c.a;
                return half4(SluFogApply(SluShadeTwoTone(al, lit), i.fog, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
