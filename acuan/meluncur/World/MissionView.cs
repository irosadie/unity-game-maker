using System;
using System.Collections.Generic;
using Acuan.Core;
using UnityEngine;

namespace Acuan.World
{
    /// <summary>Satu dunia misi lengkap: daratan, air, tumbuhan, langit, landmark, angin naik, dan dermaga tujuan.</summary>
    public sealed class MissionView : IWorldView
    {
        readonly WorldParts parts; readonly WorldLook look; readonly RouteProfile route; readonly Vegetation plants; readonly List<Action<float>> moving = new List<Action<float>>(); readonly Transform backdrop, ocean; float mistBase = float.NaN; readonly WorldStats stats;
        public Vector3 RecipientPoint { get; }
        public Vector3[] KittenPoints { get; } = Array.Empty<Vector3>();
        const float SeaLevel = -0.55f, DeckHeight = 0.62f;

        public MissionView(RouteProfile r, Transform parent)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); route = r; int world = r.Mission.world; var a = WorldAssets.Get; look = WorldLook.Of(world); parts = new WorldParts(parent, "Dunia"); look.Apply(parts.root, a); look.Tick(0f);
            var land = new LandForm(r, world); long t1 = clock.ElapsedMilliseconds; GroundBuilder.Terrain(parts, land, look, a.terrain); GroundBuilder.Water(parts, land, look, a, r.Length + (world == WorldIds.TelukSenja ? 230f : 400f)); long t2 = clock.ElapsedMilliseconds;
            backdrop = GroundBuilder.Backdrop(parts, look, world, false, r.Mission.seed % 50, a.backdrop);
            if (world == WorldIds.DanauAwan) { GroundBuilder.CloudSea(parts, land, a.cloudSea, 15f); FarFalls(land, a); }
            if (world == WorldIds.TelukSenja) { ocean = GroundBuilder.Ocean(parts, look, a); Bay(land, a); }

            var clear = new List<(Vector2, float)>(); void Clear(SpotDefinition s, float rad) { if (s != null && s.Exists) { var p = r.SpotPosition(s); clear.Add((new Vector2(p.x, p.z), rad)); } }
            foreach (var k in r.Mission.kittens) Clear(k, 6f); Clear(r.Mission.secret, 6f); Clear(r.Mission.target, Mathf.Max(8f, (r.Mission.target?.radius ?? 0f) * LotusPlan.Spread + 2f)); if (r.Mission.landmark != null && r.Mission.landmark.Exists) Clear(r.Mission.landmark, r.Mission.landmark.id == "pohon_purba" ? 13f : 20f);
            float cx = r.CenterX(r.Length), water = r.WaterHeight(r.Length); RecipientPoint = new Vector3(cx + 2.6f, water + DeckHeight, r.Length + 8f); clear.Add((new Vector2(cx + r.HalfWidth(r.Length) + 7f, r.Length + 8f), 9f));
            plants = new Vegetation(land, Flora.Of(world, false), a, clear); long t3 = clock.ElapsedMilliseconds;

