// Buih yang bergerak di sekeliling batu dan kayu. uv.x: 0 di tepi benda, 1 di ujung luar.
Shader "Acuan/Foam"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 local:TEXCOORD1; half fog:TEXCOORD2; };
            V vert(A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(ws);
                o.local = ws - TransformObjectToWorld(float3(0, 0, 0));
                o.uv = i.uv; o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            float hash(float2 p) { p = frac(p * float2(0.3183099, 0.3678794) + 0.1); p *= 17; return frac(p.x * p.y * (p.x + p.y)); }
            float noise(float2 x)
            {
                float2 i = floor(x), f = frac(x);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y;
                float n = noise(i.local.xz * 3.2 + float2(t * 0.9, -t * 1.6)) * 0.6 + noise(i.local.xz * 7.5 - float2(t * 1.3, t * 2.1)) * 0.4;
                // Gumpalan putus-putus yang menipis ke luar, tanpa garis tepi.
                float a = smoothstep(0.25 + i.uv.x * 0.5, 0.8 + i.uv.x * 0.3, n) * (1 - i.uv.x) * (1 - i.uv.x);
                return half4(MixFog(half3(0.9, 0.95, 0.96), i.fog), saturate(a * 1.7));
            }
            ENDHLSL
        }
    }
}
