using System;
using System.Collections.Generic;
using UnityEngine;

namespace Acuan.World.EditorTools
{
    /// <summary>
    /// Rumpun teratai: daun bertakik dengan tepi terangkat, bunga tiga lapis kelopak, dan kuncup.
    /// "teratai_rintang" menutup lebar rintangan (±2,4 m); "teratai_hias" lebih kecil untuk tepi sungai;
    /// "teratai_putih" dan "teratai_mekar" (bunga besar) mengisi hamparan sasaran mendarat.
    /// </summary>
    static class LotusBaker
    {
        static readonly List<Vector3> pos = new List<Vector3>(), uv = new List<Vector3>();
        static readonly List<Color> col = new List<Color>();
        static readonly List<int> tri = new List<int>();
        static System.Random rnd;
        static float F(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        static Color H(string h) => WorldLook.Hex(h);

        public static void Bake(Action<Mesh> save)
        {
            // Daun: (x, z, jari-jari). Bunga: (x, z, ukuran). Kuncup: (x, z).
            for (int k = 0; k < 2; k++)
            {
                float m = k == 0 ? 1f : -1f;
                Cluster(save, "teratai_rintang_" + k, 11 + k, 28, 4,
                    new[] { V(-1.45f * m, .2f, 1.05f), V(.35f * m, -.55f, 1.15f), V(1.6f * m, .45f, .9f), V(-.2f * m, .9f, .8f), V(-1.75f * m, -.95f, .6f), V(1.5f * m, -.95f, .65f), V(.75f * m, 1.15f, .55f) },
                    new[] { V(-.55f * m, .05f, 1.05f), V(1.2f * m, -.2f, .8f) }, new[] { new Vector2(.55f * m, .7f), new Vector2(-1.7f * m, .7f) });
            }
            for (int lod = 0; lod < 2; lod++)
            {
                Cluster(save, "teratai_hias_" + lod, 5, lod == 0 ? 20 : 9, lod == 0 ? 3 : 1,
                    new[] { V(0f, 0f, .9f), V(1.35f, .5f, .65f), V(-1f, .8f, .55f), V(.5f, -1.15f, .5f) },
                    new[] { V(.1f, .05f, .75f) }, lod == 0 ? new[] { new Vector2(1.1f, -.35f) } : new Vector2[0]);
                Cluster(save, "teratai_putih_" + lod, 23, lod == 0 ? 20 : 9, lod == 0 ? 3 : 1,
                    new[] { V(.1f, 0f, .9f), V(-1.3f, .45f, .65f), V(.95f, .85f, .55f), V(-.45f, -1.15f, .5f) },
                    new[] { V(0f, .05f, .75f) }, lod == 0 ? new[] { new Vector2(-1.1f, -.4f) } : new Vector2[0], true);
                for (int k = 0; k < 2; k++)
                    Cluster(save, (k == 0 ? "teratai_mekar_" : "teratai_mekar_putih_") + lod, 31 + k, lod == 0 ? 24 : 9, lod == 0 ? 3 : 1,
                        new[] { V(0f, 0f, 1.25f), V(1.7f, .35f, 1f), V(-1.55f, .9f, .95f), V(-.9f, -1.6f, .95f), V(1f, -1.6f, .8f), V(.35f, 1.85f, .85f) },
                        new[] { V(0f, .05f, 1.5f) }, lod == 0 ? new[] { new Vector2(1.75f, .7f), new Vector2(-1.5f, -.75f) } : new Vector2[0], k == 1);
                Cluster(save, "teratai_daun_" + lod, 9, lod == 0 ? 20 : 9, lod == 0 ? 3 : 1,
                    new[] { V(0f, 0f, .8f), V(1.15f, -.4f, .55f), V(-.85f, -.75f, .6f), V(-.6f, .95f, .45f), V(.7f, .9f, .35f) },
                    new Vector3[0], new Vector2[0]);
            }
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static void Cluster(Action<Mesh> save, string name, int seed, int segments, int rings, Vector3[] pads, Vector3[] flowers, Vector2[] buds, bool pale = false)
        {
            pos.Clear(); uv.Clear(); col.Clear(); tri.Clear(); rnd = new System.Random(seed);
            for (int i = 0; i < pads.Length; i++) Pad(new Vector3(pads[i].x, .004f * i, pads[i].y), pads[i].z, segments, rings);
            foreach (var f in flowers) Flower(new Vector3(f.x, .08f, f.y), f.z, segments > 12, pale);
            foreach (var b in buds) Bud(new Vector3(b.x, 0f, b.y));
            var mesh = new Mesh { name = name };
            mesh.SetVertices(pos); mesh.SetColors(col); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            save(mesh);
        }

        static int Add(Vector3 p, Color c, float u, float v, float kind) { pos.Add(p); col.Add(c); uv.Add(new Vector3(u, v, kind)); return pos.Count - 1; }
        static void Quad(int a, int b, int c, int d) { tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(a); tri.Add(c); tri.Add(d); }

        static void Pad(Vector3 at, float radius, int segments, int rings)
        {
            float turn = F(0f, Mathf.PI * 2f), notch = F(.3f, .5f), phase = F(0f, 6f), tone = F(-.05f, .07f);
            Color inner = H("2F6B33"), outer = H("5C9A3C"), lip = H("9A8B3A");
            inner += new Color(tone, tone, 0f, 0f); outer += new Color(tone, tone, 0f, 0f);
            int start = pos.Count, w = segments + 1;
            for (int i = 0; i <= rings + 1; i++)
                for (int k = 0; k <= segments; k++)
                {
                    float a01 = k / (float)segments, a = turn + notch * .5f + a01 * (Mathf.PI * 2f - notch);
                    bool edge = i > rings;
                    float t = Mathf.Min(1f, i / (float)rings);
                    float wave = 1f + .035f * Mathf.Sin(a * 3f + phase) + .02f * Mathf.Sin(a * 7f + phase * 2f);
                    float r = radius * t * wave * (edge ? 1.015f : 1f);
                    // Cekung di tengah, tepi naik sedikit.
                    float y = .03f + .075f * radius * Mathf.Pow(t, 6f) * (1f + .5f * Mathf.Sin(a * 4f + phase)) + (edge ? .055f * radius : 0f);
                    Add(at + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), edge ? lip : Color.Lerp(inner, outer, t * t), a01, t, 0f);
                }
            for (int i = 0; i <= rings; i++)
                for (int k = 0; k < segments; k++)
                {
                    int q = start + i * w + k;
                    Quad(q, q + 1, q + w + 1, q + w);
                }
        }

        /// <summary>Kelopak melengkung seperti sendok, dari pangkal di at ke arah dir.</summary>
        static void Petal(Vector3 at, float angle, float lift, float curl, float length, float width, Color root, Color tip, bool fine)
        {
            int along = fine ? 6 : 3, across = fine ? 4 : 2;
            var out_ = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)); var side = new Vector3(-out_.z, 0f, out_.x);
            int start = pos.Count; Vector3 p = at;
            for (int i = 0; i <= along; i++)
            {
                float t = i / (float)along, pitch = (lift + curl * t * t) * Mathf.Deg2Rad;
                var forward = out_ * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch); var up = -out_ * Mathf.Sin(pitch) + Vector3.up * Mathf.Cos(pitch);
                if (i > 0) p += forward * (length / along);
                float half = width * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Lerp(.1f, 1f, t))), .7f);
                var tint = Color.Lerp(root, tip, t * t);
                for (int k = 0; k <= across; k++)
                {
                    float s = k / (float)across * 2f - 1f;
                    Add(p + side * (s * half) + up * (s * s * half * .55f), Color.Lerp(tint, tint * .9f, 1f - Mathf.Abs(s)), 0f, t, 1f);
                }
            }
            int w = across + 1;
            for (int i = 0; i < along; i++)
                for (int k = 0; k < across; k++) { int q = start + i * w + k; Quad(q, q + 1, q + w + 1, q + w); }
        }

        static void Flower(Vector3 at, float size, bool fine, bool pale)
        {
            Color white = H("FFF3EC"), blush = H("FFC3D4"), pink = H("F2739E"), deep = H("DE4B83");
            if (pale) { blush = H("FFF6EA"); pink = H("FFE6E4"); deep = H("F6B9C8"); }
            float turn = F(0f, 6f);
            void Ring(int count, float lift, float curl, float length, float width, Color root, Color tip, float offset, float y)
            {
                for (int i = 0; i < count; i++)
                    Petal(at + Vector3.up * y * size, turn + (i + offset) * Mathf.PI * 2f / count + F(-.08f, .08f), lift + F(-6f, 6f), curl, length * size * F(.92f, 1.08f), width * size, root, tip, fine);
            }
            Ring(fine ? 10 : 7, 12f, 30f, .95f, .2f, white, deep, 0f, 0f);
            Ring(fine ? 8 : 6, 34f, 36f, .8f, .18f, white, pink, .5f, .05f);
            Ring(fine ? 6 : 4, 60f, 34f, .62f, .15f, white, blush, .2f, .09f);
            // Dudukan biji dan benang sari.
            int sides = fine ? 12 : 6; Color gold = H("FFC92E"), amber = H("E8931C");
            int top = Add(at + Vector3.up * .3f * size, gold, 0f, 0f, 1f);
            for (int k = 0; k <= sides; k++)
            {
                float a = k * Mathf.PI * 2f / sides; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Add(at + (d * .17f + Vector3.up * .27f) * size, gold, 0f, 0f, 1f); Add(at + (d * .11f + Vector3.up * .05f) * size, amber, 0f, 0f, 1f);
            }
            for (int k = 0; k < sides; k++) { int q = top + 1 + k * 2; tri.Add(top); tri.Add(q + 2); tri.Add(q); Quad(q, q + 2, q + 3, q + 1); }
            if (fine)
                for (int i = 0; i < 18; i++) Petal(at + Vector3.up * .08f * size, turn + i * Mathf.PI / 9f, 58f, 22f, .4f * size, .022f * size, amber, H("FFE27A"), false);
        }

        static void Bud(Vector3 at)
        {
            float height = F(.35f, .55f);
            Color stem = H("5E8C34");
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * .035f;
                int q = Add(at + d, stem, 0f, 0f, 1f); Add(at + d * .8f + Vector3.up * height, stem, 0f, 0f, 1f);
                float b = (i + 1) * Mathf.PI * 2f / 3f; var e = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * .035f;
                Add(at + e * .8f + Vector3.up * height, stem, 0f, 0f, 1f); Add(at + e, stem, 0f, 0f, 1f);
                Quad(q, q + 1, q + 2, q + 3);
            }
            for (int i = 0; i < 6; i++) Petal(at + Vector3.up * height, i * Mathf.PI / 3f, 52f, 62f, .42f, .11f, H("FFD6E0"), H("E65A8C"), false);
        }
    }
}
