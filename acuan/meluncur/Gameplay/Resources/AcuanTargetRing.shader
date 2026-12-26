// Cincin cahaya lembut di atas air sebagai penanda titik mendarat. uv.x: 0 di tengah, 1 di tepi luar.
Shader "Acuan/TargetRing"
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
            #include "Assets/Acuan/World/Shaders/AcuanWorld.hlsl"
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half fog:TEXCOORD1; };
            V vert(A i)
            {
                V o; float3 ws = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(ws); o.uv = i.uv; o.fog = SluFogAmount(ws);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float r = i.uv.x, soft = fwidth(r);
                // Garis tetap di tepi, ditambah satu riak yang merapat ke tengah.
                half edge = smoothstep(0.045 + soft, 0.0, abs(r - 0.93));
                float at = 1 - frac(_Time.y * 0.45);
                half wave = smoothstep(0.1 + soft, 0.0, abs(r - at * 0.9)) * at * (1 - at) * 2.6;
                half glow = r * r * 0.1;
                half a = saturate(edge * 0.75 + wave * 0.7 + glow) * (1 - i.fog);
                return half4(lerp(half3(1.0, 0.82, 0.42), half3(1.0, 0.95, 0.82), edge), a);
            }
            ENDHLSL
        }
    }
}
