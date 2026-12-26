// Langit bergradasi, matahari, gumpalan awan lukis di cakrawala, dan awan tinggi.
Shader "Acuan/World/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "AcuanWorld.hlsl"
            half4 _SluCloudLit, _SluCloudShade;
            float4 _SluCloud; // x = tutupan awan tinggi, y = tinggi gumpalan cakrawala, z = kecepatan, w = kuat
            struct V { float4 pos:SV_POSITION; float3 d:TEXCOORD0; };
            V vert(float4 p:POSITION) { V o; o.pos = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            half2 N(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_SluNoise, sampler_SluNoise, uv, 0).rb; }
            half4 frag(V i):SV_Target
            {
                float3 d = normalize(i.d);
                half3 c = SluSky(float3(d.x, max(d.y, 0), d.z));
                half sun = dot(d, _SluSun.xyz);
                half toSun = saturate(sun * 0.5 + 0.5); toSun *= toSun;
                float t = _SluWind.w * _SluCloud.z;
                // awan tinggi, terbentang tipis
                float2 p = d.xz / (max(d.y, 0) + 0.16);
                half2 a = N(p * 0.11 + t * 0.02), b = N(p * 0.37 - t * 0.03);
                half dens = a.x * 0.62 + b.y * 0.38;
                half hi = smoothstep(1 - _SluCloud.x, 1 - _SluCloud.x + 0.32, dens) * smoothstep(0.06, 0.3, d.y) * _SluCloud.w;
                half thick = smoothstep(1 - _SluCloud.x + 0.1, 1.25 - _SluCloud.x, dens);
                c += _SluGlow.rgb * smoothstep(_SluSun.w, _SluSun.w + 0.0012, sun) * 1.6 * (1 - hi * 0.8);
                c = lerp(c, lerp(_SluCloudLit.rgb, _SluCloudShade.rgb, thick * 0.75) + _SluGlow.rgb * toSun * 0.12, hi * 0.8);
                // gumpalan kumulus berlapis dekat cakrawala
                float az = atan2(d.x, d.z) * 0.1591549;
                for (int k = 0; k < 2; k++)
                {
                    float2 uv = float2(az * (k ? 9 : 6) + k * 0.37 + t * 0.006 * (k + 1), d.y * (k ? 2.0 : 1.35) + k * 0.41);
                    half2 n1 = N(uv), n2 = N(uv * 3.0 + 0.2), top = N(float2(az * (k ? 3 : 2) + k * 0.6, 0.31 + k * 0.4));
                    half edge = _SluCloud.y * (k ? 0.62 : 1.0) * (0.35 + 1.3 * top.x);
                    half f = (edge - d.y) * 7 + (n1.y - 0.5) * 1.05 + (n2.y - 0.5) * 0.42;
                    half m = smoothstep(0.0, 0.16, f) * smoothstep(-0.02, 0.05, d.y) * (1 - 0.85 * smoothstep(0.93, 0.992, sun));
                    half2 l = N(uv + float2(0.01, 0.034));
                    half lit = saturate((n1.y - l.y) * 2.6 + 0.42 + (d.y - edge * 0.55) * 4.0);
                    half3 cc = lerp(_SluCloudShade.rgb, _SluCloudLit.rgb, lit) + _SluGlow.rgb * toSun * 0.2 * lit;
                    cc = lerp(cc, SluHorizon(d), (k ? 0.18 : 0.42) + 0.4 * smoothstep(0.14, 0.0, d.y));
                    c = lerp(c, cc, m * _SluCloud.w);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
