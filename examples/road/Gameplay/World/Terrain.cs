using Example.Gameplay.Road;
using UnityEngine;

namespace Example.Gameplay.World
{
    /// <summary>Shape and ground cover of the land around the road, and the meshes that show it.</summary>
    internal sealed class Terrain
    {
        public const float FieldLevel = -0.55f;
        private const float DryLevel = -0.09f;
        private const float ChunkMeters = 39f;
        private const float NearMeters = 13f;
        private const float DriveableMeters = 45f;

        private readonly RoadField _field;
        private readonly LandUse _use;

        public Terrain(RoadField field, LandUse use)
        {
            _field = field;
            _use = use;
        }

        public float Height(float x, float z) => Height(x, z, _field.Distance(x, z), _use.Paddy(x, z));

        private static float Height(float x, float z, float distance, float paddy)
        {
            // Under the road, so potholes do not show grass.
            if (distance < 4.9f) return Mathf.Lerp(-0.5f, -0.11f, Mathf.InverseLerp(3.7f, 4.9f, distance));
            var bumps = Mathf.PerlinNoise(x * 0.33f + 500f, z * 0.33f + 500f) - 0.5f;
            var land = Mathf.Lerp(DryLevel + bumps * 0.10f, FieldLevel, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8.4f, 10.4f, distance)) * paddy);
            var ditch = Mathf.Clamp01(1f - Mathf.Abs(distance - 9.2f) / 0.9f) * paddy;
            return Mathf.Lerp(-0.11f, land, Mathf.InverseLerp(4.9f, 6f, distance)) - ditch * 0.45f;
        }

        public void Build(Transform parent, Material material, RoadSurface surface, System.Func<Vector3, Vector3> lift)
        {
            var area = _field.Area;
            for (var z = area.yMin; z < area.yMax; z += ChunkMeters)
            for (var x = area.xMin; x < area.xMax; x += ChunkMeters)
            {
                var distance = _field.Distance(x + ChunkMeters / 2f, z + ChunkMeters / 2f) - ChunkMeters * 0.71f;
                var cells = distance < NearMeters ? 39 : distance < 40f ? 13 : 4;
                var chunk = BuildChunk(x, z, cells).Create("Ground", parent, material, shadows: false, recalculateNormals: true, lift: lift);
                if (distance > DriveableMeters) continue;
                chunk.AddComponent<MeshCollider>();
                chunk.AddComponent<RoadSurfaceArea>().Surface = surface;
            }

            var far = new MeshBuffer();
            var color = new Color(0f, 0f, 0.9f, 0f);
            var center = area.center;
            const float size = 1600f;
            far.Quad(Corner(-size, -size), Corner(-size, size), Corner(size, size), Corner(size, -size));
            far.Create("Horizon", parent, material, shadows: false);

            int Corner(float dx, float dz) => far.Vertex(new Vector3(center.x + dx, FieldLevel - 0.25f, center.y + dz), Vector3.up, color);
        }

        private MeshBuffer BuildChunk(float x0, float z0, int cells)
        {
            var buffer = new MeshBuffer();
            var step = ChunkMeters / cells;
            for (var j = 0; j <= cells; j++)
            for (var i = 0; i <= cells; i++)
            {
                float x = x0 + i * step, z = z0 + j * step;
                var distance = _field.Distance(x, z);
                var paddy = _use.Paddy(x, z);
                buffer.Vertex(new Vector3(x, Height(x, z, distance, paddy), z), Vector3.up, Cover(x, z, distance, paddy));
            }
            for (var j = 0; j < cells; j++)
            for (var i = 0; i < cells; i++)
            {
                var a = j * (cells + 1) + i;
                buffer.Quad(a, a + cells + 1, a + cells + 2, a + 1);
            }
            return buffer;
        }

        // Red: bare soil, green: field mud, blue: lush grass, alpha: standing water.
        private Color Cover(float x, float z, float distance, float paddy)
        {
            var noise = Mathf.PerlinNoise(x * 0.12f + 90f, z * 0.12f + 40f);
            var village = _use.Village(x, z);
            var roadside = 1f - Mathf.InverseLerp(4.9f, 6.2f + noise * 1.6f, distance);
            var yard = village * Mathf.Clamp01(noise * 1.7f - 0.25f) * Mathf.InverseLerp(45f, 25f, distance);
            var ditch = Mathf.Clamp01(1f - Mathf.Abs(distance - 9.2f) / 1.1f) * paddy;
            return new Color(Mathf.Max(roadside, yard * 0.85f),
                Mathf.Max(ditch, paddy * Mathf.InverseLerp(10f, 11.5f, distance) * 0.35f),
                Mathf.Lerp(0.85f, 0.45f, village), ditch);
        }
    }
}
