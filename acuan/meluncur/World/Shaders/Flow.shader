// Pita bergerak: tirai air terjun jauh, air terjun terbalik, pusaran angin naik, berkas cahaya, lampu mercusuar.
// uv = (lintang 0..1, panjang meter), uv1 = (kecepatan, skala lintang, skala panjang, kerapatan), uv2 = (panjang 0..1, lembut ujung, menyala, kisi)
Shader "Acuan/World/Flow"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "AcuanWorld.hlsl"
            struct A { float4 pos:POSITION; half4 c:COLOR; float2 uv:TEXCOORD0; float4 a:TEXCOORD1; float4 b:TEXCOORD2; };
            struct V { float4 pos:SV_POSITION; float3 d:TEXCOORD0; half4 c:COLOR; float2 uv:TEXCOORD1; float4 n:TEXCOORD2; float4 b:TEXCOORD3; half dens:TEXCOORD4; };
            V vert(A i)
            {
                V o; float3 ws = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(ws); o.d = ws - _WorldSpaceCameraPos;
                float t = _SluWind.w;
                o.n = float4(i.uv.x * i.a.y, i.uv.y * i.a.z - t * i.a.x, i.uv.x * i.a.y * 2.3 + 0.37, i.uv.y * i.a.z * 1.7 - t * i.a.x * 1.6);
                o.uv = i.uv; o.b = i.b; o.dens = i.a.w;
                half near = smoothstep(1.5, 9, length(o.d));
                o.c = half4(i.c.rgb * i.c.rgb, i.c.a * near * (1 - SluFogAmount(ws)));
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half n = SAMPLE_TEXTURE2D(_SluNoise, sampler_SluNoise, i.n.xy).r * 0.65 + SAMPLE_TEXTURE2D(_SluNoise, sampler_SluNoise, i.n.zw).b * 0.45;
                half across = saturate(i.uv.x * (1 - i.uv.x) * 4);
                half ends = saturate(i.b.x / max(1e-3, i.b.y)) * saturate((1 - i.b.x) / max(1e-3, i.b.y));
                half a = saturate((n - 0.55) * 2.6 + i.dens) * smoothstep(0, 0.75, across) * smoothstep(0, 1, ends) * i.c.a;
                half3 c = i.c.rgb * lerp(SluPale(0.8), 1, i.b.z);
                return half4(c * a, a * (1 - i.b.z));
            }
            ENDHLSL
        }
    }
}
