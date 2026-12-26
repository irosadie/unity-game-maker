using System.Threading.Tasks;
using Example.Core;
using UnityEngine;

namespace Example.World
{
    /// <summary>
    /// The shared land grid: rows along z, columns moving away from the water's edge on the left and right.
    /// Up to Near metres from the edge, the height is exactly the same as RouteProfile (physics). Beyond that, where the player
    /// cannot reach, the shape is painted freely per world: forest hills, gaps to the sea of clouds, or open beaches.
    /// </summary>
    public sealed class LandForm
    {
        public const float Near = 20f;
        public static readonly float[] Off = { -11f, -7f, -4f, -2f, -.5f, 1f, 2.5f, 4.2f, 6.4f, 9f, 12.5f, 17f, 22f, 28f, 36f, 46f, 58f, 73f, 92f, 116f, 146f, 184f, 232f, 300f };
        public static int Cols => Off.Length;

        public readonly RouteProfile route;
        public readonly int world, rows;
        public readonly bool home;
        public readonly float[] z, center, half, level;   // level = water height without waves
        readonly Vector3[] point; // [side, row, column]
        readonly float seed;
        readonly float openFrom;

        public LandForm(RouteProfile r, int world, bool home = false)
        {
            route = r; this.world = world; this.home = home; seed = r.Mission.seed * 0.731f % 300f; openFrom = r.Length + 70f;
            var list = new System.Collections.Generic.List<float>(); float at = -45f, end = r.Length + (home ? 260f : 420f);
            while (at < end)
            {
                list.Add(at); float step = at > r.Length + 60f ? 6f : 2.6f;
                foreach (var f in r.Falls)
                {
                    // On wide rivers the lip curves far upstream, so dense rows start earlier.
                    float from = f.z - (r.HalfWidth(f.z) > Effects.WideFrom ? Effects.LipReach : 7f);
                    if (at >= f.z - 2f && at < f.z + RouteProfile.FallsLength + 2f) step = 0.42f;
                    else if (at >= from && at < f.z - 2f) step = Mathf.Min(0.6f, f.z - 2f - at + 0.001f);
                    else if (at >= f.z + RouteProfile.FallsLength + 2f && at < f.z + FallStream.Tail - 8f) step = Mathf.Min(step, 0.9f);
                    else if (at < from && at + step > from) step = from - at + 0.001f;
                }
                at += step;
            }
            z = list.ToArray(); rows = z.Length; center = new float[rows]; half = new float[rows]; level = new float[rows];
            for (int i = 0; i < rows; i++) { center[i] = r.CenterX(z[i]); half[i] = r.HalfWidth(z[i]); level[i] = r.WaterHeight(z[i]) - r.Swell(z[i]); }
            point = new Vector3[2 * rows * Cols];
            Parallel.For(0, rows, i => { for (int s = 0; s < 2; s++) for (int k = 0; k < Cols; k++) point[(s * rows + i) * Cols + k] = Make(s, i, k); });
        }

        static float Noise(float a, float b) => Mathf.PerlinNoise(a + 100f, b + 100f);
        static float Step(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// <summary>Waterfall cliffs are shifted back and forth far from the river so they do not look like a straight line.</summary>
        float Shear(int side, float off, float zz)
        {
            float w = 0f;
            foreach (var f in route.Falls) { float d = Mathf.Abs(zz - f.z - 4f); if (d < 90f) w = Mathf.Max(w, 1f - Mathf.SmoothStep(0f, 1f, d / 90f)); }
            return w <= 0f ? 0f : (Noise(off * 0.021f + side * 40f + seed, 3.7f) - 0.35f) * 62f * w * Step(12f, 90f, off);
        }

        Vector3 Make(int side, int i, int k)
        {
            float off = Off[k], sg = side == 0 ? -1f : 1f, zz = z[i], x = center[i] + sg * (half[i] + off);
            return new Vector3(x, Height(x, zz, off, side, level[i]), zz - Shear(side, off, zz));
        }

        /// <summary>0 = open gap, 1 = full ridge; worlds 2 and 3 use these gaps to open up the view.</summary>
        public float Ridge(int side, float zz) => Step(0.36f, 0.62f, Noise(zz * 0.0085f + seed, side * 37f + 5f));

        public float Height(float x, float zz, float off, int side, float water)
        {
            float h = route.TerrainHeight(x, zz);
            if (zz > openFrom && world == WorldIds.SunsetBay) h = Mathf.Lerp(h, water - 5f, Step(openFrom, openFrom + 90f, zz));
            if (off <= Near) return h;
            float n = Noise(x * 0.013f + seed, zz * 0.013f), blend = Step(Near, Near + 40f, off);
            if (home) return h + Step(40f, 200f, off) * (18f + 46f * n);
            switch (world)
            {
                case WorldIds.CloudLake:
                {
                    float ridge = Ridge(side, zz), crest = 1f - Step(50f + 34f * n, 104f + 40f * n, off);
                    float shape = water + (h - water) * Mathf.Lerp(0.62f, 1.25f, n) * crest - 46f * (1f - crest);
                    return Mathf.Lerp(Mathf.Lerp(h, water - 34f, Step(Near, 56f, off)), Mathf.Lerp(h, shape, blend), ridge);
                }
                case WorldIds.SunsetBay:
                {
                    float ridge = Ridge(side, zz), sea = Step(60f + 50f * ridge + 40f * n, 120f + 110f * ridge + 60f * n, off);
                    float hill = h + ridge * Step(40f, 110f, off) * (10f + 34f * n);
                    return Mathf.Lerp(h, Mathf.Lerp(hill, -7f, sea), blend);
                }
                default: return h + Step(34f, 210f, off) * (16f + 88f * n);
            }
        }

        public Vector3 Point(int side, int row, int col) => point[(side * rows + row) * Cols + col];
        public Vector3 Normal(int side, int row, int col)
        {
            Vector3 a = Point(side, row, Mathf.Min(Cols - 1, col + 1)) - Point(side, row, Mathf.Max(0, col - 1)), b = Point(side, Mathf.Min(rows - 1, row + 1), col) - Point(side, Mathf.Max(0, row - 1), col);
            Vector3 n = Vector3.Cross(b, a).normalized; return n.y < 0f ? -n : n;
        }
        public int RowAt(float zz) { int a = 0, b = rows - 1; while (b - a > 1) { int m = (a + b) >> 1; if (z[m] <= zz) a = m; else b = m; } return a; }

        /// <summary>A point exactly on the mesh (grid interpolation), so plants do not float.</summary>
        public bool Sample(int side, float off, float zz, out Vector3 p, out Vector3 n, out float above)
        {
            p = n = default; above = 0f; int k = 0; while (k < Cols - 1 && Off[k + 1] < off) k++; if (k >= Cols - 1) return false;
            int i = RowAt(zz); if (i >= rows - 1) return false; float u = Mathf.InverseLerp(Off[k], Off[k + 1], off), v = Mathf.InverseLerp(z[i], z[i + 1], zz);
            Vector3 a = Point(side, i, k), b = Point(side, i, k + 1), c = Point(side, i + 1, k), d = Point(side, i + 1, k + 1);
            p = Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(c, d, u), v); n = Vector3.Cross(c - a, b - a).normalized; if (n.y < 0f) n = -n; above = p.y - Mathf.Lerp(level[i], level[i + 1], v); return true;
        }
    }
}
