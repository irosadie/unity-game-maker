// Sky: a blend of two panoramas (clear and overcast) with colors, so a storm can arrive gradually.
Shader "Example/Sky"
{
    Properties { _A("Clear", 2D) = "gray" {} _B("Overcast", 2D) = "gray" {} _Mix("Blend", Range(0,1)) = 0 _TintA("Color A", Color) = (1,1,1,1) _TintB("Color B", Color) = (1,1,1,1) _Rot("Rotation", Float) = 0 _Horizon("Horizon", Color) = (.7,.8,.85,1) _Flash("Lightning", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_A); SAMPLER(sampler_A); TEXTURE2D(_B); SAMPLER(sampler_B);
            float _Mix, _Rot, _Flash; half4 _TintA, _TintB, _Horizon;
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 v : POSITION) { V o; o.p = TransformObjectToHClip(v.xyz); o.d = v.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float2 uv = float2(atan2(d.x, d.z) / 6.2831853 + .5 + _Rot, asin(clamp(d.y, -1, 1)) / 3.1415927 + .5);
                uv.y = max(uv.y, .503);
                half3 a = SAMPLE_TEXTURE2D_LOD(_A, sampler_A, uv, 0).rgb * _TintA.rgb, b = SAMPLE_TEXTURE2D_LOD(_B, sampler_B, uv, 0).rgb * _TintB.rgb;
                half3 c = lerp(a, b, _Mix) + _Flash * half3(.7, .8, 1);
                c = lerp(_Horizon.rgb, c, smoothstep(-.01, .16, d.y));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
