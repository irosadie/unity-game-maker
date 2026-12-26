// Air di lensa: tetes membiaskan pemandangan di belakangnya, embun mengaburkannya, lelehan meninggalkan jejak.
Shader "Acuan/Fx/LensWater"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Overlay+1" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            // pos.xy = sudut quad (NDC), uv = koordinat bercak, a = (jarak dari pusat dalam uv layar, benih, pekat)
            // b = (jenis: 0 embun / 1 tetes / 2 lelehan, kekasaran tepi, penguapan), c = (arah tegak layar, setengah lebar uv)
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 a:TEXCOORD1; float4 b:TEXCOORD2; float4 c:TEXCOORD3; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 a:TEXCOORD1; float4 b:TEXCOORD2; float4 c:TEXCOORD3; };

            V vert(A i)
            {
                V o;
                o.pos = float4(i.pos.x, i.pos.y * _ProjectionParams.x, UNITY_NEAR_CLIP_VALUE, 1);
                o.uv = i.uv; o.a = i.a; o.b = i.b; o.c = i.c;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(c), Hash(c + float2(1, 0)), f.x), lerp(Hash(c + float2(0, 1)), Hash(c + 1), f.x), f.y);
            }

            // pemandangan di luar fokus: delapan titik melingkar, jari-jari dalam bagian dari tinggi layar
            half3 Blur(float2 uv, float radius)
            {
                float2 r = float2(radius * _ScreenParams.y / _ScreenParams.x, radius);
                float2 d = r * 0.707;
                return (SampleSceneColor(uv + float2(r.x, 0)) + SampleSceneColor(uv - float2(r.x, 0))
                      + SampleSceneColor(uv + float2(0, r.y)) + SampleSceneColor(uv - float2(0, r.y))
                      + SampleSceneColor(uv + d * 0.5) + SampleSceneColor(uv - d * 0.5)
                      + SampleSceneColor(uv + float2(d.x, -d.y)) + SampleSceneColor(uv - float2(d.x, -d.y))) * 0.125;
            }

            half4 frag(V i):SV_Target
            {
                float2 suv = GetNormalizedScreenSpaceUV(i.pos);
                float2 p = i.uv, off = i.a.xy, sp = i.c.xy;
                float seed = i.a.z * 6.283, fade = i.a.w;

                if (i.b.x > 1.5) // lelehan: alur berkelok yang menipis ke atas
                {
                    float x = p.x - 0.17 * sin(suv.y * 31 + seed) - 0.08 * sin(suv.y * 83 + seed * 3); // lekuknya menempel di kaca, tidak ikut memanjang
                    float t = saturate(p.y * 0.5 + 0.5);
                    float d = abs(x) / lerp(0.95, 0.35, t);
                    float mask = (1 - smoothstep(0.7, 1.0, d)) * (1 - smoothstep(0.65, 1.0, t)) * (0.75 + 0.6 * Noise(float2(seed, p.y * 9)));
                    half3 col = Blur(suv - float2(x * i.c.z * 3.5, 0.012), 0.003);
                    col *= 1.1 - 0.45 * smoothstep(0.35, 0.95, d);                        // tepi alur gelap, tengahnya terang
                    col += 0.3 * smoothstep(0.3, 0.0, abs(x + 0.28)) + 0.14 * smoothstep(0.18, 0.0, abs(x - 0.45));
                    float a = saturate(mask) * fade * 0.95;
                    return half4(col * a, a);
                }

                // tepi: makin kasar makin penyok, tidak pernah melewati lingkaran satuan
                float ang = atan2(p.y, p.x);
                float wob = 0.5 * sin(ang * 2 + seed) + 0.3 * sin(ang * 3 - seed * 2.3) + 0.2 * sin(ang * 5 + seed * 4.1);
                float r = length(p) * (1 + i.b.y * (1 + wob));

                if (i.b.x < 0.5) // embun: lapisan air tipis di kaca, pemandangan jadi kabur dan bergelombang
                {
                    float2 w = p * 2.3 + seed;
                    float n = Noise(w), n2 = Noise(p * 6 + seed * 2);
                    float mask = smoothstep(0.0, 0.85, (1 - r) * 1.7 + (n - 0.5) * 1.1 + (n2 - 0.5) * 0.4 - i.b.z * 0.9);
                    mask *= 1 - smoothstep(1.05, 1.28, max(abs(p.x), abs(p.y)));
                    float2 ripple = float2(Noise(w * 1.7 + 11) - 0.5, Noise(w * 1.7 + 29) - 0.5) * 0.035;
                    half3 col = Blur(suv + ripple, 0.017);
                    col = lerp(col, half3(0.82, 0.88, 0.92), 0.03 + 0.09 * n2);           // sedikit keruh, bukan asap
                    float edge = mask * (1 - mask) * 4;                                    // pinggiran air menangkap cahaya
                    col *= 1 + edge * (0.2 * step(ripple.y, 0) - 0.12);
                    // butir embun kecil di dalam lapisan: tiap butir punya sisi gelap di atas dan terang di bawah
                    float2 g = p * 7 + seed, cell = floor(g);
                    float2 q = frac(g) - 0.5 - (float2(Hash(cell + 3), Hash(cell + 7)) - 0.5) * 0.45;
                    float size = 0.1 + 0.18 * Hash(cell + 13);
                    float bead = step(0.6, Hash(cell)) * smoothstep(size, size * 0.6, length(q));
                    float up = q.y / size;
                    col = lerp(col, col * (1.1 - 0.14 * up) + 0.09 * saturate(-up), bead);
                    float a = saturate(mask + bead * mask) * fade * 0.96;
                    return half4(col * a, a);
                }

                float inside = 1 - smoothstep(0.84, 1.0, r);
                float shade = (1 - inside) * smoothstep(1.3, 0.95, r) * saturate(-sp.y) * 0.22 * fade;
                float2 uv = suv - off * (1.7 + 1.5 * r * r);
                float2 px = abs(off) * 0.12;
                half3 col = (SampleSceneColor(uv) * 2 + SampleSceneColor(uv + px) + SampleSceneColor(uv - px)) * 0.25;
                float rim = smoothstep(0.5, 0.98, r);
                col *= 1.12 - rim * (0.5 + 0.28 * sp.y);                                   // tepi gelap, lebih pekat di atas
                col += rim * smoothstep(0.0, -0.75, sp.y) * (0.16 + col * 0.45);           // cahaya terkumpul di bawah
                col += smoothstep(0.2, 0.04, length((sp - float2(-0.24, 0.34)) * float2(1, 1.6))) * 0.9;
                col += smoothstep(0.1, 0.02, length(sp - float2(0.22, -0.38))) * 0.35;
                float a = inside * fade * 0.96;
                return half4(col * a, a + shade * (1 - a));
            }
            ENDHLSL
        }
    }
}
