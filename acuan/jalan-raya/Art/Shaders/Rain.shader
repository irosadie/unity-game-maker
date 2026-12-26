// Falling rain: thin streaks whose shape comes from the UVs, so no texture is needed.
Shader "Antar/Rain"
{
    Properties
    {
        _Color("Colour", Color) = (0.75, 0.82, 0.9, 0.35)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            float _RainShelter;
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : TEXCOORD0; float2 uv : TEXCOORD1; half2 fog : TEXCOORD2; };
            Varyings Vertex(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color * _Color;
                o.uv = v.uv;
                o.fog = half2(ComputeFogFactor(o.positionCS.z), saturate((o.positionCS.w - _RainShelter) * 2 + 1 - step(0.01, _RainShelter)));
                return o;
            }
            half4 Fragment(Varyings i) : SV_Target
            {
                half across = saturate(1 - abs(i.uv.x * 2 - 1));
                half along = saturate(1 - abs(i.uv.y * 2 - 1));
                return half4(MixFog(i.color.rgb, i.fog.x), i.color.a * across * sqrt(along) * i.fog.y);
            }
            ENDHLSL
        }
    }
}
