using System;
using System.Collections.Generic;
using Acuan.Core.Art;
using UnityEngine;

namespace Acuan.World.EditorTools
{
    /// <summary>Benda raksasa dan benda unik: landmark, menara karst, paus, perahu, ikan emas, sasaran, paket.</summary>
    static class LandmarkBaker
    {
        static System.Random rnd = new System.Random(5);
        static float F(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        static Color H(string h) => WorldLook.Hex(h);
        static Color Ao(Color c, float a) { c.a = a; return c; }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Bake(Action<Mesh> save)
        {
            void S(string n, MeshBrush b) => save(b.ToMesh(n));
            rnd = new System.Random(5);
            S("pohon_purba", AncientTree(74)); S("pohon_purba_far", AncientTree(34)); S("pohon_purba_mid", AncientTree(48));
            S("jembatan_akar", RootBridge()); S("gerbang_karst", KarstGate(78)); S("cadas_terbalik", ReverseFallsRock());
            for (int i = 0; i < 3; i++) { S("tower" + (i + 1) + "_0", Tower(i, 46)); S("tower" + (i + 1) + "_1", Tower(i, 22)); S("tower" + (i + 1) + "_2", Tower(i, 13)); }
            S("mercusuar", Lighthouse()); S("mercusuar_lampu", LighthouseLamp());
            S("paus", Whale()); S("lumba", Dolphin()); S("pinisi", Pinisi()); S("lentera", LanternPost()); S("bola_lentera", LanternGlow());
            S("fish", Fish()); S("package", Package());
        }

        // ---------- alat ----------
        static float N3(Vector3 p) => (Mathf.PerlinNoise(p.x + 31.4f, p.y + 17.1f) + Mathf.PerlinNoise(p.y + 5.3f, p.z + 71.7f) + Mathf.PerlinNoise(p.z + 43.9f, p.x + 11.2f)) / 3f - .5f;
        static void Sculpt(MeshBrush b, Bounds bounds, int res, Func<Vector3, float> sdf, Func<Vector3, Vector3, Color> color)
        {
            var m = SdfMesher.Build("s", bounds, res, sdf, color); var v = m.vertices; var n = m.normals; var c = m.colors; int start = b.pos.Count; Vector2 mid = Atlas.Solid.center;
            for (int i = 0; i < v.Length; i++) b.Add(v[i], n[i], c[i], mid);
            foreach (int t in m.triangles) b.tri.Add(start + t);
            UnityEngine.Object.DestroyImmediate(m);
        }
        static Bounds Box(Vector3 min, Vector3 max) { var b = new Bounds(); b.SetMinMax(min, max); return b; }
        static float Chain(Vector3 p, Vector3[] pts, float[] r, float k)
        {
            float d = 1e9f; for (int i = 0; i < pts.Length - 1; i++) d = Sdf.Smooth(d, Sdf.Capsule(p, pts[i], pts[i + 1], r[i], r[i + 1]), k); return d;
        }
        /// <summary>Tumbuhan ditempel pada permukaan yang menghadap ke atas, supaya batu terlihat berlumut dan hidup.</summary>
        static void Dress(MeshBrush b, int count, float minUp, float minY, float size, Color low, Color high, Rect rect, bool crowns)
        {
            int n = b.pos.Count, placed = 0;
            for (int tries = 0; tries < count * 60 && placed < count; tries++)
            {
                int i = rnd.Next(n); if (b.nor[i].y < minUp || b.pos[i].y < minY) continue; placed++;
                float s = size * F(.7f, 1.35f); Vector3 p = b.pos[i];
                if (crowns) PlantBaker.Crown(b, p + Vector3.up * s * .35f, V(s, s * .7f, s), 7, s * .75f, low, high, rect, .12f, true, 5);
                else if (rect == Atlas.Fern) for (int k = 0; k < 4; k++) b.Frond(p, Quaternion.Euler(F(-60f, -20f), k * 90f + s * 200f, 0f) * Vector3.forward, s * 1.5f, s * .34f, s * .6f, .12f, rect, Ao(low, .6f), Ao(high, 1f), 2, .1f);
                else { float a = F(0f, 6.28f); b.Card(p + b.nor[i] * s * .3f, V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * s, V(0f, s * .7f, 0f), rect, Vector3.Slerp(b.nor[i], Vector3.up, .5f), Ao(low, .7f), Ao(high, 1f), .1f, .5f); }
            }
        }
        static void Vines(MeshBrush b, Vector3 top, float length, float width, Color c)
        {
            float a = F(0f, 3.14f); var r = V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * width; int k = Mathf.Max(1, Mathf.RoundToInt(length / (width * 9f)));
            for (int i = 0; i < k; i++) { float h = length / k; b.Card(top + Vector3.down * (h * (i + .5f)), r, Vector3.up * h * .52f, Atlas.Vine, V(r.z, .5f, -r.x), Ao(c, .75f), Ao(c, .85f), .4f + i * .3f, .5f); }
        }

        // ---------- dunia 1 ----------
        static MeshBrush AncientTree(int res)
        {
            rnd = new System.Random(12); var b = new MeshBrush(); bool far = res < 50;
            Vector3[] trunk = { V(0f, -4f, 0f), V(0f, 9f, 0f), V(1.2f, 24f, .4f), V(.2f, 40f, 0f) }; float[] tr = { 7.6f, 5.8f, 4.1f, 3.2f };
            var roots = new List<(Vector3[] p, float[] r)>();
            for (int i = 0; i < 10; i++)
            {
                float a = (i + .5f) * .628f + F(-.13f, .13f), l = F(15f, 21f); if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, -90f)) < 20f) a += .35f; // depan dibiarkan terbuka untuk rongga
                var d = V(Mathf.Cos(a), 0f, Mathf.Sin(a)); var s = V(-d.z, 0f, d.x) * F(-3f, 3f);
                roots.Add((new[] { d * 3f + Vector3.up * F(8f, 12f), d * 7.5f + Vector3.up * 3.4f, d * l * .72f + s + Vector3.up * 1.1f, d * l + s * 1.6f + Vector3.down * 1.6f }, new[] { 2.3f, 1.9f, 1.3f, .7f }));
            }
            var hubs = new List<(Vector3 c, Vector3 r)>
            {
                (V(0f, 60f, 0f), V(12.5f, 6.6f, 12f)), (V(-13f, 52f, 3f), V(9.5f, 5.2f, 9f)), (V(13f, 53f, -3f), V(9.8f, 5.4f, 9.2f)), (V(3f, 51f, 13f), V(9.4f, 5f, 9f)), (V(-3f, 52f, -13f), V(9.6f, 5.1f, 9f)),
                (V(-19f, 43f, -7f), V(7f, 3.8f, 6.8f)), (V(19f, 44f, 8f), V(7.4f, 4f, 7f)), (V(-10f, 42f, 15f), V(6.6f, 3.6f, 6.4f)), (V(13f, 42f, -14f), V(6.8f, 3.7f, 6.4f)), (V(-6f, 65f, 5f), V(7f, 4.2f, 7f)), (V(7f, 66f, -4f), V(7f, 4.4f, 7f))
            };
            var limbs = new List<(Vector3[] p, float[] r)>();
            for (int i = 0; i < 9; i++) { var c = hubs[i].c; var from = Vector3.Lerp(trunk[2], trunk[3], i < 5 ? .85f : .25f); limbs.Add((new[] { from, Vector3.Lerp(from, c, .5f) + V(0f, -2.4f, 0f), c + Vector3.down * 1.5f }, new[] { i < 5 ? 2.2f : 1.7f, 1.4f, .7f })); }
            float Sd(Vector3 p)
            {
                float ang = Mathf.Atan2(p.z, p.x); float d = Chain(p, trunk, tr, 1.5f) - (Mathf.Sin(ang * 6f + p.y * .16f) * .55f + Mathf.Sin(ang * 11f - p.y * .1f) * .22f) * Mathf.Clamp01(1.1f - p.y / 48f);
                foreach (var (q, r) in roots) if (p.y < 16f) d = Sdf.Smooth(d, Chain(p, q, r, 1.2f), 2.6f);
                if (p.y > 20f) foreach (var (q, r) in limbs) d = Sdf.Smooth(d, Chain(p, q, r, .8f), 2f);
                float hole = Sdf.Ellipsoid(p, V(0f, 5.4f, -7.4f), V(3.5f, 7.6f, 7.8f)); d = Sdf.Cut(d, hole, 1.4f);
                return d + N3(p * .55f) * .5f;
            }
            Color dark = H("5C4A39"), lite = H("A08B6C"), moss = H("7E9240");
            Color C(Vector3 p, Vector3 n)
            {
                float ang = Mathf.Atan2(p.z, p.x); float groove = Mathf.Sin(ang * 6f + p.y * .16f) * .5f + .5f; var c = Color.Lerp(dark, lite, groove * .5f + p.y / 90f + N3(p * .4f) * .6f);
                c = Color.Lerp(c, moss, Mathf.Clamp01(Mathf.SmoothStep(.15f, .7f, n.y + N3(p * .3f) * .9f) * 1.1f + (p.y < 7f ? .25f : 0f))); float inside = Mathf.Clamp01(-Sdf.Ellipsoid(p, V(0f, 5.4f, -7.4f), V(3.9f, 8f, 8.2f)) * .8f);
                c = Color.Lerp(c, H("C98A3E"), inside * Mathf.Clamp01(1f - p.y / 11f) * .9f); return Ao(c, Mathf.Lerp(Mathf.Clamp01(.5f + p.y * .035f + groove * .25f), .55f, inside));
            }
            Sculpt(b, Box(V(-24f, -4f, -24f), V(24f, 62f, 24f)), res, Sd, C);
            Color low = H("3F6230"), high = H("93AE4B");
            if (!far) Dress(b, 60, .45f, 1.5f, 1.5f, H("4C6D2E"), H("9DB953"), Atlas.Fern, false);
            foreach (var (c, r) in hubs) PlantBaker.Crown(b, c, r, res < 40 ? 14 : far ? 28 : 62, r.x * (res < 40 ? .62f : far ? .44f : .3f), low, high, Atlas.Leaves, .5f, true, far ? 7 : 10, .32f);
            if (!far)
            {
                foreach (var (c, r) in hubs) for (int i = 0; i < 6; i++) { float a = F(0f, 6.28f), q = F(.4f, .9f); Vines(b, c + V(Mathf.Cos(a) * r.x * q, -r.y * .45f, Mathf.Sin(a) * r.z * q), F(6f, 17f), F(.55f, .9f), Color.Lerp(low, high, F(.1f, .6f))); }
            }
            return b;
        }

        /// <summary>Jembatan akar hidup, dirajut dari tabung berpilin. Rentang acuan 120 m pada sumbu X; diregangkan saat dipasang.</summary>
        static MeshBrush RootBridge()
        {
            rnd = new System.Random(23); var b = new MeshBrush(); Color dark = H("5E4B39"), lite = H("9C866A"), moss = H("83973F");
            Vector3 Deck(float t) => V((t - .5f) * 124f, 25f + 8f * Mathf.Sin(t * Mathf.PI), 0f);
            void Strand(Func<float, Vector3> f, float r0, float r1, int seg, int sides) { var l = new List<Vector3>(); for (int i = 0; i <= seg; i++) l.Add(f(i / (float)seg)); b.Tube(l, t => Mathf.Lerp(r1, r0, Mathf.Abs(t - .5f) * 2f), sides, (t, a) => Ao(Color.Lerp(Color.Lerp(dark, lite, .3f + .4f * Mathf.Sin(a * 3f + t * 30f)), moss, Mathf.Clamp01(Mathf.PerlinNoise(t * 22f, a) * 1.6f - .5f)), .8f), 0f, 0f, null, 6f); }
            for (int k = 0; k < 11; k++)
            {
                float ph = k * .571f, tw = k % 2 == 0 ? 5f : -4f, rad = 1.5f + (k % 3) * .45f, w = 1f + (k % 4) * .25f;
                Strand(t => Deck(t) + V(0f, Mathf.Sin(ph + t * tw * 6.28f) * rad * .75f + 2.2f * Mathf.Pow(Mathf.Abs(t - .5f) * 2f, 3f) * Mathf.Sin(ph * 2f), Mathf.Cos(ph + t * tw * 6.28f) * rad * 1.7f * (1f + Mathf.Pow(Mathf.Abs(t - .5f) * 2f, 4f))), .95f * w, .5f * w, 46, 6);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float z = s * 3.4f; Strand(t => Deck(t) + V(0f, 3.6f + Mathf.Pow(Mathf.Abs(t - .5f) * 2f, 2f) * 5f + Mathf.Sin(t * 40f) * .25f, z), .6f, .3f, 40, 5);
                for (int i = 1; i < 26; i++) { float t = i / 26f, t2 = t + F(-.02f, .02f); Strand(u => Vector3.Lerp(Deck(t) + V(0f, 0f, s * 2f), Deck(t2) + V(0f, 3.6f + Mathf.Pow(Mathf.Abs(t - .5f) * 2f, 2f) * 5f, z), u), .22f, .14f, 2, 4); }
                // akar yang menjulur turun ke tepian
                for (int i = 0; i < 6; i++) { float t = i / 5f, x = s * Mathf.Lerp(46f, 62f, t); Strand(u => V(Mathf.Lerp(x, x + s * F(1f, 1.2f) * 5f, u), Mathf.Lerp(26f, -2f, u), Mathf.Sin(i * 2.4f) * 4f + Mathf.Sin(u * 5f + i) * .8f), .9f, .5f, 8, 5); }
            }
            Color low = H("4B6E30"), high = H("9CB650");
            for (int i = 0; i < 46; i++) { float t = F(.03f, .97f); Vines(b, Deck(t) + V(0f, -1f, F(-2.6f, 2.6f)), F(3f, 10f) * (1f - .4f * Mathf.Sin(t * Mathf.PI)), F(.45f, .75f), Color.Lerp(low, high, F(.1f, .7f))); }
            for (int i = 0; i < 26; i++) { float t = F(.02f, .98f); float s = F(1f, 2f) * (1f + Mathf.Abs(t - .5f)); PlantBaker.Crown(b, Deck(t) + V(0f, 1.6f, F(-3.4f, 3.4f)), V(s, s * .7f, s), 9, s * .6f, low, high, Atlas.Leaves, .15f, true, 5); }
            for (int i = 0; i < 26; i++) { float t = F(.02f, .98f); var d = Quaternion.Euler(-35f, F(0f, 360f), 0f) * Vector3.forward; for (int k = 0; k < 4; k++) b.Frond(Deck(t) + V(0f, 1.6f, F(-3f, 3f)), Quaternion.Euler(0f, k * 90f, 0f) * d, 2.4f, .5f, 1.4f, .1f, Atlas.Fern, Ao(low, .7f), Ao(high, 1f), 2, .3f); }
            return b;
        }

        // ---------- dunia 2 ----------
        static readonly Color RockDark = H("7E7F7C"), RockLite = H("C9C4B2"), RockMoss = H("7F9C48");
        static Color Karst(Vector3 p, Vector3 n, float mossUp = .3f)
        {
            float streak = Mathf.PerlinNoise(p.x * .35f + p.z * .3f + 40f, p.y * .035f + 3f), band = Mathf.PerlinNoise(p.y * .22f, p.x * .03f + 9f);
            var c = Color.Lerp(RockDark, RockLite, Mathf.Clamp01(streak * .85f + band * .35f - .05f)); c = Color.Lerp(c, H("A98C6A"), Mathf.Clamp01(Mathf.PerlinNoise(p.x * .08f + 7f, p.y * .05f) * 1.6f - .95f));
            c = Color.Lerp(c, RockMoss, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(mossUp, mossUp + .35f, n.y + N3(p * .12f) * .8f))); return Ao(c, Mathf.Clamp01(.72f + n.y * .3f + (streak - .5f) * .5f));
        }
        static float Flutes(Vector3 p, float f) => (Mathf.PerlinNoise(p.x * f + 20f, p.z * f + p.y * .02f + 60f) - .5f) * 2f;
        static MeshBrush Tower(int kind, int res)
        {
            rnd = new System.Random(40 + kind); var b = new MeshBrush(); float h = kind == 0 ? 92f : kind == 1 ? 66f : 78f;
            var cols = new List<(Vector3 a, Vector3 b, float r0, float r1)>();
            if (kind == 0) { cols.Add((V(0f, -30f, 0f), V(1f, 78f, 0f), 17f, 10.5f)); cols.Add((V(-13f, -30f, 5f), V(-11f, 48f, 4f), 12f, 7f)); cols.Add((V(12f, -30f, -6f), V(10f, 34f, -5f), 11f, 6f)); }
            else if (kind == 1) { cols.Add((V(0f, -30f, 0f), V(-1f, 50f, 0f), 20f, 13f)); cols.Add((V(17f, -30f, 5f), V(15f, 30f, 3f), 13f, 8.5f)); }
            else { cols.Add((V(-7f, -30f, 0f), V(-6f, 66f, 1f), 12f, 7.5f)); cols.Add((V(8f, -30f, 3f), V(9f, 44f, 2f), 12.5f, 8f)); cols.Add((V(2f, -30f, -10f), V(2f, 22f, -8f), 11f, 6f)); }
            float Sd(Vector3 p) { float d = 1e9f; foreach (var c in cols) d = Sdf.Smooth(d, Sdf.Capsule(p, c.a, c.b, c.r0, c.r1), 5f); return d + Flutes(p, .16f) * 2.2f + Flutes(p + V(9f, 0f, 3f), .37f) * .9f + (Mathf.PerlinNoise(p.y * .11f, 4f) - .5f) * 4.2f; }
            Sculpt(b, Box(V(-31f, -26f, -27f), V(31f, h, 27f)), res, Sd, (p, n) => Karst(p, n));
            Dress(b, res > 40 ? 26 : res > 20 ? 12 : 5, .55f, 14f, res > 40 ? 3.2f : 4.4f, H("4C6E3C"), H("93B052"), Atlas.Leaves, true);
            if (res > 20) Dress(b, 18, .25f, 6f, 3f, H("5A7C40"), H("93B052"), Atlas.Vine, false);
            return b;
        }

        /// <summary>Gerbang karst: bukaan acuan 124 m x 76 m.</summary>
        static MeshBrush KarstGate(int res)
        {
            rnd = new System.Random(61); var b = new MeshBrush();
            var stal = new List<(Vector3, float)>(); for (int i = 0; i < 15; i++) { float a = Mathf.Lerp(.5f, 2.64f, i / 14f) + F(-.05f, .05f); stal.Add((V(Mathf.Cos(a) * 62f, Mathf.Sin(a) * 76f + 3f, F(-6f, 6f)), F(4f, 10f))); }
            float Sd(Vector3 p)
            {
                float outer = (new Vector2(p.x / 94f, Mathf.Max(0f, p.y) / 106f).magnitude - 1f) * 94f + N3(V(p.x * .05f, 2f, p.z * .04f)) * 20f; float inner = (new Vector2(p.x / 62f, Mathf.Max(0f, p.y) / 76f).magnitude - 1f) * 62f;
                float thick = Mathf.Abs(p.z + Mathf.Sin(p.x * .03f) * 5f) - Mathf.Lerp(21f, 10f, Mathf.Clamp01(p.y / 95f)) - Mathf.Max(0f, Mathf.Abs(p.x) - 60f) * .12f;
                float d = Sdf.Cut(Mathf.Max(outer, thick) , inner, 5f);
                // menara di kedua kaki dan puncak tak simetris
                d = Sdf.Smooth(d, Sdf.Capsule(p, V(-86f, -20f, 4f), V(-80f, 78f, 0f), 17f, 10f), 9f); d = Sdf.Smooth(d, Sdf.Capsule(p, V(86f, -20f, -3f), V(82f, 58f, 0f), 18f, 11f), 9f); d = Sdf.Smooth(d, Sdf.Capsule(p, V(-32f, 88f, 0f), V(-30f, 108f, 1f), 10f, 6f), 8f);
                d = Sdf.Cut(d, inner + 1.5f, 3f);
                foreach (var (c, l) in stal) if (Mathf.Abs(p.x - c.x) < 8f && p.y > c.y - l - 4f) d = Sdf.Smooth(d, Sdf.Capsule(p, c, c + Vector3.down * l, 2.6f, .5f), 2.5f);
                return d + Flutes(p, .12f) * 2.4f + Flutes(p + V(9f, 0f, 3f), .3f) * 1.1f + (Mathf.PerlinNoise(p.y * .1f, 4f) - .5f) * 3f;
            }
            Sculpt(b, Box(V(-112f, -12f, -32f), V(112f, 122f, 32f)), res, Sd, (p, n) => Karst(p, n, .35f));
            Dress(b, 70, .5f, 8f, 4f, H("47693A"), H("93B052"), Atlas.Leaves, true); Dress(b, 90, .1f, 10f, 3.4f, H("5A7C40"), H("93B052"), Atlas.Vine, false);
            foreach (var (c, l) in stal) if (F(0f, 1f) < .75f) Vines(b, c + V(F(-3f, 3f), 2f, F(-4f, 4f)), F(8f, 20f), F(.9f, 1.4f), H("6F9446"));
            return b;
        }

        /// <summary>Tebing berbentuk tapal kuda yang memeluk air terjun terbalik, dengan batu melayang.</summary>
        static MeshBrush ReverseFallsRock()
        {
            rnd = new System.Random(77); var b = new MeshBrush();
            float Sd(Vector3 p)
            {
                float ang = Mathf.Atan2(p.x, p.z), back = Mathf.Cos(ang) * .5f + .5f; float r = new Vector2(p.x, p.z).magnitude; float h = Mathf.Lerp(3f, 52f, Mathf.Pow(back, 1.6f)) + Mathf.PerlinNoise(ang * 3f + 9f, 1f) * 13f * back;
                float ring = Mathf.Max(Mathf.Abs(r - 15f + p.y * .03f) - Mathf.Lerp(6f, 3f, Mathf.Clamp01(p.y / 55f)), p.y - h); float floor = Mathf.Max(r - 17f, p.y + 1.2f); float d = Sdf.Smooth(ring, floor, 4f);
                return d + Flutes(p, .2f) * 1.8f + (Mathf.PerlinNoise(p.y * .15f, 4f) - .5f) * 2.6f;
            }
            Sculpt(b, Box(V(-26f, -8f, -26f), V(26f, 72f, 26f)), 54, Sd, (p, n) => Karst(p, n));
            for (int i = 0; i < 13; i++)
            {
                float a = i * 2.39996f, y = 22f + i * 4.6f, r = 13f + (i % 3) * 4.5f, s = Mathf.Lerp(3.2f, 1.2f, i / 12f) * F(.8f, 1.2f); var c = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r - 6f); float o = F(0f, 50f);
                b.Blob(c, V(s * 1.25f, s, s * 1.1f), 10, 7, d => Ao(d.y > .25f ? Color.Lerp(RockMoss, H("93B052"), d.y) : Color.Lerp(RockDark, RockLite, .5f + d.y * .4f), .7f + d.y * .3f), 0f, Atlas.Solid, d => (d.y < 0f ? 1f - d.y * .55f : .8f) * (.75f + .5f * Mathf.PerlinNoise(d.x * 1.8f + o, d.z * 1.8f + d.y + o)));
                PlantBaker.Crown(b, c + Vector3.up * s * .9f, V(s, s * .55f, s) * .8f, 8, s * .55f, H("4C6E3C"), H("93B052"), Atlas.Leaves, .1f, true, 5); Vines(b, c + V(s * .7f, 0f, -s * .4f), s * 2.4f, s * .28f, H("6F9446"));
            }
            Dress(b, 30, .5f, 3f, 2.4f, H("4C6E3C"), H("93B052"), Atlas.Leaves, true); Dress(b, 40, .1f, 6f, 2.4f, H("5A7C40"), H("93B052"), Atlas.Vine, false);
            return b;
        }

        // ---------- dunia 3 ----------
        static MeshBrush Lighthouse()
        {
            rnd = new System.Random(88); var b = new MeshBrush(); Color warm = H("A87C66"), dark = H("77554E"), sand = H("D9B384");
            var lumps = new List<(Vector3 c, Vector3 r)> { (V(0f, 0f, 0f), V(17f, 11f, 15f)), (V(-13f, -1f, 5f), V(10f, 8f, 9f)), (V(12f, -1f, -4f), V(11f, 7f, 10f)), (V(3f, -2f, 13f), V(10f, 6f, 8f)), (V(-5f, -2f, -12f), V(11f, 6f, 8f)) };
            float Sd(Vector3 p) { float d = 1e9f; foreach (var (c, r) in lumps) d = Sdf.Smooth(d, Sdf.Ellipsoid(p, c, r), 4f); d = Mathf.Max(d, p.y - 10.4f); return d + Flutes(p * 1.2f, .22f) * 1.5f + (Mathf.PerlinNoise(p.y * .5f, p.x * .05f) - .5f) * 1.8f; }
            Sculpt(b, Box(V(-26f, -6f, -24f), V(26f, 14f, 24f)), 44, Sd, (p, n) => { var c = Color.Lerp(dark, warm, Mathf.PerlinNoise(p.x * .15f + 4f, p.y * .5f + p.z * .12f) * 1.3f - .1f); c = Color.Lerp(c, sand, Mathf.Clamp01(1f - p.y * .55f) * .6f); c = Color.Lerp(c, H("9BA050"), Mathf.SmoothStep(.5f, .9f, n.y + N3(p * .2f)) * Mathf.Clamp01(p.y / 5f)); return Ao(c, Mathf.Clamp01(.6f + p.y * .05f + n.y * .2f)); });
            Dress(b, 22, .7f, 5f, 1.7f, H("6A7E3C"), H("B4B455"), Atlas.Leaves, true);
            Color white = H("F6E9D6"), coral = H("D8674C"), slate = H("5E5468");
            void Lathe((float y, float r, Color c)[] prof) { for (int i = 0; i < prof.Length - 1; i++) { var (y0, r0, c0) = prof[i]; var (y1, r1, _) = prof[i + 1]; b.Tube(new[] { V(0f, y0, 0f), V(0f, y1, 0f) }, t => Mathf.Lerp(r0, r1, t), 22, (t, a) => Ao(c0, .97f), 0f, 0f, new Rect(Atlas.Solid.center, Vector2.zero)); } }
            var body = new List<(float, float, Color)>(); for (int i = 0; i <= 10; i++) { float t = i / 10f; body.Add((9.6f + 33f * t, Mathf.Lerp(4.6f, 2.7f, Mathf.Pow(t, .8f)), i % 4 < 2 ? white : coral)); }
            Lathe(body.ToArray());
            Lathe(new[] { (9.4f, 5.4f, slate), (10.6f, 5.2f, slate), (10.6f, 4.5f, slate) }); Lathe(new[] { (42.2f, 2.7f, slate), (43f, 4.1f, slate), (43.5f, 4.1f, slate), (43.5f, 2f, slate) }); Lathe(new[] { (47.2f, 2.7f, coral), (47.8f, 2.75f, coral), (49.6f, 1.5f, coral), (50.6f, .5f, coral), (50.9f, .35f, slate), (52.8f, .06f, slate), (52.9f, 0f, slate) });
            for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; b.Box(V(Mathf.Cos(a) * 3.9f, 44.2f, Mathf.Sin(a) * 3.9f), V(.14f, 1.4f, .14f), Ao(slate, .9f), .01f); }
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; b.Box(V(Mathf.Cos(a) * 1.95f, 45.4f, Mathf.Sin(a) * 1.95f), V(.18f, 3.8f, .18f), Ao(slate, .9f), .01f); }
            b.Tube(new List<Vector3> { V(0f, 44.8f, 0f), V(0f, 44.9f, 0f) }, t => 3.95f, 22, (t, a) => Ao(slate, .9f));
            for (int i = 0; i < 4; i++) { float y = 15f + i * 7f, a = i * 1.9f - 1.9f; float r = Mathf.Lerp(4.6f, 2.7f, Mathf.Pow((y - 9.6f) / 33f, .8f)); b.Box(V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), V(1f, 1.7f, 1f), Ao(H("4E4660"), .9f), .1f, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f)); }
            // rumah penjaga
            b.Box(V(7.5f, 11.6f, -1f), V(6f, 3.8f, 5f), Ao(white, .95f), .15f, null, new Rect(Atlas.Solid.center, Vector2.zero)); for (int s = -1; s <= 1; s += 2) b.Box(V(7.5f + s * 1.75f, 14.3f, -1f), V(4.3f, .35f, 6f), Ao(coral, .95f), .08f, Quaternion.Euler(0f, 0f, -s * 36f)); b.Box(V(7.5f, 11.2f, -3.52f), V(1.2f, 2.4f, .14f), Ao(slate, .9f), .03f);
            return b;
        }
        static MeshBrush LighthouseLamp() { var b = new MeshBrush(); b.Blob(V(0f, 45.4f, 0f), V(1.5f, 1.7f, 1.5f), 12, 8, d => H("FFE9A8"), 0f, Atlas.Solid); return b; }

        static MeshBrush Whale()
        {
            var b = new MeshBrush(); Color back = H("3E5F86"), side = H("6E93AE"), belly = H("EDE6DA");
            float Sd(Vector3 p)
            {
                var m = Sdf.MirrorX(p); float d = Sdf.Ellipsoid(p, V(0f, 0f, 5f), V(6.4f, 5.9f, 16.5f)); d = Sdf.Smooth(d, Sdf.Ellipsoid(p, V(0f, -1.4f, 12f), V(5.9f, 4.4f, 9.5f)), 3f);
                d = Sdf.Smooth(d, Chain(p, new[] { V(0f, .2f, -5f), V(0f, .9f, -15f), V(0f, 1.4f, -23f) }, new[] { 4.4f, 2.1f, .9f }, 2f), 3.5f);
                d = Sdf.Smooth(d, Sdf.Ellipsoid(Quaternion.Euler(0f, -28f, 0f) * (m - V(3.6f, 1.5f, -25.4f)), Vector3.zero, V(4.6f, .5f, 2.1f)), 1.1f); // ekor
                d = Sdf.Smooth(d, Sdf.Ellipsoid(Quaternion.Euler(0f, -38f, 24f) * (m - V(9.4f, -3.2f, 5.6f)), Vector3.zero, V(6.8f, .95f, 2.3f)), 1.4f); // sirip dada
                d = Sdf.Smooth(d, Sdf.Ellipsoid(Quaternion.Euler(-28f, 0f, 0f) * (p - V(0f, 5.4f, -5.6f)), Vector3.zero, V(.45f, 1.5f, 2f)), 1.2f);
                // garis senyum dan alur dagu
                float line = Mathf.Abs(p.y - (-.6f + Mathf.Pow(Mathf.Max(0f, 14f - p.z) * .09f, 2f) * 1.5f)); if (p.z > 5.5f) d += Mathf.Exp(-line * line * 4f) * .3f;
                if (p.y < -1.4f && p.z > -4f) d += (Mathf.Sin(p.x * 3.3f) * .5f + .5f) * .3f * Mathf.Clamp01((-1.4f - p.y) * .6f) * Mathf.Clamp01((p.z + 4f) * .2f);
                return d;
            }
            Color C(Vector3 p, Vector3 n)
            {
                float line = -.6f + Mathf.Pow(Mathf.Max(0f, 14f - p.z) * .09f, 2f) * 1.5f; float t = p.z > 5f ? p.y - line : p.y + 1.3f + Mathf.Max(0f, 5f - p.z) * .06f;
                var c = Color.Lerp(belly, Color.Lerp(side, back, Mathf.Clamp01(p.y * .22f + .15f)), Mathf.SmoothStep(0f, 1f, t * .9f + .5f)); if (p.z < -20f) c = Color.Lerp(back, side, n.y * .5f + .3f);
                if (p.z > 5.5f) c *= Mathf.Lerp(.5f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Abs(t) / .8f)); float spot = Mathf.PerlinNoise(p.x * .55f + 9f, p.z * .55f + p.y * .3f); if (p.y > 1.5f && spot > .69f) c = Color.Lerp(c, H("A9C6D4"), .7f); return Ao(c, 1f);
            }
            Sculpt(b, Box(V(-17f, -8f, -29f), V(17f, 9f, 24f)), 88, Sd, C); float Skin(float y, float z) { float x = 12f; while (x > 0f && Sd(V(x, y, z)) > 0f) x -= .05f; return x; }
            float ex = Skin(1.1f, 11.4f), cx = Skin(-.2f, 10f);
            for (int s = -1; s <= 1; s += 2) { b.Blob(V(s * (ex - .12f), 1.1f, 11.4f), V(.4f, .8f, .8f), 10, 8, d => H("1C2233"), 0f, Atlas.Solid); b.Blob(V(s * (ex + .24f), 1.42f, 11.7f), V(.1f, .26f, .26f), 6, 5, d => Color.white, 0f, Atlas.Solid); b.Blob(V(s * (cx - .16f), -.2f, 10f), V(.24f, .42f, .8f), 8, 6, d => H("E79A96"), 0f, Atlas.Solid); }
            return b;
        }
        static MeshBrush Dolphin()
        {
            var b = new MeshBrush(); Color back = H("56708C"), belly = H("EFE4D8");
            float Sd(Vector3 p)
            {
                var m = Sdf.MirrorX(p); float d = Sdf.Ellipsoid(p, V(0f, 0f, .25f), V(.36f, .38f, 1.05f)); d = Sdf.Smooth(d, Sdf.Capsule(p, V(0f, .02f, -.6f), V(0f, .08f, -1.45f), .24f, .07f), .25f); d = Sdf.Smooth(d, Sdf.Capsule(p, V(0f, -.06f, 1.15f), V(0f, -.1f, 1.58f), .15f, .08f), .14f);
                d = Sdf.Smooth(d, Sdf.Ellipsoid(Quaternion.Euler(0f, -30f, 0f) * (m - V(.24f, .09f, -1.5f)), Vector3.zero, V(.32f, .05f, .14f)), .08f); d = Sdf.Smooth(d, Sdf.Ellipsoid(Quaternion.Euler(-35f, 0f, 0f) * (p - V(0f, .45f, -.05f)), Vector3.zero, V(.05f, .28f, .17f)), .1f);
                return Sdf.Smooth(d, Sdf.Ellipsoid(Quaternion.Euler(0f, -35f, 30f) * (m - V(.42f, -.2f, .5f)), Vector3.zero, V(.32f, .05f, .13f)), .08f);
            }
            Sculpt(b, Box(V(-.8f, -.6f, -1.8f), V(.8f, .9f, 1.8f)), 30, Sd, (p, n) => Color.Lerp(belly, back, Mathf.SmoothStep(-.22f, .06f, p.y + (p.z > .9f ? .06f : 0f)))); return b;
        }

        /// <summary>Kapal pinisi: lambung melengkung, dua tiang, tujuh layar.</summary>
        static MeshBrush Pinisi()
        {
            var b = new MeshBrush(); Color wood = H("7A4A34"), trim = H("E9D9BE"), deck = H("B98C5E"), sail = H("FFF0DA"), sail2 = H("F2C9A0");
            Hull(b, 26f, 3.4f, 3.1f, 2.6f, wood, trim, deck);
            b.Box(V(0f, 3f, -8f), V(3.6f, 1.7f, 5f), deck, .1f); b.Box(V(0f, 4f, -8f), V(4.2f, .25f, 5.6f), wood, .06f);
            void Mast(float z, float h) { b.Tube(new[] { V(0f, 1.6f, z), V(0f, h, z) }, t => Mathf.Lerp(.24f, .1f, t), 7, (t, a) => wood); }
            Mast(3.6f, 20f); Mast(-5.2f, 17f); b.Tube(new[] { V(0f, 3.2f, 11.5f), V(0f, 5.2f, 18f) }, t => Mathf.Lerp(.2f, .08f, t), 6, (t, a) => wood);
            void Sail(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float belly, Color c)
            { int st = b.pos.Count; for (int i = 0; i <= 5; i++) for (int j = 0; j <= 5; j++) { float u = i / 5f, v = j / 5f; var p = Vector3.Lerp(Vector3.Lerp(p0, p1, u), Vector3.Lerp(p3, p2, u), v) + Vector3.right * belly * Mathf.Sin(u * 3.14f) * Mathf.Sin(v * 2.6f + .3f); b.Add(p, V(1f, .15f, .2f), c * Mathf.Lerp(.9f, 1f, v), Atlas.Solid.center); } for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) { int a = st + i * 6 + j; b.Quad(a, a + 1, a + 7, a + 6); b.Quad(a, a + 6, a + 7, a + 1); } }
            Sail(V(0f, 4f, 3.3f), V(0f, 4.4f, -4.6f), V(0f, 13.5f, -3.4f), V(0f, 15.6f, 3.4f), 1.4f, sail); Sail(V(0f, 4.2f, -5.6f), V(0f, 5f, -13.4f), V(0f, 11.6f, -11.2f), V(0f, 13.4f, -5.4f), 1.3f, sail);
            Sail(V(0f, 16.2f, 3.4f), V(0f, 14f, -3f), V(0f, 14.4f, -3f), V(0f, 19.6f, 3.4f), .5f, sail2); Sail(V(0f, 13.8f, -5.4f), V(0f, 12.2f, -10.6f), V(0f, 12.4f, -10.6f), V(0f, 16.7f, -5.3f), .5f, sail2);
            for (int i = 0; i < 3; i++) { float k = i * 2.7f; Sail(V(0f, 3.8f + i * .45f, 9.4f + k), V(0f, 4.6f + i * .3f, 4.9f + k), V(0f, 17.5f - i * 1.6f, 4.1f + k * .35f), V(0f, 17.6f - i * 1.6f, 4.2f + k * .35f), .8f, i % 2 == 0 ? sail : sail2); }
            for (int i = 0; i < 7; i++) b.Blob(V(0f, 6f + Mathf.Sin(i / 6f * 3.14f) * 0f + i * 1.9f, -13.5f + i * 1.2f), Vector3.one * .16f, 6, 4, d => H("FFD27A"), 0f, Atlas.Solid);
            return b;
        }
        /// <summary>Lambung kapal kayu; juga dipakai perahu beranda.</summary>
        internal static void Hull(MeshBrush b, float length, float halfWidth, float depth, float sheer, Color wood, Color trim, Color deck) => Carpentry.Hull(b, length, halfWidth, depth, sheer, wood, trim, deck);

        static MeshBrush LanternPost() { var b = new MeshBrush(); Carpentry.LanternPost(b, Vector3.zero, 3.4f, 1f); return b; }
        static MeshBrush LanternGlow() { var b = new MeshBrush(); b.Blob(Vector3.zero, V(.26f, .32f, .26f), 9, 6, d => Color.Lerp(H("FF9A4A"), H("FFE2A0"), 1f - Mathf.Abs(d.y)), 0f, Atlas.Solid); return b; }

        // ---------- benda permainan ----------
        static MeshBrush Fish()
        {
            var b = new MeshBrush(); Color gold = H("FFB52E"), lite = H("FFE27A"), deep = H("FF8A1F");
            float Sd(Vector3 p)
            {
                var m = Sdf.MirrorX(p); float d = Sdf.Ellipsoid(p, V(0f, 0f, .07f), V(.125f, .165f, .25f)); d = Sdf.Smooth(d, Sdf.Capsule(p, V(0f, 0f, -.1f), V(0f, .01f, -.3f), .085f, .05f), .07f);
                var q = p - V(0f, .01f, -.31f); q.y = Mathf.Abs(q.y); d = Sdf.Smooth(d, Sdf.Ellipsoid(Quaternion.Euler(38f, 0f, 0f) * (q - V(0f, .075f, 0f)), Vector3.zero, V(.042f, .07f, .125f)), .035f);
                d = Sdf.Smooth(d, Sdf.Ellipsoid(Quaternion.Euler(-24f, 0f, 0f) * (p - V(0f, .165f, .02f)), Vector3.zero, V(.036f, .075f, .11f)), .035f); return Sdf.Smooth(d, Sdf.Ellipsoid(Quaternion.Euler(0f, -40f, 24f) * (m - V(.155f, -.06f, .1f)), Vector3.zero, V(.085f, .02f, .05f)), .03f);
            }
            Sculpt(b, Box(V(-.25f, -.22f, -.46f), V(.25f, .27f, .35f)), 16, Sd, (p, n) => Ao(Color.Lerp(Color.Lerp(lite, gold, Mathf.Clamp01(p.y * 5f + .6f)), deep, Mathf.Clamp01((-p.z - .15f) * 5f) + (Mathf.Abs(p.y) > .17f ? .7f : 0f)), 1f));
            for (int s = -1; s <= 1; s += 2) { b.Blob(V(s * .098f, .035f, .222f), V(.03f, .042f, .042f), 7, 5, d => Ao(H("2A1C1C"), 0f), 0f, Atlas.Solid); b.Blob(V(s * .12f, .052f, .238f), Vector3.one * .014f, 4, 3, d => Color.white, 0f, Atlas.Solid); }
            return b;
        }

        static MeshBrush Package()
        {
            var b = new MeshBrush(); b.Box(V(0f, .22f, 0f), V(.52f, .42f, .44f), H("D9A066"), .05f); b.Box(V(0f, .22f, 0f), V(.1f, .435f, .455f), H("E0553F"), .04f, null, Atlas.Solid); b.Box(V(0f, .22f, 0f), V(.535f, .432f, .1f), H("E0553F"), .04f, null, Atlas.Solid);
            for (int s = -1; s <= 1; s += 2) b.Blob(V(s * .1f, .48f, 0f), V(.1f, .055f, .06f), 8, 6, d => H("F06A50"), 0f, Atlas.Solid); b.Blob(V(0f, .47f, 0f), Vector3.one * .045f, 6, 5, d => H("C94434"), 0f, Atlas.Solid); return b;
        }
    }
}
