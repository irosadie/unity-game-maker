using System;
using System.Collections.Generic;
using UnityEngine;

namespace Example.World.EditorTools
{
    /// <summary>Plant and rock shapes. Each kind has 1-3 detail levels; mesh names are "kind_0", "kind_1", ...</summary>
    static class PlantBaker
    {
        static System.Random rnd;
        static float F(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        static Color H(string h) => WorldLook.Hex(h);
        static Color Vary(Color c, float k) { float f = 1f + F(-k, k); return new Color(c.r * f, c.g * f, c.b * f, c.a); }
        static Color Ao(Color c, float a) { c.a = a; return c; }

        static readonly Color BarkDark = H("5D4A38"), BarkLight = H("8C775A"), BarkMoss = H("74803F");

        public static void Bake(Action<Mesh> save)
        {
            void Lods(string name, int count, Func<int, MeshBrush> make) { for (int i = 0; i < count; i++) { rnd = new System.Random(name.GetHashCodeStable()); save(make(i).ToMesh(name + "_" + i)); } }
            Lods("emergent", 3, l => Emergent(l, 0)); Lods("emergent2", 3, l => Emergent(l, 1));
            Lods("broad", 3, l => Broad(l, H("4F7034"), H("93AD4E"))); Lods("broad2", 3, l => Broad(l, H("456B3A"), H("7FA553")));
            Lods("nibong", 3, l => PalmTree(l, 13f, .4f, 15, 4.6f, H("5E8436"), H("A8BC55"), false));
            Lods("coconut", 3, l => PalmTree(l, 11f, 3.2f, 17, 5.2f, H("5F8038"), H("BFC45C"), true)); Lods("coconut2", 3, l => PalmTree(l, 8f, 4.2f, 15, 4.8f, H("66863A"), H("C6C860"), true));
            Lods("mangrove", 2, Mangrove); Lods("treefern", 2, TreeFern); Lods("fern", 2, Fern); Lods("banana", 2, Banana); Lods("bush", 2, l => Bush(l, H("4C6D32"), H("9BB04E"), false));
            Lods("flowerbush", 2, l => Bush(l, H("5B7A3A"), H("A3B85A"), true)); Lods("grass", 1, Grass); Lods("reed", 1, Reed);
            Lods("rock", 2, l => Rock(l, 0)); Lods("rock2", 2, l => Rock(l, 1)); Lods("log", 1, Log); Lods("clump", 2, Clump);
            Lods("pine", 3, Pine); Lods("pandan", 2, Pandan); Lods("pebbles", 1, Pebbles); Lods("vine", 1, VineCurtain);
        }
        static int GetHashCodeStable(this string s) { int h = 17; foreach (char c in s) h = unchecked(h * 31 + c); return h & 0x7fffffff; }

        // ---------- shared pieces ----------
        /// <summary>A clump of leaves: a dark core covered with leaf cards, some skimming the surface and some sticking out so the silhouette is fluffy.</summary>
        internal static void Crown(MeshBrush b, Vector3 c, Vector3 r, int cards, float size, Color low, Color high, Rect rect, float sway, bool core = true, int coreSides = 7, float bottomAo = .38f)
        {
            if (core) b.Blob(c, r * .74f, coreSides, coreSides < 5 ? 3 : 4, d => Ao(Color.Lerp(low * .72f, low * .95f, d.y * .5f + .5f), Mathf.Lerp(Mathf.Max(.36f, bottomAo), .62f, d.y * .5f + .5f)), sway, rect == Atlas.Needles ? Atlas.NeedleFill : Atlas.LeafFill);
            float off = F(0f, 6f);
            for (int i = 0; i < cards; i++)
            {
                float y = 1f - 1.9f * (i + .5f) / cards, a = i * 2.39996f + off, q = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                var d = new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q);
                Vector3 p = c + Vector3.Scale(d, r) * F(.74f, .92f);
                Vector3 face = i % 5 < 3 ? (d + new Vector3(F(-.5f, .5f), F(-.3f, .5f), F(-.5f, .5f))).normalized : Vector3.Cross(d, new Vector3(F(-1f, 1f), F(-1f, 1f), F(-1f, 1f))).normalized;
                Vector3 up = Vector3.ProjectOnPlane(d.y > .75f ? new Vector3(F(-1f, 1f), .2f, F(-1f, 1f)) : Vector3.up, face).normalized; up = Quaternion.AngleAxis(F(-40f, 40f), face) * up;
                Vector3 right = Vector3.Cross(up, face); float s = size * F(.82f, 1.2f), h = y * .5f + .5f;
                Vector3 n = Vector3.Slerp(new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).normalized, Vector3.up, .22f);
                Color col = Vary(Color.Lerp(low, high, Mathf.Clamp01(h * 1.15f - .1f + F(-.12f, .12f))), .07f); col.a = Mathf.Lerp(Mathf.Max(.42f, bottomAo), 1f, Mathf.Clamp01(h * 1.25f));
                Color dark = col * .84f; dark.a = col.a * .85f;
                b.Card(p, right * s, up * s, rect, n, dark, col, sway, 1f);
            }
        }
        static List<Vector3> Path(Vector3 a, Vector3 b, Vector3 sag, int n, float wobble = 0f)
        {
            var l = new List<Vector3>(); for (int i = 0; i <= n; i++) { float t = i / (float)n; var p = Vector3.Lerp(a, b, t) + sag * (4f * t * (1f - t)); if (i > 0 && i < n && wobble > 0f) p += new Vector3(F(-wobble, wobble), F(-wobble, wobble) * .4f, F(-wobble, wobble)); l.Add(p); }
            return l;
        }
        static Color Bark(float t, float mossTo, Color dark, Color light) => Ao(Color.Lerp(Color.Lerp(BarkMoss, dark, Mathf.SmoothStep(0f, 1f, t / Mathf.Max(.01f, mossTo))), light, t * .8f), Mathf.Lerp(.62f, .9f, Mathf.Clamp01(t * 3f)));

