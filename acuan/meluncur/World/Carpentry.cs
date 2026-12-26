using System;
using System.Collections.Generic;
using UnityEngine;

namespace Acuan.World
{
    /// <summary>Bangunan kayu dari balok dan tabung: dermaga, peti, lentera, bendera, perahu.</summary>
    public static class Carpentry
    {
        static Color H(string h) => WorldLook.Hex(h);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public static readonly Color Plank = H("C99A68"), PlankDark = H("A87A50"), Post = H("8A6244"), Rope = H("E2CB9C"), Iron = H("4F4A55");
        static Rect Flat => new Rect(Atlas.Solid.center, Vector2.zero);

        /// <summary>Lantai papan di bidang XZ; papan melintang terhadap sumbu terpanjang. y = permukaan atas.</summary>
        public static void Deck(MeshBrush b, Rect area, float y, System.Random r, float plank = 0.5f, float postDepth = 3f, float postEvery = 4f)
        {
            bool alongX = area.width >= area.height; float len = alongX ? area.width : area.height, wid = alongX ? area.height : area.width; int n = Mathf.Max(1, Mathf.RoundToInt(len / plank)); float step = len / n;
            for (int i = 0; i < n; i++)
            {
                float t = (i + .5f) * step, k = (float)r.NextDouble(), over = ((float)r.NextDouble() - .5f) * .12f; Color c = Color.Lerp(PlankDark, Plank, k) * (.93f + .1f * (float)r.NextDouble()); c.a = 1f;
                var p = alongX ? V(area.xMin + t, y - .06f, area.center.y + over) : V(area.center.x + over, y - .06f, area.yMin + t);
                b.Box(p, alongX ? V(step - .035f, .12f, wid + .16f) : V(wid + .16f, .12f, step - .035f), c, .02f, Quaternion.Euler(0f, ((float)r.NextDouble() - .5f) * 1.2f, 0f));
            }
            for (int s = -1; s <= 1; s += 2) b.Box(alongX ? V(area.center.x, y - .24f, area.center.y + s * wid * .36f) : V(area.center.x + s * wid * .36f, y - .24f, area.center.y), alongX ? V(len, .22f, .2f) : V(.2f, .22f, len), Dim(Post, .6f), .02f);
            int m = Mathf.Max(1, Mathf.RoundToInt(len / postEvery));
            for (int i = 0; i <= m; i++) for (int s = -1; s <= 1; s += 2)
            { float t = Mathf.Lerp(.25f, len - .25f, i / (float)m); var p = alongX ? V(area.xMin + t, 0f, area.center.y + s * (wid * .5f - .05f)) : V(area.center.x + s * (wid * .5f - .05f), 0f, area.yMin + t); Pole(b, p + Vector3.up * (y - postDepth), p + Vector3.up * (y + .16f), .14f, Post); }
        }
        static Color Dim(Color c, float a) { c.a = a; return c; }
        public static void Pole(MeshBrush b, Vector3 a, Vector3 c, float r, Color col) => b.Tube(new[] { a, Vector3.Lerp(a, c, .97f), c }, t => t > .99f ? r * .8f : r, 8, (t, k) => Dim(Color.Lerp(col * .7f, col, t), Mathf.Lerp(.6f, 1f, t)), 0f, 0f, null, 3f, null, true);

        public static void RopeLine(MeshBrush b, Vector3 a, Vector3 c, float sag, float r = .035f, Color? col = null)
        { var l = new List<Vector3>(); for (int i = 0; i <= 8; i++) { float t = i / 8f; l.Add(Vector3.Lerp(a, c, t) + Vector3.down * (sag * 4f * t * (1f - t))); } var k = col ?? Rope; b.Tube(l, t => r, 4, (t, q) => k, 0f, 0f, Flat); }

        static readonly Color[] Flags = { H("E8644A"), H("F6C453"), H("F6EBD8"), H("5FA39B"), H("EE9A6B") };
        /// <summary>Tali berisi bendera segitiga kecil.</summary>
        public static void Bunting(MeshBrush b, Vector3 a, Vector3 c, float sag, int flags, float size)
        {
            RopeLine(b, a, c, sag, .022f); Vector3 along = (c - a).normalized;
            for (int i = 0; i < flags; i++)
            {
                float t = (i + .5f) / flags; var p = Vector3.Lerp(a, c, t) + Vector3.down * (sag * 4f * t * (1f - t)); var n = Vector3.up + Vector3.Cross(along, Vector3.up) * .3f; Color k = Flags[i % Flags.Length]; var mid = Atlas.Solid.center;
                int s = b.Add(p - along * size * .5f, n, k, mid, .02f); b.Add(p + along * size * .5f, n, k, mid, .02f); b.Add(p + Vector3.down * size * 1.25f, n, k * .92f, mid, .16f, .4f); b.Tri(s, s + 1, s + 2);
            }
        }

        /// <summary>Tiang berlengan dengan sangkar lentera. Bola cahayanya digambar terpisah di LanternPoint.</summary>
        public static void LanternPost(MeshBrush b, Vector3 p, float h, float side)
        {
            Pole(b, p + Vector3.down * .6f, p + Vector3.up * h, .09f, Post); b.Box(p + V(side * .32f, h - .22f, 0f), V(.85f, .09f, .09f), Post, .02f); b.Box(p + V(side * .2f, h - .45f, 0f), V(.45f, .06f, .06f), Post, .02f, Quaternion.Euler(0f, 0f, side * 45f));
            var c = LanternPoint(p, h, side); b.Tube(new[] { c + Vector3.up * .55f, c + Vector3.up * .3f }, t => .015f, 4, (t, a) => Iron, 0f, 0f, Flat);
            b.Tube(new[] { c + Vector3.up * .42f, c + Vector3.up * .28f, c + Vector3.up * .24f }, t => t < .3f ? .06f : .3f, 8, (t, a) => H("8C4A34"), 0f, 0f, Flat, 6f, null, true); b.Tube(new[] { c + Vector3.down * .24f, c + Vector3.down * .32f }, t => .17f, 8, (t, a) => H("8C4A34"), 0f, 0f, Flat, 6f, null, true);
        }
        public static Vector3 LanternPoint(Vector3 p, float h, float side) => p + V(side * .68f, h - .72f, 0f);

