// Kartu lembut yang selalu menghadap kamera dan bergerak di vertex shader: embun, cipratan, daun terbang.
// pos = pusat, n = kecepatan (m/dtk), uv = (sudut x, sudut y, lebar, tinggi), uv1 = (periode, fase, tumbuh, putaran rad/dtk mengitari titik uv2.xz)
Shader "Acuan/World/Puff"
{
    Properties { [NoScaleOffset] _MainTex ("Atlas", 2D) = "white" {} [Toggle(_LEAF)] _Leaf ("Daun", Float) = 0 _Additive ("Menyala", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _LEAF
            #include "AcuanWorld.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            half _Additive;
            struct A { float4 pos:POSITION; float3 vel:NORMAL; half4 c:COLOR; float4 uv:TEXCOORD0; float4 a:TEXCOORD1; float4 b:TEXCOORD2; };
            struct V { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; half4 c:COLOR; float3 d:TEXCOORD1; };
            V vert(A i)
            {
                V o; float t = _SluWind.w;
                float life = frac(t / i.a.x + i.a.y);
                float3 p = i.pos.xyz;
                float ang = i.a.w * life * i.a.x;
                float2 rel = p.xz - i.b.xz; float s = sin(ang), co = cos(ang);
                p.xz = i.b.xz + float2(rel.x * co - rel.y * s, rel.x * s + rel.y * co);
                p += i.vel * life * i.a.x; p.y -= i.b.w * life * life;
                float3 ws = TransformObjectToWorld(p);
                float grow = lerp(1, i.a.z, life);
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                #if _LEAF
                float r = t * 2.1 + i.a.y * 40; float cr = cos(r), sr = sin(r);
                float2 q = float2(i.uv.x * cr - i.uv.y * sr * 0.6, i.uv.x * sr + i.uv.y * cr * (0.35 + 0.65 * abs(sin(r * 0.7))));
                o.uv = float4(i.uv.xy * 0.5 + 0.5, 0, 0);
                #else
                float2 q = i.uv.xy;
                o.uv = float4(i.uv.xy, i.uv.xy * 0.16 + i.a.y * 7.3 + float2(t * 0.012, 0));
                #endif
                ws += (right * q.x * i.uv.z + up * q.y * i.uv.w) * grow;
                o.pos = TransformWorldToHClip(ws);
                o.d = ws - _WorldSpaceCameraPos; float d = length(o.d);
                half fade = saturate(life * 5) * saturate((1 - life) * 2.2);
                #if !_LEAF
                fade *= smoothstep(i.uv.z * 0.35 + 1, i.uv.z * 1.3 + 5, d) * lerp(1, saturate(1.35 + 2.6 * o.d.y / d), step(12, i.uv.z)); // embun lebar lenyap bila dilihat dari atas
                #endif
                o.c = half4(i.c.rgb * i.c.rgb, i.c.a * fade * (1 - 0.85 * SluFogAmount(ws)));
                return o;
            }
            half4 frag(V i):SV_Target
            {
                #if _LEAF
                half4 x = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, lerp(float2(0.637, 0.012), float2(0.738, 0.113), i.uv.xy));
                half a = x.a * i.c.a; return half4(x.rgb * i.c.rgb * _SluLight.rgb * a, a);
                #else
                half r = saturate(1 - dot(i.uv.xy, i.uv.xy));
                half n = SAMPLE_TEXTURE2D(_SluNoise, sampler_SluNoise, i.uv.zw).b;
                half a = saturate(r * r * (0.35 + 1.3 * n) * i.c.a);
                half3 c = _Additive > 0.5 ? i.c.rgb : lerp(i.c.rgb * SluPale(0.62 + 0.38 * i.uv.y), SluHorizon(i.d), 0.3);
                return half4(c * a, a * (1 - _Additive));
                #endif
            }
            ENDHLSL
        }
    }
}