            foreach (var f in r.Falls) Effects.Falls(parts, r, a, f.z, f.height, look); foreach (var t in r.Mission.thermals) Effects.Thermal(parts, r, t, a, world);
            if (world == WorldIds.SungaiPagi) { Effects.DriftingMist(parts, land, a, look, 34f, .34f, false); Effects.LightShafts(parts, land, a, look, 30f, .2f); } else if (world == WorldIds.DanauAwan) Effects.DriftingMist(parts, land, a, look, 60f, .3f, false);
            if (r.Mission.landmark != null && r.Mission.landmark.Exists) { var m = Landmarks.Build(parts, land, r.Mission.landmark, a, look); if (m != null) moving.Add(m); }
            Finish(land, a, cx, water); stats = WorldStats.Create(parts.root); Debug.Log($"ACUAN DUNIA {r.Mission.id}: dibangun {clock.ElapsedMilliseconds} ms (kisi {t1}, tanah dan air {t2 - t1}, tumbuhan {t3 - t2}), {plants.Total} tumbuhan, panjang {r.Length:0} m");
        }

        /// <summary>Dermaga penerima di kanan, jalan papan ke tepi, dan gapura bendera yang dilewati pemain.</summary>
        void Finish(LandForm land, WorldAssets a, float cx, float water)
        {
            float L = route.Length, half = route.HalfWidth(L + 8f); var rnd = new System.Random(3); var b = new MeshBrush { at = Matrix4x4.Translate(new Vector3(cx, water, L)) }; var glow = new MeshBrush { at = b.at }; const float D = DeckHeight; float shore = half + 5.5f;
            Carpentry.Deck(b, Rect.MinMaxRect(1.5f, 6f, 6.6f, 10.6f), D, rnd, .5f, 3.4f, 2.4f); Carpentry.Deck(b, Rect.MinMaxRect(6.6f, 7.3f, shore, 9.1f), D, rnd, .62f, 4f, 5f);
            var posts = new[] { (new Vector3(1.7f, D, 6.15f), 3.5f, 1f), (new Vector3(6.4f, D, 6.15f), 3.5f, -1f), (new Vector3(6.4f, D, 10.45f), 2.6f, 1f) }; foreach (var (p, h, s) in posts) Lantern(b, glow, p, h, s); for (float x = 13f; x < shore - 2f; x += 9f) Lantern(b, glow, new Vector3(x, D, 9.05f), 2.5f, 1f);
            Carpentry.Bunting(b, posts[0].Item1 + Vector3.up * 3.4f, posts[1].Item1 + Vector3.up * 3.4f, .55f, 11, .3f); Carpentry.Bunting(b, posts[1].Item1 + Vector3.up * 3.4f, posts[2].Item1 + Vector3.up * 2.5f, .5f, 9, .28f);
            Carpentry.Crate(b, new Vector3(5.7f, D, 9.8f), .72f, 12f, Carpentry.Plank); Carpentry.Crate(b, new Vector3(4.9f, D, 10f), .52f, -20f, Carpentry.Plank); Carpentry.Barrel(b, new Vector3(6.1f, D, 7f), .3f, .75f, Carpentry.PlankDark);
            for (int s = -1; s <= 1; s += 2) { var foot = new Vector3(s * 5.6f, -3f, -12f); Carpentry.Pole(b, foot, foot + Vector3.up * 10.2f, .15f, Carpentry.Post); Lantern(b, glow, foot + Vector3.up * 3f + Vector3.forward * .02f, 5.4f, -s); } Carpentry.Bunting(b, new Vector3(-5.6f, 7f, -12f), new Vector3(5.6f, 7f, -12f), 1.1f, 19, .46f);
            if (land.Sample(1, 9f, L + 8f, out var g, out _, out _)) Hut(b, glow, g - new Vector3(cx, water, L) + Vector3.up * .4f, -96f);
            parts.Place("Dermaga", parts.Own(b.ToMesh("Dermaga")), a.wood, default, true); parts.Place("Lentera", parts.Own(glow.ToMesh("Lentera")), a.glow); Halo(glow, a);
        }
        internal static void Lantern(MeshBrush b, MeshBrush glow, Vector3 p, float h, float side) { Carpentry.LanternPost(b, p, h, side); glow.Blob(Carpentry.LanternPoint(p, h, side), new Vector3(.24f, .3f, .24f), 9, 6, d => Color.Lerp(WorldLook.Hex("FF9A4A"), WorldLook.Hex("FFE2A0"), 1f - Mathf.Abs(d.y)), 0f, Atlas.Solid); }
        /// <summary>Lingkaran cahaya lembut di tiap bola lentera (satu bola = 70 titik).</summary>
        void Halo(MeshBrush glow, WorldAssets a) => HaloFor(parts, glow, a);
        internal static void HaloFor(WorldParts parts, MeshBrush glow, WorldAssets a)
        { var fx = new FxBrush(); var c = WorldLook.Hex("FFB765"); c.a = .5f; for (int i = 0; i + 69 < glow.pos.Count; i += 70) { Vector3 m = Vector3.zero; for (int k = 0; k < 70; k++) m += glow.pos[i + k] / 70f; fx.Puff(m, Vector3.zero, Vector2.one * 1.1f, c, 5f, .2f + i * .013f, 1f); fx.Puff(m, Vector3.zero, Vector2.one * 1.1f, c, 5f, .7f + i * .013f, 1f); } if (fx.Count > 0) parts.Nearby(parts.Place("Pendar", parts.Own(fx.ToMesh("Pendar", 3f)), a.puffGlow)); }

        internal static void Hut(MeshBrush b, MeshBrush glow, Vector3 p, float yaw)
        {
            var keep = b.at; b.at = keep * Matrix4x4.TRS(p, Quaternion.Euler(0f, yaw, 0f), Vector3.one); Color wall = WorldLook.Hex("B98A5E"), thatch = WorldLook.Hex("A98B52"), trim = WorldLook.Hex("EAD9B8");
            Carpentry.Deck(b, Rect.MinMaxRect(-3.4f, -3.6f, 3.4f, 3f), .5f, new System.Random(2), .5f, 3f, 3f); b.Box(new Vector3(0f, 1.8f, .4f), new Vector3(5f, 2.6f, 4f), wall, .05f); b.Box(new Vector3(-1.2f, 1.5f, -1.62f), new Vector3(1.1f, 2f, .1f), Carpentry.Post, .03f); b.Box(new Vector3(1.2f, 1.9f, -1.63f), new Vector3(1.3f, 1f, .1f), trim, .03f);
            for (int s = -1; s <= 1; s += 2) { b.Box(new Vector3(s * 1.75f, 4f, 0f), new Vector3(4.5f, .32f, 6f), thatch * (s > 0 ? 1f : .92f), .1f, Quaternion.Euler(0f, 0f, -s * 38f)); Carpentry.Pole(b, new Vector3(s * 3f, .5f, -2.6f), new Vector3(s * 3f, 3.1f, -2.6f), .09f, Carpentry.Post); } b.Tube(new[] { new Vector3(0f, 5.45f, -3.1f), new Vector3(0f, 5.45f, 3.1f) }, t => .22f, 7, (t, q) => thatch * .8f, 0f, 0f, null, 6f, null, true);
            var gk = glow.at; glow.at = b.at; glow.Blob(new Vector3(0f, 2.7f, -2.6f), new Vector3(.24f, .3f, .24f), 9, 6, d => WorldLook.Hex("FFCB78"), 0f, Atlas.Solid); glow.at = gk; b.at = keep;
        }

        /// <summary>Air terjun tipis di tebing kiri dan kanan danau awan.</summary>
        void FarFalls(LandForm f, WorldAssets a)
        {
            var rnd = new System.Random(route.Mission.seed + 5); FxBrush fx = null; int n = 0;
            for (float z = 90f; z < route.Length + 60f; z += 55f + 60f * (float)rnd.NextDouble())
            {
                int side = n++ & 1; float best = 0f; Vector3 top = default; for (float off = 14f; off < 60f; off += 4f) if (f.Sample(side, off, z, out var p, out _, out float ab) && ab > best && off < 48f) { best = ab; top = p; } if (best < 18f) continue; fx ??= new FxBrush(); f.Sample(side, 3f, z, out var low, out _, out _);
                var l = new List<Vector3>(); var r = new List<Vector3>(); var c = WorldLook.Hex(look.foam); c.a = .95f; float w = 1.1f + (float)rnd.NextDouble() * 1.6f; for (int k = 0; k <= 9; k++) { float off = Mathf.Lerp(40f, 1f, k / 9f); f.Sample(side, off, z, out var q, out var nn, out _); q += nn * .9f; l.Add(q + Vector3.back * w); r.Add(q + Vector3.forward * w); }
                fx.Ribbon(l, r, c, new Vector4(.3f, .45f, .013f, .5f), .12f, .2f); if (n % 5 == 0) { parts.Place("Air terjun tebing", parts.Own(fx.ToMesh("Air tebing", 0f)), a.flow); fx = null; }
            }
            if (fx != null) parts.Place("Air terjun tebing", parts.Own(fx.ToMesh("Air tebing", 0f)), a.flow);
        }

        // ---------- teluk ----------
        void Bay(LandForm f, WorldAssets a)
        {
            float L = route.Length; var rnd = new System.Random(route.Mission.seed + 1); float R(float x, float y) => x + (float)rnd.NextDouble() * (y - x); var boat = a.Mesh("pinisi"); float cx = route.CenterX(L); var boats = new List<(Transform t, float ph)>();
            void Boat(Vector3 p, float yaw, float s) { var t = parts.Place("Pinisi", boat, a.boat, p, false).transform; t.localScale = Vector3.one * s; t.localRotation = Quaternion.Euler(0f, yaw, 0f); boats.Add((t, R(0f, 6f))); }
            Boat(new Vector3(cx - 78f, SeaLevel, L + 340f), 62f, 1.5f); Boat(new Vector3(cx + 60f, SeaLevel, L + 470f), 118f, 1.6f); Boat(new Vector3(cx - 190f, SeaLevel, L + 560f), 75f, 1.5f); for (float z = 180f; z < L; z += 330f) { float sg = R(-1f, 1f) < 0f ? -1f : 1f; Boat(new Vector3(route.CenterX(z) + sg * (route.HalfWidth(z) + R(230f, 330f)), SeaLevel, z), sg * -70f, 1.5f); }
            moving.Add(time => { for (int i = 0; i < boats.Count; i++) { var (t, ph) = boats[i]; var e = t.localEulerAngles; t.localRotation = Quaternion.Euler(Mathf.Sin(time * .7f + ph) * 1.6f, e.y, Mathf.Sin(time * .5f + ph * 2f) * 2.6f); } });

            // Kawanan lumba-lumba melompat bergantian di tepi jalur.
            var mesh = a.Mesh("lumba"); var pods = new List<(Transform t, Vector3 at, float yaw, float ph)>();
            for (float z = 230f; z < L + 220f; z += 250f)
            {
                bool nearFalls = false; foreach (var fl in route.Falls) nearFalls |= Mathf.Abs(z - fl.z) < 70f; if (nearFalls || route.HalfWidth(z) < 34f && z < L) continue; float sg = R(-1f, 1f) < 0f ? -1f : 1f, x = route.CenterX(z) + sg * route.HalfWidth(z) * .72f; for (int i = 0; i < 3; i++) pods.Add((parts.Place("Lumba-lumba", mesh, a.creature).transform, new Vector3(x + i * 3f * -sg, 0f, z + i * 4f), sg * -38f, i * .5f + R(0f, .2f)));
            }
            moving.Add(time =>
            {
                float focus = backdrop.position.z;
                for (int i = 0; i < pods.Count; i++)
                {
                    var (t, at, yaw, ph) = pods[i]; float d = at.z - focus; bool on = d > -30f && d < 420f; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) continue; float u = Mathf.Repeat(time - ph, 4.2f) / 1.7f; if (u > 1f) { t.localPosition = at + Vector3.down * 60f; continue; }
                    var q = Quaternion.Euler(0f, yaw, 0f); t.localScale = Vector3.one * 1.5f; t.localPosition = at + q * Vector3.forward * Mathf.Lerp(-6f, 6f, u) + Vector3.up * (route.WaterHeight(at.z) - 1.6f + 5.6f * Mathf.Sin(u * Mathf.PI)); t.localRotation = q * Quaternion.Euler(Mathf.Lerp(-58f, 58f, u), 0f, 0f);
                }
            });

            // Lentera di tepi pantai.
            for (float z = 40f; z < L + 40f; z += 74f)
            {
                var b = new MeshBrush(); var glow = new MeshBrush(); int side = R(0f, 1f) < .5f ? 0 : 1; for (int i = 0; i < 4; i++) if (f.Sample(side, R(3f, 6.5f), z + i * 7f, out var p, out _, out float ab) && ab > .25f && ab < 3f) Lantern(b, glow, p, R(2.6f, 3.4f), side == 0 ? 1f : -1f);
                if (glow.pos.Count == 0) continue; parts.Nearby(parts.Place("Tiang lentera", parts.Own(b.ToMesh("Tiang lentera")), a.wood)); parts.Nearby(parts.Place("Lentera", parts.Own(glow.ToMesh("Lentera")), a.glow)); HaloFor(parts, glow, a);
            }
        }

        public void SetFocus(Vector3 player, Vector3 camera)
        {
            if (stats != null && stats.Place(route)) camera = Camera.main.transform.position;
            // Dasar embun mengikuti danau di depan, sehingga dari bibir air terjun lembah di bawah tampak berkabut.
            float low = Mathf.Min(route.WaterHeight(camera.z), route.WaterHeight(camera.z + 120f)); float want = Mathf.Lerp(low, route.WaterHeight(camera.z + 240f), .5f); mistBase = float.IsNaN(mistBase) || Mathf.Abs(mistBase - want) > 200f ? want : Mathf.Lerp(mistBase, want, 1f - Mathf.Exp(-Time.deltaTime * 1.2f)); look.Tick(mistBase);
            float level = route.Mission.world == WorldIds.TelukSenja ? 0f : route.WaterHeight(camera.z); backdrop.position = new Vector3(camera.x, Mathf.Lerp(level, camera.y, .25f), camera.z); if (ocean != null) ocean.position = new Vector3(camera.x, SeaLevel, camera.z);
            float time = Time.time; for (int i = 0; i < moving.Count; i++) moving[i](time); parts.Focus(camera.z); plants.Draw(camera); if (stats != null) { stats.Position = player.z; stats.Plants = plants.Triangles; stats.Detail = plants.Detail; }
        }
        public void Dispose() => parts.Dispose();
    }
}
