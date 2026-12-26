using System;
using System.Collections.Generic;
using UnityEngine;

namespace Acuan.Characters.EditorTools
{
    /// <summary>Penyederhana mesh (quadric error). Titik hasil gabungan ditarik kembali ke permukaan SDF.</summary>
    static class Decimator
    {
        struct Quadric
        {
            double a2, ab, ac, ad, b2, bc, bd, c2, cd, d2;
            public void Add(Vector3 n, float d, float w)
            {
                a2 += w * n.x * n.x; ab += w * n.x * n.y; ac += w * n.x * n.z; ad += w * n.x * d;
                b2 += w * n.y * n.y; bc += w * n.y * n.z; bd += w * n.y * d; c2 += w * n.z * n.z; cd += w * n.z * d; d2 += (double)w * d * d;
            }
            public static Quadric Sum(in Quadric p, in Quadric q) => new Quadric
            {
                a2 = p.a2 + q.a2, ab = p.ab + q.ab, ac = p.ac + q.ac, ad = p.ad + q.ad, b2 = p.b2 + q.b2,
                bc = p.bc + q.bc, bd = p.bd + q.bd, c2 = p.c2 + q.c2, cd = p.cd + q.cd, d2 = p.d2 + q.d2
            };
            public double Error(Vector3 p) => a2 * p.x * p.x + 2 * ab * p.x * p.y + 2 * ac * p.x * p.z + 2 * ad * p.x + b2 * p.y * p.y
                + 2 * bc * p.y * p.z + 2 * bd * p.y + c2 * p.z * p.z + 2 * cd * p.z + d2;
        }

        public static void Run(List<Vector3> v, List<int> t, int target, Func<Vector3, Vector3> project)
        {
            int faces = t.Count / 3;
            var alive = new bool[faces]; var adj = new List<int>[v.Count]; var q = new Quadric[v.Count]; var version = new int[v.Count];
            for (int i = 0; i < v.Count; i++) adj[i] = new List<int>(8);
            for (int f = 0; f < faces; f++)
            {
                alive[f] = true;
                Vector3 cross = Vector3.Cross(v[t[f * 3 + 1]] - v[t[f * 3]], v[t[f * 3 + 2]] - v[t[f * 3]]);
                float area = cross.magnitude * 0.5f; Vector3 n = cross.normalized; float d = -Vector3.Dot(n, v[t[f * 3]]);
                for (int k = 0; k < 3; k++) { adj[t[f * 3 + k]].Add(f); q[t[f * 3 + k]].Add(n, d, area); }
            }
            var heap = new SortedSet<(double cost, int a, int b, int va, int vb)>();
            (double, Vector3) Best(int a, int b)
            {
                var sum = Quadric.Sum(q[a], q[b]);
                Vector3 mid = project((v[a] + v[b]) * 0.5f);
                double ea = sum.Error(v[a]), eb = sum.Error(v[b]), em = sum.Error(mid);
                float len = (v[a] - v[b]).sqrMagnitude; double keep = 0.0025 * len * len; // menjaga segitiga tetap merata
                if (em <= ea && em <= eb) return (em + keep, mid);
                return ea < eb ? (ea + keep, v[a]) : (eb + keep, v[b]);
            }
            void Push(int a, int b) { if (a > b) (a, b) = (b, a); heap.Add((Best(a, b).Item1, a, b, version[a], version[b])); }
            for (int f = 0; f < faces; f++) for (int k = 0; k < 3; k++) { int a = t[f * 3 + k], b = t[f * 3 + (k + 1) % 3]; if (a < b) Push(a, b); }

            var ring = new HashSet<int>(); var other = new HashSet<int>();
            int left = faces;
            while (left > target && heap.Count > 0)
            {
                var top = heap.Min; heap.Remove(top);
                int a = top.a, b = top.b;
                if (version[a] != top.va || version[b] != top.vb) continue;
                ring.Clear(); other.Clear();
                foreach (int f in adj[a]) for (int k = 0; k < 3; k++) ring.Add(t[f * 3 + k]);
                foreach (int f in adj[b]) for (int k = 0; k < 3; k++) other.Add(t[f * 3 + k]);
                if (!ring.Contains(b)) continue;
                int shared = 0; foreach (int x in ring) if (x != a && x != b && other.Contains(x)) shared++;
                if (shared != 2) continue;
                Vector3 p = Best(a, b).Item2;
                if (Flips(a, b, p) || Flips(b, a, p)) continue;
                v[a] = p; q[a] = Quadric.Sum(q[a], q[b]); version[a]++; version[b]++;
                foreach (int f in adj[b])
                {
                    if (t[f * 3] == a || t[f * 3 + 1] == a || t[f * 3 + 2] == a) { alive[f] = false; left--; for (int k = 0; k < 3; k++) if (t[f * 3 + k] != b) adj[t[f * 3 + k]].Remove(f); continue; }
                    for (int k = 0; k < 3; k++) if (t[f * 3 + k] == b) t[f * 3 + k] = a;
                    adj[a].Add(f);
                }
                adj[b].Clear();
                ring.Clear(); foreach (int f in adj[a]) for (int k = 0; k < 3; k++) ring.Add(t[f * 3 + k]);
                foreach (int x in ring) if (x != a) Push(a, x);
            }

            bool Flips(int a, int b, Vector3 p)
            {
                foreach (int f in adj[a])
                {
                    int i = t[f * 3], j = t[f * 3 + 1], k = t[f * 3 + 2];
                    if (i == b || j == b || k == b) continue;
                    Vector3 before = Vector3.Cross(v[j] - v[i], v[k] - v[i]);
                    Vector3 x = i == a ? p : v[i], y = j == a ? p : v[j], z = k == a ? p : v[k];
                    Vector3 after = Vector3.Cross(y - x, z - x);
                    float longest = Mathf.Max((y - x).sqrMagnitude, Mathf.Max((z - x).sqrMagnitude, (z - y).sqrMagnitude));
                    if (Vector3.Dot(before.normalized, after.normalized) < 0.35f || after.magnitude < 0.12f * longest) return true;
                }
                return false;
            }

            var map = new int[v.Count]; Array.Fill(map, -1);
            var nv = new List<Vector3>(); var nt = new List<int>();
            for (int f = 0; f < faces; f++)
            {
                if (!alive[f]) continue;
                for (int k = 0; k < 3; k++) { int i = t[f * 3 + k]; if (map[i] < 0) { map[i] = nv.Count; nv.Add(v[i]); } nt.Add(map[i]); }
            }
            v.Clear(); v.AddRange(nv); t.Clear(); t.AddRange(nt);
        }
    }
}
