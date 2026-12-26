using System.Collections.Generic;
using Acuan.Core;
using UnityEngine;

namespace Acuan.World
{
    /// <summary>Embun, cipratan, berkas cahaya, dan pusaran angin naik. Semua bergerak di shader, tanpa kerja CPU per frame.</summary>
    static class Effects
    {
        static Color H(string h, float a) { var c = WorldLook.Hex(h); c.a = a; return c; }

        /// <summary>Tirai tambahan di depan air terjun serta kabut dan cipratan di kakinya.</summary>
        /// <summary>Setengah lebar sungai yang bibirnya mulai berlekuk, dan jarak lekuk terjauh ke hulu.</summary>
        public const float WideFrom = 20f, LipReach = 20f;

        /// <summary>
        /// Bibir air terjun bergeser menurut posisi melintang, supaya tidak lurus seperti penggaris. Di sungai lebar
        /// bibirnya membentuk teluk-teluk dalam; jalur tengah dan tepi sungai tetap dekat garis yang dipakai fisika dan daratan.
        /// </summary>
        public static float LipShift(float lip, float z, float lateral, float half)
        {
            float near = Mathf.Clamp01(Mathf.Min(z - (lip - LipReach), lip + RouteProfile.FallsLength + 5f - z) / 4f);
            return near <= 0f ? 0f : near * LipOffset(lip, lateral, half);
        }

