// Shallow flood water on the road: muddy, mirror-like, ragged at the edges and dimpled by rain.
Shader "Antar/Water"
{
    Properties
    {
        _BaseColor("Muddy water", Color) = (0.55, 0.39, 0.20, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            half _Puddles, _RainAmount;

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half edge : TEXCOORD1; half fog : TEXCOORD2; };

            Varyings Vertex(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.edge = v.color.a;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            half Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            half2 Drops(float2 p)
            {
                float2 cell = floor(p);
                half h = Hash(cell);
                float2 f = frac(p) - 0.5 - (float2(h, Hash(cell + 7)) - 0.5) * 0.35;
                half phase = frac(_Time.y * 1.6 + h * 5);
                float r = max(length(f), 0.001);
                half ring = saturate(1 - abs(r - phase * 0.32) * 16) * (1 - phase);
                return f / r * ring * sign(r - phase * 0.32);
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                float2 world = i.positionWS.xz;
                // The shore wanders, and creeps outwards as the water rises.
                half shore = i.edge * lerp(0.6, 1, _Puddles) + (Noise(world * 0.75) - 0.5) * 0.9 + (Noise(world * 2.9) - 0.5) * 0.35;
                half cover = saturate((shore - 0.42) * 5) * saturate(_Puddles * 1.6);
                clip(cover - 0.01);

                float2 flow = world * 1.9 + _Time.y * float2(0.45, 0.28);
                half2 slope = (half2(Noise(flow), Noise(flow + 17)) - 0.5) * 0.07;
                slope += (Drops(world * 3.1) + Drops(world * 2.3 + 11.7)) * (_RainAmount * 0.4);
                half3 normal = normalize(half3(slope.x, 1, slope.y));

                SurfaceData s = (SurfaceData)0;
                s.albedo = _BaseColor.rgb * (0.85 + 0.3 * Noise(world * 0.4));
                s.smoothness = 0.93;
                s.occlusion = 1;
                s.alpha = 1;
                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.normalWS = normal;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.fogCoord = i.fog;
                d.bakedGI = SampleSH(normal);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = half4(1, 1, 1, 1);
                half4 color = UniversalFragmentPBR(d, s);
                // See the road through it up close, a mirror of the sky at a glancing angle. The fog colour
                // is the colour of the sky near the horizon in every weather, so it stands in for it.
                half glance = pow(1 - saturate(dot(normal, d.viewDirectionWS)), 3);
                color.rgb = lerp(color.rgb, unity_FogColor.rgb, saturate(0.10 + 0.75 * glance + slope.x * 2.5));
                // A thin line of dirty foam marks the shore.
                half foam = saturate(1 - abs(shore - 0.52) * 14) * Noise(world * 6);
                color.rgb = lerp(color.rgb, unity_FogColor.rgb, foam * 0.6);
                return half4(MixFog(color.rgb, i.fog), cover * lerp(0.78, 0.96, glance));
            }
            ENDHLSL
        }
    }
}
