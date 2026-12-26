using System;
using System.Collections.Generic;
using UnityEngine;

namespace Example.Game
{
    public enum RoadKind { Main, Local, Alley }
    public enum PlaceKind { House, Stall, Shophouse, GasStation, Workshop, Mosque, Minimarket, Coffee, Market, Pavilion, BoardingHouse, Villa }
    [Serializable] public class RoadNode { public Vector3 pos; public List<int> edges = new List<int>(); public bool signal; public string name; }
    [Serializable] public class RoadEdge { public int a, b; public RoadKind kind; public float half, len, step, trimA, trimB; public Vector3[] p; public string name; }
    [Serializable] public class Place { public string name; public PlaceKind kind; public int edge; public float s; public int side; public Vector3 stop, door; public bool food, bottle; }
    [Serializable] public class Hazard { public int edge; public float s, lat, size; public Vector3 pos; public bool bump; }
    [Serializable] public class Flood { public Vector3 pos; public float radius, depth; }
    [Serializable] public class SignText { public Vector3 pos; public Quaternion rot; public string text; }
    public struct RoadPos { public int edge; public float s, lat, dist; public bool ok; }
    public class Route { public List<Vector3> pts = new List<Vector3>(); public List<int> edges = new List<int>(); public float length, eta; public bool ok; }

    /// <summary>A single source of road data: meshes, traffic, GPS, and the minimap all read from here.</summary>
    public class MapData : ScriptableObject
    {
        public string title; public float fare; public List<RoadNode> nodes = new List<RoadNode>(); public List<RoadEdge> edges = new List<RoadEdge>(); public List<Place> places = new List<Place>();
        public List<Hazard> hazards = new List<Hazard>(); public List<Flood> floods = new List<Flood>(); public float extent; public Vector3[] lamps; public List<SignText> signs = new List<SignText>();
        const float Cell = 24; Dictionary<long, List<(int e, int i)>> grid;
        [NonSerialized] public HashSet<int> blocked = new HashSet<int>(); [NonSerialized] public float[] jam;

        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
        void Index()
        {
            grid = new Dictionary<long, List<(int, int)>>();
            for (int e = 0; e < edges.Count; e++) for (int i = 0; i < edges[e].p.Length - 1; i++) { var q = edges[e].p[i]; long k = Key(Mathf.FloorToInt(q.x / Cell), Mathf.FloorToInt(q.z / Cell)); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<(int, int)>(); l.Add((e, i)); }
            if (jam == null || jam.Length != edges.Count) jam = new float[edges.Count];
        }
        public Vector3 At(int e, float s) { var E = edges[e]; float t = Mathf.Clamp(s / E.step, 0, E.p.Length - 1.001f); int i = (int)t; return Vector3.LerpUnclamped(E.p[i], E.p[i + 1], t - i); }
        public Vector3 Dir(int e, float s) { var E = edges[e]; float t = Mathf.Clamp(s / E.step, 0, E.p.Length - 1.001f); int i = (int)t; Vector3 a = E.p[i + 1] - E.p[i]; if (i + 2 < E.p.Length) a = Vector3.Lerp(a, E.p[i + 2] - E.p[i + 1], t - i); return a.normalized; }
        public static Vector3 Right(Vector3 d) => new Vector3(d.z, 0, -d.x).normalized;
        /// <summary>A point in a lane. dir +1 goes from a to b; positive lat = the driver's left (the Indonesian lane).</summary>
        public Vector3 Lane(int e, float s, int dir, float lat) { var d = Dir(e, s) * dir; return At(e, s) - Right(d) * lat; }
        public static float LaneLat(RoadKind k) => k == RoadKind.Main ? 2.2f : k == RoadKind.Local ? 1.7f : .75f;

