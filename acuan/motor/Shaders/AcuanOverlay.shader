// Rute GPS, penanda, dan lampu: warna vertex x _BaseColor, tanpa cahaya.
Shader "Acuan/Overlay"
{
    Properties { _BaseColor("Warna", Color) = (1,1,1,1) _Scroll("Laju garis", Float) = 0 _Offset("Offset", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset [_Offset], [_Offset]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _BaseColor; float _Scroll; float _Offset; CBUFFER_END
            struct A { float4 v : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; half fog : TEXCOORD1; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.v.xyz); o.c = i.c; o.uv = i.uv; o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 frag(V i) : SV_Target
            {
                half4 c = i.c * _BaseColor;
                if (_Scroll != 0) { float w = frac((i.uv.y - abs(i.uv.x) * .9) * .22 - _Time.y * _Scroll); c.a *= .5 + .5 * smoothstep(.30, .36, w) * smoothstep(.80, .74, w); c.a *= smoothstep(1, .9, abs(i.uv.x)); }
                c.rgb = MixFog(c.rgb, lerp(1, i.fog, .5)); return c;
            }
            ENDHLSL
        }
    }
}
