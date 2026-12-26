// Water lilies: veined pads and layered flowers. Vertex colour (sRGB), uv = (angle 0..1, radius 0..1, 0 pad / 1 other).
Shader "Example/World/Lotus"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #include "ExampleWorld.hlsl"
        struct A { float4 pos:POSITION; float3 n:NORMAL; half4 c:COLOR; float3 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float4 _SluLotusPush; // xyz surfboard position, w = 1 when active
        // Pads bob slowly with the ripples; each clump has a different phase.
        float3 Bob(float3 ws, float3 origin)
        {
            float t = _SluWind.w * 1.7 + origin.z * 0.7 + origin.x;
            ws.y += sin(t + ws.x * 1.3) * 0.025 + cos(t * 0.8 + ws.z * 1.1) * 0.02;
            // Pads under the board part sideways and sink, then come back up.
            float3 d = ws - _SluLotusPush.xyz;
            float2 reach = float2(1.9, d.z < 0 ? 4.5 : 2.6);
            float press = _SluLotusPush.w * saturate(1.4 - length(d.xz / reach)) * saturate(2.2 - abs(_SluLotusPush.y - origin.y));
            press = smoothstep(0, 0.7, press);
            ws.x += (d.x < 0 ? -0.45 : 0.45) * press; ws.y -= (0.35 + max(0, ws.y - origin.y) * 0.9) * press;
            return ws;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; float3 uv:TEXCOORD2; half fog:TEXCOORD3; };
            V vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i); V o;
                float3 org = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                o.ws = Bob(TransformObjectToWorld(i.pos.xyz), org); o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.uv = i.uv; o.fog = SluFogAmount(o.ws);
                return o;
            }
            half4 frag(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC):SV_Target
            {
                half3 n = normalize(i.n) * IS_FRONT_VFACE(face, 1, -1);
                half3 al = i.c.rgb;
                half3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                half gloss = 0.05;
                if (i.uv.z < 0.5)
                {
                    // Veins radiate from the centre, branch near the rim, plus fine grain.
                    float a = i.uv.x, r = i.uv.y;
                    float main = abs(frac(a * 13 + sin(r * 7 + a * 40) * 0.035) - 0.5);
                    float fork = abs(frac(a * 26 + 0.25 + sin(r * 11) * 0.06) - 0.5);
                    float w = 0.022 / max(r, 0.12);
                    half vein = smoothstep(w + fwidth(a * 13), w * 0.3, main) * (1 - r * 0.55);
                    vein += smoothstep(w * 1.3 + fwidth(a * 26), 0, fork) * smoothstep(0.45, 0.75, r) * 0.45;
                    al = lerp(al, al * 1.28 + half3(0.04, 0.05, 0.0), saturate(vein));
                    al *= 0.8 + 0.2 * SAMPLE_TEXTURE2D(_SluNoise, sampler_SluNoise, i.ws.xz * 0.6).a;
                    al = lerp(al, al * half3(1.25, 1.05, 0.55), smoothstep(0.9, 1.0, r) * 0.6); // rim slightly yellowish
                    al = lerp(dot(al, half3(0.3, 0.59, 0.11)).xxx, al, 0.6); // green is muted so flowers and fish stand out
                    gloss = 0.35;
                }
                al = al * al; // sRGB to linear (approximation)
                half sh = SluShadow(i.ws);
                half lit = SluRamp(n) * lerp(0.45, 1, sh);
                half3 col = SluShadeTwoTone(al, lit);
                col += al * _SluSkyMid.rgb * saturate(n.y * 0.5 + 0.5) * 0.25;
                if (i.uv.z > 0.5) col += al * _SluLight.rgb * 0.22 * saturate(dot(-v, _MainLightPosition.xyz) * 0.5 + 0.6); // translucent petals
                col += _SluLight.rgb * pow(saturate(dot(n, normalize(v + _MainLightPosition.xyz))), 40) * gloss * sh;
                return half4(SluFogApply(col, i.fog, i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Shadow" Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            float4 vs(A i):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 org = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                return SluShadowPos(Bob(TransformObjectToWorld(i.pos.xyz), org), TransformObjectToWorldNormal(i.n));
            }
            half4 fs():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
