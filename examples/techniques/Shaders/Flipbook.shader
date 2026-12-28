// Plays a sheet of pictures (left to right, top to bottom) on a card that turns to the camera. Two neighbouring pictures are mixed, so it stays smooth at a low picture count.
Shader "Example/Flipbook"
{
    Properties { [NoScaleOffset] _Sheet ("Sheet", 2D) = "black" {} _Grid ("Columns, rows", Vector) = (6,6,0,0) _Rate ("Pictures per second", Float) = 18 [HDR] _Tint ("Glow", Color) = (3,2,1,1) _Start ("Start offset", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Sheet); SAMPLER(sampler_Sheet); float _Off_SpriteAnimation;
            CBUFFER_START(UnityPerMaterial) float4 _Grid; float _Rate, _Start; half4 _Tint; CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; }; struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(A i)
            {
                V o; float3 root = TransformObjectToWorld(float3(0,0,0)), right = normalize(float3(UNITY_MATRIX_V[0].x, 0, UNITY_MATRIX_V[0].z)); // stays upright
                float2 size = float2(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21));
                o.pos = TransformWorldToHClip(root + right * i.pos.x * size.x + float3(0, (i.pos.y + 0.5) * size.y, 0)); o.uv = i.uv; return o;
            }
            half4 Cell(float2 uv, float n) { n = fmod(n, _Grid.x * _Grid.y); float2 c = float2(fmod(n, _Grid.x), _Grid.y - 1 - floor(n / _Grid.x)); return SAMPLE_TEXTURE2D(_Sheet, sampler_Sheet, (c + clamp(uv, 0.02, 0.98)) / _Grid.xy); }
            half4 frag(V i):SV_Target
            {
                float t = _Off_SpriteAnimation > 0.5 ? 0 : _Time.y * _Rate + _Start; half4 c = lerp(Cell(i.uv, floor(t)), Cell(i.uv, floor(t) + 1), frac(t));
                return half4(c.rgb * _Tint.rgb * c.a, c.a * 0.6);
            }
            ENDHLSL
        }
    }
}
