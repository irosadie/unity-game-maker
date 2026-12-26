// Ground and road. Layers are mixed by vertex colour and by the light and dark parts of the
// photos, so edges look like loose soil instead of a gradient.
// Ground: r = bare soil, g = field mud, b = lushness, a = standing water. UVs come from world position.
// Road (_ROAD): r = soil on the road, g = pothole, uv = metres across (from the centre) and along.
Shader "Antar/Terrain"
{
    Properties
    {
        [MainTexture] _BaseMap("Grass or road", 2D) = "white" {}
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _MaskMap("Metal, Occlusion, -, Smoothness", 2D) = "white" {}
        _BaseColor("Colour", Color) = (1, 1, 1, 1)
        _Tiling("Metres per tile", Float) = 3
        _SoilMap("Soil", 2D) = "white" {}
        [Normal] _SoilBump("Soil normal", 2D) = "bump" {}
        _SoilColor("Soil colour", Color) = (1, 1, 1, 1)
        _SoilTiling("Soil metres per tile", Float) = 3
        _MudMap("Field mud", 2D) = "white" {}
        _LushColor("Lush grass colour", Color) = (0.6, 0.9, 0.4, 1)
        _Lines("Painted lines", Range(0, 1)) = 0
        _Tracks("Wheel tracks", Range(0, 1)) = 0
        _HalfWidth("Half road width", Float) = 4
        [Toggle(_ROAD)] _Road("Road", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
        TEXTURE2D(_SoilMap); TEXTURE2D(_SoilBump); TEXTURE2D(_MudMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _SoilColor, _LushColor;
            float _Tiling, _SoilTiling, _HalfWidth;
            half _Lines, _Tracks, _Road;
        CBUFFER_END
        // Set by the weather system for the whole world.
        half _Wetness, _RainAmount, _Puddles;
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma shader_feature_local _ROAD
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0; // xy: layer space in metres, zw: road space
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 color : TEXCOORD3;
                half fog : TEXCOORD4;
            };

            Varyings Vertex(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = float4(o.positionWS.xz, v.uv);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            half Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            half Blend(half weight, half detail) { return saturate((weight * 2 - 1 + (detail - 0.5) * 1.3) * 2.2 + 0.5) * step(0.004, weight); }

            // One ring per cell, each on its own beat, where a drop has just landed.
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
                float2 world = i.uv.xy;
                half patches = Noise(world * 0.09), fine = Noise(world * 1.7);
                float near = saturate(1.35 - distance(i.positionWS, _WorldSpaceCameraPos) / 60);

                #if _ROAD
                    float2 baseUv = float2(i.uv.z, i.uv.w) / _Tiling;
                #else
                    float2 baseUv = world / _Tiling;
                #endif
                float2 soilUv = world / _SoilTiling;

                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, baseUv).rgb;
                // A second, larger sample hides the repeat in the distance.
                half3 big = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, baseUv.yx * 0.23 + 0.37).rgb;
                albedo = lerp(albedo, big, 0.35) * _BaseColor.rgb;
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, baseUv);
                half3 n = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, baseUv));
                half smoothness = mask.a * 0.8, occlusion = mask.g;

                half3 soil = SAMPLE_TEXTURE2D(_SoilMap, sampler_BaseMap, soilUv).rgb * _SoilColor.rgb;
                half3 soilNormal = UnpackNormal(SAMPLE_TEXTURE2D(_SoilBump, sampler_BumpMap, soilUv));
                half wet = 0;

                #if _ROAD
                    float across = i.uv.z, along = i.uv.w, side = abs(across);
                    // Traffic polishes two tracks per lane and leaves a darker oil strip between them.
                    half track = exp(-pow((abs(side - _HalfWidth * 0.5) - 0.72) * 2.6, 2));
                    albedo *= 0.90 + 0.22 * patches + 0.08 * track;
                    albedo = lerp(albedo, soil, _Tracks * (1 - track) * 0.35 * (0.4 + fine));
                    {
                        // Repair patches and a worn centre line.
                        half wear = smoothstep(0.25, 0.62, Noise(world * 2.6) * 0.65 + patches * 0.45);
                        float aa = max(fwidth(across), 0.004), ab = max(fwidth(along), 0.01);
                        half dash = saturate((1.5 - abs(frac(along / 8) * 8 - 4)) / ab + 0.5);
                        half center = saturate((0.06 - side) / aa + 0.5) * dash;
                        half edge = saturate((0.05 - abs(side - _HalfWidth + 0.38)) / aa + 0.5);
                        half paint = max(center, edge) * _Lines * (0.35 + 0.65 * wear);
                        albedo = lerp(albedo, half3(0.62, 0.61, 0.57), paint);
                        smoothness = lerp(smoothness, 0.35, paint);
                    }
                    half hole = Blend(i.color.g, 1 - fine * 0.8);
                    half3 rubble = lerp(dot(soil, 0.33).xxx, soil, 0.45) * (0.30 + 0.35 * fine);
                    albedo = lerp(albedo, rubble, hole);
                    n = lerp(n, soilNormal * half3(1.4, 1.4, 1), hole);
                    wet = smoothstep(0.55, 0.80, i.color.g) * step(0.36, patches);
                    // Broken edge: the asphalt darkens before it falls away.
                    albedo *= 1 - 0.45 * saturate(i.color.g * 5) * (1 - hole);
                    half soilWeight = Blend(i.color.r, soil.g * 1.5 * 0.6 + fine * 0.4);
                    albedo = lerp(albedo, soil, soilWeight);
                    n = lerp(n, soilNormal, soilWeight);
                    smoothness *= (1 - 0.6 * max(soilWeight, hole)) * (1 - 0.65 * _Tracks);
                #else
                    half3 lush = dot(albedo, half3(0.3, 0.6, 0.1)) * _LushColor.rgb * 1.7;
                    albedo = lerp(albedo, lush, saturate(i.color.b * (0.55 + 0.6 * patches)));
                    half blades = Noise(world * 5.5);
                    albedo *= (0.66 + 0.42 * patches) * (0.80 + 0.40 * lerp(0.5, blades, near)) * (0.85 + 0.3 * fine);
                    half soilWeight = Blend(i.color.r, 1 - albedo.g * 1.2 + (fine - 0.5) * 0.5);
                    albedo = lerp(albedo, soil, soilWeight);
                    n = lerp(n, soilNormal, soilWeight);
                    half3 mud = SAMPLE_TEXTURE2D(_MudMap, sampler_BaseMap, world / 4).rgb;
                    half mudWeight = Blend(i.color.g, fine);
                    albedo = lerp(albedo, mud * 0.8, mudWeight);
                    smoothness = lerp(smoothness * 0.6, 0.45, mudWeight);
                    wet = i.color.a * smoothstep(0.25, 0.55, 1 - mud.g * 1.4 + patches * 0.35);
                #endif

                // Rain darkens everything, makes it shine and fills the low places.
                half soaked = _Wetness;
                if (soaked > 0.001)
                {
                    half low = Noise(world * 0.21 + 3.1) * 0.72 + Noise(world * 0.83) * 0.28;
                    #if _ROAD
                        half ruts = track * (0.05 + 0.10 * _Tracks) + saturate(side - _HalfWidth + 0.9) * 0.08;
                        half puddle = smoothstep(0.62, 0.68, low + ruts + hole * 0.35) * saturate(_Puddles * 1.3);
                        half muddy = saturate(max(soilWeight, hole) + _Tracks);
                        albedo *= lerp(1, lerp(0.74, 0.62, muddy), soaked);
                        smoothness = lerp(smoothness, lerp(0.70, 0.52, muddy), soaked);
                    #else
                        half puddle = smoothstep(0.66, 0.74, low) * soilWeight * saturate(_Puddles * 1.3);
                        albedo *= lerp(1, lerp(0.80, 0.62, soilWeight), soaked);
                        smoothness = lerp(smoothness, lerp(0.30, 0.55, soilWeight), soaked);
                    #endif
                    wet = max(wet * saturate(soaked * 1.5), puddle);
                }

                n.xy *= 0.35 + 0.65 * near;
                // Standing water: dark, flat and mirror-like, with small ripples.
                float2 rip = world * 2.3 + _Time.y * float2(0.35, 0.22);
                half2 ripple = (half2(Noise(rip), Noise(rip + 17)) - 0.5) * 0.05 * near;
                albedo = lerp(albedo, albedo * half3(0.30, 0.32, 0.30), wet);
                smoothness = lerp(smoothness, 0.95, wet);
                n = lerp(n, half3(ripple, 1), wet);
                if (_RainAmount > 0.001)
                    n.xy += (Drops(world * 3.1) + Drops(world * 2.3 + 11.7)) * (_RainAmount * near * lerp(0.08, 0.45, wet));

                half3 up = normalize(i.normalWS);
                half3 normal = normalize(up + half3(n.x, 0, n.y) * (1 - wet * 0.0));

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo; s.smoothness = smoothness; s.occlusion = lerp(occlusion, 1, wet); s.alpha = 1;
                InputData d = (InputData)0;
                d.positionWS = i.positionWS; d.positionCS = i.positionCS; d.normalWS = normal;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.fogCoord = i.fog; d.bakedGI = SampleSH(normal);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.shadowMask = half4(1, 1, 1, 1);
                half4 color = UniversalFragmentPBR(d, s);
                // Rain puddles mirror the grey sky; without this they read as holes.
                half glance = pow(1 - saturate(dot(normal, d.viewDirectionWS)), 3);
                color.rgb = lerp(color.rgb, unity_FogColor.rgb, wet * _Wetness * (0.08 + 0.6 * glance));
                return half4(MixFog(color.rgb, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            float4 Vertex(Attributes v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half4 Fragment(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; };
            Varyings Vertex(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 Fragment(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
