using System.Collections.Generic;
using UnityEngine;

namespace Example.Game
{
    public class Agent : MonoBehaviour
    {
        public string kind; public float len, half, s, v, v0, lat, stop, tt, tLen; public int edge, dir, nextEdge, nextDir; public bool motor, turning; public Vector3 p0, p1, p2; public float yaw, pitch, honk, wait, nudge; float hitT; public Vector3 last; public string why; public Agent by;
        public Vector3 Velocity => transform.forward * v; public void Hit() { stop = Mathf.Max(stop, 2.5f); v = 0; }
    }
    /// <summary>Lane-based traffic: IDM for spacing, turns at junctions, red lights alternating by direction.</summary>
    public class Traffic : MonoBehaviour
    {
        public MapData map; public Catalog cat; public Bike player; public float jamMul = 1; public Material overlay; public int max = 20; public System.Action<Vector3> Honk;
        public readonly List<Agent> agents = new List<Agent>(); readonly Dictionary<int, List<Agent>> lanes = new Dictionary<int, List<Agent>>(); readonly Dictionary<int, (int edge, float until)> claim = new Dictionary<int, (int, float)>(); readonly Dictionary<string, Stack<Agent>> pool = new Dictionary<string, Stack<Agent>>();
        public readonly List<(int edge, float s, bool half)> obstacles = new List<(int, float, bool)>(); Material[] paints; System.Random R = new System.Random(5); float spawnT; public float clock; (Renderer r, int node, int edge, int k)[] lamps; MaterialPropertyBlock mpb;
        static readonly Color[] Lit = { new Color(1, .12f, .08f) * 3, new Color(1, .7f, .1f) * 3, new Color(.1f, 1, .4f) * 3 };

        public void Setup()
        {
            paints = new Material[7]; Color[] c = { new Color(.82f, .83f, .84f), new Color(.05f, .06f, .07f), new Color(.35f, .37f, .4f), new Color(.45f, .04f, .05f), new Color(.05f, .13f, .32f), new Color(.5f, .42f, .3f), new Color(.75f, .72f, .66f) };
            for (int i = 0; i < 7; i++) { paints[i] = new Material(cat.vertexMaterial); c[i].a = 1; paints[i].SetColor("_Paint", c[i]); paints[i].SetColor("_Paint2", Color.HSVToRGB((i * .37f) % 1, .55f, .45f)); }
            var L = new List<(Renderer, int, int, int)>(); var lit = new Material(overlay); foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("Lamp_")) { var q = t.name.Split('_'); for (int k = 0; k < 3; k++) { var r = t.Find("MKH"[k].ToString()).GetComponent<Renderer>(); r.sharedMaterial = lit; L.Add((r, int.Parse(q[1]), int.Parse(q[2]), k)); } } lamps = L.ToArray(); mpb = new MaterialPropertyBlock();
        }
        /// <summary>0 red, 1 yellow, 2 green for vehicles arriving from edge e. left = seconds remaining.</summary>
        public int Light(int node, int e, out float left)
        {
            // Opposite directions are green together, so a full cycle takes ±20 seconds at most.
            var (ph, count) = Phase(node, e); const float g = 7, y = 1.5f, r = 1, cyc = g + y + r; float t = (clock + node * 7) % (cyc * count), my = ph * cyc, dt = t - my; if (dt >= 0 && dt < g) { left = g - dt; return 2; } if (dt >= g && dt < g + y) { left = g + y - dt; return 1; } left = (my - t + cyc * count) % (cyc * count); return 0;
        }
        readonly Dictionary<int, int[]> phases = new Dictionary<int, int[]>();
        (int, int) Phase(int node, int e)
        {
            var arms = map.nodes[node].edges; int n = arms.Count; if (!phases.TryGetValue(node, out var p))
            {
                float Ang(int k) { var E = map.edges[k]; var d = E.a == node ? map.Dir(k, 4) : -map.Dir(k, E.len - 4); return Mathf.Atan2(d.x, d.z); } var o = new List<int>(arms); o.Sort((x, z) => Ang(x).CompareTo(Ang(z))); p = new int[n]; int h = Mathf.Max(1, (n + 1) / 2); for (int i = 0; i < n; i++) p[i] = o.IndexOf(arms[i]) % h; phases[node] = p;
            }
            int max = 0; foreach (int q in p) max = Mathf.Max(max, q); return (p[arms.IndexOf(e)], max + 1);
        }
        bool Right(Agent a) { var E = map.edges[a.edge]; var N = map.edges[a.nextEdge]; var d0 = map.Dir(a.edge, a.dir > 0 ? E.len - 3 : 3) * a.dir; var d1 = map.Dir(a.nextEdge, a.nextDir > 0 ? 3 : N.len - 3) * a.nextDir; return Vector3.SignedAngle(d0, d1, Vector3.up) > 35; }
        int Key(int e, int dir, bool m) => e * 4 + (dir > 0 ? 2 : 0) + (m ? 1 : 0);
        public void Clear() { foreach (var a in agents) { a.gameObject.SetActive(false); Store(a); } agents.Clear(); obstacles.Clear(); claim.Clear(); }
        void Store(Agent a) { if (!pool.TryGetValue(a.kind, out var st)) pool[a.kind] = st = new Stack<Agent>(); st.Push(a); }

