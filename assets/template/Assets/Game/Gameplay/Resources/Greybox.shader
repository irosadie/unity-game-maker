Shader "Game/Greybox"
{
    Properties { _BaseColor ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _BaseColor; CBUFFER_END
            struct A { float4 pos:POSITION; float3 n:NORMAL; };
            struct V { float4 pos:SV_POSITION; half3 n:TEXCOORD0; half fog:TEXCOORD1; };
            V vert(A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.n = TransformObjectToWorldNormal(i.n); o.fog = ComputeFogFactor(o.pos.z); return o; }
            half4 frag(V i):SV_Target
            {
                half lit = dot(normalize(i.n), normalize(half3(0.4, 0.8, -0.3))) * 0.5 + 0.5;
                return half4(MixFog(_BaseColor.rgb * lerp(half3(0.45, 0.45, 0.6), 1, lit), i.fog), 1);
            }
            ENDHLSL
        }
    }
}
