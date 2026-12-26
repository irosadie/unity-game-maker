// Rain streaks: a fixed mesh around the camera, moved entirely on the GPU.
Shader "Example/Rain"
{
    Properties { _Amount("Amount", Range(0,1)) = 0 _Wind("Wind", Vector) = (0,0,0,0) _Color("Color", Color) = (.8,.86,.92,.32) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+50" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half _Amount; float4 _Wind; half4 _Color; CBUFFER_END
            struct A { float4 v : POSITION; float4 seed : TEXCOORD0; }; // v = random point 0..1; seed.x side, seed.y end, seed.z speed, seed.w threshold
            struct V { float4 p : SV_POSITION; half4 c : COLOR; };
            V vert(A i)
            {
                V o; const float3 box = float3(26, 16, 26);
                float3 vel = float3(_Wind.x, -15 - i.seed.z * 6, _Wind.z);
                float3 cam = _WorldSpaceCameraPos;
                float3 q = i.v.xyz * box + vel * _Time.y;
                q = cam + (frac((q - cam) / box) - .5) * box;
                float3 dir = normalize(vel), side = normalize(cross(dir, q - cam + .001));
                float dist = length(q - cam);
                q += dir * i.seed.y * .55 + side * (i.seed.x - .5) * (.007 + dist * .0011);
                o.p = TransformWorldToHClip(q);
                if (i.seed.w > _Amount) o.p = float4(2, 2, 2, 1);
                o.c = _Color; o.c.a *= saturate((dist - .6) * .7) * saturate(1.6 - dist / 11) * (1 - i.seed.y * .6);
                return o;
            }
            half4 frag(V i) : SV_Target { return i.c; }
            ENDHLSL
        }
    }
}
