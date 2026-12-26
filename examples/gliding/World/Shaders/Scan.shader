// Photo-scanned objects (rocks, logs, crates, stumps): colour + normal map, same light and fog as the world.
Shader "Example/World/Scan"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Color", 2D) = "white" {}
        [NoScaleOffset] [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _Bright ("Brightness", Range(0.5,3)) = 1.5
        _Waterline ("Wet line (object y)", Float) = -100
        _Grey ("Neutralise colour", Range(0,1)) = 0
        _Moss ("Moss on top side", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "ExampleWorld.hlsl"
        // Outside UnityPerMaterial because bank rocks are drawn with GPU instancing.
        half _Bright, _Grey, _Moss; float _Waterline;
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        struct A { float4 pos:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; half3 n:TEXCOORD1; half3 t:TEXCOORD2; half3 b:TEXCOORD3; float2 uv:TEXCOORD4; half2 extra:TEXCOORD5; };
            V vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i); V o;
                o.ws = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.t = TransformObjectToWorldDir(i.t.xyz);
                o.b = cross(o.n, o.t) * (i.t.w * GetOddNegativeScale());
                o.uv = i.uv;
                o.extra = half2(SluFogAmount(o.ws), i.pos.y - _Waterline);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half3 bump = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv));
                half3 n = normalize(bump.x * i.t + bump.y * i.b + bump.z * i.n);
                half3 al = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;
                half grain = dot(al, half3(0.3, 0.59, 0.11));
                al = lerp(al, grain.xxx, _Grey) * _Bright;
                // Moss covers the upward-facing side, following the grain of the texture.
                half patchy = SAMPLE_TEXTURE2D(_SluNoise, sampler_SluNoise, i.ws.xz * 0.23).b;
                half moss = smoothstep(0.35, 0.75, n.y + (patchy - 0.5) * 1.3) * _Moss;
                al = lerp(al, half3(0.13, 0.22, 0.035) * (0.55 + grain * 5), moss);
                half wet = smoothstep(0.24, 0.02, i.extra.y);
                al *= 1 - wet * 0.4;
                half3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                half sh = SluShadow(i.ws);
                half lit = SluRamp(n) * lerp(0.4, 1, sh);
                half3 col = SluShadeTwoTone(al, lit);
                // Sky light from above so the shaded side stays readable.
                col += al * _SluSkyMid.rgb * saturate(n.y * 0.5 + 0.5) * 0.22;
                half spec = pow(saturate(dot(n, normalize(v + _MainLightPosition.xyz))), lerp(24, 80, wet)) * lerp(0.06, 0.6, wet);
                col += _SluLight.rgb * spec * sh;
                return half4(SluFogApply(col, i.extra.x, i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Shadow" Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            float4 vs(A i):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                return SluShadowPos(TransformObjectToWorld(i.pos.xyz), TransformObjectToWorldNormal(i.n));
            }
            half4 fs():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
