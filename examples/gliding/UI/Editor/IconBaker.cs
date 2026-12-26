using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Sdf = System.Func<UnityEngine.Vector2, float>;

namespace Example.UI.EditorTools
{
    /// <summary>Draws all icons from distance functions (SDF) into one atlas. Safe to rerun.</summary>
    public static class IconBaker
    {
        const string OutPath = "Assets/Example/UI/Resources/UI/icons.png";
        static Color[] cell;
        static int size;
        static float px;

        [MenuItem("Example/Redraw UI Icons")]
        public static void Bake()
        {
            size = IconSheet.Cell - IconSheet.Pad * 2; px = 2f / size;
            var tex = new Texture2D(IconSheet.Width, IconSheet.Height, TextureFormat.RGBA32, false);
            tex.SetPixels(Enumerable.Repeat(new Color(1, 1, 1, 0), IconSheet.Width * IconSheet.Height).ToArray());
            for (int i = 0; i < IconSheet.Names.Length; i++)
            {
                cell = Enumerable.Repeat(new Color(1, 1, 1, 0), size * size).ToArray();
                Draw(IconSheet.Names[i]);
                var r = IconSheet.CellRect(i);
                tex.SetPixels(r.x, r.y, size, size, cell);
            }
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
            File.WriteAllBytes(OutPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(OutPath, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(OutPath);
            imp.textureType = TextureImporterType.Default; imp.sRGBTexture = true; imp.alphaIsTransparency = true; imp.mipmapEnabled = true;
            imp.mipMapBias = -0.6f; imp.wrapMode = TextureWrapMode.Clamp; imp.filterMode = FilterMode.Trilinear; imp.npotScale = TextureImporterNPOTScale.None; imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            foreach (string p in new[] { "Android", "iPhone" })
                imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = p, overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_4x4 });
            imp.SaveAndReimport();
            Debug.Log("EXAMPLE icons: " + IconSheet.Names.Length + " images");
        }

        // ---------- kuas ----------
        static Color H(string hex, float a = 1f) { ColorUtility.TryParseHtmlString("#" + hex, out var c); c.a = a; return c; }
        static readonly Color W = Color.white;
        static readonly Color Ink = H("12404A");

