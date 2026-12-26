using System.Collections.Generic;
using Acuan.Core;
using UnityEngine;

namespace Acuan.World
{
    /// <summary>
    /// Beranda: dermaga kecil di teluk tenang, pagi keemasan. Kamera berada sekitar 7,6 m di arah -Z dan 2,3 m di atas lantai.
    /// Lingkaran 6 m di sekeliling kucing dijaga bebas dari benda tinggi agar kamera lemari bisa berputar.
    /// </summary>
    public sealed class HomeView : IWorldView
    {
        readonly WorldParts parts; readonly WorldLook look = WorldLook.Beranda; readonly Vegetation plants; readonly Transform backdrop; readonly float level; readonly WorldStats stats; readonly Transform boat; readonly Vector3 boatAt;
        public Vector3 RecipientPoint { get; }
        public Vector3[] KittenPoints { get; }

        public HomeView(Transform parent)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); var a = WorldAssets.Get; parts = new WorldParts(parent, "Beranda"); look.Apply(parts.root, a);
            var def = new MissionDefinition { id = "beranda", world = WorldIds.SungaiPagi, seed = 14, segments = new[] { new SegmentDefinition { type = "calm", length = 150f, halfWidth = 13f, bend = 0f, wavelength = 50f }, new SegmentDefinition { type = "lake", length = 330f, halfWidth = 70f, bend = -16f, wavelength = 50f } } };
            var r = new RouteProfile(def); var land = new LandForm(r, WorldIds.SungaiPagi, true); GroundBuilder.Terrain(parts, land, look, a.terrain); GroundBuilder.Water(parts, land, look, a, r.Length + 200f); backdrop = GroundBuilder.Backdrop(parts, look, WorldIds.SungaiPagi, true, 4f, a.backdrop);
            level = r.WaterHeight(62f); const float D = .7f; var o = new Vector3(r.CenterX(62f) + 4.6f, level + D, 62f); RecipientPoint = o;
            plants = new Vegetation(land, Flora.Of(0, true), a, new List<(Vector2, float)> { (new Vector2(o.x, o.z), 7.4f), (new Vector2(o.x + 9f, o.z + 2.6f), 3f) }); Effects.DriftingMist(parts, land, a, look, 26f, .3f, false); Effects.LightShafts(parts, land, a, look, 26f, .16f);

            var rnd = new System.Random(6); var b = new MeshBrush { at = Matrix4x4.Translate(o) }; var glow = new MeshBrush { at = b.at };
            Carpentry.Deck(b, Rect.MinMaxRect(-2.7f, -2.4f, 2.7f, 3.3f), 0f, rnd, .46f, 3f, 2.6f); Carpentry.Deck(b, Rect.MinMaxRect(2.7f, 1.7f, 11.5f, 3.2f), 0f, rnd, .5f, 3f, 3f); Carpentry.Deck(b, Rect.MinMaxRect(-2.7f, 3.3f, -.95f, 11.4f), 0f, rnd, .5f, 3f, 2.6f);
            var points = new List<Vector3>(); void P(float x, float y, float z) => points.Add(o + new Vector3(x, y, z));
            P(-1.3f, 0f, .9f); P(1.35f, 0f, .9f); P(-1.85f, 0f, 2f); P(1.9f, 0f, 1.7f); P(-1.05f, 0f, 2.5f); P(.95f, 0f, 2.5f); P(-2.1f, 0f, 3.6f);
            // peti rendah di belakang kucing, kelompok peti tinggi di ujung dermaga
            Carpentry.Crate(b, new Vector3(2.15f, 0f, 2.75f), .62f, 8f, Carpentry.Plank); P(2.15f, .63f, 2.75f); Carpentry.Crate(b, new Vector3(-2.35f, 0f, 2.75f), .5f, -14f, Carpentry.PlankDark); P(-2.35f, .51f, 2.75f); Carpentry.Barrel(b, new Vector3(3.5f, 0f, 2.9f), .34f, .8f, Carpentry.PlankDark); P(3.5f, .82f, 2.9f);
            P(-1.25f, 0f, 4.5f); P(-2.1f, 0f, 5.3f); P(-1.2f, 0f, 6.1f); P(-2.2f, 0f, 7.1f); P(-1.3f, 0f, 7.8f);
            Carpentry.Crate(b, new Vector3(-1.45f, 0f, 9.3f), .9f, 10f, Carpentry.Plank); Carpentry.Crate(b, new Vector3(-2.2f, 0f, 10.3f), .95f, -8f, Carpentry.PlankDark); Carpentry.Crate(b, new Vector3(-2.15f, .95f, 10.3f), .7f, 18f, Carpentry.Plank); P(-1.45f, .92f, 9.3f); P(-2.15f, 1.67f, 10.3f); P(-2.35f, 0f, 9f);
            Lanterns(b, glow); Rocks(b, new Vector3(3.6f, -D, 17f), 1.25f); Rocks(b, new Vector3(5f, -D, 18.4f), 1.7f); Rocks(b, new Vector3(-4.9f, -D, 16.5f), 1.3f); P(3.6f, .62f, 17f); P(5f, 1.15f, 18.4f); P(-4.9f, .68f, 16.5f);
            Carpentry.Deck(b, Rect.MinMaxRect(-1.2f, 19f, 2f, 21.4f), -.35f, rnd, .5f, 1f, 4f); P(-.6f, -.35f, 20f); P(.4f, -.35f, 20.6f); P(1.4f, -.35f, 19.9f);
            if (land.Sample(1, 5f, o.z + 34f, out var g, out _, out _)) MissionView.Hut(b, glow, g - o + Vector3.up * .3f, -118f); parts.Place("Dermaga", parts.Own(b.ToMesh("Dermaga")), a.wood, default, true); parts.Place("Lentera", parts.Own(glow.ToMesh("Lentera")), a.glow); MissionView.HaloFor(parts, glow, a);

