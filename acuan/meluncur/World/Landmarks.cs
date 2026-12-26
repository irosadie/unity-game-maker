using System;
using System.Collections.Generic;
using Acuan.Core;
using UnityEngine;

namespace Acuan.World
{
    /// <summary>Memasang landmark raksasa. Mengembalikan kerja per frame bila bergerak, atau null.</summary>
    static class Landmarks
    {
        static Color H(string h, float a = 1f) { var c = WorldLook.Hex(h); c.a = a; return c; }

        public static Action<float> Build(WorldParts parts, LandForm f, SpotDefinition s, WorldAssets a, WorldLook look)
        {
            var r = f.route; float level = r.WaterHeight(s.z) - r.Swell(s.z), half = r.HalfWidth(s.z), side = s.offset < 0f ? -1f : 1f; var p = r.SpotPosition(s); p.y = level; var root = new GameObject("Landmark " + s.id).transform; root.SetParent(parts.root, false); root.localPosition = p;
            switch (s.id)
            {
                case "pohon_purba": p.y = Mathf.Max(level, r.TerrainHeight(p.x, p.z) - 1.2f); root.localPosition = p; Lod(parts, "pohon_purba", a, root, Vector3.zero, 1f, 12f); Fireflies(parts, root, a, new Vector3(0f, 5f, -5f), 3f, 22); return null;
                case "jembatan_akar":
                {
                    float end = half + 15f; var b = parts.Place("Jembatan", a.Mesh("jembatan_akar"), a.landmark, default, true, root).transform; b.localScale = new Vector3(end / 60f, 1f, 1f); b.localRotation = Quaternion.Euler(0f, r.TangentYaw(s.z), 0f);
                    for (int sd = 0; sd < 2; sd++) if (f.Sample(sd, 17f, s.z, out var g, out _, out _)) Lod(parts, "pohon_purba", a, root, g - p - Vector3.up * 1.5f, .62f, sd == 0 ? 40f : 200f);
                    Fireflies(parts, root, a, new Vector3(0f, 27f, 0f), 26f, 36); return null;
                }
                case "gerbang_karst":
                {
                    float sx = Mathf.Clamp(half / 58f, .72f, 1.4f); const float Tall = 1.35f; /* ujung stalaktit terendah sekitar 80 m di bagian tengah: peluncur bisa lewat setinggi 57-70 m */ var g = parts.Place("Gerbang", a.Mesh("gerbang_karst"), a.landmark, default, true, root).transform; g.localScale = new Vector3(sx, Tall, 1f); g.localRotation = Quaternion.Euler(0f, r.TangentYaw(s.z), 0f); var fx = new FxBrush();
                    foreach (var (x, y, h) in new[] { (-58f, 52f, 52f), (55f, 44f, 44f), (47f, 66f, 60f), (-88f, 70f, 70f) }) Effects.ThinFall(fx, new Vector3(x * sx, y * Tall, -15f), h * Tall, 1.7f, look); parts.Place("Air terjun kecil", parts.Own(fx.ToMesh("Air kecil", 0f)), a.flow, default, false, root).transform.localRotation = g.localRotation; return null;
                }
                case "air_terjun_terbalik": return ReverseFalls(parts, root, a, look);
                case "paus": return Whale(parts, root, a, look, p + Vector3.right * side * 12f, side);
                case "mercusuar": return Lighthouse(parts, root, a);
                default: Debug.LogWarning("Landmark tidak dikenal: " + s.id); return null;
            }
        }

