// Water in the air, from the sheets baked by ArtSource/splash.py: red and green hold the way the surface faces, blue how
// much is clear liquid (the rest is fine white spray), alpha the cover. Liquid mirrors the sky at its edges and lets the
// view through elsewhere; the particle colour is the colour of the water itself.
Shader "Antar/Splash"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Splash sheet", 2D) = "white" {}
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; half4 color : TEXCOORD0; float2 uv : TEXCOORD1; half2 fogNear : TEXCOORD2;
                float3 toCamera : TEXCOORD3; half3 light : TEXCOORD4; half3 sky : TEXCOORD5;
            };

            Varyings Vertex(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                // Sorted a little nearer than it is, or the flat picture would be cut off in a line where it meets the ground.
                float4 nearer = TransformWorldToHClip(positionWS + normalize(_WorldSpaceCameraPos - positionWS) * 0.6);
                o.positionCS.z = nearer.z / nearer.w * o.positionCS.w;
                o.color = v.color;
                o.uv = v.uv;
                o.toCamera = _WorldSpaceCameraPos - positionWS;
                // Nothing should fill the screen when it flies past the camera.
                o.fogNear = half2(ComputeFogFactor(TransformWorldToHClip(positionWS).z), saturate((length(o.toCamera) - 1.2) / 2));
                half3 above = SampleSH(half3(0, 1, 0));
                o.light = clamp(above * 0.75 + GetMainLight().color * 0.35 + unity_FogColor.rgb * 0.25, 0.4, 1.05);
                o.sky = max(unity_FogColor.rgb * 1.15, above);
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                half4 water = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half2 facing = water.rg * 2 - 1;

                // Which way the picture lies in the world, however the particle was turned or mirrored.
                float3 px = ddx(i.toCamera), py = ddy(i.toCamera);
                float2 ux = ddx(i.uv), uy = ddy(i.uv);
                float turned = ux.x * uy.y - uy.x * ux.y < 0 ? 1 : -1;
                float3 right = normalize((px * uy.y - py * ux.y) * turned + float3(0, 1e-9, 0));
                float3 up = normalize((py * ux.x - px * uy.x) * turned + float3(0, 1e-9, 0));
                half3 view = normalize(i.toCamera);
                half3 normal = normalize(right * facing.x + up * facing.y + view * sqrt(saturate(1 - dot(facing, facing)) + 0.01));

                half edge = 1 - saturate(dot(normal, view));
                half mirror = 0.05 + 0.95 * edge * edge * edge;
                half3 seen = lerp(i.light * i.color.rgb * 0.7, i.sky, smoothstep(-0.25, 0.45, reflect(-view, normal).y));
                Light sun = GetMainLight();
                half glint = pow(saturate(dot(normal, normalize(sun.direction + view))), 48);

                half3 liquid = lerp(i.light * i.color.rgb * (0.8 + 0.3 * normal.y), seen, mirror) + sun.color * glint * 0.6;
                half3 spray = i.light * lerp(i.color.rgb, 1, 0.35);
                half cover = lerp(1, saturate(0.5 + mirror * 0.6 + glint), water.b);
                half3 color = MixFog(lerp(spray, liquid, water.b), i.fogNear.x);
                return half4(color, water.a * cover * i.color.a * i.fogNear.y);
            }
            ENDHLSL
        }
    }
}
