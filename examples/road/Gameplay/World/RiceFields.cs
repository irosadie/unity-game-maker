using System.Collections.Generic;
using Example.Gameplay.Road;
using UnityEngine;

namespace Example.Gameplay.World
{
    /// <summary>
    /// Rice plots with dikes, water and rows of plants in different stages of growth. Plots next to
    /// the road follow its curves; further away they lie on a straight grid.
    /// </summary>
    internal sealed class RiceFields
    {
        private const float DikeHalfWidth = 0.55f;
        private const float DikeHeight = 0.34f;
        private const float DetailMeters = 40f;
        private const float GridX = 18f;
        private const float GridZ = 13f;
        private const float GridYaw = 24f;
        private const float ChunkMeters = 45f;

        // Edges of the strips beside the road, in meters from its center.
        private static readonly float[] Strips = { 10.6f, 22f, 35f, 49f, 64f };

        private readonly RoadTrack _track;
        private readonly RoadField _field;
        private readonly LandUse _use;
        private readonly Material _ground;
        private readonly Material _green;
        private readonly Material _ripe;
        private readonly Dictionary<(int, int, Material), MeshBuffer> _chunks = new();

        /// <summary>A field with four corners, in clockwise order from above.</summary>
        private readonly struct Plot
        {
            private readonly Vector3 _a;
            private readonly Vector3 _b;
            private readonly Vector3 _c;
            private readonly Vector3 _d;

            public Plot(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                _a = a;
                _b = b;
                _c = c;
                _d = d;
            }

            public float Width => ((_d - _a).magnitude + (_c - _b).magnitude) / 2f;
            public float Depth => ((_b - _a).magnitude + (_c - _d).magnitude) / 2f;

            /// <summary>u runs from a to d, v from a to b. Both 0 to 1.</summary>
            public Vector3 Point(float u, float v, float height)
            {
                var p = Vector3.Lerp(Vector3.Lerp(_a, _d, u), Vector3.Lerp(_b, _c, u), v);
                p.y = Terrain.FieldLevel + height;
                return p;
            }
        }

        public RiceFields(RoadTrack track, RoadField field, LandUse use, Material ground, Material green, Material ripe)
        {
            _track = track;
            _field = field;
            _use = use;
            _ground = ground;
            _green = green;
            _ripe = ripe;
        }

        public void Build(Transform parent, System.Random random)
        {
            foreach (var side in new[] { -1f, 1f })
                for (var s = 0; s < Strips.Length - 1; s++)
                {
                    float length;
                    for (var start = 0f; start < _track.Length - 20f; start += length)
                    {
                        length = 13f + 7f * (float)random.NextDouble();
                        Vector3 At(float along, float offset) => _track.FlatPoseAt(along, side * offset).position;
                        Vector3 near = At(start, Strips[s]), far = At(start, Strips[s + 1]), farEnd = At(start + length, Strips[s + 1]), nearEnd = At(start + length, Strips[s]);
                        var plot = side > 0f ? new Plot(near, nearEnd, farEnd, far) : new Plot(near, far, farEnd, nearEnd);
                        if (Fits(plot, Strips[s] - 0.9f, Strips[s + 1] + 0.9f)) AddPlot(plot, Strips[s] < DetailMeters, random);
                    }
                }

            var rotation = Quaternion.Euler(0f, GridYaw, 0f);
            var center = new Vector3(_field.Area.center.x, 0f, _field.Area.center.y);
            Vector3 right = rotation * Vector3.right * GridX, forward = rotation * Vector3.forward * GridZ;
            var reach = Mathf.Max(_field.Area.width, _field.Area.height) * 0.72f;
            int nx = Mathf.CeilToInt(reach / GridX), nz = Mathf.CeilToInt(reach / GridZ);
            for (var j = -nz; j < nz; j++)
            for (var i = -nx; i < nx; i++)
            {
                var o = center + right * i + forward * j;
                var plot = new Plot(o, o + forward, o + forward + right, o + right);
                if (Fits(plot, Strips[^1] + 0.5f, RoadField.Far - 1f)) AddPlot(plot, false, random);
            }

            // Plots that lie together share one mesh per material, which saves draw calls.
            foreach (var ((_, _, material), buffer) in _chunks)
            {
                var ground = material == _ground;
                var chunk = buffer.Create(ground ? "Plots" : "Rice", parent, material, shadows: false, recalculateNormals: ground, lift: _track.Lift);
                MeshBuffer.CullBeyond(chunk, ground ? 330f : 210f);
            }
        }

        // Also rejects strips that would run into another part of the road.
        private bool Fits(Plot plot, float nearest, float furthest)
        {
            for (var v = 0; v <= 2; v++)
            for (var u = 0; u <= 2; u++)
            {
                var p = plot.Point(u / 2f, v / 2f, 0f);
                var distance = _field.Distance(p.x, p.z);
                if (distance < nearest || distance > furthest || _use.Paddy(p.x, p.z) < 0.93f) return false;
            }
            return true;
        }

