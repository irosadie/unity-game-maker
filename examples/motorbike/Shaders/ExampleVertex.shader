// One material for every untextured vehicle and prop.
// Color in vertex color; uv1 = (metallic, smoothness, emission, paint mask: 1 = main paint, 0.5 = jacket).
Shader "Example/Vertex"
{
    Properties { _Paint("Main paint", Color) = (1,1,1,0) _Paint2("Second paint", Color) = (1,1,1,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "ExampleCommon.hlsl"
        CBUFFER_START(UnityPerMaterial) half4 _Paint; half4 _Paint2; CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ _EXAMPLE_MOTORBIKE_DETAIL
            #if defined(_EXAMPLE_MOTORBIKE_DETAIL)
            #include "ExampleMotorFinish.hlsl"
            #endif
            struct A {
                float4 v : POSITION; float3 n : NORMAL; half4 c : COLOR; half4 m : TEXCOORD1;
                #if defined(_EXAMPLE_MOTORBIKE_DETAIL)
                float3 detail : TEXCOORD2;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V {
                float4 p : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 m : TEXCOORD2; half4 c : COLOR; half fog : TEXCOORD3;
                #if defined(_EXAMPLE_MOTORBIKE_DETAIL)
                float3 motorPos : TEXCOORD4; float3 detail : TEXCOORD5;
                #endif
            };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                o.ws = TransformObjectToWorld(i.v.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n);
                half3 col = SRGBToLinear(i.c.rgb);
                half a = step(0.75, i.m.w), b = step(0.25, i.m.w) * (1 - a);
                half lum = saturate(dot(col, half3(.35, .5, .15)) * 3);
                col = lerp(col, _Paint.rgb, a * _Paint.a);
                col = lerp(col, _Paint2.rgb * lerp(.45, 1.1, lum), b * _Paint2.a);
                o.c = half4(col, i.c.a); o.m = i.m; o.fog = ComputeFogFactor(o.p.z);
                #if defined(_EXAMPLE_MOTORBIKE_DETAIL)
                o.motorPos = i.v.xyz; o.detail = i.detail;
                #endif
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                half up = saturate(i.n.y) * _ExampleWet;
                half3 e = i.c.rgb * i.m.z * (0.35 + _ExampleNight * 2.2);
                half3 color = i.c.rgb, normal = normalize(i.n);
                half smoothness = i.m.y;
                #if defined(_EXAMPLE_MOTORBIKE_DETAIL)
                float relief;
                MotorFinish(i.motorPos, i.detail, color, smoothness, relief);
                normal = MotorReliefNormal(i.ws, normal, relief);
                #endif
                return ExampleShade(i.ws, normal, color * (1 - .18 * _ExampleWet), i.m.x, lerp(smoothness, .92, up * .55), e, i.fog);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(float4 v : POSITION, float3 n : NORMAL) : SV_POSITION
            {
                float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.xyz), TransformObjectToWorldNormal(n), _LightDirection));
                return ApplyShadowClamping(p);
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 v : POSITION) : SV_POSITION { return TransformObjectToHClip(v.xyz); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
