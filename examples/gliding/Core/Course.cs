using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Example.Core
{
    public enum CourseKind { Rock, Log, MarkerBall, Weed, Balloon, Ring, Ramp }

    /// <summary>An obstacle or turbo ring. Size is half the span.</summary>
    public struct CourseItem
    {
        public CourseKind kind;
        public Vector3 position;
        public float halfWidth, halfHeight, halfDepth;
        /// <summary>Facing direction, follows the current at its position.</summary>
        public float yaw;
        /// <summary>Hard obstacles cost a life; the others only slow you down.</summary>
        public readonly bool Solid => kind == CourseKind.Rock || kind == CourseKind.Log || kind == CourseKind.MarkerBall;

        /// <summary>Whether the movement a to b touches this object. The player's body point is one metre above its position.</summary>
        public readonly bool Touches(Vector3 a, Vector3 b)
        {
            var turn = Quaternion.Euler(0f, -yaw, 0f);
            Vector3 from = turn * (a - position), to = turn * (b - position);
            float span = to.z - from.z;
            float t = span > 1e-5f ? Mathf.Clamp01(-from.z / span) : 1f;
            Vector3 d = Vector3.Lerp(from, to, t) + Vector3.up;
            return Mathf.Abs(d.x) < halfWidth + 0.5f && Mathf.Abs(d.y) < halfHeight + 0.7f && Mathf.Abs(d.z) < halfDepth + 0.5f;
        }

        /// <summary>Whether the player's body is hit at this point.</summary>
        public readonly bool Reaches(Vector3 feet) => Touches(feet, feet);
    }

    /// <summary>All objects on the route, sorted by z. Does not change during play.</summary>
    public sealed class CourseField
    {
        public readonly List<CourseItem> Items;
        public CourseField(IEnumerable<CourseItem> items) => Items = items.OrderBy(i => i.position.z).ToList();

        public int FirstAt(float z)
        {
            int lo = 0, hi = Items.Count;
            while (lo < hi) { int mid = (lo + hi) / 2; if (Items[mid].position.z < z) lo = mid + 1; else hi = mid; }
            return lo;
        }
    }

    public static class CoursePlanner
    {
        const float Start = 110f, BallGap = 700f;

        public static CourseField Plan(RouteProfile route, GlideTuning tuning, List<Vector3> fish)
        {
            var m = route.Mission;
            var rng = new System.Random(m.seed + 91);
            float Next(float min, float max) => min + (max - min) * (float)rng.NextDouble();
            var items = new List<CourseItem>();
            // Lateral position relative to the centre line, so bends do not upset the distances.
            float Lateral(Vector3 p) => p.x - route.CenterX(p.z);
            float end = route.Length - route.FinishZone - 30f;
            var keep = m.kittens.Append(m.secret).Append(m.target).Where(p => p != null && p.Exists).ToArray();
            bool Reserved(float z) => keep.Any(p => Mathf.Abs(p.z - z) < 45f);

            var path = RoutePilot.Simulate(route, tuning, new RoutePilot(route) { Lane = z => 0.42f * Mathf.Sin(z * 0.012f) }, 0.05f);

            // Turbo rings on the pilot's path so they are easy to chase.
            float nextRing = 170f;
            foreach (var sample in path)
            {
                var p = sample.state.position;
                if (p.z < nextRing || p.z > end) continue;
                items.Add(new CourseItem { kind = CourseKind.Ring, yaw = route.TangentYaw(p.z), position = p + Vector3.up * 1.2f, halfWidth = 3.2f, halfHeight = 3.2f, halfDepth = 1f });
                nextRing = p.z + Next(230f, 340f);
            }

            // Jump ramps on the water, in the pilot's lane. It does not matter whether the pilot is flying or not,
            // so players who stay on the water find them often.
            for (float z = 250f; z < end - 120f; z += Next(220f, 320f))
            {
                float at = z;
                for (int attempt = 0; attempt < 8; attempt++, at += 30f)
                {
                    float x = route.CenterX(at) + 0.3f * Mathf.Sin(at * 0.012f) * route.HalfWidth(at);
                    if (at > end - 120f || Reserved(at) || !route.IsWater(x, at) || route.Falls.Any(f => at > f.z - 70f && at < f.z + 45f)) continue;
                    if (m.islands.Any(i => Mathf.Abs(i.z - at) < i.radius + 20f) || items.Any(o => Mathf.Abs(o.position.z - at) < 30f)) continue;
                    items.Add(new CourseItem { kind = CourseKind.Ramp, yaw = route.TangentYaw(at), position = new Vector3(x, route.WaterHeight(at), at), halfWidth = 3.4f, halfHeight = 4.2f, halfDepth = 2.5f });
                    break;
                }
            }
            int guides = items.Count;
            bool NearGuide(float z)
            {
                for (int i = 0; i < guides; i++)
                {
                    var g = items[i];
                    float d = z - g.position.z;
                    if (d > -25f && d < (g.kind == CourseKind.Ramp ? 45f : 25f)) return true;
                }
                return false;
            }

            // Water obstacles, they never block the fish trail.
            for (float z = Start; z < end; z += Next(30f, 52f))
            {
                if (Reserved(z) || NearGuide(z) || route.Falls.Any(f => z > f.z - 40f && z < f.z + 55f)) continue;
                if (m.islands.Any(i => Mathf.Abs(i.z - z) < i.radius + 12f)) continue;
                float half = route.HalfWidth(z);
                int count = half > 26f ? 2 : 1;
                for (int n = 0, placed = 0; n < 8 && placed < count; n++)
                {
                    int pick = rng.Next(6); // one third hard (rock, wood), the rest soft seaweed
                    var kind = pick == 0 ? CourseKind.Rock : pick == 1 ? CourseKind.Log : CourseKind.Weed;
                    float x = route.CenterX(z) + Next(-0.65f, 0.65f) * half;
                    float wide = kind == CourseKind.Log ? 3.4f : kind == CourseKind.Weed ? 2.4f : Next(1.2f, 2f);
                    if (!route.IsWater(x, z)) continue;
                    float lateral = x - route.CenterX(z);
                    if (fish.Any(f => Mathf.Abs(f.z - z) < 5f && Mathf.Abs(Lateral(f) - lateral) < wide + 1.6f)) continue;
                    if (items.Any(o => Mathf.Abs(o.position.z - z) < 4f && Mathf.Abs(Lateral(o.position) - lateral) < o.halfWidth + wide + 6f)) continue;
                    float tall = kind == CourseKind.Rock ? wide * 0.9f : 0.6f;
                    items.Add(new CourseItem
                    {
                        kind = kind, yaw = route.TangentYaw(z),
                        position = new Vector3(x, route.WaterHeight(z) + (kind == CourseKind.Weed ? 0.15f : tall * 0.6f), z),
                        halfWidth = wide, halfHeight = tall, halfDepth = kind == CourseKind.Log ? 0.6f : wide * 0.8f
                    });
                    placed++;
                }
            }

            // Balloons (soft) and marker balls on power lines (hard) around the flight path.
            float nextAir = Start, nextBall = Start;
            foreach (var sample in path)
            {
                var s = sample.state;
                if (!s.Airborne || s.altitude < 5f || s.position.z < nextAir || s.position.z > end) continue;
                if (Reserved(s.position.z) || NearGuide(s.position.z)) continue;
                float side = rng.Next(3) - 1;
                // Balls are rare: never two within BallGap metres.
                bool ball = rng.Next(4) == 0 && s.position.z >= nextBall;
                if (ball) nextBall = s.position.z + BallGap;
                items.Add(new CourseItem
                {
                    kind = ball ? CourseKind.MarkerBall : CourseKind.Balloon, yaw = route.TangentYaw(s.position.z),
                    // Balls sit slightly below the path: whoever dodges sideways passes just above the cable.
                    position = s.position + Quaternion.Euler(0f, route.TangentYaw(s.position.z), 0f) * new Vector3(side * (ball ? 3f : 4f), ball ? -0.5f : 1.2f, 0f),
                    halfWidth = 1.4f, halfHeight = ball ? 1.3f : 1.8f, halfDepth = 1.4f
                });
                nextAir = s.position.z + Next(50f, 90f);
            }
            return new CourseField(items);
        }
    }
}
