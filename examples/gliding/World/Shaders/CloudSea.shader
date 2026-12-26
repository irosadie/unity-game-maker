// Sea of clouds: a wavy surface whose edges dissolve into the land.
Shader "Example/World/CloudSea"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "ExampleWorld.hlsl"
            half4 _SluCloudLit, _SluCloudShade;
            struct A { float4 pos:POSITION; half4 c:COLOR; };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; half a:TEXCOORD1; half h:TEXCOORD2; half fog:TEXCOORD3; };
            half H(float2 p, float t) { return SAMPLE_TEXTURE2D_LOD(_SluNoise, sampler_SluNoise, p * 0.0021 + t * 0.0016, 0).b * 0.7 + SAMPLE_TEXTURE2D_LOD(_SluNoise, sampler_SluNoise, p * 0.0064 - t * 0.0022, 0).b * 0.3; }
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.h = H(o.ws.xz, _SluWind.w); o.ws.y += (o.h - 0.5) * 34 * i.c.r;
                o.a = i.c.a; o.pos = TransformWorldToHClip(o.ws); o.fog = SluFogAmount(o.ws); return o;
            }
            half4 frag(V i):SV_Target
            {
                float t = _SluWind.w; float2 p = i.ws.xz;
                half a = SAMPLE_TEXTURE2D(_SluNoise, sampler_SluNoise, p * 0.0064 - t * 0.0022).b;
                half b = SAMPLE_TEXTURE2D(_SluNoise, sampler_SluNoise, p * 0.0064 - t * 0.0022 + _SluSun.xz * 0.03).b;
                half c = SAMPLE_TEXTURE2D(_SluNoise, sampler_SluNoise, p * 0.021 + t * 0.003).b;
                half lit = saturate(0.35 + (a - b) * 2.4 + (i.h - 0.5) * 1.5 + (c - 0.5) * 0.35);
                half3 col = lerp(_SluCloudShade.rgb, _SluCloudLit.rgb, lit);
                half al = saturate(i.a * (0.75 + c * 0.6 + a * 0.4) * 1.15 - 0.1);
                clip(al - 0.02);
                return half4(SluFogApply(col, i.fog, i.ws), al);
            }
            ENDHLSL
        }
    }
}
