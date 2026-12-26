using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Example.World.EditorTools
{
    /// <summary>Paints the world textures in code: leaf atlas, tiling noise and water ripple normals.</summary>
    static class AtlasPainter
    {
        const int N = 1024;
        static Vector4[] px; // rgb already multiplied by alpha
        static System.Random rnd;
        static float F(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        public static void Paint(string folder)
        {
            px = new Vector4[N * N]; rnd = new System.Random(7);
            Leaves(new Rect(0, 512, 512, 512)); Needles(new Rect(512, 512, 512, 512));
            Palm(new Rect(0, 256, 512, 256)); Fern(new Rect(512, 256, 512, 256));
            Banana(new Rect(0, 0, 256, 256)); Grass(new Rect(256, 0, 256, 256)); Vine(new Rect(512, 0, 128, 256));
            Leaf(new Vector2(704, 14), 90f, 100, 34, 1f, 0f, new Rect(640, 0, 128, 128)); Flowers(new Rect(640, 128, 128, 128));
            Bark(new RectInt(768, 0, 128, 256)); Solid(new RectInt(896, 0, 128, 256));
            Save(Dilate(), N, folder + "/Atlas.png", true, true);
            Noise(folder + "/Noise.png"); Ripple(folder + "/Ripple.png");
        }

        // ---------- leaves ----------
        static void Blend(int x, int y, Color c, float a)
        {
            if (a <= 0f || x < 0 || y < 0 || x >= N || y >= N) return;
            ref var p = ref px[y * N + x]; if (onlyInside) a *= p.w; p = new Vector4(c.r * a, c.g * a, c.b * a, a) + p * (1f - a);
        }

        /// <summary>One pointed leaf with a midrib, light and dark sides, and a brighter tip.</summary>
        static void Leaf(Vector2 root, float angle, float length, float width, float shade, float hue, Rect clip, float tip = 1.25f, float curve = 0f)
        {
            Vector2 d = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)), s = new Vector2(-d.y, d.x);
            float ext = length + width; Vector2 mid = root + d * length * .5f;
            for (int y = (int)Mathf.Max(clip.yMin + 6, mid.y - ext); y < Mathf.Min(clip.yMax - 6, mid.y + ext); y++)
                for (int x = (int)Mathf.Max(clip.xMin + 6, mid.x - ext); x < Mathf.Min(clip.xMax - 6, mid.x + ext); x++)
                {
                    Vector2 q = new Vector2(x + .5f, y + .5f) - root; float t = Vector2.Dot(q, d) / length; if (t < 0f || t > 1f) continue;
                    float e = Vector2.Dot(q, s) - curve * t * t * length;
                    float w = width * .5f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, .72f)), .8f) * (1f - .25f * t * tip * .5f);
                    float a = Mathf.Clamp01(w - Mathf.Abs(e) + .5f); if (a <= 0f) continue;
                    float v = shade * (.78f + .26f * t) * (e > 0f ? 1f : .86f);
                    v *= 1f + .1f * Mathf.Sin((t * length + Mathf.Abs(e) * 1.2f) * .55f) * Mathf.Clamp01(width / 26f);
                    if (width > 7f) v = Mathf.Lerp(v, shade * 1.12f, Mathf.Clamp01(1.4f - Mathf.Abs(e)) * .6f);
                    Blend(x, y, new Color(v * (.9f + hue), v * .97f, v * (.78f - hue * .6f)), a);
                }
        }

        static void Stroke(Vector2 a, Vector2 b, float w0, float w1, Color c, Rect clip)
        {
            Vector2 ab = b - a; float len2 = Mathf.Max(1f, ab.sqrMagnitude), m = Mathf.Max(w0, w1) + 1f;
            for (int y = (int)Mathf.Max(clip.yMin + 6, Mathf.Min(a.y, b.y) - m); y < Mathf.Min(clip.yMax - 6, Mathf.Max(a.y, b.y) + m); y++)
                for (int x = (int)Mathf.Max(clip.xMin + 6, Mathf.Min(a.x, b.x) - m); x < Mathf.Min(clip.xMax - 6, Mathf.Max(a.x, b.x) + m); x++)
                {
                    Vector2 p = new Vector2(x + .5f, y + .5f); float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    Blend(x, y, c, Mathf.Clamp01(Mathf.Lerp(w0, w1, t) * .5f - (p - a - ab * t).magnitude + .5f));
                }
        }

        static void Leaves(Rect r)
        {
            // From back (dark) to front (bright) so it looks layered and lush.
            const int Count = 210;
            for (int i = 0; i < Count; i++)
            {
                float t = i / (float)Count, rad = Mathf.Lerp(196f, 70f, t) * Mathf.Sqrt(F(0f, 1f)), a = F(0f, 360f);
                var c = r.center + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * rad;
                float outward = a + F(-55f, 55f); if (F(0f, 1f) < .3f) outward = F(20f, 160f);
                Leaf(c, outward, F(46f, 76f), F(20f, 31f), Mathf.Lerp(.42f, .98f, Mathf.Pow(t, .8f)) * F(.88f, 1.08f), F(-.05f, .09f), r, 1.3f, F(-.12f, .12f));
            }
        }
        static void Needles(Rect r)
        {
            for (int i = 0; i < 120; i++)
            {
                float t = i / 120f, a = F(0f, 6.28f), rad = Mathf.Lerp(190f, 90f, t) * Mathf.Sqrt(F(0f, 1f));
                var c = r.center + new Vector2(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad * .92f); float baseA = F(35f, 145f), sh = Mathf.Lerp(.42f, 1f, t) * F(.9f, 1.08f);
                for (int k = 0; k < 19; k++) Leaf(c, baseA + F(-85f, 85f), F(34f, 58f), F(4.2f, 6.5f), sh * F(.85f, 1.1f), F(-.05f, .05f), r);
            }
        }
        static void Palm(Rect r)
        {
            var root = new Vector2(r.xMin + 8, r.center.y);
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i < 62; i++)
            {
                float t = Mathf.Lerp(.05f, .985f, i / 61f), len = 122f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Lerp(.1f, .93f, t), .62f)), .7f);
                float ang = Mathf.Lerp(66f, 18f, t * t) + F(-4f, 4f); if (pass == 1) ang = -ang;
                Leaf(new Vector2(r.xMin + 8 + t * 494f, root.y), ang, len, 11.5f, (pass == 1 ? .82f : .96f) * F(.86f, 1.06f), F(-.04f, .08f), r);
            }
            Stroke(root, new Vector2(r.xMax - 14, r.center.y), 7f, 2f, new Color(.95f, .92f, .62f), r);
        }
        static void Fern(Rect r)
        {
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i < 34; i++)
            {
                float t = i / 33f, len = Mathf.Lerp(118f, 12f, Mathf.Pow(t, .85f)) * Mathf.Clamp01(.55f + t * 5f), ang = Mathf.Lerp(80f, 40f, t); if (pass == 1) ang = -ang;
                var at = new Vector2(r.xMin + 14 + t * 478f, r.center.y); var d = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                int m = Mathf.Max(3, (int)(len / 8f)); float sh = (pass == 1 ? .8f : .95f) * F(.9f, 1.06f);
                for (int k = 0; k < m; k++)
                {
                    float u = k / (float)m; var q = at + d * (len * u); float l = Mathf.Lerp(17f, 7f, u);
                    Leaf(q, ang + 48f, l, 7.5f, sh, .02f, r); Leaf(q, ang - 48f, l, 7.5f, sh * .92f, .02f, r);
                }
                Leaf(at, ang, len + 8f, 5f, sh, .03f, r);
            }
            Stroke(new Vector2(r.xMin + 8, r.center.y), new Vector2(r.xMax - 16, r.center.y), 6f, 2f, new Color(.72f, .66f, .4f), r);
        }
        static void Banana(Rect r)
        {
            var root = new Vector2(r.xMin + 8, r.center.y);
            Leaf(root, 0f, 238f, 150f, .92f, .02f, r, .8f);
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 26; i++) { float t = Mathf.Lerp(.06f, .92f, i / 25f); var a = root + Vector2.right * t * 238f; Stroke(a, a + new Vector2(34f, s * 74f), 2f, 1f, new Color(.62f, .72f, .5f), Masked(r)); }
            onlyInside = false;
            Stroke(root, new Vector2(r.xMax - 20, r.center.y), 7f, 2f, new Color(1f, .98f, .72f), r);
            // the tears typical of banana leaves
            for (int i = 0; i < 9; i++) { float t = F(.2f, .9f); int s = i % 2 == 0 ? 1 : -1; var a = root + new Vector2(t * 238f + 26f, s * 66f); Erase(a, a - new Vector2(16f, s * F(24f, 44f)), 6f, r); }
        }
        static Rect Masked(Rect r) { onlyInside = true; return r; }
        static bool onlyInside;
        static void Erase(Vector2 a, Vector2 b, float w, Rect r)
        {
            for (int y = (int)r.yMin; y < r.yMax; y++) for (int x = (int)r.xMin; x < r.xMax; x++)
            { Vector2 p = new Vector2(x, y), ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude); float k = Mathf.Clamp01((1f - t) * w - (p - a - ab * t).magnitude + .5f); px[y * N + x] *= 1f - k; }
        }
        static void Grass(Rect r)
        {
            for (int i = 0; i < 64; i++) { float t = i / 64f, x = F(.12f, .88f); Leaf(new Vector2(Mathf.Lerp(r.center.x, r.xMin + r.width * x, .8f), r.yMin + 7), 90f - (x - .5f) * F(30f, 78f), F(120f, 232f) * (1f - Mathf.Abs(x - .5f) * .7f), F(8f, 14f), Mathf.Lerp(.5f, 1f, t) * F(.9f, 1.05f), F(-.03f, .1f), r, 1f, F(-.2f, .2f)); }
        }
        static void Vine(Rect r)
        {
            float x = r.center.x;
            for (float y = r.yMax - 8; y > r.yMin + 10; y -= 3f) { float nx = r.center.x + Mathf.Sin(y * .045f) * 9f; Stroke(new Vector2(x, y + 3), new Vector2(nx, y), 5f, 5f, new Color(.55f, .5f, .34f), r); x = nx; }
            for (int i = 0; i < 46; i++) { float t = i / 45f, y = Mathf.Lerp(r.yMax - 14, r.yMin + 40, t); int s = i % 2 == 0 ? 1 : -1; Leaf(new Vector2(r.center.x + Mathf.Sin(y * .045f) * 9f, y), s > 0 ? F(-70f, -15f) : F(195f, 250f), F(24f, 46f) * (1f - t * .3f), F(13f, 19f), F(.62f, 1f), F(-.03f, .06f), r); }
        }
        static void Flowers(Rect r)
        {
            for (int i = 0; i < 26; i++) { var c = r.center + new Vector2(F(-42f, 42f), F(-42f, 42f)); float sh = Mathf.Lerp(.7f, 1.05f, i / 25f); for (int k = 0; k < 5; k++) Leaf(c, k * 72f + F(0f, 40f), 17f, 13f, sh, .1f, r, .4f); Stroke(c, c + Vector2.one * .1f, 6f, 6f, new Color(1f, .85f, .45f), r); }
        }
        static void Bark(RectInt r)
        {
            for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++)
            {
                float u = (x - r.xMin) / (float)r.width, v = (y - r.yMin) / (float)r.height;
                float n = Fbm(u * 9f, v * 3f, 9, 3, 3), m = Mathf.Abs(Fbm(u * 6f + 3f, v * 2f, 6, 2, 3) - .5f) * 2f;
                float s = .55f + .4f * n + .25f * Mathf.Clamp01(m * 2f); px[y * N + x] = new Vector4(s, s * .97f, s * .92f, 1f);
            }
        }
        static void Solid(RectInt r)
        {
            for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++)
            { float u = (x - r.xMin) / (float)r.width, v = (y - r.yMin) / (float)r.height, s = .68f + .26f * Fbm(u * 5f, v * 10f, 5, 10, 3); px[y * N + x] = new Vector4(s, s, s, 1f); }
        }

        /// <summary>Colour bleeds past the edge so mipmaps do not get dark lines.</summary>
        static Color[] Dilate()
        {
            var rgb = new Vector3[N * N]; var ok = new bool[N * N]; var o = new Color[N * N];
            for (int i = 0; i < px.Length; i++) if (px[i].w > .02f) { rgb[i] = new Vector3(px[i].x, px[i].y, px[i].z) / px[i].w; ok[i] = true; }
            for (int pass = 0; pass < 24; pass++)
            {
                var nk = (bool[])ok.Clone(); var nr = (Vector3[])rgb.Clone();
                for (int y = 1; y < N - 1; y++) for (int x = 1; x < N - 1; x++)
                {
                    int i = y * N + x; if (ok[i]) continue; Vector3 s = Vector3.zero; int c = 0;
                    if (ok[i - 1]) { s += rgb[i - 1]; c++; } if (ok[i + 1]) { s += rgb[i + 1]; c++; } if (ok[i - N]) { s += rgb[i - N]; c++; } if (ok[i + N]) { s += rgb[i + N]; c++; }
                    if (c > 0) { nr[i] = s / c; nk[i] = true; }
                }
                ok = nk; rgb = nr;
            }
            for (int i = 0; i < o.Length; i++) { var c = ok[i] ? rgb[i] : Vector3.one * .55f; o[i] = new Color(c.x, c.y, c.z, px[i].w); }
            return o;
        }

        // ---------- tiling noise ----------
        static float Hash(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        static int Mod(int a, int b) => ((a % b) + b) % b;
        static float Value(float x, float y, int px, int py)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y); float fx = x - ix, fy = y - iy; fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10); fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
            float A(int a, int b) => Hash(Mod(ix + a, px) + px * 31, Mod(iy + b, py) + py * 17);
            return Mathf.Lerp(Mathf.Lerp(A(0, 0), A(1, 0), fx), Mathf.Lerp(A(0, 1), A(1, 1), fx), fy);
        }
        static float Fbm(float x, float y, int px, int py, int oct)
        {
            float s = 0f, a = .5f, t = 0f; for (int o = 0; o < oct; o++) { s += Value(x, y, px, py) * a; t += a; a *= .5f; x *= 2; y *= 2; px *= 2; py *= 2; }
            return s / t;
        }
        static Vector2 Cells(float x, float y, int p, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y); float f1 = 9f, f2 = 9f;
            for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++)
            {
                int cx = Mod(ix + i, p) + seed, cy = Mod(iy + j, p) + seed; float dx = ix + i + Hash(cx, cy) - x, dy = iy + j + Hash(cx + 97, cy + 41) - y, d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) f2 = d;
            }
            return new Vector2(f1, f2);
        }
        static void Noise(string path)
        {
            const int S = 512; var o = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = x / (float)S, v = y / (float)S;
                float r = Mathf.Clamp01((Fbm(u * 4, v * 4, 4, 4, 5) - .5f) * 1.7f + .5f);
                float wx = u + (Fbm(u * 6, v * 6, 6, 6, 3) - .5f) * .1f, wy = v + (Fbm(u * 6 + 3, v * 6 + 1, 6, 6, 3) - .5f) * .1f;
                var c = Cells(wx * 9, wy * 9, 9, 3); var c2 = Cells(wx * 20, wy * 20, 20, 50);
                float lace = Mathf.Clamp01(1f - (c.y - c.x) * 3.4f) * .8f + Mathf.Clamp01(1f - (c2.y - c2.x) * 3f) * .45f; lace *= .35f + .9f * Fbm(u * 5 + 2, v * 5, 5, 5, 3);
                // cumulus clumps: stacked balls
                float b = 0f, am = .55f, tot = 0f; int f = 4; for (int k = 0; k < 4; k++) { b += (1f - Mathf.Clamp01(Cells(u * f, v * f, f, 11 + k * 7).x)) * am; tot += am; am *= .5f; f *= 2; }
                b = Mathf.Clamp01((b / tot - .52f) * 2.2f + .5f);
                float g = Fbm(u * 48, v * 48, 48, 48, 2);
                o[y * S + x] = new Color(r, Mathf.Clamp01(lace), b, g);
            }
            Save(o, S, path, false, false);
        }
        static readonly (int, int, float)[] Waves = { (1, 4, .5f), (-2, 5, .42f), (3, 6, .3f), (-1, 8, .24f), (5, 9, .17f), (-6, 11, .13f), (2, 14, .1f), (9, 15, .07f), (-10, 19, .05f) };
        static void Ripple(string path)
        {
            const int S = 256; var h = new float[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = x / (float)S, v = y / (float)S, wu = u + (Fbm(u * 3, v * 3, 3, 3, 3) - .5f) * .12f, wv = v + (Fbm(u * 3 + 1, v * 3 + 2, 3, 3, 3) - .5f) * .12f;
                // a sum of wind ripples with sharp crests and spread directions
                float s = 0f; foreach (var (kx, ky, am) in Waves) { float q = Mathf.Sin(6.28318f * (kx * wu + ky * wv) + kx * 1.7f + ky * 2.3f); s += (1f - Mathf.Pow(Mathf.Abs(Mathf.Sin(3.14159f * (kx * wu + ky * wv) + kx * 2.1f)), .8f)) * am * .7f + q * am * .3f; }
                h[y * S + x] = s + Fbm(u * 8, v * 8, 8, 8, 4) * .35f;
            }
            var o = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float dx = h[y * S + Mod(x + 1, S)] - h[y * S + Mod(x - 1, S)], dy = h[Mod(y + 1, S) * S + x] - h[Mod(y - 1, S) * S + x];
                o[y * S + x] = new Color(Mathf.Clamp01(.5f - dx * 3.2f), Mathf.Clamp01(.5f - dy * 3.2f), 1f, 1f);
            }
            Save(o, S, path, false, false);
        }

        static void Save(Color[] c, int size, string path, bool srgb, bool alphaTest)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false, !srgb); t.SetPixels(c); t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var im = (TextureImporter)AssetImporter.GetAtPath(path);
            im.sRGBTexture = srgb; im.mipmapEnabled = true; im.wrapMode = alphaTest ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; im.anisoLevel = alphaTest ? 1 : 4;
            im.mipMapsPreserveCoverage = alphaTest; im.alphaTestReferenceValue = .45f; im.alphaIsTransparency = false; im.alphaSource = TextureImporterAlphaSource.FromInput; im.maxTextureSize = 1024; im.textureCompression = alphaTest ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed; // sky gradients and ripples break when compressed
            im.SaveAndReimport();
        }
    }
}
