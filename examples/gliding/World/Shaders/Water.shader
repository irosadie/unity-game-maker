// Water: depth gradient, ripples, reflections of the sky and forest edge, sun glints, current, foam, and waterfall curtains.
// Opaque (no transparency) so it is cheap on phones; depth is read from a map made per mission.
Shader "Example/World/Water"
{
    Properties
    {
        [NoScaleOffset] _Ripple ("Ripples", 2D) = "gray" {}
        [NoScaleOffset] _Map ("Depth map", 2D) = "white" {}
        _Deep ("Deep", Color) = (0.05,0.2,0.22,1)
        _Shallow ("Shallow", Color) = (0.25,0.45,0.38,1)
        _Crest ("Wave crest", Color) = (0.3,0.6,0.5,1)
        _Foam ("Foam", Color) = (0.95,0.98,1,1)
        _Hill ("Bank reflection", Color) = (0.1,0.2,0.15,1)
        _HillHeight ("Bank reflection height", Float) = 0.35
        _Glitter ("Glint", Float) = 1
        _RippleStrength ("Ripple strength", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #include "ExampleWorld.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Shallow, _Crest, _Foam, _Hill;
                float _HillHeight, _Glitter, _RippleStrength;
            CBUFFER_END
            TEXTURE2D(_Ripple); SAMPLER(sampler_Ripple);
            TEXTURE2D(_Map); SAMPLER(sampler_Map);
            // uv: xy = map, zw = (side distance, current length in travel time). c: curtain, foot foam, rapids, wave crest
            struct A { float4 pos:POSITION; float3 n:NORMAL; half4 c:COLOR; float4 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; float4 uv:TEXCOORD2; half fog:TEXCOORD3; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(o.ws); o.n = i.n; o.c = i.c; o.uv = i.uv; o.fog = SluFogAmount(o.ws);
                return o;
            }
            half4 S(float2 uv) { return SAMPLE_TEXTURE2D(_SluNoise, sampler_SluNoise, uv); }
            half2 R(float2 uv) { return SAMPLE_TEXTURE2D(_Ripple, sampler_Ripple, uv).rg * 2 - 1; }
            half4 frag(V i):SV_Target
            {
                float t = _SluWind.w;
                float3 toCam = _WorldSpaceCameraPos - i.ws; float dist = length(toCam); half3 v = toCam / dist;
                half falls = i.c.r, foot = i.c.g, swift = i.c.b, crest = i.c.a;
                // The start of the curtain is made uneven: each lane whitens at a different height.
                if (falls > 0) falls = saturate(falls * (0.45 + 1.15 * S(float2(i.uv.z * 0.13, i.uv.w * 0.02)).r));
                half depth = SAMPLE_TEXTURE2D(_Map, sampler_Map, i.uv.xy).r;
                float2 flow = float2(i.uv.z, i.uv.w);

                // The shift must be the same at every point. Multiplying time by swift ruins the texture after a few minutes.
                float run = flow.y - t * 2.4;
                half2 r = R(i.ws.xz * 0.045 + float2(0.013, 0.021) * t) * lerp(0.4, 0.9, saturate(dist * 0.02));
                r += R(float2(flow.x * 0.11, run * 0.1) + r * 0.04) * (0.7 + swift);
                r += R(i.ws.xz * 0.31 - float2(0.05, 0.03) * t) * 0.55 * saturate(1.4 - dist * 0.025);
                half calm = lerp(0.55, 1.0, S(i.ws.xz * 0.0045 + t * 0.002).r); // patches of calm and rippled water
                half3 g = normalize(half3(0, i.n.y, i.n.z * saturate(1.25 - dist * 0.0055)));
                half3 n = normalize(g + half3(r.x, 0, r.y) * _RippleStrength * calm * (0.22 + 0.16 * swift));

                half shadow = SluShadow(i.ws);
                half dd = 1 - exp(-max(0, depth) * 0.55);
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, dd);
                half back = saturate(dot(-v, _SluSun.xyz) * 0.5 + 0.5);
                body = lerp(body, _Crest.rgb, saturate(crest * crest * 0.7 + r.x * crest * 0.35) * (0.5 + 0.5 * back));
                body *= lerp(_SluShade.rgb, _SluLight.rgb, (0.55 + 0.45 * saturate(g.y)) * lerp(0.55, 1, shadow));

                half nv = saturate(dot(n, v));
                half fres = 0.03 + 0.97 * pow(1 - nv, 3.6);
                float3 rd = reflect(-v, n); rd.y = abs(rd.y);
                half3 sky = SluSky(rd);
                half rim = SAMPLE_TEXTURE2D_LOD(_SluNoise, sampler_SluNoise, float2(atan2(rd.x, rd.z) * 0.95493 + i.ws.x * 0.0012, i.ws.z * 0.0009), 1).r;
                half hill = smoothstep(_HillHeight * (0.55 + rim * 0.9), _HillHeight * (0.3 + rim * 0.6), rd.y) * smoothstep(260, 40, dist);
                sky = lerp(sky, lerp(_Hill.rgb * _SluLight.rgb, SluHorizon(rd), 0.25), hill * _Hill.a);
                half3 col = lerp(body, sky, saturate(fres * 0.92));

                // sun glints
                half3 h = normalize(_SluSun.xyz + v);
                half sp = saturate(dot(normalize(n + half3(r.y, 0, r.x) * 0.22), h));
                half spark = S(i.ws.xz * 0.23 + t * 0.05).a * S(i.ws.xz * 0.19 - t * 0.07).a;
                col += _SluGlow.rgb * (pow(sp, 240) * 2.2 * smoothstep(0.16, 0.4, spark) + pow(sp, 50) * 0.22) * _Glitter * lerp(0.4, 1, shadow);

                // foam: current, edges, wave crests, waterfall foot
                half4 lace = S(float2(flow.x * 0.09, run * 0.075) + r * 0.012);
                half4 broad = S(float2(flow.x * 0.055, run * 0.015));
                half fine = lerp(lace.g, 0.35, saturate(dist * 0.006));
                half streak = smoothstep(0.7, 1.05, broad.r * 0.75 + lace.b * 0.42) * saturate(swift * 1.7 - 0.14) * (0.15 + fine);
                half wave = sin(depth * 5.5 - t * 1.5 + lace.r * 6) * 0.5 + 0.5;
                half shore = smoothstep(0.42 + lace.r * 0.5, 0.03, depth) * (0.55 + 0.45 * fine) + smoothstep(1.5, 0.2, depth) * smoothstep(0.75, 1, wave) * fine * 0.9;
                half cap = smoothstep(0.86, 1.12, crest + (lace.b - 0.5) * 0.5) * (0.1 + fine);
                half boil = smoothstep(0.2, 0.9, foot * 1.25 + (lace.b - 0.55) * 0.9) * (0.45 + 0.75 * fine) * saturate(foot * 4);
                half foam = saturate(streak * 0.75 + shore * 0.95 + cap * 0.6 + boil);

                // waterfall curtain
                float2 fu = float2(flow.x, -i.ws.y); // height, not current length: the streaks stay vertical on a curved lip
                half s1 = S(float2(fu.x * 0.085, fu.y * 0.011 - t * 0.42)).r;
                half s2 = S(float2(fu.x * 0.21 + 0.3, fu.y * 0.018 - t * 0.63)).b;
                half s3 = S(float2(fu.x * 0.5, fu.y * 0.03 - t * 0.95)).a;
                half curtain = s1 * 0.75 + s2 * 0.5 + s3 * 0.3;
                // n.x: positive below a rock (the curtain thins until the rock wall shows), negative in a fast gap.
                half split = i.n.x;
                half white = smoothstep(0.5, 1.12, curtain - split * 0.75);
                half3 fallCol = lerp(lerp(_Deep.rgb, _Crest.rgb, 0.6) * 0.9, _Foam.rgb, white) * SluPale(0.15 + 0.62 * white * (0.55 + 0.6 * s2));
                half3 foamCol = _Foam.rgb * SluPale(0.3 + 0.5 * shadow);
                col = lerp(col, foamCol, foam * 0.92);
                col = lerp(col, fallCol, saturate(falls * 1.35 + (curtain - 0.8) * falls * 1.5));
                half bare = smoothstep(0.1, 0.55, split - (curtain - 0.75) * 0.55) * saturate(falls * 2);
                half4 stone = S(float2(i.ws.x * 0.09, i.ws.y * 0.06));
                half3 wall = half3(0.2, 0.19, 0.15) * (0.25 + stone.b * 1.1 + stone.a * 0.35) * lerp(_SluShade.rgb, _SluLight.rgb, 0.55);
                col = lerp(col, wall, bare * 0.9);
                return half4(SluFogApply(col, i.fog, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