        public static void Crate(MeshBrush b, Vector3 basePoint, float s, float yaw, Color c)
        {
            var q = Quaternion.Euler(0f, yaw, 0f); var m = basePoint + Vector3.up * s * .5f; b.Box(m, Vector3.one * (s * .92f), Dim(c * .82f, .85f), .02f, q);
            for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) b.Box(m + q * V(x * s * .45f, 0f, z * s * .45f), V(s * .13f, s, s * .13f), c, .02f, q);
            for (int y = -1; y <= 1; y += 2) for (int k = 0; k < 4; k++) { var d = Quaternion.Euler(0f, k * 90f, 0f) * V(0f, 0f, s * .47f); b.Box(m + q * (d + Vector3.up * y * s * .44f), V(k % 2 == 0 ? s * .8f : s * .1f, s * .13f, k % 2 == 0 ? s * .1f : s * .8f), c, .015f, q); }
        }
        public static void Barrel(MeshBrush b, Vector3 p, float r, float h, Color c)
        {
            var pts = new List<Vector3>(); for (int i = 0; i <= 6; i++) pts.Add(p + Vector3.up * (h * i / 6f)); b.Tube(pts, t => r * (.84f + .16f * Mathf.Sin(t * Mathf.PI)), 12, (t, a) => Dim(c, Mathf.Lerp(.6f, 1f, t)), 0f, 0f, null, 1.5f, null, true);
            foreach (float t in new[] { .2f, .8f }) b.Tube(new[] { p + Vector3.up * h * (t - .04f), p + Vector3.up * h * (t + .04f) }, q => r * 1.01f, 12, (q, a) => Iron, 0f, 0f, Flat);
        }

        /// <summary>Lambung perahu dengan haluan dan buritan naik. Panjang pada sumbu Z, permukaan air di y=0.</summary>
        public static void Hull(MeshBrush b, float length, float halfWidth, float depth, float sheer, Color wood, Color trim, Color deck, bool open = false)
        {
            const int S = 16, R = 8; var mid = Atlas.Solid.center;
            Vector3 P(int i, int k, float inset)
            {
                float t = i / (float)S * 2f - 1f, w = halfWidth * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(t), 2.6f)), .7f) - inset; float rise = sheer * Mathf.Pow(Mathf.Abs(t), 2.6f) * (t > 0f ? 1.15f : 1f);
                float a = k / (float)R * Mathf.PI, y = depth * .45f + rise - Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), .75f) * (depth + rise * .82f - inset); return V(-Mathf.Cos(a) * Mathf.Max(0f, w) * (1f - .1f * Mathf.Sin(a)), y, t * length * .5f * (1f - inset / length));
            }
            void Skin(float inset, bool flip, Func<int, Color> c)
            {
                int s = b.pos.Count; for (int i = 0; i <= S; i++) for (int k = 0; k <= R; k++) { var p = P(i, k, inset); var du = P(Mathf.Min(S, i + 1), k, inset) - P(Mathf.Max(0, i - 1), k, inset); var dv = P(i, Mathf.Min(R, k + 1), inset) - P(i, Mathf.Max(0, k - 1), inset); var n = Vector3.Cross(dv, du).normalized; if (flip) n = -n; b.Add(p, n, c(k), mid); }
                for (int i = 0; i < S; i++) for (int k = 0; k < R; k++) { int a = s + i * (R + 1) + k; if (flip) b.Quad(a, a + R + 1, a + R + 2, a + 1); else b.Quad(a, a + 1, a + R + 2, a + R + 1); }
            }
            Skin(0f, true, k => k == 0 || k == R ? trim : Mathf.Abs(k - R / 2) == R / 2 - 1 ? Color.Lerp(wood, trim, .25f) : wood);
            if (open) Skin(halfWidth * .1f, false, k => Dim(deck * (k == 0 || k == R ? 1f : .72f), k == 0 || k == R ? 1f : .7f));
            else { int s = b.pos.Count; for (int i = 0; i <= S; i++) { var l = P(i, 0, .1f) + Vector3.down * .25f; var r = P(i, R, .1f) + Vector3.down * .25f; b.Add(l, Vector3.up, deck, mid); b.Add(r, Vector3.up, deck, mid); } for (int i = 0; i < S; i++) { int a = s + i * 2; b.Quad(a, a + 2, a + 3, a + 1); } }
            for (int e = 0; e <= S; e += S) b.Tube(new List<Vector3> { P(e, R / 2, 0f), (P(e, R / 2, 0f) + P(e, 0, 0f)) * .5f, P(e, 0, 0f) + Vector3.up * halfWidth * .08f }, t => Mathf.Max(.05f, halfWidth * .06f), 5, (t, a) => trim, 0f, 0f, Flat); // linggi haluan dan buritan
            for (int e = 0; e <= R; e += R) { var rim = new List<Vector3>(); for (int i = 0; i <= S; i++) rim.Add(P(i, e, halfWidth * .04f)); b.Tube(rim, t => Mathf.Max(.045f, halfWidth * .045f), 5, (t, a) => trim, 0f, 0f, Flat); }
        }
    }
}