        Agent Make(string kind)
        {
            if (pool.TryGetValue(kind, out var st) && st.Count > 0) { var x = st.Pop(); x.gameObject.SetActive(true); return x; }
            var g = Instantiate(cat.Get(kind), transform); var a = g.AddComponent<Agent>(); a.kind = kind; a.motor = kind == "v_npc"; var b = new Bounds(); bool f = true; foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (f) b = r.bounds; else b.Encapsulate(r.bounds); f = false; }
            a.len = b.size.z; a.half = a.motor ? .38f : b.size.x * .46f; g.layer = 11; var rb = g.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None; var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(a.half * 2, b.size.y, a.len); c.center = Vector3.up * (b.size.y / 2 + .1f);
            if (kind == "v_mpv" || kind == "v_npc" || kind == "v_underbone" || kind == "v_maxi") { var m = paints[R.Next(paints.Length)]; foreach (var r in g.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] == cat.vertexMaterial) ms[i] = m; r.sharedMaterials = ms; } } return a;
        }
        float V0(Agent a) { var k = map.edges[a.edge].kind; float v = MapData.Speed(k) * (a.kind == "v_pickup" ? .8f : a.motor ? 1.08f : .95f); return v * Mathf.Lerp(1, .32f, map.jam == null ? 0 : map.jam[a.edge] * jamMul * (a.motor ? .4f : 1)); }

        void TrySpawn()
        {
            int e = R.Next(map.edges.Count); var E = map.edges[e]; if (map.blocked.Contains(e)) return; bool alley = E.kind == RoadKind.Alley; float want = alley ? .25f : .3f + (map.jam == null ? 0 : map.jam[e]) * jamMul; if (R.NextDouble() > want) return; float s = E.trimA + 6 + (float)R.NextDouble() * (E.len - E.trimA - E.trimB - 12); var p = map.At(e, s); float d = Vector3.Distance(p, player.transform.position); if (d < 62 || d > 190) return; int dir = R.Next(2) * 2 - 1;
            bool motor = alley || R.NextDouble() < .46; string kind = motor ? "v_npc" : R.NextDouble() < .3 ? "v_minibus" : R.NextDouble() < .42 ? "v_pickup" : "v_mpv"; if (lanes.TryGetValue(Key(e, dir, motor), out var l)) foreach (var o in l) if (Mathf.Abs(o.s - (dir > 0 ? s : E.len - s)) < 13) return; if (motor && lanes.TryGetValue(Key(e, dir, false), out l)) foreach (var o in l) if (Mathf.Abs(o.s - (dir > 0 ? s : E.len - s)) < 7) return;
            var a = Make(kind); a.edge = e; a.dir = dir; a.s = dir > 0 ? s : E.len - s; a.turning = false; a.stop = a.wait = a.nudge = 0; a.lat = MapData.LaneLat(E.kind); a.v = V0(a) * .7f; Next(a); agents.Add(a); Put(a, 1);
        }
        void Next(Agent a)
        {
            var E = map.edges[a.edge]; int node = a.dir > 0 ? E.b : E.a; var opt = map.nodes[node].edges; int pick = a.edge; for (int t = 0; t < 12; t++) { int e = opt[R.Next(opt.Count)]; if (e == a.edge && opt.Count > 1) continue; if (!a.motor && map.edges[e].kind == RoadKind.Alley) continue; if (map.blocked.Contains(e) && t < 10) continue; pick = e; break; } a.nextEdge = pick; a.nextDir = map.edges[pick].a == node ? 1 : -1; if (pick == a.edge) a.nextDir = -a.dir;
        }

        public void Tick(float dt)
        {
            clock += dt; spawnT -= dt; if (spawnT <= 0 && agents.Count < max) { spawnT = .12f; for (int i = 0; i < 3; i++) TrySpawn(); }
            foreach (var l in lanes.Values) l.Clear(); foreach (var a in agents) { int k = a.turning ? Key(a.nextEdge, a.nextDir, a.motor) : Key(a.edge, a.dir, a.motor); if (!lanes.TryGetValue(k, out var l)) lanes[k] = l = new List<Agent>(); l.Add(a); }
            var pp = player.transform.position; var pv = player.Velocity;
            for (int i = agents.Count - 1; i >= 0; i--) { var a = agents[i]; float d = Vector3.Distance(a.transform.position, pp); a.wait = a.v < .25f && a.stop <= 0 ? a.wait + dt : a.v > 2.5f || a.stop > 0 ? 0 : Mathf.Max(0, a.wait - dt * .4f); if (d > 215 || (a.wait > 40 && (d > 45 || Vector3.Dot(a.transform.position - pp, player.Forward) < -8)) || (a.stop > 60 && d > 40) || (map.blocked.Contains(a.edge) && d > 75)) { a.gameObject.SetActive(false); Store(a); agents.RemoveAt(i); continue; } Step(a, dt, pp, pv); }
            Physics.SyncTransforms();
            for (int i = 0; i < lamps.Length; i++) { var (r, n, e, k) = lamps[i]; if (!r.isVisible) continue; int st = Light(n, e, out _); r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", st == k ? Lit[k] : new Color(.04f, .04f, .04f)); r.SetPropertyBlock(mpb); }
        }

        void Step(Agent a, float dt, Vector3 pp, Vector3 pv)
        {
            var E = map.edges[a.edge]; float gap = 1e9f, lv = 0; float v0 = V0(a); a.why = ""; a.by = null; if (a.stop > 0) { a.stop -= dt; v0 = 0; }
            if (!a.turning)
            {
                float end = E.len - (a.dir > 0 ? E.trimB : E.trimA); float ds = Vector3.Dot(map.Dir(a.edge, a.dir > 0 ? a.s : E.len - a.s) * a.dir, Vector3.up); if (a.kind == "v_pickup" && ds > .05f) v0 = Mathf.Min(v0, 4.6f); float bend = Vector3.Angle(map.Dir(a.edge, a.dir > 0 ? a.s : E.len - a.s) * a.dir, map.Dir(a.edge, a.dir > 0 ? a.s + 9 : E.len - a.s - 9) * a.dir); if (bend > 12) v0 = Mathf.Min(v0, 9.5f - bend * .1f);
                if (lanes.TryGetValue(Key(a.edge, a.dir, a.motor), out var l)) foreach (var o in l) if (o != a && !o.turning && o.edge == a.edge && o.s > a.s) { float g = o.s - a.s - (o.len + a.len) / 2; if (g < gap) { gap = g; lv = o.v; a.why = "front"; a.by = o; } }
                if (a.motor && lanes.TryGetValue(Key(a.edge, a.dir, false), out l)) { float want = MapData.LaneLat(E.kind); foreach (var o in l) if (!o.turning && o.edge == a.edge && o.s > a.s - 3 && o.s - a.s < 14) want = E.half - .75f; a.lat = Mathf.MoveTowards(a.lat, want, dt * 1.1f); }
                foreach (var ob in obstacles) if (ob.edge == a.edge) { float os = a.dir > 0 ? ob.s : E.len - ob.s; if (os > a.s) { float g = os - a.s - a.len / 2 - 5; if (ob.half) { bool wait = a.dir > 0 ? g > 1 && Busy(ob.edge, -1, ob.s, 24, 9) : g > 1 && Busy(ob.edge, 1, ob.s, 10, 14, true); if (wait && a.wait < 11 && a.nudge <= 0 && g < gap) { gap = Mathf.Max(.1f, g - 3); lv = 0; a.why = "turn"; } if (g < 14) { v0 = Mathf.Min(v0, 3.5f); if (a.dir > 0) a.lat = Mathf.MoveTowards(a.lat, -1.2f, dt * 1.4f); } } else if (g < gap) { gap = g; lv = 0; a.why = "closed"; } } else if (ob.half && a.s - os > 6) a.lat = Mathf.MoveTowards(a.lat, MapData.LaneLat(E.kind), dt); }
                float toEnd = end - a.s - a.len / 2 - .6f; int node = a.dir > 0 ? E.b : E.a; if (toEnd < 26) { bool go = CanEnter(a, node, toEnd); float stopAt = map.nodes[node].signal ? toEnd - 3.6f : toEnd; if (!go && stopAt > -1.5f && stopAt < gap) { gap = Mathf.Max(.1f, stopAt); lv = 0; a.why = "junction"; } v0 = Mathf.Min(v0, Mathf.Lerp(4.2f, 11, toEnd / 26)); }
            }
            else { var N = map.edges[a.nextEdge]; if (lanes.TryGetValue(Key(a.nextEdge, a.nextDir, a.motor), out var l)) foreach (var o in l) if (o != a && !o.turning) { float g = a.tLen - a.tt + o.s - (a.nextDir > 0 ? N.trimA : N.trimB) - (o.len + a.len) / 2; if (g > -2 && g < gap) { gap = g; lv = o.v; a.why = "exit"; a.by = o; } } v0 = Mathf.Min(v0, 5.2f); }
            // The player as the vehicle ahead
            var rel = pp - a.transform.position; float fx = Vector3.Dot(rel, a.transform.forward), sx = Mathf.Abs(Vector3.Dot(rel, a.transform.right)); // Mutual waiting: when each thinks the other is ahead, the other vehicle moves first, slowly.
            bool mutual = fx > 0 && fx < 9 && Vector3.Dot(rel, player.Forward) < 0; bool nudge = a.wait > (mutual ? 1.6f : 4.5f) && player.speed < 1.2f && (a.why == "" || a.why == "exit" || a.wait > 4.5f); if (nudge) a.nudge = 4; else if (a.nudge > 0) a.nudge -= dt; if (a.nudge > 0) v0 = Mathf.Min(v0, 1.7f); if (a.nudge <= 0 && fx > 0 && fx < 17 && sx < a.half + .62f && Mathf.Abs(rel.y) < 3) { float g = fx - a.len / 2 - 1.1f; if (g < gap) { gap = Mathf.Max(.05f, g); a.why = "player"; lv = Mathf.Max(0, Vector3.Dot(pv, a.transform.forward)); if (a.v < .4f && a.stop <= 0) { a.honk += dt; if (a.honk > 4.5f) { a.honk = 0; Honk?.Invoke(a.transform.position); } } } }
            float acc; float A = a.motor ? 2.4f : 1.5f, B = 2.6f; if (gap < 1e8f) { float sStar = 1.5f + Mathf.Max(0, a.v * 1.15f + a.v * (a.v - lv) / (2 * Mathf.Sqrt(A * B))); acc = A * (1 - Mathf.Pow(a.v / Mathf.Max(.3f, v0), 4) - sStar * sStar / Mathf.Max(.04f, gap * gap)); } else acc = A * (1 - Mathf.Pow(a.v / Mathf.Max(.3f, v0), 4)); a.v = Mathf.Max(0, a.v + Mathf.Clamp(acc, -8, A) * dt); if (v0 <= .01f && a.v < .3f) a.v = 0;
            if (a.turning) { a.tt += a.v * dt; if (a.tt >= a.tLen) { a.turning = false; a.edge = a.nextEdge; a.dir = a.nextDir; var N = map.edges[a.edge]; a.s = (a.dir > 0 ? N.trimA : N.trimB) + a.tt - a.tLen; a.lat = MapData.LaneLat(N.kind); Next(a); } }
            else
            {
                a.s += a.v * dt; float end = E.len - (a.dir > 0 ? E.trimB : E.trimA); if (a.s >= end) { var N = map.edges[a.nextEdge]; float ns = a.nextDir > 0 ? N.trimA : N.trimB; a.p0 = map.Lane(a.edge, a.dir > 0 ? end : E.len - end, a.dir, a.lat); a.p2 = map.Lane(a.nextEdge, a.nextDir > 0 ? ns : N.len - ns, a.nextDir, MapData.LaneLat(N.kind)); var node = map.nodes[a.dir > 0 ? E.b : E.a].pos; a.p1 = Vector3.Lerp((a.p0 + a.p2) / 2, node, .45f); a.p1.y = node.y; a.tLen = Mathf.Max(2, (Vector3.Distance(a.p0, a.p1) + Vector3.Distance(a.p1, a.p2) + Vector3.Distance(a.p0, a.p2)) / 2); a.tt = a.s - end; a.turning = true; claim[a.dir > 0 ? E.b : E.a] = (a.edge, clock + a.tLen / 3.2f); }
            }
            Put(a, dt);
        }
        /// <summary>Is there a vehicle going in direction dir around point s (ahead = before the point, past = after it, along its direction of travel)?</summary>
        bool Busy(int edge, int dir, float s, float ahead, float past, bool over = false) { float L = map.edges[edge].len; foreach (var o in agents) { if (o.turning || o.edge != edge || o.dir != dir) continue; float os = dir > 0 ? s : L - s, d = os - o.s; if (d < ahead && d > -past && (!over || o.lat < .5f)) return true; } return false; }
        public void Scare(Vector3 p, Vector3 f) { foreach (var a in agents) { var r = a.transform.position - p; if (r.sqrMagnitude < 400 && Vector3.Dot(r.normalized, f) > .8f) { a.stop = Mathf.Min(a.stop, .6f); if (a.motor && !a.turning) a.lat = Mathf.MoveTowards(a.lat, map.edges[a.edge].half - .6f, Time.deltaTime * 1.5f); } } }
        bool CanEnter(Agent a, int node, float dist)
        {
            if (map.nodes[node].signal) { int l = Light(node, a.edge, out _); if (l == 0 || (l == 1 && dist > 7)) return false; if (a.wait < 9 && Right(a) && claim.TryGetValue(node, out var q) && q.until > clock && q.edge != a.edge) return false; } else if (a.wait < 9 && map.nodes[node].edges.Count > 2 && claim.TryGetValue(node, out var c) && c.until > clock && c.edge != a.edge) return false;
            if (a.wait > 14) return true; var N = map.edges[a.nextEdge]; if (lanes.TryGetValue(Key(a.nextEdge, a.nextDir, a.motor), out var l2)) foreach (var o in l2) if (o != a && !o.turning && o.s - (a.nextDir > 0 ? N.trimA : N.trimB) < a.len * .6f + o.len * .5f + 1 && o.v < 1) return false; return true;
        }
        void Put(Agent a, float dt)
        {
            Vector3 p, f; if (a.turning) { float t = Mathf.Clamp01(a.tt / a.tLen); p = (1 - t) * (1 - t) * a.p0 + 2 * t * (1 - t) * a.p1 + t * t * a.p2; f = 2 * (1 - t) * (a.p1 - a.p0) + 2 * t * (a.p2 - a.p1); } else { float s = a.dir > 0 ? a.s : map.edges[a.edge].len - a.s; p = map.Lane(a.edge, s, a.dir, a.lat); f = map.Dir(a.edge, s) * a.dir; }
            if (f.sqrMagnitude < .001f) f = a.transform.forward; var q = Quaternion.LookRotation(f); a.transform.SetPositionAndRotation(p + Vector3.up * .035f, dt >= 1 ? q : Quaternion.Slerp(a.transform.rotation, q, 1 - Mathf.Exp(-9 * dt)));
        }
        public Agent Ahead(string kind, float min, float maxD) { Agent best = null; float bd = maxD; foreach (var a in agents) { if (kind != null && a.kind != kind) continue; var r = a.transform.position - player.transform.position; float f = Vector3.Dot(r, player.Forward); if (f > min && f < bd && !a.turning) { bd = f; best = a; } } return best; }
    }
}