        public RoadPos Nearest(Vector3 w, float max = 48)
        {
            if (grid == null) Index(); var r = new RoadPos { edge = -1, dist = max }; int cx = Mathf.FloorToInt(w.x / Cell), cz = Mathf.FloorToInt(w.z / Cell), n = Mathf.CeilToInt(max / Cell);
            for (int x = cx - n; x <= cx + n; x++) for (int z = cz - n; z <= cz + n; z++)
            {
                if (!grid.TryGetValue(Key(x, z), out var l)) continue;
                foreach (var (e, i) in l)
                {
                    var E = edges[e]; Vector3 a = E.p[i], b = E.p[i + 1]; float ux = b.x - a.x, uz = b.z - a.z, L2 = ux * ux + uz * uz; float t = L2 < 1e-5f ? 0 : Mathf.Clamp01(((w.x - a.x) * ux + (w.z - a.z) * uz) / L2);
                    float dx = w.x - a.x - ux * t, dz = w.z - a.z - uz * t, d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d < r.dist) { r.ok = true; r.dist = d; r.edge = e; r.s = (i + t) * E.step; r.lat = (dx * -uz + dz * ux) / Mathf.Max(.001f, Mathf.Sqrt(L2)); } // positive = left of the a->b direction
                }
            }
            return r;
        }

        public static float Speed(RoadKind k) => k == RoadKind.Main ? 11 : k == RoadKind.Local ? 9 : 5.5f;
        public float Cost(int e) => edges[e].len / Speed(edges[e].kind) * (1 + (jam == null || jam.Length == 0 ? 0 : jam[e]) * (edges[e].kind == RoadKind.Alley ? 0 : .9f));

        /// <summary>Dijkstra from position to position, avoiding closed edges.</summary>
        public Route Plan(RoadPos from, RoadPos to, bool ignoreBlocked = false, int avoid = -1)
        {
            if (grid == null) Index(); var r = new Route(); if (!from.ok || !to.ok) return r; int n = nodes.Count; var d = new float[n]; var prev = new int[n]; var done = new bool[n]; for (int i = 0; i < n; i++) { d[i] = 1e9f; prev[i] = -1; }
            bool Bad(int e) => e == avoid || (!ignoreBlocked && blocked.Contains(e));
            var A = edges[from.edge]; var B = edges[to.edge]; float ca = Cost(from.edge), cb = Cost(to.edge);
            d[A.a] = ca * from.s / A.len; d[A.b] = ca * (1 - from.s / A.len);
            for (; ; )
            {
                int u = -1; float best = 1e9f; for (int i = 0; i < n; i++) if (!done[i] && d[i] < best) { best = d[i]; u = i; } if (u < 0) break; done[u] = true;
                foreach (int e in nodes[u].edges) { if (Bad(e)) continue; int v = edges[e].a == u ? edges[e].b : edges[e].a; float c = best + Cost(e) + 1.5f; if (c < d[v]) { d[v] = c; prev[v] = e; } }
            }
            float viaA = d[B.a] + cb * to.s / B.len, viaB = d[B.b] + cb * (1 - to.s / B.len), direct = from.edge == to.edge ? ca * Mathf.Abs(from.s - to.s) / A.len : 1e9f;
            float bestT = Mathf.Min(direct, Mathf.Min(viaA, viaB)); if (bestT > 1e8f) return r; r.eta = bestT; r.ok = true;
            if (direct <= bestT) { Segment(r, from.edge, from.s, to.s); r.edges.Add(from.edge); Finish(r); return r; }
            int cur = viaA < viaB ? B.a : B.b; var chain = new List<(int e, bool fwd)>(); int guard = 0; int node = cur;
            while (prev[node] >= 0 && guard++ < 200) { int e = prev[node]; bool fwd = edges[e].b == node; chain.Add((e, fwd)); node = fwd ? edges[e].a : edges[e].b; }
            chain.Reverse(); Segment(r, from.edge, from.s, node == A.a ? 0 : A.len); r.edges.Add(from.edge);
            foreach (var (e, fwd) in chain) { Segment(r, e, fwd ? 0 : edges[e].len, fwd ? edges[e].len : 0); r.edges.Add(e); }
            Segment(r, to.edge, cur == B.a ? 0 : B.len, to.s); r.edges.Add(to.edge); Finish(r); return r;
        }
        void Segment(Route r, int e, float s0, float s1) { int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(s1 - s0) / 3)); for (int i = 0; i <= n; i++) { var q = At(e, Mathf.Lerp(s0, s1, i / (float)n)); if (r.pts.Count == 0 || (r.pts[r.pts.Count - 1] - q).sqrMagnitude > .2f) r.pts.Add(q); } }
        static void Finish(Route r) { for (int i = 1; i < r.pts.Count; i++) r.length += Vector3.Distance(r.pts[i], r.pts[i - 1]); }
        public RoadPos PosOf(Place p) => new RoadPos { ok = true, edge = p.edge, s = p.s };
    }
}
