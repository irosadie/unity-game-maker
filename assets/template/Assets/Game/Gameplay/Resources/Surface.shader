// Standard material for the world: photo texture, normal, roughness, wetness, translucency, cutout, camera projection, lightmap, screen space reflection.
// Reads Poly Haven files as they come: colour, OpenGL normal, ARM (R = occlusion, G = roughness, B = metal). Import normals and ARM without sRGB.
// Every feature is a keyword, so a plain material pays nothing for the others. _Off_NAME are the switches of the debug panel (Core/Effects.cs).
Shader "Game/Surface"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1,1,1,1)
        [MainTexture] _BaseMap ("Photo", 2D) = "white" {}
        [Normal] _NormalMap ("Normal", 2D) = "bump" {}
        _NormalScale ("Normal strength", Range(0,2)) = 1
        [NoScaleOffset] _ArmMap ("Occlusion, roughness, metal", 2D) = "white" {}
        _Roughness ("Roughness", Range(0,1)) = 0.9
        _Metal ("Metal", Range(0,1)) = 0
        [HDR] _Emission ("Glow", Color) = (0,0,0,1)
        [Toggle(_WORLD_UV)] _WorldUv ("Map by world size, static objects only", Float) = 0
        _MetersPerTile ("Metres per tile", Float) = 2
        [Toggle] _Turn ("Turn the texture a quarter, for upright planks", Float) = 0
        [Toggle(_WET)] _Wet ("Can get wet", Float) = 0
        _Wetness ("Wetness", Range(0,1)) = 1
        _PuddleSize ("Puddle size, metres", Float) = 3
        [Toggle(_TRANSLUCENT)] _Translucent ("Light passes through", Float) = 0
        _Through ("Colour of the light that passes", Color) = (0.6,0.8,0.25,1)
        [Toggle(_ALPHATEST_ON)] _AlphaTest ("Cutout", Float) = 0
        _Cutoff ("Cutoff", Range(0,1)) = 0.4
        [Toggle(_PROJECTED)] _Projected ("Picture from a projector", Float) = 0
        [NoScaleOffset] _Mural ("Projected picture", 2D) = "black" {}
        [Toggle(_SCREEN_REFLECTION)] _ScreenReflection ("Screen space reflection, needs queue 3000", Float) = 0
        [Toggle(_MODEL_AO)] _ModelAo ("Corner shade baked into the model (vertex colour, red)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #if defined(LOD_FADE_CROSSFADE)
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
        #endif
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap); TEXTURE2D(_ArmMap); SAMPLER(sampler_ArmMap); TEXTURE2D(_Mural); SAMPLER(sampler_Mural);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor, _Emission, _Through; half _NormalScale, _Roughness, _Metal, _Wetness, _Cutoff; float _MetersPerTile, _PuddleSize, _Turn; float4x4 _ProjectorMatrix; float4 _ProjectorForward;
        CBUFFER_END
        float _Off_PhotoTexture, _Off_NormalMap, _Off_RoughnessMap, _Off_Translucency, _Off_AlphaCutout, _Off_CameraProjection, _Off_Hdri, _Off_LightBaking, _Off_TextureMapping, _ReflectionSteps;

        struct Attributes { float4 position:POSITION; float3 normal:NORMAL; float4 tangent:TANGENT; float2 uv:TEXCOORD0; float2 lightmapUv:TEXCOORD1; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings
        {
            float4 position:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; half4 tangent:TEXCOORD2; float2 uv:TEXCOORD3; half fog:TEXCOORD4;
            float2 lightmapUv:TEXCOORD5;
            #if defined(_MODEL_AO)
            half shade:TEXCOORD6;
            #endif
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        Varyings Vert(Attributes i)
        {
            Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
            o.world = TransformObjectToWorld(i.position.xyz); o.position = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(i.normal);
            o.tangent = half4(TransformObjectToWorldDir(i.tangent.xyz), i.tangent.w * GetOddNegativeScale()); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.fog = ComputeFogFactor(o.position.z);
            o.lightmapUv = i.lightmapUv * unity_LightmapST.xy + unity_LightmapST.zw;
            #if defined(_MODEL_AO)
                o.shade = i.color.r;
            #endif
            return o;
        }

        /// Texture position and the two directions in which it grows. World mapping gives every object the same texture size without unwrapping.
        void Mapping(Varyings i, half3 n, out float2 uv, out half3 t, out half3 b)
        {
            #if defined(_WORLD_UV)
                half3 a = abs(n); float3 p = i.world / _MetersPerTile;
                if (a.y >= a.x && a.y >= a.z) { uv = p.xz; t = half3(1,0,0); b = half3(0,0,1); }
                else if (a.x >= a.z) { uv = p.zy; t = half3(0,0,1); b = half3(0,1,0); }
                else { uv = p.xy; t = half3(1,0,0); b = half3(0,1,0); }
                uv = uv * _BaseMap_ST.xy + _BaseMap_ST.zw; if (_Turn > 0.5) { uv = uv.yx; half3 k = t; t = b; b = k; }
            #else
                uv = i.uv; t = i.tangent.xyz; b = cross(n, t) * i.tangent.w;
            #endif
        }

        half4 Photo(float2 uv)
        {
            half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
            c.rgb = lerp(c.rgb, SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv, 12).rgb, _Off_PhotoTexture); // off = its average colour
            return c * _BaseColor;
        }
        void Cut(half alpha, float4 position)
        {
            #if defined(LOD_FADE_CROSSFADE)
                LODFadeCrossFade(position); // only while an object changes to a simpler model
            #endif
            #if defined(_ALPHATEST_ON)
                clip(max(alpha, _Off_AlphaCutout) - _Cutoff);
            #endif
        }
        half3 Bumped(float2 uv, half3 n, half3 t, half3 b, half strength)
        {
            half3 m = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv), _NormalScale * strength * (1 - _Off_NormalMap));
            return normalize(m.x * t + m.y * b + m.z * n);
        }
        ENDHLSL

        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _WORLD_UV
            #pragma shader_feature_local_fragment _WET
            #pragma shader_feature_local_fragment _TRANSLUCENT
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _PROJECTED
            #pragma shader_feature_local_fragment _SCREEN_REFLECTION
            #pragma shader_feature_local _MODEL_AO
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #if defined(_SCREEN_REFLECTION)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #endif

            half Hash(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            half Noise(float2 p)
            {
                float2 c = floor(p), f = p - c; f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(c), Hash(c + float2(1,0)), f.x), lerp(Hash(c + float2(0,1)), Hash(c + 1), f.x), f.y);
            }

            #if defined(_SCREEN_REFLECTION)
            /// Follows the reflected ray through the depth picture. This surface is drawn after the opaque objects, so it never hits itself.
            /// What is outside the screen cannot be found: a = 0 there and the reflection probe is used.
            half4 Trace(float3 world, half3 dir)
            {
                int steps = (int)_ReflectionSteps; if (steps < 1) return 0;
                const float reach = 14; float before = 0, at = 0; bool hit = false;
                [loop] for (int i = 0; i < steps; i++)
                {
                    float k = (i + 1.0) / steps; at = reach * k * k; // short steps near the surface; the same for every pixel, because random steps show up as dots at the edge of a reflection
                    float depth = TransformWorldToHClip(world + dir * at).w; if (depth <= 0) return 0;
                    float2 uv = ComputeNormalizedDeviceCoordinates(world + dir * at, UNITY_MATRIX_VP); if (any(uv < 0) || any(uv > 1)) return 0;
                    float gap = depth - LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                    if (gap > 0.01 && gap < 0.4 + (at - before) * 2) { hit = true; break; }
                    before = at;
                }
                if (!hit) return 0;
                float near = before, far = at;
                [unroll] for (int j = 0; j < 5; j++)
                {
                    float mid = (near + far) * 0.5; float2 uv = ComputeNormalizedDeviceCoordinates(world + dir * mid, UNITY_MATRIX_VP);
                    if (TransformWorldToHClip(world + dir * mid).w > LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams)) far = mid; else near = mid;
                }
                float2 found = ComputeNormalizedDeviceCoordinates(world + dir * far, UNITY_MATRIX_VP); float2 edge = saturate((0.5 - abs(found - 0.5)) * 10);
                // The ray may have passed behind the object instead of touching it; accepting that smears every reflection to twice its height.
                if (TransformWorldToHClip(world + dir * far).w - LinearEyeDepth(SampleSceneDepth(found), _ZBufferParams) > 0.05 + (at - before) * 0.07) return 0;
                return half4(SampleSceneColor(found), edge.x * edge.y * saturate(2 - 2 * far / reach));
            }
            #endif

            half4 Frag(Varyings i, bool front:SV_IsFrontFace):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 n = normalize(i.normal) * (front ? 1 : -1), t, b; float2 uv; Mapping(i, n, uv, t, b);
                half4 photo = Photo(uv); Cut(photo.a, i.position);
                half3 arm = SAMPLE_TEXTURE2D(_ArmMap, sampler_ArmMap, uv).rgb; half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                
                #if defined(_MODEL_AO)
                    arm.r *= lerp(i.shade, 1, _Off_LightBaking); // goes into the occlusion, so it only darkens indirect light and never the sun
                #endif
                half rough = _Roughness * lerp(arm.g, 1, _Off_RoughnessMap), bump = 1, sheet = 0;
                #if defined(_WET)
                    // Wet stone is darker and smoother everywhere; water gathers in low, dark places and lies flat.
                    float2 w = i.world.xz / _PuddleSize; half level = Noise(w) * 0.65 + Noise(w * 2.7 + 7) * 0.35 - Luminance(photo.rgb) * 0.25;
                    sheet = smoothstep(0.49, 0.57, level) * smoothstep(0.7, 0.95, n.y) * _Wetness; half damp = _Wetness * smoothstep(0.25, 0.5, level);
                    photo.rgb *= lerp(1, 0.55, max(damp * 0.7, sheet)); bump = 1 - sheet * 0.95;
                    rough = lerp(lerp(rough, rough * 0.65, damp), 0.04, sheet * (1 - _Off_RoughnessMap));
                #endif
                half3 bumped = Bumped(uv, n, t, b, bump);
                #if defined(_PROJECTED)
                    float4 q = mul(_ProjectorMatrix, float4(i.world, 1)); float2 m = q.xy / max(q.w, 1e-4) * 0.5 + 0.5;
                    half inside = q.w > 0 && all(m > 0) && all(m < 1) && dot(n, _ProjectorForward.xyz) < 0; half4 mural = SAMPLE_TEXTURE2D(_Mural, sampler_Mural, m);
                    photo.rgb = lerp(photo.rgb, mural.rgb * (0.55 + photo.rgb), mural.a * inside * (1 - _Off_CameraProjection)); // the stone stays visible through the paint
                #endif
                if (_Off_TextureMapping > 0.5) { float2 k = floor(uv * 4); photo.rgb = lerp(half3(0.15, 0.2, 0.5), half3(0.9, 0.85, 0.6), fmod(abs(k.x + k.y), 2)); }

                InputData d = (InputData)0; d.positionWS = i.world; d.positionCS = i.position; d.normalWS = bumped; d.viewDirectionWS = view; d.shadowCoord = TransformWorldToShadowCoord(i.world);
                d.fogCoord = i.fog; d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.position); d.shadowMask = 1;
                half3 sky = lerp(SampleSH(bumped), half3(0.3, 0.3, 0.3), _Off_Hdri);
                #if defined(LIGHTMAP_ON)
                    d.bakedGI = lerp(SampleLightmap(i.lightmapUv, 0, bumped), sky, _Off_LightBaking);
                #else
                    d.bakedGI = sky;
                #endif
                SurfaceData s = (SurfaceData)0; s.albedo = photo.rgb; s.metallic = _Metal * arm.b; s.smoothness = 1 - rough; s.occlusion = lerp(arm.r, 1, sheet); s.emission = _Emission.rgb; s.alpha = 1;
                half4 color = UniversalFragmentPBR(d, s);

                #if defined(_TRANSLUCENT)
                    // The shadow is looked up a little closer to the light, or a leaf would shade its own back.
                    Light sun = GetMainLight(TransformWorldToShadowCoord(i.world + _MainLightPosition.xyz * 0.2));
                    half behind = saturate(dot(-bumped, sun.direction)) * 0.7 + pow(saturate(dot(view, -normalize(sun.direction + bumped * 0.3))), 4);
                    color.rgb += photo.rgb * _Through.rgb * sun.color * (behind * sun.shadowAttenuation * (1 - _Off_Translucency));
                #endif
                #if defined(_SCREEN_REFLECTION)
                    half3 mirrored = reflect(-view, bumped); half4 found = Trace(i.world + n * 0.02, mirrored); found.a *= saturate(1.6 - rough * 3);
                    BRDFData brdf; half alpha = 1; InitializeBRDFData(s.albedo, s.metallic, s.specular, s.smoothness, alpha, brdf); half3 probe = GlossyEnvironmentReflection(mirrored, i.world, brdf.perceptualRoughness, s.occlusion, d.normalizedScreenSpaceUV);
                    color.rgb += (found.rgb - probe) * EnvironmentBRDFSpecular(brdf, Pow4(1 - saturate(dot(bumped, view)))) * found.a;
                #endif
                return half4(MixFog(color.rgb, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            Varyings ShadowVert(Attributes i)
            {
                Varyings o = Vert(i);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 l = normalize(_LightPosition - o.world);
                #else
                    float3 l = _LightDirection;
                #endif
                o.position = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.world, o.normal, l))); return o;
            }
            half4 ShadowFrag(Varyings i):SV_Target { Cut(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a, i.position); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            half4 DepthFrag(Varyings i):SV_Target { Cut(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a, i.position); return i.position.z; }
            ENDHLSL
        }

        Pass
        {
            // Ambient occlusion reads these normals. The flat ones: bumped normals would draw dark outlines around every stone.
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment NormalFrag
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            half4 NormalFrag(Varyings i, bool front:SV_IsFrontFace):SV_Target { Cut(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a, i.position); return half4(NormalizeNormalPerPixel(i.normal) * (front ? 1 : -1), 0); }
            ENDHLSL
        }

        Pass
        {
            // Colour for light baking.
            Name "Meta" Tags { "LightMode"="Meta" } Cull Off
            HLSLPROGRAM
            #pragma vertex MetaVert
            #pragma fragment MetaFrag
            #pragma shader_feature_local _WORLD_UV
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            struct MetaIn { float4 position:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float2 uv1:TEXCOORD1; float2 uv2:TEXCOORD2; };
            Varyings MetaVert(MetaIn i)
            {
                Varyings o = (Varyings)0; o.world = TransformObjectToWorld(i.position.xyz); o.normal = TransformObjectToWorldNormal(i.normal); o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.position = UnityMetaVertexPosition(i.position.xyz, i.uv1, i.uv2); return o;
            }
            half4 MetaFrag(Varyings i):SV_Target
            {
                float2 uv; half3 t, b; Mapping(i, normalize(i.normal), uv, t, b);
                MetaInput m = (MetaInput)0; m.Albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb; m.Emission = _Emission.rgb; return UnityMetaFragment(m);
            }
            ENDHLSL
        }
    }
}
