using System.Collections.Generic;
using NUnit.Framework;
using __NS__.Core;
using UnityEngine;

namespace __NS__.Tests
{
    /// <summary>Random networks compared with a slow method that is certainly right: checking every point and every road.</summary>
    public class RoadGraphTests
    {
        static RoadGraph City(int seed, int size = 4)
        {
            var random = new System.Random(seed); float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var g = new RoadGraph();
            for (int z = 0; z < size; z++) for (int x = 0; x < size; x++) g.AddNode(new Vector3(x * 120f + R(-25f, 25f), R(0f, 12f), z * 120f + R(-25f, 25f)));
            void Link(int a, int b) { var middle = (g.nodes[a] + g.nodes[b]) / 2f; g.AddRoad(a, b, new[] { middle + new Vector3(R(-18f, 18f), 0f, R(-18f, 18f)) }, 3.5f, R(5f, 12f)); }
            for (int z = 0; z < size; z++) for (int x = 0; x < size; x++) { int n = z * size + x; if (x + 1 < size) Link(n, n + 1); if (z + 1 < size) Link(n, n + size); }
            return g;
        }

        [Test]
        public void NearestAgreesWithCheckingEveryPoint([Values(1, 2, 3)] int seed)
        {
            var g = City(seed); var random = new System.Random(seed + 50);
            for (int n = 0; n < 60; n++)
            {
                var p = new Vector3((float)random.NextDouble() * 360f, 40f, (float)random.NextDouble() * 360f); float best = 48f;
                for (int r = 0; r < g.roads.Count; r++) for (float s = 0f; s <= g.roads[r].length; s += 0.1f) { var q = g.At(r, s); best = Mathf.Min(best, new Vector2(q.x - p.x, q.z - p.z).magnitude); }
                var spot = g.Nearest(p); Assert.That(spot.distance, Is.EqualTo(best).Within(0.05f));
                if (spot.Found && spot.along > 3f && spot.along < g.roads[spot.road].length - 3f)
                {
                    var back = g.Lane(spot.road, spot.along, 1, spot.side); Assert.That(new Vector2(back.x - p.x, back.z - p.z).magnitude, Is.LessThan(1.5f), "The right side is positive.");
                }
            }
        }

        static float Slowest(RoadGraph g, int at, int goal, HashSet<int> seen)
        {
            if (at == goal) return 0f; float best = float.PositiveInfinity; seen.Add(at);
            foreach (int id in g.links[at])
            {
                int next = g.roads[id].from == at ? g.roads[id].to : g.roads[id].from; if (seen.Contains(next) || g.closed.Contains(id)) continue;
                best = Mathf.Min(best, g.roads[id].length / g.roads[id].speed + 1.5f + Slowest(g, next, goal, seen));
            }
            seen.Remove(at); return best;
        }

        [Test]
        public void PlanIsTheFastestOfAllRoutes([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            var g = City(seed); var line = new List<Vector3>(); if (seed % 2 == 0) { g.closed.Add(7); g.closed.Add(11); }
            RoadSpot a = new RoadSpot { road = 0, along = g.roads[0].length * 0.4f }, b = new RoadSpot { road = g.roads.Count - 1, along = g.roads[g.roads.Count - 1].length * 0.7f };
            Road ra = g.roads[a.road], rb = g.roads[b.road]; float want = float.PositiveInfinity;
            foreach (var (from, startCost) in new[] { (ra.from, a.along / ra.speed), (ra.to, (ra.length - a.along) / ra.speed) })
                foreach (var (to, endCost) in new[] { (rb.from, b.along / rb.speed), (rb.to, (rb.length - b.along) / rb.speed) })
                    want = Mathf.Min(want, startCost + Slowest(g, from, to, new HashSet<int>()) + endCost);
            Assert.That(g.Plan(a, b, line), Is.EqualTo(want).Within(0.01f));
            Assert.That(Vector3.Distance(line[0], g.At(a.road, a.along)), Is.LessThan(0.1f)); Assert.That(Vector3.Distance(line[line.Count - 1], g.At(b.road, b.along)), Is.LessThan(0.3f));
            for (int i = 1; i < line.Count; i++) Assert.That(Vector3.Distance(line[i], line[i - 1]), Is.LessThan(3.3f), "The GPS line is broken.");
            foreach (var p in line) { var spot = g.Nearest(p); if (spot.distance < 0.01f && spot.along > 6f && spot.along < g.roads[spot.road].length - 6f) Assert.That(g.closed.Contains(spot.road), Is.False, "The route uses a closed road."); }
        }

        [Test]
        public void SameRoadGoesStraightAndCutOffGoalIsReported()
        {
            var g = City(9); var line = new List<Vector3>(); var a = new RoadSpot { road = 3, along = 80f }; var b = new RoadSpot { road = 3, along = 20f };
            Assert.That(g.Plan(a, b, line), Is.EqualTo(60f / g.roads[3].speed).Within(0.01f)); Assert.That(line.Count, Is.GreaterThan(15));
            for (int i = 0; i < g.roads.Count; i++) g.closed.Add(i);
            Assert.That(float.IsPositiveInfinity(g.Plan(a, new RoadSpot { road = 20, along = 5f }, line)));
        }
    }
}
