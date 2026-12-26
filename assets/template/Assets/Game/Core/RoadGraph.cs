using System.Collections.Generic;
using UnityEngine;

namespace __NS__.Core
{
    /// <summary>Satu ruas jalan dari simpul from ke simpul to. Titiknya berjarak sama, jadi posisi mana pun cukup satu pembagian.</summary>
    public sealed class Road
    {
        public readonly int from, to; public readonly float halfWidth, speed, length, step; public readonly Vector3[] points;
        public Road(int from, int to, IReadOnlyList<Vector3> line, float halfWidth, float speed, float spacing)
        {
            this.from = from; this.to = to; this.halfWidth = halfWidth; this.speed = speed;
            float total = 0f; for (int i = 1; i < line.Count; i++) total += Vector3.Distance(line[i - 1], line[i]);
            points = new Vector3[Mathf.Max(1, Mathf.RoundToInt(total / spacing)) + 1];
            float every = total / (points.Length - 1), done = 0f; int next = 1;
            points[0] = line[0]; points[points.Length - 1] = line[line.Count - 1];
            for (int i = 1; i < line.Count; i++)
            {
                float part = Vector3.Distance(line[i - 1], line[i]);
                for (; next < points.Length - 1 && every * next <= done + part; next++) points[next] = Vector3.Lerp(line[i - 1], line[i], (every * next - done) / part);
                done += part;
            }
            step = every; length = total;
        }
    }

    /// <summary>Posisi di jaringan jalan: meter dari awal ruas, dan meter ke kanan garis tengah menurut arah from ke to.</summary>
    public struct RoadSpot { public int road; public float along, side, distance; public bool Found => road >= 0; }

    /// <summary>
    /// Jaringan jalan bercabang untuk peta bebas. Satu-satunya sumber data jalan: mesh, lalu lintas, GPS, peta mini, dan
    /// letak bangunan semua membaca dari sini, jadi tidak mungkin berselisih.
    /// </summary>
    public sealed class RoadGraph
    {
        const float Cell = 24f, TurnSeconds = 1.5f;
        public readonly List<Vector3> nodes = new List<Vector3>(); public readonly List<Road> roads = new List<Road>(); public readonly List<List<int>> links = new List<List<int>>();
        /// <summary>Ruas yang sedang ditutup (longsor, pohon tumbang). Rute memutar, kecuali berangkat atau berakhir di ruas itu.</summary>
        public readonly HashSet<int> closed = new HashSet<int>();
        readonly Dictionary<Vector2Int, List<(int road, int piece)>> grid = new Dictionary<Vector2Int, List<(int, int)>>();

        public int AddNode(Vector3 at) { nodes.Add(at); links.Add(new List<int>()); return nodes.Count - 1; }

        /// <summary>via = titik di antara kedua simpul. speed = laju wajar (m/dtk), dipakai menghitung rute tercepat.</summary>
        public int AddRoad(int from, int to, IEnumerable<Vector3> via, float halfWidth, float speed, float spacing = 2f)
        {
            var stops = new List<Vector3> { nodes[from] }; if (via != null) stops.AddRange(via); stops.Add(nodes[to]);
            var road = new Road(from, to, Rumus.Through(stops), halfWidth, speed, spacing); int id = roads.Count;
            roads.Add(road); links[from].Add(id); if (to != from) links[to].Add(id);
            for (int i = 0; i < road.points.Length - 1; i++)
            {
                var key = CellOf(road.points[i]); if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<(int, int)>(); list.Add((id, i));
            }
            return id;
        }

