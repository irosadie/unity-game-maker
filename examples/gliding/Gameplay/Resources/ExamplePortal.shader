// Portal swirl inside a turbo ring: two layers of spiral arms with a glowing rim.
Shader "Example/Portal"
{
    Properties
    {
        _Inner ("Centre colour", Color) = (0.3,0.02,0.75,1)
        _Outer ("Edge colour", Color) = (0.0,0.45,0.9,1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Inner, _Outer;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float r = length(p);
                clip(1 - r);
                float a = atan2(p.y, p.x), t = _Time.y;
                float arms = pow(saturate(sin(a * 5 + r * 13 - t * 7) * 0.5 + 0.5), 3);
                float fine = pow(saturate(sin(a * 9 - r * 22 - t * 4) * 0.5 + 0.5), 6);
                float rim = exp(-(r - 0.93) * (r - 0.93) * 220);
                half3 col = lerp(_Inner.rgb, _Outer.rgb, r) * (0.3 + arms * 1.1) + fine * half3(0.3, 0.5, 0.8) + rim * half3(0.2, 0.7, 1) + exp(-r * r * 18) * 0.8;
                return half4(col, saturate(0.6 + arms * 0.4 + rim) * smoothstep(1, 0.96, r));
            }
            ENDHLSL
        }
    }
}
