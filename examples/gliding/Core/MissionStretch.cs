using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Example.Core
{
    /// <summary>
    /// Lengthens the route when a mission loads: rivers and lakes are stretched, points are shifted along,
    /// and very long segments are split by extra waterfalls.
    /// </summary>
    public static class MissionStretch
    {
        public const float Factor = 6.9f;
        const float BendFactor = 1.5f;
        const float Piece = 440f;

        public static MissionDefinition Apply(MissionDefinition m)
        {
            var from = new List<float> { 0f };
            var to = new List<float> { 0f };
            for (int i = 0; i < m.segments.Length; i++)
            {
                var s = m.segments[i];
                bool falls = s.type == "falls";
                float length = falls ? RouteProfile.FallsLength : Mathf.Max(20f, s.length);
                // The calm water at the start and end is not lengthened.
                float k = falls || i == 0 || i == m.segments.Length - 1 ? 1f : Factor;
                from.Add(from[^1] + length); to.Add(to[^1] + length * k);
                if (k > 1f) { s.length = length * k; s.drop *= k; s.bend *= BendFactor; }
            }

            var spots = m.islands.Concat(m.thermals).Concat(m.kittens).Append(m.secret).Append(m.landmark).Append(m.target)
                .Where(p => p != null && p.Exists).ToArray();
            foreach (var p in spots) p.z = Remap(p.z, from, to);

            // Longer route: challenges that count something get a higher count.
            var goal = m.optionalGoal;
            if (goal != null && goal.type == "air_time") goal.count = Mathf.Round(goal.count * (m.world == WorldIds.CloudLake ? 6.3f : m.world == WorldIds.SunsetBay ? 5.2f : 5.5f));
            if (goal != null && goal.type == "fish") goal.count = Mathf.Round(goal.count * 3f);
            if (goal != null && (goal.type == "smooth_landing" || goal.type == "combo")) goal.count = Mathf.Round(goal.count * 2f);
            // Higher speed needs a roomier landing target.
            if (m.target != null && m.target.Exists) m.target.radius *= 1.4f;
            // Cloud Lake is the flying world: its extra waterfalls are much higher.
            float extraDrop = m.world == WorldIds.CloudLake ? 52f : 16f;

            var result = new List<SegmentDefinition>();
            float z = 0f;
            foreach (var s in m.segments)
            {
                float length = s.type == "falls" ? RouteProfile.FallsLength : Mathf.Max(20f, s.length);
                float start = z;
                z += length;
                int pieces = s.type == "falls" ? 1 : Mathf.Max(1, Mathf.CeilToInt(length / Piece));
                if (pieces == 1) { result.Add(s); continue; }
                float each = (length - RouteProfile.FallsLength * (pieces - 1)) / pieces;
                for (int i = 0; i < pieces; i++)
                {
                    float from0 = start + i * (each + RouteProfile.FallsLength);
                    bool busy = spots.Any(p => p.z > from0 - 120f && p.z < from0 + each + 120f);
                    // Alternate bends and widths so long segments do not feel repetitive.
                    float side = i % 2 == 0 ? 1f : -1f;
                    bool odd = pieces % 2 == 1 && i == pieces - 1;
                    result.Add(new SegmentDefinition
                    {
                        type = s.type, length = each, drop = s.drop / pieces, wavelength = s.wavelength,
                        bend = s.bend / pieces + (odd ? 0f : side * 30f),
                        halfWidth = s.halfWidth * (busy ? 1f : 1f + side * 0.14f),
                        swell = s.swell * (1f + 0.03f * side) * (m.world == WorldIds.SunsetBay ? 0.93f : 1f)
                    });
                    if (i == pieces - 1) break;
                    float cut = from0 + each + RouteProfile.FallsLength * 0.5f;
                    // Near an important point the join is plain water, not a waterfall.
                    bool clear = !spots.Any(p => Mathf.Abs(p.z - cut) < 90f);
                    result.Add(new SegmentDefinition { type = clear ? "falls" : s.type, length = RouteProfile.FallsLength, drop = clear ? extraDrop : 0f, halfWidth = s.halfWidth, wavelength = s.wavelength });
                }
            }
            m.segments = result.ToArray();
            return m;
        }

        static float Remap(float z, List<float> from, List<float> to)
        {
            for (int i = 1; i < from.Count; i++)
                if (z <= from[i]) return Mathf.Lerp(to[i - 1], to[i], Mathf.InverseLerp(from[i - 1], from[i], z));
            return to[^1] + (z - from[^1]);
        }
    }
}
