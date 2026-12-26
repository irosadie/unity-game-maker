using System.Collections.Generic;
using Example.Core;
using UnityEngine;

namespace Example.World
{
    /// <summary>
    /// Rock positions at one waterfall and their effect on the water: current lines part around the rocks, foam on the side
    /// hit by the current and behind them, and a curtain that thins below rocks and whitens in the gaps.
    /// Used by both the rock builder and the water surface builder, so the two always match. Visual only.
    /// </summary>
    public sealed class FallStream
    {
        public struct Rock { public float x, z, size, tall, rise; public bool middle, pool; }
        /// <summary>The reach downstream of the lip where rocks still affect the current.</summary>
        public const float Tail = RouteProfile.FallsLength + 28f;
        /// <summary>A rock's influence stops at this multiple of its size.</summary>
        const float Far = 5f;

        public readonly List<Rock> rocks = new List<Rock>();
        public readonly float lip, top, low;

        public FallStream(RouteProfile r, float lip)
        {
            this.lip = lip;
            var rnd = new System.Random((int)lip * 31 + 7); float R(float x, float y) => x + (float)rnd.NextDouble() * (y - x);
            float foot = lip + RouteProfile.FallsLength, half = r.HalfWidth(lip + 4f), centre = r.CenterX(lip + 4f), lane = Mathf.Min(6.5f, half * .4f);
            top = r.WaterHeight(lip - 1f); low = r.WaterHeight(foot + 4f);
            // Lip: rocks lined up in tight clusters, separated by water gaps a few metres wide.
            for (float x = centre - half; x < centre + half;)
            {
                float u = Mathf.Abs(x - centre); bool middle = u < lane;
                float size = middle ? R(.7f, 1.2f) : R(1.1f, 2.5f) * Mathf.Lerp(1f, 1.35f, u / half) * (half > 30f ? 1f : .72f);
                // Rocks in the central lane only poke out a little and sit downstream, so the cat passes above them.
                rocks.Add(new Rock { x = x, z = Effects.LipAt(r, lip, x) + (middle ? R(1f, 2f) : R(-1.2f, .4f)) + size * .4f, size = size, tall = R(.75f, 1.1f), rise = middle ? R(.05f, .3f) : size * R(.3f, .75f), middle = middle });
                x += size * R(1.1f, 1.7f) + (rnd.Next(5) < 2 ? R(2.5f, 6f) * Mathf.Lerp(.5f, 1f, half / 40f) : 0f);
            }
            // Boulders in the lower pool, sparser with distance. The central landing lane is left empty.
            for (int i = Mathf.RoundToInt(half * .55f); i > 0; i--)
            {
                float u = R(Mathf.Max(lane + 4f, half * .42f), half * .97f), z = foot + 1f + 15f * Mathf.Pow(R(0f, 1f), 1.6f), size = R(1f, 3f), tall = R(.7f, 1.1f);
                rocks.Add(new Rock { x = r.CenterX(z) + (i % 2 == 0 ? -u : u), z = z, size = size, tall = tall, rise = size * (tall - R(.1f, .5f)), pool = true });
            }
        }

        /// <summary>True when a lip rock blocks the curtain at this lateral position.</summary>
        public bool Covered(float x) { foreach (var k in rocks) if (!k.pool && !k.middle && Mathf.Abs(x - k.x) < k.size * .8f) return true; return false; }

        /// <summary>
        /// side = sideways shift of the current lines (stream function around a cylinder), foam = foam 0..1,
        /// split = positive behind a rock (curtain thins), negative in a gap (curtain thickens).
        /// </summary>
        public void Sample(float x, float y, float z, out float side, out float foam, out float split)
        {
            side = foam = 0f; float thin = 0f, chute = 0f, fallen = Mathf.InverseLerp(top, low, y);
            float merge = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.3f, .85f, fallen));
            foreach (var k in rocks)
            {
                float dx = (x - k.x) / k.size, dz = (z - k.z) / k.size;
                if (dx < -Far || dx > Far) continue;
                if (!k.pool && dz > 0f && fallen > .01f)
                {
                    // Falling face: the rock's shadow widens slightly and is then closed again by water from its left and right.
                    float wide = Mathf.Lerp(1f, .55f, fallen), d = dx / wide, e = (Mathf.Abs(d) - 1.6f) / .45f, power = merge * (k.middle ? .35f : 1f);
                    thin = Mathf.Max(thin, Mathf.Exp(-d * d * 1.1f) * power); chute = Mathf.Max(chute, Mathf.Exp(-e * e) * power);
                }
                float rr = dx * dx + dz * dz; if (rr > Far * Far || k.pool && fallen < .8f || !k.pool && fallen > .5f) continue;
                float dist = Mathf.Sqrt(rr), fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Far * .5f, Far, dist));
                side -= dx * k.size / Mathf.Max(1f, rr) * fade;
                if (k.middle) continue;
                // Foam: a cushion of water in front of the rock, thinning at the sides, then two lanes merging behind it.
                float ring = (dist - 1.05f) / (dz < 0f ? .42f : .3f), front = Mathf.Exp(-ring * ring) * Mathf.Lerp(.66f, .5f, Mathf.Clamp01(dz * .5f + .5f));
                float wake = dz > 0f ? Mathf.Exp(-dx * dx * 1.4f) * Mathf.Clamp01(1f - dz / 4f) * .6f : 0f;
                foam = Mathf.Max(foam, Mathf.Max(front, wake));
            }
            split = Mathf.Max(thin, 0f) - chute * .6f * (1f - thin);
        }
    }
}