        static void Fill(Sdf d, Color c) => Paint(d, (_, cov) => (c, cov * c.a));
        static void FillAt(Sdf d, Func<Vector2, Color> f) => Paint(d, (p, cov) => { var c = f(p); return (c, cov * c.a); });
        static void Paint(Sdf d, Func<Vector2, float, (Color c, float a)> f)
        {
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + 0.5f) * px - 1f, (y + 0.5f) * px - 1f);
                float cov = Mathf.Clamp01(0.5f - d(p) / px);
                if (cov <= 0f) continue;
                var (c, a) = f(p, cov);
                var o = cell[y * size + x];
                float na = a + o.a * (1f - a);
                if (na <= 0f) continue;
                var m = (c * a + o * (o.a * (1f - a))) / na; m.a = na;
                cell[y * size + x] = m;
            }
        }
        static void Cut(Sdf d)
        {
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + 0.5f) * px - 1f, (y + 0.5f) * px - 1f);
                cell[y * size + x].a *= 1f - Mathf.Clamp01(0.5f - d(p) / px);
            }
        }

        // ---------- shapes ----------
        static Vector2 V(float x, float y) => new Vector2(x, y);
        static Sdf C(float x, float y, float r) => p => (p - V(x, y)).magnitude - r;
        static Sdf Box(float x, float y, float w, float h, float r, float deg = 0f) => p =>
        {
            var q = Turn(p - V(x, y), -deg); q = V(Mathf.Abs(q.x) - w + r, Mathf.Abs(q.y) - h + r);
            return V(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        };
        static Sdf Ell(float x, float y, float rx, float ry, float deg = 0f) => p =>
        {
            var q = Turn(p - V(x, y), -deg); float k0 = V(q.x / rx, q.y / ry).magnitude, k1 = V(q.x / (rx * rx), q.y / (ry * ry)).magnitude;
            return k1 < 1e-5f ? -Mathf.Min(rx, ry) : k0 * (k0 - 1f) / k1;
        };
        static Sdf Seg(float ax, float ay, float bx, float by, float r) => p =>
        {
            Vector2 a = V(ax, ay), ab = V(bx, by) - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - a - ab * t).magnitude - r;
        };
        static Sdf Poly(float round, params float[] xy) => p =>
        {
            int n = xy.Length / 2; float d = float.MaxValue; bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = V(xy[i * 2], xy[i * 2 + 1]), b = V(xy[j * 2], xy[j * 2 + 1]), e = b - a, w = p - a;
                d = Mathf.Min(d, (w - e * Mathf.Clamp01(Vector2.Dot(w, e) / e.sqrMagnitude)).sqrMagnitude);
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return (inside ? -1f : 1f) * Mathf.Sqrt(d) - round;
        };
        /// <summary>An arc from angle a0 to a1 (degrees, counter-clockwise) with thickness th.</summary>
        static Sdf Arc(float x, float y, float R, float a0, float a1, float th) => p =>
        {
            var q = p - V(x, y); float a = Mathf.Repeat(Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg - a0, 360f);
            if (a <= a1 - a0) return Mathf.Abs(q.magnitude - R) - th;
            Vector2 e0 = V(Mathf.Cos(a0 * Mathf.Deg2Rad), Mathf.Sin(a0 * Mathf.Deg2Rad)) * R, e1 = V(Mathf.Cos(a1 * Mathf.Deg2Rad), Mathf.Sin(a1 * Mathf.Deg2Rad)) * R;
            return Mathf.Min((q - e0).magnitude, (q - e1).magnitude) - th;
        };
        static Sdf U(params Sdf[] s) => p => { float d = s[0](p); for (int i = 1; i < s.Length; i++) d = Mathf.Min(d, s[i](p)); return d; };
        static Sdf Sm(float k, params Sdf[] s) => p =>
        {
            float d = s[0](p);
            for (int i = 1; i < s.Length; i++) { float e = s[i](p), h = Mathf.Max(k - Mathf.Abs(d - e), 0f) / k; d = Mathf.Min(d, e) - h * h * k * 0.25f; }
            return d;
        };
        static Sdf And(Sdf a, Sdf b) => p => Mathf.Max(a(p), b(p));
        static Sdf Sub(Sdf a, Sdf b) => p => Mathf.Max(a(p), -b(p));
        static Sdf Off(Sdf a, float r) => p => a(p) - r;
        static Sdf Mir(Sdf a) => p => Mathf.Min(a(p), a(V(-p.x, p.y)));
        static Sdf Rot(Sdf a, float deg) => p => a(Turn(p, -deg));
        static Sdf At(Sdf a, float x, float y, float s = 1f) => p => a((p - V(x, y)) / s) * s;
        static Vector2 Turn(Vector2 p, float deg) { float c = Mathf.Cos(deg * Mathf.Deg2Rad), s = Mathf.Sin(deg * Mathf.Deg2Rad); return V(p.x * c - p.y * s, p.x * s + p.y * c); }

        static Sdf PawShape() => U(Sm(0.35f, Ell(0, -0.32f, 0.44f, 0.36f), C(-0.26f, -0.46f, 0.2f), C(0.26f, -0.46f, 0.2f)),
            Mir(Ell(0.66f, 0.1f, 0.19f, 0.26f, -22f)), Mir(Ell(0.27f, 0.5f, 0.2f, 0.28f, -6f)));
        static Sdf CatHead() => Sm(0.12f, Ell(0, -0.12f, 0.78f, 0.62f), Mir(Poly(0.07f, 0.2f, 0.36f, 0.62f, 0.72f, 0.68f, 0.05f)));
        static Sdf FishShape() => Sm(0.12f, Ell(0.14f, 0, 0.62f, 0.42f), Poly(0.07f, -0.36f, 0, -0.8f, 0.36f, -0.72f, 0f, -0.8f, -0.36f));
        static Sdf StarShape(float r, float inner) { var v = new float[20]; for (int i = 0; i < 10; i++) { float a = (90 + i * 36) * Mathf.Deg2Rad, q = i % 2 == 0 ? r : inner; v[i * 2] = Mathf.Cos(a) * q; v[i * 2 + 1] = Mathf.Sin(a) * q; } return Poly(0.07f, v); }
        static Sdf CanopyShape() => Sm(0.05f, Sub(And(C(0, -0.42f, 0.98f), p => -0.02f - p.y - p.x * p.x * 0.1f), C(0, -0.86f, 0.98f)), Mir(Poly(0.05f, 0.3f, 0.45f, 0.5f, 0.82f, 0.68f, 0.3f)));
        static Sdf BoardShape() => Rot(Sm(0.3f, Ell(0, 0.02f, 0.35f, 0.88f), Ell(0, -0.3f, 0.32f, 0.5f)), -28f);

        static void Draw(string name)
        {
            if (name.StartsWith("Fur/")) { Fur(name.Substring(4)); return; }
            if (name.StartsWith("Board/")) { Board(name.Substring(6)); return; }
            if (name.StartsWith("Canopy/")) { Canopy(name.Substring(7)); return; }
            if (name.StartsWith("Hat/")) { Hat(name.Substring(4)); return; }
            if (name.StartsWith("Trail/")) { Trail(name.Substring(6)); return; }
            if (name.StartsWith("n_")) { Npc(name.Substring(2)); return; }
            if (name.StartsWith("d_")) { Deco(name.Substring(2)); return; }
            const float T = 0.12f; // line thickness
            switch (name)
            {
                case "round": case "circle": Fill(C(0, 0, 1f - px), W); break;
                case "ring": Fill(p => Mathf.Abs(p.magnitude - 0.93f) - 0.055f, W); break;
                case "shadow": case "glow": Paint(p => p.magnitude - 1f, (p, _) => { float t = Mathf.Clamp01(1f - p.magnitude); return (W, t * t * (3f - 2f * t)); }); break;
                case "back": Fill(U(Seg(-0.62f, 0, 0.62f, 0, T * 1.15f), Seg(-0.62f, 0, -0.1f, 0.5f, T * 1.15f), Seg(-0.62f, 0, -0.1f, -0.5f, T * 1.15f)), W); break;
                case "chevron": Fill(U(Seg(-0.2f, 0.5f, 0.3f, 0, 0.15f), Seg(-0.2f, -0.5f, 0.3f, 0, 0.15f)), W); break;
                case "close": Fill(U(Seg(-0.48f, -0.48f, 0.48f, 0.48f, 0.15f), Seg(-0.48f, 0.48f, 0.48f, -0.48f, 0.15f)), W); break;
                case "plus": Fill(U(Seg(-0.55f, 0, 0.55f, 0, 0.16f), Seg(0, -0.55f, 0, 0.55f, 0.16f)), W); break;
                case "check": Fill(U(Seg(-0.58f, -0.02f, -0.16f, -0.44f, 0.16f), Seg(-0.16f, -0.44f, 0.6f, 0.46f, 0.16f)), W); break;
                case "pause": Fill(Mir(Box(0.31f, 0, 0.19f, 0.6f, 0.14f)), W); break;
                case "play": Fill(Poly(0.14f, -0.38f, 0.56f, 0.56f, 0, -0.38f, -0.56f), W); break;
                case "replay":
                    Fill(U(Arc(0, -0.04f, 0.56f, 125f, 400f, 0.13f), Poly(0.06f, 0.02f, 0.64f, -0.48f, 0.7f, -0.14f, 0.14f)), W); break;
                case "home":
                    Fill(U(Poly(0.1f, -0.74f, 0.02f, 0, 0.68f, 0.74f, 0.02f), Box(0, -0.32f, 0.52f, 0.42f, 0.12f)), W);
                    Cut(U(Box(0, -0.46f, 0.15f, 0.3f, 0.14f))); break;
                case "map":
                    Fill(Poly(0.09f, -0.72f, 0.42f, -0.26f, 0.6f, 0.26f, 0.42f, 0.72f, 0.6f, 0.72f, -0.42f, 0.26f, -0.6f, -0.26f, -0.42f, -0.72f, -0.6f), W);
                    Cut(U(Seg(-0.26f, 0.44f, -0.26f, -0.3f, 0.035f), Seg(0.26f, 0.3f, 0.26f, -0.46f, 0.035f), C(0.02f, 0.02f, 0.11f), C(0.5f, 0.14f, 0.07f), C(-0.5f, -0.1f, 0.07f))); break;
                case "hanger":
                    Fill(U(Arc(0, 0.46f, 0.18f, -40f, 180f, 0.08f), Seg(0.13f, 0.34f, 0, 0.18f, 0.08f), Sub(Poly(0.12f, 0, 0.16f, 0.78f, -0.42f, -0.78f, -0.42f), Poly(0.04f, 0, 0.02f, 0.52f, -0.36f, -0.52f, -0.36f))), W); break;
                case "tools":
                    Fill(U(Poly(0.09f, 0, 0.72f, 0.56f, 0.16f, 0.24f, 0.16f, 0.24f, -0.12f, -0.24f, -0.12f, -0.24f, 0.16f, -0.56f, 0.16f), Box(0, -0.4f, 0.32f, 0.09f, 0.08f), Box(0, -0.68f, 0.32f, 0.09f, 0.08f)), W); break;
                case "letter":
                    Fill(Box(0, 0, 0.78f, 0.54f, 0.14f), W);
                    Cut(U(Seg(-0.6f, 0.34f, 0, -0.08f, 0.055f), Seg(0.6f, 0.34f, 0, -0.08f, 0.055f))); break;
                case "gear":
                    Fill(p => { float a = Mathf.Atan2(p.y, p.x), w = Mathf.Cos(a * 7f); return (p.magnitude - 0.62f - 0.13f * (float)System.Math.Tanh(w * 2.2f)) * 0.75f; }, W);
                    Cut(C(0, 0, 0.25f)); break;
                case "lock":
                    Fill(U(Box(0, -0.24f, 0.52f, 0.42f, 0.14f), Arc(0, 0.2f, 0.32f, 0f, 180f, 0.1f), Mir(Seg(0.32f, 0.2f, 0.32f, 0, 0.1f))), W);
                    Cut(U(C(0, -0.18f, 0.11f), Seg(0, -0.2f, 0, -0.4f, 0.05f))); break;
                case "paw": Fill(PawShape(), W); break;
                case "paw_empty": Fill(p => Mathf.Abs(PawShape()(p) + 0.05f) - 0.05f, W); break;
                case "fish":
                    Fill(FishShape(), H("F0A92B"));
                    FillAt(And(FishShape(), p => p.y + 0.06f - 0.05f * Mathf.Sin(p.x * 5f)), _ => H("FFD27A"));
                    Fill(And(Poly(0.06f, -0.08f, 0.3f, 0.3f, 0.34f, 0.0f, 0.62f), p => -FishShape()(p) - 0.03f), H("D98A16"));
                    Fill(Ell(0.02f, -0.06f, 0.16f, 0.1f, -20f), H("D98A16"));
                    Fill(C(0.46f, 0.1f, 0.085f), Ink); Fill(C(0.49f, 0.13f, 0.03f), W); break;
                case "pin":
                    Fill(Sm(0.1f, C(0, 0.24f, 0.5f), Poly(0.05f, -0.3f, -0.05f, 0.3f, -0.05f, 0, -0.76f)), W); Cut(At(PawShape(), 0, 0.24f, 0.34f)); break;
                case "arrow": Fill(Poly(0.12f, 0, 0.7f, 0.56f, -0.5f, 0, -0.22f, -0.56f, -0.5f), W); break;
                case "thumb":
                    Fill(Off(Sm(0.2f, Seg(0.02f, 0.5f, 0.02f, -0.3f, 0.22f), Box(0.12f, -0.5f, 0.42f, 0.36f, 0.22f), Seg(0.3f, -0.05f, 0.3f, -0.3f, 0.16f), Seg(-0.38f, -0.18f, -0.1f, -0.5f, 0.15f)), 0.07f), Ink);
                    Fill(Sm(0.2f, Seg(0.02f, 0.5f, 0.02f, -0.3f, 0.22f), Box(0.12f, -0.5f, 0.42f, 0.36f, 0.22f), Seg(0.3f, -0.05f, 0.3f, -0.3f, 0.16f), Seg(-0.38f, -0.18f, -0.1f, -0.5f, 0.15f)), H("FFE3C4"));
                    Fill(Box(0.02f, 0.52f, 0.12f, 0.13f, 0.1f), H("FFF6EA")); break;
                case "star": Fill(StarShape(0.8f, 0.42f), W); break;
                case "heart": Fill(Sm(0.08f, Mir(C(0.3f, 0.2f, 0.36f)), Poly(0.06f, -0.58f, 0.04f, 0.58f, 0.04f, 0, -0.62f)), W); break;
                case "film":
                    Fill(Box(0, 0, 0.76f, 0.56f, 0.16f), W); Cut(Poly(0.06f, -0.16f, 0.26f, 0.28f, 0, -0.16f, -0.26f)); break;
                case "trash":
                    Fill(U(Poly(0.09f, -0.46f, 0.26f, 0.46f, 0.26f, 0.36f, -0.66f, -0.36f, -0.66f), Seg(-0.58f, 0.48f, 0.58f, 0.48f, 0.09f), Seg(-0.16f, 0.66f, 0.16f, 0.66f, 0.08f)), W);
                    Cut(Mir(Seg(0.17f, 0.08f, 0.14f, -0.46f, 0.05f))); break;
                case "secret":
                    Fill(U(Arc(0, 0.26f, 0.34f, -50f, 165f, 0.13f), Seg(0.2f, 0f, 0, -0.24f, 0.13f), C(0, -0.62f, 0.15f)), W); break;
                case "sound":
                    Fill(U(Poly(0.09f, -0.66f, 0.18f, -0.4f, 0.18f, -0.06f, 0.5f, -0.06f, -0.5f, -0.4f, -0.18f, -0.66f, -0.18f), Arc(-0.02f, 0, 0.36f, -42f, 42f, 0.075f), Arc(-0.02f, 0, 0.66f, -42f, 42f, 0.075f)), W); break;
                case "music":
                    Fill(U(Ell(-0.38f, -0.48f, 0.25f, 0.2f, 20f), Ell(0.42f, -0.34f, 0.25f, 0.2f, 20f), Seg(-0.2f, -0.44f, -0.2f, 0.46f, 0.07f), Seg(0.6f, -0.3f, 0.6f, 0.6f, 0.07f), Poly(0.07f, -0.2f, 0.48f, 0.6f, 0.62f, 0.6f, 0.4f, -0.2f, 0.26f)), W); break;
                case "vibrate":
                    Fill(U(Box(0, 0, 0.32f, 0.62f, 0.12f), Mir(Seg(0.54f, 0.3f, 0.54f, -0.3f, 0.06f)), Mir(Seg(0.76f, 0.16f, 0.76f, -0.16f, 0.06f))), W); Cut(Box(0, 0.08f, 0.19f, 0.36f, 0.04f)); break;
                case "motion":
                    Fill(U(C(0.34f, 0, 0.36f), Seg(-0.74f, 0.32f, -0.16f, 0.32f, 0.08f), Seg(-0.6f, 0, -0.2f, 0, 0.08f), Seg(-0.74f, -0.32f, -0.16f, -0.32f, 0.08f)), W); break;
                case "steer":
                    Fill(U(Mir(Poly(0.09f, 0.42f, 0.36f, 0.78f, 0, 0.42f, -0.36f)), Seg(-0.4f, 0, 0.4f, 0, 0.1f)), W); break;
                case "tap":
                    Fill(U(Sm(0.16f, Seg(-0.02f, 0.2f, -0.02f, -0.3f, 0.16f), Box(0.1f, -0.52f, 0.36f, 0.26f, 0.16f)), Arc(-0.02f, 0.22f, 0.36f, -10f, 190f, 0.065f), Arc(-0.02f, 0.22f, 0.6f, 5f, 175f, 0.065f)), W); break;
                case "globe":
                    Fill(p => Mathf.Abs(p.magnitude - 0.68f) - 0.08f, W); Fill(p => Mathf.Abs(Ell(0, 0, 0.3f, 0.68f)(p)) - 0.06f, W);
                    Fill(U(Seg(-0.62f, 0.2f, 0.62f, 0.2f, 0.055f), Seg(-0.62f, -0.2f, 0.62f, -0.2f, 0.055f)), W); break;
                case "shield":
                    Fill(Sm(0.1f, Poly(0.1f, 0, 0.7f, 0.52f, 0.46f, 0.5f, -0.1f, 0, -0.66f, -0.5f, -0.1f, -0.52f, 0.46f)), W);
                    Cut(U(Seg(-0.24f, 0.02f, -0.06f, -0.18f, 0.075f), Seg(-0.06f, -0.18f, 0.28f, 0.24f, 0.075f))); break;
                case "up_board": Fill(BoardShape(), W); Cut(Rot(Seg(0, -0.5f, 0, 0.5f, 0.05f), -28f)); break;
                case "up_canopy":
                    Fill(At(CanopyShape(), 0, 0.06f), W); Fill(U(Mir(Seg(0.72f, -0.02f, 0.04f, -0.7f, 0.035f)), C(0, -0.7f, 0.11f)), W); break;
                case "up_swoop":
                    Fill(U(Arc(-0.12f, 0.24f, 0.6f, 190f, 350f, 0.12f), Poly(0.07f, 0.2f, 0.22f, 0.52f, 0.72f, 0.76f, 0.2f)), W); break;
                case "up_magnet":
                    Fill(Sub(U(Arc(0, -0.08f, 0.44f, 180f, 360f, 0.2f), Mir(Box(0.44f, 0.26f, 0.2f, 0.36f, 0.04f))), Mir(Box(0.44f, 0.28f, 0.3f, 0.045f, 0.01f))), W); break;
                case "t_delivery":
                    Fill(Box(0, -0.06f, 0.66f, 0.58f, 0.12f), W); Cut(U(Seg(-0.7f, 0.2f, 0.7f, 0.2f, 0.035f), Mir(Seg(0.13f, 0.2f, 0.13f, 0.6f, 0.035f)))); break;
                case "t_landing":
                    Fill(p => Mathf.Abs(p.magnitude - 0.68f) - 0.09f, W); Fill(p => Mathf.Abs(p.magnitude - 0.36f) - 0.08f, W); Fill(C(0, 0, 0.13f), W); break;
                case "t_kittens": case "cat":
                    Fill(CatHead(), W); Cut(U(Mir(Ell(0.32f, -0.06f, 0.085f, 0.12f)), Poly(0.03f, -0.06f, -0.24f, 0.06f, -0.24f, 0, -0.3f), Arc(-0.09f, -0.33f, 0.09f, 180f, 360f, 0.028f), Arc(0.09f, -0.33f, 0.09f, 180f, 360f, 0.028f))); break;
                default: throw new Exception("Icon not drawn yet: " + name);
            }
        }

        // ---------- costumes ----------
        static void Face(Color eye, Color muzzle)
        {
            Fill(Ell(0, -0.34f, 0.3f, 0.2f), muzzle);
            Fill(Mir(Ell(0.33f, -0.08f, 0.1f, 0.14f)), eye); Fill(Mir(C(0.3f, -0.03f, 0.035f)), W); Fill(C(0.36f, -0.03f, 0.035f), W);
            Fill(Poly(0.035f, -0.06f, -0.24f, 0.06f, -0.24f, 0, -0.3f), H("E88A86"));
            Fill(U(Arc(-0.09f, -0.34f, 0.09f, 180f, 360f, 0.02f), Arc(0.09f, -0.34f, 0.09f, 180f, 360f, 0.02f)), eye);
        }

        static void Fur(string id)
        {
            Color baseC = H(id switch { "grey" => "9AA3AB", "black" => "38363F", "white" => "FFFFFF", "calico" => "FFF7EA", "siam" => "F1DFC3", _ => "F29A45" });
            Color ear = H("F3B4A6"), eye = id == "black" ? H("F6D867") : id == "siam" ? H("4E8FC7") : H("2B2A33");
            if (id == "white" || id == "calico" || id == "siam") Fill(Off(CatHead(), 0.035f), H("D8C7A6"));
            Fill(CatHead(), baseC);
            Sdf inside = Off(CatHead(), 0.0f);
            Color stripe = id == "orange" ? H("D0752A") : id == "grey" ? H("737C85") : baseC;
            if (id == "orange" || id == "grey")
                Fill(And(inside, U(Seg(0, 0.62f, 0, 0.26f, 0.055f), Mir(Seg(0.2f, 0.6f, 0.17f, 0.3f, 0.05f)), Mir(Seg(0.8f, -0.12f, 0.6f, -0.14f, 0.045f)), Mir(Seg(0.8f, -0.32f, 0.58f, -0.28f, 0.045f)))), stripe);
            if (id == "calico") { Fill(And(inside, U(Ell(0.6f, 0.32f, 0.42f, 0.4f))), H("F29A45")); Fill(And(inside, Ell(-0.6f, 0.42f, 0.34f, 0.46f)), H("3E3A42")); }
            if (id == "siam") { Fill(And(inside, Mir(Ell(0.55f, 0.62f, 0.3f, 0.34f))), H("6A4B3B")); Fill(Ell(0, -0.26f, 0.42f, 0.32f), H("8D6851")); }
            Fill(Mir(Poly(0.03f, 0.36f, 0.4f, 0.56f, 0.56f, 0.58f, 0.24f)), id == "black" ? H("7A5E66") : ear);
            Face(eye, id == "siam" ? H("6A4B3B") : id == "black" ? H("56535E") : H("FFFFFF", id == "white" ? 0f : 0.92f));
            Fill(Mir(C(0.54f, -0.3f, 0.09f)), H("F08C80", 0.45f));
        }

        static void Board(string id)
        {
            var b = BoardShape(); Sdf inner = Off(b, -0.09f);
            Color edge = H(id switch { "watermelon" => "2F8A55", "fish" => "2F7FA0", "cloud" => "8FB6CF", "wood" => "7A4E2D", _ => "6B4630" });
            Fill(b, edge);
            switch (id)
            {
                case "watermelon":
                    Fill(inner, H("F7F2D8")); Fill(Off(b, -0.15f), H("E85D5B"));
                    Fill(And(Off(b, -0.2f), U(Ell(0.1f, 0.42f, 0.04f, 0.07f), Ell(0.36f, 0.34f, 0.04f, 0.07f), Ell(-0.08f, 0.08f, 0.04f, 0.07f), Ell(0.16f, 0f, 0.04f, 0.07f), Ell(-0.24f, -0.3f, 0.04f, 0.07f), Ell(0f, -0.36f, 0.04f, 0.07f))), Ink); break;
                case "fish":
                    Fill(inner, H("66BCD3"));
                    Fill(And(inner, p => { var q = Turn(p, 28f); float row = Mathf.Repeat(q.y, 0.24f) - 0.12f; float x = Mathf.Repeat(q.x + (Mathf.FloorToInt(q.y / 0.24f) % 2 == 0 ? 0.12f : 0f), 0.24f) - 0.12f; return Mathf.Abs(V(x, row + 0.05f).magnitude - 0.12f) - 0.02f + (row > 0.02f ? 0 : 1); }), H("BFE8EE"));
                    Fill(Rot(C(0.1f, 0.52f, 0.075f), -28f), W); Fill(Rot(C(0.1f, 0.52f, 0.04f), -28f), Ink); break;
                case "cloud":
                    Fill(inner, H("DCEFF8")); Fill(And(inner, Sm(0.1f, C(-0.28f, -0.24f, 0.22f), C(0f, -0.14f, 0.26f), C(0.24f, -0.26f, 0.2f), Box(0, -0.38f, 0.4f, 0.12f, 0.1f))), W);
                    Fill(And(inner, Sm(0.08f, C(0.3f, 0.42f, 0.16f), C(0.5f, 0.4f, 0.14f), C(0.12f, 0.38f, 0.12f))), W); break;
                case "wood":
                    Fill(inner, H("C98F57"));
                    Fill(And(inner, p => { var q = Turn(p, 28f); return Mathf.Abs(Mathf.Repeat(q.x + 0.03f * Mathf.Sin(q.y * 6f) + 0.09f, 0.18f) - 0.09f) - 0.014f; }), H("A06B3B"));
                    Fill(And(inner, p => Mathf.Abs(Mathf.Abs(Turn(p, 28f).y) - 0.42f) - 0.05f), H("F4E6C8")); break;
                default:
                    Fill(inner, H("9A6B45")); Fill(Off(b, -0.17f), H("FFF9EC"));
                    Fill(And(Off(b, -0.2f), p => Mathf.Abs(Turn(p, 28f).x) - 0.045f), H("E2C9A0")); break;
            }
            Fill(And(Off(b, -0.12f), Rot(Seg(-0.18f, 0.1f, -0.13f, 0.5f, 0.035f), -28f)), H("FFFFFF", 0.7f));
        }

        static void Canopy(string id)
        {
            var c = At(CanopyShape(), 0, 0.02f, 1.02f);
            var (a, b) = id switch { "strawberry" => (H("EE8C98"), H("FFF1EE")), "matcha" => (H("8DB56B"), H("EFF4D8")), "sky" => (H("6FB6DE"), H("F2FAFE")), "sunset" => (H("E9784E"), H("7C5A9B")), "batik" => (H("5B3A29"), H("E8C68E")), _ => (H("D98F45"), H("FFF0D6")) };
            Fill(Mir(Seg(0.72f, -0.04f, 0.05f, -0.74f, 0.022f)), H("8A7A66")); Fill(Mir(Seg(0.34f, 0.1f, 0.03f, -0.74f, 0.018f)), H("8A7A66"));
            Fill(Off(c, 0.02f), Color.Lerp(a, Ink, 0.35f)); Fill(c, a);
            if (id == "sunset") FillAt(c, p => Color.Lerp(H("E9784E"), H("F4C361"), Mathf.InverseLerp(0.6f, 0f, p.y)));
            Fill(And(c, p => { float ang = Mathf.Atan2(p.x, p.y + 0.86f) * Mathf.Rad2Deg; return (Mathf.Abs(Mathf.Repeat(ang + 9f, 36f) - 18f) - 9f) * 0.02f; }), id == "sunset" ? H("7C5A9B", 0.85f) : b);
            if (id == "batik") Fill(And(c, p => { var q = V(Mathf.Repeat(p.x, 0.2f) - 0.1f, Mathf.Repeat(p.y, 0.2f) - 0.1f); return Mathf.Min(Mathf.Abs(q.magnitude - 0.07f) - 0.014f, q.magnitude - 0.02f); }), H("A5652F"));
            if (id == "strawberry") Fill(And(c, p => (V(Mathf.Repeat(p.x + (Mathf.FloorToInt(p.y / 0.15f) % 2 == 0 ? 0.08f : 0f), 0.16f) - 0.08f, Mathf.Repeat(p.y, 0.15f) - 0.075f)).magnitude - 0.02f), H("D25F70"));
            Fill(Mir(Poly(0.02f, 0.42f, 0.46f, 0.51f, 0.66f, 0.6f, 0.38f)), H("F6B7A8"));
            Fill(Box(0, -0.78f, 0.12f, 0.08f, 0.05f), H("6B4630"));
        }

        static void Hat(string id)
        {
            switch (id)
            {
                case "none": Fill(p => Mathf.Abs(p.magnitude - 0.58f) - 0.07f, H("9C8F78")); Fill(Seg(-0.4f, -0.4f, 0.4f, 0.4f, 0.07f), H("9C8F78")); break;
                case "courier_cap":
                    Fill(Ell(0.12f, -0.3f, 0.78f, 0.2f), H("1B4F5B")); Fill(And(Ell(0, -0.22f, 0.62f, 0.7f), p => -0.24f - p.y), H("2C7A85"));
                    Fill(And(Ell(0, -0.22f, 0.62f, 0.7f), Box(0, -0.18f, 0.7f, 0.1f, 0.02f)), H("1B4F5B"));
                    Fill(C(0, 0.12f, 0.2f), H("F8E3B4")); Fill(At(PawShape(), 0, 0.12f, 0.15f), H("1B4F5B")); break;
                case "caping":
                    Fill(Ell(0, -0.32f, 0.84f, 0.18f), H("B98A45")); Fill(Poly(0.07f, -0.72f, -0.28f, 0, 0.5f, 0.72f, -0.28f), H("E5BF76"));
                    Fill(And(Poly(0.05f, -0.72f, -0.28f, 0, 0.5f, 0.72f, -0.28f), p => Mathf.Abs(Mathf.Repeat((p - V(0, 0.55f)).magnitude, 0.2f) - 0.1f) - 0.016f), H("C1944D"));
                    Fill(Mir(Seg(0.4f, -0.4f, 0.16f, -0.76f, 0.03f)), H("8A5A3A")); break;
                case "leaf_crown":
                    for (int i = 0; i < 7; i++) { float a = 200f - i * 36.5f + 0f; float x = Mathf.Cos(a * Mathf.Deg2Rad) * 0.62f, y = Mathf.Sin(a * Mathf.Deg2Rad) * 0.36f - 0.06f; Fill(Ell(x, y + 0.12f, 0.12f, 0.26f, a - 90f), i % 2 == 0 ? H("5E9B57") : H("86BD6B")); }
                    Fill(Arc(0, 0.1f, 0.66f, 205f, 335f, 0.07f), H("7B5A38"));
                    for (int i = 0; i < 3; i++) { float x = -0.4f + i * 0.4f, y = -0.42f - (i == 1 ? 0.12f : 0f); for (int k = 0; k < 5; k++) Fill(C(x + Mathf.Cos(k * 1.257f) * 0.09f, y + Mathf.Sin(k * 1.257f) * 0.09f, 0.07f), H("FFF1EE")); Fill(C(x, y, 0.055f), H("F2B632")); }
                    break;
                case "pilot_goggles":
                    Fill(Box(0, 0.02f, 0.92f, 0.13f, 0.06f), H("6B4630")); Fill(Mir(C(0.38f, 0, 0.42f)), H("B98A45")); Fill(Mir(C(0.38f, 0, 0.32f)), H("9FD6E4"));
                    Fill(Mir(C(0.38f, 0, 0.32f)), H("4C9DB5", 0.35f)); Fill(U(Seg(0.24f, 0.02f, 0.42f, 0.2f, 0.045f), Seg(-0.52f, 0.02f, -0.34f, 0.2f, 0.045f)), W); break;
            }
        }

        static void Trail(string id)
        {
            switch (id)
            {
                case "foam": foreach (var (x, y, r) in new[] { (-0.3f, -0.22f, 0.4f), (0.34f, 0.02f, 0.32f), (-0.08f, 0.48f, 0.24f), (0.3f, -0.56f, 0.18f), (0.62f, 0.52f, 0.13f) }) { Fill(C(x, y, r), H("6FB4C6")); Fill(C(x, y, r - 0.06f), H("E4F6FA")); Fill(C(x - r * 0.3f, y + r * 0.35f, r * 0.2f), W); } break;
                case "petal":
                    foreach (var (x, y, s, r) in new[] { (-0.28f, 0.2f, 1f, 20f), (0.42f, 0.42f, 0.6f, -30f), (0.3f, -0.4f, 0.8f, 60f) })
                        for (int k = 0; k < 5; k++) { float a = r + k * 72f; var o = V(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * 0.24f * s; Fill(Ell(x + o.x, y + o.y, 0.24f * s, 0.16f * s, a), H("F3A3B1")); if (k == 4) Fill(C(x, y, 0.1f * s), H("F2B632")); }
                    break;
                case "star": Fill(At(StarShape(0.8f, 0.42f), -0.18f, 0.1f, 0.72f), H("F2B632")); Fill(At(StarShape(0.8f, 0.42f), 0.5f, 0.5f, 0.36f), H("F7CF6E")); Fill(At(StarShape(0.8f, 0.42f), 0.46f, -0.44f, 0.46f), H("F7CF6E")); break;
                case "rainbow":
                    string[] c = { "E0605C", "F0A146", "F4D35E", "6DB37A", "4F9CC4", "8A6BB0" };
                    for (int i = 0; i < 6; i++) Fill(Arc(0, -0.5f, 0.88f - i * 0.11f, 0f, 180f, 0.057f), H(c[i])); break;
            }
        }

        // ---------- receivers ----------
        static void Eyes(float x, float y, float r = 0.075f) { Fill(Mir(C(x, y, r)), Ink); Fill(U(C(x + r * 0.3f, y + r * 0.35f, r * 0.34f), C(-x + r * 0.3f, y + r * 0.35f, r * 0.34f)), W); }
        static void Npc(string id)
        {
            switch (id)
            {
                case "otter":
                    Fill(Mir(C(0.58f, 0.4f, 0.2f)), H("6E4A33")); Fill(Ell(0, -0.02f, 0.74f, 0.66f), H("8D6243")); Fill(Ell(0, -0.3f, 0.52f, 0.36f), H("F0DABB"));
                    Eyes(0.32f, 0.1f); Fill(Ell(0, -0.12f, 0.15f, 0.1f), Ink); Fill(U(Arc(-0.1f, -0.28f, 0.1f, 180, 360, 0.022f), Arc(0.1f, -0.28f, 0.1f, 180, 360, 0.022f)), Ink);
                    Fill(U(Mir(Seg(0.4f, -0.24f, 0.76f, -0.18f, 0.016f)), Mir(Seg(0.4f, -0.34f, 0.74f, -0.38f, 0.016f))), Ink); break;
                case "tapir":
                    Fill(Mir(Ell(0.5f, 0.52f, 0.16f, 0.26f, -24f)), H("34343C")); Fill(Mir(Ell(0.5f, 0.52f, 0.08f, 0.16f, -24f)), H("F4EFE6"));
                    Fill(Ell(0, 0.08f, 0.64f, 0.62f), H("44444E")); Fill(Sm(0.2f, Ell(0, -0.2f, 0.34f, 0.36f), Ell(0.04f, -0.56f, 0.22f, 0.24f)), H("5C5C68"));
                    Eyes(0.34f, 0.12f); Fill(Mir(Ell(0.1f, -0.66f, 0.045f, 0.06f)), H("24242A")); Fill(Mir(C(0.46f, -0.12f, 0.1f)), H("E88A86", 0.5f)); break;
                case "turtle":
                    Fill(Ell(0, -0.42f, 0.8f, 0.44f), H("7A5A36")); Fill(Ell(0, -0.42f, 0.66f, 0.33f), H("A67C48")); Fill(Ell(0, 0.08f, 0.56f, 0.56f), H("7FB089"));
                    Fill(U(C(0, 0.46f, 0.1f), Mir(C(0.24f, 0.4f, 0.08f)), Mir(C(0.12f, 0.27f, 0.06f))), H("5C8F6A")); Eyes(0.27f, 0.08f);
                    Fill(Arc(0, -0.08f, 0.17f, 205, 335, 0.026f), Ink); Fill(Mir(C(0.38f, -0.1f, 0.09f)), H("E88A86", 0.55f)); break;
                case "hornbill":
                    Fill(Ell(-0.12f, -0.04f, 0.58f, 0.62f), H("2E2C38")); Fill(Ell(-0.16f, -0.5f, 0.44f, 0.28f), H("F7F1E4"));
                    Fill(Poly(0.07f, 0.16f, 0.16f, 0.52f, 0.14f, 0.86f, -0.3f, 0.5f, -0.2f, 0.16f, -0.14f), H("F2B632")); Fill(Poly(0.06f, 0.02f, 0.4f, 0.16f, 0.6f, 0.62f, 0.52f, 0.5f, 0.32f, 0.12f, 0.26f), H("E0653F"));
                    Fill(C(-0.06f, 0.14f, 0.17f), H("8CC6DA")); Fill(C(-0.06f, 0.14f, 0.09f), Ink); Fill(C(-0.03f, 0.18f, 0.03f), W); break;
                case "proboscis":
                    Fill(Mir(C(0.64f, 0.02f, 0.17f)), H("D9A583")); Fill(Ell(0, 0.08f, 0.68f, 0.68f), H("B4673A")); Fill(Sm(0.1f, Mir(Ell(0.22f, 0.08f, 0.28f, 0.28f)), Ell(0, -0.28f, 0.44f, 0.34f)), H("EBBE9C"));
                    Eyes(0.24f, 0.12f); Fill(Ell(0, -0.2f, 0.18f, 0.3f), H("D99A78")); Fill(Mir(Ell(0.07f, -0.4f, 0.035f, 0.045f)), H("8F5A42")); Fill(Arc(0, -0.42f, 0.22f, 220, 320, 0.026f), H("7A4632")); break;
                case "dolphin":
                    Fill(Poly(0.06f, -0.1f, 0.5f, -0.42f, 0.84f, -0.4f, 0.4f), H("4D86A6")); Fill(Sm(0.16f, Ell(-0.08f, 0.02f, 0.62f, 0.56f), Ell(0.46f, -0.18f, 0.4f, 0.16f, -8f)), H("6AA9C6"));
                    Fill(And(Sm(0.16f, Ell(-0.08f, 0.02f, 0.62f, 0.56f), Ell(0.46f, -0.18f, 0.4f, 0.16f, -8f)), p => p.y + 0.2f - 0.12f * p.x), H("EAF5F8"));
                    Fill(C(0.12f, 0.1f, 0.09f), Ink); Fill(C(0.15f, 0.13f, 0.032f), W); Fill(Arc(0.42f, 0.06f, 0.3f, 235, 300, 0.022f), Ink); Fill(C(-0.06f, -0.08f, 0.09f), H("E88A86", 0.5f)); break;
            }
        }

        // ---------- map decorations ----------
        static void Deco(string id)
        {
            switch (id)
            {
                case "tree": Fill(Ell(0.06f, -0.1f, 0.74f, 0.7f), H("2F5F4A", 0.35f)); Fill(Sm(0.1f, C(-0.26f, 0.02f, 0.42f), C(0.3f, 0.06f, 0.4f), C(0, 0.36f, 0.4f), C(0.02f, -0.24f, 0.42f)), H("5F9468")); Fill(Sm(0.1f, C(-0.2f, 0.18f, 0.28f), C(0.16f, 0.32f, 0.28f)), H("7DB07C")); Fill(C(-0.06f, 0.4f, 0.12f), H("9BC78D")); break;
                case "bush": Fill(Ell(0.05f, -0.3f, 0.62f, 0.34f), H("2F5F4A", 0.35f)); Fill(Sm(0.1f, C(-0.3f, -0.12f, 0.3f), C(0.3f, -0.12f, 0.3f), C(0, 0.06f, 0.34f)), H("6EA36F")); Fill(C(-0.06f, 0.14f, 0.18f), H("8CBC82")); break;
                case "bigtree": Fill(Ell(0.08f, -0.12f, 0.9f, 0.82f), H("2F5F4A", 0.35f)); Fill(Sm(0.12f, C(-0.42f, -0.1f, 0.42f), C(0.44f, -0.06f, 0.4f), C(-0.24f, 0.4f, 0.42f), C(0.3f, 0.42f, 0.38f), C(0, -0.42f, 0.4f), C(0, 0, 0.5f)), H("43785A")); Fill(Sm(0.1f, C(-0.3f, 0.3f, 0.26f), C(0.24f, 0.34f, 0.26f), C(-0.34f, -0.12f, 0.2f)), H("67A06F")); Fill(C(0.02f, -0.02f, 0.2f), H("6B4A33")); Fill(C(0.02f, -0.02f, 0.11f), H("3A2A22")); break;
                case "rock": Fill(Ell(0.05f, -0.3f, 0.6f, 0.26f), H("2F5F6A", 0.3f)); Fill(Poly(0.14f, -0.42f, -0.26f, -0.3f, 0.14f, 0.06f, 0.3f, 0.4f, 0.04f, 0.44f, -0.26f), H("9A9C94")); Fill(Poly(0.08f, -0.26f, 0.08f, 0.04f, 0.26f, 0.2f, 0.1f, -0.1f, -0.02f), H("BDBEB3")); break;
                case "lotus": Fill(Sub(C(-0.1f, -0.1f, 0.56f), Poly(0.01f, -0.1f, -0.1f, -0.9f, -0.5f, -0.7f, -0.9f)), H("6FA873")); for (int k = 0; k < 6; k++) { float a = k * 60f; Fill(Ell(0.22f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.17f, 0.2f + Mathf.Sin(a * Mathf.Deg2Rad) * 0.17f, 0.2f, 0.1f, a), H("F5B9C6")); } Fill(C(0.22f, 0.2f, 0.09f), H("F2B632")); break;
                case "karst": Fill(Ell(0.05f, -0.66f, 0.74f, 0.22f), H("2F5F6A", 0.3f)); Fill(U(Box(-0.24f, -0.14f, 0.28f, 0.54f, 0.26f), Box(0.26f, 0.04f, 0.3f, 0.74f, 0.28f), Box(0, -0.5f, 0.62f, 0.2f, 0.14f)), H("8FA3A0")); Fill(U(Box(0.18f, 0.12f, 0.1f, 0.48f, 0.09f), Box(-0.32f, -0.06f, 0.08f, 0.34f, 0.07f)), H("B4C4BE")); Fill(Sm(0.06f, C(0.14f, 0.66f, 0.17f), C(0.38f, 0.66f, 0.17f), C(-0.24f, 0.32f, 0.18f)), H("6EA36F")); break;
                case "cloud": Fill(Sm(0.12f, C(-0.42f, -0.08f, 0.3f), C(0, 0.12f, 0.4f), C(0.44f, -0.06f, 0.3f), Box(0, -0.22f, 0.66f, 0.16f, 0.15f)), W); break;
                case "boat": Fill(Ell(0.04f, -0.58f, 0.8f, 0.12f), H("2B5A6A", 0.3f)); Fill(Poly(0.05f, -0.7f, -0.26f, 0.8f, -0.2f, 0.56f, -0.56f, -0.5f, -0.56f), H("7A4B2E")); Fill(Seg(0, -0.26f, 0, 0.78f, 0.035f), H("5E3A24")); Fill(Poly(0.04f, 0.08f, 0.7f, 0.08f, -0.1f, 0.62f, -0.1f), H("FBF1DC")); Fill(Poly(0.04f, -0.08f, 0.6f, -0.08f, -0.1f, -0.52f, -0.1f), H("F0DDB8")); break;
                case "tail": Fill(Ell(0, -0.56f, 0.6f, 0.14f), H("FFFFFF", 0.6f)); Fill(Sm(0.14f, Poly(0.06f, -0.12f, -0.56f, 0.12f, -0.56f, 0.06f, 0.2f, -0.06f, 0.2f), Mir(Ell(0.38f, 0.38f, 0.42f, 0.18f, 28f))), H("3F6F88")); break;
                case "light": Fill(Ell(0.04f, -0.7f, 0.5f, 0.16f), H("7F7A6E")); Fill(Poly(0.03f, -0.24f, -0.66f, -0.15f, 0.34f, 0.15f, 0.34f, 0.24f, -0.66f), H("FBF4E4")); Fill(And(Poly(0.03f, -0.24f, -0.66f, -0.15f, 0.34f, 0.15f, 0.34f, 0.24f, -0.66f), p => Mathf.Abs(Mathf.Repeat(p.y + 0.02f, 0.44f) - 0.22f) - 0.1f), H("C95F55")); Fill(Box(0, 0.48f, 0.15f, 0.13f, 0.03f), H("F7D06B")); Fill(Poly(0.03f, -0.2f, 0.62f, 0, 0.84f, 0.2f, 0.62f), H("C95F55")); break;
                case "palm": Fill(Ell(0.06f, -0.1f, 0.6f, 0.56f), H("6B5A3A", 0.25f)); for (int k = 0; k < 7; k++) { float a = k * 51.4f + 12f; Fill(Ell(Mathf.Cos(a * Mathf.Deg2Rad) * 0.38f, Mathf.Sin(a * Mathf.Deg2Rad) * 0.38f, 0.4f, 0.12f, a), k % 2 == 0 ? H("5F9468") : H("7DB07C")); } Fill(C(0, 0, 0.14f), H("8A5E3A")); break;
                case "falls": for (int k = 0; k < 5; k++) Fill(Seg(-0.6f + k * 0.3f, 0.5f - (k % 2) * 0.12f, -0.6f + k * 0.3f, -0.34f, 0.09f), W); Fill(Sm(0.1f, C(-0.6f, -0.5f, 0.2f), C(-0.2f, -0.54f, 0.24f), C(0.22f, -0.54f, 0.24f), C(0.6f, -0.5f, 0.2f)), H("FFFFFF", 0.9f)); break;
            }
        }
    }
}
