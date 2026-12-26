// Distant mountain layers. Vertex colour: rgb = colour, a = how much it dissolves into the horizon.
Shader "Example/World/Backdrop"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+30" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "ExampleWorld.hlsl"
            struct A { float4 pos:POSITION; half4 c:COLOR; };
            struct V { float4 pos:SV_POSITION; half4 c:COLOR; float3 d:TEXCOORD0; };
            V vert(A i) { V o; float3 ws = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(ws); o.d = ws - _WorldSpaceCameraPos; o.c = half4(i.c.rgb * i.c.rgb * _SluLight.rgb, i.c.a); return o; }
            half4 frag(V i):SV_Target { return half4(lerp(i.c.rgb, SluHorizon(i.d), i.c.a), 1); }
            ENDHLSL
        }
    }
}