            // perahu kecil bertambat
            var h = new MeshBrush(); Carpentry.Hull(h, 5.8f, .95f, .8f, .55f, WorldLook.Hex("3F8F8C"), WorldLook.Hex("F6E6C4"), WorldLook.Hex("C99A68"), true); for (int i = -1; i <= 1; i++) h.Box(new Vector3(0f, .12f, i * 1.45f), new Vector3(i == 0 ? 1.42f : 1.08f, .09f, .5f), Carpentry.Plank, .02f); boatAt = new Vector3(o.x + 1.35f, level + .1f, o.z + 7.6f); boat = parts.Place("Perahu", parts.Own(h.ToMesh("Perahu")), a.wood, boatAt, true).transform; boat.localRotation = Quaternion.Euler(0f, 9f, 0f);
            foreach (var z in new[] { -1.45f, 0f, 1.45f }) for (int s = -1; s <= 1; s += 2) if (z != 1.45f || s < 0) points.Add(boatAt + Quaternion.Euler(0f, 9f, 0f) * new Vector3(s * (z == 0f ? .42f : .34f), .17f, z)); points.Add(o + new Vector3(2.35f, 0f, .5f));
            KittenPoints = points.ToArray(); stats = WorldStats.Create(parts.root); Debug.Log($"ACUAN DUNIA beranda: {clock.ElapsedMilliseconds} ms, {KittenPoints.Length} titik anak kucing, {plants.Total} tumbuhan");
        }

        static void Lanterns(MeshBrush b, MeshBrush glow)
        {
            // Semua tiang lebih jauh dari 6 m sehingga berada di belakang kamera lemari.
            MissionView.Lantern(b, glow, new Vector3(-2.75f, 0f, 6.9f), 2.9f, 1f); MissionView.Lantern(b, glow, new Vector3(-.9f, 0f, 11.3f), 3.1f, -1f); MissionView.Lantern(b, glow, new Vector3(6.9f, 0f, 3.2f), 2.7f, -1f); MissionView.Lantern(b, glow, new Vector3(10.6f, 0f, 1.7f), 2.7f, -1f);
            Carpentry.Bunting(b, new Vector3(-2.75f, 2.8f, 6.9f), new Vector3(-.9f, 3f, 11.3f), .4f, 11, .26f); Carpentry.Pole(b, new Vector3(4.4f, -3f, 11.8f), new Vector3(4.4f, 3f, 11.8f), .1f, Carpentry.Post); Carpentry.Bunting(b, new Vector3(-.9f, 3f, 11.3f), new Vector3(4.4f, 2.9f, 11.8f), .6f, 13, .28f); Carpentry.Bunting(b, new Vector3(4.4f, 2.9f, 11.8f), new Vector3(6.9f, 2.6f, 3.2f), .7f, 17, .28f);
        }
        static void Rocks(MeshBrush b, Vector3 p, float s)
        { float o = p.x * 3f + 20f; b.Blob(p, new Vector3(s * 1.15f, s, s), 14, 9, d => { var c = Color.Lerp(WorldLook.Hex("A09A8C"), WorldLook.Hex("9DAA62"), Mathf.SmoothStep(0f, .75f, Mathf.InverseLerp(.4f, 1f, d.y + Mathf.PerlinNoise(d.x * 4f + o, d.z * 4f) * .6f - .35f))); c.a = Mathf.Lerp(.5f, 1f, d.y * .5f + .5f); return c; }, 0f, Atlas.Solid, d => (d.y > .7f ? .93f : 1f) * (.86f + .3f * Mathf.PerlinNoise(d.x * 1.6f + o, d.z * 1.6f + d.y + o))); }

        public void SetFocus(Vector3 player, Vector3 camera)
        { look.Tick(level); backdrop.position = new Vector3(camera.x, level, camera.z); float t = Time.time; boat.localPosition = boatAt + Vector3.up * Mathf.Sin(t * .9f) * .035f; boat.localRotation = Quaternion.Euler(Mathf.Sin(t * .7f) * .7f, 9f, Mathf.Sin(t * .8f) * 1.1f); parts.Focus(camera.z); plants.Draw(camera); }
        public void Dispose() => parts.Dispose();
    }
}