        private void AddPlot(Plot plot, bool detailed, System.Random random)
        {
            var origin = plot.Point(0f, 0f, 0f);
            var ripeness = Mathf.PerlinNoise(origin.x * 0.012f + 200f, origin.z * 0.012f) + (float)random.NextDouble() * 0.30f - 0.15f;
            var ground = Chunk(origin, _ground);
            AddWater(ground, plot, ripeness > 0.60f ? 0.15f : 1f);
            AddDikes(ground, plot);
            if (random.NextDouble() < 0.07) return; // Freshly harvested or flooded.

            AddRows(Chunk(origin, ripeness > 0.60f ? _ripe : _green), plot, ripeness < 0.34f ? 0.42f : ripeness > 0.60f ? 0.86f : 0.72f, detailed, ripeness, random);
        }

        private MeshBuffer Chunk(Vector3 position, Material material)
        {
            var key = (Mathf.FloorToInt(position.x / ChunkMeters), Mathf.FloorToInt(position.z / ChunkMeters), material);
            if (!_chunks.TryGetValue(key, out var buffer)) _chunks.Add(key, buffer = new MeshBuffer());
            return buffer;
        }

        private static void AddWater(MeshBuffer buffer, Plot plot, float water)
        {
            var color = new Color(0f, 1f, 0f, water);
            int At(float u, float v) => buffer.Vertex(plot.Point(u, v, 0.10f), Vector3.up, color);
            buffer.Quad(At(0f, 0f), At(0f, 1f), At(1f, 1f), At(1f, 0f));
        }

        private static void AddDikes(MeshBuffer buffer, Plot plot)
        {
            Vector3 a = plot.Point(0f, 0f, 0f), b = plot.Point(0f, 1f, 0f), c = plot.Point(1f, 1f, 0f), d = plot.Point(1f, 0f, 0f);
            AddDike(buffer, a, b);
            AddDike(buffer, b, c);
            AddDike(buffer, c, d);
            AddDike(buffer, d, a);
        }

        private static void AddDike(MeshBuffer buffer, Vector3 from, Vector3 to)
        {
            const int pieces = 5;
            var grass = new Color(0.35f, 0f, 0.8f, 0f);
            var mud = new Color(0.5f, 0.9f, 0.3f, 0f);
            var across = Vector3.Cross(Vector3.up, (to - from).normalized);
            var previous = -1;
            for (var k = 0; k <= pieces; k++)
            {
                var p = Vector3.Lerp(from, to, k / (float)pieces);
                var top = DikeHeight + Mathf.PerlinNoise(p.x * 0.7f, p.z * 0.7f) * 0.10f;
                var first = buffer.Vertex(p - across * DikeHalfWidth, Vector3.up, mud);
                buffer.Vertex(p - across * (DikeHalfWidth * 0.5f) + Vector3.up * top, Vector3.up, grass);
                buffer.Vertex(p + across * (DikeHalfWidth * 0.5f) + Vector3.up * top, Vector3.up, grass);
                buffer.Vertex(p + across * DikeHalfWidth, Vector3.up, mud);
                if (previous >= 0)
                    for (var s = 0; s < 3; s++) buffer.Quad(previous + s, first + s, first + s + 1, previous + s + 1);
                previous = first;
            }
        }

        private static void AddRows(MeshBuffer buffer, Plot plot, float height, bool detailed, float ripeness, System.Random random)
        {
            const float margin = 0.75f;
            var spacing = detailed ? 0.55f : 1.3f;
            // Crossing rows keep the field dense from every direction.
            Rows(plot.Width, plot.Depth, spacing, (u, v) => plot.Point(u, v, 0.06f));
            Rows(plot.Depth, plot.Width, spacing * 1.9f, (u, v) => plot.Point(v, u, 0.06f));

            void Rows(float length, float depth, float gap, System.Func<float, float, Vector3> point)
            {
                for (var d = margin; d < depth - margin; d += gap)
                {
                    var tone = 0.86f + 0.22f * (float)random.NextDouble();
                    var top = new Color(tone, tone, tone * Mathf.Lerp(0.85f, 1f, ripeness));
                    var shift = (float)random.NextDouble();
                    var usable = length - margin * 2f;
                    var pieces = Mathf.CeilToInt(usable / (detailed ? 3.2f : 6.5f));
                    var size = usable / pieces;
                    for (var k = 0; k < pieces; k++)
                    {
                        var v = (d + ((float)random.NextDouble() - 0.5f) * 0.12f) / depth;
                        Vector3 from = point((margin + k * size) / length, v), to = point((margin + (k + 1) * size) / length, v);
                        var uv = new Rect((k * size + shift) / 2f, 0f, size / 2f, 1f);
                        buffer.Card((from + to) / 2f, (to - from) / 2f, height * (0.94f + 0.12f * (float)random.NextDouble()), uv, top * 0.5f, top, 0.35f);
                    }
                }
            }
        }
    }
}
