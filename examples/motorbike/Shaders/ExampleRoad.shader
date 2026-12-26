// Asphalt, concrete alleys, and sidewalks. Wetness and puddles follow _ExampleWet.
Shader "Example/Road"
{
    Properties
    {
        _BaseMap("Color", 2D) = "white" {} [Normal]_BumpMap("Normal", 2D) = "bump" {}
        _Tint("Tint", Color) = (1,1,1,1) _Smooth("Smoothness", Range(0,1)) = .22 _Puddle("Puddles", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+1" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "ExampleCommon.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Tint; half _Smooth; half _Puddle; float4 _BaseMap_ST; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            struct A { float4 v : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 t : TEXCOORD2; float2 uv : TEXCOORD3; half fog : TEXCOORD4; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.v.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n);
                o.t = half4(TransformObjectToWorldDir(i.t.xyz), i.t.w); o.uv = i.uv; o.fog = ComputeFogFactor(o.p.z); return o;
            }
            half4 frag(V i) : SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _Tint.rgb;
                half3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), .8);
                half big = ExampleNoise(i.ws.xz * .07) * .6 + ExampleNoise(i.ws.xz * .31) * .4;
                c *= .86 + .28 * big;
                half pud = smoothstep(.52, .60, ExampleNoise(i.ws.xz * .22 + 7) * .7 + ExampleNoise(i.ws.xz * .9) * .3) * smoothstep(.35, .9, _ExampleWet) * _Puddle;
                nt = lerp(nt, half3(0, 0, 1), max(pud, _ExampleWet * .45));
                half2 r = 0;
                if (pud > .01) { float2 q = i.ws.xz * 3.1; float2 id = floor(q); float h = ExampleHash(id); float2 d = frac(q) - .5; float l = length(d); r = d / max(l, .01) * sin(l * 38 - (_Time.y * 1.6 + h * 6.28) * 6) * exp(-l * 6) * .22 * pud; }
                nt.xy += r;
                half3 b = cross(i.n, i.t.xyz) * i.t.w;
                half3 n = normalize(nt.x * i.t.xyz + nt.y * b + nt.z * i.n);
                c *= lerp(1, .52, _ExampleWet); c = lerp(c, c * .55, pud);
                return ExampleShade(i.ws, n, c, 0, lerp(lerp(_Smooth, .72, _ExampleWet), .96, pud), 0, i.fog);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 vert(float4 v : POSITION) : SV_POSITION { return TransformObjectToHClip(v.xyz); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