        static float LipOffset(float lip, float lateral, float half)
        {
            // Positif = air jatuh lebih awal. Ke arah hilir dibatasi supaya pemain tidak tampak tenggelam.
            float small = Mathf.Clamp(.9f + (Mathf.PerlinNoise(lateral * .095f + lip * .37f, .37f) - .5f) * 8f, -1f, 3.2f);
            float u = Mathf.Abs(lateral), zone = Mathf.InverseLerp(WideFrom, 42f, half) * Mathf.SmoothStep(0f, 1f, (u - 3f) / 9f) * Mathf.SmoothStep(0f, 1f, (half - 8f - u) / 9f);
            if (zone <= 0f) return small;
            float bay = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.28f, .68f, Mathf.PerlinNoise(lateral * .055f + lip * .71f, 3.1f)));
            return small + zone * (1f + bay * 9f + Mathf.PerlinNoise(lateral * .21f + lip * .13f, 7.7f) * 2.6f);
        }

        static float Surface(RouteProfile r, float lip, float x, float z) => r.WaterHeight(z + LipShift(lip, z, x - r.CenterX(z), r.HalfWidth(z)));
        /// <summary>Letak bibir sebenarnya pada posisi melintang x.</summary>
        internal static float LipAt(RouteProfile r, float lip, float x) => lip - LipOffset(lip, x - r.CenterX(lip), r.HalfWidth(lip));

        /// <summary>Bebatuan hiasan. Letaknya dari FallStream, sehingga arus menyibak dan tirainya terbelah tepat di batu yang terlihat.</summary>
        static void FallRocks(WorldParts parts, RouteProfile r, WorldAssets a, FallStream stream, float lip, float half, System.Random rnd, FxBrush spray, Color foam)
        {
            float R(float x, float y) => x + (float)rnd.NextDouble() * (y - x);
            var dry = a.ScanMaterial("batu"); var wet = a.ScanMaterial("batu_basah");
            // size = setengah lebar batu dalam meter; near = model rapat untuk batu yang dilihat dari dekat.
            void Rock(float x, float y, float z, float size, float tall, bool near, Material look)
            {
                var mesh = a.Scan(near ? "batu_rintang_" + rnd.Next(4) : "batu_tepi_0"); var e = mesh.bounds.extents; float k = size / Mathf.Max(e.x, e.z);
                var rock = parts.Nearby(parts.Place("Batu air terjun", mesh, look, new Vector3(x, y, z), true));
                rock.transform.localScale = new Vector3(k, size * tall / e.y, k);
                rock.transform.rotation = Quaternion.Euler(R(-14f, 14f), R(0f, 360f), R(-14f, 14f));
            }

            float top = stream.top, low = stream.low, foot = lip + RouteProfile.FallsLength;
            foreach (var k in stream.rocks)
            {
                Rock(k.x, (k.pool ? low : top) + k.rise - k.size * k.tall, k.z, k.size, k.tall, !k.pool || rnd.Next(3) > 0, k.pool || rnd.Next(3) > 0 ? wet : dry);
                if (k.middle) continue;
                float water = k.pool ? low : top;
                if (!k.pool)
                {
                    Rock(k.x + R(-1f, 1f) * k.size * 1.2f, top - k.size * .25f, k.z - k.size * R(.4f, .9f), k.size * R(.3f, .5f), .8f, true, wet);
                    // Tonjolan tebing di bawah batu bibir, tempat tirainya terbelah.
                    float down = Mathf.Min(k.size * R(1.6f, 2.4f), (top - low) * .4f), x = k.x + R(-.3f, .3f) * k.size, z = k.z;
                    while (z < foot && Surface(r, lip, x, z) > top - down) z += .3f;
                    Rock(x, top - down, z, k.size * R(.6f, .85f), R(1f, 1.4f), false, wet);
                }
                // Cipratan: butir kecil yang terlempar ke atas dan jatuh lagi di titik arus menghantam batu.
                for (int i = 0; i < 16; i++)
                {
                    float life = R(.8f, 1.3f), high = R(.4f, 1.7f) * Mathf.Lerp(.7f, 1.3f, Mathf.InverseLerp(1f, 3f, k.size)), s = R(.04f, .12f) * Mathf.Lerp(.9f, 1.4f, Mathf.InverseLerp(1f, 3f, k.size));
                    spray.Puff(new Vector3(k.x + R(-.7f, .7f) * k.size, water + s, k.z - k.size * R(.85f, 1.1f)), new Vector3(R(-1.3f, 1.3f), high * 4f / life, R(-.8f, .5f)), new Vector2(s, s * 1.3f), foam, life, R(0f, 1f), 1.6f, high * 4f);
                }
            }
            // Tumpukan besar di kedua tebing, dari hulu bibir turun sampai ke kolam.
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 12; i++)
                {
                    float t = i / 11f, z = lip + Mathf.Lerp(-7f, 14f, t) + R(-1f, 1f), size = R(2f, 4.2f) * (half > 30f ? 1.15f : .85f), x = r.CenterX(z) + side * (half + R(0f, 5f));
                    Rock(x, Mathf.Lerp(top, low, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lip, foot, z))) + size * R(-.2f, .35f), z, size, R(.7f, 1.15f), i % 2 == 0, dry);
                }
        }

        public static void Falls(WorldParts parts, RouteProfile r, WorldAssets a, float lip, float drop, WorldLook look)
        {
            var rnd = new System.Random((int)lip); float R(float x, float y) => x + (float)rnd.NextDouble() * (y - x);
            float half = r.HalfWidth(lip + 4f), c = r.CenterX(lip + 4f), foot = lip + RouteProfile.FallsLength, low = r.WaterHeight(foot); var white = H(look.foam, 1f); var fx = new FxBrush(); var stream = new FallStream(r, lip);
            // Tirai menempel di muka air dan mulai di bawah bibir, supaya tidak menyembul sebagai gigi kotak dari atas.
            int strips = Mathf.CeilToInt(half * 2f / 4f);
            for (int layer = 0; layer < 2; layer++) for (int i = 0; i < strips; i++)
            {
                float w = R(1.4f, 3.8f), x = c + Mathf.Lerp(-half + 1.5f, half - 1.5f, (i + R(.1f, .9f)) / strips), from = R(1.7f, 3.4f) + layer * .7f; if (stream.Covered(x)) continue; var l = new List<Vector3>(); var rr = new List<Vector3>();
                float edge = LipAt(r, lip, x); for (int k = 0; k <= 12; k++) { float t = k / 12f, z = Mathf.Lerp(edge + from, edge + RouteProfile.FallsLength + .8f, t), px = x + r.CenterX(z) - c; var p = new Vector3(px, Mathf.Max(low, Surface(r, lip, px, z)) + .12f + layer * .1f, z + .15f); float ww = w * Mathf.Lerp(.1f, 1.15f, Mathf.Sin(Mathf.Min(1f, t * 1.7f) * 1.57f)); l.Add(p + Vector3.left * ww * .5f); rr.Add(p + Vector3.right * ww * .5f); }
                white.a = layer == 0 ? .75f : .5f; fx.Ribbon(l, rr, white, new Vector4(layer == 0 ? .5f : .75f, .5f, .016f, -.06f), .34f, .12f);
            }
            parts.Place("Tirai", parts.Own(fx.ToMesh("Tirai", 0f)), a.flow);

            fx = new FxBrush(); FallRocks(parts, r, a, stream, lip, half, rnd, fx, H(look.foam, .75f)); int n = Mathf.Clamp(Mathf.RoundToInt(half * .8f), 14, 34); float big = Mathf.Lerp(.75f, 1.3f, Mathf.InverseLerp(20f, 70f, drop));
            for (int i = 0; i < n; i++)
            {
                float x = c + Mathf.Lerp(-half, half, (i + R(0f, 1f)) / n), s = R(5f, 9.5f) * big; Color col = H(look.foam, R(.3f, .55f)); fx.Puff(new Vector3(x, low + s * .25f, foot + R(-1f, 5f)), new Vector3(R(-.8f, .8f), R(1.4f, 3.4f) * big, R(1.5f, 4.5f)), new Vector2(s, s * .8f), col, R(3.4f, 5.6f), R(0f, 1f), 2.1f);
                if (i % 2 == 0) fx.Puff(new Vector3(x + R(-2f, 2f), low + 1f, foot + R(-.5f, 2f)), new Vector3(R(-1f, 1f), R(6f, 11f), R(2f, 6f)), new Vector2(R(1.4f, 2.6f), R(1.8f, 3.4f)), H(look.foam, .8f), R(1.3f, 2f), R(0f, 1f), 1.8f, 11f);
            }
            for (int i = 0; i < 5; i++) fx.Puff(new Vector3(c + R(-half, half), low + drop * R(.12f, .4f), foot + R(4f, 16f)), new Vector3(R(-1f, 1f), R(.5f, 1.4f), R(.5f, 2f)), new Vector2(R(14f, 22f), R(9f, 15f)) * big, H(look.foam, .2f), R(8f, 12f), R(0f, 1f), 1.4f);
            // Kabut yang naik dari balik bibir: menutup garis tajam antara air atas dan air jauh di bawahnya.
            // Kecil dan agak ke hilir, supaya tidak terpotong lurus oleh permukaan air di hulu.
            float top = r.WaterHeight(lip - 1f), step = Mathf.Lerp(1.7f, .95f, Mathf.InverseLerp(20f, 50f, drop));
            for (float x = c - half; x < c + half; x += R(.7f, 1.3f) * step)
            {
                float z = LipAt(r, lip, x) + R(2.2f, 5.5f), s = R(1.8f, 3.4f);
                fx.Puff(new Vector3(x, top - R(.8f, 2.6f), z), new Vector3(R(-.5f, .5f), R(.4f, 1f), R(.5f, 1.6f)), new Vector2(s, s * R(.55f, .8f)), H(look.foam, R(.3f, .6f)), R(2.6f, 4.6f), R(0f, 1f), 1.7f);
            }
            parts.Place("Kabut air terjun", parts.Own(fx.ToMesh("Kabut", 30f)), a.puff);
        }

        /// <summary>Embun rendah yang hanyut di atas danau dan di sela pohon.</summary>
        public static void DriftingMist(WorldParts parts, LandForm f, WorldAssets a, WorldLook look, float every, float alpha, bool banksOnly)
        {
            var r = f.route; var rnd = new System.Random(r.Mission.seed + 3); float R(float x, float y) => x + (float)rnd.NextDouble() * (y - x); FxBrush fx = null; float start = 0f;
            for (float z = 40f; z < r.Length + 220f; z += every * R(.7f, 1.3f))
            {
                bool nearFalls = false; foreach (var fl in r.Falls) if (z > fl.z - 50f && z < fl.z + 45f) nearFalls = true; if (nearFalls) continue;
                if (fx == null) { fx = new FxBrush(); start = z; }
                float h = r.HalfWidth(z), y = r.WaterHeight(z), sg = R(-1f, 1f) < 0f ? -1f : 1f, off = banksOnly ? h + R(4f, 26f) : R(.45f, 1.15f) * h, w = R(13f, 26f); float up = 0f; if (off > h && f.Sample(sg < 0f ? 0 : 1, off - h, z, out var g, out _, out float ab)) up = Mathf.Max(0f, ab);
                fx.Puff(new Vector3(r.CenterX(z) + sg * off, y + up + w * .16f + R(.5f, 3f), z), new Vector3(R(.2f, .7f), .03f, R(-.2f, .2f)), new Vector2(w, w * R(.14f, .24f)), H(look.cloudLit, alpha * R(.7f, 1.2f)), R(24f, 38f), R(0f, 1f), 1.25f);
                if (z - start > 220f) { parts.Nearby(parts.Place("Embun", parts.Own(fx.ToMesh("Embun", 40f)), a.puff)); fx = null; }
            }
            if (fx != null && fx.Count > 0) parts.Nearby(parts.Place("Embun", parts.Own(fx.ToMesh("Embun", 40f)), a.puff));
        }

        /// <summary>Berkas cahaya miring dari sela tajuk.</summary>
        public static void LightShafts(WorldParts parts, LandForm f, WorldAssets a, WorldLook look, float every, float alpha)
        {
            var r = f.route; var rnd = new System.Random(r.Mission.seed + 9); float R(float x, float y) => x + (float)rnd.NextDouble() * (y - x); var from = WorldLook.Direction(new Vector2(look.sun.x + 28f, 52f)); FxBrush fx = null; int n = 0;
            for (float z = 55f; z < r.Length + 120f; z += every * R(.6f, 1.4f))
            {
                float sg = (n++ & 1) == 0 ? -1f : 1f, off = R(3f, 16f); if (!f.Sample(sg < 0f ? 0 : 1, off, z, out var g, out _, out _)) continue; fx ??= new FxBrush();
                for (int i = 0; i < 3; i++) { float len = R(26f, 40f), w = R(1.6f, 4.2f); var p = g + new Vector3(R(-5f, 5f), -1f, R(-5f, 5f)); fx.Ribbon(new[] { p + Vector3.left * w * .7f, p + from * len * .5f + Vector3.left * w * .5f, p + from * len + Vector3.left * w * .4f }, new[] { p + Vector3.right * w * .7f, p + from * len * .5f + Vector3.right * w * .5f, p + from * len + Vector3.right * w * .4f }, H(look.glow, alpha * R(.4f, .8f)), new Vector4(.02f, .6f, .01f, .42f), .5f, 1f); }
                if (n % 8 == 0) { parts.Nearby(parts.Place("Berkas cahaya", parts.Own(fx.ToMesh("Berkas", 0f)), a.flow)); fx = null; }
            }
            if (fx != null) parts.Nearby(parts.Place("Berkas cahaya", parts.Own(fx.ToMesh("Berkas", 0f)), a.flow));
        }

        /// <summary>Kolom angin naik: pita berpilin, daun dan kelopak yang terangkat, dan pusaran di permukaan air.</summary>
        public static void Thermal(WorldParts parts, RouteProfile r, SpotDefinition t, WorldAssets a, int world)
        {
            var rnd = new System.Random((int)t.z); float R(float x, float y) => x + (float)rnd.NextDouble() * (y - x); var p = r.SpotPosition(t); p.y = r.WaterHeight(t.z) - r.Swell(t.z); const float Top = 78f; var fx = new FxBrush(); Color tint = world == WorldIds.TelukSenja ? H("FFE9C0", 1f) : H("F4FFF6", 1f);
            // Tabung goresan tegak tipis: memperlihatkan batas kolom dan arah naiknya.
            for (int i = 0; i < 14; i++) { float a0 = i * .4488f, a1 = a0 + .36f, q = t.radius * .92f; var l = new List<Vector3>(); var rr = new List<Vector3>(); for (int k = 0; k <= 5; k++) { float u = k / 5f, g = q * (1f + .16f * u), tw = u * .7f; l.Add(p + new Vector3(Mathf.Cos(a0 + tw) * g, u * Top, Mathf.Sin(a0 + tw) * g)); rr.Add(p + new Vector3(Mathf.Cos(a1 + tw) * g, u * Top, Mathf.Sin(a1 + tw) * g)); } tint.a = .3f; fx.Ribbon(l, rr, tint, new Vector4(.22f, .9f, .007f, -.06f), .42f, .3f); }
            // busur-busur mendatar yang menanjak bertumpuk: terbaca sebagai pusaran naik tanpa garis bersilangan
            for (int i = 0; i < 11; i++)
            {
                float u0 = i / 11f, rad = t.radius * (.55f + .4f * u0 + .1f * Mathf.Sin(i * 2.3f)), a0 = i * 2.2f, y0 = 3f + u0 * (Top - 14f), w = 2.2f + 1.6f * u0; var l = new List<Vector3>(); var rr = new List<Vector3>();
                for (int k = 0; k <= 22; k++) { float u = k / 22f, ang = a0 + u * 3.9f; var d = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)); var c = p + d * (rad * (1f + .08f * u)) + Vector3.up * (y0 + u * 7f); float ww = w * Mathf.Sin(Mathf.PI * Mathf.Lerp(.08f, .97f, u)); l.Add(c - d * ww * .35f + Vector3.down * ww * .5f); rr.Add(c + d * ww * .35f + Vector3.up * ww * .5f); }
                tint.a = .62f; fx.Ribbon(l, rr, tint, new Vector4(.3f, .3f, .012f, .22f), .45f, .35f);
            }
            for (int i = 0; i < 3; i++) { var l = new List<Vector3>(); var rr = new List<Vector3>(); float q = t.radius * (.45f + i * .27f); for (int k = 0; k <= 32; k++) { float ang = k / 32f * 5.4f + i * 2.1f; var d = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)); var c = p + Vector3.up * 1.1f; l.Add(c + d * (q - .9f)); rr.Add(c + d * (q + .9f)); } tint.a = .55f; fx.Ribbon(l, rr, tint, new Vector4(.12f, .4f, .02f, .15f), .35f, .3f); }
            parts.Place("Angin naik", parts.Own(fx.ToMesh("Angin naik", 0f)), a.flow, p * 0f);
            fx = new FxBrush(); string[] leaf = world == WorldIds.TelukSenja ? new[] { "FFB27A", "FFE0A0", "F58A6E" } : world == WorldIds.DanauAwan ? new[] { "FFFFFF", "FFD3DE", "B9D877" } : new[] { "C9DB62", "F2D264", "9CC454" };
            for (int i = 0; i < 44; i++) { float ang = R(0f, 6.283f), q = t.radius * R(.25f, 1f), s = R(.3f, .62f), life = R(7f, 11f); fx.Puff(p + new Vector3(Mathf.Cos(ang) * q, 1f, Mathf.Sin(ang) * q), Vector3.up * (Top * .92f / life), new Vector2(s, s), H(leaf[i % 3], 1f), life, R(0f, 1f), 1f, 0f, R(.5f, .95f), new Vector2(p.x, p.z)); }
            parts.Place("Daun terangkat", parts.Own(fx.ToMesh("Daun", 24f)), a.puffLeaf);
        }

        /// <summary>Air terjun tipis di tebing yang jauh.</summary>
        public static void ThinFall(FxBrush fx, Vector3 top, float height, float width, WorldLook look)
        {
            var l = new List<Vector3>(); var r = new List<Vector3>(); for (int k = 0; k <= 5; k++) { float u = k / 5f, w = width * (.7f + .6f * u); var p = top + new Vector3(0f, -height * u, -1.2f * Mathf.Sqrt(u)); l.Add(p + Vector3.left * w); r.Add(p + Vector3.right * w); }
            fx.Ribbon(l, r, H(look.foam, .95f), new Vector4(.35f, .5f, .013f, .55f), .14f, .2f);
        }
    }
}
