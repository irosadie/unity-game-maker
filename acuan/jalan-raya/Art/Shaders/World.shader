// Lit surface for everything that is not ground or road. Vertex colour carries tint and baked
// occlusion (rgb) and wind weight (a). Mask map: metal, occlusion, paint, smoothness.
Shader "Antar/World"
{
    Properties
    {
        [MainTexture] _BaseMap("Base (alpha: cutout or paint mask)", 2D) = "white" {}
        [MainColor] _BaseColor("Colour", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _MaskMap("Metal, Occlusion, -, Smoothness", 2D) = "white" {}
        _PaintColor("Paint colour", Color) = (1, 1, 1, 1)
        _Metallic("Metal scale", Range(0, 1)) = 0
        _Smoothness("Smoothness scale", Range(0, 1)) = 0.5
        _NormalScale("Normal scale", Range(0, 2)) = 1
        _Cutoff("Alpha cutoff", Range(0, 1)) = 0.4
        _Translucency("Light through leaves", Range(0, 2)) = 0.8
        _Wind("Wind", Range(0, 2)) = 1
        _Fade("Fade distance (0 = off)", Float) = 0
        [Toggle] _EdgeFade("Hide cards seen from the side", Float) = 0
        [HDR] _EmissionColor("Glow", Color) = (0, 0, 0, 1)
        [Toggle(_PAINT)] _Paint("Alpha is a paint mask", Float) = 0
        [Toggle(_FOLIAGE)] _Foliage("Leaves: cutout, wind, translucent", Float) = 0
        [Toggle(_PLAIN)] _Plain("No textures", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _PaintColor, _EmissionColor;
            half _Metallic, _Smoothness, _NormalScale, _Cutoff, _Translucency, _Wind, _Paint, _Foliage, _Plain, _Cull, _EdgeFade;
            float _Fade;
        CBUFFER_END
        // Set by the weather system for the whole world.
        half _Wetness, _WindAmount;

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 tangentOS : TANGENT;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float3 WorldPosition(Attributes v)
        {
            float3 p = TransformObjectToWorld(v.positionOS.xyz);
            #if _FOLIAGE
                // A slow gust travelling over the fields plus a quick flutter.
                float gust = sin(_Time.y * 1.1 + p.x * 0.11 + p.z * 0.07) * 0.5 + 0.5;
                float flutter = sin(_Time.y * 4.3 + p.x * 2.1 + p.z * 1.7 + p.y);
                p.xz += (float2(0.30, 0.16) * gust * gust + float2(0.05, 0.07) * flutter * (0.4 + gust)) * (v.color.a * _Wind * (1 + 2.5 * _WindAmount));
            #endif
            return p;
        }

        half4 SampleBase(float2 uv)
        {
            #if _PLAIN
                return half4(1, 1, 1, 1);
            #else
                return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
            #endif
        }

        // Returns coverage for alpha to coverage, which keeps leaf edges smooth with MSAA.
        half Cutout(half alpha, float3 positionWS)
        {
            #if _FOLIAGE
                half cutoff = _Cutoff;
                if (_Fade > 0) cutoff += saturate((distance(positionWS, _WorldSpaceCameraPos) / _Fade - 0.7) * 3.3);
                if (_EdgeFade > 0)
                {
                    half facing = abs(dot(normalize(cross(ddx(positionWS), ddy(positionWS))), GetWorldSpaceNormalizeViewDir(positionWS)));
                    alpha *= smoothstep(0.12, 0.42, facing);
                }
                half coverage = saturate((alpha - cutoff) / max(fwidth(alpha), 0.0001) + 0.5);
                clip(coverage - 0.02);
                return coverage;
            #else
                return 1;
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask [_Foliage]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma shader_feature_local_fragment _PAINT
            #pragma shader_feature_local _FOLIAGE
            #pragma shader_feature_local_fragment _PLAIN
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 tangentWS : TEXCOORD3;
                half4 color : TEXCOORD4;
                half fog : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionWS = WorldPosition(v);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.tangentWS = half4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
                o.color = v.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 base = SampleBase(i.uv);
                half coverage = Cutout(base.a, i.positionWS);

                SurfaceData s = (SurfaceData)0;
                s.albedo = base.rgb * _BaseColor.rgb * i.color.rgb;
                #if _PAINT
                    s.albedo *= lerp(half3(1, 1, 1), _PaintColor.rgb, saturate(base.a * 1.3));
                #endif
                s.occlusion = 1;
                s.alpha = 1;
                s.emission = _EmissionColor.rgb;

                half3 normal = normalize(i.normalWS);
                #if _PLAIN || _FOLIAGE
                    s.metallic = _Metallic;
                    s.smoothness = _Smoothness;
                #else
                    half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv);
                    s.metallic = mask.r * _Metallic;
                    s.occlusion = mask.g;
                    s.smoothness = mask.a * _Smoothness;
                    half3 n = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _NormalScale);
                    half3 bitangent = i.tangentWS.w * cross(normal, i.tangentWS.xyz);
                    normal = normalize(n.x * i.tangentWS.xyz + n.y * bitangent + n.z * normal);
                #endif

                // Rain darkens surfaces and leaves a film of water on whatever faces the sky.
                half film = _Wetness * saturate(normal.y * 1.4 + 0.25);
                s.albedo *= 1 - 0.18 * film;
                s.smoothness = lerp(s.smoothness, max(s.smoothness, 0.55), film * 0.8);

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = normal;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.fogCoord = i.fog;
                d.bakedGI = SampleSH(normal);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(d, s);
                #if _FOLIAGE
                    // Leaves glow when the sun is behind them.
                    Light sun = GetMainLight(d.shadowCoord);
                    half behind = saturate(dot(-d.viewDirectionWS, sun.direction) * 0.5 + 0.35) * saturate(0.6 - dot(normal, sun.direction) * 0.5);
                    color.rgb += s.albedo * sun.color * (behind * sun.shadowAttenuation * _Translucency) * half3(1.0, 1.05, 0.55);
                #endif
                color.rgb = MixFog(color.rgb, i.fog);
                return half4(color.rgb, coverage);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma shader_feature_local _FOLIAGE
            #pragma shader_feature_local_fragment _PLAIN
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings Vertex(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = WorldPosition(v);
                float3 normal = TransformObjectToWorldNormal(v.normalOS);
                #if _FOLIAGE
                    normal = _LightDirection; // Card normals point out of the crown and would shift the shadow.
                #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.positionWS, normal, _LightDirection)));
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                #if _FOLIAGE
                    clip(SampleBase(i.uv).a - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma shader_feature_local _FOLIAGE
            #pragma shader_feature_local_fragment _PLAIN
            #pragma multi_compile_instancing
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings Vertex(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); o.positionWS = WorldPosition(v); o.positionCS = TransformWorldToHClip(o.positionWS); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); return o; }
            half4 Fragment(Varyings i) : SV_Target { Cutout(SampleBase(i.uv).a, i.positionWS); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma shader_feature_local _FOLIAGE
            #pragma shader_feature_local_fragment _PLAIN
            #pragma multi_compile_instancing
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; };
            Varyings Vertex(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); o.positionWS = WorldPosition(v); o.positionCS = TransformWorldToHClip(o.positionWS); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 Fragment(Varyings i) : SV_Target { Cutout(SampleBase(i.uv).a, i.positionWS); return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