        static void Lod(WorldParts parts, string id, WorldAssets a, Transform root, Vector3 at, float scale, float yaw)
        {
            var g = new GameObject(id).transform; g.SetParent(root, false); g.localPosition = at; g.localScale = Vector3.one * scale; g.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var near = parts.Place("Dekat", a.Mesh(scale < 1f ? id + "_mid" : id), a.landmark, default, true, g); var far = parts.Place("Jauh", a.Mesh(id + "_far"), a.landmark, default, false, g); var lod = g.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(.5f, new Renderer[] { near }), new LOD(.005f, new Renderer[] { far }) }); lod.RecalculateBounds();
        }

        static void Fireflies(WorldParts parts, Transform root, WorldAssets a, Vector3 c, float spread, int n)
        {
            var rnd = new System.Random(4); float R(float x, float y) => x + (float)rnd.NextDouble() * (y - x); var fx = new FxBrush(); for (int i = 0; i < n; i++) { float s = R(.12f, .26f); fx.Puff(c + new Vector3(R(-1f, 1f) * spread, R(-.8f, 1f) * Mathf.Min(6f, spread), R(-1f, .4f) * Mathf.Min(8f, spread)), new Vector3(R(-.3f, .3f), R(.1f, .5f), R(-.3f, .3f)), new Vector2(s, s), H("FFE27A", 1f), R(3f, 6f), R(0f, 1f), 1f); }
            parts.Place("Kunang-kunang", parts.Own(fx.ToMesh("Kunang", 6f)), a.puffGlow, default, false, root);
        }

        // ---------- air terjun terbalik ----------
        static Action<float> ReverseFalls(WorldParts parts, Transform root, WorldAssets a, WorldLook look)
        {
            root.localRotation = Quaternion.Euler(0f, 0f, 0f); parts.Place("Cadas", a.Mesh("cadas_terbalik"), a.landmark, default, true, root); var fx = new FxBrush(); const float Top = 92f;
            float Radius(float u) => Mathf.Lerp(8.5f, 4.6f, Mathf.SmoothStep(0f, 1f, u * 2.4f)) + 15f * Mathf.Pow(Mathf.InverseLerp(.55f, 1f, u), 2.2f);
            for (int layer = 0; layer < 3; layer++)
            {
                int strips = layer == 0 ? 9 : 7;
                for (int i = 0; i < strips; i++)
                {
                    float a0 = (i + layer * .35f) * 6.283f / strips, tw = layer == 0 ? .5f : .9f, spread = 6.283f / strips * (layer == 0 ? .72f : .42f); var l = new List<Vector3>(); var r = new List<Vector3>();
                    for (int k = 0; k <= 18; k++) { float u = k / 18f, y = u * Top, rad = Radius(u) * (layer == 0 ? .8f : 1f + layer * .13f); float an = a0 + u * tw * 6.283f * .6f; l.Add(new Vector3(Mathf.Cos(an - spread) * rad, y, Mathf.Sin(an - spread) * rad)); r.Add(new Vector3(Mathf.Cos(an + spread) * rad, y, Mathf.Sin(an + spread) * rad)); }
                    fx.Ribbon(l, r, layer == 0 ? H("BFEAF2", .95f) : H("FFFFFF", .85f), new Vector4(.42f + layer * .16f, .55f, .012f, layer == 0 ? .5f : .08f), layer == 0 ? .1f : .2f, .25f);
                }
            }
            parts.Place("Air naik", parts.Own(fx.ToMesh("Air naik", 0f)), a.flow, default, false, root);
            fx = new FxBrush(); var rnd = new System.Random(8); float R(float x, float y) => x + (float)rnd.NextDouble() * (y - x);
            for (int i = 0; i < 26; i++) { float an = i * 2.4f, q = R(7f, 30f), s = R(9f, 15f); fx.Puff(new Vector3(Mathf.Cos(an) * q, Top + R(-6f, 6f), Mathf.Sin(an) * q), new Vector3(0f, R(.1f, .5f), 0f), new Vector2(s, s * .62f), H("FFFFFF", .8f), R(14f, 22f), R(0f, 1f), 1.3f, 0f, .05f); }
            for (int i = 0; i < 16; i++) { float an = i * 2.4f, q = R(3f, 10f), s = R(3f, 6f); fx.Puff(new Vector3(Mathf.Cos(an) * q, 1f, Mathf.Sin(an) * q), new Vector3(0f, R(2f, 5f), 0f), new Vector2(s, s), H("FFFFFF", .5f), R(3f, 5f), R(0f, 1f), 1.6f, -10f); }
            for (int i = 0; i < 26; i++) { float an = i * 2.4f, q = R(4f, 8f), s = R(.25f, .7f); fx.Puff(new Vector3(Mathf.Cos(an) * q, R(1f, 8f), Mathf.Sin(an) * q), new Vector3(0f, R(12f, 18f), 0f), new Vector2(s, s * 1.5f), H("FFFFFF", 1f), R(4f, 6f), R(0f, 1f), 1f, 0f, .8f); }
            parts.Place("Mahkota awan", parts.Own(fx.ToMesh("Mahkota awan", 40f)), a.puff, default, false, root); return null;
        }

        // ---------- paus ----------
        const float Cycle = 13.2f, Splash = 2.2f, Rise = 7.2f; // Cycle kelipatan Splash agar partikel serempak
        static Action<float> Whale(WorldParts parts, Transform root, WorldAssets a, WorldLook look, Vector3 center, float side)
        {
            root.localPosition = center; root.localRotation = Quaternion.Euler(0f, -side * 62f, 0f); var mat = parts.Own(new Material(a.creature)); var body = parts.Place("Paus", a.Mesh("paus"), mat, default, true, root); var t0 = body.transform; int bend = Shader.PropertyToID("_Bend"); const float Run = 25f;
            GameObject Burst(float z, float at, float power)
            {
                var fx = new FxBrush(); var rnd = new System.Random((int)(z + 90f)); float R(float x, float y) => x + (float)rnd.NextDouble() * (y - x); float phase = 1f - at % Splash / Splash;
                for (int i = 0; i < 46; i++) { float an = R(0f, 6.283f), q = R(2f, 7f), s = R(1.6f, 4.4f) * power; var d = new Vector3(Mathf.Cos(an), 0f, Mathf.Sin(an)); fx.Puff(new Vector3(0f, .5f, z) + d * q, d * R(3f, 9f) * power + Vector3.up * R(9f, 21f) * power, new Vector2(s, s * 1.3f), H(look.foam, .85f), Splash, phase, 1.9f, R(26f, 40f) * power); }
                for (int i = 0; i < 14; i++) { float an = i * .449f; var d = new Vector3(Mathf.Cos(an), 0f, Mathf.Sin(an)); fx.Puff(new Vector3(0f, .6f, z) + d * 6f, d * 7f, new Vector2(7f, 3f), H(look.foam, .6f), Splash, phase, 1.8f); }
                var g = parts.Place("Cipratan", parts.Own(fx.ToMesh("Cipratan", 60f)), a.puff, default, false, root).gameObject; g.SetActive(false); return g;
            }
            var up = Burst(-Run * .62f, 0f, 1f); var down = Burst(Run * .95f, Rise - .9f, 1.25f);
            return time =>
            {
                float c = Mathf.Repeat(time, Cycle), u = c / Rise; bool seen = u < 1f; if (body.enabled != seen) body.enabled = seen; bool e = c < Splash, x = c > Rise - .9f && c < Rise - .9f + Splash; if (up.activeSelf != e) up.SetActive(e); if (down.activeSelf != x) down.SetActive(x);
                if (!seen) return; float y = -21f + 44f * Mathf.Sin(u * Mathf.PI); t0.localPosition = new Vector3(0f, y, Mathf.Lerp(-Run, Run, u)); float pitch = Mathf.Lerp(-62f, 50f, Mathf.SmoothStep(0f, 1f, u)); t0.localRotation = Quaternion.Euler(pitch, 0f, Mathf.Sin(u * 3.1f) * -side * 26f); mat.SetFloat(bend, Mathf.Sin(u * 6.283f) * -.006f - .004f);
            };
        }

        // ---------- mercusuar ----------
        static Action<float> Lighthouse(WorldParts parts, Transform root, WorldAssets a)
        {
            parts.Place("Menara", a.Mesh("mercusuar"), a.landmark, default, true, root); parts.Place("Lampu", a.Mesh("mercusuar_lampu"), a.glow, default, false, root); var fx = new FxBrush();
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 2; k++) { var ax = k == 0 ? Vector3.up : Vector3.right; Vector3 A(float z, float w, float sg) => new Vector3(0f, 0f, z * s) + ax * w * sg; fx.Ribbon(new[] { A(1f, 1.1f, -1f), A(45f, 4.2f, -1f), A(130f, 11f, -1f) }, new[] { A(1f, 1.1f, 1f), A(45f, 4.2f, 1f), A(130f, 11f, 1f) }, H("FFE7AE", .5f), new Vector4(.03f, .2f, .004f, .45f), .55f, 1f); }
            var beam = parts.Place("Sorot", parts.Own(fx.ToMesh("Sorot", 0f)), a.flow, new Vector3(0f, 45.4f, 0f), false, root).transform; var halo = new FxBrush(); halo.Puff(new Vector3(0f, 45.4f, 0f), Vector3.zero, new Vector2(8f, 8f), H("FFDC96", .8f), 4f, 0f, 1.1f); halo.Puff(new Vector3(0f, 45.4f, 0f), Vector3.zero, new Vector2(8f, 8f), H("FFDC96", .8f), 4f, .5f, 1.1f); parts.Place("Cahaya lampu", parts.Own(halo.ToMesh("Halo", 10f)), a.puffGlow, default, false, root);
            return time => beam.localRotation = Quaternion.Euler(0f, time * 26f, 0f);
        }
    }
}
