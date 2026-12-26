// Sheets of thrown water: splash crown, landing wings, takeoff curtain.
// Ballistic motion computed in the vertex: pos = start (POSITION) + velocity (NORMAL) * t - g t^2 / 2.
Shader "Example/Fx/Sheet"
{
    Properties { _FoamTex ("Foam", 2D) = "white" {} _Age ("Age", Float) = 0 _Life ("Duration", Float) = 1 _Power ("Force", Float) = 5 _Size ("Size", Float) = 1 _Drift ("Slide", Vector) = (0,0,0,0) _Tint ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+50" "RenderPipeline"="UniversalPipeline" }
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
                float _Age, _Life, _Power, _Size; float4 _Drift; half4 _Tint;
            CBUFFER_END
            struct A { float4 pos:POSITION; float3 vel:NORMAL; float3 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; half3 light:TEXCOORD1; half fog:TEXCOORD2; half h:TEXCOORD3; };
            V vert(A i)
            {
                V o; float t = _Age;
                float drag = (1 - exp(-t * 1.5)) / 1.5;
                float3 p = i.pos.xyz * _Size + i.vel * _Power * drag; 
                p.y -= 6.2 * t * t * step(0.001, i.uv.y);
                p.y = max(p.y, -0.10);
                float3 ws = TransformObjectToWorld(p) + _Drift.xyz * drag;
                o.pos = FxLiftClip(ws, 0.12); o.uv = i.uv; o.light = FxLight(); o.fog = ComputeFogFactor(o.pos.z); o.h = p.y; return o;
            }
            half4 frag(V i):SV_Target
            {
                half u = saturate(_Age / _Life), v = i.uv.y;
                half3 a1 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, float2(i.uv.x * 0.9, v * 0.42 - _Age * 0.22)).rgb;
                half3 a2 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, float2(i.uv.x * 2.1 + 0.3, v * 0.75 - _Age * 0.35)).rgb;
                // Fingers of water: the edge height varies with the angle, then the sheet breaks into lace and droplets.
                half finger = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, float2(i.uv.x * 0.55, 0.37)).g;
                half top = 0.46 + 0.54 * finger;
                half edge = smoothstep(top, top - 0.22, v);
                half web = a1.r * 0.6 + a2.r * 0.4;
                half tear = saturate(u * 1.35 - 0.16 + v * 0.28);
                half solid = smoothstep(tear - 0.12, tear + 0.16, web);
                half rim = smoothstep(top - 0.40, top - 0.08, v) + smoothstep(0.30, 0.0, v) * 0.7;
                half body = saturate(0.58 + rim * 0.50 + (web - 0.5) * 0.5);
                half a = edge * solid * body * smoothstep(1.0, 0.72, u) * i.uv.z;
                half3 c = lerp(half3(0.66, 0.88, 0.94), half3(1.04, 1.04, 1.03), saturate(body * 0.75 + a2.b * 0.35)) * i.light * _Tint.rgb;
                a = saturate(a * _Tint.a);
                return half4(MixFog(c, i.fog) * a, a);
            }
            ENDHLSL
        }
    }
}
