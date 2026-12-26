using System.Collections.Generic;
using UnityEngine;

namespace Example.Game
{
    /// <summary>GPS: route, progress, next turn, and the guide line on the asphalt.</summary>
    public class Nav : MonoBehaviour
    {
        public MapData map; public Bike bike; public Route route; public Place target; public RoadPos goal; public bool has; public float remain, turnDist; public int turn; public string street = ""; public System.Action Changed; public bool uturn;
        public readonly List<Vector3> lane = new List<Vector3>(); readonly List<float> cum = new List<float>(); int at; float offT; Mesh mesh; MeshRenderer mr; float meshT;
        public void Setup(Material m) { var g = new GameObject("Route"); g.transform.SetParent(transform); mesh = new Mesh(); mesh.MarkDynamic(); g.AddComponent<MeshFilter>().sharedMesh = mesh; mr = g.AddComponent<MeshRenderer>(); var mm = new Material(m); mm.SetFloat("_Scroll", .9f); mm.SetFloat("_Offset", -2); mr.sharedMaterial = mm; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        public void Set(Place p) { target = p; goal = map.PosOf(p); has = true; Replan(); }
        public void Set(RoadPos p) { target = null; goal = p; has = true; Replan(); }
        public void Clear() { has = false; target = null; route = null; lane.Clear(); cum.Clear(); if (mesh) mesh.Clear(); remain = 0; Changed?.Invoke(); }
        public Vector3 GoalPoint => target != null ? target.stop : map.At(goal.edge, goal.s);

        public void Replan()
        {
            if (!has) return; var from = map.Nearest(bike.transform.position); if (!from.ok) from = bike.road; route = map.Plan(from, goal); if (!route.ok) route = map.Plan(from, goal, true); lane.Clear(); cum.Clear(); at = 0; offT = 0; if (!route.ok) { Changed?.Invoke(); return; }
            var P = route.pts; float acc = 0; for (int i = 0; i < P.Count; i++)
            { // shift to the left lane; the width follows the nearest edge
                var d = (P[Mathf.Min(P.Count - 1, i + 1)] - P[Mathf.Max(0, i - 1)]); d.y = 0; if (d.sqrMagnitude < .01f) continue; var rp = map.Nearest(P[i], 8); float l = rp.ok ? MapData.LaneLat(map.edges[rp.edge].kind) : 1.7f; var q = P[i] - MapData.Right(d.normalized) * l; if (lane.Count > 0) { float s = Vector3.Distance(q, lane[lane.Count - 1]); if (s < .6f) continue; acc += s; } lane.Add(q); cum.Add(acc);
            }
            Smooth(); meshT = 0; Changed?.Invoke();
        }
        void Smooth() { for (int k = 0; k < 2; k++) for (int i = 1; i < lane.Count - 1; i++) lane[i] = lane[i] * .5f + (lane[i - 1] + lane[i + 1]) * .25f; cum.Clear(); float a = 0; for (int i = 0; i < lane.Count; i++) { if (i > 0) a += Vector3.Distance(lane[i], lane[i - 1]); cum.Add(a); } }
        /// <summary>Route point d meters ahead of the motorbike.</summary>
        public Vector3 Ahead(float d) { if (lane.Count == 0) return bike.transform.position; float t = cum[at] + d; int i = at; while (i < lane.Count - 1 && cum[i + 1] < t) i++; if (i >= lane.Count - 1) return lane[lane.Count - 1]; return Vector3.Lerp(lane[i], lane[i + 1], (t - cum[i]) / Mathf.Max(.01f, cum[i + 1] - cum[i])); }
        public Vector3 DirAhead(float d) { var v = Ahead(d + 1.5f) - Ahead(Mathf.Max(0, d - 1.5f)); return v.sqrMagnitude < .01f ? bike.Forward : v.normalized; }
        public (int edge, float s)? EdgeAhead(float min, float max) { for (float d = min; d < max; d += 6) { if (lane.Count == 0 || cum[at] + d > cum[cum.Count - 1] - 25) return null; var rp = map.Nearest(Ahead(d), 12); if (!rp.ok) continue; var E = map.edges[rp.edge]; if (rp.s > E.trimA + 14 && rp.s < E.len - E.trimB - 14 && rp.edge != goal.edge && rp.edge != bike.road.edge && Lonely(rp.edge, map.At(rp.edge, rp.s), 17)) return (rp.edge, rp.s); } return null; }

        /// <summary>No other edge within distance r, so closing a road does not also close the one next to it.</summary>
        bool Lonely(int e, Vector3 p, float r) { for (int i = 0; i < map.edges.Count; i++) { if (i == e) continue; foreach (var q in map.edges[i].p) { float dx = q.x - p.x, dz = q.z - p.z; if (dx * dx + dz * dz < r * r) return false; } } return true; }
        public void Tick(float dt)
        {
            if (!has || lane.Count < 2) { remain = has ? Vector3.Distance(bike.transform.position, GoalPoint) : 0; return; } var p = bike.transform.position; float best = 1e9f; int bi = at; for (int i = Mathf.Max(0, at - 4); i < Mathf.Min(lane.Count, at + 26); i++) { float d = (lane[i] - p).sqrMagnitude; if (d < best) { best = d; bi = i; } } at = bi; remain = cum[cum.Count - 1] - cum[at] + Mathf.Sqrt(best) * .3f;
            float away = Mathf.Sqrt(best); uturn = Vector3.Dot(DirAhead(4), bike.Forward) < -.4f; if (away > 17) offT += dt; else offT = Mathf.Max(0, offT - dt * 2); if (offT > 1.1f) Replan();
            // next turn: a large change of direction near a junction
            turn = 0; turnDist = remain; foreach (int e in route.edges) { } float ang = 0; for (float d = 6; d < Mathf.Min(remain - 6, 170); d += 5) { var a = Ahead(d); var rp = map.Nearest(a, 14); if (!rp.ok) continue; var E = map.edges[rp.edge]; float toNode = Mathf.Min(rp.s, E.len - rp.s); if (toNode > 6) continue; int node = rp.s < E.len / 2 ? E.a : E.b; if (map.nodes[node].edges.Count < 3) continue; var d0 = DirAhead(Mathf.Max(0, d - 13)); var d1 = DirAhead(d + 15); ang = Vector3.SignedAngle(new Vector3(d0.x, 0, d0.z), new Vector3(d1.x, 0, d1.z), Vector3.up); turnDist = d; turn = ang > 28 ? 1 : ang < -28 ? -1 : 2; var nx = map.Nearest(Ahead(d + 18), 10); street = nx.ok ? map.edges[nx.edge].name : ""; break; }
            meshT -= dt; if (meshT <= 0) { meshT = .25f; Build(); }
        }
        readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector2> u = new List<Vector2>(); readonly List<Color32> c = new List<Color32>(); readonly List<int> t = new List<int>();
        void Build()
        {
            v.Clear(); u.Clear(); c.Clear(); t.Clear(); float s0 = cum[at] + 3; for (int i = at; i < lane.Count && cum[i] < s0 + 125; i++)
            {
                if (cum[i] < s0) continue; var d = lane[Mathf.Min(lane.Count - 1, i + 1)] - lane[Mathf.Max(0, i - 1)]; d.y = 0; var r = MapData.Right(d.normalized) * .55f; float a = Mathf.InverseLerp(125, 70, cum[i] - s0) * Mathf.InverseLerp(0, 5, cum[i] - s0); var q = lane[i] + Vector3.up * .075f; int o = v.Count; v.Add(q - r); v.Add(q + r); u.Add(new Vector2(-1, cum[i])); u.Add(new Vector2(1, cum[i])); var col = new Color32(38, 150, 255, (byte)(235 * a)); c.Add(col); c.Add(col); if (o > 0) t.AddRange(new[] { o - 2, o, o - 1, o - 1, o, o + 1 });
            }
            mesh.Clear(); mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        }
        public void Visible(bool on) { if (mr) mr.enabled = on; }
    }

