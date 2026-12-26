using System;
using UnityEngine;

namespace Example.Core
{
    /// <summary>Turns mission data into the shape of rivers, lakes, waterfalls and land. Deterministic.</summary>
    public sealed class RouteProfile : IRouteSurface
    {
        /// <summary>Length of the waterfall cliff in metres.</summary>
        public const float FallsLength = 8f;
        const float Cell = 1f;

        /// <summary>Land character of each world, used by physics and visuals.</summary>
        public readonly struct LandShape
        {
            public readonly float bankHeight, bankRun, noise;
            public LandShape(float height, float run, float noise) { bankHeight = height; bankRun = run; this.noise = noise; }
        }

        public static LandShape Land(int world) => world switch
        {
            WorldIds.CloudLake => new LandShape(62f, 46f, 16f),
            WorldIds.SunsetBay => new LandShape(16f, 80f, 7f),
            _ => new LandShape(26f, 62f, 9f)
        };

        public MissionDefinition Mission { get; }
        public float Length { get; }
        public float FinishZone => 130f;
        /// <summary>Lip position of each waterfall and its height.</summary>
        public (float z, float height)[] Falls { get; }

        readonly float[] center, half, baseHeight, swellHeight;
        readonly LandShape land;
        readonly float noiseX, noiseZ;

        public RouteProfile(MissionDefinition mission)
        {
            Mission = mission;
            land = Land(mission.world);
            var random = new System.Random(mission.seed);
            noiseX = (float)random.NextDouble() * 500f;
            noiseZ = (float)random.NextDouble() * 500f;

            float total = 0f, drop = 0f;
            foreach (var seg in mission.segments) { total += SegmentLength(seg); drop += seg.drop; }
            Length = total;

            float phase1 = (float)random.NextDouble() * 6.283f, phase2 = (float)random.NextDouble() * 6.283f;

            const float Extra = 500f; // land and water continue beyond the finish line
            int n = Mathf.CeilToInt((total + Extra) / Cell) + 2;
            center = new float[n]; half = new float[n]; baseHeight = new float[n]; swellHeight = new float[n];
            var amp = new float[n]; var wave = new float[n];
            var falls = new System.Collections.Generic.List<(float, float)>();

            float z0 = 0f, x = 0f, h = drop;
            int si = 0;
            for (int i = 0; i < n; i++)
            {
                float z = i * Cell;
                while (si < mission.segments.Length && z >= z0 + SegmentLength(mission.segments[si]))
                {
                    var done = mission.segments[si];
                    z0 += SegmentLength(done); x += done.bend; h -= done.drop; si++;
                }
                if (si >= mission.segments.Length)
                {
                    center[i] = x; baseHeight[i] = 0f; amp[i] = 0f; wave[i] = 50f;
                    half[i] = mission.segments.Length > 0 ? mission.segments[^1].halfWidth : 20f;
                    continue;
                }
                var seg = mission.segments[si];
                float u = Mathf.Clamp01((z - z0) / SegmentLength(seg));
                bool isFalls = seg.type == "falls";
                if (isFalls && (falls.Count == 0 || falls[^1].Item1 < z0 - 0.5f)) falls.Add((z0, seg.drop));
                center[i] = x + seg.bend * Smoother(u) + Meander(z, phase1, phase2);
                baseHeight[i] = h - seg.drop * (isFalls ? Smoother(u) : u);
                half[i] = seg.halfWidth;
                amp[i] = isFalls ? 0f : seg.swell;
                wave[i] = Mathf.Max(20f, seg.wavelength);
            }
            Falls = falls.ToArray();
            Smooth(half, 28); Smooth(half, 14);
            Smooth(amp, 16); Smooth(amp, 10);
            Smooth(wave, 20);

            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                phase += Mathf.PI * 2f * Cell / wave[i];
                float near = 1f;
                foreach (var f in Falls) // flat water before the lip and after the foot of a waterfall
                {
                    float d = i * Cell < f.Item1 ? f.Item1 - i * Cell : Mathf.Max(0f, i * Cell - f.Item1 - FallsLength);
                    near = Mathf.Min(near, Mathf.SmoothStep(0f, 1f, d / 34f));
                }
                float end = Mathf.SmoothStep(0f, 1f, (Length - i * Cell) / FinishZone);
                float start = Mathf.SmoothStep(0f, 1f, (i * Cell - 8f) / 40f);
                swellHeight[i] = amp[i] * near * Mathf.Clamp01(end) * start * 0.5f * (1f - Mathf.Cos(phase));
            }
        }

