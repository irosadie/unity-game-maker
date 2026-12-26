// Ground: 4 color layers from the terrain's blend map. Only 5 textures so it is safe on GLES3 (limit 16) and light on cheap phones.
Shader "Example/Ground"
{
    Properties
    {
        [HideInInspector] _Control("Blend", 2D) = "red" {}
        [HideInInspector] _Splat0("L0", 2D) = "grey" {} [HideInInspector] _Splat1("L1", 2D) = "grey" {}
        [HideInInspector] _Splat2("L2", 2D) = "grey" {} [HideInInspector] _Splat3("L3", 2D) = "grey" {}
        _T0("Color 0", Color) = (1,1,1,1) _T1("Color 1", Color) = (1,1,1,1) _T2("Color 2", Color) = (1,1,1,1) _T3("Color 3", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry-100" "TerrainCompatible"="True" }
        HLSLINCLUDE
        #include "ExampleCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Control_ST, _Control_TexelSize, _Splat0_ST, _Splat1_ST, _Splat2_ST, _Splat3_ST; half4 _T0, _T1, _T2, _T3;
        CBUFFER_END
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
            TEXTURE2D(_Control); SAMPLER(sampler_Control); TEXTURE2D(_Splat0); SAMPLER(sampler_Splat0);
            TEXTURE2D(_Splat1); TEXTURE2D(_Splat2); TEXTURE2D(_Splat3);
            struct A { float4 v : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; float2 uv : TEXCOORD2; half fog : TEXCOORD3; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.v.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.fog = ComputeFogFactor(o.p.z); return o;
            }
            half4 frag(V i) : SV_Target
            {
                half4 w = SAMPLE_TEXTURE2D(_Control, sampler_Control, (i.uv * (_Control_TexelSize.zw - 1) + .5) * _Control_TexelSize.xy); w /= max(dot(w, 1), .001);
                half3 c = SAMPLE_TEXTURE2D(_Splat0, sampler_Splat0, i.uv * _Splat0_ST.xy).rgb * _T0.rgb * w.r + SAMPLE_TEXTURE2D(_Splat1, sampler_Splat0, i.uv * _Splat1_ST.xy).rgb * _T1.rgb * w.g
                        + SAMPLE_TEXTURE2D(_Splat2, sampler_Splat0, i.uv * _Splat2_ST.xy).rgb * _T2.rgb * w.b + SAMPLE_TEXTURE2D(_Splat3, sampler_Splat0, i.uv * _Splat3_ST.xy).rgb * _T3.rgb * w.a;
                c *= .82 + .36 * ExampleNoise(i.ws.xz * .045); c *= lerp(1, .62, _ExampleWet);
                return ExampleShade(i.ws, normalize(i.n), c, 0, lerp(.04, .42, _ExampleWet), 0, i.fog);
            }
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