    /// <summary>Circle and light pillar at the pickup/drop-off point.</summary>
    public class Beacon : MonoBehaviour
    {
        MeshRenderer ring, beam; Material mat; public float radius = 5;
        public static Beacon Make(Material src, Transform parent)
        {
            var g = new GameObject("Marker"); g.transform.SetParent(parent); var b = g.AddComponent<Beacon>(); b.mat = new Material(src); b.ring = Part(g.transform, Ring(), b.mat); b.beam = Part(g.transform, Beam(), b.mat); g.SetActive(false); return b;
        }
        static MeshRenderer Part(Transform p, Mesh m, Material mt) { var g = new GameObject("m"); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mt; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return r; }
        static Mesh Ring() { const int n = 40; var v = new Vector3[n * 3]; var c = new Color[n * 3]; var t = new List<int>(); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); v[i * 3] = d; v[i * 3 + 1] = d * .955f; v[i * 3 + 2] = d * .8f; c[i * 3] = Color.white; c[i * 3 + 1] = Color.white; c[i * 3 + 1] = new Color(1, 1, 1, .5f); c[i * 3 + 2] = new Color(1, 1, 1, 0); int o = i * 3, q = (i + 1) % n * 3; for (int k = 0; k < 2; k++) t.AddRange(new[] { o + k, q + k, o + k + 1, q + k, q + k + 1, o + k + 1 }); } return new Mesh { vertices = v, colors = c, uv = new Vector2[n * 3], triangles = t.ToArray() }; }
        static Mesh Beam() { const int n = 20; var v = new Vector3[n * 2]; var c = new Color[n * 2]; var t = new List<int>(); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); v[i * 2] = d; v[i * 2 + 1] = d + Vector3.up; c[i * 2] = new Color(1, 1, 1, .36f); c[i * 2 + 1] = new Color(1, 1, 1, 0); int o = i * 2, q = (i + 1) % n * 2; t.AddRange(new[] { o, o + 1, q, q, o + 1, q + 1 }); } return new Mesh { vertices = v, colors = c, uv = new Vector2[n * 2], triangles = t.ToArray() }; }
        public void Show(Vector3 p, Color c, float r) { transform.position = p + Vector3.up * .1f; radius = r; mat.SetColor("_BaseColor", c); ring.transform.localRotation = Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var h, 6, Bike.GroundMask) ? Quaternion.FromToRotation(Vector3.up, h.normal) : Quaternion.identity; gameObject.SetActive(true); }
        void Update() { float k = 1 + Mathf.Sin(Time.time * 3) * .05f; ring.transform.localScale = new Vector3(radius * k * .8f, 1, radius * k * .8f); beam.transform.localScale = new Vector3(.45f, 16, .45f); var cam = Camera.main; if (cam) beam.enabled = (cam.transform.position - transform.position).sqrMagnitude > 90; }
    }
}