        /// <summary>
        /// Winding river: two waves on top of the segment bends. Straight at the start, in the end zone,
        /// and near a landmark so it stays visible from afar.
        /// </summary>
        float Meander(float z, float phase1, float phase2)
        {
            float fade = Mathf.SmoothStep(0f, 1f, (z - 90f) / 260f) * Mathf.SmoothStep(0f, 1f, (Length - FinishZone - z) / 260f);
            var mark = Mission.landmark;
            if (mark != null && mark.Exists) fade *= Mathf.SmoothStep(0f, 1f, Mathf.Max(mark.z - 380f - z, z - mark.z - 60f) / 260f);
            return fade * (22f * Mathf.Sin(z * (Mathf.PI * 2f / 280f) + phase1) + 4f * Mathf.Sin(z * (Mathf.PI * 2f / 170f) + phase2));
        }

        static float SegmentLength(SegmentDefinition s) => s.type == "falls" ? FallsLength : Mathf.Max(FallsLength, s.length);
        static float Smoother(float u) => u * u * u * (u * (u * 6f - 15f) + 10f);

        static void Smooth(float[] a, int radius)
        {
            var src = (float[])a.Clone();
            float sum = 0f; int count = 0;
            for (int i = -radius; i < a.Length; i++)
            {
                int add = i + radius, drop = i - radius - 1;
                if (add < src.Length) { sum += src[add]; count++; }
                if (drop >= 0) { sum -= src[drop]; count--; }
                if (i >= 0) a[i] = sum / Mathf.Max(1, count);
            }
        }

        // Catmull-Rom so the slope (and therefore the force) is continuous.
        static float Sample(float[] a, float z)
        {
            float f = Mathf.Clamp(z / Cell, 0f, a.Length - 1.001f);
            int i = (int)f; float u = f - i;
            float p0 = a[Mathf.Max(0, i - 1)], p1 = a[i], p2 = a[i + 1], p3 = a[Mathf.Min(a.Length - 1, i + 2)];
            return p1 + 0.5f * u * (p2 - p0 + u * (2f * p0 - 5f * p1 + 4f * p2 - p3 + u * (3f * (p1 - p2) + p3 - p0)));
        }

        public float CenterX(float z) => Sample(center, z);
        public float HalfWidth(float z) => Sample(half, z);
        public float WaterHeight(float z) => Sample(baseHeight, z) + Sample(swellHeight, z);
        /// <summary>Height of the big waves only, for foam colouring.</summary>
        public float Swell(float z) => Sample(swellHeight, z);
        public float TangentYaw(float z) => Mathf.Atan2(CenterX(z + 2f) - CenterX(z - 2f), 4f) * Mathf.Rad2Deg;

        public Vector3 SpotPosition(SpotDefinition s, float extraHeight = 0f)
        {
            float x = CenterX(s.z) + s.offset * HalfWidth(s.z);
            return new Vector3(x, WaterHeight(s.z) + extraHeight, s.z);
        }

        public float TerrainHeight(float x, float z)
        {
            float water = Sample(baseHeight, z);
            float half = HalfWidth(z);
            float beyond = Mathf.Abs(x - CenterX(z)) - half;
            float n1 = Mathf.PerlinNoise(noiseX + x * 0.021f, noiseZ + z * 0.021f);
            float n2 = Mathf.PerlinNoise(noiseX + x * 0.07f, noiseZ + z * 0.07f);
            beyond += (n2 - 0.5f) * Mathf.Min(7f, half * 0.3f);
            float height;
            if (beyond <= 0f) height = -Mathf.Min(5f, -beyond * 0.35f) - 0.02f;
            else
            {
                float rise = Mathf.SmoothStep(0f, 1f, beyond / land.bankRun);
                height = Mathf.Min(1.4f, beyond * 0.25f) + rise * land.bankHeight * (0.55f + 0.9f * n1) + (n2 - 0.35f) * land.noise * Mathf.Clamp01(beyond / 18f);
            }
            foreach (var isl in Mission.islands)
            {
                float dz = z - isl.z;
                if (Mathf.Abs(dz) > isl.radius * 1.5f) continue;
                float dx = x - (CenterX(isl.z) + isl.offset * HalfWidth(isl.z));
                float r = Mathf.Sqrt(dx * dx + dz * dz) / Mathf.Max(1f, isl.radius) + (n2 - 0.5f) * 0.35f;
                float body = 1f - Mathf.SmoothStep(0f, 1f, r);
                height = Mathf.Max(height, body * (isl.height + 2.5f) - 1.2f);
            }
            return water + height;
        }

        public float SurfaceHeight(float x, float z) => Mathf.Max(WaterHeight(z), TerrainHeight(x, z));
        public bool IsWater(float x, float z) => WaterHeight(z) >= TerrainHeight(x, z);

        public float Updraft(Vector3 p)
        {
            float lift = 0f;
            foreach (var th in Mission.thermals)
            {
                if (Mathf.Abs(p.z - th.z) > th.radius * 1.3f) continue;
                float dx = p.x - (CenterX(th.z) + th.offset * HalfWidth(th.z));
                float dz = p.z - th.z;
                float r = Mathf.Sqrt(dx * dx + dz * dz) / Mathf.Max(1f, th.radius);
                lift = Mathf.Max(lift, th.height * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.6f, 1.2f, r)));
            }
            return lift;
        }
    }
}