        // ---------- trees ----------
        /// <summary>A towering forest tree with buttress roots, an umbrella-like layered crown, and lianas.</summary>
        static MeshBrush Emergent(int lod, int kind)
        {
            var b = new MeshBrush(); float h = kind == 0 ? 21f : 17f; int sides = lod == 0 ? 9 : lod == 1 ? 5 : 3;
            Color low = kind == 0 ? H("3F6230") : H("4C6A2C"), high = kind == 0 ? H("88A549") : H("A3AE4A"), bark = kind == 0 ? H("6D5B47") : H("77684F"), lite = kind == 0 ? H("A39377") : H("AE9D7F");
            var top = new Vector3(kind == 0 ? .8f : -1.2f, h, .5f);
            var trunk = Path(new Vector3(0f, -1.2f, 0f), top, new Vector3(kind == 0 ? .5f : 1f, 0f, 0f), lod == 0 ? 9 : lod == 1 ? 4 : 2);
            b.Tube(trunk, t => Mathf.Lerp(.95f, .42f, Mathf.Pow(t, .5f)) * (1f + 1.2f * Mathf.Exp(-t * 16f)), sides, (t, a) => Bark(t, .35f, bark, lite), 0f, .12f, null, 7f, lod == 2 ? null : (t, a) => 1f + .55f * Mathf.Exp(-t * 9f) * Mathf.Max(0f, Mathf.Cos(a * 5f)));
            if (lod < 2) for (int i = 0; i < 5; i++)
            {
                // buttress roots: curved triangular fins
                float a = i * Mathf.PI * .4f + F(-.2f, .2f), len = F(2.4f, 3.6f), hi = F(3f, 5f); Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), s = new Vector3(-d.z, 0f, d.x);
                for (int f = -1; f <= 1; f += 2)
                {
                    int k = b.Add(d * .5f + Vector3.up * hi, (s * f + d * .3f).normalized, Bark(.3f, .35f, bark, lite), Atlas.Bark.center); b.Add(d * (len * .42f) + Vector3.up * (hi * .3f) + s * (.12f * f), (s * f + Vector3.up * .3f).normalized, Bark(.12f, .35f, bark, lite), Atlas.Bark.min + new Vector2(.02f, .1f));
                    b.Add(d * len + Vector3.down * 1f + s * (.1f * f), (s * f + Vector3.up * .5f).normalized, Bark(0f, .35f, bark, lite), Atlas.Bark.min); b.Add(Vector3.down * 1f + s * (.7f * f), s * f, Bark(0f, .35f, bark, lite), new Vector2(Atlas.Bark.xMax, Atlas.Bark.yMin));
                    if (f > 0) b.Quad(k, k + 1, k + 2, k + 3); else b.Quad(k, k + 3, k + 2, k + 1);
                }
            }
            (Vector3 c, Vector3 r)[] crowns = kind == 0
                ? new[] { (new Vector3(.8f, 24.2f, .4f), new Vector3(6f, 2.9f, 5.6f)), (new Vector3(-4.8f, 21.4f, 1.6f), new Vector3(4f, 2.1f, 3.8f)), (new Vector3(5.2f, 21f, -1.8f), new Vector3(3.9f, 2.1f, 3.9f)), (new Vector3(.6f, 20.4f, 4.9f), new Vector3(3.6f, 1.9f, 3.4f)), (new Vector3(-.6f, 20.8f, -4.8f), new Vector3(3.8f, 2f, 3.5f)), (new Vector3(3.2f, 15.6f, 1.2f), new Vector3(2.1f, 1.2f, 2f)) }
                : new[] { (new Vector3(-1.4f, 20f, .4f), new Vector3(5f, 3.2f, 4.8f)), (new Vector3(-5f, 17f, -1f), new Vector3(3.5f, 2.1f, 3.3f)), (new Vector3(2.8f, 17f, 2.2f), new Vector3(3.6f, 2.2f, 3.5f)), (new Vector3(-.6f, 15.8f, -3.8f), new Vector3(3.2f, 1.9f, 3f)), (new Vector3(-3.2f, 12f, 1.6f), new Vector3(1.9f, 1.1f, 1.8f)) };
            int cards = lod == 0 ? 17 : lod == 1 ? 8 : 4; float size = lod == 0 ? .46f : lod == 1 ? .66f : 1.02f;
            for (int i = 0; i < crowns.Length; i++)
            {
                var (c, r) = crowns[i]; if (lod == 2 && i >= 3) break;
                if (lod < 2) b.Tube(Path(Vector3.Lerp(trunk[0], top, Mathf.Clamp01((c.y - 5.5f) / h)), c - Vector3.up * r.y * .3f, Vector3.down * .7f, lod == 0 ? 3 : 2), t => Mathf.Lerp(.3f, .12f, t), lod == 0 ? 5 : 3, (t, a) => Ao(lite, .7f), .1f, .3f);
                Crown(b, c, r, i == 0 ? cards + 5 : cards, size * r.x, low, high, Atlas.Leaves, .32f, true, lod == 0 ? 7 : lod == 1 ? 5 : 4);
            }
            if (lod < 2) for (int i = 0; i < 5; i++)
            {
                var (c, r) = crowns[1 + i % (crowns.Length - 2)]; float a = F(0f, 6.28f), len = F(4f, 8f), w = F(.35f, .55f);
                Vector3 p = c + new Vector3(Mathf.Cos(a) * r.x * .7f, -r.y * .4f - len * .5f, Mathf.Sin(a) * r.z * .7f), right = new Vector3(Mathf.Cos(a * 3f), 0f, Mathf.Sin(a * 3f));
                b.Card(p, right * w, Vector3.up * (len * .5f), Atlas.Vine, new Vector3(right.z, .4f, -right.x), Ao(low, .6f), Ao(low, .55f), .7f, .6f);
            }
            return b;
        }

        /// <summary>A medium bushy tree, leaves almost down to the ground; filler for river banks.</summary>
        static MeshBrush Broad(int lod, Color low, Color high)
        {
            var b = new MeshBrush(); var top = new Vector3(F(-.6f, .6f), 7.5f, F(-.6f, .6f));
            b.Tube(Path(Vector3.down, top, new Vector3(.5f, 0f, .2f), lod == 0 ? 5 : 2), t => Mathf.Lerp(.5f, .2f, t) * (1f + .8f * Mathf.Exp(-t * 14f)), lod == 0 ? 7 : lod == 1 ? 4 : 3, (t, a) => Bark(t, .5f, BarkDark, BarkLight), 0f, .1f);
            var crowns = new List<(Vector3, Vector3)> { (new Vector3(0f, 10.4f, 0f), new Vector3(3.3f, 2.6f, 3.2f)) };
            for (int i = 0; i < 5; i++) { float a = i * 1.2566f + F(-.3f, .3f); crowns.Add((new Vector3(Mathf.Cos(a) * F(2.4f, 3.2f), F(5.6f, 8.8f), Mathf.Sin(a) * F(2.4f, 3.2f)), new Vector3(F(2f, 2.7f), F(1.5f, 2.1f), F(2f, 2.7f)))); }
            int cards = lod == 0 ? 15 : lod == 1 ? 6 : 4; float size = lod == 0 ? .48f : lod == 1 ? .74f : 1.1f;
            for (int i = 0; i < crowns.Count; i++) { if (lod == 2 && i > 2) break; Crown(b, crowns[i].Item1, crowns[i].Item2, cards, size * crowns[i].Item2.x, low, high, Atlas.Leaves, .22f, true, lod == 0 ? 7 : lod == 1 ? 5 : 4); }
            return b;
        }

        static MeshBrush PalmTree(int lod, float h, float lean, int fronds, float len, Color low, Color high, bool nuts)
        {
            var b = new MeshBrush(); var path = new List<Vector3>(); int seg = lod == 0 ? 9 : lod == 1 ? 4 : 2;
            for (int i = 0; i <= seg; i++) { float t = i / (float)seg; path.Add(new Vector3(lean * Mathf.Pow(t, 1.8f), -1f + (h + 1f) * t, lean * .15f * Mathf.Sin(t * 3f))); }
            var top = path[^1]; Color dark = nuts ? H("86705A") : H("6F6350"), lite = nuts ? H("BBA486") : H("A09276");
            b.Tube(path, t => Mathf.Lerp(.3f, .17f, t) * (1f + .9f * Mathf.Exp(-t * 18f)), lod == 0 ? 8 : lod == 1 ? 5 : 3, (t, a) => Ao(Color.Lerp(dark, lite, t) * (lod == 0 && Mathf.Repeat(t * 14f, 1f) < .3f ? .82f : 1f), Mathf.Lerp(.7f, .95f, t)), 0f, .35f, null, 2.2f);
            int n = lod == 0 ? fronds : lod == 1 ? 10 : 7;
            for (int i = 0; i < n; i++)
            {
                float ring = i / (float)n, a = i * 2.39996f + F(-.15f, .15f), el = Mathf.Lerp(62f, -18f, ring) + F(-6f, 6f); var d = Quaternion.Euler(-el, a * Mathf.Rad2Deg, 0f) * Vector3.forward;
                float l = len * Mathf.Lerp(.82f, 1.05f, ring) * F(.92f, 1.08f);
                b.Frond(top + d * .15f, d, l, lod == 2 ? 1.25f : 1f, l * Mathf.Lerp(.42f, .3f, ring), .22f, Atlas.Palm, Ao(Color.Lerp(high, low, ring * .8f), Mathf.Lerp(.9f, .55f, ring)), Ao(Vary(Color.Lerp(high, low, ring * .6f), .08f), Mathf.Lerp(1f, .75f, ring)), lod == 0 ? 5 : lod == 1 ? 3 : 2, .75f, F(-14f, 14f));
            }
            if (nuts && lod < 2) for (int i = 0; i < 6; i++) { float a = i * 1.05f; b.Blob(top + new Vector3(Mathf.Cos(a) * .32f, -.28f - (i % 2) * .16f, Mathf.Sin(a) * .32f), Vector3.one * .2f, 6, 4, d => Ao(Color.Lerp(H("7E6A34"), H("A9A24C"), d.y * .5f + .5f), .85f), .35f, Atlas.Solid); }
            return b;
        }

        static MeshBrush Mangrove(int lod)
        {
            var b = new MeshBrush(); Color rootC = H("86705A"), dark = H("5F5040");
            var hub = new Vector3(0f, 2.6f, 0f);
            int n = lod == 0 ? 11 : 6;
            for (int i = 0; i < n; i++) { float a = i * 2.39996f, r = F(1.6f, 3.2f); var foot = new Vector3(Mathf.Cos(a) * r, -1.6f, Mathf.Sin(a) * r); b.Tube(Path(hub + Vector3.up * F(-.5f, .7f), foot, new Vector3(Mathf.Cos(a), .55f, Mathf.Sin(a)) * F(.4f, .8f), lod == 0 ? 5 : 3), t => Mathf.Lerp(.15f, .08f, t), lod == 0 ? 5 : 3, (t, q) => Ao(Color.Lerp(rootC, dark, Mathf.Clamp01(t * 1.4f - .3f)), Mathf.Lerp(.6f, .9f, t))); }
            b.Tube(Path(hub + Vector3.down * .4f, new Vector3(.5f, 6f, .2f), Vector3.right * .3f, 3), t => Mathf.Lerp(.24f, .12f, t), 6, (t, a) => Ao(rootC, .75f), 0f, .1f);
            (Vector3, Vector3)[] c = { (new Vector3(.4f, 6.9f, 0f), new Vector3(2.7f, 1.7f, 2.6f)), (new Vector3(-1.7f, 5.4f, .8f), new Vector3(1.9f, 1.2f, 1.8f)), (new Vector3(1.9f, 5.2f, -.7f), new Vector3(1.9f, 1.2f, 1.8f)), (new Vector3(.2f, 4.9f, 1.9f), new Vector3(1.6f, 1f, 1.6f)) };
            foreach (var (p, r) in c) Crown(b, p, r, lod == 0 ? 14 : 6, (lod == 0 ? .5f : .75f) * r.x, H("486B34"), H("98B052"), Atlas.Leaves, .15f, true, lod == 0 ? 7 : 5);
            return b;
        }

        static MeshBrush TreeFern(int lod)
        {
            var b = new MeshBrush(); var top = new Vector3(.3f, 3.4f, 0f);
            b.Tube(Path(Vector3.down * .6f, top, Vector3.right * .2f, lod == 0 ? 4 : 2), t => Mathf.Lerp(.24f, .16f, t), lod == 0 ? 6 : 4, (t, a) => Ao(Color.Lerp(H("4C3E30"), H("6B573F"), t), .7f), 0f, .1f);
            int n = lod == 0 ? 13 : 8;
            for (int i = 0; i < n; i++) { float ring = i / (float)n; var d = Quaternion.Euler(-Mathf.Lerp(55f, 6f, ring), i * 137.5f, 0f) * Vector3.forward; b.Frond(top, d, F(2.5f, 3.3f), .62f, 1.2f, .15f, Atlas.Fern, Ao(H("5C8136"), .7f), Ao(Vary(H("9DB953"), .08f), 1f), lod == 0 ? 4 : 2, .3f); }
            return b;
        }
        static MeshBrush Fern(int lod)
        {
            var b = new MeshBrush(); int n = lod == 0 ? 10 : 6;
            for (int i = 0; i < n; i++) { float ring = i / (float)n; var d = Quaternion.Euler(-Mathf.Lerp(68f, 18f, ring), i * 137.5f, 0f) * Vector3.forward; b.Frond(Vector3.down * .1f, d, F(1.2f, 1.75f), .36f, .75f, .15f, Atlas.Fern, Ao(H("4A6B2E"), .45f), Ao(Vary(H("94B24E"), .1f), 1f), lod == 0 ? 3 : 2, .15f); }
            return b;
        }
        static MeshBrush Banana(int lod)
        {
            var b = new MeshBrush(); int n = lod == 0 ? 9 : 6; b.Tube(Path(Vector3.down * .5f, Vector3.up * 1.8f, Vector3.zero, 2), t => Mathf.Lerp(.2f, .12f, t), 5, (t, a) => Ao(H("8C9550"), .7f));
            for (int i = 0; i < n; i++) { float ring = i / (float)n; var d = Quaternion.Euler(-Mathf.Lerp(76f, 22f, ring), i * 137.5f + F(-14f, 14f), 0f) * Vector3.forward; b.Frond(Vector3.up * F(1.2f, 1.8f), d, F(2.2f, 3.1f), .62f, 1.35f, .22f, Atlas.Banana, Ao(H("62893A"), .65f), Ao(Vary(H("A6C05A"), .08f), 1f), lod == 0 ? 4 : 2, .35f, F(-25f, 25f)); }
            return b;
        }
        static MeshBrush Bush(int lod, Color low, Color high, bool flowers)
        {
            var b = new MeshBrush(); (Vector3, Vector3)[] c = { (new Vector3(0f, 1f, 0f), new Vector3(1.6f, 1.25f, 1.5f)), (new Vector3(1.4f, .6f, .5f), new Vector3(1.15f, .85f, 1.1f)), (new Vector3(-1.2f, .55f, -.6f), new Vector3(1.2f, .85f, 1.1f)) };
            foreach (var (p, r) in c) { Crown(b, p, r, lod == 0 ? 12 : 5, (lod == 0 ? .55f : .85f) * r.x, low, high, Atlas.Leaves, .1f, true, lod == 0 ? 6 : 5); if (flowers) Crown(b, p + Vector3.up * .15f, r * 1.02f, lod == 0 ? 9 : 4, .34f, H("E9DCC8"), H("FFF4E4"), Atlas.Flowers, .1f, false); }
            return b;
        }
        static MeshBrush Grass(int lod)
        {
            var b = new MeshBrush(); for (int i = 0; i < 4; i++) { float a = i * .785f + .2f; var r = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); b.Card(new Vector3(F(-.4f, .4f), .48f, F(-.4f, .4f)), r * F(.75f, 1f), Vector3.up * F(.5f, .66f), Atlas.Grass, Vector3.up, Ao(H("6C8238"), .55f), Ao(H("B4BE5C"), 1f), .12f, .6f); }
            return b;
        }
        static MeshBrush Reed(int lod)
        {
            var b = new MeshBrush(); for (int i = 0; i < 4; i++) { float a = i * .785f; var r = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); b.Card(new Vector3(F(-.5f, .5f), 1.05f, F(-.5f, .5f)), r * F(.7f, 1f), Vector3.up * F(1.1f, 1.5f), Atlas.Grass, new Vector3(0f, 1f, 0f), Ao(H("66803C"), .5f), Ao(H("AFC062"), 1f), .3f, .5f); }
            return b;
        }
        static MeshBrush Rock(int lod, int kind)
        {
            var b = new MeshBrush(); Vector3 o = new Vector3(F(0f, 50f), F(0f, 50f), F(0f, 50f)); int s = lod == 0 ? 14 : 8, r = lod == 0 ? 9 : 5;
            float Bump(Vector3 d) { d += o; float n = Mathf.PerlinNoise(d.x * 1.3f + d.y, d.z * 1.3f) * .5f + Mathf.PerlinNoise(d.y * 2.6f, d.x * 2.6f + d.z) * .3f; return .66f + n * .75f; }
            Color C(Vector3 d) => Ao(Color.Lerp(H("99958A"), H("8FA152"), Mathf.SmoothStep(0f, .8f, Mathf.InverseLerp(.35f, 1.05f, d.y + Mathf.PerlinNoise(d.x * 3f + 9f, d.z * 3f + 5f) * .8f - .4f))), Mathf.Lerp(.5f, 1f, Mathf.Clamp01(d.y + .75f)));
            b.Blob(new Vector3(0f, .35f, 0f), kind == 0 ? new Vector3(1.5f, 1.05f, 1.25f) : new Vector3(1f, 1.7f, 1.1f), s, r, C, 0f, Atlas.Solid, Bump);
            if (kind == 1) b.Blob(new Vector3(1.1f, .1f, .5f), new Vector3(.8f, .7f, .75f), s, r, C, 0f, Atlas.Solid, Bump);
            return b;
        }
        static MeshBrush Pebbles(int lod)
        {
            var b = new MeshBrush(); for (int i = 0; i < 7; i++) { float a = i * 2.4f, r = F(.2f, 1.4f), s = F(.12f, .34f); b.Blob(new Vector3(Mathf.Cos(a) * r, .03f, Mathf.Sin(a) * r), new Vector3(s * 1.3f, s * .7f, s), 6, 4, d => Ao(Color.Lerp(H("8E8673"), H("B9AF98"), d.y * .5f + .5f), Mathf.Lerp(.5f, 1f, d.y * .5f + .5f)), 0f, Atlas.Solid); }
            return b;
        }
        static MeshBrush Log(int lod)
        {
            var b = new MeshBrush(); b.Tube(Path(new Vector3(-3.4f, .3f, 0f), new Vector3(3.4f, .7f, .4f), Vector3.up * .25f, 6), t => Mathf.Lerp(.5f, .34f, t), 9, (t, a) => Ao(Color.Lerp(BarkDark, BarkMoss, Mathf.Clamp01(Mathf.Sin(a) * 1.2f)), .85f), 0f, 0f, null, 5f, null, true);
            b.Tube(Path(new Vector3(1f, .6f, .1f), new Vector3(1.8f, 1.9f, .9f), Vector3.zero, 2), t => Mathf.Lerp(.16f, .07f, t), 5, (t, a) => Ao(BarkLight, .8f), 0f, 0f, null, 5f, null, true);
            for (int i = 0; i < 4; i++) b.Frond(new Vector3(F(-2.4f, 2f), .8f, 0f), Quaternion.Euler(-50f, i * 95f, 0f) * Vector3.forward, .9f, .25f, .4f, .1f, Atlas.Fern, Ao(H("5C7F36"), .6f), Ao(H("9DB953"), 1f), 2, .1f);
            return b;
        }
        /// <summary>A group of tree crowns for distant hills, one cheap mesh standing in for a dozen trees.</summary>
        static MeshBrush Clump(int lod)
        {
            var b = new MeshBrush(); int n = lod == 0 ? 6 : 4;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.39996f, r = Mathf.Sqrt(i / (float)n) * 8.5f, s = F(4.2f, 6.2f); var c = new Vector3(Mathf.Cos(a) * r, F(3f, 7.5f), Mathf.Sin(a) * r);
                Crown(b, c, new Vector3(s, s * .82f, s), lod == 0 ? 8 : 4, s * (lod == 0 ? .66f : .95f), H("41602F"), Vary(H("86A04A"), .16f), Atlas.Leaves, .25f, true, lod == 0 ? 6 : 4, .3f);
            }
            return b;
        }
        /// <summary>Mountain pine: twisting trunk, flat layered crown.</summary>
        static MeshBrush Pine(int lod)
        {
            var b = new MeshBrush(); var pts = new List<Vector3> { new Vector3(0f, -1f, 0f), new Vector3(.25f, 2f, .1f), new Vector3(-.2f, 4.4f, .2f), new Vector3(.5f, 6.8f, 0f), new Vector3(1.1f, 9f, .2f) };
            b.Tube(pts, t => Mathf.Lerp(.34f, .1f, t) * (1f + .6f * Mathf.Exp(-t * 14f)), lod == 0 ? 7 : lod == 1 ? 5 : 3, (t, a) => Ao(Color.Lerp(H("5F4838"), H("98735A"), t), .8f), 0f, .1f);
            (float y, float a, float r)[] pads = { (9.4f, 0f, 1.9f), (8.1f, 200f, 2.3f), (7.2f, 60f, 2.5f), (5.9f, 280f, 2.9f), (5f, 130f, 2.6f), (3.9f, 10f, 2.2f) };
            for (int i = 0; i < pads.Length; i++)
            {
                if (lod == 2 && i == 5) break; var (y, a, r) = pads[i]; float t = Mathf.Clamp01((y + 1f) / 10f); var hub = Vector3.Lerp(pts[(int)(t * 3.99f)], pts[Mathf.Min(4, (int)(t * 3.99f) + 1)], t * 3.99f % 1f); var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward; var c = hub + d * (i == 0 ? 0f : r * .75f) + Vector3.up * .3f;
                if (i > 0 && lod < 2) b.Tube(Path(hub + Vector3.down * .5f, c - Vector3.up * .15f, Vector3.down * .2f, 2), q => Mathf.Lerp(.12f, .05f, q), 4, (q, w) => Ao(H("7C5E49"), .7f));
                Crown(b, c, new Vector3(r, r * .3f, r * .9f), lod == 0 ? 13 : lod == 1 ? 7 : 4, r * (lod == 0 ? .42f : lod == 1 ? .6f : .85f), H("3D5F45"), H("86A65A"), Atlas.Needles, .12f, true, lod == 0 ? 7 : 5, .4f);
            }
            return b;
        }
        static MeshBrush Pandan(int lod)
        {
            var b = new MeshBrush(); int n = lod == 0 ? 16 : 9;
            for (int i = 0; i < n; i++) { float ring = i / (float)n; var d = Quaternion.Euler(-Mathf.Lerp(80f, 14f, ring), i * 137.5f, 0f) * Vector3.forward; b.Frond(Vector3.up * .3f, d, F(1.5f, 2.3f), .2f, .9f, -.35f, Atlas.Banana, Ao(H("6B8440"), .5f), Ao(Vary(H("B9C468"), .1f), 1f), lod == 0 ? 3 : 2, .15f); }
            return b;
        }
        static MeshBrush VineCurtain(int lod)
        {
            var b = new MeshBrush(); for (int i = 0; i < 7; i++) { float l = F(3f, 7f); b.Card(new Vector3(F(-2.4f, 2.4f), -l * .5f, F(-.4f, .4f)), Quaternion.Euler(0f, F(-50f, 50f), 0f) * Vector3.right * F(.35f, .6f), Vector3.up * l * .5f, Atlas.Vine, new Vector3(0f, .5f, -.8f), Ao(H("6F8E42"), .9f), Ao(H("4F6E34"), .6f), .6f, .6f); }
            return b;
        }
    }
}