        static Vector2Int CellOf(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
        /// <summary>Kanan dari sebuah arah, di bidang datar.</summary>
        public static Vector3 Right(Vector3 direction) => new Vector3(direction.z, 0f, -direction.x).normalized;

        public Vector3 At(int road, float along)
        {
            var r = roads[road]; float t = Mathf.Clamp(along / r.step, 0f, r.points.Length - 1); int i = Mathf.Min((int)t, r.points.Length - 2);
            return Vector3.Lerp(r.points[i], r.points[i + 1], t - i);
        }
        public Vector3 Direction(int road, float along)
        {
            var r = roads[road]; float reach = Mathf.Min(r.step, r.length / 2f), at = Mathf.Clamp(along, reach, r.length - reach);
            return (At(road, at + reach) - At(road, at - reach)).normalized;
        }
        /// <summary>Titik di lajur. heading +1 = arah from ke to, -1 = sebaliknya. right positif = kanan pengemudi, jadi di Indonesia negatif.</summary>
        public Vector3 Lane(int road, float along, int heading, float right) => At(road, along) + Right(Direction(road, along) * heading) * right;

        /// <summary>Tempat terdekat di jalan, dihitung mendatar supaya bukit tidak mengganggu. Hanya memeriksa petak sekitar, aman dipanggil tiap langkah.</summary>
        public RoadSpot Nearest(Vector3 p, float within = 48f)
        {
            var best = new RoadSpot { road = -1, distance = within }; var centre = CellOf(p); int reach = Mathf.CeilToInt(within / Cell);
            for (int x = -reach; x <= reach; x++) for (int z = -reach; z <= reach; z++)
            {
                if (!grid.TryGetValue(centre + new Vector2Int(x, z), out var list)) continue;
                foreach (var (road, piece) in list)
                {
                    var r = roads[road]; Vector3 a = r.points[piece], b = r.points[piece + 1]; float ux = b.x - a.x, uz = b.z - a.z, size = ux * ux + uz * uz;
                    float t = size < 1e-6f ? 0f : Mathf.Clamp01(((p.x - a.x) * ux + (p.z - a.z) * uz) / size);
                    float dx = p.x - a.x - ux * t, dz = p.z - a.z - uz * t, distance = Mathf.Sqrt(dx * dx + dz * dz);
                    if (distance >= best.distance) continue;
                    best = new RoadSpot { road = road, along = (piece + t) * r.step, distance = distance, side = (dx * uz - dz * ux) / Mathf.Max(1e-3f, Mathf.Sqrt(size)) };
                }
            }
            return best;
        }

        float Seconds(int road, float metres) => metres / roads[road].speed;

        /// <summary>
        /// Rute tercepat (Dijkstra). line diisi titik di garis tengah jalan dari awal sampai tujuan. Mengembalikan lama tempuh,
        /// atau float.PositiveInfinity bila tujuan tidak terjangkau; saat itu tawarkan jalan lain, jangan biarkan pemain buntu.
        /// </summary>
        public float Plan(RoadSpot start, RoadSpot goal, List<Vector3> line)
        {
            line.Clear(); if (!start.Found || !goal.Found) return float.PositiveInfinity;
            var cost = new float[nodes.Count]; var by = new int[nodes.Count]; var done = new bool[nodes.Count];
            for (int i = 0; i < cost.Length; i++) { cost[i] = float.PositiveInfinity; by[i] = -1; }
            Road s = roads[start.road], g = roads[goal.road];
            cost[s.to] = Seconds(start.road, s.length - start.along); cost[s.from] = Mathf.Min(cost[s.from], Seconds(start.road, start.along));
            while (true)
            {
                int node = -1; for (int i = 0; i < cost.Length; i++) if (!done[i] && !float.IsPositiveInfinity(cost[i]) && (node < 0 || cost[i] < cost[node])) node = i;
                if (node < 0) break; done[node] = true;
                foreach (int id in links[node])
                {
                    if (closed.Contains(id)) continue;
                    int other = roads[id].from == node ? roads[id].to : roads[id].from; float to = cost[node] + Seconds(id, roads[id].length) + TurnSeconds;
                    if (to < cost[other]) { cost[other] = to; by[other] = id; }
                }
            }
            float viaFrom = cost[g.from] + Seconds(goal.road, goal.along), viaTo = cost[g.to] + Seconds(goal.road, g.length - goal.along);
            float direct = start.road == goal.road ? Seconds(goal.road, Mathf.Abs(goal.along - start.along)) : float.PositiveInfinity, best = Mathf.Min(direct, Mathf.Min(viaFrom, viaTo));
            if (float.IsPositiveInfinity(best)) return best;
            if (direct <= best) { Append(line, start.road, start.along, goal.along); return best; }
            int at = viaFrom <= viaTo ? g.from : g.to; var chain = new List<(int road, bool ahead)>();
            while (by[at] >= 0) { int id = by[at]; bool ahead = roads[id].to == at; chain.Add((id, ahead)); at = ahead ? roads[id].from : roads[id].to; }
            chain.Reverse();
            bool leaveByTo = at == s.to && (s.from != s.to || start.along > s.length / 2f);
            Append(line, start.road, start.along, leaveByTo ? s.length : 0f);
            foreach (var (id, ahead) in chain) Append(line, id, ahead ? 0f : roads[id].length, ahead ? roads[id].length : 0f);
            Append(line, goal.road, viaFrom <= viaTo ? 0f : g.length, goal.along);
            return best;
        }

        void Append(List<Vector3> line, int road, float from, float to)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(to - from) / 3f));
            for (int i = 0; i <= count; i++) { var p = At(road, Mathf.Lerp(from, to, i / (float)count)); if (line.Count == 0 || (line[line.Count - 1] - p).sqrMagnitude > 0.04f) line.Add(p); }
        }
    }
}
